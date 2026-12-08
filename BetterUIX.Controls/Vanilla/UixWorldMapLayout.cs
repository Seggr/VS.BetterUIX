using System;
using BetterUIX.Controls.Rendering;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>A world map size in unscaled pixels (vanilla <c>GuiDialogWorldMap.mapWidth</c> / <c>mapHeight</c>).</summary>
public readonly record struct UixMapSize(int Width, int Height);

/// <summary>
/// Pure sizing of the world map dialog (dialog mode of vanilla <c>GuiDialogWorldMap</c>). Vanilla composes a fixed
/// 1200 x 800 map (unscaled; <c>/map worldmapsize</c> changes it) plus its chrome, whatever the screen size or GUI
/// scale: the dialog is <c>max(mapHeight, 350) + 34</c> tall (map at y 28 under the title bar, 3 px padding top and
/// bottom; a 1 x 350 spacer right of the map is the other child of the FitToChildren background), so at 1080p it stops
/// fitting above GUI scale ~1.27 and runs off the screen. BetterUIX shrinks the map for the compose so the whole dialog
/// fits with a margin, and shrinks the spacer to <see cref="SpacerHeight"/> (it only kept the dialog tall enough for
/// vanilla's layer tabs, which BetterUIX replaces with the in-map sidebar); the user's size is kept (it is only an upper
/// bound).
/// </summary>
public static class UixWorldMapSizing
{
    /// <summary>Vanilla map top inside the dialog background (the title bar sits above it).</summary>
    public const double VanillaMapTop = 28;

    /// <summary>Vanilla padding of the dialog background around its children.</summary>
    public const double VanillaPadding = 3;

    /// <summary>Vanilla default map size (<c>mapWidth</c>).</summary>
    public const int VanillaMapWidth = 1200;

    /// <summary>Vanilla default map size (<c>mapHeight</c>).</summary>
    public const int VanillaMapHeight = 800;

    /// <summary>Dialog width minus map width: 2 x padding plus vanilla's 1 px wide spacer right of the map.</summary>
    public const double ChromeWidth = 2 * VanillaPadding + 1;

    /// <summary>
    /// Height of vanilla's 1 px wide spacer right of the map (<c>map.RightCopy().WithFixedSize(1, 350)</c>): a minimum
    /// content height for the dialog (room for vanilla's layer tabs). BetterUIX composes it at <see cref="SpacerHeight"/>.
    /// </summary>
    public const double VanillaSpacerHeight = 350;

    /// <summary>Dialog height minus content height (the taller of map and spacer): the map top (title bar) plus 2 x padding.</summary>
    public const double ChromeHeight = VanillaMapTop + 2 * VanillaPadding;

    /// <summary>Vanilla horizontal alignment offset of the dialog (<c>-GuiStyle.DialogToScreenPadding</c>, magnitude).</summary>
    public const double VanillaAlignOffsetX = 10;

    /// <summary>Default free space kept between the dialog and each screen edge (covers the card's shadow).</summary>
    public const double DefaultScreenMargin = 16;

    /// <summary>The map never shrinks below this (a tiny screen gets an overflowing map instead of a useless one).</summary>
    public const int MinMapWidth = 320;

    public const int MinMapHeight = 200;

