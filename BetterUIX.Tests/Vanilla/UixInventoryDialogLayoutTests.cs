using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixInventoryDialogLayoutTests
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

    // ---------- Constants / slot id lists ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(6, UixInventoryDialogLayout.Columns);
        Assert.Equal(7, UixInventoryDialogLayout.DefaultVisibleRows);
        Assert.Equal(4, UixInventoryDialogLayout.BagSlotCount);
        Assert.Equal(3, UixInventoryDialogLayout.CraftingColumns);
        Assert.Equal(9, UixInventoryDialogLayout.CraftingSlotCount);
        Assert.Equal(9, UixInventoryDialogLayout.OutputSlotId);
        Assert.Equal(20f, UixInventoryDialogLayout.CraftingGap);
        Assert.Equal(44f, UixInventoryDialogLayout.OutputGap);
        Assert.Equal(32f, UixInventoryDialogLayout.CraftingArrowLength);
        Assert.Equal(6f, UixInventoryDialogLayout.CraftingArrowGap);
        Assert.Equal(3f, UixInventoryDialogLayout.CraftingArrowShaftWidth);
        Assert.Equal(20f, UixInventoryDialogLayout.CenterOffsetX);
        Assert.Equal(-12f, UixInventoryDialogLayout.ImmersiveOffsetX);
    }

    [Fact]
    public void BagSlots_ZeroToThree_FreshArrayEachCall()
    {
        Assert.Equal(new[] { 0, 1, 2, 3 }, UixInventoryDialogLayout.BagSlots());
        int[] a = UixInventoryDialogLayout.BagSlots();
        a[0] = 99;
        Assert.Equal(0, UixInventoryDialogLayout.BagSlots()[0]);
    }

    [Fact]
    public void CraftingSlots_ZeroToEight_OutputNotIncluded()
    {
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, UixInventoryDialogLayout.CraftingSlots());
        Assert.DoesNotContain(UixInventoryDialogLayout.OutputSlotId, UixInventoryDialogLayout.CraftingSlots());
    }

    // ---------- VisibleSlotCount ----------

    [Theory]
    [InlineData(28, new[] { 0, 1, 2, 3 }, 24)]
    [InlineData(2, new[] { 0, 1, 2, 3 }, 0)]
    [InlineData(4, new[] { 0, 1, 2, 3 }, 0)]
    [InlineData(0, new[] { 0, 1, 2, 3 }, 0)]
    [InlineData(28, new[] { 0, 0, 1, 1 }, 26)]
    [InlineData(28, new[] { -1, 28, 99, int.MinValue, int.MaxValue }, 28)]
    [InlineData(28, new[] { 0, 0, 27, -1, 28 }, 26)]
    [InlineData(-5, new[] { 0, 1 }, 0)]
    [InlineData(int.MinValue, new[] { 0 }, 0)]
    public void VisibleSlotCount_ExclusionsInRangeAndDistinct(int count, int[] excluded, int expected)
    {
        Assert.Equal(expected, UixInventoryDialogLayout.VisibleSlotCount(count, excluded));
    }

    [Theory]
    [InlineData(28, 28)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(int.MinValue, 0)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void VisibleSlotCount_NullOrEmptyExclusions_Count(int count, int expected)
    {
        Assert.Equal(expected, UixInventoryDialogLayout.VisibleSlotCount(count, null));
        Assert.Equal(expected, UixInventoryDialogLayout.VisibleSlotCount(count, Array.Empty<int>()));
    }

    // ---------- VanillaRows ----------

    [Theory]
    [InlineData(28, 5)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(int.MinValue, 0)]
    [InlineData(1, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    [InlineData(30, 5)]
    [InlineData(31, 6)]
    public void VanillaRows_CeilOverWholeInventory(int count, int expected)
    {
        Assert.Equal(expected, UixInventoryDialogLayout.VanillaRows(count));
    }

    [Fact]
    public void VanillaRows_HugeCount_ClampedToMaxCount()
    {
        int max = (UixSlotGridDialogLayout.MaxCount + 5) / 6;
        Assert.Equal(max, UixInventoryDialogLayout.VanillaRows(UixSlotGridDialogLayout.MaxCount));
        Assert.Equal(max, UixInventoryDialogLayout.VanillaRows(int.MaxValue));
    }

    // ---------- Placement ----------

    [Fact]
    public void Placement_ImmersiveRightMiddle_ElseCenterMiddle()
    {
        Assert.Equal(new UixDialogPlacement(EnumDialogArea.RightMiddle, -12f, 0f), UixInventoryDialogLayout.Placement(true));
        Assert.Equal(new UixDialogPlacement(EnumDialogArea.CenterMiddle, 20f, 0f), UixInventoryDialogLayout.Placement(false));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_48Slots_ExactGeometry()
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(48);

        Near(519f, g.Width);
        Near(404f, g.Height);
        Assert.Equal(48, g.SlotCount);
        Assert.Equal(8, g.Rows);
        Assert.Equal(7, g.VisibleRows);
        Assert.True(g.IsScrollable);
        NearRect(new UixRect(10, 32, 311, 362), g.Inset);
        NearRect(new UixRect(14, 36, 306, 408), g.Grid);
        NearRect(new UixRect(14, 36, 306, 354), g.Clip);
        NearRect(new UixRect(325, 32, 14, 362), g.Scrollbar);
        NearRect(new UixRect(359, 36, 153, 153), g.CraftingGrid);
        NearRect(new UixRect(410, 230, 51, 51), g.OutputSlot);
        NearRect(new UixRect(426, 192, 16, 32), g.CraftingArrow);
    }

    [Fact]
    public void Compute_DefaultVisibleRowsMatchesExplicitSeven()
    {
        Assert.Equal(UixInventoryDialogLayout.Compute(48, 7), UixInventoryDialogLayout.Compute(48));
    }

    [Theory]
    [InlineData(24, 4)]
    [InlineData(42, 7)]
    [InlineData(1, 1)]
    public void Compute_FitsVisibleRows_NotScrollable_SameSize(int slots, int rows)
    {
        UixInventoryDialogGeometry big = UixInventoryDialogLayout.Compute(48);
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(slots);

        Assert.False(g.IsScrollable);
        Assert.Equal(rows, g.Rows);
        Near(big.Width, g.Width);
        Near(big.Height, g.Height);
        NearRect(big.Inset, g.Inset);
        NearRect(big.Clip, g.Clip);
        NearRect(big.Scrollbar, g.Scrollbar);
        NearRect(big.CraftingGrid, g.CraftingGrid);
        NearRect(big.OutputSlot, g.OutputSlot);
        NearRect(big.CraftingArrow, g.CraftingArrow);
        Near(rows * UixSlotGridDialogLayout.Pitch, g.Grid.Height);
    }

    [Fact]
    public void Compute_43Slots_FirstScrollableCount()
    {
        Assert.False(UixInventoryDialogLayout.Compute(42).IsScrollable);
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(43);
        Assert.True(g.IsScrollable);
        Assert.Equal(8, g.Rows);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Compute_ZeroOrNegativeSlots_OneRowZeroCount(int slots)
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(slots);
        Assert.Equal(0, g.SlotCount);
        Assert.Equal(1, g.Rows);
        Assert.False(g.IsScrollable);
        Near(519f, g.Width);
        Near(404f, g.Height);
    }

    [Theory]
    [InlineData(4096)]
    [InlineData(4097)]
    [InlineData(int.MaxValue)]
    public void Compute_HugeCount_ClampedTo4096(int slots)
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(slots);
        Assert.Equal(UixSlotGridDialogLayout.MaxCount, g.SlotCount);
        Assert.Equal(683, g.Rows);
        Assert.True(g.IsScrollable);
        Near(683 * 51f, g.Grid.Height);
        Assert.True(float.IsFinite(g.Grid.Bottom));
        Near(404f, g.Height);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Compute_VisibleRowsZeroOrNegative_One(int visibleRows)
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(48, visibleRows);
        Assert.Equal(1, g.VisibleRows);
        Assert.True(g.IsScrollable);
        Near(48f, g.Clip.Height);
        Near(56f, g.Inset.Height);
        // The crafting column is taller than one row: it sets the height.
        Near(g.OutputSlot.Y + 48f + 10f, g.Height);
    }

    [Fact]
    public void Compute_VisibleRowsHuge_ClampedToMaxCount()
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(48, int.MaxValue);
        Assert.Equal(UixSlotGridDialogLayout.MaxCount, g.VisibleRows);
        Assert.False(g.IsScrollable);
        Assert.True(float.IsFinite(g.Height));
    }

    public static TheoryData<int, int> InvariantCases() => new()
    {
        { 0, 7 }, { 1, 7 }, { 24, 7 }, { 48, 7 }, { 4096, 7 }, { 48, 1 }, { 48, 2 }, { 48, 3 }, { 48, 4 }, { 48, 10 }, { 24, 12 },
    };

    [Theory]
    [MemberData(nameof(InvariantCases))]
    public void Compute_Invariants(int slots, int visibleRows)
    {
        const float pad = 10f;
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(slots, visibleRows);
        var content = new UixRect(pad, pad, g.Width - 2f * pad, g.Height - 2f * pad);

        // Output slot under the middle crafting column.
        Near(g.CraftingGrid.X + UixSlotGridDialogLayout.Pitch, g.OutputSlot.X);
        Assert.True(g.OutputSlot.Y > g.CraftingGrid.Bottom - slotPadding);

        // Everything (visible extents of pitch cells) inside the padded window.
        Assert.True(content.Contains(g.Inset), $"inset {g.Inset} outside {content}");
        Assert.True(content.Contains(g.Scrollbar), $"scrollbar {g.Scrollbar} outside {content}");
        Assert.True(content.Contains(g.Clip), $"clip {g.Clip} outside {content}");
        var craftVisible = new UixRect(g.CraftingGrid.X, g.CraftingGrid.Y, g.CraftingGrid.Width - slotPadding, g.CraftingGrid.Height - slotPadding);
        var outputVisible = new UixRect(g.OutputSlot.X, g.OutputSlot.Y, g.OutputSlot.Width - slotPadding, g.OutputSlot.Height - slotPadding);
        Assert.True(content.Contains(craftVisible), $"crafting {craftVisible} outside {content}");
        Assert.True(content.Contains(outputVisible), $"output {outputVisible} outside {content}");

        // Clip inside the inset, grid starts at the clip.
        Assert.True(g.Inset.Contains(g.Clip));
        Near(g.Clip.X, g.Grid.X);
        Near(g.Clip.Y, g.Grid.Y);
        Assert.True(g.Grid.Height >= g.Clip.Height || !g.IsScrollable);

        // No overlap between inset / scrollbar / crafting / output.
        Assert.False(g.Inset.Intersects(g.Scrollbar));
        Assert.False(g.Inset.Intersects(g.CraftingGrid));
        Assert.False(g.Scrollbar.Intersects(g.CraftingGrid));
        Assert.False(g.Scrollbar.Intersects(g.OutputSlot));
        Assert.False(craftVisible.Intersects(outputVisible));

        // Scrollbar spans the inset height.
        Near(g.Inset.Y, g.Scrollbar.Y);
        Near(g.Inset.Height, g.Scrollbar.Height);
        Assert.Equal(g.Rows > g.VisibleRows, g.IsScrollable);
    }

    // ---------- Crafting arrow (Compute) ----------

    [Theory]
    [MemberData(nameof(InvariantCases))]
    public void CraftingArrow_InsideGapBetweenGridAndOutput_CentredOnOutput(int slots, int visibleRows)
    {
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(slots, visibleRows);
        UixRect a = g.CraftingArrow;
        float craftingBottom = g.CraftingGrid.Bottom - slotPadding;
        var outputVisible = new UixRect(g.OutputSlot.X, g.OutputSlot.Y, g.OutputSlot.Width - slotPadding, g.OutputSlot.Height - slotPadding);
        var craftVisible = new UixRect(g.CraftingGrid.X, g.CraftingGrid.Y, g.CraftingGrid.Width - slotPadding, g.CraftingGrid.Height - slotPadding);

        // Size.
        Near(UixMachineDialogLayout.ArrowHeadSize, a.Width);
        Near(UixInventoryDialogLayout.CraftingArrowLength, a.Height);

        // Strictly inside the gap, with the same gap above and below (centred vertically).
        Assert.True(a.Y >= craftingBottom, $"arrow top {a.Y} above crafting bottom {craftingBottom}");
        Assert.True(a.Bottom <= g.OutputSlot.Y, $"arrow bottom {a.Bottom} below output top {g.OutputSlot.Y}");
        Near(UixInventoryDialogLayout.CraftingArrowGap, a.Y - craftingBottom);
        Near(UixInventoryDialogLayout.CraftingArrowGap, g.OutputSlot.Y - a.Bottom);
        Near(a.Y - craftingBottom, g.OutputSlot.Y - a.Bottom);
        Assert.False(a.Intersects(craftVisible));
        Assert.False(a.Intersects(outputVisible));

        // Horizontally centred on the visible output slot (and so on the middle crafting column).
        Near(outputVisible.CenterX, a.CenterX);
        Assert.True(a.X >= outputVisible.X && a.Right <= outputVisible.Right, $"arrow {a} wider than output {outputVisible}");

        // The split arrow keeps the same centre line and ends exactly at the arrow rect's bottom.
        UixProgressArrowGeometry split = UixInventoryDialogLayout.DownArrow(a);
        Near(outputVisible.CenterX, split.Head.CenterX);
        Near(outputVisible.CenterX, split.Track.CenterX);
        Near(a.Bottom, split.Head.Bottom);
        Near(a.Y, split.Track.Y);
    }

    // ---------- DownArrow ----------

    [Fact]
    public void DownArrow_CraftingArrowRect_ExactSplit()
    {
        UixProgressArrowGeometry s = UixInventoryDialogLayout.DownArrow(new UixRect(426, 192, 16, 32));
        NearRect(new UixRect(426, 208, 16, 16), s.Head);
        NearRect(new UixRect(432.5f, 192, 3, 24), s.Track);
    }

    [Theory]
    // x, y, w, h -> head (x, y, size), track (x, y, w, h)
    [InlineData(0f, 0f, 40f, 32f, 12f, 16f, 16f, 18.5f, 0f, 3f, 24f)] // wide: head capped at ArrowHeadSize, centred
    [InlineData(0f, 0f, 2f, 32f, 0f, 30f, 2f, 0f, 0f, 2f, 31f)] // narrow: head and shaft limited by the width
    [InlineData(0f, 0f, 1f, 32f, 0f, 31f, 1f, 0f, 0f, 1f, 31.5f)]
    [InlineData(0f, 0f, 16f, 10f, 3f, 0f, 10f, 6.5f, 0f, 3f, 5f)] // short: head limited by the height
    [InlineData(5f, 7f, 0f, 0f, 5f, 7f, 0f, 5f, 7f, 0f, 0f)] // zero rect
    [InlineData(5f, 7f, 0f, 20f, 5f, 27f, 0f, 5f, 7f, 0f, 20f)] // zero width
    [InlineData(5f, 7f, 16f, 0f, 13f, 7f, 0f, 11.5f, 7f, 3f, 0f)] // zero height
    [InlineData(0f, 0f, -5f, 10f, 0f, 10f, 0f, 0f, 0f, 0f, 10f)] // negative width -> 0
    [InlineData(0f, 0f, 16f, -10f, 8f, 0f, 0f, 6.5f, 0f, 3f, 0f)] // negative height -> 0
    public void DownArrow_EdgeRects(float x, float y, float w, float h, float hx, float hy, float hs, float tx, float ty, float tw, float th)
    {
        UixProgressArrowGeometry s = UixInventoryDialogLayout.DownArrow(new UixRect(x, y, w, h));
        NearRect(new UixRect(hx, hy, hs, hs), s.Head);
        NearRect(new UixRect(tx, ty, tw, th), s.Track);
    }

    [Theory]
    [InlineData(float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity)]
    [InlineData(float.NaN, 3f, 16f, 32f)]
    [InlineData(4f, 3f, float.NaN, 32f)]
    [InlineData(4f, 3f, 16f, float.NaN)]
    public void DownArrow_NonFinite_FiniteNonNegativeResult(float x, float y, float w, float h)
    {
        UixProgressArrowGeometry s = UixInventoryDialogLayout.DownArrow(new UixRect(x, y, w, h));
        foreach (UixRect r in new[] { s.Head, s.Track })
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), $"not finite: {r}");
            Assert.True(r.Width >= 0f && r.Height >= 0f, $"negative size: {r}");
        }
    }

    [Fact]
    public void DownArrow_AllNaN_EmptyAtOrigin()
    {
        UixProgressArrowGeometry s = UixInventoryDialogLayout.DownArrow(new UixRect(float.NaN, float.NaN, float.NaN, float.NaN));
        NearRect(new UixRect(0, 0, 0, 0), s.Head);
        NearRect(new UixRect(0, 0, 0, 0), s.Track);
    }

    [Theory]
    [InlineData(426f, 192f, 16f, 32f)]
    [InlineData(0f, 0f, 40f, 32f)]
    [InlineData(10f, 10f, 2f, 50f)]
    [InlineData(-30f, 12.5f, 16f, 10f)]
    [InlineData(3.3f, 7.7f, 9.1f, 4.2f)]
    [InlineData(0f, 0f, 16f, 16f)]
    public void DownArrow_Invariants(float x, float y, float w, float h)
    {
        var rect = new UixRect(x, y, w, h);
        UixProgressArrowGeometry s = UixInventoryDialogLayout.DownArrow(rect);

        // Head: square, at most ArrowHeadSize, sits on the bottom, inside the rect.
        Near(s.Head.Width, s.Head.Height);
        Assert.True(s.Head.Width <= UixMachineDialogLayout.ArrowHeadSize + Eps);
        Near(rect.Bottom, s.Head.Bottom);
        Assert.True(s.Head.X >= rect.X - Eps && s.Head.Right <= rect.Right + Eps, $"head {s.Head} outside {rect}");
        Assert.True(s.Head.Y >= rect.Y - Eps, $"head {s.Head} above {rect}");

        // Shaft: from the top to the head's centre, at most CraftingArrowShaftWidth wide, inside the rect.
        Near(rect.Y, s.Track.Y);
        Near(s.Head.CenterY, s.Track.Bottom);
        Assert.True(s.Track.Width <= UixInventoryDialogLayout.CraftingArrowShaftWidth + Eps);
        Assert.True(s.Track.X >= rect.X - Eps && s.Track.Right <= rect.Right + Eps, $"track {s.Track} outside {rect}");

        // One centre line.
        Near(rect.CenterX, s.Head.CenterX);
        Near(rect.CenterX, s.Track.CenterX);
    }
}
