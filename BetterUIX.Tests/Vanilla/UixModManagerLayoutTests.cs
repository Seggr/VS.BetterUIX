using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Mod manager layout of BetterMods' Mods screen (variant C) pure logic: <see cref="UixModManagerLayout"/> (window frame, sidebar,
/// toolbar, packing, chips).
/// </summary>
public class UixModManagerLayoutTests
{
    private static UixRect R(double x, double y, double w, double h) => new((float)x, (float)y, (float)w, (float)h);

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= 1e-3f && Math.Abs(expected.Y - actual.Y) <= 1e-3f
            && Math.Abs(expected.Width - actual.Width) <= 1e-3f && Math.Abs(expected.Height - actual.Height) <= 1e-3f,
            $"expected {expected}, got {actual}");
    }

    [Fact]
    public void MinContentWidth_IsSidebarPlusGapPlusMinMain()
    {
        Assert.Equal(UixModManagerLayout.SidebarWidth + UixModManagerLayout.SidebarGap + UixModManagerLayout.MinMainWidth,
            UixModManagerLayout.MinContentWidth);
        Assert.Equal(576d, UixModManagerLayout.MinContentWidth);
    }

    // ---------- ContentTop ----------

    [Theory]
    [InlineData(0d, 32d)] // 26 + 6
    [InlineData(10d, 22d)]
    [InlineData(26d, 6d)]
    [InlineData(32d, 0d)]
    [InlineData(40d, 0d)] // clamped at 0
    [InlineData(-5d, 32d)] // negative padding = 0
    [InlineData(double.NaN, 32d)]
    [InlineData(double.PositiveInfinity, 32d)]
    public void ContentTop(double padTop, double expected)
    {
        Assert.Equal(expected, UixModManagerLayout.ContentTop(padTop), 6);
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_NoNotices_Exact()
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(900, 600, 10, 10, 10, 0, 10);
        NearRect(R(-10, -10, 920, 26), f.TitleBar);
        // WindowCloseRect(920) = (892, 4, 20, 20) in window coords, shifted by (-10, -10): centre (892, 4) of the content box
        // (was (887, -7), 3 in from the bar's top right, before the 2026-12-08 Worlds / Settings rule).
        NearRect(R(882, -6, 20, 20), f.Close);
        NearRect(R(0, 22, 900, 28), f.Header);
        NearRect(R(0, 58, 184, 504), f.Sidebar);
        NearRect(R(190, 58, 1, 504), f.Divider);
        NearRect(R(196, 58, 704, 28), f.Toolbar);
        NearRect(R(196, 94, 704, 26), f.Chips);
        Assert.Equal(0f, f.Notices.Height);
        NearRect(R(196, 128, 691, 434), f.List);
        NearRect(R(890, 128, 10, 434), f.Scrollbar);
        NearRect(R(0, 570, 900, 30), f.StatusBar);
    }

    [Fact]
    public void Compute_WithNotices_ListStartsBelowThem()
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(900, 600, 10, 10, 10, 40, 10);
        NearRect(R(196, 128, 704, 40), f.Notices);
        NearRect(R(196, 176, 691, 386), f.List);
        NearRect(R(890, 176, 10, 386), f.Scrollbar);
    }

    [Theory]
    [InlineData(900d, 600d, 10d, 10d, 10d, 0d, 10d)]
    [InlineData(1200d, 800d, 12d, 30d, 12d, 52d, 12d)]
    [InlineData(576d, 400d, 0d, 0d, 0d, 0d, 0d)]
    [InlineData(700d, 500d, 5d, 40d, 5d, 20d, 8d)]
    public void Compute_Invariants(double w, double h, double pl, double pt, double pr, double notices, double sb)
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(w, h, pl, pt, pr, notices, sb);
        // Title bar spans the padded window, the close button sits inside it.
        Assert.Equal(-pl, f.TitleBar.X, 3);
        Assert.Equal(w + pl + pr, f.TitleBar.Width, 3);
        Assert.True(f.Close.X >= f.TitleBar.X && f.Close.Right <= f.TitleBar.Right + 1e-3f, "close outside the title bar");
        Assert.True(f.Close.Y >= f.TitleBar.Y && f.Close.Bottom <= f.TitleBar.Bottom + 1e-3f, "close outside the title bar");
        // The header starts below the title bar.
        Assert.True(f.Header.Y >= f.TitleBar.Bottom - 1e-3f, "header overlaps the title bar");
        // Status bar flush with the bottom; body ends a gap above it.
        Assert.Equal(h, f.StatusBar.Bottom, 3);
        Assert.Equal(f.StatusBar.Y - UixModManagerLayout.Gap, f.List.Bottom, 3);
        Assert.Equal(f.Sidebar.Bottom, f.List.Bottom, 3);
        // Sidebar and main area side by side, divider between them.
        Assert.Equal(0f, f.Sidebar.X);
        Assert.Equal(f.Sidebar.Right + UixModManagerLayout.SidebarGap, f.Toolbar.X, 3);
        Assert.True(f.Divider.X > f.Sidebar.Right && f.Divider.Right < f.Toolbar.X, "divider not in the sidebar gap");
        // Main area: toolbar, chips, (notices), list, stacked top-down; scrollbar flush with the content's right edge.
        Assert.True(f.Chips.Y >= f.Toolbar.Bottom && f.List.Y >= f.Chips.Bottom, "main area rows overlap");
        Assert.Equal(f.List.Right + UixModManagerLayout.ScrollbarGap, f.Scrollbar.X, 3);
        Assert.Equal(w, f.Scrollbar.Right, 3);
        Assert.Equal(f.List.Y, f.Scrollbar.Y);
        Assert.Equal(f.List.Height, f.Scrollbar.Height);
        Assert.Equal(w, f.Toolbar.Right, 3);
    }

    [Fact]
    public void Compute_TinyAndInvalidInputs_NoNegativeSizes()
    {
        foreach (UixModManagerFrame f in new[]
        {
            UixModManagerLayout.Compute(0, 0, 0, 0, 0, 0, 0),
            UixModManagerLayout.Compute(-50, -50, -1, -1, -1, -1, -1),
            UixModManagerLayout.Compute(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN),
            UixModManagerLayout.Compute(100, 60, 10, 10, 10, 500, 10),
        })
        {
            foreach (UixRect r in new[] { f.TitleBar, f.Close, f.Header, f.Sidebar, f.Divider, f.Toolbar, f.Chips, f.Notices, f.List, f.Scrollbar, f.StatusBar })
            {
                Assert.True(r.Width >= 0 && r.Height >= 0, $"negative size {r}");
                Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y), $"non-finite position {r}");
            }
        }
    }

    [Theory]
    [InlineData(900d, 600d, 10d, 10d, 10d)]
    [InlineData(1200d, 800d, 12d, 30d, 12d)]
    [InlineData(576d, 400d, 0d, 0d, 0d)]
    [InlineData(700d, 500d, 5d, 40d, 5d)]
    [InlineData(800.5d, 500d, 7.25d, 12d, 3d)]
    public void Compute_Close_IsWindowCloseRectShiftedIntoTheContentBox(double w, double h, double pl, double pt, double pr)
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(w, h, pl, pt, pr, 0, 10);
        NearRect(UixModManagerLayout.WindowCloseRect(w + pl + pr).Offset((float)-pl, (float)-pt), f.Close);
        // Same window-coordinate close as the title strip BetterUIX adds over BetterMods' own arrangement.
        NearRect(UixModManagerLayout.TitleStrip(w + pl + pr, pt).Close, f.Close.Offset((float)pl, (float)pt));
    }

    [Fact]
    public void Compute_Close_NegativePaddingCountsAsZero()
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(900, 600, -10, -10, -10, 0, 10);
        NearRect(UixModManagerLayout.WindowCloseRect(900), f.Close);
        NearRect(R(872, 4, 20, 20), f.Close);
    }

    // ---------- WindowCloseRect ----------

    [Theory]
    [InlineData(920d, 892d)]
    [InlineData(1000d, 972d)]
    [InlineData(576d, 548d)]
    [InlineData(28d, 0d)]
    public void WindowCloseRect_WholeWidth_28InFromTheRight_4Down(double windowWidth, double expectedX)
    {
        NearRect(R(expectedX, 4, 20, 20), UixModManagerLayout.WindowCloseRect(windowWidth));
    }

    // Icon centre x = W - 18.5, the 20 square's left = RoundHalfUp(W - 28.5) (R6: whole units, half rounds up).
    [Theory]
    [InlineData(808.5d, 780d)] // 780.0 exactly
    [InlineData(808d, 780d)] // 779.5 rounds half up
    [InlineData(807.5d, 779d)] // 779.0 exactly
    [InlineData(808.4d, 780d)] // 779.9
    [InlineData(807.9d, 779d)] // 779.4
    public void WindowCloseRect_FractionalWidth_RoundsHalfUp(double windowWidth, double expectedX)
    {
        UixRect r = UixModManagerLayout.WindowCloseRect(windowWidth);
        NearRect(R(expectedX, 4, 20, 20), r);
        Assert.Equal(MathF.Round(r.X), r.X);
        Assert.Equal(MathF.Round(r.Y), r.Y);
    }

    // Zero, negative, NaN and infinite widths count as 0: the close centres on CloseIconRect(0) = (-27, 5, 17, 17), i.e. (-28, 4).
    [Theory]
    [InlineData(0d)]
    [InlineData(-50d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void WindowCloseRect_InvalidWidth_DoesNotThrow_TreatedAsZero(double windowWidth)
    {
        UixRect r = UixModManagerLayout.WindowCloseRect(windowWidth);
        NearRect(R(-28, 4, 20, 20), r);
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y), $"non-finite {r}");
    }

    [Theory]
    [InlineData(920d)]
    [InlineData(1000d)]
    [InlineData(808.5d)]
    [InlineData(333.3d)]
    public void WindowCloseRect_IsCompactCloseCentredOnVanillaCloseIcon(double windowWidth)
    {
        UixRect r = UixModManagerLayout.WindowCloseRect(windowWidth);
        UixRect icon = UixWorldMapFrameLayout.CloseIconRect(windowWidth, 1f);
        Assert.Equal(UixCloseButtonStyles.CompactRect(icon.CenterX, icon.CenterY, 1f), r);
        Assert.Equal((float)UixModManagerLayout.CloseButtonSize, r.Width);
        Assert.Equal((float)UixModManagerLayout.CloseButtonSize, r.Height);
        Assert.Equal(UixCloseButtonStyles.CompactSize, (float)UixModManagerLayout.CloseButtonSize);
        // Whole-unit centring: the drawn centre is within half a unit of the icon's centre.
        Assert.True(Math.Abs(r.CenterX - icon.CenterX) <= 0.5f && Math.Abs(r.CenterY - icon.CenterY) <= 0.5f, $"{r} not centred on {icon}");
    }

    // ---------- OwnCloseHitRect (BetterMods' own X moved onto the close spot) ----------

    [Fact]
    public void OwnCloseHitRect_ComputeClose_Exact_CentreUnchanged()
    {
        UixRect close = R(882, -6, 20, 20);
        UixRect hit = UixModManagerLayout.OwnCloseHitRect(close);
        NearRect(R(880, -8, 24, 24), hit);
        Assert.Equal(close.CenterX, hit.CenterX, 3);
        Assert.Equal(close.CenterY, hit.CenterY, 3);
    }

    [Theory]
    [InlineData(882d, -6d, 20d, 20d)]
    [InlineData(0d, 0d, 20d, 20d)]
    [InlineData(10.5d, 3.25d, 14d, 14d)] // smaller than MinHit: padded
    [InlineData(-40d, 100d, 30d, 40d)] // larger than MinHit: still MinHit (centred)
    [InlineData(5d, 5d, 0d, 0d)]
    public void OwnCloseHitRect_AlwaysMinHitSquare_CentredOnClose(double x, double y, double w, double h)
    {
        UixRect close = R(x, y, w, h);
        UixRect hit = UixModManagerLayout.OwnCloseHitRect(close);
        Assert.Equal(UixCloseButtonStyles.MinHit, hit.Width);
        Assert.Equal(UixCloseButtonStyles.MinHit, hit.Height);
        Assert.Equal(24f, UixCloseButtonStyles.MinHit);
        Assert.Equal(close.CenterX, hit.CenterX, 3);
        Assert.Equal(close.CenterY, hit.CenterY, 3);
    }

    [Fact]
    public void OwnCloseHitRect_OfComputeClose_InsideTitleBarVertically_EndsBeforeItsRight()
    {
        UixModManagerFrame f = UixModManagerLayout.Compute(900, 600, 10, 10, 10, 0, 10);
        UixRect hit = UixModManagerLayout.OwnCloseHitRect(f.Close);
        NearRect(R(880, -8, 24, 24), hit);
        Assert.True(hit.Y >= f.TitleBar.Y - 1e-3f && hit.Bottom <= f.TitleBar.Bottom + 1e-3f, $"{hit} not vertically inside {f.TitleBar}");
        Assert.True(hit.Right <= f.TitleBar.Right + 1e-3f, $"{hit} ends past the title bar's right {f.TitleBar.Right}");
    }

    // ---------- TitleStrip ----------

    [Fact]
    public void TitleStrip_Exact()
    {
        UixModsTitleStrip s = UixModManagerLayout.TitleStrip(920, 10);
        Assert.Equal(22d, s.Shift, 6);
        NearRect(R(0, 0, 920, 26), s.TitleBar);
        NearRect(UixModManagerLayout.WindowCloseRect(920), s.Close);
        NearRect(R(892, 4, 20, 20), s.Close);
    }

    [Theory]
    [InlineData(0d, 32d)]
    [InlineData(10d, 22d)]
    [InlineData(26d, 6d)]
    [InlineData(31.5d, 0.5d)]
    [InlineData(32d, 0d)]
    [InlineData(40d, 0d)]
    [InlineData(100d, 0d)]
    public void TitleStrip_Shift_LandsTheContentOnDialogShellContentTop(double padTop, double expectedShift)
    {
        UixModsTitleStrip s = UixModManagerLayout.TitleStrip(800, padTop);
        Assert.Equal(expectedShift, s.Shift, 6);
        Assert.Equal(UixModManagerLayout.ContentTop(padTop), s.Shift, 6);
        if (padTop <= UixDialogShellLayout.ContentTop)
        {
            Assert.Equal((double)UixDialogShellLayout.ContentTop, padTop + s.Shift, 6);
        }
        else
        {
            Assert.Equal(0d, s.Shift);
        }
        // The shifted content starts where Compute's header row does (window y).
        UixModManagerFrame f = UixModManagerLayout.Compute(780, 600, 10, padTop, 10, 0, 10);
        Assert.Equal(padTop + f.Header.Y, padTop + s.Shift, 3);
    }

    [Theory]
    [InlineData(920d)]
    [InlineData(576d)]
    [InlineData(1000.5d)]
    [InlineData(48d)]
    public void TitleStrip_CloseInsideTheTitleBar(double windowWidth)
    {
        UixModsTitleStrip s = UixModManagerLayout.TitleStrip(windowWidth, 10);
        Assert.Equal(0f, s.TitleBar.X);
        Assert.Equal(0f, s.TitleBar.Y);
        Assert.Equal((float)UixModManagerLayout.TitleBarHeight, s.TitleBar.Height);
        Assert.True(s.TitleBar.Contains(s.Close), $"close {s.Close} outside the title bar {s.TitleBar}");
    }

    // NaN / infinite / negative widths count as 0 (bar 0 wide, close at WindowCloseRect(0)); NaN padTop counts as 0 (Shift 32).
    [Theory]
    [InlineData(double.NaN, 10d, 22d)]
    [InlineData(double.PositiveInfinity, 10d, 22d)]
    [InlineData(-100d, 10d, 22d)]
    [InlineData(920d, double.NaN, 32d)]
    [InlineData(double.NaN, double.NaN, 32d)]
    public void TitleStrip_InvalidInputs_DoNotThrow(double windowWidth, double padTop, double expectedShift)
    {
        UixModsTitleStrip s = UixModManagerLayout.TitleStrip(windowWidth, padTop);
        Assert.Equal(expectedShift, s.Shift, 6);
        float expectedWidth = double.IsFinite(windowWidth) && windowWidth > 0 ? (float)windowWidth : 0f;
        NearRect(R(0, 0, expectedWidth, 26), s.TitleBar);
        NearRect(UixModManagerLayout.WindowCloseRect(windowWidth), s.Close);
        Assert.True(float.IsFinite(s.Close.X) && float.IsFinite(s.Close.Y), $"non-finite close {s.Close}");
    }

    // ---------- TitleStripFits ----------

    // Fits when max(0, height) + max(0, shift) <= screen - 2 * max(0, margin).
    [Theory]
    [InlineData(510d, 22d, 600d, 32d, true)] // 532 <= 536
    [InlineData(520d, 22d, 600d, 32d, false)] // 542 > 536
    [InlineData(514d, 22d, 600d, 32d, true)] // 536 == 536 (boundary)
    [InlineData(515d, 22d, 600d, 32d, false)] // 537 > 536
    [InlineData(600d, -5d, 664d, 32d, true)] // negative shift counts as 0: 600 <= 600
    [InlineData(590d, 10d, 600d, -3d, true)] // negative margin counts as 0: 600 <= 600
    [InlineData(600d, 0d, 600d, 32d, false)] // no shift, window already overflows the margins
    [InlineData(700d, 0d, 600d, 0d, false)] // no shift, taller than the screen
    [InlineData(-50d, 22d, 600d, 32d, true)] // negative height counts as 0
    public void TitleStripFits(double windowHeight, double shift, double screenHeight, double minMargin, bool expected)
    {
        Assert.Equal(expected, UixModManagerLayout.TitleStripFits(windowHeight, shift, screenHeight, minMargin));
    }

    [Fact]
    public void TitleStripFits_AnyNonFiniteInput_False()
    {
        foreach (double bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Assert.False(UixModManagerLayout.TitleStripFits(bad, 22, 600, 32), $"windowHeight {bad}");
            Assert.False(UixModManagerLayout.TitleStripFits(510, bad, 600, 32), $"shift {bad}");
            Assert.False(UixModManagerLayout.TitleStripFits(510, 22, bad, 32), $"screenHeight {bad}");
            Assert.False(UixModManagerLayout.TitleStripFits(510, 22, 600, bad), $"minMargin {bad}");
        }
    }

    // ---------- OverlayCloseRect ----------

    // column = max(max(0, padRight), 20); x = W - column + floor((column - 20) / 2); y 0.
    [Theory]
    [InlineData(1000d, 20d, 980d)]
    [InlineData(1000d, 30d, 975d)]
    [InlineData(1000d, 10d, 980d)] // padding narrower than the button: column = 20
    [InlineData(1000d, 0d, 980d)]
    [InlineData(1000d, -5d, 980d)] // negative padding counts as 0
    [InlineData(1000d, double.NaN, 980d)]
    [InlineData(1000d, 21d, 979d)] // odd leftover: floor(0.5) = 0, the extra unit goes after the button
    [InlineData(1000d, 25d, 977d)]
    [InlineData(double.NaN, 20d, -20d)] // NaN width counts as 0
    [InlineData(double.PositiveInfinity, 20d, -20d)]
    [InlineData(-100d, 20d, -20d)]
    public void OverlayCloseRect_Exact(double windowWidth, double padRight, double expectedX)
    {
        NearRect(R(expectedX, 0, 20, 20), UixModManagerLayout.OverlayCloseRect(windowWidth, padRight));
    }

    [Fact]
    public void OverlayCloseRect_SizeIsCloseButtonSize_AndEndsInsideTheRightEdge()
    {
        float size = (float)UixModManagerLayout.CloseButtonSize;
        foreach (double w in new[] { 0d, 19d, 20d, 576d, 920d, 1000d, 1000.5d, 1234.25d })
        {
            foreach (double pr in new[] { -10d, 0d, 10d, 20d, 21d, 25.5d, 30d, 60d, 2000d })
            {
                UixRect r = UixModManagerLayout.OverlayCloseRect(w, pr);
                Assert.Equal(size, r.Width);
                Assert.Equal(size, r.Height);
                Assert.Equal(0f, r.Y);
                Assert.True(r.Right <= (float)w + 1e-3f, $"W {w}, padRight {pr}: {r} ends past the right edge");
            }
        }
    }

    // ---------- Fits ----------

    [Theory]
    [InlineData(575d, 1000d, 0d, 0d, false)] // narrower than MinContentWidth
    [InlineData(576d, 1000d, 0d, 0d, true)]
    [InlineData(576d, 334d, 0d, 0d, true)] // sidebar keeps exactly one profile (30)
    [InlineData(576d, 333d, 0d, 0d, false)]
    [InlineData(576d, 400d, 0d, 96d, true)] // list exactly MinListHeight (120)
    [InlineData(576d, 400d, 0d, 100d, false)] // notices push the list below 120
    [InlineData(576d, 324d, 10d, 0d, true)] // padTop 10 lifts everything by 10
    [InlineData(576d, 323d, 10d, 0d, false)]
    [InlineData(double.NaN, 1000d, 0d, 0d, false)]
    [InlineData(800d, double.NaN, 0d, 0d, false)]
    [InlineData(double.PositiveInfinity, 1000d, 0d, 0d, false)]
    [InlineData(800d, double.PositiveInfinity, 0d, 0d, false)]
    public void Fits(double w, double h, double padTop, double notices, bool expected)
    {
        Assert.Equal(expected, UixModManagerLayout.Fits(w, h, padTop, notices));
    }

    [Fact]
    public void Fits_ImpliesListAndProfileMinimums()
    {
        foreach (double h in new[] { 300d, 334d, 400d, 600d, 900d })
        {
            foreach (double notices in new[] { 0d, 40d, 120d })
            {
                if (!UixModManagerLayout.Fits(700, h, 0, notices))
                {
                    continue;
                }
                UixModManagerFrame f = UixModManagerLayout.Compute(700, h, 0, 0, 0, notices, 0);
                Assert.True(f.List.Height >= UixModManagerLayout.MinListHeight, $"h {h}, notices {notices}: list {f.List.Height}");
                UixModSidebarLayout s = UixModManagerLayout.Sidebar(f.Sidebar, 2, UixModManagerLayout.FitHintHeight);
                Assert.True(s.Profiles.Height >= UixModManagerLayout.ProfileItemHeight, $"h {h}: profiles {s.Profiles.Height}");
            }
        }
    }

    // ---------- Sidebar ----------

    [Fact]
    public void Sidebar_FewProfiles_ListAsTallAsItsItems_NewProfileRightUnder()
    {
        UixModSidebarLayout s = UixModManagerLayout.Sidebar(R(0, 100, 184, 400), 3, 32);
        NearRect(R(0, 100, 184, 18), s.GroupLabel);
        NearRect(R(0, 124, 184, 94), s.Profiles);
        NearRect(R(0, 224, 184, 28), s.NewProfile);
        NearRect(R(0, 366, 184, 32), s.Hint);
        NearRect(R(0, 404, 184, 28), s.Apply);
        NearRect(R(0, 438, 184, 28), s.Export);
        NearRect(R(0, 472, 184, 28), s.Import);
    }

    [Fact]
    public void Sidebar_ManyProfiles_ListCappedAboveTheHint()
    {
        UixModSidebarLayout s = UixModManagerLayout.Sidebar(R(0, 100, 184, 400), 10, 32);
        NearRect(R(0, 124, 184, 202), s.Profiles);
        NearRect(R(0, 332, 184, 28), s.NewProfile);
        Assert.Equal(s.Hint.Y - UixModManagerLayout.SidebarRowGap, s.NewProfile.Bottom, 3);
        Assert.Equal(500f, s.Import.Bottom);
    }

    [Fact]
    public void Sidebar_NoHint_ApplyRisesNothing_ListGetsTheRoom()
    {
        UixModSidebarLayout s = UixModManagerLayout.Sidebar(R(0, 100, 184, 400), 10, 0);
        Assert.Equal(0f, s.Hint.Height);
        Assert.Equal(s.Apply.Y, s.Hint.Y);
        NearRect(R(0, 124, 184, 240), s.Profiles);
        Assert.Equal(s.Apply.Y - UixModManagerLayout.SidebarRowGap, s.NewProfile.Bottom, 3);
    }

    [Fact]
    public void Sidebar_NoProfiles_EmptyList_NegativeHintTreatedAsNone()
    {
        UixModSidebarLayout s = UixModManagerLayout.Sidebar(R(0, 100, 184, 400), 0, -10);
        Assert.Equal(0f, s.Profiles.Height);
        Assert.Equal(130f, s.NewProfile.Y);
        Assert.Equal(0f, s.Hint.Height);
    }

    [Fact]
    public void Sidebar_TooShort_NoNegativeSizes()
    {
        UixModSidebarLayout s = UixModManagerLayout.Sidebar(R(0, 0, 184, 50), 5, 32);
        foreach (UixRect r in new[] { s.GroupLabel, s.Profiles, s.NewProfile, s.Hint, s.Apply, s.Export, s.Import })
        {
            Assert.True(r.Width >= 0 && r.Height >= 0, $"negative size {r}");
        }
        Assert.Equal(0f, s.Profiles.Height);
    }

    // ---------- Profiles ----------

    [Theory]
    [InlineData(-1, 0d)]
    [InlineData(0, 0d)]
    [InlineData(1, 30d)]
    [InlineData(2, 62d)]
    [InlineData(3, 94d)]
    [InlineData(10, 318d)]
    public void ProfileListHeight(int count, double expected)
    {
        Assert.Equal(expected, UixModManagerLayout.ProfileListHeight(count), 6);
    }

    [Fact]
    public void ProfileItem_PitchAndScroll()
    {
        Assert.Equal(new UixRect(0f, 0f, 184f, 30f), UixModManagerLayout.ProfileItem(0, 184, 0));
        Assert.Equal(new UixRect(0f, 54f, 184f, 30f), UixModManagerLayout.ProfileItem(2, 184, 10));
        Assert.Equal(new UixRect(0f, -32f, 100f, 30f), UixModManagerLayout.ProfileItem(0, 100, 32));
    }

    [Theory]
    [InlineData(0d, 0d, 3, 0)]
    [InlineData(29.9d, 0d, 3, 0)]
    [InlineData(30d, 0d, 3, -1)] // the 2 px gap
    [InlineData(31.5d, 0d, 3, -1)]
    [InlineData(32d, 0d, 3, 1)]
    [InlineData(93.9d, 0d, 3, 2)]
    [InlineData(94d, 0d, 3, -1)]
    [InlineData(96d, 0d, 3, -1)] // past the end
    [InlineData(0d, 32d, 3, 1)] // scrolled by one pitch
    [InlineData(-1d, 0d, 3, -1)]
    [InlineData(0d, -50d, 3, 0)] // negative scroll = 0
    [InlineData(0d, double.NaN, 3, 0)]
    [InlineData(double.NaN, 0d, 3, -1)]
    [InlineData(5d, 0d, 0, -1)]
    [InlineData(5d, 0d, -2, -1)]
    public void ProfileIndexAt(double y, double scroll, int count, int expected)
    {
        Assert.Equal(expected, UixModManagerLayout.ProfileIndexAt(y, scroll, count));
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(17d)]
    [InlineData(64d)]
    public void ProfileIndexAt_InsideEveryItem_RoundTripsProfileItem(double scroll)
    {
        for (int i = 0; i < 6; i++)
        {
            UixRect item = UixModManagerLayout.ProfileItem(i, 184, scroll);
            Assert.Equal(i, UixModManagerLayout.ProfileIndexAt(item.Y + 1, scroll, 6));
            Assert.Equal(i, UixModManagerLayout.ProfileIndexAt(item.Bottom - 0.5, scroll, 6));
        }
    }

    // ---------- Toolbar ----------

    [Fact]
    public void Toolbar_Wide_FilterAtPreferredWidth_SortAfterIt_CountAndBulkRight()
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(196, 58, 704, 28), 100);
        NearRect(R(875, 59.5, 25, 25), t.Bulk);
        NearRect(R(727, 58, 140, 28), t.Count);
        NearRect(R(196, 58, 240, 28), t.Filter);
        NearRect(R(444, 58, 100, 28), t.Sort);
    }

    [Theory]
    [InlineData(380d, 100d)]
    [InlineData(450d, 150d)]
    [InlineData(500d, 100d)]
    [InlineData(704d, 100d)]
    [InlineData(1200d, 180d)]
    public void Toolbar_NoOverlap_BulkFlushRight(double width, double sort)
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, width, 28), sort);
        Assert.Equal(10 + width, t.Bulk.Right, 3);
        Assert.Equal(10f, t.Filter.X);
        Assert.Equal(t.Filter.Right + UixModManagerLayout.Gap, t.Sort.X, 3);
        Assert.Equal(sort, t.Sort.Width, 3);
        Assert.True(t.Sort.Right + UixModManagerLayout.Gap <= t.Count.X + 1e-3f, $"sort {t.Sort} runs into the count {t.Count}");
        Assert.True(t.Count.Right + UixModManagerLayout.Gap <= t.Bulk.X + 1e-3f, $"count {t.Count} runs into the bulk box {t.Bulk}");
        Assert.True(t.Filter.Width <= UixModManagerLayout.FilterWidth + 1e-3f);
        Assert.True(t.Count.Width <= UixModManagerLayout.CountWidth + 1e-3f);
    }

    [Fact]
    public void Toolbar_NegativeOrNaNSort_ZeroWide()
    {
        Assert.Equal(0f, UixModManagerLayout.Toolbar(R(0, 0, 704, 28), -20).Sort.Width);
        Assert.Equal(0f, UixModManagerLayout.Toolbar(R(0, 0, 704, 28), double.NaN).Sort.Width);
        Assert.Equal(240f, UixModManagerLayout.Toolbar(R(0, 0, 704, 28), double.NaN).Filter.Width);
    }

    /// <summary>Case 1, below the cap: shared 500-25-100-24 = 351, count keeps 140, filter takes the rest (211).</summary>
    [Fact]
    public void Toolbar_Case1_CountPreferred_FilterTakesTheRestUncapped()
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, 500, 28), 100);
        Assert.Equal(211f, t.Filter.Width, 3);
        Assert.Equal(140f, t.Count.Width, 3);
        NearRect(R(10, 0, 211, 28), t.Filter);
        NearRect(R(229, 0, 100, 28), t.Sort);
        NearRect(R(337, 0, 140, 28), t.Count);
        NearRect(R(485, 1.5, 25, 25), t.Bulk);
    }

    /// <summary>
    /// Case 2: shared 380-25-100-24 = 231, preferred count min(140, 380/3) leaves 104 &lt; 120, so the filter keeps exactly 120 and
    /// the count shrinks to 111; sort and count sit exactly one gap apart.
    /// </summary>
    [Fact]
    public void Toolbar_Case2_FilterKeepsMin_CountGivesWay_SortAdjacentToCount()
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, 380, 28), 100);
        Assert.Equal((float)UixModManagerLayout.MinFilterWidth, t.Filter.Width, 3);
        Assert.Equal(111f, t.Count.Width, 3);
        NearRect(R(10, 0, 120, 28), t.Filter);
        NearRect(R(138, 0, 100, 28), t.Sort);
        NearRect(R(246, 0, 111, 28), t.Count);
        NearRect(R(365, 1.5, 25, 25), t.Bulk);
        Assert.Equal(t.Count.X, t.Sort.Right + UixModManagerLayout.Gap, 3);
        Assert.Equal(t.Bulk.X, t.Count.Right + UixModManagerLayout.Gap, 3);
    }

    /// <summary>Case 3: shared 380-25-250-24 = 81 &lt; 120: count 0 wide, filter takes all 81; sort stays 250 and meets the count.</summary>
    [Fact]
    public void Toolbar_Case3_CountZero_FilterTakesWhatIsLeft()
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, 380, 28), 250);
        Assert.Equal(0f, t.Count.Width);
        Assert.Equal(81f, t.Filter.Width, 3);
        Assert.Equal(250f, t.Sort.Width, 3);
        NearRect(R(10, 0, 81, 28), t.Filter);
        NearRect(R(99, 0, 250, 28), t.Sort);
        NearRect(R(357, 0, 0, 28), t.Count);
        Assert.Equal(t.Count.X, t.Sort.Right + UixModManagerLayout.Gap, 3);
        Assert.Equal(t.Bulk.X, t.Count.Right + UixModManagerLayout.Gap, 3);
    }

    /// <summary>Case 3 with a sort wider than the toolbar can hold (shared 380-25-400-24 = -69): filter and count are 0, sort never shrinks.</summary>
    [Fact]
    public void Toolbar_Case3_SharedNegative_FilterZero_SortNotShrunk()
    {
        UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, 380, 28), 400);
        Assert.Equal(0f, t.Filter.Width);
        Assert.Equal(0f, t.Count.Width);
        Assert.Equal(400f, t.Sort.Width, 3);
        Assert.Equal(18f, t.Sort.X, 3);
        Assert.Equal(390f, t.Bulk.Right, 3);
    }

    /// <summary>
    /// Over every main-area width from the minimum (380) to 1200: the filter never goes below <see cref="UixModManagerLayout.MinFilterWidth"/>
    /// while filter + count have that much room, never exceeds the cap, and filter + count use exactly the shared width.
    /// </summary>
    [Theory]
    [InlineData(60d)]
    [InlineData(100d)]
    [InlineData(150d)]
    [InlineData(200d)]
    public void Toolbar_Invariant_FilterKeepsMinWheneverSharedAllows(double sort)
    {
        for (double width = UixModManagerLayout.MinMainWidth; width <= 1200; width += 1)
        {
            UixModToolbarLayout t = UixModManagerLayout.Toolbar(R(10, 0, width, 28), sort);
            double shared = width - UixModManagerLayout.BulkToggleSize - sort - 3 * UixModManagerLayout.Gap;
            if (shared >= UixModManagerLayout.MinFilterWidth)
            {
                Assert.True(t.Filter.Width >= UixModManagerLayout.MinFilterWidth - 1e-3f, $"width {width}, sort {sort}: filter {t.Filter.Width}");
            }
            Assert.True(t.Filter.Width <= UixModManagerLayout.FilterWidth + 1e-3f, $"width {width}: filter {t.Filter.Width}");
            Assert.True(t.Count.Width <= Math.Min(UixModManagerLayout.CountWidth, width / 3) + 1e-3f, $"width {width}: count {t.Count.Width}");
            Assert.Equal(sort, t.Sort.Width, 3);
            Assert.True(t.Sort.Right + UixModManagerLayout.Gap <= t.Count.X + 1e-2f, $"width {width}, sort {sort}: sort {t.Sort} runs into the count {t.Count}");
            Assert.True(t.Count.Right + UixModManagerLayout.Gap <= t.Bulk.X + 1e-2f, $"width {width}: count runs into the bulk box");
            if (shared >= 0 && t.Filter.Width < UixModManagerLayout.FilterWidth - 1e-3f)
            {
                // Below the cap nothing is left over: filter + count fill the shared width.
                Assert.Equal(shared, t.Filter.Width + t.Count.Width, 2);
            }
        }
    }

    // ---------- PackRight / PackLeft ----------

    [Fact]
    public void PackRight_FirstIsRightmost_VerticallyCentred()
    {
        IReadOnlyList<UixRect> r = UixModManagerLayout.PackRight(R(0, 0, 300, 30), new[] { 50d, 80d }, 6, 20);
        Assert.Equal(new[] { new UixRect(250f, 5f, 50f, 20f), new UixRect(164f, 5f, 80f, 20f) }, r);
    }

    [Fact]
    public void PackLeft_FirstIsLeftmost_VerticallyCentred()
    {
        IReadOnlyList<UixRect> r = UixModManagerLayout.PackLeft(R(10, 0, 300, 30), new[] { 50d, 80d }, 6, 20);
        Assert.Equal(new[] { new UixRect(10f, 5f, 50f, 20f), new UixRect(66f, 5f, 80f, 20f) }, r);
    }

    [Fact]
    public void Pack_InvalidWidthsAndGap_TreatedAsZero_EmptyStaysEmpty()
    {
        IReadOnlyList<UixRect> right = UixModManagerLayout.PackRight(R(0, 0, 100, 20), new[] { -5d, double.NaN, 10d }, -3, 20);
        Assert.Equal(new[] { new UixRect(100f, 0f, 0f, 20f), new UixRect(100f, 0f, 0f, 20f), new UixRect(90f, 0f, 10f, 20f) }, right);
        IReadOnlyList<UixRect> left = UixModManagerLayout.PackLeft(R(0, 0, 100, 20), new[] { double.PositiveInfinity, 10d }, double.NaN, 20);
        Assert.Equal(new[] { new UixRect(0f, 0f, 0f, 20f), new UixRect(0f, 0f, 10f, 20f) }, left);
        Assert.Empty(UixModManagerLayout.PackRight(R(0, 0, 100, 20), Array.Empty<double>(), 6, 20));
        Assert.Empty(UixModManagerLayout.PackLeft(R(0, 0, 100, 20), Array.Empty<double>(), 6, 20));
    }

    [Fact]
    public void Pack_NullWidths_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModManagerLayout.PackRight(R(0, 0, 1, 1), null!, 0, 0));
        Assert.Throws<ArgumentNullException>(() => UixModManagerLayout.PackLeft(R(0, 0, 1, 1), null!, 0, 0));
    }

    // ---------- ChipsThatFit ----------

    [Theory]
    [InlineData(118d, 2)] // 50 + 8 + 60 = 118: exact fit
    [InlineData(117.9d, 1)]
    [InlineData(1000d, 3)]
    [InlineData(49d, 0)]
    [InlineData(0d, 0)]
    public void ChipsThatFit(double rowWidth, int expected)
    {
        Assert.Equal(expected, UixModManagerLayout.ChipsThatFit(new[] { 50d, 60d, 70d }, rowWidth));
    }

    [Fact]
    public void ChipsThatFit_IsAPrefix_ASmallChipAfterAMissIsNotShown()
    {
        Assert.Equal(1, UixModManagerLayout.ChipsThatFit(new[] { 50d, 200d, 10d }, 100));
    }

    [Fact]
    public void ChipsThatFit_Empty_Zero_Null_Throws()
    {
        Assert.Equal(0, UixModManagerLayout.ChipsThatFit(Array.Empty<double>(), 100));
        Assert.Throws<ArgumentNullException>(() => UixModManagerLayout.ChipsThatFit(null!, 100));
    }

    // ---------- ButtonWidth ----------

    [Theory]
    [InlineData(50d, 74d)]
    [InlineData(50.2d, 75d)]
    [InlineData(0d, 24d)]
    [InlineData(-5d, 24d)]
    [InlineData(double.NaN, 24d)]
    public void ButtonWidth(double label, double expected)
    {
        Assert.Equal(expected, UixModManagerLayout.ButtonWidth(label), 6);
    }
}

