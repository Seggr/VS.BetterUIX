using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the restyled BetterMods Mods screen (main menu round 2, FEAT-0063; playground <c>MODS_WINDOW</c>). The restyle is
/// paint-only: the dialog, list, cells and every BetterMods element keep BetterMods' (and vanilla's) bounds and hit tests.
/// <para>
/// The detail pane was REMOVED from the game on user request (2026-12-05: the list uses the full width again and BetterMods' hover
/// tooltip behaves as BetterMods does). The <c>Detail*</c> / <see cref="PaneExtent"/> / <see cref="FitsDetail"/> /
/// <see cref="DetailPlacement"/> / <see cref="Detail"/> members are no longer used by the mod; they stay (with their playground mirror
/// and tests) until the tests are retired, then go. Lengths are unscaled unless the name says px.
/// </para>
/// </summary>
public static class UixModsScreenLayout
{
    /// <summary>Detail pane width.</summary>
    public const double DetailWidth = 292;

    /// <summary>Gap between the list's scrollbar and the detail pane.</summary>
    public const double DetailGap = 10;

    /// <summary>The pane only shows while the list (BetterMods' inset) keeps at least this width.</summary>
    public const double DetailMinListWidth = 470;

    /// <summary>Vanilla's sidebar width (logo 230 + 2 x 30 padding + 13 wood plank), which BetterMods' MenuLayout keeps clear of.</summary>
    public const double MenuColumn = 303;

    /// <summary>Clearance between the menu column and a dialog (BetterMods' MenuLayout.UnscaledSidebarGap).</summary>
    public const double SidebarGap = 15;

    /// <summary>Clearance between a dialog and the window's right edge (BetterMods' MenuLayout.UnscaledWindowMargin).</summary>
    public const double ScreenMargin = 15;

    /// <summary>Inner padding of the detail pane.</summary>
    public const double DetailPadding = 10;

    /// <summary>Icon size in the pane's header.</summary>
    public const double DetailIconSize = 52;

    /// <summary>Header height (icon, name, id).</summary>
    public const double DetailHeaderHeight = 56;

    /// <summary>Height of the on/off row and of the version row.</summary>
    public const double DetailRowHeight = 28;

    /// <summary>Height of one action button (the card's buttons, stacked full width).</summary>
    public const double DetailButtonHeight = 26;

    /// <summary>Vertical gap between the pane's rows and between its buttons.</summary>
    public const double DetailRowGap = 6;

    /// <summary>Height of one banner drawn over a BetterMods notice slot (BetterMods' 18 px notice line plus padding).</summary>
    public const double BannerPadding = 4;

    /// <summary>How much the dialog grows for the pane.</summary>
    public const double PaneExtent = DetailGap + DetailWidth;

    /// <summary>
    /// The widest a dialog may be in screen px and still sit clear of the menu column (when shown) and the window edges: BetterMods'
    /// <c>MenuLayout.AvailableWidthPx</c>.
    /// </summary>
    public static double AvailableWidthPx(double windowWidthPx, double guiScale, bool sidebarShown)
    {
        double scale = UixPixel.SafeScale(guiScale);
        double left = sidebarShown ? (MenuColumn + SidebarGap) * scale : ScreenMargin * scale;
        return Math.Max(0, windowWidthPx - left - ScreenMargin * scale);
    }

    /// <summary>
    /// True when the detail pane fits: the dialog (<paramref name="dialogWidthPx"/>, screen px) widened by <see cref="PaneExtent"/> stays
    /// within <paramref name="availableWidthPx"/> and the list (<paramref name="listWidth"/>, unscaled) keeps
    /// <see cref="DetailMinListWidth"/>.
    /// </summary>
    public static bool FitsDetail(double dialogWidthPx, double availableWidthPx, double listWidth, double guiScale)
    {
        if (!double.IsFinite(dialogWidthPx) || !double.IsFinite(availableWidthPx) || !double.IsFinite(listWidth))
        {
            return false;
        }
        return listWidth >= DetailMinListWidth && dialogWidthPx + PaneExtent * UixPixel.SafeScale(guiScale) <= availableWidthPx;
    }

    /// <summary>
    /// The pane's x (unscaled, the dialog content's coordinates): right of the scrollbar ending at <paramref name="scrollbarRight"/>, and
    /// how much the content (<paramref name="contentWidth"/>) must grow to hold it (0 when it already does).
    /// </summary>
    public static (double X, double Grow) DetailPlacement(double scrollbarRight, double contentWidth)
    {
        double x = scrollbarRight + DetailGap;
        return (x, Math.Max(0, x + DetailWidth - contentWidth));
    }

