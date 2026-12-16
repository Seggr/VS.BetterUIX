using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

// Main menu round 2, FEAT-0061: the merged Worlds window (Singleplayer + Multiplayer in one window, replacing vanilla's
// GuiScreenSingleplayer / GuiScreenMultiplayer / GuiScreenPublicServers(+View) and the Worlds tab strip; config key
// UixVanillaUiConfig.ReplaceMainMenuWorlds). Pure, unit-testable geometry and list logic; the mod's GuiScreenUixWorlds draws it.
// The playground mirrors every const class below in a flat block of playground/js/mainmenu-worlds-consts.js (WORLDS_WINDOW,
// WORLDS_LIST, WORLDS_BUTTONS, WORLDS_PUBLIC, WORLDS_MODAL, WORLDS_TOOLTIP, WORLDS_SORT, WORLDS_SERVER_SORT, WORLDS_MODE) and ports
// the methods (worldsWindowRect, worldsShellLayout, ...). All sizes are unscaled GUI units unless a parameter says pixels.

/// <summary>The window shell (window coordinates): title bar, mode tab strip, content between the tabs and the footer, footer row.</summary>
public readonly record struct UixWorldsShell(UixRect TitleBar, UixRect Tabs, UixRect Content, UixRect Footer);

/// <summary>
/// One pane (window coordinates): the shell plus the toolbar, the optional extra row (offline alert / public filters; empty when
/// absent), the list well and the public browser's detail panel (zero width when there is none).
/// </summary>
public readonly record struct UixWorldsPane(UixWorldsShell Shell, UixRect Toolbar, UixRect Extra, UixRect List, UixRect Detail);

/// <summary>The toolbar slots: optional lead button, search field, count / summary text and the trailing control (sort or an icon button).</summary>
public readonly record struct UixWorldsToolbar(UixRect Lead, UixRect Search, UixRect Count, UixRect Trailing);

/// <summary>The footer row: utilities from the left (icon buttons when <paramref name="Compact"/>), create + primary from the right.</summary>
public sealed record UixWorldsFooter(bool Compact, UixRect[] Left, UixRect[] Right);

/// <summary>The rows of a list in well coordinates, the content height (0 for no rows) and whether they overflow (gutter reserved).</summary>
public sealed record UixWorldsRows(UixRect[] Rows, float ContentHeight, bool Scrolls);

/// <summary>
/// One row's parts (row coordinates): icon well, text column, the play / join button and, for editable rows, the pen and vanilla's
/// right box (<see cref="UixWorldsListLayout.EditZoneWidth"/>); both empty for rows without an edit box (public servers).
/// </summary>
public readonly record struct UixWorldsRow(UixRect Icon, UixRect Text, UixRect Play, UixRect Edit, UixRect EditZone);

/// <summary>Which part of a row a press hit.</summary>
public enum UixWorldsRowPart
{
    /// <summary>The row body: selects (double-click acts).</summary>
    Row,

    /// <summary>The row's play / join button: selects and acts.</summary>
    Play,

    /// <summary>Vanilla's right box (the pen): edits.</summary>
    Edit,
}

/// <summary>The window on the main menu and its shell (playground <c>WORLDS_WINDOW</c>): one size policy for both modes.</summary>
public static class UixWorldsWindowLayout
{
    public const float MaxWidth = 900f;
    public const float MaxHeight = 680f;
    public const float MinWidth = 560f;
    public const float MinHeight = 400f;

    /// <summary>Clear space kept on every side of the window inside the free area (eaten first when the area is small).</summary>
    public const float ScreenMargin = 24f;

    public const float TabsHeight = 34f;
    public const float TabsGap = 10f;
    public const float ToolbarHeight = 34f;
    public const float ToolbarGap = 8f;
    public const float SearchWidth = 260f;
    public const float SortWidth = 180f;
    public const float CountGap = 12f;

    /// <summary>Square size of icon buttons (compact footer utilities, the public view's reload).</summary>
    public const float IconButtonSize = 34f;

    /// <summary>Height of the offline-mode alert row (vanilla <c>offlinemultiplayerwarning</c>).</summary>
    public const float AlertHeight = 40f;

    public const float FooterHeight = 34f;
    public const float FooterGap = 10f;
    public const float FooterButtonGap = 10f;

    /// <summary>Size of the Singleplayer / Multiplayer tab glyph (unscaled; PG-02, was private in the mod's shell element).</summary>
    public const float TabGlyphSize = 16f;

    /// <summary>Space between a tab's glyph, label and count (unscaled; PG-02).</summary>
    public const float TabInnerGap = 8f;

    /// <summary>A tab's count pill is its count text plus this much (unscaled, both sides together; the playground's .uix-tab__count).</summary>
    public const float TabCountPadding = 8f;

    /// <summary>
    /// The width a Singleplayer / Multiplayer tab's content needs (unscaled): <paramref name="sidePadding"/> on both sides, the glyph,
    /// <see cref="TabInnerGap"/>, the label measured at the drawn font and, with a count (<paramref name="countTextWidth"/> &gt; 0),
    /// another gap and the count pill (count text + <see cref="TabCountPadding"/>). Non-finite / negative inputs count as 0.
    /// </summary>
    public static float TabContentWidth(float sidePadding, float labelWidth, float countTextWidth)
    {
        float count = Fin(countTextWidth);
        return 2f * Fin(sidePadding) + TabGlyphSize + TabInnerGap + Fin(labelWidth) + (count > 0f ? TabInnerGap + count + TabCountPadding : 0f);
    }

