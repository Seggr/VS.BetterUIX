using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixWorldMapSizingTests
{
    private const int W = UixWorldMapSizing.VanillaMapWidth;
    private const int H = UixWorldMapSizing.VanillaMapHeight;

    // Vanilla GuiDialogWorldMap.ComposeDialog (dialog mode): map ElementBounds.Fixed(0, 28, mapWidth, mapHeight),
    // spacer = map.RightCopy().WithFixedSize(1, 350), both children of a FitToChildren background with padding 3.
    private const double VanillaSpacerHeight = 350;

    private static double VanillaDialogWidth(UixMapSize map) => map.Width + 1 + 2 * 3;

    private static double VanillaDialogHeight(UixMapSize map) => 28 + Math.Max(map.Height, VanillaSpacerHeight) + 2 * 3;

    private static double ComposedDialogHeight(UixMapSize map)
        => 28 + Math.Max(map.Height, UixWorldMapSizing.SpacerHeight(map.Height)) + 2 * 3;

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(28d, UixWorldMapSizing.VanillaMapTop);
        Assert.Equal(3d, UixWorldMapSizing.VanillaPadding);
        Assert.Equal(1200, UixWorldMapSizing.VanillaMapWidth);
        Assert.Equal(800, UixWorldMapSizing.VanillaMapHeight);
        Assert.Equal(7d, UixWorldMapSizing.ChromeWidth);
        Assert.Equal(34d, UixWorldMapSizing.ChromeHeight);
        Assert.Equal(10d, UixWorldMapSizing.VanillaAlignOffsetX);
        Assert.Equal(16d, UixWorldMapSizing.DefaultScreenMargin);
        Assert.Equal(320, UixWorldMapSizing.MinMapWidth);
        Assert.Equal(200, UixWorldMapSizing.MinMapHeight);
    }

    // ---------- FitMapSize: expected numbers ----------

    [Theory]
    //          frameW  frameH  scale  expW  expH
    [InlineData(1920, 1080, 1f, 1200, 800)]
    [InlineData(1920, 1080, 1.5f, 1200, 654)]
    [InlineData(1920, 1080, 2f, 901, 474)]
    [InlineData(1280, 720, 1f, 1200, 654)]
    [InlineData(400, 300, 1f, 341, 234)]
    [InlineData(300, 200, 1f, 320, 200)]
    [InlineData(2560, 1440, 1f, 1200, 800)]
    [InlineData(2560, 1440, 2f, 1200, 654)]
    [InlineData(3840, 2160, 1.25f, 1200, 800)]
    public void FitMapSize_DefaultSize(double frameW, double frameH, float scale, int expW, int expH)
    {
        Assert.Equal(new UixMapSize(expW, expH), UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale));
    }

    [Fact]
    public void FitMapSize_ExactFitBoundary()
    {
        // available W = 1200 needs frame 1200 + 52 + 7 = 1259; H = 800 needs 800 + 32 + 34 = 866.
        Assert.Equal(new UixMapSize(1200, 800), UixWorldMapSizing.FitMapSize(W, H, 1259, 866, 1f));
        Assert.Equal(new UixMapSize(1199, 799), UixWorldMapSizing.FitMapSize(W, H, 1258, 865, 1f));
        Assert.Equal(new UixMapSize(1199, 799), UixWorldMapSizing.FitMapSize(W, H, 1258.9, 865.9, 1f));
    }

    [Fact]
    public void FitMapSize_UserSizeIsUpperBound()
    {
        Assert.Equal(new UixMapSize(600, 400), UixWorldMapSizing.FitMapSize(600, 400, 3840, 2160, 1f));
        Assert.Equal(new UixMapSize(1600, 1000), UixWorldMapSizing.FitMapSize(1600, 1000, 3840, 2160, 1f));
    }

    [Fact]
    public void FitMapSize_UserSmallerThanMinimum_KeptOnAnyScreen()
    {
        Assert.Equal(new UixMapSize(100, 50), UixWorldMapSizing.FitMapSize(100, 50, 3840, 2160, 1f));
        Assert.Equal(new UixMapSize(100, 50), UixWorldMapSizing.FitMapSize(100, 50, 100, 80, 1f));
    }

    [Fact]
    public void FitMapSize_MinimumCappedAtUserPerSide()
    {
        // Width user 250 < min 320 → floor 250; height user 800 → floor 200.
        Assert.Equal(new UixMapSize(250, 200), UixWorldMapSizing.FitMapSize(250, 800, 100, 100, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void FitMapSize_InvalidScale_CountsAsOne(float scale)
    {
        Assert.Equal(UixWorldMapSizing.FitMapSize(W, H, 1280, 720, 1f), UixWorldMapSizing.FitMapSize(W, H, 1280, 720, scale));
    }

    [Theory]
    [InlineData(0d, 0d)]
    [InlineData(-5d, -5d)]
    [InlineData(double.NaN, double.NaN)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity)]
    public void FitMapSize_InvalidFrame_KeepsUserSize(double frameW, double frameH)
    {
        Assert.Equal(new UixMapSize(W, H), UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, 1.5f));
    }

    [Fact]
    public void FitMapSize_InvalidFramePerSide()
    {
        // Width invalid → user width; height still fitted.
        Assert.Equal(new UixMapSize(1200, 654), UixWorldMapSizing.FitMapSize(W, H, double.NaN, 720, 1f));
        // Height invalid → user height; width fitted: floor(640 - 52 - 7) = 581.
        Assert.Equal(new UixMapSize(581, 800), UixWorldMapSizing.FitMapSize(W, H, 1280, 0, 2f));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-4d)]
    [InlineData(0d)]
    public void FitMapSize_InvalidMargin_CountsAsZero(double margin)
    {
        // W = floor(1000 - 20 - 7) = 973, H = floor(600 - 34) = 566.
        Assert.Equal(new UixMapSize(973, 566), UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, margin));
    }

    [Fact]
    public void FitMapSize_CustomMarginAndOffset()
    {
        // margin 40, offset 0: W = floor(1000 - 80 - 7) = 913, H = floor(600 - 80 - 34) = 486.
        Assert.Equal(new UixMapSize(913, 486), UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, 40, 0));
        // Negative offset uses its magnitude; NaN offset counts as 0.
        Assert.Equal(UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, 16, 25),
            UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, 16, -25));
        Assert.Equal(UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, 16, 0),
            UixWorldMapSizing.FitMapSize(W, H, 1000, 600, 1f, 16, double.NaN));
    }

    // ---------- FitMapSize: whole-dialog invariants ----------

    public static IEnumerable<object[]> Screens()
    {
        double[][] frames = { new[] { 1280d, 720d }, new[] { 1366d, 768d }, new[] { 1600d, 900d }, new[] { 1920d, 1080d },
            new[] { 2560d, 1440d }, new[] { 3440d, 1440d }, new[] { 3840d, 2160d }, new[] { 1024d, 768d } };
        float[] scales = { 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f };
        foreach (double[] f in frames)
        {
            foreach (float s in scales)
            {
                yield return new object[] { f[0], f[1], s };
            }
        }
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void FitMapSize_NeverLargerThanVanillaDefault(double frameW, double frameH, float scale)
    {
        UixMapSize fit = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale);
        Assert.InRange(fit.Width, UixWorldMapSizing.MinMapWidth, W);
        Assert.InRange(fit.Height, UixWorldMapSizing.MinMapHeight, H);
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void FitMapSize_DialogSizeFitsFrameWithMargin(double frameW, double frameH, float scale)
    {
        UixMapSize fit = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale);
        (double dw, double dh) = UixWorldMapSizing.DialogSize(fit);
        double screenW = frameW / scale, screenH = frameH / scale;
        // Only when the minimum did not have to win.
        if (fit.Width > UixWorldMapSizing.MinMapWidth)
        {
            // Centred, shifted 10 left: left edge = (screenW - dw) / 2 - 10, right edge = left + dw.
            double left = (screenW - dw) / 2 - UixWorldMapSizing.VanillaAlignOffsetX;
            Assert.True(left >= UixWorldMapSizing.DefaultScreenMargin - 1e-9, $"left {left} at {frameW}x{frameH}@{scale}");
            Assert.True(left + dw <= screenW - UixWorldMapSizing.DefaultScreenMargin + 1e-9);
        }
        if (fit.Height > UixWorldMapSizing.MinMapHeight)
        {
            Assert.True(dh + 2 * UixWorldMapSizing.DefaultScreenMargin <= screenH + 1e-9, $"height {dh} at {frameW}x{frameH}@{scale}");
        }
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void FitMapSize_ShrinksAsScaleGrows(double frameW, double frameH, float scale)
    {
        UixMapSize a = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale);
        UixMapSize b = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale + 0.25f);
        Assert.True(b.Width <= a.Width && b.Height <= a.Height);
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void FitMapSize_NotAspectPreserving_SidesIndependent(double frameW, double frameH, float scale)
    {
        // Each side depends only on its own frame dimension.
        UixMapSize fit = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale);
        Assert.Equal(fit.Width, UixWorldMapSizing.FitMapSize(W, H, frameW, 100000, scale).Width);
        Assert.Equal(fit.Height, UixWorldMapSizing.FitMapSize(W, H, 100000, frameH, scale).Height);
    }

    [Fact]
    public void FitMapSize_RealVanillaDialogFitsFrame_SmallScreens()
    {
        // The real composed height: vanilla's FitToChildren formula with the spacer BetterUIX transpiles in
        // (WorldMapSizePatch: 350 -> SpacerHeight(fitted map height)).
        foreach ((double fw, double fh, float s) in new[] { (1280d, 720d, 2f), (1366d, 768d, 2f), (1920d, 1080d, 3f) })
        {
            UixMapSize fit = UixWorldMapSizing.FitMapSize(W, H, fw, fh, s);
            Assert.True(fit.Height > UixWorldMapSizing.MinMapHeight); // the minimum did not have to win
            double composed = ComposedDialogHeight(fit);
            Assert.Equal(composed, UixWorldMapSizing.DialogSize(fit).Height);
            Assert.True(composed + 2 * UixWorldMapSizing.DefaultScreenMargin <= fh / s,
                $"{fw}x{fh}@{s}: map {fit.Height}, real dialog {composed}, screen {fh / s}");
            // Unpatched spacer: still the vanilla 384 px dialog, reported honestly.
            Assert.Equal(VanillaDialogHeight(fit), UixWorldMapSizing.DialogSize(fit, VanillaSpacerHeight).Height);
        }
    }

    // ---------- DialogSize ----------

    [Fact]
    public void DialogSize_AddsChrome()
    {
        Assert.Equal((1207d, 834d), UixWorldMapSizing.DialogSize(new UixMapSize(1200, 800)));
        Assert.Equal((327d, 234d), UixWorldMapSizing.DialogSize(new UixMapSize(320, 200)));
        Assert.Equal((7d, 34d), UixWorldMapSizing.DialogSize(new UixMapSize(0, 0)));
    }

    [Fact]
    public void DialogSize_MatchesVanillaForTallMaps()
    {
        var map = new UixMapSize(1200, 800);
        Assert.Equal((VanillaDialogWidth(map), VanillaDialogHeight(map)), UixWorldMapSizing.DialogSize(map));
    }

    // ---------- ClampPosition ----------

    [Fact]
    public void ClampPosition_InsideUnchanged()
    {
        Assert.Equal((100d, 120d), UixWorldMapSizing.ClampPosition(100, 120, 1207, 834, 1920, 1080));
    }

    [Fact]
    public void ClampPosition_OverflowRightBottomPulledBack()
    {
        // max x = 1920 - 16 - 1207 = 697, max y = 1080 - 16 - 834 = 230.
        Assert.Equal((697d, 230d), UixWorldMapSizing.ClampPosition(1000, 500, 1207, 834, 1920, 1080));
    }

    [Fact]
    public void ClampPosition_NegativePulledToMargin()
    {
        Assert.Equal((16d, 16d), UixWorldMapSizing.ClampPosition(-300, -5, 1207, 834, 1920, 1080));
    }

    [Fact]
    public void ClampPosition_LargerThanScreen_KeepsTopLeftAtMargin()
    {
        Assert.Equal((16d, 16d), UixWorldMapSizing.ClampPosition(500, 400, 2000, 1200, 1920, 1080));
        // Exactly the available space: max == margin.
        Assert.Equal((16d, 16d), UixWorldMapSizing.ClampPosition(500, 400, 1888, 1048, 1920, 1080));
    }

    [Fact]
    public void ClampPosition_NegativeSizeCountsAsZero()
    {
        Assert.Equal((1904d, 1064d), UixWorldMapSizing.ClampPosition(5000, 5000, -10, -10, 1920, 1080));
    }

    [Fact]
    public void ClampPosition_InvalidMargin_CountsAsZero()
    {
        Assert.Equal((0d, 0d), UixWorldMapSizing.ClampPosition(-5, -5, 100, 100, 1920, 1080, double.NaN));
        Assert.Equal((0d, 0d), UixWorldMapSizing.ClampPosition(-5, -5, 100, 100, 1920, 1080, -16));
        Assert.Equal((40d, 40d), UixWorldMapSizing.ClampPosition(-5, -5, 100, 100, 1920, 1080, 40));
    }

    [Theory]
    [InlineData(double.NaN, 10d, 100d, 100d, 1920d, 1080d)]
    [InlineData(10d, double.NaN, 100d, 100d, 1920d, 1080d)]
    [InlineData(10d, 10d, double.NaN, 100d, 1920d, 1080d)]
    [InlineData(10d, 10d, 100d, double.PositiveInfinity, 1920d, 1080d)]
    [InlineData(10d, 10d, 100d, 100d, double.NaN, 1080d)]
    [InlineData(10d, 10d, 100d, 100d, 1920d, double.NegativeInfinity)]
    public void ClampPosition_NonFinite_Unchanged(double x, double y, double w, double h, double sw, double sh)
    {
        (double nx, double ny) = UixWorldMapSizing.ClampPosition(x, y, w, h, sw, sh);
        Assert.Equal(x, nx);
        Assert.Equal(y, ny);
    }

    [Theory]
    [MemberData(nameof(UixWorldMapSizingTests.Screens))]
    public void ClampPosition_FittedDialogFullyOnScreen(double frameW, double frameH, float scale)
    {
        UixMapSize fit = UixWorldMapSizing.FitMapSize(W, H, frameW, frameH, scale);
        (double dw, double dh) = UixWorldMapSizing.DialogSize(fit);
        double sw = frameW / scale, sh = frameH / scale;
        (double x, double y) = UixWorldMapSizing.ClampPosition(sw, sh, dw, dh, sw, sh);
        Assert.True(x >= UixWorldMapSizing.DefaultScreenMargin && y >= UixWorldMapSizing.DefaultScreenMargin);
        if (dw + 2 * UixWorldMapSizing.DefaultScreenMargin <= sw)
        {
            Assert.True(x + dw <= sw - UixWorldMapSizing.DefaultScreenMargin + 1e-9);
        }
        if (dh + 2 * UixWorldMapSizing.DefaultScreenMargin <= sh)
        {
            Assert.True(y + dh <= sh - UixWorldMapSizing.DefaultScreenMargin + 1e-9);
        }
    }
}

