using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixTableSortTests
{
    private static UixTableCell T(string s) => UixTableCell.Of(s);

    private static UixTableCell N(double v) => UixTableCell.Number(v);

    private static IReadOnlyList<IReadOnlyList<UixTableCell>> Rows(params UixTableCell[][] rows) => rows;

    // ---- Next ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(-1, UixSortDirection.None, 2, 2, UixSortDirection.Ascending)]        // nothing sorted: new column asc
    [InlineData(1, UixSortDirection.Ascending, 2, 2, UixSortDirection.Ascending)]    // other column asc -> new column asc
    [InlineData(1, UixSortDirection.Descending, 2, 2, UixSortDirection.Ascending)]   // other column desc -> new column asc
    [InlineData(2, UixSortDirection.Ascending, 2, 2, UixSortDirection.Descending)]   // asc -> desc
    [InlineData(2, UixSortDirection.Descending, 2, -1, UixSortDirection.None)]       // desc -> unsorted
    [InlineData(2, UixSortDirection.None, 2, 2, UixSortDirection.Ascending)]         // None on same column -> asc
    [InlineData(0, UixSortDirection.Ascending, 0, 0, UixSortDirection.Descending)]
    public void Next_Cycles(int column, UixSortDirection dir, int clicked, int expCol, UixSortDirection expDir)
    {
        Assert.Equal((expCol, expDir), UixTableSort.Next(column, dir, clicked));
    }

    [Fact]
    public void Next_FullCycle_ReturnsToUnsorted()
    {
        (int c, UixSortDirection d) s = (-1, UixSortDirection.None);
        s = UixTableSort.Next(s.c, s.d, 3);
        Assert.Equal((3, UixSortDirection.Ascending), s);
        s = UixTableSort.Next(s.c, s.d, 3);
        Assert.Equal((3, UixSortDirection.Descending), s);
        s = UixTableSort.Next(s.c, s.d, 3);
        Assert.Equal((-1, UixSortDirection.None), s);
        s = UixTableSort.Next(s.c, s.d, 3);
        Assert.Equal((3, UixSortDirection.Ascending), s);
    }

    // ---- Compare ------------------------------------------------------------------------------------

    [Fact]
    public void Compare_Numeric_ByValueNotText()
    {
        Assert.True(UixTableSort.Compare(N(2), N(10)) < 0);
        Assert.True(UixTableSort.Compare(N(10), N(2)) > 0);
        Assert.Equal(0, UixTableSort.Compare(N(5), UixTableCell.Number(5, "five")));
        Assert.True(UixTableSort.Compare(N(-1.5), N(-1)) < 0);
    }

    [Fact]
    public void Compare_Text_CaseInsensitive()
    {
        Assert.Equal(0, UixTableSort.Compare(T("apple"), T("APPLE")));
        Assert.True(UixTableSort.Compare(T("apple"), T("Banana")) < 0);
        Assert.True(UixTableSort.Compare(T("Zeta"), T("alpha")) > 0);
        Assert.True(UixTableSort.Compare(T(""), T("a")) < 0);
    }

    [Fact]
    public void Compare_NumberBeforeText()
    {
        Assert.True(UixTableSort.Compare(N(999), T("a")) < 0);
        Assert.True(UixTableSort.Compare(T("a"), N(999)) > 0);
        Assert.True(UixTableSort.Compare(N(1), UixTableCell.Empty) < 0);
        // A text "2" is text, not a number.
        Assert.True(UixTableSort.Compare(T("2"), N(10)) > 0);
    }

    [Fact]
    public void Compare_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTableSort.Compare(null!, T("a")));
        Assert.Throws<ArgumentNullException>(() => UixTableSort.Compare(T("a"), null!));
    }

    // ---- Order --------------------------------------------------------------------------------------

    [Fact]
    public void Order_NumericAscendingAndDescending()
    {
        var rows = Rows(new[] { N(3) }, new[] { N(1) }, new[] { N(2) });
        Assert.Equal(new[] { 1, 2, 0 }, UixTableSort.Order(rows, 0, UixSortDirection.Ascending));
        Assert.Equal(new[] { 0, 2, 1 }, UixTableSort.Order(rows, 0, UixSortDirection.Descending));
    }

    [Fact]
    public void Order_StableOnTies_Ascending()
    {
        var rows = Rows(new[] { T("b") }, new[] { T("a") }, new[] { T("B") }, new[] { T("A") }, new[] { T("a") });
        Assert.Equal(new[] { 1, 3, 4, 0, 2 }, UixTableSort.Order(rows, 0, UixSortDirection.Ascending));
    }

    [Fact]
    public void Order_StableOnTies_Descending()
    {
        var rows = Rows(new[] { T("b") }, new[] { T("a") }, new[] { T("B") }, new[] { T("A") }, new[] { T("a") });
        Assert.Equal(new[] { 0, 2, 1, 3, 4 }, UixTableSort.Order(rows, 0, UixSortDirection.Descending));
    }

    [Fact]
    public void Order_AllEqual_KeepsDataOrderBothWays()
    {
        var rows = Rows(new[] { N(1) }, new[] { N(1) }, new[] { N(1) }, new[] { N(1) });
        Assert.Equal(new[] { 0, 1, 2, 3 }, UixTableSort.Order(rows, 0, UixSortDirection.Ascending));
        Assert.Equal(new[] { 0, 1, 2, 3 }, UixTableSort.Order(rows, 0, UixSortDirection.Descending));
    }

    [Fact]
    public void Order_SortsBySelectedColumn()
    {
        var rows = Rows(
            new[] { T("x"), N(30) },
            new[] { T("y"), N(10) },
            new[] { T("z"), N(20) });
        Assert.Equal(new[] { 1, 2, 0 }, UixTableSort.Order(rows, 1, UixSortDirection.Ascending));
        Assert.Equal(new[] { 0, 1, 2 }, UixTableSort.Order(rows, 0, UixSortDirection.Ascending));
    }

    [Fact]
    public void Order_MixedNumbersAndText_NumbersFirstAscending_LastDescending()
    {
        var rows = Rows(new[] { T("beta") }, new[] { N(5) }, new[] { T("alpha") }, new[] { N(1) });
        Assert.Equal(new[] { 3, 1, 2, 0 }, UixTableSort.Order(rows, 0, UixSortDirection.Ascending));
        Assert.Equal(new[] { 0, 2, 1, 3 }, UixTableSort.Order(rows, 0, UixSortDirection.Descending));
    }

    [Theory]
    [InlineData(0, UixSortDirection.None)]
    [InlineData(-1, UixSortDirection.Ascending)]
    [InlineData(-5, UixSortDirection.Descending)]
    public void Order_UnsortedOrNegativeColumn_IsIdentity(int column, UixSortDirection dir)
    {
        var rows = Rows(new[] { N(3) }, new[] { N(1) }, new[] { N(2) });
        Assert.Equal(new[] { 0, 1, 2 }, UixTableSort.Order(rows, column, dir));
    }

    [Fact]
    public void Order_ColumnBeyondEveryRow_IsIdentity()
    {
        var rows = Rows(new[] { N(3) }, new[] { N(1) }, new[] { N(2) });
        Assert.Equal(new[] { 0, 1, 2 }, UixTableSort.Order(rows, 7, UixSortDirection.Ascending));
        Assert.Equal(new[] { 0, 1, 2 }, UixTableSort.Order(rows, 7, UixSortDirection.Descending));
    }

    [Fact]
    public void Order_ShortRows_SortAsEmptyText()
    {
        var rows = Rows(new[] { T("a"), N(2) }, new[] { T("b") }, new[] { T("c"), N(1) });
        // Missing cells are Empty (text, no sort value): after the numbers ascending, before them descending.
        Assert.Equal(new[] { 2, 0, 1 }, UixTableSort.Order(rows, 1, UixSortDirection.Ascending));
        Assert.Equal(new[] { 1, 0, 2 }, UixTableSort.Order(rows, 1, UixSortDirection.Descending));
    }

    [Fact]
    public void Order_EmptyRows_IsEmpty()
    {
        Assert.Empty(UixTableSort.Order(Array.Empty<IReadOnlyList<UixTableCell>>(), 0, UixSortDirection.Ascending));
    }

    [Fact]
    public void Order_IsPermutation_ForLargerInput()
    {
        var rnd = new Random(1234);
        var rows = Enumerable.Range(0, 60)
            .Select(_ => (IReadOnlyList<UixTableCell>)new[] { N(rnd.Next(0, 10)) })
            .ToArray();
        int[] order = UixTableSort.Order(rows, 0, UixSortDirection.Ascending);
        Assert.Equal(Enumerable.Range(0, 60), order.OrderBy(i => i));
        for (int i = 1; i < order.Length; i++)
        {
            double a = rows[order[i - 1]][0].SortValue!.Value;
            double b = rows[order[i]][0].SortValue!.Value;
            Assert.True(a < b || (a == b && order[i - 1] < order[i]), $"position {i}");
        }
    }

    [Fact]
    public void Order_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTableSort.Order(null!, 0, UixSortDirection.Ascending));
    }
}

