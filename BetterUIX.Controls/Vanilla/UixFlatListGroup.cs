using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style class of a group header row in the themed flat list (the EvenBetterHandbook skin's search result tiers: "Tutorials", "Title",
/// "Components", "Text"; playground <c>.uix-flatlist__group</c>): <c>flatlist.group</c>. A row class, not a text class: the visual's
/// <see cref="UixVisual.TextColor"/> is the label, <see cref="UixVisual.BorderColor"/> / <see cref="UixVisual.BorderWidth"/> the divider
/// line under it (playground: the row's bottom border), <see cref="UixVisual.Opacity"/> fades both; no fill and never interactive
/// (Hover / Active = Normal). The label
/// size and weight are code constants (<see cref="Size"/>, the theme's heading weight). Registered through
/// <see cref="UixStyleRegistry.RegisterBuiltIns"/>, so a <c>betteruix-styles</c> document can restyle it.
/// </summary>
public static class UixFlatListGroupStyles
{
    public const string GroupClass = "flatlist.group";

    /// <summary>The label's text size token (essential text: never below <c>Sm</c>).</summary>
    public static UixTextSize Size => UixTextSize.Sm;

    /// <summary>The label's font weight: the theme's heading weight (playground <c>--uix-weight-heading</c>).</summary>
    public static UixFontWeight Weight(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Typography.HeadingWeight;
    }

    /// <summary>Registers this feature's built-in class (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(GroupClass, Group);

    /// <summary>
    /// <c>flatlist.group</c> default: the muted text colour for the label, a 1 px divider in the border colour, no fill; uniform (never
    /// interactive).
    /// </summary>
    public static UixStateStyles Group(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { TextColor = c.TextMuted, BorderColor = c.Border, BorderWidth = 1f }
            .WithFill(UixColor.Transparent));
    }
}

/// <summary>Where a flat-list group header draws (render pixels): the label's top-left corner and the divider line (empty when there is no room).</summary>
public readonly record struct UixFlatListGroupPlacement(float LabelX, float LabelY, UixRect Divider);

/// <summary>
/// Pure geometry of a flat-list group header row (<see cref="UixFlatListGroupStyles"/>). The header is one ordinary list row (vanilla's
/// fixed 40 px cell, so clicks and scrolling stay vanilla's) drawn as a section heading: a divider across the row
/// <see cref="DividerBottomInset"/> above the bottom of the row band, the label just above it (it reads as the title of the rows below),
/// and the space above the label is the gap between the groups. Unscaled constants (playground <c>FLAT_LIST_GROUP</c>).
/// </summary>
public static class UixFlatListGroupLayout
{
    /// <summary>The label's left inset in the row (the playground row padding, where item rows start their content).</summary>
    public const float LabelInsetX = 10f;

    /// <summary>The divider's bottom edge sits this far above the bottom of the row band (the nav heading's inset).</summary>
    public const float DividerBottomInset = UixNavigationStyles.HeadingBottomInset;

    /// <summary>Gap between the label's bottom and the divider.</summary>
    public const float LabelGap = 4f;

    /// <summary>The divider is inset this far from the row's left and right edges (the row highlight's inset).</summary>
    public const float DividerInsetX = UixFlatListStyles.HighlightInsetX;

    /// <summary>
    /// The placement in the row band <paramref name="band"/> (<see cref="UixFlatListLayout.RowBand"/>) of a label texture
    /// <paramref name="labelHeight"/> render pixels high at GUI scale <paramref name="guiScale"/>, with a divider
    /// <paramref name="lineWidth"/> device pixels thick (<see cref="UixPixel.Line"/>; &lt;= 0 = no divider). Edges are rounded half up
    /// (R13: the divider's bottom edge is snapped, the line and the label stack up from it). The divider is empty (zero size) when the line
    /// width is 0 or the row is narrower than one pixel after the insets; the label keeps its place either way.
    /// </summary>
    public static UixFlatListGroupPlacement Place(UixRect band, float labelHeight, float guiScale, float lineWidth)
    {
        float s = UixPixel.SafeScale(guiScale);
        float lh = Finite(labelHeight);
        float line = Finite(lineWidth);
        float bottom = UixPixel.RoundHalfUp(band.Bottom - DividerBottomInset * s);
        float lineTop = bottom - line;
        float x = UixPixel.RoundHalfUp(band.X + LabelInsetX * s);
        float y = UixPixel.RoundHalfUp(lineTop - LabelGap * s - lh);
        float start = UixPixel.RoundHalfUp(band.X + DividerInsetX * s);
        float end = UixPixel.RoundHalfUp(band.Right - DividerInsetX * s);
        UixRect divider = line > 0f && end - start >= 1f ? new UixRect(start, lineTop, end - start, line) : default;
        return new UixFlatListGroupPlacement(x, y, divider);
    }

    private static float Finite(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
