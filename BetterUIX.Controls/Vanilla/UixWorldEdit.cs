using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

// Main menu round 2, decision 12 (FEAT-0061 follow-up): the Worlds window's sub-screens - vanilla's Modify World
// (GuiScreenSingleplayerModify), Customize Playstyle (GuiScreenWorldCustomize) and Create New World (GuiScreenSingleplayerNewWorld)
// drawn inside the Worlds window shell (config key UixVanillaUiConfig.ReplaceMainMenuWorldEdit). Pure, unit-testable geometry and the
// vanilla rules the mod's world edit views need. The playground mirrors every const class below in a flat block of
// playground/js/mainmenu-worldedit-consts.js (WORLDEDIT_LAYOUT, WORLDEDIT_BUTTONS, WORLD_HEIGHT; WORLDEDIT_STYLE mirrors
// UixWorldEditStyles) and ports the methods (worldEditShellLayout, customizeLayout, ...). All sizes are unscaled GUI units.

/// <summary>
/// The shell of a world edit screen (window coordinates): the Worlds shell with its tab strip slot used as a header row (back
/// button, screen title, right-aligned context), the content between the header and the footer, and the footer row.
/// </summary>
public readonly record struct UixWorldEditShell(UixRect TitleBar, UixRect Header, UixRect Back, UixRect Title, UixRect Context, UixRect Content,
    UixRect Footer);

/// <summary>Customize Playstyle: search + page list left, the optional note banner and the rows right, and the row columns.</summary>
public readonly record struct UixCustomizeGeometry(UixRect Search, UixRect Nav, UixRect Note, UixRect Rows, float ControlWidth, float TextWidth);

/// <summary>Create New World's playstyle cards in well coordinates: the column count, one rect per card, the content height.</summary>
public sealed record UixPlaystyleGrid(int Columns, UixRect[] Cards, float Height);

/// <summary>One row of a world edit list: a section header or a settings row with its text and control heights (unscaled).</summary>
public readonly record struct UixWorldEditRowItem(bool Header, float TextHeight, float ControlHeight)
{
    public static UixWorldEditRowItem Section() => new(true, 0f, 0f);

    public static UixWorldEditRowItem Row(float textHeight, float controlHeight) => new(false, textHeight, controlHeight);
}

/// <summary>
/// The laid out rows (list coordinates, the list's width minus nothing: callers pass the width without the scroll gutter):
/// <paramref name="Rows"/> = the whole row (hover fill), <paramref name="Texts"/> = the label / description block,
/// <paramref name="Controls"/> = the control (right column, vertically centred); <paramref name="Height"/> = content height.
/// </summary>
public sealed record UixWorldEditRows(UixRect[] Rows, UixRect[] Texts, UixRect[] Controls, float Height);

/// <summary>Geometry of the world edit screens (playground <c>WORLDEDIT_LAYOUT</c>).</summary>
public static class UixWorldEditLayout
{
    /// <summary>Header row in the slot of the Singleplayer | Multiplayer tabs (same height, same hairline).</summary>
    public const float HeaderHeight = 34f;

    public const float BackButtonWidth = 140f;
    public const float HeaderGap = 12f;
    public const float ContextMaxWidth = 260f;

    /// <summary>Section headers and settings rows: the in-game settings window values.</summary>
    public const float SectionHeaderHeight = 26f;

    public const float SectionGap = 14f;
    public const float RowPaddingY = 7f;
    public const float RowGap = 2f;
    public const float LabelGap = 16f;

    /// <summary>Form rows (label | field) of Modify / New World: the Worlds modal's form values.</summary>
    public const float FormLabelWidth = 150f;

    public const float FieldHeight = 34f;
    public const float FieldMaxWidth = 440f;
    public const float IconButtonSize = 34f;

    /// <summary>Read-only facts of Modify World: 2 columns when both get <see cref="FactsColumnMinWidth"/>, else 1.</summary>
    public const float FactsColumnMinWidth = 250f;

    public const float FactsRowHeight = 28f;
    public const float FactsPadding = 10f;

    /// <summary>Customize: page list (search on top) left of the rows, sized to the window.</summary>
    public const float NavMinWidth = 150f;

    public const float NavMaxWidth = 184f;
    public const float NavRatio = 0.26f;
    public const float ColumnGap = 14f;
    public const float SearchHeight = 34f;
    public const float NavGap = 8f;
    public const float ControlMinWidth = 190f;
    public const float ControlMaxWidth = 272f;
    public const float ControlRatio = 0.48f;
    public const float ControlHeight = 32f;
    public const float NoteHeight = 40f;
    public const float NoteGap = 10f;