public class UixTableLayoutTests
{
    private static UixTableColumn Flex(float flex = 1f, float min = 0f) => new("h", Flex: flex, MinWidth: min);

    private static UixTableColumn Fixed(float width) => new("h", Width: width);

    private static void AssertWidths(float[] expected, float[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], actual[i], 3);
        }
    }

    [Fact]
    public void ColumnWidths_FixedKeptFlexSharesRemainder()
    {
        float[] w = UixTableLayout.ColumnWidths(new[] { Fixed(100f), Flex(1f), Flex(3f) }, 500f);
        AssertWidths(new[] { 100f, 100f, 300f }, w);
    }

    [Fact]
    public void ColumnWidths_EqualFlexSplitEvenly()
    {
        AssertWidths(new[] { 150f, 150f }, UixTableLayout.ColumnWidths(new[] { Flex(), Flex() }, 300f));
    }

    [Fact]
    public void ColumnWidths_MinPinning_RestShareTheRemainder()
    {
        // Equal shares would be 200; the second column needs 300, so the first gets what is left.
        float[] w = UixTableLayout.ColumnWidths(new[] { Flex(1f, 0f), Flex(1f, 300f) }, 400f);
        AssertWidths(new[] { 100f, 300f }, w);
    }

    [Fact]
    public void ColumnWidths_MinPinning_LaterColumnSharesWhatIsLeft_FillsAvailable()
    {
        // Equal shares would be 200 each. Column 0 needs 250 and is pinned there; column 1 (min 120) then
        // has the remaining 150 to itself, which is above its minimum. Expected [250, 150] (fills 400).
        float[] w = UixTableLayout.ColumnWidths(new[] { Flex(1f, 250f), Flex(1f, 120f) }, 400f);
        AssertWidths(new[] { 250f, 150f }, w);
        Assert.Equal(400f, w.Sum(), 3);
    }

    [Fact]
    public void ColumnWidths_MinPinning_Cascades()
    {
        // 600 / 3 = 200 each; column 2 pinned at 350 leaves 250 for the other two (125 each) -> column 1
        // (min 150) pins too, leaving 100 for column 0.
        float[] w = UixTableLayout.ColumnWidths(new[] { Flex(1f, 0f), Flex(1f, 150f), Flex(1f, 350f) }, 600f);
        AssertWidths(new[] { 100f, 150f, 350f }, w);
    }

    [Fact]
    public void ColumnWidths_MinPinning_ThreeColumns_EarlyPinDoesNotWronglyPinLaterColumn()
    {
        // 450 / 3 = 150 each. Column 0 (min 200) pins. Column 1 (min 100) had a 150 share in that pass, so
        // it must not pin; pinning column 0 mid-pass and re-sharing 250 over the stale flex sum of 3 (~83)
        // used to pin it wrongly. Next pass: 250 over two columns = 125 each.
        float[] w = UixTableLayout.ColumnWidths(new[] { Flex(1f, 200f), Flex(1f, 100f), Flex(1f, 0f) }, 450f);
        AssertWidths(new[] { 200f, 125f, 125f }, w);
        Assert.Equal(450f, w.Sum(), 3);
    }

    [Fact]
    public void ColumnWidths_MinPinning_SeveralColumnsPinnedInSamePass()
    {
        // 800 / 4 = 200 each: columns 1 (min 220) and 2 (min 250) both pin in the first pass, leaving 330
        // for columns 0 and 3 (165 each).
        float[] w = UixTableLayout.ColumnWidths(
            new[] { Flex(1f, 0f), Flex(1f, 220f), Flex(1f, 250f), Flex(1f, 0f) }, 800f);
        AssertWidths(new[] { 165f, 220f, 250f, 165f }, w);
        Assert.Equal(800f, w.Sum(), 3);
    }

    [Fact]
    public void ColumnWidths_FlexMinimumsWiderThanAvailable_GiveMinimums()
    {
        float[] w = UixTableLayout.ColumnWidths(new[] { Flex(1f, 300f), Flex(2f, 300f), Flex(1f, 300f) }, 500f);
        AssertWidths(new[] { 300f, 300f, 300f }, w);
    }

    [Fact]
    public void ColumnWidths_AllZeroFlex_GiveMinimums()
    {
        AssertWidths(new[] { 40f, 60f }, UixTableLayout.ColumnWidths(new[] { Flex(0f, 40f), Flex(0f, 60f) }, 300f));
        AssertWidths(new[] { 100f, 0f, 30f },
            UixTableLayout.ColumnWidths(new[] { Fixed(100f), Flex(0f), Flex(0f, 30f) }, 300f));
    }

    [Fact]
    public void ColumnWidths_FixedPlusFlexWithMinPinning()
    {
        // 500 - 100 fixed = 400, 200 each; column 1 (min 250) pins, column 2 gets the remaining 150.
        float[] w = UixTableLayout.ColumnWidths(new[] { Fixed(100f), Flex(1f, 250f), Flex(1f, 0f) }, 500f);
        AssertWidths(new[] { 100f, 250f, 150f }, w);
        Assert.Equal(500f, w.Sum(), 3);
    }

    [Fact]
    public void ColumnWidths_Overflow_GivesMinimums()
    {
        float[] w = UixTableLayout.ColumnWidths(new[] { Fixed(200f), Flex(1f, 150f), Flex(2f, 150f) }, 300f);
        AssertWidths(new[] { 200f, 150f, 150f }, w);
    }

    [Fact]
    public void ColumnWidths_FixedExceedsAvailable_FlexGetsMinimumOrZero()
    {
        AssertWidths(new[] { 300f, 0f }, UixTableLayout.ColumnWidths(new[] { Fixed(300f), Flex() }, 200f));
        AssertWidths(new[] { 300f, 40f }, UixTableLayout.ColumnWidths(new[] { Fixed(300f), Flex(1f, 40f) }, 200f));
    }

    [Fact]
    public void ColumnWidths_ZeroFlex_GetsNothingButItsMinimum()
    {
        AssertWidths(new[] { 0f, 300f }, UixTableLayout.ColumnWidths(new[] { Flex(0f), Flex(1f) }, 300f));
        AssertWidths(new[] { 50f, 250f }, UixTableLayout.ColumnWidths(new[] { Flex(0f, 50f), Flex(1f) }, 300f));
        AssertWidths(new[] { 0f, 0f }, UixTableLayout.ColumnWidths(new[] { Flex(0f), Flex(0f) }, 300f));
        AssertWidths(new[] { 0f, 300f }, UixTableLayout.ColumnWidths(new[] { Flex(-2f), Flex(1f) }, 300f));
    }

    [Fact]
    public void ColumnWidths_NegativeAvailable_TreatedAsZero()
    {
        AssertWidths(new[] { 0f, 30f }, UixTableLayout.ColumnWidths(new[] { Flex(), Flex(1f, 30f) }, -100f));
    }

    [Fact]
    public void ColumnWidths_EmptyAndNull()
    {
        Assert.Empty(UixTableLayout.ColumnWidths(Array.Empty<UixTableColumn>(), 300f));
        Assert.Throws<ArgumentNullException>(() => UixTableLayout.ColumnWidths(null!, 300f));
    }

    [Fact]
    public void Lefts_Cumulative()
    {
        Assert.Equal(new[] { 0f, 10f, 30f }, UixTableLayout.Lefts(new[] { 10f, 20f, 30f }));
        Assert.Empty(UixTableLayout.Lefts(Array.Empty<float>()));
        Assert.Throws<ArgumentNullException>(() => UixTableLayout.Lefts(null!));
    }

    [Theory]
    [InlineData(0f, 0)]
    [InlineData(9.99f, 0)]
    [InlineData(10f, 1)]
    [InlineData(29.99f, 1)]
    [InlineData(30f, 2)]
    [InlineData(59.99f, 2)]
    [InlineData(60f, -1)]
    [InlineData(-0.01f, -1)]
    public void ColumnAt_Edges(float x, int expected)
    {
        Assert.Equal(expected, UixTableLayout.ColumnAt(x, new[] { 10f, 20f, 30f }));
    }

    [Fact]
    public void ColumnAt_SkipsZeroWidthColumns()
    {
        Assert.Equal(2, UixTableLayout.ColumnAt(10f, new[] { 10f, 0f, 20f }));
        Assert.Equal(-1, UixTableLayout.ColumnAt(0f, Array.Empty<float>()));
    }

    [Theory]
    [InlineData(-1f, -1)]
    [InlineData(0f, -1)]
    [InlineData(35.9f, -1)]   // header
    [InlineData(36f, 0)]
    [InlineData(75.9f, 0)]
    [InlineData(76f, 1)]
    [InlineData(235.9f, 4)]
    [InlineData(236f, -1)]    // past the last row
    [InlineData(1000f, -1)]
    public void RowAt(float y, int expected)
    {
        Assert.Equal(expected, UixTableLayout.RowAt(y, 36f, 40f, 5));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-4f)]
    public void RowAt_NonPositiveRowHeight_IsMinusOne(float rowHeight)
    {
        Assert.Equal(-1, UixTableLayout.RowAt(100f, 36f, rowHeight, 5));
    }

    [Fact]
    public void RowAt_NoRows_IsMinusOne()
    {
        Assert.Equal(-1, UixTableLayout.RowAt(40f, 36f, 40f, 0));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(35.9f, true)]
    [InlineData(36f, false)]
    [InlineData(-0.1f, false)]
    public void InHeader(float y, bool expected)
    {
        Assert.Equal(expected, UixTableLayout.InHeader(y, 36f));
    }

    [Fact]
    public void Height_BordersHeaderRows()
    {
        Assert.Equal(158f, UixTableLayout.Height(36f, 40f, 3, 1f));
        Assert.Equal(38f, UixTableLayout.Height(36f, 40f, 0, 1f));
        Assert.Equal(38f, UixTableLayout.Height(36f, 40f, -2, 1f));
        Assert.Equal(36f, UixTableLayout.Height(36f, 40f, 0, 0f));
    }
}

