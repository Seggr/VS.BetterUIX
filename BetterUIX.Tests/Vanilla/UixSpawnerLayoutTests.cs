using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Batch 7c spawner config dialog geometry (<see cref="UixSpawnerLayout"/>), two columns, exact numbers.</summary>
public class UixSpawnerLayoutTests
{
    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static UixSpawnerGeometry Default() => UixSpawnerLayout.Compute(20, 36, 40, 21, 58, 100, 100);

    [Fact]
    public void Constants()
    {
        Assert.Equal(400f, UixSpawnerLayout.ColumnWidth);
        Assert.Equal(20f, UixSpawnerLayout.ColumnGap);
        Assert.Equal(6f, UixSpawnerLayout.LabelGap);
        Assert.Equal(10f, UixSpawnerLayout.RowGap);
        Assert.Equal(8f, UixSpawnerLayout.CellRowGap);
        Assert.Equal(12f, UixSpawnerLayout.CellGap);
        Assert.Equal(6f, UixSpawnerLayout.CellLabelGap);
        Assert.Equal(20f, UixSpawnerLayout.PairGap);
        Assert.Equal(140f, UixSpawnerLayout.CountInputWidth);
        Assert.Equal(25f, UixSpawnerLayout.SwitchSize);
        Assert.Equal(8f, UixSpawnerLayout.SwitchLabelGap); // UixGapRoles.SwitchLabel (D18, was 10)
        Assert.Equal(16f, UixSpawnerLayout.FooterGap);
        Assert.Equal(3, UixSpawnerLayout.AreaCells);
        Assert.Equal(2, UixSpawnerLayout.ClimateCells);
    }

    [Fact]
    public void Compute_Size_TwoColumns_840x578()
    {
        UixSpawnerGeometry g = Default();
        Assert.Equal(840f, g.Width, 4);
        Assert.Equal(578f, g.Height, 4);
    }

    [Fact]
    public void Compute_LeftColumn_ExactNumbers()
    {
        UixSpawnerGeometry g = Default();
        AssertRect(new UixRect(10, 32, 400, 20), g.EntitiesLabel);
        AssertRect(new UixRect(10, 58, 400, 36), g.Entities);
        AssertRect(new UixRect(10, 104, 400, 20), g.AreaLabel);

        Assert.Equal(6, g.AreaLabels.Length);
        Assert.Equal(6, g.AreaInputs.Length);
        AssertRect(new UixRect(10, 138, 21, 20), g.AreaLabels[0]);
        AssertRect(new UixRect(147, 138, 21, 20), g.AreaLabels[1]);
        AssertRect(new UixRect(285, 138, 21, 20), g.AreaLabels[2]);
        AssertRect(new UixRect(10, 182, 21, 20), g.AreaLabels[3]);
        AssertRect(new UixRect(147, 182, 21, 20), g.AreaLabels[4]);
        AssertRect(new UixRect(285, 182, 21, 20), g.AreaLabels[5]);
        AssertRect(new UixRect(37, 130, 98, 36), g.AreaInputs[0]);
        AssertRect(new UixRect(174, 130, 98, 36), g.AreaInputs[1]);
        AssertRect(new UixRect(312, 130, 98, 36), g.AreaInputs[2]);
        AssertRect(new UixRect(37, 174, 98, 36), g.AreaInputs[3]);
        AssertRect(new UixRect(174, 174, 98, 36), g.AreaInputs[4]);
        AssertRect(new UixRect(312, 174, 98, 36), g.AreaInputs[5]);

        AssertRect(new UixRect(10, 220, 400, 20), g.RangeModeLabel);
        AssertRect(new UixRect(10, 246, 400, 36), g.RangeMode);
        AssertRect(new UixRect(10, 292, 190, 20), g.MinRangeLabel);
        AssertRect(new UixRect(220, 292, 190, 20), g.MaxRangeLabel);
        AssertRect(new UixRect(10, 318, 190, 36), g.MinRange);
        AssertRect(new UixRect(220, 318, 190, 36), g.MaxRange);
        AssertRect(new UixRect(10, 364, 400, 20), g.ClimateModeLabel);
        AssertRect(new UixRect(10, 390, 400, 36), g.ClimateMode);

        Assert.Equal(4, g.ClimateLabels.Length);
        Assert.Equal(4, g.ClimateInputs.Length);
        AssertRect(new UixRect(10, 444, 58, 20), g.ClimateLabels[0]);
        AssertRect(new UixRect(216, 444, 58, 20), g.ClimateLabels[1]);
        AssertRect(new UixRect(10, 488, 58, 20), g.ClimateLabels[2]);
        AssertRect(new UixRect(216, 488, 58, 20), g.ClimateLabels[3]);
        AssertRect(new UixRect(74, 436, 130, 36), g.ClimateInputs[0]);
        AssertRect(new UixRect(280, 436, 130, 36), g.ClimateInputs[1]);
        AssertRect(new UixRect(74, 480, 130, 36), g.ClimateInputs[2]);
        AssertRect(new UixRect(280, 480, 130, 36), g.ClimateInputs[3]);
    }