public class UixMapSidebarLayoutTests
{
    private const int NoHit = UixMapSidebarLayout.NoHit;
    private const int HeaderHit = UixMapSidebarLayout.HeaderHit;

    [Fact]
    public void Constants()
    {
        Assert.Equal(8d, UixMapSidebarLayout.Inset);
        Assert.Equal(6d, UixMapSidebarLayout.Padding);
        Assert.Equal(22d, UixMapSidebarLayout.HeaderHeight);
        Assert.Equal(24d, UixMapSidebarLayout.RowHeight);
        Assert.Equal(2d, UixMapSidebarLayout.RowGap);
        Assert.Equal(150d, UixMapSidebarLayout.MinWidth);
        Assert.Equal(240d, UixMapSidebarLayout.MaxWidth);
        Assert.Equal(0.88f, UixMapSidebarLayout.PanelOpacity);
        Assert.NotEqual(HeaderHit, NoHit);
        Assert.True(HeaderHit < 0 && NoHit < 0);
    }

    // ---------- Width ----------

    [Theory]
    //          label   title  expected
    [InlineData(0d, 0d, 150d)]
    [InlineData(80d, 60d, 150d)]
    [InlineData(116d, 0d, 150d)]        // row = 12 + 14 + 8 + 116 = 150
    [InlineData(120.2d, 0d, 155d)]      // ceil(154.2)
    [InlineData(200d, 0d, 234d)]
    [InlineData(206d, 0d, 240d)]
    [InlineData(500d, 0d, 240d)]        // long label → max (overflows, documented)
    [InlineData(50d, 200d, 234d)]       // header wider: 12 + 200 + 8 + 14
    [InlineData(50d, 1000d, 240d)]
    [InlineData(double.NaN, double.NaN, 150d)]
    [InlineData(-50d, -50d, 150d)]
    [InlineData(double.PositiveInfinity, 0d, 150d)]
    public void Width(double label, double title, double expected)
    {
        Assert.Equal(expected, UixMapSidebarLayout.Width(label, title));
    }

