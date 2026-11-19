using System;
using System.Collections.Generic;
using System.Linq;
using Broiler.Documents.FormatCodes;
using Broiler.Documents.Model;
using Broiler.Graphics;
using Broiler.Graphics.Color;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.UI.CodeEditor;
using Broiler.UI.CodeEditor.Standard;
using Broiler.UI.FormatCodeView;
using Broiler.UI.FormatCodeView.Standard;
using Broiler.UI.RichEdit;
using Broiler.UI.RichEdit.Standard;
using Broiler.UI.Standard;

namespace Broiler.UI.Standard.Tests;

public sealed class ExtendedStandardThemeAndFocusTests
{
    private static readonly BColor TranslucentTrack = BColor.FromArgb(0x33, 0x94, 0xA3, 0xB8);
    private static readonly BColor TranslucentThumb = BColor.FromArgb(0xAA, 0x7D, 0x8D, 0xA3);
    private static readonly BRect ControlBounds = new(0, 0, 220, 120);

    private static readonly StandardThemeTokens SystemPalette = StandardThemeTokens.HighContrastDark with
    {
        Name = "HighContrastSystem",
        Surface = BColor.FromArgb(0xFF, 0x20, 0x20, 0x20),
        SurfaceAlt = BColor.FromArgb(0xFF, 0x20, 0x20, 0x20),
        SurfaceDisabled = BColor.FromArgb(0xFF, 0x20, 0x20, 0x20),
        Border = BColor.White,
        BorderStrong = BColor.White,
        Text = BColor.White,
        TextMuted = BColor.White,
        AccentSoft = BColor.FromArgb(0xFF, 0x1A, 0xEB, 0xFF),
        SelectionText = BColor.Black,
    };

    public static TheoryData<string> Controls => new() { "rich edit", "format code view", "code editor" };
    public static TheoryData<string> TranslucentControls => new() { "rich edit", "format code view" };

    [Fact]
    public void Extended_Controls_Default_To_Focusable_True_And_TabStop_True()
    {
        using var richEdit = new TestRichEdit();
        using var codeEditor = new TestCodeEditor();
        using var formatCode = new TestFormatCodeView();

        Assert.True(richEdit.Focusable);
        Assert.True(richEdit.IsTabStop);
        Assert.True(codeEditor.Focusable);
        Assert.True(codeEditor.IsTabStop);
        Assert.True(formatCode.Focusable);
        Assert.True(formatCode.IsTabStop);
    }

    [Theory]
    [MemberData(nameof(Controls))]
    public void Every_Scrollbar_Draws_The_High_Contrast_Roles(string control)
    {
        foreach (StandardThemeTokens theme in new[]
        {
            StandardThemeTokens.HighContrastLight,
            StandardThemeTokens.HighContrastDark,
            StandardThemeTokens.HighContrastLight.WithTextScale(2),
        })
        {
            (BColor track, BColor thumb) = RenderBar(control, theme);
            Assert.Equal(theme.ScrollbarTrack, track);
            Assert.Equal(theme.ScrollbarThumb, thumb);
            Assert.True(StandardContrast.Ratio(thumb, track) >= StandardContrast.AaLargeOrUi, $"{control} in {theme.Name}");
        }
    }

    [Theory]
    [MemberData(nameof(Controls))]
    public void Light_And_Dark_Draw_Every_Scrollbar_As_Before(string control)
    {
        foreach (StandardThemeTokens preset in new[] { StandardThemeTokens.Light, StandardThemeTokens.Dark, StandardThemeTokens.Dark.WithTextScale(2) })
        {
            (BColor Track, BColor Thumb) expected = HasTranslucentBars(control)
                ? (TranslucentTrack, TranslucentThumb)
                : (preset.SurfaceDisabled, preset.BorderStrong);

            Assert.Equal(expected, RenderBar(control, preset));
        }
    }

    [Theory]
    [MemberData(nameof(TranslucentControls))]
    public void A_Bar_Color_The_Application_Set_Outlives_A_Theme_Change(string control)
    {
        BColor thumb = BColor.FromArgb(0xFF, 0x6A, 0x1B, 0x9A);
        UiElement element = Create(control);
        var themed = (IStandardThemedControl)element;
        SetScrollbarThumb(element, thumb);

        themed.ApplyTheme(StandardThemeTokens.Light);
        themed.ApplyTheme(StandardThemeTokens.HighContrastDark);
        Assert.Equal((StandardThemeTokens.HighContrastDark.ScrollbarTrack, thumb), VerticalBar(Render(element), control));

        themed.ApplyTheme(StandardThemeTokens.Dark);
        Assert.Equal((TranslucentTrack, thumb), VerticalBar(Render(element), control));
    }

    [Fact]
    public void A_Code_Palette_Distinguishes_Without_Color_When_The_Theme_Says_It_Is_High_Contrast()
    {
        Assert.False(StandardCodeEditorPalette.FromTokens(StandardThemeTokens.Light).DistinguishWithoutColor);
        Assert.True(StandardCodeEditorPalette.FromTokens(StandardThemeTokens.Light with { IsHighContrast = true }).DistinguishWithoutColor);
        Assert.True(StandardCodeEditorPalette.FromTokens(StandardThemeTokens.HighContrastLight).DistinguishWithoutColor);
    }