public class UixListLogicTests
{
    private static readonly bool[] All = { true, true, true, true };
    private static readonly bool[] Gappy = { false, true, false, true, false };

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(2, 1, 3)]
    [InlineData(3, 1, 3)]   // stays at the end
    [InlineData(0, -1, 0)]  // stays at the start
    [InlineData(2, -1, 1)]
    public void Step_AllSelectable_NoWrap(int current, int dir, int expected)
    {
        Assert.Equal(expected, UixListLogic.Step(current, dir, All));
    }

    [Theory]
    [InlineData(1, 1, 3)]   // skips disabled 2
    [InlineData(3, -1, 1)]
    [InlineData(3, 1, 3)]   // nothing after: stays
    [InlineData(1, -1, 1)]  // nothing before: stays
    [InlineData(-1, 1, 1)]  // from none: Down to first selectable
    [InlineData(-1, -1, 3)] // from none: Up to last selectable
    [InlineData(5, 1, 1)]   // out of range treated as none
    [InlineData(99, -1, 3)]
    [InlineData(1, 0, 3)]   // direction 0 counts as forwards
    public void Step_SkipsDisabled(int current, int dir, int expected)
    {
        Assert.Equal(expected, UixListLogic.Step(current, dir, Gappy));
    }

    [Theory]
    [InlineData(4, 1, 1)]   // on a disabled row at the end: falls back to the first selectable
    [InlineData(0, -1, 1)]  // on a disabled row at the start
    [InlineData(2, 1, 3)]
    [InlineData(2, -1, 1)]
    public void Step_FromDisabledRow(int current, int dir, int expected)
    {
        Assert.Equal(expected, UixListLogic.Step(current, dir, Gappy));
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(-1, -1)]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    public void Step_NothingSelectable_IsMinusOne(int current, int dir)
    {
        Assert.Equal(-1, UixListLogic.Step(current, dir, new[] { false, false, false }));
    }

    [Fact]
    public void Step_EmptyList_IsMinusOne()
    {
        Assert.Equal(-1, UixListLogic.Step(-1, 1, Array.Empty<bool>()));
        Assert.Equal(-1, UixListLogic.Step(0, -1, Array.Empty<bool>()));
        Assert.Throws<ArgumentNullException>(() => UixListLogic.Step(0, 1, null!));
    }

    [Fact]
    public void Choose_Single_SelectsOnlyIt()
    {
        var sel = new[] { false, true, false };
        Assert.True(UixListLogic.Choose(sel, 2, multiple: false));
        Assert.Equal(new[] { false, false, true }, sel);
    }

    [Fact]
    public void Choose_Single_Reselect_ReturnsFalse()
    {
        var sel = new[] { false, true, false };
        Assert.False(UixListLogic.Choose(sel, 1, multiple: false));
        Assert.Equal(new[] { false, true, false }, sel);
    }

    [Fact]
    public void Choose_Single_AlreadySelectedButOthersToo_ClearsOthersAndReturnsTrue()
    {
        var sel = new[] { true, true, true };
        Assert.True(UixListLogic.Choose(sel, 1, multiple: false));
        Assert.Equal(new[] { false, true, false }, sel);
    }

    [Fact]
    public void Choose_Multiple_Toggles()
    {
        var sel = new[] { true, false, false };
        Assert.True(UixListLogic.Choose(sel, 2, multiple: true));
        Assert.Equal(new[] { true, false, true }, sel);
        Assert.True(UixListLogic.Choose(sel, 0, multiple: true));
        Assert.Equal(new[] { false, false, true }, sel);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(3, false)]
    [InlineData(-1, true)]
    [InlineData(3, true)]
    public void Choose_OutOfRange_ReturnsFalseUnchanged(int index, bool multiple)
    {
        var sel = new[] { true, false, false };
        Assert.False(UixListLogic.Choose(sel, index, multiple));
        Assert.Equal(new[] { true, false, false }, sel);
    }

    [Fact]
    public void Choose_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixListLogic.Choose(null!, 0, false));
    }
}

