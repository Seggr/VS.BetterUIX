using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixSlotGridDialogLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Math.Max(Eps, Math.Abs(expected) * 1e-6f), $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    private static UixGridSize G(int columns, int visibleRows) => new(columns, visibleRows);

    // The 12-slot, 4 x 3 container window: 229 x 200.
    private static UixSlotGridDialogGeometry Container() => UixSlotGridDialogLayout.Compute(12, G(4, 3));

    // ---------- Constants ----------

    [Fact]
    public void ShellConstants()
    {
        Assert.Equal(10f, UixDialogShellLayout.Padding);
        Assert.Equal(26f, UixDialogShellLayout.TitleBarHeight);
        Assert.Equal(6f, UixDialogShellLayout.ContentGap);
        Assert.Equal(32f, UixDialogShellLayout.ContentTop);
        Assert.Equal(UixDialogShellLayout.TitleBarHeight + UixDialogShellLayout.ContentGap, UixDialogShellLayout.ContentTop);
        Assert.Equal(4f, UixDialogShellLayout.InsetPadding);
    }

    [Fact]
    public void ShellConstants_TighterThanVanilla()
    {
        // Vanilla: ElementToDialogPadding 20, title bar 31, content at 50, bevelled inset padding 6.
        Assert.True(UixDialogShellLayout.Padding < 20f);
        Assert.True(UixDialogShellLayout.TitleBarHeight < 31f);
        Assert.True(UixDialogShellLayout.ContentTop < 50f);
        Assert.True(UixDialogShellLayout.InsetPadding < 6f);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(51f, UixSlotGridDialogLayout.Pitch);
        Assert.Equal(3f, UixSlotGridDialogLayout.SlotPadding);
        Assert.Equal(7, UixSlotGridDialogLayout.DefaultMaxVisibleRows);
        Assert.Equal(4096, UixSlotGridDialogLayout.MaxCount);
        Assert.Equal(4f, UixSlotGridDialogLayout.ScrollbarGap);
        Assert.Equal(14f, UixSlotGridDialogLayout.ScrollbarWidth);
        Assert.Equal(160f, UixSlotGridDialogLayout.MinWidth);
        Assert.Equal(10f, UixSlotGridDialogLayout.GripSize);
        Assert.Equal(3f, UixSlotGridDialogLayout.GripInset);
        Assert.Equal(14f, UixSlotGridDialogLayout.CornerHitSize);
        Assert.Equal(6f, UixSlotGridDialogLayout.EdgeHitSize);
        // The edge strips stay inside the window padding (never over the visible slots).
        Assert.True(UixSlotGridDialogLayout.EdgeHitSize <= UixDialogShellLayout.Padding);
        // The drawn grip lies inside the corner hit square.
        Assert.True(UixSlotGridDialogLayout.GripInset + UixSlotGridDialogLayout.GripSize <= UixSlotGridDialogLayout.CornerHitSize);
    }

    // ---------- RowsFor / Clamp / DefaultSize ----------

    [Theory]
    //          slots  cols  rows
    [InlineData(12, 4, 3)]
    [InlineData(13, 4, 4)]
    [InlineData(0, 4, 1)]
    [InlineData(-5, 4, 1)]
    [InlineData(5, 1, 5)]
    [InlineData(5, 0, 5)]          // cols <= 0 count as 1
    [InlineData(5, -3, 5)]
    [InlineData(1, 10, 1)]
    [InlineData(10000, 1, 4096)]   // slot count clamped to MaxCount
    [InlineData(4096, 10000, 1)]   // columns clamped to MaxCount
    [InlineData(int.MaxValue, int.MaxValue, 1)]
    public void RowsFor(int slots, int columns, int expected)
    {
        Assert.Equal(expected, UixSlotGridDialogLayout.RowsFor(slots, columns));
    }

    [Theory]
    //          slots  cols vis   expCols expVis
    [InlineData(12, 9, 9, 9, 2)]
    [InlineData(12, 0, 0, 1, 1)]
    [InlineData(0, 5, 5, 1, 1)]
    [InlineData(12, 4, 3, 4, 3)]
    [InlineData(12, 4, 10, 4, 3)]
    [InlineData(12, 100, 100, 12, 1)]
    [InlineData(12, -1, -1, 1, 1)]
    [InlineData(40, 1, 100, 1, 40)]
    [InlineData(-3, 4, 4, 1, 1)]
    public void Clamp(int slots, int columns, int visible, int expectedColumns, int expectedVisible)
    {
        Assert.Equal(G(expectedColumns, expectedVisible), UixSlotGridDialogLayout.Clamp(slots, G(columns, visible)));
    }

    [Theory]
    //          slots  cols  max   expCols expVis
    [InlineData(12, 4, 7, 4, 3)]
    [InlineData(40, 4, 7, 4, 7)]
    [InlineData(40, 4, int.MaxValue, 4, 10)]
    [InlineData(2, 4, 7, 2, 1)]
    [InlineData(8, 4, int.MaxValue, 4, 2)]
    [InlineData(40, 4, 0, 4, 1)]    // non-positive max: at least one row
    [InlineData(40, 4, -5, 4, 1)]
    [InlineData(0, 4, 7, 1, 1)]
    [InlineData(12, 0, 7, 1, 7)]
    public void DefaultSize(int slots, int columns, int maxVisible, int expectedColumns, int expectedVisible)
    {
        Assert.Equal(G(expectedColumns, expectedVisible), UixSlotGridDialogLayout.DefaultSize(slots, columns, maxVisible));
    }

    [Fact]
    public void DefaultSize_DefaultMaxIsSeven()
    {
        Assert.Equal(G(4, 7), UixSlotGridDialogLayout.DefaultSize(40, 4));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_Container12_4x3()
    {
        UixSlotGridDialogGeometry g = Container();
        Near(229f, g.Width);
        Near(200f, g.Height);
        Assert.Equal(12, g.SlotCount);
        Assert.Equal(4, g.Columns);
        Assert.Equal(3, g.Rows);
        Assert.Equal(3, g.VisibleRows);
        Assert.False(g.IsScrollable);
        NearRect(new UixRect(10, 32, 209, 158), g.Inset);
        NearRect(new UixRect(14, 36, 204, 153), g.Grid);
        NearRect(new UixRect(14, 36, 204, 150), g.Clip);
        Near(0f, g.Scrollbar.Width);
        NearRect(new UixRect(216, 187, 10, 10), g.Grip);
        Assert.Equal(G(4, 3), g.Size);
    }

    [Fact]
    public void Compute_Container40_4x3_Scrolls()
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(40, G(4, 3));
        Assert.True(g.IsScrollable);
        Assert.Equal(10, g.Rows);
        Assert.Equal(3, g.VisibleRows);
        NearRect(new UixRect(10, 32, 209, 158), g.Inset);
        NearRect(new UixRect(223, 32, 14, 158), g.Scrollbar);
        Near(247f, g.Width);
        Near(200f, g.Height);
        Near(510f, g.Grid.Height);
        Near(150f, g.Clip.Height);
        NearRect(new UixRect(234, 187, 10, 10), g.Grip);
    }

    [Fact]
    public void Compute_SingleSlot_MinWidthCentresGrid()
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(1, G(1, 1));
        Assert.False(g.IsScrollable);
        Near(160f, g.Width);
        Near(140f, g.Inset.Width);
        Near(56f, g.Grid.X); // 10 + 4 + floor((140 - 8 - 48) / 2)
        Near(36f, g.Grid.Y);
        Near(98f, g.Height); // 32 + 48 + 2 * 4 + 10
    }

    [Fact]
    public void Compute_TwoSlotsOneVisible_ScrollsAtMinWidth()
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(2, G(1, 1));
        Assert.Equal(2, g.Rows);
        Assert.Equal(1, g.VisibleRows);
        Assert.True(g.IsScrollable);
        Near(122f, g.Inset.Width); // 160 - 20 - 18
        Near(47f, g.Grid.X);
        Near(160f, g.Width);
        NearRect(new UixRect(136, 32, 14, g.Inset.Height), g.Scrollbar);
    }

    [Fact]
    public void Compute_ClampsInput()
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(12, G(99, 99));
        Assert.Equal(G(12, 1), g.Size);
        Assert.Equal(1, g.Rows);
        UixSlotGridDialogGeometry empty = UixSlotGridDialogLayout.Compute(0, G(4, 3));
        Assert.Equal(0, empty.SlotCount);
        Assert.Equal(G(1, 1), empty.Size);
        Assert.False(empty.IsScrollable);
        Assert.Equal(UixSlotGridDialogLayout.MaxCount, UixSlotGridDialogLayout.Compute(int.MaxValue, G(1, 1)).SlotCount);
    }

    public static IEnumerable<object[]> Sizes()
    {
        foreach (int n in new[] { 0, 1, 2, 3, 8, 12, 18, 27, 40, 100 })
        {
            foreach (int c in new[] { 1, 2, 3, 4, 6, 9, 12 })
            {
                foreach (int v in new[] { 1, 2, 3, 7, 50 })
                {
                    yield return new object[] { n, c, v };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_Invariants(int slots, int columns, int visible)
    {
        UixGridSize clamped = UixSlotGridDialogLayout.Clamp(slots, G(columns, visible));
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(slots, G(columns, visible));
        const float pad = UixDialogShellLayout.InsetPadding;
        float visibleW = g.Columns * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;
        float visibleH = g.VisibleRows * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;
        float scrollPart = g.IsScrollable ? UixSlotGridDialogLayout.ScrollbarGap + UixSlotGridDialogLayout.ScrollbarWidth : 0f;
        bool minWidth = Math.Abs(g.Width - UixSlotGridDialogLayout.MinWidth) <= Eps
            && g.Inset.Width > visibleW + 2f * pad + Eps;

        // Size round-trips the clamped input.
        Assert.Equal(clamped, g.Size);
        Assert.Equal(UixSlotGridDialogLayout.RowsFor(slots, g.Columns), g.Rows);
        Assert.Equal(g.VisibleRows < g.Rows, g.IsScrollable);

        // Frame: padding left / top / right / bottom (right after the scrollbar part), never narrower than MinWidth.
        Near(UixDialogShellLayout.Padding, g.Inset.X);
        Near(UixDialogShellLayout.ContentTop, g.Inset.Y);
        Near(UixDialogShellLayout.Padding, g.Width - g.Inset.Right - scrollPart);
        Near(UixDialogShellLayout.Padding, g.Height - g.Inset.Bottom);
        Assert.True(g.Width >= UixSlotGridDialogLayout.MinWidth - Eps, $"width {g.Width}");

        // Visible slots inside the inset by exactly the inset padding (right only when not widened to MinWidth).
        Near(g.Inset.Y + pad, g.Grid.Y);
        Near(g.Inset.Bottom - pad, g.Grid.Y + visibleH);
        if (minWidth)
        {
            Assert.True(g.Grid.X >= g.Inset.X + pad - Eps);
            Assert.True(g.Grid.X + visibleW <= g.Inset.Right - pad + Eps);
            // Centred (floor): left gap and right gap differ by at most one unit.
            float left = g.Grid.X - g.Inset.X;
            float right = g.Inset.Right - (g.Grid.X + visibleW);
            Assert.InRange(right - left, -Eps, 1f + Eps);
        }
        else
        {
            Near(g.Inset.X + pad, g.Grid.X);
            Near(g.Inset.Right - pad, g.Grid.X + visibleW);
        }

        // Grid covers all rows; clip is the visible part and lies inside the inset.
        Near(g.Columns * UixSlotGridDialogLayout.Pitch, g.Grid.Width);
        Near(g.Rows * UixSlotGridDialogLayout.Pitch, g.Grid.Height);
        Near(g.Grid.X, g.Clip.X);
        Near(g.Grid.Y, g.Clip.Y);
        Near(visibleH, g.Clip.Height);
        Assert.True(g.Inset.Contains(g.Clip), $"clip {g.Clip} not inside inset {g.Inset}");

        // Scrollbar right of the inset, full inset height; zero width when not scrollable.
        if (g.IsScrollable)
        {
            NearRect(new UixRect(g.Inset.Right + UixSlotGridDialogLayout.ScrollbarGap, g.Inset.Y,
                UixSlotGridDialogLayout.ScrollbarWidth, g.Inset.Height), g.Scrollbar);
        }
        else
        {
            Near(0f, g.Scrollbar.Width);
        }
        Assert.True(g.Scrollbar.Right <= g.Width - UixDialogShellLayout.Padding + Eps);

        // Grip inside the window, inset from the bottom-right corner, below the title bar.
        Assert.True(new UixRect(0, 0, g.Width, g.Height).Contains(g.Grip));
        Near(g.Width - UixSlotGridDialogLayout.GripInset, g.Grip.Right);
        Near(g.Height - UixSlotGridDialogLayout.GripInset, g.Grip.Bottom);
        Assert.True(g.Grip.Y >= UixDialogShellLayout.TitleBarHeight);

        // Width / height invert.
        Assert.Equal(g.VisibleRows, UixSlotGridDialogLayout.VisibleRowsForHeight(g.Height));
        if (!minWidth)
        {
            Assert.Equal(g.Columns, UixSlotGridDialogLayout.ColumnsForWidth(g.Width, g.IsScrollable));
        }
    }

    // ---------- HitTest ----------

    [Theory]
    //          x        y       expected
    [InlineData(228f, 199f, UixResizeHandle.Corner)]
    [InlineData(215f, 186f, UixResizeHandle.Corner)]       // corner square starts at 229 - 14 / 200 - 14
    [InlineData(214.9f, 190f, UixResizeHandle.None)]
    [InlineData(215f, 185.9f, UixResizeHandle.None)]
    [InlineData(223f, 186f, UixResizeHandle.Corner)]
    [InlineData(223f, 185f, UixResizeHandle.Right)]
    [InlineData(200f, 194f, UixResizeHandle.Bottom)]
    [InlineData(225f, 100f, UixResizeHandle.Right)]
    [InlineData(223f, 100f, UixResizeHandle.Right)]        // right strip starts at 229 - 6
    [InlineData(222.9f, 100f, UixResizeHandle.None)]
    [InlineData(100f, 196f, UixResizeHandle.Bottom)]
    [InlineData(100f, 194f, UixResizeHandle.Bottom)]       // bottom strip starts at 200 - 6
    [InlineData(100f, 193.9f, UixResizeHandle.None)]
    [InlineData(225f, 26f, UixResizeHandle.Right)]         // first row below the title bar
    [InlineData(225f, 25.9f, UixResizeHandle.None)]        // title bar
    [InlineData(225f, 20f, UixResizeHandle.None)]
    [InlineData(229f, 100f, UixResizeHandle.None)]         // right edge exclusive
    [InlineData(100f, 200f, UixResizeHandle.None)]         // bottom edge exclusive
    [InlineData(229f, 200f, UixResizeHandle.None)]
    [InlineData(-1f, 199f, UixResizeHandle.None)]
    [InlineData(228f, -1f, UixResizeHandle.None)]
    [InlineData(100f, 100f, UixResizeHandle.None)]         // over the slots
    [InlineData(float.NaN, 199f, UixResizeHandle.None)]
    [InlineData(228f, float.NaN, UixResizeHandle.None)]
    [InlineData(float.PositiveInfinity, 199f, UixResizeHandle.None)]
    [InlineData(228f, float.NegativeInfinity, UixResizeHandle.None)]
    public void HitTest_Container(float x, float y, UixResizeHandle expected)
    {
        UixSlotGridDialogGeometry g = Container();
        Assert.Equal(expected, UixSlotGridDialogLayout.HitTest(g, x, y));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void HitTest_GripCentreIsCorner_SlotsAreNone(int slots, int columns, int visible)
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(slots, G(columns, visible));
        Assert.Equal(UixResizeHandle.Corner, UixSlotGridDialogLayout.HitTest(g, g.Grip.CenterX, g.Grip.CenterY));
        // The visible slots (and the scrollbar) are never a resize handle.
        float visibleW = g.Columns * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;
        Assert.Equal(UixResizeHandle.None, UixSlotGridDialogLayout.HitTest(g, g.Grid.X + visibleW - 0.01f, g.Clip.Bottom - 0.01f));
        Assert.Equal(UixResizeHandle.None, UixSlotGridDialogLayout.HitTest(g, g.Grid.X, g.Grid.Y));
        if (g.IsScrollable)
        {
            Assert.Equal(UixResizeHandle.None, UixSlotGridDialogLayout.HitTest(g, g.Scrollbar.Right - 0.01f, g.Scrollbar.CenterY));
        }
    }

    // ---------- NaturalWidth / ColumnsForWidth / VisibleRowsForHeight ----------

    [Theory]
    [InlineData(4, false, 229f)]
    [InlineData(4, true, 247f)]
    [InlineData(1, false, 76f)]
    [InlineData(1, true, 94f)]
    [InlineData(0, false, 76f)]      // clamped to 1 column
    [InlineData(-7, true, 94f)]
    public void NaturalWidth(int columns, bool scrollbar, float expected)
    {
        Near(expected, UixSlotGridDialogLayout.NaturalWidth(columns, scrollbar));
    }

    [Fact]
    public void NaturalWidth_ClampsToMaxCount()
    {
        Near(UixSlotGridDialogLayout.NaturalWidth(4096, false), UixSlotGridDialogLayout.NaturalWidth(int.MaxValue, false));
    }

    [Fact]
    public void ColumnsForWidth_InvertsNaturalWidth()
    {
        for (int c = 1; c <= 20; c++)
        {
            Assert.Equal(c, UixSlotGridDialogLayout.ColumnsForWidth(UixSlotGridDialogLayout.NaturalWidth(c, false), false));
            Assert.Equal(c, UixSlotGridDialogLayout.ColumnsForWidth(UixSlotGridDialogLayout.NaturalWidth(c, true), true));
        }
    }

    [Theory]
    [InlineData(229f + 25f, false, 4)]    // less than half a pitch: rounds down
    [InlineData(229f + 26f, false, 5)]    // more than half a pitch: rounds up
    [InlineData(229f - 25f, false, 4)]
    [InlineData(229f - 26f, false, 3)]
    [InlineData(247f + 25f, true, 4)]
    [InlineData(247f + 26f, true, 5)]
    [InlineData(0f, false, 1)]
    [InlineData(-1000f, true, 1)]
    [InlineData(float.NaN, false, 1)]
    [InlineData(float.PositiveInfinity, false, 1)]
    [InlineData(float.NegativeInfinity, true, 1)]
    [InlineData(1e9f, false, 4096)]
    [InlineData(float.MaxValue, true, 4096)]
    public void ColumnsForWidth(float width, bool scrollbar, int expected)
    {
        Assert.Equal(expected, UixSlotGridDialogLayout.ColumnsForWidth(width, scrollbar));
    }

    [Theory]
    [InlineData(200f, 3)]
    [InlineData(200f + 25f, 3)]
    [InlineData(200f + 26f, 4)]
    [InlineData(200f - 25f, 3)]
    [InlineData(200f - 26f, 2)]
    [InlineData(98f, 1)]
    [InlineData(0f, 1)]
    [InlineData(float.NaN, 1)]
    [InlineData(float.PositiveInfinity, 1)]
    [InlineData(1e9f, 4096)]
    public void VisibleRowsForHeight(float height, int expected)
    {
        Assert.Equal(expected, UixSlotGridDialogLayout.VisibleRowsForHeight(height));
    }

    [Fact]
    public void VisibleRowsForHeight_InvertsComputeHeight()
    {
        for (int v = 1; v <= 20; v++)
        {
            Assert.Equal(v, UixSlotGridDialogLayout.VisibleRowsForHeight(UixSlotGridDialogLayout.Compute(40, G(2, v)).Height));
        }
    }

    // ---------- Snap ----------

    [Theory]
    //          handle                    dx       dy      expCols expVis
    [InlineData(UixResizeHandle.Right, 51f, 0f, 5, 3)]
    [InlineData(UixResizeHandle.Right, 25f, 0f, 4, 3)]          // under half a slot: unchanged
    [InlineData(UixResizeHandle.Right, 26f, 0f, 5, 3)]
    [InlineData(UixResizeHandle.Right, -102f, 0f, 2, 3)]        // scrollable result: re-snapped with the scrollbar width
    [InlineData(UixResizeHandle.Right, 0f, 500f, 4, 3)]         // right edge ignores dy
    [InlineData(UixResizeHandle.Bottom, 0f, -51f, 4, 2)]
    [InlineData(UixResizeHandle.Bottom, 500f, -51f, 4, 2)]      // bottom edge ignores dx
    [InlineData(UixResizeHandle.Bottom, 0f, 51f, 4, 3)]         // 3 rows needed: no more visible
    [InlineData(UixResizeHandle.Corner, 51f, 51f, 5, 3)]        // 4 rows wanted, 3 needed
    [InlineData(UixResizeHandle.Corner, -51f, -51f, 3, 2)]
    [InlineData(UixResizeHandle.Right, 10000f, 0f, 12, 1)]
    [InlineData(UixResizeHandle.Right, -10000f, 0f, 1, 3)]      // scrollable
    [InlineData(UixResizeHandle.Corner, -10000f, 10000f, 1, 12)]
    [InlineData(UixResizeHandle.Corner, 10000f, -10000f, 12, 1)]
    [InlineData(UixResizeHandle.Bottom, 0f, -10000f, 4, 1)]
    [InlineData(UixResizeHandle.Right, float.NaN, 0f, 4, 3)]    // non-finite deltas count as 0
    [InlineData(UixResizeHandle.Corner, float.PositiveInfinity, float.NegativeInfinity, 4, 3)]
    [InlineData(UixResizeHandle.None, 500f, 500f, 4, 3)]
    public void Snap_Container12(UixResizeHandle handle, float dx, float dy, int expectedColumns, int expectedVisible)
    {
        Assert.Equal(G(expectedColumns, expectedVisible), UixSlotGridDialogLayout.Snap(12, G(4, 3), handle, dx, dy));
    }

    [Fact]
    public void Snap_None_ReturnsClampedStart()
    {
        Assert.Equal(G(9, 2), UixSlotGridDialogLayout.Snap(12, G(9, 9), UixResizeHandle.None, 100f, 100f));
        Assert.Equal(G(1, 1), UixSlotGridDialogLayout.Snap(0, G(5, 5), UixResizeHandle.None, 0f, 0f));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Snap_ZeroDelta_KeepsStartForEveryHandle(int slots, int columns, int visible)
    {
        UixGridSize start = UixSlotGridDialogLayout.Clamp(slots, G(columns, visible));
        foreach (UixResizeHandle handle in Enum.GetValues<UixResizeHandle>())
        {
            Assert.Equal(start, UixSlotGridDialogLayout.Snap(slots, G(columns, visible), handle, 0f, 0f));
        }
    }

    [Fact]
    public void Snap_ZeroDelta_MinWidthAndScrollableStarts()
    {
        foreach ((int n, UixGridSize s) in new[] { (1, G(1, 1)), (2, G(1, 1)), (40, G(4, 3)), (40, G(1, 1)), (3, G(2, 1)) })
        {
            foreach (UixResizeHandle handle in new[] { UixResizeHandle.Right, UixResizeHandle.Bottom, UixResizeHandle.Corner })
            {
                Assert.Equal(s, UixSlotGridDialogLayout.Snap(n, s, handle, 0f, 0f));
            }
        }
    }

    [Fact]
    public void Snap_MaxWidth_ShrinksColumnsUntilWindowFits()
    {
        UixGridSize s = UixSlotGridDialogLayout.Snap(12, G(4, 3), UixResizeHandle.Right, 51f, 0f, 200f);
        Assert.True(UixSlotGridDialogLayout.Compute(12, s).Width <= 200f, $"{s}");
        Assert.Equal(G(3, 3), s); // 4 columns are 229 wide; 3 columns + scrollbar 196
    }

    [Fact]
    public void Snap_MaxHeight_ShrinksVisibleRowsUntilWindowFits()
    {
        UixGridSize s = UixSlotGridDialogLayout.Snap(40, G(4, 3), UixResizeHandle.Bottom, 0f, 510f, maxHeight: 300f);
        Assert.True(UixSlotGridDialogLayout.Compute(40, s).Height <= 300f, $"{s}");
        Assert.Equal(G(4, 4), s); // 4 rows 251, 5 rows 302
    }

    [Fact]
    public void Snap_TinyLimits_NeverBelowOneByOne()
    {
        Assert.Equal(G(1, 1), UixSlotGridDialogLayout.Snap(12, G(4, 3), UixResizeHandle.Corner, 51f, 51f, 1f, 1f));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(-5f, -5f)]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
    public void Snap_InvalidLimits_Ignored(float maxWidth, float maxHeight)
    {
        Assert.Equal(G(12, 1), UixSlotGridDialogLayout.Snap(12, G(4, 3), UixResizeHandle.Right, 10000f, 0f, maxWidth, maxHeight));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Snap_ResultIsAlwaysClamped(int slots, int columns, int visible)
    {
        foreach (UixResizeHandle handle in Enum.GetValues<UixResizeHandle>())
        {
            foreach (float d in new[] { -10000f, -77f, 13f, 140f, 10000f })
            {
                UixGridSize s = UixSlotGridDialogLayout.Snap(slots, G(columns, visible), handle, d, -d);
                Assert.Equal(UixSlotGridDialogLayout.Clamp(slots, s), s);
            }
        }
    }

    // ---------- FitInto ----------

    [Theory]
    //          maxW         maxH       expCols expVis
    [InlineData(float.NaN, 0f, 4, 3)]
    [InlineData(-1f, float.PositiveInfinity, 4, 3)]
    [InlineData(229f, 200f, 4, 3)]                  // exactly fits
    [InlineData(228.9f, float.NaN, 3, 3)]           // width limit shrinks columns first
    [InlineData(200f, float.NaN, 3, 3)]
    [InlineData(float.NaN, 199.9f, 4, 2)]
    [InlineData(float.NaN, 150f, 4, 2)]
    [InlineData(1f, 1f, 1, 1)]                      // never below 1 x 1
    public void FitInto_Container12(float maxWidth, float maxHeight, int expectedColumns, int expectedVisible)
    {
        Assert.Equal(G(expectedColumns, expectedVisible), UixSlotGridDialogLayout.FitInto(12, G(4, 3), maxWidth, maxHeight));
    }

    [Fact]
    public void FitInto_ClampsInputFirst()
    {
        Assert.Equal(G(9, 2), UixSlotGridDialogLayout.FitInto(12, G(9, 9), float.NaN, float.NaN));
    }

    [Theory]
    [InlineData(300f, 300f)]
    [InlineData(500f, 250f)]
    [InlineData(170f, 1000f)]
    [InlineData(1000f, 120f)]
    public void FitInto_ResultFitsOrIsMinimal(float maxWidth, float maxHeight)
    {
        UixGridSize s = UixSlotGridDialogLayout.FitInto(100, G(20, 20), maxWidth, maxHeight);
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(100, s);
        Assert.True(g.Width <= maxWidth || s.Columns == 1, $"{s}: width {g.Width}");
        Assert.True(g.Height <= maxHeight || s.VisibleRows == 1, $"{s}: height {g.Height}");
    }

    // ---------- HitTest(w, h, x, y) / GripRect ----------

    [Theory]
    [InlineData(228f, 199f)]
    [InlineData(215f, 186f)]
    [InlineData(223f, 185f)]
    [InlineData(200f, 194f)]
    [InlineData(222.9f, 100f)]
    [InlineData(225f, 25.9f)]
    [InlineData(229f, 200f)]
    [InlineData(-1f, 199f)]
    [InlineData(100f, 100f)]
    [InlineData(float.NaN, 199f)]
    public void HitTest_SizeOverload_EqualsGeometryOverload(float x, float y)
    {
        UixSlotGridDialogGeometry g = Container();
        Assert.Equal(UixSlotGridDialogLayout.HitTest(g, x, y), UixSlotGridDialogLayout.HitTest(g.Width, g.Height, x, y));
    }

    [Theory]
    [InlineData(float.NaN, 200f)]
    [InlineData(229f, float.NaN)]
    [InlineData(float.PositiveInfinity, 200f)]
    [InlineData(229f, float.NegativeInfinity)]
    public void HitTest_SizeOverload_NonFiniteSize_None(float w, float h)
        => Assert.Equal(UixResizeHandle.None, UixSlotGridDialogLayout.HitTest(w, h, 228f, 199f));

    [Fact]
    public void HitTest_SizeOverload_CreativeWindow()
    {
        Assert.Equal(UixResizeHandle.Corner, UixSlotGridDialogLayout.HitTest(968, 552, 960, 544));
        Assert.Equal(UixResizeHandle.Right, UixSlotGridDialogLayout.HitTest(968, 552, 963, 300));
        Assert.Equal(UixResizeHandle.Bottom, UixSlotGridDialogLayout.HitTest(968, 552, 500, 547));
        Assert.Equal(UixResizeHandle.None, UixSlotGridDialogLayout.HitTest(968, 552, 500, 300));
    }

    [Fact]
    public void GripRect()
    {
        Assert.Equal(new UixRect(87, 67, 10, 10), UixSlotGridDialogLayout.GripRect(100, 80));
        UixSlotGridDialogGeometry g = Container();
        Assert.Equal(UixSlotGridDialogLayout.GripRect(g.Width, g.Height), g.Grip);
    }

    // ---------- UixSlotGridResizeLayout ----------

    [Fact]
    public void ResizeLayout_MatchesStaticMethods()
    {
        IUixGridResizeLayout r = new UixSlotGridResizeLayout(18);
        Assert.Equal(18, ((UixSlotGridResizeLayout)r).SlotCount);
        foreach (UixGridSize s in new[] { G(0, 0), G(6, 3), G(4, 2), G(99, 99), G(1, 18) })
        {
            Assert.Equal(UixSlotGridDialogLayout.Clamp(18, s), r.Clamp(s));
            UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(18, s);
            Assert.Equal((g.Width, g.Height), r.WindowSize(s));
            foreach (UixResizeHandle h in Enum.GetValues<UixResizeHandle>())
            {
                Assert.Equal(UixSlotGridDialogLayout.Snap(18, s, h, 60, -45, 500, 400), r.Snap(s, h, 60, -45, 500, 400));
                Assert.Equal(UixSlotGridDialogLayout.Snap(18, s, h, float.NaN, 51, float.NaN, 0), r.Snap(s, h, float.NaN, 51, float.NaN, 0));
            }
        }
    }

    [Fact]
    public void ResizeLayout_SlotCountClamped()
    {
        Assert.Equal(0, new UixSlotGridResizeLayout(-5).SlotCount);
        Assert.Equal(UixSlotGridDialogLayout.MaxCount, new UixSlotGridResizeLayout(int.MaxValue).SlotCount);
        Assert.Equal(G(1, 1), new UixSlotGridResizeLayout(-5).Clamp(G(4, 3)));
    }
}
