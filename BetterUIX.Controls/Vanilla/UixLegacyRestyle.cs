using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of a globally restyled vanilla scrollbar (<c>GuiElementScrollbar</c> / <c>GuiElementCompactScrollbar</c>, tier B
/// of the legacy UI migration rules): a thin pill thumb centred in vanilla's inner bounds on a faint track of the same width,
/// widening while hovered or dragged. The full scrollbar uses the <see cref="UixScrollView"/> thumb widths, the compact one
/// (dropdown popups, chat) the thinner <see cref="CompactThumbWidth"/> / <see cref="CompactThumbHoverWidth"/>. Hit testing
/// and value logic stay vanilla; only the drawing follows this. Render pixels in, render pixels out.
/// </summary>
public static class UixLegacyScrollbarLayout
{
    /// <summary>Compact thumb width at rest (unscaled).</summary>
    public const float CompactThumbWidth = 4f;

    /// <summary>Compact thumb width while hovered / dragged (unscaled).</summary>
    public const float CompactThumbHoverWidth = 6f;

    /// <summary>Unscaled thumb width for <paramref name="hover"/> 0..1 (clamped).</summary>
    public static float ThumbWidth(bool compact, float hover)
    {
        float h = UixLegacyMath.Unit(hover);
        float rest = compact ? CompactThumbWidth : UixScrollView.ThumbWidth;
        float wide = compact ? CompactThumbHoverWidth : UixScrollView.ThumbHoverWidth;
        return rest + (wide - rest) * h;
    }

    /// <summary>
    /// Track and thumb rects inside vanilla's inner scrollbar rect <paramref name="inner"/> (render pixels). The width is
    /// <see cref="ThumbWidth"/> x <paramref name="scale"/>, never wider than the inner rect; the thumb sits at
    /// <paramref name="handlePosition"/> below the inner top with vanilla's <paramref name="handleHeight"/>, clamped into the
    /// track. <see cref="UixLegacyScrollbarGeometry.CanScroll"/> follows vanilla's own test (handle shorter than the track).
    /// </summary>
    public static UixLegacyScrollbarGeometry Compute(UixRect inner, float handlePosition, float handleHeight, float hover, bool compact,
        float scale)
    {
        float s = scale > 0f && float.IsFinite(scale) ? scale : 1f;
        float innerW = Math.Max(0f, Finite(inner.Width));
        float innerH = Math.Max(0f, Finite(inner.Height));
        float width = Math.Min(innerW, ThumbWidth(compact, hover) * s);
        float x = inner.X + (innerW - width) * 0.5f;
        var track = new UixRect(x, inner.Y, width, innerH);
        float height = Math.Clamp(Finite(handleHeight), 0f, innerH);
        float top = Math.Clamp(Finite(handlePosition), 0f, Math.Max(0f, innerH - height));
        var thumb = new UixRect(x, inner.Y + top, width, height);
        bool canScroll = innerH > Finite(handleHeight) + 0.001f;
        return new UixLegacyScrollbarGeometry(track, thumb, width, canScroll);
    }

    private static float Finite(float v) => float.IsFinite(v) ? v : 0f;
}

/// <summary>Result of <see cref="UixLegacyScrollbarLayout.Compute"/> (render pixels).</summary>
/// <param name="Track">The faint track (full inner height, thumb width).</param>
/// <param name="Thumb">The thumb (only drawn when <paramref name="CanScroll"/>).</param>
/// <param name="Width">Track / thumb width (also twice the pill radius).</param>
/// <param name="CanScroll">Whether there is anything to scroll (vanilla: inner height &gt; handle height + 0.001).</param>
public readonly record struct UixLegacyScrollbarGeometry(UixRect Track, UixRect Thumb, float Width, bool CanScroll);

/// <summary>
/// Geometry of a globally restyled vanilla <c>GuiElementSwitch</c>: vanilla's bounds are a fixed square (default size 30,
/// padding 4) and cannot be widened, so a compact BetterUIX switch (<see cref="UixFormMetrics"/> proportions, 36 x 20) is
/// scaled to the square's inner width and centred vertically in it. Bounds and hit area stay vanilla.
/// </summary>
public static class UixLegacySwitchLayout
{
    /// <summary>
    /// The track rect and the unit (render pixels per unscaled <see cref="UixFormMetrics"/> pixel) for a switch square at
    /// (<paramref name="x"/>, <paramref name="y"/>) of edge <paramref name="size"/> with vanilla's
    /// <paramref name="padding"/> (all render pixels).
    /// </summary>
    public static UixLegacySwitchGeometry Compute(float x, float y, float size, float padding)
    {
        float edge = Math.Max(0f, UixLegacyMath.Finite(size));
        float pad = Math.Clamp(UixLegacyMath.Finite(padding), 0f, edge * 0.5f);
        float inner = edge - 2f * pad;
        float unit = inner / UixFormMetrics.SwitchWidth;
        float height = UixFormMetrics.SwitchHeight * unit;
        var track = new UixRect(x + pad, y + (edge - height) * 0.5f, inner, height);
        return new UixLegacySwitchGeometry(track, unit);
    }

    /// <summary>The thumb rect for on-progress <paramref name="progress"/> 0..1 (the BetterUIX switch's thumb travel).</summary>
    public static UixRect Thumb(in UixLegacySwitchGeometry geometry, float progress)
    {
        float unit = geometry.Unit;
        float size = UixFormMetrics.SwitchThumbSize * unit;
        float p = UixLegacyMath.Unit(progress);
        return new UixRect(geometry.Track.X + UixToggleLayout.SwitchThumbX(p) * unit, geometry.Track.Y + UixFormMetrics.SwitchThumbInset * unit,
            size, size);
    }
}

/// <summary>Result of <see cref="UixLegacySwitchLayout.Compute"/> (render pixels).</summary>
/// <param name="Track">The switch track inside the vanilla square.</param>
/// <param name="Unit">Render pixels per unscaled <see cref="UixFormMetrics"/> pixel (pass as the shape scale).</param>
public readonly record struct UixLegacySwitchGeometry(UixRect Track, float Unit);

/// <summary>The paint of a restyled vanilla dialog background (<see cref="UixLegacyStyles.DialogBackground"/>).</summary>
/// <param name="Surface">Fill gradient, hairline border (alpha already scaled by vanilla's Alpha) and radius (unscaled).</param>
/// <param name="ShadowColor">The soft outer shade drawn (and blurred) when vanilla's Shade is on; transparent otherwise.</param>
/// <param name="ShadowWidth">Unscaled stroke width of the shade (vanilla: twice the stroke width); 0 without shade.</param>
public readonly record struct UixLegacyDialogBackground(UixVisual Surface, UixColor ShadowColor, float ShadowWidth);

/// <summary>
/// Pure paint of the globally restyled vanilla elements (tier B of the legacy UI migration rules), from theme tokens.
/// The mod's Harmony patches draw these; the playground mirrors them.
/// </summary>
public static class UixLegacyStyles
{
    /// <summary>How far the inset fill moves toward the theme background (and the well alpha) at vanilla brightness 0.</summary>
    public const float InsetMaxDarkness = 1f;

    /// <summary>Alpha of the shade stroke of a shaded dialog background (multiplied by the theme shadow alpha).</summary>
    public const float DialogShadeAlpha = 0.45f;

    /// <summary>Track colour of a restyled scrollbar (the <see cref="UixScrollbar"/> track): border at 25..40 % by hover.</summary>
    public static UixColor ScrollbarTrack(UixTheme theme, float hover)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float h = UixLegacyMath.Unit(hover);
        return theme.Colors.Border.MultiplyAlpha(0.25f + 0.15f * h);
    }

    /// <summary>Thumb colour of a restyled scrollbar: the border colour, lightened 18 % at full hover.</summary>
    public static UixColor ScrollbarThumb(UixTheme theme, float hover)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor border = theme.Colors.Border;
        return UixColor.Lerp(border, border.Lighten(0.18f), UixLegacyMath.Unit(hover));
    }

    /// <summary>
    /// How dark a vanilla inset of <paramref name="brightness"/> is: vanilla paints black at alpha 1 - brightness, so
    /// darkness = clamp(1 - brightness, 0, 1) (vanilla default 0.85 gives 0.15; NaN counts as vanilla's default).
    /// </summary>
    public static float InsetDarkness(float brightness)
        => float.IsFinite(brightness) ? Math.Clamp(1f - brightness, 0f, 1f) * InsetMaxDarkness : 0.15f;

    /// <summary>
    /// A restyled vanilla <c>GuiElementInset</c>: the <see cref="UixPanel"/> look (raised surface 55 %, border 70 %, radius
    /// md, solid) with the fill pulled toward the theme background and the slot well alpha by <see cref="InsetDarkness"/>.
    /// </summary>
    public static UixVisual Inset(UixTheme theme, float brightness)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual panel = UixFeedbackStyles.Panel(theme).Normal;
        float d = InsetDarkness(brightness);
        UixColor fill = panel.FillFrom;
        UixColor dark = fill.Mix(theme.Colors.Background, d);
        float alpha = fill.A + (Math.Max(fill.A, UixSlotStyles.WellAlpha) - fill.A) * d;
        return panel.WithFill(dark.WithAlpha(alpha));
    }

    /// <summary>
    /// A restyled vanilla <c>GuiElementDialogBackground</c>: the converted shells' card look (<see cref="UixCardStyles"/>
    /// default card: surface gradient, hairline border, radius lg) without vanilla's dirt pattern, hardcoded brown stroke
    /// or channel-mixed shade colour. Vanilla's parameters keep their meaning: <paramref name="alpha"/> scales the border
    /// (squared when shaded, like vanilla's stroke), <paramref name="shade"/> adds a soft outer shade of
    /// <paramref name="strokeWidth"/> x 2 in the theme shadow colour.
    /// </summary>
    public static UixLegacyDialogBackground DialogBackground(UixTheme theme, bool shade, float alpha, float strokeWidth)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float a = float.IsFinite(alpha) ? Math.Clamp(alpha, 0f, 1f) : 1f;
        UixVisual card = UixCardStyles.Card(theme, raised: false).Normal;
        float borderAlpha = shade ? a * a : a;
        UixVisual surface = card with { BorderColor = card.BorderColor.MultiplyAlpha(borderAlpha), Elevation = 0f };
        float width = float.IsFinite(strokeWidth) ? Math.Max(0f, strokeWidth) * 2f : 0f;
        UixColor shadow = shade && width > 0f ? theme.Colors.Shadow.MultiplyAlpha(DialogShadeAlpha) : UixColor.Transparent;
        return new UixLegacyDialogBackground(surface, shadow, shade ? width : 0f);
    }

    /// <summary>
    /// Paint of a restyled vanilla switch: the BetterUIX switch track blended off -&gt; on by <paramref name="progress"/> and
    /// normal -&gt; hover by <paramref name="hover"/>; disabled switches fade to <see cref="UixSelectionStyles.DisabledOpacity"/>.
    /// </summary>
    public static UixVisual SwitchTrack(UixTheme theme, float progress, float hover, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float p = UixLegacyMath.Unit(progress);
        float h = enabled ? UixLegacyMath.Unit(hover) : 0f;
        UixStateStyles off = UixFormStyles.Switch(theme, false);
        UixStateStyles on = UixFormStyles.Switch(theme, true);
        UixVisual v = UixVisual.Lerp(UixVisual.Lerp(off.Normal, off.Hover, h), UixVisual.Lerp(on.Normal, on.Hover, h), p);
        return enabled ? v : v with { Opacity = UixSelectionStyles.DisabledOpacity };
    }

    /// <summary>Thumb paint of a restyled vanilla switch (round, elevation 1, text -&gt; on-primary colour).</summary>
    public static UixVisual SwitchThumb(UixTheme theme, float progress, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float p = UixLegacyMath.Unit(progress);
        UixColorTokens c = theme.Colors;
        var v = new UixVisual
        {
            Radius = UixFormMetrics.SwitchThumbSize * 0.5f,
            Elevation = 1f,
        }.WithFill(UixColor.Lerp(UixFormStyles.SwitchThumb(c, false), UixFormStyles.SwitchThumb(c, true), p));
        return enabled ? v : v with { Opacity = UixSelectionStyles.DisabledOpacity };
    }
}

/// <summary>Non-finite input guards shared by the legacy restyle helpers.</summary>
internal static class UixLegacyMath
{
    /// <summary><paramref name="v"/> clamped to 0..1; NaN counts as 0 (infinities clamp).</summary>
    public static float Unit(float v) => float.IsNaN(v) ? 0f : Math.Clamp(v, 0f, 1f);

    /// <summary><paramref name="v"/> when finite, else 0.</summary>
    public static float Finite(float v) => float.IsFinite(v) ? v : 0f;

    /// <summary>
    /// Rounds half up (<c>floor(v + 0.5)</c>) like the playground's JS <c>Math.round</c>; <see cref="MathF.Round(float)"/> rounds
    /// half to even, which makes pixel-snapped positions alternate by 1 px (uneven ticks, text jumping inside a shaking toast).
    /// </summary>
    public static float RoundHalfUp(float v) => MathF.Floor(v + 0.5f);
}
