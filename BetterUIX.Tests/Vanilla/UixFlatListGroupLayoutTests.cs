using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixFlatListGroupLayout.Place"/>: the group header row geometry (divider <see cref="UixFlatListGroupLayout.DividerBottomInset"/>
/// above the row band's bottom, label <see cref="UixFlatListGroupLayout.LabelGap"/> above the divider), rounded half up per GUI scale.
/// </summary>
public class UixFlatListGroupLayoutTests
{
    private static readonly UixRect Band = new(10f, 105f, 500f, 40f);

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixFlatListGroupLayout.LabelInsetX);
        Assert.Equal(4f, UixFlatListGroupLayout.DividerBottomInset);
        Assert.Equal(UixNavigationStyles.HeadingBottomInset, UixFlatListGroupLayout.DividerBottomInset);
        Assert.Equal(4f, UixFlatListGroupLayout.LabelGap);
        Assert.Equal(2f, UixFlatListGroupLayout.DividerInsetX);
        Assert.Equal(UixFlatListStyles.HighlightInsetX, UixFlatListGroupLayout.DividerInsetX);
    }

    [Fact]
    public void Scale1_ExactNumbers()
    {
        // bottom 145 - 4 = 141, 1 px line from 140; label 18 high: 140 - 4 - 18 = 118; divider 12 .. 508.
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(Band, 18f, 1f, 1f);
        Assert.Equal(20f, p.LabelX);
        Assert.Equal(118f, p.LabelY);
        AssertRect(new UixRect(12f, 140f, 496f, 1f), p.Divider);
    }

    [Fact]
    public void Scale125_ExactNumbers()
    {
        // band 50 high (40 * 1.25): bottom RHU(155 - 5) = 150, line 1 from 149; x RHU(22.5) = 23; label 22.5: RHU(149 - 5 - 22.5) = 122.
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10f, 105f, 500f, 50f), 22.5f, 1.25f, 1f);
        Assert.Equal(23f, p.LabelX);
        Assert.Equal(122f, p.LabelY);
        AssertRect(new UixRect(13f, 149f, 495f, 1f), p.Divider); // RHU(12.5) = 13 .. RHU(507.5) = 508
    }

    [Fact]
    public void Scale15_ExactNumbers()
    {
        // band 60 high: bottom RHU(165 - 6) = 159, 2 px line from 157; x 25; label 27: 157 - 6 - 27 = 124; divider 13 .. 507.
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10f, 105f, 500f, 60f), 27f, 1.5f, 2f);
        Assert.Equal(25f, p.LabelX);
        Assert.Equal(124f, p.LabelY);
        AssertRect(new UixRect(13f, 157f, 494f, 2f), p.Divider);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void InvalidGuiScale_FallsBackToOne(float scale)
    {
        Assert.Equal(UixFlatListGroupLayout.Place(Band, 18f, 1f, 1f), UixFlatListGroupLayout.Place(Band, 18f, scale, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void LineWidthZeroOrInvalid_NoDivider_LabelStacksOnTheBottomEdge(float line)
    {
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(Band, 18f, 1f, line);
        Assert.Equal(default, p.Divider);
        Assert.Equal(20f, p.LabelX);
        Assert.Equal(141f - 4f - 18f, p.LabelY); // no line between the bottom edge and the label gap
    }

    [Theory]
    [InlineData(4f)] // 12 .. 12: zero wide
    [InlineData(3f)] // end before start
    [InlineData(0f)]
    [InlineData(-20f)]
    public void BandTooNarrowForDivider_NoDivider_LabelKeepsItsPlace(float width)
    {
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10f, 105f, width, 40f), 18f, 1f, 1f);
        Assert.Equal(default, p.Divider);
        Assert.Equal(20f, p.LabelX);
        Assert.Equal(118f, p.LabelY);
    }

    [Fact]
    public void BandJustWideEnough_OnePixelDivider()
    {
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10f, 105f, 5f, 40f), 18f, 1f, 1f);
        AssertRect(new UixRect(12f, 140f, 1f, 1f), p.Divider);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void LabelHeightZeroOrInvalid_LabelTopAtTheGap(float lh)
    {
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(Band, lh, 1f, 1f);
        Assert.Equal(136f, p.LabelY); // 140 - 4
        AssertRect(new UixRect(12f, 140f, 496f, 1f), p.Divider);
    }

    [Fact]
    public void Rounding_FractionalBand_SnapsEveryEdge()
    {
        // bottom RHU(145.6 - 4) = 142, line from 141; x RHU(20.4) = 20; label 18.3: RHU(141 - 4 - 18.3) = RHU(118.7) = 119;
        // divider RHU(12.4) = 12 .. RHU(508.4) = 508.
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10.4f, 105.6f, 500f, 40f), 18.3f, 1f, 1f);
        Assert.Equal(20f, p.LabelX);
        Assert.Equal(119f, p.LabelY);
        AssertRect(new UixRect(12f, 141f, 496f, 1f), p.Divider);
    }

    [Fact]
    public void Rounding_HalvesRoundUp()
    {
        // bottom RHU(144.5 - 4) = 141, line from 140; x RHU(20.5) = 21; divider RHU(12.5) = 13 .. RHU(508.5) = 509; label RHU(140 - 4 - 17.5) = 119.
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(new UixRect(10.5f, 104.5f, 500f, 40f), 17.5f, 1f, 1f);
        Assert.Equal(21f, p.LabelX);
        Assert.Equal(119f, p.LabelY);
        AssertRect(new UixRect(13f, 140f, 496f, 1f), p.Divider);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EveryEdgeIsWholePixel_LabelAboveDivider_DividerInsideBand(float scale)
    {
        var band = new UixRect(10.3f, 104.7f, 500f, 40f * scale);
        float line = UixPixel.Line(1f, scale);
        UixFlatListGroupPlacement p = UixFlatListGroupLayout.Place(band, 15.7f * scale, scale, line);
        foreach (float v in new[] { p.LabelX, p.LabelY, p.Divider.X, p.Divider.Y, p.Divider.Right, p.Divider.Bottom })
        {
            Assert.Equal(System.MathF.Round(v), v);
        }
        Assert.True(p.LabelY + 15.7f * scale <= p.Divider.Y, "The label must end above the divider.");
        Assert.True(p.Divider.X >= band.X && p.Divider.Right <= band.Right + 0.5f);
        Assert.True(p.Divider.Bottom <= band.Bottom);
    }
}
