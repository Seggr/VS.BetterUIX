using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the BetterUIX command / conditional block editors (vanilla <c>GuiDialogBlockEntityCommand</c> /
/// <c>GuiDialogBlockEntityConditional</c>, composer <c>commandeditordialog</c>); dialog-relative, unscaled. The conditional editor adds the
/// syntax status well and the info icon; for the command editor those rects are empty.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Heading">"Commands" / "Condition (e.g. ...)".</param>
/// <param name="Field">The text area chrome (well).</param>
/// <param name="Editor">The clip the vanilla text area (key <c>commands</c>) scrolls in: the field minus the editor insets.</param>
/// <param name="Scrollbar">The scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="StatusHeading">"Condition syntax status" (conditional only).</param>
/// <param name="Status">The status well (conditional only).</param>
/// <param name="StatusIcon">The status icon inside the well (conditional only).</param>
/// <param name="StatusText">The parser status (vanilla dynamic text <c>result</c>; conditional only).</param>
/// <param name="Switch">The vanilla switch (<c>silentSwitch</c> / <c>latchingSwitch</c>).</param>
/// <param name="SwitchLabel">"Execute silently" / "Latching".</param>
/// <param name="Info">The latching help info icon (conditional only).</param>
/// <param name="Copy">"Copy to clipboard" (right of the switch row).</param>
/// <param name="Cancel">Cancel (footer left).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixCommandEditorGeometry(float Width, float Height, UixRect Heading, UixRect Field, UixRect Editor, UixRect Scrollbar,
    UixRect StatusHeading, UixRect Status, UixRect StatusIcon, UixRect StatusText, UixRect Switch, UixRect SwitchLabel, UixRect Info, UixRect Copy,
    UixRect Cancel, UixRect Save);

/// <summary>Geometry of the BetterUIX ticker block editor (vanilla <c>GuiDialogBlockEntityTicker</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Label">"Timer (ms)".</param>
/// <param name="Input">The interval (vanilla number input <c>automs</c>).</param>
/// <param name="Switch">The vanilla switch <c>onSwitch</c>.</param>
/// <param name="SwitchLabel">"Active" (right end of the row).</param>
/// <param name="Cancel">Cancel (footer left).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixTickerGeometry(float Width, float Height, UixRect Label, UixRect Input, UixRect Switch, UixRect SwitchLabel, UixRect Cancel,
    UixRect Save);

/// <summary>Geometry of the BetterUIX loot / block randomizer (vanilla <c>GuiDialogItemLootRandomizer</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Well">The well around the slot row.</param>
/// <param name="Grid">The 10 slots (vanilla key <c>slots</c>).</param>
/// <param name="Chances">One chance field under each slot (vanilla keys <c>chance1</c> .. <c>chance10</c>).</param>
/// <param name="Close">Close (footer left).</param>
/// <param name="Total">The total chance (vanilla dynamic text <c>totalchance</c>, footer centre).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixLootRandomizerGeometry(float Width, float Height, UixRect Well, UixRect Grid, UixRect[] Chances, UixRect Close, UixRect Total,
    UixRect Save);

/// <summary>Geometry of the BetterUIX item stack randomizer (vanilla <c>GuiDialogItemStackRandomizer</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Label">"Chance for any loot to appear:".</param>
/// <param name="Input">The chance (vanilla number input <c>chance</c>).</param>
/// <param name="Close">Close (footer left).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixStackRandomizerGeometry(float Width, float Height, UixRect Label, UixRect Input, UixRect Close, UixRect Save);

/// <summary>Geometry of the BetterUIX dungeon tile constraint dialog (vanilla <c>GuiDialogTiledDungeon</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="NameLabel">"Name".</param>
/// <param name="Name">The name input (vanilla text input <c>name</c>).</param>
/// <param name="TargetLabel">"Target".</param>
/// <param name="Target">The target input (vanilla text input <c>target</c>).</param>
/// <param name="Help">The explanation (muted, wraps).</param>
/// <param name="Close">Close (footer left).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixTiledDungeonGeometry(float Width, float Height, UixRect NameLabel, UixRect Name, UixRect TargetLabel, UixRect Target,
    UixRect Help, UixRect Close, UixRect Save);

