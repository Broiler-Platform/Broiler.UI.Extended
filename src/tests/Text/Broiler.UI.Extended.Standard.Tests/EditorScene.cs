using Broiler.Documents.FormatCodes;
using Broiler.Documents.Model;
using Broiler.Graphics.Color;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.UI.CodeEditor;
using Broiler.UI.CodeEditor.Standard;
using Broiler.UI.FormatCodeView;
using Broiler.UI.FormatCodeView.Standard;
using Broiler.UI.RichEdit;
using Broiler.UI.RichEdit.Standard;

namespace Broiler.UI.Standard.Tests;

/// <summary>One editor in one state. Between them the scenes draw everything that a property of an editor changes.</summary>
internal sealed class EditorScene : IUiHost, IDisposable
{
    private static readonly Dictionary<string, (Func<UiElement> Create, Action<EditorScene>? Enter)> Scenes = new()
    {
        ["Rich edit"] = (() => CreateRichEdit(), null),
        ["Focused rich edit"] = (() => CreateRichEdit(), Focus),
        ["Disabled rich edit"] = (() => CreateRichEdit(), scene => ((UiRichEdit)scene.Editor).IsEnabled = false),
        ["Rich edit with its menu open"] = (() => CreateRichEdit(), OpenMenu),
        ["Rich edit as tall as its text"] = (() => CreateRichEdit(RichEditScrollPolicy.Never), null),
        ["Rich edit as tall as its text with room for a scrollbar"] = (() => CreateRichEdit(RichEditScrollPolicy.Never, opaqueScrollbars: true), null),
        ["Rich edit with a page"] = (CreatePage, null),
        ["Disabled rich edit with a page"] = (CreatePage, scene => ((UiRichEdit)scene.Editor).IsEnabled = false),
        ["Empty rich edit"] = (() => new StandardRichEdit { PlaceholderText = "Text" }, null),
        ["Format code view"] = (CreateFormatCodeView, null),
        ["Focused format code view"] = (CreateFormatCodeView, Focus),
        ["Disabled format code view"] = (CreateFormatCodeView, scene => ((UiFormatCodeView)scene.Editor).IsEnabled = false),
        ["Code editor"] = (CreateCodeEditor, null),
        ["Focused code editor"] = (CreateCodeEditor, scene => ((UiCodeEditor)scene.Editor).HasFocus = true),
    };

    private readonly UiSession _session;
    private UiInvalidationKind _asked;
    private BRenderCommand[] _frame = [];

    private EditorScene(UiElement editor, StandardThemeTokens? theme)
    {
        Editor = editor;
        _session = new StandardUiSessionBuilder().WithDispatcher(new ImmediateUiDispatcher()).Build(this);
        _session.AddRoot(new Page(editor));
        if (theme is not null)
            StandardThemeController.Apply(_session, theme);
        FrameFromScratch();
        if (editor is UiFormatCodeView view)
            view.SetSelection(3, 30);
    }

    public static TheoryData<string> Names => [.. Scenes.Keys];

    public UiElement Editor { get; }

    public BSize ViewportSize => new(400, 300);

    public double Scale => 1;

    public static EditorScene Show(string name, StandardThemeTokens? theme = null)
    {
        (Func<UiElement> create, Action<EditorScene>? enter) = Scenes[name];
        var scene = new EditorScene(create(), theme);
        enter?.Invoke(scene);
        scene.FrameFromScratch();
        return scene;
    }

    /// <summary>The frame a host shows next: the same one again, unless something asked for a repaint.</summary>
    public BRenderCommand[] NextFrame()
    {
        for (int frame = 0; _asked != UiInvalidationKind.None; frame++)
        {
            Assert.True(frame < 10, "The editor asks for one frame after the other.");
            _asked = UiInvalidationKind.None;
            _session.RenderFrame();
        }

        return _frame;
    }

    public BRenderCommand[] FrameFromScratch()
    {
        Editor.InvalidateMeasure();
        Editor.InvalidateRender();
        return NextFrame();
    }

    public BRenderList CreateRenderList(int capacity = 0) => new(capacity);

    // Hosts tell screen readers about a semantic change; it does not make them paint.
    public void Invalidate(UiInvalidation invalidation) => _asked |= invalidation.Kind & ~UiInvalidationKind.Semantic;

