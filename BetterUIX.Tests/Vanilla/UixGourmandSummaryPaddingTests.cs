using System;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixGourmandSummaryPadding"/>: the pure arithmetic of the Gourmand 1.9.7 summary alignment workaround. Gourmand sets
/// each description's unscaled PaddingRight to <c>t + widest - w_i + 10</c> with device-pixel widths (<c>t</c>: the row's own
/// trailing-space padding, a whole number of spaces); the correct value is <c>t + (widest - w_i) / g + 10</c>. Per row,
/// <c>t = padding - (widest - w) - 10</c> must be a whole number of spaces within <see cref="UixGourmandSummaryPadding.PaddingTolerance"/>,
/// otherwise the table is left alone (<see cref="UixGourmandPaddingOutcome.PaddingBelowBuggyFormula"/> /
/// <see cref="UixGourmandPaddingOutcome.UnexplainedPadding"/>), so a fixed Gourmand is never corrected twice.
/// </summary>
public class UixGourmandSummaryPaddingTests
{
    private const double Precision = 1e-9;

    /// <summary>Unscaled width of one space used by these tests.</summary>
    private const double Space = 4.0;

    /// <summary>Description widths in device pixels; the first is the widest.</summary>
    private static readonly double[] Widths = { 120, 80, 50 };

    private const double Widest = 120;

    /// <summary>Gourmand 1.9.7's padding: <c>t_i + widest - w_i + 10</c> (all <c>t_i</c> 0 when <paramref name="trailing"/> is null).</summary>
    private static double[] Buggy(double[] widths, double[]? trailing = null)
    {
        double widest = widths.Max();
        return widths.Select((w, i) => (trailing?[i] ?? 0) + widest - w + UixGourmandSummaryPadding.DescToValueSpace).ToArray();
    }

    /// <summary>The correct padding at GUI scale <paramref name="g"/>: <c>t_i + (widest - w_i) / g + 10</c>.</summary>
    private static double[] Fixed(double[] widths, double g, double[]? trailing = null)
    {
        double widest = widths.Max();
        return widths.Select((w, i) => (trailing?[i] ?? 0) + (widest - w) / g + UixGourmandSummaryPadding.DescToValueSpace).ToArray();
    }

    private static UixGourmandPaddingOutcome Try(double[]? paddings, double[]? widths, double scale, out double[]? corrected,
        double space = Space)
        => UixGourmandSummaryPadding.TryCorrect(paddings, widths, scale, space, out corrected);

