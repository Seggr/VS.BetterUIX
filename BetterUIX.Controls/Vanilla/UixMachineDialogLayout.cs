using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Geometry of a themed progress arrow: a pill track and a chevron head at its right end (unscaled).</summary>
/// <param name="Track">The pill track (the fill grows from its left edge).</param>
/// <param name="Head">The square the chevron head is centred in.</param>
public readonly record struct UixProgressArrowGeometry(UixRect Track, UixRect Head);

/// <summary>Geometry of a themed fuel gauge: a flame icon above a small horizontal fuel bar (unscaled).</summary>
/// <param name="IconCenterX">Centre of the flame icon.</param>
/// <param name="IconCenterY">Centre of the flame icon.</param>
/// <param name="IconSize">Edge length of the flame icon (0 when the rectangle is too small).</param>
/// <param name="Bar">The fuel bar (the fill grows from its left edge).</param>
public readonly record struct UixFlameGaugeGeometry(float IconCenterX, float IconCenterY, float IconSize, UixRect Bar);

/// <summary>Layout of the BetterUIX creature contents dialog (pack animals, carcasses); dialog-relative, unscaled.</summary>
public readonly record struct UixCreatureContentsLayout(float Width, float Height, int Columns, int Rows, UixRect Inset, UixRect Grid);

/// <summary>Layout of the BetterUIX quern dialog; dialog-relative, unscaled.</summary>
public readonly record struct UixQuernLayout(float Width, float Height, UixRect InputSlot, UixRect OutputSlot, UixRect Progress);

/// <summary>Layout of the BetterUIX barrel dialog; dialog-relative, unscaled.</summary>
public readonly record struct UixBarrelLayout(float Width, float Height, UixRect InputSlot, UixRect SealButton, UixRect Meter,
    UixRect ContentPanel, UixRect ContentText);

/// <summary>
/// Layout of the BetterUIX firepit dialog; dialog-relative, unscaled. <see cref="Symbols"/> is the bounds of the single
/// custom-draw element (vanilla key <c>"symbolDrawer"</c>) that draws both <see cref="Flame"/> and <see cref="Progress"/>;
/// those two are relative to the DIALOG like everything else (subtract <see cref="Symbols"/>' origin for element space).
/// </summary>
public readonly record struct UixFirepitLayout(
    float Width,
    float Height,
    bool HasCookingSlots,
    int CookingColumns,
    int CookingRows,
    UixRect CookingSlots,
    UixRect OreSlot,
    UixRect FuelSlot,
    UixRect OutputSlot,
    UixRect OutputText,
    UixRect OreTemperature,
    UixRect FuelTemperature,
    UixRect Symbols,
    UixRect Flame,
    UixRect Progress);

/// <summary>
/// Pure geometry of the BetterUIX machine / creature dialogs (vanilla <c>GuiDialogCreatureContents</c>,
/// <c>GuiDialogBlockEntityQuern</c>, <c>GuiDialogBarrel</c>, <c>GuiDialogBlockEntityFirepit</c>). Relative slot positions
/// follow vanilla (slot grids <see cref="Pitch"/> per slot) inside the compact BetterUIX frame
/// (<see cref="UixDialogShellLayout"/>: content origin at <see cref="Padding"/>, the first row <see cref="ContentTop"/>
/// below it, just under the title bar); the dialog size is the content's bounding box plus the padding on every side.
/// All values are unscaled GUI units relative to the dialog's top-left corner.
/// </summary>
public static class UixMachineDialogLayout
{
    /// <summary>Window padding (<see cref="UixDialogShellLayout.Padding"/>; vanilla <c>ElementToDialogPadding</c> is 20).</summary>
    public const float Padding = UixDialogShellLayout.Padding;

    /// <summary>
    /// The first content row starts this far below the padded top, just under the compact title bar
    /// (<see cref="UixDialogShellLayout.ContentTop"/> − <see cref="Padding"/>; vanilla 30).
    /// </summary>
    public const float ContentTop = UixDialogShellLayout.ContentTop - Padding;

    /// <summary>Slot pitch (vanilla slot size 48 + padding 3).</summary>
    public const float Pitch = 51f;

