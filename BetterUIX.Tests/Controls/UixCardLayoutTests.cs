using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixCardLayoutTests
{
    // ---- ContentTop ----

    [Theory]
    [InlineData(16.0, 8.0, 20.0, 40.0, 92.0)]  // 16 + (20+8) + (40+8)
    [InlineData(16.0, 8.0, 20.0, 0.0, 44.0)]   // body absent: no body height, no body gap
    [InlineData(16.0, 8.0, 0.0, 40.0, 64.0)]   // title absent: no title height, no title gap
    [InlineData(16.0, 8.0, 0.0, 0.0, 16.0)]    // both absent: padding only
    [InlineData(0.0, 8.0, 20.0, 40.0, 76.0)]
    [InlineData(12.0, 0.0, 10.0, 10.0, 32.0)]
    public void ContentTop_AddsPresentSectionsWithTrailingGap(double pad, double gap, double title, double body, double expected)
    {
        Assert.Equal(expected, UixCardLayout.ContentTop(pad, gap, title, body), 9);
    }

    [Theory]
    [InlineData(-5.0, 8.0, 0.0, 0.0, 0.0)]     // negative padding clamped
    [InlineData(16.0, 8.0, -20.0, -40.0, 16.0)] // negative sections treated as absent
    public void ContentTop_NegativeInputs_AreIgnored(double pad, double gap, double title, double body, double expected)
    {
        Assert.Equal(expected, UixCardLayout.ContentTop(pad, gap, title, body), 9);
    }

    // ---- AutoHeight ----

    [Theory]
    [InlineData(16.0, 8.0, 0.0, 0.0, 0.0, 0.0, 32.0)]       // all empty: padding only
    [InlineData(16.0, 8.0, 20.0, 0.0, 0.0, 0.0, 52.0)]      // one section: no gap
    [InlineData(16.0, 8.0, 0.0, 0.0, 50.0, 0.0, 82.0)]
    [InlineData(16.0, 8.0, 20.0, 40.0, 0.0, 0.0, 100.0)]    // two sections: one gap
    [InlineData(16.0, 8.0, 20.0, 0.0, 0.0, 30.0, 90.0)]     // non-adjacent pair still one gap
    [InlineData(16.0, 8.0, 20.0, 40.0, 50.0, 0.0, 158.0)]   // three: two gaps
    [InlineData(16.0, 8.0, 20.0, 40.0, 50.0, 30.0, 196.0)]  // four: three gaps
    [InlineData(0.0, 0.0, 20.0, 40.0, 50.0, 30.0, 140.0)]
    public void AutoHeight_OneGapBetweenEachPairOfPresentSections(
        double pad, double gap, double title, double body, double content, double footer, double expected)
    {
        Assert.Equal(expected, UixCardLayout.AutoHeight(pad, gap, title, body, content, footer), 9);
    }

    [Theory]
    [InlineData(-4.0, 8.0, 0.0, 0.0, 0.0, 0.0, 0.0)]
    [InlineData(16.0, 8.0, -1.0, -1.0, -1.0, -1.0, 32.0)]
    [InlineData(16.0, 8.0, -1.0, 40.0, -1.0, 0.0, 72.0)]
    public void AutoHeight_NegativeInputs_AreIgnored(
        double pad, double gap, double title, double body, double content, double footer, double expected)
    {
        Assert.Equal(expected, UixCardLayout.AutoHeight(pad, gap, title, body, content, footer), 9);
    }

    // ---- FooterTop ----

    [Theory]
    [InlineData(200.0, 16.0, 30.0, 154.0)]
    [InlineData(200.0, 0.0, 30.0, 170.0)]
    [InlineData(200.0, 16.0, 0.0, 184.0)]
    [InlineData(200.0, -16.0, -30.0, 200.0)] // negatives clamped
    public void FooterTop_IsAnchoredToBottomPadding(double cardH, double pad, double footer, double expected)
    {
        Assert.Equal(expected, UixCardLayout.FooterTop(cardH, pad, footer), 9);
    }

    // ---- Consistency ----

    [Theory]
    [InlineData(16.0, 8.0, 20.0, 40.0, 50.0, 30.0)]
    [InlineData(16.0, 8.0, 0.0, 40.0, 50.0, 30.0)]
    [InlineData(16.0, 8.0, 20.0, 0.0, 50.0, 30.0)]
    [InlineData(16.0, 8.0, 0.0, 0.0, 50.0, 30.0)]
    [InlineData(0.0, 0.0, 20.0, 40.0, 1.0, 1.0)]
    [InlineData(12.5, 6.25, 17.3, 33.7, 0.5, 24.1)]
    [InlineData(4.0, 12.0, 0.0, 9.0, 120.0, 2.0)]
    public void AutoHeight_EqualsContentTopPlusContentGapFooterPadding(
        double pad, double gap, double title, double body, double content, double footer)
    {
        double expected = UixCardLayout.ContentTop(pad, gap, title, body) + content + gap + footer + pad;
        double actual = UixCardLayout.AutoHeight(pad, gap, title, body, content, footer);
        Assert.Equal(expected, actual, 9);

        // The footer of an auto-height card sits right after content + gap.
        Assert.Equal(
            UixCardLayout.ContentTop(pad, gap, title, body) + content + gap,
            UixCardLayout.FooterTop(actual, pad, footer),
            9);
    }
}
