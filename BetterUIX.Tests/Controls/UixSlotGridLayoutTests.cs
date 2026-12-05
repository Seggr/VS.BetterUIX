using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixSlotGridLayoutTests
{
    /// <summary>A vanilla-sized chest beyond the 7-row cap: 36 slots in 4 columns = 9 rows.</summary>
    private static readonly UixSlotGridLayout Tall = new(36, 4);

    /// <summary>10 slots in 4 columns: rows 0..1 full, row 2 holds slots 8 and 9 only.</summary>
    private static readonly UixSlotGridLayout Partial = new(10, 4);

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(48.0, UixSlotGridLayout.SlotSize);
        Assert.Equal(3.0, UixSlotGridLayout.SlotPadding);
        Assert.Equal(51.0, UixSlotGridLayout.Pitch);
        Assert.Equal(25.6, UixSlotGridLayout.ItemSize);
        Assert.Equal(7, UixSlotGridLayout.DefaultMaxVisibleRows);
    }

    // ---------- Construction / sanitising ----------

    [Fact]
    public void Ctor_DefaultMaxVisibleRowsIsSeven()
    {
        Assert.Equal(7, new UixSlotGridLayout(10, 4).MaxVisibleRows);
    }

    [Theory]
    [InlineData(-5, 0, 0, 0, 1, 1)]
    [InlineData(10, -3, -1, 10, 1, 1)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, 0, 1, 1)]
    [InlineData(12, 6, 3, 12, 6, 3)]
    public void Ctor_SanitisesInputs(int slots, int cols, int maxRows, int expSlots, int expCols, int expMaxRows)
    {
        var layout = new UixSlotGridLayout(slots, cols, maxRows);
        Assert.Equal(expSlots, layout.SlotCount);
        Assert.Equal(expCols, layout.Columns);
        Assert.Equal(expMaxRows, layout.MaxVisibleRows);
    }

    [Fact]
    public void Default_ReadsAsOneColumnOneRowCapNoSlots()
    {
        UixSlotGridLayout layout = default;
        Assert.Equal(0, layout.SlotCount);
        Assert.Equal(1, layout.Columns);
        Assert.Equal(1, layout.MaxVisibleRows);
        Assert.Equal(0, layout.Rows);
        Assert.Equal(0, layout.VisibleRows);
        Assert.False(layout.IsScrollable);
        Assert.Equal(51.0, layout.Width);
        Assert.Equal(0.0, layout.MaxScroll);
    }

    // ---------- Rows / sizes ----------

    [Theory]
    //          slots cols max rows visible scrollable
    [InlineData(0, 4, 7, 0, 0, false)]
    [InlineData(1, 4, 7, 1, 1, false)]
    [InlineData(4, 4, 7, 1, 1, false)]
    [InlineData(5, 4, 7, 2, 2, false)]     // partial last row still counts
    [InlineData(16, 4, 7, 4, 4, false)]
    [InlineData(28, 4, 7, 7, 7, false)]    // exactly at the cap
    [InlineData(29, 4, 7, 8, 7, true)]     // one slot over the cap
    [InlineData(36, 4, 7, 9, 7, true)]
    [InlineData(10, 1, 1, 10, 1, true)]
    [InlineData(10, 20, 7, 1, 1, false)]   // more columns than slots
    public void Rows_VisibleRows_IsScrollable(int slots, int cols, int max, int rows, int visible, bool scrollable)
    {
        var layout = new UixSlotGridLayout(slots, cols, max);
        Assert.Equal(rows, layout.Rows);
        Assert.Equal(visible, layout.VisibleRows);
        Assert.Equal(scrollable, layout.IsScrollable);
    }

    [Fact]
    public void Sizes_UsePitchIncludingTrailingPadding()
    {
        Assert.Equal(204.0, Tall.Width);
        Assert.Equal(459.0, Tall.ContentHeight);
        Assert.Equal(357.0, Tall.VisibleHeight);

        var small = new UixSlotGridLayout(16, 4);
        Assert.Equal(204.0, small.Width);
        Assert.Equal(204.0, small.ContentHeight);
        Assert.Equal(204.0, small.VisibleHeight);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 16)]
    [InlineData(4, 29)]
    [InlineData(4, 36)]
    [InlineData(6, 96)]
    [InlineData(8, 200)]
    [InlineData(10, 71)]
    public void VanillaParity_WidthAndScrollRange(int cols, int slots)
    {
        var layout = new UixSlotGridLayout(slots, cols);
        int rows = (slots + cols - 1) / cols;

        Assert.Equal(cols * 51.0, layout.Width);
        // Vanilla: SetHeights(visible = 7 rows * 51, total = rows * 51 + 3) -> range = total - visible.
        double expected = rows > 7 ? rows * 51.0 + 3.0 - 7 * 51.0 : 0.0;
        Assert.Equal(expected, layout.MaxScroll);
    }

    [Fact]
    public void MaxScroll_ZeroWhenNotScrollable_EvenThoughPaddingWouldExceed()
    {
        // 28 slots / 4 cols = 7 rows: ContentHeight + 3 > VisibleHeight but nothing is hidden.
        var layout = new UixSlotGridLayout(28, 4);
        Assert.False(layout.IsScrollable);
        Assert.Equal(0.0, layout.MaxScroll);
    }

    [Fact]
    public void MaxScroll_CustomRowCap()
    {
        var layout = new UixSlotGridLayout(10, -3, -1); // 10 rows, 1 visible
        Assert.Equal(10 * 51.0 + 3.0 - 51.0, layout.MaxScroll);
    }

    // ---------- ClampScroll ----------

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(50.0, 50.0)]
    [InlineData(105.0, 105.0)]
    [InlineData(200.0, 105.0)]
    [InlineData(-10.0, 0.0)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(double.PositiveInfinity, 105.0)]
    [InlineData(double.NegativeInfinity, 0.0)]
    public void ClampScroll_Scrollable(double offset, double expected)
    {
        Assert.Equal(105.0, Tall.MaxScroll);
        Assert.Equal(expected, Tall.ClampScroll(offset));
    }

    [Theory]
    [InlineData(50.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void ClampScroll_NotScrollable_AlwaysZero(double offset)
    {
        Assert.Equal(0.0, new UixSlotGridLayout(16, 4).ClampScroll(offset));
    }

    // ---------- Index maths ----------

    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(3, 0, 3, true)]
    [InlineData(5, 1, 1, true)]
    [InlineData(35, 8, 3, true)]
    [InlineData(36, -1, -1, false)]
    [InlineData(-1, -1, -1, false)]
    [InlineData(int.MaxValue, -1, -1, false)]
    public void RowOf_ColumnOf_IsValidIndex(int index, int row, int col, bool valid)
    {
        Assert.Equal(row, Tall.RowOf(index));
        Assert.Equal(col, Tall.ColumnOf(index));
        Assert.Equal(valid, Tall.IsValidIndex(index));
    }

    [Fact]
    public void IsValidIndex_EmptyGrid_NothingValid()
    {
        var empty = new UixSlotGridLayout(0, 4);
        Assert.False(empty.IsValidIndex(0));
        Assert.Equal(-1, empty.RowOf(0));
        Assert.Equal(-1, empty.ColumnOf(0));
    }

    [Theory]
    [InlineData(0, 0.0, 0.0)]
    [InlineData(1, 51.0, 0.0)]
    [InlineData(3, 153.0, 0.0)]
    [InlineData(4, 0.0, 51.0)]
    [InlineData(5, 51.0, 51.0)]
    [InlineData(35, 153.0, 408.0)]
    public void SlotOrigin_ColumnAndRowTimesPitch(int index, double x, double y)
    {
        Assert.Equal((x, y), Tall.SlotOrigin(index));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(36)]
    public void SlotOrigin_InvalidIndexThrows(int index)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => Tall.SlotOrigin(index));
        Assert.Equal("index", ex.ParamName);
    }

    [Fact]
    public void SlotOrigin_EmptyGridThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UixSlotGridLayout(0, 4).SlotOrigin(0));
    }

    [Fact]
    public void SlotRect_ScaledAndOffsetByOrigin()
    {
        Assert.Equal(new UixRect(112f, 122f, 96f, 96f), Tall.SlotRect(5, 10f, 20f, 2f));
    }

    [Fact]
    public void SlotRect_UnitScaleAtOrigin_MatchesSlotOrigin()
    {
        Assert.Equal(new UixRect(153f, 408f, 48f, 48f), Tall.SlotRect(35, 0f, 0f, 1f));
    }

    [Fact]
    public void SlotRect_ScrollShiftsUpByScrollTimesScale()
    {
        Assert.Equal(new UixRect(112f, 102f, 96f, 96f), Tall.SlotRect(5, 10f, 20f, 2f, scroll: 10.0));
        // Scrolled past: negative y is allowed (the caller clips).
        Assert.Equal(new UixRect(0f, -105f, 48f, 48f), Tall.SlotRect(0, 0f, 0f, 1f, scroll: 105.0));
    }

    [Fact]
    public void SlotRect_InvalidIndexThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tall.SlotRect(36, 0f, 0f, 1f));
    }

    // ---------- HitTest ----------

    [Theory]
    [InlineData(0.0, 0.0, 0)]          // top-left inclusive
    [InlineData(47.9, 47.9, 0)]
    [InlineData(48.0, 0.0, -1)]        // right edge exclusive / horizontal gap
    [InlineData(50.9, 10.0, -1)]
    [InlineData(51.0, 0.0, 1)]
    [InlineData(10.0, 48.0, -1)]       // vertical gap
    [InlineData(10.0, 50.9, -1)]
    [InlineData(0.0, 51.0, 4)]
    [InlineData(199.0, 10.0, 3)]       // last column
    [InlineData(201.0, 10.0, -1)]      // trailing padding of the last column
    [InlineData(204.0, 0.0, -1)]       // beyond columns
    [InlineData(51.0, 102.0, 9)]       // last slot of the partial row
    [InlineData(102.0, 102.0, -1)]     // past the last slot of the partial row
    [InlineData(153.0, 102.0, -1)]
    [InlineData(0.0, 153.0, -1)]       // beyond rows
    [InlineData(-0.1, 0.0, -1)]
    [InlineData(0.0, -0.1, -1)]
    [InlineData(double.NaN, 0.0, -1)]
    [InlineData(0.0, double.NaN, -1)]
    [InlineData(double.PositiveInfinity, 0.0, -1)]
    public void HitTest(double x, double y, int expected)
    {
        Assert.Equal(expected, Partial.HitTest(x, y));
    }

    [Fact]
    public void HitTest_EverySlotCentreMapsBack()
    {
        for (int i = 0; i < Tall.SlotCount; i++)
        {
            (double x, double y) = Tall.SlotOrigin(i);
            Assert.Equal(i, Tall.HitTest(x + 24.0, y + 24.0));
        }
    }

    [Fact]
    public void HitTest_EmptyGrid()
    {
        Assert.Equal(-1, new UixSlotGridLayout(0, 4).HitTest(10.0, 10.0));
    }

    // ---------- Visible row range ----------

    [Theory]
    [InlineData(0.0, 0, 6)]
    [InlineData(47.0, 0, 7)]       // row 0 still partly visible; row 7 starts at 357 < 404
    [InlineData(48.0, 1, 7)]       // row 0 only touches the top edge
    [InlineData(51.0, 1, 7)]       // row 8 (top 408) only touches the bottom edge
    [InlineData(52.0, 1, 8)]
    [InlineData(105.0, 2, 8)]      // max scroll
    [InlineData(1000.0, 2, 8)]     // clamped to max
    [InlineData(-5.0, 0, 6)]       // clamped to 0
    [InlineData(double.NaN, 0, 6)]
    public void VisibleRowRange_Scrollable(double scroll, int first, int last)
    {
        Assert.Equal(first, Tall.FirstVisibleRow(scroll));
        Assert.Equal(last, Tall.LastVisibleRow(scroll));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(80.0)]
    public void VisibleRowRange_NotScrollable_AllRows(double scroll)
    {
        var layout = new UixSlotGridLayout(16, 4);
        Assert.Equal(0, layout.FirstVisibleRow(scroll));
        Assert.Equal(3, layout.LastVisibleRow(scroll));
    }

    [Fact]
    public void VisibleRowRange_PartialLastRow()
    {
        Assert.Equal(0, Partial.FirstVisibleRow(0.0));
        Assert.Equal(2, Partial.LastVisibleRow(0.0));
    }

    [Fact]
    public void VisibleRowRange_EmptyGrid_IsEmpty()
    {
        var empty = new UixSlotGridLayout(0, 4);
        Assert.Equal(0, empty.FirstVisibleRow(0.0));
        Assert.Equal(-1, empty.LastVisibleRow(0.0));
    }

    // ---------- Equality / ToString ----------

    [Fact]
    public void Equality_ComparesSanitisedValues()
    {
        Assert.True(new UixSlotGridLayout(36, 4) == new UixSlotGridLayout(36, 4, 7));
        Assert.True(new UixSlotGridLayout(-1, 0, 0) == new UixSlotGridLayout(0, 1, 1));
        Assert.True(default(UixSlotGridLayout) == new UixSlotGridLayout(0, 1, 1));
        Assert.Equal(new UixSlotGridLayout(0, 1, 1).GetHashCode(), default(UixSlotGridLayout).GetHashCode());
        Assert.Equal(new UixSlotGridLayout(36, 4).GetHashCode(), new UixSlotGridLayout(36, 4, 7).GetHashCode());
    }

    [Theory]
    [InlineData(35, 4, 7)]
    [InlineData(36, 3, 7)]
    [InlineData(36, 4, 6)]
    public void Equality_DifferentValues(int slots, int cols, int max)
    {
        var other = new UixSlotGridLayout(slots, cols, max);
        Assert.True(Tall != other);
        Assert.False(Tall == other);
        Assert.False(Tall.Equals(other));
    }

    [Fact]
    public void Equals_Object()
    {
        Assert.True(Tall.Equals((object)new UixSlotGridLayout(36, 4)));
        Assert.False(Tall.Equals((object?)null));
        Assert.False(Tall.Equals("UixSlotGridLayout"));
    }

    [Fact]
    public void ToString_ShowsSlotsColumnsAndRows()
    {
        Assert.Equal("UixSlotGridLayout(36 slots, 4 cols, 7/9 rows)", Tall.ToString());
    }

    // ---------- FirstVisibleIndex ----------

    [Theory]
    //          gridTop clipTop  pitch slot  cols count  expected
    [InlineData(0.0,    510.0,   51.0, 48.0, 15,  4000,  150)] // rows 0..9 above the clip
    [InlineData(0.0,    507.0,   51.0, 48.0, 15,  4000,  135)] // row 9 bottom == clip top: still visible
    [InlineData(0.0,    508.0,   51.0, 48.0, 15,  4000,  150)]
    [InlineData(0.0,    51000.0, 51.0, 48.0, 15,  100,   100)] // scrolled beyond the end: count
    [InlineData(0.0,    0.0,     51.0, 48.0, 15,  4000,  0)]   // scroll 0
    [InlineData(100.0,  100.0,   51.0, 48.0, 15,  4000,  0)]   // gridTop == clipTop
    [InlineData(200.0,  100.0,   51.0, 48.0, 15,  4000,  0)]   // grid below the clip top
    [InlineData(0.0,    40.0,    51.0, 48.0, 15,  4000,  0)]   // less than one slot above
    [InlineData(0.0,    48.0,    51.0, 48.0, 15,  4000,  0)]   // row 0 bottom == clip top
    [InlineData(0.0,    49.0,    51.0, 48.0, 15,  4000,  15)]
    [InlineData(0.0,    150.0,   51.0, 48.0, 4,   10,    8)]   // partial last row: first index of row 2
    [InlineData(0.0,    510.0,   51.0, 48.0, 0,   4000,  0)]   // cols 0
    [InlineData(0.0,    510.0,   0.0,  48.0, 15,  4000,  0)]   // pitch 0
    [InlineData(0.0,    510.0,   -51.0, 48.0, 15, 4000,  0)]
    [InlineData(0.0,    510.0,   51.0, 48.0, 15,  0,     0)]   // count 0
    [InlineData(0.0,    510.0,   51.0, 48.0, 15,  -5,    0)]
    [InlineData(double.NaN, 510.0, 51.0, 48.0, 15, 4000, 0)]
    [InlineData(0.0,    double.NaN, 51.0, 48.0, 15, 4000, 0)]
    [InlineData(0.0,    510.0,   double.NaN, 48.0, 15, 4000, 0)]
    [InlineData(0.0,    510.0,   51.0, double.NaN, 15, 4000, 0)]
    [InlineData(0.0,    double.PositiveInfinity, 51.0, 48.0, 15, 4000, 0)]
    public void FirstVisibleIndex(double gridTop, double clipTop, double pitch, double slotSize, int columns, int count, int expected)
        => Assert.Equal(expected, UixSlotGridLayout.FirstVisibleIndex(gridTop, clipTop, pitch, slotSize, columns, count));

    [Fact]
    public void FirstVisibleIndex_TranslationInvariant_AndAlwaysRowStart()
    {
        for (double clip = 0; clip < 1200; clip += 7.5)
        {
            int a = UixSlotGridLayout.FirstVisibleIndex(0, clip, 51, 48, 15, 4000);
            Assert.Equal(a, UixSlotGridLayout.FirstVisibleIndex(-300, clip - 300, 51, 48, 15, 4000));
            Assert.Equal(0, a % 15);
            int row = a / 15;
            Assert.True(row * 51 + 48 >= clip, $"row {row} visible at clip {clip}");
            Assert.True(row == 0 || (row - 1) * 51 + 48 < clip, $"row {row - 1} hidden at clip {clip}");
        }
    }
}