    /// <summary>Vanilla slot size without its padding (<see cref="Pitch"/> - 3): the row the progress arrow and temperatures centre on.</summary>
    public const float SlotSize = 48f;

    /// <summary>Inset (well) padding around a slot grid (<see cref="UixDialogShellLayout.InsetPadding"/>; vanilla 6).</summary>
    public const float InsetPadding = UixDialogShellLayout.InsetPadding;

    /// <summary>Creature contents: slot grid columns (vanilla 4).</summary>
    public const int CreatureColumns = 4;

    /// <summary>Creature contents: left / right / bottom margin (<see cref="UixDialogShellLayout.Padding"/>; vanilla 10).</summary>
    public const float CreatureMargin = UixDialogShellLayout.Padding;

    /// <summary>Creature contents: top of the inset, below the title bar (<see cref="UixDialogShellLayout.ContentTop"/>; vanilla 40).</summary>
    public const float CreatureTop = UixDialogShellLayout.ContentTop;

    /// <summary>Quern / firepit: x of the output slot (vanilla 153).</summary>
    public const float OutputSlotX = 153f;

    /// <summary>Quern / firepit: the progress arrow spans from here to <see cref="ProgressRight"/> (between the slots).</summary>
    public const float ProgressLeft = 60f;

    /// <summary>Right end of the progress arrow (12 left of the output slot).</summary>
    public const float ProgressRight = 141f;

    /// <summary>Height of the progress arrow rectangle (centred on the slot row).</summary>
    public const float ProgressHeight = 20f;

    /// <summary>Firepit: content width (vanilla symbol area 210).</summary>
    public const float FirepitContentWidth = 210f;

    /// <summary>Firepit: height of the output text above the cooking slots (vanilla 45).</summary>
    public const float FirepitOutputTextHeight = 45f;

    /// <summary>Firepit: top of the cooking slot grid, below the output text (vanilla 75 = 30 + 45).</summary>
    public const float FirepitCookingTop = ContentTop + FirepitOutputTextHeight;

    /// <summary>Firepit: gap below the cooking slot rows (vanilla adds 10 to the grid height).</summary>
    public const float FirepitCookingGap = 10f;

    /// <summary>Firepit: the fuel slot is this far below the ore slot (vanilla 110).</summary>
    public const float FirepitFuelOffset = 110f;

    /// <summary>Firepit: columns of the cooking slot grid (vanilla 4).</summary>
    public const int FirepitCookingColumns = 4;

    /// <summary>Barrel: the Seal button sits this far below the input slot.</summary>
    public const float SealGap = 8f;

    /// <summary>Barrel: Seal button size.</summary>
    public const float SealWidth = 84f;

    public const float SealHeight = 28f;

    /// <summary>Barrel: x of the liquid meter in the content (vanilla 100) and its width (vanilla 40).</summary>
    public const float BarrelMeterX = 100f;

    public const float BarrelMeterWidth = 40f;

    /// <summary>Barrel: x of the contents panel in the content and its width.</summary>
    public const float BarrelPanelX = 160f;

    public const float BarrelPanelWidth = 160f;

    /// <summary>Barrel: height of the meter and the contents panel (vanilla 200).</summary>
    public const float BarrelContentHeight = 200f;

    /// <summary>Barrel: inset of the contents text inside its panel.</summary>
    public const float BarrelTextInset = 8f;

    /// <summary>Firepit: the ore temperature sits this far below the progress arrow.</summary>
    public const float TemperatureGap = 2f;

    /// <summary>Firepit: height of the ore / fuel temperature texts.</summary>
    public const float TemperatureHeight = 20f;

    /// <summary>Firepit: width of the fuel temperature text.</summary>
    public const float FuelTemperatureWidth = 90f;

    /// <summary>Firepit: the flame sits this far below the top of the ore slot (between the ore slot, ending at +48, and the fuel slot at +110).</summary>
    public const float FlameTop = 52f;

    /// <summary>Firepit: flame height (its width is <see cref="SlotSize"/>).</summary>
    public const float FlameHeight = 52f;

    /// <summary>Progress arrow: maximum track (pill) height.</summary>
    public const float ArrowTrackHeight = 8f;

