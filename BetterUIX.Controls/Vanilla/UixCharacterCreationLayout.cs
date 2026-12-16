using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>How a skin part is picked: colour swatches (vanilla <c>ColorListPicker</c>) or an arrow picker (vanilla dropdown).</summary>
public enum UixSkinPartControl
{
    /// <summary>A <see cref="UixChoiceGrid"/> of colour swatches (texture parts without <c>useDropDown</c>).</summary>
    Swatches,

    /// <summary>A select between previous / next arrow buttons (every other part).</summary>
    Picker,
}

/// <summary>One shown skin part, in vanilla's order.</summary>
/// <param name="Control">Swatches or arrow picker.</param>
/// <param name="Count">Number of variants (swatch cells; ignored for pickers).</param>
/// <param name="ColumnBreak">Vanilla <c>colbreak</c>: the parts after this one start the next column.</param>
public readonly record struct UixSkinPartRow(UixSkinPartControl Control, int Count, bool ColumnBreak);

/// <summary>Where one skin part goes (dialog-relative, unscaled).</summary>
/// <param name="Column">Column index (0 = left of the preview).</param>
/// <param name="Label">The part name row (the barber's cost badge sits at its right end).</param>
/// <param name="Control">Swatches: the grid (ring room above / below excluded). Picker: the whole arrow picker row
/// (<see cref="UixCharacterCreationLayout.PickerParts"/> splits it).</param>
public readonly record struct UixSkinPartSlot(int Column, UixRect Label, UixRect Control);

/// <summary>
/// The BetterUIX character creation window (vanilla <c>GuiDialogCreateCharacter</c>, composer <c>createcharacter</c>): both tabs
/// share one frame so switching does not jump. Dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Dialog width (757 like vanilla for up to two part columns).</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Tabs">The tab strip inside the window (zero height when class selection is not allowed).</param>
/// <param name="PaneTop">Dialog-relative y of the tab pane.</param>
/// <param name="PaneHeight">Height of the tab pane (button row included).</param>
/// <param name="Preview">Skin tab: the player model well (vanilla <c>insetSlotBounds</c>, 265 wide: vanilla's model offsets).</param>
/// <param name="ShowDressed">Skin tab: the Show dressed switch, centred under the preview.</param>
/// <param name="Randomize">Skin tab: Randomize (left of the button row).</param>
/// <param name="LastSelection">Skin tab: Last selection (beside Randomize).</param>
/// <param name="ConfirmSkin">Skin tab: Confirm Skin (right).</param>
/// <param name="Parts">Skin tab: one slot per <see cref="UixSkinPartRow"/>.</param>
/// <param name="ClassPreview">Class tab: the dressed model well (vanilla <c>insetSlotBounds</c>, 190 wide).</param>
/// <param name="ClassPrev">Class tab: previous class arrow.</param>
/// <param name="ClassName">Class tab: the class name well (vanilla key <c>className</c> inside).</param>
/// <param name="ClassNext">Class tab: next class arrow.</param>
/// <param name="ClassCounter">Class tab: "n / count" after the arrows.</param>
/// <param name="ClassDescription">Class tab: description and traits (vanilla key <c>characterDesc</c>).</param>
/// <param name="ConfirmClass">Class tab: Confirm Class (right).</param>
public sealed record UixCharacterCreationGeometry(
    float Width,
    float Height,
    UixRect Tabs,
    float PaneTop,
    float PaneHeight,
    UixRect Preview,
    UixRect ShowDressed,
    UixRect Randomize,
    UixRect LastSelection,
    UixRect ConfirmSkin,
    IReadOnlyList<UixSkinPartSlot> Parts,
    UixRect ClassPreview,
    UixRect ClassPrev,
    UixRect ClassName,
    UixRect ClassNext,
    UixRect ClassCounter,
    UixRect ClassDescription,
    UixRect ConfirmClass);

