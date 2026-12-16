using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixRowFit"/>: a design width is a minimum (<see cref="UixRowFit.Grow(System.Collections.Generic.IReadOnlyList{float}, System.Collections.Generic.IReadOnlyList{float})"/>);
/// a row that does not fit is squeezed (<see cref="UixRowFit.Fit"/>) out of the spare room first, below the content only as a last
/// resort; whole units, never negative, never wider than the room.
/// </summary>
public class UixRowFitTests
{
    // ---------- Grow ----------

    [Fact]
    public void Grow_DesignWidthIsMinimum_ContentCeiled()
    {
        Assert.Equal(new[] { 100f, 121f, 100f }, UixRowFit.Grow(new[] { 100f, 100f, 100f }, new[] { 50f, 120.2f, 100f }));
    }

    [Fact]
    public void Grow_NonFiniteOrNegativeEntries_CountAsZero()
    {
        Assert.Equal(new[] { 0f, 0f, 0f, 0f }, UixRowFit.Grow(
            new[] { float.NaN, -5f, float.PositiveInfinity, float.NegativeInfinity },
            new[] { float.NaN, -3f, float.PositiveInfinity, float.NegativeInfinity }));
        Assert.Equal(new[] { 100f, 100f, 40f }, UixRowFit.Grow(new[] { 100f, 100f, float.NaN }, new[] { float.NaN, float.PositiveInfinity, 39.5f }));
    }

    [Fact]
    public void Grow_MissingRequiredEntries_CountAsZero_ExtraIgnored()
    {
        Assert.Equal(new[] { 150f, 100f, 100f }, UixRowFit.Grow(new[] { 100f, 100f, 100f }, new[] { 150f }));
        Assert.Equal(new[] { 100f }, UixRowFit.Grow(new[] { 100f }, new[] { 10f, 500f, 900f }));
        Assert.Empty(UixRowFit.Grow(Array.Empty<float>(), new[] { 10f }));
    }

    [Theory]
    [InlineData(100f, 50f, 100f)]
    [InlineData(100f, 100f, 100f)]
    [InlineData(100f, 100.1f, 101f)]
    [InlineData(float.NaN, 30.2f, 31f)]
    [InlineData(-1f, -1f, 0f)]
    [InlineData(100f, float.PositiveInfinity, 100f)]
    [InlineData(float.PositiveInfinity, 20f, 20f)]
    public void Grow_Single(float preferred, float required, float expected)
    {
        Assert.Equal(expected, UixRowFit.Grow(preferred, required));
    }

