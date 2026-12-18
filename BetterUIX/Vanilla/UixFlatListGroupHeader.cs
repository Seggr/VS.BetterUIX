using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// A flat-list row that is not a result (<see cref="UixFlatListGroupHeader"/>): <see cref="UixFlatList"/> does not count it in
/// <see cref="UixFlatList.VisibleCountChanged"/>, never highlights it and ignores presses on it (no click sound, no
/// <c>onLeftClick</c>). It still takes one ordinary row (vanilla's fixed cell height), so scrolling and the other rows' hit tests stay
/// vanilla's.
/// </summary>
internal interface IUixFlatListPassiveRow : IFlatListItem
{
}

/// <summary>
/// A non-clickable group header row in the themed flat list (the EvenBetterHandbook skin's search tiers): a divider near the bottom
/// of the row band with the group's label just above it; the space above the label is the gap between the groups. Look: style class
/// <see cref="UixFlatListGroupStyles.GroupClass"/> (<c>flatlist.group</c>), geometry <see cref="UixFlatListGroupLayout"/>. The label
/// texture is baked lazily and again when the text, theme size / weight or GUI scale changes; <see cref="Dispose"/> drops it (the row can
/// be drawn again afterwards, e.g. when the dialog reuses it in a recomposed list). Without a running <see cref="UixRuntime"/> it draws
/// nothing. Main thread only.
/// </summary>
internal sealed class UixFlatListGroupHeader : IUixFlatListPassiveRow
{
    private readonly ICoreClientAPI capi;
    private UixTextTexture? label;
    private string? bakedText;
    private float bakedSize = -1f;
    private UixFontWeight bakedWeight;
    private float bakedScale = -1f;
    private string? bakedFamily;

    public UixFlatListGroupHeader(ICoreClientAPI capi, string text)
    {
        this.capi = capi;
        Text = text ?? "";
    }

    /// <summary>The label (rebaked on the next draw when it changes).</summary>
    public string Text { get; set; }

    /// <summary>Ortho depth of the label and divider (the flat list's row highlight is at 50).</summary>
    public float ZDepth { get; set; } = 50f;

    public bool Visible => true;

    public void RenderListEntryTo(ICoreClientAPI api, float dt, double x, double y, double cellWidth, double cellHeight)
    {
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixVisual v = UixStyleRegistry.Resolve(UixFlatListGroupStyles.GroupClass, theme).Normal;
        UixTextTexture texture = Bake(theme, scale);

        // The row band as the flat list hit-tests it: from yPad above the row y, one cell high.
        var band = new UixRect((float)x, (float)y - UixFlatListLayout.YPad * scale, (float)System.Math.Max(0.0, cellWidth), (float)System.Math.Max(0.0, cellHeight));
        float line = v.BorderWidth > 0f ? UixPixel.Line(v.BorderWidth, scale) : 0f;
        UixFlatListGroupPlacement place = UixFlatListGroupLayout.Place(band, texture.IsEmpty ? 0f : texture.Height, scale, line);
        float opacity = float.IsFinite(v.Opacity) ? System.Math.Clamp(v.Opacity, 0f, 1f) : 1f;
        if (!texture.IsEmpty)
        {
            texture.Render(place.LabelX, place.LabelY, v.TextColor.MultiplyAlpha(opacity), ZDepth);
        }
        if (place.Divider.Width > 0f && place.Divider.Height > 0f && v.BorderColor.A * opacity > 0f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(place.Divider, v.BorderColor.MultiplyAlpha(opacity), 0f), ZDepth);
        }
    }

    private UixTextTexture Bake(UixTheme theme, float scale)
    {
        label ??= new UixTextTexture(capi);
        float size = theme.Typography.Sizes.Get(UixFlatListGroupStyles.Size);
        UixFontWeight weight = UixFlatListGroupStyles.Weight(theme);
        string family = theme.Typography.ResolveFace(weight).Family;
        if (bakedText != Text || bakedSize != size || bakedWeight != weight || bakedScale != scale
            || bakedFamily != family)
        {
            label.Generate(Text, UixFonts.Create(theme.Typography, size, weight));
            bakedText = Text;
            bakedSize = size;
            bakedWeight = weight;
            bakedScale = scale;
            bakedFamily = family;
        }
        return label;
    }

    /// <summary>Drops the label texture (the flat list disposes its rows with the composer; the next draw bakes it again).</summary>
    public void Dispose()
    {
        label?.Dispose();
        label = null;
        bakedText = null;
        bakedSize = -1f;
        bakedScale = -1f;
        bakedFamily = null;
    }
}