/// <summary>One mod row of the mod manager layout (<see cref="UixModRowLayout"/>).</summary>
public class UixModRowLayoutTests
{
    [Theory]
    [InlineData(0d, 52d)]
    [InlineData(4d, 44d)]
    [InlineData(-3d, 52d)]
    [InlineData(26d, 1d)] // never below 1
    [InlineData(30d, 1d)]
    [InlineData(double.NaN, 52d)] // non-finite padding = 0
    [InlineData(double.PositiveInfinity, 52d)]
    [InlineData(double.NegativeInfinity, 52d)]
    public void CellFixedHeight(double padY, double expected)
    {
        Assert.Equal(expected, UixModRowLayout.CellFixedHeight(padY), 6);
    }

    [Fact]
    public void CellFixedHeight_PlusPaddingIsTheRowHeight()
    {
        Assert.Equal(UixModRowLayout.RowHeight, UixModRowLayout.CellFixedHeight(4) + 2 * 4, 6);
    }

    [Fact]
    public void Compute_Exact()
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        Assert.Equal(new UixRect(552f, 0f, 40f, 52f), p.Switch);
        Assert.Equal(new UixRect(478f, 15f, 64f, 22f), p.Version);
        Assert.Equal(new UixRect(440f, 12f, 28f, 28f), p.Menu);
        Assert.Equal(new UixRect(6f, 6f, 40f, 40f), p.Icon);
        Assert.Equal(new UixRect(56f, 0f, 374f, 52f), p.Text);
        Assert.Equal(17d, p.TitleCentreY, 6);
        Assert.Equal(35d, p.SubCentreY, 6);
    }

    [Theory]
    [InlineData(600d, 52d, 4d)]
    [InlineData(800d, 52d, 0d)]
    [InlineData(450d, 60d, 7d)]
    public void Compute_ColumnsLeftToRight_NoOverlap(double w, double h, double padX)
    {
        UixModRowParts p = UixModRowLayout.Compute(w, h, padX);
        Assert.True(p.Icon.Right + UixModRowLayout.ColumnGap <= p.Text.X + 1e-3f);
        Assert.True(p.Text.Right + UixModRowLayout.ColumnGap <= p.Menu.X + 1e-3f);
        Assert.True(p.Menu.Right + UixModRowLayout.ColumnGap <= p.Version.X + 1e-3f);
        Assert.True(p.Version.Right + UixModRowLayout.ColumnGap <= p.Switch.X + 1e-3f);
        // Vertically centred controls.
        Assert.Equal(h / 2, p.Icon.Y + p.Icon.Height / 2, 3);
        Assert.Equal(h / 2, p.Menu.Y + p.Menu.Height / 2, 3);
        Assert.Equal(h / 2, p.Version.Y + p.Version.Height / 2, 3);
        Assert.Equal(h, p.Switch.Height, 3);
        Assert.True(p.TitleCentreY < h / 2 && p.SubCentreY > h / 2);
    }

    /// <summary>The switch column is exactly vanilla's on/off click zone: right of the inner width minus 40 px.</summary>
    [Theory]
    [InlineData(600d, 4d)]
    [InlineData(500d, 0d)]
    [InlineData(812d, 7.5d)]
    public void SwitchColumn_EqualsVanillasRight40pxZone(double outerWidth, double padX)
    {
        double inner = outerWidth - 2 * padX;
        double split = UixModRowLayout.ClickSplit(outerWidth, padX);
        Assert.Equal(inner - 40, split, 6);
        Assert.Equal(40d, UixModRowLayout.SwitchColumn);
        Assert.Equal(UixModCardLayout.SwitchColumn, UixModRowLayout.SwitchColumn);
        Assert.Equal(UixModCardLayout.ClickSplit(inner, 1d), split, 6);
        UixModRowParts p = UixModRowLayout.Compute(outerWidth, 52, padX);
        Assert.Equal(split, p.Switch.X, 3);
        Assert.Equal(40f, p.Switch.Width);
        Assert.Equal(inner, p.Switch.Right, 3);
    }

    [Theory]
    [InlineData(600d, 4d, 552d)]
    [InlineData(600d, -4d, 560d)] // negative padding = 0
    [InlineData(30d, 0d, -10d)]
    [InlineData(0d, 0d, -40d)]
    [InlineData(double.NaN, 6d, -40d)] // non-finite width = 0
    [InlineData(double.PositiveInfinity, 6d, -40d)]
    [InlineData(double.NegativeInfinity, 6d, -40d)]
    [InlineData(500d, double.NaN, 460d)] // non-finite padding = 0
    [InlineData(500d, double.PositiveInfinity, 460d)]
    public void ClickSplit(double outer, double padX, double expected)
    {
        Assert.Equal(expected, UixModRowLayout.ClickSplit(outer, padX), 6);
    }

    [Theory]
    [InlineData(double.NaN, double.NaN, double.NaN)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity)]
    [InlineData(double.NaN, double.PositiveInfinity, double.NegativeInfinity)]
    public void Compute_NonFiniteInputs_AllFinite_TreatedAsZero(double w, double h, double padX)
    {
        UixModRowParts p = UixModRowLayout.Compute(w, h, padX);
        foreach (UixRect r in new[] { p.Icon, p.Text, p.Menu, p.Version, p.Switch })
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), $"non-finite {r}");
            Assert.True(r.Width >= 0 && r.Height >= 0, $"negative size {r}");
        }
        Assert.True(double.IsFinite(p.TitleCentreY) && double.IsFinite(p.SubCentreY));
        Assert.Equal(-9d, p.TitleCentreY, 6);
        Assert.Equal(9d, p.SubCentreY, 6);
        Assert.Equal(-40f, p.Switch.X, 3);
        Assert.Equal(0f, p.Switch.Height);
        Assert.Equal(UixModRowLayout.Compute(0, 0, 0), p);
    }

    [Fact]
    public void Compute_Narrow_TextCollapses_NoNegativeSizes()
    {
        UixModRowParts p = UixModRowLayout.Compute(100, 52, 4);
        Assert.Equal(0f, p.Text.Width);
        foreach (UixRect r in new[] { p.Icon, p.Text, p.Menu, p.Version, p.Switch })
        {
            Assert.True(r.Width >= 0 && r.Height >= 0, $"negative size {r}");
        }
        Assert.Equal(0f, UixModRowLayout.Compute(-10, -10, 0).Switch.Height);
    }

    // ---------- VersionTrigger / BadgeWidth ----------

    private static readonly UixRect Column = new(478f, 15f, 64f, 22f);

    [Theory]
    [InlineData(30d, true, 486f, 56f)] // 30 + 12 + 14
    [InlineData(30d, false, 500f, 42f)] // 30 + 12
    [InlineData(30.2d, false, 499f, 43f)] // rounded up
    [InlineData(100d, true, 478f, 64f)] // capped at the column
    [InlineData(-5d, false, 530f, 12f)]
    public void VersionTrigger_RightAligned_CappedAtTheColumn(double text, bool picker, float x, float w)
    {
        UixRect r = UixModRowLayout.VersionTrigger(Column, text, picker);
        Assert.Equal(new UixRect(x, 15f, w, 22f), r);
        Assert.Equal(Column.Right, r.Right, 3);
    }

    // ---------- VersionHit (ST-03 / D27: grown to 24, kept within half a ColumnGap of the column) ----------

    private static readonly UixRect HitColumn = new(100f, 13f, 64f, 22f);

    [Fact]
    public void VersionHit_WideTrigger_GrowsVerticallyTo24()
    {
        Assert.Equal(new UixRect(108f, 12f, 56f, 24f), UixModRowLayout.VersionHit(new UixRect(108f, 13f, 56f, 22f), HitColumn));
    }

    [Fact]
    public void VersionHit_NarrowTrigger_SlidesInwardInsteadOfCrossingHalfGap()
    {
        Assert.Equal(new UixRect(145f, 12f, 24f, 24f), UixModRowLayout.VersionHit(new UixRect(152f, 13f, 12f, 22f), HitColumn));
    }

    [Fact]
    public void VersionHit_EmptyTrigger_Unchanged()
    {
        Assert.Equal(default(UixRect), UixModRowLayout.VersionHit(default, HitColumn));
        var zeroWide = new UixRect(164f, 13f, 0f, 22f);
        Assert.Equal(zeroWide, UixModRowLayout.VersionHit(zeroWide, HitColumn));
    }

    [Fact]
    public void VersionHit_LargeTrigger_Unchanged()
    {
        var big = new UixRect(100f, 10f, 64f, 30f);
        Assert.Equal(big, UixModRowLayout.VersionHit(big, new UixRect(100f, 10f, 64f, 30f)));
    }

    [Theory]
    [InlineData(-5d, false)]
    [InlineData(0d, true)]
    [InlineData(4d, false)]
    [InlineData(12.5d, false)]
    [InlineData(20d, true)]
    [InlineData(30d, true)]
    [InlineData(30d, false)]
    [InlineData(100d, true)]
    public void VersionHit_ContainsTriggerAndStaysWithinHalfGap(double text, bool picker)
    {
        UixRect trigger = UixModRowLayout.VersionTrigger(HitColumn, text, picker);
        UixRect hit = UixModRowLayout.VersionHit(trigger, HitColumn);
        Assert.True(hit.Contains(trigger), $"hit {hit} does not contain trigger {trigger}");
        Assert.True(hit.X >= 95f - 1e-3f && hit.Right <= 169f + 1e-3f, $"hit {hit} leaves x [95, 169]");
        Assert.True(hit.Height >= 24f - 1e-3f, $"hit {hit} shorter than 24");
        Assert.True(hit.Width >= 24f - 1e-3f, $"hit {hit} narrower than 24");
    }

    [Theory]
    [InlineData(20d, 32d)]
    [InlineData(20.1d, 33d)]
    [InlineData(0d, 12d)]
    [InlineData(-1d, 12d)]
    public void BadgeWidth(double text, double expected)
    {
        Assert.Equal(expected, UixModRowLayout.BadgeWidth(text), 6);
    }

    [Fact]
    public void IconButtonGap_Is6()
    {
        Assert.Equal(6d, UixModRowLayout.IconButtonGap);
    }

    [Theory]
    [InlineData(0, 406f)]
    [InlineData(1, 372f)]
    [InlineData(2, 338f)]
    public void IconButton_PackedLeftOfTheMenu_SameSquare(int index, float expectedX)
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        UixRect b = UixModRowLayout.IconButton(p, index);
        Assert.Equal(new UixRect(expectedX, p.Menu.Y, p.Menu.Width, p.Menu.Height), b);
        Assert.Equal((float)(p.Menu.X - (index + 1) * (UixModRowLayout.MenuSize + UixModRowLayout.IconButtonGap)), b.X);
        Assert.Equal((float)UixModRowLayout.MenuSize, b.Width);
        Assert.Equal((float)UixModRowLayout.MenuSize, b.Height);
    }

    [Fact]
    public void IconButton_GapBetweenNeighboursAndToTheMenu()
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        UixRect b0 = UixModRowLayout.IconButton(p, 0);
        UixRect b1 = UixModRowLayout.IconButton(p, 1);
        Assert.Equal((float)UixModRowLayout.IconButtonGap, p.Menu.X - b0.Right, 3);
        Assert.Equal((float)UixModRowLayout.IconButtonGap, b0.X - b1.Right, 3);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    public void IconButton_NegativeIndex_CountsAsZero(int index)
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        Assert.Equal(UixModRowLayout.IconButton(p, 0), UixModRowLayout.IconButton(p, index));
    }

    [Fact]
    public void IconButton_NullParts_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModRowLayout.IconButton(null!, 0));
        Assert.Throws<ArgumentNullException>(() => UixModRowLayout.WithIconButtons(null!, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void WithIconButtons_None_ReturnsTheSameParts(int count)
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        Assert.Same(p, UixModRowLayout.WithIconButtons(p, count));
    }

    [Theory]
    [InlineData(1, 340f)]
    [InlineData(2, 306f)]
    public void WithIconButtons_TextEndsColumnGapBeforeTheLeftmostButton(int count, float expectedWidth)
    {
        UixModRowParts p = UixModRowLayout.Compute(600, 52, 4);
        UixModRowParts q = UixModRowLayout.WithIconButtons(p, count);
        Assert.Equal(new UixRect(p.Text.X, p.Text.Y, expectedWidth, p.Text.Height), q.Text);
        UixRect leftmost = UixModRowLayout.IconButton(p, count - 1);
        Assert.Equal((float)UixModRowLayout.ColumnGap, leftmost.X - q.Text.Right, 3);
        // Only the text column changes.
        Assert.Equal(p with { Text = q.Text }, q);
    }

    [Theory]
    [InlineData(100d, 1)]
    [InlineData(100d, 5)]
    [InlineData(600d, 50)]
    [InlineData(0d, 3)]
    public void WithIconButtons_TextWidthNeverNegative(double width, int count)
    {
        UixModRowParts q = UixModRowLayout.WithIconButtons(UixModRowLayout.Compute(width, 52, 4), count);
        Assert.True(q.Text.Width >= 0f, $"text {q.Text}");
    }
}