public class UixGridLayoutTests
{
    [Theory]
    [InlineData(200f, 44f, 4f, 4)]  // (204) / 48 = 4.25
    [InlineData(188f, 44f, 4f, 4)]  // exactly 4: 4*44 + 3*4
    [InlineData(187.9f, 44f, 4f, 3)]
    [InlineData(10f, 44f, 4f, 1)]   // at least one
    [InlineData(0f, 44f, 4f, 1)]
    [InlineData(100f, 0f, 0f, 1)]   // degenerate
    [InlineData(100f, -5f, 2f, 1)]
    public void Columns(float available, float min, float gap, int expected)
    {
        Assert.Equal(expected, UixGridLayout.Columns(available, min, gap));
    }

    [Theory]
    [InlineData(200f, 4, 4f, 47f)]
    [InlineData(100f, 1, 4f, 100f)]
    [InlineData(10f, 4, 4f, 0f)]    // gaps exceed: clamped to 0
    [InlineData(100f, 0, 4f, 0f)]
    [InlineData(100f, -1, 4f, 0f)]
    public void CellSize(float available, int columns, float gap, float expected)
    {
        Assert.Equal(expected, UixGridLayout.CellSize(available, columns, gap), 4);
    }

    [Theory]
    [InlineData(10, 4, 3)]
    [InlineData(8, 4, 2)]
    [InlineData(1, 4, 1)]
    [InlineData(0, 4, 0)]
    [InlineData(-3, 4, 0)]
    [InlineData(5, 0, 0)]
    public void Rows(int count, int columns, int expected)
    {
        Assert.Equal(expected, UixGridLayout.Rows(count, columns));
    }

