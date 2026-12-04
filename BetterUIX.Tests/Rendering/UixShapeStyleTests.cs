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
}