/// <summary>The filter chips' logic (<see cref="UixModListFilter"/>, <see cref="UixModChip"/>, <see cref="UixTriState"/>).</summary>
public class UixModListFilterTests
{
    private static readonly UixModFacts OnCode = new(Enabled: true, HasUpdate: false, IsCode: true, IsContent: false);
    private static readonly UixModFacts OffContentUpdate = new(Enabled: false, HasUpdate: true, IsCode: false, IsContent: true);
    private static readonly UixModFacts OnBoth = new(Enabled: true, HasUpdate: true, IsCode: true, IsContent: true);
    private static readonly UixModFacts OffNone = new(Enabled: false, HasUpdate: false, IsCode: false, IsContent: false);

    [Fact]
    public void Chips_AllSix_InDisplayOrder()
    {
        Assert.Equal(
            new[] { UixModChip.All, UixModChip.Enabled, UixModChip.Disabled, UixModChip.Updates, UixModChip.Code, UixModChip.Content },
            UixModListFilter.Chips);
    }

    [Fact]
    public void Matches_PerChip()
    {
        foreach (UixModFacts m in new[] { OnCode, OffContentUpdate, OnBoth, OffNone })
        {
            Assert.True(UixModListFilter.Matches(UixModChip.All, m));
            Assert.Equal(m.Enabled, UixModListFilter.Matches(UixModChip.Enabled, m));
            Assert.Equal(!m.Enabled, UixModListFilter.Matches(UixModChip.Disabled, m));
            Assert.Equal(m.HasUpdate, UixModListFilter.Matches(UixModChip.Updates, m));
            Assert.Equal(m.IsCode, UixModListFilter.Matches(UixModChip.Code, m));
            Assert.Equal(m.IsContent, UixModListFilter.Matches(UixModChip.Content, m));
            Assert.True(UixModListFilter.Matches((UixModChip)99, m));
        }
    }

