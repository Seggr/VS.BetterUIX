using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The one way layout rectangles become <c>ElementBounds.Fixed</c> bounds (docs/STYLE-GUIDE.md §8.1 R9, §9.4, audit PX-07 /
/// PX-08). Edges are snapped, not the size (R2): <c>left = R(x)</c>, <c>right = R(x + w)</c>, <c>width = right - left</c>, so
/// neighbours that share an edge stay seamless.
/// <list type="bullet">
/// <item>Unscaled layouts (tier C windows): <see cref="Of(UixRect)"/> writes whole UNSCALED units (R9). Layouts that centre use
/// <see cref="UixPixel.CenterUnscaled(float, float)"/> (floor); this is the safety net at the hand-over to the engine.</item>
/// <item>Screen-px layouts (§9.4 menu / pause / drawer): <see cref="OfScreen"/> rounds the edges in DEVICE px first and then
/// divides by the scale, so the engine's <c>scaled(fixed)</c> lands back on exactly those whole pixels. Rounding to whole
/// units instead would put a stack computed with <see cref="UixPixel.Stack"/> back on an uneven device-px pitch (R13).</item>
/// </list>
/// </summary>
public static class UixFixedBounds
{
    /// <summary><paramref name="rect"/> (unscaled units) on whole units (R2 edges, R9).</summary>
    public static UixRect Snap(UixRect rect) => UixPixel.Snap(rect);

    /// <summary>
    /// A screen-pixel rectangle (device px, e.g. from a menu <c>Compute</c>) in unscaled units for <c>fixed*</c>: the edges
    /// snapped to whole device px (R2), then divided by the GUI scale (<see cref="UixPixel.SafeScale(float)"/>-sanitised), so
    /// <c>fixed * scale</c> is a whole device pixel again (§9.4 "rounded" conversion; keeps R13 stacks on their pitch).
    /// </summary>
    public static UixRect FromScreen(UixRect screen, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        UixRect r = UixPixel.Snap(screen);
        return new UixRect(r.X / s, r.Y / s, r.Width / s, r.Height / s);
    }

    /// <summary><c>ElementBounds.Fixed</c> of <paramref name="rect"/> (unscaled units), edge-snapped to whole units.</summary>
    public static ElementBounds Of(UixRect rect)
    {
        UixRect r = Snap(rect);
        return ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);
    }

    /// <summary><c>ElementBounds.Fixed</c> of <paramref name="rect"/> offset by an origin (unscaled units), edge-snapped.</summary>
    public static ElementBounds Of(double originX, double originY, UixRect rect)
        => Of(rect.Offset((float)originX, (float)originY));

    /// <summary>
    /// <c>ElementBounds.Fixed</c> of a screen-pixel rectangle: <see cref="FromScreen"/>, divided in double precision so
    /// <c>scaled(fixed)</c> reproduces the whole device pixels as closely as the engine's doubles allow.
    /// </summary>
    public static ElementBounds OfScreen(UixRect screen, float scale)
    {
        double s = UixPixel.SafeScale(scale);
        UixRect r = UixPixel.Snap(screen);
        return ElementBounds.Fixed(r.X / s, r.Y / s, r.Width / s, r.Height / s);
    }
}