    [Fact]
    public void Compute_RightColumn_ExactNumbers()
    {
        UixSpawnerGeometry g = Default();
        AssertRect(new UixRect(430, 32, 400, 20), g.IntervalLabel);
        AssertRect(new UixRect(430, 58, 140, 36), g.Interval);
        AssertRect(new UixRect(430, 104, 400, 20), g.MaxEntitiesLabel);
        AssertRect(new UixRect(430, 130, 140, 36), g.MaxEntities);
        AssertRect(new UixRect(430, 176, 400, 40), g.SpawnCountLabel);
        AssertRect(new UixRect(430, 222, 140, 36), g.SpawnCount);
        AssertRect(new UixRect(430, 268, 25, 25), g.PrimerSwitch);
        AssertRect(new UixRect(463, 270, 367, 20), g.PrimerLabel); // R9: 268 + floor((25 - 20) / 2)
        AssertRect(new UixRect(430, 303, 25, 25), g.RechargeSwitch);
        AssertRect(new UixRect(463, 305, 367, 20), g.RechargeLabel); // R9: 303 + floor(2.5)
        AssertRect(new UixRect(430, 338, 190, 20), g.MaxChargeLabel);
        AssertRect(new UixRect(640, 338, 190, 20), g.RechargeRateLabel);
        AssertRect(new UixRect(430, 364, 190, 36), g.MaxCharge);
        AssertRect(new UixRect(640, 364, 190, 36), g.RechargeRate);
    }

    [Fact]
    public void Compute_Footer_ExactNumbers()
    {
        UixSpawnerGeometry g = Default();
        AssertRect(new UixRect(10, 532, 100, 36), g.Close);
        AssertRect(new UixRect(730, 532, 100, 36), g.Save);
    }

    [Fact]
    public void Compute_Has17NumberInputs_NoOverlapBetweenColumns()
    {
        UixSpawnerGeometry g = Default();
        UixRect[] numbers =
        {
            g.AreaInputs[0], g.AreaInputs[1], g.AreaInputs[2], g.AreaInputs[3], g.AreaInputs[4], g.AreaInputs[5],
            g.ClimateInputs[0], g.ClimateInputs[1], g.ClimateInputs[2], g.ClimateInputs[3],
            g.MinRange, g.MaxRange, g.Interval, g.MaxEntities, g.SpawnCount, g.MaxCharge, g.RechargeRate,
        };
        Assert.Equal(17, numbers.Length);
        foreach (UixRect r in new[] { g.Entities, g.RangeMode, g.ClimateMode, g.AreaInputs[2], g.ClimateInputs[3], g.MaxRange })
        {
            Assert.True(r.Right <= 410f, r.ToString());
        }
        foreach (UixRect r in new[] { g.Interval, g.SpawnCount, g.PrimerSwitch, g.MaxCharge })
        {
            Assert.True(r.X >= 430f, r.ToString());
        }
        Assert.True(g.RechargeRate.Right <= g.Width - 10f);
        Assert.True(g.Save.Bottom <= g.Height - 10f);
    }

