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
/// Everything the SDF shader needs for one shape draw call: geometry, linear gradient fill, border,
/// soft drop shadow and overall opacity. All lengths are render pixels (already GUI-scaled).
/// Colours are straight alpha; the shader premultiplies.
/// </summary>
public readonly record struct UixShapeStyle
{
    public UixRect Rect { get; init; }
    public UixCornerRadii Radii { get; init; }

    /// <summary>Gradient start colour (at the side the gradient comes from).</summary>
    public UixColor FillFrom { get; init; }

    /// <summary>Gradient end colour. Equal to <see cref="FillFrom"/> for a solid fill.</summary>
    public UixColor FillTo { get; init; }

    /// <summary>CSS linear-gradient angle in degrees: 180 = top to bottom, 90 = left to right.</summary>
    public float GradientAngleDegrees { get; init; }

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
    }

    public static UixShapeStyle Solid(UixRect rect, UixColor fill, float radius) => new()
    {
        Rect = rect,
        Radii = UixCornerRadii.All(radius),
        FillFrom = fill,
        FillTo = fill,
    };

    /// <summary>True when nothing would be visible (fully transparent fill, border and shadow, or zero opacity).</summary>
    public bool IsInvisible =>
        Opacity <= 0f
        || Rect.Width <= 0f || Rect.Height <= 0f
        || (FillFrom.A <= 0f && FillTo.A <= 0f
            && (BorderWidth <= 0f || BorderColor.A <= 0f)
            && (ShadowColor.A <= 0f));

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