    [Fact]
    public void Grow_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixRowFit.Grow(null!, new[] { 1f }));
        Assert.Throws<ArgumentNullException>(() => UixRowFit.Grow(new[] { 1f }, null!));
    }

    // ---------- Total ----------

    [Fact]
    public void Total_WidthsPlusGapsBetweenNeighbours()
    {
        Assert.Equal(70f, UixRowFit.Total(new[] { 10f, 20f, 30f }, 5f));
        Assert.Equal(42f, UixRowFit.Total(new[] { 42f }, 5f));
        Assert.Equal(0f, UixRowFit.Total(Array.Empty<float>(), 5f));
    }

    [Fact]
    public void Total_NonFiniteOrNegative_CountAsZero()
    {
        Assert.Equal(40f, UixRowFit.Total(new[] { 10f, float.NaN, -5f, float.PositiveInfinity }, 10f)); // 10 + 3 gaps
        Assert.Equal(30f, UixRowFit.Total(new[] { 10f, 20f }, float.NaN));
        Assert.Equal(30f, UixRowFit.Total(new[] { 10f, 20f }, -4f));
    }

    [Fact]
    public void Total_Null_Throws() => Assert.Throws<ArgumentNullException>(() => UixRowFit.Total(null!, 1f));

    // ---------- Fit ----------

    [Fact]
    public void Fit_FitsAlready_Unchanged()
    {
        Assert.Equal(new[] { 100f, 120f }, UixRowFit.Fit(new[] { 100f, 120f }, new[] { 80f, 120f }, 230f, 10f)); // exact fit
        Assert.Equal(new[] { 100f, 120f }, UixRowFit.Fit(new[] { 100f, 120f }, new[] { 80f, 120f }, 1000f, 10f));
        Assert.Equal(new[] { 100.5f }, UixRowFit.Fit(new[] { 100.5f }, new[] { 50f }, 200f, 10f));
    }

    [Fact]
    public void Fit_SpareRoom_TakenInProportionToIt()
    {
        // Spare 60 and 20 (slack 80); room 290 - 10 = 280; excess 40: 160 - 40 * 60 / 80 = 130, 160 - 40 * 20 / 80 = 150.
        float[] w = UixRowFit.Fit(new[] { 160f, 160f }, new[] { 100f, 140f }, 290f, 10f);
        Assert.Equal(new[] { 130f, 150f }, w);
    }

    [Fact]
    public void Fit_SpareRoom_FlooredToWholeUnits_TotalWithinAvailable()
    {
        // Room 380, excess 100 over three equal spares: 160 - 33.3 = 126.67 -> 126 each; 378 + 20 <= 400.
        float[] w = UixRowFit.Fit(new[] { 160f, 160f, 160f }, new[] { 100f, 100f, 100f }, 400f, 10f);
        Assert.Equal(new[] { 126f, 126f, 126f }, w);
        Assert.True(UixRowFit.Total(w, 10f) <= 400f);
        Assert.All(w, x => Assert.True(x >= 100f));
    }

    [Fact]
    public void Fit_SpareRoom_NeverBelowCeiledContent()
    {
        float[] required = { 99.2f, 140.7f };
        float[] w = UixRowFit.Fit(new[] { 160f, 160f }, required, 270f, 10f);
        Assert.True(w[0] >= 100f && w[1] >= 141f, string.Join(", ", w));
        Assert.True(UixRowFit.Total(w, 10f) <= 270f);
    }

    [Fact]
    public void Fit_LastResort_AtContentThenProportional()
    {
        // Spare 10 + 10 cannot cover excess 120: both at content 150, then x 200 / 300.
        Assert.Equal(new[] { 100f, 100f }, UixRowFit.Fit(new[] { 160f, 160f }, new[] { 150f, 150f }, 210f, 10f));
        // Content 100 and 200 (spare 60 and 0); room 150 of 300 at content: x 0.5.
        Assert.Equal(new[] { 50f, 100f }, UixRowFit.Fit(new[] { 160f, 200f }, new[] { 100f, 200f }, 160f, 10f));
    }

    [Fact]
    public void Fit_LastResort_FlooredTotalWithinAvailable()
    {
        float[] w = UixRowFit.Fit(new[] { 101f, 103f, 107f }, new[] { 101f, 103f, 107f }, 200f, 7f);
        Assert.True(UixRowFit.Total(w, 7f) <= 200f, string.Join(", ", w));
        Assert.All(w, x => Assert.Equal(MathF.Floor(x), x));
        Assert.All(w, x => Assert.True(x >= 0f));
        Assert.True(w[0] <= w[1] && w[1] <= w[2]); // proportional keeps the order
    }

    [Fact]
    public void Fit_MissingRequiredEntries_CountAsZero()
    {
        // No content known: every width is spare; room 200, excess 120 taken equally.
        Assert.Equal(new[] { 100f, 100f }, UixRowFit.Fit(new[] { 160f, 160f }, Array.Empty<float>(), 210f, 10f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)] // non-finite = no room (documented)
    public void Fit_NoRoom_Zeros(float available)
    {
        Assert.Equal(new[] { 0f, 0f }, UixRowFit.Fit(new[] { 100f, 100f }, new[] { 50f, 50f }, available, 10f));
    }

    [Fact]
    public void Fit_GapsAloneFillAvailable_Zeros()
    {
        Assert.Equal(new[] { 0f, 0f, 0f }, UixRowFit.Fit(new[] { 10f, 10f, 10f }, new[] { 10f, 10f, 10f }, 20f, 10f));
    }

    [Fact]
    public void Fit_Empty_Empty()
    {
        Assert.Empty(UixRowFit.Fit(Array.Empty<float>(), Array.Empty<float>(), 100f, 10f));
        Assert.Empty(UixRowFit.Fit(Array.Empty<float>(), Array.Empty<float>(), float.NaN, 10f));
    }

    [Fact]
    public void Fit_NonFiniteWidths_CountAsZero()
    {
        Assert.Equal(new[] { 0f, 50f, 0f }, UixRowFit.Fit(new[] { float.NaN, 50f, -3f }, new[] { 0f, 0f, 0f }, 1000f, 10f));
    }

    [Fact]
    public void Fit_DoesNotMutateInput()
    {
        float[] widths = { 160f, 160f };
        float[] required = { 100f, 140f };
        UixRowFit.Fit(widths, required, 100f, 10f);
        Assert.Equal(new[] { 160f, 160f }, widths);
        Assert.Equal(new[] { 100f, 140f }, required);
    }

    [Fact]
    public void Fit_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixRowFit.Fit(null!, Array.Empty<float>(), 1f, 1f));
        Assert.Throws<ArgumentNullException>(() => UixRowFit.Fit(Array.Empty<float>(), null!, 1f, 1f));
    }

    [Fact]
    public void Fit_Sweep_InvariantsHold()
    {
        float[] required = { 73.4f, 120f, 41.1f, 96.6f };
        float[] widths = UixRowFit.Grow(new[] { 100f, 100f, 100f, 100f }, required);
        float contentTotal = required.Sum(r => MathF.Ceiling(r)) + 3 * 8f;
        for (float available = 1f; available <= 520f; available += 1.5f)
        {
            float[] w = UixRowFit.Fit(widths, required, available, 8f);
            Assert.Equal(widths.Length, w.Length);
            Assert.All(w, x => Assert.True(x >= 0f && float.IsFinite(x)));
            float total = UixRowFit.Total(w, 8f);
            if (UixRowFit.Total(widths, 8f) <= available)
            {
                Assert.Equal(widths, w);
                continue;
            }
            if (available > 3 * 8f)
            {
                Assert.True(total <= available, $"available {available}: total {total}");
                Assert.All(w, x => Assert.Equal(MathF.Floor(x), x));
            }
            if (available >= contentTotal)
            {
                // Spare room was enough: nobody below its content.
                for (int i = 0; i < w.Length; i++)
                {
                    Assert.True(w[i] >= MathF.Ceiling(required[i]), $"available {available}: item {i} = {w[i]} < {required[i]}");
                }
            }
        }
    }
}