    // ---------- Rows ----------

    [Theory]
    [InlineData(0, 30d)]
    [InlineData(1, 56d)]
    [InlineData(2, 82d)]
    [InlineData(-3, 30d)]
    [InlineData(11, 316d)]
    public void RowTop(int index, double expected)
    {
        Assert.Equal(expected, UixMapSidebarLayout.RowTop(index));
    }

    [Theory]
    [InlineData(0, false, 34d)]
    [InlineData(-1, false, 34d)]
    [InlineData(1, false, 60d)]
    [InlineData(3, false, 112d)]
    [InlineData(3, true, 34d)]
    [InlineData(12, false, 346d)]
    [InlineData(12, true, 34d)]
    public void RowsHeight(int count, bool collapsed, double expected)
    {
        Assert.Equal(expected, UixMapSidebarLayout.RowsHeight(count, collapsed));
    }

    [Fact]
    public void RowsHeight_GrowsByRowPlusGapPerLayer()
    {
        for (int n = 1; n < 30; n++)
        {
            Assert.Equal(26d, UixMapSidebarLayout.RowsHeight(n + 1, false) - UixMapSidebarLayout.RowsHeight(n, false));
        }
    }

    [Fact]
    public void RowsHeight_SixLayersFitInMinimumMap()
    {
        // Inset + panel must fit in the min 200 px map for a vanilla-sized layer list (6 groups).
        Assert.True(UixMapSidebarLayout.Inset + UixMapSidebarLayout.RowsHeight(6, false) <= UixWorldMapSizing.MinMapHeight);
    }