    /// <summary>Progress arrow: maximum chevron head size.</summary>
    public const float ArrowHeadSize = 16f;

    /// <summary>Progress arrow: gap between the track and the head.</summary>
    public const float ArrowHeadGap = 2f;

    /// <summary>Flame gauge: maximum icon size.</summary>
    public const float FlameIconSize = 28f;

    /// <summary>Flame gauge: fuel bar height.</summary>
    public const float FlameBarHeight = 6f;

    /// <summary>Flame gauge: gap between icon and bar.</summary>
    public const float FlameGap = 6f;

    /// <summary>Flame gauge: horizontal inset of the fuel bar.</summary>
    public const float FlameBarInset = 4f;

    /// <summary>
    /// Slot counts above this are clamped (no vanilla inventory comes close; keeps the row arithmetic from
    /// overflowing for absurd counts such as <see cref="int.MaxValue"/>).
    /// </summary>
    public const int MaxSlotCount = 4096;

    /// <summary>
    /// The vanilla-shaped creature contents layout: <see cref="CreatureColumns"/> columns, ceil(slots / 4) rows (no
    /// scrolling, like vanilla), the grid in an inset well below the title bar. Negative counts are treated as 0, counts
    /// above <see cref="MaxSlotCount"/> as <see cref="MaxSlotCount"/>. The BetterUIX creature dialog itself is resizable
    /// and uses <see cref="UixSlotGridDialogLayout"/> (opening at 4 columns, all rows visible).
    /// </summary>
    public static UixCreatureContentsLayout CreatureContents(int slotCount)
    {
        int count = Math.Clamp(slotCount, 0, MaxSlotCount);
        int rows = (count + CreatureColumns - 1) / CreatureColumns;
        float gridWidth = CreatureColumns * Pitch;
        float gridHeight = rows * Pitch;
        var inset = new UixRect(CreatureMargin, CreatureTop, gridWidth + 2 * InsetPadding, gridHeight + 2 * InsetPadding);
        var grid = new UixRect(inset.X + InsetPadding, inset.Y + InsetPadding, gridWidth, gridHeight);
        return new UixCreatureContentsLayout(inset.Right + CreatureMargin, inset.Bottom + CreatureMargin, CreatureColumns, rows, inset, grid);
    }

    /// <summary>
    /// The quern dialog: input slot, progress arrow, output slot in one row (vanilla relative positions); the window
    /// fits the slot row (vanilla reserved a 200 x 90 symbol area).
    /// </summary>
    public static UixQuernLayout Quern()
    {
        UixRect input = Slot(0, ContentTop);
        UixRect output = Slot(OutputSlotX, ContentTop);
        UixRect progress = ProgressBetween(ContentTop);
        float contentWidth = OutputSlotX + Pitch;
        float contentHeight = ContentTop + Pitch;
        return new UixQuernLayout(contentWidth + 2 * Padding, contentHeight + 2 * Padding, input, output, progress);
    }

    /// <summary>
    /// The barrel dialog: input slot and Seal button (8 below the slot) on the left, the liquid meter in the middle
    /// (vanilla 100, 30, 40 x 200), the contents text in a panel on the right (vanilla text area 170, 30, 150 x 200).
    /// <paramref name="sealRequired"/>: the Seal button measured at the drawn font (0 = not measured); <see cref="SealWidth"/> is a
    /// minimum grown to it (<see cref="UixRowFit.Grow(float, float)"/>), at most up to <see cref="SealGap"/> short of the meter.
    /// </summary>
    public static UixBarrelLayout Barrel(float sealRequired = 0f)
    {
        UixRect input = Slot(0, ContentTop);
        float sealWidth = Math.Min(UixRowFit.Grow(SealWidth, sealRequired), BarrelMeterX - SealGap);
        var seal = new UixRect(Padding, input.Bottom + SealGap, sealWidth, SealHeight);
        var meter = new UixRect(Padding + BarrelMeterX, Padding + ContentTop, BarrelMeterWidth, BarrelContentHeight);
        var panel = new UixRect(Padding + BarrelPanelX, Padding + ContentTop, BarrelPanelWidth, BarrelContentHeight);
        var text = new UixRect(panel.X + BarrelTextInset, panel.Y + BarrelTextInset, panel.Width - 2 * BarrelTextInset,
            panel.Height - 2 * BarrelTextInset);
        float contentWidth = panel.Right - Padding;
        float contentHeight = Math.Max(meter.Bottom, panel.Bottom) - Padding;
        return new UixBarrelLayout(contentWidth + 2 * Padding, contentHeight + 2 * Padding, input, seal, meter, panel, text);
    }