    /// <summary>
    /// The mode tabs on the <paramref name="strip"/> (window-relative, unscaled), <see cref="UixMainMenuLayout.WorldTabSpacing"/> apart
    /// from its left edge: each the design width <see cref="UixMainMenuLayout.WorldTabWidth"/> grown to its
    /// <paramref name="contentWidths"/> (<see cref="TabContentWidth"/>, measured at the drawn font: a heavier UI font weight widens the
    /// tabs instead of cutting their labels), squeezed into the strip only when they do not fit it (<see cref="UixRowFit.Fit"/>: spare
    /// room first, content as a last resort).
    /// </summary>
    public static UixRect[] Tabs(UixRect strip, IReadOnlyList<float> contentWidths)
    {
        ArgumentNullException.ThrowIfNull(contentWidths);
        var preferred = new float[contentWidths.Count];
        Array.Fill(preferred, UixMainMenuLayout.WorldTabWidth);
        float[] grown = UixRowFit.Grow(preferred, contentWidths);
        float[] widths = UixRowFit.Fit(grown, contentWidths, strip.Width, UixMainMenuLayout.WorldTabSpacing);
        var tabs = new UixRect[widths.Length];
        float x = strip.X;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i] = new UixRect(x, strip.Y, widths[i], strip.Height);
            x += widths[i] + UixMainMenuLayout.WorldTabSpacing;
        }
        return tabs;
    }

    /// <summary>
    /// The window rect on the main menu in GUI units (multiply by <paramref name="scale"/> for pixels). The free area is right of
    /// the button column (vanilla's sidebar width <paramref name="sidebarW"/>, pixels) and above the bottom bar
    /// (<paramref name="barH"/>, pixels). The window takes that area minus <see cref="ScreenMargin"/> on every side, clamped to
    /// min..max, centred. When the area minus the margins is below the minimum the margin is eaten first; the window only gets
    /// smaller than the minimum when the whole area is (it never leaves the area). Non-finite / negative inputs count as 0.
    /// 1280x720 s1 -> 900x640; 1920x1080 s1 -> 900x680; 1920x1080 s2 -> 609x460; 2560x1440 s2 -> 900x640.
    /// </summary>
    public static UixRect WindowRect(float screenW, float screenH, float scale, float sidebarW, float barH)
    {
        float s = UixPixel.SafeScale(scale);
        float left = Fin(sidebarW) / s;
        float areaW = Math.Max(0f, Fin(screenW) / s - left);
        float areaH = Math.Max(0f, (Fin(screenH) - Fin(barH)) / s);
        float w = Math.Min(areaW, Clamp(areaW - 2f * ScreenMargin, MinWidth, MaxWidth));
        float h = Math.Min(areaH, Clamp(areaH - 2f * ScreenMargin, MinHeight, MaxHeight));
        // Whole unscaled units for fixed* bounds (R9, PX-08): floor centring, edges snapped.
        return UixPixel.Snap(new UixRect(left + UixPixel.CenterUnscaled(areaW, w), UixPixel.CenterUnscaled(areaH, h), w, h));
    }

    /// <summary>The shell of a <paramref name="w"/> x <paramref name="h"/> window (the compact dialog shell's padding and title bar).</summary>
    public static UixWorldsShell Shell(float w, float h)
    {
        float pad = UixDialogShellLayout.Padding;
        var tabs = new UixRect(pad, UixDialogShellLayout.ContentTop, Math.Max(0f, w - 2f * pad), TabsHeight);
        var footer = new UixRect(pad, h - pad - FooterHeight, tabs.Width, FooterHeight);
        float top = tabs.Bottom + TabsGap;
        return new UixWorldsShell(
            new UixRect(0f, 0f, w, UixDialogShellLayout.TitleBarHeight),
            tabs,
            new UixRect(pad, top, tabs.Width, Math.Max(0f, footer.Y - FooterGap - top)),
            footer);
    }

    /// <summary>
    /// One pane, the same for every mode / view: toolbar, an optional extra row (<paramref name="extraHeight"/> 0 = none), the list
    /// well and, with <paramref name="detail"/>, the public browser's detail panel right of the list
    /// (<see cref="UixWorldsPublicLayout.DetailRatio"/> of the width, clamped to min / max).
    /// </summary>
    public static UixWorldsPane Pane(float w, float h, float extraHeight = 0f, bool detail = false)
    {
        UixWorldsShell shell = Shell(w, h);
        UixRect c = shell.Content;
        var toolbar = new UixRect(c.X, c.Y, c.Width, ToolbarHeight);
        float extraTop = toolbar.Bottom + ToolbarGap;
        bool hasExtra = float.IsFinite(extraHeight) && extraHeight > 0f;
        var extra = new UixRect(c.X, extraTop, c.Width, hasExtra ? extraHeight : 0f);
        float bodyTop = hasExtra ? extra.Bottom + ToolbarGap : extraTop;
        var body = new UixRect(c.X, bodyTop, c.Width, Math.Max(0f, c.Bottom - bodyTop));
        if (!detail)
        {
            return new UixWorldsPane(shell, toolbar, extra, body, new UixRect(body.Right, body.Y, 0f, body.Height));
        }
        float dw = Clamp(UixPixel.RoundHalfUp(body.Width * UixWorldsPublicLayout.DetailRatio), UixWorldsPublicLayout.DetailMinWidth,
            UixWorldsPublicLayout.DetailMaxWidth);
        var list = new UixRect(body.X, body.Y, Math.Max(0f, body.Width - dw - UixWorldsPublicLayout.DetailGap), body.Height);
        return new UixWorldsPane(shell, toolbar, extra, list, new UixRect(list.Right + UixWorldsPublicLayout.DetailGap, body.Y, dw, body.Height));
    }

    /// <summary>
    /// The toolbar row: an optional lead button (public view: back to your servers), the search field (at most half the room left of
    /// the trailing control), the count / summary text and the trailing control (at most a third of the row). Widths 0 leave a slot out.
    /// </summary>
    public static UixWorldsToolbar Toolbar(UixRect toolbar, float leadWidth = 0f, float searchWidth = SearchWidth, float trailingWidth = SortWidth)
    {
        UixRect t = toolbar;
        float lw = Fin(leadWidth);
        var lead = new UixRect(t.X, t.Y, lw, t.Height);
        float sx = lw > 0f ? lead.Right + ToolbarGap : t.X;
        float trailW = Math.Min(Fin(trailingWidth), t.Width / 3f);
        var trailing = new UixRect(t.Right - trailW, t.Y, trailW, t.Height);
        var search = new UixRect(sx, t.Y, Math.Max(0f, Math.Min(Fin(searchWidth), (trailing.X - sx) / 2f)), t.Height);
        float countX = search.Right + CountGap;
        return new UixWorldsToolbar(lead, search, new UixRect(countX, t.Y, Math.Max(0f, trailing.X - CountGap - countX), t.Height), trailing);
    }

    /// <summary>
    /// The footer row: utility buttons from the left, create + primary from the right (the primary is the rightmost, given last).
    /// The widths are the buttons' widths at the drawn font (design width grown to the measured label, <see cref="UixRowFit.Grow"/>, so
    /// a heavier UI font weight widens them instead of cutting the labels). When everything does not fit the utilities collapse to
    /// <see cref="IconButtonSize"/> icon buttons (label in the tooltip); when even then the right group does not fit the room left of
    /// it, it is squeezed by <see cref="UixRowFit.Fit"/> (spare room above <paramref name="rightRequired"/> first, the labels' own
    /// width only as a last resort; <paramref name="rightRequired"/> null = no spare room known: shrunk in proportion).
    /// </summary>
    public static UixWorldsFooter Footer(UixRect footer, IReadOnlyList<float> leftWidths, IReadOnlyList<float> rightWidths,
        IReadOnlyList<float>? rightRequired = null)
    {
        ArgumentNullException.ThrowIfNull(leftWidths);
        ArgumentNullException.ThrowIfNull(rightWidths);
        float g = FooterButtonGap;
        float between = leftWidths.Count > 0 && rightWidths.Count > 0 ? g : 0f;
        bool compact = Sum(leftWidths, g) + between + Sum(rightWidths, g) > footer.Width;
        var left = new UixRect[leftWidths.Count];
        float x = footer.X;
        for (int i = 0; i < left.Length; i++)
        {
            float w = compact ? IconButtonSize : Fin(leftWidths[i]);
            left[i] = InFooter(footer, x, w);
            x += w + g;
        }
        // The room right of the (collapsed) utilities; the right group never overlaps them.
        float leftEnd = left.Length > 0 ? left[^1].Right + g : footer.X;
        float rightRoom = Math.Max(0f, footer.Right - leftEnd);
        float[] rw = UixRowFit.Fit(rightWidths.Select(Fin).ToArray(), rightRequired ?? rightWidths, rightRoom, g);
        var right = new UixRect[rw.Length];
        // Right-aligned; when the room is no more than the gaps (every width 0) the gaps alone would reach back over the utilities,
        // so the group starts no further left than leftEnd and collapses against the footer's right edge.
        x = Math.Max(footer.Right - Sum(rw, g), leftEnd);
        for (int i = 0; i < right.Length; i++)
        {
            right[i] = InFooter(footer, x, rw[i]);
            x += rw[i] + g;
        }
        return new UixWorldsFooter(compact, left, right);
    }

    /// <summary>A footer button rect at <paramref name="x"/>, clipped to the footer's right edge (zero width past it).</summary>
    private static UixRect InFooter(UixRect footer, float x, float w)
    {
        float cx = Math.Min(x, footer.Right);
        return new UixRect(cx, footer.Y, Math.Max(0f, Math.Min(w, footer.Right - cx)), footer.Height);
    }

    private static float Sum(IReadOnlyList<float> widths, float gap)
        => widths.Sum(Fin) + Math.Max(0, widths.Count - 1) * gap;

    internal static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;

    internal static float Clamp(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));
}