    // ---------- Extras ----------

    [Fact]
    public void ExtrasHeight()
    {
        Assert.Equal(67d, UixMapSidebarLayout.ExtrasHeight(15, 36));
        Assert.Equal(16d, UixMapSidebarLayout.ExtrasHeight(double.NaN, double.NaN));
        Assert.Equal(16d, UixMapSidebarLayout.ExtrasHeight(-1, -1));
        Assert.Equal(52d, UixMapSidebarLayout.ExtrasHeight(double.PositiveInfinity, 36));
    }

    [Fact]
    public void ExtrasControlTop()
    {
        Assert.Equal(25d, UixMapSidebarLayout.ExtrasControlTop(15));
        Assert.Equal(10d, UixMapSidebarLayout.ExtrasControlTop(double.NaN));
        Assert.Equal(10d, UixMapSidebarLayout.ExtrasControlTop(-3));
        // Control top + control + bottom padding = section height.
        Assert.Equal(UixMapSidebarLayout.ExtrasHeight(15, 36), UixMapSidebarLayout.ExtrasControlTop(15) + 36 + UixMapSidebarLayout.Padding);
    }

    // ---------- HitTest ----------

    [Theory]
    //          x      y     width count collapsed expected
    [InlineData(2d, 10d, 150d, 3, false, HeaderHit)]     // header, left padding x
    [InlineData(148d, 27.9d, 150d, 3, false, HeaderHit)] // header, right padding x
    [InlineData(20d, 6d, 150d, 3, false, HeaderHit)]
    [InlineData(20d, 5.9d, 150d, 3, false, NoHit)]       // top padding
    [InlineData(20d, 28d, 150d, 3, false, NoHit)]        // gap header/row 0
    [InlineData(20d, 30d, 150d, 3, false, 0)]
    [InlineData(20d, 40d, 150d, 3, false, 0)]
    [InlineData(20d, 53.9d, 150d, 3, false, 0)]
    [InlineData(20d, 54d, 150d, 3, false, NoHit)]        // gap row 0/1
    [InlineData(20d, 55d, 150d, 3, false, NoHit)]
    [InlineData(20d, 56d, 150d, 3, false, 1)]
    [InlineData(20d, 57d, 150d, 3, false, 1)]
    [InlineData(20d, 82d, 150d, 3, false, 2)]
    [InlineData(20d, 106d, 150d, 3, false, NoHit)]       // bottom padding
    [InlineData(20d, 112d, 150d, 3, false, NoHit)]       // below
    [InlineData(5.9d, 40d, 150d, 3, false, NoHit)]       // left padding of a row
    [InlineData(6d, 40d, 150d, 3, false, 0)]
    [InlineData(143.9d, 40d, 150d, 3, false, 0)]
    [InlineData(144d, 40d, 150d, 3, false, NoHit)]       // right padding of a row
    [InlineData(150d, 10d, 150d, 3, false, NoHit)]       // right of panel
    [InlineData(-0.1d, 10d, 150d, 3, false, NoHit)]
    [InlineData(20d, -1d, 150d, 3, false, NoHit)]
    [InlineData(20d, 10d, 150d, 3, true, HeaderHit)]
    [InlineData(20d, 40d, 150d, 3, true, NoHit)]         // rows gone when collapsed
    [InlineData(20d, 30d, 150d, 3, true, NoHit)]         // collapsed bottom padding (28..34)
    [InlineData(20d, 10d, 150d, 0, false, HeaderHit)]
    [InlineData(20d, 40d, 150d, 0, false, NoHit)]
    [InlineData(double.NaN, 10d, 150d, 3, false, NoHit)]
    [InlineData(20d, double.NaN, 150d, 3, false, NoHit)]
    [InlineData(double.PositiveInfinity, 10d, 150d, 3, false, NoHit)]
    public void HitTest(double x, double y, double width, int count, bool collapsed, int expected)
    {
        Assert.Equal(expected, UixMapSidebarLayout.HitTest(x, y, width, count, collapsed));
    }

