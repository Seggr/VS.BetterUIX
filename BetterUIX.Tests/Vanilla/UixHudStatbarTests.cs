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
/// Batch 2 HUD restyle, panels and stat bars: <see cref="UixHudPanelStyles"/>, <see cref="UixStatbarLayout"/>,
/// <see cref="UixStatbarStyles"/> and the <see cref="UixStatbarTicks"/> cache.
/// </summary>
public class UixHudStatbarTests
{
    private const float Eps = 1e-4f;
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static void AssertNear(float expected, float actual, string what = "")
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

    private static void AssertEmpty(UixRect r, string what) => Assert.True(r.Width == 0f, $"{what} should be empty, got {r}");

    // ================= UixHudPanelStyles =================

    private static readonly double[] VanillaLightValues = { 0x40 / 255.0, 0x35 / 255.0, 0x29 / 255.0, 0.75 };
    private static readonly double[] VanillaDefaultValues = { 0x40 / 255.0, 0x35 / 255.0, 0x29 / 255.0, 0.8 };

    [Fact]
    public void Panel_Constants()
    {
        Assert.Equal(0.82f, UixHudPanelStyles.FillAlpha);
        Assert.Equal(0.72f, UixHudPanelStyles.LightFillAlpha);
        Assert.Equal(0.75f, UixHudPanelStyles.BorderAlpha);
        Assert.Equal(2f, UixHudPanelStyles.Elevation);
    }

    [Fact]
    public void Classify_NullOrRefEqualDefault_Default()
    {
        double[] def = { 0.1, 0.2, 0.3, 0.9 };
        double[] light = { 0.1, 0.2, 0.3, 0.5 };
        Assert.Equal(UixHudPanelKind.Default, UixHudPanelStyles.Classify(null, def, light));
        Assert.Equal(UixHudPanelKind.Default, UixHudPanelStyles.Classify(null, null, null));
        Assert.Equal(UixHudPanelKind.Default, UixHudPanelStyles.Classify(def, def, light));
    }

    [Fact]
    public void Classify_RefEqualLight_Light()
    {
        double[] def = { 0.1, 0.2, 0.3, 0.9 };
        double[] light = { 0.1, 0.2, 0.3, 0.5 };
        Assert.Equal(UixHudPanelKind.Light, UixHudPanelStyles.Classify(light, def, light));
    }

    [Fact]
    public void Classify_BridgedLookingCopies_Custom()
    {
        // The bridge swaps the arrays; an equal-valued copy of the current (bridged) arrays is not recognised.
        double[] def = { 0.1, 0.2, 0.3, 0.9 };
        double[] light = { 0.1, 0.2, 0.3, 0.5 };
        Assert.Equal(UixHudPanelKind.Custom, UixHudPanelStyles.Classify((double[])def.Clone(), def, light));
        Assert.Equal(UixHudPanelKind.Custom, UixHudPanelStyles.Classify((double[])light.Clone(), def, light));
    }

    [Fact]
    public void Classify_NewArrayWithVanillaValues_ByValue()
    {
        double[] def = { 0.1, 0.2, 0.3, 0.9 };
        double[] light = { 0.1, 0.2, 0.3, 0.5 };
        Assert.Equal(UixHudPanelKind.Light, UixHudPanelStyles.Classify((double[])VanillaLightValues.Clone(), def, light));
        Assert.Equal(UixHudPanelKind.Default, UixHudPanelStyles.Classify((double[])VanillaDefaultValues.Clone(), def, light));
        // Also without any current arrays (overlay created before the bridge ran).
        Assert.Equal(UixHudPanelKind.Light, UixHudPanelStyles.Classify((double[])VanillaLightValues.Clone(), null, null));
        Assert.Equal(UixHudPanelKind.Default, UixHudPanelStyles.Classify((double[])VanillaDefaultValues.Clone(), null, null));
    }

    [Theory]
    [InlineData(0, 0.0015, UixHudPanelKind.Light)]
    [InlineData(3, 0.0015, UixHudPanelKind.Light)]
    [InlineData(3, -0.0015, UixHudPanelKind.Light)]
    [InlineData(0, 0.003, UixHudPanelKind.Custom)]
    [InlineData(2, -0.003, UixHudPanelKind.Custom)]
    [InlineData(3, 0.01, UixHudPanelKind.Custom)]
    public void Classify_LightTolerance(int channel, double delta, UixHudPanelKind expected)
    {
        double[] c = (double[])VanillaLightValues.Clone();
        c[channel] += delta;
        Assert.Equal(expected, UixHudPanelStyles.Classify(c, null, null));
    }

    [Theory]
    [InlineData(1, 0.0015, UixHudPanelKind.Default)]
    [InlineData(3, -0.0019, UixHudPanelKind.Default)]
    [InlineData(1, 0.0025, UixHudPanelKind.Custom)]
    [InlineData(3, 0.05, UixHudPanelKind.Custom)] // 0.85: neither vanilla alpha
    public void Classify_DefaultTolerance(int channel, double delta, UixHudPanelKind expected)
    {
        double[] c = (double[])VanillaDefaultValues.Clone();
        c[channel] += delta;
        Assert.Equal(expected, UixHudPanelStyles.Classify(c, null, null));
    }

    [Theory]
    [InlineData(new double[] { 0.25, 0.21, 0.16 })] // vanilla RGB without alpha (alpha 1)
    [InlineData(new double[] { 0, 0, 0, 0.5 })]
    [InlineData(new double[] { 1, 1, 1, 1 })]
    [InlineData(new double[] { })]
    [InlineData(new double[] { 0.25, 0.21 })]
    public void Classify_OtherValues_Custom(double[] color)
    {
        Assert.Equal(UixHudPanelKind.Custom, UixHudPanelStyles.Classify(color, new double[] { 0, 0, 0, 0.8 }, new double[] { 0, 0, 0, 0.75 }));
    }