/// <summary>
/// The compact BetterUIX barber (vanilla <c>GuiDialogHairStyling</c>, composer <c>createcharacter</c>): one part column, the
/// cost line under it, the preview right of it. Dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Parts">One slot per <see cref="UixSkinPartRow"/> (all in column 0; vanilla column breaks are ignored).</param>
/// <param name="CostLine">The total cost (vanilla key <c>costline</c>, rich text).</param>
/// <param name="CostNote">The muted note under the cost line.</param>
/// <param name="Preview">The player model well (vanilla <c>insetSlotBounds</c>, 265 wide).</param>
/// <param name="ShowDressed">The Show dressed switch, centred under the preview.</param>
/// <param name="Cancel">Cancel (left of the button row).</param>
/// <param name="Confirm">Confirm Skin (right; pays).</param>
public sealed record UixBarberGeometry(
    float Width,
    float Height,
    IReadOnlyList<UixSkinPartSlot> Parts,
    UixRect CostLine,
    UixRect CostNote,
    UixRect Preview,
    UixRect ShowDressed,
    UixRect Cancel,
    UixRect Confirm);

/// <summary>
/// The character creation / barber controls' widths measured at the drawn font (the player's UI font weight included; 0 = not
/// measured): the buttons' <c>UixButton.MeasureWidth</c>, the Show dressed switch's <c>UixToggle.Measure</c>. The layout's design
/// widths are minimums grown to these (<see cref="UixRowFit"/>).
/// </summary>
public readonly record struct UixCharacterCreationLabelWidths(float Randomize = 0f, float LastSelection = 0f, float ConfirmSkin = 0f,
    float ConfirmClass = 0f, float Cancel = 0f, float ShowDressed = 0f);