    [Fact]
    public void HitTest_ManyRows_EveryRowCentreHitsItsIndex()
    {
        const int count = 14;
        double width = UixMapSidebarLayout.Width(500, 0);
        for (int i = 0; i < count; i++)
        {
            double centre = UixMapSidebarLayout.RowTop(i) + UixMapSidebarLayout.RowHeight / 2;
            Assert.Equal(i, UixMapSidebarLayout.HitTest(width / 2, centre, width, count, false));
        }
        Assert.Equal(NoHit, UixMapSidebarLayout.HitTest(width / 2, UixMapSidebarLayout.RowsHeight(count, false) - 1, width, count, false));
    }

    // ---------- NextFocus (audit ST-04) ----------

    [Theory]
    [InlineData(NoHit, 3, false, false, HeaderHit)] // entering forward: the header
    [InlineData(NoHit, 3, false, true, 2)]          // entering backward: the last row
    [InlineData(HeaderHit, 3, false, false, 0)]     // header -> first row
    [InlineData(2, 3, false, false, NoHit)]         // last row -> leave
    [InlineData(HeaderHit, 3, true, false, NoHit)]  // collapsed: the header is the only stop
    [InlineData(0, 3, false, true, HeaderHit)]      // first row back -> header
    [InlineData(HeaderHit, 3, false, true, NoHit)]  // header back -> leave
    [InlineData(1, 3, false, false, 2)]
    [InlineData(2, 3, false, true, 1)]
    [InlineData(NoHit, 3, true, true, HeaderHit)]   // collapsed, entering backward: the header
    [InlineData(NoHit, 0, false, true, HeaderHit)]  // no rows: the header
    [InlineData(HeaderHit, 0, false, false, NoHit)]
    public void NextFocus_Steps(int current, int count, bool collapsed, bool backward, int expected)
    {
        Assert.Equal(expected, UixMapSidebarLayout.NextFocus(current, count, collapsed, backward));
    }

