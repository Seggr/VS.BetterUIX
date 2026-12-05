using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixChoiceGridTests
{
    private static UixChoiceGrid NewGrid(int count, float cell = 22f, float gap = 6f, int selected = -1,
        IReadOnlyList<UixColor>? swatches = null, double width = 0, double height = 0, Action<int>? onSelected = null)
        => new(null!, ElementBounds.Fixed(0, 0, width, height), count, cell, gap, swatches, null, selected, onSelected);

    // ---------- ColumnsFor ----------

    [Theory]
    [InlineData(360, 22f, 6f, 13)] // colour row of the waypoint dialog
    [InlineData(360, 30f, 4f, 10)] // icon row of the waypoint dialog
    [InlineData(50, 22f, 6f, 2)]   // exact fit: 22 + 6 + 22
    [InlineData(49.9, 22f, 6f, 1)]
    [InlineData(22, 22f, 6f, 1)]
    [InlineData(10, 22f, 6f, 1)]   // narrower than one cell -> still 1
    [InlineData(100, 20f, 0f, 5)]
    [InlineData(100, 20f, -5f, 5)] // negative gap -> 0
    public void ColumnsFor_Floor(double width, float cell, float gap, int expected)
    {
        Assert.Equal(expected, UixChoiceGrid.ColumnsFor(width, cell, gap));
    }

    [Theory]
    [InlineData(0, 22f, 6f)]
    [InlineData(-10, 22f, 6f)]
    [InlineData(double.NaN, 22f, 6f)]
    [InlineData(360, 0f, 6f)]
    [InlineData(360, -1f, 6f)]
    [InlineData(360, float.NaN, 6f)]
    public void ColumnsFor_Invalid_ReturnsOne(double width, float cell, float gap)
    {
        Assert.Equal(1, UixChoiceGrid.ColumnsFor(width, cell, gap));
    }

    [Fact]
    public void ColumnsFor_WaypointDialogConstants()
    {
        Assert.Equal(13, UixChoiceGrid.ColumnsFor(UixWaypointDialogLayout.ContentWidth, UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap));
        Assert.Equal(10, UixChoiceGrid.ColumnsFor(UixWaypointDialogLayout.ContentWidth, UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap));
    }

    // ---------- MeasureHeight ----------

    [Theory]
    [InlineData(360, 36, 22f, 6f, 78f)]  // 13 per row -> 3 rows
    [InlineData(360, 13, 22f, 6f, 22f)]  // one full row
    [InlineData(360, 14, 22f, 6f, 50f)]  // second row starts
    [InlineData(360, 1, 22f, 6f, 22f)]
    [InlineData(360, 0, 22f, 6f, 0f)]
    [InlineData(360, -3, 22f, 6f, 0f)]
    [InlineData(360, 25, 30f, 4f, 98f)]  // 10 per row -> 3 rows
    [InlineData(100, 7, 20f, -5f, 40f)]  // negative gap -> 0: 5 per row, 2 rows
    [InlineData(0, 3, 22f, 6f, 78f)]     // invalid width -> 1 column
    public void MeasureHeight_RowsTimesCellPlusGaps(double width, int count, float cell, float gap, float expected)
    {
        Assert.Equal(expected, UixChoiceGrid.MeasureHeight(width, count, cell, gap), 3);
    }

    // ---------- Non-finite gaps (SanitizeGap: NaN / ±∞ behave like gap 0) ----------

    public static IEnumerable<object[]> NonFiniteGaps() => new[]
    {
        new object[] { float.NaN },
        new object[] { float.PositiveInfinity },
        new object[] { float.NegativeInfinity },
    };

    [Theory]
    [MemberData(nameof(NonFiniteGaps))]
    public void ColumnsFor_NonFiniteGap_UsesGapZero(float gap)
    {
        Assert.Equal(16, UixChoiceGrid.ColumnsFor(360, 22f, gap)); // floor(360 / 22)
        Assert.Equal(UixChoiceGrid.ColumnsFor(360, 22f, 0f), UixChoiceGrid.ColumnsFor(360, 22f, gap));
        Assert.Equal(5, UixChoiceGrid.ColumnsFor(100, 20f, gap));
    }

    [Theory]
    [MemberData(nameof(NonFiniteGaps))]
    public void MeasureHeight_NonFiniteGap_SameAsGapZero_NeverNaN(float gap)
    {
        float height = UixChoiceGrid.MeasureHeight(360, 36, 22f, gap);
        Assert.False(float.IsNaN(height));
        Assert.True(float.IsFinite(height));
        Assert.Equal(66f, height, 3); // 16 per row -> 3 rows x 22, no gaps
        Assert.Equal(UixChoiceGrid.MeasureHeight(360, 36, 22f, 0f), height, 3);
        Assert.Equal(0f, UixChoiceGrid.MeasureHeight(360, 0, 22f, gap), 3);
    }

    [Theory]
    [MemberData(nameof(NonFiniteGaps))]
    public void Ctor_NonFiniteGap_BecomesZero(float gap)
    {
        UixChoiceGrid g = NewGrid(36, cell: 22f, gap: gap, width: 360);
        Assert.Equal(0f, g.Gap);
        g.BeforeCalcBounds();
        Assert.Equal(66, g.Bounds.fixedHeight, 3);
    }

    [Theory]
    [MemberData(nameof(NonFiniteGaps))]
    public void BeforeCalcBounds_NonFiniteGap_NoWidth_FiniteSingleRow(float gap)
    {
        UixChoiceGrid g = NewGrid(4, cell: 22f, gap: gap);
        g.BeforeCalcBounds();
        Assert.Equal(4 * 22, g.Bounds.fixedWidth, 3);
        Assert.Equal(22, g.Bounds.fixedHeight, 3);
    }

    // ---------- Construction / selection (no game needed) ----------

    [Fact]
    public void Ctor_Defaults()
    {
        UixChoiceGrid g = NewGrid(5);
        Assert.Equal(5, g.Count);
        Assert.Equal(22f, g.CellSize);
        Assert.Equal(6f, g.Gap);
        Assert.Equal(-1, g.SelectedIndex);
        Assert.Equal(-1, g.HoveredIndex);
        Assert.Equal(1, g.Columns);
        Assert.Null(g.OnSelected);
        Assert.Null(g.OnHoverChanged);
    }

    [Fact]
    public void Ctor_SanitisesCellAndGap()
    {
        UixChoiceGrid g = NewGrid(3, cell: 0f, gap: -4f);
        Assert.Equal(1f, g.CellSize);
        Assert.Equal(0f, g.Gap);
        Assert.Equal(1f, NewGrid(3, cell: -2f).CellSize);
    }

    [Fact]
    public void Ctor_NegativeCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewGrid(-1));
    }

    [Fact]
    public void Ctor_TooFewSwatches_Throws()
    {
        var swatches = new[] { new UixColor(1f, 0f, 0f), new UixColor(0f, 1f, 0f) };
        Assert.Equal("swatches", Assert.Throws<ArgumentException>(() => NewGrid(3, swatches: swatches)).ParamName);
        NewGrid(2, swatches: swatches);
        NewGrid(1, swatches: swatches); // extra swatches are ignored
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 4)]
    [InlineData(5, -1)]
    [InlineData(-1, -1)]
    [InlineData(-7, -1)]
    public void Ctor_SelectedIndex_ClampedToCountOrNone(int selected, int expected)
    {
        Assert.Equal(expected, NewGrid(5, selected: selected).SelectedIndex);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(0, 0)]
    [InlineData(5, -1)]
    [InlineData(-1, -1)]
    [InlineData(int.MaxValue, -1)]
    public void SelectedIndex_Set_OutOfRangeBecomesNone(int value, int expected)
    {
        UixChoiceGrid g = NewGrid(5, selected: 3);
        g.SelectedIndex = value;
        Assert.Equal(expected, g.SelectedIndex);
    }

    [Fact]
    public void SelectedIndex_Set_DoesNotRaiseOnSelected()
    {
        var raised = new List<int>();
        UixChoiceGrid g = NewGrid(5, onSelected: raised.Add);
        g.SelectedIndex = 2;
        g.SelectedIndex = -1;
        Assert.Empty(raised);
        Assert.NotNull(g.OnSelected);
    }

    [Fact]
    public void EmptyGrid_SelectionAlwaysNone()
    {
        UixChoiceGrid g = NewGrid(0, selected: 0);
        Assert.Equal(-1, g.SelectedIndex);
        g.SelectedIndex = 0;
        Assert.Equal(-1, g.SelectedIndex);
    }

    // ---------- BeforeCalcBounds (auto size) ----------

    [Fact]
    public void BeforeCalcBounds_NoWidth_SingleRowOfAllCells()
    {
        UixChoiceGrid g = NewGrid(4, cell: 22f, gap: 6f);
        g.BeforeCalcBounds();
        Assert.Equal(4 * 22 + 3 * 6, g.Bounds.fixedWidth, 3);
        Assert.Equal(22, g.Bounds.fixedHeight, 3);
    }

    [Fact]
    public void BeforeCalcBounds_FixedWidth_HeightFromRows()
    {
        UixChoiceGrid g = NewGrid(36, cell: 22f, gap: 6f, width: 360);
        g.BeforeCalcBounds();
        Assert.Equal(360, g.Bounds.fixedWidth, 3);
        Assert.Equal(78, g.Bounds.fixedHeight, 3);
    }

    [Fact]
    public void BeforeCalcBounds_KeepsExplicitSize()
    {
        UixChoiceGrid g = NewGrid(36, width: 200, height: 40);
        g.BeforeCalcBounds();
        Assert.Equal(200, g.Bounds.fixedWidth, 3);
        Assert.Equal(40, g.Bounds.fixedHeight, 3);
    }

    [Fact]
    public void BeforeCalcBounds_EmptyGrid_OneCellWideZeroHigh()
    {
        UixChoiceGrid g = NewGrid(0, cell: 22f, gap: 6f);
        g.BeforeCalcBounds();
        Assert.Equal(22, g.Bounds.fixedWidth, 3);
        Assert.Equal(0, g.Bounds.fixedHeight, 3);
    }
}
