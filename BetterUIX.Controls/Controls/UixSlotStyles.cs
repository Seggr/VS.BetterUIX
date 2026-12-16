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

    /// <summary>
    /// Style class of the tint layer laid over a slot with its own background colour (<c>ItemSlot.HexBackgroundColor</c>:
    /// bag slots, quiver, character gear hints). The layer is drawn in the slot's colour, so only its strengths count: the
    /// fill alpha (x opacity) is how strongly the colour is composited over the themed fill, the border alpha how strongly
    /// over the themed border (the accent), the border width the accent's minimum width; the layer's RGB is ignored.
    /// States: normal / hover; active = highlighted or selected slots (no accent: the emphasis border stays); disabled
    /// is unused by the slot grids. See <see cref="Tinted"/>, <see cref="Tint(UixVisual, UixColor, UixVisual)"/>.
    /// </summary>
    public const string TintedClass = "slot.tinted";

    /// <summary>
    /// Style class of the slot frame (the themed well of every BetterUIX slot grid and of vanilla / mod slot grids restyled by
    /// <c>RestyleSlotGrids</c>): Normal, Hover, Active = highlighted (explicit highlight or drag-distribute); Disabled is unused.
    /// Default <see cref="Slot"/>.
    /// </summary>
    public const string ClassName = "slot";

    /// <summary>Style class of a selected slot frame (keyboard-selected slot, a bar's active slot); its Normal state is used. Default <see cref="SlotSelected"/>.</summary>
    public const string SelectedClass = "slot.selected";

    /// <summary>Default fill strength of <see cref="TintedClass"/>: how strongly a slot's own colour tints the themed fill.</summary>
    public const float BackgroundTintAmount = 0.12f;

    /// <summary>Default border (accent) strength of <see cref="TintedClass"/> at rest.</summary>
    public const float TintBorderAmount = 0.55f;

    /// <summary>Default border (accent) strength of <see cref="TintedClass"/> while hovered.</summary>
    public const float TintHoverBorderAmount = 0.7f;

    /// <summary>Default accent border width of <see cref="TintedClass"/> (unscaled; the frame keeps a wider border).</summary>
    public const float TintBorderWidth = 1f;

    /// <summary>Factor on both strengths for the (unused by slot grids) disabled state of <see cref="TintedClass"/>.</summary>
    public const float TintDisabledFactor = 0.5f;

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
    /// bag slots, character gear slots) when the global slot tint restyle is on: <paramref name="color"/> composited over
    /// <see cref="VanillaSlotBack"/> at the fill strength of the normal <see cref="TintedClass"/> layer (the same fill tint as
    /// <see cref="Tint(UixVisual, UixColor, UixVisual)"/> on BetterUIX slots; vanilla grids get no accent border) instead of
    /// vanilla's solid fill in the raw colour.
    /// </summary>
    public static UixColor VanillaSlotTint(UixTheme theme, UixColor color)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual layer = TintLayer(theme, UixSlotState.Normal);
        return TintColor(VanillaSlotBack(theme), color, LayerStrength(layer.FillFrom.A, layer));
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

    /// <summary>
    /// Default <see cref="ClassName"/> states (the slot frame of <c>UixItemSlotGrid</c>, <c>UixItemSlotGridExcl</c> and of vanilla / mod slot
    /// grids restyled by <c>RestyleSlotGrids</c>): Normal = <see cref="UixSlotState.Normal"/>, Hover = <see cref="UixSlotState.Hover"/>,
    /// Active = <see cref="UixSlotState.Highlighted"/> (explicit highlight or drag-distribute), Disabled = Normal (slot grids have no
    /// disabled state). Exactly <see cref="Resolve"/>, so the registered default looks like the frames drawn before the class existed.
    /// </summary>
    public static UixStateStyles Slot(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual normal = Resolve(theme, UixSlotState.Normal);
        return new UixStateStyles(normal, Resolve(theme, UixSlotState.Hover), Resolve(theme, UixSlotState.Highlighted), normal);
    }

    /// <summary>Default <see cref="SelectedClass"/>: <see cref="UixSlotState.Selected"/> in every state (keyboard-selected / active bar slot).</summary>
    public static UixStateStyles SlotSelected(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(Resolve(theme, UixSlotState.Selected));
    }

    /// <summary>
    /// The registered frame visual for <paramref name="state"/>: <see cref="SelectedClass"/> (Normal) for selected slots, else the
    /// <see cref="ClassName"/> state <see cref="ClassStateFor"/> maps it to. A style document overriding either class applies.
    /// </summary>
    public static UixVisual ResolveRegistered(UixTheme theme, UixSlotState state)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return state == UixSlotState.Selected
            ? UixStyleRegistry.Resolve(SelectedClass, theme).Normal
            : UixStyleRegistry.Resolve(ClassName, theme).Resolve(ClassStateFor(state));
    }

    /// <summary>The <see cref="ClassName"/> state for a slot state: hover -> Hover, highlighted -> Active, else Normal.</summary>
    public static UixInteractionState ClassStateFor(UixSlotState state) => state switch
    {
        UixSlotState.Hover => UixInteractionState.Hover,
        UixSlotState.Highlighted => UixInteractionState.Active,
        _ => UixInteractionState.Normal,
    };

    /// <summary>
    /// Default <see cref="TintedClass"/> layers: fill strength <see cref="BackgroundTintAmount"/> in every state, accent
    /// <see cref="TintBorderAmount"/> at rest, <see cref="TintHoverBorderAmount"/> on hover, none when active (highlighted /
    /// selected keep their emphasis border), disabled = normal x <see cref="TintDisabledFactor"/>. Layer colours are white
    /// (their RGB is ignored; the slot's own colour is used), accent width <see cref="TintBorderWidth"/>.
    /// </summary>
    public static UixStateStyles Tinted(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixStateStyles(
            DefaultTintLayer(BackgroundTintAmount, TintBorderAmount),
            DefaultTintLayer(BackgroundTintAmount, TintHoverBorderAmount),
            DefaultTintLayer(BackgroundTintAmount, 0f),
            DefaultTintLayer(BackgroundTintAmount * TintDisabledFactor, TintBorderAmount * TintDisabledFactor));
    }

    private static UixVisual DefaultTintLayer(float fill, float border)
        => new UixVisual
        {
            BorderColor = UixColor.White.WithAlpha(border),
            BorderWidth = TintBorderWidth,
            TextColor = UixColor.Transparent,
        }.WithFill(UixColor.White.WithAlpha(fill));

    /// <summary>The <see cref="TintedClass"/> state for a slot state: hover -> Hover, highlighted / selected -> Active, else Normal.</summary>
    public static UixInteractionState TintStateFor(UixSlotState state) => state switch
    {
        UixSlotState.Hover => UixInteractionState.Hover,
        UixSlotState.Highlighted or UixSlotState.Selected => UixInteractionState.Active,
        _ => UixInteractionState.Normal,
    };

    /// <summary>The registered <see cref="TintedClass"/> layer for <paramref name="state"/> (a style document may override it).</summary>
    public static UixVisual TintLayer(UixTheme theme, UixSlotState state)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStyleRegistry.Resolve(TintedClass, theme).Resolve(TintStateFor(state));
    }

    /// <summary>
    /// <paramref name="tint"/> composited over <paramref name="baseColor"/> at <paramref name="amount"/> (CSS source-over of the
    /// colour at alpha <c>amount</c>; the tint's own alpha is ignored, its channels clamped to 0..1). Out-alpha
    /// <c>amount + base.A * (1 - amount)</c>; amount &lt;= 0 or NaN returns <paramref name="baseColor"/> unchanged, 1 the opaque tint.
    /// Over an opaque base this equals <c>baseColor.Mix(tint, amount)</c>.
    /// </summary>
    public static UixColor TintColor(UixColor baseColor, UixColor tint, float amount)
    {
        if (!(amount > 0f))
        {
            return baseColor;
        }
        float a = Math.Min(amount, 1f);
        float baseWeight = Math.Clamp(baseColor.A, 0f, 1f) * (1f - a);
        float outA = a + baseWeight;
        static float C(float v) => Math.Clamp(v, 0f, 1f);
        return new UixColor(
            (C(tint.R) * a + baseColor.R * baseWeight) / outA,
            (C(tint.G) * a + baseColor.G * baseWeight) / outA,
            (C(tint.B) * a + baseColor.B * baseWeight) / outA,
            outA);
    }

    /// <summary>
    /// Tints a frame with a slot's own background colour through a <see cref="TintedClass"/> layer: both fill stops get
    /// <paramref name="background"/> composited at the layer's fill alphas, the border at the layer's border alpha (the
    /// accent; its width grows to the layer's border width while that strength is above 0). Strengths are multiplied by the
    /// layer's opacity. Radius, text colour, opacity and the rest of <paramref name="visual"/> are kept.
    /// </summary>
    public static UixVisual Tint(UixVisual visual, UixColor background, UixVisual layer)
    {
        float border = LayerStrength(layer.BorderColor.A, layer);
        return visual with
        {
            FillFrom = TintColor(visual.FillFrom, background, LayerStrength(layer.FillFrom.A, layer)),
            FillTo = TintColor(visual.FillTo, background, LayerStrength(layer.FillTo.A, layer)),
            BorderColor = TintColor(visual.BorderColor, background, border),
            BorderWidth = border > 0f ? Math.Max(visual.BorderWidth, layer.BorderWidth) : visual.BorderWidth,
        };
    }

    /// <summary><see cref="Tint(UixVisual, UixColor, UixVisual)"/> with the default normal layer (no registry lookup).</summary>
    public static UixVisual Tint(UixVisual visual, UixColor background)
        => Tint(visual, background, DefaultTintLayer(BackgroundTintAmount, TintBorderAmount));

    private static float LayerStrength(float alpha, in UixVisual layer)
        => float.IsNaN(alpha) || float.IsNaN(layer.Opacity) ? 0f : Math.Clamp(alpha, 0f, 1f) * Math.Clamp(layer.Opacity, 0f, 1f);

    /// <summary>
    /// The SDF draw call for a frame visual over <paramref name="rect"/> (render pixels) at GUI scale
    /// <paramref name="guiScale"/>. Unlike <see cref="UixVisual.ToShapeStyle"/> it ignores elevation and offset,
    /// so it does not allocate (slot frames are drawn every frame, many per dialog). Pixel-snapped like
    /// <see cref="UixVisual.ToShapeStyle(UixRect, UixTheme, float)"/>: edge-snapped rect (R2), <see cref="UixPixel.Line"/> border (R3).
    /// </summary>
    public static UixShapeStyle ToShape(in UixVisual visual, UixRect rect, float guiScale)
        => new()
        {
            Rect = UixPixel.Snap(rect),
            Radii = UixCornerRadii.All(visual.Radius * guiScale),
            FillFrom = visual.FillFrom,
            FillTo = visual.FillTo,
            GradientAngleDegrees = visual.GradientAngle,
            BorderColor = visual.BorderColor,
            BorderWidth = UixPixel.Line(visual.BorderWidth, guiScale),
            ShadowColor = UixColor.Transparent,
            Opacity = visual.Opacity,
        };
}