    /// <summary>
    /// The map size to compose so the whole dialog fits the screen: each side is the user's size, reduced to what
    /// fits <c>frame / guiScale</c> minus <paramref name="margin"/> on both sides (horizontally also the alignment offset
    /// on both sides, so the centred-then-shifted dialog stays inside), never below the minimum and never above the
    /// user's size. Invalid scale (≤ 0, NaN, ∞) counts as 1; invalid frame sizes or margins leave the user's size.
    /// Assumes the BetterUIX spacer (<see cref="SpacerHeight"/>); with vanilla's 350 px spacer heights below 350 still
    /// produce a 384 px tall dialog (see <see cref="DialogSize"/>).
    /// </summary>
    public static UixMapSize FitMapSize(int mapWidth, int mapHeight, double frameWidth, double frameHeight, float guiScale,
        double margin = DefaultScreenMargin, double alignOffsetX = VanillaAlignOffsetX)
    {
        float scale = UixPixel.SafeScale(guiScale);
        double m = double.IsFinite(margin) && margin > 0 ? margin : 0;
        double offset = double.IsFinite(alignOffsetX) ? Math.Abs(alignOffsetX) : 0;
        int width = FitSide(mapWidth, frameWidth, scale, 2 * (m + offset) + ChromeWidth, MinMapWidth);
        int height = FitSide(mapHeight, frameHeight, scale, 2 * m + ChromeHeight, MinMapHeight);
        return new UixMapSize(width, height);
    }

    private static int FitSide(int user, double frame, float scale, double reserved, int minimum)
    {
        if (!double.IsFinite(frame) || frame <= 0)
        {
            return user;
        }
        double available = Math.Floor(frame / scale - reserved);
        if (user <= available)
        {
            return user;
        }
        int lower = Math.Min(minimum, user);
        return (int)Math.Max(lower, available);
    }

    /// <summary>
    /// Height of the spacer BetterUIX composes right of the map (vanilla: <see cref="VanillaSpacerHeight"/>): never
    /// taller than the map, so the map alone decides the dialog height. Negative heights count as 0.
    /// </summary>
    public static double SpacerHeight(int mapHeight) => Math.Min(VanillaSpacerHeight, Math.Max(0, mapHeight));

    /// <summary>
    /// Unscaled dialog size for a composed map size: map plus chrome, the content height being the taller of the map and
    /// the spacer beside it. <paramref name="spacerHeight"/> null (or non-finite) = the BetterUIX spacer
    /// (<see cref="SpacerHeight"/>, i.e. <c>mapHeight + 34</c>); pass <see cref="VanillaSpacerHeight"/> for an
    /// unpatched compose (<c>max(mapHeight, 350) + 34</c>). Negative spacer heights count as 0.
    /// </summary>
    public static (double Width, double Height) DialogSize(UixMapSize map, double? spacerHeight = null)
    {
        double spacer = spacerHeight is { } s && double.IsFinite(s) ? Math.Max(0, s) : SpacerHeight(map.Height);
        return (map.Width + ChromeWidth, Math.Max(map.Height, spacer) + ChromeHeight);
    }

    /// <summary>
    /// Clamps a dialog's top-left (any consistent unit) so the whole dialog lies inside the screen with
    /// <paramref name="margin"/> on each side. A dialog larger than the available space keeps its top / left edge at the
    /// margin (the title bar stays reachable). Non-finite inputs are returned unchanged.
    /// </summary>
    public static (double X, double Y) ClampPosition(double x, double y, double width, double height,
        double screenWidth, double screenHeight, double margin = DefaultScreenMargin)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(width) || !double.IsFinite(height)
            || !double.IsFinite(screenWidth) || !double.IsFinite(screenHeight))
        {
            return (x, y);
        }
        double m = double.IsFinite(margin) && margin > 0 ? margin : 0;
        return (ClampAxis(x, width, screenWidth, m), ClampAxis(y, height, screenHeight, m));
    }

    private static double ClampAxis(double pos, double size, double screen, double margin)
    {
        double max = screen - margin - Math.Max(0, size);
        return max < margin ? margin : Math.Clamp(pos, margin, max);
    }
}

/// <summary>
/// Pure layout of the BetterUIX map layer sidebar: a compact panel overlaid at the top-left inside the world map, with
/// a header row ("Map layers" plus a collapse chevron), one toggle row per vanilla layer tab (vanilla order) and, when a
/// layer's extras are shown (the prospecting ore filter), an extras section under the rows. Unscaled pixels; local
/// coordinates are relative to the panel's top-left.
/// </summary>
public static class UixMapSidebarLayout
{
    /// <summary>Distance of the panel from the map's top-left corner.</summary>
    public const double Inset = 8;