    /// <summary>Create New World: playstyle cards.</summary>
    public const float CardMinWidth = 250f;

    public const float CardHeight = 88f;
    public const float CardGap = 8f;
    public const float CardPadding = 10f;
    public const float CardIconSize = 36f;
    public const float ScrollGutter = 12f;

    /// <summary>Vertical padding of a form row (label | field): 34 high fields give 42 high rows.</summary>
    public const float FormRowPaddingY = 4f;

    /// <summary>Horizontal inset of form rows and section headers (the settings rows' hover fill reaches it).</summary>
    public const float FormPaddingX = 6f;

    /// <summary>Height of a form row's hint line (file name hint / warning, seed hint).</summary>
    public const float HintHeight = 16f;

    /// <summary>Label column of the facts well.</summary>
    public const float FactsLabelWidth = 118f;

    /// <summary>
    /// Create New World's "Select A Playstyle" row: vanilla's 30 high label 3 above the playstyle well. BetterMods positions its
    /// Save / Delete playstyle buttons on exactly that row (well top - 33), so the label row keeps vanilla's geometry.
    /// </summary>
    public const float PlaystyleLabelHeight = 30f;

    public const float PlaystyleLabelGap = 3f;

    /// <summary>Lock glyph of a locked row / the header context (edge length), centred this far right of where its lead starts.</summary>
    public const float LockGlyphSize = 12f;

    public const float LockGlyphCenterX = 6f;

    /// <summary>Lead a locked row's label (and the header context's reserved width) keeps for the lock glyph.</summary>
    public const float LockLead = 18f;

    /// <summary>Step the header's context lock is drawn left of the context text (2 less than the reserved <see cref="LockLead"/>).</summary>
    public const float ContextLockLead = 16f;

    /// <summary>A locked row's lock glyph centres on a line at least this tall (an empty or short label).</summary>
    public const float LockMinLineHeight = 14f;

    /// <summary>Text element: gap between the text and its aside, and the margin the aside keeps from the right end.</summary>
    public const float AsideGap = 10f;

    public const float AsideEndMargin = 2f;

    /// <summary>Text element: a bottom-aligned text sits this far above the rect's bottom.</summary>
    public const float TextBottomInset = 4f;

    /// <summary>Facts well: gap between the columns.</summary>
    public const float FactsColumnGap = 20f;

    /// <summary>Facts well: room kept between a fact's label and its value (the label fits <see cref="FactsLabelWidth"/> minus this).</summary>
    public const float FactsLabelGap = 8f;

    /// <summary>Facts well: gap between a value and its copy button.</summary>
    public const float FactsCopyGap = 6f;

    /// <summary>Facts well: a value's leading glyph (edge length) and the column it takes.</summary>
    public const float FactsGlyphSize = 14f;

    public const float FactsGlyphWidth = 20f;

    /// <summary>Playstyle card: gap between the icon well and the text, the text's minimum width, the glyph size in the icon well.</summary>
    public const float CardTextGap = 12f;

    public const float CardMinTextWidth = 10f;

    public const float CardGlyphSize = 18f;

    /// <summary>Playstyle card: gap between the title line and the description (CSS <c>.uix-we-card__text { gap: 4px }</c>).</summary>
    public const float CardTitleGap = 4f;

    /// <summary>Playstyle card: the description is clipped this far above the card's bottom edge.</summary>
    public const float CardDescriptionBottomInset = 6f;

    /// <summary>Modify World: gap below the notice alert (backup / rename result).</summary>
    public const float NoticeGap = 8f;

    /// <summary>Modify World: the maintenance rows' control column is at most the row action button width plus this.</summary>
    public const float RowActionColumnExtra = 30f;

    /// <summary>Modify World of a corrupt save: the centred icon / title / body stack.</summary>
    public const float CorruptTextMaxWidth = 420f;

    public const float CorruptSideMargin = 20f;

    public const float CorruptMinTop = 10f;

    /// <summary>The stack starts this far above the content's vertical centre.</summary>
    public const float CorruptLift = 70f;

    public const float CorruptGlyphSize = 22f;

    public const float CorruptIconGap = 12f;

    public const float CorruptTitleGap = 6f;

    /// <summary>Form rows: a field never gets narrower than this; gap between a field and its icon button (random name).</summary>
    public const float FieldMinWidth = 60f;

    public const float FieldButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Create New World: the playstyle hover text sits this far right (else left) of the card, this far inside the screen edges.</summary>
    public const float TipGap = 8f;

    public const float TipEdgeMargin = 4f;

