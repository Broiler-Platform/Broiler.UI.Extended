using System;
using Broiler.Graphics;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Windowing;
using Broiler.Input.Keyboard;
using Broiler.Input.Mouse;
using Broiler.Input.Text;
using Broiler.Input.Touch;

namespace Broiler.UI.CodeEditor.Standard;

/// <summary>
/// Hit testing and input. Every position query is bounded by the line it lands
/// on, so a click in a hundred-megabyte document costs one line read.
/// </summary>
public sealed partial class StandardCodeEditor
{
    private bool _isDragging;
    private long _touchContactId = -1;

    /// <summary>Document position under a point in control coordinates.</summary>
    public int HitTest(BPoint point)
    {
        EnsureMetrics();
        ICodeTextSnapshot snapshot = Snapshot;
        if (snapshot.LineCount == 0)
            return 0;

        int lineOffset = (int)Math.Floor((point.Y - Bounds.Top) / _lineHeight);
        int line = Math.Clamp(Viewport.FirstVisibleLine + lineOffset, 0, snapshot.LineCount - 1);

        int lineStart = snapshot.GetLineStart(line);
        int lineLength = snapshot.GetLineLength(line);
        if (lineLength == 0)
            return lineStart;

        double textLeft = Bounds.Left + GutterWidth + 4;
        double x = point.X - textLeft + Viewport.HorizontalOffset;
        int column = (int)Math.Round(Math.Max(0, x) / _characterAdvance);

        string text = snapshot.GetText(lineStart, lineLength);
        return lineStart + CodeLineLayout.IndexFromVisualColumn(text.AsSpan(), column, IndentPolicy.TabSize);
    }

    /// <summary>Control-space rectangle of the caret, for IME candidate placement.</summary>
    public BRect GetCaretRect()
    {
        EnsureMetrics();
        ICodeTextSnapshot snapshot = Snapshot;
        int line = snapshot.GetLineFromPosition(CaretPosition);
        int lineStart = snapshot.GetLineStart(line);
        int lineLength = snapshot.GetLineLength(line);
        string text = lineLength == 0 ? string.Empty : snapshot.GetText(lineStart, lineLength);
        int column = CodeLineLayout.VisualColumn(
            text.AsSpan(), Math.Max(0, CaretPosition - lineStart), IndentPolicy.TabSize);

        double top = Bounds.Top + ((line - Viewport.FirstVisibleLine) * _lineHeight);
        double x = Bounds.Left + GutterWidth + 4 + (column * _characterAdvance) - Viewport.HorizontalOffset;
        return new BRect(x, top, 1, _lineHeight);
    }

    protected override bool OnInput(UiInputEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!IsEnabled)
            return false;