    [Fact]
    public void NextFocus_LiteralValues()
    {
        Assert.Equal(-1, UixMapSidebarLayout.NextFocus(-2, 3, false, false));
        Assert.Equal(2, UixMapSidebarLayout.NextFocus(-2, 3, false, true));
        Assert.Equal(0, UixMapSidebarLayout.NextFocus(-1, 3, false, false));
        Assert.Equal(-2, UixMapSidebarLayout.NextFocus(2, 3, false, false));
        Assert.Equal(-2, UixMapSidebarLayout.NextFocus(-1, 3, true, false));
        Assert.Equal(-1, UixMapSidebarLayout.NextFocus(0, 3, false, true));
        Assert.Equal(-2, UixMapSidebarLayout.NextFocus(-1, 3, false, true));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(7, false)]
    [InlineData(5, true)]
    public void NextFocus_CyclingTab_VisitsHeaderThenEveryRowOnceThenLeaves(int count, bool collapsed)
    {
        foreach (bool backward in new[] { false, true })
        {
            var visited = new List<int>();
            int stop = UixMapSidebarLayout.NextFocus(NoHit, count, collapsed, backward);
            for (int guard = 0; stop != NoHit && guard < count + 5; guard++)
            {
                visited.Add(stop);
                stop = UixMapSidebarLayout.NextFocus(stop, count, collapsed, backward);
            }
            Assert.Equal(NoHit, stop);
            int rows = collapsed ? 0 : count;
            var expected = new List<int> { HeaderHit };
            expected.AddRange(Enumerable.Range(0, rows));
            if (backward)
            {
                expected.Reverse();
            }
            Assert.Equal(expected, visited);
        }
    }
}