    [Theory]
    [InlineData(3, 47f, 4f, 149f)]
    [InlineData(1, 47f, 4f, 47f)]
    [InlineData(0, 47f, 4f, 0f)]
    [InlineData(-1, 47f, 4f, 0f)]
    public void Height(int rows, float cell, float gap, float expected)
    {
        Assert.Equal(expected, UixGridLayout.Height(rows, cell, gap), 4);
    }

    // 4 columns of 47 with 4 gaps, 10 items (rows of 4, 4, 2).
    [Theory]
    [InlineData(0f, 0f, 0)]
    [InlineData(46.9f, 46.9f, 0)]
    [InlineData(51f, 0f, 1)]
    [InlineData(153f, 0f, 3)]
    [InlineData(0f, 51f, 4)]
    [InlineData(60f, 110f, 9)]
    public void IndexAt_Cells(float x, float y, int expected)
    {
        Assert.Equal(expected, UixGridLayout.IndexAt(x, y, 4, 47f, 4f, 10));
    }

    [Theory]
    [InlineData(47f, 10f)]    // horizontal gap
    [InlineData(50.9f, 10f)]
    [InlineData(10f, 47f)]    // vertical gap
    [InlineData(10f, 50.9f)]
    [InlineData(110f, 110f)]  // past the last item (row 2, col 2)
    [InlineData(204f, 10f)]   // past the last column
    [InlineData(-1f, 10f)]
    [InlineData(10f, -1f)]
    [InlineData(10f, 500f)]   // below all rows
    public void IndexAt_GapsPastLastAndOutside_AreMinusOne(float x, float y)
    {
        Assert.Equal(-1, UixGridLayout.IndexAt(x, y, 4, 47f, 4f, 10));
    }

