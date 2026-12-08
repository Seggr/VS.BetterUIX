using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixTabsLayoutTests
{
    [Theory]
    [InlineData(0f, 40f, 0f, 64f)]       // label only
    [InlineData(16f, 40f, 0f, 88f)]      // icon + label
    [InlineData(16f, 40f, 20f, 116f)]    // icon + label + count
    [InlineData(0f, 0f, 0f, 24f)]        // nothing: padding only
    [InlineData(16f, 40.3f, 0f, 89f)]    // rounded up to whole pixels
    public void TabWidth(float icon, float label, float count, float expected)
    {
        Assert.Equal(expected, UixTabsLayout.TabWidth(12f, 8f, icon, label, count));
    }

    private static readonly float[] Sizes = { 50f, 60f, 70f };

    [Fact]
    public void Offsets()
    {
        Assert.Equal(new[] { 10f, 64f, 128f }, UixTabsLayout.Offsets(Sizes, 10f, 4f));
        Assert.Empty(UixTabsLayout.Offsets(Array.Empty<float>(), 10f, 4f));
    }

    [Fact]
    public void Total()
    {
        Assert.Equal(188f, UixTabsLayout.Total(Sizes, 4f));
        Assert.Equal(50f, UixTabsLayout.Total(new[] { 50f }, 4f));
        Assert.Equal(0f, UixTabsLayout.Total(Array.Empty<float>(), 4f));
    }

    [Theory]
    [InlineData(10f, 0)]
    [InlineData(59.99f, 0)]
    [InlineData(60f, -1)]    // gap
    [InlineData(64f, 1)]
    [InlineData(197.9f, 2)]
    [InlineData(198f, -1)]   // past the end
    [InlineData(9.9f, -1)]   // before the start
    public void IndexAt(float position, int expected)
    {
        float[] offsets = UixTabsLayout.Offsets(Sizes, 10f, 4f);
        Assert.Equal(expected, UixTabsLayout.IndexAt(offsets, Sizes, position));
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.Offsets(null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.Total(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.IndexAt(null!, Sizes, 0f));
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.IndexAt(Sizes, null!, 0f));
    }

    // ---------- group gaps (GapBefore) ----------

    private static readonly float[] NavSizes = { 36f, 36f, 36f };

    [Fact]
    public void Offsets_WithGroupGap_ExactNumbers()
    {
        Assert.Equal(new[] { 0f, 58f, 96f }, UixTabsLayout.Offsets(NavSizes, 0f, 2f, new[] { 0f, 20f, 0f }));
        Assert.Equal(new[] { 30f, 68f, 106f }, UixTabsLayout.Offsets(NavSizes, 10f, 2f, new[] { 20f, 0f, 0f }));
    }

    [Fact]
    public void Total_WithGroupGap_ExactNumbers()
    {
        Assert.Equal(132f, UixTabsLayout.Total(NavSizes, 2f, new[] { 0f, 20f, 0f }));
        Assert.Equal(112f, UixTabsLayout.Total(NavSizes, 2f, null));
    }

    [Fact]
    public void Offsets_NullOrEmptyGaps_SameAsWithoutGaps()
    {
        Assert.Equal(UixTabsLayout.Offsets(Sizes, 10f, 4f), UixTabsLayout.Offsets(Sizes, 10f, 4f, null));
        Assert.Equal(UixTabsLayout.Offsets(Sizes, 10f, 4f), UixTabsLayout.Offsets(Sizes, 10f, 4f, Array.Empty<float>()));
        Assert.Equal(UixTabsLayout.Total(Sizes, 4f), UixTabsLayout.Total(Sizes, 4f, null));
        Assert.Empty(UixTabsLayout.Offsets(Array.Empty<float>(), 10f, 4f, new[] { 20f }));
    }

    [Fact]
    public void Offsets_ShortGapList_MissingEntriesAreZero()
    {
        Assert.Equal(new[] { 0f, 58f, 96f }, UixTabsLayout.Offsets(NavSizes, 0f, 2f, new[] { 0f, 20f }));
        Assert.Equal(132f, UixTabsLayout.Total(NavSizes, 2f, new[] { 0f, 20f }));
    }

    [Fact]
    public void Offsets_InvalidGaps_CountAsZero()
    {
        float[] invalid = { -5f, float.NaN, float.PositiveInfinity };
        Assert.Equal(new[] { 0f, 38f, 76f }, UixTabsLayout.Offsets(NavSizes, 0f, 2f, invalid));
        Assert.Equal(112f, UixTabsLayout.Total(NavSizes, 2f, invalid));
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 20f)]
    [InlineData(2, 0f)]   // negative
    [InlineData(3, 0f)]   // NaN
    [InlineData(4, 0f)]   // +infinity
    [InlineData(5, 0f)]   // -infinity
    [InlineData(6, 0f)]   // past the end
    [InlineData(-1, 0f)]  // negative index
    public void GapAt_SanitisesEntries(int index, float expected)
    {
        float[] gaps = { 0f, 20f, -3f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        Assert.Equal(expected, UixTabsLayout.GapAt(gaps, index));
    }

    [Fact]
    public void GapAt_NullList_IsZero()
    {
        Assert.Equal(0f, UixTabsLayout.GapAt(null, 0));
    }

    [Fact]
    public void GapOverloads_NullSizesThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.Offsets(null!, 0f, 0f, new[] { 1f }));
        Assert.Throws<ArgumentNullException>(() => UixTabsLayout.Total(null!, 0f, new[] { 1f }));
    }

    [Fact]
    public void TabItem_GapBefore_DefaultsToZero()
    {
        Assert.Equal(0f, new UixTabItem("Tutorials").GapBefore);
        Assert.Equal(20f, new UixTabItem("Blocks", GapBefore: 20f).GapBefore);
    }
}

