using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.UI.CodeEditor;
using Broiler.UI.CodeEditor.Standard;

namespace Broiler.UI.Standard.Tests;

/// <summary>Whoever moves the caret or edits the text sees the line with the caret, and all of it.</summary>
[Collection(GlobalThemeCollection.Name)]
public sealed class CodeEditorCaretInViewTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(90)] // Wider than the editor, which has a scrollbar along its bottom edge then.
    public void The_Line_With_The_Caret_Is_Neither_Cut_Off_Nor_Covered(int lineLength)
    {
        using UiSession session = Open(lineLength, out StandardCodeEditor editor);

        string presses = string.Concat(Enumerable.Repeat("Down ", 20)) + "PageDown PageDown Up PageUp Ctrl+End Up Ctrl+Home PageDown " +
            string.Concat(Enumerable.Repeat("Enter ", 9)) + "Tab Shift+Tab Backspace Ctrl+V Ctrl+Z Ctrl+Y Delete";
        foreach (string press in presses.Split(' '))
        {
            Assert.True(editor.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], press)), press);
            session.RenderFrame();
            Assert.True(IsCaretInView(editor), $"after {press} the caret is at {editor.GetCaretRect()}, but the text is shown in {editor.ContentBounds}");
        }
    }

    [Theory]
    [InlineData("x", true)]
    [InlineData("Enter", true)]
    [InlineData("Backspace", true)]
    [InlineData("Tab", true)]
    [InlineData("Shift+Tab", true)]
    [InlineData("Ctrl+X", true)]
    [InlineData("Ctrl+V", true)]
    [InlineData("Ctrl+Z", true)]
    [InlineData("Ctrl+C", false)]
    [InlineData("Ctrl+A", false)]
    public void An_Edit_Scrolls_Back_To_The_Caret_But_Copying_And_Selecting_Do_Not(string press, bool isEdit)
    {
        using UiSession session = Open(5, out StandardCodeEditor editor);
        editor.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], "End"));
        editor.DispatchInput(HostKeys.Text("y"));
        editor.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], "Shift+Left"));
        editor.Viewport = editor.Viewport with { FirstVisibleLine = 40 };

        Assert.True(editor.DispatchInput(press.Length == 1 ? HostKeys.Text(press) : HostKeys.Press(HostKeys.Hosts[0], press)));
        session.RenderFrame();

        if (isEdit)
            Assert.True(IsCaretInView(editor));
        else
            Assert.Equal(40, editor.Viewport.FirstVisibleLine);
    }

    private static UiSession Open(int lineLength, out StandardCodeEditor editor)
    {
        string text = string.Join('\n', Enumerable.Repeat("    " + new string('x', lineLength), 60));
        editor = new StandardCodeEditor { Document = new EditableCodeDocument(text) };
        UiSession session = new StandardUiSessionBuilder().Build(new Host());
        session.AddRoot(editor);
        // The editor learns how wide its lines are while it draws them.
        session.RenderFrame();
        session.RenderFrame();
        Assert.Equal(lineLength == 90, editor.HasHorizontalScrollbar);
        return session;
    }

    private static bool IsCaretInView(StandardCodeEditor editor) =>
        editor.GetCaretRect().Top >= editor.ContentBounds.Top && editor.GetCaretRect().Bottom <= editor.ContentBounds.Bottom;

    private sealed class Host : IUiHost, IUiClipboardHost
    {
        // No multiple of the height of a line.
        public BSize ViewportSize => new(400, 160);
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { }
        public void Present(BRenderList renderList) { }
        public void SetText(string text) { }

        public bool TryGetText(out string text)
        {
            text = "pasted";
            return true;
        }
    }
}