    /// <summary>
    /// The firepit dialog (the window fits the fuel slot; vanilla reserved at least 250 of content height). Like vanilla,
    /// the ore / output / fuel slot rows sit below the cooking slot grid's space
    /// (<see cref="FirepitCookingTop"/> + (<paramref name="cookingSlotCount"/> / 4, integer division, vanilla) *
    /// <see cref="Pitch"/> + <see cref="FirepitCookingGap"/>) whether or not the cooking grid is shown. The grid is shown
    /// when <paramref name="haveCookingContainer"/> and there is at least one cooking slot (vanilla: whenever there is a
    /// cooking container); its <see cref="UixFirepitLayout.CookingRows"/> = ceil(count / 4). Negative counts are
    /// treated as 0, counts above <see cref="MaxSlotCount"/> as <see cref="MaxSlotCount"/>.
    /// </summary>
    public static UixFirepitLayout Firepit(int cookingSlotCount, bool haveCookingContainer)
    {
        int count = Math.Clamp(cookingSlotCount, 0, MaxSlotCount);
        int spacingRows = count / FirepitCookingColumns;
        int rows = (count + FirepitCookingColumns - 1) / FirepitCookingColumns;
        float rowsTop = FirepitCookingTop + spacingRows * Pitch + FirepitCookingGap;
        var cooking = new UixRect(Padding, Padding + FirepitCookingTop, FirepitCookingColumns * Pitch, rows * Pitch);
        UixRect ore = Slot(0, rowsTop);
        UixRect output = Slot(OutputSlotX, rowsTop);
        UixRect fuel = Slot(0, rowsTop + FirepitFuelOffset);
        UixRect progress = ProgressBetween(rowsTop);
        var oreTemp = new UixRect(progress.X, progress.Bottom + TemperatureGap, progress.Width, TemperatureHeight);
        var fuelTemp = new UixRect(Padding + ProgressLeft, fuel.Y + UixPixel.CenterUnscaled(SlotSize, TemperatureHeight), FuelTemperatureWidth,
            TemperatureHeight);
        // Between the ore slot (ends at +48) and the fuel slot (+110).
        var flame = new UixRect(Padding, ore.Y + FlameTop, SlotSize, FlameHeight);
        var outputText = new UixRect(Padding, Padding + ContentTop, FirepitContentWidth, FirepitOutputTextHeight);
        float symbolsLeft = Math.Min(flame.X, progress.X);
        float symbolsTop = Math.Min(flame.Y, progress.Y);
        var symbols = new UixRect(symbolsLeft, symbolsTop,
            Math.Max(flame.Right, progress.Right) - symbolsLeft, Math.Max(flame.Bottom, progress.Bottom) - symbolsTop);
        float contentHeight = fuel.Bottom - Padding;
        return new UixFirepitLayout(
            FirepitContentWidth + 2 * Padding,
            contentHeight + 2 * Padding,
            haveCookingContainer && count > 0,
            FirepitCookingColumns,
            rows,
            cooking,
            ore,
            fuel,
            output,
            outputText,
            oreTemp,
            fuelTemp,
            symbols,
            flame,
            progress);
    }

