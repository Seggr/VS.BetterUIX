using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the mod manager layout of BetterMods' Mods screen ("Installed mods"; user-approved variant C of the playground
/// mockup <c>js/views/mockups/modmanager.js</c>, card <c>mm-c</c>, 2026-12-06): a title bar, a header row (heading, update status,
/// Update all, Find New Mods), a profile sidebar on the left (profiles as a vertical list, New profile, the viewed-profile hint,
/// Apply Profile, Export profile, Import profile), the main area (toolbar, filter chips, BetterMods' notices, the mod list well and
/// its scrollbar) and a status bar strip at the bottom. Gated by <see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/> (it evolves
/// that restyle; a window too small for it keeps the paint-only restyle). Playground mirror: <c>MODS_MANAGER</c> in
/// <c>js/mainmenu-mods-consts.js</c>.
/// <para>
/// All lengths are unscaled. Rects are in the coordinates of the dialog's content box (vanilla <c>dialogBase</c>: origin at the
/// content's top left, the background padding around it), so the title bar starts at negative coordinates.
/// </para>
/// </summary>
public static class UixModManagerLayout
{
    /// <summary>Title bar height (the themed dialogs' <see cref="UixDialogShellLayout.TitleBarHeight"/>).</summary>
    public const double TitleBarHeight = 26;

    /// <summary>Gap between the title bar and the header row.</summary>
    public const double ContentGap = 6;

    /// <summary>Header row height (heading, update status, Update all, Find New Mods).</summary>
    public const double HeaderHeight = 28;

    /// <summary>Gap between the blocks (rows, sidebar, list).</summary>
    public const double Gap = 8;

    public const double SidebarWidth = 184;

    /// <summary>Gap between the sidebar and the main area (its divider sits in the middle).</summary>
    public const double SidebarGap = 12;

    /// <summary>Height of the sm controls (buttons, filter input, toolbar).</summary>
    public const double ControlHeight = 28;

    public const double ChipRowHeight = 26;

    /// <summary>Gap between two chips.</summary>
    public const double ChipGap = 8;

    public const double StatusBarHeight = 30;

    /// <summary>
    /// Preferred filter width. On a narrow toolbar the filter shrinks first, down to <see cref="MinFilterWidth"/>; below that the
    /// count label gives way (down to 0) so the filter keeps <see cref="MinFilterWidth"/>; only when the bulk box, the sort button
    /// and the gaps alone leave less than <see cref="MinFilterWidth"/> does the filter go below it (see <see cref="Toolbar"/>).
    /// </summary>
    public const double FilterWidth = 240;

    /// <summary>Narrowest filter the toolbar keeps while the count label can still give way (see <see cref="FilterWidth"/>).</summary>
    public const double MinFilterWidth = 120;

    /// <summary>Gap between the list well and its scrollbar (vanilla <c>ElementStdBounds.VerticalScrollbar</c>).</summary>
    public const double ScrollbarGap = 3;

    /// <summary>
    /// The title bar's close button (square): the compact close of the shared recipe (<c>UixCloseButtonStyles.CompactSize</c> 20,
    /// was 22), its hit padded to 24 by <see cref="CloseHitSlop"/> (ST-03, D27). Placed by <see cref="WindowCloseRect"/> (the Worlds /
    /// Settings rule since 2026-12-08; was 3 in from the bar's top right).
    /// </summary>
    public const double CloseButtonSize = 20;

    /// <summary>Hit slop around the close button: (24 - 20) / 2.</summary>
    public const float CloseHitSlop = 2f;

    /// <summary>One profile in the sidebar list.</summary>
    public const double ProfileItemHeight = 30;

    public const double ProfileItemGap = 2;

    /// <summary>The sidebar's group label ("Profiles").</summary>
    public const double GroupLabelHeight = 18;

    /// <summary>Gap between the sidebar's rows.</summary>
    public const double SidebarRowGap = 6;

    /// <summary>Gap between two buttons of a packed row (header, status bar).</summary>
    public const double ButtonGap = 6;

    /// <summary>Horizontal padding of a text button (label to frame).</summary>
    public const double ButtonPadX = 12;

    /// <summary>Width of the toolbar's count label ("6 of 11 on").</summary>
    public const double CountWidth = 140;

    /// <summary>BetterMods' bulk on/off checkbox (its <c>GuiElementBulkToggle.UnscaledSize</c>).</summary>
    public const double BulkToggleSize = 25;

    /// <summary>The list must keep at least this height, or the screen keeps the paint-only restyle.</summary>
    public const double MinListHeight = 120;

    /// <summary>The main area (toolbar, chips, list) must keep at least this width.</summary>
    public const double MinMainWidth = 380;

    /// <summary>Narrowest content box the layout is used for.</summary>
    public const double MinContentWidth = SidebarWidth + SidebarGap + MinMainWidth;