    [Fact]
    public void Panel_FillPerKind_SharedBorderRadiusElevation()
    {
        UixColorTokens c = Theme.Colors;
        var custom = new UixColor(0.1f, 0.2f, 0.3f, 0.4f);

        UixVisual d = UixHudPanelStyles.Panel(Theme, UixHudPanelKind.Default);
        UixVisual l = UixHudPanelStyles.Panel(Theme, UixHudPanelKind.Light);
        UixVisual x = UixHudPanelStyles.Panel(Theme, UixHudPanelKind.Custom, custom);

        AssertColorNear(c.Surface.MultiplyAlpha(0.82f), d.FillFrom, "default fill");
        AssertColorNear(c.Surface.MultiplyAlpha(0.82f), d.FillTo, "default fill to");
        AssertColorNear(c.Surface.MultiplyAlpha(0.72f), l.FillFrom, "light fill");
        AssertColorNear(custom, x.FillFrom, "custom fill");
        AssertColorNear(custom, x.FillTo, "custom fill to");
        foreach (UixVisual v in new[] { d, l, x })
        {
            AssertColorNear(c.Border.MultiplyAlpha(0.75f), v.BorderColor, "border");
            AssertColorNear(c.Text, v.TextColor, "text");
            Assert.Equal(1f, v.BorderWidth);
            Assert.Equal(Theme.Radii.Md, v.Radius);
            Assert.Equal(2f, v.Elevation);
        }
    }

    [Fact]
    public void Panel_CustomWithoutColour_Transparent()
    {
        UixVisual v = UixHudPanelStyles.Panel(Theme, UixHudPanelKind.Custom);
        AssertColorNear(default, v.FillFrom);
    }

