using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixHotbarLayoutTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, actual {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(10, UixHotbarLayout.HotbarSlotCount);
        Assert.Equal(4, UixHotbarLayout.BackpackSlotCount);
        Assert.Equal(10, UixHotbarLayout.SkillSlotId);
        Assert.Equal(11, UixHotbarLayout.OffhandSlotId);
        Assert.Equal(850f, UixHotbarLayout.VanillaBarWidth);
        Assert.Equal(80f, UixHotbarLayout.VanillaBarHeight);
        Assert.Equal(0.15f, UixHotbarLayout.PopupFadeInSeconds);
        Assert.Equal(0.35f, UixHotbarLayout.PopupFadeOutSeconds);
        Assert.Equal(3.5f, UixHotbarLayout.PopupShowSeconds);
        Assert.Equal(new UixHotbarActive(UixHotbarBar.None, -1), UixHotbarActive.None);
    }

    // ---------- ResolveActive ----------

    [Theory]
    //          slot   skill  bar                      index
    [InlineData(-1, false, UixHotbarBar.None, -1)]
    [InlineData(-1, true, UixHotbarBar.None, -1)]
    [InlineData(0, false, UixHotbarBar.Hotbar, 0)]
    [InlineData(0, true, UixHotbarBar.Hotbar, 0)]
    [InlineData(9, false, UixHotbarBar.Hotbar, 9)]
    [InlineData(9, true, UixHotbarBar.Hotbar, 9)]
    [InlineData(10, false, UixHotbarBar.Backpack, 0)]
    [InlineData(10, true, UixHotbarBar.Skill, 0)]
    [InlineData(11, false, UixHotbarBar.Backpack, 1)]
    [InlineData(11, true, UixHotbarBar.Backpack, 0)]
    [InlineData(13, false, UixHotbarBar.Backpack, 3)]
    [InlineData(13, true, UixHotbarBar.Backpack, 2)]
    [InlineData(14, false, UixHotbarBar.None, -1)]
    [InlineData(14, true, UixHotbarBar.Backpack, 3)]
    [InlineData(15, true, UixHotbarBar.None, -1)]
    [InlineData(15, false, UixHotbarBar.None, -1)]
    [InlineData(int.MaxValue, false, UixHotbarBar.None, -1)]
    [InlineData(int.MaxValue, true, UixHotbarBar.None, -1)]
    [InlineData(int.MinValue, false, UixHotbarBar.None, -1)]
    [InlineData(int.MinValue, true, UixHotbarBar.None, -1)]
    public void ResolveActive_Matrix(int slot, bool skill, UixHotbarBar bar, int index)
    {
        Assert.Equal(new UixHotbarActive(bar, index), UixHotbarLayout.ResolveActive(slot, skill));
    }

    [Fact]
    public void ResolveActive_NeverReturnsOffhand()
    {
        foreach (bool skill in new[] { false, true })
        {
            for (int slot = -5; slot <= 40; slot++)
            {
                Assert.NotEqual(UixHotbarBar.Offhand, UixHotbarLayout.ResolveActive(slot, skill).Bar);
            }
            Assert.NotEqual(UixHotbarBar.Offhand, UixHotbarLayout.ResolveActive(UixHotbarLayout.OffhandSlotId, skill).Bar);
        }
    }

    [Fact]
    public void HotbarBar_OffhandAppended_ExistingValuesUnchanged()
    {
        Assert.Equal(0, (int)UixHotbarBar.None);
        Assert.Equal(1, (int)UixHotbarBar.Hotbar);
        Assert.Equal(2, (int)UixHotbarBar.Skill);
        Assert.Equal(3, (int)UixHotbarBar.Backpack);
        Assert.Equal(4, (int)UixHotbarBar.Offhand);
    }

    // ---------- ShowsBackgroundIcon ----------

    [Theory]
    [InlineData(UixHotbarBar.Hotbar, true)]
    [InlineData(UixHotbarBar.Offhand, false)]
    [InlineData(UixHotbarBar.Backpack, false)]
    [InlineData(UixHotbarBar.Skill, false)]
    [InlineData(UixHotbarBar.None, false)]
    [InlineData((UixHotbarBar)99, false)]
    public void ShowsBackgroundIcon(UixHotbarBar bar, bool expected)
    {
        Assert.Equal(expected, UixHotbarLayout.ShowsBackgroundIcon(bar));
    }

    // ---------- ClampIndex ----------

    [Theory]
    [InlineData(0, 0, -1)]
    [InlineData(5, 0, -1)]
    [InlineData(0, -1, -1)]
    [InlineData(3, int.MinValue, -1)]
    [InlineData(-1, 10, 0)]
    [InlineData(int.MinValue, 10, 0)]
    [InlineData(0, 10, 0)]
    [InlineData(4, 10, 4)]
    [InlineData(9, 10, 9)]
    [InlineData(10, 10, 9)]
    [InlineData(int.MaxValue, 10, 9)]
    [InlineData(7, 1, 0)]
    public void ClampIndex(int index, int count, int expected)
    {
        Assert.Equal(expected, UixHotbarLayout.ClampIndex(index, count));
    }

    // ---------- Union / PanelRect ----------

    [Fact]
    public void Union_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHotbarLayout.Union(null!));
        Assert.Throws<ArgumentNullException>(() => UixHotbarLayout.PanelRect(null!, 6f));
    }

    [Fact]
    public void Union_Empty_IsNull()
    {
        Assert.Null(UixHotbarLayout.Union(Array.Empty<UixRect>()));
        Assert.Null(UixHotbarLayout.PanelRect(Array.Empty<UixRect>(), 6f));
    }

    [Fact]
    public void Union_OnlyUnusableRects_IsNull()
    {
        var rects = new[]
        {
            new UixRect(0, 0, 0, 10),
            new UixRect(0, 0, 10, 0),
            new UixRect(0, 0, -5, 10),
            new UixRect(float.NaN, 0, 10, 10),
            new UixRect(0, float.PositiveInfinity, 10, 10),
            new UixRect(0, 0, float.NaN, 10),
            new UixRect(0, 0, 10, float.PositiveInfinity),
        };
        Assert.Null(UixHotbarLayout.Union(rects));
        Assert.Null(UixHotbarLayout.PanelRect(rects, 6f));
    }

    [Fact]
    public void Union_SingleRect_IsThatRect()
    {
        var r = new UixRect(10, 20, 48, 48);
        Assert.Equal(r, UixHotbarLayout.Union(new[] { r }));
    }

    [Fact]
    public void Union_DisjointRects_BoundingBox_IgnoringUnusable()
    {
        var rects = new List<UixRect>
        {
            new(100, 50, 48, 48),
            new(float.NaN, -1000, 10, 10),
            new(-500, -500, 0, 0),
            new(10, 70, 20, 10),
            new(300, 40, 48, 48),
        };
        Assert.Equal(new UixRect(10, 40, 338, 58), UixHotbarLayout.Union(rects));
    }

    [Fact]
    public void PanelRect_InflatesByPadding()
    {
        var slots = new[] { new UixRect(100, 50, 48, 48), new UixRect(151, 50, 48, 48) };
        Assert.Equal(new UixRect(94, 44, 111, 60), UixHotbarLayout.PanelRect(slots, 6f));
        Assert.Equal(new UixRect(100, 50, 99, 48), UixHotbarLayout.PanelRect(slots, 0f));
    }

    [Theory]
    [InlineData(-6f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void PanelRect_InvalidPadding_IsZero(float padding)
    {
        var slots = new[] { new UixRect(100, 50, 48, 48) };
        Assert.Equal(new UixRect(100, 50, 48, 48), UixHotbarLayout.PanelRect(slots, padding));
    }

    // ---------- OffhandGap ----------

    [Theory]
    [InlineData(0f, 100f, 52f)]
    [InlineData(0f, 48f, 0f)]   // touching
    [InlineData(0f, 20f, 0f)]   // overlapping
    [InlineData(0f, -100f, 0f)] // hotbar left of offhand
    public void OffhandGap(float offhandX, float hotbarX, float expected)
    {
        var offhand = new UixRect(offhandX, 0, 48, 48);
        var first = new UixRect(hotbarX, 0, 48, 48);
        Assert.Equal(expected, UixHotbarLayout.OffhandGap(offhand, first));
    }

    // ---------- VanillaFallback ----------

    [Fact]
    public void VanillaFallback_1080p_Scale1()
    {
        UixHotbarSlotRects r = UixHotbarLayout.VanillaFallback(1920, 1080, 1f);

        NearRect(new UixRect(545, 1020, 48, 48), r.Offhand);
        Assert.Equal(10, r.Hotbar.Count);
        Assert.Equal(4, r.Backpack.Count);
        NearRect(new UixRect(645, 1020, 48, 48), r.Hotbar[0]);
        NearRect(new UixRect(1104, 1020, 48, 48), r.Hotbar[9]);
        NearRect(new UixRect(1171, 1020, 48, 48), r.Backpack[0]);
        NearRect(new UixRect(1324, 1020, 48, 48), r.Backpack[3]);
        Near(52f, UixHotbarLayout.OffhandGap(r.Offhand, r.Hotbar[0]));
    }

    [Theory]
    [InlineData(1920f, 1080f, 1f)]
    [InlineData(1920f, 1080f, 1.5f)]
    [InlineData(2560f, 1440f, 2f)]
    [InlineData(1280f, 720f, 0.75f)]
    public void VanillaFallback_MatchesFormula(float w, float h, float s)
    {
        UixHotbarSlotRects r = UixHotbarLayout.VanillaFallback(w, h, s);
        float left = (w - 850f * s) / 2f;
        float top = h - 60f * s;
        float size = 48f * s;
        float pitch = 51f * s;

        NearRect(new UixRect(left + 10f * s, top, size, size), r.Offhand);
        for (int i = 0; i < 10; i++)
        {
            NearRect(new UixRect(left + 110f * s + i * pitch, top, size, size), r.Hotbar[i]);
        }
        for (int i = 0; i < 4; i++)
        {
            NearRect(new UixRect(left + (850f - 204f - 10f) * s + i * pitch, top, size, size), r.Backpack[i]);
        }
        Near(52f * s, UixHotbarLayout.OffhandGap(r.Offhand, r.Hotbar[0]));
        // Backpack grid ends 10 px (+3 px slot padding) inside the bar's right edge.
        Near(left + 837f * s, r.Backpack[3].Right);
    }

    [Fact]
    public void VanillaFallback_Scale1_5_SpotValues()
    {
        UixHotbarSlotRects r = UixHotbarLayout.VanillaFallback(1920, 1080, 1.5f);
        NearRect(new UixRect(337.5f, 990, 72, 72), r.Offhand);
        Near(487.5f, r.Hotbar[0].X);
        Near(1276.5f, r.Backpack[0].X);
        Near(78f, UixHotbarLayout.OffhandGap(r.Offhand, r.Hotbar[0]));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void VanillaFallback_InvalidScale_IsOne(float scale)
    {
        UixHotbarSlotRects expected = UixHotbarLayout.VanillaFallback(1920, 1080, 1f);
        UixHotbarSlotRects actual = UixHotbarLayout.VanillaFallback(1920, 1080, scale);
        Assert.Equal(expected.Offhand, actual.Offhand);
        Assert.Equal(expected.Hotbar, actual.Hotbar);
        Assert.Equal(expected.Backpack, actual.Backpack);
    }

    [Fact]
    public void VanillaFallback_NonFiniteFrame_TreatedAsZero_AllFinite()
    {
        UixHotbarSlotRects r = UixHotbarLayout.VanillaFallback(float.NaN, float.PositiveInfinity, 1f);
        NearRect(new UixRect(-415f, -60f, 48, 48), r.Offhand);
        foreach (UixRect slot in r.Hotbar)
        {
            Assert.True(float.IsFinite(slot.X) && float.IsFinite(slot.Y));
        }
    }

    // ---------- PopupRect ----------

    private static readonly UixRect Panel = new(500, 900, 600, 60); // CenterX 800

    [Fact]
    public void PopupRect_CentredAboveThePanel_TopAtVanillaHoverTextTop()
    {
        UixRect r = UixHotbarLayout.PopupRect(Panel, 200, 30, 74, 1920);
        Assert.Equal(new UixRect(700, 826, 200, 30), r);
        Assert.Equal(Panel.Y - 74f, r.Y);
    }

    [Fact]
    public void PopupRect_GrowsDown_TopIndependentOfHeight()
    {
        // Regression (held-item help overlap): a taller popup must not move up into the interaction help above it.
        Assert.Equal(UixHotbarLayout.PopupRect(Panel, 200, 20, 74, 1920).Y, UixHotbarLayout.PopupRect(Panel, 200, 60, 74, 1920).Y);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void PopupRect_StaysBelowVanillaHeldItemHelp(float scale)
    {
        // Vanilla (HudHotbar): bar = CenterBottom, 80 high, +5 offset; slots 10 below the bar top; the held-item help box
        // bottom is at H - 95, its last 25 px line in an 80 px bounds -> line bottom at H - 150 (all scaled).
        const float screenH = 1080f;
        float barBottom = screenH + UixHotbarLayout.VanillaAlignOffsetY * scale;
        float slotTop = barBottom - (UixHotbarLayout.VanillaBarHeight - UixHotbarLayout.VanillaSlotY) * scale;
        var panel = new UixRect(500, slotTop - UixHotbarLayout.PanelPadding * scale, 600, 60 * scale);
        float helpLastLineBottom = screenH - (95f + 80f - 25f) * scale;
        UixRect r = UixHotbarLayout.PopupRect(panel, 200, 30 * scale, UixHotbarLayout.PopupGap * scale, 1920);
        // R1 round half up: at 1.5 the raw top is 862.5 -> 863 (banker's gave 862); still well below the help line (855).
        Assert.Equal(UixPixel.RoundHalfUp(barBottom - 150f * scale), r.Y);
        Assert.True(r.Y >= helpLastLineBottom, $"popup top {r.Y} above the help line bottom {helpLastLineBottom}");
    }

    [Fact]
    public void PopupRect_RoundsPosition_KeepsSize()
    {
        UixRect r = UixHotbarLayout.PopupRect(Panel, 101, 30.4f, 10.2f, 1920);
        // x = 800 - 50.5 = 749.5 -> 750 (MathF.Round: banker's -> 750); y = 900 - 10.2 = 889.8 -> 890
        Assert.Equal(MathF.Round(749.5f), r.X);
        Assert.Equal(890f, r.Y);
        Assert.Equal(101f, r.Width);
        Assert.Equal(30.4f, r.Height);
    }

    [Fact]
    public void PopupRect_ClampedAtLeftEdge()
    {
        var panel = new UixRect(0, 900, 100, 60); // CenterX 50
        Assert.Equal(0f, UixHotbarLayout.PopupRect(panel, 300, 30, 74, 1920).X);
    }

    [Fact]
    public void PopupRect_ClampedAtRightEdge()
    {
        var panel = new UixRect(1800, 900, 120, 60); // CenterX 1860
        Assert.Equal(1620f, UixHotbarLayout.PopupRect(panel, 300, 30, 74, 1920).X);
    }

    [Fact]
    public void PopupRect_WiderThanScreen_XIsZero()
    {
        Assert.Equal(0f, UixHotbarLayout.PopupRect(Panel, 3000, 30, 74, 1920).X);
    }

    [Fact]
    public void PopupRect_NoScreenWidth_NoRightClamp()
    {
        var panel = new UixRect(1800, 900, 120, 60);
        Assert.Equal(1710f, UixHotbarLayout.PopupRect(panel, 300, 30, 74, 0).X);
    }

    [Fact]
    public void PopupRect_YFlooredAtZero()
    {
        var panel = new UixRect(500, 50, 600, 60);
        Assert.Equal(0f, UixHotbarLayout.PopupRect(panel, 200, 30, 74, 1920).Y);
        Assert.Equal(26f, UixHotbarLayout.PopupRect(panel, 200, 30, 24, 1920).Y);
    }

    [Fact]
    public void PopupRect_NegativeSizesAndGap_AreZero()
    {
        UixRect r = UixHotbarLayout.PopupRect(Panel, -200, -30, -74, 1920);
        Assert.Equal(new UixRect(800, 900, 0, 0), r);
    }

    // ---------- TooltipRect ----------

    [Fact]
    public void TooltipRect_OffsetFromMouse()
    {
        Assert.Equal(new UixRect(110, 215, 60, 20), UixHotbarLayout.TooltipRect(100, 200, 60, 20, 10, 15, 1920, 1080));
    }

    [Fact]
    public void TooltipRect_RightOverflow_PushedLeft()
    {
        Assert.Equal(new UixRect(1860, 215, 60, 20), UixHotbarLayout.TooltipRect(1900, 200, 60, 20, 10, 15, 1920, 1080));
    }

    [Fact]
    public void TooltipRect_BottomOverflow_PushedUp()
    {
        Assert.Equal(new UixRect(110, 1060, 60, 20), UixHotbarLayout.TooltipRect(100, 1075, 60, 20, 10, 15, 1920, 1080));
    }

    [Fact]
    public void TooltipRect_TinyScreen_NeverNegative()
    {
        Assert.Equal(new UixRect(0, 0, 60, 20), UixHotbarLayout.TooltipRect(5, 5, 60, 20, 10, 15, 30, 10));
    }

    [Fact]
    public void TooltipRect_NegativeMouse_ClampedToZero_AndRounded()
    {
        Assert.Equal(new UixRect(0, 0, 60, 20), UixHotbarLayout.TooltipRect(-100, -100, 60, 20, 10, 15, 1920, 1080));
        UixRect r = UixHotbarLayout.TooltipRect(100.4f, 200.6f, 60, 20, 10, 15, 1920, 1080);
        Assert.Equal(110f, r.X);
        Assert.Equal(216f, r.Y);
    }

    [Fact]
    public void TooltipRect_NoScreenSize_NoPushBack_NegativeSizeZero()
    {
        Assert.Equal(new UixRect(5010, 5015, 0, 0), UixHotbarLayout.TooltipRect(5000, 5000, -60, -20, 10, 15, 0, 0));
    }

    // ---------- PopupAlpha ----------

    [Theory]
    //          elapsed  fadeIn total fadeOut expected
    [InlineData(0f, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(0.1f, 0.2f, 3.5f, 0.4f, 0.5f)]
    [InlineData(0.2f, 0.2f, 3.5f, 0.4f, 1f)]
    [InlineData(1.5f, 0.2f, 3.5f, 0.4f, 1f)]
    [InlineData(3.1f, 0.2f, 3.5f, 0.4f, 1f)]
    [InlineData(3.3f, 0.2f, 3.5f, 0.4f, 0.5f)]
    [InlineData(3.5f, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(10f, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(-0.1f, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(float.NaN, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(float.PositiveInfinity, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(float.NegativeInfinity, 0.2f, 3.5f, 0.4f, 0f)]
    [InlineData(0f, 0f, 3.5f, 0.4f, 1f)]          // instant fade-in
    [InlineData(0f, -1f, 3.5f, 0.4f, 1f)]
    [InlineData(3.49f, 0.2f, 3.5f, 0f, 1f)]       // instant fade-out
    [InlineData(0.5f, 1f, 1f, 1f, 0.5f)]          // overlapping fades: min
    [InlineData(0.25f, 1f, 1f, 1f, 0.25f)]
    [InlineData(0.75f, 1f, 1f, 1f, 0.25f)]
    [InlineData(0f, 0.2f, 0f, 0.4f, 0f)]          // total <= 0
    [InlineData(0f, 0f, -1f, 0f, 0f)]
    [InlineData(0f, 0.2f, float.NaN, 0.4f, 0f)]
    public void PopupAlpha(float elapsed, float fadeIn, float total, float fadeOut, float expected)
    {
        Near(expected, UixHotbarLayout.PopupAlpha(elapsed, fadeIn, total, fadeOut));
    }

    [Fact]
    public void PopupAlpha_DefaultTiming_HalfWayPoints()
    {
        Near(0.5f, UixHotbarLayout.PopupAlpha(0.075f, 0.15f, 3.5f, 0.35f));
        Near(0.5f, UixHotbarLayout.PopupAlpha(3.5f - 0.175f, 0.15f, 3.5f, 0.35f));
    }

    // ---------- StabilityPercent ----------

    [Theory]
    [InlineData(-0.5, 0)]
    [InlineData(0.0, 0)]
    [InlineData(0.4567, 45)]
    [InlineData(0.999, 99)]
    [InlineData(1.0, 100)]
    [InlineData(1.7, 100)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 100)]
    [InlineData(double.NegativeInfinity, 0)]
    public void StabilityPercent(double stability, int expected)
    {
        Assert.Equal(expected, UixHotbarLayout.StabilityPercent(stability));
    }

    // ---------- UixHotbarPopupTimer ----------

    [Fact]
    public void Timer_Defaults()
    {
        var t = new UixHotbarPopupTimer();
        Assert.Equal(0.15f, t.FadeIn);
        Assert.Equal(3.5f, t.Total);
        Assert.Equal(0.35f, t.FadeOut);
        Assert.Equal("", t.Text);
        Assert.Equal(0f, t.Alpha);
        Assert.Equal(0f, t.Elapsed);
        Assert.False(t.IsShowing);
    }

    [Fact]
    public void Timer_Ctor_NegativesAreZero()
    {
        var t = new UixHotbarPopupTimer(-1f, -2f, -3f);
        Assert.Equal(0f, t.FadeIn);
        Assert.Equal(0f, t.Total);
        Assert.Equal(0f, t.FadeOut);
    }

    [Fact]
    public void Timer_Show_TextChanged_AlphaRampsIn()
    {
        var t = new UixHotbarPopupTimer(0.2f, 3.5f, 0.4f);
        Assert.True(t.Update(true, "Copper pickaxe", 1, 0.5f));
        Assert.Equal("Copper pickaxe", t.Text);
        Assert.Equal(0f, t.Elapsed); // restart ignores dt
        Assert.Equal(0f, t.Alpha);
        Assert.False(t.IsShowing);

        Assert.False(t.Update(true, "Copper pickaxe", 1, 0.1f));
        Near(0.1f, t.Elapsed);
        Near(0.5f, t.Alpha);
        Assert.True(t.IsShowing);

        Assert.False(t.Update(true, "Copper pickaxe", 1, 0.1f));
        Near(1f, t.Alpha);
    }

    [Fact]
    public void Timer_SameStampAndText_KeepsElapsing_ZeroAtTotal()
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 7, 0f);
        for (int i = 0; i < 34; i++)
        {
            Assert.False(t.Update(true, "Torch", 7, 0.1f));
        }
        Near(3.4f, t.Elapsed);
        Assert.True(t.Alpha > 0f && t.Alpha < 1f);
        t.Update(true, "Torch", 7, 0.2f);
        Assert.Equal(0f, t.Alpha);
        Assert.False(t.IsShowing);
        Assert.Equal("Torch", t.Text); // still visible in vanilla: text kept
    }

    [Fact]
    public void Timer_NewStamp_Restarts_WithoutTextChange()
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        Near(1f, t.Elapsed);

        Assert.False(t.Update(true, "Torch", 2, 1f));
        Assert.Equal(0f, t.Elapsed);
        Assert.Equal(0f, t.Alpha);
    }

    [Fact]
    public void Timer_NewText_RestartsAndReturnsTrue()
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);

        Assert.True(t.Update(true, "Flint", 1, 1f));
        Assert.Equal("Flint", t.Text);
        Assert.Equal(0f, t.Elapsed);
    }

    [Fact]
    public void Timer_HideMidHold_FadesOutAndClearsTextOnce()
    {
        var t = new UixHotbarPopupTimer(0.15f, 3.5f, 0.4f);
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        Assert.Equal(1f, t.Alpha);

        Assert.False(t.Update(false, "Torch", 1, 0.2f));
        Near(0.5f, t.Alpha);
        Assert.Equal("Torch", t.Text);
        Assert.True(t.IsShowing);

        Assert.True(t.Update(false, "Torch", 1, 0.2f));
        Assert.Equal(0f, t.Alpha);
        Assert.Equal("", t.Text);
        Assert.False(t.IsShowing);

        Assert.False(t.Update(false, "Torch", 1, 0.2f));
        Assert.False(t.Update(false, null, 1, 0.2f));
    }

    [Fact]
    public void Timer_HideWhenAlphaAlreadyZero_ClearsImmediately()
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 1, 0f); // alpha 0 at elapsed 0
        Assert.True(t.Update(false, "Torch", 1, 0f));
        Assert.Equal("", t.Text);
    }

    [Fact]
    public void Timer_ZeroFadeOut_HideIsInstant()
    {
        var t = new UixHotbarPopupTimer(0.15f, 3.5f, 0f);
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        Assert.Equal(1f, t.Alpha);
        Assert.True(t.Update(false, "Torch", 1, 0.01f));
        Assert.Equal(0f, t.Alpha);
        Assert.Equal("", t.Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Timer_EmptyTextWhileVisible_ActsAsHide(string? text)
    {
        var t = new UixHotbarPopupTimer(0.15f, 3.5f, 0.4f);
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);

        Assert.False(t.Update(true, text, 1, 0.2f));
        Near(0.5f, t.Alpha);
        Assert.Equal("Torch", t.Text);
    }

    [Fact]
    public void Timer_ReshowAfterHide_RestartsEvenWithSameStamp()
    {
        var t = new UixHotbarPopupTimer(0.15f, 3.5f, 0.4f);
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        t.Update(false, "Torch", 1, 0.1f);

        Assert.False(t.Update(true, "Torch", 1, 0.1f)); // same text still held -> no text change
        Assert.Equal(0f, t.Elapsed);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    public void Timer_InvalidDelta_IsZero(float dt)
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        t.Update(true, "Torch", 1, dt);
        Near(1f, t.Elapsed);
        Assert.Equal(1f, t.Alpha);

        t.Update(false, "Torch", 1, dt);
        Assert.Equal(1f, t.Alpha);
        Assert.Equal("Torch", t.Text);
    }

    [Fact]
    public void Timer_Reset_ForgetsState()
    {
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Torch", 1, 0f);
        t.Update(true, "Torch", 1, 1f);
        t.Reset();
        Assert.Equal("", t.Text);
        Assert.Equal(0f, t.Alpha);
        Assert.Equal(0f, t.Elapsed);
        Assert.False(t.IsShowing);

        // After a reset the same stamp/text starts fresh and reports a text change.
        Assert.True(t.Update(true, "Torch", 1, 0.5f));
        Assert.Equal(0f, t.Elapsed);
    }

    // ---------- UixHotbarStyles ----------

    [Fact]
    public void Styles_Panel_RaisedSurfaceRadiusLgElevation3()
    {
        Assert.Equal(Theme.Radii.Lg, UixHotbarStyles.PanelRadius(Theme));
        UixVisual panel = UixHotbarStyles.Panel(Theme);
        Assert.Equal(Theme.Radii.Lg, panel.Radius);
        Assert.Equal(3f, panel.Elevation);
        Assert.Equal(UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Lg, 3f), panel);
    }

    [Fact]
    public void Styles_Popup_IsTooltip()
    {
        Assert.Equal(UixFeedbackStyles.Tooltip(Theme), UixHotbarStyles.Popup(Theme));
    }

    [Fact]
    public void Styles_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHotbarStyles.PanelRadius(null!));
        Assert.Throws<ArgumentNullException>(() => UixHotbarStyles.Panel(null!));
        Assert.Throws<ArgumentNullException>(() => UixHotbarStyles.Popup(null!));
    }

    // ---------- UixHotbarPopupTimer.MotionEnabled (MO-01) ----------

    [Fact]
    public void Timer_MotionEnabled_DefaultsTrue()
    {
        Assert.True(new UixHotbarPopupTimer().MotionEnabled);
    }

    [Fact]
    public void Timer_MotionOff_SnapsInOnFirstVisibleUpdate_AndOutOnFirstHiddenUpdate()
    {
        var t = new UixHotbarPopupTimer { MotionEnabled = false };
        Assert.True(t.Update(true, "Copper pickaxe", 1, 0.016f));
        Assert.Equal(1f, t.Alpha);
        Assert.True(t.IsShowing);

        Assert.True(t.Update(false, null, 1, 0.016f));
        Assert.Equal(0f, t.Alpha);
        Assert.Equal("", t.Text);
        Assert.False(t.IsShowing);
    }

    [Fact]
    public void Timer_MotionOn_FirstVisibleUpdate_StartsAtZero()
    {
        // Contrast with motion off: the fade-in starts from 0 on the (re)start frame.
        var t = new UixHotbarPopupTimer();
        t.Update(true, "Copper pickaxe", 1, 0.016f);
        Assert.Equal(0f, t.Alpha);
    }

    [Fact]
    public void Timer_MotionOff_KeepsVanillaShowTime()
    {
        var t = new UixHotbarPopupTimer { MotionEnabled = false };
        t.Update(true, "x", 1, 0f);
        t.Update(true, "x", 1, UixHotbarLayout.PopupShowSeconds - 0.01f);
        Assert.Equal(1f, t.Alpha);
        t.Update(true, "x", 1, 0.02f);
        Assert.Equal(0f, t.Alpha);
    }
}