    /// <summary>Inner padding of the panel.</summary>
    public const double Padding = 6;

    public const double HeaderHeight = 22;

    public const double RowHeight = 24;

    public const double RowGap = 2;

    /// <summary>The check box drawn at the start of a layer row.</summary>
    public const double CheckSize = 14;

    /// <summary>Gap between the check box and the label.</summary>
    public const double LabelGap = 8;

    /// <summary>Header chevron (collapse / expand) size.</summary>
    public const double ChevronSize = 14;

    public const double MinWidth = 150;

    public const double MaxWidth = 240;

    /// <summary>Space above the extras section's divider line, and between it and the section title.</summary>
    public const double SectionGap = 6;

    /// <summary>Gap between the extras section title and its control.</summary>
    public const double ExtrasLabelGap = 4;

    /// <summary>Opacity of the panel surface (the map shows through).</summary>
    public const float PanelOpacity = 0.88f;

    /// <summary>Hit-test result for the header row.</summary>
    public const int HeaderHit = -1;

    /// <summary>Hit-test result for anywhere else (padding, gaps, outside).</summary>
    public const int NoHit = -2;

    /// <summary>
    /// Panel width for the widest row label and the header title (unscaled text widths): the larger of a row
    /// (padding, check, gap, label) and the header (padding, title, gap, chevron), rounded up, clamped to
    /// [<see cref="MinWidth"/>, <see cref="MaxWidth"/>]. Invalid widths count as 0.
    /// </summary>
    public static double Width(double widestLabel, double headerTitleWidth)
    {
        double label = double.IsFinite(widestLabel) && widestLabel > 0 ? widestLabel : 0;
        double title = double.IsFinite(headerTitleWidth) && headerTitleWidth > 0 ? headerTitleWidth : 0;
        double row = 2 * Padding + CheckSize + LabelGap + label;
        double header = 2 * Padding + title + LabelGap + ChevronSize;
        return Math.Clamp(Math.Ceiling(Math.Max(row, header)), MinWidth, MaxWidth);
    }

    /// <summary>Top of row <paramref name="index"/> (local).</summary>
    public static double RowTop(int index) => Padding + HeaderHeight + RowGap + Math.Max(0, index) * (RowHeight + RowGap);

    /// <summary>
    /// Height of the header-and-rows part: padding, header and (expanded) the rows with their gaps, padding.
    /// Collapsed: only the header. Negative counts count as 0.
    /// </summary>
    public static double RowsHeight(int count, bool collapsed)
    {
        int n = collapsed ? 0 : Math.Max(0, count);
        return n == 0 ? 2 * Padding + HeaderHeight : RowTop(n - 1) + RowHeight + Padding;
    }

    /// <summary>
    /// Height of an extras section (below the rows): gap, divider area, title, gap, control, padding. Invalid values
    /// count as 0.
    /// </summary>
    public static double ExtrasHeight(double titleHeight, double controlHeight)
    {
        double title = double.IsFinite(titleHeight) && titleHeight > 0 ? titleHeight : 0;
        double control = double.IsFinite(controlHeight) && controlHeight > 0 ? controlHeight : 0;
        return SectionGap + title + ExtrasLabelGap + control + Padding;
    }

    /// <summary>Local top of an extras section's control (below its title).</summary>
    public static double ExtrasControlTop(double titleHeight)
        => SectionGap + (double.IsFinite(titleHeight) && titleHeight > 0 ? titleHeight : 0) + ExtrasLabelGap;