    /// <summary>
    /// The shell of a <paramref name="w"/> x <paramref name="h"/> window: the Worlds shell with the tab strip slot as the header row.
    /// <paramref name="backRequired"/>: the back button measured at the drawn font (0 = not measured); <see cref="BackButtonWidth"/> is a
    /// minimum grown to it (<see cref="UixRowFit.Grow(float, float)"/>), never more than a third of the header.
    /// </summary>
    public static UixWorldEditShell Shell(float w, float h, float backRequired = 0f)
    {
        UixWorldsShell s = UixWorldsWindowLayout.Shell(w, h);
        UixRect hd = s.Tabs;
        var back = new UixRect(hd.X, hd.Y, Math.Min(UixRowFit.Grow(BackButtonWidth, backRequired), hd.Width / 3f), hd.Height);
        float titleX = back.Right + HeaderGap;
        float ctxW = Math.Min(ContextMaxWidth, Math.Max(0f, (hd.Right - titleX) / 2f));
        var context = new UixRect(hd.Right - ctxW, hd.Y, ctxW, hd.Height);
        var title = new UixRect(titleX, hd.Y, Math.Max(0f, context.X - HeaderGap - titleX), hd.Height);
        return new UixWorldEditShell(s.TitleBar, hd, back, title, context, s.Content, s.Footer);
    }

    /// <summary>
    /// Customize: the page list column (search on top, then the pages) left, the rows right with the note banner above them when
    /// <paramref name="note"/>. The nav and the control column shrink with the window (609 wide at 1920 x 1080, GUI scale 2).
    /// </summary>
    public static UixCustomizeGeometry Customize(UixRect content, bool note) => Customize(content, note, 0f);

    /// <summary>
    /// <see cref="Customize(UixRect, bool)"/> with the page list sized to its content: <paramref name="navWidth"/> = the width the list
    /// needs for its longest label (<c>UixTabs.PreferredVerticalWidth</c>), clamped by <see cref="UixCustomizeDialogLayout.NavWidth"/>;
    /// 0 or less = the window-ratio width of the full-page layout.
    /// </summary>
    public static UixCustomizeGeometry Customize(UixRect content, bool note, float navWidth)
    {
        UixRect c = content;
        float navW = float.IsFinite(navWidth) && navWidth > 0f
            ? UixCustomizeDialogLayout.NavWidth(c.Width, navWidth)
            : UixWorldsWindowLayout.Clamp(UixPixel.RoundHalfUp(c.Width * NavRatio), NavMinWidth, NavMaxWidth);
        var search = new UixRect(c.X, c.Y, navW, SearchHeight);
        var nav = new UixRect(c.X, search.Bottom + NavGap, navW, Math.Max(0f, c.Bottom - search.Bottom - NavGap));
        float rx = c.X + navW + ColumnGap;
        float rw = Math.Max(0f, c.Right - rx);
        var noteRect = new UixRect(rx, c.Y, rw, note ? NoteHeight : 0f);
        float rowsY = note ? c.Y + NoteHeight + NoteGap : c.Y;
        var rows = new UixRect(rx, rowsY, rw, Math.Max(0f, c.Bottom - rowsY));
        float control = ControlWidth(rw - ScrollGutter);
        return new UixCustomizeGeometry(search, nav, noteRect, rows, control, Math.Max(0f, rw - ScrollGutter - control - LabelGap));
    }

    /// <summary>Width of the control column for a row width: <see cref="ControlRatio"/> of it, clamped (272 = the settings window's column).</summary>
    public static float ControlWidth(float rowWidth)
        => UixWorldsWindowLayout.Clamp(UixPixel.RoundHalfUp(Math.Max(0f, Fin(rowWidth)) * ControlRatio), ControlMinWidth, ControlMaxWidth);

    /// <summary>
    /// Facts well: the label column of every cell (label, <see cref="FactsLabelGap"/>, value): <see cref="FactsLabelWidth"/>, widened to the
    /// widest label (<paramref name="widestLabel"/>, unscaled) up to half of the cell.
    /// </summary>
    public static float FactsLabelColumn(float widestLabel, float cellWidth)
        => Math.Clamp(MathF.Ceiling(Fin(widestLabel)) + FactsLabelGap, FactsLabelWidth, Math.Max(FactsLabelWidth, MathF.Floor(Fin(cellWidth) / 2f)));

    /// <summary>Modify World's facts grid: 2 columns when both get <see cref="FactsColumnMinWidth"/>, else 1.</summary>
    public static int FactsColumns(float width) => Fin(width) >= 2f * FactsColumnMinWidth ? 2 : 1;