    /// <summary>
    /// The parts of the detail pane (pane-local, unscaled) of <paramref name="width"/> x <paramref name="height"/> with
    /// <paramref name="buttons"/> action buttons and, when <paramref name="versionRow"/>, a version row: header, on/off row, version row,
    /// the scrolling body (BetterMods' card tooltip text), the buttons stacked at the bottom. The body never goes below 0; on a short
    /// pane it is what gives way.
    /// </summary>
    public static UixModsDetailLayout Detail(double width, double height, int buttons, bool versionRow)
    {
        double p = DetailPadding;
        double w = Math.Max(0, width - 2 * p);
        double y = p;
        var header = new UixRect((float)p, (float)y, (float)w, (float)DetailHeaderHeight);
        y += DetailHeaderHeight + DetailRowGap;
        var toggle = new UixRect((float)p, (float)y, (float)w, (float)DetailRowHeight);
        y += DetailRowHeight + DetailRowGap;
        UixRect version = default;
        if (versionRow)
        {
            version = new UixRect((float)p, (float)y, (float)w, (float)DetailRowHeight);
            y += DetailRowHeight + DetailRowGap;
        }
        int n = Math.Max(0, buttons);
        double buttonsHeight = n == 0 ? 0 : n * DetailButtonHeight + (n - 1) * DetailRowGap;
        double buttonsTop = Math.Max(y, height - p - buttonsHeight);
        var buttonRects = new List<UixRect>(n);
        for (int i = 0; i < n; i++)
        {
            buttonRects.Add(new UixRect((float)p, (float)(buttonsTop + i * (DetailButtonHeight + DetailRowGap)), (float)w, (float)DetailButtonHeight));
        }
        double bodyBottom = n == 0 ? height - p : buttonsTop - DetailRowGap;
        var body = new UixRect((float)p, (float)y, (float)w, (float)Math.Max(0, bodyBottom - y));
        return new UixModsDetailLayout(header, toggle, version, body, buttonRects);
    }

    /// <summary>Clamps a body scroll offset to 0 .. content - viewport.</summary>
    public static double ClampScroll(double offset, double contentHeight, double viewportHeight)
    {
        double max = Math.Max(0, contentHeight - viewportHeight);
        return double.IsFinite(offset) ? Math.Clamp(offset, 0, max) : 0;
    }
}

/// <summary>Result of <see cref="UixModsScreenLayout.Detail"/> (pane-local, unscaled). <see cref="Version"/> is empty without a version row.</summary>
public sealed record UixModsDetailLayout(UixRect Header, UixRect Toggle, UixRect Version, UixRect Body, IReadOnlyList<UixRect> Buttons);

/// <summary>
/// One BetterMods mod card's zones, in the cell surface's pixels (scaled; origin at the cell's outer corner like BetterMods'
/// <c>ModCellLayout</c>, whose constants these mirror so the BetterUIX paint lands exactly on BetterMods' hit tests; playground
/// <c>MODS_CARD</c>). Inputs are the cell bounds' <c>absPaddingX/Y</c>, <c>InnerWidth</c>, <c>OuterHeight</c> and the GUI scale.
/// </summary>
public static class UixModCardLayout
{
    /// <summary>BetterMods' locked icon box side (ModCellLayout.UnscaledIconSize).</summary>
    public const double IconSize = 88;

    /// <summary>The cell list's vertical cell padding (GuiElementCellList.UnscaledCellVerPadding).</summary>
    public const double CellPadding = 4;

    /// <summary>Raw pixel offset of the icon from the padding corner (vanilla Compose's <c>+ 5</c>; not scaled).</summary>
    public const double IconOffset = 5;

    /// <summary>Raw pixel gap between the icon and the text (vanilla's <c>icon + 15</c>; not scaled).</summary>
    public const double IconTextGap = 15;

    /// <summary>Width of the on/off column right of the click split (GuiElementModCell.unscaledRightBoxWidth).</summary>
    public const double SwitchColumn = 40;

    /// <summary>Side of vanilla's on/off box (GuiElementModCell.unscaledSwitchSize); its centre is the card's top line.</summary>
    public const double SwitchBox = 25;

    /// <summary>Gap between the version slot and the on/off column (ModCellLayout.UnscaledVersionTextGap).</summary>
    public const double VersionTextGap = 10;

    /// <summary>
    /// Inset (unscaled, rounded per scale to whole device px) of a switched-off card's dim overlay inside the card: top, left and
    /// bottom; the right edge ends at the click split (audit SC-03).
    /// </summary>
    public const double DimInset = 2;

    /// <summary><see cref="DimInset"/> in whole device px at GUI scale <paramref name="scale"/> (sanitised): <c>RoundHalfUp(2 * s)</c>.</summary>
    public static float DimInsetPx(double scale) => UixPixel.RoundHalfUp((float)(DimInset * UixPixel.SafeScale(scale)));