/// <summary>The list well and the one row layout shared by every list (playground <c>WORLDS_LIST</c>).</summary>
public static class UixWorldsListLayout
{
    public const float ListPadding = 4f;

    /// <summary>Width reserved at the right of the well for the scrollbar, only while the rows overflow.</summary>
    public const float ScrollGutter = 12f;

    public const float RowHeight = 56f;
    public const float RowGap = 4f;
    public const float RowPaddingX = 10f;
    public const float IconSize = 36f;
    public const float IconGap = 12f;

    /// <summary>Vanilla <c>GuiElementMainMenuCell.unscaledRightBoxWidth</c>: the right zone of a world / server row opens its edit screen.</summary>
    public const float EditZoneWidth = 40f;

    public const float RowButtonSize = 30f;
    public const float RowButtonGap = 4f;
    public const float BadgeGap = 6f;
    public const float EmptyIconSize = 44f;

    /// <summary>Empty state (worlds.empty): the text block is at most this wide ...</summary>
    public const float EmptyMaxBodyWidth = 380f;

    /// <summary>... and at least this wide, keeping <see cref="EmptySideMargin"/> clear on each side of the well when it can.</summary>
    public const float EmptyMinBodyWidth = 40f;

    public const float EmptySideMargin = 20f;

    /// <summary>Empty state: the centred stack never starts higher than this below the well top.</summary>
    public const float EmptyMinTop = 8f;

    /// <summary>Empty state: gap between the icon and the title, and between the title and the body text.</summary>
    public const float EmptyStackGap = 8f;

    /// <summary>Empty state: gap between the body text and the action buttons.</summary>
    public const float EmptyActionsTopGap = 6f;

    /// <summary>Empty state: gap between the action buttons and the hint line.</summary>
    public const float EmptyHintGap = 12f;

    /// <summary>Empty state: gap between two action buttons (button-to-button role, STYLE-GUIDE 7.3).</summary>
    public const float EmptyButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Two presses on the same row within this many milliseconds are a double-click (play / join).</summary>
    public const float DoubleClickMs = 400f;

    /// <summary>Scroll distance of one mouse-wheel notch (unscaled; PG-02, was private in the mod's list element).</summary>
    public const float WheelStep = 40f;

    /// <summary>Space between two parts of a row's detail line (unscaled; PG-02).</summary>
    public const float DetailGap = 14f;

    /// <summary>Size of a detail-line glyph (time played, last played, size; unscaled; PG-02).</summary>
    public const float DetailGlyphSize = 12f;

    /// <summary>Space between a detail-line glyph and its text (unscaled; PG-02).</summary>
    public const float DetailGlyphGap = 4f;

    /// <summary>Space between a row's name line and its detail line (unscaled; PG-02).</summary>
    public const float LineGap = 4f;

    /// <summary>
    /// Rows of <paramref name="count"/> items in a well of <paramref name="listW"/> x <paramref name="listH"/> (well coordinates).
    /// The content height and the scroll gate are the drawn rows' (<see cref="ContentHeight"/> at GUI scale
    /// <paramref name="scale"/>, the R13 device-px stack / scale), so the gutter, the thumb and the scroll range agree; at
    /// scale 1 that is the unscaled <c>n * RowHeight + (n - 1) * RowGap + 2 * ListPadding</c>.
    /// </summary>
    public static UixWorldsRows Rows(int count, float listW, float listH, float scale = 1f)
    {
        int n = Math.Max(0, count);
        float content = ContentHeight(n, scale);
        bool scrolls = content > UixWorldsWindowLayout.Fin(listH);
        float rowW = Math.Max(0f, UixWorldsWindowLayout.Fin(listW) - 2f * ListPadding - (scrolls ? ScrollGutter : 0f));
        var rows = new UixRect[n];
        for (int i = 0; i < n; i++)
        {
            rows[i] = new UixRect(ListPadding, ListPadding + i * (RowHeight + RowGap), rowW, RowHeight);
        }
        return new UixWorldsRows(rows, content, scrolls);
    }

    /// <summary>
    /// One row's parts (row coordinates). An editable row has the pen centred in vanilla's right box and the play button left of
    /// it; a row without an edit box (public servers) puts its join button where the pen would be.
    /// </summary>
    public static UixWorldsRow Row(float rowW, bool editable = true)
    {
        float w = UixWorldsWindowLayout.Fin(rowW);
        var icon = new UixRect(RowPaddingX, (RowHeight - IconSize) / 2f, IconSize, IconSize);
        var editZone = new UixRect(w - EditZoneWidth, 0f, EditZoneWidth, RowHeight);
        float b = RowButtonSize;
        var boxButton = new UixRect(editZone.X + (EditZoneWidth - b) / 2f, (RowHeight - b) / 2f, b, b);
        UixRect play = editable ? new UixRect(boxButton.X - RowButtonGap - b, boxButton.Y, b, b) : boxButton;
        float textX = icon.Right + IconGap;
        return new UixWorldsRow(
            icon,
            new UixRect(textX, 0f, Math.Max(0f, play.X - BadgeGap - textX), RowHeight),
            play,
            editable ? boxButton : default,
            editable ? editZone : default);
    }