    /// <summary>
    /// Splits a progress-arrow rectangle into the pill track and the chevron head: the head is a square of
    /// min(height, <see cref="ArrowHeadSize"/>) at the right end, vertically centred; the track (height
    /// min(height, <see cref="ArrowTrackHeight"/>), centred) fills the rest minus <see cref="ArrowHeadGap"/>. Negative
    /// sizes are treated as 0.
    /// </summary>
    public static UixProgressArrowGeometry ProgressArrow(UixRect rect)
    {
        float width = Math.Max(0f, Finite(rect.Width));
        float height = Math.Max(0f, Finite(rect.Height));
        float x = Finite(rect.X);
        float y = Finite(rect.Y);
        float head = Math.Min(Math.Min(height, ArrowHeadSize), width);
        // R9: the head is floor-centred in the rect; the track is centred on the head, so both share one centre line. With whole
        // sizes the track takes the head's parity (one unit thinner when head - track is odd, e.g. a 15 head with the 8 track
        // becomes 7), so its edges stay on whole units too.
        float headTop = y + UixPixel.CenterUnscaled(height, head);
        var headRect = new UixRect(x + width - head, headTop, head, head);
        float trackHeight = Math.Min(height, ArrowTrackHeight);
        if (head == MathF.Floor(head) && trackHeight == MathF.Floor(trackHeight) && trackHeight > 0f && (head - trackHeight) % 2f != 0f)
        {
            trackHeight -= 1f;
        }
        float trackWidth = Math.Max(0f, width - head - ArrowHeadGap);
        var track = new UixRect(x, headTop + (head - trackHeight) * 0.5f, trackWidth, trackHeight);
        return new UixProgressArrowGeometry(track, headRect);
    }

    /// <summary>
    /// Lays a flame icon (min(width, height − bar − gap, <see cref="FlameIconSize"/>)) above a fuel bar
    /// (<see cref="FlameBarHeight"/> high, inset <see cref="FlameBarInset"/> on both sides); the group is centred
    /// vertically in <paramref name="rect"/>, the icon horizontally. When the rectangle is too short for the icon, only
    /// the bar is laid out (height min(bar, rect height), no gap), so every part stays inside the rectangle. Negative
    /// sizes are treated as 0.
    /// </summary>
    public static UixFlameGaugeGeometry FlameGauge(UixRect rect)
    {
        float width = Math.Max(0f, Finite(rect.Width));
        float height = Math.Max(0f, Finite(rect.Height));
        float x = Finite(rect.X);
        float y = Finite(rect.Y);
        float icon = Math.Max(0f, Math.Min(Math.Min(width, height - FlameBarHeight - FlameGap), FlameIconSize));
        // icon > 0 implies icon + gap + bar <= height; without an icon the bar alone is clamped to the rect.
        float gap = icon > 0f ? FlameGap : 0f;
        float barHeight = Math.Min(FlameBarHeight, height);
        float groupHeight = icon + gap + barHeight;
        float top = y + Math.Max(0f, UixPixel.CenterUnscaled(height, groupHeight));
        float barWidth = Math.Max(0f, width - 2 * FlameBarInset);
        var bar = new UixRect(x + UixPixel.CenterUnscaled(width, barWidth), top + icon + gap, barWidth, barHeight);
        return new UixFlameGaugeGeometry(x + width / 2f, top + icon / 2f, icon, bar);
    }

    /// <summary>
    /// Converts an unscaled rectangle relative to an element / dialog into render pixels: origin + rect × scale.
    /// A non-positive or non-finite scale counts as 1.
    /// </summary>
    public static UixRect ToRender(UixRect rect, float originX, float originY, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        return new UixRect(originX + rect.X * s, originY + rect.Y * s, rect.Width * s, rect.Height * s);
    }

    /// <summary>A single slot cell (one pitch square) at content position (x, y).</summary>
    private static UixRect Slot(float x, float y) => new(Padding + x, Padding + y, Pitch, Pitch);

    /// <summary>The progress arrow between the left slot and the output slot of the row starting at content y.</summary>
    private static UixRect ProgressBetween(float rowTop)
    {
        return new UixRect(Padding + ProgressLeft, Padding + rowTop + UixPixel.CenterUnscaled(SlotSize, ProgressHeight), ProgressRight - ProgressLeft,
            ProgressHeight);
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}

/// <summary>
/// Pure value logic of the machine gauges (quern / firepit progress, firepit fuel, barrel liquid level) and the
/// firepit output text rules, mirroring vanilla's formulas.
/// </summary>
public static class UixMachineGauges
{
    /// <summary>A change larger than this (fraction of the full gauge) snaps instead of animating (new item, refuel).</summary>
    public const float JumpThreshold = 0.25f;

