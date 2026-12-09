using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Pure hit-rect helpers (STYLE-GUIDE 7.4 / 8, App. A D27, audit ST-03 / PX-10): hit = the snapped rect the control is drawn on,
/// half-open like the draw (a rect W px wide covers exactly W device px), and hover and click test the same rect.
/// </summary>
public static class UixHitTarget
{
    /// <summary>
    /// The whole-device-px rect a control baked at its layout size is drawn on (render px): left / top
    /// <see cref="UixPixel.RoundHalfUp(double)"/>, width / height rounded the same way, at least 1. Pass the render position
    /// (<c>Bounds.renderX</c> / <c>renderY</c>, which follow a render offset) and the outer size.
    /// </summary>
    public static UixRect Snapped(double x, double y, double width, double height)
    {
        double w = double.IsFinite(width) ? Math.Max(1.0, UixPixel.RoundHalfUp(width)) : 1.0;
        double h = double.IsFinite(height) ? Math.Max(1.0, UixPixel.RoundHalfUp(height)) : 1.0;
        return new UixRect((float)UixPixel.RoundHalfUp(x), (float)UixPixel.RoundHalfUp(y), (float)w, (float)h);
    }

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) lies in <paramref name="rect"/>: left / top inclusive, right / bottom exclusive; empty = never.</summary>
    public static bool Contains(UixRect rect, double x, double y)
        => rect.Width > 0f && rect.Height > 0f && x >= rect.X && x < rect.Right && y >= rect.Y && y < rect.Bottom;
}
