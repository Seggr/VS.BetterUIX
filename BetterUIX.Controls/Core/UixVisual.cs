using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The animatable visual properties of an element in one interaction state (the "computed style").
/// Lengths are unscaled pixels; <see cref="ToShapeStyle"/> converts to render pixels.
/// </summary>
public readonly record struct UixVisual
{
    public UixColor FillFrom { get; init; }
    public UixColor FillTo { get; init; }
    public float GradientAngle { get; init; }
    public UixColor BorderColor { get; init; }
    public float BorderWidth { get; init; }
    public UixColor TextColor { get; init; }
    public float Radius { get; init; }

    /// <summary>Elevation level 0..4 (fractional values blend between shadow tokens).</summary>
    public float Elevation { get; init; }

    /// <summary>Vertical translation (negative = lift up), like a CSS translateY.</summary>
    public float OffsetY { get; init; }

    public float Opacity { get; init; }

    public UixVisual()
    {
        GradientAngle = 180f;
        Opacity = 1f;
    }

    /// <summary>Sets a solid fill (both gradient stops equal).</summary>
    public UixVisual WithFill(UixColor fill) => this with { FillFrom = fill, FillTo = fill };

    /// <summary>Sets a linear gradient fill.</summary>
    public UixVisual WithGradient(UixColor from, UixColor to, float angle = 180f)
        => this with { FillFrom = from, FillTo = to, GradientAngle = angle };

    public static UixVisual Lerp(UixVisual a, UixVisual b, float t)
    {
        // t may leave 0..1 for overshooting easings; colours clamp, lengths may overshoot (that is the point).
        static float L(float x, float y, float t) => x + (y - x) * t;
        return new UixVisual
        {
            FillFrom = UixColor.Lerp(a.FillFrom, b.FillFrom, t),
            FillTo = UixColor.Lerp(a.FillTo, b.FillTo, t),
            GradientAngle = L(a.GradientAngle, b.GradientAngle, t),
            BorderColor = UixColor.Lerp(a.BorderColor, b.BorderColor, t),
            BorderWidth = Math.Max(0f, L(a.BorderWidth, b.BorderWidth, t)),
            TextColor = UixColor.Lerp(a.TextColor, b.TextColor, t),
            Radius = Math.Max(0f, L(a.Radius, b.Radius, t)),
            Elevation = Math.Max(0f, L(a.Elevation, b.Elevation, t)),
            OffsetY = L(a.OffsetY, b.OffsetY, t),
            Opacity = Math.Clamp(L(a.Opacity, b.Opacity, t), 0f, 1f),
        };
    }

    /// <summary>
    /// Applies <see cref="OffsetY"/> to a layout rectangle in render pixels, as a whole device-pixel shift
    /// (<see cref="OffsetPx"/>; STYLE-GUIDE R1 / R2, audit PX-10): body, label and icon move together by the same whole pixels.
    /// </summary>
    public UixRect Translate(UixRect layoutRect, float guiScale) => layoutRect.Offset(0f, OffsetPx(guiScale));

    /// <summary>
    /// <see cref="OffsetY"/> (press +1, card lift -2 ...) in whole device px at <paramref name="guiScale"/>:
    /// <c>RoundHalfUp(OffsetY * guiScale)</c>. Also the vertical shift of the element's hit area (<c>UixElement</c>).
    /// </summary>
    public float OffsetPx(float guiScale) => UixPixel.RoundHalfUp(OffsetY * guiScale);

    /// <summary>
    /// Builds the SDF draw call for this visual over <paramref name="layoutRect"/> (render pixels), pixel-snapped: the
    /// translated rect is edge-snapped (STYLE-GUIDE R2, R4) and the border is <see cref="UixPixel.Line"/> wide (R3).
    /// </summary>
    public UixShapeStyle ToShapeStyle(UixRect layoutRect, UixTheme theme, float guiScale)
        => ToShapeStyle(layoutRect, theme, guiScale, 1f);

    /// <summary>
    /// <see cref="ToShapeStyle(UixRect, UixTheme, float)"/> for a shape drawn under a scale animation
    /// (<paramref name="animScale"/>, 1 at rest; e.g. a popover opening from 0.96): the rect is snapped only at rest (R7).
    /// </summary>
    public UixShapeStyle ToShapeStyle(UixRect layoutRect, UixTheme theme, float guiScale, float animScale)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixShadowToken shadow = theme.Elevation.Sample(Elevation);
        UixColor shadowColor = theme.Colors.Shadow.WithAlpha(theme.Colors.Shadow.A * shadow.Alpha);
        return new UixShapeStyle
        {
            Rect = UixPixel.Snap(Translate(layoutRect, guiScale), animScale),
            Radii = UixCornerRadii.All(Radius * guiScale),
            FillFrom = FillFrom,
            FillTo = FillTo,
            GradientAngleDegrees = GradientAngle,
            BorderColor = BorderColor,
            BorderWidth = UixPixel.Line(BorderWidth, guiScale),
            ShadowColor = shadowColor,
            ShadowBlur = shadow.Blur * guiScale,
            ShadowOffsetX = 0f,
            ShadowOffsetY = shadow.OffsetY * guiScale,
            Opacity = Opacity,
        };
    }
}

