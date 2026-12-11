using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixNavColumnLayout"/>: a vertical nav list of equal items in a fixed-height column — content height, item tops, whether it
/// scrolls (and the gutter it then gives up) and the offset that reveals one item. The settings window's page list is the real case:
/// 36 px items 2 px apart in a 266 px column at the minimum window size.
/// </summary>
public class UixNavColumnLayoutTests
{
    private const float Eps = 1e-3f;
    private const float ItemH = 36f;
    private const float Gap = 2f;
    private const float Gutter = 12f;

    /// <summary>The settings window's page column at its minimum size (640 x 400).</summary>
    private static readonly UixRect Column = new(10f, 78f, 184f, 266f);

    private static UixNavColumnFit FitEight() => UixNavColumnLayout.Fit(Column, 8, ItemH, Gap, Gutter);

    // ---------- ContentHeight ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ContentHeight_NoItems_IsZero(int count)
    {
        Assert.Equal(0f, UixNavColumnLayout.ContentHeight(count, ItemH, Gap));
    }

    [Fact]
    public void ContentHeight_OneItem_IsItemHeight_NoGap()
    {
        Assert.Equal(ItemH, UixNavColumnLayout.ContentHeight(1, ItemH, Gap));
    }

    [Theory]
    [InlineData(8, 302f)]
    [InlineData(7, 264f)]
    [InlineData(2, 74f)]
    public void ContentHeight_ItemsAndGapsBetween(int count, float expected)
    {
        Assert.Equal(expected, UixNavColumnLayout.ContentHeight(count, ItemH, Gap), Eps);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-36f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ContentHeight_BadItemHeight_CountsAsZero(float itemHeight)
    {
        // 8 items of 0 with 7 gaps of 2.
        Assert.Equal(14f, UixNavColumnLayout.ContentHeight(8, itemHeight, Gap), Eps);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-2f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ContentHeight_BadGap_CountsAsZero(float gap)
    {
        Assert.Equal(288f, UixNavColumnLayout.ContentHeight(8, ItemH, gap), Eps);
    }

    // ---------- ItemTop ----------

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 38f)]
    [InlineData(7, 266f)]
    public void ItemTop_IsIndexTimesItemPlusGap(int index, float expected)
    {
        Assert.Equal(expected, UixNavColumnLayout.ItemTop(index, ItemH, Gap), Eps);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ItemTop_NegativeIndex_IsZero(int index)
    {
        Assert.Equal(0f, UixNavColumnLayout.ItemTop(index, ItemH, Gap));
    }

    [Fact]
    public void ItemTop_BadSizes_CountAsZero()
    {
        Assert.Equal(7f * ItemH, UixNavColumnLayout.ItemTop(7, ItemH, float.NaN), Eps);
        Assert.Equal(7f * Gap, UixNavColumnLayout.ItemTop(7, -5f, Gap), Eps);
        Assert.Equal(0f, UixNavColumnLayout.ItemTop(7, float.PositiveInfinity, float.NaN));
    }

    // ---------- Fit ----------

    [Fact]
    public void Fit_SevenEntries_FitTheColumn_FullWidth()
    {
        UixNavColumnFit fit = UixNavColumnLayout.Fit(Column, 7, ItemH, Gap, Gutter);

        Assert.False(fit.Scrolls);
        Assert.Equal(184f, fit.ListWidth, Eps);
        Assert.Equal(264f, fit.ContentHeight, Eps);
        Assert.Equal(Column, fit.Viewport);
    }

    [Fact]
    public void Fit_EightEntries_Scroll_ListGivesUpTheGutter()
    {
        UixNavColumnFit fit = FitEight();

        Assert.True(fit.Scrolls);
        Assert.Equal(172f, fit.ListWidth, Eps);
        Assert.Equal(302f, fit.ContentHeight, Eps);
        Assert.Equal(Column, fit.Viewport);
    }

    [Fact]
    public void Fit_NoItems_DoesNotScroll()
    {
        UixNavColumnFit fit = UixNavColumnLayout.Fit(Column, 0, ItemH, Gap, Gutter);

        Assert.False(fit.Scrolls);
        Assert.Equal(0f, fit.ContentHeight);
        Assert.Equal(184f, fit.ListWidth, Eps);
    }

    [Theory]
    [InlineData(266.5f, false)]  // half a pixel over: no scrolling
    [InlineData(266.25f, false)]
    [InlineData(266f, false)]    // exactly fits
    [InlineData(266.75f, true)]  // more than half a pixel over
    [InlineData(267f, true)]
    public void Fit_ScrollsOnlyWhenMoreThanHalfAPixelOver(float itemHeight, bool scrolls)
    {
        UixNavColumnFit fit = UixNavColumnLayout.Fit(Column, 1, itemHeight, Gap, Gutter);

        Assert.Equal(scrolls, fit.Scrolls);
        Assert.Equal(scrolls ? 172f : 184f, fit.ListWidth, Eps);
    }

    [Fact]
    public void Fit_GutterWiderThanColumn_ListWidthIsZero()
    {
        var narrow = new UixRect(0f, 0f, 8f, 266f);
        UixNavColumnFit fit = UixNavColumnLayout.Fit(narrow, 8, ItemH, Gap, Gutter);

        Assert.True(fit.Scrolls);
        Assert.Equal(0f, fit.ListWidth);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-184f)]
    [InlineData(float.PositiveInfinity)]
    public void Fit_BadColumnWidth_ListWidthIsZero(float width)
    {
        var column = new UixRect(10f, 78f, width, 266f);

        Assert.Equal(0f, UixNavColumnLayout.Fit(column, 7, ItemH, Gap, Gutter).ListWidth);
        Assert.Equal(0f, UixNavColumnLayout.Fit(column, 8, ItemH, Gap, Gutter).ListWidth);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-12f)]
    [InlineData(float.PositiveInfinity)]
    public void Fit_BadGutter_CountsAsZero(float gutter)
    {
        UixNavColumnFit fit = UixNavColumnLayout.Fit(Column, 8, ItemH, Gap, gutter);

        Assert.True(fit.Scrolls);
        Assert.Equal(184f, fit.ListWidth, Eps);
    }

    [Fact]
    public void Fit_ViewportIsTheColumnUnchanged()
    {
        var column = new UixRect(3.5f, -7f, 120f, 50f);

        Assert.Equal(column, UixNavColumnLayout.Fit(column, 8, ItemH, Gap, Gutter).Viewport);
        Assert.Equal(column, UixNavColumnLayout.Fit(column, 1, ItemH, Gap, Gutter).Viewport);
    }

    [Fact]
    public void Fit_BadColumnHeight_CountsAsZero_SoAnyContentScrolls()
    {
        var column = new UixRect(10f, 78f, 184f, float.NaN);

        Assert.True(UixNavColumnLayout.Fit(column, 1, ItemH, Gap, Gutter).Scrolls);
    }

    // ---------- Fit on the real settings window geometry ----------

    [Fact]
    public void Fit_SettingsWindowMinimumSize_NavColumnIsTheTestColumn()
    {
        Assert.Equal(Column, UixSettingsWindowLayout.ComputeForSize(640f, 400f).Nav);
    }

    [Fact]
    public void Fit_SettingsWindowMinimumSize_EightPagesScroll_SevenDoNot()
    {
        UixRect nav = UixSettingsWindowLayout.ComputeForSize(640f, 400f).Nav;

        Assert.True(UixNavColumnLayout.Fit(nav, 8, ItemH, Gap, UixScrollView.Gutter).Scrolls);
        Assert.False(UixNavColumnLayout.Fit(nav, 7, ItemH, Gap, UixScrollView.Gutter).Scrolls);
    }

    [Fact]
    public void Fit_SettingsWindowDefaultSize_EightPagesDoNotScroll()
    {
        UixRect nav = UixSettingsWindowLayout.ComputeForSize(880f, 600f).Nav;

        UixNavColumnFit fit = UixNavColumnLayout.Fit(nav, 8, ItemH, Gap, UixScrollView.Gutter);

        Assert.False(fit.Scrolls);
        Assert.Equal(nav.Width, fit.ListWidth, Eps);
    }

    // ---------- Reveal ----------

    [Fact]
    public void Reveal_NonScrollingFit_IsZero()
    {
        UixNavColumnFit fit = UixNavColumnLayout.Fit(Column, 7, ItemH, Gap, Gutter);

        Assert.Equal(0f, UixNavColumnLayout.Reveal(fit, 0f, 6, ItemH, Gap));
        Assert.Equal(0f, UixNavColumnLayout.Reveal(fit, 50f, 6, ItemH, Gap));
    }

    [Fact]
    public void Reveal_LastOfEight_FromTop_ScrollsToTheBottom()
    {
        Assert.Equal(36f, UixNavColumnLayout.Reveal(FitEight(), 0f, 7, ItemH, Gap), Eps);
    }

    [Fact]
    public void Reveal_FirstOfEight_FromTheBottom_ScrollsToTheTop()
    {
        Assert.Equal(0f, UixNavColumnLayout.Reveal(FitEight(), 36f, 0, ItemH, Gap), Eps);
    }

    [Theory]
    [InlineData(0f, 0)]
    [InlineData(0f, 6)]   // 228..264 inside 0..266
    [InlineData(20f, 3)]  // 114..150 inside 20..286
    [InlineData(36f, 1)]  // 38..74 inside 36..302
    [InlineData(36f, 7)]
    public void Reveal_VisibleItem_KeepsTheOffset(float offset, int index)
    {
        Assert.Equal(offset, UixNavColumnLayout.Reveal(FitEight(), offset, index, ItemH, Gap), Eps);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(20)]
    [InlineData(int.MaxValue / 64)]
    public void Reveal_IndexPastTheEnd_ClampsToTheBottom(int index)
    {
        Assert.Equal(36f, UixNavColumnLayout.Reveal(FitEight(), 0f, index, ItemH, Gap), Eps);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Reveal_NegativeIndex_RevealsTheFirstItem(int index)
    {
        Assert.Equal(0f, UixNavColumnLayout.Reveal(FitEight(), 36f, index, ItemH, Gap));
        Assert.Equal(0f, UixNavColumnLayout.Reveal(FitEight(), 0f, index, ItemH, Gap));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Reveal_NonFiniteOffset_StillRevealsTheItem(float offset)
    {
        Assert.Equal(0f, UixNavColumnLayout.Reveal(FitEight(), offset, 0, ItemH, Gap));
        Assert.Equal(36f, UixNavColumnLayout.Reveal(FitEight(), offset, 7, ItemH, Gap), Eps);
    }

    [Fact]
    public void Reveal_OffsetBeyondTheBottom_IsClamped()
    {
        Assert.Equal(36f, UixNavColumnLayout.Reveal(FitEight(), 500f, 7, ItemH, Gap), Eps);
        Assert.Equal(0f, UixNavColumnLayout.Reveal(FitEight(), -50f, 0, ItemH, Gap));
    }
}