public class UixSegmentedLayoutTests
{
    [Theory]
    [InlineData(300f, 3, 100f)]
    [InlineData(300f, 0, 0f)]
    [InlineData(300f, -2, 0f)]
    [InlineData(-30f, 3, 0f)]
    public void SegmentWidth(float inner, int count, float expected)
    {
        Assert.Equal(expected, UixSegmentedLayout.SegmentWidth(inner, count));
    }

    [Theory]
    [InlineData(40f, 12f, 3, 4f, 200f)]
    [InlineData(40.2f, 12f, 3, 4f, 201f)]  // ceiling
    [InlineData(40f, 12f, 0, 4f, 8f)]
    [InlineData(40f, 12f, -1, 4f, 8f)]
    public void AutoWidth(float widest, float padX, int count, float inset, float expected)
    {
        Assert.Equal(expected, UixSegmentedLayout.AutoWidth(widest, padX, count, inset));
    }

    [Theory]
    [InlineData(0f, 4f)]
    [InlineData(1f, 104f)]
    [InlineData(1.5f, 154f)]
    public void ThumbX(float position, float expected)
    {
        Assert.Equal(expected, UixSegmentedLayout.ThumbX(position, 100f, 4f));
    }

    [Theory]
    [InlineData(4f, 0)]
    [InlineData(3.9f, -1)]
    [InlineData(103.9f, 0)]
    [InlineData(104f, 1)]
    [InlineData(303.9f, 2)]
    [InlineData(304f, -1)]
    public void IndexAt(float x, int expected)
    {
        Assert.Equal(expected, UixSegmentedLayout.IndexAt(x, 4f, 100f, 3));
    }

    [Fact]
    public void IndexAt_ZeroSegmentWidthIsOutside()
    {
        Assert.Equal(-1, UixSegmentedLayout.IndexAt(10f, 4f, 0f, 3));
        Assert.Equal(-1, UixSegmentedLayout.IndexAt(10f, 4f, 100f, 0));
    }
}

