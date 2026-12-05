using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Batch 2 HUD restyle, overlays: <see cref="UixItemTooltipLayout"/> / <see cref="UixItemTooltipStyles"/>,
/// <see cref="UixKeyHintLayout"/> / <see cref="UixKeyHintStyles"/> (vanilla <c>HotkeyComponent.DrawHotkey</c> parity),
/// <see cref="UixIngameErrorLayout"/> and <see cref="UixIngameDiscoveryLayout"/>.
/// </summary>
public class UixHudOverlayTests
{
    private const float Eps = 1e-4f;
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static void AssertNear(double expected, double actual, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void AssertColorNear(UixColor expected, UixColor actual, string what = "")
    {
        AssertNear(expected.R, actual.R, what + ".R");
        AssertNear(expected.G, actual.G, what + ".G");
        AssertNear(expected.B, actual.B, what + ".B");
        AssertNear(expected.A, actual.A, what + ".A");
    }

    private static void AssertRectNear(UixRect expected, UixRect actual, string what = "")
    {
        AssertNear(expected.X, actual.X, what + ".X");
        AssertNear(expected.Y, actual.Y, what + ".Y");
        AssertNear(expected.Width, actual.Width, what + ".Width");
        AssertNear(expected.Height, actual.Height, what + ".Height");
    }

    // ================= Item tooltip =================

    [Fact]
    public void ItemTooltip_Constants()
    {
        Assert.Equal(40f, UixItemTooltipLayout.WellExtra);
        Assert.Equal(3f, UixItemTooltipLayout.CardElevation);
    }

    [Theory]
    [InlineData(1f, 104f, 5f)] // vanilla passive slot box: 64 + 40
    [InlineData(1.5f, 156f, 7.5f)]
    [InlineData(2f, 208f, 10f)]
    [InlineData(1.25f, 130f, 6.25f)]
    [InlineData(1.3f, 135f, 6.5f)] // 135.2 floored
    [InlineData(0.875f, 91f, 4.375f)]
    public void ItemTooltip_Well_ScaledFloored(float scale, float size, float marginOffset)
    {
        UixRect w = UixItemTooltipLayout.Well(10f, 20f, 5f, 64f, scale);
        AssertRectNear(new UixRect(10f, 20f + marginOffset, size, size), w);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ItemTooltip_Well_InvalidScale_One(float scale)
    {
        AssertRectNear(new UixRect(10f, 25f, 104f, 104f), UixItemTooltipLayout.Well(10f, 20f, 5f, 64f, scale));
    }

    [Theory]
    [InlineData(-10f, 1f, 40f)]
    [InlineData(0f, 1f, 40f)]
    [InlineData(-64f, 2f, 80f)]
    [InlineData(32f, 1f, 72f)]
    public void ItemTooltip_Well_StackSize(float stack, float scale, float expected)
    {
        UixRect w = UixItemTooltipLayout.Well(0f, 0f, 0f, stack, scale);
        Assert.Equal(expected, w.Width);
        Assert.Equal(expected, w.Height);
    }

    [Fact]
    public void ItemTooltip_Styles_CardAndWell()
    {
        UixVisual card = UixItemTooltipStyles.Card(Theme);
        Assert.Equal(UixCardStyles.Card(Theme, raised: true).Normal with { Radius = Theme.Radii.Md, Elevation = 3f }, card);
        Assert.Equal(Theme.Radii.Md, card.Radius);
        Assert.Equal(3f, card.Elevation);

        UixVisual well = UixItemTooltipStyles.Well(Theme);
        Assert.Equal(UixSlotStyles.Resolve(Theme, UixSlotState.Normal) with { Radius = Theme.Radii.Md }, well);
        Assert.Equal(Theme.Radii.Md, well.Radius);

        Assert.Throws<ArgumentNullException>(() => UixItemTooltipStyles.Card(null!));
        Assert.Throws<ArgumentNullException>(() => UixItemTooltipStyles.Well(null!));
    }

    // ================= Key hints: vanilla DrawHotkey parity =================

    private readonly record struct VanillaHotkey(bool HasPlus, double PlusX, double PlusY, double ChipX, double ChipY, double ChipWidth,
        double ChipHeight, int TextX, int TextY, double Advance);

    /// <summary>
    /// Vanilla <c>HotkeyComponent.DrawHotkey</c> (VintagestoryAPI 1.22, decompiled) with <c>GuiElement.scaled(v) = v x scale</c>:
    /// the "+" at (x + spacing, y + (line - textH) / 2 + scaled(2)) when x &gt; 0, then x += plus + 2 spacing; the round
    /// rectangle at (x + 1, y + 1, (int)(w + scaled(pad x 2)), line); the label at ((int)(x + 1 + scaled(pad)),
    /// (int)(y + (line - textH) / 2 + scaled(1))); returns (int)(x + spacing + w + scaled(pad x 2)).
    /// </summary>
    private static VanillaHotkey Vanilla(double x, double y, double width, double lineheight, double textHeight, double pluswidth,
        double symbolspacing, double leftRightPadding, double scale)
    {
        double Scaled(double v) => v * scale;
        bool plus = false;
        double px = 0, py = 0;
        if (x > 0.0)
        {
            plus = true;
            px = x + symbolspacing;
            py = y + (lineheight - textHeight) / 2.0 + Scaled(2.0);
            x += pluswidth + 2.0 * symbolspacing;
        }
        int chipW = (int)(width + Scaled(leftRightPadding * 2.0));
        int tx = (int)(x + 1.0 + Scaled(leftRightPadding));
        int ty = (int)(y + (lineheight - textHeight) / 2.0 + Scaled(1.0));
        double advance = (int)(x + symbolspacing + width + Scaled(leftRightPadding * 2.0));
        return new VanillaHotkey(plus, px, py, x + 1.0, y + 1.0, chipW, lineheight, tx, ty, advance);
    }

    private static void AssertMatchesVanilla(VanillaHotkey v, UixKeyChipGeometry g, string what)
    {
        Assert.Equal(v.HasPlus, g.HasPlus);
        if (v.HasPlus)
        {
            AssertNear(v.PlusX, g.PlusX, what + " plusX");
            AssertNear(v.PlusY, g.PlusY, what + " plusY");
        }
        AssertNear(v.ChipX, g.Chip.X, what + " chip.X");
        AssertNear(v.ChipY, g.Chip.Y, what + " chip.Y");
        AssertNear(v.ChipWidth, g.Chip.Width, what + " chip.W");
        AssertNear(v.ChipHeight, g.Chip.Height, what + " chip.H");
        Assert.Equal((double)v.TextX, g.TextX);
        Assert.Equal((double)v.TextY, g.TextY);
        Assert.Equal(v.Advance, g.Advance); // exact: callers pre-size textures with vanilla's value
    }

    [Fact]
    public void KeyHint_Constants()
    {
        Assert.Equal(2f, UixKeyHintLayout.ChipBottomBorder);
        Assert.Equal(0.9f, UixKeyHintLayout.ChipFillAlpha);
        Assert.Equal(6f, UixKeyHintLayout.PillPaddingLeft);
        Assert.Equal(10f, UixKeyHintLayout.PillPaddingRight);
        Assert.Equal(0.62f, UixKeyHintLayout.PillFillAlpha);
        Assert.Equal(2f, UixKeyHintLayout.PillExtraHeight);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(1.125)]
    [InlineData(0.875)]
    public void KeyHint_Chip_MatchesVanillaFormula(double scale)
    {
        foreach (double x in new[] { 0.0, -2.0, 5.0, 37.3, 120.75 })
        {
            foreach (double y in new[] { 0.0, 3.7 })
            {
                foreach (double text in new[] { 12.4, 30.0, 0.0 })
                {
                    foreach (double line in new[] { 25.0 * scale, 37.5 })
                    {
                        foreach (double textH in new[] { 16.0 * scale, 23.2 })
                        {
                            const double plus = 8.2;
                            double spacing = 5.0;
                            double pad = 4.0;
                            UixKeyChipGeometry g = UixKeyHintLayout.Chip(x, y, text, line, textH, plus, spacing, pad, scale);
                            AssertMatchesVanilla(Vanilla(x, y, text, line, textH, plus, spacing, pad, scale), g,
                                $"x={x} y={y} text={text} line={line} textH={textH} scale={scale}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void KeyHint_Chip_FirstChip_Scale1_Exact()
    {
        UixKeyChipGeometry g = UixKeyHintLayout.Chip(0, 0, 20, 25, 16, 8, 5, 4, 1);
        Assert.False(g.HasPlus);
        AssertRectNear(new UixRect(1, 1, 28, 25), g.Chip);
        Assert.Equal(5.0, g.TextX);
        Assert.Equal(5.0, g.TextY); // (int)(4.5 + 1)
        Assert.Equal(33.0, g.Advance); // (int)(0 + 5 + 20 + 8)
    }

    [Fact]
    public void KeyHint_Chip_SecondChip_PlusThenChip_Scale1_Exact()
    {
        UixKeyChipGeometry g = UixKeyHintLayout.Chip(33, 0, 20, 25, 16, 8, 5, 4, 1);
        Assert.True(g.HasPlus);
        AssertNear(38, g.PlusX, "plusX");
        AssertNear(6.5, g.PlusY, "plusY");
        AssertRectNear(new UixRect(52, 1, 28, 25), g.Chip); // x = 33 + 8 + 10
        Assert.Equal(56.0, g.TextX);
        Assert.Equal(84.0, g.Advance); // (int)(51 + 5 + 20 + 8)
    }

    [Fact]
    public void KeyHint_Chip_Scale1_5_Truncation()
    {
        UixKeyChipGeometry g = UixKeyHintLayout.Chip(0, 0, 20.7, 37.5, 24, 12, 5, 4, 1.5);
        Assert.Equal(32f, g.Chip.Width); // (int)(20.7 + 12)
        Assert.Equal(7.0, g.TextX); // (int)(1 + 6)
        Assert.Equal(8.0, g.TextY); // (int)(6.75 + 1.5)
        Assert.Equal(37.0, g.Advance); // (int)(5 + 20.7 + 12)
    }

    [Fact]
    public void KeyHint_Chip_SpacingNotScaled()
    {
        // Advance at scale 2 = (int)(spacing + text + 2 pad x 2): the symbol spacing is NOT multiplied by the scale.
        Assert.Equal(41.0, UixKeyHintLayout.Chip(0, 0, 20, 50, 32, 16, 5, 4, 2).Advance);
        UixKeyChipGeometry second = UixKeyHintLayout.Chip(41, 0, 20, 50, 32, 16, 5, 4, 2);
        AssertNear(46, second.PlusX, "plus at x + unscaled spacing");
        AssertNear(41 + 16 + 10 + 1, second.Chip.X, "chip after plus + 2 unscaled spacings");
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void KeyHint_Chain_MatchesVanillaGenHotkeyTextureLoop(double scale)
    {
        // Vanilla's GenHotkeyTexture: x = 0; foreach key part: x = DrawHotkey(..., x, ...).
        double[] widths = { 31.4, 9.6, 52.25, 14 };
        double line = 25 * scale;
        double textH = 16 * scale;
        double plus = 7.3 * scale;
        double xv = 0, xu = 0;
        foreach (double w in widths)
        {
            VanillaHotkey v = Vanilla(xv, 0, w, line, textH, plus, 5, 4, scale);
            UixKeyChipGeometry g = UixKeyHintLayout.Chip(xu, 0, w, line, textH, plus, 5, 4, scale);
            AssertMatchesVanilla(v, g, $"w={w}");
            xv = v.Advance;
            xu = g.Advance;
        }
        Assert.Equal(xv, xu);
    }

    [Theory]
    [InlineData(true, 1.0, 0.0)]
    [InlineData(true, 2.0, 0.0)]
    [InlineData(false, 1.0, 6.0)]
    [InlineData(false, 1.5, 9.0)]
    [InlineData(false, 2.0, 12.0)]
    public void KeyHint_HelpContentStart(bool well, double scale, double expected)
    {
        Assert.Equal(expected, UixKeyHintLayout.HelpContentStart(well, scale));
    }

    [Theory]
    [InlineData(0.0, 0.0, false)] // vanilla: first symbol at x 0
    [InlineData(0.5, 0.0, true)]
    [InlineData(6.0, 6.0, false)] // help line without a well: first symbol at the pill padding
    [InlineData(12.0, 12.0, false)] // scale 2 padding
    [InlineData(6.1, 6.0, true)]
    [InlineData(39.0, 6.0, true)]
    [InlineData(36.0, 0.0, true)] // after an item well (lineHeight 30 + 5 + 1)
    [InlineData(5.0, double.NaN, true)] // non-finite start counts as 0
    [InlineData(0.0, double.NaN, false)]
    [InlineData(double.NaN, 0.0, false)]
    public void KeyHint_HasSeparator(double penX, double lineStart, bool expected)
    {
        Assert.Equal(expected, UixKeyHintLayout.HasSeparator(penX, lineStart));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void KeyHint_HelpLineWithoutWell_FirstChipHasNoPlus_SecondHasOne(double scale)
    {
        // Regression: a held-item help line "Ctrl + [right mouse] : Place on ground" drew a leading "+" because the pen
        // starts at the pill padding (x > 0) when the line has no item well.
        double start = UixKeyHintLayout.HelpContentStart(false, scale);
        UixKeyChipGeometry first = UixKeyHintLayout.Chip(start, 0, 20, 25 * scale, 16 * scale, 8, 5, 10, scale, start);
        Assert.False(first.HasPlus);
        AssertNear(start + 1, first.Chip.X, "first chip right at the line start");
        UixKeyChipGeometry second = UixKeyHintLayout.Chip(first.Advance, 0, 20, 25 * scale, 16 * scale, 8, 5, 10, scale, start);
        Assert.True(second.HasPlus);
        Assert.True(UixKeyHintLayout.HasSeparator(second.Advance, start), "a mouse icon after the chips gets a '+'");
    }

    [Fact]
    public void KeyHint_Chip_DefaultLineStart_IsVanillaZero()
    {
        // The public HotkeyComponent.DrawHotkey restyle (VTML hotkeys) keeps vanilla's x > 0 rule.
        Assert.Equal(UixKeyHintLayout.Chip(6, 0, 20, 25, 16, 8, 5, 4, 1), UixKeyHintLayout.Chip(6, 0, 20, 25, 16, 8, 5, 4, 1, 0));
        Assert.True(UixKeyHintLayout.Chip(6, 0, 20, 25, 16, 8, 5, 4, 1).HasPlus);
        UixKeyChipGeometry atStart = UixKeyHintLayout.Chip(6, 0, 20, 25, 16, 8, 5, 4, 1, 6);
        Assert.False(atStart.HasPlus);
        Assert.Equal(UixKeyHintLayout.Chip(0, 0, 20, 25, 16, 8, 5, 4, 1).Chip.Width, atStart.Chip.Width);
    }

    [Theory]
    [InlineData(100.0, 5.0, 25.0, 1.0, 110f, 27f)]
    [InlineData(100.0, 5.0, 25.0, 2.0, 120f, 29f)]
    [InlineData(100.0, 5.0, 37.5, 1.5, 115f, 40.5f)]
    [InlineData(-30.0, 5.0, 25.0, 1.0, 10f, 27f)] // negative end -> just the right padding
    [InlineData(0.0, 0.0, 25.0, 2.0, 20f, 29f)]
    public void KeyHint_HelpPill(double end, double y, double line, double scale, float width, float height)
    {
        UixRect r = UixKeyHintLayout.HelpPill(end, y, line, scale);
        AssertRectNear(new UixRect(0f, (float)y, width, height), r);
    }

    [Fact]
    public void KeyHint_Styles()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual chip = UixKeyHintStyles.Chip(Theme);
        AssertColorNear(c.SurfaceRaised.MultiplyAlpha(0.9f), chip.FillFrom, "chip fill");
        AssertColorNear(c.SurfaceRaised.MultiplyAlpha(0.9f), chip.FillTo, "chip fill to");
        AssertColorNear(c.Border, chip.BorderColor, "chip border");
        AssertColorNear(c.Text, chip.TextColor, "chip text");
        Assert.Equal(1f, chip.BorderWidth);
        Assert.Equal(Theme.Radii.Sm, chip.Radius);

        AssertColorNear(c.TextMuted, UixKeyHintStyles.Plus(Theme), "plus");

        UixVisual pill = UixKeyHintStyles.Pill(Theme);
        AssertColorNear(c.Surface.MultiplyAlpha(0.62f), pill.FillFrom, "pill fill");
        AssertColorNear(c.Text, pill.TextColor, "pill text");
        Assert.Equal(Theme.Radii.Full, pill.Radius);
        Assert.Equal(0f, pill.BorderWidth);

        Assert.Throws<ArgumentNullException>(() => UixKeyHintStyles.Chip(null!));
        Assert.Throws<ArgumentNullException>(() => UixKeyHintStyles.Plus(null!));
        Assert.Throws<ArgumentNullException>(() => UixKeyHintStyles.Pill(null!));
    }

    // ================= In-game error toast =================

    [Fact]
    public void Error_Constants()
    {
        Assert.Equal(5000, UixIngameErrorLayout.VisibleMs);
        Assert.Equal(250, UixIngameErrorLayout.FadeMs);
        Assert.Equal(12f, UixIngameErrorLayout.PaddingX);
        Assert.Equal(6f, UixIngameErrorLayout.PaddingY);
        Assert.Equal(16f, UixIngameErrorLayout.IconSize);
        Assert.Equal(6f, UixIngameErrorLayout.IconGap);
        Assert.Equal(30f, UixIngameErrorLayout.MinHeight);
        Assert.Equal(0.22f, UixIngameErrorLayout.DangerMix);
        Assert.Equal(0.88f, UixIngameErrorLayout.SurfaceAlpha);
        Assert.Equal(0.7f, UixIngameErrorLayout.BorderAlpha);
    }

    [Theory]
    [InlineData(-1L, 0f)]
    [InlineData(long.MinValue, 0f)]
    [InlineData(0L, 1f)]
    [InlineData(1000L, 1f)]
    [InlineData(4750L, 1f)] // fade starts
    [InlineData(4875L, 0.5f)]
    [InlineData(4999L, 0.004f)]
    [InlineData(5000L, 0f)] // vanilla hides after 5000 ms
    [InlineData(5001L, 0f)]
    [InlineData(long.MaxValue, 0f)]
    public void Error_Alpha_Timing(long elapsed, float expected)
    {
        AssertNear(expected, UixIngameErrorLayout.Alpha(elapsed), $"t={elapsed}");
    }

    [Fact]
    public void Error_Alpha_MonotonicFadeInUnitRange()
    {
        float previous = 1f;
        for (long t = 0; t <= 5100; t += 5)
        {
            float a = UixIngameErrorLayout.Alpha(t);
            Assert.InRange(a, 0f, 1f);
            Assert.True(a <= previous + Eps, $"alpha rose at {t}");
            previous = a;
        }
    }

    [Theory]
    [InlineData(600f, 1f, 554f)]
    [InlineData(600f, 2f, 508f)]
    [InlineData(600f, 1.5f, 531f)]
    [InlineData(10f, 1f, 1f)] // tiny lane -> 1
    [InlineData(0f, 1f, 1f)]
    [InlineData(600f, 0f, 554f)] // invalid scale -> 1
    [InlineData(600f, float.NaN, 554f)]
    public void Error_MaxTextWidth(float lane, float scale, float expected)
    {
        AssertNear(expected, UixIngameErrorLayout.MaxTextWidth(lane, scale));
    }

    [Fact]
    public void Error_Compute_Scale1_CentredInLane()
    {
        var lane = new UixRect(100, 200, 600, 30);
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(lane, 200, 16, 1f);
        AssertRectNear(new UixRect(277, 200, 246, 30), g.Toast, "toast"); // 200 + 24 + 16 + 6
        AssertNear(297, g.IconCenterX, "icon x"); // toast x + 12 + 8
        AssertNear(215, g.IconCenterY, "icon y");
        AssertNear(311, g.TextX, "text x"); // toast x + 34
        AssertNear(207, g.TextY, "text y");
    }

    [Fact]
    public void Error_Compute_Scale2()
    {
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(new UixRect(0, 0, 1200, 60), 100, 20, 2f);
        AssertRectNear(new UixRect(504, 0, 192, 60), g.Toast, "toast"); // 100 + (24 + 16 + 6) x 2, centred in 1200
        AssertNear(504 + 24 + 16, g.IconCenterX, "icon x");
        AssertNear(30, g.IconCenterY, "icon y");
        AssertNear(504 + 68, g.TextX, "text x");
        AssertNear(20, g.TextY, "text y");
    }

    [Fact]
    public void Error_Compute_TallText_GrowsAndStaysCentred()
    {
        var lane = new UixRect(100, 200, 600, 30);
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(lane, 200, 40, 1f);
        AssertNear(52, g.Toast.Height, "height = text + 12");
        AssertNear(189, g.Toast.Y, "centred on the lane");
        AssertNear(g.Toast.CenterY, g.IconCenterY, "icon centred");
        AssertNear(g.Toast.CenterY - 20, g.TextY, "text centred");
    }

    [Fact]
    public void Error_Compute_NeverWiderThanLane()
    {
        var lane = new UixRect(100, 200, 600, 30);
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(lane, 5000, 16, 1f);
        AssertRectNear(new UixRect(100, 200, 600, 30), g.Toast, "toast fills the lane");

        UixIngameErrorGeometry tiny = UixIngameErrorLayout.Compute(new UixRect(0, 0, 10, 30), 0, 16, 1f);
        AssertNear(10, tiny.Toast.Width, "tiny lane");
    }

    [Theory]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(-50f, -10f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
    public void Error_Compute_InvalidText_TreatedAsEmpty(float w, float h)
    {
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(new UixRect(0, 0, 600, 30), w, h, 1f);
        AssertRectNear(new UixRect(277, 0, 46, 30), g.Toast, "toast");
        Assert.True(float.IsFinite(g.TextX) && float.IsFinite(g.TextY) && float.IsFinite(g.IconCenterX) && float.IsFinite(g.IconCenterY));
    }

    [Fact]
    public void Error_Compute_HalfPixelCentre_RoundsHalfUpLikeThePlayground()
    {
        // Width 247 in a 600 lane: x = 100 + 176.5. The playground port (ingameErrorGeometry, JS Math.round) gives 277.
        UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(new UixRect(100, 200, 600, 30), 201, 16, 1f);
        Assert.Equal(277f, g.Toast.X);
        Assert.Equal(311f, g.TextX);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void Error_Compute_FollowsVanillaShake_SizeAndLayoutUnchanged(float scale)
    {
        // Vanilla HudIngameError shakes the lane for the first 500 ms: offset = min(0.25, 1 - t / 500) x scale x (rand x 10 - 5).
        var lane = new UixRect(400, 300, 600 * scale, 30 * scale);
        UixIngameErrorGeometry baseline = UixIngameErrorLayout.Compute(lane, 180 * scale, 16 * scale, scale);
        var rand = new Random(1234);
        for (int t = 0; t < 500; t += 20)
        {
            float amp = Math.Min(0.25f, 1f - t / 500f) * scale;
            float dx = amp * (float)(rand.NextDouble() * 10.0 - 5.0);
            float dy = amp * (float)(rand.NextDouble() * 10.0 - 5.0);
            Assert.InRange(Math.Abs(dx), 0f, 1.25f * scale + Eps);
            UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(lane.Offset(dx, dy), 180 * scale, 16 * scale, scale);

            Assert.Equal(baseline.Toast.Width, g.Toast.Width);
            Assert.Equal(baseline.Toast.Height, g.Toast.Height);
            // The toast is the shaken lane's centred rect, pixel-snapped (widths here are whole pixels).
            float rawX = lane.X + dx + (lane.Width - baseline.Toast.Width) * 0.5f;
            float rawY = lane.Y + dy + (lane.Height - baseline.Toast.Height) * 0.5f;
            Assert.True(Math.Abs(g.Toast.X - rawX) <= 0.5f + Eps, $"toast x {g.Toast.X} does not follow the lane ({rawX})");
            Assert.True(Math.Abs(g.Toast.Y - rawY) <= 0.5f + Eps, $"toast y {g.Toast.Y} does not follow the lane ({rawY})");
            AssertNear(baseline.TextX - baseline.Toast.X, g.TextX - g.Toast.X, "text x relative to toast");
            AssertNear(baseline.TextY - baseline.Toast.Y, g.TextY - g.Toast.Y, "text y relative to toast");
            AssertNear(baseline.IconCenterX - baseline.Toast.X, g.IconCenterX - g.Toast.X, "icon x relative to toast");
            AssertNear(baseline.IconCenterY - baseline.Toast.Y, g.IconCenterY - g.Toast.Y, "icon y relative to toast");
        }
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(-1, 1)]
    [InlineData(3, 0)]
    public void Error_Compute_IntegerShake_ExactTranslation(int dx, int dy)
    {
        var lane = new UixRect(100, 200, 600, 30);
        UixIngameErrorGeometry a = UixIngameErrorLayout.Compute(lane, 200, 16, 1f);
        UixIngameErrorGeometry b = UixIngameErrorLayout.Compute(lane.Offset(dx, dy), 200, 16, 1f);
        Assert.Equal(a.Toast.Offset(dx, dy), b.Toast);
        Assert.Equal(a.TextX + dx, b.TextX);
        Assert.Equal(a.TextY + dy, b.TextY);
    }

    [Fact]
    public void Error_Toast_Paint()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual v = UixIngameErrorLayout.Toast(Theme);
        UixColor expected = c.Surface.MultiplyAlpha(0.88f).Mix(c.Danger, 0.22f);
        AssertColorNear(expected, v.FillFrom, "fill");
        AssertColorNear(expected, v.FillTo, "fill to");
        AssertNear(c.Surface.A * 0.88f, v.FillFrom.A, "surface alpha kept");
        AssertColorNear(c.Danger.MultiplyAlpha(0.7f), v.BorderColor, "border");
        AssertColorNear(c.Text, v.TextColor, "text");
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(2f, v.Elevation);
        Assert.Throws<ArgumentNullException>(() => UixIngameErrorLayout.Toast(null!));
    }

    // ================= Discovery banner =================

    [Fact]
    public void Discovery_Constants()
    {
        Assert.Equal(600f, UixIngameDiscoveryLayout.VanillaBoxWidth);
        Assert.Equal(700f, UixIngameDiscoveryLayout.TextBoxWidth);
        Assert.Equal(40f, UixIngameDiscoveryLayout.RuleWidth);
        Assert.Equal(12f, UixIngameDiscoveryLayout.RuleGap);
        Assert.Equal(1f, UixIngameDiscoveryLayout.RuleThickness);
        Assert.Equal(0.7f, UixIngameDiscoveryLayout.WarningMix);
        Assert.Equal(0.6f, UixIngameDiscoveryLayout.RuleAlpha);
        Assert.Equal(0.8f, UixIngameDiscoveryLayout.StrokeAlpha);
        Assert.Equal(-50f, UixIngameDiscoveryLayout.CenteredTextX());
    }

    [Fact]
    public void Discovery_Rules_Scale1()
    {
        (UixRect l, UixRect r) = UixIngameDiscoveryLayout.Rules(500, 300, 200, 1f);
        AssertRectNear(new UixRect(348, 300, 40, 1), l, "left"); // 500 - 100 - 12 - 40; y = round(299.5)
        AssertRectNear(new UixRect(612, 300, 40, 1), r, "right");
    }

    [Fact]
    public void Discovery_Rules_Scale2()
    {
        (UixRect l, UixRect r) = UixIngameDiscoveryLayout.Rules(500, 300, 200, 2f);
        AssertRectNear(new UixRect(296, 299, 80, 2), l, "left");
        AssertRectNear(new UixRect(624, 299, 80, 2), r, "right");
    }

    [Theory]
    [InlineData(500f, 300f, 200f, 1f)]
    [InlineData(640f, 360f, 333f, 1f)]
    [InlineData(960f, 540f, 120f, 1.5f)]
    [InlineData(800f, 450f, 0f, 2f)]
    public void Discovery_Rules_SymmetricAroundCentre(float cx, float cy, float text, float scale)
    {
        (UixRect l, UixRect r) = UixIngameDiscoveryLayout.Rules(cx, cy, text, scale);
        Assert.Equal(l.Y, r.Y);
        Assert.Equal(l.Width, r.Width);
        Assert.Equal(l.Height, r.Height);
        Assert.True(Math.Abs((cx - l.Right) - (r.X - cx)) <= 1f, $"asymmetric: left {l}, right {r} around {cx}");
        Assert.True(l.Right <= cx - text / 2f - 12f * scale + 1f, "left rule overlaps the text gap");
        Assert.True(r.X >= cx + text / 2f + 12f * scale - 1f, "right rule overlaps the text gap");
    }

    [Theory]
    [InlineData(-200f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    public void Discovery_Rules_InvalidTextWidth_Zero(float text)
    {
        (UixRect l, UixRect r) = UixIngameDiscoveryLayout.Rules(500, 300, text, 1f);
        AssertRectNear(new UixRect(448, 300, 40, 1), l, "left");
        AssertRectNear(new UixRect(512, 300, 40, 1), r, "right");
    }

    [Theory]
    [InlineData(0.5f, 1f)]
    [InlineData(1f, 1f)]
    [InlineData(1.5f, 2f)]
    [InlineData(2f, 2f)]
    [InlineData(2.5f, 3f)] // half up, like the playground
    [InlineData(3f, 3f)]
    [InlineData(0f, 1f)] // invalid scale -> 1
    [InlineData(float.NaN, 1f)]
    public void Discovery_Rules_Thickness(float scale, float expected)
    {
        (UixRect l, UixRect r) = UixIngameDiscoveryLayout.Rules(500, 300, 200, scale);
        Assert.Equal(expected, l.Height);
        Assert.Equal(expected, r.Height);
    }

    [Fact]
    public void Discovery_Rules_HalfPixel_RoundsHalfUpLikeThePlayground()
    {
        // y = 301 - 0.5 = 300.5: the playground port (discoveryRules, JS Math.round) gives 301.
        (UixRect l, _) = UixIngameDiscoveryLayout.Rules(500, 301, 200, 1f);
        Assert.Equal(301f, l.Y);
    }

    [Fact]
    public void Discovery_Colours()
    {
        UixTheme t = Theme with { Colors = Theme.Colors with { Warning = Theme.Colors.Warning.WithAlpha(0.5f) } };
        UixColorTokens c = t.Colors;
        UixColor text = UixIngameDiscoveryLayout.TextColor(t);
        AssertColorNear(c.Text.Mix(c.Warning, 0.7f).WithAlpha(1f), text, "text");
        Assert.Equal(1f, text.A);
        AssertColorNear(c.Warning.MultiplyAlpha(0.6f), UixIngameDiscoveryLayout.RuleColor(t), "rule");
        Assert.Throws<ArgumentNullException>(() => UixIngameDiscoveryLayout.TextColor(null!));
        Assert.Throws<ArgumentNullException>(() => UixIngameDiscoveryLayout.RuleColor(null!));
    }
}
