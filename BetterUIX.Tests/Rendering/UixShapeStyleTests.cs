using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Rendering;

public class UixShapeStyleTests
{
    private static readonly UixRect R = new(10f, 20f, 100f, 50f);

    [Fact]
    public void Defaults_OpacityOneAndTopToBottomGradient()
    {
        var s = new UixShapeStyle();
        Assert.Equal(1f, s.Opacity);
        Assert.Equal(180f, s.GradientAngleDegrees);
    }

    [Fact]
    public void Solid_SetsBothStopsAndAllRadii()
    {
        var fill = UixColor.FromHex("#6366f1");
        UixShapeStyle s = UixShapeStyle.Solid(R, fill, 6f);
        Assert.Equal(R, s.Rect);
        Assert.Equal(fill, s.FillFrom);
        Assert.Equal(fill, s.FillTo);
        Assert.Equal(UixCornerRadii.All(6f), s.Radii);
        Assert.Equal(1f, s.Opacity);
    }

    [Fact]
    public void ComputeQuad_WithoutShadow_AddsOnlyAaMargin()
    {
        UixShapeStyle s = UixShapeStyle.Solid(R, UixColor.White, 0f);
        Assert.Equal(new UixRect(8f, 18f, 104f, 54f), s.ComputeQuad());
        Assert.Equal(R, s.ComputeQuad(0f));
    }

    [Fact]
    public void ComputeQuad_WithShadow_GrowsByBlurAndLargestOffset()
    {
        UixShapeStyle s = UixShapeStyle.Solid(R, UixColor.White, 0f) with
        {
            ShadowColor = new UixColor(0f, 0f, 0f, 0.5f),
            ShadowBlur = 6f,
            ShadowOffsetX = -5f,
            ShadowOffsetY = 4f,
        };
        // grow = 2 + 6 + max(|-5|, |4|) = 13
        Assert.Equal(new UixRect(-3f, 7f, 126f, 76f), s.ComputeQuad());
    }

    [Fact]
    public void ComputeQuad_TransparentShadowIsIgnored_NegativeBlurIsZero()
    {
        UixShapeStyle transparent = UixShapeStyle.Solid(R, UixColor.White, 0f) with { ShadowBlur = 10f, ShadowOffsetY = 10f };
        Assert.Equal(R.Inflate(2f), transparent.ComputeQuad());

        UixShapeStyle negative = UixShapeStyle.Solid(R, UixColor.White, 0f) with
        {
            ShadowColor = UixColor.Black,
            ShadowBlur = -10f,
            ShadowOffsetY = 3f,
        };
        Assert.Equal(R.Inflate(5f), negative.ComputeQuad());
    }

    [Fact]
    public void IsInvisible_Cases()
    {
        UixShapeStyle clear = UixShapeStyle.Solid(R, UixColor.Transparent, 4f);
        Assert.True(clear.IsInvisible);

        Assert.False(UixShapeStyle.Solid(R, UixColor.White, 4f).IsInvisible);
        Assert.False((clear with { FillTo = UixColor.White }).IsInvisible);
        Assert.True((UixShapeStyle.Solid(R, UixColor.White, 4f) with { Opacity = 0f }).IsInvisible);
        Assert.True(UixShapeStyle.Solid(new UixRect(0f, 0f, 0f, 10f), UixColor.White, 0f).IsInvisible);
        Assert.True(UixShapeStyle.Solid(new UixRect(0f, 0f, 10f, -1f), UixColor.White, 0f).IsInvisible);

        Assert.False((clear with { BorderColor = UixColor.White, BorderWidth = 1f }).IsInvisible);
        Assert.True((clear with { BorderColor = UixColor.White, BorderWidth = 0f }).IsInvisible);
        Assert.True((clear with { BorderColor = UixColor.Transparent, BorderWidth = 2f }).IsInvisible);
        Assert.False((clear with { ShadowColor = new UixColor(0f, 0f, 0f, 0.3f) }).IsInvisible);
    }

    [Theory]
    [InlineData(180f, 0f, 1f)]
    [InlineData(90f, 1f, 0f)]
    [InlineData(0f, 0f, -1f)]
    [InlineData(270f, -1f, 0f)]
    public void GradientDirection_MatchesCssAngles(float angle, float x, float y)
    {
        (float dx, float dy) = UixShapeStyle.GradientDirection(angle);
        Assert.Equal(x, dx, 5);
        Assert.Equal(y, dy, 5);
    }

