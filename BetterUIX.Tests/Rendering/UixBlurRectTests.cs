using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Rendering;
using Cairo;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// Pure maths of <see cref="UixBlurRect"/>: the guard every cairo-sharp <c>BlurPartial</c> / <c>BlurFull</c> call goes through
/// (STYLE-GUIDE 9.1, "cairo-sharp blur is unchecked native code"). The kernel radius is cross-checked against the real
/// <c>Cairo.GaussianBlur.boxesForGauss</c> (managed, no native cairo needed). The on-surface half (guarded buffers, the shipped
/// dialog background prefix) is <see cref="UixBlurRectSurfaceTests"/>.
/// </summary>
public class UixBlurRectTests
{
    private const double Range = 9.0; // GuiElement.scaled(9) at GUI scale 1: the dialog background's blur

    // ---- TryClamp: clamping ----

    [Fact]
    public void TryClamp_InBoundsRect_IsUnchanged()
    {
        Assert.True(UixBlurRect.TryClamp(300, 180, Range, 0, 31, 300, 180, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(0, 31, 300, 180), rect);
        Assert.Equal(300, rect.Width);
        Assert.Equal(149, rect.Height);
    }

    [Fact]
    public void TryClamp_InteriorRect_IsUnchanged()
    {
        Assert.True(UixBlurRect.TryClamp(300, 180, Range, 10, 20, 250, 170, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(10, 20, 250, 170), rect);
    }

    /// <summary>The crash: x2 = surface width + 1 (RoundHalfUp of a fractional OuterWidth) is clamped to the width.</summary>
    [Theory]
    [InlineData(300, 180, 301)]
    [InlineData(62, 50, 63)]
    [InlineData(392, 103, 500)]
    public void TryClamp_X2PastSurface_ClampsToWidth(int width, int height, int x2)
    {
        Assert.True(UixBlurRect.TryClamp(width, height, Range, 0, 31, x2, height, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(0, 31, width, height), rect);
    }

    [Theory]
    [InlineData(300, 180, 181)]
    [InlineData(300, 180, 1000)]
    public void TryClamp_Y2PastSurface_ClampsToHeight(int width, int height, int y2)
    {
        Assert.True(UixBlurRect.TryClamp(width, height, Range, 0, 31, width, y2, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(0, 31, width, height), rect);
    }

    [Fact]
    public void TryClamp_BothCornersPastSurface_ClampsBoth()
    {
        Assert.True(UixBlurRect.TryClamp(300, 180, Range, 0, 31, 301, 181, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(0, 31, 300, 180), rect);
    }

    [Theory]
    [InlineData(-5, 40, 0, 40)]
    [InlineData(10, -7, 10, 0)]
    [InlineData(-1, -1, 0, 0)]
    [InlineData(int.MinValue, int.MinValue, 0, 0)]
    public void TryClamp_NegativeTopLeft_ClampsUpToZero(int x1, int y1, int expectedX1, int expectedY1)
    {
        Assert.True(UixBlurRect.TryClamp(300, 180, Range, x1, y1, 200, 150, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(expectedX1, expectedY1, 200, 150), rect);
    }

    [Fact]
    public void TryClamp_HugeRect_ClampsToWholeSurface()
    {
        Assert.True(UixBlurRect.TryClamp(300, 180, Range, int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, out UixBlurRect rect));
        Assert.Equal(new UixBlurRect(0, 0, 300, 180), rect);
    }

    // ---- TryClamp: refusals ----

    [Theory]
    [InlineData(50, 31, 50, 180)]    // zero width
    [InlineData(0, 90, 300, 90)]     // zero height
    [InlineData(200, 31, 100, 180)]  // reversed x
    [InlineData(0, 150, 300, 40)]    // reversed y
    [InlineData(400, 31, 500, 180)]  // entirely right of the surface: clamps to an empty rect
    [InlineData(0, 200, 300, 400)]   // entirely below the surface
    [InlineData(-50, 31, -10, 180)]  // entirely left of the surface
    public void TryClamp_EmptyOrReversedRect_ReturnsFalse(int x1, int y1, int x2, int y2)
    {
        Assert.False(UixBlurRect.TryClamp(300, 180, Range, x1, y1, x2, y2, out UixBlurRect rect));
        Assert.Equal(default, rect);
    }

    /// <summary>Range 9 needs 2 * 9 + 1 = 19 px each way: 18 is refused, 19 accepted.</summary>
    [Theory]
    [InlineData(18, 100, false)]
    [InlineData(100, 18, false)]
    [InlineData(18, 18, false)]
    [InlineData(19, 100, true)]
    [InlineData(100, 19, true)]
    [InlineData(19, 19, true)]
    public void TryClamp_RectSmallerThanKernel_ReturnsFalse(int rectWidth, int rectHeight, bool expected)
    {
        Assert.Equal(19, UixBlurRect.MinExtent(1000, 1000, Range));
        Assert.Equal(expected, UixBlurRect.TryClamp(1000, 1000, Range, 100, 200, 100 + rectWidth, 200 + rectHeight, out _));
    }

    /// <summary>The extent is checked AFTER clamping: an oversized rect whose on-surface part is too short is refused.</summary>
    [Fact]
    public void TryClamp_ClampedRemainderSmallerThanKernel_ReturnsFalse()
    {
        // 62 x 33 dialog with a 31 px title bar: rows 31..33 = 2 rows on the surface, however far y2 reaches.
        Assert.False(UixBlurRect.TryClamp(62, 33, Range, 0, 31, 63, 500, out _));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void TryClamp_NonFiniteRange_ReturnsFalse(double range)
    {
        Assert.False(UixBlurRect.TryClamp(300, 180, range, 0, 0, 300, 180, out UixBlurRect rect));
        Assert.Equal(default, rect);
    }

    [Theory]
    [InlineData(0, 180)]
    [InlineData(300, 0)]
    [InlineData(0, 0)]
    [InlineData(-1, 180)]
    [InlineData(300, -1)]
    [InlineData(int.MinValue, int.MinValue)]
    public void TryClamp_NonPositiveSurface_ReturnsFalse(int surfaceWidth, int surfaceHeight)
    {
        Assert.False(UixBlurRect.TryClamp(surfaceWidth, surfaceHeight, Range, 0, 0, 300, 180, out UixBlurRect rect));
        Assert.Equal(default, rect);
    }

    // ---- MaxBoxRadius: port of GaussianBlur.boxesForGauss(sigma, 3) ----

    /// <summary>
    /// Expected = (widest box - 1) / 2 of boxesForGauss(sigma, 3). Sigmas: the dialog blur at GUI scales 0.5 .. 2
    /// (scaled(9)), whole numbers (whose split m is always exactly 1.5), and the negative ranges cairo-sharp's
    /// <c>min(w, h) / 2 - 1.5</c> clamp produces on 1 / 2 px surfaces.
    /// </summary>
    [Theory]
    [InlineData(9.0, 9)]       // [17, 17, 19]
    [InlineData(0.0, 0)]       // [1, 1, 1]
    [InlineData(0.5, 0)]       // [1, 1, 1]
    [InlineData(1.0, 1)]       // [1, 1, 3]
    [InlineData(1.5, 1)]       // [3, 3, 3]
    [InlineData(2.0, 2)]       // [3, 3, 5]
    [InlineData(4.5, 4)]       // scale 0.5: [9, 9, 9]
    [InlineData(6.75, 7)]      // scale 0.75: [13, 13, 15]
    [InlineData(11.25, 11)]    // scale 1.25: [21, 23, 23]
    [InlineData(13.5, 13)]     // scale 1.5: [27, 27, 27]
    [InlineData(14.5, 14)]     // 33 px tall surface's clamped range: [29, 29, 29]
    [InlineData(15.75, 16)]    // scale 1.75: [31, 31, 33]
    [InlineData(18.0, 18)]     // scale 2: [35, 35, 37]
    [InlineData(-0.5, 0)]      // 2 / 3 px surface: sigma squared, so same as 0.5
    [InlineData(-1.5, 1)]      // 1 px surface: same as 1.5
    public void MaxBoxRadius_MatchesBoxesForGauss(double sigma, int expected)
    {
        Assert.Equal(expected, UixBlurRect.MaxBoxRadius(sigma));
        Assert.Equal(expected, CairoMaxBoxRadius(sigma));
    }

    /// <summary>
    /// Banker's rounding edge: at these sigmas the box split m is exactly 2.5. <c>Math.Round</c> (to even) gives 2, so the
    /// last box is the wider wu; away-from-zero rounding would give 3 (all three boxes wl) and a radius one SMALLER - a
    /// MinExtent one column/row short of what cairo-sharp really writes.
    /// </summary>
    [Theory]
    [InlineData(0.5773502691896257, 1)]  // sqrt(1/3): [1, 1, 3]
    [InlineData(1.632993161855452, 2)]   // sqrt(8/3): [3, 3, 5]
    [InlineData(3.6514837167011076, 4)]  // sqrt(40/3): [7, 7, 9]
    [InlineData(9.66091783079296, 10)]   // [19, 19, 21]
    public void MaxBoxRadius_BankersRoundingTie_KeepsTheWiderBox(double sigma, int expected)
    {
        Assert.Equal(2.5, SplitBeforeRounding(sigma));
        Assert.Equal(expected, UixBlurRect.MaxBoxRadius(sigma));
        Assert.Equal(expected, CairoMaxBoxRadius(sigma));
        Assert.Equal(expected - 1, RadiusWithAwayFromZeroRounding(sigma)); // what a naive port would get
    }

    /// <summary>Sweep against the real cairo-sharp code, ties included: -2 .. 40 in 1/16 steps and every GUI scale's scaled(9).</summary>
    [Fact]
    public void MaxBoxRadius_SweepMatchesCairoSharp()
    {
        IEnumerable<double> sigmas = Enumerable.Range(-32, 42 * 16 + 1).Select(i => i / 16.0)
            .Concat(Enumerable.Range(4, 29).Select(i => 9.0 * (i / 8.0)))
            .Concat(new[] { 0.5773502691896257, 1.632993161855452, 3.6514837167011076, 9.66091783079296, 1.2909944487358056 });
        var mismatches = sigmas
            .Select(s => (Sigma: s, Ours: UixBlurRect.MaxBoxRadius(s), Cairo: CairoMaxBoxRadius(s)))
            .Where(t => t.Ours != t.Cairo)
            .Select(t => $"sigma {t.Sigma:R}: ours {t.Ours}, cairo {t.Cairo}")
            .ToList();
        Assert.True(mismatches.Count == 0, string.Join("; ", mismatches));
    }

    // ---- EffectiveRange / MinExtent ----

    [Fact]
    public void MinExtent_NormalSurfaceRange9_Is19()
    {
        Assert.Equal(19, UixBlurRect.MinExtent(1000, 1000, 9.0));
    }

    [Theory]
    [InlineData(1000, 1000, 9.0, 19)]
    [InlineData(62, 33, 9.0, 19)]     // 33 / 2 - 1.5 = 14.5 > 9: range unchanged
    [InlineData(1000, 1000, 11.25, 23)]
    [InlineData(1000, 1000, 18.0, 37)]
    [InlineData(20, 20, 9.0, 17)]     // clamped to 8.5: [17, 17, 17]
    [InlineData(4, 4, 9.0, 1)]        // clamped to 0.5: radius 0
    [InlineData(2, 2, 9.0, 1)]        // clamped to -0.5: radius 0
    [InlineData(1, 1, 9.0, 3)]        // clamped to -1.5: radius 1 - wider than the surface
    public void MinExtent_IsTwiceTheEffectiveRadiusPlusOne(int width, int height, double range, int expected)
    {
        Assert.Equal(expected, UixBlurRect.MinExtent(width, height, range));
        Assert.Equal(2 * CairoMaxBoxRadius(UixBlurRect.EffectiveRange(width, height, range)) + 1, expected);
    }

    /// <summary>cairo-sharp's clamp: <c>Math.Min(range, (double)(Math.Min(w, h) / 2) - 1.5)</c> with INTEGER halving.</summary>
    [Theory]
    [InlineData(1, 1, 9.0, -1.5)]
    [InlineData(2, 2, 9.0, -0.5)]
    [InlineData(3, 3, 9.0, -0.5)]     // 3 / 2 = 1 (integer), not 1.5
    [InlineData(4, 4, 9.0, 0.5)]
    [InlineData(5, 100, 9.0, 0.5)]
    [InlineData(100, 7, 9.0, 1.5)]
    [InlineData(20, 21, 9.0, 8.5)]
    [InlineData(21, 21, 9.0, 8.5)]    // 21 / 2 = 10
    [InlineData(22, 22, 9.0, 9.0)]    // 11 - 1.5 = 9.5 > 9: range wins
    [InlineData(62, 33, 9.0, 9.0)]
    [InlineData(1000, 1000, 9.0, 9.0)]
    [InlineData(1000, 1000, 0.0, 0.0)]
    public void EffectiveRange_IsCairoSharpsClamp(int width, int height, double range, double expected)
    {
        Assert.Equal(expected, UixBlurRect.EffectiveRange(width, height, range));
        Assert.Equal(Math.Min(range, (double)(Math.Min(width, height) / 2) - 1.5), UixBlurRect.EffectiveRange(width, height, range));
    }

    [Fact]
    public void EffectiveRange_SmallSurfaceSweep_MatchesFormula()
    {
        for (int w = 1; w <= 40; w++)
        {
            for (int h = 1; h <= 40; h++)
            {
                foreach (double range in new[] { 0.0, 4.5, 9.0, 11.25, 18.0 })
                {
                    double expected = Math.Min(range, Math.Min(w, h) / 2 - 1.5);
                    Assert.Equal(expected, UixBlurRect.EffectiveRange(w, h, range));
                }
            }
        }
    }

    // ---- CanBlurFull ----

    /// <summary>A 1 px side cannot hold even cairo-sharp's smallest clamped kernel (radius 1 at range -1.5).</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 300)]
    [InlineData(300, 1)]
    [InlineData(0, 0)]
    [InlineData(0, 180)]
    [InlineData(-1, 180)]
    public void CanBlurFull_DegenerateSurface_IsFalse(int width, int height)
    {
        Assert.False(UixBlurRect.CanBlurFull(width, height, Range));
    }

    /// <summary>
    /// 2 x 2 (and 3 x 3, 4 x 4) are ACCEPTED: cairo-sharp clamps the range to -0.5 / 0.5 there, which is three radius-0 boxes
    /// (a copy) and stays inside the surface - verified on a guarded buffer in <see cref="UixBlurRectSurfaceTests"/>.
    /// </summary>
    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(62, 33)]
    [InlineData(300, 180)]
    [InlineData(1920, 1080)]
    public void CanBlurFull_SurfaceAtLeastTheKernel_IsTrue(int width, int height)
    {
        Assert.True(UixBlurRect.CanBlurFull(width, height, Range));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void CanBlurFull_NonFiniteRange_IsFalse(double range)
    {
        Assert.False(UixBlurRect.CanBlurFull(300, 180, range));
    }

    // ---- helpers ----

    private static readonly MethodInfo BoxesForGauss = typeof(GaussianBlur).GetMethod("boxesForGauss", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("cairo-sharp changed: GaussianBlur.boxesForGauss(double, int) not found - re-verify UixBlurRect.");

    /// <summary>The widest box radius the real cairo-sharp blur uses for <paramref name="sigma"/>.</summary>
    internal static int CairoMaxBoxRadius(double sigma)
    {
        var blur = new GaussianBlur(1, 1); // managed-only constructor: no pixels touched
        var boxes = (int[])BoxesForGauss.Invoke(blur, new object[] { sigma, UixBlurRect.BoxPasses })!;
        return (boxes.Max() - 1) / 2;
    }

    private static double SplitBeforeRounding(double sigma)
    {
        int wl = WidthLow(sigma);
        return (12.0 * sigma * sigma - 3 * wl * wl - 12 * wl - 9) / (-4 * wl - 4);
    }

    private static int RadiusWithAwayFromZeroRounding(double sigma)
    {
        int wl = WidthLow(sigma);
        double m = Math.Round(SplitBeforeRounding(sigma), MidpointRounding.AwayFromZero);
        return ((2 < m ? wl : wl + 2) - 1) / 2;
    }

    private static int WidthLow(double sigma)
    {
        int wl = (int)Math.Floor(Math.Sqrt(12.0 * sigma * sigma / 3 + 1.0));
        return wl % 2 == 0 ? wl - 1 : wl;
    }
}