    /// <summary>
    /// The dim overlay of a switched-off card (render px, audit SC-03): the card <paramref name="x"/>, <paramref name="y"/>,
    /// <paramref name="outerWidth"/> x <paramref name="outerHeight"/> edge-snapped (R2), inset by <see cref="DimInsetPx"/> at the
    /// top, left and bottom; the right edge is the click split (<paramref name="split"/> px from the card's left, rounded half up).
    /// Width and height never go below 0.
    /// </summary>
    public static UixRect DimRect(float x, float y, float outerWidth, float outerHeight, float split, double scale)
    {
        UixRect card = UixPixel.Snap(new UixRect(x, y, outerWidth, outerHeight));
        float inset = DimInsetPx(scale);
        float right = UixPixel.RoundHalfUp(x + split);
        return new UixRect(card.X + inset, card.Y + inset, Math.Max(0f, right - card.X - inset), Math.Max(0f, card.Height - 2f * inset));
    }

    /// <summary>Widest a version label is drawn before BetterMods elides it.</summary>
    public const double VersionMaxWidth = 120;

    /// <summary>Card button horizontal padding (ModCard.UnscaledButtonPadX).</summary>
    public const double ButtonPadX = 8;

    /// <summary>Card button vertical padding around the text ink (ModCard.UnscaledButtonPadY).</summary>
    public const double ButtonPadY = 3;

    /// <summary>Gap between two card buttons (ModCard.UnscaledButtonGap).</summary>
    public const double ButtonGap = 6;

    /// <summary>Widest a card button label is drawn before it is elided (ModCard.UnscaledMaxLabelWidth).</summary>
    public const double ButtonMaxLabel = 160;

    /// <summary>Vanilla's shortest mod row (GuiElementModCell.UpdateCellHeight).</summary>
    public const double VanillaMinRowHeight = 73;

    /// <summary>
    /// The base square (unscaled) of the BetterUIX switch, centred on vanilla's on/off box (fits the 40 px column); the switch is drawn
    /// at <see cref="SwitchScale"/> of it, right-aligned to this square's right edge.
    /// </summary>
    public const double SwitchSquare = 36;

    /// <summary>Size of the drawn switch relative to <see cref="SwitchSquare"/> (user request 2026-12-05: 75 %).</summary>
    public const double SwitchScale = 0.75;

    /// <summary>Gap between the version picker's text and its arrow column (ModCellLayout's trigger arrow column).</summary>
    public const double TriggerArrowColumn = 26;

    /// <summary>Padding left of the version text inside the trigger.</summary>
    public const double TriggerPadX = 5;

    /// <summary>BetterMods' fixed card height (the cell's fixedHeight, padding on top): <c>max(73, 88 - 4 + 10 / scale)</c>.</summary>
    public static double MinRowHeight(double guiScale)
        => Math.Max(VanillaMinRowHeight, IconSize - CellPadding + 10.0 / UixPixel.SafeScale(guiScale));

    /// <summary>The locked icon side in px (ModCellLayout.LockedIconSize).</summary>
    public static int IconPx(double guiScale) => (int)Math.Max(1.0, IconSize * UixPixel.SafeScale(guiScale));

    /// <summary>The icon box (raw <c>(int)absPadding + 5</c> corner).</summary>
    public static UixRect Icon(double absPaddingX, double absPaddingY, double guiScale)
    {
        int s = IconPx(guiScale);
        return new UixRect((int)absPaddingX + (float)IconOffset, (int)absPaddingY + (float)IconOffset, s, s);
    }

    /// <summary>Left edge of the title, middle line and button row (ModCellLayout.TextIndent).</summary>
    public static double TextIndent(double absPaddingX, bool hasIcon, double guiScale)
        => absPaddingX + (hasIcon ? IconPx(guiScale) + IconTextGap : 0);

    /// <summary>Where the row splits into its left (card) and right (on/off) click halves (ModCellLayout.ClickSplit).</summary>
    public static double ClickSplit(double innerWidth, double guiScale) => innerWidth - SwitchColumn * UixPixel.SafeScale(guiScale);

    /// <summary>Right edge of the version slot and the button row, never past the click split (ModCellLayout.ContentRight).</summary>
    public static double ContentRight(double absPaddingX, double innerWidth, double guiScale)
    {
        double s = UixPixel.SafeScale(guiScale);
        double right = absPaddingX + innerWidth - SwitchColumn * s - VersionTextGap * s;
        return Math.Min(right, ClickSplit(innerWidth, guiScale));
    }

    /// <summary>The y every top-line element is centred on: the centre of vanilla's on/off box (ModCellLayout.TopLineCentreY).</summary>
    public static double TopLineCentre(double absPaddingY, double guiScale) => 2 * absPaddingY + SwitchBox * UixPixel.SafeScale(guiScale) / 2;

