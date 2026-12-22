using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Input.Keyboard;
using Broiler.UI.CodeEditor;
using Broiler.UI.CodeEditor.Standard;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// The code editor knows its keys however a host names and numbers them, see <see cref="HostKeys"/>.
/// </summary>
/// <remarks>
/// The editor's state is written as its text with "/" for a line break and the selection in brackets. Every test
/// starts from "one/t[]wo/three".
/// </remarks>
[Collection(GlobalThemeCollection.Name)]
public sealed class CodeEditorKeyTests
{
    private const string Start = "one/t[]wo/three";

    [Theory]
    [InlineData("Left", "one/[]two/three")]
    [InlineData("Right", "one/tw[]o/three")]
    [InlineData("Up", "o[]ne/two/three")]
    [InlineData("Down", "one/two/t[]hree")]
    [InlineData("Home", "one/[]two/three")]
    [InlineData("End", "one/two[]/three")]
    [InlineData("PageUp", "[]one/two/three")]
    [InlineData("PageDown", "one/two/three[]")]
    [InlineData("Shift+Down", "one/t[wo/t]hree")]
    [InlineData("Ctrl+End", "one/two/three[]")]
    [InlineData("Backspace", "one/[]wo/three")]
    [InlineData("Delete", "one/t[]o/three")]
    [InlineData("Enter", "one/t/[]wo/three")]
    [InlineData("Tab", "one/t    []wo/three")]
    [InlineData("Home Tab Shift+Tab", "one/[]two/three")]
    [InlineData("Ctrl+A", "[one/two/three]")]
    [InlineData("Ctrl+V", "one/tpasted[]wo/three")]
    [InlineData("Shift+End Ctrl+C End Ctrl+V", "one/twowo[]/three")]
    [InlineData("Shift+End Ctrl+X Home Ctrl+V", "one/wo[]t/three")]
    [InlineData("Delete Ctrl+Z", "one/t[]wo/three")]
    [InlineData("Delete Ctrl+Z Ctrl+Y", "one/t[]o/three")]
    [InlineData("Delete Ctrl+Z Ctrl+Shift+Z", "one/t[]o/three")]
    public void A_Key_Does_The_Same_On_Every_Host(string presses, string expected)
    {
        foreach (string host in HostKeys.Hosts)
        {
            using UiSession session = Open(out StandardCodeEditor editor);
            foreach (string press in presses.Split(' '))
                Assert.True(editor.DispatchInput(HostKeys.Press(host, press)), $"{host}: {press} was not taken.");

            Assert.Equal($"{host}: {expected}", $"{host}: {State(editor)}");
        }
    }

    [Theory]
    [MemberData(nameof(HostKeys.SharedCodes), MemberType = typeof(HostKeys))]
    public void A_Key_Is_Not_Taken_For_The_One_That_Has_Its_Code_On_Windows(string name, int code)
    {
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.False(editor.DispatchInput(HostKeys.Key(name, code)));
        Assert.Equal(Start, State(editor));
    }

    [Fact]
    public void A_Shortcut_Works_Where_The_Key_Types_Another_Alphabet()
    {
        // A browser names a key after the character it types, and the A key of a Russian keyboard types a Cyrillic letter.
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.True(editor.DispatchInput(HostKeys.Key("\u0444", 65, KeyboardModifierState.Control)));
        Assert.Equal("[one/two/three]", State(editor));
    }

    [Theory]
    [InlineData("KeyA", 65)]
    [InlineData("VirtualKey:65", 65)]
    [InlineData("\u0105", 65)]
    public void AltGr_Types_A_Character_And_Runs_No_Shortcut(string name, int code)
    {
        // Windows reports AltGr as Ctrl+Alt. On a Polish keyboard AltGr+A is an a with an ogonek.
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.False(editor.DispatchInput(HostKeys.Key(name, code, KeyboardModifierState.Control | KeyboardModifierState.Alt)));
        Assert.True(editor.DispatchInput(HostKeys.Text("\u0105")));
        Assert.Equal("one/t\u0105[]wo/three", State(editor));
    }