    private static readonly (string Name, UixModFacts Facts)[] Rows =
    {
        ("a", OnCode), ("b", OffContentUpdate), ("c", OnBoth), ("d", OffNone),
    };

    [Theory]
    [InlineData(UixModChip.All, "abcd")]
    [InlineData(UixModChip.Enabled, "ac")]
    [InlineData(UixModChip.Disabled, "bd")]
    [InlineData(UixModChip.Updates, "bc")]
    [InlineData(UixModChip.Code, "ac")]
    [InlineData(UixModChip.Content, "bc")]
    public void Apply_KeepsTheOrder(UixModChip chip, string expected)
    {
        List<(string Name, UixModFacts Facts)> shown = UixModListFilter.Apply(Rows, r => r.Facts, chip);
        Assert.Equal(expected, string.Concat(shown.Select(r => r.Name)));
    }

    [Fact]
    public void Apply_All_ReturnsANewList_EmptyStaysEmpty()
    {
        var source = new List<int> { 1, 2, 3 };
        List<int> all = UixModListFilter.Apply(source, _ => OffNone, UixModChip.All);
        Assert.Equal(source, all);
        Assert.NotSame(source, all);
        Assert.Empty(UixModListFilter.Apply(Array.Empty<int>(), _ => OnBoth, UixModChip.Updates));
        Assert.Empty(UixModListFilter.Apply(source, _ => OffNone, UixModChip.Enabled));
    }

