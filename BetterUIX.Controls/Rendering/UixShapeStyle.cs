using System;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Rendering;

/// <summary>Per-corner radii in render (framebuffer) pixels: top-left, top-right, bottom-right, bottom-left.</summary>
public readonly record struct UixCornerRadii(float TopLeft, float TopRight, float BottomRight, float BottomLeft)
{
    public static UixCornerRadii All(float radius) => new(radius, radius, radius, radius);

    /// <summary>Clamps every corner to half the shorter side (a "full" radius becomes a pill).</summary>
    public UixCornerRadii ClampTo(float width, float height)
    {
        float max = Math.Max(0f, Math.Min(width, height) * 0.5f);
        return new UixCornerRadii(
            Math.Clamp(TopLeft, 0f, max),
            Math.Clamp(TopRight, 0f, max),
            Math.Clamp(BottomRight, 0f, max),
            Math.Clamp(BottomLeft, 0f, max));
    }
}

/// <summary>
/// Per-corner chamfer (cut) sizes in render pixels: top-left, top-right, bottom-right, bottom-left. A cut of
/// <c>c</c> removes the corner with a 45-degree edge that meets both sides <c>c</c> pixels from the corner.
/// Zero (the default) leaves the corner as the radii define it. A square whose cuts are half its side is a diamond.
/// </summary>
public readonly record struct UixCornerCuts(float TopLeft, float TopRight, float BottomRight, float BottomLeft)
{
    public static UixCornerCuts All(float cut) => new(cut, cut, cut, cut);

    /// <summary>True when at least one corner is cut.</summary>
    public bool Any => TopLeft > 0f || TopRight > 0f || BottomRight > 0f || BottomLeft > 0f;

    /// <summary>Clamps every cut to half the shorter side (a square with "full" cuts becomes a diamond).</summary>
    public UixCornerCuts ClampTo(float width, float height)
    {
        float max = Math.Max(0f, Math.Min(width, height) * 0.5f);
        return new UixCornerCuts(
            Math.Clamp(TopLeft, 0f, max),
            Math.Clamp(TopRight, 0f, max),
            Math.Clamp(BottomRight, 0f, max),
            Math.Clamp(BottomLeft, 0f, max));
    }

    /// <summary>
    /// The cuts of the same chamfered outline offset by <paramref name="amount"/> render pixels (positive grows
    /// outwards, negative insets): a 45-degree cut's leg changes by <c>amount * (2 - sqrt 2)</c>. Uncut corners stay 0.
    /// </summary>
    public UixCornerCuts Offset(float amount)
    {
        float delta = amount * (2f - MathF.Sqrt(2f));
        static float O(float c, float d) => c > 0f ? Math.Max(0f, c + d) : 0f;
        return new UixCornerCuts(O(TopLeft, delta), O(TopRight, delta), O(BottomRight, delta), O(BottomLeft, delta));
    }
}

/// <summary>A rectangle in render pixels (origin top-left, y down).</summary>
public readonly record struct UixRect(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public float CenterX => X + Width * 0.5f;
    public float CenterY => Y + Height * 0.5f;

    public UixRect Inflate(float amount) => new(X - amount, Y - amount, Width + 2f * amount, Height + 2f * amount);

    public UixRect Offset(float dx, float dy) => new(X + dx, Y + dy, Width, Height);

    /// <summary>Whether the two rectangles overlap (touching edges do not count).</summary>
    public bool Intersects(UixRect other)
        => X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

    /// <summary>Whether <paramref name="other"/> lies completely inside this rectangle (edges included).</summary>
    public bool Contains(UixRect other)
        => other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;

    /// <summary>The overlap of the two rectangles (zero width / height when they do not overlap).</summary>
    public UixRect Intersect(UixRect other)
    {
        float x = Math.Max(X, other.X);
        float y = Math.Max(Y, other.Y);
        float right = Math.Min(Right, other.Right);
        float bottom = Math.Min(Bottom, other.Bottom);
        return new UixRect(x, y, Math.Max(0f, right - x), Math.Max(0f, bottom - y));
    }
}