    [Theory]
    [InlineData(KeyboardModifierState.None, "    one/    t[]wo/three")]
    [InlineData(KeyboardModifierState.Shift, "one/t[]wo/three")]
    public void A_Tab_That_Arrives_As_A_Key_And_Again_As_Text_Counts_Once(KeyboardModifierState modifiers, string expected)
    {
        // Windows and Android send it twice, with Shift too.
        using UiSession session = Open(out StandardCodeEditor editor, modifiers == KeyboardModifierState.Shift ? "    one\n    two\nthree" : "one\ntwo\nthree");
        editor.Selection = new CodeSelection(0, editor.Snapshot.GetLineStart(1) + editor.Snapshot.GetLineLength(1) - 2);

        Assert.True(editor.DispatchInput(HostKeys.Key("Tab", 9, modifiers)));
        Assert.False(editor.DispatchInput(HostKeys.Text("\t")));

        editor.Selection = CodeSelection.Caret(editor.Snapshot.GetLineStart(1) + editor.Snapshot.GetLineLength(1) - 2);
        Assert.Equal(expected, State(editor));
    }

    [Theory]
    [InlineData(KeyboardModifierState.Control)]
    [InlineData(KeyboardModifierState.Alt)]
    public void Tab_With_Ctrl_Or_Alt_Is_Left_To_The_Application(KeyboardModifierState modifiers)
    {
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.False(editor.DispatchInput(HostKeys.Key("Tab", 9, modifiers)));
        Assert.Equal(Start, State(editor));
    }

    private static UiSession Open(out StandardCodeEditor editor, string text = "one\ntwo\nthree")
    {
        editor = new StandardCodeEditor { Document = new EditableDocument(text) };
        UiSession session = new StandardUiSessionBuilder().Build(new Host());
        session.AddRoot(editor);
        session.RenderFrame();
        editor.Selection = CodeSelection.Caret(5);
        return session;
    }

    private static string State(StandardCodeEditor editor)
    {
        CodeSelection selection = editor.Selection;
        return editor.Snapshot.GetText(0, editor.Snapshot.Length)
            .Insert(selection.Start + selection.Length, "]").Insert(selection.Start, "[").Replace('\n', '/');
    }

    private sealed class EditableDocument(string text) : ICodeDocument
    {
        private readonly Stack<string> _undo = new();
        private readonly Stack<string> _redo = new();
        private TextSnapshot _snapshot = new(text, 1);

        public event Action<ICodeTextSnapshot>? SnapshotChanged;

        public ICodeTextSnapshot Snapshot => _snapshot;
        public bool IsReadOnly => false;
        public string LineEnding => "\n";
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public CodeEditOutcome Submit(CodeEditIntent intent)
        {
            _undo.Push(_snapshot.Text);
            _redo.Clear();
            Show(_snapshot.Text.Remove(intent.Start, intent.Length).Insert(intent.Start, intent.Text));
            return new CodeEditOutcome(true, _snapshot, CodeEditRejection.None);
        }

        public bool Undo() => Restore(_undo, _redo);
        public bool Redo() => Restore(_redo, _undo);
        public void BreakUndoGroup() { }

        private bool Restore(Stack<string> from, Stack<string> to)
        {
            if (!from.TryPop(out string? earlier))
                return false;

            to.Push(_snapshot.Text);
            Show(earlier);
            return true;
        }

        private void Show(string changed)
        {
            _snapshot = new TextSnapshot(changed, _snapshot.Version + 1);
            SnapshotChanged?.Invoke(_snapshot);
        }
    }

    private sealed class TextSnapshot(string text, int version) : ICodeTextSnapshot
    {
        public string Text => text;
        public int Version => version;
        public int Length => text.Length;
        public int LineCount => text.Count(static character => character == '\n') + 1;
        public int GetLineStart(int line) => line == 0 ? 0 : text.Split('\n').Take(line).Sum(static part => part.Length + 1);
        public int GetLineLength(int line) => text.Split('\n')[line].Length;
        public int GetLineFromPosition(int position) => text.AsSpan(0, position).Count('\n');
        public string GetText(int start, int length) => text.Substring(start, length);
        public void CopyTo(int start, int length, Span<char> destination) => text.AsSpan(start, length).CopyTo(destination);
        public int GetNextCaretPosition(int position) => Math.Min(text.Length, position + 1);
        public int GetPreviousCaretPosition(int position) => Math.Max(0, position - 1);
    }

    private sealed class Host : IUiHost, IUiClipboardHost
    {
        private string _clipboard = "pasted";

        public BSize ViewportSize => new(400, 200);
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { }
        public void Present(BRenderList renderList) { }
        public void SetText(string text) => _clipboard = text;

        public bool TryGetText(out string text)
        {
            text = _clipboard;
            return true;
        }
    }
}
