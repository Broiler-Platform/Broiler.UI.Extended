using Broiler.UI.CodeEditor;

namespace Broiler.UI.Standard.Tests;

/// <summary>A small text that a code editor can change, with undo and redo.</summary>
internal sealed class EditableCodeDocument(string text) : ICodeDocument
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
}