public class UixOreFilterOptionsTests
{
    private static string? Label(string code) => "Ore " + code;

    // Vanilla OreMapLayer.ComposeDialogExtras: HashSet<string> over readings in order, values [null, set...],
    // names [Lang("worldmap-ores-everything"), Lang("ore-" + code)...], selected Math.Max(0, values.IndexOf(filter)).
    private static (string?[] Codes, int Selected) Vanilla(IEnumerable<IEnumerable<string>> readings, string? filter)
    {
        var set = new HashSet<string>();
        foreach (IEnumerable<string> r in readings)
        {
            foreach (string c in r)
            {
                set.Add(c);
            }
        }
        string?[] values = new string?[1].Concat(set).ToArray();
        int index = -1;
        for (int i = 0; i < values.Length; i++)
        {
            if (Equals(filter, values[i]))
            {
                index = i;
                break;
            }
        }
        return (values, Math.Max(0, index));
    }

    private static readonly string[][] TwoReadings = { new[] { "copper", "tin" }, new[] { "tin", "gold" } };

    [Fact]
    public void Build_DistinctCodesInFirstSeenOrder()
    {
        UixOreFilterOptions o = UixOreFilterOptions.Build(TwoReadings, Label, "Everything", null);
        Assert.Equal(new string?[] { null, "copper", "tin", "gold" }, o.Codes);
        Assert.Equal(new[] { "Everything", "Ore copper", "Ore tin", "Ore gold" }, o.Labels);
        Assert.Equal(0, o.SelectedIndex);
    }

    [Theory]
    [InlineData("copper", 1)]
    [InlineData("tin", 2)]
    [InlineData("gold", 3)]
    [InlineData(null, 0)]
    [InlineData("iron", 0)]
    [InlineData("Tin", 0)]
    [InlineData("", 0)]
    public void Build_SelectedIndex(string? filter, int expected)
    {
        Assert.Equal(expected, UixOreFilterOptions.Build(TwoReadings, Label, "Everything", filter).SelectedIndex);
    }