    /// <summary>Bottom of the top line's band (ModCellLayout.TopLineBottom).</summary>
    public static double TopLineBottom(double absPaddingY, double guiScale) => TopLineCentre(absPaddingY, guiScale) + SwitchBox * UixPixel.SafeScale(guiScale) / 2;

    /// <summary>
    /// The button row band (ModCard.TryGetRowBand): bottom = the icon's bottom (clamped 5 raw px above the cell's bottom), height =
    /// <paramref name="buttonInkHeight"/> + 2 x <see cref="ButtonPadY"/>. Null when it would cross the top line.
    /// </summary>
    public static (double Top, double Height)? ButtonRow(double absPaddingY, double outerHeight, double buttonInkHeight, double guiScale)
    {
        double s = UixPixel.SafeScale(guiScale);
        double height = buttonInkHeight + 2 * ButtonPadY * s;
        double bottom = Math.Min((int)absPaddingY + IconOffset + IconPx(guiScale), outerHeight - IconOffset);
        double top = bottom - height;
        return top >= TopLineBottom(absPaddingY, guiScale) ? (top, height) : null;
    }

    /// <summary>
    /// The y the middle line (BetterMods' status line, or BetterUIX's one-line authors + description) is centred on: between the top
    /// line's band and the button row (or the cell's padded bottom when there is no row band).
    /// </summary>
    public static double MiddleCentre(double absPaddingY, double outerHeight, double? buttonRowTop, double guiScale)
    {
        double top = TopLineBottom(absPaddingY, guiScale);
        double bottom = buttonRowTop is { } rowTop && rowTop > top ? rowTop : outerHeight - absPaddingY;
        return (top + bottom) / 2;
    }

    /// <summary>
    /// The square the BetterUIX switch is drawn in: <see cref="SwitchScale"/> x <see cref="SwitchSquare"/>, vertically centred on vanilla's
    /// on/off box (drawn at <c>absPaddingX + InnerWidth - 25 - 4</c>, <c>2 x absPaddingY</c>) and right-aligned to the base square
    /// centred on that box, so it stays at the card's right in the on/off click column.
    /// </summary>
    public static UixRect Switch(double absPaddingX, double absPaddingY, double innerWidth, double guiScale)
    {
        double s = UixPixel.SafeScale(guiScale);
        double box = SwitchBox * s;
        double cx = absPaddingX + innerWidth - box - 4 * s + box / 2;
        double cy = 2 * absPaddingY + box / 2;
        double right = cx + SwitchSquare * s / 2;
        double side = SwitchSquare * SwitchScale * s;
        return new UixRect((float)(right - side), (float)(cy - side / 2), (float)side, (float)side);
    }

    /// <summary>The one-line text BetterUIX adds to a healthy card: authors, an em dash, the description's first line ("" when both empty).</summary>
    public static string MiddleLine(IEnumerable<string>? authors, string? description)
    {
        string by = authors is null ? "" : string.Join(", ", FirstLines(authors));
        string desc = FirstLine(description);
        if (by.Length == 0)
        {
            return desc;
        }
        return desc.Length == 0 ? by : by + " - " + desc;
    }

    /// <summary>The first line of <paramref name="text"/>, trimmed ("" for null).</summary>
    public static string FirstLine(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        int newline = text.IndexOfAny(new[] { '\r', '\n' });
        return (newline >= 0 ? text[..newline] : text).Trim();
    }

    private static IEnumerable<string> FirstLines(IEnumerable<string> items)
    {
        foreach (string item in items)
        {
            string line = FirstLine(item);
            if (line.Length > 0)
            {
                yield return line;
            }
        }
    }
}

/// <summary>
/// BetterMods' notice texts (playground <c>MODS_TEXT</c>, shown verbatim) and the banner tone each gets: BetterMods' read-only and
/// failed-shortcut notices are errors, the rest warnings.
/// </summary>
public static class UixModsScreenText
{
    public const string Heading = "Installed mods";
    public const string RestartVersion = "Restart needed - version changed";
    public const string RestartTurnedOff = "Restart needed - mod turned off";
    public const string ReadOnly = "Not saving - config unreadable";
    public const string ShortcutFailed = "Add Shortcut failed";
    public const string FilterPlaceholder = "Filter mods";
    public const string Apply = "Apply Profile";

    /// <summary>The banner tone for a BetterMods notice text (danger for the read-only and shortcut notices, else warning).</summary>
    public static UixModsTone NoticeTone(string? notice)
        => notice is ReadOnly or ShortcutFailed ? UixModsTone.Danger : UixModsTone.Warning;

    /// <summary>
    /// <see cref="NoticeTone(string?)"/> in every language: BetterMods translates its notices, but writes the two errors in the game's
    /// error colour (<paramref name="errorColoured"/>); danger when either says so.
    /// </summary>
    public static UixModsTone NoticeTone(string? notice, bool errorColoured) => errorColoured ? UixModsTone.Danger : NoticeTone(notice);
}