/// <summary>
/// Everything the SDF shader needs for one shape draw call: geometry (radii and/or chamfered corners),
/// linear gradient fill, edge-darkening vignette, border, soft drop shadow and overall opacity. All lengths are render pixels (already GUI-scaled).
/// Colours are straight alpha; the shader premultiplies.
/// </summary>
public readonly record struct UixShapeStyle
{
    public UixRect Rect { get; init; }
    public UixCornerRadii Radii { get; init; }

    /// <summary>
    /// Chamfered corners (default: none). A corner with both a radius and a cut is their intersection, so a cut
    /// larger than the rounding hides it; chamfered shapes normally leave the radii at 0.
    /// </summary>
    public UixCornerCuts Cuts { get; init; }

    /// <summary>Gradient start colour (at the side the gradient comes from).</summary>
    public UixColor FillFrom { get; init; }

    /// <summary>Gradient end colour. Equal to <see cref="FillFrom"/> for a solid fill.</summary>
    public UixColor FillTo { get; init; }

    /// <summary>CSS linear-gradient angle in degrees: 180 = top to bottom, 90 = left to right.</summary>
    public float GradientAngleDegrees { get; init; }

    /// <summary>
    /// Edge darkening of the fill: the fill is mixed toward this colour by up to its alpha at the shape edge,
    /// fading to nothing <see cref="VignetteRange"/> of the way to the centre line. Transparent (the default) is off.
    /// Applied to the fill only (not the border or shadow).
    /// </summary>
    public UixColor VignetteColor { get; init; }

    /// <summary>
    /// How far inwards the vignette reaches, as a fraction (0..1) of the distance from the edge to the centre of the
    /// shorter axis. Only used when <see cref="VignetteColor"/> has alpha.
    /// </summary>
    public float VignetteRange { get; init; }

    public UixColor BorderColor { get; init; }
    public float BorderWidth { get; init; }

    public UixColor ShadowColor { get; init; }
    public float ShadowBlur { get; init; }
    public float ShadowOffsetX { get; init; }
    public float ShadowOffsetY { get; init; }

    /// <summary>Multiplies the whole result (fill, border and shadow).</summary>
    public float Opacity { get; init; }

    public UixShapeStyle()
    {
        Opacity = 1f;
        GradientAngleDegrees = 180f;
        VignetteRange = DefaultVignetteRange;
    }

    /// <summary>Default <see cref="VignetteRange"/>: like a radial vignette that is clear inside 35% of the radius.</summary>
    public const float DefaultVignetteRange = 0.65f;

    /// <summary>
    /// A solid fill over <paramref name="rect"/> (render pixels), edge-snapped to whole device pixels (STYLE-GUIDE §8.1 R2,
    /// R4): every divider, accent bar and hover fill built here lands on whole pixels. Whole-pixel rects come back unchanged.
    /// Use the <c>animScale</c> overload for a shape drawn under a scale animation (R7).
    /// </summary>
    public static UixShapeStyle Solid(UixRect rect, UixColor fill, float radius) => Solid(rect, fill, radius, 1f);

    /// <summary>
    /// <see cref="Solid(UixRect, UixColor, float)"/> for a shape drawn under a scale animation (<paramref name="animScale"/>,
    /// 1 at rest; e.g. a popover opening from 0.96, a slider halo growing): snapped only at rest (R7).
    /// </summary>
    public static UixShapeStyle Solid(UixRect rect, UixColor fill, float radius, float animScale) => new()
    {
        Rect = UixPixel.Snap(rect, animScale),
        Radii = UixCornerRadii.All(radius),
        FillFrom = fill,
        FillTo = fill,
    };

    /// <summary>
    /// This style with its <see cref="Rect"/> edge-snapped (R2; only at rest for <paramref name="animScale"/> != 1, R7). For
    /// shapes built with an object initialiser instead of <see cref="Solid(UixRect, UixColor, float)"/> or
    /// <c>UixVisual.ToShapeStyle</c>.
    /// </summary>
    public UixShapeStyle Snapped(float animScale = 1f) => this with { Rect = UixPixel.Snap(Rect, animScale) };

    /// <summary>True when nothing would be visible (fully transparent fill, border and shadow, or zero opacity).</summary>
    public bool IsInvisible =>
        Opacity <= 0f
        || Rect.Width <= 0f || Rect.Height <= 0f
        || (FillFrom.A <= 0f && FillTo.A <= 0f
            && (BorderWidth <= 0f || BorderColor.A <= 0f)
            && (ShadowColor.A <= 0f));

    /// <summary>True when the style draws a drop shadow (<see cref="ShadowColor"/> has alpha).</summary>
    public bool HasShadow => ShadowColor.A > 0f;

    /// <summary>True when the shape itself (fill or border) is visible, ignoring the shadow and <see cref="Opacity"/>.</summary>
    public bool HasBody => FillFrom.A > 0f || FillTo.A > 0f || (BorderWidth > 0f && BorderColor.A > 0f);

    /// <summary>
    /// This style with only its drop shadow (fill, vignette and border transparent): the shader then outputs exactly the shadow
    /// term of the full style (outside the shape only, like CSS box-shadow). Drawn without depth writes by <c>SdfShapeRenderer</c>
    /// so a mostly transparent shadow fringe never hides what later draws put under it.
    /// </summary>
    public UixShapeStyle ShadowOnly() => this with
    {
        FillFrom = FillFrom.WithAlpha(0f),
        FillTo = FillTo.WithAlpha(0f),
        VignetteColor = VignetteColor.WithAlpha(0f),
        BorderColor = BorderColor.WithAlpha(0f),
    };

    /// <summary>
    /// This style without its drop shadow (the fill, vignette and border only; its <see cref="ComputeQuad"/> then covers just the
    /// shape). Drawing <see cref="ShadowOnly"/> and then this composes the same pixels as the full style in one pass (premultiplied
    /// "over"; the shadow is zero inside the shape).
    /// </summary>
    public UixShapeStyle BodyOnly() => this with { ShadowColor = ShadowColor.WithAlpha(0f) };

    /// <summary>
    /// The quad that must be rasterised so the shadow and anti-aliased edge fit: the shape rect
    /// grown by the shadow blur plus offset, plus a small anti-aliasing margin.
    /// </summary>
    public UixRect ComputeQuad(float aaMargin = 2f)
    {
        float grow = aaMargin;
        if (ShadowColor.A > 0f)
        {
            grow += Math.Max(0f, ShadowBlur) + Math.Max(Math.Abs(ShadowOffsetX), Math.Abs(ShadowOffsetY));
        }
        return Rect.Inflate(grow);
    }

    /// <summary>
    /// Unit direction of the gradient in screen space (y down) for a CSS angle:
    /// 0deg points up, 90deg right, 180deg down.
    /// </summary>
    public static (float X, float Y) GradientDirection(float cssAngleDegrees)
    {
        float rad = cssAngleDegrees * (MathF.PI / 180f);
        return (MathF.Sin(rad), -MathF.Cos(rad));
    }
}