    /// <summary>
    /// Vanilla's split of a row press (<c>GuiElementMainMenuCell.OnMouseUpOnElement</c>): the right box edits, the play button acts,
    /// the rest selects. <paramref name="x"/> / <paramref name="y"/> are row coordinates.
    /// </summary>
    public static UixWorldsRowPart HitTest(float rowW, float x, float y, bool editable = true)
    {
        if (editable && x > rowW - EditZoneWidth)
        {
            return UixWorldsRowPart.Edit;
        }
        UixRect play = Row(rowW, editable).Play;
        return x >= play.X && x < play.Right && y >= play.Y && y < play.Bottom ? UixWorldsRowPart.Play : UixWorldsRowPart.Row;
    }

    /// <summary>The row index at <paramref name="contentY"/> (well content coordinates, scroll applied), -1 in a gap or outside.</summary>
    public static int RowAt(float contentY, int count)
    {
        if (count <= 0 || !float.IsFinite(contentY) || contentY < ListPadding)
        {
            return -1;
        }
        float step = RowHeight + RowGap;
        int i = (int)MathF.Floor((contentY - ListPadding) / step);
        if (i < 0 || i >= count)
        {
            return -1;
        }
        return contentY - ListPadding - i * step < RowHeight ? i : -1;
    }

    /// <summary>The scroll offset (0 .. content - view) that brings row <paramref name="index"/> fully into a view of <paramref name="viewH"/>.</summary>
    public static float ScrollToRow(int index, float currentOffset, float viewH, float contentH)
    {
        float top = ListPadding + index * (RowHeight + RowGap);
        return ScrollInto(index, top, top + RowHeight, ListPadding, currentOffset, viewH, contentH);
    }

    /// <summary>
    /// <see cref="ScrollToRow(int, float, float, float)"/> for the drawn rows, which sit on the device-px stack
    /// <see cref="RowStack"/> at GUI scale <paramref name="scale"/> (R13): row tops, padding and the content height are the
    /// whole-pixel ones divided by the scale; the offset stays unscaled.
    /// </summary>
    public static float ScrollToRow(int index, float currentOffset, float viewH, int count, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        UixPixelStack stack = RowStack(s);
        float top = stack.Start(Math.Max(0, index)) / s;
        return ScrollInto(index, top, top + stack.Size / s, stack.Origin / s, currentOffset, viewH, ContentHeight(count, s));
    }

    private static float ScrollInto(int index, float top, float bottom, float padding, float currentOffset, float viewH, float contentH)
    {
        float max = Math.Max(0f, contentH - viewH);
        float offset = UixWorldsWindowLayout.Clamp(float.IsFinite(currentOffset) ? currentOffset : 0f, 0f, max);
        if (index < 0)
        {
            return offset;
        }
        if (top - padding < offset)
        {
            offset = top - padding;
        }
        else if (bottom + padding > offset + viewH)
        {
            offset = bottom + padding - viewH;
        }
        return UixWorldsWindowLayout.Clamp(offset, 0f, max);
    }

    /// <summary>
    /// The drawn rows as a device-px stack (STYLE-GUIDE R13, <see cref="UixPixel.Stack"/>), relative to the well's top before
    /// scrolling: origin <c>R(ListPadding * s)</c>, row height <c>R(RowHeight * s)</c> and gap <c>R(RowGap * s)</c> each rounded
    /// first, so every gap between two rows is the same whole number of pixels.
    /// </summary>
    public static UixPixelStack RowStack(float scale)
    {
        float s = UixPixel.SafeScale(scale);
        return UixPixel.Stack(ListPadding * s, RowHeight, RowGap, s);
    }

    /// <summary>Device-px height of <paramref name="count"/> stacked rows plus the padding above and below (R13); 0 for none.</summary>
    public static float ContentHeightPx(int count, float scale)
    {
        if (count <= 0)
        {
            return 0f;
        }
        UixPixelStack stack = RowStack(scale);
        return 2f * stack.Origin + stack.Total(count);
    }

    /// <summary>The scroll range's content height in unscaled units: <see cref="ContentHeightPx"/> / scale.</summary>
    public static float ContentHeight(int count, float scale) => ContentHeightPx(count, scale) / UixPixel.SafeScale(scale);

    /// <summary>
    /// <see cref="RowAt"/> on the device-px stack: the row at <paramref name="contentYPx"/> device px below the well content's top
    /// (scroll applied), -1 in a gap, in the padding or outside.
    /// </summary>
    public static int RowAtPx(float contentYPx, int count, float scale)
    {
        if (count <= 0 || !float.IsFinite(contentYPx))
        {
            return -1;
        }
        UixPixelStack stack = RowStack(scale);
        if (contentYPx < stack.Origin || stack.Pitch <= 0f)
        {
            return -1;
        }
        int i = (int)MathF.Floor((contentYPx - stack.Origin) / stack.Pitch);
        if (i < 0 || i >= count)
        {
            return -1;
        }
        return contentYPx - stack.Start(i) < stack.Size ? i : -1;
    }
}

/// <summary>
/// The compact badge of a list row, the world edit rows, facts and cards (playground <c>WORLDS_BADGE</c>; the mod's <c>WorldsBadge</c>
/// draws with these; PG-01 / PG-02). Unscaled.
/// </summary>
public static class UixWorldsBadgeLayout
{
    /// <summary>Badge height.</summary>
    public const float Height = 18f;

    /// <summary>Left and right padding inside the badge.</summary>
    public const float PaddingX = 6f;

    /// <summary>Size of the optional glyph (icon scale xs, TY-09).</summary>
    public const float GlyphSize = UixIconScale.Xs;

    /// <summary>Space between the glyph and the text.</summary>
    public const float GlyphGap = 3f;
}

/// <summary>Footer button widths (playground <c>WORLDS_BUTTONS</c>).</summary>
public static class UixWorldsButtonWidths
{
    public const float PrimaryWidth = 132f;
    public const float CreateWidth = 170f;
    public const float OpenFolderWidth = 170f;
    public const float AddServerWidth = 130f;
    public const float PublicServersWidth = 150f;
    public const float DirectConnectWidth = 140f;
    public const float SaveServerWidth = 170f;
    public const float BackWidth = 124f;
}

/// <summary>The public server browser (vanilla GuiScreenPublicServers + GuiScreenPublicServerView merged; playground <c>WORLDS_PUBLIC</c>).</summary>
public static class UixWorldsPublicLayout
{
    public const float FiltersHeight = 30f;
    public const float SearchWidth = 220f;
    public const float DetailMinWidth = 240f;
    public const float DetailMaxWidth = 320f;
    public const float DetailRatio = 0.42f;
    public const float DetailGap = 10f;

    /// <summary>
    /// The narrowest slot of the "Show" label in front of the filter chips (label plus gap: the chips start at least this far right of the
    /// filter row; a wider translated label widens the slot, TODO-0265).
    /// </summary>
    public const float FilterLabelWidth = 60f;

    /// <summary>Vanilla GuiScreenPublicServerView: with more than <see cref="ModListThreshold"/> mods only the first this many ids are listed.</summary>
    public const int MaxListedMods = 21;

    public const int ModListThreshold = 25;

    /// <summary>Skeleton rows shown while the master server list loads.</summary>
    public const int LoadingRows = 6;