    /// <summary>
    /// The frame of the window for a content box of <paramref name="contentWidth"/> x <paramref name="contentHeight"/> with the dialog
    /// background's padding around it (<paramref name="padLeft"/>, <paramref name="padTop"/>, <paramref name="padRight"/>),
    /// <paramref name="noticesHeight"/> of BetterMods notices between the chips and the list (0 = none) and a list scrollbar
    /// <paramref name="scrollbarWidth"/> wide.
    /// </summary>
    public static UixModManagerFrame Compute(double contentWidth, double contentHeight, double padLeft, double padTop, double padRight,
        double noticesHeight, double scrollbarWidth)
    {
        double w = Math.Max(0, Finite(contentWidth));
        double h = Math.Max(0, Finite(contentHeight));
        double pl = Math.Max(0, Finite(padLeft));
        double pt = Math.Max(0, Finite(padTop));
        double pr = Math.Max(0, Finite(padRight));
        double notices = Math.Max(0, Finite(noticesHeight));
        double sb = Math.Max(0, Finite(scrollbarWidth));

        UixRect titleBar = R(-pl, -pt, w + pl + pr, TitleBarHeight);
        UixRect close = WindowCloseRect(w + pl + pr).Offset((float)-pl, (float)-pt);
        double top = ContentTop(padTop);
        UixRect header = R(0, top, w, HeaderHeight);

        double bodyTop = header.Bottom + Gap;
        UixRect statusBar = R(0, h - StatusBarHeight, w, StatusBarHeight);
        double bodyBottom = Math.Max(bodyTop, statusBar.Y - Gap);
        UixRect sidebar = R(0, bodyTop, SidebarWidth, bodyBottom - bodyTop);

        double mainX = SidebarWidth + SidebarGap;
        double mainW = Math.Max(0, w - mainX);
        UixRect toolbar = R(mainX, bodyTop, mainW, ControlHeight);
        UixRect chips = R(mainX, toolbar.Bottom + Gap, mainW, ChipRowHeight);
        UixRect noticeRect = R(mainX, chips.Bottom + Gap, mainW, notices);
        double listTop = notices > 0 ? noticeRect.Bottom + Gap : chips.Bottom + Gap;
        double listH = Math.Max(0, bodyBottom - listTop);
        double listW = Math.Max(0, mainW - sb - ScrollbarGap);
        UixRect list = R(mainX, listTop, listW, listH);
        UixRect scrollbar = R(list.Right + ScrollbarGap, listTop, sb, listH);
        double dividerX = SidebarWidth + SidebarGap / 2;
        UixRect divider = R(dividerX, bodyTop, 1, bodyBottom - bodyTop);
        return new UixModManagerFrame(titleBar, close, header, sidebar, divider, toolbar, chips, noticeRect, list, scrollbar, statusBar);
    }

    /// <summary>Where the header row starts: below the title bar, which hangs <paramref name="padTop"/> into the background padding.</summary>
    public static double ContentTop(double padTop) => Math.Max(0, TitleBarHeight - Math.Max(0, Finite(padTop)) + ContentGap);

    /// <summary>
    /// The window's close button (unscaled, relative to the window's top left, i.e. the dialog background's) for a window
    /// <paramref name="windowWidth"/> wide: the shared compact close (<see cref="CloseButtonSize"/> 20, whole units) centred on vanilla's
    /// title-bar close icon rect at scale 1 (<see cref="UixWorldMapFrameLayout.CloseIconRect"/>) - the placement rule of the Worlds window
    /// and the converted title bars (Settings), so the Mods window's X sits where theirs does: 28 in from the right edge, 4 down.
    /// </summary>
    public static UixRect WindowCloseRect(double windowWidth)
    {
        UixRect icon = UixWorldMapFrameLayout.CloseIconRect(Math.Max(0, Finite(windowWidth)), 1f);
        return UixCloseButtonStyles.CompactRect(icon.CenterX, icon.CenterY, 1f);
    }

    /// <summary>
    /// The click area for another mod's close X placed on this layout's close spot (BetterMods' own X, moved by the mod manager
    /// layout): a <see cref="UixCloseButtonStyles.MinHit"/> (24) square centred on <paramref name="close"/> (the drawn compact close,
    /// <see cref="Compute"/>'s <c>Close</c>), so the 20 drawn square sits where BetterUIX's own close would and the hit meets D27.
    /// Same coordinates as <paramref name="close"/>.
    /// </summary>
    public static UixRect OwnCloseHitRect(UixRect close)
    {
        float hit = UixCloseButtonStyles.MinHit;
        return new UixRect(close.CenterX - hit / 2f, close.CenterY - hit / 2f, hit, hit);
    }

    /// <summary>
    /// The title bar BetterUIX adds over an arrangement it did not lay out itself (BetterMods' native mod manager layout, or BetterMods'
    /// classic arrangement when the window is too small for <see cref="Compute"/>), so the Mods window has the title bar and close X of
    /// the Worlds and Settings windows. The window grows by <see cref="UixModsTitleStrip.Shift"/> at the top (= <see cref="ContentTop"/>
    /// of the background's <paramref name="padTop"/>: the content box, and everything BetterMods placed in it, moves down as one block,
    /// so its header row starts at the same window y as <see cref="Compute"/>'s); the title bar and the close are in window coordinates.
    /// </summary>
    public static UixModsTitleStrip TitleStrip(double windowWidth, double padTop)
    {
        double w = Math.Max(0, Finite(windowWidth));
        return new UixModsTitleStrip(ContentTop(padTop), R(0, 0, w, TitleBarHeight), WindowCloseRect(w));
    }

    /// <summary>
    /// True when a window <paramref name="windowHeight"/> tall, grown by <paramref name="shift"/> (<see cref="TitleStrip"/>) and centred
    /// vertically on a screen <paramref name="screenHeight"/> tall (all unscaled), keeps at least <paramref name="minMargin"/> above and
    /// below it (the main menu's bottom bar). False for any non-finite input; a negative shift or margin counts as 0.
    /// </summary>
    public static bool TitleStripFits(double windowHeight, double shift, double screenHeight, double minMargin)
    {
        if (!double.IsFinite(windowHeight) || !double.IsFinite(shift) || !double.IsFinite(screenHeight) || !double.IsFinite(minMargin))
        {
            return false;
        }
        return Math.Max(0, windowHeight) + Math.Max(0, shift) <= screenHeight - 2 * Math.Max(0, minMargin);
    }