    [Fact]
    public void Selected_Code_Is_Drawn_In_The_Selection_Text_Color_While_The_Editor_Has_Focus()
    {
        var editor = new StandardCodeEditor { Document = new SingleLineDocument("let value = 1;"), HasFocus = true };
        editor.ApplyTheme(SystemPalette);
        editor.Selection = new CodeSelection(4, 9);

        BRenderList list = Render(editor, new BSize(400, 28));

        Assert.Equal(SystemPalette.SelectionText, editor.Palette.SelectionForeground);
        Assert.Equal(SystemPalette.Text, TextColor(list, "let "));
        Assert.Equal(SystemPalette.SelectionText, TextColor(list, "value"));
        Assert.Equal(SystemPalette.Text, TextColor(list, " = 1;"));

        BRect fill = Assert.Single(list.Commands.OfType<BRenderCommand.FillRect>(), command => command.Color == SystemPalette.AccentSoft).Rect;
        Assert.Equal(fill.Left, Assert.Single(list.Commands.OfType<BRenderCommand.DrawText>(), command => command.Text.Text == "value").Origin.X, 6);

        editor.HasFocus = false;
        Assert.Equal(SystemPalette.Text, TextColor(Render(editor, new BSize(400, 28)), "let value = 1;"));
    }

    [Fact]
    public void A_Preset_Draws_Selected_Code_In_Its_Classification_Colors()
    {
        var editor = new StandardCodeEditor { Document = new SingleLineDocument("let value = 1;"), HasFocus = true };
        editor.ApplyTheme(StandardThemeTokens.Dark);
        editor.Selection = new CodeSelection(4, 9);

        BRenderList list = Render(editor, new BSize(400, 28));

        Assert.Null(editor.Palette.SelectionForeground);
        Assert.Equal(StandardThemeTokens.Dark.Text, TextColor(list, "let value = 1;"));
    }

    [Fact]
    public void A_Matching_Bracket_Is_Marked_With_The_State_Fill()
    {
        StandardThemeTokens distinctStates = StandardThemeTokens.Light with
        {
            StateFill = BColor.FromArgb(0xFF, 0x11, 0x22, 0x33),
            AccentSoft = BColor.FromArgb(0xFF, 0x44, 0x55, 0x66),
        };
        Assert.Equal(distinctStates.StateFill, StandardCodeEditorPalette.FromTokens(distinctStates).BracketMatch);
        foreach (StandardThemeTokens preset in new[] { StandardThemeTokens.Light, StandardThemeTokens.Dark, StandardThemeTokens.HighContrastLight, StandardThemeTokens.HighContrastDark })
            Assert.Equal(preset.AccentSoft, StandardCodeEditorPalette.FromTokens(preset).BracketMatch);
    }

    private static bool HasTranslucentBars(string control) => control is "rich edit" or "format code view";

