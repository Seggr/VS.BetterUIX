using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixHandbookLayoutTests
{
    private const float P = UixDialogShellLayout.Padding;

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static UixRect ContentArea(UixHandbookGeometry g) => new(P, P, g.Width - 2 * P, g.Height - 2 * P);

    private static UixRect[] OverviewRects(UixHandbookGeometry g) =>
        new[] { g.Nav, g.Pause, g.Search, g.CategoryFilter, g.ResultCount, g.ListWell, g.ListScrollbar, g.Back, g.CloseHandbook };

    private static UixRect[] DetailRects(UixHandbookGeometry g) =>
        new[] { g.Nav, g.Pause, g.PageWell, g.PageScrollbar, g.Back, g.Overview, g.Close };

    private static void AssertNoOverlaps(UixRect[] rects)
    {
        for (int i = 0; i < rects.Length; i++)
        {
            for (int j = i + 1; j < rects.Length; j++)
            {
                Assert.False(rects[i].Intersects(rects[j]), $"{rects[i]} overlaps {rects[j]}");
            }
        }
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchHandover()
    {
        Assert.Equal(180f, UixHandbookLayout.NavWidth);
        Assert.Equal(500f, UixHandbookLayout.ListWidth);
        Assert.Equal(500f, UixHandbookLayout.DefaultListHeight);
        Assert.Equal(4096f, UixHandbookLayout.MaxListHeight);
        Assert.Equal(230f, UixHandbookLayout.SearchWidth);
        Assert.Equal(8f, UixHandbookLayout.CategoryGap);
        Assert.Equal(180f, UixHandbookLayout.CategoryWidth);
        Assert.Equal(12f, UixHandbookLayout.ResultGap);
        Assert.Equal(24f, UixHandbookLayout.MinNavTabHeight);
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_Default_ExactNumbers()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        Assert.Equal(738f, g.Width);
        Assert.Equal(640f, g.Height);
        AssertRect(new UixRect(10, 32, 180, 552), g.Nav);
        AssertRect(new UixRect(10, 594, 180, 36), g.Pause);
        AssertRect(new UixRect(202, 32, 230, 36), g.Search);
        AssertRect(new UixRect(440, 32, 180, 36), g.CategoryFilter);
        AssertRect(new UixRect(632, 32, 96, 36), g.ResultCount);
        AssertRect(new UixRect(202, 76, 508, 508), g.ListWell);
        AssertRect(new UixRect(206, 80, 500, 500), g.List);
        AssertRect(new UixRect(714, 76, 14, 508), g.ListScrollbar);
        AssertRect(new UixRect(202, 594, 110, 36), g.Back);
        AssertRect(new UixRect(578, 594, 150, 36), g.CloseHandbook);
        AssertRect(new UixRect(202, 32, 508, 552), g.PageWell);
        AssertRect(new UixRect(206, 36, 500, 544), g.Page);
        AssertRect(new UixRect(714, 32, 14, 552), g.PageScrollbar);
        AssertRect(new UixRect(400, 594, 130, 36), g.Overview);
        AssertRect(new UixRect(618, 594, 110, 36), g.Close);
    }

    [Fact]
    public void Compute_SearchRow_SearchThenCategoryThenCount_EndsAtTheMainRight()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        Assert.Equal(g.Search.Right + UixHandbookLayout.CategoryGap, g.CategoryFilter.X);
        Assert.Equal(g.CategoryFilter.Right + UixHandbookLayout.ResultGap, g.ResultCount.X);
        Assert.Equal(g.ListScrollbar.Right, g.ResultCount.Right);
        Assert.Equal(g.Search.Y, g.CategoryFilter.Y);
        Assert.Equal(g.Search.Height, g.CategoryFilter.Height);
        Assert.True(g.CategoryFilter.Bottom <= g.ListWell.Y, "the dropdown sits above the list well (its popup opens over the list)");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-36f)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidControlHeight_CountsAsZero(float controlHeight)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(controlHeight, 500f);
        Assert.Equal(UixHandbookLayout.Compute(0f, 500f), g);
        Assert.Equal(0f, g.Search.Height);
        Assert.Equal(0f, g.Back.Height);
        AssertRect(new UixRect(202, 40, 508, 508), g.ListWell);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-500f)]
    [InlineData(float.NegativeInfinity)]
    public void Compute_InvalidListHeight_CountsAsZero(float listHeight)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, listHeight);
        Assert.Equal(UixHandbookLayout.Compute(36f, 0f), g);
        Assert.Equal(0f, g.List.Height);
        Assert.Equal(8f, g.ListWell.Height);
        Assert.Equal(140f, g.Height);
    }

    [Fact]
    public void Compute_HugeListHeight_Clamps()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 100000f);
        Assert.Equal(UixHandbookLayout.Compute(36f, UixHandbookLayout.MaxListHeight), g);
        Assert.Equal(4096f, g.List.Height);
        Assert.Equal(UixHandbookLayout.Compute(36f, float.MaxValue), g);
    }

    [Fact]
    public void Compute_AllZero_StaysFiniteAndNonNegative()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(0f, 0f);
        foreach (UixRect r in new[] { g.Nav, g.Pause, g.Search, g.CategoryFilter, g.ResultCount, g.ListWell, g.List, g.ListScrollbar,
                     g.Back, g.CloseHandbook, g.PageWell, g.Page, g.PageScrollbar, g.Overview, g.Close })
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
            Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
        }
        Assert.Equal(8f, g.Page.Height);
    }

    [Theory]
    [InlineData(36f, 500f)]
    [InlineData(28f, 300f)]
    [InlineData(44f, 900f)]
    [InlineData(0f, 0f)]
    public void Compute_Invariants_InsidePaddingAndNoOverlaps(float controlHeight, float listHeight)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(controlHeight, listHeight);
        UixRect content = ContentArea(g);
        foreach (UixRect r in OverviewRects(g))
        {
            Assert.True(content.Contains(r), $"overview {r} outside {content}");
            Assert.True(r.Y >= UixDialogShellLayout.ContentTop, r.ToString());
        }
        foreach (UixRect r in DetailRects(g))
        {
            Assert.True(content.Contains(r), $"detail {r} outside {content}");
            Assert.True(r.Y >= UixDialogShellLayout.ContentTop, r.ToString());
        }
        Assert.True(g.ListWell.Contains(g.List));
        Assert.True(g.PageWell.Contains(g.Page));
        AssertNoOverlaps(OverviewRects(g));
        AssertNoOverlaps(DetailRects(g));
    }

    [Fact]
    public void Compute_OverviewAndDetailShareTheFrame()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        // Main area: search row + list well (overview) spans exactly the page well (detail).
        Assert.Equal(g.Search.Y, g.PageWell.Y);
        Assert.Equal(g.ListWell.Bottom, g.PageWell.Bottom);
        Assert.Equal(g.ListWell.X, g.PageWell.X);
        Assert.Equal(g.ListWell.Width, g.PageWell.Width);
        Assert.Equal(g.ListScrollbar.X, g.PageScrollbar.X);
        Assert.Equal(g.ResultCount.Right, g.PageScrollbar.Right);
        Assert.Equal(g.Nav.Height, g.PageWell.Height);
        // Button row: shared y, the right-aligned buttons end at the same edge.
        Assert.Equal(g.Back.Y, g.Overview.Y);
        Assert.Equal(g.Back.Y, g.CloseHandbook.Y);
        Assert.Equal(g.Back.Y, g.Close.Y);
        Assert.Equal(g.Back.Y, g.Pause.Y);
        Assert.Equal(g.CloseHandbook.Right, g.Close.Right);
        Assert.Equal(g.List.Width, g.Page.Width);
    }

    // ---------- NavWidthFor / measured nav column (TODO-0429) ----------

    [Fact]
    public void NavMaxWidth_Is248()
    {
        Assert.Equal(248f, UixHandbookLayout.NavMaxWidth);
    }

    [Theory]
    [InlineData(0f, 180f)]
    [InlineData(-5f, 180f)]
    [InlineData(float.NaN, 180f)]
    [InlineData(float.PositiveInfinity, 180f)]
    [InlineData(float.NegativeInfinity, 180f)]
    [InlineData(120f, 180f)]   // the design width is a minimum
    [InlineData(180f, 180f)]
    [InlineData(199.1f, 200f)] // rounded up
    [InlineData(248f, 248f)]
    [InlineData(248.2f, 248f)]
    [InlineData(999f, 248f)]
    public void NavWidthFor_ClampedRoundedUp(float preferred, float expected)
    {
        Assert.Equal(expected, UixHandbookLayout.NavWidthFor(preferred));
    }

    [Fact]
    public void Compute_NavPreferred_NavAndPauseWiden_MainColumnAndWindowShiftByTheDifference()
    {
        UixHandbookGeometry d = UixHandbookLayout.Compute(36f, 500f);
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, navPreferred: 200f);

        AssertRect(new UixRect(10, 32, 200, 552), g.Nav);
        AssertRect(new UixRect(10, 594, 200, 36), g.Pause);
        Assert.Equal(758f, g.Width);
        Assert.Equal(640f, g.Height);
        AssertRect(new UixRect(222, 32, 230, 36), g.Search);
        AssertRect(new UixRect(222, 76, 508, 508), g.ListWell);
        AssertRect(new UixRect(226, 80, 500, 500), g.List);
        // Every main-column rect moved right by exactly 20, sizes unchanged (the list and page keep vanilla's 500).
        UixRect[] before = { d.Search, d.CategoryFilter, d.ResultCount, d.ListWell, d.List, d.ListScrollbar, d.Back, d.CloseHandbook,
            d.PageWell, d.Page, d.PageScrollbar, d.Overview, d.Close };
        UixRect[] after = { g.Search, g.CategoryFilter, g.ResultCount, g.ListWell, g.List, g.ListScrollbar, g.Back, g.CloseHandbook,
            g.PageWell, g.Page, g.PageScrollbar, g.Overview, g.Close };
        for (int i = 0; i < before.Length; i++)
        {
            AssertRect(new UixRect(before[i].X + 20f, before[i].Y, before[i].Width, before[i].Height), after[i]);
        }
    }

    [Fact]
    public void Compute_NavPreferred_CappedAt248_WindowGrowsBy68()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, navPreferred: 999f);
        Assert.Equal(248f, g.Nav.Width);
        Assert.Equal(248f, g.Pause.Width);
        Assert.Equal(738f + 68f, g.Width);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(150f)]
    [InlineData(float.NaN)]
    public void Compute_NavPreferredAtOrBelowDesign_Unchanged(float navPreferred)
    {
        Assert.Equal(UixHandbookLayout.Compute(36f, 500f), UixHandbookLayout.Compute(36f, 500f, navPreferred: navPreferred));
    }

    [Theory]
    [InlineData(36f, 500f, 230f)]
    [InlineData(28f, 300f, 248f)]
    public void Compute_NavPreferred_Invariants_InsidePaddingAndNoOverlaps(float controlHeight, float listHeight, float navPreferred)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(controlHeight, listHeight, 140f, 170f, 150f, 120f, navPreferred);
        UixRect content = ContentArea(g);
        foreach (UixRect r in OverviewRects(g).Concat(DetailRects(g)))
        {
            Assert.True(content.Contains(r), $"{r} outside {content}");
        }
        AssertNoOverlaps(OverviewRects(g));
        AssertNoOverlaps(DetailRects(g));
        Assert.Equal(g.Nav.Right + UixHandbookLayout.NavGap, g.Search.X);
    }

    // ---------- NavTabHeight ----------

    [Theory]
    [InlineData(4, 20f, 552f, 36f, 2f, 36f)]   // fits: theme height
    [InlineData(30, 20f, 552f, 36f, 2f, 24f)]  // does not fit: min height
    [InlineData(20, 0f, 552f, 36f, 2f, 25f)]   // floor((552 - 38) / 20)
    [InlineData(0, 20f, 552f, 36f, 2f, 36f)]   // no tabs: theme height
    [InlineData(-3, 20f, 552f, 36f, 2f, 36f)]  // negative count: theme height
    [InlineData(30, 20f, 552f, 20f, 2f, 20f)]  // theme below min stays theme
    [InlineData(0, 0f, 552f, float.NaN, 2f, 0f)] // NaN theme counts as 0
    public void NavTabHeight_ExactNumbers(int count, float groupGaps, float available, float theme, float gap, float expected)
    {
        Assert.Equal(expected, UixHandbookLayout.NavTabHeight(count, groupGaps, available, theme, gap));
    }

    [Fact]
    public void NavTabHeight_InvalidGroupGapsAndGap_CountAsZero()
    {
        // room 552 / 20 = 27.6 -> 27
        Assert.Equal(27f, UixHandbookLayout.NavTabHeight(20, float.NaN, 552f, 36f, -2f));
    }

    // ---------- InitialPageScroll ----------

    [Theory]
    [InlineData(12f)]
    [InlineData(-5f)]
    public void InitialPageScroll_RememberedPosition_Returned(float remembered)
    {
        bool called = false;
        float result = UixHandbookLayout.InitialPageScroll(remembered, 1000f, 500f, () => { called = true; return 0.5f; });
        Assert.Equal(remembered, result);
        Assert.False(called);
    }

    [Theory]
    [InlineData(400f, 500f)]
    [InlineData(500f, 500f)]
    [InlineData(float.NaN, 500f)]
    public void InitialPageScroll_PageFits_ZeroAndFuncNotCalled(float page, float visible)
    {
        bool called = false;
        float result = UixHandbookLayout.InitialPageScroll(0f, page, visible, () => { called = true; return 0.5f; });
        Assert.Equal(0f, result);
        Assert.False(called);
    }

    [Theory]
    [InlineData(0.5f, 490f)]
    [InlineData(0f, 0f)]
    [InlineData(1f, 980f)]
    [InlineData(-0.2f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    public void InitialPageScroll_PageOverflows_UsesSearchTextPosition(float rel, float expected)
    {
        bool called = false;
        float result = UixHandbookLayout.InitialPageScroll(0f, 1000f, 500f, () => { called = true; return rel; });
        Assert.Equal(expected, result, 3);
        Assert.True(called);
    }

    [Fact]
    public void InitialPageScroll_NullFunc_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHandbookLayout.InitialPageScroll(0f, 1000f, 500f, null!));
        Assert.Throws<ArgumentNullException>(() => UixHandbookLayout.InitialPageScroll(12f, 100f, 500f, null!));
    }

    // ---------- WithDetailHeader (EvenBetterHandbook skin: bookmark toggle in a header row) ----------

    public static IEnumerable<object[]> DetailHeaderInputs() => new[]
    {
        new object[] { 36f, 500f, 0f },
        new object[] { 24f, 500f, 0f },
        new object[] { 36f, 300f, 0f },
        new object[] { 36f, 500f, 240f }, // wider measured nav column
        new object[] { 0f, 0f, 0f },
        new object[] { 36f, 99999f, 0f }, // clamped to MaxListHeight
    };

    [Fact]
    public void WithDetailHeader_Default_ExactNumbers()
    {
        UixHandbookGeometry d = UixHandbookLayout.WithDetailHeader(UixHandbookLayout.Compute(36f, 500f));
        AssertRect(new UixRect(202, 76, 508, 508), d.PageWell);
        AssertRect(new UixRect(206, 80, 500, 500), d.Page);
        AssertRect(new UixRect(714, 76, 14, 508), d.PageScrollbar);
        Assert.Equal(738f, d.Width);
        Assert.Equal(640f, d.Height);
    }

    [Theory]
    [MemberData(nameof(DetailHeaderInputs))]
    public void WithDetailHeader_PageTakesTheListRects(float controlHeight, float listHeight, float navPreferred)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(controlHeight, listHeight, navPreferred: navPreferred);
        UixHandbookGeometry d = UixHandbookLayout.WithDetailHeader(g);
        Assert.Equal(g.ListWell, d.PageWell);
        Assert.Equal(g.List, d.Page);
        Assert.Equal(g.ListScrollbar, d.PageScrollbar);
    }

    [Theory]
    [MemberData(nameof(DetailHeaderInputs))]
    public void WithDetailHeader_EverythingElseUnchanged(float controlHeight, float listHeight, float navPreferred)
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(controlHeight, listHeight, navPreferred: navPreferred);
        UixHandbookGeometry d = UixHandbookLayout.WithDetailHeader(g);
        Assert.Equal(g with { PageWell = d.PageWell, Page = d.Page, PageScrollbar = d.PageScrollbar }, d);
        Assert.Equal(g.Width, d.Width);
        Assert.Equal(g.Height, d.Height);
        Assert.Equal(g.Nav, d.Nav);
        Assert.Equal(g.Pause, d.Pause);
        Assert.Equal(g.Search, d.Search);
        Assert.Equal(g.ListWell, d.ListWell);
        Assert.Equal(g.List, d.List);
        Assert.Equal(g.ListScrollbar, d.ListScrollbar);
        Assert.Equal(g.Back, d.Back);
        Assert.Equal(g.Overview, d.Overview);
        Assert.Equal(g.Close, d.Close);
        Assert.Equal(g.CloseHandbook, d.CloseHandbook);
        Assert.Equal(g.ResultCount, d.ResultCount);
        Assert.Equal(g.CategoryFilter, d.CategoryFilter);
    }

    [Theory]
    [MemberData(nameof(DetailHeaderInputs))]
    public void WithDetailHeader_Idempotent(float controlHeight, float listHeight, float navPreferred)
    {
        UixHandbookGeometry d = UixHandbookLayout.WithDetailHeader(UixHandbookLayout.Compute(controlHeight, listHeight, navPreferred: navPreferred));
        Assert.Equal(d, UixHandbookLayout.WithDetailHeader(d));
    }

    [Fact]
    public void WithDetailHeader_HeaderRowFreed_NoOverlaps()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        Assert.True(g.Search.Intersects(g.PageWell), "without the header the page well covers the search row");
        UixHandbookGeometry d = UixHandbookLayout.WithDetailHeader(g);
        // The header row (where the overview's search field is) is free for the bookmark toggle.
        AssertNoOverlaps(new[] { d.Nav, d.Pause, d.Search, d.PageWell, d.PageScrollbar, d.Back, d.Overview, d.Close });
        Assert.True(d.Search.Bottom <= d.PageWell.Y);
        Assert.Equal(d.PageWell.Bottom, g.PageWell.Bottom); // the well keeps its bottom edge, only its top moves down
        Assert.True(d.Page.X >= d.PageWell.X && d.Page.Right <= d.PageWell.Right && d.Page.Y >= d.PageWell.Y
            && d.Page.Bottom <= d.PageWell.Bottom, "the page stays inside its well");
    }

    [Fact]
    public void WithDetailHeader_DefaultGeometry_AllZero()
        => Assert.Equal(default, UixHandbookLayout.WithDetailHeader(default));
}