        return input.Kind switch
        {
            UiInputEventKind.PointerButton => OnPointerButton(input),
            UiInputEventKind.PointerMove => OnPointerMove(input),
            UiInputEventKind.PointerWheel => OnPointerWheel(input),
            UiInputEventKind.TouchContact => OnTouchContact(input),
            UiInputEventKind.KeyboardKey => OnKey(input),
            UiInputEventKind.TextInput => OnTextInput(input),
            UiInputEventKind.TextComposition => OnComposition(input),
            _ => false,
        };
    }

    private bool OnPointerButton(UiInputEvent input)
    {
        if (input.MouseButton != MouseButton.Left)
            return false;

        if (input.MouseButtonTransition == MouseButtonTransition.Down)
        {
            HasFocus = true;

            // Before the caret, so a press on the bar scrolls rather than
            // putting the caret on whatever line happens to be beside it.
            if (Scrollbars.TryPress(input.Position, ScrollOffset, out BPoint pressed))
            {
                ScrollTo(pressed);
                if (Scrollbars.IsDragging)
                    Session?.CaptureInput(this);
                return true;
            }

            int position = HitTest(input.Position);
            bool extend = input.KeyModifiers.HasFlag(KeyboardModifierState.Shift);
            Selection = extend ? Selection with { Focus = position } : CodeSelection.Caret(position);
            _isDragging = true;
            return true;
        }

        if (input.MouseButtonTransition == MouseButtonTransition.Up)
        {
            if (Scrollbars.IsDragging)
            {
                Scrollbars.EndDrag();
                Session?.ReleaseInputCapture(this);
                return true;
            }

            if (_isDragging)
            {
                _isDragging = false;
                return true;
            }
        }

        return false;
    }

    private bool OnPointerMove(UiInputEvent input)
    {
        if (Scrollbars.TryDrag(input.Position, ScrollOffset, out BPoint dragged))
        {
            ScrollTo(dragged);
            return true;
        }

        if (!_isDragging)
            return false;
        Selection = Selection with { Focus = HitTest(input.Position) };
        EnsureCaretVisible();
        return true;
    }

    /// <summary>
    /// The wheel scrolls lines, and columns with Shift held or on a wheel that
    /// tilts — the convention every editor and browser shares, and the only way
    /// to reach the end of a long line on a mouse that has one wheel.
    /// </summary>
    private bool OnPointerWheel(UiInputEvent input)
    {
        // Shift turns the wheel sideways, whether it arrives as a vertical notch
        // or as one a host has already turned (Broiler.Hosting.Windows keeps
        // Shift and the vertical sign); only a horizontal notch without Shift is
        // a wheel that tilts.
        bool shift = input.KeyModifiers.HasFlag(KeyboardModifierState.Shift);
        bool tilted = input.WheelAxis == MouseWheelAxis.Horizontal && !shift;

        if (shift || tilted)
        {
            if (!Scrollbars.Horizontal.IsVisible)
                return false;

            // Six characters per notch: a line is read in columns, and three of
            // them is a rate that makes a reader work for the end of a long one.
            double moved = input.WheelDeltaNotches * CharacterAdvance * 6;
            if (moved == 0)
                return false;

            // A wheel tilted right scrolls right; a wheel turned up with shift
            // scrolls left, which is the same sign the vertical axis uses.
            double next = tilted
                ? Viewport.HorizontalOffset + moved
                : Viewport.HorizontalOffset - moved;

            ScrollTo(new BPoint(next, ScrollOffset.Y));
            return true;
        }

        // Three lines per notch, the conventional rate; the sign is inverted
        // because a positive notch scrolls the content up.
        int lines = (int)Math.Round(input.WheelDeltaNotches * 3);
        if (lines == 0)
            return false;
        Viewport = Viewport with { FirstVisibleLine = Viewport.FirstVisibleLine - lines };
        return true;
    }

    private bool OnTouchContact(UiInputEvent input)
    {
        switch (input.TouchContactState)
        {
            case TouchContactState.Pressed when _touchContactId < 0:
                _touchContactId = input.ContactId;
                HasFocus = true;
                Selection = CodeSelection.Caret(HitTest(input.Position));
                return true;
            case TouchContactState.Moved when input.ContactId == _touchContactId:
                Selection = Selection with { Focus = HitTest(input.Position) };
                EnsureCaretVisible();
                return true;
            case TouchContactState.Released or TouchContactState.Cancelled
                when input.ContactId == _touchContactId:
                _touchContactId = -1;
                return true;
            default:
                return false;
        }
    }

    private bool OnKey(UiInputEvent input)
    {
        if (input.KeyTransition != KeyboardKeyTransition.Down)
            return false;

        bool shift = input.KeyModifiers.HasFlag(KeyboardModifierState.Shift);
        bool control = input.KeyModifiers.HasFlag(KeyboardModifierState.Control);
        bool alt = input.KeyModifiers.HasFlag(KeyboardModifierState.Alt);

        // AltGr arrives as Ctrl+Alt on Windows and types characters, so it is
        // no shortcut: on a Polish keyboard AltGr+A is a letter.
        if (control && !alt)
        {
            if (input.IsKey('A', "A"))
            {
                SelectAll();
                return true;
            }
            if (input.IsKey('Z', "Z"))
                return shift ? Redo() : Undo();
            if (input.IsKey('Y', "Y"))
                return Redo();
            if (input.IsKey('C', "C"))
                return Copy();
            if (input.IsKey('X', "X"))
                return Cut();
            if (input.IsKey('V', "V"))
                return Paste();
        }

        if (input.IsKey(BVirtualKey.Left, "Left"))
            return Move(control ? CodeCaretMovement.WordLeft : CodeCaretMovement.Left);
        if (input.IsKey(BVirtualKey.Right, "Right"))
            return Move(control ? CodeCaretMovement.WordRight : CodeCaretMovement.Right);
        if (input.IsKey(BVirtualKey.Up, "Up"))
            return Move(CodeCaretMovement.Up);
        if (input.IsKey(BVirtualKey.Down, "Down"))
            return Move(CodeCaretMovement.Down);
        if (input.IsKey(BVirtualKey.Home, "Home"))
            return Move(control ? CodeCaretMovement.DocumentStart : CodeCaretMovement.LineStart);
        if (input.IsKey(BVirtualKey.End, "End"))
            return Move(control ? CodeCaretMovement.DocumentEnd : CodeCaretMovement.LineEnd);
        if (input.IsKey(BVirtualKey.PageUp, "PageUp"))
            return Move(CodeCaretMovement.PageUp);
        if (input.IsKey(BVirtualKey.PageDown, "PageDown"))
            return Move(CodeCaretMovement.PageDown);

        if (input.IsKey(BVirtualKey.Back, "Backspace"))
            return DeleteBackward();
        if (input.IsKey(0x2E, "Delete"))
            return DeleteForward();
        if (input.IsKey(BVirtualKey.Enter, "Enter"))
            return InsertNewLine();

        // Ctrl+Tab and Alt+Tab belong to the application and the desktop.
        if (!control && !alt && input.IsKey(BVirtualKey.Tab, "Tab"))
            return shift ? Outdent() : Indent();

        return false;

        bool Move(CodeCaretMovement movement)
        {
            MoveCaret(movement, shift);
            return true;
        }
    }

    private bool OnTextInput(UiInputEvent input)
    {
        if (string.IsNullOrEmpty(input.Text))
            return false;

        // Windows and Android send a pressed Tab as a key and again as text.
        // OnKey has answered it, so typing it here would indent twice.
        if (input.Text == "\t")
            return false;

        // Control characters other than tab arrive as key events; inserting
        // them literally would put unprintable bytes in the document.
        foreach (char c in input.Text)
        {
            if (char.IsControl(c) && c != '\t')
                return false;
        }

        return InsertText(input.Text);
    }

    private bool OnComposition(UiInputEvent input)
    {
        if (IsReadOnly)
            return false;

        string text = input.Text ?? string.Empty;
        switch (input.CompositionState)
        {
            case TextCompositionState.Started:
            case TextCompositionState.Updated:
                // Composition text replaces the previous composition, not the
                // selection: an IME updates in place as the user cycles
                // candidates.
                int start = HasComposition ? CompositionStart : Selection.Start;
                int length = HasComposition ? CompositionEnd - CompositionStart : Selection.Length;
                if (!Replace(start, length, text, "composition"))
                    return false;
                SetComposition(start, start + text.Length);
                return true;

            case TextCompositionState.Committed:
                int commitStart = HasComposition ? CompositionStart : Selection.Start;
                int commitLength = HasComposition ? CompositionEnd - CompositionStart : Selection.Length;
                bool applied = Replace(commitStart, commitLength, text, "composition-commit");
                ClearComposition();
                return applied;

            case TextCompositionState.Cancelled:
                if (HasComposition)
                    Replace(CompositionStart, CompositionEnd - CompositionStart, string.Empty, "composition-cancel");
                ClearComposition();
                return true;

            default:
                return false;
        }
    }

    private bool Copy()
    {
        string selected = GetSelectedText();
        if (selected.Length == 0 || Session?.Host is not IUiClipboardHost clipboard)
            return false;
        clipboard.SetText(selected);
        return true;
    }

    private bool Cut()
    {
        if (IsReadOnly || Selection.IsEmpty)
            return false;
        return Copy() && InsertText(string.Empty);
    }

    private bool Paste()
    {
        if (IsReadOnly ||
            Session?.Host is not IUiClipboardHost clipboard ||
            !clipboard.TryGetText(out string text) ||
            text.Length == 0)
        {
            return false;
        }

        return InsertText(text);
    }
}