    private static void AssertSequence(double[] expected, double[]? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Length, actual!.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], actual[i], Precision);
        }
    }

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10.0, UixGourmandSummaryPadding.DescToValueSpace);
        Assert.Equal(0.01, UixGourmandSummaryPadding.PaddingTolerance);
        Assert.Equal(1e-4, UixGourmandSummaryPadding.ScaleEpsilon);
    }

    // ---------- ScaleNeedsCorrection ----------

    [Theory]
    [InlineData(1.0, false)]
    [InlineData(1.00005, false)]
    [InlineData(0.99995, false)]
    [InlineData(1.0 + UixGourmandSummaryPadding.ScaleEpsilon * 0.9, false)]
    [InlineData(1.0002, true)]
    [InlineData(0.9998, true)]
    [InlineData(1.5, true)]
    [InlineData(0.75, true)]
    [InlineData(2.0, true)]
    [InlineData(0.0, false)]
    [InlineData(-1.5, false)]
    [InlineData(double.NaN, false)]
    [InlineData(double.PositiveInfinity, false)]
    [InlineData(double.NegativeInfinity, false)]
    public void ScaleNeedsCorrection_Cases(double scale, bool expected)
    {
        Assert.Equal(expected, UixGourmandSummaryPadding.ScaleNeedsCorrection(scale));
    }

    // ---------- SpaceWidth ----------

    [Theory]
    [InlineData(30.0, 22.0, 2.0, 4.0)]
    [InlineData(30.0, 22.0, 1.0, 8.0)]
    [InlineData(27.0, 21.0, 1.5, 4.0)]
    [InlineData(21.0, 21.0, 1.5, 0.0)]
    [InlineData(12.5, 10.0, 0.5, 5.0)]
    public void SpaceWidth_IsTheDeviceDifferenceDividedByTheScale(double withSpace, double withoutSpace, double scale, double expected)
    {
        Assert.Equal(expected, UixGourmandSummaryPadding.SpaceWidth(withSpace, withoutSpace, scale), Precision);
    }

    [Theory]
    [InlineData(double.NaN, 22.0, 2.0)]
    [InlineData(30.0, double.NaN, 2.0)]
    [InlineData(double.PositiveInfinity, 22.0, 2.0)]
    [InlineData(30.0, double.NegativeInfinity, 2.0)]
    [InlineData(30.0, 22.0, double.NaN)]
    [InlineData(30.0, 22.0, double.PositiveInfinity)]
    [InlineData(30.0, 22.0, 0.0)]
    [InlineData(30.0, 22.0, -1.5)]
    public void SpaceWidth_NonFiniteInputOrScaleNotPositive_IsZero(double withSpace, double withoutSpace, double scale)
    {
        Assert.Equal(0.0, UixGourmandSummaryPadding.SpaceWidth(withSpace, withoutSpace, scale));
    }

    [Theory]
    [InlineData(20.0, 22.0, 2.0)]
    [InlineData(0.0, 1000.0, 0.5)]
    [InlineData(-5.0, 0.0, 1.0)]
    public void SpaceWidth_NeverNegative(double withSpace, double withoutSpace, double scale)
    {
        Assert.Equal(0.0, UixGourmandSummaryPadding.SpaceWidth(withSpace, withoutSpace, scale));
    }

    // ---------- TrailingSpacePadding ----------

    [Theory]
    [InlineData(10.0, 120.0, 120.0, 0.0)] // widest row, no trailing spaces
    [InlineData(50.0, 120.0, 80.0, 0.0)]
    [InlineData(58.0, 120.0, 80.0, 8.0)] // two spaces of 4
    [InlineData(20.0, 120.0, 80.0, -30.0)] // already scaled at g = 4: below the buggy formula
    [InlineData(0.0, 0.0, 0.0, -10.0)]
    public void TrailingSpacePadding_IsPaddingMinusDifferenceMinusTen(double padding, double widest, double width, double expected)
    {
        Assert.Equal(expected, UixGourmandSummaryPadding.TrailingSpacePadding(padding, widest, width), Precision);
    }

    [Fact]
    public void TrailingSpacePadding_InvertsTheBuggyFormula()
    {
        double[] trailing = { 0, 2 * Space, 3 * Space };
        double[] paddings = Buggy(Widths, trailing);
        for (int i = 0; i < Widths.Length; i++)
        {
            Assert.Equal(trailing[i], UixGourmandSummaryPadding.TrailingSpacePadding(paddings[i], Widest, Widths[i]), Precision);
        }
    }

    // ---------- TryCorrect: scale 1 ----------

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.00005)]
    [InlineData(0.99995)]
    public void TryCorrect_ScaleOneOrWithinEpsilon_Unchanged_CorrectedNull(double scale)
    {
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(Buggy(Widths), Widths, scale, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_ScaleOne_BadShapes_StillUnchanged()
    {
        // At scale 1 the bug has no effect: the shape checks are not reached.
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(Fixed(Widths, 2.0), Widths, 1.0, out double[]? below));
        Assert.Null(below);
        double[] fractional = Buggy(Widths);
        fractional[1] += 0.37;
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(fractional, Widths, 1.0, out double[]? unexplained));
        Assert.Null(unexplained);
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(new double[] { 10, 10, 10 }, Widths, 1.0, out double[]? flat, space: 0));
        Assert.Null(flat);
    }

    // ---------- TryCorrect: buggy inputs are corrected ----------

    [Fact]
    public void TryCorrect_Scale1_5_BuggyWithoutTrailingSpaces_Corrected_WidestStaysTen()
    {
        double[] paddings = Buggy(Widths);
        Assert.Equal(new double[] { 10, 50, 80 }, paddings);

        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(paddings, Widths, 1.5, out double[]? corrected));

        AssertSequence(Widths.Select(w => (Widest - w) / 1.5 + 10).ToArray(), corrected);
        Assert.Equal(10, corrected![0], Precision);
        Assert.Equal(40.0 / 1.5 + 10, corrected[1], Precision);
        Assert.Equal(70.0 / 1.5 + 10, corrected[2], Precision);
    }

    [Theory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(3.0)]
    [InlineData(0.8)]
    public void TryCorrect_AnyScale_BuggyWithoutTrailingSpaces_EqualsTheCorrectFormula(double g)
    {
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(Buggy(Widths), Widths, g, out double[]? corrected));
        AssertSequence(Fixed(Widths, g), corrected);
    }

    [Fact]
    public void TryCorrect_NoTrailingSpaces_SpaceWidthUnknown_StillCorrected()
    {
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(Buggy(Widths), Widths, 2.0, out double[]? corrected, space: 0));
        AssertSequence(Fixed(Widths, 2.0), corrected);
    }

    [Fact]
    public void TryCorrect_RowWithTwoTrailingSpaces_Corrected_KeepsItsT()
    {
        double[] trailing = { 0, 2 * Space, 0 };
        double[] paddings = Buggy(Widths, trailing);
        Assert.Equal(58.0, paddings[1]);

        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(paddings, Widths, 1.5, out double[]? corrected));

        AssertSequence(Fixed(Widths, 1.5, trailing), corrected);
        Assert.Equal(2 * Space + 40.0 / 1.5 + 10, corrected![1], Precision);
        Assert.Equal(2 * Space,
            UixGourmandSummaryPadding.TrailingSpacePadding(corrected[1], Widest / 1.5, Widths[1] / 1.5), Precision); // t survives
    }

    [Fact]
    public void TryCorrect_EveryRowItsOwnWholeSpaces_Corrected_EachKeepsItsT()
    {
        double[] trailing = { 3 * Space, 0, Space };
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(Buggy(Widths, trailing), Widths, 2.0, out double[]? corrected));
        AssertSequence(Fixed(Widths, 2.0, trailing), corrected);
        Assert.Equal(3 * Space + 10, corrected![0], Precision); // the widest row keeps t + 10
    }

    [Fact]
    public void TryCorrect_RowOrderIsKept_WidestNeedNotBeFirst()
    {
        double[] widths = { 50, 120, 80 };
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(Buggy(widths), widths, 2.0, out double[]? corrected));
        AssertSequence(new double[] { 70.0 / 2 + 10, 10, 40.0 / 2 + 10 }, corrected);
    }

    [Fact]
    public void TryCorrect_DoesNotMutateInput()
    {
        double[] paddings = Buggy(Widths);
        double[] copy = paddings.ToArray();
        Try(paddings, Widths, 1.5, out double[]? corrected);
        Assert.Equal(copy, paddings);
        Assert.NotSame(paddings, corrected);
    }

    [Theory]
    [InlineData(0.009)]
    [InlineData(-0.009)]
    public void TryCorrect_WithinPaddingTolerance_Corrected(double noise)
    {
        double[] trailing = { 0, 2 * Space, 0 };
        double[] paddings = Buggy(Widths, trailing);
        paddings[1] += noise;
        paddings[2] += noise;
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(paddings, Widths, 1.5, out double[]? corrected));
        Assert.NotNull(corrected);
    }

    // ---------- TryCorrect: shape checks ----------

    [Theory]
    [InlineData(0.02)]
    [InlineData(0.5)]
    [InlineData(1.3 * Space)]
    [InlineData(2 * Space + 0.05)]
    public void TryCorrect_FractionalExtra_UnexplainedPadding(double extra)
    {
        double[] paddings = Buggy(Widths);
        paddings[1] += extra;
        Assert.Equal(UixGourmandPaddingOutcome.UnexplainedPadding, Try(paddings, Widths, 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.005)] // at or below PaddingTolerance: treated as unknown
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-4.0)]
    public void TryCorrect_SpaceWidthUnknown_TrailingPadding_UnexplainedPadding(double space)
    {
        double[] paddings = Buggy(Widths, new[] { 0, 2 * Space, 0 });
        Assert.Equal(UixGourmandPaddingOutcome.UnexplainedPadding, Try(paddings, Widths, 1.5, out double[]? corrected, space));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_AlreadyScaledAtScale2_PaddingBelowBuggyFormula()
    {
        Assert.Equal(UixGourmandPaddingOutcome.PaddingBelowBuggyFormula, Try(Fixed(Widths, 2.0), Widths, 2.0, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_AlreadyScaledWithTrailingSpaces_PaddingBelowBuggyFormula()
    {
        // t = 1 space hides part of the deficit of the middle row, but not all of it.
        double[] trailing = { Space, Space, Space };
        Assert.Equal(UixGourmandPaddingOutcome.PaddingBelowBuggyFormula,
            Try(Fixed(Widths, 2.0, trailing), Widths, 2.0, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_CorrectedOutputFedBack_IsNotCorrectedAgain()
    {
        Assert.Equal(UixGourmandPaddingOutcome.Corrected, Try(Buggy(Widths), Widths, 1.5, out double[]? once));
        Assert.Equal(UixGourmandPaddingOutcome.PaddingBelowBuggyFormula, Try(once, Widths, 1.5, out double[]? twice));
        Assert.Null(twice);
    }

    [Fact]
    public void TryCorrect_PaddingJustBelowTolerance_PaddingBelowBuggyFormula()
    {
        double[] paddings = Buggy(Widths);
        paddings[2] -= 0.02;
        Assert.Equal(UixGourmandPaddingOutcome.PaddingBelowBuggyFormula, Try(paddings, Widths, 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    // ---------- TryCorrect: bad input ----------

    [Fact]
    public void TryCorrect_NullLists_UnexpectedShape()
    {
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(null, Widths, 1.5, out double[]? a));
        Assert.Null(a);
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(Buggy(Widths), null, 1.5, out double[]? b));
        Assert.Null(b);
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(null, null, 1.5, out double[]? c));
        Assert.Null(c);
    }

    [Fact]
    public void TryCorrect_EmptyLists_UnexpectedShape()
    {
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(Array.Empty<double>(), Array.Empty<double>(), 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_MismatchedLengths_UnexpectedShape()
    {
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(Buggy(Widths), Widths.Take(2).ToArray(), 1.5, out double[]? corrected));
        Assert.Null(corrected);
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(Buggy(Widths).Take(2).ToArray(), Widths, 1.5, out corrected));
        Assert.Null(corrected);
    }

    [Theory]
    [InlineData(0, double.NaN)]
    [InlineData(1, double.PositiveInfinity)]
    [InlineData(2, double.NegativeInfinity)]
    [InlineData(1, -0.001)]
    [InlineData(0, -10.0)]
    public void TryCorrect_NonFiniteOrNegativePadding_UnexpectedShape(int row, double value)
    {
        double[] paddings = Buggy(Widths);
        paddings[row] = value;
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(paddings, Widths, 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Theory]
    [InlineData(0, double.NaN)]
    [InlineData(1, double.PositiveInfinity)]
    [InlineData(2, -1.0)]
    public void TryCorrect_NonFiniteOrNegativeWidth_UnexpectedShape(int row, double value)
    {
        double[] widths = Widths.ToArray();
        widths[row] = value;
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(Buggy(Widths), widths, 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void TryCorrect_BadInput_IsUnexpectedEvenAtScaleOne(double scale)
    {
        // Input validation runs before the scale check.
        double[] paddings = Buggy(Widths);
        paddings[0] = double.NaN;
        Assert.Equal(UixGourmandPaddingOutcome.UnexpectedShape, Try(paddings, Widths, scale, out _));
    }

    // ---------- TryCorrect: nothing to move ----------

    [Theory]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void TryCorrect_SingleRow_Unchanged(double scale)
    {
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(new double[] { 10 }, new double[] { 100 }, scale, out double[]? corrected));
        Assert.Null(corrected);
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(new double[] { 10 + 2 * Space }, new double[] { 100 }, scale, out corrected));
        Assert.Null(corrected);
    }

    [Fact]
    public void TryCorrect_AllRowsEqualWidth_Unchanged()
    {
        double[] widths = { 90, 90, 90 };
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(Buggy(widths), widths, 1.5, out double[]? corrected));
        Assert.Null(corrected);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0.0)]
    [InlineData(-2.0)]
    public void TryCorrect_UnusableScale_Unchanged(double scale)
    {
        Assert.Equal(UixGourmandPaddingOutcome.Unchanged, Try(Buggy(Widths), Widths, scale, out double[]? corrected));
        Assert.Null(corrected);
    }

    // ---------- CorrectedPaddingRight ----------

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(0.0)]
    [InlineData(-1.5)]
    [InlineData(1.0)]
    [InlineData(1.00005)]
    public void CorrectedPaddingRight_UnusableOrUnitScale_ReturnsInput(double scale)
    {
        Assert.Equal(50.0, UixGourmandSummaryPadding.CorrectedPaddingRight(50.0, 120, 80, scale));
    }

    [Theory]
    [InlineData(double.NaN, 120.0, 80.0)]
    [InlineData(50.0, double.NaN, 80.0)]
    [InlineData(50.0, 120.0, double.PositiveInfinity)]
    [InlineData(50.0, double.NegativeInfinity, 80.0)]
    public void CorrectedPaddingRight_NonFiniteInput_ReturnsPadding(double padding, double widest, double width)
    {
        Assert.Equal(padding, UixGourmandSummaryPadding.CorrectedPaddingRight(padding, widest, width, 1.5));
    }

    [Theory]
    [InlineData(50.0, 120.0, 80.0, 1.5, 50.0 - 40.0 / 3)]
    [InlineData(80.0, 120.0, 50.0, 2.0, 45.0)]
    [InlineData(10.0, 120.0, 120.0, 2.0, 10.0)]
    [InlineData(50.0, 120.0, 80.0, 0.8, 60.0)] // scale below 1 grows the padding
    public void CorrectedPaddingRight_Formula(double padding, double widest, double width, double scale, double expected)
    {
        Assert.Equal(expected, UixGourmandSummaryPadding.CorrectedPaddingRight(padding, widest, width, scale), Precision);
    }

    [Theory]
    [InlineData(1.0, 100.0, 0.0, 2.0)]
    [InlineData(0.0, 500.0, 10.0, 3.0)]
    [InlineData(5.0, 1e6, 0.0, 1.5)]
    public void CorrectedPaddingRight_NeverBelowZero(double padding, double widest, double width, double scale)
    {
        Assert.Equal(0.0, UixGourmandSummaryPadding.CorrectedPaddingRight(padding, widest, width, scale));
    }

    [Fact]
    public void TryCorrect_ManyInputs_NeverBelowZero_CorrectedOnlyForTheBuggyShape()
    {
        var random = new Random(1234);
        int correctedRuns = 0;
        for (int run = 0; run < 4000; run++)
        {
            int rows = random.Next(1, 8);
            double[] widths = Enumerable.Range(0, rows).Select(_ => Math.Round(random.NextDouble() * 300, 2)).ToArray();
            double space = random.NextDouble() < 0.2 ? 0 : 2 + random.NextDouble() * 6;
            double[] trailing = widths.Select(_ => space > 0 && random.NextDouble() < 0.3 ? random.Next(0, 4) * space : 0).ToArray();
            double[] paddings = Buggy(widths, trailing);
            bool noisy = random.NextDouble() < 0.3;
            if (noisy)
            {
                int row = random.Next(rows);
                paddings[row] = Math.Max(0, paddings[row] + (random.NextDouble() - 0.5) * 40);
            }
            double scale = 0.5 + random.NextDouble() * 3.5;

            UixGourmandPaddingOutcome outcome = Try(paddings, widths, scale, out double[]? corrected, space);

            if (outcome == UixGourmandPaddingOutcome.Corrected)
            {
                correctedRuns++;
                Assert.All(corrected!, p => Assert.True(p >= 0 && double.IsFinite(p), $"run {run}: {p}"));
                if (!noisy)
                {
                    AssertSequence(Fixed(widths, scale, trailing), corrected);
                }
            }
            else
            {
                Assert.Null(corrected);
                if (!noisy && UixGourmandSummaryPadding.ScaleNeedsCorrection(scale))
                {
                    Assert.Equal(UixGourmandPaddingOutcome.Unchanged, outcome); // a clean buggy table is never refused
                }
            }
        }
        Assert.True(correctedRuns > 1000, $"only {correctedRuns} corrected runs: the generator is off");
    }
}
