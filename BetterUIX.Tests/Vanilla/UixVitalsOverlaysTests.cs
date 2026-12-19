using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Vitals-bar overlay detection (<see cref="UixVitalsOverlays"/>): the exact covered share of an element by the union of the
/// (tolerance-grown) vitals bars, and the overlay rule built on it (tolerance scales with the GUI scale, threshold 0.5).
/// </summary>
public class UixVitalsOverlaysTests
{
    private const float Eps = 1e-5f;

    // HydrateOrDiedrate: thirst overlay sits 1 unit left of the satiety bar and 1 unit taller.
    private static readonly UixRect HodSatiety = new(100f, 200f, 348.5f, 10f);
    private static readonly UixRect HodOverlay = new(99f, 200f, 349.5f, 11f);

    private static readonly UixRect Bar = new(0f, 0f, 100f, 10f);

    private static IReadOnlyList<UixRect> Bars(params UixRect[] bars) => bars;

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(4f, UixVitalsOverlays.ToleranceUnits);
        Assert.Equal(0.5f, UixVitalsOverlays.MinCoveredFraction);
    }

    // ---------- CoveredFraction ----------

    [Fact]
    public void CoveredFraction_HodOverlayOnSatiety_IsOne()
    {
        Assert.Equal(1f, UixVitalsOverlays.CoveredFraction(HodOverlay, Bars(HodSatiety), UixVitalsOverlays.ToleranceUnits), Eps);
    }

    [Fact]
    public void CoveredFraction_HodOverlayWithoutTolerance_IsExactShare()
    {
        // Overlap 348.5 x 10 of a 349.5 x 11 element.
        float expected = (float)(348.5 * 10.0 / (349.5 * 11.0));
        Assert.Equal(expected, UixVitalsOverlays.CoveredFraction(HodOverlay, Bars(HodSatiety), 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_ElementInsideBar_IsOne()
    {
        Assert.Equal(1f, UixVitalsOverlays.CoveredFraction(new UixRect(10f, 2f, 20f, 5f), Bars(Bar), 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_ElementHalfOnBar_IsHalf()
    {
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(new UixRect(50f, 0f, 100f, 10f), Bars(Bar), 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_OverlappingBars_CountedOnce()
    {
        // Bars cover x 0..100 together (overlap 40..60); a naive sum would give 120 / 200 = 0.6.
        var element = new UixRect(0f, 0f, 200f, 10f);
        var bars = Bars(new UixRect(0f, 0f, 60f, 10f), new UixRect(40f, 0f, 60f, 10f));
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(element, bars, 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_DuplicateBars_CountedOnce()
    {
        var element = new UixRect(0f, 0f, 200f, 10f);
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(element, Bars(Bar, Bar, Bar), 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_DiagonalOverlap_ExactUnion()
    {
        // 100 + 100 - 25 (shared 5x5 corner) = 175 of 400.
        var element = new UixRect(0f, 0f, 20f, 20f);
        var bars = Bars(new UixRect(0f, 0f, 10f, 10f), new UixRect(5f, 5f, 10f, 10f));
        Assert.Equal(175f / 400f, UixVitalsOverlays.CoveredFraction(element, bars, 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_DisjointBars_Summed()
    {
        var element = new UixRect(0f, 0f, 200f, 10f);
        var bars = Bars(new UixRect(0f, 0f, 50f, 10f), new UixRect(100f, 0f, 50f, 10f));
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(element, bars, 0f), Eps);
    }

    [Fact]
    public void CoveredFraction_NoOverlap_IsZero()
    {
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(300f, 300f, 50f, 10f), Bars(Bar), 4f));
    }

    [Fact]
    public void CoveredFraction_TouchingEdgeWithoutTolerance_IsZero()
    {
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(100f, 0f, 10f, 10f), Bars(Bar), 0f));
    }

    [Fact]
    public void CoveredFraction_NoBars_IsZero()
    {
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(Bar, Array.Empty<UixRect>(), 4f));
    }

    [Theory]
    [InlineData(4f, 1f)]     // 4 units right of the bar: tolerance 4 covers all of it
    [InlineData(2f, 0.5f)]   // ... tolerance 2 covers half
    [InlineData(0f, 0f)]     // ... no tolerance: nothing
    public void CoveredFraction_ToleranceGrowsBars(float tolerance, float expected)
    {
        var element = new UixRect(100f, 0f, 4f, 10f);
        Assert.Equal(expected, UixVitalsOverlays.CoveredFraction(element, Bars(Bar), tolerance), Eps);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-3f)]
    [InlineData(float.NaN)]
    public void CoveredFraction_EmptyOrNegativeWidth_IsZero(float width)
    {
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(0f, 0f, width, 10f), Bars(Bar), 4f));
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(0f, 0f, 10f, width), Bars(Bar), 4f));
    }

    [Theory]
    [InlineData(float.NaN, 0f, 10f, 10f)]
    [InlineData(0f, float.NaN, 10f, 10f)]
    [InlineData(float.PositiveInfinity, 0f, 10f, 10f)]
    [InlineData(0f, float.NegativeInfinity, 10f, 10f)]
    [InlineData(0f, 0f, float.PositiveInfinity, 10f)]
    [InlineData(0f, 0f, 10f, float.PositiveInfinity)]
    public void CoveredFraction_NonFiniteElement_IsZero(float x, float y, float w, float h)
    {
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(x, y, w, h), Bars(Bar), 4f));
    }

    [Fact]
    public void CoveredFraction_EmptyAndNonFiniteBars_Ignored()
    {
        var element = new UixRect(50f, 0f, 100f, 10f);
        var junk = new[]
        {
            new UixRect(120f, 0f, 0f, 10f),                     // zero width: would cover once grown, but is ignored
            new UixRect(120f, 0f, 10f, -5f),                    // negative height
            new UixRect(float.NaN, 0f, 10f, 10f),
            new UixRect(0f, 0f, float.PositiveInfinity, 10f),
            new UixRect(0f, float.NegativeInfinity, 200f, 10f),
        };
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(element, junk, 4f));

        var withReal = new List<UixRect>(junk) { Bar };
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(element, withReal, 0f), Eps);
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void CoveredFraction_NegativeOrNonFiniteTolerance_TreatedAsZero(float tolerance)
    {
        // Half on the bar: a negative tolerance must not shrink the bar, a non-finite one must not swallow everything.
        Assert.Equal(0.5f, UixVitalsOverlays.CoveredFraction(new UixRect(50f, 0f, 100f, 10f), Bars(Bar), tolerance), Eps);
        Assert.Equal(0f, UixVitalsOverlays.CoveredFraction(new UixRect(100f, 0f, 4f, 10f), Bars(Bar), tolerance));
    }

    [Fact]
    public void CoveredFraction_NullBars_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixVitalsOverlays.CoveredFraction(Bar, null!, 4f));
        // Checked before the element: an unusable element does not hide the null.
        Assert.Throws<ArgumentNullException>(() => UixVitalsOverlays.CoveredFraction(new UixRect(0f, 0f, 0f, 0f), null!, 4f));
    }

    [Fact]
    public void CoveredFraction_StaysInZeroToOne()
    {
        var element = new UixRect(0f, 0f, 10f, 10f);
        var bars = Bars(new UixRect(-50f, -50f, 200f, 200f), new UixRect(0f, 0f, 10f, 10f));
        Assert.Equal(1f, UixVitalsOverlays.CoveredFraction(element, bars, 100f), Eps);
    }

    // ---------- IsOverlay ----------

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void IsOverlay_HodOverlay_True(float scale)
    {
        Assert.True(UixVitalsOverlays.IsOverlay(HodOverlay, Bars(HodSatiety), scale));
    }

    [Fact]
    public void IsOverlay_BigPanelPartlyCoveringBar_False()
    {
        var panel = new UixRect(-20f, -100f, 400f, 300f);
        Assert.True(panel.Intersects(Bar));
        Assert.False(UixVitalsOverlays.IsOverlay(panel, Bars(Bar), 1f));
    }

    [Fact]
    public void IsOverlay_NoBars_False()
    {
        Assert.False(UixVitalsOverlays.IsOverlay(HodOverlay, Array.Empty<UixRect>(), 1f));
    }

    [Fact]
    public void IsOverlay_EmptyElement_False()
    {
        Assert.False(UixVitalsOverlays.IsOverlay(new UixRect(10f, 0f, 0f, 10f), Bars(Bar), 1f));
    }

    [Fact]
    public void IsOverlay_NullBars_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixVitalsOverlays.IsOverlay(Bar, null!, 1f));
    }

    [Fact]
    public void IsOverlay_ToleranceScalesWithGuiScale()
    {
        // 4..8 px right of the bar: tolerance 4 px at scale 1 just misses it, 8 px at scale 2 covers it.
        var element = new UixRect(104f, 0f, 4f, 10f);
        Assert.False(UixVitalsOverlays.IsOverlay(element, Bars(Bar), 1f));
        Assert.True(UixVitalsOverlays.IsOverlay(element, Bars(Bar), 2f));
    }

    [Fact]
    public void IsOverlay_ThresholdIsInclusive()
    {
        // Bar grown by 4 at scale 1: x -4..100, y -4..6.
        var bar = new UixRect(0f, 0f, 96f, 2f);
        Assert.True(UixVitalsOverlays.IsOverlay(new UixRect(50f, 0f, 100f, 6f), Bars(bar), 1f));   // exactly 0.5
        Assert.False(UixVitalsOverlays.IsOverlay(new UixRect(51f, 0f, 100f, 6f), Bars(bar), 1f));  // 0.49
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(0f)]
    [InlineData(-2f)]
    public void IsOverlay_InvalidScale_FallsBackToSafeScale(float scale)
    {
        Assert.Equal(1f, UixPixel.SafeScale(scale));
        // Within the scale-1 tolerance (4 px): true, so the tolerance did not collapse to 0.
        Assert.True(UixVitalsOverlays.IsOverlay(new UixRect(100f, 0f, 4f, 10f), Bars(Bar), scale));
        // Beyond it: false, so the tolerance did not blow up either.
        Assert.False(UixVitalsOverlays.IsOverlay(new UixRect(104f, 0f, 4f, 10f), Bars(Bar), scale));
    }
}
