using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixVisualTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static UixVisual A => new UixVisual
    {
        TextColor = UixColor.Black,
        BorderColor = UixColor.Black,
        BorderWidth = 1f,
        Radius = 2f,
        Elevation = 0f,
        OffsetY = 0f,
        Opacity = 0.4f,
    }.WithGradient(UixColor.Black, UixColor.Black, 90f);

    private static UixVisual B => new UixVisual
    {
        TextColor = UixColor.White,
        BorderColor = UixColor.White,
        BorderWidth = 3f,
        Radius = 6f,
        Elevation = 2f,
        OffsetY = 2f,
        Opacity = 1f,
    }.WithGradient(UixColor.White, UixColor.White, 180f);

    [Fact]
    public void Defaults_GradientAngle180AndOpacity1()
    {
        var v = new UixVisual();
        Assert.Equal(180f, v.GradientAngle);
        Assert.Equal(1f, v.Opacity);
    }

    [Fact]
    public void WithFill_And_WithGradient()
    {
        var red = new UixColor(1f, 0f, 0f);
        UixVisual solid = new UixVisual().WithFill(red);
        Assert.Equal(red, solid.FillFrom);
        Assert.Equal(red, solid.FillTo);
        Assert.Equal(180f, solid.GradientAngle);

        UixVisual grad = new UixVisual().WithGradient(UixColor.Black, UixColor.White, 45f);
        Assert.Equal(UixColor.Black, grad.FillFrom);
        Assert.Equal(UixColor.White, grad.FillTo);
        Assert.Equal(45f, grad.GradientAngle);
    }

    [Fact]
    public void Lerp_EndpointsReturnInputs()
    {
        Assert.Equal(A, UixVisual.Lerp(A, B, 0f));
        Assert.Equal(B, UixVisual.Lerp(A, B, 1f));
    }

    [Fact]
    public void Lerp_Midpoint()
    {
        UixVisual m = UixVisual.Lerp(A, B, 0.5f);
        Assert.Equal(0.5f, m.FillFrom.R, 5);
        Assert.Equal(0.5f, m.FillTo.G, 5);
        Assert.Equal(0.5f, m.TextColor.B, 5);
        Assert.Equal(0.5f, m.BorderColor.R, 5);
        Assert.Equal(135f, m.GradientAngle, 4);
        Assert.Equal(2f, m.BorderWidth, 5);
        Assert.Equal(4f, m.Radius, 5);
        Assert.Equal(1f, m.Elevation, 5);
        Assert.Equal(1f, m.OffsetY, 5);
        Assert.Equal(0.7f, m.Opacity, 5);
    }

    [Fact]
    public void Lerp_Overshoot_LengthsOvershootColoursAndOpacityClamp()
    {
        UixVisual over = UixVisual.Lerp(A, B, 1.5f);
        Assert.Equal(3f, over.OffsetY, 5);
        Assert.Equal(8f, over.Radius, 5);
        Assert.Equal(UixColor.White, over.FillFrom);
        Assert.Equal(1f, over.Opacity);

        UixVisual under = UixVisual.Lerp(A, B, -1f);
        Assert.Equal(0f, under.BorderWidth); // 1 + 2 * -1 = -1, floored at 0
        Assert.Equal(0f, under.Radius);      // 2 + 4 * -1 = -2, floored at 0
        Assert.Equal(0f, under.Elevation);
        Assert.Equal(-2f, under.OffsetY, 5);
        Assert.Equal(0f, under.Opacity);     // 0.4 - 0.6 = -0.2, clamped
        Assert.Equal(UixColor.Black, under.FillFrom);
    }

    [Fact]
    public void Translate_AppliesScaledOffsetY()
    {
        var v = new UixVisual { OffsetY = -2f };
        Assert.Equal(new UixRect(10f, 6f, 100f, 40f), v.Translate(new UixRect(10f, 10f, 100f, 40f), 2f));
    }

    [Fact]
    public void ToShapeStyle_ScalesLengthsAndSamplesElevation()
    {
        var v = new UixVisual
        {
            BorderColor = UixColor.White,
            BorderWidth = 1f,
            Radius = 6f,
            Elevation = 2f,
            OffsetY = -2f,
            Opacity = 0.8f,
        }.WithGradient(UixColor.Black, UixColor.White, 90f);

        UixShapeStyle s = v.ToShapeStyle(new UixRect(10f, 10f, 100f, 40f), Theme, 2f);

        Assert.Equal(new UixRect(10f, 6f, 100f, 40f), s.Rect);
        Assert.Equal(UixCornerRadii.All(12f), s.Radii);
        Assert.Equal(2f, s.BorderWidth);
        Assert.Equal(UixColor.White, s.BorderColor);
        Assert.Equal(UixColor.Black, s.FillFrom);
        Assert.Equal(UixColor.White, s.FillTo);
        Assert.Equal(90f, s.GradientAngleDegrees);
        Assert.Equal(0.8f, s.Opacity);
        Assert.Equal(16f, s.ShadowBlur, 4);       // level 2 blur 8 * 2
        Assert.Equal(6f, s.ShadowOffsetY, 4);     // level 2 offset 3 * 2
        Assert.Equal(0f, s.ShadowOffsetX);
        Assert.Equal(0.35f, s.ShadowColor.A, 5);
        Assert.Equal(0f, s.ShadowColor.R);
    }

    [Fact]
    public void ToShapeStyle_FractionalElevationAndShadowAlphaMultiply()
    {
        UixTheme theme = Theme with { Colors = Theme.Colors with { Shadow = new UixColor(0f, 0f, 0f, 0.5f) } };
        var v = new UixVisual { Elevation = 1.5f };
        UixShapeStyle s = v.ToShapeStyle(new UixRect(0f, 0f, 10f, 10f), theme, 2f);
        Assert.Equal(11f, s.ShadowBlur, 4);              // (3 + 8) / 2 * 2
        Assert.Equal(4f, s.ShadowOffsetY, 4);            // (1 + 3) / 2 * 2
        Assert.Equal(0.5f * 0.325f, s.ShadowColor.A, 5);
    }

    [Fact]
    public void ToShapeStyle_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new UixVisual().ToShapeStyle(default, null!, 1f));
    }

    [Fact]
    public void FocusRing_Build_GeometryAndColour()
    {
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(10f, 10f, 100f, 40f), 6f, Theme, 2f, 1f);
        // grow = (Width 2 + Offset 2) * 2 = 8
        Assert.Equal(new UixRect(2f, 2f, 116f, 56f), ring.Rect);
        Assert.Equal(UixCornerRadii.All(20f), ring.Radii);
        Assert.Equal(4f, ring.BorderWidth);
        Assert.Equal(Theme.Colors.FocusRing, ring.BorderColor);
        Assert.Equal(UixColor.Transparent, ring.FillFrom);
        Assert.Equal(UixColor.Transparent, ring.FillTo);
        Assert.Equal(UixColor.Transparent, ring.ShadowColor);
        Assert.Equal(1f, ring.Opacity);
        Assert.False(ring.IsInvisible);
    }

    [Theory]
    [InlineData(0.5f, 0.5f)]
    [InlineData(2f, 1f)]
    [InlineData(-1f, 0f)]
    public void FocusRing_Build_StrengthFadesAndClamps(float strength, float expectedAlpha)
    {
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(0f, 0f, 10f, 10f), 0f, Theme, 1f, strength);
        Assert.Equal(expectedAlpha, ring.BorderColor.A, 5);
    }

    [Fact]
    public void FocusRing_Build_ZeroStrengthIsInvisible()
    {
        Assert.True(UixFocusRing.Build(new UixRect(0f, 0f, 10f, 10f), 0f, Theme, 1f, 0f).IsInvisible);
    }

    [Theory]
    [InlineData(UixFocusRing.InsideOutlineOffset, 4f)]
    [InlineData(0f, 2f)]
    [InlineData(UixFocusRing.Offset, 0f)]
    public void FocusRing_ShrinkFor_MatchesCssOutlineOffset(float outlineOffset, float expected)
    {
        Assert.Equal(expected, UixFocusRing.ShrinkFor(outlineOffset));
    }

    [Fact]
    public void FocusRing_Build_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixFocusRing.Build(default, 0f, null!, 1f, 1f));
    }

    [Fact]
    public void FocusRing_BuildExplicitColour_GeometryAndColour()
    {
        UixColor red = new UixColor(1f, 0f, 0f, 1f);
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(10f, 10f, 100f, 40f), 6f, red, 2f, 1f);
        Assert.Equal(new UixRect(2f, 2f, 116f, 56f), ring.Rect);
        Assert.Equal(UixCornerRadii.All(20f), ring.Radii);
        Assert.Equal(4f, ring.BorderWidth);
        Assert.Equal(red, ring.BorderColor);
        Assert.Equal(UixColor.Transparent, ring.FillFrom);
        Assert.Equal(UixColor.Transparent, ring.FillTo);
        Assert.Equal(UixColor.Transparent, ring.ShadowColor);
    }

    [Fact]
    public void FocusRing_BuildExplicitColour_ThemeOverloadUsesFocusRingToken()
    {
        var rect = new UixRect(3f, 4f, 50f, 20f);
        Assert.Equal(
            UixFocusRing.Build(rect, 4f, Theme.Colors.FocusRing, 1.5f, 0.7f),
            UixFocusRing.Build(rect, 4f, Theme, 1.5f, 0.7f));
    }

    [Theory]
    [InlineData(0.5f, 0.4f)]
    [InlineData(2f, 0.8f)]
    [InlineData(-1f, 0f)]
    public void FocusRing_BuildExplicitColour_StrengthMultipliesColourAlpha(float strength, float expectedAlpha)
    {
        UixColor color = new UixColor(0.2f, 0.4f, 0.6f, 0.8f);
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(0f, 0f, 10f, 10f), 0f, color, 1f, strength);
        Assert.Equal(expectedAlpha, ring.BorderColor.A, 5);
        Assert.Equal(color.R, ring.BorderColor.R);
        Assert.Equal(color.B, ring.BorderColor.B);
    }

    [Fact]
    public void FocusRing_BuildExplicitColour_ZeroStrengthIsInvisible()
    {
        Assert.True(UixFocusRing.Build(new UixRect(0f, 0f, 10f, 10f), 0f, UixColor.White, 1f, 0f).IsInvisible);
    }
    [Theory]
    [InlineData(10f, 1f)]
    [InlineData(10f, 2f)]
    [InlineData(7f, 1.5f)]
    [InlineData(0f, 2f)]
    public void FocusRing_Chamfer_ZeroRadiiAndCutsOffsetByRingGrowth(float cut, float scale)
    {
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(10f, 10f, 100f, 40f), 6f, Theme, scale, 1f);
        UixShapeStyle chamfered = UixFocusRing.Chamfer(ring, cut, scale);

        Assert.Equal(default(UixCornerRadii), chamfered.Radii);
        // Offset leaves uncut corners at 0, so a zero cut stays uncut.
        float expected = cut > 0f ? cut * scale + 4f * scale * (2f - MathF.Sqrt(2f)) : 0f;
        Assert.Equal(expected, chamfered.Cuts.TopLeft, 4);
        Assert.Equal(expected, chamfered.Cuts.TopRight, 4);
        Assert.Equal(expected, chamfered.Cuts.BottomRight, 4);
        Assert.Equal(expected, chamfered.Cuts.BottomLeft, 4);
    }

    [Fact]
    public void FocusRing_Chamfer_KeepsRectBorderAndColour()
    {
        UixShapeStyle ring = UixFocusRing.Build(new UixRect(10f, 10f, 100f, 40f), 6f, Theme, 2f, 0.5f);
        UixShapeStyle chamfered = UixFocusRing.Chamfer(ring, 10f, 2f);
        Assert.Equal(ring with { Radii = default, Cuts = chamfered.Cuts }, chamfered);
    }

    // ---------- Pixel snapping (STYLE-GUIDE R2 / R3 / R7, UixPixel) ----------

    public static IEnumerable<object[]> Scales() =>
        new[] { 1f, 1.125f, 1.25f, 1.375f, 1.5f, 2f }.Select(s => new object[] { s });

    private static bool IsWhole(float v) => float.IsFinite(v) && v == MathF.Floor(v);

    private static void AssertWholeRect(UixRect r)
        => Assert.True(IsWhole(r.X) && IsWhole(r.Y) && IsWhole(r.Width) && IsWhole(r.Height), $"rect {r} is not on whole pixels");

    private static UixVisual Fractional => new UixVisual { BorderWidth = 1.25f, Radius = 4f, OffsetY = 1f }.WithFill(UixColor.White);

    private static readonly UixRect FractionalRect = new(10.3f, 20.6f, 100.4f, 40.2f);

    [Theory]
    [MemberData(nameof(Scales))]
    public void ToShapeStyle_AtRest_SnapsRectAndRoundsBorder(float scale)
    {
        UixVisual v = Fractional;
        UixShapeStyle s = v.ToShapeStyle(FractionalRect, Theme, scale);

        AssertWholeRect(s.Rect);
        Assert.Equal(UixPixel.Snap(v.Translate(FractionalRect, scale)), s.Rect);
        Assert.Equal(UixPixel.Line(1.25f, scale), s.BorderWidth);
        Assert.True(IsWhole(s.BorderWidth) && s.BorderWidth >= 1f);
        Assert.Equal(s, v.ToShapeStyle(FractionalRect, Theme, scale, 1f));
        Assert.Equal(s, v.ToShapeStyle(FractionalRect, Theme, scale, 1.0004f));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void ToShapeStyle_Animating_RectNotSnapped(float scale)
    {
        UixVisual v = Fractional;
        UixShapeStyle s = v.ToShapeStyle(FractionalRect, Theme, scale, 0.96f);

        Assert.Equal(v.Translate(FractionalRect, scale), s.Rect);
        // Only the rect waits for rest; the line width is still whole pixels.
        Assert.Equal(UixPixel.Line(1.25f, scale), s.BorderWidth);
    }

    [Fact]
    public void ToShapeStyle_NoBorder_StaysBorderless()
    {
        UixShapeStyle s = (Fractional with { BorderWidth = 0f }).ToShapeStyle(FractionalRect, Theme, 1.375f);
        Assert.Equal(0f, s.BorderWidth);
    }

    [Theory]
    [InlineData(1f, 4f)] // 2 + R(2)
    [InlineData(1.125f, 4f)] // R(2.25) + R(2.25)
    [InlineData(1.25f, 6f)] // R(2.5) + R(2.5), half up
    [InlineData(1.375f, 6f)] // R(2.75) + R(2.75)
    [InlineData(1.5f, 6f)]
    [InlineData(2f, 8f)]
    public void FocusRing_Grow_WholePixelsPerScale(float scale, float expected)
    {
        Assert.Equal(expected, UixFocusRing.Grow(scale));
        Assert.Equal(UixPixel.Line(UixFocusRing.Width, scale) + UixPixel.RoundHalfUp(UixFocusRing.Offset * scale), UixFocusRing.Grow(scale));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void FocusRing_Build_FractionalShape_RingOnWholePixels(float scale)
    {
        UixShapeStyle ring = UixFocusRing.Build(FractionalRect, 6f, Theme, scale, 1f);
        AssertWholeRect(ring.Rect);
        Assert.Equal(UixPixel.Snap(FractionalRect).Inflate(UixFocusRing.Grow(scale)), ring.Rect);
        Assert.Equal(UixPixel.Line(UixFocusRing.Width, scale), ring.BorderWidth);
        Assert.True(IsWhole(ring.BorderWidth));
    }

    // ---------- OffsetPx / Translate: whole device-px offsets (R1, audit PX-10) ----------

    [Theory]
    [InlineData(-2f, 1f, -2f)]
    [InlineData(-2f, 1.125f, -2f)]  // R(-2.25)
    [InlineData(-2f, 1.25f, -2f)]   // R(-2.5): half up toward +inf
    [InlineData(-2f, 1.375f, -3f)]  // R(-2.75)
    [InlineData(-2f, 1.5f, -3f)]
    [InlineData(1f, 1.25f, 1f)]     // R(1.25)
    [InlineData(1f, 1.375f, 1f)]    // R(1.375)
    [InlineData(1f, 1.5f, 2f)]      // R(1.5)
    [InlineData(-1f, 1.5f, -1f)]    // R(-1.5)
    [InlineData(-1f, 1.375f, -1f)]  // R(-1.375)
    [InlineData(0f, 1.375f, 0f)]
    public void OffsetPx_RoundsHalfUpPerScale(float offsetY, float scale, float expected)
    {
        var v = new UixVisual { OffsetY = offsetY };
        Assert.Equal(expected, v.OffsetPx(scale));
        Assert.Equal(UixPixel.RoundHalfUp(offsetY * scale), v.OffsetPx(scale));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Translate_ShiftsByWholePixels(float scale)
    {
        var v = new UixVisual { OffsetY = -2f };
        var rect = new UixRect(10f, 20f, 100f, 40f);
        UixRect moved = v.Translate(rect, scale);
        Assert.Equal(rect with { Y = rect.Y + v.OffsetPx(scale) }, moved);
        Assert.True(IsWhole(moved.Y - rect.Y), $"offset {moved.Y - rect.Y} at scale {scale} is not whole");
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void FocusRing_Build_Animating_RectNotSnapped_WidthsWhole(float scale)
    {
        UixShapeStyle ring = UixFocusRing.Build(FractionalRect, 6f, UixColor.White, scale, 1f, 0.96f);
        float grow = UixFocusRing.Grow(scale);
        Assert.Equal(FractionalRect.Inflate(grow), ring.Rect);
        Assert.Equal(UixPixel.Line(UixFocusRing.Width, scale), ring.BorderWidth);
        Assert.True(IsWhole(grow) && IsWhole(ring.BorderWidth));
        Assert.Equal(UixCornerRadii.All(6f * scale + grow), ring.Radii);
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void FocusRing_Build_AtRestOverload_EqualsFiveArgBuild(float scale)
    {
        UixShapeStyle five = UixFocusRing.Build(FractionalRect, 6f, UixColor.White, scale, 0.8f);
        Assert.Equal(five, UixFocusRing.Build(FractionalRect, 6f, UixColor.White, scale, 0.8f, 1f));
        Assert.Equal(five, UixFocusRing.Build(FractionalRect, 6f, UixColor.White, scale, 0.8f, 1.0004f));
        AssertWholeRect(five.Rect);
    }

    // ---------- UixFocusRing.Inset (STYLE-GUIDE 10.1, D23) ----------

    [Fact]
    public void FocusRing_Inset_SnapsRect_ScalesRadius_LineWidth_FadesAlpha()
    {
        UixColor color = new UixColor(0.2f, 0.4f, 0.6f, 0.8f);
        UixShapeStyle ring = UixFocusRing.Inset(new UixRect(10.4f, 20.6f, 30f, 20f), 4f, color, 1f, 0.5f);
        Assert.Equal(new UixRect(10f, 21f, 30f, 20f), ring.Rect);
        Assert.Equal(UixCornerRadii.All(4f), ring.Radii);
        Assert.Equal(2f, ring.BorderWidth);
        Assert.Equal(color.A * 0.5f, ring.BorderColor.A, 5);
        Assert.Equal(color.R, ring.BorderColor.R);
        Assert.Equal(color.G, ring.BorderColor.G);
        Assert.Equal(color.B, ring.BorderColor.B);
        Assert.Equal(UixColor.Transparent, ring.FillFrom);
        Assert.Equal(UixColor.Transparent, ring.FillTo);
        Assert.Equal(UixColor.Transparent, ring.ShadowColor);
    }

    [Fact]
    public void FocusRing_Inset_StaysInsideItem_NoGrow()
    {
        var item = new UixRect(10f, 10f, 100f, 40f);
        UixShapeStyle ring = UixFocusRing.Inset(item, 6f, UixColor.White, 2f, 1f);
        Assert.Equal(item, ring.Rect); // outer edge on the item's edge, unlike Build (grows by Grow)
        Assert.Equal(UixCornerRadii.All(12f), ring.Radii);
        Assert.Equal(4f, ring.BorderWidth);
    }

    [Theory]
    [InlineData(-3f, 0f)]
    [InlineData(2f, 1f)]
    public void FocusRing_Inset_ClampsStrengthAndNegativeRadius(float strength, float expectedAlpha)
    {
        UixShapeStyle ring = UixFocusRing.Inset(new UixRect(0f, 0f, 10f, 10f), -5f, UixColor.White, 1f, strength);
        Assert.Equal(expectedAlpha, ring.BorderColor.A, 5);
        Assert.Equal(UixCornerRadii.All(0f), ring.Radii);
    }
}