    /// <summary>Create New World's playstyle cards (well coordinates): as many columns of at least <see cref="CardMinWidth"/> as fit.</summary>
    public static UixPlaystyleGrid PlaystyleGrid(int count, float width)
    {
        int n = Math.Max(0, count);
        float w = Fin(width);
        int cols = Math.Max(1, (int)MathF.Floor((w + CardGap) / (CardMinWidth + CardGap)));
        float cw = (w - (cols - 1) * CardGap) / cols;
        var cards = new UixRect[n];
        for (int i = 0; i < n; i++)
        {
            int col = i % cols;
            int row = i / cols;
            cards[i] = new UixRect(UixPixel.RoundHalfUp(col * (cw + CardGap)), row * (CardHeight + CardGap), MathF.Floor(Math.Max(0f, cw)), CardHeight);
        }
        int rows = (n + cols - 1) / cols;
        return new UixPlaystyleGrid(cols, cards, rows > 0 ? rows * CardHeight + (rows - 1) * CardGap : 0f);
    }

    /// <summary>
    /// Lays out settings rows and section headers top to bottom in a list <paramref name="width"/> wide: a section header is
    /// <see cref="SectionHeaderHeight"/> high (<see cref="SectionGap"/> above it unless it is first); a row is as high as its taller
    /// half plus <see cref="RowPaddingY"/> above and below, <see cref="RowGap"/> below it. The text sits left (<paramref name="textWidth"/>),
    /// the control right-aligned in <paramref name="controlWidth"/>, vertically centred.
    /// </summary>
    public static UixWorldEditRows Rows(IReadOnlyList<UixWorldEditRowItem> items, float width, float textWidth, float controlWidth)
    {
        ArgumentNullException.ThrowIfNull(items);
        float w = Fin(width);
        float cw = Math.Min(Fin(controlWidth), w);
        float tw = Math.Min(Fin(textWidth), Math.Max(0f, w - cw - 2f * FormPaddingX));
        var rows = new UixRect[items.Count];
        var texts = new UixRect[items.Count];
        var controls = new UixRect[items.Count];
        float y = 0f;
        for (int i = 0; i < items.Count; i++)
        {
            UixWorldEditRowItem item = items[i];
            if (item.Header)
            {
                if (i > 0)
                {
                    y += SectionGap;
                }
                rows[i] = new UixRect(0f, y, w, SectionHeaderHeight);
                texts[i] = new UixRect(FormPaddingX, y, Math.Max(0f, w - 2f * FormPaddingX), SectionHeaderHeight);
                controls[i] = new UixRect(w, y, 0f, 0f);
                y += SectionHeaderHeight + RowGap;
                continue;
            }
            float th = Fin(item.TextHeight);
            float ch = Fin(item.ControlHeight);
            float inner = Math.Max(th, ch);
            float h = inner + 2f * RowPaddingY;
            rows[i] = new UixRect(0f, y, w, h);
            texts[i] = new UixRect(FormPaddingX, y + RowPaddingY + (inner - th) / 2f, tw, th);
            controls[i] = new UixRect(Math.Max(0f, w - FormPaddingX - cw), y + RowPaddingY + (inner - ch) / 2f, cw, ch);
            y += h + RowGap;
        }
        return new UixWorldEditRows(rows, texts, controls, Math.Max(0f, y - (items.Count > 0 ? RowGap : 0f)));
    }

    private static float Fin(float v) => UixWorldsWindowLayout.Fin(v);
}

/// <summary>Footer button widths of the world edit screens (playground <c>WORLDEDIT_BUTTONS</c>); utilities collapse to icon buttons.</summary>
public static class UixWorldEditButtonWidths
{
    public const float SaveWidth = 110f;
    public const float CustomizeWidth = 130f;
    public const float DeleteWidth = 110f;
    public const float CreateWidth = 150f;
    public const float ApplyWidth = 110f;
    public const float CancelWidth = 100f;
    public const float SavePlaystyleWidth = 150f;
    public const float DeletePlaystyleWidth = 160f;
    public const float CopySettingsWidth = 140f;
    public const float PasteSettingsWidth = 140f;

    /// <summary>The buttons of Modify World's maintenance rows.</summary>
    public const float RowActionWidth = 150f;
}

/// <summary>
/// Customize Playstyle as a modal dialog over the frozen parent window (<see cref="UixVanillaUiConfig.CustomizePlaystyleAsDialog"/>):
/// <paramref name="Card"/> = the dialog surface, <paramref name="Close"/> = its close (X) button, <paramref name="Shell"/> = the world
/// edit shell INSIDE the card (header row = title + context + badge, no back button: <c>Back</c> is empty; content; footer). Window
/// coordinates: the Worlds window rect, the scrim covers all of it.
/// </summary>
public readonly record struct UixWorldEditDialog(UixRect Card, UixRect Close, UixWorldEditShell Shell);

