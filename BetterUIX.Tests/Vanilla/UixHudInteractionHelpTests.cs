using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// TODO-0468, part of MoveBlockInfoHud: <see cref="UixHudPlacement.InteractionHelpTop"/> lifts the held-item interaction help above the
/// moved block / entity info panel when the drawn help, grown by the gap, overlaps it; otherwise it returns vanilla's top unchanged.
/// Expected values are hand-computed in render pixels (1280 x 720 frame unless stated).
/// </summary>
public class UixHudInteractionHelpTests
{
    private const float Eps = 1e-3f;

    /// <summary>A 516 wide info panel centred on a 1280 frame, top 400, 120 high (bottom 520).</summary>
    private static readonly UixRect Panel = new(382f, 400f, 516f, 120f);

    /// <summary>A help line centred under the panel, 400 wide, <paramref name="height"/> high, top <paramref name="y"/>.</summary>
    private static UixRect Help(float y, float height = 30f, float x = 440f, float width = 400f) => new(x, y, width, height);

    [Fact]
    public void Gap_Is6Units()
    {
        Assert.Equal(6f, UixHudPlacement.InteractionHelpGap);
    }

    // ---------- no panel ----------

    [Fact]
    public void NoPanel_ReturnsVanillaTop()
    {
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f), null, 1f), Eps);
    }

    [Theory]
    [InlineData(0f, 120f)]
    [InlineData(516f, 0f)]
    [InlineData(-516f, 120f)]
    [InlineData(516f, -120f)]
    [InlineData(float.NaN, 120f)]
    [InlineData(516f, float.NaN)]
    public void ZeroOrInvalidSizePanel_ReturnsVanillaTop(float width, float height)
    {
        var panel = new UixRect(382f, 400f, width, height);
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f), panel, 1f), Eps);
    }

    // ---------- no overlap ----------

    [Theory]
    [InlineData(300f)] // bottom 330, far above
    [InlineData(364f)] // bottom 394 = panel top - gap: already lifted
    public void HelpAlreadyAbovePanel_Unchanged(float y)
    {
        Assert.Equal(y, UixHudPlacement.InteractionHelpTop(Help(y), Panel, 1f), Eps);
    }

    [Theory]
    [InlineData(526f)] // top = panel bottom + gap: touching the grown panel does not count
    [InlineData(600f)]
    public void HelpFullyBelowPanelBeyondGap_Unchanged(float y)
    {
        Assert.Equal(y, UixHudPlacement.InteractionHelpTop(Help(y), Panel, 1f), Eps);
    }

    [Theory]
    [InlineData(0f, 300f)]    // right 300, left of the panel (x 382)
    [InlineData(0f, 382f)]    // right edge touches the panel's left edge
    [InlineData(898f, 300f)]  // left edge touches the panel's right edge (898)
    [InlineData(1000f, 200f)] // right of the panel
    public void NoHorizontalOverlap_Unchanged(float x, float width)
    {
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f, x: x, width: width), Panel, 1f), Eps);
    }

    // ---------- lift ----------

    [Theory]
    // help y, help h, panel y, panel h, expected = panel y - 6 - help h
    [InlineData(500f, 30f, 400f, 120f, 364f)]  // help inside the panel
    [InlineData(365f, 30f, 400f, 120f, 364f)]  // one pixel into the gap above
    [InlineData(525f, 30f, 400f, 120f, 364f)]  // one pixel into the gap below: still lifted above the panel
    [InlineData(470f, 60f, 400f, 120f, 334f)]  // two-line help
    [InlineData(440f, 90f, 400f, 120f, 304f)]  // three-line help
    [InlineData(470f, 60f, 482f, 38f, 416f)]   // name-only panel
    [InlineData(420f, 60f, 300f, 160f, 234f)]  // capped panel, help over its lower edge
    public void Overlap_LiftsBottomToPanelTopMinusGap(float helpY, float helpHeight, float panelY, float panelHeight, float expected)
    {
        var panel = new UixRect(382f, panelY, 516f, panelHeight);
        float top = UixHudPlacement.InteractionHelpTop(Help(helpY, helpHeight), panel, 1f);
        Assert.Equal(expected, top, Eps);
        Assert.Equal(panelY - UixHudPlacement.InteractionHelpGap, top + helpHeight, Eps);
    }

    [Theory]
    [InlineData(2f, 358f)]    // gap 12
    [InlineData(1.5f, 361f)]  // gap 9
    [InlineData(1.25f, 362f)] // gap 7.5 -> 8
    public void Gap_IsScaledAndRounded(float scale, float expected)
    {
        Assert.Equal(expected, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, scale), Eps);
    }

    [Fact]
    public void ExplicitGap_IsUsed_NegativeOrNaNGapIsZero()
    {
        Assert.Equal(360f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, gap: 10f), Eps);
        Assert.Equal(370f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, gap: 0f), Eps);
        Assert.Equal(370f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, gap: -10f), Eps);
        Assert.Equal(370f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, gap: float.NaN), Eps);
    }

    [Fact]
    public void Result_IsRounded()
    {
        var panel = new UixRect(382f, 400.3f, 516f, 120f);
        Assert.Equal(364f, UixHudPlacement.InteractionHelpTop(Help(500f), panel, 1f), Eps); // 364.3 -> 364
        panel = new UixRect(382f, 400.6f, 516f, 120f);
        Assert.Equal(365f, UixHudPlacement.InteractionHelpTop(Help(500f), panel, 1f), Eps); // 364.6 -> 365
    }

    // ---------- render offset (cinematic slide) ----------

    [Fact]
    public void RenderOffset_SlideIntoPanel_Lifts()
    {
        // Layout 320..350 is clear of the panel; slid down 50 it is drawn at 370..400 and overlaps the gap above the panel top.
        Assert.Equal(320f, UixHudPlacement.InteractionHelpTop(Help(320f), Panel, 1f), Eps);
        float top = UixHudPlacement.InteractionHelpTop(Help(320f), Panel, 1f, renderOffsetY: 50f);
        Assert.Equal(314f, top, Eps);
        Assert.Equal(394f, top + 50f + 30f, Eps); // drawn bottom = panel top - gap
    }

    [Fact]
    public void RenderOffset_SlideOutOfPanel_Unchanged()
    {
        // Layout 500..530 overlaps; slid down 100 it is drawn at 600..630, below the grown panel.
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, renderOffsetY: 100f), Eps);
    }

    [Fact]
    public void RenderOffset_NegativeSlide_Lifts()
    {
        // Layout 560..590 is below; slid up 60 it is drawn at 500..530 and overlaps.
        Assert.Equal(560f, UixHudPlacement.InteractionHelpTop(Help(560f), Panel, 1f), Eps);
        Assert.Equal(424f, UixHudPlacement.InteractionHelpTop(Help(560f), Panel, 1f, renderOffsetY: -60f), Eps); // 400 - 6 - 30 + 60
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void RenderOffset_NonFinite_IsZero(float offset)
    {
        Assert.Equal(364f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, 1f, offset), Eps);
        Assert.Equal(320f, UixHudPlacement.InteractionHelpTop(Help(320f), Panel, 1f, offset), Eps);
    }

    // ---------- clamps ----------

    [Fact]
    public void ClampedAtScreenTop()
    {
        // Panel at 50, a 100 high help would go to -56: stays at 0 and overlaps instead of vanishing.
        var panel = new UixRect(382f, 50f, 516f, 120f);
        Assert.Equal(0f, UixHudPlacement.InteractionHelpTop(Help(60f, 100f), panel, 1f), Eps);
    }

    [Fact]
    public void ClampedAtScreenTop_WithRenderOffset_DrawnTopIsZero()
    {
        var panel = new UixRect(382f, 50f, 516f, 120f);
        float top = UixHudPlacement.InteractionHelpTop(Help(60f, 100f), panel, 1f, renderOffsetY: 20f);
        Assert.Equal(-20f, top, Eps);
        Assert.Equal(0f, top + 20f, Eps);
    }

    [Fact]
    public void NeverLowerThanVanillaTop()
    {
        // Vanilla top -10 (partly off screen); the screen-top clamp (0) would push it down: vanilla's top wins.
        var panel = new UixRect(382f, 50f, 516f, 40f);
        Assert.Equal(-10f, UixHudPlacement.InteractionHelpTop(Help(-10f, 100f), panel, 1f), Eps);
    }

    [Theory]
    [InlineData(500f, 30f, 0f, 1f)]
    [InlineData(470f, 60f, 0f, 1f)]
    [InlineData(320f, 30f, 50f, 1f)]
    [InlineData(500f, 30f, 0f, 1.25f)]
    [InlineData(60f, 100f, 0f, 1f)]
    public void SecondCallOnLiftedResult_IsNoOp(float helpY, float helpHeight, float offset, float scale)
    {
        var panel = helpHeight >= 100f ? new UixRect(382f, 50f, 516f, 120f) : Panel;
        float first = UixHudPlacement.InteractionHelpTop(Help(helpY, helpHeight), panel, scale, offset);
        float second = UixHudPlacement.InteractionHelpTop(Help(first, helpHeight), panel, scale, offset);
        Assert.Equal(first, second, Eps);
    }

    [Fact]
    public void SecondCallOnLiftedResult_UnroundedPanelTop_IsNoOp()
    {
        foreach (float panelY in new[] { 400.3f, 400.5f, 400.6f, 400.9f })
        {
            var panel = new UixRect(382f, panelY, 516f, 120f);
            float first = UixHudPlacement.InteractionHelpTop(Help(500f), panel, 1f);
            float second = UixHudPlacement.InteractionHelpTop(Help(first), panel, 1f);
            Assert.Equal(first, second, Eps);
        }
    }

    // ---------- non-finite inputs ----------

    [Theory]
    [InlineData(float.NaN, 400f)]
    [InlineData(382f, float.NaN)]
    [InlineData(float.PositiveInfinity, 400f)]
    [InlineData(382f, float.NegativeInfinity)]
    public void NonFinitePanelPosition_ReturnsVanillaTop(float x, float y)
    {
        var panel = new UixRect(x, y, 516f, 120f);
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f), panel, 1f), Eps);
    }

    [Fact]
    public void NonFiniteHelpY_ReturnedAsIs()
    {
        Assert.True(float.IsNaN(UixHudPlacement.InteractionHelpTop(Help(float.NaN), Panel, 1f)));
        Assert.Equal(float.PositiveInfinity, UixHudPlacement.InteractionHelpTop(Help(float.PositiveInfinity), Panel, 1f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void NonFiniteHelpX_ReturnsVanillaTop(float x)
    {
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f, x: x), Panel, 1f), Eps);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-30f)]
    [InlineData(float.NaN)]
    public void EmptyOrInvalidHelpHeight_ReturnsVanillaTop(float height)
    {
        Assert.Equal(500f, UixHudPlacement.InteractionHelpTop(Help(500f, height), Panel, 1f), Eps);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(0f)]
    [InlineData(-2f)]
    public void UnusableScale_FallsBackToOne(float scale)
    {
        Assert.Equal(364f, UixHudPlacement.InteractionHelpTop(Help(500f), Panel, scale), Eps);
    }
}
