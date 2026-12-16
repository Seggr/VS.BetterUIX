using System;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixSkillItemGridLayoutTests
{
    /// <summary>The handover reference grid: 3 columns x 2 rows (153 x 102).</summary>
    private static readonly UixSkillItemGridLayout ThreeByTwo = new(3, 2);

    /// <summary>
    /// Vanilla <c>GuiElementSkillItemGrid.RenderInteractiveElements</c> hover test, verbatim: per cell
    /// num7 = (i % cols) * (scaled(48) + scaled(3)), hit when x &gt;= num7 &amp;&amp; x &lt; num7 + scaled(48) + scaled(3)
    /// (same for y). Returns the first hit cell (vanilla would raise OnSlotOver for each hit), -1 for none.
    /// </summary>
    private static int VanillaHover(int cols, int rows, int x, int y, float guiScale)
    {
        double pad = 3.0 * (double)guiScale;
        double w = 48.0 * (double)guiScale;
        double h = 48.0 * (double)guiScale;
        for (int i = 0; i < rows * cols; i++)
        {
            int row = i / cols;
            double cx = (double)(i % cols) * (w + pad);
            double cy = (double)row * (h + pad);
            if (x >= cx && y >= cy && x < cx + w + pad && y < cy + h + pad)
            {
                return i;
            }
        }
        return -1;
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(48.0, UixSkillItemGridLayout.SlotSize);
        Assert.Equal(3.0, UixSkillItemGridLayout.SlotPadding);
        Assert.Equal(51.0, UixSkillItemGridLayout.Pitch);
        Assert.Equal(4096, UixSkillItemGridLayout.MaxCount);
    }

    [Fact]
    public void Pitch_IsSlotSizePlusPadding()
    {
        Assert.Equal(UixSkillItemGridLayout.SlotSize + UixSkillItemGridLayout.SlotPadding, UixSkillItemGridLayout.Pitch);
    }

    // ---------- Construction / sanitising ----------

    [Theory]
    [InlineData(3, 2, 3, 2)]
    [InlineData(0, 1, 0, 1)]
    [InlineData(-1, -5, 0, 0)]
    [InlineData(int.MinValue, int.MinValue, 0, 0)]
    [InlineData(int.MaxValue, int.MaxValue, 4096, 4096)]
    [InlineData(4096, 4097, 4096, 4096)]
    [InlineData(7, 1, 7, 1)]
    public void Ctor_ClampsColumnsAndRows(int cols, int rows, int expectedCols, int expectedRows)
    {
        var l = new UixSkillItemGridLayout(cols, rows);
        Assert.Equal(expectedCols, l.Columns);
        Assert.Equal(expectedRows, l.Rows);
    }

    [Fact]
    public void Default_IsEmptyGrid()
    {
        UixSkillItemGridLayout l = default;
        Assert.Equal(0, l.CellCount);
        Assert.Equal(0.0, l.Width);
        Assert.Equal(0.0, l.Height);
        Assert.Equal(-1, l.HoverIndex(0, 0));
        Assert.False(l.IsValidIndex(0));
    }

    // ---------- Size ----------

    [Fact]
    public void ThreeByTwo_ExactNumbers()
    {
        Assert.Equal(6, ThreeByTwo.CellCount);
        Assert.Equal(153.0, ThreeByTwo.Width);
        Assert.Equal(102.0, ThreeByTwo.Height);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public void ZeroColumnsOrRows_NoCells(int cols, int rows)
    {
        var l = new UixSkillItemGridLayout(cols, rows);
        Assert.Equal(0, l.CellCount);
        Assert.Equal(cols * 51.0, l.Width);
        Assert.Equal(rows * 51.0, l.Height);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(7, 3)]
    [InlineData(12, 5)]
    public void Size_MatchesVanillaComposeBounds(int cols, int rows)
    {
        // Vanilla ctor: fixedWidth = columns * (unscaledSlotPadding + unscaledSlotSize), same for height.
        var l = new UixSkillItemGridLayout(cols, rows);
        Assert.Equal(cols * (3.0 + 48.0), l.Width);
        Assert.Equal(rows * (3.0 + 48.0), l.Height);
        Assert.Equal(cols * rows, l.CellCount);
    }

    [Fact]
    public void MaxCount_CellCountDoesNotOverflow()
    {
        var l = new UixSkillItemGridLayout(int.MaxValue, int.MaxValue);
        Assert.Equal(4096 * 4096, l.CellCount);
        Assert.True(l.CellCount > 0);
        Assert.Equal(4096 * 51.0, l.Width);
        Assert.Equal(4096 * 51.0, l.Height);
        Assert.True(l.IsValidIndex(l.CellCount - 1));
        Assert.Equal((4095 * 51.0, 4095 * 51.0), l.CellOrigin(l.CellCount - 1));
    }

    // ---------- IsValidIndex / CellOrigin ----------

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(int.MaxValue, false)]
    public void IsValidIndex_ThreeByTwo(int index, bool expected)
    {
        Assert.Equal(expected, ThreeByTwo.IsValidIndex(index));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 51, 0)]
    [InlineData(2, 102, 0)]
    [InlineData(3, 0, 51)]
    [InlineData(4, 51, 51)]
    [InlineData(5, 102, 51)]
    public void CellOrigin_ThreeByTwo_ExactNumbers(int index, double x, double y)
    {
        Assert.Equal((x, y), ThreeByTwo.CellOrigin(index));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    [InlineData(int.MaxValue)]
    public void CellOrigin_OutOfRange_Throws(int index)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThreeByTwo.CellOrigin(index));
    }

    [Fact]
    public void CellOrigin_EmptyGrid_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UixSkillItemGridLayout(0, 3).CellOrigin(0));
    }

    [Fact]
    public void CellOrigin_MatchesVanillaRenderOffsets()
    {
        // Vanilla: num7 = (i % cols) * (slot + pad), num8 = (i / cols) * (slot + pad).
        var l = new UixSkillItemGridLayout(7, 3);
        for (int i = 0; i < l.CellCount; i++)
        {
            Assert.Equal(((i % 7) * 51.0, (i / 7) * 51.0), l.CellOrigin(i));
        }
    }

    [Fact]
    public void CellOrigin_HoverIndexRoundTrips()
    {
        var l = new UixSkillItemGridLayout(7, 3);
        for (int i = 0; i < l.CellCount; i++)
        {
            (double x, double y) = l.CellOrigin(i);
            Assert.Equal(i, l.HoverIndex(x, y));
            Assert.Equal(i, l.HoverIndex(x + 50.999, y + 50.999));
        }
    }

    // ---------- HoverIndex ----------

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(49, 10, 0)]      // padding counts
    [InlineData(50.999, 50.999, 0)]
    [InlineData(51, 0, 1)]       // left edge inclusive
    [InlineData(101.9, 0, 1)]
    [InlineData(102, 0, 2)]
    [InlineData(0, 51, 3)]       // top edge inclusive
    [InlineData(152.9, 101.9, 5)]
    [InlineData(153, 0, -1)]     // right edge exclusive
    [InlineData(0, 102, -1)]     // bottom edge exclusive
    [InlineData(-0.001, 0, -1)]
    [InlineData(0, -0.001, -1)]
    [InlineData(-1, -1, -1)]
    [InlineData(1e9, 0, -1)]
    public void HoverIndex_ThreeByTwo_Scale1(double x, double y, int expected)
    {
        Assert.Equal(expected, ThreeByTwo.HoverIndex(x, y));
    }

    [Theory]
    [InlineData(102, 0, 1)]
    [InlineData(101, 0, 0)]
    [InlineData(101.99, 101.99, 0)]
    [InlineData(102, 102, 4)]
    [InlineData(305.9, 203.9, 5)]
    [InlineData(306, 0, -1)]
    [InlineData(0, 204, -1)]
    public void HoverIndex_Scale2(double x, double y, int expected)
    {
        Assert.Equal(expected, ThreeByTwo.HoverIndex(x, y, 2.0));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void HoverIndex_InvalidScale_TreatedAsOne(double scale)
    {
        Assert.Equal(1, ThreeByTwo.HoverIndex(51, 0, scale));
        Assert.Equal(0, ThreeByTwo.HoverIndex(50, 0, scale));
        Assert.Equal(-1, ThreeByTwo.HoverIndex(153, 0, scale));
    }

    [Theory]
    [InlineData(double.NaN, 0)]
    [InlineData(0, double.NaN)]
    [InlineData(double.NaN, double.NaN)]
    [InlineData(double.PositiveInfinity, 0)]
    [InlineData(0, double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity, 0)]
    [InlineData(0, double.NegativeInfinity)]
    [InlineData(double.MaxValue, double.MaxValue)]
    public void HoverIndex_NonFiniteCoordinates_Outside(double x, double y)
    {
        Assert.Equal(-1, ThreeByTwo.HoverIndex(x, y));
        Assert.Equal(-1, ThreeByTwo.HoverIndex(x, y, 2.0));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public void HoverIndex_ZeroColumnsOrRows_AlwaysOutside(int cols, int rows)
    {
        var l = new UixSkillItemGridLayout(cols, rows);
        Assert.Equal(-1, l.HoverIndex(0, 0));
        Assert.Equal(-1, l.HoverIndex(10, 10, 2.0));
    }

    [Fact]
    public void HoverIndex_MaxGrid_LastCellAndBeyond()
    {
        var l = new UixSkillItemGridLayout(int.MaxValue, int.MaxValue);
        double edge = 4096 * 51.0;
        Assert.Equal(l.CellCount - 1, l.HoverIndex(edge - 0.5, edge - 0.5));
        Assert.Equal(-1, l.HoverIndex(edge, 0));
        Assert.Equal(-1, l.HoverIndex(0, edge));
    }

    [Fact]
    public void HoverIndex_ResultIsAlwaysValidOrMinusOne()
    {
        var l = new UixSkillItemGridLayout(4, 3);
        for (double y = -10; y < l.Height + 10; y += 3.7)
        {
            for (double x = -10; x < l.Width + 10; x += 3.7)
            {
                int i = l.HoverIndex(x, y);
                Assert.True(i == -1 || l.IsValidIndex(i), $"({x}, {y}) -> {i}");
            }
        }
    }

    // ---------- Vanilla parity (integer mouse pixels, float GUI scale like RuntimeEnv.GUIScale) ----------

    public static TheoryData<int, int, float> ParityCases()
    {
        var data = new TheoryData<int, int, float>();
        float[] scales = { 0.5f, 0.75f, 0.875f, 1f, 1.125f, 1.25f, 1.375f, 1.5f, 1.625f, 1.75f, 1.875f, 2f, 2.25f, 2.5f, 3f, 1.1f, 1.2f, 1.3f, 1.4f, 1.6f, 1.7f, 1.8f, 1.9f };
        foreach (float s in scales)
        {
            data.Add(3, 2, s);   // reference grid
            data.Add(7, 3, s);   // recipe selector (7 columns, several rows)
            data.Add(12, 1, s);  // a long tool mode line
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(ParityCases))]
    public void HoverIndex_MatchesVanillaHoverTest_EveryPixel(int cols, int rows, float guiScale)
    {
        var l = new UixSkillItemGridLayout(cols, rows);
        int maxX = (int)Math.Ceiling(l.Width * guiScale) + 3;
        int maxY = (int)Math.Ceiling(l.Height * guiScale) + 3;
        for (int y = -3; y <= maxY; y++)
        {
            for (int x = -3; x <= maxX; x++)
            {
                int vanilla = VanillaHover(cols, rows, x, y, guiScale);
                int ours = l.HoverIndex(x, y, guiScale);
                Assert.True(vanilla == ours, $"scale {guiScale}: pixel ({x}, {y}) vanilla {vanilla}, ours {ours}");
            }
        }
    }

    // ---------- RowsInView (scrolling viewport, e.g. the recipe selector) ----------

    /// <summary>3 columns x 10 rows (pitch 51, height 510).</summary>
    private static readonly UixSkillItemGridLayout TenRows = new(3, 10);

    [Theory]
    [InlineData(0.0, 303.0, 0, 6)]     // the recipe selector's clip at scroll 0
    [InlineData(25.0, 303.0, 0, 7)]    // row 6 peeks in
    [InlineData(51.0, 51.0, 1, 2)]     // exactly one pitch square
    [InlineData(50.9, 51.0, 0, 2)]
    [InlineData(-10.0, 60.0, 0, 1)]    // partly above the grid: clamped
    [InlineData(459.0, 100.0, 9, 10)]  // partly below the grid: clamped
    [InlineData(0.0, 510.0, 0, 10)]    // the whole grid
    [InlineData(0.0, double.PositiveInfinity, 0, 10)]
    public void RowsInView_Scale1(double top, double height, int first, int end)
    {
        Assert.Equal((first, end), TenRows.RowsInView(top, height));
    }

    [Theory]
    [InlineData(-100.0, 50.0)]                   // entirely above
    [InlineData(510.0, 50.0)]                    // entirely below
    [InlineData(1000.0, 50.0)]
    [InlineData(0.0, 0.0)]                       // empty viewport
    [InlineData(0.0, -5.0)]
    [InlineData(double.NaN, 100.0)]
    [InlineData(0.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 10.0)]
    [InlineData(double.NegativeInfinity, 10.0)]
    [InlineData(0.0, double.NegativeInfinity)]
    public void RowsInView_EmptyOrOutside_ZeroZero(double top, double height)
    {
        Assert.Equal((0, 0), TenRows.RowsInView(top, height));
    }

    [Fact]
    public void RowsInView_EmptyGrid_ZeroZero()
    {
        Assert.Equal((0, 0), new UixSkillItemGridLayout(3, 0).RowsInView(0, 100));
        Assert.Equal((0, 0), default(UixSkillItemGridLayout).RowsInView(0, 100));
    }

    [Fact]
    public void RowsInView_Scale2_PitchScaled()
    {
        Assert.Equal((1, 3), TenRows.RowsInView(102, 204, 2.0));
        Assert.Equal((0, 6), TenRows.RowsInView(0, 606, 2.0));
        Assert.Equal((0, 2), TenRows.RowsInView(0, 103, 2.0));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RowsInView_InvalidScale_TreatedAsOne(double scale)
    {
        Assert.Equal(TenRows.RowsInView(51, 51), TenRows.RowsInView(51, 51, scale));
        Assert.Equal(TenRows.RowsInView(25, 303), TenRows.RowsInView(25, 303, scale));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void RowsInView_MatchesBruteForcePitchSquareOverlap(double scale)
    {
        // A row counts when its whole pitch square [r * p, (r + 1) * p) overlaps the viewport (top, top + height).
        double p = UixSkillItemGridLayout.Pitch * scale;
        foreach (double height in new[] { 1.0, 50.0, 51.0, 303.0, 600.0 })
        {
            for (double top = -60.0 * scale; top <= 560.0 * scale; top += 3.25)
            {
                int first = -1;
                int last = -1;
                for (int r = 0; r < TenRows.Rows; r++)
                {
                    if ((r + 1) * p > top && r * p < top + height)
                    {
                        if (first < 0)
                        {
                            first = r;
                        }
                        last = r;
                    }
                }
                (int, int) expected = first < 0 ? (0, 0) : (first, last + 1);
                Assert.True(expected == TenRows.RowsInView(top, height, scale),
                    $"scale {scale}, top {top}, height {height}: expected {expected}, got {TenRows.RowsInView(top, height, scale)}");
            }
        }
    }
}