/// <summary>
/// Geometry of Customize Playstyle as a dialog (playground <c>CUSTOMIZE_DIALOG</c>, port <c>customizeDialogLayout</c>), unscaled GUI
/// units: a card of <see cref="PreferredWidth"/> x <see cref="PreferredHeight"/> (page list + settings rows + footer) centred in the
/// Worlds window below its title bar, never closer than <see cref="Margin"/> to the window edges (so it shrinks with the window and
/// the GUI scale), <see cref="Padding"/> inside; plus the content-fitted page list width (<see cref="NavWidth"/>).
/// </summary>
public static class UixCustomizeDialogLayout
{
    public const float PreferredWidth = 800f;
    public const float PreferredHeight = 600f;

    /// <summary>Clearance from the window edges (the title bar counts as an edge).</summary>
    public const float Margin = 20f;

    public const float Padding = 16f;

    /// <summary>The ghost close (X) button at the right end of the header row.</summary>
    public const float CloseSize = 28f;

    /// <summary>The page list may grow to fit its longest label up to this width ...</summary>
    public const float NavFitMaxWidth = 248f;

    /// <summary>... and up to this share of the content width (the rows keep the rest).</summary>
    public const float NavFitMaxRatio = 0.36f;

    /// <summary>The dialog in a <paramref name="windowW"/> x <paramref name="windowH"/> Worlds window.</summary>
    public static UixWorldEditDialog Dialog(float windowW, float windowH)
    {
        float w = UixWorldsWindowLayout.Fin(windowW);
        float h = UixWorldsWindowLayout.Fin(windowH);
        float top = Math.Min(h, UixDialogShellLayout.TitleBarHeight);
        float areaH = Math.Max(0f, h - top);
        float cardW = Math.Max(0f, Math.Min(PreferredWidth, w - 2f * Margin));
        float cardH = Math.Max(0f, Math.Min(PreferredHeight, areaH - 2f * Margin));
        var card = new UixRect(UixPixel.RoundHalfUp((w - cardW) / 2f), UixPixel.RoundHalfUp(top + (areaH - cardH) / 2f), cardW, cardH);

        float innerW = Math.Max(0f, cardW - 2f * Padding);
        var header = new UixRect(card.X + Padding, card.Y + Padding, innerW, Math.Min(UixWorldEditLayout.HeaderHeight, Math.Max(0f, cardH - 2f * Padding)));
        float closeSize = Math.Min(CloseSize, header.Height);
        var close = new UixRect(header.Right - closeSize, header.Y + (header.Height - closeSize) / 2f, closeSize, closeSize);
        float textRight = Math.Max(header.X, close.X - UixWorldEditLayout.HeaderGap);
        float ctxW = Math.Min(UixWorldEditLayout.ContextMaxWidth, Math.Max(0f, (textRight - header.X) / 2f));
        var context = new UixRect(textRight - ctxW, header.Y, ctxW, header.Height);
        var title = new UixRect(header.X, header.Y, Math.Max(0f, context.X - UixWorldEditLayout.HeaderGap - header.X), header.Height);
        var back = new UixRect(header.X, header.Y, 0f, header.Height);

        float footerH = UixWorldsWindowLayout.FooterHeight;
        var footer = new UixRect(card.X + Padding, Math.Max(header.Bottom, card.Bottom - Padding - footerH), innerW, footerH);
        float contentTop = header.Bottom + UixWorldsWindowLayout.TabsGap;
        var content = new UixRect(card.X + Padding, contentTop, innerW, Math.Max(0f, footer.Y - UixWorldsWindowLayout.FooterGap - contentTop));
        var titleBar = new UixRect(card.X, card.Y, cardW, Math.Max(0f, header.Bottom - card.Y));
        return new UixWorldEditDialog(card, close, new UixWorldEditShell(titleBar, header, back, title, context, content, footer));
    }

    /// <summary>
    /// The page list width for a list that needs <paramref name="preferred"/> to show every label in full (rounded up): at least
    /// <see cref="UixWorldEditLayout.NavMinWidth"/>, at most <see cref="NavFitMaxWidth"/> and <see cref="NavFitMaxRatio"/> of
    /// <paramref name="contentWidth"/> (a longer label is ellipsized by the list itself).
    /// </summary>
    public static float NavWidth(float contentWidth, float preferred)
    {
        float max = Math.Max(UixWorldEditLayout.NavMinWidth,
            Math.Min(NavFitMaxWidth, UixPixel.RoundHalfUp(UixWorldsWindowLayout.Fin(contentWidth) * NavFitMaxRatio)));
        return UixWorldsWindowLayout.Clamp(MathF.Ceiling(UixWorldsWindowLayout.Fin(preferred)), UixWorldEditLayout.NavMinWidth, max);
    }
}