    [Fact]
    public void CornerRadii_ClampTo_FullBecomesPill()
    {
        Assert.Equal(UixCornerRadii.All(20f), UixCornerRadii.All(9999f).ClampTo(100f, 40f));
    }

    [Fact]
    public void CornerRadii_ClampTo_ClampsEachCornerAndNegatives()
    {
        var r = new UixCornerRadii(5f, 30f, -3f, 15f);
        Assert.Equal(new UixCornerRadii(5f, 20f, 0f, 15f), r.ClampTo(100f, 40f));
    }

    [Fact]
    public void CornerRadii_ClampTo_NegativeSizeGivesZero()
    {
        Assert.Equal(UixCornerRadii.All(0f), UixCornerRadii.All(8f).ClampTo(-10f, 5f));
    }

    [Fact]
    public void Rect_HelpersAreConsistent()
    {
        Assert.Equal(110f, R.Right);
        Assert.Equal(70f, R.Bottom);
        Assert.Equal(60f, R.CenterX);
        Assert.Equal(45f, R.CenterY);
        Assert.Equal(new UixRect(7f, 17f, 106f, 56f), R.Inflate(3f));
        Assert.Equal(new UixRect(12f, 17f, 100f, 50f), R.Offset(2f, -3f));
    }
    // ---------- Chamfer (UixCornerCuts) and vignette defaults ----------

    private static readonly float ChamferOffsetFactor = 2f - MathF.Sqrt(2f);

    [Fact]
    public void Defaults_NoCutsAndVignetteOff()
    {
        var s = new UixShapeStyle();
        Assert.Equal(default(UixCornerCuts), s.Cuts);
        Assert.False(s.Cuts.Any);
        Assert.Equal(0f, s.VignetteColor.A);
        Assert.Equal(0.65f, UixShapeStyle.DefaultVignetteRange);
        Assert.Equal(UixShapeStyle.DefaultVignetteRange, s.VignetteRange);
    }

    [Fact]
    public void Solid_KeepsChamferAndVignetteDefaults()
    {
        UixShapeStyle s = UixShapeStyle.Solid(R, UixColor.White, 4f);
        Assert.Equal(default(UixCornerCuts), s.Cuts);
        Assert.Equal(0f, s.VignetteColor.A);
        Assert.Equal(UixShapeStyle.DefaultVignetteRange, s.VignetteRange);
    }

    [Fact]
    public void CornerCuts_AllSetsEveryCorner()
    {
        Assert.Equal(new UixCornerCuts(3f, 3f, 3f, 3f), UixCornerCuts.All(3f));
    }

    [Theory]
    [InlineData(0f, 0f, 0f, 0f, false)]
    [InlineData(1f, 0f, 0f, 0f, true)]
    [InlineData(0f, 1f, 0f, 0f, true)]
    [InlineData(0f, 0f, 1f, 0f, true)]
    [InlineData(0f, 0f, 0f, 1f, true)]
    [InlineData(-1f, -2f, -3f, -4f, false)]
    public void CornerCuts_Any_TrueWhenAnyCornerPositive(float tl, float tr, float br, float bl, bool expected)
    {
        Assert.Equal(expected, new UixCornerCuts(tl, tr, br, bl).Any);
    }

    [Fact]
    public void CornerCuts_ClampTo_CapsEachCutAtHalfShorterSide()
    {
        var cuts = new UixCornerCuts(5f, 30f, 100f, -2f);
        Assert.Equal(new UixCornerCuts(5f, 25f, 25f, 0f), cuts.ClampTo(200f, 50f));
        Assert.Equal(new UixCornerCuts(5f, 25f, 25f, 0f), cuts.ClampTo(50f, 200f));
    }

    [Fact]
    public void CornerCuts_ClampTo_SquareWithHalfSideCutStaysDiamond()
    {
        UixCornerCuts diamond = UixCornerCuts.All(8f);
        Assert.Equal(diamond, diamond.ClampTo(16f, 16f));
        Assert.Equal(diamond, UixCornerCuts.All(20f).ClampTo(16f, 16f));
    }

    [Fact]
    public void CornerCuts_ClampTo_NegativeSizeClampsToZero()
    {
        Assert.Equal(default(UixCornerCuts), UixCornerCuts.All(8f).ClampTo(-10f, 5f));
    }

