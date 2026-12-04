using System;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class ThemeTokenTests
{
    [Theory]
    [InlineData(UixRadius.None, 0f)]
    [InlineData(UixRadius.Sm, 4f)]
    [InlineData(UixRadius.Md, 6f)]
    [InlineData(UixRadius.Lg, 10f)]
    [InlineData(UixRadius.Full, 9999f)]
    public void Radii_Get(UixRadius radius, float expected)
    {
        Assert.Equal(expected, new UixRadii().Get(radius));
    }

    [Fact]
    public void Radii_Get_UsesOverrides_AndRejectsUnknown()
    {
        var radii = new UixRadii { Md = 7f };
        Assert.Equal(7f, radii.Get(UixRadius.Md));
        Assert.Throws<ArgumentOutOfRangeException>(() => radii.Get((UixRadius)99));
    }

    [Theory]
    [InlineData(4f, 0f, 0f)]
    [InlineData(4f, 4f, 16f)]
    [InlineData(4f, 0.5f, 2f)]
    [InlineData(8f, 2.5f, 20f)]
    public void Spacing_Get(float baseUnit, float step, float expected)
    {
        Assert.Equal(expected, new UixSpacing { Base = baseUnit }.Get(step), 5);
    }

    [Theory]
    [InlineData(UixTextSize.Xs, 13f)]
    [InlineData(UixTextSize.Sm, 15f)]
    [InlineData(UixTextSize.Base, 17f)]
    [InlineData(UixTextSize.Lg, 20f)]
    [InlineData(UixTextSize.Xl, 24f)]
    [InlineData(UixTextSize.Xxl, 30f)]
    public void FontSizes_Get(UixTextSize size, float expected)
    {
        Assert.Equal(expected, new UixFontSizes().Get(size));
    }

    [Fact]
    public void FontSizes_Get_RejectsUnknown()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UixFontSizes().Get((UixTextSize)99));
    }

    [Fact]
    public void ResolveFace_Defaults()
    {
        var t = new UixTypography();
        Assert.Equal(new UixFontFace("Alegreya Sans", false), t.ResolveFace(UixFontWeight.Normal));
        Assert.Equal(new UixFontFace("Alegreya Sans Medium", false), t.ResolveFace(UixFontWeight.Medium));
        Assert.Equal(new UixFontFace("Alegreya Sans", true), t.ResolveFace(UixFontWeight.Bold));
        Assert.Throws<ArgumentOutOfRangeException>(() => t.ResolveFace((UixFontWeight)99));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveFace_EmptyMediumFamily_FallsBackToBaseFamily(string medium)
    {
        var t = new UixTypography { FontFamily = "Base", MediumFontFamily = medium };
        Assert.Equal(new UixFontFace("Base", false), t.ResolveFace(UixFontWeight.Medium));
    }

    [Theory]
    [InlineData(UixDuration.Fast, 0.1f)]
    [InlineData(UixDuration.Normal, 0.16f)]
    [InlineData(UixDuration.Slow, 0.26f)]
    public void Motion_Seconds(UixDuration duration, float expected)
    {
        Assert.Equal(expected, new UixMotion().Seconds(duration), 5);
    }

    [Theory]
    [InlineData(UixDuration.Fast)]
    [InlineData(UixDuration.Normal)]
    [InlineData(UixDuration.Slow)]
    public void Motion_Seconds_IsZeroWhenDisabled(UixDuration duration)
    {
        Assert.Equal(0f, new UixMotion { Enabled = false }.Seconds(duration));
    }

    [Fact]
    public void Motion_Seconds_IsZeroForNegativeDurations()
    {
        var m = new UixMotion { FastMs = -50f, NormalMs = -1f, SlowMs = -1000f };
        Assert.Equal(0f, m.Seconds(UixDuration.Fast));
        Assert.Equal(0f, m.Seconds(UixDuration.Normal));
        Assert.Equal(0f, m.Seconds(UixDuration.Slow));
    }

    [Fact]
    public void Motion_Seconds_RejectsUnknown()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UixMotion().Seconds((UixDuration)99));
    }

    private static void AssertShadow(float blur, float offsetY, float alpha, UixShadowToken actual)
    {
        Assert.Equal(blur, actual.Blur, 4);
        Assert.Equal(offsetY, actual.OffsetY, 4);
        Assert.Equal(alpha, actual.Alpha, 4);
    }

    [Theory]
    [InlineData(0f, 0f, 0f, 0f)]
    [InlineData(1f, 3f, 1f, 0.30f)]
    [InlineData(2f, 8f, 3f, 0.35f)]
    [InlineData(3f, 16f, 8f, 0.40f)]
    [InlineData(4f, 28f, 14f, 0.45f)]
    public void Elevation_Sample_IntegerLevels(float level, float blur, float offsetY, float alpha)
    {
        AssertShadow(blur, offsetY, alpha, new UixElevation().Sample(level));
    }

    [Theory]
    [InlineData(0.5f, 1.5f, 0.5f, 0.15f)]
    [InlineData(1.5f, 5.5f, 2f, 0.325f)]
    [InlineData(3.25f, 19f, 9.5f, 0.4125f)]
    public void Elevation_Sample_FractionalLevelsInterpolate(float level, float blur, float offsetY, float alpha)
    {
        AssertShadow(blur, offsetY, alpha, new UixElevation().Sample(level));
    }

    [Theory]
    [InlineData(-1f, 0f, 0f, 0f)]
    [InlineData(-100f, 0f, 0f, 0f)]
    [InlineData(4.5f, 28f, 14f, 0.45f)]
    [InlineData(100f, 28f, 14f, 0.45f)]
    public void Elevation_Sample_ClampsToDefinedRange(float level, float blur, float offsetY, float alpha)
    {
        AssertShadow(blur, offsetY, alpha, new UixElevation().Sample(level));
    }

    [Fact]
    public void Elevation_Sample_EmptyListReturnsNoShadow()
    {
        var e = new UixElevation { Levels = Array.Empty<UixShadowToken>() };
        Assert.Equal(new UixShadowToken(), e.Sample(2f));
    }

    [Fact]
    public void Elevation_Sample_SingleLevel()
    {
        var token = new UixShadowToken(5f, 2f, 0.5f);
        var e = new UixElevation { Levels = new[] { token } };
        Assert.Equal(token, e.Sample(0f));
        Assert.Equal(token, e.Sample(3.7f));
    }

    [Fact]
    public void ShadowToken_Lerp_ClampsT()
    {
        var a = new UixShadowToken(0f, 0f, 0f);
        var b = new UixShadowToken(10f, 4f, 1f);
        Assert.Equal(b, UixShadowToken.Lerp(a, b, 2f));
        Assert.Equal(a, UixShadowToken.Lerp(a, b, -1f));
    }

    [Fact]
    public void DefaultTheme_IsSingletonWithExpectedName()
    {
        Assert.Same(UixDefaultTheme.Dark, UixDefaultTheme.Dark);
        Assert.Equal("dark", UixDefaultTheme.Dark.Name);
        Assert.True(UixDefaultTheme.Dark.ApplyToGuiStyle);
    }
}