/// <summary>The world height slider's range for a playstyle (vanilla <c>GuiScreenWorldCustomize.updateWorldHeightSlider</c>).</summary>
public readonly record struct UixWorldHeightRange(int Min, int Max, int Step, int Alarm);

/// <summary>The confirmation vanilla's Create World asks first (<c>GuiScreenSingleplayerNewWorld.OnCreate</c>).</summary>
public enum UixWorldHeightWarning
{
    None,

    /// <summary>creativebuilding above <see cref="UixWorldHeightRules.CreativeAlarm"/> (createworld-creativebuilding-warning-largeworldheight).</summary>
    CreativeLarge,

    /// <summary>Survival playstyles above <see cref="UixWorldHeightRules.SurvivalAlarm"/> (createworld-surviveandbuild-warning-largeworldheight).</summary>
    SurvivalLarge,

    /// <summary>Survival playstyles below <see cref="UixWorldHeightRules.SurvivalRecommended"/> (createworld-surviveandbuild-warning-smallworldheight).</summary>
    SurvivalSmall,
}

/// <summary>Vanilla's world height rules (playground <c>WORLD_HEIGHT</c>).</summary>
public static class UixWorldHeightRules
{
    public const int Min = 128;
    public const int Step = 64;
    public const int SurvivalMax = 512;
    public const int SurvivalAlarm = 384;
    public const int SurvivalRecommended = 256;
    public const int CreativeMax = 2048;
    public const int CreativeAlarm = 1024;

    /// <summary>Vanilla's <c>WorldConfig.MapsizeY</c> default.</summary>
    public const int DefaultHeight = 256;

    /// <summary>The playstyle code vanilla treats as creative (wider height range, other warnings, other random names).</summary>
    public const string CreativeCode = "creativebuilding";

    /// <summary>The slider range: 128..512 step 64 (alarm 384) for survival playstyles, 128..2048 (alarm 1024) for creativebuilding.</summary>
    public static UixWorldHeightRange Range(string? playstyleCode)
        => playstyleCode == CreativeCode
            ? new UixWorldHeightRange(Min, CreativeMax, Step, CreativeAlarm)
            : new UixWorldHeightRange(Min, SurvivalMax, Step, SurvivalAlarm);

    /// <summary>Which confirmation Create World asks first for <paramref name="mapsizeY"/>, or <see cref="UixWorldHeightWarning.None"/>.</summary>
    public static UixWorldHeightWarning CreateWarning(string? playstyleCode, int mapsizeY)
    {
        if (playstyleCode == CreativeCode)
        {
            return mapsizeY > CreativeAlarm ? UixWorldHeightWarning.CreativeLarge : UixWorldHeightWarning.None;
        }
        if (mapsizeY > SurvivalAlarm)
        {
            return UixWorldHeightWarning.SurvivalLarge;
        }
        return mapsizeY < SurvivalRecommended ? UixWorldHeightWarning.SurvivalSmall : UixWorldHeightWarning.None;
    }

    /// <summary>The value the slider shows for <paramref name="mapsizeY"/>: clamped into the range and snapped to its step (vanilla's slider).</summary>
    public static int SliderValue(UixWorldHeightRange range, int mapsizeY)
    {
        int v = Math.Clamp(mapsizeY, range.Min, range.Max);
        int step = Math.Max(1, range.Step);
        return Math.Clamp(range.Min + (int)Math.Round((v - range.Min) / (double)step, MidpointRounding.AwayFromZero) * step, range.Min, range.Max);
    }
}

/// <summary>The problem of a typed save file name (new: vanilla renames silently or fails silently).</summary>
public enum UixFileNameProblem
{
    None,

    /// <summary>Blank: the rename would fail.</summary>
    Empty,

    /// <summary>Contains a character Windows refuses (\ / : * ? " &lt; &gt; |).</summary>
    Invalid,

    /// <summary>Does not end in .vcdbs: the world would drop out of the Worlds list.</summary>
    Extension,
}

/// <summary>Vanilla's world edit rules and the new checks of the world edit screens (pure ports; playground <c>mainmenu-worldedit-consts.js</c>).</summary>
public static class UixWorldEditRules
{
    /// <summary>The save file extension.</summary>
    public const string SaveExtension = ".vcdbs";

    /// <summary>BetterMods' (English) tag on a playstyle preset that cannot be used.</summary>
    public const string UnavailableTag = "Unavailable";