    [Fact]
    public void IndexAt_DegenerateGrid_IsMinusOne()
    {
        Assert.Equal(-1, UixGridLayout.IndexAt(1f, 1f, 0, 47f, 4f, 10));
        Assert.Equal(-1, UixGridLayout.IndexAt(1f, 1f, 4, 0f, 4f, 10));
        Assert.Equal(-1, UixGridLayout.IndexAt(1f, 1f, 4, 47f, 4f, 0));
    }

    [Theory]
    [InlineData(5, 1, 0, 6)]
    [InlineData(5, -1, 0, 4)]
    [InlineData(5, 0, 1, 9)]
    [InlineData(5, 0, -1, 1)]
    [InlineData(0, -1, 0, 0)]   // clamp at start
    [InlineData(9, 1, 0, 9)]    // clamp at end
    [InlineData(7, 0, 1, 9)]    // row below is short: clamp to last
    [InlineData(2, 0, -1, 0)]   // above the first row: clamp to 0
    [InlineData(3, 1, 0, 4)]    // dx wraps across rows
    [InlineData(-1, 1, 0, 0)]   // no current: first
    [InlineData(12, 0, 1, 0)]   // out of range: first
    public void Move(int index, int dx, int dy, int expected)
    {
        Assert.Equal(expected, UixGridLayout.Move(index, dx, dy, 4, 10));
    }

