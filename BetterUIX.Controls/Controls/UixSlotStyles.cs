using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>The visual state of one item slot frame.</summary>
public enum UixSlotState
{
    Normal,
    Hover,

    /// <summary>Explicitly highlighted (<c>HighlightSlot</c>) or part of a drag-distribute.</summary>
    Highlighted,

    /// <summary>Selected with the keyboard (vanilla <c>tabbedSlotId</c>) or the active slot of a bar.</summary>
    Selected,
}

/// <summary>
/// Pure styling of item slot frames from theme tokens: a sunken rounded well (radius sm, hairline border) that
/// lightens on hover, takes the primary colour when highlighted and the focus-ring colour when selected. Lengths
/// in the returned visuals are unscaled; <see cref="ToShape"/> converts to a render-pixel draw call without
/// allocating (no shadow).
/// </summary>
public static class UixSlotStyles
{
    /// <summary>Border width of highlighted / selected frames (unscaled).</summary>
    public const float EmphasisBorderWidth = 2f;

    /// <summary>How strongly a slot's own background colour (<c>ItemSlot.HexBackgroundColor</c>) tints the fill.</summary>
    public const float BackgroundTintAmount = 0.45f;

    /// <summary>Alpha of the slot well fill.</summary>
    public const float WellAlpha = 0.85f;

    /// <summary>How far the well's top stop is mixed from the background toward the raised surface.</summary>
    public const float WellTopMix = 0.35f;

    /// <summary>How much the raised surface is darkened for the bottom stop of hover / selected frames.</summary>
    public const float HoverDarken = 0.15f;

    /// <summary>How far both well stops are mixed toward the primary colour when highlighted.</summary>
    public const float HighlightMix = 0.25f;

    /// <summary>
    /// The state for a slot: selected wins over highlighted, which wins over hover.
    /// </summary>
    public static UixSlotState StateFor(bool hovered, bool highlighted, bool selected)
        => selected ? UixSlotState.Selected
            : highlighted ? UixSlotState.Highlighted
            : hovered ? UixSlotState.Hover
            : UixSlotState.Normal;

    /// <summary>The frame visual for <paramref name="state"/> under <paramref name="theme"/>.</summary>
    public static UixVisual Resolve(UixTheme theme, UixSlotState state)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        float radius = theme.Radii.Sm;
        UixColor wellTop = c.Background.Mix(c.SurfaceRaised, WellTopMix).WithAlpha(WellAlpha);
        UixColor wellBottom = c.Background.WithAlpha(WellAlpha);
        var normal = new UixVisual
        {
            BorderColor = c.Border,
            BorderWidth = 1f,
            TextColor = c.Text,
            Radius = radius,
        }.WithGradient(wellTop, wellBottom);

        return state switch
        {
            UixSlotState.Normal => normal,
            UixSlotState.Hover => normal with
            {
                FillFrom = c.SurfaceRaised.WithAlpha(WellAlpha),
                FillTo = c.SurfaceRaised.Darken(HoverDarken).WithAlpha(WellAlpha),
                BorderColor = c.TextMuted,
            },
            UixSlotState.Highlighted => normal with
            {
                FillFrom = wellTop.Mix(c.Primary, HighlightMix).WithAlpha(WellAlpha),
                FillTo = wellBottom.Mix(c.Primary, HighlightMix).WithAlpha(WellAlpha),
                BorderColor = c.Primary,
                BorderWidth = EmphasisBorderWidth,
            },
            UixSlotState.Selected => normal with
            {
                FillFrom = c.SurfaceRaised.WithAlpha(WellAlpha),
                FillTo = c.SurfaceRaised.Darken(HoverDarken).WithAlpha(WellAlpha),
                BorderColor = c.FocusRing,
                BorderWidth = EmphasisBorderWidth,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
        };
    }

    /// <summary>
    /// The fill vanilla's own slot grids get (<c>GuiStyle.DialogSlotBackColor</c>, written by <see cref="UixGuiStyleBridge"/>):
    /// the middle of the normal well gradient, so vanilla dialogs show dark recessed wells like BetterUIX slots instead of
    /// vanilla's pale parchment squares.
    /// </summary>
    public static UixColor VanillaSlotBack(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return c.Background.Mix(c.SurfaceRaised, WellTopMix * 0.5f).WithAlpha(WellAlpha);
    }

    /// <summary>
    /// The rim colour vanilla's slot grids blur inside each slot (<c>GuiStyle.DialogSlotFrontColor</c>): the theme border,
    /// matching the hairline border of a normal BetterUIX slot.
    /// </summary>
    public static UixColor VanillaSlotFront(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Border;
    }

    /// <summary>
    /// The fill a vanilla slot grid gets for a slot with its own background colour (<c>ItemSlot.HexBackgroundColor</c>, e.g.
    /// bag slots, character gear slots) when the global slot tint restyle is on: <see cref="VanillaSlotBack"/> mixed toward
    /// <paramref name="color"/> by <see cref="BackgroundTintAmount"/> at <see cref="WellAlpha"/> (the same tint as
    /// <see cref="Tint"/> on BetterUIX slots) instead of vanilla's solid fill in the raw colour.
    /// </summary>
    public static UixColor VanillaSlotTint(UixTheme theme, UixColor color)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return VanillaSlotBack(theme).Mix(color, BackgroundTintAmount).WithAlpha(WellAlpha);
    }

    /// <summary>
    /// <see cref="VanillaSlotTint"/> for a slot's hex colour, as vanilla's <c>double[]</c> RGBA; null when
    /// <paramref name="hex"/> is not a valid colour (the caller then keeps vanilla's parsing).
    /// </summary>
    public static double[]? VanillaSlotTintDoubles(UixTheme theme, string? hex)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixColor.TryFromHex(hex, out UixColor color) ? VanillaSlotTint(theme, color).ToDoubles() : null;
    }

    /// <summary>
    /// The hover / highlight glow vanilla's slot grids draw around a slot (<c>GuiStyle.ActiveSlotColor</c>, written by
    /// <see cref="UixGuiStyleBridge"/>): the primary colour, like a highlighted BetterUIX slot's border.
    /// </summary>
    public static UixColor VanillaActiveSlot(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Primary.WithAlpha(1f);
    }

    /// <summary>Tints a frame's fill toward a slot's own background colour (keeps the fill alpha).</summary>
    public static UixVisual Tint(UixVisual visual, UixColor background)
        => visual with
        {
            FillFrom = visual.FillFrom.Mix(background, BackgroundTintAmount).WithAlpha(visual.FillFrom.A),
            FillTo = visual.FillTo.Mix(background, BackgroundTintAmount).WithAlpha(visual.FillTo.A),
        };

    /// <summary>
    /// The SDF draw call for a frame visual over <paramref name="rect"/> (render pixels) at GUI scale
    /// <paramref name="guiScale"/>. Unlike <see cref="UixVisual.ToShapeStyle"/> it ignores elevation and offset,
    /// so it does not allocate (slot frames are drawn every frame, many per dialog).
    /// </summary>
    public static UixShapeStyle ToShape(in UixVisual visual, UixRect rect, float guiScale)
        => new()
        {
            Rect = rect,
            Radii = UixCornerRadii.All(visual.Radius * guiScale),
            FillFrom = visual.FillFrom,
            FillTo = visual.FillTo,
            GradientAngleDegrees = visual.GradientAngle,
            BorderColor = visual.BorderColor,
            BorderWidth = visual.BorderWidth * guiScale,
            ShadowColor = UixColor.Transparent,
            Opacity = visual.Opacity,
        };
}
