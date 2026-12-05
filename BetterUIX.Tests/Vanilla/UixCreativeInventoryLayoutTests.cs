using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCreativeInventoryLayoutTests
{
    private static UixGridSize G(int columns, int visibleRows) => new(columns, visibleRows);

    private static UixRect R(float x, float y, float w, float h) => new(x, y, w, h);

    private static bool Overlaps(UixRect a, UixRect b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    // ---------- Constants / clamping ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(15, UixCreativeInventoryLayout.DefaultColumns);
        Assert.Equal(9, UixCreativeInventoryLayout.DefaultVisibleRows);
        Assert.Equal(G(15, 9), UixCreativeInventoryLayout.DefaultSize);
        Assert.Equal(8, UixCreativeInventoryLayout.MinColumns);
        Assert.Equal(40, UixCreativeInventoryLayout.MaxColumns);
        Assert.Equal(3, UixCreativeInventoryLayout.MinVisibleRows);
        Assert.Equal(40, UixCreativeInventoryLayout.MaxVisibleRows);
        Assert.Equal(130f, UixCreativeInventoryLayout.MinNavWidth);
        Assert.Equal(240f, UixCreativeInventoryLayout.MaxNavWidth);
        Assert.Equal(24f, UixCreativeInventoryLayout.MinNavTabHeight);
    }

    [Theory]
    [InlineData(0, 0, 8, 3)]
    [InlineData(99, 99, 40, 40)]
    [InlineData(-5, -5, 8, 3)]
    [InlineData(15, 9, 15, 9)]
    [InlineData(8, 3, 8, 3)]
    [InlineData(40, 40, 40, 40)]
    [InlineData(41, 2, 40, 3)]
    public void Clamp(int columns, int rows, int expectedColumns, int expectedRows)
        => Assert.Equal(G(expectedColumns, expectedRows), UixCreativeInventoryLayout.Clamp(G(columns, rows)));

    [Theory]
    [InlineData(float.NaN, 130f)]
    [InlineData(500f, 240f)]
    [InlineData(0f, 130f)]
    [InlineData(-10f, 130f)]
    [InlineData(150f, 150f)]
    [InlineData(float.PositiveInfinity, 240f)]
    public void ClampNavWidth(float input, float expected) => Assert.Equal(expected, UixCreativeInventoryLayout.ClampNavWidth(input));

    [Theory]
    [InlineData(100f, 12f, 8f, 133f)]
    [InlineData(float.NaN, 12f, 8f, 130f)]
    [InlineData(-50f, 12f, 8f, 130f)]
    [InlineData(1000f, 12f, 8f, 240f)]
    [InlineData(100.2f, 12f, 8f, 134f)] // rounded up
    public void NavWidthFor(float label, float padX, float rail, float expected)
        => Assert.Equal(expected, UixCreativeInventoryLayout.NavWidthFor(label, padX, rail));

    // ---------- Compute ----------

    [Fact]
    public void Compute_Default15x9()
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(15, 9), 150, 36);
        Assert.Equal(968f, g.Width);
        Assert.Equal(552f, g.Height);
        Assert.Equal(G(15, 9), g.Size);
        Assert.Equal(150f, g.NavWidth);
        Assert.Equal(R(10, 32, 150, 510), g.Nav);
        Assert.Equal(R(170, 32, 250, 36), g.Search);
        Assert.Equal(R(430, 32, 528, 36), g.ResultCount);
        Assert.Equal(R(170, 78, 770, 464), g.Inset);
        Assert.Equal(R(174, 82, 765, 456), g.Clip);
        Assert.Equal(R(944, 78, 14, 464), g.Scrollbar);
        Assert.Equal(R(955, 539, 10, 10), g.Grip);
    }

    [Fact]
    public void Compute_Minimum8x3()
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(8, 3), 130, 36);
        Assert.Equal(591f, g.Width);
        Assert.Equal(246f, g.Height);
        Assert.Equal(R(154, 82, 408, 150), g.Clip);
        Assert.Equal(R(410, 32, 171, 36), g.ResultCount);
    }

    [Fact]
    public void Compute_ClampsSize()
    {
        Assert.Equal(G(8, 3), UixCreativeInventoryLayout.Compute(G(0, 0), 150, 36).Size);
        Assert.Equal(G(40, 40), UixCreativeInventoryLayout.Compute(G(99, 99), 150, 36).Size);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-36f)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidControlHeight_IsZero(float controlHeight)
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(15, 9), 150, controlHeight);
        Assert.Equal(0f, g.Search.Height);
        Assert.Equal(0f, g.ResultCount.Height);
        Assert.Equal(42f, g.Inset.Y); // Top 32 + 0 + SearchGap 10
        Assert.Equal(UixCreativeInventoryLayout.Compute(G(15, 9), 150, 0).Height, g.Height);
    }

    [Theory]
    [InlineData(15, 9, 150f, 36f)]
    [InlineData(8, 3, 130f, 36f)]
    [InlineData(40, 40, 240f, 36f)]
    [InlineData(12, 5, 200f, 28f)]
    [InlineData(8, 3, 240f, 0f)]
    public void Compute_Invariants_InsideAndNoOverlaps(int columns, int rows, float navWidth, float controlHeight)
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(columns, rows), navWidth, controlHeight);
        const float p = UixDialogShellLayout.Padding;
        UixRect[] parts = { g.Nav, g.Search, g.Inset, g.Scrollbar };
        foreach (UixRect r in parts.Append(g.ResultCount).Append(g.Clip))
        {
            Assert.True(r.X >= p && r.Y >= UixDialogShellLayout.ContentTop, $"{r} starts inside the padding");
            Assert.True(r.X + r.Width <= g.Width - p + 1e-3f && r.Y + r.Height <= g.Height - p + 1e-3f, $"{r} ends inside {g.Width} x {g.Height} minus padding");
            Assert.True(r.Width >= 0 && r.Height >= 0);
        }
        for (int i = 0; i < parts.Length; i++)
        {
            for (int j = i + 1; j < parts.Length; j++)
            {
                Assert.False(Overlaps(parts[i], parts[j]), $"{parts[i]} overlaps {parts[j]}");
            }
        }
        Assert.False(Overlaps(g.Search, g.ResultCount));
        Assert.True(g.Clip.X >= g.Inset.X && g.Clip.X + g.Clip.Width <= g.Inset.X + g.Inset.Width);
        Assert.True(g.Clip.Y >= g.Inset.Y && g.Clip.Y + g.Clip.Height <= g.Inset.Y + g.Inset.Height);
    }

    // ---------- ColumnsForWidth / VisibleRowsForHeight ----------

    [Theory]
    [InlineData(968f, 150f, 15)]
    [InlineData(994f, 150f, 16)]
    [InlineData(993f, 150f, 15)]
    [InlineData(float.NaN, 150f, 8)]
    [InlineData(0f, 150f, 8)]
    [InlineData(100000f, 150f, 40)]
    public void ColumnsForWidth(float width, float navWidth, int expected)
        => Assert.Equal(expected, UixCreativeInventoryLayout.ColumnsForWidth(width, navWidth));

    [Theory]
    [InlineData(552f, 36f, 9)]
    [InlineData(float.NaN, 36f, 3)]
    [InlineData(0f, 36f, 3)]
    [InlineData(100000f, 36f, 40)]
    public void VisibleRowsForHeight(float height, float controlHeight, int expected)
        => Assert.Equal(expected, UixCreativeInventoryLayout.VisibleRowsForHeight(height, controlHeight));

    [Theory]
    [InlineData(8, 3)]
    [InlineData(15, 9)]
    [InlineData(23, 17)]
    [InlineData(40, 40)]
    public void ForWidthHeight_InvertCompute(int columns, int rows)
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(columns, rows), 150, 36);
        Assert.Equal(columns, UixCreativeInventoryLayout.ColumnsForWidth(g.Width, 150));
        Assert.Equal(rows, UixCreativeInventoryLayout.VisibleRowsForHeight(g.Height, 36));
    }

    // ---------- Snap / FitInto ----------

    [Fact]
    public void Snap_RightOneSlot_AddsAColumn()
        => Assert.Equal(G(16, 9), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.Right, 51, 0, 150, 36));

    [Fact]
    public void Snap_CornerFarInwards_StopsAtMinimum()
        => Assert.Equal(G(8, 3), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.Corner, -1020, -1000, 150, 36));

    [Fact]
    public void Snap_None_ReturnsClampedStart()
    {
        Assert.Equal(G(15, 9), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.None, 500, 500, 150, 36));
        Assert.Equal(G(8, 3), UixCreativeInventoryLayout.Snap(G(1, 1), UixResizeHandle.None, 500, 500, 150, 36));
    }

    [Fact]
    public void Snap_RightZeroDelta_FittedToMaxWidth()
        => Assert.Equal(G(13, 9), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.Right, 0, 0, 150, 36, maxWidth: 900));

    [Theory]
    [InlineData(UixResizeHandle.Right)]
    [InlineData(UixResizeHandle.Bottom)]
    [InlineData(UixResizeHandle.Corner)]
    public void Snap_ZeroAndNonFiniteDeltas_KeepStart(UixResizeHandle handle)
    {
        Assert.Equal(G(15, 9), UixCreativeInventoryLayout.Snap(G(15, 9), handle, 0, 0, 150, 36));
        Assert.Equal(G(15, 9), UixCreativeInventoryLayout.Snap(G(15, 9), handle, float.NaN, float.PositiveInfinity, 150, 36));
    }

    [Fact]
    public void Snap_Bottom_KeepsColumns_Right_KeepsRows()
    {
        Assert.Equal(G(15, 11), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.Bottom, 102, 102, 150, 36));
        Assert.Equal(G(17, 9), UixCreativeInventoryLayout.Snap(G(15, 9), UixResizeHandle.Right, 102, 102, 150, 36));
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(300f, 100f)]
    [InlineData(-1f, -1f)]
    public void FitInto_NeverBelowMinimum(float maxWidth, float maxHeight)
    {
        UixGridSize s = UixCreativeInventoryLayout.FitInto(G(40, 40), 150, 36, maxWidth, maxHeight);
        Assert.True(s.Columns >= 8 && s.VisibleRows >= 3, s.ToString());
    }

    [Fact]
    public void FitInto_TinyLimits_Minimum_InvalidLimits_Ignored()
    {
        Assert.Equal(G(8, 3), UixCreativeInventoryLayout.FitInto(G(40, 40), 150, 36, 1, 1));
        Assert.Equal(G(40, 40), UixCreativeInventoryLayout.FitInto(G(40, 40), 150, 36, float.NaN, -1));
        Assert.Equal(G(15, 9), UixCreativeInventoryLayout.FitInto(G(15, 9), 150, 36, 968, 552)); // exactly fits
        Assert.Equal(G(14, 8), UixCreativeInventoryLayout.FitInto(G(15, 9), 150, 36, 967, 551));
    }

    // ---------- Nav ----------

    [Theory]
    //          count groups navH  theme gap   tab   content scrolls
    [InlineData(14, 30f, 510f, 36f, 2f, 32f, 504f, false)] // vanilla tabs shrink to fit
    [InlineData(24, 45f, 300f, 36f, 2f, 24f, 667f, true)] // many tabs: min height, nav scrolls
    [InlineData(0, 30f, 510f, 36f, 2f, 36f, 0f, false)]
    [InlineData(-3, 30f, 510f, 36f, 2f, 36f, 0f, false)]
    [InlineData(4, 0f, 510f, 36f, 2f, 36f, 150f, false)] // never above the theme height
    public void Nav(int count, float groups, float navHeight, float theme, float gap, float tab, float content, bool scrolls)
        => Assert.Equal(new UixCreativeNavGeometry(tab, content, scrolls), UixCreativeInventoryLayout.Nav(count, groups, navHeight, theme, gap));

    // ---------- NavScrollFor ----------

    private static readonly float[] TenTabs = Enumerable.Range(0, 10).Select(i => i * 26f).ToArray();

    [Theory]
    [InlineData(9, 158f)] // clamped to content - viewport
    [InlineData(0, 0f)]
    [InlineData(4, 66f)] // 104 + 12 - 50
    [InlineData(-1, 0f)]
    [InlineData(10, 0f)]
    public void NavScrollFor(int selected, float expected)
        => Assert.Equal(expected, UixCreativeInventoryLayout.NavScrollFor(TenTabs, selected, 24, 100, 258));

    [Fact]
    public void NavScrollFor_ContentFits_Zero_NullThrows()
    {
        Assert.Equal(0f, UixCreativeInventoryLayout.NavScrollFor(TenTabs, 9, 24, 300, 258));
        Assert.Equal(0f, UixCreativeInventoryLayout.NavScrollFor(TenTabs, 9, 24, 258, 258));
        Assert.Throws<ArgumentNullException>(() => UixCreativeInventoryLayout.NavScrollFor(null!, 0, 24, 100, 258));
    }

    // ---------- TabOrder ----------

    [Fact]
    public void TabOrder_VanillaInsertion_EqualOrdersReversed()
    {
        Assert.Equal(new[] { 0, 1, 4, 3, 2 }, UixCreativeInventoryLayout.TabOrder(new[] { 0, 0.1, 1, 1, 0.5 }));
        Assert.Equal(new[] { 2, 1, 0 }, UixCreativeInventoryLayout.TabOrder(new[] { 1.0, 1, 1 }));
        Assert.Empty(UixCreativeInventoryLayout.TabOrder(Array.Empty<double>()));
        Assert.Throws<ArgumentNullException>(() => UixCreativeInventoryLayout.TabOrder(null!));
    }

    // ---------- ScrollLayout ----------

    [Fact]
    public void ScrollLayout_137Slots_15x9()
    {
        UixSlotGridLayout l = UixCreativeInventoryLayout.ScrollLayout(137, G(15, 9));
        Assert.Equal(10, l.Rows);
        Assert.Equal(54.0, l.MaxScroll);
        UixSlotGridLayout min = UixCreativeInventoryLayout.ScrollLayout(137, G(1, 1)); // clamped to 8 x 3
        Assert.Equal(8, min.Columns);
        Assert.Equal(3, min.MaxVisibleRows);
    }

    // ---------- Resize layout ----------

    [Fact]
    public void ResizeLayout_MatchesStaticMethods()
    {
        IUixGridResizeLayout r = new UixCreativeInventoryResizeLayout(150, 36);
        Assert.Equal((968f, 552f), r.WindowSize(G(15, 9)));
        Assert.Equal((591f, 246f), new UixCreativeInventoryResizeLayout(130, 36).WindowSize(G(0, 0)));
        foreach (UixGridSize s in new[] { G(0, 0), G(15, 9), G(99, 99), G(20, 2) })
        {
            Assert.Equal(UixCreativeInventoryLayout.Clamp(s), r.Clamp(s));
            foreach (UixResizeHandle h in Enum.GetValues<UixResizeHandle>())
            {
                Assert.Equal(UixCreativeInventoryLayout.Snap(s, h, 77, -130, 150, 36, 1200, 700), r.Snap(s, h, 77, -130, 1200, 700));
            }
        }
    }

    [Fact]
    public void ResizeLayout_SanitisesInputs()
    {
        var nan = new UixCreativeInventoryResizeLayout(float.NaN, float.NaN);
        Assert.Equal(130f, nan.NavWidth);
        Assert.Equal(0f, nan.ControlHeight);
        Assert.Equal(0f, new UixCreativeInventoryResizeLayout(150, -5).ControlHeight);
        Assert.Equal(240f, new UixCreativeInventoryResizeLayout(500, 36).NavWidth);
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(G(15, 9), 130, 0);
        Assert.Equal((g.Width, g.Height), nan.WindowSize(G(15, 9)));
    }
}
