using System;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// The one pixel-snapping helper (docs/STYLE-GUIDE.md §8, TODO-0220): every device-pixel position, size and line width the
/// library produces goes through these functions, so all draw paths (SDF shapes, Cairo fills, text and icon textures) round
/// the same way. Pure maths, no game state. The playground mirrors it in <c>playground/js/pixel.js</c> (same names in
/// camelCase); keep both in sync.
/// </summary>
public static class UixPixel
{
    /// <summary>Thinnest line drawn in device pixels (R3): a visible line is never thinner than this.</summary>
    public const float MinLineWidth = 1f;

    /// <summary>GUI scale used when the engine reports an unusable one (NaN, infinity, or at most <see cref="MinScale"/>; §9.1).</summary>
    public const float FallbackScale = 1f;

    /// <summary>
    /// Smallest GUI scale <see cref="SafeScale(float)"/> accepts: a scale at or below it is treated as unusable (it would blow
    /// up <c>x / scale</c> divisions) and replaced by <see cref="FallbackScale"/>. Matches the former <c>scale &gt; 0.01</c>
    /// guards of <c>UixModsScreenLayout.SafeScale</c> / <c>ModsPaint</c>.
    /// </summary>
    public const float MinScale = 0.01f;

    /// <summary><see cref="MinScale"/> as the exact double 0.01, for the double <see cref="SafeScale(double)"/>.</summary>
    private const double MinScaleDouble = 0.01;

    /// <summary>
    /// How far an animation scale may be from 1 and still count as "at rest" (R7, the threshold of
    /// <c>UixTextTexture.RenderScaled</c>): at rest snapped, otherwise drawn unsnapped so motion stays smooth.
    /// </summary>
    public const float RestEpsilon = 0.0005f;

    /// <summary>
    /// R1: rounds to the nearest whole pixel with halves going up (2.5 to 3, -2.5 to -2). Unlike banker's
    /// <see cref="MathF.Round(float)"/> it commutes with whole-pixel translation (<c>R(v + n) = R(v) + n</c>), so a label
    /// moving with its body by n px moves exactly n px. Computed exactly as <c>r = floor(v); v - r &gt;= 0.5 ? r + 1 : r</c>
    /// (<c>v - floor(v)</c> is exact), not <c>floor(v + 0.5)</c>, whose addition rounds up just below a half
    /// (0.49999997f + 0.5f == 1f). Same form as the JS port. NaN and infinities pass through.
    /// </summary>
    public static float RoundHalfUp(float v)
    {
        float r = MathF.Floor(v);
        return v - r >= 0.5f ? r + 1f : r + 0f; // + 0 turns -0 into +0, as floor(v + 0.5) did
    }

    /// <summary>
    /// R1 for double-precision Cairo and bounds coordinates, same exact form as the float overload
    /// (0.49999999999999994 gives 0, where <c>floor(v + 0.5)</c> gives 1).
    /// </summary>
    public static double RoundHalfUp(double v)
    {
        double r = Math.Floor(v);
        return v - r >= 0.5 ? r + 1.0 : r + 0.0; // + 0 turns -0 into +0, as floor(v + 0.5) did
    }

    /// <summary>
    /// R2: snaps the edges of <paramref name="r"/> (device pixels), not its centre: <c>left = R(x)</c>, <c>top = R(y)</c>,
    /// <c>right = R(x + w)</c>, <c>bottom = R(y + h)</c>; the width and height are the differences of the snapped edges, so
    /// adjacent rects sharing an edge stay seamless. Whole-pixel rects come back unchanged.
    /// </summary>
    public static UixRect Snap(UixRect r)
    {
        float left = RoundHalfUp(r.X);
        float top = RoundHalfUp(r.Y);
        return new UixRect(left, top, RoundHalfUp(r.X + r.Width) - left, RoundHalfUp(r.Y + r.Height) - top);
    }

    /// <summary>
    /// R7 + R2: <see cref="Snap(UixRect)"/> at rest; <paramref name="r"/> unchanged while <paramref name="animScale"/> is
    /// animating (see <see cref="IsAtRest"/>).
    /// </summary>
    public static UixRect Snap(UixRect r, float animScale) => IsAtRest(animScale) ? Snap(r) : r;

    /// <summary>
    /// R3 (App. A D2): device-pixel width of a line that is <paramref name="unscaled"/> GUI units wide at GUI scale
    /// <paramref name="scale"/>: <c>max(1, RoundHalfUp(unscaled * scale))</c>. A width of zero or less (or NaN) means "no line"
    /// and returns 0, so a borderless visual stays borderless. The scale is used as given (pass a
    /// <see cref="SafeScale"/>-sanitised one); a non-finite product gives the 1 px minimum.
    /// </summary>
    public static float Line(float unscaled, float scale)
    {
        if (!(unscaled > 0f))
        {
            return 0f;
        }
        float px = RoundHalfUp(unscaled * scale);
        return float.IsFinite(px) && px > MinLineWidth ? px : MinLineWidth;
    }