/// <summary>Geometry of the BetterUIX macro editor (vanilla <c>GuiDialogMacroEditor</c>, composer <c>texteditordialog</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="GridWell">The well around the macro slots.</param>
/// <param name="Grid">The 8 x 2 macro slots (vanilla key <c>skillitemgrid</c>).</param>
/// <param name="NameLabel">"Name".</param>
/// <param name="Name">The macro name (vanilla text input <c>macroname</c>).</param>
/// <param name="HotkeyLabel">"Hotkey".</param>
/// <param name="HotkeyWell">The themed well of the hotkey field (style class <c>hotkey.well</c>).</param>
/// <param name="HotkeyText">The vanilla hotkey text (dynamic text <c>hotkey</c>) inside the well: its bounds take the whole well (vanilla's
/// capture starts on a press inside them), the text sits at this inner rect (the rest is padding).</param>
/// <param name="CommandsLabel">"Commands".</param>
/// <param name="Field">The commands text area chrome (well).</param>
/// <param name="Editor">The clip the vanilla text area (key <c>commands</c>) scrolls in.</param>
/// <param name="Scrollbar">The scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Delete">Delete (footer left).</param>
/// <param name="Save">Save (footer right).</param>
public readonly record struct UixMacroEditorGeometry(float Width, float Height, UixRect GridWell, UixRect Grid, UixRect NameLabel, UixRect Name,
    UixRect HotkeyLabel, UixRect HotkeyWell, UixRect HotkeyText, UixRect CommandsLabel, UixRect Field, UixRect Editor, UixRect Scrollbar, UixRect Delete,
    UixRect Save);

/// <summary>Geometry of the BetterUIX WorldEdit scroll tool mode picker (VSCreativeMod <c>WorldEditScrollToolMode</c>, no title bar); unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Heading">"WorldEdit Scroll tool mode".</param>
/// <param name="Grid">The mode slots (vanilla key <c>skillitemgrid-1</c>, one row).</param>
/// <param name="Name">The hovered mode's name (vanilla dynamic text <c>name</c>).</param>
public readonly record struct UixScrollToolModeGeometry(float Width, float Height, UixRect Heading, UixRect Grid, UixRect Name);

/// <summary>Geometry of the BetterUIX WorldEdit file confirmation (VSCreativeMod <c>GuiDialogConfirmAcceptFile</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Text">The question (wraps at the content width).</param>
/// <param name="Ignore">"Ignore all files" (footer left).</param>
/// <param name="AcceptNext">"Accept next 10 files" (footer right, before Accept).</param>
/// <param name="Accept">"Accept file" (footer right).</param>
public readonly record struct UixConfirmAcceptFileGeometry(float Width, float Height, UixRect Text, UixRect Ignore, UixRect AcceptNext, UixRect Accept);

/// <summary>The conditional block's syntax status (vanilla writes "Ok" or the parser error into the <c>result</c> text).</summary>
public enum UixConditionStatus
{
    /// <summary>No condition typed (empty text): neutral well, no icon.</summary>
    None,

    /// <summary>The condition parsed ("Ok"): success tone.</summary>
    Ok,

    /// <summary>A parser error message: danger tone.</summary>
    Error,
}

