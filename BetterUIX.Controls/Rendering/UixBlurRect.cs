using System;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// A blur rectangle that is safe to hand to cairo-sharp's <c>ImageSurface.BlurPartial(range, edge, x1, y1, x2, y2)</c> /
/// <c>BlurFull(range)</c>. Those run <c>Cairo.GaussianBlur</c> over the raw pixel pointer, indexed <c>row * width + column</c>
/// with NO bounds checks: the last four arguments are corners (x1, y1, x2, y2 - not a width and height), they are never clamped
/// to the surface, and each of the three box-blur passes writes <c>2r + 1</c> pixels per row/column even when the rectangle is
/// narrower or shorter than that. Any of those writes one int (or more) past the native pixel buffer on the last row:
/// silent heap corruption, a crash to desktop with no log. <see cref="TryClamp"/> clamps the corners to the surface and refuses
/// a rectangle too small for the kernel (the caller then skips the blur). Pure maths, no game state; the kernel radius mirrors
/// <c>GaussianBlur.boxesForGauss(sigma, 3)</c> and the range clamp of <c>SurfaceTransformBlur</c> (cairo-sharp, VS 1.22.7).
/// </summary>
public readonly record struct UixBlurRect(int X1, int Y1, int X2, int Y2)
{
    /// <summary>Number of box-blur passes cairo-sharp's Gaussian approximation runs (<c>boxesForGauss(r, 3)</c>).</summary>
    public const int BoxPasses = 3;

    public int Width => X2 - X1;

    public int Height => Y2 - Y1;

    /// <summary>
    /// Clamps the corners (x1, y1) - (x2, y2) to a <paramref name="surfaceWidth"/> x <paramref name="surfaceHeight"/> surface and
    /// returns false when nothing safe is left to blur: an unusable surface or range, an empty rectangle, or one narrower or
    /// shorter than the kernel (<see cref="MinExtent"/>), which cairo-sharp would overrun even inside the surface (a tiny dialog
    /// whose region below the title bar is only a few rows tall faults in vanilla's own call too).
    /// </summary>
    public static bool TryClamp(int surfaceWidth, int surfaceHeight, double range, int x1, int y1, int x2, int y2, out UixBlurRect rect)
    {
        rect = default;
        if (surfaceWidth <= 0 || surfaceHeight <= 0 || !double.IsFinite(range))
        {
            return false;
        }
        int cx1 = Math.Clamp(x1, 0, surfaceWidth);
        int cy1 = Math.Clamp(y1, 0, surfaceHeight);
        int cx2 = Math.Clamp(x2, 0, surfaceWidth);
        int cy2 = Math.Clamp(y2, 0, surfaceHeight);
        int min = MinExtent(surfaceWidth, surfaceHeight, range);
        if (cx2 - cx1 < min || cy2 - cy1 < min)
        {
            return false;
        }
        rect = new UixBlurRect(cx1, cy1, cx2, cy2);
        return true;
    }

    /// <summary>Whether <c>BlurFull(range)</c> on a surface of this size stays inside its pixel buffer.</summary>
    public static bool CanBlurFull(int surfaceWidth, int surfaceHeight, double range)
        => TryClamp(surfaceWidth, surfaceHeight, range, 0, 0, surfaceWidth, surfaceHeight, out _);

    /// <summary>
    /// The range cairo-sharp actually blurs with: <c>Math.Min(range, Math.Min(w, h) / 2 - 1.5)</c> (integer halving, as in
    /// <c>SurfaceTransformBlur.BlurPartial</c> / <c>BlurFull</c>).
    /// </summary>
    public static double EffectiveRange(int surfaceWidth, int surfaceHeight, double range)
        => Math.Min(range, (double)(Math.Min(surfaceWidth, surfaceHeight) / 2) - 1.5);

    /// <summary>Smallest rectangle width and height the blur stays inside: <c>2r + 1</c> for the widest box radius r.</summary>
    public static int MinExtent(int surfaceWidth, int surfaceHeight, double range)
        => 2 * MaxBoxRadius(EffectiveRange(surfaceWidth, surfaceHeight, range)) + 1;

    /// <summary>
    /// The widest box radius of cairo-sharp's three-box Gaussian approximation for <paramref name="sigma"/>: a line-for-line
    /// port of <c>GaussianBlur.boxesForGauss(sigma, 3)</c> (box sizes wl / wl + 2, radius (size - 1) / 2), banker's
    /// <see cref="Math.Round(double)"/> included.
    /// </summary>
    public static int MaxBoxRadius(double sigma)
    {
        const int n = BoxPasses;
        int wl = (int)Math.Floor(Math.Sqrt(12.0 * sigma * sigma / n + 1.0));
        if (wl % 2 == 0)
        {
            wl--;
        }
        int wu = wl + 2;
        double m = Math.Round((12.0 * sigma * sigma - n * wl * wl - 4 * n * wl - 3 * n) / (-4 * wl - 4));
        // Box i is wl when i < m, else wu: the widest is wu unless every box is wl.
        int widest = n - 1 < m ? wl : wu;
        return (widest - 1) / 2;
    }
}
