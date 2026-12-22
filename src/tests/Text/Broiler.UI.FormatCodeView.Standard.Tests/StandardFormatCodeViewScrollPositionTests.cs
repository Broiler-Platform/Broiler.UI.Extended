using Broiler.Documents.FormatCodes;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;

namespace Broiler.UI.FormatCodeView.Standard.Tests;

/// <summary>Where the view is scrolled to when it gets its size after its selection, or another size than before.</summary>
public sealed class StandardFormatCodeViewScrollPositionTests
{
    private static readonly BSize Small = new(300, 160);
    private static readonly BSize Tall = new(300, 400);

    // Longer than the view, and wide enough to wrap.
    private static readonly FormatCodeProjection Projection =
        FormatCodeViewStandardHarness.Project(string.Join('\n', Enumerable.Range(0, 60).Select(line => $"Line {line} goes on and on")));

    public static TheoryData<FormatCodeViewWrapping, string> Places => new()
    {
        { FormatCodeViewWrapping.Wrap, "Line 0 " },
        { FormatCodeViewWrapping.Wrap, "Line 30 " },
        { FormatCodeViewWrapping.Wrap, "Line 59 goes on and on" },
        { FormatCodeViewWrapping.NoWrap, "Line 0 " },
        { FormatCodeViewWrapping.NoWrap, "Line 30 goes on and on" },
    };

    [Theory]
    [MemberData(nameof(Places))]
    public void A_Caret_Set_Before_The_View_Has_A_Size_Is_In_View_When_It_Is_Shown(FormatCodeViewWrapping wrapping, string place)
    {
        int caret = Projection.Text.IndexOf(place, StringComparison.Ordinal) + place.Length;
        using FormatCodeViewScene usual = Show(Small, wrapping);
        usual.View.SetSelection(caret, caret);

        using FormatCodeViewScene scene = Create(Small, wrapping);
        scene.View.SetSelection(caret, caret);

        Assert.Equal(Draw(usual), Draw(scene));
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void A_Caret_Set_While_The_View_Is_Hidden_Is_In_View_When_It_Is_Shown_Again(FormatCodeViewWrapping wrapping, string place)
    {
        int caret = Projection.Text.IndexOf(place, StringComparison.Ordinal) + place.Length;
        using FormatCodeViewScene usual = Show(Small, wrapping);
        usual.View.SetSelection(caret, caret);

        using FormatCodeViewScene scene = Show(Small, wrapping);
        scene.View.Visibility = UiVisibility.Collapsed;
        scene.Session.RenderFrame();
        scene.View.SetSelection(caret, caret);
        scene.View.Visibility = UiVisibility.Visible;

        Assert.Equal(Draw(usual), Draw(scene));
    }

    [Fact]
    public void The_Last_Page_Stays_Filled_When_The_View_Grows()
    {
        using FormatCodeViewScene usual = Show(Tall, FormatCodeViewWrapping.Wrap);
        usual.View.SetSelection(Projection.Text.Length, Projection.Text.Length);

        using FormatCodeViewScene scene = Show(Small, FormatCodeViewWrapping.Wrap);
        scene.View.SetSelection(Projection.Text.Length, Projection.Text.Length);
        scene.Session.RenderFrame();
        Resize(scene, Tall);

        Assert.True(scene.View.VerticalScrollOffset > 0);
        Assert.Equal(Draw(usual), Draw(scene));
    }

    [Fact]
    public void A_View_That_Grows_Until_Everything_Fits_Is_No_Longer_Scrolled()
    {
        using FormatCodeViewScene scene = Show(Small, FormatCodeViewWrapping.Wrap);
        scene.View.SetSelection(Projection.Text.Length, Projection.Text.Length);
        scene.Session.RenderFrame();

        Resize(scene, new BSize(300, 5000));
        scene.Session.RenderFrame();

        Assert.Equal(0, scene.View.VerticalScrollOffset);
    }

    private static FormatCodeViewScene Create(BSize size, FormatCodeViewWrapping wrapping)
    {
        FormatCodeViewScene scene = FormatCodeViewStandardHarness.Create(size, Projection);
        scene.View.Wrapping = wrapping;
        return scene;
    }

    private static FormatCodeViewScene Show(BSize size, FormatCodeViewWrapping wrapping)
    {
        FormatCodeViewScene scene = Create(size, wrapping);
        scene.Session.RenderFrame();
        return scene;
    }

    private static void Resize(FormatCodeViewScene scene, BSize size)
    {
        scene.Host.ViewportSize = size;
        scene.View.PreferredSize = size;
    }

    private static BRenderCommand[] Draw(FormatCodeViewScene scene) => [.. scene.Session.RenderFrame().Commands];
}