    /// <summary>
    /// The close X when the window cannot grow by the title strip (<see cref="TitleStripFits"/> false, or a background that is not
    /// fixed-size): the compact close (<see cref="CloseButtonSize"/>) laid over the window's top right corner, at the top edge, centred
    /// in the right padding column (<paramref name="padRight"/>, at least the button wide) so it stays clear of what BetterMods places
    /// in the content box. Window coordinates (unscaled, whole units).
    /// </summary>
    public static UixRect OverlayCloseRect(double windowWidth, double padRight)
    {
        double w = Math.Max(0, Finite(windowWidth));
        double column = Math.Max(Math.Max(0, Finite(padRight)), CloseButtonSize);
        double x = w - column + Math.Floor((column - CloseButtonSize) / 2);
        return R(x, 0, CloseButtonSize, CloseButtonSize);
    }

    /// <summary>
    /// True when the layout is used for this content box: wide enough for the sidebar and a usable main area, and the list keeps
    /// <see cref="MinListHeight"/>. Otherwise the screen keeps the paint-only restyle (BetterMods' own arrangement).
    /// </summary>
    public static bool Fits(double contentWidth, double contentHeight, double padTop, double noticesHeight)
    {
        if (!double.IsFinite(contentWidth) || !double.IsFinite(contentHeight) || contentWidth < MinContentWidth)
        {
            return false;
        }
        UixModManagerFrame f = Compute(contentWidth, contentHeight, 0, padTop, 0, noticesHeight, 0);
        // The sidebar must still show at least one profile (the list scrolls) next to its buttons and a two-line hint.
        UixModSidebarLayout side = Sidebar(f.Sidebar, 2, FitHintHeight);
        return f.List.Height >= MinListHeight && side.Profiles.Height >= ProfileItemHeight;
    }

    /// <summary>The hint height <see cref="Fits"/> reserves (two xs lines).</summary>
    public const double FitHintHeight = 32;

    /// <summary>
    /// The sidebar's parts for <paramref name="profileCount"/> profiles and a hint of <paramref name="hintHeight"/>: the group label at
    /// the top, the profile list under it (as tall as its items, at most down to New profile), New profile right under the list, and
    /// the hint, Apply Profile, Export profile and Import profile stacked at the bottom.
    /// </summary>
    public static UixModSidebarLayout Sidebar(UixRect sidebar, int profileCount, double hintHeight)
    {
        double x = sidebar.X;
        double w = sidebar.Width;
        double hint = Math.Max(0, Finite(hintHeight));
        double bottom = sidebar.Bottom;
        UixRect import = R(x, bottom - ControlHeight, w, ControlHeight);
        UixRect export = R(x, import.Y - SidebarRowGap - ControlHeight, w, ControlHeight);
        UixRect apply = R(x, export.Y - SidebarRowGap - ControlHeight, w, ControlHeight);
        UixRect hintRect = R(x, apply.Y - (hint > 0 ? SidebarRowGap + hint : 0), w, hint);

        UixRect label = R(x, sidebar.Y, w, GroupLabelHeight);
        double listTop = label.Bottom + SidebarRowGap;
        double listMax = Math.Max(0, hintRect.Y - SidebarRowGap - ControlHeight - SidebarRowGap - listTop);
        double listH = Math.Min(ProfileListHeight(profileCount), listMax);
        UixRect profiles = R(x, listTop, w, listH);
        UixRect newProfile = R(x, profiles.Bottom + SidebarRowGap, w, ControlHeight);
        return new UixModSidebarLayout(label, profiles, newProfile, hintRect, apply, export, import);
    }

    /// <summary>Height of <paramref name="count"/> profile items with their gaps (no trailing gap).</summary>
    public static double ProfileListHeight(int count)
        => count <= 0 ? 0 : count * ProfileItemHeight + (count - 1) * ProfileItemGap;

    /// <summary>The <paramref name="index"/>th profile item, list-local, scrolled up by <paramref name="scroll"/>.</summary>
    public static UixRect ProfileItem(int index, double width, double scroll)
        => R(0, index * (ProfileItemHeight + ProfileItemGap) - scroll, width, ProfileItemHeight);

    /// <summary>The profile under list-local <paramref name="y"/> (scrolled by <paramref name="scroll"/>), or -1 (gaps and past the end).</summary>
    public static int ProfileIndexAt(double y, double scroll, int count)
    {
        if (!double.IsFinite(y) || count <= 0)
        {
            return -1;
        }
        double at = y + Math.Max(0, Finite(scroll));
        if (at < 0)
        {
            return -1;
        }
        double pitch = ProfileItemHeight + ProfileItemGap;
        int index = (int)Math.Floor(at / pitch);
        if (index >= count || at - index * pitch >= ProfileItemHeight)
        {
            return -1;
        }
        return index;
    }