    private static readonly Regex FileNameStrip = new("[^\\w\\d0-9_\\- ]+", RegexOptions.CultureInvariant);
    private static readonly char[] InvalidFileNameChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    private static readonly string[] SurvivalFirst = { "Vintage", "Awesome", "Dark", "Serene", "Creepy", "Gloomy", "Peaceful", "Foggy", "Sunny" };
    private static readonly string[] SurvivalSecond = { "Adventure", "Cave", "Kingdom", "Village", "Hermit" };
    private static readonly string[] SurvivalThird = { "Tales", "Valley", "Lands", "Story", "World" };
    private static readonly string[] CreativeFirst = { "Vintage", "Massive", "Dark", "Serene", "Epic", "Gloomy", "Peaceful", "Foggy", "Sunny" };
    private static readonly string[] CreativeSecond = { "Test", "Superflat", "Creative", "Freestyle", "Doodle" };
    private static readonly string[] CreativeThird = { "Place", "Lands", "Story", "World" };

    /// <summary>
    /// Whether a playstyle card is an unusable BetterMods preset: what BetterMods says (<paramref name="usable"/>) when known, else its
    /// English <paramref name="tag"/> (BetterMods translates the tag).
    /// </summary>
    public static bool IsUnusablePreset(bool? usable, string? tag) => usable is { } known ? !known : tag == UnavailableTag;

    /// <summary>
    /// <c>GuiScreenSingleplayerNewWorld.CreateWorld</c>: the save file name for a world name. Lower case, characters outside
    /// <c>[\w\d0-9_\- ]</c> removed, then "-2", "-3", ... while <paramref name="exists"/>("&lt;name&gt;.vcdbs") is true.
    /// </summary>
    public static string SaveFileName(string? worldName, Func<string, bool>? exists = null)
    {
        string stem = FileNameStrip.Replace((worldName ?? "").ToLowerInvariant(), "");
        string name = stem;
        int n = 2;
        while (exists is not null && exists(name + SaveExtension) && n < 100000)
        {
            name = stem + "-" + n.ToString(CultureInfo.InvariantCulture);
            n++;
        }
        return name + SaveExtension;
    }

    /// <summary><c>GuiScreenSingleplayerModify.OnDidBackup</c>: "&lt;name&gt;-bkp-yyyy-MM-dd_HH-mm-ss.vcdbs" (in the BackupSaves folder).</summary>
    public static string BackupFileName(string? fileName, DateTime when)
        => (fileName ?? "").Replace(SaveExtension, "") + "-bkp-" + when.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + SaveExtension;

    /// <summary><c>GuiScreenWorldCustomize</c>: a row is editable for a new world, or when it is not OnlyDuringWorldCreate.</summary>
    public static bool RowEnabled(bool isNewWorld, bool onlyDuringWorldCreate) => isNewWorld || !onlyDuringWorldCreate;

    /// <summary>New: the file name hint of Modify World (vanilla renames silently, and a name without .vcdbs drops the world from the list).</summary>
    public static UixFileNameProblem FileNameProblem(string? fileName)
    {
        string f = (fileName ?? "").Trim();
        if (f.Length == 0)
        {
            return UixFileNameProblem.Empty;
        }
        if (f.IndexOfAny(InvalidFileNameChars) >= 0)
        {
            return UixFileNameProblem.Invalid;
        }
        return f.EndsWith(SaveExtension, StringComparison.OrdinalIgnoreCase) ? UixFileNameProblem.None : UixFileNameProblem.Extension;
    }

    /// <summary>Whether Save must refuse the typed file name (the rename would fail); a missing extension only warns.</summary>
    public static bool BlocksSave(UixFileNameProblem problem) => problem is UixFileNameProblem.Empty or UixFileNameProblem.Invalid;

    /// <summary>
    /// <c>GuiScreenSingleplayerNewWorld.GenRandomSurvivalName</c> / <c>GenRandomCreativeName</c>: three random words; the player name
    /// + "s" (or "'" after an s; "Tyron" without a name) is two of the eleven first words. <paramref name="next"/>(n) returns 0..n-1
    /// (vanilla <c>Random.Next</c>).
    /// </summary>
    public static string RandomWorldName(string? playerName, bool creative, Func<int, int> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        string p = string.IsNullOrEmpty(playerName) ? "Tyron" : playerName;
        p = p.EndsWith('s') ? p + "'" : p + "s";
        string[] first = new[] { p, p }.Concat(creative ? CreativeFirst : SurvivalFirst).ToArray();
        string[] second = creative ? CreativeSecond : SurvivalSecond;
        string[] third = creative ? CreativeThird : SurvivalThird;
        return Pick(first, next) + " " + Pick(second, next) + " " + Pick(third, next);
    }