    /// <summary>
    /// R5: how far to inset the path of a Cairo stroke that is <paramref name="lineWidth"/> device px wide so the stroke lies
    /// inside a snapped edge: <c>lw / 2</c> (an odd width lands on .5, which Cairo rasterises crisp). Zero for no line.
    /// </summary>
    public static float StrokeInset(float lineWidth) => lineWidth > 0f ? lineWidth * 0.5f : 0f;

    /// <summary>R5 for double-precision Cairo widths: <c>lw / 2</c>, zero for no line.</summary>
    public static double StrokeInset(double lineWidth) => lineWidth > 0.0 ? lineWidth * 0.5 : 0.0;

    /// <summary>
    /// R6 + R7: a device-pixel position (texture top-left, rect edge): <see cref="RoundHalfUp(float)"/> at rest,
    /// <paramref name="v"/> unchanged while <paramref name="animScale"/> animates (popup open 0.96 to 1, slider drag 1.08 ...).
    /// </summary>
    public static float Position(float v, float animScale = 1f) => IsAtRest(animScale) ? RoundHalfUp(v) : v;

    /// <summary>
    /// R6: top-left of something <paramref name="size"/> device px long (a texture's whole-pixel width or height) centred on
    /// <paramref name="center"/>: <c>R(center - size / 2)</c> at rest, unrounded while <paramref name="animScale"/> animates (R7).
    /// </summary>
    public static float Center(float center, float size, float animScale = 1f) => Position(center - size * 0.5f, animScale);

    /// <summary>
    /// R9: offset that centres <paramref name="size"/> inside <paramref name="container"/> in whole UNSCALED units, for
    /// values written to <c>fixed*</c> bounds: <c>floor((container - size) / 2)</c> (an odd leftover puts the extra unit after
    /// the element). Negative when the element is larger than the container.
    /// </summary>
    public static float CenterUnscaled(float container, float size) => MathF.Floor((container - size) * 0.5f);

    /// <summary>R9 for double-precision bounds (<c>ElementBounds.fixed*</c> are doubles): <c>floor((container - size) / 2)</c>.</summary>
    public static double CenterUnscaled(double container, double size) => Math.Floor((container - size) * 0.5);

    /// <summary>
    /// §9.1 (App. A D10): the one GUI-scale sanitiser: <paramref name="raw"/> when finite and greater than
    /// <see cref="MinScale"/> (0.01), else <see cref="FallbackScale"/> (1). Replaces the copied <c>scale &gt; 0 ? scale : 1</c>
    /// ternaries.
    /// </summary>
    public static float SafeScale(float raw) => float.IsFinite(raw) && raw > MinScale ? raw : FallbackScale;

    /// <summary>
    /// §9.1 for double-precision callers (bounds maths): <paramref name="raw"/> when finite and &gt; <see cref="MinScale"/>,
    /// else 1. Compares against the exact double 0.01 (not the widened float const, 0.0099999998), so a double 0.01 falls
    /// back like the float one; both overloads agree on every float input, and the JS port (doubles) matches this overload.
    /// </summary>
    public static double SafeScale(double raw) => double.IsFinite(raw) && raw > MinScaleDouble ? raw : FallbackScale;

    /// <summary>R7: whether an animation scale is at rest (within <see cref="RestEpsilon"/> of 1), so drawing may snap.</summary>
    public static bool IsAtRest(float animScale) => MathF.Abs(animScale - 1f) < RestEpsilon;

    /// <summary>
    /// R13: pitch of a stack of equal elements, <paramref name="unscaledSize"/> long with <paramref name="unscaledGap"/>
    /// between them (GUI units), starting at <paramref name="origin"/> (device px) at GUI scale <paramref name="scale"/>.
    /// Size and gap are each rounded first (<c>h = R(size * s)</c>, <c>g = R(gap * s)</c>), the origin is rounded, and the
    /// elements are placed by accumulating the whole-pixel pitch, so every gap is equal.
    /// </summary>
    public static UixPixelStack Stack(float origin, float unscaledSize, float unscaledGap, float scale)
        => new(RoundHalfUp(origin), RoundHalfUp(unscaledSize * scale), RoundHalfUp(unscaledGap * scale));
}

/// <summary>
/// A stack of equal elements on whole device pixels (STYLE-GUIDE R13, built by <see cref="UixPixel.Stack"/>):
/// <see cref="Origin"/>, element <see cref="Size"/> and <see cref="Gap"/> are whole pixels.
/// </summary>
public readonly record struct UixPixelStack(float Origin, float Size, float Gap)
{
    /// <summary>Distance from one element's start to the next: <c>Size + Gap</c>.</summary>
    public float Pitch => Size + Gap;

    /// <summary>Start (top or left) of element <paramref name="index"/>: <c>Origin + index * Pitch</c>.</summary>
    public float Start(int index) => Origin + index * Pitch;

    /// <summary>Extent of <paramref name="count"/> elements: <c>count * Size + (count - 1) * Gap</c>; 0 for no elements.</summary>
    public float Total(int count) => count <= 0 ? 0f : count * Size + (count - 1) * Gap;
}