    /// <summary>
    /// The next keyboard stop of the sidebar (audit ST-04, STYLE-GUIDE 10.2): Tab order is the header, then the rows top to bottom
    /// (none while <paramref name="collapsed"/>); Shift+Tab (<paramref name="backward"/>) the reverse. <see cref="NoHit"/> when the
    /// step leaves the sidebar (the composer's Tab then moves on). <paramref name="current"/> <see cref="NoHit"/> = entering: the
    /// header forward, the last stop backward.
    /// </summary>
    public static int NextFocus(int current, int count, bool collapsed, bool backward)
    {
        int last = collapsed || count <= 0 ? HeaderHit : count - 1;
        if (current == NoHit)
        {
            return backward ? last : HeaderHit;
        }
        if (backward)
        {
            return current == HeaderHit ? NoHit : current == 0 ? HeaderHit : Math.Clamp(current - 1, 0, last);
        }
        if (current == last)
        {
            return NoHit;
        }
        return current == HeaderHit ? 0 : current + 1;
    }

    /// <summary>
    /// What a local point hits in the header-and-rows part: <see cref="HeaderHit"/> (anywhere on the header row, full
    /// width), a row index (full row width between the paddings), or <see cref="NoHit"/>. Collapsed panels have no rows;
    /// non-finite coordinates or width hit nothing.
    /// </summary>
    public static int HitTest(double localX, double localY, double width, int count, bool collapsed)
    {
        if (!double.IsFinite(localX) || !double.IsFinite(localY) || !double.IsFinite(width) || localX < 0 || localX >= width
            || localY < 0 || localY >= RowsHeight(count, collapsed))
        {
            return NoHit;
        }
        if (localY >= Padding && localY < Padding + HeaderHeight)
        {
            return HeaderHit;
        }
        if (collapsed || localX < Padding || localX >= width - Padding)
        {
            return NoHit;
        }
        for (int i = 0; i < count; i++)
        {
            double top = RowTop(i);
            if (localY >= top && localY < top + RowHeight)
            {
                return i;
            }
        }
        return NoHit;
    }
}

/// <summary>Entries of the prospecting ore filter (codes, labels, selection), built exactly like vanilla's dropdown.</summary>
/// <param name="Codes">Filter values: null ("everything") first, then each ore code once.</param>
/// <param name="Labels">Display labels, parallel to <paramref name="Codes"/>.</param>
/// <param name="SelectedIndex">Index of the current filter, 0 ("everything") when it is not listed.</param>
public sealed record UixOreFilterOptions(IReadOnlyList<string?> Codes, IReadOnlyList<string> Labels, int SelectedIndex)
{
    /// <summary>
    /// 1:1 port of vanilla <c>OreMapLayer.ComposeDialogExtras</c>: ore codes are collected from every reading in order
    /// into a <see cref="HashSet{T}"/> (first occurrence wins; ordinal), the values are <c>[null, codes…]</c>, the labels
    /// <c>[everythingLabel, oreLabel(code)…]</c> and the selection is <c>max(0, indexOf(currentFilter))</c> (object
    /// equality, so a null filter selects 0). Null readings / codes are skipped; a null label becomes the code.
    /// </summary>
    public static UixOreFilterOptions Build(IEnumerable<IEnumerable<string>?> readingsOreCodes, Func<string, string?> oreLabel,
        string everythingLabel, string? currentFilter)
    {
        ArgumentNullException.ThrowIfNull(readingsOreCodes);
        ArgumentNullException.ThrowIfNull(oreLabel);
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (IEnumerable<string>? reading in readingsOreCodes)
        {
            if (reading is null)
            {
                continue;
            }
            foreach (string code in reading)
            {
                if (code is not null)
                {
                    set.Add(code);
                }
            }
        }
        string[] ores = set.ToArray();
        var codes = new string?[ores.Length + 1];
        var labels = new string[ores.Length + 1];
        labels[0] = everythingLabel ?? "";
        for (int i = 0; i < ores.Length; i++)
        {
            codes[i + 1] = ores[i];
            labels[i + 1] = oreLabel(ores[i]) ?? ores[i];
        }
        int selected = Math.Max(0, Array.IndexOf(codes, currentFilter));
        return new UixOreFilterOptions(codes, labels, selected);
    }
}