    [Fact]
    public void Move_ZeroColumns_TreatsRowAsOneItem()
    {
        Assert.Equal(6, UixGridLayout.Move(5, 0, 1, 0, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Move_Empty_IsMinusOne(int count)
    {
        Assert.Equal(-1, UixGridLayout.Move(0, 1, 0, 4, count));
        Assert.Equal(-1, UixGridLayout.Move(-1, 0, 0, 4, count));
    }
}

public class UixIconNamesTests
{
    [Theory]
    [InlineData(UixIcon.ChevronsUpDown, "chevrons-up-down")]
    [InlineData(UixIcon.XCircle, "x-circle")]
    [InlineData(UixIcon.Check, "check")]
    [InlineData(UixIcon.MousePointer, "mouse-pointer")]
    [InlineData(UixIcon.ExternalLink, "external-link")]
    [InlineData(UixIcon.AlertTriangle, "alert-triangle")]
    [InlineData(UixIcon.AlignCenter, "align-center")]
    [InlineData(UixIcon.PanelTop, "panel-top")]
    [InlineData(UixIcon.Log, "log")]
    public void Name_KebabCase(UixIcon icon, string expected)
    {
        Assert.Equal(expected, UixIconNames.Name(icon));
    }

    [Fact]
    public void Names_AreUniqueLowercase()
    {
        var names = UixIconNames.All.Select(UixIconNames.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.All(names, n => Assert.Equal(n.ToLowerInvariant(), n));
        Assert.All(names, n => Assert.DoesNotContain("--", n));
    }

    [Fact]
    public void All_IsEveryIconInDeclarationOrder()
    {
        Assert.Equal(Enum.GetValues<UixIcon>(), UixIconNames.All);
        Assert.Equal(UixIcon.Check, UixIconNames.All[0]);
        Assert.Equal(UixIcon.CookingPot, UixIconNames.All[^1]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Filter_EmptyQuery_KeepsEverything(string? query)
    {
        Assert.Equal(UixIconNames.All, UixIconNames.Filter(UixIconNames.All, query));
    }

    [Theory]
    [InlineData("chev")]
    [InlineData("  CHEV  ")]
    [InlineData("Chev")]
    public void Filter_TrimmedCaseInsensitive_InOrder(string query)
    {
        Assert.Equal(
            new[] { UixIcon.ChevronDown, UixIcon.ChevronUp, UixIcon.ChevronLeft, UixIcon.ChevronRight, UixIcon.ChevronsUpDown },
            UixIconNames.Filter(UixIconNames.All, query));
    }

    [Fact]
    public void Filter_MatchesKebabNameIncludingHyphen()
    {
        Assert.Equal(new[] { UixIcon.XCircle }, UixIconNames.Filter(UixIconNames.All, "x-c"));
        Assert.Equal(new[] { UixIcon.ErrorCircle, UixIcon.CheckCircle, UixIcon.XCircle },
            UixIconNames.Filter(UixIconNames.All, "-circle"));
    }

    [Fact]
    public void Filter_NoMatch_IsEmpty()
    {
        Assert.Empty(UixIconNames.Filter(UixIconNames.All, "zzz"));
        Assert.Empty(UixIconNames.Filter(UixIconNames.All, "xcircle"));
    }

    [Fact]
    public void Filter_RespectsGivenSubsetOrder()
    {
        var subset = new[] { UixIcon.Star, UixIcon.Check, UixIcon.CheckCircle };
        Assert.Equal(new[] { UixIcon.Check, UixIcon.CheckCircle }, UixIconNames.Filter(subset, "check"));
        Assert.Throws<ArgumentNullException>(() => UixIconNames.Filter(null!, "x"));
    }
}

public class UixConfigListLayoutTests
{
    // Default-theme metrics: border 1, row padding 16 x 12, section padding (12, 4), gap 16, label min 200,
    // control column 180..240.
    private static UixConfigListLayout Make(float width, bool[]? sections = null, float[]? heights = null)
        => UixConfigListLayout.Create(
            width,
            sections ?? new[] { true, false, false },
            heights ?? new[] { 16f, 40f, 20f },
            border: 1f,
            rowPaddingX: 16f,
            rowPaddingY: 12f,
            sectionPadding: (12f, 4f),
            gap: 16f,
            minLabel: 200f,
            controlMin: 180f,
            controlMax: 240f);

    [Fact]
    public void Create_SectionAndRowHeightsAndTops()
    {
        UixConfigListLayout l = Make(600f);
        Assert.Equal(3, l.Count);
        Assert.Equal(32f, l.RowHeight(0)); // 12 + 16 + 4
        Assert.Equal(64f, l.RowHeight(1)); // 12 + 40 + 12
        Assert.Equal(44f, l.RowHeight(2)); // 12 + 20 + 12
        Assert.Equal(1f, l.Top(0));        // below the top border
        Assert.Equal(33f, l.Top(1));
        Assert.Equal(97f, l.Top(2));
        Assert.Equal(142f, l.Height);      // 2 borders + 140
    }

    [Fact]
    public void Create_Wide_ControlColumnAtMax()
    {
        UixConfigListLayout l = Make(600f);
        // inner = 600 - 2 - 32 = 566; 566 - 16 - 200 = 350 -> clamped to 240.
        Assert.Equal(240f, l.ControlWidth);
        Assert.Equal(17f, l.LabelX);
        Assert.Equal(310f, l.LabelWidth);
        Assert.Equal(343f, l.ControlX);
        Assert.Equal(600f - 1f - 16f, l.ControlX + l.ControlWidth);
    }

    [Fact]
    public void Create_Medium_ControlColumnBetweenBounds_KeepsLabelMin()
    {
        UixConfigListLayout l = Make(450f);
        // inner = 416; 416 - 16 - 200 = 200.
        Assert.Equal(200f, l.ControlWidth);
        Assert.Equal(200f, l.LabelWidth);
        Assert.Equal(433f, l.ControlX + l.ControlWidth);
    }

    [Fact]
    public void Create_Narrow_ControlColumnAtMin_LabelShrinks()
    {
        UixConfigListLayout l = Make(400f);
        // inner = 366; 366 - 216 = 150 -> clamped to 180; label 366 - 16 - 180 = 170.
        Assert.Equal(180f, l.ControlWidth);
        Assert.Equal(170f, l.LabelWidth);
    }

    [Fact]
    public void Create_TooNarrow_LabelWidthNeverNegative()
    {
        UixConfigListLayout l = Make(100f);
        Assert.Equal(180f, l.ControlWidth);
        Assert.Equal(0f, l.LabelWidth);
    }

    [Theory]
    [InlineData(1000f, 16f, 200f, 180f, 240f, 240f)]
    [InlineData(416f, 16f, 200f, 180f, 240f, 200f)]
    [InlineData(300f, 16f, 200f, 180f, 240f, 180f)]
    [InlineData(456f, 16f, 200f, 180f, 240f, 240f)] // exactly max
    [InlineData(396f, 16f, 200f, 180f, 240f, 180f)] // exactly min
    [InlineData(1000f, 16f, 200f, 180f, 100f, 180f)] // max below min: min wins
    public void ControlColumnWidth(float inner, float gap, float minLabel, float min, float max, float expected)
    {
        Assert.Equal(expected, UixConfigListLayout.ControlColumnWidth(inner, gap, minLabel, min, max));
    }

    [Fact]
    public void Place_RightAlignedAndVerticallyCentred()
    {
        UixConfigListLayout l = Make(600f);
        (float x, float y, float w) = l.Place(1, 100f, 30f);
        Assert.Equal(100f, w);
        Assert.Equal(483f, x);           // 343 + 240 - 100
        Assert.Equal(33f + 17f, y);      // top + (64 - 30) / 2
    }

    [Fact]
    public void Place_ClampsWidthToColumn()
    {
        UixConfigListLayout l = Make(600f);
        Assert.Equal((343f, 97f + 2f, 240f), l.Place(2, 999f, 40f));
        Assert.Equal((583f, 97f + 22f, 0f), l.Place(2, -5f, 0f));
    }

    [Theory]
    [InlineData(0f, -1)]     // top border
    [InlineData(0.9f, -1)]
    [InlineData(1f, 0)]
    [InlineData(32.9f, 0)]
    [InlineData(33f, 1)]
    [InlineData(96.9f, 1)]
    [InlineData(97f, 2)]
    [InlineData(140.9f, 2)]
    [InlineData(141f, -1)]   // bottom border
    [InlineData(500f, -1)]
    public void IndexAt(float y, int expected)
    {
        Assert.Equal(expected, Make(600f).IndexAt(y));
    }

    [Fact]
    public void Create_MismatchedLists_UseShorter()
    {
        UixConfigListLayout l = Make(600f, new[] { false, false, true }, new[] { 10f });
        Assert.Equal(1, l.Count);
        Assert.Equal(34f, l.RowHeight(0));
        Assert.Equal(36f, l.Height);
    }

    [Fact]
    public void Create_Empty_IsJustBorders()
    {
        UixConfigListLayout l = Make(600f, Array.Empty<bool>(), Array.Empty<float>());
        Assert.Equal(0, l.Count);
        Assert.Equal(2f, l.Height);
        Assert.Equal(-1, l.IndexAt(1f));
    }

    [Fact]
    public void Create_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            UixConfigListLayout.Create(600f, null!, new[] { 1f }, 1f, 16f, 12f, (12f, 4f), 16f, 200f, 180f, 240f));
        Assert.Throws<ArgumentNullException>(() =>
            UixConfigListLayout.Create(600f, new[] { true }, null!, 1f, 16f, 12f, (12f, 4f), 16f, 200f, 180f, 240f));
    }
}