    private static string Pick(string[] words, Func<int, int> next) => words[Math.Clamp(next(words.Length), 0, words.Length - 1)];

    /// <summary>
    /// The value of a world config attribute as vanilla's JSON stores it (a string): the custom value, else the playstyle's, else
    /// the attribute default (<c>WorldConfig</c> indexer + <c>TypedDefault</c>).
    /// </summary>
    public static string ConfigValue(string code, string? defaultValue, IReadOnlyDictionary<string, string>? playstyle,
        IReadOnlyDictionary<string, string>? custom)
    {
        if (custom is not null && custom.TryGetValue(code, out string? c) && c is not null)
        {
            return c;
        }
        if (playstyle is not null && playstyle.TryGetValue(code, out string? p) && p is not null)
        {
            return p;
        }
        return defaultValue ?? "";
    }

    /// <summary>The option name for a dropdown value (<c>valueToHumanReadable</c>-like), else the value itself.</summary>
    public static string ConfigValueName(IReadOnlyList<string>? values, IReadOnlyList<string>? names, string value)
    {
        if (values is not null && names is not null)
        {
            for (int i = 0; i < values.Count && i < names.Count; i++)
            {
                if (values[i] == value)
                {
                    return names[i];
                }
            }
        }
        return value;
    }

    /// <summary>
    /// The settings search (new; the settings window has the same): a blank query matches; otherwise the trimmed query must occur
    /// (case-insensitive) in the label, the description or one of the option names.
    /// </summary>
    public static bool MatchesSearch(string? query, string? label, string? description, IEnumerable<string>? optionNames = null)
    {
        string q = (query ?? "").Trim();
        if (q.Length == 0)
        {
            return true;
        }
        if (Contains(label, q) || Contains(description, q))
        {
            return true;
        }
        return optionNames is not null && optionNames.Any(n => Contains(n, q));
    }

    private static bool Contains(string? text, string q) => text is not null && text.Contains(q, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The values a range slider may stop on, ascending: <paramref name="min"/>..<paramref name="max"/> by <paramref name="step"/>
    /// without the <paramref name="skip"/> values (vanilla <c>GuiElementSlider.AddSkipValue</c>). Never empty (the range's min).
    /// </summary>
    public static int[] SliderStops(int min, int max, int step, IReadOnlyCollection<int>? skip)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }
        int s = Math.Max(1, step);
        var stops = new List<int>();
        for (long v = min; v <= max && stops.Count < 100000; v += s)
        {
            if (skip is null || !skip.Contains((int)v))
            {
                stops.Add((int)v);
            }
        }
        if (stops.Count == 0)
        {
            stops.Add(min);
        }
        return stops.ToArray();
    }

    /// <summary>The index of the stop nearest to <paramref name="value"/> (ties: the lower stop).</summary>
    public static int NearestStop(IReadOnlyList<int> stops, int value)
    {
        ArgumentNullException.ThrowIfNull(stops);
        int best = 0;
        long bestDistance = long.MaxValue;
        for (int i = 0; i < stops.Count; i++)
        {
            long d = Math.Abs((long)stops[i] - value);
            if (d < bestDistance)
            {
                best = i;
                bestDistance = d;
            }
        }
        return best;
    }

    /// <summary>
    /// Vanilla's skip values of a range attribute (<c>GuiScreenWorldCustomize.InitGui</c>): each entry is one value or "a...b" (every
    /// <paramref name="step"/> from a to b), multiplied by <paramref name="multiplier"/> (DoubleRange; 1 for IntRange). Unparsable
    /// entries are ignored.
    /// </summary>
    public static HashSet<int> SkipValues(IEnumerable<string>? specs, decimal multiplier, decimal step)
    {
        var result = new HashSet<int>();
        if (specs is null)
        {
            return result;
        }
        int scaledStep = Math.Max(1, (int)(step * multiplier));
        foreach (string spec in specs)
        {
            if (spec is null)
            {
                continue;
            }
            string[] parts = spec.Split("...", 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !TryDecimal(parts[0], out decimal a))
            {
                continue;
            }
            int from = (int)(a * multiplier);
            if (parts.Length == 1)
            {
                result.Add(from);
                continue;
            }
            if (!TryDecimal(parts[1], out decimal b))
            {
                continue;
            }
            int to = (int)(b * multiplier);
            for (long v = from; v <= to && result.Count < 100000; v += scaledStep)
            {
                result.Add((int)v);
            }
        }
        return result;
    }

    private static bool TryDecimal(string text, out decimal value)
        => decimal.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