    /// <summary>
    /// The toolbar's parts: the filter at the left, the sort button after it (<paramref name="sortWidth"/>, never shrunk), BetterMods'
    /// bulk checkbox at the right end and the count label right-aligned before it, <see cref="Gap"/> between neighbours. The width left
    /// for filter + count (toolbar minus bulk box, sort and three gaps) is shared in this order:
    /// <list type="number">
    /// <item>The count label takes its preferred width (<see cref="CountWidth"/>, at most a third of the toolbar); the filter takes the
    /// rest, capped at <see cref="FilterWidth"/>, as long as that rest is at least <see cref="MinFilterWidth"/>.</item>
    /// <item>Otherwise the filter stays at <see cref="MinFilterWidth"/> and the count label shrinks to what is left (down to 0).</item>
    /// <item>Last resort, when even a zero-wide count leaves less than <see cref="MinFilterWidth"/>: the count is 0 wide and the filter
    /// takes what is left (down to 0).</item>
    /// </list>
    /// Filter, sort, count and bulk never overlap while the toolbar holds the bulk box, the sort button and the gaps.
    /// </summary>
    public static UixModToolbarLayout Toolbar(UixRect toolbar, double sortWidth)
    {
        double sort = Math.Max(0, Finite(sortWidth));
        UixRect bulk = R(toolbar.Right - BulkToggleSize, toolbar.Y + (toolbar.Height - BulkToggleSize) / 2, BulkToggleSize, BulkToggleSize);
        double shared = toolbar.Width - BulkToggleSize - sort - 3 * Gap;
        double preferredCount = Math.Min(CountWidth, Math.Max(0, toolbar.Width / 3));
        double filterW;
        double countW;
        if (shared - preferredCount >= MinFilterWidth)
        {
            countW = preferredCount;
            filterW = Math.Min(FilterWidth, shared - preferredCount);
        }
        else if (shared >= MinFilterWidth)
        {
            filterW = MinFilterWidth;
            countW = shared - MinFilterWidth;
        }
        else
        {
            countW = 0;
            filterW = Math.Max(0, shared);
        }
        UixRect count = R(bulk.X - Gap - countW, toolbar.Y, countW, toolbar.Height);
        UixRect filter = R(toolbar.X, toolbar.Y, filterW, toolbar.Height);
        UixRect sortRect = R(filter.Right + Gap, toolbar.Y, sort, toolbar.Height);
        return new UixModToolbarLayout(filter, sortRect, count, bulk);
    }

    /// <summary>
    /// Packs items of <paramref name="widths"/> from the right end of <paramref name="row"/> leftwards (the first width is the
    /// rightmost), <paramref name="gap"/> apart, each <paramref name="height"/> tall and vertically centred. Returns the rects in the
    /// order of <paramref name="widths"/>.
    /// </summary>
    public static IReadOnlyList<UixRect> PackRight(UixRect row, IReadOnlyList<double> widths, double gap, double height)
    {
        ArgumentNullException.ThrowIfNull(widths);
        var rects = new UixRect[widths.Count];
        double right = row.Right;
        double h = Math.Max(0, Finite(height));
        double y = row.Y + (row.Height - h) / 2;
        for (int i = 0; i < widths.Count; i++)
        {
            double w = Math.Max(0, Finite(widths[i]));
            rects[i] = R(right - w, y, w, h);
            right -= w + Math.Max(0, Finite(gap));
        }
        return rects;
    }

    /// <summary>Packs items of <paramref name="widths"/> from the left of <paramref name="row"/> rightwards (see <see cref="PackRight"/>).</summary>
    public static IReadOnlyList<UixRect> PackLeft(UixRect row, IReadOnlyList<double> widths, double gap, double height)
    {
        ArgumentNullException.ThrowIfNull(widths);
        var rects = new UixRect[widths.Count];
        double x = row.X;
        double h = Math.Max(0, Finite(height));
        double y = row.Y + (row.Height - h) / 2;
        for (int i = 0; i < widths.Count; i++)
        {
            double w = Math.Max(0, Finite(widths[i]));
            rects[i] = R(x, y, w, h);
            x += w + Math.Max(0, Finite(gap));
        }
        return rects;
    }

    /// <summary>
    /// How many of the chips (widths in order) fit into <paramref name="rowWidth"/> with <see cref="ChipGap"/> between them: the row
    /// shows a prefix of the chips, never a partial chip.
    /// </summary>
    public static int ChipsThatFit(IReadOnlyList<double> widths, double rowWidth)
    {
        ArgumentNullException.ThrowIfNull(widths);
        double x = 0;
        for (int i = 0; i < widths.Count; i++)
        {
            double w = Math.Max(0, Finite(widths[i]));
            if (x + w > rowWidth + 1e-6)
            {
                return i;
            }
            x += w + ChipGap;
        }
        return widths.Count;
    }

    /// <summary>A text button's width: the label's advance plus <see cref="ButtonPadX"/> on both sides, rounded up.</summary>
    public static double ButtonWidth(double labelWidth) => Math.Ceiling(Math.Max(0, Finite(labelWidth)) + 2 * ButtonPadX);

    /// <summary>NaN and infinities become 0 (shared by the mod manager's layout classes).</summary>
    internal static double Finite(double v) => double.IsFinite(v) ? v : 0;

    private static UixRect R(double x, double y, double w, double h) => new((float)x, (float)y, (float)Math.Max(0, w), (float)Math.Max(0, h));
}

/// <summary>The window frame of the mod manager layout (content-box coordinates, unscaled).</summary>
public sealed record UixModManagerFrame(
    UixRect TitleBar,
    UixRect Close,
    UixRect Header,
    UixRect Sidebar,
    UixRect Divider,
    UixRect Toolbar,
    UixRect Chips,
    UixRect Notices,
    UixRect List,
    UixRect Scrollbar,
    UixRect StatusBar);

/// <summary>
/// The title strip over an arrangement BetterUIX did not lay out (<see cref="UixModManagerLayout.TitleStrip"/>, unscaled): how far the
/// content box moves down (the window grows by the same), and the title bar and close rects in window coordinates.
/// </summary>
public sealed record UixModsTitleStrip(double Shift, UixRect TitleBar, UixRect Close);

