using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixTextLayoutTests
{
    private const double Eps = 1e-9;

    // ---- LineHeightMultiplier ----

    [Theory]
    [InlineData(1.35, 16.0, 20.0, 1.08)]
    [InlineData(1.0, 20.0, 20.0, 1.0)]
    [InlineData(1.5, 12.0, 18.0, 1.0)]
    [InlineData(2.0, 10.0, 12.5, 1.6)]
    public void LineHeightMultiplier_IsCssTimesSizeOverExtents(double css, double size, double extents, double expected)
    {
        Assert.Equal(expected, UixTextLayout.LineHeightMultiplier(css, size, extents), 9);
    }

    [Theory]
    [InlineData(0.0, 16.0, 20.0)]
    [InlineData(1.35, 0.0, 20.0)]
    [InlineData(1.35, 16.0, 0.0)]
    [InlineData(-1.0, 16.0, 20.0)]
    [InlineData(1.35, -16.0, 20.0)]
    [InlineData(1.35, 16.0, -20.0)]
    [InlineData(double.NaN, 16.0, 20.0)]
    [InlineData(1.35, double.NaN, 20.0)]
    [InlineData(1.35, 16.0, double.NaN)]
    public void LineHeightMultiplier_UnusableInputs_ReturnOne(double css, double size, double extents)
    {
        Assert.Equal(1.0, UixTextLayout.LineHeightMultiplier(css, size, extents));
    }

    // ---- LineAdvance ----

    [Theory]
    [InlineData(20.0, 1.08, 21.6)]
    [InlineData(20.0, 1.0, 20.0)]
    [InlineData(18.0, 0.5, 9.0)]
    [InlineData(-20.0, 1.0, 0.0)]
    [InlineData(20.0, -1.0, 0.0)]
    [InlineData(-20.0, -1.0, 0.0)]
    [InlineData(0.0, 1.5, 0.0)]
    public void LineAdvance_IsExtentsTimesMultiplier_NegativesClampedToZero(double extents, double mult, double expected)
    {
        double actual = UixTextLayout.LineAdvance(extents, mult);
        Assert.Equal(expected, actual, 9);
        Assert.True(actual >= 0);
    }

    // ---- LineTopOffset ----

    [Theory]
    [InlineData(24.0, 20.0, 2.0)]
    [InlineData(21.0, 20.0, 0.5)]
    [InlineData(20.0, 20.0, 0.0)]
    [InlineData(15.0, 20.0, 0.0)]
    [InlineData(0.0, 20.0, 0.0)]
    public void LineTopOffset_IsHalfExtraLeading_OrZero(double advance, double extents, double expected)
    {
        Assert.Equal(expected, UixTextLayout.LineTopOffset(advance, extents), 9);
    }

    // ---- TextureHeight ----

    [Theory]
    [InlineData(0, 20.0, 20.0)]
    [InlineData(0, 0.0, 0.0)]
    [InlineData(-3, 20.0, 20.0)]
    public void TextureHeight_NoLines_IsZero(int lines, double advance, double extents)
    {
        Assert.Equal(0, UixTextLayout.TextureHeight(lines, advance, extents));
    }

    [Theory]
    [InlineData(1, 24.0, 20.0, 24)]
    [InlineData(3, 24.0, 20.0, 72)]
    [InlineData(3, 20.0, 20.0, 60)]   // advance == extents uses n*advance
    [InlineData(2, 21.6, 20.0, 44)]   // 43.2 rounded up
    [InlineData(3, 20.1, 20.0, 61)]   // 60.3 rounded up
    public void TextureHeight_AdvanceAtLeastExtents_IsLinesTimesAdvance(int lines, double advance, double extents, int expected)
    {
        Assert.Equal(expected, UixTextLayout.TextureHeight(lines, advance, extents));
    }

    [Theory]
    [InlineData(1, 15.0, 20.0, 20)]   // last line keeps full extents
    [InlineData(3, 15.0, 20.0, 50)]   // 2*15 + 20
    [InlineData(2, 10.5, 20.2, 31)]   // 30.7 rounded up
    [InlineData(4, 0.0, 20.0, 20)]    // zero advance still shows one full line
    public void TextureHeight_TightAdvance_IsPrecedingAdvancesPlusExtents(int lines, double advance, double extents, int expected)
    {
        Assert.Equal(expected, UixTextLayout.TextureHeight(lines, advance, extents));
    }

    [Theory]
    [InlineData(1, 0.0, 0.0)]
    [InlineData(5, 0.0, 0.0)]
    [InlineData(1, 0.2, 0.1)]
    [InlineData(2, -5.0, -5.0)]
    public void TextureHeight_PositiveLineCount_IsAtLeastOne(int lines, double advance, double extents)
    {
        Assert.Equal(1, UixTextLayout.TextureHeight(lines, advance, extents));
    }

    // ---- TextureWidth ----

    [Fact]
    public void TextureWidth_Empty_IsZero()
    {
        Assert.Equal(0, UixTextLayout.TextureWidth(Array.Empty<double>()));
    }

    [Fact]
    public void TextureWidth_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTextLayout.TextureWidth(null!));
    }

    [Theory]
    [InlineData(new[] { 100.0 }, 102)]
    [InlineData(new[] { 100.2 }, 103)]
    [InlineData(new[] { 10.0, 57.4, 33.9 }, 60)]
    [InlineData(new[] { 0.0 }, 2)]
    [InlineData(new[] { 0.0, 0.0 }, 2)]
    public void TextureWidth_IsCeilOfMaxPlusSlack(double[] widths, int expected)
    {
        Assert.Equal(expected, UixTextLayout.TextureWidth(widths));
    }

    [Fact]
    public void TextureWidth_SlackConstantIsTwo()
    {
        Assert.Equal(2, UixTextLayout.WidthSlackPx);
    }

    // ---- WrapWidthPx ----

    [Theory]
    [InlineData(200.0, 8.0, 1.0, 184)]
    [InlineData(200.0, 8.0, 1.5, 176)]
    [InlineData(200.7, 8.0, 1.0, 184)]  // 184.7 floored
    [InlineData(200.0, 0.0, 2.0, 200)]
    [InlineData(101.0, 12.5, 1.25, 69)] // 101 - 31.25 = 69.75 floored
    public void WrapWidthPx_IsFloorOfBoxMinusScaledPadding(double box, double pad, double scale, int expected)
    {
        Assert.Equal(expected, UixTextLayout.WrapWidthPx(box, pad, scale));
    }

    [Theory]
    [InlineData(10.0, 5.0, 1.0)]    // exactly 0
    [InlineData(10.0, 20.0, 1.0)]   // negative
    [InlineData(0.0, 0.0, 1.0)]
    [InlineData(1.5, 0.0, 1.0)]     // floor(1.5) = 1
    [InlineData(0.9, 0.0, 1.0)]     // floor(0.9) = 0
    public void WrapWidthPx_IsAtLeastOne(double box, double pad, double scale)
    {
        Assert.Equal(1, UixTextLayout.WrapWidthPx(box, pad, scale));
    }

    // ---- Regression: fractional single-line width must fit ----
    // The old wrap bug truncated the measured width to int and then re-broke lines with
    // `nextWidth >= usableWidth`, so a line whose width was fractional (e.g. 123.4 -> 123) no longer
    // fit its own texture and wrapped. The texture width must cover the full, rounded-up width.

    public static IEnumerable<object[]> FractionalWidths() => new[]
    {
        new object[] { 123.4 },
        new object[] { 123.5 },
        new object[] { 123.9999 },
        new object[] { 0.01 },
        new object[] { 87.0001 },
        new object[] { 511.75 },
    };

    [Theory]
    [MemberData(nameof(FractionalWidths))]
    public void Regression_FractionalSingleLine_FitsTextureWidth(double measuredWidth)
    {
        int texWidth = UixTextLayout.TextureWidth(new[] { measuredWidth });

        Assert.True(texWidth >= (int)Math.Ceiling(measuredWidth),
            $"TextureWidth {texWidth} < ceil({measuredWidth}) = {Math.Ceiling(measuredWidth)}");
        // The old truncated width would have re-broken under `nextWidth >= usableWidth`; the texture
        // must be strictly wider than the measured width so that comparison can never trip.
        Assert.True(texWidth > measuredWidth + Eps,
            $"TextureWidth {texWidth} is not strictly greater than the measured width {measuredWidth}");
    }

    // ---- BreakBeforeWideWords (every character is 10 wide) ----

    private static string Break(string text, double maxWidth = 50) => UixTextLayout.BreakBeforeWideWords(text, maxWidth, word => word.Length * 10.0);

    [Theory]
    [InlineData("")]
    [InlineData("word")]
    [InlineData("some more word")]
    [InlineData("aaaaaaaaaa")] // the only word
    [InlineData("aaaaaaaaaa bb cc")] // the first word: vanilla cuts it itself
    [InlineData(" aaaaaaaaaa")] // still the first word
    [InlineData("aa\naaaaaaaaaa")] // starts a line already
    [InlineData("aa\n aaaaaaaaaa")]
    [InlineData("aa\r\n aaaaaaaaaa")]
    [InlineData("aa ")]
    public void BreakBeforeWideWords_NothingToDo_SameInstance(string text) => Assert.Same(text, Break(text));

    [Theory]
    [InlineData("aa bbbbbbbbbb cc", "aa\nbbbbbbbbbb cc")]
    [InlineData("aa bbbb ccccc", "aa bbbb\nccccc")] // exactly as wide as the box
    [InlineData("aa bbbbbb cccccc d", "aa\nbbbbbb\ncccccc d")]
    [InlineData("aaaaaa bbbbbb", "aaaaaa\nbbbbbb")]
    [InlineData("aa  bbbbbb", "aa \nbbbbbb")] // only the space next to the word
    [InlineData("aa\nbb cccccc\ndd", "aa\nbb\ncccccc\ndd")]
    public void BreakBeforeWideWords_OnlyBeforeWordsAsWideAsTheBox(string text, string expected) => Assert.Equal(expected, Break(text));

    [Fact]
    public void BreakBeforeWideWords_MeasuresSingleWords()
    {
        var measured = new List<string>();
        UixTextLayout.BreakBeforeWideWords("one two\nthree four\r\nfive", 1000, word =>
        {
            measured.Add(word);
            return 1;
        });
        Assert.Equal(new[] { "two", "four" }, measured);
    }

    /// <summary>A single character cannot be cut, whatever its width.</summary>
    [Fact]
    public void BreakBeforeWideWords_SingleCharacter_Kept() => Assert.Equal("aa b", Break("aa b", 5));

    [Fact]
    public void BreakBeforeWideWords_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixTextLayout.BreakBeforeWideWords(null!, 50, _ => 1));
        Assert.Throws<ArgumentNullException>(() => UixTextLayout.BreakBeforeWideWords("a", 50, null!));
    }
}