    /// <summary>Padding inside the detail panel, every side (unscaled; PG-02, was the mod's <c>WorldsDetailElement.Padding</c>).</summary>
    public const float DetailPanelPadding = 12f;

    /// <summary>Space between the detail panel's blocks (name, password, lines; unscaled; PG-02).</summary>
    public const float DetailPanelGap = 10f;

    /// <summary>Space between the password label and its field in the detail panel (unscaled; PG-02).</summary>
    public const float DetailPanelLabelGap = 4f;
}

/// <summary>
/// The footer of a Worlds modal card: the left (cancel / back) button (zero width when there is none) and the right buttons (primary
/// last), card-relative X and footer-relative Y, plus the footer's height. <paramref name="Stacked"/>: the buttons did not fit one row,
/// so each takes a full-width row of its own (primary on top, the left button last).
/// </summary>
public sealed record UixWorldsModalFooter(UixRect Left, UixRect[] Right, float Height, bool Stacked);

/// <summary>
/// The modal layer (scrim + dialog card; playground <c>WORLDS_MODAL</c>): server form, direct connect, confirmations. Widths are the
/// modal presets (App. A D17, audit SP-05): forms and wide questions M (<see cref="UixModalLayout.DefaultWidth"/>), confirmations S
/// (<see cref="UixModalLayout.SmallWidth"/>); the card is clamped on both axes to the scrim minus <see cref="UixModalLayout.ScreenMargin"/>.
/// One card layout for the Worlds window's modals and the world edit screens' confirmations (<see cref="Card"/>, <see cref="Footer"/>).
/// </summary>
public static class UixWorldsModalLayout
{
    public const float FormWidth = UixModalLayout.DefaultWidth;
    public const float ConfirmWidth = UixModalLayout.SmallWidth;
    public const float LabelWidth = 150f;
    public const float FieldHeight = 34f;
    public const float RowGap = 12f;
    public const float Padding = 20f;
    public const float CopyButtonSize = 34f;

    /// <summary>Gap between a field and its inline icon button (copy / show password): the button-row role (<see cref="UixGapRoles.ButtonRow"/>).</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Height kept for the server form's error line (reserved while empty, so the buttons do not jump).</summary>
    public const float ErrorHeight = 20f;

    /// <summary>
    /// Extra space between a confirmation's text and the footer, on top of <see cref="RowGap"/> (not the gap between footer buttons, which
    /// is <see cref="UixModalLayout.FooterGap"/>).
    /// </summary>
    public const float FooterGap = 4f;

    /// <summary>
    /// The card rect in <paramref name="area"/>'s coordinates (the scrim): width <paramref name="preferredWidth"/> and height
    /// <paramref name="contentHeight"/>, each clamped to the area minus <see cref="UixModalLayout.ScreenMargin"/> per side
    /// (<see cref="UixModalLayout.Width"/>, <see cref="UixModalLayout.ClampHeight"/>), centred (half-up rounded offsets). A card
    /// shorter than its content pins its footer to the bottom and clips the body. Non-finite / negative inputs count as 0.
    /// </summary>
    public static UixRect Card(float preferredWidth, float contentHeight, UixRect area)
    {
        float aw = UixWorldsWindowLayout.Fin(area.Width);
        float ah = UixWorldsWindowLayout.Fin(area.Height);
        float w = UixModalLayout.Width(UixWorldsWindowLayout.Fin(preferredWidth), aw);
        float h = UixModalLayout.ClampHeight(UixWorldsWindowLayout.Fin(contentHeight), ah);
        return new UixRect(area.X + UixPixel.RoundHalfUp((aw - w) / 2f), area.Y + UixPixel.RoundHalfUp((ah - h) / 2f), w, h);
    }

    /// <summary>
    /// The footer of a card <paramref name="cardWidth"/> wide: the left button (<paramref name="leftWidth"/>, 0 = none) at the left
    /// padding and the right buttons right-aligned at the right padding, <see cref="UixModalLayout.FooterGap"/> apart, on one row of
    /// <paramref name="buttonHeight"/> while they fit between the paddings (with at least one gap between the left button and the
    /// right group). Otherwise every button gets a full-width row (right buttons from the primary down, then the left button), rows a
    /// gap apart, so no button can overlap another. Non-finite / negative widths count as 0.
    /// </summary>
    public static UixWorldsModalFooter Footer(float cardWidth, float leftWidth, IReadOnlyList<float> rightWidths, float buttonHeight)
    {
        ArgumentNullException.ThrowIfNull(rightWidths);
        float gap = UixModalLayout.FooterGap;
        float bh = UixWorldsWindowLayout.Fin(buttonHeight);
        float inner = Math.Max(0f, UixWorldsWindowLayout.Fin(cardWidth) - 2f * Padding);
        float lw = UixWorldsWindowLayout.Fin(leftWidth);
        bool hasLeft = lw > 0f;
        int n = rightWidths.Count;
        float rightSum = rightWidths.Sum(UixWorldsWindowLayout.Fin) + Math.Max(0, n - 1) * gap;
        float need = rightSum + (hasLeft ? lw + (n > 0 ? gap : 0f) : 0f);
        var right = new UixRect[n];
        int rows = n + (hasLeft ? 1 : 0);
        if (need <= inner)
        {
            float x = Padding + inner;
            for (int i = n - 1; i >= 0; i--)
            {
                float w = UixWorldsWindowLayout.Fin(rightWidths[i]);
                x -= w;
                right[i] = new UixRect(x, 0f, w, bh);
                x -= gap;
            }
            return new UixWorldsModalFooter(new UixRect(Padding, 0f, lw, hasLeft ? bh : 0f), right, rows > 0 ? bh : 0f, false);
        }
        float y = 0f;
        for (int i = n - 1; i >= 0; i--)
        {
            right[i] = new UixRect(Padding, y, inner, bh);
            y += bh + gap;
        }
        var left = new UixRect(Padding, y, hasLeft ? inner : 0f, hasLeft ? bh : 0f);
        return new UixWorldsModalFooter(left, right, rows * bh + Math.Max(0, rows - 1) * gap, true);
    }
}

/// <summary>The singleplayer hover text (vanilla <c>AddHoverText</c> 320 wide + BetterMods' block; playground <c>WORLDS_TOOLTIP</c>).</summary>
public static class UixWorldsTooltipLayout
{
    public const float Width = 320f;
    public const float PointerOffset = 16f;
    public const float ShowDelayMs = 350f;

    /// <summary>Left and right padding of the hover text box (unscaled; PG-02: the Worlds window and the world edit screen shared a
    /// private duplicate).</summary>
    public const float PaddingX = 10f;

    /// <summary>Top and bottom padding of the hover text box (unscaled; PG-02).</summary>
    public const float PaddingY = 8f;

    /// <summary>BetterMods <c>SavegameHoverText.MaxListedMods</c> (documentation only: BetterMods builds its block itself).</summary>
    public const int MaxListedMods = 15;

    /// <summary>Clearance kept from the screen edges (unscaled).</summary>
    private const float EdgeMargin = 4f;