    [Fact]
    public void Build_SelectedIndex_ValueEqualityNotReference()
    {
        string filter = new string("tin".ToCharArray());
        Assert.Equal(2, UixOreFilterOptions.Build(TwoReadings, Label, "Everything", filter).SelectedIndex);
    }

    [Fact]
    public void Build_CaseSensitiveCodes()
    {
        UixOreFilterOptions o = UixOreFilterOptions.Build(new[] { new[] { "tin", "Tin", "tin" } }, Label, "E", "Tin");
        Assert.Equal(new string?[] { null, "tin", "Tin" }, o.Codes);
        Assert.Equal(2, o.SelectedIndex);
    }

    [Fact]
    public void Build_EmptyReadings()
    {
        UixOreFilterOptions o = UixOreFilterOptions.Build(Array.Empty<string[]>(), Label, "Everything", "tin");
        Assert.Equal(new string?[] { null }, o.Codes);
        Assert.Equal(new[] { "Everything" }, o.Labels);
        Assert.Equal(0, o.SelectedIndex);
    }

    [Fact]
    public void Build_NullReadingsAndCodesSkipped()
    {
        var readings = new IEnumerable<string>?[] { null, new[] { "copper", null!, "tin" }, null, Array.Empty<string>() };
        UixOreFilterOptions o = UixOreFilterOptions.Build(readings, Label, "Everything", null);
        Assert.Equal(new string?[] { null, "copper", "tin" }, o.Codes);
        Assert.Equal(3, o.Labels.Count);
    }

    [Fact]
    public void Build_NullLabel_FallsBackToCode()
    {
        UixOreFilterOptions o = UixOreFilterOptions.Build(TwoReadings, c => c == "tin" ? null : "L" + c, "Everything", null);
        Assert.Equal(new[] { "Everything", "Lcopper", "tin", "Lgold" }, o.Labels);
    }

    [Fact]
    public void Build_NullEverythingLabel_Empty()
    {
        Assert.Equal("", UixOreFilterOptions.Build(TwoReadings, Label, null!, null).Labels[0]);
    }

    [Fact]
    public void Build_LabelsParallelToCodes()
    {
        UixOreFilterOptions o = UixOreFilterOptions.Build(TwoReadings, Label, "Everything", null);
        Assert.Equal(o.Codes.Count, o.Labels.Count);
        for (int i = 1; i < o.Codes.Count; i++)
        {
            Assert.Equal("Ore " + o.Codes[i], o.Labels[i]);
        }
    }

    [Fact]
    public void Build_NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixOreFilterOptions.Build(null!, Label, "E", null));
        Assert.Throws<ArgumentNullException>(() => UixOreFilterOptions.Build(TwoReadings, null!, "E", null));
    }

    public static IEnumerable<object?[]> ParityCases()
    {
        yield return new object?[] { TwoReadings, null };
        yield return new object?[] { TwoReadings, "gold" };
        yield return new object?[] { new[] { new[] { "quartz", "galena", "quartz" }, Array.Empty<string>(), new[] { "galena", "sphalerite", "cassiterite" } }, "cassiterite" };
        yield return new object?[] { new[] { new[] { "a", "b", "c", "d", "e", "f", "g", "h" }, new[] { "h", "a", "z" } }, "z" };
        yield return new object?[] { Array.Empty<string[]>(), null };
        yield return new object?[] { new[] { new[] { "x" } }, "unknown" };
    }

    [Theory]
    [MemberData(nameof(ParityCases))]
    public void Build_MatchesVanillaComposeDialogExtras(string[][] readings, string? filter)
    {
        (string?[] codes, int selected) = Vanilla(readings, filter);
        UixOreFilterOptions o = UixOreFilterOptions.Build(readings, Label, "Everything", filter);
        Assert.Equal(codes, o.Codes);
        Assert.Equal(selected, o.SelectedIndex);
    }
}
