using Broiler.Documents.FormatCodes;
using Broiler.Documents.Model;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Input.Keyboard;
using Broiler.UI.FormatCodeView.Standard;
using Broiler.UI.RichEdit.Standard;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// The rich edit and the format code view know their keys however a host names and numbers them, see
/// <see cref="HostKeys"/>. <see cref="CodeEditorKeyTests"/> does the same for the code editor.
/// </summary>
[Collection(GlobalThemeCollection.Name)]
public sealed class EditorKeyTests
{
    private const string Text = "one two\nthree four\nfive";

    // The menu that Shift+F10 opens takes the keys after it.
    private const string Presses =
        "Down Down Right End Up Home PageDown Left PageUp Ctrl+Right Shift+Down Ctrl+C Ctrl+End Ctrl+V Ctrl+Z Ctrl+Y Backspace Ctrl+Home Delete " +
        "Enter Tab Shift+Tab Space Ctrl+A Ctrl+B Ctrl+X Ctrl+Z Ctrl+F F3 Shift+F10 Down Enter Shift+F10 Escape Escape";

    [Theory]
    [InlineData("rich edit")]
    [InlineData("format code view")]
    public void A_Key_Does_The_Same_Whichever_Host_Sends_It(string control)
    {
        string[] expected = React(control, HostKeys.Hosts[0]);
        foreach (string host in HostKeys.Hosts.Skip(1))
            Assert.Equal(expected.Prepend(host), React(control, host).Prepend(host));
    }

    [Theory]
    [MemberData(nameof(HostKeys.SharedCodes), MemberType = typeof(HostKeys))]
    public void A_Typed_Character_Appears_And_Nothing_Else_Happens(string key, int code)
    {
        // A host sends the key first and then its character.
        using UiSession session = Open("rich edit", out UiElement editor);
        editor.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], "Right"));

        Assert.False(editor.DispatchInput(HostKeys.Key(key, code)));
        Assert.True(editor.DispatchInput(HostKeys.Text("x")));
        Assert.Equal(Text.Insert(1, "x"), ((StandardRichEdit)editor).GetPlainText());
    }

    [Theory]
    [MemberData(nameof(HostKeys.SharedCodes), MemberType = typeof(HostKeys))]
    public void The_Format_Code_View_Does_Not_Take_A_Key_For_The_One_That_Has_Its_Code_On_Windows(string key, int code)
    {
        using UiSession session = Open("format code view", out UiElement view);
        Assert.False(view.DispatchInput(HostKeys.Key(key, code)));
    }

    [Theory]
    [InlineData("rich edit", "VirtualKey:65", 65)] // A letter on a Polish keyboard
    [InlineData("rich edit", "KeyV", 86)] // An at sign on a Czech one
    [InlineData("rich edit", "VirtualKey:88", 88)]
    [InlineData("format code view", "VirtualKey:65", 65)]
    [InlineData("format code view", "KeyV", 86)]
    public void AltGr_Types_A_Character_And_Runs_No_Shortcut(string control, string key, int code)
    {
        // Windows reports AltGr as Ctrl+Alt.
        using UiSession session = Open(control, out UiElement editor);
        editor.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], "Shift+Right"));

        Assert.False(editor.DispatchInput(HostKeys.Key(key, code, KeyboardModifierState.Control | KeyboardModifierState.Alt)));
        if (editor is StandardRichEdit richEdit)
        {
            Assert.True(editor.DispatchInput(HostKeys.Text("\u0105")));
            Assert.Equal("\u0105" + Text[1..], richEdit.GetPlainText());
        }
    }

    private static UiSession Open(string control, out UiElement editor)
    {
        if (control == "rich edit")
        {
            var richEdit = new StandardRichEdit();
            richEdit.SetPlainText(Text);
            richEdit.Selection = RichTextRange.Caret(RichTextDocument.Start);
            editor = richEdit;
        }
        else
        {
            editor = new StandardFormatCodeView { Projection = FormatCodeProjector.Project(RichTextDocument.FromPlainText(Text)) };
        }

        UiSession session = new StandardUiSessionBuilder().Build(new Host());
        session.AddRoot(editor);
        session.RenderFrame();
        session.SetFocus(editor);
        return session;
    }

    /// <summary>Presses the keys one after the other. Tells for each whether it was taken and what the control looks like after it.</summary>
    private static string[] React(string control, string host)
    {
        using UiSession session = Open(control, out UiElement editor);
        return [.. Presses.Split(' ').Select(press =>
        {
            bool isTaken = editor.DispatchInput(HostKeys.Press(host, press));
            int picture = 0;
            foreach (BRenderCommand command in session.RenderFrame().Commands)
                picture = HashCode.Combine(picture, command);
            return $"{press}: {(isTaken ? "taken" : "left")}, picture {picture:x8}";
        })];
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