/// <summary>The sidebar's parts (content-box coordinates, unscaled).</summary>
public sealed record UixModSidebarLayout(
    UixRect GroupLabel,
    UixRect Profiles,
    UixRect NewProfile,
    UixRect Hint,
    UixRect Apply,
    UixRect Export,
    UixRect Import);

/// <summary>The toolbar's parts (content-box coordinates, unscaled).</summary>
public sealed record UixModToolbarLayout(UixRect Filter, UixRect Sort, UixRect Count, UixRect Bulk);

/// <summary>
/// One mod row of the list (variant C row: icon, name with the type / Core / update badges over "author - description", the overflow
/// menu button, the version picker or label, the switch). Cell-local, unscaled, measured from the cell's OUTER top left. The switch
/// column is exactly vanilla's on/off click zone (<c>GuiElementModCell</c>: right of <c>InnerWidth - 40</c>), so a click there still
/// goes to vanilla's / BetterMods' toggle. Playground mirror: <c>MODS_ROW</c>.
/// </summary>
public static class UixModRowLayout
{
    /// <summary>Outer row height.</summary>
    public const double RowHeight = 52;

    /// <summary>Vertical gap between two rows (the cell list's spacing).</summary>
    public const double RowGap = 4;

    public const double IconSize = 40;

    /// <summary>Left padding before the icon.</summary>
    public const double PadLeft = 6;

    /// <summary>Gap between the row's columns.</summary>
    public const double ColumnGap = 10;

    /// <summary>The overflow menu button (square, ghost).</summary>
    public const double MenuSize = 28;

    /// <summary>The version column (picker or label, right-aligned in it).</summary>
    public const double VersionWidth = 64;

    /// <summary>Height of the version picker trigger.</summary>
    public const double VersionHeight = 22;

    /// <summary>Horizontal padding inside the version trigger, and the chevron column of a picker.</summary>
    public const double VersionPadX = 6;

    public const double VersionChevronColumn = 14;

    /// <summary>The switch column: vanilla's on/off click zone (<c>GuiElementMainMenuCell.unscaledRightBoxWidth</c>).</summary>
    public const double SwitchColumn = 40;

    /// <summary>Distance of the title line's and the second line's centres from the row's middle.</summary>
    public const double LineOffset = 9;

    /// <summary>Height of a badge on the title line, its horizontal padding and the gap before it.</summary>
    public const double BadgeHeight = 16;

    public const double BadgePadX = 6;
    public const double BadgeGap = 6;

    /// <summary>
    /// Clear space between a row's icon buttons (BetterMods' <c>ModCardButton.Icon</c>, <see cref="IconButton"/>) and between the
    /// nearest one and the "more" button (BetterMods' <c>ModManagerLayoutRules.RowIconButtonGap</c>).
    /// </summary>
    public const double IconButtonGap = 6;

    /// <summary>
    /// The cell's fixed (inner) height for the row: <see cref="RowHeight"/> minus the cell's vertical padding on both sides (the cell
    /// list adds it back around the cell).
    /// </summary>
    public static double CellFixedHeight(double cellPaddingY) => Math.Max(1, RowHeight - 2 * Math.Max(0, Finite(cellPaddingY)));

    /// <summary>
    /// The row's parts for a cell <paramref name="outerWidth"/> x <paramref name="outerHeight"/> with horizontal padding
    /// <paramref name="padX"/> (NaN / infinite inputs count as 0).
    /// </summary>
    public static UixModRowParts Compute(double outerWidth, double outerHeight, double padX)
    {
        double w = Math.Max(0, Finite(outerWidth));
        double h = Math.Max(0, Finite(outerHeight));
        double split = ClickSplit(w, padX);
        UixRect sw = R(split, 0, SwitchColumn, h);
        UixRect version = R(split - ColumnGap - VersionWidth, (h - VersionHeight) / 2, VersionWidth, VersionHeight);
        UixRect menu = R(version.X - ColumnGap - MenuSize, (h - MenuSize) / 2, MenuSize, MenuSize);
        UixRect icon = R(PadLeft, (h - IconSize) / 2, IconSize, IconSize);
        double textX = icon.Right + ColumnGap;
        UixRect text = R(textX, 0, Math.Max(0, menu.X - ColumnGap - textX), h);
        return new UixModRowParts(icon, text, menu, version, sw, h / 2 - LineOffset, h / 2 + LineOffset);
    }

    /// <summary>Where vanilla splits a row click: right of it toggles the mod (outer-local x).</summary>
    public static double ClickSplit(double outerWidth, double padX)
        => Math.Max(0, Finite(outerWidth) - 2 * Math.Max(0, Finite(padX))) - SwitchColumn;

    private static double Finite(double v) => UixModManagerLayout.Finite(v);

    /// <summary>
    /// The version trigger inside its column, right-aligned: label <paramref name="textWidth"/> plus padding (and the chevron column
    /// for a picker), never wider than the column.
    /// </summary>
    public static UixRect VersionTrigger(UixRect column, double textWidth, bool picker)
    {
        double w = Math.Min(column.Width, Math.Ceiling(Math.Max(0, textWidth) + 2 * VersionPadX + (picker ? VersionChevronColumn : 0)));
        return R(column.Right - w, column.Y, w, column.Height);
    }