    /// <summary>
    /// Where the hover text box (<paramref name="width"/> x <paramref name="height"/>) goes for a pointer at
    /// (<paramref name="pointerX"/>, <paramref name="pointerY"/>); all unscaled GUI units. Right of / below the pointer by
    /// <see cref="PointerOffset"/> while that stays on screen AND left of <paramref name="actionColumnLeft"/> (the rows' play / pen
    /// column: the box never covers the row buttons); otherwise flipped left of the pointer when that fits, else the right placement
    /// clamped to the screen. Vertically clamped above the bottom edge. Non-finite inputs count as 0 (the column as absent).
    /// </summary>
    public static (float X, float Y) Place(float pointerX, float pointerY, float width, float height, float screenWidth, float screenHeight,
        float actionColumnLeft = float.PositiveInfinity)
    {
        float px = UixWorldsWindowLayout.Fin(pointerX);
        float py = UixWorldsWindowLayout.Fin(pointerY);
        float w = Math.Max(0f, UixWorldsWindowLayout.Fin(width));
        float h = Math.Max(0f, UixWorldsWindowLayout.Fin(height));
        float sw = UixWorldsWindowLayout.Fin(screenWidth);
        float sh = UixWorldsWindowLayout.Fin(screenHeight);
        float column = float.IsNaN(actionColumnLeft) ? float.PositiveInfinity : actionColumnLeft;

        float right = px + PointerOffset;
        float x = right;
        if (right + w > sw - EdgeMargin || right + w > column)
        {
            float left = px - PointerOffset - w;
            x = left >= EdgeMargin ? left : Math.Max(EdgeMargin, Math.Min(right, sw - EdgeMargin - w));
        }
        float y = py + PointerOffset;
        if (y + h > sh - EdgeMargin)
        {
            y = Math.Max(EdgeMargin, sh - EdgeMargin - h);
        }
        return (x, y);
    }
}

/// <summary>Sort orders of the world list (playground <c>WORLDS_SORT</c>). <see cref="LastPlayed"/> (vanilla's order) is the default.</summary>
public static class UixWorldSort
{
    public const int LastPlayed = 0;
    public const int Name = 1;
    public const int TimePlayed = 2;
    public const int Size = 3;
}

/// <summary>Sort orders of the saved-server list (playground <c>WORLDS_SERVER_SORT</c>). <see cref="SavedOrder"/> (vanilla's) is the default.</summary>
public static class UixServerSort
{
    public const int SavedOrder = 0;
    public const int Name = 1;
}

/// <summary>The window's mode (playground <c>WORLDS_MODE</c>), remembered in <see cref="UixWorldsPrefs"/>.</summary>
public static class UixWorldsMode
{
    public const int Singleplayer = 0;
    public const int Multiplayer = 1;
}

/// <summary>A save's state in the world list (vanilla <c>GuiScreenSingleplayer.LoadSaveGameCells</c>).</summary>
public enum UixWorldState
{
    /// <summary>Loaded normally.</summary>
    Ok,

    /// <summary>No savegame could be read, the file is writable ("Invalid or corrupted savegame"): repair offered.</summary>
    Corrupt,

    /// <summary>No savegame could be read and no write access ("likely already opened elsewhere"): message only (decision 9).</summary>
    InUse,

    /// <summary>Chunk data newer than this game (<c>versionmismatch-chunk</c>): nothing happens.</summary>
    ChunkVersion,
}

/// <summary>What a world row's primary action or edit box does.</summary>
public enum UixWorldAction
{
    None,

    /// <summary>ScreenManager.ConnectToSingleplayer (BetterMods' restart gate and profile check run there).</summary>
    Play,

    /// <summary>Confirm, then start in repair mode.</summary>
    Repair,

    /// <summary>Confirm, then start (vanilla upgrades the file format on start).</summary>
    Upgrade,

    /// <summary>The "no write access" message.</summary>
    ReadOnly,

    /// <summary>Vanilla's GuiScreenSingleplayerModify.</summary>
    Modify,
}

/// <summary>The data of one world row that the pure list logic needs (the mod maps vanilla's SaveGameEntry to it).</summary>
public sealed record UixWorldInfo(
    string Name,
    string File,
    UixWorldState State,
    string? PlaystyleName = null,
    int? Seconds = null,
    DateTime LastPlayed = default,
    long SizeBytes = 0,
    bool DbUpgrade = false,
    bool ReadOnly = false);

/// <summary>A saved server (vanilla ClientSettings <c>multiplayerservers</c> entry "name,host,password").</summary>
public sealed record UixSavedServer(string Name, string Host, string Password);

/// <summary>The data of one public server row the pure logic needs (vanilla ServerListEntry).</summary>
public sealed record UixPublicServerInfo(string Name, int Players, int MaxPlayers, bool Password, bool Whitelisted, int ModCount);

/// <summary>Vanilla's four public list switches (ClientSettings.Show*Servers): true = that kind is shown.</summary>
public readonly record struct UixPublicFilters(bool OpenForAll, bool Password, bool Whitelisted, bool Modded)
{
    public static UixPublicFilters All => new(true, true, true, true);
}

