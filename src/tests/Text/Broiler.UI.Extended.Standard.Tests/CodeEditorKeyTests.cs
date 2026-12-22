using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Input;
using Broiler.Input.Keyboard;
using Broiler.Input.Text;
using Broiler.UI.CodeEditor;
using Broiler.UI.CodeEditor.Standard;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// Hosts name and number the same key differently, and the code editor has to know it from all of them. The
/// names and codes here are the ones the hosts really send.
/// </summary>
/// <remarks>
/// The editor's state is written as its text with "/" for a line break and the selection in brackets. Every test
/// starts from "one/t[]wo/three".
/// </remarks>
[Collection(GlobalThemeCollection.Name)]
public sealed class CodeEditorKeyTests
{
    private const string Start = "one/t[]wo/three";

    private static readonly string[] Hosts =
    [
        "Broiler.Input.Keyboard.Windows", "StandardLegacyGraphicsInputAdapter", "Broiler.Hosting.Linux",
        "Broiler.Input.Keyboard.Linux", "Broiler.Code on Linux", "Broiler.Hosting.Android", "a browser",
    ];

    // What Windows, Linux and Android number the key.
    private static readonly Dictionary<string, (int Windows, int Linux, int Android)> Codes = new()
    {
        ["Left"] = (37, 105, 21), ["Right"] = (39, 106, 22), ["Up"] = (38, 103, 19), ["Down"] = (40, 108, 20),
        ["Home"] = (36, 102, 122), ["End"] = (35, 107, 123), ["PageUp"] = (33, 104, 92), ["PageDown"] = (34, 109, 93),
        ["Backspace"] = (8, 14, 67), ["Delete"] = (46, 111, 112), ["Enter"] = (13, 28, 66), ["Tab"] = (9, 15, 61),
        ["A"] = (65, 30, 29), ["C"] = (67, 46, 31), ["V"] = (86, 47, 50), ["X"] = (88, 45, 52), ["Y"] = (89, 21, 53), ["Z"] = (90, 44, 54),
    };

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
        foreach (string host in Hosts)
        {
            using UiSession session = Open(out StandardCodeEditor editor);
            foreach (string press in presses.Split(' '))
            {
                string[] parts = press.Split('+');
                KeyboardModifierState modifiers = (parts.Contains("Ctrl") ? KeyboardModifierState.Control : KeyboardModifierState.None) |
                    (parts.Contains("Shift") ? KeyboardModifierState.Shift : KeyboardModifierState.None);
                (string name, int code) = Sent(host, parts[^1], modifiers);
                Assert.True(Press(editor, name, code, modifiers), $"{host}: {press} was not taken.");
            }

            Assert.Equal($"{host}: {expected}", $"{host}: {State(editor)}");
        }
    }

    [Theory]
    [InlineData("Quote", 40)] // Linux; 40 is the down arrow on Windows
    [InlineData("Semicolon", 39)] // Linux; the right arrow
    [InlineData("Equal", 13)] // Linux; Enter
    [InlineData("C", 46)] // Linux, as Broiler.Code names it; Delete
    [InlineData("7", 8)] // the same; Backspace
    [InlineData("KeyL", 40)] // Android; the down arrow
    [InlineData("KeyR", 46)] // Android; Delete
    [InlineData("Digit1", 8)] // Android; Backspace
    public void A_Key_Is_Not_Taken_For_The_One_That_Has_Its_Code_On_Windows(string name, int code)
    {
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.False(Press(editor, name, code));
        Assert.Equal(Start, State(editor));
    }

    [Fact]
    public void A_Shortcut_Works_Where_The_Key_Types_Another_Alphabet()
    {
        // A browser names a key after the character it types: the C key of a Russian keyboard is a Cyrillic letter.
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.True(Press(editor, "\u0444", 65, KeyboardModifierState.Control));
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

        Assert.False(Press(editor, name, code, KeyboardModifierState.Control | KeyboardModifierState.Alt));
        Assert.True(Type(editor, "\u0105"));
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

        Assert.True(Press(editor, "Tab", 9, modifiers));
        Assert.False(Type(editor, "\t"));

        editor.Selection = CodeSelection.Caret(editor.Snapshot.GetLineStart(1) + editor.Snapshot.GetLineLength(1) - 2);
        Assert.Equal(expected, State(editor));
    }

    [Theory]
    [InlineData(KeyboardModifierState.Control)]
    [InlineData(KeyboardModifierState.Alt)]
    public void Tab_With_Ctrl_Or_Alt_Is_Left_To_The_Application(KeyboardModifierState modifiers)
    {
        using UiSession session = Open(out StandardCodeEditor editor);

        Assert.False(Press(editor, "Tab", 9, modifiers));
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

    /// <summary>The name and the code that a host sends for a key.</summary>
    private static (string Name, int Code) Sent(string host, string key, KeyboardModifierState modifiers)
    {
        (int windows, int linux, int android) = Codes[key];
        string full = key.Length == 1 ? "Key" + key : key is "Left" or "Right" or "Up" or "Down" ? "Arrow" + key : key;
        return host switch
        {
            "Broiler.Input.Keyboard.Windows" => (full, windows),
            "StandardLegacyGraphicsInputAdapter" => ($"VirtualKey:{windows}", windows),
            "Broiler.Hosting.Linux" => (key, windows),
            "Broiler.Input.Keyboard.Linux" => (full, linux),
            "Broiler.Code on Linux" => (key.Length == 1 ? key : full, linux),
            "Broiler.Hosting.Android" => (full, android),
            "a browser" => (key.Length == 1 && !modifiers.HasFlag(KeyboardModifierState.Shift) ? key.ToLowerInvariant() : key, windows),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
    }

    private static bool Press(StandardCodeEditor editor, string name, int code, KeyboardModifierState modifiers = KeyboardModifierState.None) =>
        editor.DispatchInput(UiInputEvent.FromKeyboardKey(new KeyboardKeyEvent(
            Header(), KeyboardKey.FromName(name), KeyboardKeyTransition.Down, modifiers, code, 0, 1, false, false, Source: InputEventSource.Synthetic)));

    private static bool Type(StandardCodeEditor editor, string text) =>
        editor.DispatchInput(UiInputEvent.FromTextInput(new TextInputEvent(Header(), text, InputEventSource.Synthetic)));

    private static InputEventHeader Header() =>
        new(InputDeviceId.FromOpaqueValue("keyboard"), new InputTimestamp(1, TimeSpan.TicksPerSecond, "code-editor"), 1);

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