    [Fact]
    public void Apply_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixModListFilter.Apply<int>(null!, _ => OnBoth, UixModChip.All));
        Assert.Throws<ArgumentNullException>(() => UixModListFilter.Apply(new[] { 1 }, null!, UixModChip.All));
    }

    [Fact]
    public void Counts_PerChip_IndexedByEnumValue()
    {
        int[] counts = UixModListFilter.Counts(Rows.Select(r => r.Facts));
        Assert.Equal(6, counts.Length);
        Assert.Equal(4, counts[(int)UixModChip.All]);
        Assert.Equal(2, counts[(int)UixModChip.Enabled]);
        Assert.Equal(2, counts[(int)UixModChip.Disabled]);
        Assert.Equal(2, counts[(int)UixModChip.Updates]);
        Assert.Equal(2, counts[(int)UixModChip.Code]);
        Assert.Equal(2, counts[(int)UixModChip.Content]);
    }

    [Fact]
    public void Counts_EqualTheApplyCounts_EnabledPlusDisabledIsAll()
    {
        UixModFacts[] mods = { OnCode, OnCode, OffContentUpdate, OnBoth, OffNone, OnBoth, OffNone };
        int[] counts = UixModListFilter.Counts(mods);
        foreach (UixModChip chip in UixModListFilter.Chips)
        {
            Assert.Equal(UixModListFilter.Apply(mods, m => m, chip).Count, counts[(int)chip]);
        }
        Assert.Equal(counts[(int)UixModChip.All], counts[(int)UixModChip.Enabled] + counts[(int)UixModChip.Disabled]);
    }

    [Fact]
    public void Counts_Empty_AllZero_Null_Throws()
    {
        Assert.Equal(new int[6], UixModListFilter.Counts(Array.Empty<UixModFacts>()));
        Assert.Throws<ArgumentNullException>(() => UixModListFilter.Counts(null!));
    }

    [Theory]
    [InlineData(UixModChip.All, UixModChip.Updates, UixModChip.Updates)]
    [InlineData(UixModChip.Enabled, UixModChip.Disabled, UixModChip.Disabled)]
    [InlineData(UixModChip.Enabled, UixModChip.Enabled, UixModChip.Enabled)] // clicking the selected chip keeps it
    [InlineData(UixModChip.Code, UixModChip.All, UixModChip.All)]
    [InlineData(UixModChip.Code, (UixModChip)99, UixModChip.Code)] // unknown chip ignored
    [InlineData(UixModChip.Content, (UixModChip)(-1), UixModChip.Content)]
    public void Select_SingleSelection(UixModChip current, UixModChip clicked, UixModChip expected)
    {
        Assert.Equal(expected, UixModListFilter.Select(current, clicked));
    }

    [Theory]
    [InlineData(0, 0, UixTriState.None)] // empty list
    [InlineData(3, 0, UixTriState.None)]
    [InlineData(0, 5, UixTriState.None)]
    [InlineData(-1, 5, UixTriState.None)]
    [InlineData(1, 5, UixTriState.Some)]
    [InlineData(4, 5, UixTriState.Some)]
    [InlineData(5, 5, UixTriState.All)]
    [InlineData(1, 1, UixTriState.All)]
    [InlineData(6, 5, UixTriState.All)]
    [InlineData(2, -3, UixTriState.None)]
    public void BulkState(int on, int total, UixTriState expected)
    {
        Assert.Equal(expected, UixModListFilter.BulkState(on, total));
    }
}

