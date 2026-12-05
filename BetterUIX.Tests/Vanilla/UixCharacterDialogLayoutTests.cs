using System;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCharacterDialogLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // ---------- Constants / slot ids ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixCharacterDialogLayout.ColumnGap);
        Assert.Equal(190f, UixCharacterDialogLayout.InsetWidth);
        Assert.Equal(6, UixCharacterDialogLayout.SlotRows);
        Assert.Equal(102f, UixCharacterDialogLayout.ArmorRowStep);
        Assert.Equal(385f, UixCharacterDialogLayout.ModTabContentWidth);
        Assert.Equal(25f, UixCharacterDialogLayout.VanillaTabContentTop);
        Assert.Equal(28f, UixCharacterDialogLayout.TabHeight);
        Assert.Equal(29f, UixCharacterDialogLayout.TabStripHeight);
        Assert.Equal(4f, UixCharacterDialogLayout.TabsContentGap);
        Assert.Equal(2f * UixSlotGridDialogLayout.Pitch, UixCharacterDialogLayout.ArmorRowStep);
    }

    [Fact]
    public void SlotIds_VanillaOrder()
    {
        Assert.Equal(new[] { 0, 1, 2, 11, 3, 4 }, UixCharacterDialogLayout.LeftSlotIds());
        Assert.Equal(new[] { 6, 7, 8, 10, 5, 9 }, UixCharacterDialogLayout.RightSlotIds());
        Assert.Equal(new[] { 12, 13, 14 }, UixCharacterDialogLayout.ArmorSlotIds());
    }

    [Fact]
    public void SlotIds_GearColumnsHoldSixRowsEach_AllIdsDistinctAndCoverZeroToFourteen()
    {
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.LeftSlotIds().Length);
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.RightSlotIds().Length);
        int[] all = UixCharacterDialogLayout.LeftSlotIds().Concat(UixCharacterDialogLayout.RightSlotIds())
            .Concat(UixCharacterDialogLayout.ArmorSlotIds()).OrderBy(i => i).ToArray();
        Assert.Equal(Enumerable.Range(0, 15), all);
    }

    [Fact]
    public void SlotIds_FreshArrayEachCall()
    {
        UixCharacterDialogLayout.LeftSlotIds()[0] = 99;
        UixCharacterDialogLayout.RightSlotIds()[0] = 99;
        UixCharacterDialogLayout.ArmorSlotIds()[0] = 99;
        Assert.Equal(0, UixCharacterDialogLayout.LeftSlotIds()[0]);
        Assert.Equal(6, UixCharacterDialogLayout.RightSlotIds()[0]);
        Assert.Equal(12, UixCharacterDialogLayout.ArmorSlotIds()[0]);
    }

    [Theory]
    [InlineData(true, 364f)]
    [InlineData(false, 306f)]
    public void ColumnsWidth(bool armor, float expected)
    {
        Near(expected, UixCharacterDialogLayout.ColumnsWidth(armor));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_WithArmor_ExactGeometry()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);

        Near(405f, g.Width);
        Near(378f, g.Height);
        Assert.True(g.ShowArmorSlots);
        NearRect(new UixRect(10, 32, 385, 29), g.Tabs);
        NearRect(new UixRect(10, 65, 385, 303), g.Content);
        NearRect(new UixRect(10, 40, 385, 328), g.ModTabArea);
        NearRect(new UixRect(20, 65, 51, 51), g.ArmorHead);
        NearRect(new UixRect(20, 167, 51, 51), g.ArmorBody);
        NearRect(new UixRect(20, 269, 51, 51), g.ArmorLegs);
        NearRect(new UixRect(78, 65, 51, 306), g.LeftSlots);
        NearRect(new UixRect(136, 65, 190, 303), g.Inset);
        NearRect(new UixRect(336, 65, 51, 306), g.RightSlots);
    }

    [Fact]
    public void Compute_WithoutArmor_ArmorEmpty_BlockCentred()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, false);

        Assert.False(g.ShowArmorSlots);
        Assert.Equal(default, g.ArmorHead);
        Assert.Equal(default, g.ArmorBody);
        Assert.Equal(default, g.ArmorLegs);
        Near(405f, g.Width);
        Near(378f, g.Height);
        // x = 10 + floor((385 - 306) / 2) = 49
        NearRect(new UixRect(49, 65, 51, 306), g.LeftSlots);
        NearRect(new UixRect(107, 65, 190, 303), g.Inset);
        NearRect(new UixRect(307, 65, 51, 306), g.RightSlots);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    [InlineData(-1000f)]
    [InlineData(0f)]
    public void Compute_TabsHeightNaNNegativeOrInfinite_Zero(float tabsHeight)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, true);
        Near(0f, g.Tabs.Height);
        Near(32f, g.Tabs.Y);
        Near(36f, g.Content.Y);
        Near(11f, g.ModTabArea.Y);
        Near(349f, g.Height);
        Assert.True(float.IsFinite(g.Width) && float.IsFinite(g.Height));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(41f, true)]
    [InlineData(41f, false)]
    [InlineData(120.5f, true)]
    [InlineData(120.5f, false)]
    public void Compute_Invariants(float tabsHeight, bool armor)
    {
        const float pad = 10f;
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        var window = new UixRect(pad, pad, g.Width - 2f * pad, g.Height - 2f * pad);

        // Tabs above the content, mod area ends with the content and starts 25 above it.
        Assert.True(g.Tabs.Bottom <= g.Content.Y);
        Near(g.Content.Y - UixCharacterDialogLayout.VanillaTabContentTop, g.ModTabArea.Y);
        Near(g.Content.Bottom, g.ModTabArea.Bottom);
        Near(g.Content.Width, g.ModTabArea.Width);
        Assert.True(g.Content.Width >= UixCharacterDialogLayout.ModTabContentWidth);
        Assert.True(window.Contains(g.Content));
        Assert.True(window.Contains(g.Tabs));

        // Columns (visible extents) inside the content, inset same height as content, no overlaps.
        UixRect Visible(UixRect r) => new(r.X, r.Y, r.Width - slotPadding, r.Height - slotPadding);
        Assert.True(g.Content.Contains(Visible(g.LeftSlots)));
        Assert.True(g.Content.Contains(Visible(g.RightSlots)));
        Assert.True(g.Content.Contains(g.Inset));
        Near(g.Content.Height, g.Inset.Height);
        Assert.False(Visible(g.LeftSlots).Intersects(g.Inset));
        Assert.False(Visible(g.RightSlots).Intersects(g.Inset));
        Near(UixCharacterDialogLayout.ColumnGap, g.Inset.X - Visible(g.LeftSlots).Right);
        Near(UixCharacterDialogLayout.ColumnGap, g.RightSlots.X - g.Inset.Right);

        // Centred block: left margin = floor((content - columns) / 2).
        float first = armor ? g.ArmorHead.X : g.LeftSlots.X;
        Near(g.Content.X + MathF.Floor((g.Content.Width - UixCharacterDialogLayout.ColumnsWidth(armor)) / 2f), first);
        Near(first + UixCharacterDialogLayout.ColumnsWidth(armor), Visible(g.RightSlots).Right);

        if (armor)
        {
            foreach (UixRect r in new[] { g.ArmorHead, g.ArmorBody, g.ArmorLegs })
            {
                Assert.True(g.Content.Contains(Visible(r)));
                Assert.False(Visible(r).Intersects(Visible(g.LeftSlots)));
            }
            Near(g.LeftSlots.Y, g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorBody.Y - g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorLegs.Y - g.ArmorBody.Y);
        }
    }

    // ---------- TabIndexForData ----------

    [Theory]
    [InlineData(new[] { 0, 1 }, 1, 1)]
    [InlineData(new[] { 0, 1 }, 0, 0)]
    [InlineData(new[] { 0, 1 }, 2, -1)]
    [InlineData(new[] { 0, 1 }, -1, -1)]
    [InlineData(new[] { 0, 1 }, int.MaxValue, -1)]
    [InlineData(new[] { 0, 1 }, int.MinValue, -1)]
    [InlineData(new[] { 5, 3, 3 }, 3, 1)]
    [InlineData(new[] { 7, 7 }, 7, 0)]
    [InlineData(new[] { 10, 20, 30 }, 30, 2)]
    [InlineData(new[] { -1 }, -1, 0)]
    [InlineData(new int[0], 0, -1)]
    public void TabIndexForData(int[] dataInts, int currentTab, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.TabIndexForData(dataInts, currentTab));
    }

    [Fact]
    public void TabIndexForData_Null_MinusOne()
    {
        Assert.Equal(-1, UixCharacterDialogLayout.TabIndexForData(null, 0));
    }

    // ---------- HandlerIndex ----------

    [Theory]
    [InlineData(1, 2, 1)]
    [InlineData(0, 2, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(5, 2, 0)]
    [InlineData(-1, 2, 0)]
    [InlineData(int.MaxValue, 2, 0)]
    [InlineData(int.MinValue, 2, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(3, 0, -1)]
    [InlineData(0, -5, -1)]
    [InlineData(0, int.MinValue, -1)]
    public void HandlerIndex(int currentTab, int handlerCount, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.HandlerIndex(currentTab, handlerCount));
    }
}