    public void Present(BRenderList renderList) => _frame = [.. renderList.Commands];

    public void Dispose() => _session.Dispose();

    private static void Focus(EditorScene scene)
    {
        scene._session.SetFocus(scene.Editor);
        Assert.Same(scene.Editor, scene._session.FocusedElement);
    }

    private static void OpenMenu(EditorScene scene)
    {
        var edit = (StandardRichEdit)scene.Editor;
        Assert.True(edit.OpenContextMenu(new BPoint(30, 20)));
        scene._session.DispatchInput(HostKeys.Press(HostKeys.Hosts[0], "Down"));
        Assert.True(edit.ContextMenuHighlightedIndex >= 0);
    }

    private static StandardRichEdit CreateRichEdit(RichEditScrollPolicy verticalScrollPolicy = RichEditScrollPolicy.Auto, bool opaqueScrollbars = false)
    {
        RichTextDocument document = CreateDocument();
        var edit = new StandardRichEdit
        {
            Document = document,
            Selection = new RichTextRange(document.PositionAt(0, 2), document.PositionAt(1, 3)),
            SecondarySelection = new RichTextRange(document.PositionAt(2, 1), document.PositionAt(2, 4)),
            VerticalScrollPolicy = verticalScrollPolicy,
        };
        if (opaqueScrollbars)
            edit.ScrollbarThumb = BColor.Black;
        return edit;
    }

    private static StandardRichEdit CreatePage()
    {
        StandardRichEdit edit = CreateRichEdit();
        edit.Document = edit.Document.WithPageGeometry(new PageGeometry(300, 500, 20, 20, 20, 20));
        return edit;
    }

    private static StandardFormatCodeView CreateFormatCodeView()
    {
        var options = new FormatCodeProjectionOptions
        {
            PendingStyle = new FormatCodePendingStyle(RichTextDocument.Start, InlineStyle.Default with { Italic = true }),
        };
        return new StandardFormatCodeView { Projection = FormatCodeProjector.Project(CreateDocument(), options) };
    }

    private static StandardCodeEditor CreateCodeEditor() => new()
    {
        Document = new EditableCodeDocument(string.Join('\n', Enumerable.Range(0, 40).Select(line => $"\tcall({line}, \"{new string('x', 80)}\");"))),
        Selection = new CodeSelection(2, 6),
    };

    /// <summary>
    /// Longer and wider than its editor, with something of everything: tabs, brackets, a hidden word, a list, pictures
    /// that this host cannot draw. The item is long enough to need another line when its indent or its tabs change.
    /// </summary>
    private static RichTextDocument CreateDocument()
    {
        var picture = new InlineImage(new byte[] { 1, 2, 3 }, "image/png", 30, 20);
        return RichTextDocument.FromParagraphs(
        [
            RichTextParagraph.Create("one\ttwo [three]", InlineStyle.Default),
            RichTextParagraph.Create("shown", InlineStyle.Default with { Bold = true }).InsertText(2, "hidden", InlineStyle.Default with { Hidden = true }),
            RichTextParagraph.Create(string.Join('\t', Enumerable.Repeat("an item", 60)), InlineStyle.Default, ParagraphStyle.Default with { ListKind = ListKind.Bullet, IndentLevel = 4 }),
            RichTextParagraph.Create(InlineImage.PlaceholderText, InlineStyle.Default with { Image = picture }),
            .. Enumerable.Range(0, 20).Select(line => RichTextParagraph.Plain($"Line {line} is wider than the editor, so that it wraps, or needs a scrollbar.")),
        ]).WithShapes([new DocumentShape(0, 200, 0, 40, 20, image: picture)]);
    }

    /// <summary>Gives the editor the height it asks for.</summary>
    private sealed class Page : UiElement
    {
        private readonly UiElement _editor;

        public Page(UiElement editor) => AddChild(_editor = editor);

        protected override BSize MeasureCore(BSize availableSize)
        {
            _editor.Measure(new BSize(availableSize.Width, double.PositiveInfinity));
            return availableSize;
        }

        protected override void ArrangeCore(BRect finalRect) =>
            _editor.Arrange(new BRect(10, 10, Math.Min(_editor.DesiredSize.Width, finalRect.Width - 20), _editor.DesiredSize.Height));
    }
}