/// <summary>Sorting BetterMods' card buttons into the row's menu and badges (<see cref="UixModCardActions"/>).</summary>
public class UixModCardActionsTests
{
    [Theory]
    [InlineData("Settings", UixModCardActionKind.Settings)]
    [InlineData("  Settings  ", UixModCardActionKind.Settings)]
    [InlineData("settings", UixModCardActionKind.Other)] // case-sensitive (BetterMods' own labels)
    [InlineData("Open mod page", UixModCardActionKind.OpenPage)]
    [InlineData("Add Shortcut", UixModCardActionKind.AddShortcut)]
    [InlineData("Fix dependencies", UixModCardActionKind.FixDependencies)]
    [InlineData("Fixing...", UixModCardActionKind.FixDependencies)]
    [InlineData("Update to 1.2.7", UixModCardActionKind.Update)]
    [InlineData("1.2.7 available", UixModCardActionKind.Update)]
    [InlineData("Updating...", UixModCardActionKind.Update)]
    [InlineData("Copy Steam launch options", UixModCardActionKind.CopySteamOptions)]
    [InlineData("Copy Steam options", UixModCardActionKind.CopySteamOptions)] // the shorter label of a classic card
    [InlineData("Purge unused versions", UixModCardActionKind.PurgeVersions)]
    [InlineData("Purge unused versions of Stone Quarry?", UixModCardActionKind.Other)] // the question, not the button
    [InlineData("Purge", UixModCardActionKind.Other)]
    [InlineData("Delete", UixModCardActionKind.Other)]
    [InlineData("", UixModCardActionKind.Other)]
    [InlineData("   ", UixModCardActionKind.Other)]
    [InlineData(null, UixModCardActionKind.Other)]
    public void Classify(string? label, UixModCardActionKind expected)
    {
        Assert.Equal(expected, UixModCardActions.Classify(label));
    }