    /// <summary>Animation time towards a new sample: vanilla redraws its gauges at most every 500 ms.</summary>
    public const float SmoothSeconds = 0.5f;

    /// <summary>Vanilla: more than this many output text lines shrink the firepit output text.</summary>
    public const int FirepitOutputTextMaxLines = 2;

    /// <summary>Vanilla: the shrunk firepit output text moves up by this share of the font height.</summary>
    public const double FirepitOutputTextLift = 0.65;

    /// <summary>
    /// value / max clamped to 0..1 (vanilla <c>grindTime / maxGrindTime</c>, <c>fuelBurnTime / maxFuelBurnTime</c>,
    /// <c>oreCookingTime / maxOreCookingTime</c>). A non-finite value or a non-positive / non-finite max gives 0.
    /// </summary>
    public static float Fraction(float value, float max)
    {
        if (!float.IsFinite(value) || !float.IsFinite(max) || max <= 0f)
        {
            return 0f;
        }
        return Math.Clamp(value / max, 0f, 1f);
    }

    /// <summary>
    /// Vanilla barrel capacity used by the liquid meter: the barrel's litres, raised to the liquid's
    /// <c>MaxStackSize</c> when the content has containable props (vanilla quirk, kept). Negative values count as 0.
    /// </summary>
    public static int LiquidCapacity(int barrelCapacityLitres, int? containableMaxStackSize)
    {
        int capacity = Math.Max(0, barrelCapacityLitres);
        return containableMaxStackSize is { } max ? Math.Max(capacity, max) : capacity;
    }

    /// <summary>
    /// Vanilla liquid level: stackSize / itemsPerLitre / capacity, clamped to 0..1. Non-positive or non-finite
    /// items-per-litre or capacity, or a non-positive stack, give 0; a quotient that overflows to +infinity (tiny
    /// positive items-per-litre) is full (1).
    /// </summary>
    public static float LiquidFraction(int stackSize, float itemsPerLitre, int capacityLitres)
    {
        if (stackSize <= 0 || capacityLitres <= 0 || !float.IsFinite(itemsPerLitre) || itemsPerLitre <= 0f)
        {
            return 0f;
        }
        float fraction = stackSize / itemsPerLitre / capacityLitres;
        if (float.IsPositiveInfinity(fraction))
        {
            return 1f;
        }
        return float.IsFinite(fraction) ? Math.Clamp(fraction, 0f, 1f) : 0f;
    }

    /// <summary>Top of the liquid inside a meter of <paramref name="height"/>: (1 − fraction) × height, fraction clamped.</summary>
    public static float FillTop(float fraction, float height)
    {
        float f = float.IsFinite(fraction) ? Math.Clamp(fraction, 0f, 1f) : 0f;
        float h = float.IsFinite(height) ? Math.Max(0f, height) : 0f;
        return (1f - f) * h;
    }

    /// <summary>Whether a gauge should snap from <paramref name="from"/> to <paramref name="to"/> (|Δ| &gt; threshold, or non-finite).</summary>
    public static bool IsJump(float from, float to, float threshold = JumpThreshold)
    {
        if (!float.IsFinite(from) || !float.IsFinite(to))
        {
            return true;
        }
        return Math.Abs(to - from) > threshold;
    }

    /// <summary>Vanilla: the firepit output text shrinks (and moves up) when it has more than two lines.</summary>
    public static bool FirepitOutputTextShrinks(int lines) => lines > FirepitOutputTextMaxLines;

    /// <summary>
    /// Vanilla vertical offset of the firepit output text: −fontHeight × 0.65 when it shrinks, else 0
    /// (<paramref name="fontHeightUnscaled"/> = font extents height / GUI scale; non-finite counts as 0).
    /// </summary>
    public static double FirepitOutputTextOffsetY(int lines, double fontHeightUnscaled)
    {
        if (!FirepitOutputTextShrinks(lines) || !double.IsFinite(fontHeightUnscaled))
        {
            return 0;
        }
        return -fontHeightUnscaled * FirepitOutputTextLift;
    }
}
