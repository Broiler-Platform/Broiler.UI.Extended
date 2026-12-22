using System.Reflection;
using Broiler.Documents.Model;
using Broiler.Graphics.Color;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Graphics.Text;
using Broiler.UI.CodeEditor;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// Whatever changes what an editor shows has to ask for a repaint, and for a new layout where a size depends on it. So
/// after any property has changed, the next frame has to look like one that is drawn from scratch.
/// </summary>
[Collection(GlobalThemeCollection.Name)]
public sealed class PropertyRepaintTests
{
    // An opaque scrollbar moves beside the text, a translucent one lies on it.
    private static readonly object[] Values =
    [
        BColor.FromArgb(0xFF, 0x12, 0x34, 0x56), BColor.FromArgb(0x55, 0x12, 0x34, 0x56), BFontStyle.Default with { Size = 23 }, new BSize(90, 70),
        "A much longer text", string.Empty, new RichTextRange(RichTextDocument.Start, RichTextDocument.FromPlainText("one").End),
        new CodeSelection(1, 60), new CodeViewport(3, 5, 20), new CodeIndentPolicy(8, false),
    ];

    [Theory]
    [MemberData(nameof(EditorScene.Names), MemberType = typeof(EditorScene))]
    public void The_Next_Frame_After_A_Change_Looks_Like_One_Drawn_From_Scratch(string name)
    {
        var stale = new List<string>();
        using EditorScene unchanged = EditorScene.Show(name);
        foreach (PropertyInfo property in unchanged.Editor.GetType().GetProperties().Where(property => property.SetMethod is { IsPublic: true }))
        {
            foreach (object value in OtherValues(property.PropertyType, property.GetValue(unchanged.Editor)))
            {
                using EditorScene scene = EditorScene.Show(name);
                property.SetValue(scene.Editor, value);
                BRenderCommand[] next = scene.NextFrame();
                if (!next.SequenceEqual(scene.FrameFromScratch()))
                    stale.Add($"{property.Name} = {value}");
            }
        }

        Assert.Empty(stale);
    }

    [Theory]
    [MemberData(nameof(EditorScene.Names), MemberType = typeof(EditorScene))]
    public void The_Next_Frame_After_A_Theme_Change_Looks_Like_One_Drawn_From_Scratch(string name)
    {
        // The last one changes nothing but the scrollbars.
        foreach (StandardThemeTokens theme in new[] { StandardThemeTokens.HighContrastDark, StandardThemeTokens.Light.WithTextScale(2), StandardThemeTokens.Light with { ScrollbarThumb = BColor.Black } })
        {
            using EditorScene scene = EditorScene.Show(name);
            ((IStandardThemedControl)scene.Editor).ApplyTheme(StandardThemeTokens.Light);
            scene.NextFrame();

            ((IStandardThemedControl)scene.Editor).ApplyTheme(theme);

            BRenderCommand[] next = scene.NextFrame();
            Assert.Equal(scene.FrameFromScratch(), next);
        }
    }

    private static IEnumerable<object> OtherValues(Type type, object? current)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(bool))
            return [!(current is true)];
        if (type == typeof(double))
            return [(double)current! + 3, ((double)current / 2) + 1];
        if (type == typeof(int))
            return [(int)current! + 1];
        return type.IsEnum ? Enum.GetValues(type).Cast<object>().Where(value => !value.Equals(current)) : Values.Where(type.IsInstanceOfType);
    }
}
