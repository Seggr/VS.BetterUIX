using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixTitleBarMovableLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Math.Max(Eps, Math.Abs(expected) * 1e-6f), $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // Vanilla title bar geometry: the close icon hit rect of GuiElementDialogTitleBar.
    private static UixRect Close(float barW, float s) => UixWorldMapFrameLayout.CloseIconRect(barW, s);

    // Vanilla-sized bar: 400 x 31, "Movable" label 50 x 15, title starting at 20.
    private static UixTitleBarSwitchLayout Vanilla(float s = 1f, float barW = 400f, float labelW = 50f)
        => UixTitleBarMovableLayout.Compute(barW * s, 31f * s, Close(barW * s, s), labelW * s, 15f * s, 20f * s, s);

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixTitleBarMovableLayout.GapToClose);
        Assert.Equal(6f, UixTitleBarMovableLayout.LabelGap);
        Assert.Equal(4f, UixTitleBarMovableLayout.VerticalPadding);
        Assert.Equal(0.5f, UixTitleBarMovableLayout.MinUnit);
        Assert.Equal(0.7f, UixTitleBarMovableLayout.MaxUnit);
        Assert.Equal(22f, UixTitleBarMovableLayout.MinHitHeight);
        Assert.True(UixTitleBarMovableLayout.MinUnit <= UixTitleBarMovableLayout.MaxUnit);
        Assert.Equal(12f, UixTitleBarMovableLayout.TitleGap);
        Assert.Equal(48f, UixTitleBarMovableLayout.MinTitleWidth);
        Assert.Equal(3f, UixTitleBarMovableLayout.HitSlop);
        Assert.Equal("…", UixTitleBarMovableLayout.Ellipsis);
        Assert.True(UixTitleBarMovableLayout.HitSlop <= UixTitleBarMovableLayout.GapToClose * 0.5f);
    }

    // ---------- SwitchUnit ----------

    [Theory]
    //          barH    scale  expected
    [InlineData(31f, 1f, 0.7f)]        // vanilla bar: MaxUnit
    [InlineData(46.5f, 1.5f, 1.05f)]
    [InlineData(62f, 2f, 1.4f)]
    [InlineData(26f, 1f, 0.7f)]        // BetterUIX compact bar: MaxUnit
    [InlineData(28f, 1f, 0.7f)]        // (28 - 8) / 20 = 1 → clamped to MaxUnit
    [InlineData(22f, 1f, 0.7f)]        // (22 - 8) / 20 = 0.7 = MaxUnit exactly
    [InlineData(20f, 1f, 0.6f)]        // shrunk below MaxUnit
    [InlineData(19f, 1f, 0.55f)]
    [InlineData(40f, 2f, 1.2f)]
    [InlineData(48f, 2f, 1.4f)]
    [InlineData(18f, 1f, 0.5f)]        // (18 - 8) / 20 = 0.5 = MinUnit
    [InlineData(10f, 1f, 0.5f)]        // clamped to MinUnit
    [InlineData(1f, 2f, 1f)]           // clamped to MinUnit, times scale
    [InlineData(500f, 1f, 0.7f)]       // never larger than MaxUnit
    [InlineData(0f, 1f, 0.7f)]
    [InlineData(0f, 2f, 1.4f)]
    [InlineData(-5f, 1.5f, 1.05f)]
    [InlineData(float.NaN, 2f, 1.4f)]
    [InlineData(float.PositiveInfinity, 1.25f, 0.875f)]
    [InlineData(31f, 0f, 0.7f)]
    [InlineData(31f, -1f, 0.7f)]
    [InlineData(31f, float.NaN, 0.7f)]
    [InlineData(31f, float.PositiveInfinity, 0.7f)]
    [InlineData(float.NaN, float.NaN, 0.7f)]
    public void SwitchUnit(float barHeight, float scale, float expected)
    {
        Near(expected, UixTitleBarMovableLayout.SwitchUnit(barHeight, scale));
    }

    [Fact]
    public void SwitchUnit_VanillaBarMaxUnitAtEveryScale()
    {
        foreach (float s in new[] { 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f })
        {
            Near(s * UixTitleBarMovableLayout.MaxUnit, UixTitleBarMovableLayout.SwitchUnit(31f * s, s));
            Near(s * UixTitleBarMovableLayout.MaxUnit, UixTitleBarMovableLayout.SwitchUnit(26f * s, s));
        }
    }

    // ---------- Compute: exact numbers ----------

    [Fact]
    public void Compute_VanillaBar_Scale1()
    {
        NearRect(new UixRect(373, 5, 17, 17), Close(400, 1f));
        UixTitleBarSwitchLayout l = Vanilla();
        // Track 25.2 x 14 (0.7 of 36 x 20), right 363 = close.X - 10, centred on the close icon (13.5).
        NearRect(new UixRect(337.8f, 6.5f, 25.2f, 14), l.Track);
        NearRect(new UixRect(281.8f, 6, 50, 15), l.Label);
        // Hit: x from label - 3 to track + 3; height MinHitHeight 22 around 13.5 (more than label / track + slop).
        NearRect(new UixRect(278.8f, 2.5f, 87.2f, 22), l.Hit);
        Assert.True(l.ShowLabel);
        Near(0.7f, l.Unit);
        Near(249.8f, l.TitleMaxWidth);
    }

    [Fact]
    public void Compute_VanillaBar_Scale2_Doubled()
    {
        NearRect(new UixRect(746, 10, 34, 34), Close(800, 2f));
        UixTitleBarSwitchLayout l = Vanilla(2f);
        NearRect(new UixRect(675.6f, 13, 50.4f, 28), l.Track);
        NearRect(new UixRect(563.6f, 12, 100, 30), l.Label);
        NearRect(new UixRect(557.6f, 5, 174.4f, 44), l.Hit);
        Assert.True(l.ShowLabel);
        Near(1.4f, l.Unit);
        Near(499.6f, l.TitleMaxWidth);
    }

    [Theory]
    [InlineData(0.75f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(1.75f)]
    [InlineData(2.5f)]
    [InlineData(3f)]
    public void Compute_ScalesLinearlyWithGuiScale(float s)
    {
        UixTitleBarSwitchLayout one = Vanilla();
        UixTitleBarSwitchLayout l = Vanilla(s);
        NearRect(new UixRect(one.Track.X * s, one.Track.Y * s, one.Track.Width * s, one.Track.Height * s), l.Track);
        NearRect(new UixRect(one.Label.X * s, one.Label.Y * s, one.Label.Width * s, one.Label.Height * s), l.Label);
        NearRect(new UixRect(one.Hit.X * s, one.Hit.Y * s, one.Hit.Width * s, one.Hit.Height * s), l.Hit);
        Assert.Equal(one.ShowLabel, l.ShowLabel);
        Near(s * UixTitleBarMovableLayout.MaxUnit, l.Unit);
        Near(one.TitleMaxWidth * s, l.TitleMaxWidth);
    }

    [Fact]
    public void Compute_NarrowBar_DropsLabel()
    {
        // close (123, 5, 17, 17); track right 113; label would start at 31.8 → 31.8 - 12 - 20 = -0.2 < 48.
        UixTitleBarSwitchLayout l = Vanilla(barW: 150f);
        Assert.False(l.ShowLabel);
        NearRect(new UixRect(87.8f, 6.5f, 25.2f, 14), l.Track);
        NearRect(new UixRect(87.8f, 6, 0, 15), l.Label);
        Near(55.8f, l.TitleMaxWidth); // 87.8 - 12 - 20
        NearRect(new UixRect(84.8f, 2.5f, 31.2f, 22), l.Hit);
    }

    [Fact]
    public void Compute_ShowLabelBoundary_ExactlyMinTitleWidth()
    {
        // label.X = barW - 27 - 10 - 25.2 - 6 - 50 = barW - 118.2; needs label.X - 12 - 20 >= 48 → barW >= 198.2.
        UixTitleBarSwitchLayout at = Vanilla(barW: 198.2f);
        Assert.True(at.ShowLabel);
        Near(48f, at.TitleMaxWidth);
        Near(80f, at.Label.X);

        UixTitleBarSwitchLayout below = Vanilla(barW: 197.7f);
        Assert.False(below.ShowLabel);
        Assert.Equal(0f, below.Label.Width);
        Near(below.Track.X - 32f, below.TitleMaxWidth);
    }

    [Theory]
    [InlineData(60f)]
    [InlineData(40f)]
    [InlineData(0f)]
    public void Compute_VeryNarrowBar_TitleMaxZero(float barW)
    {
        UixTitleBarSwitchLayout l = Vanilla(barW: barW);
        Assert.False(l.ShowLabel);
        Assert.Equal(0f, l.TitleMaxWidth);
        Assert.True(l.Hit.Right <= Close(barW, 1f).X);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_NoLabelWidth_SwitchOnly(float labelW)
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 31, Close(400, 1f), labelW, 15, 20, 1f);
        Assert.False(l.ShowLabel);
        Assert.Equal(0f, l.Label.Width);
        Near(337.8f, l.Label.X);
        NearRect(new UixRect(337.8f, 6.5f, 25.2f, 14), l.Track);
        Near(305.8f, l.TitleMaxWidth); // 337.8 - 12 - 20
        NearRect(new UixRect(334.8f, 2.5f, 31.2f, 22), l.Hit);
    }

    [Fact]
    public void Compute_EmptyCloseRect_RightAlignedToBarAndCentred()
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 31, default, 50, 15, 20, 1f);
        NearRect(new UixRect(364.8f, 8.5f, 25.2f, 14), l.Track); // right = 400 - 10, centre 15.5
        Near(15.5f, l.Track.CenterY);
        NearRect(new UixRect(308.8f, 8, 50, 15), l.Label);
        Assert.True(l.ShowLabel);
        Near(276.8f, l.TitleMaxWidth);
        NearRect(new UixRect(305.8f, 4.5f, 87.2f, 22), l.Hit);
    }

    [Theory]
    [InlineData(0f, 17f)]
    [InlineData(17f, 0f)]
    [InlineData(-17f, 17f)]
    public void Compute_DegenerateCloseRect_TreatedAsNoClose(float w, float h)
    {
        UixTitleBarSwitchLayout expected = UixTitleBarMovableLayout.Compute(400, 31, default, 50, 15, 20, 1f);
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 31, new UixRect(373, 5, w, h), 50, 15, 20, 1f);
        Assert.Equal(expected, l);
    }

    [Fact]
    public void Compute_NonFiniteCloseRect_TreatedAsNoClose()
    {
        UixTitleBarSwitchLayout expected = UixTitleBarMovableLayout.Compute(400, 31, default, 50, 15, 20, 1f);
        Assert.Equal(expected, UixTitleBarMovableLayout.Compute(400, 31, new UixRect(float.NaN, 5, 17, 17), 50, 15, 20, 1f));
        Assert.Equal(expected, UixTitleBarMovableLayout.Compute(400, 31, new UixRect(373, float.PositiveInfinity, 17, 17), 50, 15, 20, 1f));
    }

    [Fact]
    public void Compute_ShortBar_MinUnitAndTrackInsideBar()
    {
        // barH 12: unit clamps to 0.5 → 18 x 10; close centre 13.5 clamped to 12 - 5 = 7.
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 12, Close(400, 1f), 50, 15, 20, 1f);
        Near(0.5f, l.Unit);
        NearRect(new UixRect(345, 2, 18, 10), l.Track);
        Assert.True(l.Track.Y >= 0f && l.Track.Bottom <= 12f);
        NearRect(new UixRect(289, -0.5f, 50, 15), l.Label);
        // Hit (at least MinHitHeight 22 around 7) clamped vertically to the bar.
        NearRect(new UixRect(286, 0, 80, 12), l.Hit);
    }

    [Fact]
    public void Compute_Height20_ShrunkSwitch()
    {
        // (20 - 8) / 20 = 0.6 < MaxUnit: the switch shrinks to 21.6 x 12.
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 20, Close(400, 1f), 50, 15, 20, 1f);
        Near(0.6f, l.Unit);
        Near(21.6f, l.Track.Width);
        Near(12f, l.Track.Height);
        Near(363f, l.Track.Right);
        Near(13.5f, l.Track.CenterY); // within [6, 14] → unclamped
    }

    [Fact]
    public void Compute_Height24_MaxUnitSwitch()
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400, 24, Close(400, 1f), 50, 15, 20, 1f);
        Near(0.7f, l.Unit);
        Near(25.2f, l.Track.Width);
        Near(14f, l.Track.Height);
        Near(363f, l.Track.Right);
        Near(13.5f, l.Track.CenterY); // within [7, 17] → unclamped
    }

    [Theory]
    [InlineData(float.NaN, 31f, 50f, 15f, 20f, 1f)]
    [InlineData(400f, float.NaN, 50f, 15f, 20f, 1f)]
    [InlineData(400f, 31f, float.NaN, float.NaN, 20f, 1f)]
    [InlineData(400f, 31f, 50f, 15f, float.NaN, 1f)]
    [InlineData(400f, 31f, 50f, 15f, 20f, float.NaN)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, float.NegativeInfinity)]
    [InlineData(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN)]
    public void Compute_NonFiniteInputs_NoThrowAllFinite(float barW, float barH, float labelW, float labelH, float titleLeft, float s)
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(barW, barH, Close(400, 1f), labelW, labelH, titleLeft, s);
        foreach (UixRect r in new[] { l.Track, l.Label, l.Hit })
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
            Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
        }
        Assert.True(float.IsFinite(l.Unit) && l.Unit > 0f);
        Assert.True(float.IsFinite(l.TitleMaxWidth) && l.TitleMaxWidth >= 0f);
    }

    [Fact]
    public void Compute_NonFiniteScale_SameAsScaleOne()
    {
        UixTitleBarSwitchLayout one = UixTitleBarMovableLayout.Compute(400, 31, Close(400, 1f), 50, 15, 20, 1f);
        foreach (float s in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
        {
            Assert.Equal(one, UixTitleBarMovableLayout.Compute(400, 31, Close(400, 1f), 50, 15, 20, s));
        }
    }

    // ---------- Compute: invariants over widths / heights / GUI scales ----------

    public static IEnumerable<object[]> Bars()
    {
        float[] widths = { 120f, 180f, 209f, 250f, 300f, 400f, 600f, 1206f };
        float[] heights = { 20f, 24f, 28f, 31f, 40f };
        float[] scales = { 0.75f, 1f, 1.25f, 1.5f, 2f, 3f };
        foreach (float w in widths)
        {
            foreach (float h in heights)
            {
                foreach (float s in scales)
                {
                    yield return new object[] { w, h, s };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Bars))]
    public void Compute_Invariants(float unscaledW, float unscaledH, float s)
    {
        float barW = unscaledW * s, barH = unscaledH * s, titleLeft = 20f * s;
        UixRect close = Close(barW, s);
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(barW, barH, close, 50f * s, 15f * s, titleLeft, s);
        string at = $"{unscaledW}x{unscaledH}@{s}";

        // Unit and track size.
        Near(UixTitleBarMovableLayout.SwitchUnit(barH, s), l.Unit);
        Near(UixFormMetrics.SwitchWidth * l.Unit, l.Track.Width);
        Near(UixFormMetrics.SwitchHeight * l.Unit, l.Track.Height);

        // Right-aligned GapToClose left of the close icon.
        Near(close.X - UixTitleBarMovableLayout.GapToClose * s, l.Track.Right);

        // Track inside the bar vertically, centred on the close icon when the bar is tall enough.
        Assert.True(l.Track.Y >= -Eps && l.Track.Bottom <= barH + Eps, at);
        if (unscaledH >= 28f)
        {
            Near(close.CenterY, l.Track.CenterY);
        }

        // Nothing overlaps the close icon; the hit area stops at least half the close gap short of it.
        Assert.False(l.Track.Intersects(close), at);
        Assert.False(l.Hit.Intersects(close), at);
        Assert.True(l.Hit.Right <= close.X - UixTitleBarMovableLayout.GapToClose * s * 0.5f + Eps, at);

        // Label left of the track, same centre line, no overlap.
        if (l.ShowLabel)
        {
            Near(l.Track.X - UixTitleBarMovableLayout.LabelGap * s, l.Label.Right);
            Near(l.Track.CenterY, l.Label.CenterY);
            Assert.False(l.Label.Intersects(l.Track), at);
            Assert.True(l.Label.X - UixTitleBarMovableLayout.TitleGap * s - titleLeft >= UixTitleBarMovableLayout.MinTitleWidth * s - Eps, at);
        }
        else
        {
            Assert.Equal(0f, l.Label.Width);
            Near(l.Track.X, l.Label.X);
        }

        // Title keeps clear of label / track and of the hit area.
        float contentLeft = l.ShowLabel ? l.Label.X : l.Track.X;
        Near(Math.Max(0f, contentLeft - UixTitleBarMovableLayout.TitleGap * s - titleLeft), l.TitleMaxWidth);
        if (l.TitleMaxWidth > 0f)
        {
            Assert.True(titleLeft + l.TitleMaxWidth <= l.Hit.X + Eps, at);
            Assert.True(titleLeft + l.TitleMaxWidth < contentLeft, at);
        }

        // Hit covers track (and label) horizontally and stays inside the bar vertically.
        Assert.True(l.Hit.X <= contentLeft && l.Hit.Right >= l.Track.Right, at);
        Assert.True(l.Hit.Y >= 0f && l.Hit.Bottom <= barH + Eps, at);
        Assert.True(UixTitleBarMovableLayout.HitTest(l, l.Track.CenterX, l.Track.CenterY), at);
        if (l.ShowLabel)
        {
            Assert.True(UixTitleBarMovableLayout.HitTest(l, l.Label.CenterX, l.Label.CenterY), at);
        }
        Assert.False(UixTitleBarMovableLayout.HitTest(l, close.CenterX, close.CenterY), at);
    }

    [Theory]
    [MemberData(nameof(Bars))]
    public void Compute_WiderBarNeverLosesLabelOrTitleRoom(float unscaledW, float unscaledH, float s)
    {
        UixTitleBarSwitchLayout a = UixTitleBarMovableLayout.Compute(unscaledW * s, unscaledH * s, Close(unscaledW * s, s), 50f * s, 15f * s, 20f * s, s);
        float w2 = (unscaledW + 50f) * s;
        UixTitleBarSwitchLayout b = UixTitleBarMovableLayout.Compute(w2, unscaledH * s, Close(w2, s), 50f * s, 15f * s, 20f * s, s);
        Assert.True(!a.ShowLabel || b.ShowLabel);
        if (a.ShowLabel == b.ShowLabel)
        {
            Assert.True(b.TitleMaxWidth >= a.TitleMaxWidth);
        }
    }

    // ---------- HitTest ----------

    [Theory]
    //          x          y         expected
    // Hit (278.8, 2.5, 87.2, 22): right 366, bottom 24.5.
    [InlineData(278.85f, 10f, true)]      // left edge inclusive
    [InlineData(278.75f, 10f, false)]
    [InlineData(365.95f, 10f, true)]
    [InlineData(366.05f, 10f, false)]     // right edge exclusive
    [InlineData(300f, 2.5f, true)]        // top edge inclusive
    [InlineData(300f, 2.4f, false)]
    [InlineData(300f, 24.4f, true)]
    [InlineData(300f, 24.5f, false)]      // bottom edge exclusive
    [InlineData(290f, 13.5f, true)]       // on the label
    [InlineData(345f, 13.5f, true)]       // on the track
    [InlineData(334f, 13.5f, true)]       // label / track gap
    [InlineData(100f, 13.5f, false)]      // title area
    [InlineData(380f, 13.5f, false)]      // close icon
    [InlineData(369f, 13.5f, false)]      // close gap right of the slop
    [InlineData(300f, 29f, false)]        // below the hit area, still in the bar
    [InlineData(-1f, -1f, false)]
    [InlineData(float.NaN, 10f, false)]
    [InlineData(300f, float.NaN, false)]
    [InlineData(float.NaN, float.NaN, false)]
    [InlineData(float.PositiveInfinity, 10f, false)]
    [InlineData(float.NegativeInfinity, 10f, false)]
    [InlineData(300f, float.PositiveInfinity, false)]
    public void HitTest_VanillaBar(float x, float y, bool expected)
    {
        UixTitleBarSwitchLayout l = Vanilla();
        Assert.Equal(expected, UixTitleBarMovableLayout.HitTest(l, x, y));
    }

    [Fact]
    public void HitTest_LabelDropped_LabelAreaNotClickable()
    {
        UixTitleBarSwitchLayout l = Vanilla(barW: 150f); // hit (84.8, 2.5, 31.2, 22)
        Assert.True(UixTitleBarMovableLayout.HitTest(l, 84.85f, 10f));
        Assert.False(UixTitleBarMovableLayout.HitTest(l, 84.75f, 10f));
        Assert.False(UixTitleBarMovableLayout.HitTest(l, 50f, 10f));
        Assert.True(UixTitleBarMovableLayout.HitTest(l, 95f, 13.5f));
    }

    [Fact]
    public void HitTest_EmptyHitRect_NeverHits()
    {
        var l = new UixTitleBarSwitchLayout(default, default, new UixRect(10, 10, 0, 0), false, 1f, 0f);
        Assert.False(UixTitleBarMovableLayout.HitTest(l, 10f, 10f));
    }

    // ---------- Ellipsize ----------

    private static double Len10(string s) => s.Length * 10d;

    [Theory]
    //          text            max       expected
    [InlineData("Hello", 100f, "Hello")]              // fits
    [InlineData("Hello", 50f, "Hello")]               // exact fit
    [InlineData("Hello World", 110f, "Hello World")]  // exact fit
    [InlineData("Hello World", 109.9f, "Hello Wor…")]
    [InlineData("Hello World", 60f, "Hello…")]   // 5 + 1 chars = 60
    [InlineData("Hello World", 70f, "Hello…")]   // "Hello " trailing space trimmed
    [InlineData("Hello World", 80f, "Hello W…")]
    [InlineData("Hello World", 79.9f, "Hello…")]
    [InlineData("Hello World", 10f, "…")]        // only the ellipsis fits
    [InlineData("Hello World", 19.9f, "…")]
    [InlineData("Hello World", 9.9f, "")]             // narrower than the ellipsis
    [InlineData("Hello World", 0.001f, "")]           // very small
    [InlineData("Hello World", 0f, "")]
    [InlineData("Hello World", -5f, "")]
    [InlineData("Hello World", float.NaN, "")]
    [InlineData("Hello World", float.NegativeInfinity, "")]
    [InlineData("Hello World", float.PositiveInfinity, "Hello World")]
    [InlineData("", 100f, "")]
    [InlineData("", 0f, "")]
    [InlineData(null, 100f, "")]
    [InlineData(null, float.NaN, "")]
    [InlineData("A", 5f, "")]
    public void Ellipsize(string? text, float max, string expected)
    {
        Assert.Equal(expected, UixTitleBarMovableLayout.Ellipsize(text, max, Len10));
    }

    [Theory]
    [InlineData(80f, "Hello...")]
    [InlineData(99.9f, "Hello...")]
    [InlineData(100f, "Hello W...")]
    [InlineData(30f, "...")]
    [InlineData(29.9f, "")]
    public void Ellipsize_CustomEllipsis(float max, string expected)
    {
        Assert.Equal(expected, UixTitleBarMovableLayout.Ellipsize("Hello World", max, Len10, "..."));
    }

    [Fact]
    public void Ellipsize_NullOrEmptyEllipsis_PlainTruncation()
    {
        Assert.Equal("Hello", UixTitleBarMovableLayout.Ellipsize("Hello World", 55f, Len10, null!));
        Assert.Equal("Hello", UixTitleBarMovableLayout.Ellipsize("Hello World", 69f, Len10, ""));
        Assert.Equal("", UixTitleBarMovableLayout.Ellipsize("Hello World", 9f, Len10, ""));
    }

    [Theory]
    [InlineData(40f, "ab…")]
    [InlineData(49.9f, "ab…")]
    [InlineData(50f, "ab\U0001F600…")]
    [InlineData(60f, "ab\U0001F600cd")]
    public void Ellipsize_SurrogatePairNotSplit(float max, string expected)
    {
        // "ab😀cd" = a, b, high, low, c, d (6 UTF-16 units → 60).
        string result = UixTitleBarMovableLayout.Ellipsize("ab\U0001F600cd", max, Len10);
        Assert.Equal(expected, result);
        for (int i = 0; i < result.Length; i++)
        {
            if (char.IsHighSurrogate(result[i]))
            {
                Assert.True(i + 1 < result.Length && char.IsLowSurrogate(result[i + 1]));
            }
            else if (char.IsLowSurrogate(result[i]))
            {
                Assert.True(i > 0 && char.IsHighSurrogate(result[i - 1]));
            }
        }
    }

    [Fact]
    public void Ellipsize_NaNMeasure_Empty()
    {
        Assert.Equal("", UixTitleBarMovableLayout.Ellipsize("Hello World", 100f, _ => double.NaN));
    }

    [Fact]
    public void Ellipsize_NaNOnlyForFullText_CountsAsNotFitting()
    {
        const string text = "Hello World";
        string r = UixTitleBarMovableLayout.Ellipsize(text, 500f, s => s == text ? double.NaN : Len10(s));
        Assert.Equal("Hello Worl…", r);
    }

    [Fact]
    public void Ellipsize_NullMeasure_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTitleBarMovableLayout.Ellipsize("Hello", 100f, null!));
        Assert.Throws<ArgumentNullException>(() => UixTitleBarMovableLayout.Ellipsize(null, 100f, null!));
    }

    [Fact]
    public void Ellipsize_ResultAlwaysFitsAndIsPrefixPlusEllipsis()
    {
        const string text = "The quick brown fox jumps over the lazy dog";
        // Proportional measure: wide 'm'/'w', narrow 'i'/'l', spaces 4.
        static double Measure(string s)
        {
            double w = 0;
            foreach (char c in s)
            {
                w += c switch { 'm' or 'w' => 14, 'i' or 'l' or 'j' => 4, ' ' => 4, '…' => 12, _ => 9 };
            }
            return w;
        }
        for (float max = 0f; max <= 400f; max += 0.5f)
        {
            string r = UixTitleBarMovableLayout.Ellipsize(text, max, Measure);
            Assert.True(Measure(r) <= max, $"max {max}: '{r}' measures {Measure(r)}");
            if (r == text || r.Length == 0)
            {
                continue;
            }
            Assert.EndsWith(UixTitleBarMovableLayout.Ellipsis, r);
            string prefix = r.Substring(0, r.Length - 1);
            Assert.StartsWith(prefix, text);
            Assert.Equal(prefix.TrimEnd(), prefix);
            // Longest: one more character (trimmed) plus the ellipsis would not fit.
            int next = prefix.Length + 1;
            while (next < text.Length && text.Substring(0, next).TrimEnd().Length <= prefix.Length)
            {
                next++;
            }
            if (next < text.Length)
            {
                Assert.True(Measure(text.Substring(0, next).TrimEnd() + UixTitleBarMovableLayout.Ellipsis) > max, $"max {max}: '{r}' not longest");
            }
        }
    }

    [Fact]
    public void Ellipsize_FitsTitleMaxWidthOfLayout()
    {
        UixTitleBarSwitchLayout l = Vanilla(barW: 198.2f); // TitleMaxWidth 48
        string r = UixTitleBarMovableLayout.Ellipsize("Chest of the Ancient Kings", l.TitleMaxWidth, Len10);
        Assert.Equal("Che…", r);
        Assert.True(Len10(r) <= l.TitleMaxWidth);
    }

    // ---------- Title hover rect / full-title tooltip ----------

    [Fact]
    public void TitleHoverRect_TitleWidthTimesBarHeight()
    {
        NearRect(new UixRect(20, 0, 100, 31), UixTitleBarMovableLayout.TitleHoverRect(20f, 100f, 31f));
        NearRect(new UixRect(40, 0, 499.6f, 62), UixTitleBarMovableLayout.TitleHoverRect(40f, 499.6f, 62f));
    }

    [Theory]
    //          left        width       height       expected (x, w, h)
    [InlineData(-5f, 100f, 31f, 0f, 100f, 31f)]
    [InlineData(20f, -1f, 31f, 20f, 0f, 31f)]
    [InlineData(20f, 100f, -31f, 20f, 100f, 0f)]
    [InlineData(float.NaN, 100f, 31f, 0f, 100f, 31f)]
    [InlineData(20f, float.NaN, 31f, 20f, 0f, 31f)]
    [InlineData(20f, 100f, float.NaN, 20f, 100f, 0f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, 0f, 0f, 0f)]
    public void TitleHoverRect_InvalidInputsBecomeZero(float left, float width, float height, float x, float w, float h)
    {
        UixRect r = UixTitleBarMovableLayout.TitleHoverRect(left, width, height);
        NearRect(new UixRect(x, 0f, w, h), r);
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Width) && float.IsFinite(r.Height));
    }

    [Theory]
    [InlineData("A long", "A…", "A long")]
    [InlineData("Tree Hollow Contents", "Tree Hollow…", "Tree Hollow Contents")]
    [InlineData("Chest", "Chest", null)]           // fits: no tooltip
    [InlineData("X", null, "X")]                    // nothing shown (title dropped)
    [InlineData("X", "", "X")]
    [InlineData(null, "A…", null)]
    [InlineData("", "", null)]
    [InlineData("   ", "…", null)]                  // blank full title: no tooltip
    [InlineData("chest", "Chest", "chest")]         // ordinal comparison
    public void TitleTooltip(string? full, string? shown, string? expected)
    {
        Assert.Equal(expected, UixTitleBarMovableLayout.TitleTooltip(full, shown));
    }

    [Fact]
    public void TitleTooltip_AfterEllipsize()
    {
        const string full = "Chest of the Ancient Kings";
        Assert.Equal(full, UixTitleBarMovableLayout.TitleTooltip(full, UixTitleBarMovableLayout.Ellipsize(full, 60f, Len10)));
        Assert.Null(UixTitleBarMovableLayout.TitleTooltip(full, UixTitleBarMovableLayout.Ellipsize(full, 1000f, Len10)));
    }

    // ---------- StatusSlot / StatusX (title bar status line) ----------

    [Fact]
    public void StatusSlot_TitleGapRightOfTheTitle_ToTheEndOfTheTitleRoom()
    {
        // Title from 20, 100 wide, room 300 -> slot from 20 + 100 + TitleGap to 320, full bar height.
        NearRect(new UixRect(132f, 0f, 188f, 31f), UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, 1f));
        Assert.Equal(12f, UixTitleBarMovableLayout.TitleGap);
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void StatusSlot_TitleGapScales(float s)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f * s, 100f * s, 300f * s, 31f * s, s);
        Near(120f * s + UixTitleBarMovableLayout.TitleGap * s, slot.X);
        Near(320f * s, slot.Right);
        Near(31f * s, slot.Height);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void StatusSlot_NoTitle_NoGap_WholeTitleRoom(float titleWidth)
        => NearRect(new UixRect(20f, 0f, 300f, 31f), UixTitleBarMovableLayout.StatusSlot(20f, titleWidth, 300f, 31f, 1f));

    [Theory]
    [InlineData(300f)] // the title uses all its room
    [InlineData(290f)] // fits, but the gap does not
    [InlineData(288f)] // exactly room for the gap: zero width
    [InlineData(500f)] // wider than the room (not yet ellipsized)
    public void StatusSlot_TitleUsingAllRoom_ZeroWidthAtTheRoomEnd(float titleWidth)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f, titleWidth, 300f, 31f, 1f);
        Near(0f, slot.Width);
        Near(320f, slot.X);
        Near(31f, slot.Height);
    }

    [Fact]
    public void StatusSlot_JustOverTheGap_OnePixelSlot()
        => NearRect(new UixRect(319f, 0f, 1f, 31f), UixTitleBarMovableLayout.StatusSlot(20f, 287f, 300f, 31f, 1f));

    [Theory]
    [InlineData(float.NaN, 100f, 300f, 31f, 112f, 0f, 188f, 31f)]               // bad title left counts as 0
    [InlineData(-20f, 100f, 300f, 31f, 112f, 0f, 188f, 31f)]                    // negative title left counts as 0
    [InlineData(20f, 100f, float.NaN, 31f, 20f, 0f, 0f, 31f)]                   // no room: zero width at the title left
    [InlineData(20f, 100f, -50f, 31f, 20f, 0f, 0f, 31f)]
    [InlineData(20f, 0f, float.PositiveInfinity, 31f, 20f, 0f, 0f, 31f)]        // infinite room counts as 0
    [InlineData(20f, 100f, 300f, float.NaN, 132f, 0f, 188f, 0f)]                // bad bar height counts as 0
    [InlineData(20f, 100f, 300f, -31f, 132f, 0f, 188f, 0f)]
    public void StatusSlot_BadInputs_CountAsZero(
        float titleLeft, float titleWidth, float titleMaxWidth, float barHeight, float x, float y, float w, float h)
        => NearRect(new UixRect(x, y, w, h), UixTitleBarMovableLayout.StatusSlot(titleLeft, titleWidth, titleMaxWidth, barHeight, 1f));

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.PositiveInfinity)]
    public void StatusSlot_BadScale_CountsAsOne(float scale)
        => NearRect(UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, 1f), UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, scale));

    [Theory]
    [InlineData(20f, 100f, 300f)]
    [InlineData(20f, 0f, 300f)]
    [InlineData(20f, 400f, 300f)]
    [InlineData(0f, 50f, 10f)]
    [InlineData(float.NaN, float.NaN, float.NaN)]
    public void StatusSlot_NeverNegative_StaysInTheTitleRoom(float titleLeft, float titleWidth, float titleMaxWidth)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(titleLeft, titleWidth, titleMaxWidth, 31f, 1f);
        Assert.True(slot.Width >= 0f, $"width {slot.Width}");
        Assert.True(slot.X >= 0f, $"x {slot.X}");
        Assert.Equal(0f, slot.Y);
        float left0 = float.IsFinite(titleLeft) ? Math.Max(0f, titleLeft) : 0f;
        float room = float.IsFinite(titleMaxWidth) ? Math.Max(0f, titleMaxWidth) : 0f;
        Assert.True(slot.Right <= left0 + room + Eps, $"right {slot.Right} past the title room end {left0 + room}");
    }

    [Fact]
    public void StatusSlot_StaysClearOfTheMovableSwitch()
    {
        // The slot ends where the title's room ends, which keeps TitleGap clear of the Movable label / switch.
        UixTitleBarSwitchLayout l = Vanilla();
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f, 60f, l.TitleMaxWidth, 31f, 1f);
        Near(20f + l.TitleMaxWidth, slot.Right);
        Assert.True(slot.Width > 0f);
    }

    [Theory]
    [InlineData(50f, 270f)]   // fits: right-aligned
    [InlineData(188f, 132f)]  // exactly the slot width
    [InlineData(0f, 320f)]
    public void StatusX_RightAligned(float textWidth, float expected)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, 1f);
        Near(expected, UixTitleBarMovableLayout.StatusX(slot, textWidth));
    }

    [Theory]
    [InlineData(500f)]
    [InlineData(float.PositiveInfinity)]
    public void StatusX_WiderThanTheSlot_ClampsToTheSlotLeft(float textWidth)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, 1f);
        // Non-finite counts as 0 (right edge); a finite overflow clamps to the slot's left edge.
        Near(float.IsFinite(textWidth) ? slot.X : slot.Right, UixTitleBarMovableLayout.StatusX(slot, textWidth));
    }

    [Theory]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void StatusX_BadWidth_CountsAsZero(float textWidth)
    {
        UixRect slot = UixTitleBarMovableLayout.StatusSlot(20f, 100f, 300f, 31f, 1f);
        Near(slot.Right, UixTitleBarMovableLayout.StatusX(slot, textWidth));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    public void StatusX_ZeroOrNegativeSlotWidth_AtTheSlotRight(float slotWidth)
    {
        var slot = new UixRect(100f, 0f, slotWidth, 31f);
        Near(slot.Right, UixTitleBarMovableLayout.StatusX(slot, 40f));
    }

    // ---------- RightReserve ----------

    // Float precision at the 100 000 px "unknown width" bar: ulp(1e5) is ~0.008, so compare unknown-width results loosely.
    private const float UnknownEps = 0.02f;

    private static void NearLoose(float expected, float actual, float eps) =>
        Assert.True(Math.Abs(expected - actual) <= eps, $"expected {expected} (+-{eps}), got {actual}");

    private static float Reserve(float s = 1f, float barW = 400f, float labelW = 50f, float barH = 31f)
        => UixTitleBarMovableLayout.RightReserve(barW * s, barH * s, labelW * s, 15f * s, 20f * s, s);

    [Theory]
    [InlineData(1f, 400f)]
    [InlineData(1f, 198.2f)]
    [InlineData(1f, 1000f)]
    [InlineData(2f, 400f)]
    [InlineData(1.5f, 640f)]
    public void RightReserve_LabelShown_BarWidthMinusLabelX(float s, float barW)
    {
        UixTitleBarSwitchLayout l = Vanilla(s, barW);
        Assert.True(l.ShowLabel);
        Near(barW * s - l.Label.X, Reserve(s, barW));
    }

    [Theory]
    [InlineData(150f, 50f)]   // narrow bar: label dropped
    [InlineData(197.7f, 50f)] // just below the show-label boundary
    [InlineData(60f, 50f)]
    [InlineData(400f, 0f)]    // no label text
    [InlineData(400f, -10f)]
    [InlineData(400f, float.NaN)]
    public void RightReserve_LabelHidden_BarWidthMinusTrackX(float barW, float labelW)
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(barW, 31f, Close(barW, 1f), labelW, 15f, 20f, 1f);
        Assert.False(l.ShowLabel);
        Near(barW - l.Track.X, UixTitleBarMovableLayout.RightReserve(barW, 31f, labelW, 15f, 20f, 1f));
    }

    [Fact]
    public void RightReserve_VanillaBar_Scale1_Exact()
    {
        // close box at W - 27 (17 icon + 12) + GapToClose 10 + track 25.2 + LabelGap 6 + label 50 = 118.2.
        UixTitleBarSwitchLayout l = Vanilla();
        float derived = 400f - l.Label.X;
        Near(118.2f, derived);
        Near(derived, Reserve());
        NearLoose(derived, UixTitleBarMovableLayout.RightReserve(0f, 31f, 50f, 15f, 20f, 1f), UnknownEps);
    }

    [Fact]
    public void RightReserve_NarrowOrNoLabel_SwitchAndCloseOnly()
    {
        // 27 + 10 + 25.2 = 62.2: the label is gone, only track + close remain.
        Near(62.2f, Reserve(barW: 150f));
        Near(62.2f, Reserve(labelW: 0f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-400f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void RightReserve_UnknownWidth_EqualsWideBar(float barW)
    {
        foreach (float s in new[] { 1f, 2f })
        {
            float wide = Reserve(s, 1000f);
            float unknown = UixTitleBarMovableLayout.RightReserve(barW, 31f * s, 50f * s, 15f * s, 20f * s, s);
            NearLoose(wide, unknown, UnknownEps * s);
        }
    }

    [Fact]
    public void RightReserve_UnknownWidth_LabelShowsEvenWithAFarTitleLeft()
    {
        // The caller's titleLeft is ignored when the width is unknown: the widest layout (label shown) is assumed.
        float unknown = UixTitleBarMovableLayout.RightReserve(0f, 31f, 50f, 15f, 5000f, 1f);
        NearLoose(Reserve(barW: 1000f), unknown, UnknownEps);
    }

    [Fact]
    public void RightReserve_UnknownWidth_NoLabel_SwitchOnly()
    {
        NearLoose(62.2f, UixTitleBarMovableLayout.RightReserve(0f, 31f, 0f, 15f, 20f, 1f), UnknownEps);
    }

    [Theory]
    [InlineData(198.2f)]
    [InlineData(250f)]
    [InlineData(400f)]
    [InlineData(800f)]
    [InlineData(2000f)]
    public void RightReserve_IndependentOfBarWidth_OnceLabelShows(float barW)
    {
        Assert.True(Vanilla(barW: barW).ShowLabel);
        Near(Reserve(), Reserve(barW: barW));
    }

    [Theory]
    [InlineData(0.75f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void RightReserve_LinearInScale(float s)
    {
        Near(Reserve() * s, Reserve(s));
        Near(Reserve(barW: 150f) * s, Reserve(s, 150f));
        NearLoose(Reserve() * s, UixTitleBarMovableLayout.RightReserve(0f, 31f * s, 50f * s, 15f * s, 20f * s, s), UnknownEps * s);
    }

    [Fact]
    public void RightReserve_BadScale_CountsAsOne()
    {
        foreach (float s in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
        {
            Near(Reserve(), UixTitleBarMovableLayout.RightReserve(400f, 31f, 50f, 15f, 20f, s));
        }
    }

    [Theory]
    [InlineData(400f, 31f, 50f, 15f, 20f, 1f)]
    [InlineData(1f, 31f, 50f, 15f, 20f, 1f)]
    [InlineData(0.001f, 0f, 0f, 0f, 0f, 1f)]
    [InlineData(10f, -5f, -5f, -5f, -500f, 1f)]
    [InlineData(400f, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(-1f, 0f, 0f, 0f, 0f, 0f)]
    [InlineData(400f, 1f, 1e6f, 1e6f, 0f, 1f)]
    [InlineData(400f, 12f, 50f, 15f, 20f, 4f)]
    [InlineData(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity)]
    public void RightReserve_NeverNegative_AlwaysFinite(float barW, float barH, float labelW, float labelH, float titleLeft, float s)
    {
        float r = UixTitleBarMovableLayout.RightReserve(barW, barH, labelW, labelH, titleLeft, s);
        Assert.True(float.IsFinite(r), $"not finite: {r}");
        Assert.True(r >= 0f, $"negative: {r}");
    }

    [Fact]
    public void RightReserve_ShortBar_UsesTheShrunkSwitch()
    {
        UixTitleBarSwitchLayout l = UixTitleBarMovableLayout.Compute(400f, 20f, Close(400f, 1f), 50f, 15f, 20f, 1f);
        Assert.True(l.ShowLabel);
        Near(400f - l.Label.X, UixTitleBarMovableLayout.RightReserve(400f, 20f, 50f, 15f, 20f, 1f));
        Assert.True(UixTitleBarMovableLayout.RightReserve(400f, 20f, 50f, 15f, 20f, 1f) < Reserve());
    }
}
