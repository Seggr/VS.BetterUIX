using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// HUD placement (keys MoveBlockInfoHud / MoveToolModeIcon / MoveHeldItemName): the pure geometry of <see cref="UixHudPlacement"/>,
/// checked against the approved mockup <c>playground/js/views/mockups/hud-layout.js</c> (layout "Proposed", anchor "Bottom fixed",
/// held name "beside the gear"). Mockup naming differs: its <c>base</c> is <see cref="UixBlockInfoPlacement.Limit"/>, its
/// <c>limit</c> is <see cref="UixBlockInfoPlacement.Bottom"/>. Expected values are hand-computed in render pixels.
/// </summary>
public class UixHudPlacementTests
{
    private const float Eps = 1e-3f;

    /// <summary>1280 x 720 at GUI scale 1: vanilla gear disc top (see <see cref="VanillaGearTop_Scale1_720"/>).</summary>
    private const float Gear720 = 607.75f;

    private static UixHudPlacementInput Input(float? gear = Gear720, float? bars = null, float content = 100f, float scale = 1f,
        float screenHeight = 720f, float? crosshairY = null, UixRect? icon = null, float lineHeight = 0f)
        => new(screenHeight, scale, crosshairY ?? screenHeight / 2f, icon, gear, bars, content, lineHeight);

    private static void AssertRect(UixRect actual, float x, float y, float w, float h)
    {
        Assert.Equal(x, actual.X, Eps);
        Assert.Equal(y, actual.Y, Eps);
        Assert.Equal(w, actual.Width, Eps);
        Assert.Equal(h, actual.Height, Eps);
    }

    // ---------- constants (mockup MIN_PANEL etc.) ----------

    [Fact]
    public void Constants_MatchTheApprovedMockup()
    {
        Assert.Equal(6f, UixHudPlacement.Gap);
        Assert.Equal(0.5f, UixHudPlacement.LiftFactor);
        Assert.Equal(24f + 2f * 6f + 2f * 1f, UixHudPlacement.NameOnlyPanelHeight); // title row + padding + border
        Assert.Equal(24f, UixHudPlacement.CrosshairClearance);
        Assert.Equal(160f, UixHudPlacement.HeightCap);
        Assert.Equal(7f, UixHudPlacement.CrosshairHalf);
        Assert.Equal(516f / 2f, UixHudPlacement.InfoPanelHalfMaxWidth);
        Assert.Equal(200f, UixHudPlacement.VanillaToolModeOffsetX);
        Assert.Equal(8f, UixHudPlacement.VanillaToolModeY);
        Assert.Equal(38f, UixHudPlacement.VanillaToolModeSize);
        Assert.Equal(850f / 2f, UixHudPlacement.StatusBarBandHalfWidth);
    }

    [Fact]
    public void Input_DefaultTunables_AreTheConsts()
    {
        var input = new UixHudPlacementInput(720f, 1f, 360f, null, null, null, 0f);
        Assert.Equal(0f, input.LineHeight);
        Assert.Equal(UixHudPlacement.Gap, input.Gap);
        Assert.Equal(UixHudPlacement.LiftFactor, input.LiftFactor);
        Assert.Equal(UixHudPlacement.CrosshairClearance, input.Clearance);
        Assert.Equal(UixHudPlacement.HeightCap, input.HeightCap);
    }

    // ---------- PlaceBlockInfo: limit source (gear / bars / neither) ----------