/// <summary>Focus ring geometry (CSS: ring-2 ring-offset-2).</summary>
public static class UixFocusRing
{
    public const float Width = 2f;
    public const float Offset = 2f;

    /// <summary>
    /// CSS <c>outline-offset</c> of the rings drawn inside an item (-2px: the ring's outer edge on the item's edge), used with
    /// <see cref="ShrinkFor"/> by elements that draw their own ring with <see cref="Build(UixRect, float, UixTheme, float, float)"/>.
    /// </summary>
    public const float InsideOutlineOffset = -2f;

    /// <summary>
    /// How far (unscaled, per side) to shrink an item rect before <see cref="Build(UixRect, float, UixTheme, float, float)"/> so the
    /// ring sits where CSS <c>outline-offset: <paramref name="outlineOffset"/>px</c> puts it (<see cref="Build(UixRect, float, UixTheme, float, float)"/>
    /// itself draws at <see cref="Offset"/>): 0 for the default offset, 2 for 0, 4 for <see cref="InsideOutlineOffset"/>.
    /// </summary>
    public static float ShrinkFor(float outlineOffset) => Offset - outlineOffset;

    /// <summary>
    /// Builds the ring draw call around <paramref name="shapeRect"/> (render pixels, already translated).
    /// <paramref name="strength"/> 0..1 fades the ring in and out.
    /// </summary>
    public static UixShapeStyle Build(UixRect shapeRect, float radius, UixTheme theme, float guiScale, float strength)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return Build(shapeRect, radius, theme.Colors.FocusRing, guiScale, strength);
    }

    /// <summary>Same as the theme overload, with an explicit ring colour (e.g. the error ring of an invalid input).</summary>
    /// <remarks>
    /// Pixel-snapped: the shape rect is edge-snapped (R2), the ring is <see cref="UixPixel.Line"/> wide (R3) and the gap is a
    /// whole pixel count, so the ring's edges land on whole pixels at every GUI scale.
    /// </remarks>
    public static UixShapeStyle Build(UixRect shapeRect, float radius, UixColor color, float guiScale, float strength)
        => Build(shapeRect, radius, color, guiScale, strength, 1f);

    /// <summary>
    /// <see cref="Build(UixRect, float, UixColor, float, float)"/> for a ring drawn under a scale animation
    /// (<paramref name="animScale"/>, 1 at rest; e.g. the active row of an opening <c>UixMenuPanel</c>): the shape rect is
    /// snapped only at rest (R7); the ring width and gap stay whole pixels.
    /// </summary>
    public static UixShapeStyle Build(UixRect shapeRect, float radius, UixColor color, float guiScale, float strength, float animScale)
    {
        float grow = Grow(guiScale);
        UixColor ring = color.MultiplyAlpha(Math.Clamp(strength, 0f, 1f));
        return new UixShapeStyle
        {
            Rect = UixPixel.Snap(shapeRect, animScale).Inflate(grow),
            Radii = UixCornerRadii.All(radius * guiScale + grow),
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = ring,
            BorderWidth = UixPixel.Line(Width, guiScale),
            ShadowColor = UixColor.Transparent,
        };
    }

    /// <summary>
    /// The inset ring (STYLE-GUIDE 10.1, App. A D23): drawn inside <paramref name="itemRect"/> (render pixels), its outer edge on the
    /// item's snapped edge, <see cref="UixPixel.Line"/> of <see cref="Width"/> wide, for items whose neighbours or clip would cut an
    /// outset ring (list rows, nav items, tab strips). <paramref name="radius"/> is the item's unscaled corner radius.
    /// </summary>
    public static UixShapeStyle Inset(UixRect itemRect, float radius, UixColor color, float guiScale, float strength)
        => new()
        {
            Rect = UixPixel.Snap(itemRect),
            Radii = UixCornerRadii.All(Math.Max(0f, radius) * guiScale),
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = color.MultiplyAlpha(Math.Clamp(strength, 0f, 1f)),
            BorderWidth = UixPixel.Line(Width, guiScale),
            ShadowColor = UixColor.Transparent,
        };

    /// <summary>
    /// How far the ring's outer edge lies outside the shape, in whole device px: the ring width
    /// (<see cref="UixPixel.Line"/> of <see cref="Width"/>) plus the rounded <see cref="Offset"/> gap (R1, R3).
    /// </summary>
    public static float Grow(float guiScale)
        => UixPixel.Line(Width, guiScale) + UixPixel.RoundHalfUp(Offset * guiScale);

    /// <summary>
    /// Turns a ring from <see cref="Build"/> into one around a chamfered shape whose corners are cut by
    /// <paramref name="cut"/> unscaled pixels: the ring's cuts are the shape's cuts offset outwards by the ring's
    /// growth, so the ring stays parallel to the 45-degree edges.
    /// </summary>
    public static UixShapeStyle Chamfer(UixShapeStyle ring, float cut, float guiScale)
        => ring with
        {
            Radii = default,
            Cuts = UixCornerCuts.All(cut * guiScale).Offset(Grow(guiScale)),
        };
}