public class UixAccordionLogicTests
{
    [Fact]
    public void Toggle_SingleOpeningClosesOthers()
    {
        Assert.Equal(new[] { true, false, false }, UixAccordionLogic.Toggle(new[] { false, true, false }, 0, multiple: false));
    }

    [Fact]
    public void Toggle_SingleClosingLeavesOthers()
    {
        Assert.Equal(new[] { false, false, false }, UixAccordionLogic.Toggle(new[] { false, true, false }, 1, multiple: false));
        Assert.Equal(new[] { false, true, false }, UixAccordionLogic.Toggle(new[] { true, true, false }, 0, multiple: false));
    }

    [Fact]
    public void Toggle_MultipleKeepsOthersOpen()
    {
        Assert.Equal(new[] { true, true, false }, UixAccordionLogic.Toggle(new[] { false, true, false }, 0, multiple: true));
        Assert.Equal(new[] { false, false, false }, UixAccordionLogic.Toggle(new[] { false, true, false }, 1, multiple: true));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Toggle_OutOfRangeReturnsCopy(int index)
    {
        bool[] input = { false, true, false };
        bool[] result = UixAccordionLogic.Toggle(input, index, multiple: false);
        Assert.Equal(input, result);
        Assert.NotSame(input, result);
    }

    [Fact]
    public void Toggle_DoesNotMutateInput()
    {
        bool[] input = { false, true, false };
        UixAccordionLogic.Toggle(input, 0, multiple: false);
        Assert.Equal(new[] { false, true, false }, input);
    }

    private static readonly float[] Headers = { 40f, 40f, 40f };
    private static readonly float[] Contents = { 100f, 50f, 80f };

    [Fact]
    public void ItemTops()
    {
        Assert.Equal(new[] { 1f, 142f, 183f }, UixAccordionLogic.ItemTops(Headers, Contents, new[] { 1f, 0f, 0.5f }, 1f, 1f));
    }

    [Fact]
    public void ItemTops_ProgressClampedAndMissingEntriesAreClosed()
    {
        Assert.Equal(new[] { 1f, 142f, 183f }, UixAccordionLogic.ItemTops(Headers, Contents, new[] { 2f, -1f, 0.5f }, 1f, 1f));
        Assert.Equal(new[] { 1f, 42f, 83f }, UixAccordionLogic.ItemTops(Headers, Contents, Array.Empty<float>(), 1f, 1f));
        Assert.Equal(new[] { 1f, 42f, 83f }, UixAccordionLogic.ItemTops(Headers, Array.Empty<float>(), new[] { 1f, 1f, 1f }, 1f, 1f));
    }

    [Fact]
    public void TotalHeight()
    {
        Assert.Equal(264f, UixAccordionLogic.TotalHeight(Headers, Contents, new[] { 1f, 0f, 0.5f }, 1f, 1f));
        Assert.Equal(124f, UixAccordionLogic.TotalHeight(Headers, Contents, Array.Empty<float>(), 1f, 1f));
        Assert.Equal(2f, UixAccordionLogic.TotalHeight(Array.Empty<float>(), Contents, Array.Empty<float>(), 1f, 1f));
    }

    [Fact]
    public void TotalHeight_MatchesLastTopPlusItemPlusBorder()
    {
        float[] progress = { 0.25f, 1f, 0.75f };
        float[] tops = UixAccordionLogic.ItemTops(Headers, Contents, progress, 1f, 2f);
        float expected = tops[2] + Headers[2] + Contents[2] * progress[2] + 2f;
        Assert.Equal(expected, UixAccordionLogic.TotalHeight(Headers, Contents, progress, 1f, 2f), 3);
    }

    [Fact]
    public void MaxHeight()
    {
        Assert.Equal(354f, UixAccordionLogic.MaxHeight(Headers, Contents, 1f, 1f, multiple: true));
        Assert.Equal(224f, UixAccordionLogic.MaxHeight(Headers, Contents, 1f, 1f, multiple: false));
        Assert.Equal(2f, UixAccordionLogic.MaxHeight(Array.Empty<float>(), Array.Empty<float>(), 1f, 1f, multiple: true));
        Assert.Equal(124f, UixAccordionLogic.MaxHeight(Headers, Array.Empty<float>(), 1f, 1f, multiple: true));
    }

    [Theory]
    [InlineData(1f, 0)]
    [InlineData(40.99f, 0)]
    [InlineData(41f, -1)]    // open content region
    [InlineData(141.5f, -1)] // separator
    [InlineData(142f, 1)]
    [InlineData(183f, 2)]
    [InlineData(223f, -1)]
    [InlineData(0.5f, -1)]   // top border
    public void HeaderAt(float y, int expected)
    {
        float[] tops = { 1f, 142f, 183f };
        Assert.Equal(expected, UixAccordionLogic.HeaderAt(tops, Headers, y));
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.Toggle(null!, 0, true));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.ItemTops(null!, Contents, Contents, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.ItemTops(Headers, null!, Contents, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.ItemTops(Headers, Contents, null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.TotalHeight(null!, Contents, Contents, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.TotalHeight(Headers, null!, Contents, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.TotalHeight(Headers, Contents, null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.MaxHeight(null!, Contents, 0f, 0f, true));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.MaxHeight(Headers, null!, 0f, 0f, true));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.HeaderAt(null!, Headers, 0f));
        Assert.Throws<ArgumentNullException>(() => UixAccordionLogic.HeaderAt(Headers, null!, 0f));
    }
}

public class UixPaginationLogicTests
{
    private const int E = UixPaginationLogic.Ellipsis;

    [Fact]
    public void EllipsisMarkerIsZero()
    {
        Assert.Equal(0, UixPaginationLogic.Ellipsis);
    }

    [Theory]
    [InlineData(1, 0, new int[0])]
    [InlineData(1, -3, new int[0])]
    [InlineData(1, 1, new[] { 1 })]
    [InlineData(3, 7, new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData(7, 7, new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData(-5, 5, new[] { 1, 2, 3, 4, 5 })]
    public void PageItems_SevenOrFewer_ShowsAll(int page, int pages, int[] expected)
    {
        Assert.Equal(expected, UixPaginationLogic.PageItems(page, pages));
    }

    [Theory]
    [InlineData(1, 8, new[] { 1, 2, 3, 4, 5, E, 8 })]
    [InlineData(4, 10, new[] { 1, 2, 3, 4, 5, E, 10 })]
    [InlineData(0, 10, new[] { 1, 2, 3, 4, 5, E, 10 })]     // clamped to 1
    [InlineData(5, 8, new[] { 1, E, 4, 5, 6, 7, 8 })]       // 5 >= 8 - 3: near end
    [InlineData(7, 10, new[] { 1, E, 6, 7, 8, 9, 10 })]
    [InlineData(10, 10, new[] { 1, E, 6, 7, 8, 9, 10 })]
    [InlineData(99, 10, new[] { 1, E, 6, 7, 8, 9, 10 })]    // clamped to 10
    [InlineData(5, 10, new[] { 1, E, 4, 5, 6, E, 10 })]     // middle
    [InlineData(6, 10, new[] { 1, E, 5, 6, 7, E, 10 })]
    [InlineData(50, 100, new[] { 1, E, 49, 50, 51, E, 100 })]
    public void PageItems_ManyPages_AlwaysSevenSlots(int page, int pages, int[] expected)
    {
        int[] items = UixPaginationLogic.PageItems(page, pages);
        Assert.Equal(7, items.Length);
        Assert.Equal(expected, items);
    }

    [Fact]
    public void PageItems_ManyPages_ContainsCurrentPageAndEnds()
    {
        for (int pages = 8; pages <= 15; pages++)
        {
            for (int page = 1; page <= pages; page++)
            {
                int[] items = UixPaginationLogic.PageItems(page, pages);
                Assert.Equal(7, items.Length);
                Assert.Equal(1, items[0]);
                Assert.Equal(pages, items[^1]);
                Assert.Contains(page, items);
            }
        }
    }

    [Theory]
    [InlineData(0, 10, 1)]
    [InlineData(11, 10, 10)]
    [InlineData(5, 10, 5)]
    [InlineData(3, 0, 1)]
    public void Clamp(int page, int pages, int expected)
    {
        Assert.Equal(expected, UixPaginationLogic.Clamp(page, pages));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(0, false)]
    public void CanPrevious(int page, bool expected)
    {
        Assert.Equal(expected, UixPaginationLogic.CanPrevious(page));
    }

    [Theory]
    [InlineData(10, 10, false)]
    [InlineData(9, 10, true)]
    [InlineData(1, 1, false)]
    [InlineData(1, 0, false)]
    public void CanNext(int page, int pages, bool expected)
    {
        Assert.Equal(expected, UixPaginationLogic.CanNext(page, pages));
    }
}

public class UixStepperLogicTests
{
    [Theory]
    [InlineData(0, 1, UixStepState.Complete)]
    [InlineData(1, 1, UixStepState.Current)]
    [InlineData(2, 1, UixStepState.Upcoming)]
    [InlineData(2, 3, UixStepState.Complete)]  // all complete
    public void State(int index, int current, UixStepState expected)
    {
        Assert.Equal(expected, UixStepperLogic.State(index, current));
    }

    [Theory]
    [InlineData(0, 3, 1)]
    [InlineData(1, 3, 2)]
    [InlineData(2, 3, 3)]   // last step -> all complete
    [InlineData(3, 3, 0)]   // all complete -> restart
    [InlineData(5, 3, 0)]
    [InlineData(-1, 3, 0)]  // before the first step -> step 0
    [InlineData(-5, 3, 0)]
    [InlineData(-1, 0, 0)]
    public void Next(int current, int count, int expected)
    {
        Assert.Equal(expected, UixStepperLogic.Next(current, count));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    public void Back(int current, int expected)
    {
        Assert.Equal(expected, UixStepperLogic.Back(current));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void CanGoBack(int current, bool expected)
    {
        Assert.Equal(expected, UixStepperLogic.CanGoBack(current));
    }

    [Theory]
    [InlineData(0, 3, "Next")]
    [InlineData(1, 3, "Next")]
    [InlineData(2, 3, "Finish")]
    [InlineData(3, 3, "Restart")]
    [InlineData(0, 1, "Finish")]
    public void NextLabel(int current, int count, string expected)
    {
        Assert.Equal(expected, UixStepperLogic.NextLabel(current, count));
    }

    [Theory]
    [InlineData(5, 5, "controls-stepper-restart")]
    [InlineData(4, 5, "controls-stepper-finish")]
    [InlineData(0, 5, "controls-stepper-next")]
    public void NextLabelKey(int current, int count, string expected)
    {
        Assert.Equal(expected, UixStepperLogic.NextLabelKey(current, count));
    }

    [Theory]
    [InlineData(0, 2, 0f)]   // no connector into the first step
    [InlineData(1, 0, 0f)]
    [InlineData(1, 1, 1f)]
    [InlineData(2, 1, 0f)]
    [InlineData(3, 3, 1f)]
    public void ConnectorFill(int index, int current, float expected)
    {
        Assert.Equal(expected, UixStepperLogic.ConnectorFill(index, current));
    }

    [Theory]
    [InlineData(0, 4, 400f, 50f)]
    [InlineData(3, 4, 400f, 350f)]
    [InlineData(0, 1, 200f, 100f)]
    [InlineData(0, 0, 400f, 0f)]
    public void CenterX(int index, int count, float width, float expected)
    {
        Assert.Equal(expected, UixStepperLogic.CenterX(index, count, width));
    }
}

/// <summary>Vertical nav item slots (icon, label, right-aligned badge slot) of <see cref="UixNavItemLayout"/>.</summary>
public class UixNavItemLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearSlots(UixNavItemSlots expected, UixNavItemSlots actual)
    {
        Near(expected.IconX, actual.IconX);
        Near(expected.LabelX, actual.LabelX);
        Near(expected.LabelWidth, actual.LabelWidth);
        Near(expected.BadgeSlotX, actual.BadgeSlotX);
        Near(expected.BadgeSlotWidth, actual.BadgeSlotWidth);
    }

    // ---------- Slots ----------

    [Fact]
    public void Slots_LabelOnly_LabelReachesRightPadding()
        => NearSlots(new UixNavItemSlots(12f, 12f, 176f, 188f, 0f), UixNavItemLayout.Slots(200f, 12f, 8f, 0f, 0f));

    [Fact]
    public void Slots_IconNoBadge_LabelAfterIconAndGap()
        => NearSlots(new UixNavItemSlots(12f, 36f, 152f, 188f, 0f), UixNavItemLayout.Slots(200f, 12f, 8f, 16f, 0f));

    [Fact]
    public void Slots_BadgeNoIcon_BadgeSlotRightAligned_GapBeforeIt()
        => NearSlots(new UixNavItemSlots(12f, 12f, 138f, 158f, 30f), UixNavItemLayout.Slots(200f, 12f, 8f, 0f, 30f));

    [Fact]
    public void Slots_IconAndBadge()
    {
        UixNavItemSlots s = UixNavItemLayout.Slots(200f, 12f, 8f, 16f, 30f);
        NearSlots(new UixNavItemSlots(12f, 36f, 114f, 158f, 30f), s);
        Near(188f, s.BadgeSlotRight);
    }

    [Fact]
    public void Slots_BadgeSlotWiderThanItem_ClampsToLabelStart_LabelWidthZero()
    {
        UixNavItemSlots s = UixNavItemLayout.Slots(100f, 12f, 8f, 16f, 90f);
        Near(36f, s.LabelX);
        Near(0f, s.LabelWidth);
        Near(s.LabelX, s.BadgeSlotX);
        Near(52f, s.BadgeSlotWidth); // shrinks to what is left: 88 - 36
        Near(88f, s.BadgeSlotRight);
    }

    [Theory]
    [InlineData(0f, 12f, 8f, 16f, 30f)]
    [InlineData(0f, 0f, 0f, 0f, 0f)]
    [InlineData(float.NaN, 12f, 8f, 16f, 30f)]
    [InlineData(200f, float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(-50f, 12f, 8f, 16f, 30f)]
    [InlineData(200f, -12f, -8f, -16f, -30f)]
    [InlineData(-1f, -1f, -1f, -1f, -1f)]
    [InlineData(float.PositiveInfinity, 12f, 8f, 16f, float.PositiveInfinity)]
    [InlineData(10f, 12f, 8f, 16f, 30f)] // padding wider than half the item
    public void Slots_ZeroNaNNegative_NeverNegativeWidths(float itemWidth, float padding, float gap, float icon, float badge)
    {
        UixNavItemSlots s = UixNavItemLayout.Slots(itemWidth, padding, gap, icon, badge);
        foreach (float v in new[] { s.IconX, s.LabelX, s.LabelWidth, s.BadgeSlotX, s.BadgeSlotWidth })
        {
            Assert.True(float.IsFinite(v) && v >= 0f, $"{s} has a negative or non-finite part");
        }
    }

    [Fact]
    public void Slots_AllInvalid_AllZero()
        => NearSlots(new UixNavItemSlots(0f, 0f, 0f, 0f, 0f), UixNavItemLayout.Slots(float.NaN, -1f, float.NaN, -1f, float.NegativeInfinity));

    [Fact]
    public void Slots_Invariant_LabelEndsBeforeBadgeSlot_BadgeSlotInsideItem()
    {
        var rng = new Random(0x5107);
        float[] fixedValues = { 0f, 1f, 4f, 8f, 12f, 16f, 30f, 60f, 100f, 184f, 248f };
        var cases = new List<float[]>();
        foreach (float w in fixedValues)
        {
            foreach (float b in fixedValues)
            {
                cases.Add(new[] { w, 12f, 8f, 16f, b });
                cases.Add(new[] { w, 12f, 8f, 0f, b });
                cases.Add(new[] { w, 0f, 0f, 16f, b });
            }
        }
        for (int i = 0; i < 2000; i++)
        {
            cases.Add(new[]
            {
                (float)(rng.NextDouble() * 320.0 - 20.0), (float)(rng.NextDouble() * 40.0 - 5.0), (float)(rng.NextDouble() * 20.0 - 2.0),
                (float)(rng.NextDouble() * 40.0 - 5.0), (float)(rng.NextDouble() * 200.0 - 20.0),
            });
        }

        foreach (float[] c in cases)
        {
            UixNavItemSlots s = UixNavItemLayout.Slots(c[0], c[1], c[2], c[3], c[4]);
            float itemRight = Math.Max(0f, c[0]);
            string what = $"Slots({string.Join(", ", c)}) = {s}";
            Assert.True(s.LabelWidth >= 0f && s.BadgeSlotWidth >= 0f && s.LabelX >= 0f && s.IconX >= 0f, what);
            Assert.True(s.LabelX + s.LabelWidth <= s.BadgeSlotX + Eps, what);
            Assert.True(s.BadgeSlotX <= s.BadgeSlotRight + Eps, what);
            Assert.True(s.BadgeSlotRight <= itemRight + Eps, what);
            Assert.True(s.IconX <= s.LabelX + Eps, what);
        }
    }

    // ---------- BadgeX / BadgeSlotWidth ----------

    [Theory]
    [InlineData(30f, 158f)] // as wide as the slot: its left edge
    [InlineData(20f, 168f)] // narrower: right-aligned
    [InlineData(0f, 188f)]
    [InlineData(float.NaN, 188f)]
    [InlineData(-5f, 188f)]
    public void BadgeX_RightAlignsInSlot(float badgeWidth, float expected)
    {
        UixNavItemSlots s = UixNavItemLayout.Slots(200f, 12f, 8f, 16f, 30f);
        Near(expected, UixNavItemLayout.BadgeX(s, badgeWidth));
    }

    [Fact]
    public void BadgeSlotWidth_WidestFiniteWidth()
    {
        Near(25f, UixNavItemLayout.BadgeSlotWidth(new[] { 10f, float.NaN, 25f, -5f, 0f }));
        Near(25f, UixNavItemLayout.BadgeSlotWidth(new[] { 10f, float.PositiveInfinity, 25f }));
        Near(0f, UixNavItemLayout.BadgeSlotWidth(new[] { float.NaN, -3f }));
        Near(0f, UixNavItemLayout.BadgeSlotWidth(Array.Empty<float>()));
        Assert.Throws<ArgumentNullException>(() => UixNavItemLayout.BadgeSlotWidth(null!));
    }

    // ---------- ItemWidthFor / ListWidthFor ----------

    [Theory]
    [InlineData(100f, 0f, 0f, 124f)]      // padding + label
    [InlineData(100f, 16f, 0f, 148f)]     // + icon + gap
    [InlineData(100f, 0f, 30f, 162f)]     // + badge + gap
    [InlineData(100f, 16f, 30f, 186f)]    // all parts
    [InlineData(100.2f, 0f, 0f, 125f)]    // rounded up
    [InlineData(float.NaN, 0f, 0f, 24f)]  // invalid label = 0
    [InlineData(-40f, -16f, -30f, 24f)]   // negatives = 0
    public void ItemWidthFor(float label, float icon, float badge, float expected)
        => Near(expected, UixNavItemLayout.ItemWidthFor(label, 12f, 8f, icon, badge));

    [Fact]
    public void ItemWidthFor_FitsTheLabelInSlots()
    {
        float w = UixNavItemLayout.ItemWidthFor(123.4f, 12f, 8f, 16f, 30f);
        Assert.True(UixNavItemLayout.Slots(w, 12f, 8f, 16f, 30f).LabelWidth >= 123.4f - Eps);
    }

    [Fact]
    public void ListWidthFor_WidestItem_PlusRail()
    {
        float[] labels = { 100f, 80f };
        // item 0: 24 + 100 + 24 = 148; item 1 with badge: 24 + 80 + 24 + 38 = 166.
        Near(169f, UixNavItemLayout.ListWidthFor(labels, new[] { false, true }, 12f, 8f, 16f, 30f, 3f));
        Near(166f, UixNavItemLayout.ListWidthFor(labels, new[] { false, true }, 12f, 8f, 16f, 30f, 0f));
        Near(170f, UixNavItemLayout.ListWidthFor(labels, new[] { false, true }, 12f, 8f, 16f, 30f, 3.5f)); // rounded up
    }

    [Fact]
    public void ListWidthFor_MissingHasBadgeEntries_CountAsNoBadge()
    {
        float[] labels = { 100f, 80f };
        // hasBadge has no entry for item 1: 186 (item 0 with badge) vs 128 (item 1 without).
        Near(189f, UixNavItemLayout.ListWidthFor(labels, new[] { true }, 12f, 8f, 16f, 30f, 3f));
        Near(151f, UixNavItemLayout.ListWidthFor(labels, null, 12f, 8f, 16f, 30f, 3f));
        Near(151f, UixNavItemLayout.ListWidthFor(labels, Array.Empty<bool>(), 12f, 8f, 16f, 30f, 3f));
    }

    [Fact]
    public void ListWidthFor_Empty_RailOnly_NullThrows()
    {
        Near(3f, UixNavItemLayout.ListWidthFor(Array.Empty<float>(), null, 12f, 8f, 16f, 30f, 3f));
        Near(0f, UixNavItemLayout.ListWidthFor(Array.Empty<float>(), null, 12f, 8f, 16f, 30f, float.NaN));
        Assert.Throws<ArgumentNullException>(() => UixNavItemLayout.ListWidthFor(null!, null, 12f, 8f, 16f, 30f, 3f));
    }

    // ---------- FitLabel ----------

    private static float Measure(string s) => s.Length * 10f;

    [Fact]
    public void FitLabel_Fits_Unchanged_NotTruncated()
    {
        Assert.Equal("Abcdef", UixNavItemLayout.FitLabel("Abcdef", 60f, Measure, out bool truncated));
        Assert.False(truncated);
    }

    [Fact]
    public void FitLabel_TooWide_EllipsizedAndFlagged()
    {
        string shown = UixNavItemLayout.FitLabel("Abcdef", 45f, Measure, out bool truncated);
        Assert.Equal("Abc" + UixTextFit.Ellipsis, shown);
        Assert.True(truncated);
        Assert.True(Measure(shown) <= 45f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    public void FitLabel_NoBudget_EmptyAndTruncated(float width)
    {
        Assert.Equal("", UixNavItemLayout.FitLabel("Abcdef", width, Measure, out bool truncated));
        Assert.True(truncated);
    }

    [Fact]
    public void FitLabel_NullOrEmpty_Empty_NotTruncated_NullMeasureThrows()
    {
        Assert.Equal("", UixNavItemLayout.FitLabel(null, 0f, Measure, out bool t1));
        Assert.False(t1);
        Assert.Equal("", UixNavItemLayout.FitLabel("", 10f, Measure, out bool t2));
        Assert.False(t2);
        Assert.Throws<ArgumentNullException>(() => UixNavItemLayout.FitLabel("x", 10f, null!, out _));
    }
}