/// <summary>
/// Layout constants and formulas of the creative / admin tool dialogs (batch 7b, <c>ReplaceCreativeToolDialogs</c>; mirrored in the
/// playground's <c>CREATIVE_TOOLS</c> block). Every dialog sits on the compact shell (<see cref="UixDialogShellLayout"/>); vanilla content
/// widths are kept (command 700, conditional 600, ticker 400, tile constraint 500 with its 100 px label column).
/// </summary>
public static class UixCreativeToolDialogLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Ip = UixDialogShellLayout.InsetPadding;

    /// <summary>Command block content width (vanilla 700).</summary>
    public const float CommandContentWidth = 700f;

    /// <summary>Command block text area height (vanilla 200).</summary>
    public const float CommandAreaHeight = 200f;

    /// <summary>Conditional block content width (vanilla 600).</summary>
    public const float ConditionContentWidth = 600f;

    /// <summary>Conditional block text area height (vanilla 80).</summary>
    public const float ConditionAreaHeight = 80f;

    /// <summary>Gap between a heading line and the control under it.</summary>
    public const float HeadingGap = 6f;

    /// <summary>Gap between stacked sections.</summary>
    public const float SectionGap = UixGapRoles.CompactSection;

    /// <summary>Gap above the footer button row.</summary>
    public const float FooterGap = UixGapRoles.CompactFooter; // compact role (D18; user decision 2026-12-08)

    /// <summary>Gap between two footer buttons.</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Minimum footer button width.</summary>
    public const float MinButtonWidth = 100f;

    /// <summary>Gap between a text area and its scrollbar.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Scrollbar width.</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Vanilla switch size (<c>AddSwitch(..., 25)</c>).</summary>
    public const float SwitchSize = 25f;

    /// <summary>Gap between a switch and its label.</summary>
    public const float SwitchLabelGap = UixGapRoles.SwitchLabel; // 8 (D18, was 10)

    /// <summary>Height of the conditional block's syntax status well.</summary>
    public const float StatusHeight = 30f;

    /// <summary>Horizontal inset of the status icon / text inside the status well.</summary>
    public const float StatusInsetX = 8f;

    /// <summary>Status icon size.</summary>
    public const float StatusIconSize = 14f;

    /// <summary>Gap between the status icon and the status text.</summary>
    public const float StatusIconGap = 6f;

    /// <summary>Info icon size (the conditional block's latching help).</summary>
    public const float InfoIconSize = 16f;

    /// <summary>Gap between the switch label and the info icon.</summary>
    public const float InfoIconGap = 6f;

    /// <summary>Ticker content width (vanilla 400).</summary>
    public const float TickerContentWidth = 400f;

    /// <summary>Ticker interval field width.</summary>
    public const float TickerInputWidth = 130f;

    /// <summary>Gap between a row label and its control.</summary>
    public const float LabelColumnGap = 12f;

    /// <summary>Slot size (vanilla 48).</summary>
    public const float SlotSize = 48f;

    /// <summary>Slot pitch (slot + padding).</summary>
    public const float SlotPitch = 51f;

    /// <summary>Slot padding (vanilla 3).</summary>
    public const float SlotPadding = 3f;

    /// <summary>Loot randomizer slots (vanilla 10, one row).</summary>
    public const int LootSlotCount = 10;

    /// <summary>Gap between the slot well and the chance fields.</summary>
    public const float ChanceGap = 6f;

    /// <summary>Width of the total chance text in the footer (vanilla 150).</summary>
    public const float TotalWidth = 160f;

    /// <summary>Stack randomizer minimum content width.</summary>
    public const float StackContentWidth = 340f;

    /// <summary>Stack randomizer chance field width.</summary>
    public const float StackInputWidth = 110f;

    /// <summary>Tile constraint content width (vanilla 500).</summary>
    public const float TileContentWidth = 500f;

    /// <summary>Tile constraint label column (vanilla 100).</summary>
    public const float TileLabelWidth = 100f;

    /// <summary>Tile constraint input width (vanilla 350).</summary>
    public const float TileInputWidth = 350f;

    /// <summary>Macro slot columns (vanilla 8).</summary>
    public const int MacroColumns = 8;

    /// <summary>Macro slot rows (vanilla 2).</summary>
    public const int MacroRows = 2;

    /// <summary>Macro commands text area height (vanilla 100).</summary>
    public const float MacroAreaHeight = 120f;

    /// <summary>Horizontal padding of the hotkey text inside its well.</summary>
    public const float HotkeyPaddingX = 8f;

    /// <summary>Minimum scroll tool mode width in slots (vanilla 2).</summary>
    public const int ScrollToolMinSlots = 2;

    /// <summary>Gap between the scroll tool mode heading, slots and name.</summary>
    public const float ScrollToolGap = 6f;

    /// <summary>File confirmation text width (vanilla 500).</summary>
    public const float AcceptTextWidth = 500f;

    /// <summary>A footer button width: the measured auto width, at least <see cref="MinButtonWidth"/>, whole pixels.</summary>
    public static float ButtonWidth(double measured) => Math.Max(MinButtonWidth, double.IsFinite(measured) ? (float)Math.Ceiling(measured) : 0f);

    /// <summary>Pitch x count minus the trailing padding (0 for no slots).</summary>
    public static float GridExtent(int count) => count > 0 ? count * SlotPitch - SlotPadding : 0f;

    /// <summary>
    /// Command block (<paramref name="conditional"/> false: 700 wide, 200 high text area, "Execute silently") or conditional block (600 wide,
    /// 80 high text area, the syntax status well, "Latching" with the info icon): heading, the text area field (<paramref name="editorInsets"/>
    /// = the editor's insets inside the field) with its scrollbar, the switch row with Copy to clipboard at the right, Cancel | Save.
    /// </summary>
    public static UixCommandEditorGeometry CommandEditor(bool conditional, float labelHeight, float controlHeight, UixInsets editorInsets,
        float switchLabelWidth, float copyWidth, float cancelWidth, float saveWidth)
    {
        float lh = Size(labelHeight);
        float ch = Size(controlHeight);
        float lw = Size(switchLabelWidth);
        float cpw = Size(copyWidth);
        float cw0 = Size(cancelWidth);
        float sw0 = Size(saveWidth);
        float info = conditional ? InfoIconGap + InfoIconSize : 0f;
        float content = Math.Max(conditional ? ConditionContentWidth : CommandContentWidth,
            Math.Max(SwitchSize + SwitchLabelGap + lw + info + ButtonGap + cpw, cw0 + ButtonGap + sw0));
        float area = conditional ? ConditionAreaHeight : CommandAreaHeight;

        var heading = new UixRect(P, Top, content, lh);
        float y = heading.Bottom + HeadingGap;
        var field = new UixRect(P, y, content - ScrollbarGap - ScrollbarWidth, area);
        UixRect editor = Inset(field, editorInsets);
        var scrollbar = new UixRect(P + content - ScrollbarWidth, y, ScrollbarWidth, area);
        y = field.Bottom + SectionGap;

        UixRect statusHeading = default, status = default, statusIcon = default, statusText = default;
        if (conditional)
        {
            statusHeading = new UixRect(P, y, content, lh);
            y = statusHeading.Bottom + HeadingGap;
            status = new UixRect(P, y, content, StatusHeight);
            statusIcon = new UixRect(status.X + StatusInsetX, status.Y + UixPixel.CenterUnscaled(StatusHeight, StatusIconSize), StatusIconSize, StatusIconSize);
            float tx = statusIcon.Right + StatusIconGap;
            statusText = new UixRect(tx, status.Y + UixPixel.CenterUnscaled(StatusHeight, lh), Math.Max(0f, status.Right - StatusInsetX - tx), lh);
            y = status.Bottom + SectionGap;
        }

        float row = Math.Max(ch, Math.Max(SwitchSize, lh));
        var sw = new UixRect(P, y + UixPixel.CenterUnscaled(row, SwitchSize), SwitchSize, SwitchSize);
        var label = new UixRect(sw.Right + SwitchLabelGap, y + UixPixel.CenterUnscaled(row, lh), lw, lh);
        UixRect infoRect = conditional
            ? new UixRect(label.Right + InfoIconGap, y + UixPixel.CenterUnscaled(row, InfoIconSize), InfoIconSize, InfoIconSize)
            : default;
        var copy = new UixRect(P + content - cpw, y + UixPixel.CenterUnscaled(row, ch), cpw, ch);
        y += row + FooterGap;
        var cancel = new UixRect(P, y, cw0, ch);
        var save = new UixRect(P + content - sw0, y, sw0, ch);
        return new UixCommandEditorGeometry(content + 2f * P, y + ch + P, heading, field, editor, scrollbar, statusHeading, status, statusIcon, statusText,
            sw, label, infoRect, copy, cancel, save);
    }

    /// <summary>Ticker block: "Timer (ms)" + the interval field left, the switch + "Active" at the right end, Cancel | Save.</summary>
    public static UixTickerGeometry Ticker(float labelHeight, float controlHeight, float labelWidth, float switchLabelWidth, float cancelWidth, float saveWidth)
    {
        float lh = Size(labelHeight);
        float ch = Size(controlHeight);
        float lw = Size(labelWidth);
        float slw = Size(switchLabelWidth);
        float cw0 = Size(cancelWidth);
        float sw0 = Size(saveWidth);
        float content = Math.Max(TickerContentWidth,
            Math.Max(lw + LabelColumnGap + TickerInputWidth + SectionGap + SwitchSize + SwitchLabelGap + slw, cw0 + ButtonGap + sw0));
        float row = Math.Max(ch, Math.Max(SwitchSize, lh));
        float y = Top;
        var label = new UixRect(P, y + UixPixel.CenterUnscaled(row, lh), lw, lh);
        var input = new UixRect(label.Right + LabelColumnGap, y + UixPixel.CenterUnscaled(row, ch), TickerInputWidth, ch);
        var switchLabel = new UixRect(P + content - slw, y + UixPixel.CenterUnscaled(row, lh), slw, lh);
        var sw = new UixRect(switchLabel.X - SwitchLabelGap - SwitchSize, y + UixPixel.CenterUnscaled(row, SwitchSize), SwitchSize, SwitchSize);
        y += row + FooterGap;
        return new UixTickerGeometry(content + 2f * P, y + ch + P, label, input, sw, switchLabel, new UixRect(P, y, cw0, ch),
            new UixRect(P + content - sw0, y, sw0, ch));
    }

    /// <summary>
    /// Loot / block randomizer: the 10 slots in a well, a chance field (slot wide) under each slot, then Close | total chance (centred) |
    /// Save.
    /// </summary>
    public static UixLootRandomizerGeometry LootRandomizer(float controlHeight, float closeWidth, float saveWidth)
    {
        float ch = Size(controlHeight);
        float cw0 = Size(closeWidth);
        float sw0 = Size(saveWidth);
        float extent = GridExtent(LootSlotCount);
        float content = Math.Max(extent + 2f * Ip, cw0 + ButtonGap + TotalWidth + ButtonGap + sw0);
        var well = new UixRect(P, Top, extent + 2f * Ip, SlotSize + 2f * Ip);
        var grid = new UixRect(well.X + Ip, well.Y + Ip, extent, SlotSize);
        float y = well.Bottom + ChanceGap;
        var chances = new UixRect[LootSlotCount];
        for (int i = 0; i < LootSlotCount; i++)
        {
            chances[i] = new UixRect(grid.X + i * SlotPitch, y, SlotSize, ch);
        }
        y += ch + FooterGap;
        var total = new UixRect(P + UixPixel.RoundHalfUp((content - TotalWidth) * 0.5f), y, TotalWidth, ch);
        return new UixLootRandomizerGeometry(content + 2f * P, y + ch + P, well, grid, chances, new UixRect(P, y, cw0, ch), total,
            new UixRect(P + content - sw0, y, sw0, ch));
    }

    /// <summary>Item stack randomizer: the label and the chance field on one row, Close | Save.</summary>
    public static UixStackRandomizerGeometry StackRandomizer(float labelHeight, float controlHeight, float labelWidth, float closeWidth, float saveWidth)
    {
        float lh = Size(labelHeight);
        float ch = Size(controlHeight);
        float lw = Size(labelWidth);
        float cw0 = Size(closeWidth);
        float sw0 = Size(saveWidth);
        float content = Math.Max(StackContentWidth, Math.Max(lw + LabelColumnGap + StackInputWidth, cw0 + ButtonGap + sw0));
        float row = Math.Max(ch, lh);
        var label = new UixRect(P, Top + UixPixel.CenterUnscaled(row, lh), lw, lh);
        var input = new UixRect(label.Right + LabelColumnGap, Top + UixPixel.CenterUnscaled(row, ch), StackInputWidth, ch);
        float y = Top + row + FooterGap;
        return new UixStackRandomizerGeometry(content + 2f * P, y + ch + P, label, input, new UixRect(P, y, cw0, ch), new UixRect(P + content - sw0, y, sw0, ch));
    }

    /// <summary>
    /// Dungeon tile constraint: Name / Target rows (vanilla's 100 px label column, 350 wide inputs), the explanation
    /// (<paramref name="helpHeight"/> wrapped at the 500 content width), Close | Save.
    /// </summary>
    public static UixTiledDungeonGeometry TiledDungeon(float labelHeight, float controlHeight, float helpHeight, float closeWidth, float saveWidth)
    {
        float lh = Size(labelHeight);
        float ch = Size(controlHeight);
        float cw0 = Size(closeWidth);
        float sw0 = Size(saveWidth);
        float content = Math.Max(TileContentWidth, cw0 + ButtonGap + sw0);
        float row = Math.Max(ch, lh);
        float y = Top;
        var nameLabel = new UixRect(P, y + UixPixel.CenterUnscaled(row, lh), TileLabelWidth, lh);
        var name = new UixRect(P + TileLabelWidth, y + UixPixel.CenterUnscaled(row, ch), TileInputWidth, ch);
        y += row + SectionGap;
        var targetLabel = new UixRect(P, y + UixPixel.CenterUnscaled(row, lh), TileLabelWidth, lh);
        var target = new UixRect(P + TileLabelWidth, y + UixPixel.CenterUnscaled(row, ch), TileInputWidth, ch);
        y += row + SectionGap;
        var help = new UixRect(P, y, content, Size(helpHeight));
        y = help.Bottom + FooterGap;
        return new UixTiledDungeonGeometry(content + 2f * P, y + ch + P, nameLabel, name, targetLabel, target, help, new UixRect(P, y, cw0, ch),
            new UixRect(P + content - sw0, y, sw0, ch));
    }

    /// <summary>
    /// Macro editor: the 8 x 2 macro slots in a well, Name | Hotkey side by side (labels above; the hotkey is vanilla's dynamic text in a
    /// themed well, its text <paramref name="hotkeyTextHeight"/> high and vertically centred), the commands text area with its scrollbar,
    /// Delete | Save.
    /// </summary>
    public static UixMacroEditorGeometry MacroEditor(float labelHeight, float controlHeight, float hotkeyTextHeight, UixInsets editorInsets,
        float deleteWidth, float saveWidth)
    {
        float lh = Size(labelHeight);
        float ch = Size(controlHeight);
        float th = Math.Min(Size(hotkeyTextHeight), ch);
        float dw = Size(deleteWidth);
        float sw0 = Size(saveWidth);
        var well = new UixRect(P, Top, GridExtent(MacroColumns) + 2f * Ip, GridExtent(MacroRows) + 2f * Ip);
        var grid = new UixRect(well.X + Ip, well.Y + Ip, GridExtent(MacroColumns), GridExtent(MacroRows));
        float content = Math.Max(well.Width, dw + ButtonGap + sw0);
        float half = MathF.Floor((content - SectionGap) * 0.5f);
        float right = P + content - half;
        float y = well.Bottom + SectionGap;
        var nameLabel = new UixRect(P, y, half, lh);
        var hotkeyLabel = new UixRect(right, y, half, lh);
        y += lh + HeadingGap;
        var name = new UixRect(P, y, half, ch);
        var hotkeyWell = new UixRect(right, y, half, ch);
        var hotkeyText = new UixRect(right + HotkeyPaddingX, y + UixPixel.CenterUnscaled(ch, th), Math.Max(0f, half - 2f * HotkeyPaddingX), th);
        y += ch + SectionGap;
        var commandsLabel = new UixRect(P, y, content, lh);
        y += lh + HeadingGap;
        var field = new UixRect(P, y, content - ScrollbarGap - ScrollbarWidth, MacroAreaHeight);
        var scrollbar = new UixRect(P + content - ScrollbarWidth, y, ScrollbarWidth, MacroAreaHeight);
        y = field.Bottom + FooterGap;
        return new UixMacroEditorGeometry(content + 2f * P, y + ch + P, well, grid, nameLabel, name, hotkeyLabel, hotkeyWell, hotkeyText, commandsLabel,
            field, Inset(field, editorInsets), scrollbar, new UixRect(P, y, dw, ch), new UixRect(P + content - sw0, y, sw0, ch));
    }

    /// <summary>
    /// WorldEdit scroll tool mode (no title bar): the heading, one row of <paramref name="modeCount"/> mode slots, the hovered mode's name.
    /// The width fits the heading, the widest name and at least <see cref="ScrollToolMinSlots"/> slots; a row narrower than that is
    /// centred (<see cref="UixSelectorDialogLayout.RowOffset"/>, STYLE-GUIDE §7.6) and the name is drawn centred under it.
    /// </summary>
    public static UixScrollToolModeGeometry ScrollToolMode(int modeCount, float headingWidth, float headingHeight, float maxNameWidth, float nameHeight)
    {
        int count = Math.Max(0, modeCount);
        float gridWidth = count * SlotPitch;
        float content = Math.Max(Math.Max(ScrollToolMinSlots * SlotPitch, gridWidth), Math.Max(Size(headingWidth), Size(maxNameWidth)));
        var heading = new UixRect(P, P, content, Size(headingHeight));
        var grid = new UixRect(P + UixSelectorDialogLayout.RowOffset(content, gridWidth, SlotPadding), heading.Bottom + ScrollToolGap, gridWidth,
            count > 0 ? SlotPitch : 0f);
        var name = new UixRect(P, grid.Bottom + ScrollToolGap, content, Size(nameHeight));
        return new UixScrollToolModeGeometry(content + 2f * P, name.Bottom + P, heading, grid, name);
    }

    /// <summary>WorldEdit file confirmation: the question (<paramref name="textHeight"/> at the content width), Ignore all files | Accept next 10 files + Accept file.</summary>
    public static UixConfirmAcceptFileGeometry ConfirmAcceptFile(float textHeight, float controlHeight, float ignoreWidth, float acceptNextWidth, float acceptWidth)
    {
        float ch = Size(controlHeight);
        float iw = Size(ignoreWidth);
        float nw = Size(acceptNextWidth);
        float aw = Size(acceptWidth);
        float content = Math.Max(AcceptTextWidth, iw + ButtonGap + nw + ButtonGap + aw);
        var text = new UixRect(P, Top, content, Size(textHeight));
        float y = text.Bottom + FooterGap;
        var accept = new UixRect(P + content - aw, y, aw, ch);
        var next = new UixRect(accept.X - ButtonGap - nw, y, nw, ch);
        return new UixConfirmAcceptFileGeometry(content + 2f * P, y + ch + P, text, new UixRect(P, y, iw, ch), next, accept);
    }

    /// <summary>The conditional block's status from vanilla's <c>result</c> text: empty = none, "Ok" = ok, anything else = a parser error.</summary>
    public static UixConditionStatus StatusOf(string? resultText)
    {
        string text = resultText?.Trim() ?? "";
        if (text.Length == 0)
        {
            return UixConditionStatus.None;
        }
        return string.Equals(text, "Ok", StringComparison.Ordinal) ? UixConditionStatus.Ok : UixConditionStatus.Error;
    }

    /// <summary>
    /// The scrolled content height of a commands text area: <paramref name="lineCount"/> lines of <paramref name="lineHeight"/> (unscaled),
    /// never less than the <paramref name="visibleHeight"/> (no scrolling while the text fits). Non-finite / negative inputs count as 0.
    /// </summary>
    public static float TextAreaContentHeight(int lineCount, float lineHeight, float visibleHeight)
        => Math.Max(Size(visibleHeight), Math.Max(0, lineCount) * Size(lineHeight));

    /// <summary>
    /// Whether two RGBA colours (vanilla <c>double[]</c> colours, e.g. <c>GuiStyle.ErrorTextColor</c>) are equal within
    /// <paramref name="tolerance"/> per channel; null or a length other than 4 never matches.
    /// </summary>
    public static bool SameColor(double[]? a, double[]? b, double tolerance = 0.002)
    {
        if (a is null || b is null || a.Length != 4 || b.Length != 4)
        {
            return false;
        }
        for (int i = 0; i < 4; i++)
        {
            if (!(Math.Abs(a[i] - b[i]) <= tolerance))
            {
                return false;
            }
        }
        return true;
    }

    private static UixRect Inset(UixRect rect, UixInsets insets)
        => new(rect.X + insets.Left, rect.Y + insets.Top, Math.Max(0f, rect.Width - insets.Left - insets.Right),
            Math.Max(0f, rect.Height - insets.Top - insets.Bottom));

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