    [Fact]
    public void PlaceBlockInfo_GearOnly_LimitIsGearTopMinusGap()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: Gear720, bars: null));
        Assert.True(p.Fits);
        Assert.Equal(602f, p.Limit); // round(607.75 - 6)
        Assert.Equal(19f, p.Lift); // 0.5 x 38
        Assert.Equal(583f, p.Bottom);
        Assert.Equal(391f, p.ClearanceLine); // 360 + 7 + 24
        Assert.Equal(160f, p.EffectiveCap); // min(160, 583 - 391 = 192)
        Assert.Equal(100f, p.Height);
        Assert.Equal(483f, p.Top); // grows upward from the bottom
        Assert.Equal(0f, p.ClippedHeight);
        Assert.Equal(0, p.ClippedLines);
    }

    [Fact]
    public void PlaceBlockInfo_BarsOnly_LimitIsHighestBarMinusGap()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: null, bars: 640f));
        Assert.True(p.Fits);
        Assert.Equal(634f, p.Limit);
        Assert.Equal(615f, p.Bottom);
        Assert.Equal(515f, p.Top);
    }

    [Fact]
    public void PlaceBlockInfo_NeitherGearNorBars_LimitIsScreenBottom()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: null, bars: null));
        Assert.True(p.Fits);
        Assert.Equal(714f, p.Limit); // 720 - 6
        Assert.Equal(695f, p.Bottom);
        Assert.Equal(595f, p.Top);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void PlaceBlockInfo_NonFiniteGearOrBars_Ignored(float bad)
    {
        Assert.Equal(634f, UixHudPlacement.PlaceBlockInfo(Input(gear: bad, bars: 640f)).Limit);
        Assert.Equal(602f, UixHudPlacement.PlaceBlockInfo(Input(gear: Gear720, bars: bad)).Limit);
        Assert.Equal(714f, UixHudPlacement.PlaceBlockInfo(Input(gear: bad, bars: bad)).Limit);
    }

    [Fact]
    public void PlaceBlockInfo_GearHigherThanBars_GearIsTheMinimum()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: Gear720, bars: 640f));
        Assert.Equal(602f, p.Limit);
        Assert.Equal(583f, p.Bottom);
    }

    [Fact]
    public void PlaceBlockInfo_BarsHigherThanGear_BarsAreTheMinimum()
    {
        // Stacked status bars (oxygen + modded rows) rise above the gear disc.
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: Gear720, bars: 580f));
        Assert.Equal(574f, p.Limit);
        Assert.Equal(555f, p.Bottom);
        Assert.Equal(455f, p.Top);
    }

    public static IEnumerable<object?[]> GearBarCombos()
    {
        float?[] gears = { null, 607.75f, 496f, 650f };
        float?[] bars = { null, 520f, 540f, 600f, 640f };
        float[] scales = { 1f, 1.25f, 2f };
        foreach (float? g in gears)
        {
            foreach (float? b in bars)
            {
                foreach (float s in scales)
                {
                    yield return new object?[] { g, b, s };
                }
            }
        }
    }

    /// <summary>Spec: the panel always ends above the gear AND above the highest bar (limit = min of both - gap), at every scale.</summary>
    [Theory]
    [MemberData(nameof(GearBarCombos))]
    public void PlaceBlockInfo_PanelBottom_AlwaysAboveGearAndHighestBar(float? gear, float? bars, float scale)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: gear, bars: bars, scale: scale, content: 60f * scale));
        float below = Math.Min(gear ?? 720f, bars ?? 720f);
        Assert.Equal(MathF.Floor(below - 6f * scale + 0.5f), p.Limit);
        Assert.True(p.Bottom <= p.Limit);
        if (gear is { } g)
        {
            Assert.True(p.Bottom <= g - 6f * scale + 0.5f, $"bottom {p.Bottom} not above gear {g}");
        }
        if (bars is { } b)
        {
            Assert.True(p.Bottom <= b - 6f * scale + 0.5f, $"bottom {p.Bottom} not above bars {b}");
        }
        if (p.Fits)
        {
            Assert.Equal(p.Bottom, p.Top + p.Height, Eps);
        }
    }

    // ---------- lift ----------

    [Theory]
    [InlineData(1f, 19f)] // 0.5 x 38
    [InlineData(2f, 38f)]
    [InlineData(1.5f, 29f)] // 28.5 rounded half up
    [InlineData(1.25f, 24f)] // 23.75
    public void PlaceBlockInfo_DefaultLift_IsHalfTheNameOnlyPanelHeight(float scale, float expected)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: null, bars: null, scale: scale, screenHeight: 1440f));
        Assert.Equal(expected, p.Lift);
        Assert.Equal(p.Limit - p.Lift, p.Bottom);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 38f)]
    [InlineData(2f, 76f)]
    public void PlaceBlockInfo_LiftFactor_ScalesTheNameOnlyHeight(float factor, float expected)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input() with { LiftFactor = factor });
        Assert.Equal(expected, p.Lift);
        Assert.Equal(602f - expected, p.Bottom);
    }

    // ---------- crosshair clearance line ----------

    [Fact]
    public void PlaceBlockInfo_TallContent_NeverAboveClearanceLine_IconOff()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 1000f) with { HeightCap = 1000f });
        Assert.True(p.Fits);
        Assert.Equal(391f, p.ClearanceLine); // crosshair bottom 367 + 24
        Assert.Equal(192f, p.EffectiveCap); // room < cap
        Assert.Equal(192f, p.Height);
        Assert.Equal(391f, p.Top);
        Assert.Equal(808f, p.ClippedHeight);
    }

    [Fact]
    public void PlaceBlockInfo_TallContent_NeverAboveClearanceLine_IconOn()
    {
        UixRect icon = UixHudPlacement.ToolModeIconRect(640f, 360f, 1f); // bottom 388
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 1000f, icon: icon) with { HeightCap = 1000f });
        Assert.True(p.Fits);
        Assert.Equal(412f, p.ClearanceLine); // icon bottom 388 + 24
        Assert.Equal(171f, p.EffectiveCap);
        Assert.Equal(412f, p.Top);
    }

    [Fact]
    public void PlaceBlockInfo_IconAboveCrosshairBottom_CrosshairStillReserved()
    {
        var icon = new UixRect(650f, 300f, 24f, 24f); // bottom 324 < crosshair bottom 367
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 1000f, icon: icon) with { HeightCap = 1000f });
        Assert.Equal(391f, p.ClearanceLine);
        Assert.Equal(391f, p.Top);
    }

    public static IEnumerable<object[]> ClearanceGrid()
    {
        foreach (float s in new[] { 1f, 1.5f, 2f })
        {
            foreach (float content in new[] { 0f, 40f, 160f, 400f, 2000f })
            {
                foreach (bool icon in new[] { false, true })
                {
                    yield return new object[] { s, content, icon };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ClearanceGrid))]
    public void PlaceBlockInfo_WhenPlaced_TopNeverAboveClearanceLine(float scale, float content, bool iconOn)
    {
        const float h = 1080f;
        float gear = UixHudPlacement.VanillaGearTop(h, scale);
        UixRect? icon = iconOn ? UixHudPlacement.ToolModeIconRect(960f, h / 2f, scale) : null;
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: gear, content: content, scale: scale, screenHeight: h,
            icon: icon) with { HeightCap = 10000f });
        float reserved = Math.Max(h / 2f + 7f * scale, icon?.Bottom ?? 0f);
        Assert.Equal(MathF.Floor(reserved + 24f * scale + 0.5f), p.ClearanceLine);
        if (p.Fits)
        {
            Assert.True(p.Top >= p.ClearanceLine, $"top {p.Top} above clearance line {p.ClearanceLine}");
            Assert.True(p.Height <= p.EffectiveCap);
        }
    }

    [Fact]
    public void PlaceBlockInfo_IconOn_TopLowerThanIconOff()
    {
        UixRect icon = UixHudPlacement.ToolModeIconRect(640f, 360f, 1f);
        UixBlockInfoPlacement off = UixHudPlacement.PlaceBlockInfo(Input(content: 500f));
        UixBlockInfoPlacement on = UixHudPlacement.PlaceBlockInfo(Input(content: 500f, icon: icon));
        Assert.Equal(off.Bottom, on.Bottom); // the anchor does not move
        Assert.Equal(160f, off.Height); // cap 160 < room 192
        Assert.Equal(160f, on.Height); // cap 160 < room 171
        Assert.True(on.ClearanceLine > off.ClearanceLine);
    }

    // ---------- fit / fallback ----------

    [Fact]
    public void PlaceBlockInfo_ExactlyNameHeightRoom_Fits()
    {
        // bottom 583; crosshair 514 -> clearance line 514 + 7 + 24 = 545; room 38 = name-only height.
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f, crosshairY: 514f, lineHeight: 20f));
        Assert.True(p.Fits);
        Assert.Equal(545f, p.ClearanceLine);
        Assert.Equal(38f, p.EffectiveCap);
        Assert.Equal(38f, p.Height);
        Assert.Equal(545f, p.Top);
        Assert.Equal(62f, p.ClippedHeight);
        Assert.Equal(4, p.ClippedLines); // ceil(62 / 20)
    }

    [Fact]
    public void PlaceBlockInfo_ExactlyNameHeightRoom_Scale2_Fits()
    {
        // No gear / bars, 1440 high: limit 1428, lift 38, bottom 1390; room 76 = 38 x 2 needs clearance line 1314 = cy + 14 + 48.
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: null, content: 200f, scale: 2f, screenHeight: 1440f,
            crosshairY: 1252f));
        Assert.True(p.Fits);
        Assert.Equal(1314f, p.ClearanceLine);
        Assert.Equal(76f, p.Height);
    }

    [Fact]
    public void PlaceBlockInfo_OnePixelShortOfNameHeight_FallsBackToVanillaTopCentre()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f, crosshairY: 515f, lineHeight: 20f));
        Assert.False(p.Fits);
        Assert.Equal(583f, p.Bottom); // limits still reported
        Assert.Equal(546f, p.ClearanceLine);
        Assert.Equal(10f, p.Top); // vanilla DialogToScreenPadding
        Assert.Equal(100f, p.Height); // whole content, nothing clipped
        Assert.Equal(0f, p.ClippedHeight);
        Assert.Equal(0, p.ClippedLines);
    }

    /// <summary>
    /// 1280 x 720 at GUI scale 2 (an effective 640 x 360 screen): gear top 496, health / satiety bars at 540, so limit 484, lift 38,
    /// bottom 446; the clearance line (374 + 48 = 422, or 464 with the icon) leaves less than 76 px: top-centre fallback.
    /// </summary>
    [Theory]
    [InlineData(false, 422f)]
    [InlineData(true, 464f)]
    public void PlaceBlockInfo_1280x720_GuiScale2_FallsBackToTopCentre(bool iconOn, float clearance)
    {
        const float s = 2f;
        float gear = UixHudPlacement.VanillaGearTop(720f, s);
        Assert.Equal(496f, gear, Eps);
        UixRect? icon = iconOn ? UixHudPlacement.ToolModeIconRect(640f, 360f, s) : null;
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: gear, bars: 540f, content: 150f, scale: s, icon: icon));
        Assert.False(p.Fits);
        Assert.Equal(484f, p.Limit);
        Assert.Equal(38f, p.Lift);
        Assert.Equal(446f, p.Bottom);
        Assert.Equal(clearance, p.ClearanceLine);
        Assert.Equal(20f, p.Top); // 10 x 2
        Assert.Equal(150f, p.Height);
        Assert.Equal(0f, p.ClippedHeight);
    }

    [Fact]
    public void PlaceBlockInfo_1280x720_GuiScale1_Fits()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: UixHudPlacement.VanillaGearTop(720f, 1f), bars: 640f,
            content: 150f, icon: UixHudPlacement.ToolModeIconRect(640f, 360f, 1f)));
        Assert.True(p.Fits);
        Assert.Equal(433f, p.Top); // 583 - 150
    }

    // ---------- cap / clipping ----------

    [Fact]
    public void PlaceBlockInfo_CapSmallerThanRoom_ClipsAtCap_CountsLines()
    {
        // room 192, cap 160: content 300 -> 140 clipped = exactly 7 lines of 20 (no float-error extra line).
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 300f, lineHeight: 20f));
        Assert.True(p.Fits);
        Assert.Equal(160f, p.EffectiveCap);
        Assert.Equal(160f, p.Height);
        Assert.Equal(423f, p.Top);
        Assert.Equal(140f, p.ClippedHeight);
        Assert.Equal(7, p.ClippedLines);
    }

    [Fact]
    public void PlaceBlockInfo_PartialLineClipped_RoundsLineCountUp()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 301f, lineHeight: 20f));
        Assert.Equal(141f, p.ClippedHeight);
        Assert.Equal(8, p.ClippedLines);
    }

    [Fact]
    public void PlaceBlockInfo_NoLineHeight_ClippedButNoLineCount()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 300f, lineHeight: 0f));
        Assert.Equal(140f, p.ClippedHeight);
        Assert.Equal(0, p.ClippedLines);
    }

    [Fact]
    public void PlaceBlockInfo_CustomCap_ScaledByGuiScale()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(gear: null, content: 500f, scale: 2f, screenHeight: 1440f)
            with { HeightCap = 100f });
        Assert.True(p.Fits);
        Assert.Equal(200f, p.EffectiveCap);
        Assert.Equal(200f, p.Height);
    }

    // ---------- ClippedLines ----------

    [Theory]
    [InlineData(20f, 20f, 1)]
    [InlineData(1f, 20f, 1)]
    [InlineData(21f, 20f, 2)]
    [InlineData(60f, 20f, 3)]
    [InlineData(60.000004f, 20f, 3)] // float sliver: no extra line
    [InlineData(0.3f, 0.1f, 3)]
    [InlineData(140f, 20f, 7)]
    [InlineData(141f, 20f, 8)]
    [InlineData(0.001f, 20f, 1)] // any real clip hides at least one line
    public void ClippedLines_CeilOfClippedOverLineHeight(float clipped, float line, int expected)
    {
        Assert.Equal(expected, UixHudPlacement.ClippedLines(clipped, line));
    }

    [Theory]
    [InlineData(0f, 20f)]
    [InlineData(-5f, 20f)]
    [InlineData(10f, 0f)]
    [InlineData(10f, -20f)]
    [InlineData(float.NaN, 20f)]
    [InlineData(10f, float.NaN)]
    [InlineData(float.PositiveInfinity, 20f)]
    [InlineData(10f, float.PositiveInfinity)]
    public void ClippedLines_NothingOrUnusable_Zero(float clipped, float line)
    {
        Assert.Equal(0, UixHudPlacement.ClippedLines(clipped, line));
    }

    // ---------- unusable scale / negative tunables ----------

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(0.005f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void PlaceBlockInfo_UnusableScale_ActsAsScale1(float scale)
    {
        UixBlockInfoPlacement expected = UixHudPlacement.PlaceBlockInfo(Input(content: 300f, lineHeight: 20f, scale: 1f,
            icon: UixHudPlacement.ToolModeIconRect(640f, 360f, 1f)));
        UixBlockInfoPlacement actual = UixHudPlacement.PlaceBlockInfo(Input(content: 300f, lineHeight: 20f, scale: scale,
            icon: UixHudPlacement.ToolModeIconRect(640f, 360f, scale)));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void PlaceBlockInfo_NegativeGapLiftClearance_TreatedAsZero()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f) with { Gap = -10f, LiftFactor = -1f, Clearance = -5f });
        UixBlockInfoPlacement zero = UixHudPlacement.PlaceBlockInfo(Input(content: 100f) with { Gap = 0f, LiftFactor = 0f, Clearance = 0f });
        Assert.Equal(zero, p);
        Assert.Equal(608f, p.Limit); // round(607.75)
        Assert.Equal(0f, p.Lift);
        Assert.Equal(608f, p.Bottom);
        Assert.Equal(367f, p.ClearanceLine);
        Assert.Equal(508f, p.Top);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void PlaceBlockInfo_NonFiniteTunables_TreatedAsZero(float bad)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f) with { Gap = bad, LiftFactor = bad, Clearance = bad });
        Assert.Equal(608f, p.Limit);
        Assert.Equal(0f, p.Lift);
        Assert.Equal(367f, p.ClearanceLine);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void PlaceBlockInfo_NegativeContent_TreatedAsZero(float content)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: content));
        Assert.True(p.Fits);
        Assert.Equal(0f, p.Height);
        Assert.Equal(p.Bottom, p.Top);
        Assert.Equal(0f, p.ClippedHeight);
    }

    /// <summary>
    /// Spec (mockup <c>proposedLayout</c>: <c>fits = min(cap, limit - clear) &gt;= MIN_PANEL</c>): a height cap below the name-only
    /// height (including a negative cap, treated as 0) leaves no room for the name line, so the panel falls back to the top centre
    /// instead of being drawn with its name clipped.
    /// </summary>
    [Theory]
    [InlineData(-50f)]
    [InlineData(0f)]
    [InlineData(30f)]
    public void PlaceBlockInfo_CapBelowNameOnlyHeight_FallsBackToTopCentre(float cap)
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f) with { HeightCap = cap });
        Assert.False(p.Fits, $"cap {cap}: placed with height {p.Height} although the name line ({UixHudPlacement.NameOnlyPanelHeight}) does not fit");
        Assert.Equal(10f, p.Top);
        Assert.Equal(100f, p.Height);
        Assert.Equal(0f, p.ClippedHeight);
    }

    [Fact]
    public void PlaceBlockInfo_CapExactlyNameOnlyHeight_Fits()
    {
        UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(Input(content: 100f) with { HeightCap = 38f });
        Assert.True(p.Fits);
        Assert.Equal(38f, p.Height);
    }

    // ---------- ToolModeIconRect / ToolModeGlyphRect ----------

    [Theory]
    [InlineData(1f, 650f, 364f, 24f)]
    [InlineData(2f, 660f, 368f, 48f)]
    [InlineData(1.5f, 655f, 366f, 36f)]
    [InlineData(1.25f, 653f, 365f, 30f)] // 652.5 rounds half up
    public void ToolModeIconRect_CrosshairPlusScaledOffset(float scale, float x, float y, float size)
    {
        AssertRect(UixHudPlacement.ToolModeIconRect(640f, 360f, scale), x, y, size, size);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void ToolModeIconRect_Default_NeverOverlapsCrosshair(float scale)
    {
        UixRect r = UixHudPlacement.ToolModeIconRect(640f, 360f, scale);
        Assert.True(r.X >= 640f + UixHudPlacement.CrosshairHalf * scale, $"icon x {r.X} overlaps the crosshair");
    }

    [Fact]
    public void ToolModeIconRect_CustomOffsetsAndSize()
    {
        AssertRect(UixHudPlacement.ToolModeIconRect(100f, 50f, 2f, offsetX: -20f, offsetY: 30f, size: 10f), 60f, 110f, 20f, 20f);
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void ToolModeIconRect_UnusableSize_Zero(float size)
    {
        AssertRect(UixHudPlacement.ToolModeIconRect(640f, 360f, 1f, size: size), 650f, 364f, 0f, 0f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ToolModeIconRect_UnusableScale_ActsAsScale1(float scale)
    {
        Assert.Equal(UixHudPlacement.ToolModeIconRect(640f, 360f, 1f), UixHudPlacement.ToolModeIconRect(640f, 360f, scale));
    }

    [Fact]
    public void ToolModeGlyphRect_InsetByScaledInset()
    {
        AssertRect(UixHudPlacement.ToolModeGlyphRect(new UixRect(650f, 364f, 24f, 24f), 1f), 652f, 366f, 20f, 20f);
        AssertRect(UixHudPlacement.ToolModeGlyphRect(new UixRect(660f, 368f, 48f, 48f), 2f), 664f, 372f, 40f, 40f);
        AssertRect(UixHudPlacement.ToolModeGlyphRect(new UixRect(0f, 0f, 30f, 30f), 1.25f), 3f, 3f, 24f, 24f); // 2.5 -> 3
    }

    [Fact]
    public void ToolModeGlyphRect_TinyBox_NeverInvertsSize()
    {
        UixRect g = UixHudPlacement.ToolModeGlyphRect(new UixRect(0f, 0f, 4f, 6f), 2f); // inset 4 capped at half the short side
        AssertRect(g, 2f, 2f, 0f, 2f);
        Assert.True(g.Width >= 0f && g.Height >= 0f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void ToolModeGlyphRect_UnusableScale_ActsAsScale1(float scale)
    {
        AssertRect(UixHudPlacement.ToolModeGlyphRect(new UixRect(650f, 364f, 24f, 24f), scale), 652f, 366f, 20f, 20f);
    }

    // ---------- HeldItemNameRect ----------

    [Fact]
    public void HeldItemNameRect_LeftOfWidestInfoPanel_AboveAnchor()
    {
        UixRect r = UixHudPlacement.HeldItemNameRect(640f, 540f, 120f, 26f, 1f);
        AssertRect(r, 256f, 508f, 120f, 26f); // right = 640 - 258 - 6 = 376; bottom = 540 - 6
        Assert.Equal(640f - 258f - 6f, r.Right);
        Assert.Equal(534f, r.Bottom);
    }

    [Fact]
    public void HeldItemNameRect_Scale1_5_ScalesGaps()
    {
        UixRect r = UixHudPlacement.HeldItemNameRect(960f, 1000f, 150f, 30f, 1.5f);
        AssertRect(r, 960f - 396f - 150f, 1000f - 9f - 30f, 150f, 30f); // (258 + 6) x 1.5 = 396
        Assert.True(r.Right <= 960f - UixHudPlacement.InfoPanelHalfMaxWidth * 1.5f); // never touches the widest panel
    }

    [Fact]
    public void HeldItemNameRect_RoundsPosition()
    {
        AssertRect(UixHudPlacement.HeldItemNameRect(640.5f, 540.5f, 120f, 26f, 1f), 257f, 509f, 120f, 26f); // 256.5, 508.5
    }

    [Fact]
    public void HeldItemNameRect_PushedPastLeftEdge_ClampedToZero()
    {
        // 1280 x 720 at scale 2: right edge 640 - 528 = 112, a 240 wide name would start at -128.
        UixRect r = UixHudPlacement.HeldItemNameRect(640f, 1000f, 240f, 40f, 2f);
        Assert.Equal(0f, r.X);
        Assert.Equal(240f, r.Width);
        Assert.Equal(1000f - 12f - 40f, r.Y);
    }

    [Fact]
    public void HeldItemNameRect_PushedPastTopEdge_ClampedToZero()
    {
        UixRect r = UixHudPlacement.HeldItemNameRect(640f, 10f, 120f, 26f, 1f);
        Assert.Equal(0f, r.Y);
        Assert.Equal(26f, r.Height);
        Assert.Equal(256f, r.X);
    }

    [Fact]
    public void HeldItemNameRect_NegativeSize_Zero()
    {
        UixRect r = UixHudPlacement.HeldItemNameRect(640f, 540f, -10f, float.NaN, 1f);
        AssertRect(r, 376f, 534f, 0f, 0f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void HeldItemNameRect_UnusableScale_ActsAsScale1(float scale)
    {
        Assert.Equal(UixHudPlacement.HeldItemNameRect(640f, 540f, 120f, 26f, 1f), UixHudPlacement.HeldItemNameRect(640f, 540f, 120f, 26f, scale));
    }

    // ---------- VanillaGearTop ----------

    [Fact]
    public void VanillaGearTop_Scale1_720()
    {
        // shade 720 - 80 + 15 = 655; texture 85 + 10 = 95; 655 - 0.55 x 95 + 5.
        Assert.Equal(Gear720, UixHudPlacement.VanillaGearTop(720f, 1f), Eps);
    }

    [Fact]
    public void VanillaGearTop_Scale2_720()
    {
        // shade 720 - 160 + 30 = 590; texture 170 + 10 = 180; 590 - 99 + 5 (padding not scaled).
        Assert.Equal(496f, UixHudPlacement.VanillaGearTop(720f, 2f), Eps);
    }

    [Fact]
    public void VanillaGearTop_Scale1_5_CeilsTheDisc()
    {
        // shade 1080 - 120 + 22.5 = 982.5; texture ceil(127.5) + 10 = 138; 982.5 - 75.9 + 5.
        Assert.Equal(911.6f, UixHudPlacement.VanillaGearTop(1080f, 1.5f), 0.01f);
    }

    /// <summary>Same formula as the mockup's <c>geometry()</c> (effective units x scale).</summary>
    [Theory]
    [InlineData(720f, 1f)]
    [InlineData(1080f, 1.25f)]
    [InlineData(576f, 1.5f)]
    [InlineData(1440f, 2f)]
    public void VanillaGearTop_MatchesMockupGeometry(float h, float s)
    {
        double units = h / s;
        double tex = (Math.Ceiling(85.0 * s) + 10.0) / s;
        double gearTopUnits = units - 80.0 + 15.0 - 0.55 * tex + 5.0 / s;
        Assert.Equal((float)(gearTopUnits * s), UixHudPlacement.VanillaGearTop(h, s), 0.01f);
    }

    [Fact]
    public void VanillaGearTop_MeasuredHotbarHeight_Used()
    {
        Assert.Equal(587.75f, UixHudPlacement.VanillaGearTop(720f, 1f, 100f), Eps); // 720 - 100 + 15 - 52.25 + 5
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-80f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void VanillaGearTop_UnusableHotbarHeight_DefaultsToScaled80(float hotbar)
    {
        Assert.Equal(496f, UixHudPlacement.VanillaGearTop(720f, 2f, hotbar), Eps);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void VanillaGearTop_UnusableScale_ActsAsScale1(float scale)
    {
        Assert.Equal(Gear720, UixHudPlacement.VanillaGearTop(720f, scale), Eps);
    }

    // ---------- IsStatusBarCandidate ----------

    [Fact]
    public void IsStatusBarCandidate_HealthAndSatietyBars_Count()
    {
        // 1280 x 720 at scale 1: health / satiety 348.5 x 10 at y 640 inside the 850 wide statbar box.
        Assert.True(UixHudPlacement.IsStatusBarCandidate(new UixRect(215f, 640f, 348.5f, 10f), 640f, 720f, 1f));
        Assert.True(UixHudPlacement.IsStatusBarCandidate(new UixRect(715.5f, 640f, 348.5f, 10f), 640f, 720f, 1f));
    }

    [Fact]
    public void IsStatusBarCandidate_BossBarAtTop_DoesNotCount()
    {
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(440f, 20f, 400f, 12f), 640f, 720f, 1f));
    }

    [Theory]
    [InlineData(360f, true)] // exactly the middle
    [InlineData(359.5f, false)]
    [InlineData(719f, true)]
    [InlineData(720f, false)] // at / below the bottom edge
    [InlineData(800f, false)]
    public void IsStatusBarCandidate_LowerHalfOnly(float y, bool expected)
    {
        Assert.Equal(expected, UixHudPlacement.IsStatusBarCandidate(new UixRect(500f, y, 200f, 10f), 640f, 720f, 1f));
    }

    [Theory]
    [InlineData(115f, 100f, false)] // right edge exactly at the band edge 215
    [InlineData(116f, 100f, true)]
    [InlineData(1065f, 100f, false)] // left edge exactly at the band edge 1065
    [InlineData(1064f, 100f, true)]
    [InlineData(0f, 50f, false)] // beside the left screen edge
    [InlineData(1230f, 50f, false)] // beside the right screen edge
    public void IsStatusBarCandidate_MustOverlapHotbarBand(float x, float w, bool expected)
    {
        Assert.Equal(expected, UixHudPlacement.IsStatusBarCandidate(new UixRect(x, 600f, w, 10f), 640f, 720f, 1f));
    }

    [Fact]
    public void IsStatusBarCandidate_BandScalesWithGuiScale()
    {
        var bar = new UixRect(0f, 600f, 100f, 10f);
        Assert.False(UixHudPlacement.IsStatusBarCandidate(bar, 640f, 720f, 1f)); // band 215 .. 1065
        Assert.True(UixHudPlacement.IsStatusBarCandidate(bar, 640f, 720f, 2f)); // band -210 .. 1490
    }

    [Theory]
    [InlineData(0f, 10f)]
    [InlineData(100f, 0f)]
    [InlineData(-100f, 10f)]
    [InlineData(100f, -10f)]
    [InlineData(float.NaN, 10f)]
    [InlineData(100f, float.NaN)]
    public void IsStatusBarCandidate_EmptyBar_DoesNotCount(float w, float h)
    {
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(500f, 600f, w, h), 640f, 720f, 1f));
    }

    [Fact]
    public void IsStatusBarCandidate_NonFinitePosition_DoesNotCount()
    {
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(float.NaN, 600f, 100f, 10f), 640f, 720f, 1f));
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(500f, float.NaN, 100f, 10f), 640f, 720f, 1f));
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(500f, float.PositiveInfinity, 100f, 10f), 640f, 720f, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void IsStatusBarCandidate_UnusableScale_ActsAsScale1(float scale)
    {
        Assert.False(UixHudPlacement.IsStatusBarCandidate(new UixRect(115f, 600f, 100f, 10f), 640f, 720f, scale));
        Assert.True(UixHudPlacement.IsStatusBarCandidate(new UixRect(116f, 600f, 100f, 10f), 640f, 720f, scale));
    }

    [Fact]
    public void Placement_Grid_AllFinite()
    {
        float[] scales = { 1f, 1.5f, 2f, 3f };
        foreach (float s in scales)
        {
            foreach ((float w, float h) in new[] { (1024f, 576f), (1280f, 720f), (1920f, 1080f), (2560f, 1440f) })
            {
                float gear = UixHudPlacement.VanillaGearTop(h, s);
                UixBlockInfoPlacement p = UixHudPlacement.PlaceBlockInfo(new UixHudPlacementInput(h, s, h / 2f,
                    UixHudPlacement.ToolModeIconRect(w / 2f, h / 2f, s), gear, null, 120f * s, 18f * s));
                float[] values = { p.Limit, p.Lift, p.Bottom, p.ClearanceLine, p.EffectiveCap, p.Top, p.Height, p.ClippedHeight };
                Assert.All(values, v => Assert.True(float.IsFinite(v)));
                Assert.True(p.Height >= 0f && p.ClippedHeight >= 0f && p.ClippedLines >= 0);
            }
        }
    }
}