    [Fact]
    public void Panel_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHudPanelStyles.Panel(null!, UixHudPanelKind.Default));
    }

    [Fact]
    public void FromDoubles_NullOrShort_Transparent()
    {
        Assert.Equal(UixColor.Transparent, UixHudPanelStyles.FromDoubles(null));
        Assert.Equal(UixColor.Transparent, UixHudPanelStyles.FromDoubles(Array.Empty<double>()));
        Assert.Equal(UixColor.Transparent, UixHudPanelStyles.FromDoubles(new[] { 0.5, 0.5 }));
    }

    [Theory]
    [InlineData(new double[] { 0.2, 0.4, 0.6 }, 0.2f, 0.4f, 0.6f, 1f)]
    [InlineData(new double[] { 0.2, 0.4, 0.6, 0.5 }, 0.2f, 0.4f, 0.6f, 0.5f)]
    [InlineData(new double[] { 0.2, 0.4, 0.6, 0.5, 0.9 }, 0.2f, 0.4f, 0.6f, 0.5f)]
    [InlineData(new double[] { double.NaN, 2, -1, 0.5 }, 0f, 1f, 0f, 0.5f)]
    [InlineData(new double[] { 0.3, 0.3, 0.3, double.NaN }, 0.3f, 0.3f, 0.3f, 0f)]
    [InlineData(new double[] { double.PositiveInfinity, double.NegativeInfinity, 0, 7 }, 1f, 0f, 0f, 1f)]
    public void FromDoubles_ClampedNaNZeroMissingAlphaOne(double[] rgba, float r, float g, float b, float a)
    {
        AssertColorNear(new UixColor(r, g, b, a), UixHudPanelStyles.FromDoubles(rgba));
    }

    // ================= UixStatbarLayout: constants / Fraction / TickCount =================

    [Fact]
    public void Statbar_Constants()
    {
        Assert.Equal(50, UixStatbarLayout.MaxTicks);
        Assert.Equal(0.01f, UixStatbarLayout.MinFraction);
        Assert.Equal(1f, UixStatbarLayout.TickWidth);
        Assert.Equal(1f, UixStatbarLayout.BorderWidth);
        Assert.Equal(2f, UixStatbarLayout.FlashRingOutset);
        Assert.Equal(6f, UixStatbarLayout.FlashSpeed);
        Assert.Equal(3f, UixStatbarLayout.FlashRiseBoost);
        Assert.Equal(5f, UixStatbarLayout.JitterAmplitude);
    }

    [Theory]
    [InlineData(5f, 2f, 12f, 0.5f)] // vanilla quirk: value / (max - min), min not subtracted
    [InlineData(5f, 0f, 10f, 0.5f)]
    [InlineData(10f, 0f, 10f, 1f)]
    [InlineData(20f, 0f, 10f, 1f)] // clamped to 1
    [InlineData(12f, 2f, 12f, 1f)] // 12 / 10 clamped
    [InlineData(-5f, 0f, 10f, 0f)]
    [InlineData(0f, 0f, 10f, 0f)]
    [InlineData(5f, 10f, 10f, 0f)] // min == max
    [InlineData(5f, 10f, 0f, 0f)] // negative range
    [InlineData(float.NaN, 0f, 10f, 0f)]
    [InlineData(float.PositiveInfinity, 0f, 10f, 0f)]
    [InlineData(5f, float.NegativeInfinity, 10f, 0f)] // infinite range
    [InlineData(5f, 0f, float.PositiveInfinity, 0f)]
    [InlineData(5f, 0f, float.NaN, 0f)]
    [InlineData(5f, float.NaN, 10f, 0f)]
    public void Fraction(float value, float min, float max, float expected)
    {
        AssertNear(expected, UixStatbarLayout.Fraction(value, min, max));
    }

    [Theory]
    [InlineData(0f, 15f, 1f, 15)] // health
    [InlineData(0f, 40000f, 1000f, 40)] // oxygen (ms)
    [InlineData(0f, 1500f, 100f, 15)] // satiety
    [InlineData(0f, 10f, 3f, 3)] // truncated
    [InlineData(0f, 50f, 1f, 50)]
    [InlineData(0f, 49f, 1f, 49)]
    [InlineData(0f, 51f, 1f, 50)] // capped
    [InlineData(0f, 10000f, 1f, 50)]
    [InlineData(0f, 10f, 0.0001f, 50)] // tiny interval -> cap
    [InlineData(0f, 3.0e38f, 1e-30f, 50)] // overflowing quotient -> cap
    [InlineData(0f, 10f, 10f, 1)]
    [InlineData(0f, 10f, 20f, 0)]
    [InlineData(5f, 25f, 2f, 10)] // range, not max
    [InlineData(0f, 10f, 0f, 0)] // interval 0
    [InlineData(0f, 10f, -1f, 0)] // negative interval
    [InlineData(0f, 10f, float.NaN, 0)]
    [InlineData(0f, 10f, float.PositiveInfinity, 0)]
    [InlineData(10f, 10f, 1f, 0)] // min == max
    [InlineData(10f, 0f, 1f, 0)] // inverted
    [InlineData(0f, float.PositiveInfinity, 1f, 0)]
    [InlineData(float.NaN, 10f, 1f, 0)]
    public void TickCount(float min, float max, float interval, int expected)
    {
        Assert.Equal(expected, UixStatbarLayout.TickCount(min, max, interval));
    }

    [Fact]
    public void TickCount_NeverAboveCap()
    {
        foreach (float interval in new[] { 1e-6f, 0.01f, 0.5f, 1f, 7f })
        {
            foreach (float max in new[] { 1f, 50f, 1e3f, 1e9f, float.MaxValue })
            {
                int n = UixStatbarLayout.TickCount(0f, max, interval);
                Assert.InRange(n, 0, UixStatbarLayout.MaxTicks);
            }
        }
    }

    // ================= TickRects =================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-3)]
    public void TickRects_FewerThanTwoSegments_Empty(int count)
    {
        Assert.Empty(UixStatbarLayout.TickRects(new UixRect(0, 0, 100, 8), count, 1f));
    }

    [Theory]
    [InlineData(0f, 8f)]
    [InlineData(100f, 0f)]
    [InlineData(-5f, 8f)]
    [InlineData(float.NaN, 8f)]
    [InlineData(100f, float.NaN)]
    public void TickRects_ZeroInner_Empty(float w, float h)
    {
        Assert.Empty(UixStatbarLayout.TickRects(new UixRect(0, 0, w, h), 10, 1f));
    }

    [Fact]
    public void TickRects_CountMinusOne_FullHeight_Scale1()
    {
        // inner (10, 5, 100, 6), 5 segments: lines at 10 + 20 i - 0.5 -> 29.5, 49.5, 69.5, 89.5, rounded half up.
        UixRect[] r = UixStatbarLayout.TickRects(new UixRect(10, 5, 100, 6), 5, 1f);
        Assert.Equal(4, r.Length);
        float[] xs = { 30, 50, 70, 90 };
        for (int i = 0; i < r.Length; i++)
        {
            AssertRectNear(new UixRect(xs[i], 5, 1, 6), r[i], $"tick {i}");
        }
    }

    [Fact]
    public void TickRects_Scale2_TwoPixelWide()
    {
        // inner (10, 5, 100, 6), 4 segments, w 2: 10 + 25 i - 1 -> 34, 59, 84.
        UixRect[] r = UixStatbarLayout.TickRects(new UixRect(10, 5, 100, 6), 4, 2f);
        Assert.Equal(3, r.Length);
        float[] xs = { 34, 59, 84 };
        for (int i = 0; i < r.Length; i++)
        {
            AssertRectNear(new UixRect(xs[i], 5, 2, 6), r[i], $"tick {i}");
        }
    }

    [Fact]
    public void TickRects_HalfPixelPositions_RoundHalfUpLikeThePlayground()
    {
        // inner (10, 5, 100, 6), 4 segments at scale 1: 10 + 25 i - 0.5 -> 34.5, 59.5, 84.5. The playground port
        // (statbarTickRects, JS Math.round) gives 35, 60, 85: evenly spaced. Banker's rounding would give 34, 60, 84.
        UixRect[] r = UixStatbarLayout.TickRects(new UixRect(10, 5, 100, 6), 4, 1f);
        Assert.Equal(new[] { 35f, 60f, 85f }, new[] { r[0].X, r[1].X, r[2].X });
    }

    [Theory]
    [InlineData(0.4f, 1f)] // never under 1 px
    [InlineData(1f, 1f)]
    [InlineData(1.5f, 2f)]
    [InlineData(2f, 2f)]
    [InlineData(3f, 3f)]
    [InlineData(0f, 1f)] // invalid scale -> 1
    [InlineData(-2f, 1f)]
    [InlineData(float.NaN, 1f)]
    [InlineData(float.PositiveInfinity, 1f)]
    public void TickRects_Width(float scale, float expected)
    {
        UixRect[] r = UixStatbarLayout.TickRects(new UixRect(0, 0, 140, 8), 14, scale);
        Assert.Equal(13, r.Length);
        foreach (UixRect t in r)
        {
            Assert.Equal(expected, t.Width);
            Assert.Equal(8f, t.Height);
        }
    }

    [Theory]
    [InlineData(15, 138f)]
    [InlineData(40, 98f)]
    [InlineData(50, 98f)]
    [InlineData(2, 3f)]
    public void TickRects_InsideInner_Ascending_PixelSnapped(int count, float width)
    {
        var inner = new UixRect(3.5f, 2f, width, 8f);
        UixRect[] r = UixStatbarLayout.TickRects(inner, count, 1f);
        Assert.Equal(count - 1, r.Length);
        for (int i = 0; i < r.Length; i++)
        {
            Assert.Equal(MathF.Floor(r[i].X), r[i].X);
            Assert.True(r[i].X >= inner.X - 1f && r[i].Right <= inner.Right + 1f, $"tick {r[i]} outside {inner}");
            if (i > 0)
            {
                Assert.True(r[i].X >= r[i - 1].X, "not ascending");
            }
            float ideal = inner.X + inner.Width * (i + 1) / count;
            Assert.True(Math.Abs(r[i].CenterX - ideal) <= 0.5f + Eps, $"tick {i} centre {r[i].CenterX} far from {ideal}");
        }
    }

    // ================= UixStatbarTicks cache =================

    [Fact]
    public void Ticks_SameInstanceWhileUnchanged()
    {
        var ticks = new UixStatbarTicks();
        UixRect[] a = ticks.Get(14, 138f, 8f, 1f);
        Assert.Same(a, ticks.Get(14, 138f, 8f, 1f));
        Assert.Same(a, ticks.Get(14, 138f, 8f, 1f));
        Assert.Equal(13, a.Length);
        AssertRectNear(UixStatbarLayout.TickRects(new UixRect(0, 0, 138f, 8f), 14, 1f)[0], a[0], "relative to origin");
    }

    [Fact]
    public void Ticks_RebuiltWhenAnyInputChanges()
    {
        var ticks = new UixStatbarTicks();
        UixRect[] a = ticks.Get(14, 138f, 8f, 1f);
        UixRect[] b = ticks.Get(15, 138f, 8f, 1f);
        Assert.NotSame(a, b);
        Assert.Equal(14, b.Length);
        UixRect[] c = ticks.Get(15, 140f, 8f, 1f);
        Assert.NotSame(b, c);
        UixRect[] d = ticks.Get(15, 140f, 10f, 1f);
        Assert.NotSame(c, d);
        Assert.Equal(10f, d[0].Height);
        UixRect[] e = ticks.Get(15, 140f, 10f, 2f);
        Assert.NotSame(d, e);
        Assert.Equal(2f, e[0].Width);
        Assert.Same(e, ticks.Get(15, 140f, 10f, 2f));
    }

    [Fact]
    public void Ticks_FewSegments_Empty()
    {
        var ticks = new UixStatbarTicks();
        Assert.Empty(ticks.Get(1, 100f, 8f, 1f));
        Assert.Empty(ticks.Get(0, 100f, 8f, 1f));
    }

    // ================= GhostFraction =================

    [Theory]
    [InlineData(0.5f, 0.25f, 1f, 0.5f)] // previous below value -> value
    [InlineData(0.5f, 0.5f, 1f, 0.5f)] // equal -> value
    [InlineData(0.5f, 0.9f, 0f, 0.5f)] // size 0 -> value
    [InlineData(0.5f, 0.9f, 1f, 0.9f)] // size 1 -> previous
    [InlineData(0.5f, 0.9f, 0.5f, 0.7f)]
    [InlineData(0.5f, 0.9f, 2f, 0.9f)] // size clamped
    [InlineData(0.5f, 0.9f, -1f, 0.5f)]
    [InlineData(0.5f, 1.5f, 1f, 1f)] // previous clamped
    [InlineData(-1f, 0.5f, 1f, 0.5f)] // value clamped to 0
    [InlineData(float.NaN, float.NaN, float.NaN, 0f)]
    [InlineData(float.NaN, 0.5f, 1f, 0.5f)]
    [InlineData(0.5f, float.NaN, 1f, 0.5f)]
    [InlineData(0.2f, 0.6f, float.NaN, 0.2f)]
    public void GhostFraction(float v, float p, float size, float expected)
    {
        AssertNear(expected, UixStatbarLayout.GhostFraction(v, p, size));
    }

    // ================= Compute =================

    private static readonly UixRect Bar = new(10, 20, 100, 10);

    [Fact]
    public void Compute_TrackAndInner()
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, null, false);
        Assert.Equal(Bar, g.Track);
        AssertRectNear(new UixRect(11, 21, 98, 8), g.Inner, "inner");

        UixStatbarGeometry g2 = UixStatbarLayout.Compute(Bar, 2f, 0.5f, null, null, false);
        AssertRectNear(new UixRect(12, 22, 96, 6), g2.Inner, "inner x2");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidScale_One(float scale)
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, scale, 0.5f, null, null, false);
        AssertRectNear(new UixRect(11, 21, 98, 8), g.Inner, "inner");
    }

    [Fact]
    public void Compute_BarNarrowerThanBorders_ZeroInnerNoSegments()
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(new UixRect(0, 0, 1.5f, 1f), 1f, 1f, 1f, 1f, false);
        Assert.Equal(0f, g.Inner.Width);
        Assert.Equal(0f, g.Inner.Height);
        Assert.Equal(0f, g.Fill.Width);
        Assert.Equal(0f, g.Ghost.Width);
        Assert.Equal(0f, g.Future.Width);
    }

    [Fact]
    public void Compute_FillLeftToRight()
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, null, false);
        AssertRectNear(new UixRect(11, 21, 49, 8), g.Fill, "fill");
        AssertEmpty(g.Ghost, "ghost");
        AssertEmpty(g.Future, "future");
    }

    [Fact]
    public void Compute_FillRightToLeft_FromRightEdge()
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, null, true);
        AssertRectNear(new UixRect(60, 21, 49, 8), g.Fill, "fill");
        AssertNear(g.Inner.Right, g.Fill.Right, "fill right edge");
    }

    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.005f, false)]
    [InlineData(0.01f, false)] // at MinFraction: not drawn
    [InlineData(0.0101f, true)]
    [InlineData(1f, true)]
    [InlineData(float.NaN, false)]
    [InlineData(-0.5f, false)]
    public void Compute_FillOnlyAboveMinFraction(float v, bool drawn)
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, v, null, null, false);
        Assert.Equal(drawn, g.Fill.Width > 0f);
    }

    [Fact]
    public void Compute_FullValue_FillsInner()
    {
        foreach (bool rtl in new[] { false, true })
        {
            UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 1.7f, null, null, rtl);
            AssertRectNear(g.Inner, g.Fill, $"fill rtl={rtl}");
        }
    }

    [Fact]
    public void Compute_Ghost_BetweenValueAndGhostFraction()
    {
        UixStatbarGeometry ltr = UixStatbarLayout.Compute(Bar, 1f, 0.5f, 0.75f, null, false);
        AssertRectNear(new UixRect(60, 21, 24.5f, 8), ltr.Ghost, "ghost ltr");
        AssertNear(ltr.Fill.Right, ltr.Ghost.X, "ghost starts at fill end");

        UixStatbarGeometry rtl = UixStatbarLayout.Compute(Bar, 1f, 0.5f, 0.75f, null, true);
        AssertRectNear(new UixRect(35.5f, 21, 24.5f, 8), rtl.Ghost, "ghost rtl");
        AssertNear(rtl.Fill.X, rtl.Ghost.Right, "rtl ghost ends at fill start");
    }

    [Theory]
    [InlineData(0.5f, 0.4f)] // ghost below value
    [InlineData(0.5f, 0.5f)]
    [InlineData(0.5f, 0.01f)] // at MinFraction
    [InlineData(0.5f, float.NaN)]
    [InlineData(0f, 0.005f)]
    public void Compute_Ghost_NoneWhenNotAboveValue(float v, float ghost)
    {
        AssertEmpty(UixStatbarLayout.Compute(Bar, 1f, v, ghost, null, false).Ghost, "ghost");
    }

    [Fact]
    public void Compute_Ghost_FromEmptyValue()
    {
        // Value 0 (no fill), ghost 0.5: the ghost starts at the track's inner start.
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 0f, 0.5f, null, false);
        AssertEmpty(g.Fill, "fill");
        AssertRectNear(new UixRect(11, 21, 49, 8), g.Ghost, "ghost");
    }

    [Fact]
    public void Compute_Future_FromValue_ClampedAtOne()
    {
        UixStatbarGeometry g = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, 0.25f, false);
        AssertRectNear(new UixRect(60, 21, 24.5f, 8), g.Future, "future");

        UixStatbarGeometry clamped = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, 0.8f, false);
        AssertRectNear(new UixRect(60, 21, 49, 8), clamped.Future, "future clamped");
        AssertNear(g.Inner.Right, clamped.Future.Right);

        UixStatbarGeometry rtl = UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, 0.25f, true);
        AssertRectNear(new UixRect(35.5f, 21, 24.5f, 8), rtl.Future, "future rtl");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.005f)]
    [InlineData(0.01f)]
    [InlineData(-0.3f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_Future_NoneForSmallOrInvalidDelta(float delta)
    {
        AssertEmpty(UixStatbarLayout.Compute(Bar, 1f, 0.5f, null, delta, false).Future, "future");
    }

    [Fact]
    public void Compute_Future_NoneWhenAlreadyFull()
    {
        AssertEmpty(UixStatbarLayout.Compute(Bar, 1f, 1f, null, 0.5f, false).Future, "future");
    }

    public static IEnumerable<object[]> MirrorCases()
    {
        foreach (float v in new[] { 0.02f, 0.3f, 0.5f, 0.99f })
        {
            foreach (float scale in new[] { 1f, 1.5f, 2f })
            {
                yield return new object[] { v, scale };
            }
        }
    }

    [Theory]
    [MemberData(nameof(MirrorCases))]
    public void Compute_RightToLeft_MirrorsEverySegment(float v, float scale)
    {
        var bar = new UixRect(7, 3, 140, 10);
        float ghost = Math.Min(1f, v + 0.3f);
        UixStatbarGeometry l = UixStatbarLayout.Compute(bar, scale, v, ghost, 0.2f, false);
        UixStatbarGeometry r = UixStatbarLayout.Compute(bar, scale, v, ghost, 0.2f, true);
        Assert.Equal(l.Inner, r.Inner);
        float left = l.Inner.X;
        float right = l.Inner.Right;
        foreach ((UixRect a, UixRect b, string what) in new[] { (l.Fill, r.Fill, "fill"), (l.Ghost, r.Ghost, "ghost"), (l.Future, r.Future, "future") })
        {
            AssertNear(a.Width, b.Width, what + " width");
            if (a.Width > 0f)
            {
                AssertNear(a.X - left, right - b.Right, what + " mirrored");
                Assert.Equal(a.Y, b.Y);
                Assert.Equal(a.Height, b.Height);
            }
        }
    }

    // ================= Inner / ComputeIn =================

    [Fact]
    public void Inner_InsetByBorderTimesScale()
    {
        AssertRectNear(new UixRect(11, 21, 98, 8), UixStatbarLayout.Inner(Bar, 1f), "inner");
        AssertRectNear(new UixRect(12, 22, 96, 6), UixStatbarLayout.Inner(Bar, 2f), "inner x2");
    }

    [Fact]
    public void Inner_BarSmallerThanBorders_SizeClampedToZero()
    {
        Assert.Equal(new UixRect(11, 21, 0, 0), UixStatbarLayout.Inner(new UixRect(10, 20, 1, 1), 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Inner_InvalidScale_One(float scale)
    {
        Assert.Equal(UixStatbarLayout.Inner(Bar, 1f), UixStatbarLayout.Inner(Bar, scale));
    }

    public static IEnumerable<object[]> ComputeInCases()
    {
        foreach (float scale in new[] { 1f, 1.25f, 2f })
        {
            foreach (bool rtl in new[] { false, true })
            {
                yield return new object[] { scale, 0.5f, null!, null!, rtl };
                yield return new object[] { scale, 0.3f, 0.7f, 0.2f, rtl };
                yield return new object[] { scale, 1f, null!, 0.5f, rtl };
                yield return new object[] { scale, 0f, 0.5f, null!, rtl };
            }
        }
    }

    [Theory]
    [MemberData(nameof(ComputeInCases))]
    public void ComputeIn_WithStatbarInner_EqualsCompute(float scale, float v, float? ghost, float? future, bool rtl)
    {
        UixStatbarGeometry expected = UixStatbarLayout.Compute(Bar, scale, v, ghost, future, rtl);
        UixStatbarGeometry actual = UixStatbarLayout.ComputeIn(Bar, UixStatbarLayout.Inner(Bar, scale), v, ghost, future, rtl);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ComputeIn_TrackIsGiven_SegmentsSpanInnerFullHeight()
    {
        var track = new UixRect(10, 20, 100, 10);
        var inner = new UixRect(11, 24, 98, 5); // e.g. the satiety part of a split bar
        UixStatbarGeometry g = UixStatbarLayout.ComputeIn(track, inner, 0.5f, 0.75f, null, false);
        Assert.Equal(track, g.Track);
        Assert.Equal(inner, g.Inner);
        AssertRectNear(new UixRect(11, 24, 49, 5), g.Fill, "fill");
        AssertRectNear(new UixRect(60, 24, 24.5f, 5), g.Ghost, "ghost");
        foreach (UixRect r in new[] { g.Fill, g.Ghost })
        {
            Assert.Equal(inner.Y, r.Y);
            Assert.Equal(inner.Height, r.Height);
        }
    }

    [Fact]
    public void ComputeIn_RightToLeft_FillsFromInnerRight()
    {
        var track = new UixRect(10, 20, 100, 10);
        var inner = new UixRect(11, 21, 98, 3);
        UixStatbarGeometry g = UixStatbarLayout.ComputeIn(track, inner, 0.5f, null, 0.25f, true);
        AssertRectNear(new UixRect(60, 21, 49, 3), g.Fill, "fill");
        AssertNear(inner.Right, g.Fill.Right, "fill right edge");
        AssertRectNear(new UixRect(35.5f, 21, 24.5f, 3), g.Future, "future rtl");
    }

    [Fact]
    public void ComputeIn_NegativeInnerSize_ClampedToZero_NoSegments()
    {
        var track = new UixRect(10, 20, 100, 10);
        UixStatbarGeometry g = UixStatbarLayout.ComputeIn(track, new UixRect(11, 21, -5, -3), 1f, 1f, 1f, false);
        Assert.Equal(track, g.Track);
        Assert.Equal(new UixRect(11, 21, 0, 0), g.Inner);
        Assert.Equal(0f, g.Fill.Width);
        Assert.Equal(0f, g.Fill.Height);
        Assert.Equal(0f, g.Ghost.Width);
        Assert.Equal(0f, g.Future.Width);
    }

    // ================= AdvanceFlash / IsHidden =================

    [Fact]
    public void AdvanceFlash_NotFlashing_UnchangedZeroAlpha()
    {
        Assert.Equal(new UixStatbarFlash(false, 1.3f, 0f), UixStatbarLayout.AdvanceFlash(false, 1.3f, 0.1f));
        Assert.Equal(new UixStatbarFlash(false, 0f, 0f), UixStatbarLayout.AdvanceFlash(false, 0f, 5f));
    }

    [Fact]
    public void AdvanceFlash_RisingQuarterBoosted()
    {
        UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(true, 0f, 0.05f);
        Assert.True(f.ShouldFlash);
        AssertNear(0.3f, f.FlashTime);
        AssertNear(MathF.Sin(0.3f) * 3f, f.Alpha, "boosted");

        UixStatbarFlash capped = UixStatbarLayout.AdvanceFlash(true, 0f, 0.1f);
        AssertNear(0.6f, capped.FlashTime);
        AssertNear(1f, capped.Alpha, "boost capped at 1");
    }

    [Fact]
    public void AdvanceFlash_FallingHalf_PlainSine()
    {
        UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(true, 2f, 0.1f);
        Assert.True(f.ShouldFlash);
        AssertNear(2.6f, f.FlashTime);
        AssertNear(MathF.Sin(2.6f), f.Alpha);
    }

    [Fact]
    public void AdvanceFlash_NegativeSine_EndsAndResets()
    {
        UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(true, 3.1f, 0.01f); // 3.16 > pi
        Assert.False(f.ShouldFlash);
        Assert.Equal(0f, f.FlashTime);
        Assert.Equal(0f, f.Alpha);
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void AdvanceFlash_InvalidDeltaTime_Zero(float dt)
    {
        UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(true, 1f, dt);
        Assert.True(f.ShouldFlash);
        Assert.Equal(1f, f.FlashTime);
        AssertNear(1f, f.Alpha); // sin(1) x 3 capped
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void AdvanceFlash_InvalidFlashTime_StartsAtZero(float time)
    {
        UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(true, time, 0.05f);
        AssertNear(0.3f, f.FlashTime);
    }

    [Theory]
    [InlineData(1f / 60f)]
    [InlineData(1f / 30f)]
    [InlineData(0.1f)]
    public void AdvanceFlash_OverTime_RisesPeaksFallsEnds(float dt)
    {
        bool flash = true;
        float time = 0f;
        var alphas = new List<float>();
        int frames = 0;
        while (flash && frames < 1000)
        {
            UixStatbarFlash f = UixStatbarLayout.AdvanceFlash(flash, time, dt);
            Assert.InRange(f.Alpha, 0f, 1f);
            Assert.True(float.IsFinite(f.FlashTime));
            flash = f.ShouldFlash;
            time = f.FlashTime;
            alphas.Add(f.Alpha);
            frames++;
        }
        Assert.False(flash, "flash never ended");
        Assert.Equal(0f, time);
        Assert.Equal(0f, alphas[^1]);
        // One flash lasts about pi / 6 s (FlashTime += 6 dt until sin < 0).
        float seconds = frames * dt;
        Assert.InRange(seconds, MathF.PI / 6f - Eps, MathF.PI / 6f + dt + Eps);
        // Reaches full strength, and falls once past the rising quarter.
        Assert.Contains(alphas, a => a > 0.99f);
        int peak = alphas.IndexOf(alphas.Find(a => a > 0.99f));
        for (int i = peak + 1; i < alphas.Count - 1; i++)
        {
            Assert.True(alphas[i] <= alphas[i - 1] + Eps || alphas[i - 1] >= 0.99f, $"alpha rose after the peak at frame {i}");
        }
    }

    [Theory]
    [InlineData(10f, 10f, true, true)]
    [InlineData(9.99f, 10f, true, false)]
    [InlineData(10f, 10f, false, false)]
    [InlineData(11f, 10f, true, false)]
    [InlineData(0f, 0f, true, true)]
    [InlineData(float.NaN, float.NaN, true, false)]
    public void IsHidden_OnlyHideWhenFullAndAtMax(float value, float max, bool hideWhenFull, bool expected)
    {
        Assert.Equal(expected, UixStatbarLayout.IsHidden(value, max, hideWhenFull));
    }

    // ================= UixStatbarStyles =================

    [Fact]
    public void StatbarStyles_Constants()
    {
        Assert.Equal(0.78f, UixStatbarStyles.TrackAlpha);
        Assert.Equal(0.75f, UixStatbarStyles.TrackBorderAlpha);
        Assert.Equal(0.3f, UixStatbarStyles.FillHighlight);
        Assert.Equal(0.2f, UixStatbarStyles.FillShade);
        Assert.Equal(0.3f, UixStatbarStyles.FoodSuccessMix);
        Assert.Equal(0.45f, UixStatbarStyles.OxygenWhiteMix);
        Assert.Equal(0.55f, UixStatbarStyles.GhostWhiteMix);
        Assert.Equal(0.45f, UixStatbarStyles.GhostOpacity);
        Assert.Equal(0.45f, UixStatbarStyles.FutureAlpha);
        Assert.Equal(0.5f, UixStatbarStyles.TickAlpha);
        Assert.Equal(2f, UixStatbarStyles.FlashRingWidth);
        Assert.Equal(12f, UixStatbarStyles.FlashGlowBlur);
    }

    [Fact]
    public void BarColor_PerTone_Opaque()
    {
        // Translucent theme colours: every mapped tone is forced opaque.
        UixTheme t = Theme with
        {
            Colors = Theme.Colors with
            {
                Danger = Theme.Colors.Danger.WithAlpha(0.5f),
                Warning = Theme.Colors.Warning.WithAlpha(0.4f),
                FocusRing = Theme.Colors.FocusRing.WithAlpha(0.3f),
            },
        };
        UixColorTokens c = t.Colors;
        var custom = new UixColor(0.1f, 0.2f, 0.3f, 0.4f);

        AssertColorNear(c.Danger.WithAlpha(1f), UixStatbarStyles.BarColor(t, UixStatbarTone.Health, custom), "health");
        AssertColorNear(c.Warning.Mix(c.Success, 0.3f).WithAlpha(1f), UixStatbarStyles.BarColor(t, UixStatbarTone.Food, custom), "food");
        AssertColorNear(c.FocusRing.Mix(UixColor.White, 0.45f).WithAlpha(1f), UixStatbarStyles.BarColor(t, UixStatbarTone.Oxygen, custom), "oxygen");
        AssertColorNear(c.Warning.WithAlpha(1f), UixStatbarStyles.BarColor(t, UixStatbarTone.Experience, custom), "xp");
        AssertColorNear(custom, UixStatbarStyles.BarColor(t, UixStatbarTone.Custom, custom), "custom keeps alpha");
        foreach (UixStatbarTone tone in new[] { UixStatbarTone.Health, UixStatbarTone.Food, UixStatbarTone.Oxygen, UixStatbarTone.Experience })
        {
            Assert.Equal(1f, UixStatbarStyles.BarColor(t, tone, custom).A);
        }
    }

    [Fact]
    public void Tone_ByReferenceOnly()
    {
        double[] health = { 0.8, 0.2, 0.2, 1 };
        double[] food = { 0.5, 0.6, 0.2, 1 };
        double[] oxygen = { 0.2, 0.4, 0.8, 1 };
        double[] xp = { 0.9, 0.7, 0.2, 1 };

        Assert.Equal(UixStatbarTone.Health, UixStatbarStyles.Tone(health, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Food, UixStatbarStyles.Tone(food, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Oxygen, UixStatbarStyles.Tone(oxygen, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Experience, UixStatbarStyles.Tone(xp, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Custom, UixStatbarStyles.Tone((double[])health.Clone(), health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Custom, UixStatbarStyles.Tone(new double[] { 1, 1, 1, 1 }, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Custom, UixStatbarStyles.Tone(null, health, food, oxygen, xp));
        Assert.Equal(UixStatbarTone.Custom, UixStatbarStyles.Tone(null, null, null, null, null));
        Assert.Equal(UixStatbarTone.Custom, UixStatbarStyles.Tone(health, null, null, null, null));
    }

    [Fact]
    public void Track_BackgroundShadowBorderRadiusSm()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual v = UixStatbarStyles.Track(Theme);
        AssertColorNear(c.Background.MultiplyAlpha(0.78f), v.FillFrom, "fill");
        AssertColorNear(c.Background.MultiplyAlpha(0.78f), v.FillTo, "fill to");
        AssertColorNear(c.Shadow.MultiplyAlpha(0.75f), v.BorderColor, "border");
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(Theme.Radii.Sm, v.Radius);
    }

    [Fact]
    public void Fill_GradientAndInnerRadius()
    {
        var bar = new UixColor(0.8f, 0.3f, 0.2f, 1f);
        UixVisual v = UixStatbarStyles.Fill(Theme, bar);
        AssertColorNear(bar.Lighten(0.3f), v.FillFrom, "top");
        AssertColorNear(bar.Darken(0.2f), v.FillTo, "bottom");
        Assert.Equal(Theme.Radii.Sm - 1f, v.Radius);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void InnerRadius_NeverNegative(float sm)
    {
        UixTheme t = Theme with { Radii = Theme.Radii with { Sm = sm } };
        var bar = new UixColor(0.8f, 0.3f, 0.2f, 1f);
        Assert.Equal(0f, UixStatbarStyles.Fill(t, bar).Radius);
        Assert.Equal(0f, UixStatbarStyles.Ghost(t, bar).Radius);
        Assert.Equal(0f, UixStatbarStyles.Future(t).Radius);
    }

    [Fact]
    public void Ghost_MixedTowardWhite_Translucent()
    {
        var bar = new UixColor(0.8f, 0.3f, 0.2f, 1f);
        UixVisual v = UixStatbarStyles.Ghost(Theme, bar);
        AssertColorNear(bar.Mix(UixColor.White, 0.55f), v.FillFrom);
        AssertNear(0.45f, v.Opacity);
        Assert.Equal(Theme.Radii.Sm - 1f, v.Radius);
    }

    [Fact]
    public void Future_SuccessTranslucent_TickShadowHalf()
    {
        UixVisual v = UixStatbarStyles.Future(Theme);
        AssertColorNear(Theme.Colors.Success.MultiplyAlpha(0.45f), v.FillFrom);
        Assert.Equal(Theme.Radii.Sm - 1f, v.Radius);
        AssertColorNear(Theme.Colors.Shadow.MultiplyAlpha(0.5f), UixStatbarStyles.Tick(Theme));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void FlashRing_InflatedScaledRing(float scale)
    {
        var track = new UixRect(10, 20, 100, 10);
        var bar = new UixColor(0.8f, 0.3f, 0.2f, 0.6f);
        UixShapeStyle s = UixStatbarStyles.FlashRing(Theme, track, bar, 0.4f, scale);
        float outset = 2f * scale;
        AssertRectNear(track.Inflate(outset), s.Rect, "rect");
        Assert.Equal(UixCornerRadii.All(Theme.Radii.Sm * scale + outset), s.Radii);
        AssertNear(2f * scale, s.BorderWidth, "border");
        AssertNear(12f * scale, s.ShadowBlur, "blur");
        AssertNear(0.4f, s.Opacity, "opacity");
        AssertColorNear(UixColor.Transparent, s.FillFrom, "fill from");
        AssertColorNear(UixColor.Transparent, s.FillTo, "fill to");
        AssertColorNear(bar.Mix(UixColor.White, 0.2f).WithAlpha(1f), s.BorderColor, "ring colour");
        AssertColorNear(bar.WithAlpha(0.7f), s.ShadowColor, "glow");
    }

    /// <summary>
    /// Fractional track and scale: the track is edge-snapped first (10.4, 20.6, 100.3, 10.2 -> 10, 21, 101, 10), the outset
    /// R(2 * s) and the ring Line(2, s) are whole px (R1 / R2 / R3): 1 -> 2/2, 1.125 -> 2/2, 1.25 -> 3/3, 1.375 -> 3/3.
    /// </summary>
    [Theory]
    [InlineData(1f, 2f, 2f)]
    [InlineData(1.125f, 2f, 2f)]
    [InlineData(1.25f, 3f, 3f)]
    [InlineData(1.375f, 3f, 3f)]
    public void FlashRing_FractionalScale_WholePixelRing(float scale, float outset, float border)
    {
        var track = new UixRect(10.4f, 20.6f, 100.3f, 10.2f);
        UixShapeStyle s = UixStatbarStyles.FlashRing(Theme, track, UixColor.White, 1f, scale);
        Assert.Equal(new UixRect(10f - outset, 21f - outset, 101f + 2f * outset, 10f + 2f * outset), s.Rect);
        Assert.Equal(border, s.BorderWidth);
        Assert.Equal(UixCornerRadii.All(Theme.Radii.Sm * scale + outset), s.Radii);
    }

    [Theory]
    [InlineData(1.5f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(1f, 1f)]
    public void FlashRing_OpacityClamped(float strength, float expected)
    {
        UixShapeStyle s = UixStatbarStyles.FlashRing(Theme, new UixRect(0, 0, 10, 10), UixColor.White, strength, 1f);
        Assert.Equal(expected, s.Opacity);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    public void FlashRing_InvalidScale_One(float scale)
    {
        var track = new UixRect(10, 20, 100, 10);
        UixShapeStyle s = UixStatbarStyles.FlashRing(Theme, track, UixColor.White, 1f, scale);
        AssertRectNear(track.Inflate(2f), s.Rect);
        Assert.Equal(2f, s.BorderWidth);
        Assert.Equal(12f, s.ShadowBlur);
    }

    [Fact]
    public void StatbarStyles_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.BarColor(null!, UixStatbarTone.Health, default));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.Track(null!));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.Fill(null!, default));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.Ghost(null!, default));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.Future(null!));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.Tick(null!));
        Assert.Throws<ArgumentNullException>(() => UixStatbarStyles.FlashRing(null!, default, default, 1f, 1f));
    }
}