    /// <summary>
    /// The version picker's hit rect (cell-local, unscaled; ST-03, D27): the 22-tall <paramref name="trigger"/> grown evenly to at
    /// least <see cref="UixCloseButtonStyles.MinHit"/> 24 on each axis (<see cref="UixCloseButtonStyles.HitRect"/> at scale 1), never
    /// smaller than drawn, and kept within half a <see cref="ColumnGap"/> of its <paramref name="column"/> (slid inward rather than
    /// cut when a narrow right-aligned trigger would cross that line) so it never reaches the "more" button or the switch column
    /// (vanilla's on/off zone). The trigger lies inside the column (<see cref="VersionTrigger"/>). The hover ring and the click
    /// both test it; BetterMods' picker
    /// still anchors on the drawn trigger.
    /// </summary>
    public static UixRect VersionHit(UixRect trigger, UixRect column)
    {
        if (trigger.Width <= 0f || trigger.Height <= 0f)
        {
            return trigger;
        }
        UixRect hit = UixCloseButtonStyles.HitRect(trigger, 1f);
        float half = (float)(ColumnGap / 2);
        float minX = column.X - half;
        float maxX = column.Right + half;
        // A narrow right-aligned trigger would grow past maxX: slide the hit left instead of cutting it below 24.
        float x = Math.Clamp(hit.X, minX, Math.Max(minX, maxX - hit.Width));
        float left = Math.Min(x, trigger.X);
        float right = Math.Max(Math.Min(x + hit.Width, maxX), trigger.Right);
        return new UixRect(left, hit.Y, right - left, hit.Height);
    }

    /// <summary>A badge's width for a label <paramref name="textWidth"/> wide.</summary>
    public static double BadgeWidth(double textWidth) => Math.Ceiling(Math.Max(0, textWidth) + 2 * BadgePadX);

    /// <summary>
    /// A row's <paramref name="index"/>-th icon button (0 = nearest the "more" button; a negative index counts as 0): the "more"
    /// button's square (<c>mods.cardbutton.icon</c>, <see cref="MenuSize"/>), packed to its left <see cref="IconButtonGap"/> apart. Its
    /// place is fixed whether or not the row shows a "more" button (as BetterMods places it on its compact rows).
    /// </summary>
    public static UixRect IconButton(UixModRowParts parts, int index)
    {
        ArgumentNullException.ThrowIfNull(parts);
        int i = Math.Max(0, index);
        UixRect menu = parts.Menu;
        return R(menu.X - (i + 1) * (MenuSize + IconButtonGap), menu.Y, MenuSize, MenuSize);
    }

    /// <summary>
    /// <paramref name="parts"/> with the text column ending <see cref="ColumnGap"/> left of the leftmost of <paramref name="count"/> icon
    /// buttons (<see cref="IconButton"/>; never negative); the same parts for none.
    /// </summary>
    public static UixModRowParts WithIconButtons(UixModRowParts parts, int count)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (count <= 0)
        {
            return parts;
        }
        UixRect leftmost = IconButton(parts, count - 1);
        UixRect text = parts.Text;
        return parts with { Text = R(text.X, text.Y, Math.Max(0, leftmost.X - ColumnGap - text.X), text.Height) };
    }

    private static UixRect R(double x, double y, double w, double h) => new((float)x, (float)y, (float)Math.Max(0, w), (float)Math.Max(0, h));
}

/// <summary>A row's parts (cell-local, outer origin, unscaled) and the centre lines of its two text lines.</summary>
public sealed record UixModRowParts(UixRect Icon, UixRect Text, UixRect Menu, UixRect Version, UixRect Switch, double TitleCentreY, double SubCentreY);

/// <summary>The single-select filter chips above the mod list.</summary>
public enum UixModChip
{
    All,
    Enabled,
    Disabled,
    Updates,
    Code,
    Content,
}

/// <summary>What the chips need to know about one mod row.</summary>
public readonly record struct UixModFacts(bool Enabled, bool HasUpdate, bool IsCode, bool IsContent);

/// <summary>
/// The filter chips' logic (pure): which rows a chip shows, the count on each chip, single selection, and the bulk checkbox's
/// tri-state. BetterMods' own filter (text) and sort run first; the chip narrows what they return.
/// </summary>
public static class UixModListFilter
{
    /// <summary>Every chip in display order.</summary>
    public static readonly IReadOnlyList<UixModChip> Chips = Enum.GetValues<UixModChip>();

    /// <summary>True when the chip shows the row.</summary>
    public static bool Matches(UixModChip chip, in UixModFacts mod) => chip switch
    {
        UixModChip.Enabled => mod.Enabled,
        UixModChip.Disabled => !mod.Enabled,
        UixModChip.Updates => mod.HasUpdate,
        UixModChip.Code => mod.IsCode,
        UixModChip.Content => mod.IsContent,
        _ => true,
    };

    /// <summary>The rows of <paramref name="items"/> the chip shows, in order.</summary>
    public static List<T> Apply<T>(IEnumerable<T> items, Func<T, UixModFacts> facts, UixModChip chip)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(facts);
        return chip == UixModChip.All ? items.ToList() : items.Where(i => Matches(chip, facts(i))).ToList();
    }

    /// <summary>The count of every chip (index = <see cref="UixModChip"/> value).</summary>
    public static int[] Counts(IEnumerable<UixModFacts> mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        var counts = new int[Chips.Count];
        foreach (UixModFacts m in mods)
        {
            foreach (UixModChip chip in Chips)
            {
                if (Matches(chip, m))
                {
                    counts[(int)chip]++;
                }
            }
        }
        return counts;
    }

    /// <summary>
    /// Single selection: clicking a chip selects it; clicking the selected chip keeps it selected (one chip is always selected, All
    /// being the "no filter" chip).
    /// </summary>
    public static UixModChip Select(UixModChip current, UixModChip clicked) => Enum.IsDefined(clicked) ? clicked : current;

    /// <summary>The bulk checkbox's state for <paramref name="on"/> of <paramref name="total"/> switchable rows.</summary>
    public static UixTriState BulkState(int on, int total)
    {
        if (total <= 0 || on <= 0)
        {
            return UixTriState.None;
        }
        return on >= total ? UixTriState.All : UixTriState.Some;
    }
}

