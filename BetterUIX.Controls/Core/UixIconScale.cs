using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The icon size scale (STYLE-GUIDE §10.3, App. A D19, TY-09) and the device-pixel stroke rule for 24-unit stroke icons, pure.
/// Sizes are unscaled GUI units; every icon size in the library and the mod comes from this scale (sizes outside it are deviations).
/// </summary>
public static class UixIconScale
{
    /// <summary>Badge icons, chip remove.</summary>
    public const float Xs = 12f;

    /// <summary>Chip, checkbox tick, action icons, Sm button, sort.</summary>
    public const float Sm = 14f;

    /// <summary>Default inline: inputs, menus, nav items, Md button.</summary>
    public const float Md = 16f;

    /// <summary>Alerts, modal / toast titles, avatars.</summary>
    public const float Lg = 18f;

    /// <summary>Lg button (D19: was <c>round(font * .95)</c> = 19), data cards.</summary>
    public const float Xl = 20f;

    /// <summary>Empty states, feature icons.</summary>
    public const float Xxl = 24f;

    /// <summary>The view box of the stroke icons (Lucide style, <see cref="UixIconPaths"/>).</summary>
    public const float ViewBox = 24f;

    /// <summary>The scale steps, ascending.</summary>
    public static IReadOnlyList<float> Steps { get; } = new[] { Xs, Sm, Md, Lg, Xl, Xxl };

    /// <summary>
    /// The scale step nearest to <paramref name="size"/>; a size halfway between two steps goes up (19 -> 20, 15 -> 16). Below the
    /// scale -> 12, above -> 24; NaN, infinite or not positive -> <see cref="Md"/>.
    /// </summary>
    public static float Snap(float size)
    {
        if (!float.IsFinite(size) || size <= 0f)
        {
            return Md;
        }
        float best = Steps[0];
        foreach (float step in Steps)
        {
            if (MathF.Abs(step - size) <= MathF.Abs(best - size))
            {
                best = step;
            }
        }
        return best;
    }

    /// <summary>
    /// R3 for icon strokes: the device-pixel width of a <paramref name="viewBoxStroke"/> stroke (view-box units, 2 by default, 3 for
    /// check / dash, 2.5 for chip remove) on an icon <paramref name="devicePx"/> device px wide:
    /// <c>UixPixel.Line(stroke, devicePx / 24)</c> (whole px, at least 1). 0 for no stroke or no icon.
    /// </summary>
    public static float StrokePx(float viewBoxStroke, float devicePx)
        => float.IsFinite(devicePx) && devicePx > 0f ? UixPixel.Line(viewBoxStroke, devicePx / ViewBox) : 0f;

    /// <summary>
    /// The stroke in view-box units that draws <see cref="StrokePx"/> device px on an icon <paramref name="devicePx"/> wide (the value
    /// for <c>ctx.LineWidth</c> after <c>ctx.Scale(devicePx / 24)</c>). The view-box stroke itself when the size is not usable.
    /// </summary>
    public static double ViewBoxStroke(double viewBoxStroke, float devicePx)
    {
        float px = StrokePx((float)viewBoxStroke, devicePx);
        return px > 0f ? px * ViewBox / devicePx : viewBoxStroke;
    }
}
