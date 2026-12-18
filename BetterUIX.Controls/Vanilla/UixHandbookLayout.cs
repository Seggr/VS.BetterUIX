using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the BetterUIX survival handbook (vanilla <c>GuiDialogSurvivalHandbook</c>, composers <c>handbook-overview</c> and
/// <c>handbook-detail</c>). Both pages share one frame, so switching between them does not jump: the category tabs (vanilla hangs
/// them 200 px left of the dialog) are a nav column inside the window with the Pause game switch under them, the main area holds
/// the search row and the flat list well (overview) or the page well (detail), and the buttons sit in one row at the bottom.
/// Dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Nav">The category nav list (vanilla key <c>verticalTabs</c>).</param>
/// <param name="Pause">The Pause game switch (vanilla key <c>pausegame</c>, single player only), in the button row under the nav.</param>
/// <param name="Search">Overview: the search field (vanilla key <c>searchField</c>).</param>
/// <param name="ResultCount">Overview: the result count text right of the item category filter.</param>
/// <param name="ListWell">Overview: the inset well around the flat list.</param>
/// <param name="List">Overview: the flat list (vanilla key <c>stacklist</c>, 500 wide, <c>listHeight</c> high) = its clip.</param>
/// <param name="ListScrollbar">Overview: the list scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Back">Back (both pages; vanilla key <c>backButton</c> on the overview).</param>
/// <param name="CloseHandbook">Overview: Close Handbook (right).</param>
/// <param name="PageWell">Detail: the inset well around the page.</param>
/// <param name="Page">Detail: the page text bounds handed to the page's <c>ComposePage</c> (500 wide, like vanilla) = its clip.</param>
/// <param name="PageScrollbar">Detail: the page scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Overview">Detail: Overview (centred under the main area).</param>
/// <param name="Close">Detail: Close (right).</param>
/// <param name="CategoryFilter">Overview: the item category dropdown between the search field and the result count.</param>
public readonly record struct UixHandbookGeometry(
    float Width,
    float Height,
    UixRect Nav,
    UixRect Pause,
    UixRect Search,
    UixRect ResultCount,
    UixRect ListWell,
    UixRect List,
    UixRect ListScrollbar,
    UixRect Back,
    UixRect CloseHandbook,
    UixRect PageWell,
    UixRect Page,
    UixRect PageScrollbar,
    UixRect Overview,
    UixRect Close,
    UixRect CategoryFilter);

/// <summary>
/// Pure geometry of the BetterUIX survival handbook (batch 6a). The list and page keep vanilla's 500 px width (page text wraps
/// exactly as in vanilla) and the list keeps vanilla's <c>listHeight</c>; everything around them uses the compact BetterUIX frame
/// (<see cref="UixDialogShellLayout"/>) and the approved mockup (playground <c>batch6-large.js</c>). Theme-dependent sizes (control
/// height, nav tab height) are parameters. Unscaled GUI units relative to the dialog's top-left corner; NaN, infinite or negative
/// sizes count as 0.
/// </summary>
public static class UixHandbookLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Inset = UixDialogShellLayout.InsetPadding;

    /// <summary>Width of the category nav column: the design width, the minimum of a measured column (<see cref="NavWidthFor"/>).</summary>
    public const float NavWidth = 180f;

    /// <summary>A measured nav column never gets wider than this (the window grows with it; a longer category is ellipsized).</summary>
    public const float NavMaxWidth = 248f;

    /// <summary>Gap between the nav column and the main area.</summary>
    public const float NavGap = 12f;

    /// <summary>Width of the flat list and of the page text (vanilla 500).</summary>
    public const float ListWidth = 500f;

    /// <summary>Vanilla's default <c>listHeight</c> (the dialog's protected field is read at compose time).</summary>
    public const float DefaultListHeight = 500f;

    /// <summary>Upper bound of the list height (a mod setting a huge <c>listHeight</c> cannot make the window unbounded).</summary>
    public const float MaxListHeight = 4096f;

    /// <summary>Width of the search field (vanilla 300; narrower to make room for the item category filter).</summary>
    public const float SearchWidth = 230f;

    /// <summary>Gap between the search field and the item category filter.</summary>
    public const float CategoryGap = 8f;

    /// <summary>Width of the item category filter (dropdown).</summary>
    public const float CategoryWidth = 180f;

    /// <summary>Gap between the search row and the list well.</summary>
    public const float SearchGap = 8f;

    /// <summary>Gap between the item category filter and the result count.</summary>
    public const float ResultGap = 12f;

    /// <summary>Gap between a well and its scrollbar lane.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Width of the scrollbar lane.</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Gap between the main area and the button row.</summary>
    public const float ButtonRowGap = 10f;

    /// <summary>Back button width.</summary>
    public const float BackWidth = 110f;

    /// <summary>Close Handbook button width.</summary>
    public const float CloseHandbookWidth = 150f;

    /// <summary>Overview button width.</summary>
    public const float OverviewWidth = 130f;

    /// <summary>Close button width (detail page).</summary>
    public const float CloseWidth = 110f;

    /// <summary>Smallest nav tab height when many categories have to fit the nav column.</summary>
    public const float MinNavTabHeight = 24f;

    /// <summary>
    /// Both pages' geometry for a control (button / input) height and the dialog's <c>listHeight</c>. The <c>*Required</c> widths are the
    /// buttons measured at the drawn font (0 = not measured): the design widths above are minimums, grown to them and fitted into the
    /// main column (<see cref="UixRowFit.Row"/>, at least <see cref="UixGapRoles.ButtonRow"/> apart; Overview stays centred while it can).
    /// <paramref name="navPreferred"/> is the width the measured category list needs (0 = not measured): the nav column (and the Pause
    /// switch under it) is <see cref="NavWidthFor"/> wide and the window grows with it; the list and page keep vanilla's 500.
    /// </summary>
    public static UixHandbookGeometry Compute(float controlHeight, float listHeight, float backRequired = 0f, float closeHandbookRequired = 0f,
        float overviewRequired = 0f, float closeRequired = 0f, float navPreferred = 0f)
    {
        float ch = Size(controlHeight);
        float lh = Math.Min(Size(listHeight), MaxListHeight);
        float navW = NavWidthFor(navPreferred);
        float mainX = P + navW + NavGap;
        float wellW = ListWidth + 2f * Inset;
        float mainW = wellW + ScrollbarGap + ScrollbarWidth;
        float wellH = lh + 2f * Inset;
        float mainH = ch + SearchGap + wellH;
        float wellY = Top + ch + SearchGap;
        float by = Top + mainH + ButtonRowGap;
        float scrollX = mainX + wellW + ScrollbarGap;
        float mainRight = mainX + mainW;
        float categoryX = mainX + SearchWidth + CategoryGap;
        float countX = categoryX + CategoryWidth + ResultGap;
        UixRect[] listRow = UixRowFit.Row(new[] { BackWidth, CloseHandbookWidth }, new[] { backRequired, closeHandbookRequired }, 1, 1, mainX, by,
            mainW, ch, UixGapRoles.ButtonRow);
        UixRect[] pageRow = UixRowFit.Row(new[] { BackWidth, OverviewWidth, CloseWidth }, new[] { backRequired, overviewRequired, closeRequired }, 1, 1,
            mainX, by, mainW, ch, UixGapRoles.ButtonRow);
        // One Back rect serves both pages: the narrower one when a squeezed row had to give some of it back.
        UixRect back = listRow[0].Width <= pageRow[0].Width ? listRow[0] : pageRow[0];
        return new UixHandbookGeometry(
            Width: mainRight + P,
            Height: by + ch + P,
            Nav: new UixRect(P, Top, navW, mainH),
            Pause: new UixRect(P, by, navW, ch),
            Search: new UixRect(mainX, Top, SearchWidth, ch),
            ResultCount: new UixRect(countX, Top, Math.Max(0f, mainRight - countX), ch),
            ListWell: new UixRect(mainX, wellY, wellW, wellH),
            List: new UixRect(mainX + Inset, wellY + Inset, ListWidth, lh),
            ListScrollbar: new UixRect(scrollX, wellY, ScrollbarWidth, wellH),
            Back: back,
            CloseHandbook: listRow[1],
            PageWell: new UixRect(mainX, Top, wellW, mainH),
            Page: new UixRect(mainX + Inset, Top + Inset, ListWidth, Math.Max(0f, mainH - 2f * Inset)),
            PageScrollbar: new UixRect(scrollX, Top, ScrollbarWidth, mainH),
            Overview: pageRow[1],
            Close: pageRow[2],
            CategoryFilter: new UixRect(categoryX, Top, CategoryWidth, ch));
    }

    /// <summary>
    /// The nav column width for a category list that needs <paramref name="preferred"/> to show every name in full (the measured list,
    /// <c>UixTabs.PreferredVerticalWidth</c>; rounded up): at least <see cref="NavWidth"/>, at most <see cref="NavMaxWidth"/>. Non-finite or
    /// &lt;= 0 = not measured: <see cref="NavWidth"/>.
    /// </summary>
    public static float NavWidthFor(float preferred)
        => float.IsFinite(preferred) && preferred > 0f ? Math.Clamp(MathF.Ceiling(preferred), NavWidth, NavMaxWidth) : NavWidth;

    /// <summary>
    /// The detail page with a header row (the EvenBetterHandbook skin's bookmark toggle sits where the overview has its search field,
    /// <see cref="UixHandbookGeometry.Search"/>): the page well, page and page scrollbar take the overview's list well, list and list
    /// scrollbar, so the well does not move when switching between the overview and a page. Everything else is unchanged.
    /// </summary>
    public static UixHandbookGeometry WithDetailHeader(UixHandbookGeometry g)
        => g with { PageWell = g.ListWell, Page = g.List, PageScrollbar = g.ListScrollbar };

    /// <summary>
    /// The search options icon (the EvenBetterHandbook skin's scope menu) INSIDE the search field <paramref name="search"/>
    /// (<see cref="UixHandbookGeometry.Search"/>, which keeps its full width: nothing else moves): the field's trailing action slot
    /// (<see cref="UixInputLayout.TrailingAction(float, float, float, float, int)"/> slot 0 for the field's <paramref name="actionSize"/> and
    /// <paramref name="actionMargin"/>, <c>UixFormMetrics.ActionSize</c> / <c>ActionMargin</c>), in the search slot's coordinates, so it is
    /// exactly where <c>UixSearchInput</c> draws its action icon. Non-finite or negative sizes count as 0.
    /// </summary>
    public static UixRect SearchOptionsIcon(UixRect search, float actionSize, float actionMargin)
    {
        float size = Size(actionSize);
        (float left, float top) = UixInputLayout.TrailingAction(Size(search.Width), Size(search.Height), size, Size(actionMargin), 0);
        return new UixRect(search.X + left, search.Y + top, size, size);
    }

    // ---------- superseded (the search options button moved inside the search field) ----------
    // Kept internal only so the existing tests still compile until they are updated; delete together with those tests.

    [Obsolete("Superseded by SearchOptionsIcon (the options icon sits inside the search field); remove with its tests.")]
    internal const float SearchOptionsGap = UixGapRoles.ButtonRow;

    [Obsolete("Superseded by SearchOptionsIcon (the options icon sits inside the search field); remove with its tests.")]
    internal static (UixRect Field, UixRect Options) SplitSearch(UixRect search)
    {
        float w = Size(search.Width);
        float size = Math.Min(Size(search.Height), w);
#pragma warning disable CS0618 // the obsolete pair belongs together
        float gap = Math.Min(SearchOptionsGap, w - size);
#pragma warning restore CS0618
        float fieldW = Math.Max(0f, w - size - gap);
        return (search with { Width = fieldW }, new UixRect(search.X + w - size, search.Y, size, size));
    }

    /// <summary>
    /// The nav tab height: the theme's (<paramref name="themeTabHeight"/>) unless <paramref name="count"/> tabs with
    /// <paramref name="tabGap"/> between them and <paramref name="groupGaps"/> of group spacing do not fit <paramref name="available"/>;
    /// then the largest whole height that fits, never below <see cref="MinNavTabHeight"/> (the list then overflows the column).
    /// </summary>
    public static float NavTabHeight(int count, float groupGaps, float available, float themeTabHeight, float tabGap)
    {
        float theme = Size(themeTabHeight);
        if (count <= 0)
        {
            return theme;
        }
        float room = Size(available) - Size(groupGaps) - Size(tabGap) * (count - 1);
        float fit = MathF.Floor(room / count);
        return Math.Min(theme, Math.Max(fit, MinNavTabHeight));
    }

    /// <summary>
    /// The page scroll position vanilla opens a detail page at when it has no remembered position: none for a page that fits,
    /// else the relative position of the search text (<c>GetSearchTextPosRel</c>) times 0.98 of the page height (vanilla quirk:
    /// the full height, not the scrollable range). <paramref name="searchTextPosRel"/> is only called when needed (it searches the page).
    /// </summary>
    public static float InitialPageScroll(float rememberedPosY, float pageHeight, float visibleHeight, Func<float> searchTextPosRel)
    {
        ArgumentNullException.ThrowIfNull(searchTextPosRel);
        if (rememberedPosY != 0f)
        {
            return rememberedPosY;
        }
        if (!(pageHeight > visibleHeight))
        {
            return 0f;
        }
        float rel = searchTextPosRel();
        return float.IsFinite(rel) ? Math.Max(0f, rel * 0.98f * pageHeight) : 0f;
    }

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
