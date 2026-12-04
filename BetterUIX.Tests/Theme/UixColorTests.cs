using System;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixColorTests
{
    private const int P = 5;

    private static void AssertColor(UixColor expected, UixColor actual, int precision = P)
    {
        Assert.Equal(expected.R, actual.R, precision);
        Assert.Equal(expected.G, actual.G, precision);
        Assert.Equal(expected.B, actual.B, precision);
        Assert.Equal(expected.A, actual.A, precision);
    }

    [Theory]
    [InlineData("#fff", 255, 255, 255, 255)]
    [InlineData("#FFF", 255, 255, 255, 255)]
    [InlineData("fff", 255, 255, 255, 255)]
    [InlineData("#f008", 255, 0, 0, 0x88)]
    [InlineData("#6366f1", 0x63, 0x66, 0xf1, 255)]
    [InlineData("6366F1", 0x63, 0x66, 0xf1, 255)]
    [InlineData("#6366f180", 0x63, 0x66, 0xf1, 0x80)]
    [InlineData("#18181BF2", 0x18, 0x18, 0x1b, 0xf2)]
    [InlineData("  #abc  ", 0xaa, 0xbb, 0xcc, 255)]
    public void TryFromHex_ParsesAllForms(string hex, int r, int g, int b, int a)
    {
        Assert.True(UixColor.TryFromHex(hex, out UixColor color));
        Assert.Equal(UixColor.FromBytes((byte)r, (byte)g, (byte)b, (byte)a), color);
        Assert.Equal(color, UixColor.FromHex(hex));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#")]
    [InlineData("#f")]
    [InlineData("#ff")]
    [InlineData("#fffff")]
    [InlineData("#fffffff")]
    [InlineData("#fffffffff")]
    [InlineData("#ggg")]
    [InlineData("#12345g")]
    [InlineData("#1234567z")]
    [InlineData("##fff")]
    [InlineData("0xfff")]
    [InlineData("red")]
    public void TryFromHex_RejectsInvalidInput(string? hex)
    {
        Assert.False(UixColor.TryFromHex(hex, out UixColor color));
        Assert.Equal(default, color);
    }

    // Interior whitespace is not valid CSS hex. byte.TryParse with NumberStyles.HexNumber allows
    // leading/trailing white space per 2-char pair, so these may slip through.
    [Theory]
    [InlineData("#12 456")]
    [InlineData("#ff ff ff")]
    [InlineData("# fffff")]
    public void TryFromHex_RejectsInteriorWhitespace(string hex)
    {
        Assert.False(UixColor.TryFromHex(hex, out _));
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("#12345")]
    public void FromHex_InvalidThrowsFormatException(string hex)
    {
        Assert.Throws<FormatException>(() => UixColor.FromHex(hex));
    }

    [Theory]
    [InlineData("#6366F1", "#6366f1")]
    [InlineData("#18181BF2", "#18181bf2")]
    [InlineData("#abc", "#aabbcc")]
    [InlineData("#ABCD", "#aabbccdd")]
    [InlineData("#000000ff", "#000000")]
    [InlineData("#00000000", "#00000000")]
    public void ToHex_IsLowercaseAndRoundTrips(string input, string expected)
    {
        string hex = UixColor.FromHex(input).ToHex();
        Assert.Equal(expected, hex);
        Assert.Equal(UixColor.FromHex(input), UixColor.FromHex(hex));
    }

    [Fact]
    public void ToHex_ClampsOutOfRangeChannels()
    {
        Assert.Equal("#ff0033", new UixColor(2f, -1f, 0.2f).ToHex());
    }

    [Fact]
    public void ToString_IsHex()
    {
        Assert.Equal("#6366f1", UixColor.FromHex("#6366F1").ToString());
    }

    [Fact]
    public void Lerp_InterpolatesAllChannels()
    {
        var a = new UixColor(0f, 0.2f, 1f, 0f);
        var b = new UixColor(1f, 0.6f, 0f, 1f);
        AssertColor(new UixColor(0.5f, 0.4f, 0.5f, 0.5f), UixColor.Lerp(a, b, 0.5f));
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(1f, 1f)]
    [InlineData(2f, 1f)]
    [InlineData(100f, 1f)]
    public void Lerp_ClampsT(float t, float expectedChannel)
    {
        UixColor c = UixColor.Lerp(new UixColor(0f, 0f, 0f, 0f), UixColor.White, t);
        AssertColor(new UixColor(expectedChannel, expectedChannel, expectedChannel, expectedChannel), c);
    }

    [Fact]
    public void Mix_KeepsOwnAlpha()
    {
        var red = new UixColor(1f, 0f, 0f, 0.4f);
        UixColor mixed = red.Mix(new UixColor(0f, 0f, 1f, 1f), 0.5f);
        AssertColor(new UixColor(0.5f, 0f, 0.5f, 0.4f), mixed);
    }

    [Fact]
    public void Lighten_MixesTowardsWhiteKeepingAlpha()
    {
        AssertColor(new UixColor(0.25f, 0.25f, 0.25f, 0.5f), new UixColor(0f, 0f, 0f, 0.5f).Lighten(0.25f));
        AssertColor(UixColor.White, UixColor.Black.Lighten(1f));
    }

    [Fact]
    public void Darken_MixesTowardsBlackKeepingAlpha()
    {
        AssertColor(new UixColor(0.75f, 0.75f, 0.75f, 0.5f), new UixColor(1f, 1f, 1f, 0.5f).Darken(0.25f));
        AssertColor(UixColor.Black, UixColor.White.Darken(1f));
    }

    [Fact]
    public void Premultiplied_MultipliesRgbByAlpha()
    {
        AssertColor(new UixColor(0.4f, 0.2f, 0.1f, 0.5f), new UixColor(0.8f, 0.4f, 0.2f, 0.5f).Premultiplied());
    }

    [Fact]
    public void ContrastRatio_BlackVsWhiteIs21()
    {
        Assert.Equal(21f, UixColor.ContrastRatio(UixColor.Black, UixColor.White), 3);
        Assert.Equal(21f, UixColor.ContrastRatio(UixColor.White, UixColor.Black), 3);
    }

    [Fact]
    public void ContrastRatio_SameColourIs1()
    {
        var c = UixColor.FromHex("#6366f1");
        Assert.Equal(1f, UixColor.ContrastRatio(c, c), 5);
    }

    [Fact]
    public void RelativeLuminance_EndpointsAndAlphaIgnored()
    {
        Assert.Equal(0f, UixColor.Black.RelativeLuminance(), 6);
        Assert.Equal(1f, UixColor.White.RelativeLuminance(), 5);
        Assert.Equal(UixColor.White.RelativeLuminance(), UixColor.White.WithAlpha(0f).RelativeLuminance());
    }

    [Theory]
    [InlineData(0.3f, 0.3f)]
    [InlineData(-1f, 0f)]
    [InlineData(5f, 1f)]
    public void WithAlpha_Clamps(float alpha, float expected)
    {
        Assert.Equal(expected, UixColor.White.WithAlpha(alpha).A, P);
    }

    [Theory]
    [InlineData(0.5f, 0.25f)]
    [InlineData(4f, 1f)]
    [InlineData(-1f, 0f)]
    public void MultiplyAlpha_MultipliesAndClamps(float factor, float expected)
    {
        Assert.Equal(expected, new UixColor(1f, 1f, 1f, 0.5f).MultiplyAlpha(factor).A, P);
    }

    [Fact]
    public void FromBytes_And_ToDoubles()
    {
        UixColor c = UixColor.FromBytes(255, 0, 51, 102);
        AssertColor(new UixColor(1f, 0f, 0.2f, 0.4f), c);
        double[] d = c.ToDoubles();
        Assert.Equal(4, d.Length);
        Assert.Equal(1.0, d[0], 5);
        Assert.Equal(0.0, d[1], 5);
        Assert.Equal(0.2, d[2], 5);
        Assert.Equal(0.4, d[3], 5);
    }
}
