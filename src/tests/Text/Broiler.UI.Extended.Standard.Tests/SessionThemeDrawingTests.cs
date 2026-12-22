using Broiler.Graphics.RenderList;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// Every session draws in its own theme. Some of what an editor draws has no property of its own, such as the fill of a
/// disabled one, and is looked up while drawing. It must not come from the theme that another session applied last.
/// </summary>
[Collection(GlobalThemeCollection.Name)]
public sealed class SessionThemeDrawingTests : IDisposable
{
    /// <summary>Differs from the dark theme in everything an editor might look up, and not only in its colors.</summary>
    private static readonly StandardThemeTokens Other = StandardThemeTokens.Light.WithTextScale(1.5) with { ControlRadius = 13, SmallRadius = 11 };

    private readonly StandardThemeTokens _originalTheme = StandardControlPaint.Theme;

    public void Dispose() => StandardControlPaint.ApplyTheme(_originalTheme);

    [Theory]
    [MemberData(nameof(EditorScene.Names), MemberType = typeof(EditorScene))]
    public void A_Theme_Applied_To_One_Session_Changes_Nothing_In_Another(string name)
    {
        using EditorScene scene = EditorScene.Show(name, StandardThemeTokens.Dark);
        BRenderCommand[] before = scene.FrameFromScratch();

        using EditorScene other = EditorScene.Show(name, Other);

        Assert.Same(Other, StandardControlPaint.Theme);
        Assert.NotEqual(before, other.FrameFromScratch());
        Assert.Equal(before, scene.FrameFromScratch());
    }
}
