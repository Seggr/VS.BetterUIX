using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Run 2 item d1: restyled vertical tabs of the dev tool editors (<see cref="UixDevToolTabsLayout"/>), exact numbers.</summary>
public class UixDevToolTabsLayoutTests
{
    private static readonly double[] FourTabs = { 0, 0, 0, 0 };

    private static readonly double[] FiveTabsPadded = { 0, 0, 0, 0, 15 };

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal("transformeditor", UixDevToolTabsLayout.ComposerName);
        Assert.Equal(25.0, UixDevToolTabsLayout.TabHeight);
        Assert.Equal(5.0, UixDevToolTabsLayout.TabSpacing);
        Assert.Equal(3.0, UixDevToolTabsLayout.HitSlopLeft);
        Assert.Equal(4.0, UixDevToolTabsLayout.PanelPadding);
        Assert.Equal((double)UixDialogShellLayout.InsetPadding, UixDevToolTabsLayout.PanelPadding);
        Assert.Equal(-1, UixDevToolTabsLayout.NoHit);
    }

    // ---------- IsDevToolComposer ----------

    [Theory]
    [InlineData("transformeditor", true)]
    [InlineData("TransformEditor", false)]
    [InlineData(null, false)]
    [InlineData("tickprofiler", false)]
    [InlineData("", false)]
    public void IsDevToolComposer_OrdinalMatchOnly(string? name, bool expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.IsDevToolComposer(name));
    }

    // ---------- TabWidth / LabelRoom ----------

    [Theory]
    [InlineData(150, 120, 12, 4, 300, 150)] // vanilla width wins
    [InlineData(100, 120, 12, 4, 300, 148)] // label 120 + 2*12 + 4
    [InlineData(100, 400, 12, 4, 300, 300)] // capped at max width
    [InlineData(double.NaN, double.NaN, 12, 4, 300, 28)] // NaN counts as 0
    [InlineData(-5, 10, 12, 4, double.NaN, 0)] // NaN max -> 0
    public void TabWidth_ExactNumbers(double vanilla, double label, double padX, double panelPad, double max, double expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.TabWidth(vanilla, label, padX, panelPad, max), 6);
    }

    [Theory]
    [InlineData(148, 12, 4, 120)]
    [InlineData(10, 12, 4, 0)]
    public void LabelRoom_ExactNumbers(double tabWidth, double padX, double panelPad, double expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.LabelRoom(tabWidth, padX, panelPad), 6);
    }

    [Fact]
    public void LabelRoom_InvertsTabWidth()
    {
        double width = UixDevToolTabsLayout.TabWidth(100, 120, 12, 4, 300);
        Assert.Equal(120, UixDevToolTabsLayout.LabelRoom(width, 12, 4), 6);
    }

    // ---------- TabTop ----------

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 60)]
    public void TabTop_NoPadding_RowPlusSpacing(int index, double expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.TabTop(FourTabs, index, 25, 5), 6);
    }

    [Theory]
    [InlineData(4, 135)]
    [InlineData(5, 165)]
    public void TabTop_PaddingTopAddsFromItsTabOn(int index, double expected)
    {
        double[] pads = { 0, 0, 0, 0, 15, 0 };
        Assert.Equal(expected, UixDevToolTabsLayout.TabTop(pads, index, 25, 5), 6);
    }

    [Fact]
    public void TabTop_NullPaddings_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixDevToolTabsLayout.TabTop(null!, 0, 25, 5));
    }

    // ---------- HitTest ----------

    [Theory]
    [InlineData(200, 10, 0)]
    [InlineData(200, 29.9, 0)] // spacing below a tab belongs to it
    [InlineData(200, 30, -1)] // exclusive boundary
    [InlineData(200, 31, 1)]
    [InlineData(147, 10, -1)] // right - width - slop, exclusive
    [InlineData(148, 10, 0)] // inside the 3 px left slop
    [InlineData(299, 10, 0)]
    [InlineData(300, 10, -1)] // right edge exclusive
    [InlineData(200, 0, -1)] // top exclusive
    [InlineData(200, 119.9, 3)]
    [InlineData(200, 120, -1)] // past the last tab
    public void HitTest_FourTabs_ExactBoundaries(double x, double y, int expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.HitTest(x, y, 300, 150, FourTabs, 25, 5));
    }

    [Theory]
    [InlineData(200, 125, -1)] // in tab 4's padding-top gap
    [InlineData(200, 136, 4)]
    public void HitTest_PaddingTop_GapIsNoHit(double x, double y, int expected)
    {
        Assert.Equal(expected, UixDevToolTabsLayout.HitTest(x, y, 300, 150, FiveTabsPadded, 25, 5));
    }

    [Fact]
    public void HitTest_MissReturnsNoHit_NullThrows()
    {
        Assert.Equal(UixDevToolTabsLayout.NoHit, UixDevToolTabsLayout.HitTest(0, 10, 300, 150, FourTabs, 25, 5));
        Assert.Throws<ArgumentNullException>(() => UixDevToolTabsLayout.HitTest(200, 10, 300, 150, null!, 25, 5));
    }

    [Fact]
    public void HitTest_AgreesWithTabTop()
    {
        for (int i = 0; i < FiveTabsPadded.Length; i++)
        {
            double top = UixDevToolTabsLayout.TabTop(FiveTabsPadded, i, 25, 5);
            Assert.Equal(i, UixDevToolTabsLayout.HitTest(200, top + 1, 300, 150, FiveTabsPadded, 25, 5));
        }
    }

    // ---------- PanelRect / ItemRect / PanelRadii ----------

    [Fact]
    public void PanelRect_ExactNumbers()
    {
        AssertRect(new UixRect(146, 6, 154, 123), UixDevToolTabsLayout.PanelRect(300, 150, 10, 125, 4));
    }

    [Fact]
    public void PanelRect_ReachesWindowEdge()
    {
        UixRect r = UixDevToolTabsLayout.PanelRect(300, 150, 10, 125, 4);
        Assert.Equal(300f, r.X + r.Width, 4);
    }

    [Fact]
    public void ItemRect_ExactNumbers()
    {
        AssertRect(new UixRect(150, 40, 146, 25), UixDevToolTabsLayout.ItemRect(300, 150, 40, 25, 4));
    }

    [Fact]
    public void PanelRadii_RoundLeft_SquareRight()
    {
        Assert.Equal(new UixCornerRadii(6, 0, 0, 6), UixDevToolTabsLayout.PanelRadii(6));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-2f)]
    public void PanelRadii_InvalidRadius_AllZero(float radius)
    {
        Assert.Equal(new UixCornerRadii(0, 0, 0, 0), UixDevToolTabsLayout.PanelRadii(radius));
    }
}