/// <summary>
/// Pure geometry and helpers of the BetterUIX character creation window and barber (batch 6b, approved mockup playground
/// <c>batch6-large.js</c>). Parts stack down columns (label, then swatches or an arrow picker); vanilla's <c>colbreak</c> starts the
/// column right of the preview. The window grows when a column does not fit (mods adding parts or colours) instead of
/// overflowing. The previews keep vanilla's <c>insetSlotBounds</c> widths because vanilla renders the player model at fixed
/// offsets from them. Theme-dependent sizes (control height, label line, tab strip, note) are parameters; NaN, infinite or
/// negative sizes count as 0. Unscaled GUI units relative to the dialog's top-left corner.
/// </summary>
public static class UixCharacterCreationLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;

    /// <summary>Width of a part column.</summary>
    public const float ColumnWidth = 220f;

    /// <summary>Gap between a part column and the preview (and between extra columns).</summary>
    public const float ColumnGap = 16f;

    /// <summary>Skin tab / barber preview width (vanilla skin-tab <c>insetSlotBounds</c> width: the model offsets assume it).</summary>
    public const float PreviewWidth = 265f;

    /// <summary>Class tab preview width (vanilla class-tab <c>insetSlotBounds</c> width).</summary>
    public const float ClassPreviewWidth = 190f;

    /// <summary>Gap between the tab strip and the pane.</summary>
    public const float PaneGap = 10f;

    /// <summary>Smallest tab pane height (button row included).</summary>
    public const float MinPaneHeight = 512f;

    /// <summary>Gap between a part label and its control.</summary>
    public const float LabelGap = 2f;

    /// <summary>Swatch cell edge.</summary>
    public const float SwatchCell = 20f;

    /// <summary>Gap between swatch cells.</summary>
    public const float SwatchGap = 4f;

    /// <summary>Room above and below a swatch grid for the selection ring.</summary>
    public const float SwatchPadding = 4f;

    /// <summary>Gap after a swatch part.</summary>
    public const float SwatchRowGap = 8f;

    /// <summary>Gap after a picker part.</summary>
    public const float PickerRowGap = 10f;

    /// <summary>Gap between the picker's arrow buttons and its select.</summary>
    public const float PickerArrowGap = 4f;

    /// <summary>Gap between the content above and the button row.</summary>
    public const float ButtonRowGap = 12f;

    /// <summary>Show dressed switch width.</summary>
    public const float ToggleWidth = 150f;

    /// <summary>Show dressed switch height.</summary>
    public const float ToggleHeight = 32f;

    /// <summary>Gap between the preview and the Show dressed switch.</summary>
    public const float ToggleGap = 8f;

    /// <summary>Randomize button width.</summary>
    public const float RandomizeWidth = 120f;

    /// <summary>Last selection button width.</summary>
    public const float LastSelectionWidth = 140f;

    /// <summary>Gap between buttons in a row.</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Confirm Skin / Confirm Class button width.</summary>
    public const float ConfirmWidth = 140f;

    /// <summary>Barber Cancel button width.</summary>
    public const float CancelWidth = 110f;

    /// <summary>Class name well width (vanilla 200).</summary>
    public const float ClassNameWidth = 200f;

    /// <summary>Gap between a class arrow and the class name well.</summary>
    public const float ArrowGap = 8f;

    /// <summary>Gap between the next-class arrow and the class counter.</summary>
    public const float CounterGap = 12f;

    /// <summary>Gap between the class row and the description.</summary>
    public const float DescriptionGap = 16f;

    /// <summary>Smallest barber body height (above the button row).</summary>
    public const float BarberMinBodyHeight = 400f;

    /// <summary>Gap between the barber's last part and the cost line.</summary>
    public const float CostGap = 16f;

    /// <summary>Gap between the cost line and its note.</summary>
    public const float NoteGap = 2f;

    /// <summary>
    /// The character creation window. <paramref name="tabStripHeight"/> 0 = no tabs (class selection not allowed): the pane starts at
    /// the content top. <paramref name="labels"/>: measured control widths (default: none, the design widths).
    /// </summary>
    public static UixCharacterCreationGeometry Create(IReadOnlyList<UixSkinPartRow> parts, float controlHeight, float labelHeight,
        float tabStripHeight, UixCharacterCreationLabelWidths labels = default)
    {
        ArgumentNullException.ThrowIfNull(parts);
        float ch = Size(controlHeight);
        float tabs = Size(tabStripHeight);
        float paneTop = tabs > 0f ? Top + tabs + PaneGap : Top;
        float previewX = P + ColumnWidth + ColumnGap;
        float right1 = previewX + PreviewWidth + ColumnGap;

        var columns = new List<int>(parts.Count);
        int column = 0;
        foreach (UixSkinPartRow row in parts)
        {
            columns.Add(column);
            if (row.ColumnBreak)
            {
                column++;
            }
        }
        int used = 1;
        foreach (int c in columns)
        {
            used = Math.Max(used, c + 1);
        }
        float ColumnX(int c) => c == 0 ? P : right1 + (c - 1) * (ColumnWidth + ColumnGap);

        UixSkinPartSlot[] slots = StackColumns(parts, columns, ColumnX, paneTop, ch, Size(labelHeight), out float tallest);
        float contentWidth = ColumnWidth + ColumnGap + PreviewWidth + Math.Max(1, used - 1) * (ColumnGap + ColumnWidth);
        float contentRight = P + contentWidth;
        float paneHeight = Math.Max(MinPaneHeight, tallest + ButtonRowGap + ch);
        float by = paneTop + paneHeight - ch;

        float previewH = Math.Max(0f, paneHeight - ch - ButtonRowGap - ToggleHeight - ToggleGap);
        var preview = new UixRect(previewX, paneTop, PreviewWidth, previewH);

        float classX = P + ClassPreviewWidth + ColumnGap;
        float nameX = classX + ch + ArrowGap;
        float nextX = nameX + ClassNameWidth + ArrowGap;
        float counterX = nextX + ch + CounterGap;
        float descY = paneTop + ch + DescriptionGap;
        UixRect[] skinRow = UixRowFit.Row(new[] { RandomizeWidth, LastSelectionWidth, ConfirmWidth },
            new[] { labels.Randomize, labels.LastSelection, labels.ConfirmSkin }, 2, 1, P, by, contentWidth, ch, ButtonGap);
        UixRect confirmClass = UixRowFit.Row(new[] { ConfirmWidth }, new[] { labels.ConfirmClass }, 0, 1, P, by, contentWidth, ch, ButtonGap)[0];
        return new UixCharacterCreationGeometry(
            Width: contentRight + P,
            Height: paneTop + paneHeight + P,
            Tabs: new UixRect(P, Top, contentWidth, tabs),
            PaneTop: paneTop,
            PaneHeight: paneHeight,
            Preview: preview,
            ShowDressed: ShowDressedRect(previewX, preview.Bottom, labels.ShowDressed),
            Randomize: skinRow[0],
            LastSelection: skinRow[1],
            ConfirmSkin: skinRow[2],
            Parts: slots,
            ClassPreview: new UixRect(P, paneTop, ClassPreviewWidth, Math.Max(0f, paneHeight - ch - ButtonRowGap)),
            ClassPrev: new UixRect(classX, paneTop, ch, ch),
            ClassName: new UixRect(nameX, paneTop, ClassNameWidth, ch),
            ClassNext: new UixRect(nextX, paneTop, ch, ch),
            ClassCounter: new UixRect(counterX, paneTop, Math.Max(0f, contentRight - counterX), ch),
            ClassDescription: new UixRect(classX, descY, Math.Max(0f, contentRight - classX), Math.Max(0f, by - ButtonRowGap - descY)),
            ConfirmClass: confirmClass);
    }

    /// <summary>
    /// The Show dressed switch under a preview at <paramref name="previewX"/>: its design width grown to the measured
    /// <paramref name="required"/> (0 = not measured), at most the preview's width, centred under it.
    /// </summary>
    public static UixRect ShowDressedRect(float previewX, float previewBottom, float required)
    {
        float w = Math.Min(UixRowFit.Grow(ToggleWidth, required), PreviewWidth);
        return new UixRect(previewX + UixPixel.CenterUnscaled(PreviewWidth, w), previewBottom + ToggleGap, w, ToggleHeight);
    }

    /// <summary>
    /// The compact barber: one part column (vanilla column breaks ignored), the cost line and its note, the preview.
    /// <paramref name="labels"/>: measured control widths (Cancel, ConfirmSkin = Confirm, ShowDressed; default: the design widths).
    /// </summary>
    public static UixBarberGeometry Barber(IReadOnlyList<UixSkinPartRow> parts, float controlHeight, float labelHeight, float noteHeight,
        UixCharacterCreationLabelWidths labels = default)
    {
        ArgumentNullException.ThrowIfNull(parts);
        float ch = Size(controlHeight);
        float lh = Size(labelHeight);
        var columns = new int[parts.Count];
        UixSkinPartSlot[] slots = StackColumns(parts, columns, _ => P, Top, ch, lh, out float tallest);
        float costY = Top + tallest + (parts.Count > 0 ? CostGap : 0f);
        var cost = new UixRect(P, costY, ColumnWidth, lh);
        var note = new UixRect(P, cost.Bottom + NoteGap, ColumnWidth, Size(noteHeight));
        float body = Math.Max(BarberMinBodyHeight, note.Bottom - Top + ButtonRowGap);
        float by = Top + body;
        float previewX = P + ColumnWidth + ColumnGap;
        float contentRight = previewX + PreviewWidth;
        var preview = new UixRect(previewX, Top, PreviewWidth, Math.Max(0f, body - ButtonRowGap - ToggleHeight - ToggleGap));
        UixRect[] row = UixRowFit.Row(new[] { CancelWidth, ConfirmWidth }, new[] { labels.Cancel, labels.ConfirmSkin }, 1, 1, P, by, contentRight - P, ch,
            ButtonGap);
        return new UixBarberGeometry(
            Width: contentRight + P,
            Height: by + ch + P,
            Parts: slots,
            CostLine: cost,
            CostNote: note,
            Preview: preview,
            ShowDressed: ShowDressedRect(previewX, preview.Bottom, labels.ShowDressed),
            Cancel: row[0],
            Confirm: row[1]);
    }

    /// <summary>Unscaled height of a swatch grid of <paramref name="count"/> cells in a part column (ring room excluded).</summary>
    public static float SwatchHeight(int count) => UixChoiceGrid.MeasureHeight(ColumnWidth, Math.Max(0, count), SwatchCell, SwatchGap);

    /// <summary>Height a part takes in its column (label, gap, control; ring room included for swatches; no trailing gap).</summary>
    public static float PartHeight(UixSkinPartRow row, float controlHeight, float labelHeight)
        => Size(labelHeight) + LabelGap + (row.Control == UixSkinPartControl.Swatches
            ? 2f * SwatchPadding + SwatchHeight(row.Count)
            : Size(controlHeight));

    /// <summary>Gap after a part when another part follows in its column.</summary>
    public static float RowGap(UixSkinPartRow row) => row.Control == UixSkinPartControl.Swatches ? SwatchRowGap : PickerRowGap;

    /// <summary>Splits an arrow picker row into the previous button, the select and the next button (square buttons of the control height).</summary>
    public static (UixRect Prev, UixRect Select, UixRect Next) PickerParts(UixRect control, float controlHeight)
    {
        float ch = Math.Min(Size(controlHeight), Math.Max(0f, MathF.Floor((control.Width - 2f * PickerArrowGap) * 0.5f)));
        return (
            new UixRect(control.X, control.Y, ch, ch),
            new UixRect(control.X + ch + PickerArrowGap, control.Y, Math.Max(0f, control.Width - 2f * (ch + PickerArrowGap)), ch),
            new UixRect(control.Right - ch, control.Y, ch, ch));
    }

    /// <summary>
    /// The arrow picker's next index: <paramref name="index"/> moved by <paramref name="delta"/>, wrapping around <paramref name="count"/>.
    /// No selection (negative) steps to the first (forward) or last (backward) entry; an empty list gives -1.
    /// </summary>
    public static int Step(int index, int delta, int count)
    {
        if (count <= 0)
        {
            return -1;
        }
        if (index < 0 || index >= count)
        {
            return delta >= 0 ? 0 : count - 1;
        }
        int next = (int)(((long)index + delta) % count);
        return next < 0 ? next + count : next;
    }

    /// <summary>
    /// What the barber charges for one part (vanilla <c>GuiDialogHairStyling.getCost</c>): its <paramref name="price"/> when the
    /// applied variant differs from the one the player came in with, else 0 (ordinal comparison; null equals null).
    /// </summary>
    public static int PartCost(string? original, string? current, int price) => string.Equals(original, current, StringComparison.Ordinal) ? 0 : price;

    /// <summary>"n / count" of the class counter (1-based); an index outside the list or an empty list gives "".</summary>
    public static string ClassCounter(int index, int count) => count <= 0 || index < 0 || index >= count ? "" : $"{index + 1} / {count}";

    private static UixSkinPartSlot[] StackColumns(IReadOnlyList<UixSkinPartRow> parts, IReadOnlyList<int> columns, Func<int, float> columnX,
        float top, float ch, float lh, out float tallest)
    {
        var slots = new UixSkinPartSlot[parts.Count];
        var next = new Dictionary<int, float>();
        tallest = 0f;
        for (int i = 0; i < parts.Count; i++)
        {
            UixSkinPartRow row = parts[i];
            int c = columns[i];
            float y = next.TryGetValue(c, out float at) ? at : top;
            float x = columnX(c);
            var label = new UixRect(x, y, ColumnWidth, lh);
            float controlY = label.Bottom + LabelGap;
            UixRect control = row.Control == UixSkinPartControl.Swatches
                ? new UixRect(x, controlY + SwatchPadding, ColumnWidth, SwatchHeight(row.Count))
                : new UixRect(x, controlY, ColumnWidth, ch);
            slots[i] = new UixSkinPartSlot(c, label, control);
            float bottom = y + PartHeight(row, ch, lh);
            tallest = Math.Max(tallest, bottom - top);
            next[c] = bottom + RowGap(row);
        }
        return slots;
    }

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