    private static void SetScrollbarThumb(UiElement element, BColor thumb)
    {
        switch (element)
        {
            case StandardRichEdit edit:
                edit.ScrollbarThumb = thumb;
                break;
            case StandardFormatCodeView view:
                view.ScrollbarThumb = thumb;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(element), element, null);
        }
    }

    private static (BColor Track, BColor Thumb) RenderBar(string control, StandardThemeTokens theme)
    {
        UiElement element = Create(control);
        ((IStandardThemedControl)element).ApplyTheme(theme);
        return VerticalBar(Render(element), control);
    }

    private static UiElement Create(string control)
    {
        string lines = string.Join('\n', Enumerable.Range(0, 60).Select(line => $"line {line}"));
        return control switch
        {
            "rich edit" => CreateRichEdit(lines),
            "format code view" => new StandardFormatCodeView { Projection = FormatCodeProjector.Project(RichTextDocument.FromPlainText(lines)) },
            "code editor" => new StandardCodeEditor { Document = new LinesDocument(60) },
            _ => throw new ArgumentOutOfRangeException(nameof(control), control, null),
        };
    }

    private static StandardRichEdit CreateRichEdit(string lines)
    {
        var edit = new StandardRichEdit();
        edit.SetPlainText(lines);
        return edit;
    }

    private static BRenderList Render(UiElement element)
    {
        using UiSession session = new StandardUiSessionBuilder().WithDispatcher(new ImmediateUiDispatcher()).Build(new TestHost(new BSize(400, 300)));
        var root = new FixedRoot((element, ControlBounds));
        session.AddRoot(root);
        session.RenderFrame();
        BRenderList list = session.RenderFrame();
        session.RemoveRoot(root);
        root.Release();
        return list;
    }

    private static BRenderList Render(UiElement element, BSize size)
    {
        using UiSession session = new StandardUiSessionBuilder().WithDispatcher(new ImmediateUiDispatcher()).Build(new TestHost(size));
        var root = new FixedRoot((element, new BRect(0, 0, size.Width, 28)));
        session.AddRoot(root);
        BRenderList list = session.RenderFrame();
        session.RemoveRoot(root);
        root.Release();
        return list;
    }

    private static BColor TextColor(BRenderList list, string text) =>
        Assert.Single(list.Commands.OfType<BRenderCommand.DrawText>(), command => command.Text.Text == text).Text.Color;

    private static (BColor Track, BColor Thumb) VerticalBar(BRenderList list, string control)
    {
        BRenderCommand.FillRoundedRect[] bar = list.Commands.OfType<BRenderCommand.FillRoundedRect>()
            .Where(command => command.Rect.Width == 12 && command.Rect.Height > command.Rect.Width &&
                command.Rect.Right <= ControlBounds.Right && command.Rect.Left >= ControlBounds.Right - 20 &&
                command.Rect.Top >= ControlBounds.Top && command.Rect.Bottom <= ControlBounds.Bottom)
            .ToArray();
        Assert.True(bar.Length == 2, $"{control}: expected a track and a thumb, found {bar.Length} bar fills.");
        Assert.True(bar[1].Rect.Height < bar[0].Rect.Height, $"{control}: the thumb is shorter than its track.");
        return (bar[0].Color, bar[1].Color);
    }

    private sealed class TestRichEdit : UiRichEdit { }
    private sealed class TestCodeEditor : UiCodeEditor { }
    private sealed class TestFormatCodeView : UiFormatCodeView { }

    private sealed class LinesDocument(int count) : ICodeDocument
    {
        public ICodeTextSnapshot Snapshot { get; } = new LinesSnapshot(count);
        public bool IsReadOnly => true;
        public string LineEnding => "\n";
        public bool CanUndo => false;
        public bool CanRedo => false;
        public event Action<ICodeTextSnapshot>? SnapshotChanged { add { } remove { } }
        public CodeEditOutcome Submit(CodeEditIntent intent) => new(false, Snapshot, CodeEditRejection.ReadOnly);
        public bool Undo() => false;
        public bool Redo() => false;
        public void BreakUndoGroup() { }
    }

    private sealed class LinesSnapshot(int count) : ICodeTextSnapshot
    {
        private const int Stride = 8;
        private readonly string _text = string.Join('\n', Enumerable.Range(0, count).Select(line => $"line {line:00}"));
        public int Version => 1;
        public int Length => _text.Length;
        public int LineCount => count;
        public int GetLineStart(int line) => line * Stride;
        public int GetLineLength(int line) => Stride - 1;
        public int GetLineFromPosition(int position) => Math.Min(count - 1, position / Stride);
        public string GetText(int start, int length) => _text.Substring(start, length);
        public void CopyTo(int start, int length, Span<char> destination) => _text.AsSpan(start, length).CopyTo(destination);
        public int GetNextCaretPosition(int position) => Math.Min(_text.Length, position + 1);
        public int GetPreviousCaretPosition(int position) => Math.Max(0, position - 1);
    }

    private sealed class SingleLineDocument(string text) : ICodeDocument
    {
        public ICodeTextSnapshot Snapshot { get; } = new SingleLineSnapshot(text);
        public bool IsReadOnly => true;
        public string LineEnding => "\n";
        public bool CanUndo => false;
        public bool CanRedo => false;
        public event Action<ICodeTextSnapshot>? SnapshotChanged { add { } remove { } }
        public CodeEditOutcome Submit(CodeEditIntent intent) => new(false, Snapshot, CodeEditRejection.ReadOnly);
        public bool Undo() => false;
        public bool Redo() => false;
        public void BreakUndoGroup() { }
    }

    private sealed class SingleLineSnapshot(string text) : ICodeTextSnapshot
    {
        public int Version => 1;
        public int Length => text.Length;
        public int LineCount => 1;
        public int GetLineStart(int line) => 0;
        public int GetLineLength(int line) => text.Length;
        public int GetLineFromPosition(int position) => 0;
        public string GetText(int start, int length) => text.Substring(start, length);
        public void CopyTo(int start, int length, Span<char> destination) => text.AsSpan(start, length).CopyTo(destination);
        public int GetNextCaretPosition(int position) => Math.Min(text.Length, position + 1);
        public int GetPreviousCaretPosition(int position) => Math.Max(0, position - 1);
    }

    private sealed class FixedRoot : UiElement
    {
        private readonly (UiElement Child, BRect Rect)[] _children;
        public FixedRoot(params (UiElement Child, BRect Rect)[] children)
        {
            _children = children;
            foreach ((UiElement child, _) in children)
                AddChild(child);
        }
        public void Release()
        {
            foreach ((UiElement child, _) in _children)
                RemoveChild(child);
        }
        protected override BSize MeasureCore(BSize availableSize)
        {
            foreach ((UiElement child, BRect rect) in _children)
                child.Measure(new BSize(rect.Width, rect.Height));
            return availableSize;
        }
        protected override void ArrangeCore(BRect finalRect)
        {
            foreach ((UiElement child, BRect rect) in _children)
                child.Arrange(rect);
        }
    }

    private sealed class TestHost(BSize viewportSize) : IUiHost
    {
        public BSize ViewportSize => viewportSize;
        public double Scale => 1.0;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { }
        public void Present(BRenderList renderList) { }
    }
}
