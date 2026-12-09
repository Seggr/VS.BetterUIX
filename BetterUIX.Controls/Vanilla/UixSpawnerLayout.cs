using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The converted spawner config dialog (batch 7c, <c>GuiDialogSpawner</c>) in two columns (approved deviation, DES-0012 c11): left = what /
/// where / player range / climate, right = interval / counts / the two switches / recharge. Unscaled pixels in dialog coordinates (title bar
/// included). Area and climate number fields sit in rows of equal cells (short label + field).
/// </summary>
public sealed record UixSpawnerGeometry(
    float Width,
    float Height,
    UixRect EntitiesLabel,
    UixRect Entities,
    UixRect AreaLabel,
    UixRect[] AreaLabels,
    UixRect[] AreaInputs,
    UixRect RangeModeLabel,
    UixRect RangeMode,
    UixRect MinRangeLabel,
    UixRect MinRange,
    UixRect MaxRangeLabel,
    UixRect MaxRange,
    UixRect ClimateModeLabel,
    UixRect ClimateMode,
    UixRect[] ClimateLabels,
    UixRect[] ClimateInputs,
    UixRect IntervalLabel,
    UixRect Interval,
    UixRect MaxEntitiesLabel,
    UixRect MaxEntities,
    UixRect SpawnCountLabel,
    UixRect SpawnCount,
    UixRect PrimerSwitch,
    UixRect PrimerLabel,
    UixRect RechargeSwitch,
    UixRect RechargeLabel,
    UixRect MaxChargeLabel,
    UixRect MaxCharge,
    UixRect RechargeRateLabel,
    UixRect RechargeRate,
    UixRect Close,
    UixRect Save);

/// <summary>Pure geometry of the converted spawner config dialog (<see cref="UixSpawnerGeometry"/>).</summary>
public static class UixSpawnerLayout
{
    /// <summary>Width of each column (vanilla's single column was 400 wide).</summary>
    public const float ColumnWidth = 400f;

    /// <summary>Gap between the two columns.</summary>
    public const float ColumnGap = 20f;

    /// <summary>Gap between a field label and its control.</summary>
    public const float LabelGap = 6f;

    /// <summary>Gap after a field.</summary>
    public const float RowGap = 10f;

    /// <summary>Gap between two stacked rows of number cells (X1 / X2, rain / temperature).</summary>
    public const float CellRowGap = 8f;

    /// <summary>Gap between two number cells of a row.</summary>
    public const float CellGap = 12f;

    /// <summary>Gap between a number cell's short label and its field.</summary>
    public const float CellLabelGap = 6f;

    /// <summary>Gap between the two fields of a pair (min / max player range, max charge / recharge rate).</summary>
    public const float PairGap = 20f;

    /// <summary>Width of the interval / count fields.</summary>
    public const float CountInputWidth = 140f;

    /// <summary>Switch edge.</summary>
    public const float SwitchSize = 25f;

    /// <summary>Gap between a switch and its label.</summary>
    public const float SwitchLabelGap = UixGapRoles.SwitchLabel; // 8 (D18, was 10)

    /// <summary>Gap above the footer buttons.</summary>
    public const float FooterGap = UixGapRoles.StandardFooter; // compact role is 10 (D18): open point, kept at 16

    /// <summary>Number of area fields (X1 Y1 Z1 / X2 Y2 Z2) and of climate fields (MinRain MaxRain / MinTemp MaxTemp).</summary>
    public const int AreaCells = 3;

    public const int ClimateCells = 2;