/// <summary>A tri-state checkbox: none, some (indeterminate) or all checked.</summary>
public enum UixTriState
{
    None,
    Some,
    All,
}

/// <summary>What a BetterMods card button does, from its kind or its label (BetterMods 1.2.x <c>ModCardContent</c>).</summary>
public enum UixModCardActionKind
{
    Other,
    Settings,
    OpenPage,
    AddShortcut,
    Update,
    FixDependencies,

    /// <summary>Copies the Steam launch options (menu only; in BetterMods' order, after the actions above).</summary>
    CopySteamOptions,

    /// <summary>Deletes the unused versions of a mod, after a question (menu only; in BetterMods' order, after the actions above).</summary>
    PurgeVersions,
}

/// <summary>
/// Sorting BetterMods' card buttons into the row: framed buttons (actions) go into the row's overflow menu, bare labels
/// ("1.2.7 available", "Updating...") become badges. BetterMods translates its labels, so what it says about a button without a
/// language (<see cref="UixModsScreenContract.ModCardButtonActionKind"/> and its neighbours) goes first; the English label is the
/// fallback. Pure.
/// </summary>
public static class UixModCardActions
{
    public const string SettingsLabel = "Settings";
    public const string OpenPageLabel = "Open mod page";
    public const string AddShortcutLabel = "Add Shortcut";
    public const string FixDependenciesLabel = "Fix dependencies";

    /// <summary>The menu entry; <see cref="CopySteamOptionsCardLabel"/> is BetterMods' shorter one for a classic card.</summary>
    public const string CopySteamOptionsLabel = "Copy Steam launch options";
    public const string CopySteamOptionsCardLabel = "Copy Steam options";
    public const string PurgeVersionsLabel = "Purge unused versions";
    public const string UpdatePrefix = "Update to ";
    public const string AvailableSuffix = " available";
    public const string UpdatingLabel = "Updating...";

    /// <summary>The action of a BetterMods <c>ModCardActionKind</c> member name, or null (any other name): the label decides then.</summary>
    public static UixModCardActionKind? MapKind(string? name) => name switch
    {
        "Update" => UixModCardActionKind.Update,
        "FixDependencies" => UixModCardActionKind.FixDependencies,
        "Settings" => UixModCardActionKind.Settings,
        "OpenPage" => UixModCardActionKind.OpenPage,
        "AddShortcut" => UixModCardActionKind.AddShortcut,
        "CopySteamOptions" => UixModCardActionKind.CopySteamOptions,
        "PurgeVersions" => UixModCardActionKind.PurgeVersions,
        _ => null,
    };

    /// <summary>The action of a button: its <paramref name="kind"/> (<see cref="MapKind"/>) when known, else what its label stands for.</summary>
    public static UixModCardActionKind Classify(UixModCardActionKind? kind, string? label) => kind ?? Classify(label);

    /// <summary>The action a label stands for.</summary>
    public static UixModCardActionKind Classify(string? label)
    {
        string l = label?.Trim() ?? "";
        if (l.Length == 0)
        {
            return UixModCardActionKind.Other;
        }
        if (l == SettingsLabel)
        {
            return UixModCardActionKind.Settings;
        }
        if (l == OpenPageLabel)
        {
            return UixModCardActionKind.OpenPage;
        }
        if (l == AddShortcutLabel)
        {
            return UixModCardActionKind.AddShortcut;
        }
        if (l == FixDependenciesLabel || l == "Fixing...")
        {
            return UixModCardActionKind.FixDependencies;
        }
        if (l is CopySteamOptionsLabel or CopySteamOptionsCardLabel)
        {
            return UixModCardActionKind.CopySteamOptions;
        }
        if (l == PurgeVersionsLabel)
        {
            return UixModCardActionKind.PurgeVersions;
        }
        if (l.StartsWith(UpdatePrefix, StringComparison.Ordinal) || l.EndsWith(AvailableSuffix, StringComparison.Ordinal) || l == UpdatingLabel)
        {
            return UixModCardActionKind.Update;
        }
        return UixModCardActionKind.Other;
    }

    /// <summary>The version a button offers: the <paramref name="version"/> BetterMods published (not blank), else the one its label names.</summary>
    public static string? UpdateVersion(string? version, string? label)
        => string.IsNullOrWhiteSpace(version) ? UpdateVersion(label) : version.Trim();

    /// <summary>Whether the button says that its update is being installed: a busy update button, or the label "Updating...".</summary>
    public static bool IsUpdating(UixModCardActionKind? kind, bool busy, string? label)
        => (busy && kind == UixModCardActionKind.Update) || label == UpdatingLabel;

    /// <summary>The version an update label names ("Update to 1.2.7" / "1.2.7 available": 1.2.7), else null.</summary>
    public static string? UpdateVersion(string? label)
    {
        string l = label?.Trim() ?? "";
        if (l.StartsWith(UpdatePrefix, StringComparison.Ordinal))
        {
            string v = l[UpdatePrefix.Length..].Trim();
            return v.Length > 0 ? v : null;
        }
        if (l.EndsWith(AvailableSuffix, StringComparison.Ordinal))
        {
            string v = l[..^AvailableSuffix.Length].Trim();
            return v.Length > 0 ? v : null;
        }
        return null;
    }