/// <summary>
/// The Worlds window's list logic: formatting (English versions of vanilla's texts; the game uses vanilla's lang where it exists),
/// search filters and stable sorts that return indices into the source list (so a visible row always maps back to vanilla's
/// index), the primary / edit action of a world, vanilla's server entry format, the public list order and filter.
/// </summary>
public static class UixWorldListFormat
{
    private static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
    private static readonly Regex LocalHost = new(@"^(192\.168\.|10\.|127\.|localhost|\[::1\])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex TrailingPort = new(@":(\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex LeadingIpv6 = new(@"^\[[^\]]*\]", RegexOptions.CultureInvariant);

    /// <summary>The default public server name vanilla sorts after the other empty servers.</summary>
    public const string DefaultServerName = "Vintage Story Server";

    /// <summary>Vanilla GuiScreenSingleplayer.PrettyTime with the English lang values (negative counts as 0).</summary>
    public static string PrettyTime(int seconds)
    {
        int sec = Math.Max(0, seconds);
        if (sec < 60)
        {
            return $"{sec} seconds";
        }
        if (sec < 3600)
        {
            return $"{sec / 60} minutes, {sec - sec / 60 * 60} seconds";
        }
        int h = sec / 3600;
        return $"{h} hours, {sec / 60 - h * 60} minutes";
    }

    /// <summary>File size on disk: MB below 1 GB, else GB; one decimal below 10 units, whole numbers above (invariant culture).</summary>
    public static string FormatSize(long bytes)
    {
        double mb = Math.Max(0L, bytes) / (1024.0 * 1024.0);
        if (mb >= 1024.0)
        {
            double gb = mb / 1024.0;
            return (gb < 10.0 ? gb.ToString("0.0", CultureInfo.InvariantCulture) : Math.Round(gb, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)) + " GB";
        }
        return (mb < 10.0 ? mb.ToString("0.0", CultureInfo.InvariantCulture) : Math.Round(mb, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)) + " MB";
    }

    /// <summary>
    /// Last played (the save file's last write time, vanilla's sort key) relative to <paramref name="now"/> by calendar day: today
    /// "hh:mm" through <paramref name="today"/>, <paramref name="yesterday"/>, "n" days through <paramref name="daysAgo"/> below 7, else
    /// "d Mon yyyy". The templates take <c>{0}</c> (the game passes its lang strings).
    /// </summary>
    public static string FormatLastPlayed(DateTime date, DateTime now, string today = "today {0}", string yesterday = "yesterday",
        string daysAgo = "{0} days ago")
    {
        int days = (int)(now.Date - date.Date).TotalDays;
        if (days <= 0)
        {
            return string.Format(CultureInfo.InvariantCulture, today ?? "{0}", date.ToString("HH:mm", CultureInfo.InvariantCulture));
        }
        if (days == 1)
        {
            return yesterday ?? "";
        }
        if (days < 7)
        {
            return string.Format(CultureInfo.InvariantCulture, daysAgo ?? "{0}", days);
        }
        return $"{date.Day} {Months[date.Month - 1]} {date.Year}";
    }

    /// <summary>Indices of the worlds whose name, file name or playstyle name contains <paramref name="query"/> (ignoring case); all for an empty query.</summary>
    public static int[] FilterWorlds(IReadOnlyList<UixWorldInfo> worlds, string? query)
    {
        ArgumentNullException.ThrowIfNull(worlds);
        string q = (query ?? "").Trim();
        return Enumerable.Range(0, worlds.Count)
            .Where(i => q.Length == 0 || Contains(worlds[i].Name, q) || Contains(worlds[i].File, q) || Contains(worlds[i].PlaystyleName, q))
            .ToArray();
    }

    /// <summary>
    /// <paramref name="indices"/> sorted by <paramref name="sort"/> (<see cref="UixWorldSort"/>; unknown = last played): last played newest
    /// first (vanilla), name A-Z ignoring case then file, time played / size largest first (rows without a savegame have no time
    /// played and sort last there). Stable for ties.
    /// </summary>
    public static int[] SortWorlds(IReadOnlyList<UixWorldInfo> worlds, IEnumerable<int> indices, int sort)
    {
        ArgumentNullException.ThrowIfNull(worlds);
        ArgumentNullException.ThrowIfNull(indices);
        int[] list = indices.Where(i => i >= 0 && i < worlds.Count).ToArray();
        Comparison<UixWorldInfo> cmp = sort switch
        {
            UixWorldSort.Name => (a, b) =>
            {
                int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.CompareOrdinal(a.File, b.File);
            },
            UixWorldSort.TimePlayed => (a, b) => (b.Seconds ?? -1).CompareTo(a.Seconds ?? -1),
            UixWorldSort.Size => (a, b) => b.SizeBytes.CompareTo(a.SizeBytes),
            _ => (a, b) => b.LastPlayed.CompareTo(a.LastPlayed),
        };
        return StableSort(list, (x, y) => cmp(worlds[x], worlds[y]));
    }

    /// <summary>
    /// What a world's primary action does (vanilla OnClickCellLeft order, decision 9): in use -> the message only; corrupt -> confirm
    /// repair; chunk data too new -> nothing; old DB version -> confirm upgrade; read-only -> the message; else play.
    /// </summary>
    public static UixWorldAction WorldPrimaryAction(UixWorldInfo? world)
    {
        if (world is null)
        {
            return UixWorldAction.None;
        }
        return world.State switch
        {
            UixWorldState.InUse => UixWorldAction.ReadOnly,
            UixWorldState.Corrupt => UixWorldAction.Repair,
            UixWorldState.ChunkVersion => UixWorldAction.None,
            _ when world.DbUpgrade => UixWorldAction.Upgrade,
            _ when world.ReadOnly => UixWorldAction.ReadOnly,
            _ => UixWorldAction.Play,
        };
    }

    /// <summary>What a world's edit box does (vanilla OnClickCellRight): read-only / in use -> the message, else vanilla's Modify screen.</summary>
    public static UixWorldAction WorldEditAction(UixWorldInfo? world)
    {
        if (world is null)
        {
            return UixWorldAction.None;
        }
        return world.ReadOnly || world.State == UixWorldState.InUse ? UixWorldAction.ReadOnly : UixWorldAction.Modify;
    }

    /// <summary>Vanilla's saved-server line (GuiScreenMultiplayer.LoadServerEntries: <c>Split(',')</c>); a missing host / password is empty.</summary>
    public static UixSavedServer ParseServerEntry(string? line)
    {
        string[] parts = (line ?? "").Split(',');
        return new UixSavedServer(parts[0], parts.Length > 1 ? parts[1] : "", parts.Length > 2 ? parts[2] : "");
    }

    /// <summary>Vanilla's saved-server line ("name,host,password"; ',' in name / host -> ' ', in the password -> "&amp;comma;").</summary>
    public static string SerializeServerEntry(string? name, string? host, string? password)
        => (name ?? "").Replace(",", " ") + "," + (host ?? "").Replace(",", " ") + "," + (password ?? "").Replace(",", "&comma;");

    /// <summary>Indices of the saved servers whose name or host contains <paramref name="query"/> (ignoring case); all for an empty query.</summary>
    public static int[] FilterServers(IReadOnlyList<UixSavedServer> servers, string? query)
    {
        ArgumentNullException.ThrowIfNull(servers);
        string q = (query ?? "").Trim();
        return Enumerable.Range(0, servers.Count)
            .Where(i => q.Length == 0 || Contains(servers[i].Name, q) || Contains(servers[i].Host, q))
            .ToArray();
    }

    /// <summary><paramref name="indices"/> in the saved order (vanilla) or by name A-Z ignoring case (<see cref="UixServerSort"/>). Stable.</summary>
    public static int[] SortServers(IReadOnlyList<UixSavedServer> servers, IEnumerable<int> indices, int sort)
    {
        ArgumentNullException.ThrowIfNull(servers);
        ArgumentNullException.ThrowIfNull(indices);
        int[] list = indices.Where(i => i >= 0 && i < servers.Count).ToArray();
        return sort == UixServerSort.Name
            ? StableSort(list, (x, y) => string.Compare(servers[x].Name, servers[y].Name, StringComparison.OrdinalIgnoreCase))
            : list;
    }

    /// <summary>A server row's monogram: the first letter or digit of the name in upper case ("?" without one); "" for LAN / local hosts (server glyph).</summary>
    public static string ServerMonogram(string? name, string? host)
    {
        if (LocalHost.IsMatch((host ?? "").Trim()))
        {
            return "";
        }
        foreach (char ch in name ?? "")
        {
            if (ch < 128 && char.IsLetterOrDigit(ch))
            {
                return char.ToUpperInvariant(ch).ToString();
            }
        }
        return "?";
    }

    /// <summary>
    /// The server form's error in English (vanilla: an empty host gives "No host / ip address supplied"); a port outside 1 - 65535
    /// is reported like the playground. The game itself shows vanilla's <c>NetUtil.getUriInfo</c> error and lang text.
    /// </summary>
    public static string ServerHostError(string? host)
    {
        string h = (host ?? "").Trim();
        if (h.Length == 0)
        {
            return "No host / ip address supplied";
        }
        Match m = TrailingPort.Match(LeadingIpv6.Replace(h, ""));
        if (m.Success && (!long.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long port) || port < 1 || port > 65535))
        {
            return $"Invalid port {m.Groups[1].Value} (must be 1 - 65535).";
        }
        return "";
    }

    /// <summary>Vanilla's public list order (GuiScreenPublicServers.popCells): players descending, empty default-named servers last; stable.</summary>
    public static int[] PublicServerOrder(IReadOnlyList<UixPublicServerInfo> servers)
    {
        ArgumentNullException.ThrowIfNull(servers);
        static int Key(UixPublicServerInfo e) => e.Players + (e.Players == 0 && e.Name == DefaultServerName ? -1 : 0);
        return StableSort(Enumerable.Range(0, servers.Count).ToArray(), (a, b) => Key(servers[b]).CompareTo(Key(servers[a])));
    }

    /// <summary>
    /// Vanilla's public filter (GuiScreenPublicServers.updateFilter): each switch hides its kind; "open for all" covers entries with
    /// neither password nor whitelist; the search matches the name ignoring case.
    /// </summary>
    public static bool PublicServerVisible(UixPublicServerInfo server, UixPublicFilters filters, string? search)
    {
        ArgumentNullException.ThrowIfNull(server);
        if ((!filters.Password && server.Password) || (!filters.Whitelisted && server.Whitelisted) || (!filters.Modded && server.ModCount > 0)
            || (!filters.OpenForAll && !server.Password && !server.Whitelisted))
        {
            return false;
        }
        string q = (search ?? "").Trim();
        return q.Length == 0 || Contains(server.Name, q);
    }

    /// <summary>Vanilla's detail line of a public row in English: "{p}/{max} players online[, password protected][, modded][, whitelisted]".</summary>
    public static string PublicServerDetail(UixPublicServerInfo server)
    {
        ArgumentNullException.ThrowIfNull(server);
        var parts = new List<string> { $"{server.Players}/{server.MaxPlayers} players online" };
        if (server.Password)
        {
            parts.Add("password protected");
        }
        if (server.ModCount > 0)
        {
            parts.Add("modded");
        }
        if (server.Whitelisted)
        {
            parts.Add("whitelisted");
        }
        return string.Join(", ", parts);
    }

    /// <summary>How many mod ids vanilla's server view lists: all, or <see cref="UixWorldsPublicLayout.MaxListedMods"/> above the threshold.</summary>
    public static int PublicModsShown(int modCount)
    {
        int n = Math.Max(0, modCount);
        return n > UixWorldsPublicLayout.ModListThreshold ? Math.Min(n, UixWorldsPublicLayout.MaxListedMods) : n;
    }

    /// <summary>Vanilla GuiScreenPublicServerView's mod line in English: none = "Vanilla"; above the threshold the first ids + " and N more".</summary>
    public static string PublicModsLine(IReadOnlyList<string> modIds)
    {
        ArgumentNullException.ThrowIfNull(modIds);
        if (modIds.Count == 0)
        {
            return "Vanilla";
        }
        int shown = PublicModsShown(modIds.Count);
        int more = modIds.Count - shown;
        return string.Join(", ", modIds.Take(shown)) + (more > 0 ? $" and {more} more" : "");
    }

    /// <summary>
    /// Keyboard selection in a list of <paramref name="count"/> rows: <paramref name="toEnd"/> -1 / 1 jumps to the first / last row, else
    /// <paramref name="delta"/> moves from <paramref name="current"/> (no selection starts at the first row), clamped. -1 for an empty list.
    /// </summary>
    public static int MoveSelection(int current, int count, int delta, int toEnd = 0)
    {
        if (count <= 0)
        {
            return -1;
        }
        if (toEnd != 0)
        {
            return toEnd < 0 ? 0 : count - 1;
        }
        return current < 0 || current >= count ? 0 : Math.Clamp(current + delta, 0, count - 1);
    }

    /// <summary>Whether a press on <paramref name="row"/> at <paramref name="nowMs"/> completes a double-click begun on <paramref name="lastRow"/>.</summary>
    public static bool IsDoubleClick(long lastMs, long nowMs, int lastRow, int row)
        => row >= 0 && row == lastRow && nowMs >= lastMs && nowMs - lastMs <= UixWorldsListLayout.DoubleClickMs;

    private static bool Contains(string? text, string query)
        => text is not null && text.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static int[] StableSort(int[] list, Comparison<int> cmp)
        => list.Select((value, order) => (value, order))
            .OrderBy(x => x, Comparer<(int value, int order)>.Create((a, b) =>
            {
                int c = cmp(a.value, b.value);
                return c != 0 ? c : a.order.CompareTo(b.order);
            }))
            .Select(x => x.value)
            .ToArray();
}

/// <summary>
/// What the Worlds window remembers between openings (decisions 2 + 4; vanilla stores neither): the mode
/// (<see cref="UixWorldsMode"/>) and both sorts. Stored as <see cref="FileName"/> in ModConfig. <see cref="Parse"/> never throws:
/// comments / trailing commas allowed, unknown or out-of-range values fall back to the defaults.
/// </summary>
public sealed record UixWorldsPrefs(int Mode, int WorldSort, int ServerSort)
{
    public const string FileName = "betteruix-worlds.json";

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>Singleplayer, last played, saved order (vanilla's look on first open).</summary>
    public static UixWorldsPrefs Default { get; } = new(UixWorldsMode.Singleplayer, UixWorldSort.LastPlayed, UixServerSort.SavedOrder);

    public static UixWorldsPrefs Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, DocumentOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Default;
            }
            JsonElement root = doc.RootElement;
            return new UixWorldsPrefs(
                Read(root, "mode", UixWorldsMode.Singleplayer, UixWorldsMode.Multiplayer, Default.Mode),
                Read(root, "worldSort", UixWorldSort.LastPlayed, UixWorldSort.Size, Default.WorldSort),
                Read(root, "serverSort", UixServerSort.SavedOrder, UixServerSort.Name, Default.ServerSort));
        }
        catch (JsonException)
        {
            return Default;
        }
    }

    public string Serialize()
    {
        var root = new JsonObject
        {
            ["mode"] = Mode,
            ["worldSort"] = WorldSort,
            ["serverSort"] = ServerSort,
        };
        return root.ToJsonString(WriteOptions);
    }

    private static int Read(JsonElement root, string name, int min, int max, int fallback)
    {
        foreach (JsonProperty p in root.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Number
                && p.Value.TryGetInt32(out int v) && v >= min && v <= max)
            {
                return v;
            }
        }
        return fallback;
    }
}