    /// <summary>
    /// The dialog for a sm label line <paramref name="labelHeight"/>, control height <paramref name="controlHeight"/>, the wrapped height of the long
    /// spawn-count label (<paramref name="spawnCountLabelHeight"/>), the widest area / climate cell label (<paramref name="areaLabelWidth"/>,
    /// <paramref name="climateLabelWidth"/>) and the button widths. Non-finite or negative inputs count as 0.
    /// </summary>
    public static UixSpawnerGeometry Compute(float labelHeight, float controlHeight, float spawnCountLabelHeight, float areaLabelWidth, float climateLabelWidth,
        float closeWidth, float saveWidth)
    {
        float lh = Safe(labelHeight);
        float ch = Safe(controlHeight);
        float scl = Math.Max(lh, Safe(spawnCountLabelHeight));
        float p = UixDialogShellLayout.Padding;
        float top = UixDialogShellLayout.ContentTop;
        float lx = p;
        float rx = p + ColumnWidth + ColumnGap;
        float half = MathF.Floor((ColumnWidth - PairGap) / 2f); // whole units (R9)

        // Left column.
        float ly = top;
        UixRect entitiesLabel = new(lx, ly, ColumnWidth, lh);
        UixRect entities = new(lx, ly + lh + LabelGap, ColumnWidth, ch);
        ly += lh + LabelGap + ch + RowGap;
        UixRect areaLabel = new(lx, ly, ColumnWidth, lh);
        ly += lh + LabelGap;
        var areaLabels = new UixRect[2 * AreaCells];
        var areaInputs = new UixRect[2 * AreaCells];
        Cells(lx, ly, AreaCells, areaLabelWidth, lh, ch, areaLabels, areaInputs, 0);
        ly += ch + CellRowGap;
        Cells(lx, ly, AreaCells, areaLabelWidth, lh, ch, areaLabels, areaInputs, AreaCells);
        ly += ch + RowGap;
        UixRect rangeModeLabel = new(lx, ly, ColumnWidth, lh);
        UixRect rangeMode = new(lx, ly + lh + LabelGap, ColumnWidth, ch);
        ly += lh + LabelGap + ch + RowGap;
        UixRect minRangeLabel = new(lx, ly, half, lh);
        UixRect maxRangeLabel = new(lx + half + PairGap, ly, half, lh);
        UixRect minRange = new(lx, ly + lh + LabelGap, half, ch);
        UixRect maxRange = new(lx + half + PairGap, ly + lh + LabelGap, half, ch);
        ly += lh + LabelGap + ch + RowGap;
        UixRect climateModeLabel = new(lx, ly, ColumnWidth, lh);
        UixRect climateMode = new(lx, ly + lh + LabelGap, ColumnWidth, ch);
        ly += lh + LabelGap + ch + RowGap;
        var climateLabels = new UixRect[2 * ClimateCells];
        var climateInputs = new UixRect[2 * ClimateCells];
        Cells(lx, ly, ClimateCells, climateLabelWidth, lh, ch, climateLabels, climateInputs, 0);
        ly += ch + CellRowGap;
        Cells(lx, ly, ClimateCells, climateLabelWidth, lh, ch, climateLabels, climateInputs, ClimateCells);
        ly += ch;

        // Right column.
        float ry = top;
        UixRect intervalLabel = new(rx, ry, ColumnWidth, lh);
        UixRect interval = new(rx, ry + lh + LabelGap, CountInputWidth, ch);
        ry += lh + LabelGap + ch + RowGap;
        UixRect maxEntitiesLabel = new(rx, ry, ColumnWidth, lh);
        UixRect maxEntities = new(rx, ry + lh + LabelGap, CountInputWidth, ch);
        ry += lh + LabelGap + ch + RowGap;
        UixRect spawnCountLabel = new(rx, ry, ColumnWidth, scl);
        UixRect spawnCount = new(rx, ry + scl + LabelGap, CountInputWidth, ch);
        ry += scl + LabelGap + ch + RowGap;
        float switchRow = Math.Max(SwitchSize, lh);
        float labelX = rx + SwitchSize + SwitchLabelGap;
        float labelW = ColumnWidth - SwitchSize - SwitchLabelGap;
        UixRect primerSwitch = new(rx, ry + UixPixel.CenterUnscaled(switchRow, SwitchSize), SwitchSize, SwitchSize);
        UixRect primerLabel = new(labelX, ry + UixPixel.CenterUnscaled(switchRow, lh), labelW, lh);
        ry += switchRow + RowGap;
        UixRect rechargeSwitch = new(rx, ry + UixPixel.CenterUnscaled(switchRow, SwitchSize), SwitchSize, SwitchSize);
        UixRect rechargeLabel = new(labelX, ry + UixPixel.CenterUnscaled(switchRow, lh), labelW, lh);
        ry += switchRow + RowGap;
        UixRect maxChargeLabel = new(rx, ry, half, lh);
        UixRect rechargeRateLabel = new(rx + half + PairGap, ry, half, lh);
        UixRect maxCharge = new(rx, ry + lh + LabelGap, half, ch);
        UixRect rechargeRate = new(rx + half + PairGap, ry + lh + LabelGap, half, ch);
        ry += lh + LabelGap + ch;

        float contentWidth = 2f * ColumnWidth + ColumnGap;
        float footerY = Math.Max(ly, ry) + FooterGap;
        float close = Safe(closeWidth);
        float save = Safe(saveWidth);
        UixRect closeRect = new(p, footerY, close, ch);
        UixRect saveRect = new(p + contentWidth - save, footerY, save, ch);
        return new UixSpawnerGeometry(contentWidth + 2f * p, footerY + ch + p,
            entitiesLabel, entities, areaLabel, areaLabels, areaInputs, rangeModeLabel, rangeMode, minRangeLabel, minRange, maxRangeLabel, maxRange,
            climateModeLabel, climateMode, climateLabels, climateInputs, intervalLabel, interval, maxEntitiesLabel, maxEntities, spawnCountLabel, spawnCount,
            primerSwitch, primerLabel, rechargeSwitch, rechargeLabel, maxChargeLabel, maxCharge, rechargeRateLabel, rechargeRate, closeRect, saveRect);
    }

    /// <summary>
    /// A row of <paramref name="count"/> equal cells over the column at (<paramref name="x"/>, <paramref name="y"/>): each a short label
    /// (<paramref name="labelWidth"/>, vertically centred) and its field (the rest of the cell after <see cref="CellLabelGap"/>, whole pixels),
    /// written to <paramref name="labels"/> / <paramref name="inputs"/> from <paramref name="offset"/>.
    /// </summary>
    public static void Cells(float x, float y, int count, float labelWidth, float labelHeight, float controlHeight, UixRect[] labels, UixRect[] inputs,
        int offset)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(inputs);
        if (count <= 0)
        {
            return;
        }
        float lw = Safe(labelWidth);
        float lh = Safe(labelHeight);
        float ch = Safe(controlHeight);
        float cell = (ColumnWidth - CellGap * (count - 1)) / count;
        for (int i = 0; i < count; i++)
        {
            float cx = UixPixel.RoundHalfUp(x + i * (cell + CellGap));
            float field = MathF.Floor(Math.Max(0f, cell - lw - CellLabelGap));
            labels[offset + i] = new UixRect(cx, y + UixPixel.CenterUnscaled(ch, lh), lw, lh);
            inputs[offset + i] = new UixRect(cx + lw + CellLabelGap, y, field, ch);
        }
    }

    private static float Safe(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}