    [Theory]
    [InlineData(10f, 4f)]
    [InlineData(10f, -4f)]
    [InlineData(10f, 0f)]
    [InlineData(2.5f, -1.5f)]
    public void CornerCuts_Offset_ChangesLegByAmountTimesTwoMinusRootTwo(float cut, float amount)
    {
        UixCornerCuts result = UixCornerCuts.All(cut).Offset(amount);
        float expected = cut + amount * ChamferOffsetFactor;
        Assert.Equal(expected, result.TopLeft, 4);
        Assert.Equal(expected, result.TopRight, 4);
        Assert.Equal(expected, result.BottomRight, 4);
        Assert.Equal(expected, result.BottomLeft, 4);
    }

    [Fact]
    public void CornerCuts_Offset_FlooredAtZero()
    {
        // 2 - 10 * 0.5858 < 0
        Assert.Equal(default(UixCornerCuts), UixCornerCuts.All(2f).Offset(-10f));
    }

    [Fact]
    public void CornerCuts_Offset_UncutCornersStayZero()
    {
        UixCornerCuts result = new UixCornerCuts(6f, 0f, 6f, 0f).Offset(5f);
        Assert.Equal(0f, result.TopRight);
        Assert.Equal(0f, result.BottomLeft);
        Assert.Equal(6f + 5f * ChamferOffsetFactor, result.TopLeft, 4);
        Assert.Equal(6f + 5f * ChamferOffsetFactor, result.BottomRight, 4);
        Assert.Equal(default(UixCornerCuts), default(UixCornerCuts).Offset(5f));
    }

    // ---------- Pixel snapping (STYLE-GUIDE R2 / R4 / R7) ----------

    private static readonly UixRect Fractional = new(10.4f, 20.5f, 100.3f, 50.6f);

    // Edges snapped half up: left R(10.4) = 10, top R(20.5) = 21, right R(110.7) = 111, bottom R(71.1) = 71.
    private static readonly UixRect FractionalSnapped = new(10f, 21f, 101f, 50f);

    [Fact]
    public void Solid_FractionalRect_EdgesSnapped()
    {
        UixShapeStyle s = UixShapeStyle.Solid(Fractional, UixColor.White, 3f);
        Assert.Equal(FractionalSnapped, s.Rect);
        Assert.Equal(UixCornerRadii.All(3f), s.Radii);
        Assert.Equal(UixColor.White, s.FillFrom);
        Assert.Equal(UixColor.White, s.FillTo);
    }

    [Fact]
    public void Solid_WholeRect_Unchanged()
    {
        Assert.Equal(R, UixShapeStyle.Solid(R, UixColor.White, 0f).Rect);
    }

    [Fact]
    public void Solid_AtRestOverload_EqualsDefault()
    {
        Assert.Equal(UixShapeStyle.Solid(Fractional, UixColor.White, 2f), UixShapeStyle.Solid(Fractional, UixColor.White, 2f, 1f));
        // Within UixPixel.RestEpsilon of 1 still counts as at rest (snapped).
        Assert.Equal(FractionalSnapped, UixShapeStyle.Solid(Fractional, UixColor.White, 2f, 1.0004f).Rect);
    }

    [Theory]
    [InlineData(0.96f)]
    [InlineData(1.08f)]
    [InlineData(0.5f)]
    public void Solid_Animating_RectNotSnapped(float animScale)
    {
        UixShapeStyle s = UixShapeStyle.Solid(Fractional, UixColor.White, 2f, animScale);
        Assert.Equal(Fractional, s.Rect);
        Assert.Equal(UixCornerRadii.All(2f), s.Radii);
    }

    [Fact]
    public void Snapped_SnapsOnlyTheRect()
    {
        UixShapeStyle raw = new()
        {
            Rect = Fractional,
            Radii = UixCornerRadii.All(4f),
            FillFrom = UixColor.Black,
            FillTo = UixColor.White,
            BorderWidth = 1f,
            Opacity = 0.5f,
        };
        UixShapeStyle snapped = raw.Snapped();
        Assert.Equal(raw with { Rect = FractionalSnapped }, snapped);
        Assert.Equal(snapped, raw.Snapped(1f));
        Assert.Equal(raw, raw.Snapped(0.96f));
        Assert.Equal(snapped, snapped.Snapped()); // idempotent
    }
}
