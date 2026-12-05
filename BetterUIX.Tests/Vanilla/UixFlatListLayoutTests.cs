using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixFlatListLayoutTests
{
    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static readonly UixRect Band = new(10f, 105f, 500f, 40f);

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(5f, UixFlatListLayout.RowTopOffset);
        Assert.Equal(50f, UixFlatListLayout.CullMargin);
        Assert.Equal(40f, UixFlatListLayout.CellHeight);
        Assert.Equal(5f, UixFlatListLayout.CellSpacing);
        Assert.Equal(8f, UixFlatListLayout.YPad);
    }

    [Fact]
    public void RowY_AddsVanillaOffset()
    {
        Assert.Equal(113f, UixFlatListLayout.RowY(100.0, 8.0));
        Assert.Equal(5f, UixFlatListLayout.RowY(0.0, 0.0));
        Assert.Equal(-15f, UixFlatListLayout.RowY(0.0, -20.0));
    }

    [Theory]
    [InlineData(40f, 5f, 2f, 90.0)]
    [InlineData(40f, 5f, 1f, 45.0)]
    [InlineData(40f, 5f, float.NaN, 45.0)]
    [InlineData(40f, 5f, 0f, 45.0)]
    [InlineData(40f, 5f, -2f, 45.0)]
    [InlineData(40f, 5f, float.PositiveInfinity, 45.0)]
    public void RowStep_ScaledCellPlusSpacing(float cell, float spacing, float scale, double expected)
    {
        Assert.Equal(expected, UixFlatListLayout.RowStep(cell, spacing, scale), 5);
    }

    [Fact]
    public void RowBand_ExactNumbers()
    {
        AssertRect(new UixRect(10, 105, 500, 40), UixFlatListLayout.RowBand(10.0, 113f, 500.0, 40f, 8f, 1f));
        AssertRect(new UixRect(10, 97, 500, 80), UixFlatListLayout.RowBand(10.0, 113f, 500.0, 40f, 8f, 2f));
    }

    [Fact]
    public void RowBand_InvalidScaleAndNegativeSizes()
    {
        AssertRect(new UixRect(10, 105, 500, 40), UixFlatListLayout.RowBand(10.0, 113f, 500.0, 40f, 8f, float.NaN));
        AssertRect(new UixRect(10, 105, 500, 40), UixFlatListLayout.RowBand(10.0, 113f, 500.0, 40f, 8f, 0f));
        AssertRect(new UixRect(10, 105, 0, 0), UixFlatListLayout.RowBand(10.0, 113f, -500.0, -40f, 8f, 1f));
    }

    [Theory]
    [InlineData(10, 120, false)]   // x == left: vanilla uses x > left
    [InlineData(11, 120, true)]
    [InlineData(510, 120, true)]   // x == right: inclusive
    [InlineData(511, 120, false)]
    [InlineData(100, 105, true)]   // y == top: inclusive
    [InlineData(100, 104, false)]
    [InlineData(100, 145, true)]   // y == bottom: inclusive
    [InlineData(100, 146, false)]
    public void IsOverRow_VanillaEdges(int x, int y, bool expected)
    {
        Assert.Equal(expected, UixFlatListLayout.IsOverRow(x, y, Band));
    }

    [Theory]
    [InlineData(-50.0, false)]
    [InlineData(-49.9, true)]
    [InlineData(0.0, true)]
    [InlineData(549.9, true)]
    [InlineData(550.0, false)]
    public void IsDrawn_CullsOutsideMargin(double offset, bool expected)
    {
        Assert.Equal(expected, UixFlatListLayout.IsDrawn(offset, 500.0));
    }

    [Fact]
    public void Highlight_InsetScaled()
    {
        AssertRect(new UixRect(14, 105, 492, 40), UixFlatListLayout.Highlight(Band, 2f, 2f));
        AssertRect(new UixRect(12, 105, 496, 40), UixFlatListLayout.Highlight(Band, 2f, 1f));
    }

    [Fact]
    public void Highlight_NarrowBand_ZeroWidthCentred()
    {
        var narrow = new UixRect(10f, 105f, 6f, 40f);
        AssertRect(new UixRect(13, 105, 0, 40), UixFlatListLayout.Highlight(narrow, 2f, 2f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void Highlight_InvalidScale_CountsAsOne(float scale)
    {
        AssertRect(new UixRect(12, 105, 496, 40), UixFlatListLayout.Highlight(Band, 2f, scale));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-4f)]
    [InlineData(float.PositiveInfinity)]
    public void Highlight_InvalidInset_NoInset(float inset)
    {
        AssertRect(Band, UixFlatListLayout.Highlight(Band, inset, 2f));
    }
}

public class UixFlatListStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    [Fact]
    public void Constants_MatchHandover()
    {
        Assert.Equal(0.75f, UixFlatListStyles.HoverFillAlpha);
        Assert.Equal(0.6f, UixFlatListStyles.HoverBorderAlpha);
        Assert.Equal(2f, UixFlatListStyles.HighlightInsetX);
    }

    [Fact]
    public void HoverFill_IsSurfaceRaisedAt75Percent()
    {
        UixColor raised = Theme.Colors.SurfaceRaised;
        UixColor fill = UixFlatListStyles.HoverFill(Theme);
        Assert.Equal(raised.R, fill.R);
        Assert.Equal(raised.G, fill.G);
        Assert.Equal(raised.B, fill.B);
        Assert.Equal(raised.A * 0.75f, fill.A, 5);
    }

    [Fact]
    public void HoverBorder_IsBorderAt60Percent()
    {
        UixColor border = Theme.Colors.Border;
        UixColor color = UixFlatListStyles.HoverBorder(Theme);
        Assert.Equal(border.R, color.R);
        Assert.Equal(border.G, color.G);
        Assert.Equal(border.B, color.B);
        Assert.Equal(border.A * 0.6f, color.A, 5);
    }

    [Fact]
    public void HoverColours_FollowTheTheme()
    {
        UixTheme custom = Theme with
        {
            Colors = Theme.Colors with { SurfaceRaised = new UixColor(0.2f, 0.4f, 0.6f, 0.8f), Border = new UixColor(1f, 0f, 0f, 0.5f) },
        };
        Assert.Equal(new UixColor(0.2f, 0.4f, 0.6f, 0.8f * 0.75f), UixFlatListStyles.HoverFill(custom));
        Assert.Equal(new UixColor(1f, 0f, 0f, 0.5f * 0.6f), UixFlatListStyles.HoverBorder(custom));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixFlatListStyles.HoverFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixFlatListStyles.HoverBorder(null!));
    }
}