    [Theory]
    [InlineData("Update to 1.2.7", "1.2.7")]
    [InlineData("1.2.7 available", "1.2.7")]
    [InlineData("  Update to  1.3.0-rc.1 ", "1.3.0-rc.1")]
    [InlineData(" 2.0.0 available ", "2.0.0")]
    [InlineData("Update to", null)]
    [InlineData("Update to   ", null)]
    [InlineData(" available", null)]
    [InlineData("Updating...", null)]
    [InlineData("Settings", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void UpdateVersion(string? label, string? expected)
    {
        Assert.Equal(expected, UixModCardActions.UpdateVersion(label));
    }

    [Fact]
    public void MenuOrder_EssentialFirst_ThenSettingsPageShortcut_ThenTheRest()
    {
        UixModCardActionKind[] order =
        {
            UixModCardActionKind.Update, UixModCardActionKind.FixDependencies, UixModCardActionKind.Settings, UixModCardActionKind.OpenPage,
            UixModCardActionKind.AddShortcut, UixModCardActionKind.Other,
        };
        for (int i = 1; i < order.Length; i++)
        {
            Assert.True(UixModCardActions.MenuOrder(order[i - 1]) < UixModCardActions.MenuOrder(order[i]), $"{order[i - 1]} before {order[i]}");
        }
        Assert.Equal(UixModCardActions.MenuOrder(UixModCardActionKind.Other), UixModCardActions.MenuOrder((UixModCardActionKind)99));
    }

    [Fact]
    public void MenuEntries_FramedOnly_SortedStably()
    {
        string[] labels = { "Settings", "Open mod page", "1.2.7 available", "Update to 1.2.7", "Custom A", "Fix dependencies", "Custom B" };
        bool[] framed = { true, true, false, true, true, true, true };
        Assert.Equal(new[] { 3, 5, 0, 1, 4, 6 }, UixModCardActions.MenuEntries(labels, framed));
    }

    [Fact]
    public void MenuEntries_NoFramed_Empty_MismatchedLengths_ShorterWins()
    {
        Assert.Empty(UixModCardActions.MenuEntries(new[] { "Settings", "1.0 available" }, new[] { false, false }));
        Assert.Empty(UixModCardActions.MenuEntries(Array.Empty<string>(), Array.Empty<bool>()));
        Assert.Equal(new[] { 1, 0 }, UixModCardActions.MenuEntries(new[] { "Settings", "Update to 2", "Add Shortcut" }, new[] { true, true }));
        Assert.Equal(new[] { 0 }, UixModCardActions.MenuEntries(new[] { "Settings" }, new[] { true, true, true }));
    }

    [Fact]
    public void MenuEntries_NullLabelInList_IsOther_NullLists_Throw()
    {
        Assert.Equal(new[] { 1, 0 }, UixModCardActions.MenuEntries(new string[] { null!, "Settings" }, new[] { true, true }));
        Assert.Throws<ArgumentNullException>(() => UixModCardActions.MenuEntries(null!, new[] { true }));
        Assert.Throws<ArgumentNullException>(() => UixModCardActions.MenuEntries(new[] { "x" }, null!));
    }

    // ---------- BetterMods' language-free data goes before the label ----------

    [Theory]
    [InlineData("Update", UixModCardActionKind.Update)]
    [InlineData("FixDependencies", UixModCardActionKind.FixDependencies)]
    [InlineData("Settings", UixModCardActionKind.Settings)]
    [InlineData("OpenPage", UixModCardActionKind.OpenPage)]
    [InlineData("AddShortcut", UixModCardActionKind.AddShortcut)]
    [InlineData("Other", null)]
    [InlineData("CopySteamOptions", UixModCardActionKind.CopySteamOptions)]
    [InlineData("PurgeVersions", UixModCardActionKind.PurgeVersions)]
    [InlineData("SomethingNew", null)]
    [InlineData("update", null)] // case-sensitive (an enum member name)
    [InlineData("", null)]
    [InlineData(null, null)]
    public void MapKind(string? name, UixModCardActionKind? expected)
        => Assert.Equal(expected, UixModCardActions.MapKind(name));

    [Fact]
    public void Classify_KnownKindWinsOverTheLabel_NullKindIsTheLabel()
    {
        foreach (UixModCardActionKind kind in Enum.GetValues<UixModCardActionKind>())
        {
            Assert.All(new[] { "Mod-Seite \u00f6ffnen", "Settings", "Update to 1.2.7", "", null },
                label => Assert.Equal(kind, UixModCardActions.Classify(kind, label)));
        }
        string?[] labels =
        {
            "Settings", "Open mod page", "Add Shortcut", "Fix dependencies", "Fixing...", "Update to 1.2.7", "1.2.7 available", "Updating...",
            "Copy Steam launch options", "Copy Steam options", "Purge unused versions", "Delete", "", null,
        };
        Assert.All(labels, label => Assert.Equal(UixModCardActions.Classify(label), UixModCardActions.Classify(null, label)));
    }

    [Theory]
    [InlineData("1.2.7", "Auf 1.2.7 aktualisieren", "1.2.7")]
    [InlineData("  1.2.7 ", null, "1.2.7")]
    [InlineData("2.0.0 (1.21)", "Update to 1.2.7", "2.0.0 (1.21)")] // the published one wins
    [InlineData(null, "Update to 1.2.7", "1.2.7")]
    [InlineData("", "1.2.7 available", "1.2.7")]
    [InlineData("   ", "Update to 1.2.7", "1.2.7")]
    [InlineData(null, "Auf 1.2.7 aktualisieren", null)]
    [InlineData(null, null, null)]
    public void UpdateVersion_PublishedElseFromTheLabel(string? version, string? label, string? expected)
        => Assert.Equal(expected, UixModCardActions.UpdateVersion(version, label));

    [Theory]
    [InlineData(UixModCardActionKind.Update, true, "Wird aktualisiert...", true)]
    [InlineData(UixModCardActionKind.Update, true, null, true)]
    [InlineData(UixModCardActionKind.FixDependencies, true, "Fixing...", false)]
    [InlineData(UixModCardActionKind.Update, false, "Update to 1.2.7", false)]
    [InlineData(null, false, "Updating...", true)] // an older BetterMods: only the English label
    [InlineData(null, false, "Wird aktualisiert...", false)]
    [InlineData(null, true, "Wird aktualisiert...", false)] // busy, but not known with what
    [InlineData(null, false, null, false)]
    public void IsUpdating(UixModCardActionKind? kind, bool busy, string? label, bool expected)
        => Assert.Equal(expected, UixModCardActions.IsUpdating(kind, busy, label));

    [Fact]
    public void MenuEntries_Kinds_TranslatedLabelsSortAsTheEnglishOnes()
    {
        string[] english = { "Settings", "Open mod page", "1.2.7 available", "Update to 1.2.7", "Custom A", "Fix dependencies", "Add Shortcut" };
        string[] german =
        {
            "Einstellungen", "Mod-Seite \u00f6ffnen", "1.2.7 verf\u00fcgbar", "Auf 1.2.7 aktualisieren", "Eigenes A",
            "Abh\u00e4ngigkeiten aufl\u00f6sen", "Verkn\u00fcpfung anlegen",
        };
        bool[] framed = { true, true, false, true, true, true, true };
        UixModCardActionKind?[] kinds =
        {
            UixModCardActionKind.Settings, UixModCardActionKind.OpenPage, UixModCardActionKind.Update, UixModCardActionKind.Update, null,
            UixModCardActionKind.FixDependencies, UixModCardActionKind.AddShortcut,
        };
        int[] expected = { 3, 5, 0, 1, 6, 4 };
        Assert.Equal(expected, UixModCardActions.MenuEntries(english, framed));
        Assert.Equal(expected, UixModCardActions.MenuEntries(german, framed, kinds));
        // Without the kinds the translated labels say nothing: BetterMods' order stays.
        Assert.Equal(new[] { 0, 1, 3, 4, 5, 6 }, UixModCardActions.MenuEntries(german, framed));
    }

    [Fact]
    public void MenuEntries_Kinds_ShortListAndNullEntries_LabelDecides_NullListThrows()
    {
        string[] labels = { "Custom", "Settings", "Update to 1.2.7" };
        bool[] framed = { true, true, true };
        UixModCardActionKind? fix = UixModCardActionKind.FixDependencies;
        // Index 0 has a kind; 1 and 2 have none (a short list, then null entries).
        Assert.Equal(new[] { 2, 0, 1 }, UixModCardActions.MenuEntries(labels, framed, new[] { fix }));
        Assert.Equal(new[] { 2, 0, 1 }, UixModCardActions.MenuEntries(labels, framed, new[] { fix, null, null }));
        // No kinds at all: the overload without them.
        Assert.Equal(new[] { 2, 1, 0 }, UixModCardActions.MenuEntries(labels, framed, Array.Empty<UixModCardActionKind?>()));
        Assert.Equal(new[] { 2, 1, 0 }, UixModCardActions.MenuEntries(labels, framed));
        Assert.Throws<ArgumentNullException>(() => UixModCardActions.MenuEntries(labels, framed, null!));
    }
}

/// <summary>Texts of the mod manager layout (<see cref="UixModManagerText"/>).</summary>
public class UixModManagerTextTests
{
    [Theory]
    [InlineData(UixModChip.All, "All")]
    [InlineData(UixModChip.Enabled, "Enabled")]
    [InlineData(UixModChip.Disabled, "Disabled")]
    [InlineData(UixModChip.Updates, "Updates")]
    [InlineData(UixModChip.Code, "Code")]
    [InlineData(UixModChip.Content, "Content")]
    [InlineData((UixModChip)99, "All")]
    public void ChipLabel(UixModChip chip, string expected)
    {
        Assert.Equal(expected, UixModManagerText.ChipLabel(chip));
    }

    [Fact]
    public void ChipLabel_EveryChipDistinct()
    {
        Assert.Equal(UixModListFilter.Chips.Count, UixModListFilter.Chips.Select(UixModManagerText.ChipLabel).Distinct().Count());
    }

    [Theory]
    [InlineData("Enabled", 6, "Enabled  6")]
    [InlineData("All", 0, "All  0")]
    [InlineData("Updates", -2, "Updates  0")]
    [InlineData(null, 3, "  3")]
    public void ChipText_LabelAndCount(string? label, int count, string expected)
    {
        Assert.Equal(expected, UixModManagerText.ChipText(label!, count));
    }

    [Theory]
    [InlineData(6, 11, 1, "Profile 1", "6 of 11 mods on · 1 update available · Profile 1 applied")]
    [InlineData(6, 11, 0, null, "6 of 11 mods on")]
    [InlineData(6, 11, 3, "  ", "6 of 11 mods on · 3 updates available")]
    [InlineData(0, 0, 0, "Default", "0 of 0 mods on · Default applied")]
    [InlineData(-1, -2, -3, "  P  ", "0 of 0 mods on · P applied")]
    public void Status(int on, int total, int updates, string? profile, string expected)
    {
        Assert.Equal(expected, UixModManagerText.Status(on, total, updates, profile));
    }

    [Theory]
    [InlineData(1, "Mods an: 6 von 11 · Ein Update · Aktiv: A {0} B")]
    [InlineData(4, "Mods an: 6 von 11 · Updates: 4 · Aktiv: A {0} B")]
    public void Status_InGivenTexts_ProfileNameWithBraces(int updates, string expected)
    {
        var texts = new UixModStatusTexts("Mods an: {0} von {1}", "Ein Update", "Updates: {0}", "Aktiv: {0}");
        Assert.Equal(expected, UixModManagerText.Status(6, 11, updates, "A {0} B", texts));
    }

    [Fact]
    public void Status_UsesTheSeparator()
    {
        Assert.Equal(" · ", UixModManagerText.Separator);
        Assert.Contains(UixModManagerText.Separator, UixModManagerText.Status(1, 2, 2, null));
    }

    [Theory]
    [InlineData(true, "Profile 2", UixModManagerText.ViewingApplied)]
    [InlineData(true, null, UixModManagerText.ViewingApplied)]
    [InlineData(false, "Profile 2", "Viewing Profile 2: changes apply on Apply Profile.")]
    [InlineData(false, "  Profile 2  ", "Viewing Profile 2: changes apply on Apply Profile.")]
    [InlineData(false, null, "Viewing this profile: changes apply on Apply Profile.")]
    [InlineData(false, "   ", "Viewing this profile: changes apply on Apply Profile.")]
    public void ViewingHint(bool applied, string? name, string expected)
    {
        Assert.Equal(expected, UixModManagerText.ViewingHint(applied, name));
    }

    [Fact]
    public void ViewingHint_AppliedText()
    {
        Assert.Equal("Viewing the applied profile: changes apply at once.", UixModManagerText.ViewingApplied);
    }
}

/// <summary>The extra BetterMods members the mod manager layout needs (<see cref="UixModManagerContract"/>).</summary>
public class UixModManagerContractTests
{
    [Fact]
    public void Members_20_Distinct_AllBetterModsTypes()
    {
        Assert.Equal(20, UixModManagerContract.Members.Count);
        Assert.Equal(20, UixModManagerContract.Members.Distinct().Count());
        Assert.All(UixModManagerContract.Members, m => Assert.StartsWith("BetterMods.", m.Type));
        Assert.All(UixModManagerContract.Members, m => Assert.False(string.IsNullOrWhiteSpace(m.Member)));
    }

    [Fact]
    public void Members_CoverTheThreeNewTypes()
    {
        string[] types = UixModManagerContract.Members.Select(m => m.Type).Distinct().ToArray();
        Assert.Contains(UixModManagerContract.ModListToolbar, types);
        Assert.Contains(UixModManagerContract.ProfileShareUi, types);
        Assert.Contains(UixModManagerContract.BulkToggle, types);
    }

    [Fact]
    public void Missing_AllPresent_Empty()
    {
        Assert.Empty(UixModManagerContract.Missing((_, _) => true));
    }

    [Fact]
    public void Missing_AllAbsent_EveryMember_InOrder()
    {
        string[] expected = UixModManagerContract.Members.Select(m => m.Type + "." + m.Member).ToArray();
        Assert.Equal(expected, UixModManagerContract.Missing((_, _) => false));
    }

    [Fact]
    public void Missing_SomeAbsent_ThosePairs_InCheckOrder()
    {
        IReadOnlyList<string> missing = UixModManagerContract.Missing((t, m) =>
            !(t == UixModManagerContract.BulkToggle && m == "State") && !(t == UixModManagerContract.ModListToolbar && m == "SortKey"));
        Assert.Equal(new[] { "BetterMods.Gui.ModListToolbar.SortKey", "BetterMods.Gui.GuiElementBulkToggle.State" }, missing);
    }

    [Fact]
    public void Missing_ThrowingResolver_CountedMissing_OthersStillChecked()
    {
        IReadOnlyList<string> missing = UixModManagerContract.Missing((t, _) =>
            t == UixModManagerContract.ProfileShareUi ? throw new InvalidOperationException("boom") : true);
        Assert.Equal(new[] { "BetterMods.Gui.ProfileShareUi.ExportButtonKey", "BetterMods.Gui.ProfileShareUi.ImportButtonKey" }, missing);
    }

    [Fact]
    public void Missing_NullResolver_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModManagerContract.Missing(null!));
    }
}