    [Fact]
    public void Compute_ShortSpawnCountLabel_TreatedAsLabelHeight()
    {
        UixSpawnerGeometry g = UixSpawnerLayout.Compute(20, 36, 5, 21, 58, 100, 100);
        AssertRect(new UixRect(430, 176, 400, 20), g.SpawnCountLabel);
        AssertRect(new UixRect(430, 202, 140, 36), g.SpawnCount);
        AssertRect(new UixRect(430, 248, 25, 25), g.PrimerSwitch);
        // The left column is taller, so the footer does not move.
        AssertRect(new UixRect(10, 532, 100, 36), g.Close);
        Assert.Equal(578f, g.Height, 4);
    }

    [Fact]
    public void Compute_NonFiniteOrNegativeInputs_CountAsZero()
    {
        UixSpawnerGeometry g = UixSpawnerLayout.Compute(float.NaN, -36, float.PositiveInfinity, -1, float.NaN, -100, float.NaN);
        AssertRect(new UixRect(10, 32, 400, 0), g.EntitiesLabel);
        AssertRect(new UixRect(10, 38, 400, 0), g.Entities);
        AssertRect(new UixRect(10, 54, 0, 0), g.AreaLabels[0]);
        AssertRect(new UixRect(16, 54, 119, 0), g.AreaInputs[0]);
        AssertRect(new UixRect(16, 62, 119, 0), g.AreaInputs[3]);
        AssertRect(new UixRect(16, 128, 188, 0), g.ClimateInputs[2]);
        AssertRect(new UixRect(430, 80, 25, 25), g.PrimerSwitch);
        AssertRect(new UixRect(10, 172, 0, 0), g.Close);
        AssertRect(new UixRect(830, 172, 0, 0), g.Save);
        Assert.Equal(840f, g.Width);
        Assert.Equal(182f, g.Height);
    }

    [Fact]
    public void Cells_ZeroOrNegativeCount_WritesNothing()
    {
        var labels = new UixRect[4];
        var inputs = new UixRect[4];
        UixSpawnerLayout.Cells(0, 0, 0, 20, 20, 36, labels, inputs, 0);
        UixSpawnerLayout.Cells(0, 0, -2, 20, 20, 36, labels, inputs, 0);
        Assert.All(labels, r => Assert.Equal(default, r));
        Assert.All(inputs, r => Assert.Equal(default, r));
    }

    [Fact]
    public void Cells_WritesAtOffset_WholePixelFields()
    {
        var labels = new UixRect[6];
        var inputs = new UixRect[6];
        UixSpawnerLayout.Cells(10, 130, 3, 21, 20, 36, labels, inputs, 3);
        Assert.Equal(default, labels[0]);
        Assert.Equal(default, inputs[2]);
        AssertRect(new UixRect(10, 138, 21, 20), labels[3]);
        AssertRect(new UixRect(147, 138, 21, 20), labels[4]);
        AssertRect(new UixRect(285, 138, 21, 20), labels[5]);
        AssertRect(new UixRect(37, 130, 98, 36), inputs[3]);
        AssertRect(new UixRect(174, 130, 98, 36), inputs[4]);
        AssertRect(new UixRect(312, 130, 98, 36), inputs[5]);
    }

    [Fact]
    public void Cells_NullArrays_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixSpawnerLayout.Cells(0, 0, 1, 0, 0, 0, null!, new UixRect[1], 0));
        Assert.Throws<ArgumentNullException>(() => UixSpawnerLayout.Cells(0, 0, 1, 0, 0, 0, new UixRect[1], null!, 0));
    }
}