    /// <summary>
    /// Menu order: the essential actions first (update, fix dependencies), then Settings, Open mod page, Add Shortcut, then anything
    /// else in BetterMods' order.
    /// </summary>
    public static int MenuOrder(UixModCardActionKind kind) => kind switch
    {
        UixModCardActionKind.Update => 0,
        UixModCardActionKind.FixDependencies => 1,
        UixModCardActionKind.Settings => 2,
        UixModCardActionKind.OpenPage => 3,
        UixModCardActionKind.AddShortcut => 4,
        _ => 5,
    };

    /// <summary>
    /// The menu entries of a card: the framed buttons (index into <paramref name="labels"/>), stably sorted by
    /// <see cref="MenuOrder"/>. Bare labels (<paramref name="framed"/> false) are left out: they are badges.
    /// </summary>
    public static IReadOnlyList<int> MenuEntries(IReadOnlyList<string> labels, IReadOnlyList<bool> framed)
        => MenuEntries(labels, framed, Array.Empty<UixModCardActionKind?>());

    /// <summary>
    /// <see cref="MenuEntries(IReadOnlyList{string}, IReadOnlyList{bool})"/> with the buttons' known <paramref name="kinds"/>; a null or
    /// missing kind is decided by the label.
    /// </summary>
    public static IReadOnlyList<int> MenuEntries(IReadOnlyList<string> labels, IReadOnlyList<bool> framed, IReadOnlyList<UixModCardActionKind?> kinds)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(framed);
        ArgumentNullException.ThrowIfNull(kinds);
        int n = Math.Min(labels.Count, framed.Count);
        return Enumerable.Range(0, n).Where(i => framed[i])
            .OrderBy(i => MenuOrder(Classify(i < kinds.Count ? kinds[i] : null, labels[i]))).ThenBy(i => i).ToList();
    }
}

/// <summary>Texts of the mod manager layout (English defaults; the mod reads <c>betteruix:modsscreen-*</c> lang keys first).</summary>
public static class UixModManagerText
{
    public const string Title = "Mods";
    public const string FindNewMods = "Find New Mods";
    public const string Profiles = "Profiles";
    public const string NewProfile = "New profile";
    public const string ExportProfile = "Export profile";
    public const string ImportProfile = "Import profile";
    public const string ViewingApplied = "Viewing the applied profile: changes apply at once.";
    public const string ViewingOther = "Viewing {0}: changes apply on Apply Profile.";
    public const string ViewingUnnamed = "Viewing this profile: changes apply on Apply Profile.";
    public const string MoreActions = "Actions";
    public const string Separator = " · ";

    /// <summary>An empty mod list: <c>{0}</c> = the filter text or the chosen chip; the line below it only with a filter text.</summary>
    public const string Empty = "No mods match \"{0}\"";

    public const string EmptyHint = "The filter looks at mod names and mod ids.";

    public const string EmptyKey = "betteruix:modsscreen-empty";
    public const string EmptyHintKey = "betteruix:modsscreen-empty-hint";

    /// <summary>The badge of a core mod.</summary>
    public const string CoreBadge = "Core";

    /// <summary>The badge of a mod with an update (<c>{0}</c> = the new version).</summary>
    public const string UpdateBadge = "Update {0}";

    /// <summary>The badge while an update is installed (BetterMods' own label for it: <see cref="UixModCardActions.UpdatingLabel"/>).</summary>
    public const string UpdatingBadge = "Updating...";

    /// <summary>The chip's label (English).</summary>
    public static string ChipLabel(UixModChip chip) => chip switch
    {
        UixModChip.Enabled => "Enabled",
        UixModChip.Disabled => "Disabled",
        UixModChip.Updates => "Updates",
        UixModChip.Code => "Code",
        UixModChip.Content => "Content",
        _ => "All",
    };

    /// <summary>A chip's text: its label and count ("Enabled 6").</summary>
    public static string ChipText(string label, int count) => (label ?? "") + "  " + Math.Max(0, count);

    /// <summary>
    /// The status bar line: "6 of 11 mods on · 1 update available · Profile 1 applied" (the update part only with updates, the
    /// profile part only with a name), in <paramref name="texts"/> (null: English).
    /// </summary>
    public static string Status(int on, int total, int updates, string? appliedProfile, UixModStatusTexts? texts = null)
    {
        texts ??= UixModStatusTexts.English;
        var parts = new List<string> { string.Format(texts.Enabled, Math.Max(0, on), Math.Max(0, total)) };
        if (updates > 0)
        {
            parts.Add(updates == 1 ? texts.Update : string.Format(texts.Updates, updates));
        }
        if (!string.IsNullOrWhiteSpace(appliedProfile))
        {
            parts.Add(string.Format(texts.Applied, appliedProfile.Trim()));
        }
        return string.Join(Separator, parts);
    }

    /// <summary>The sidebar hint for the viewed profile (<paramref name="viewedName"/>; applied: changes apply at once).</summary>
    public static string ViewingHint(bool viewingApplied, string? viewedName)
        => viewingApplied ? ViewingApplied : string.IsNullOrWhiteSpace(viewedName) ? ViewingUnnamed : string.Format(ViewingOther, viewedName.Trim());
}

/// <summary>The parts of the status bar line (<see cref="UixModManagerText.Status"/>) as templates.</summary>
/// <param name="Enabled">Mods switched on: <c>{0}</c> of <c>{1}</c>.</param>
/// <param name="Update">Exactly one update.</param>
/// <param name="Updates"><c>{0}</c> updates.</param>
/// <param name="Applied">The applied profile (<c>{0}</c> = its name).</param>
public sealed record UixModStatusTexts(string Enabled, string Update, string Updates, string Applied)
{
    public static UixModStatusTexts English { get; } = new("{0} of {1} mods on", "1 update available", "{0} updates available", "{0} applied");
}
