using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.EvenBetterHandbook;

/// <summary>
/// BetterUIX's handbook window for EvenBetterHandbook (registered as its presenter by <see cref="EbhHandbookSkin"/>): vanilla's survival
/// handbook behaviour (VS 1.22.7 <c>GuiDialogHandbook</c> / <c>GuiDialogSurvivalHandbook</c>) in BetterUIX's converted handbook frame,
/// built with the same helpers as the converted handbook (<see cref="UixHandbookDialog.AddFrame"/>,
/// <see cref="UixHandbookDialog.AddOverviewContent"/>, <see cref="UixHandbookDialog.AddDetailContent"/>, <see cref="UixHandbookLayout"/>),
/// so both look the same. Everything it shows comes from EvenBetterHandbook's API (<see cref="EvenBetterHandbookApi"/>):
/// <list type="bullet">
/// <item>Tabs: <c>GetTabs</c> (Tutorials, Everything, the custom page categories, Blocks and Items, and the bookmarks tab when offered);
/// the selection is remembered in its own client setting (<see cref="CategorySettingKey"/>).</item>
/// <item>List: with contract v2 <c>SearchGroups(text, tab, item category, scope, all)</c> in tiers (Tutorials, Title, Components, Text;
/// without a query Tutorials, then the pages), a non-clickable group header row (<see cref="UixFlatListGroupHeader"/>, class
/// <c>flatlist.group</c>) before each group when two or more groups have pages or the one group is not the plain browse <c>pages</c>
/// (EvenBetterHandbook's rule, <see cref="UixEvenBetterHandbook.ShowHeaders"/>); with v1 the flat <c>Search(text, tab, all)</c> (vanilla's
/// matching and order). EvenBetterHandbook's pages draw their own rows (<see cref="EbhHandbookListItem"/>). With v2 the overview also has
/// the converted handbook's item category dropdown (<c>GetCategories</c>: item categories and EvenBetterHandbook's <c>mod:&lt;modid&gt;</c>
/// mod entries, codes passed through unchanged; remembered in <see cref="ItemCategorySettingKey"/>; enabled on Everything, Blocks and Items,
/// Bookmarks and Guides, <see cref="UixEvenBetterHandbook.ItemCategoryAppliesTo"/>; on Guides only "All categories" and the mod entries,
/// <see cref="UixEvenBetterHandbook.CategoriesFor"/>) and a search options icon inside the search field (its
/// trailing action, <see cref="UixFieldActionMenu"/>; scope menu from <c>GetSearchScopes</c>, single choice, remembered in
/// <see cref="ScopeSettingKey"/>). The list and the build status (<c>GetStatus().Line</c> while the build runs, nothing once it settled:
/// a single muted line in the window's title bar, <see cref="UixThemedDialogTitleBar.StatusText"/>, between the title and the Movable
/// switch, ellipsized, updated in place, on the detail page too) refresh while the window is open when EvenBetterHandbook reports a change
/// (<c>Changed</c> / <c>Revision</c>): the status line at most every
/// <see cref="PollIntervalMs"/>, the list (scroll kept) by <see cref="UixEvenBetterHandbook.ShouldRefilter"/> (immediately once the build
/// settled or when its phase changes, else at most every <see cref="UixEvenBetterHandbook.BuildingRefilterIntervalMs"/>; the top page keeps
/// its place by its code, <see cref="UixEvenBetterHandbook.AnchorScroll"/>); changed tabs, item categories or scopes recompose the overview.
/// Pages are listed as soon as the build has any (<see cref="UixEbhBuildState.Building"/>); the result count slot shows "n results", and an
/// empty list reads "Loading…" instead of "0 results" while the build runs (<see cref="UixEvenBetterHandbook.EmptyCountText"/>). Progress
/// alone (contract v2 <c>StatusRevision</c> moved, <c>Revision</c> not) refreshes only the status line and count text.</item>
/// <item>Detail pages: <c>TryGetPage(code).ComposePage(composer, bounds, GetAllStacks(), OpenDetailPageFor)</c>. With EvenBetterHandbook's
/// bookmarks, a header row above the page holds the bookmark toggle (button classes <c>button.outline</c> / <c>button.primary</c>).</item>
/// <item>History, Back, Overview, search links and the Pause game switch / pause rule (<c>noHandbookPause</c>) as in vanilla
/// (<see cref="UixHandbookBrowseHistory"/>; this window owns its history).</item>
/// </list>
/// Own composer names (never vanilla's <c>handbook-overview</c>: EvenBetterHandbook's stand-in dialog may compose that one) and vanilla's
/// toggle code <c>handbook</c> (like vanilla and EvenBetterHandbook's own window). <c>SingleComposer</c> follows the current composer after
/// every compose. Detail pages requested from a click (list, page links, Back, the bookmark toggle, EvenBetterHandbook's <c>openPage</c>) are
/// composed at the start of the next frame, never inside the click dispatch of the composer they replace. EvenBetterHandbook's pages are
/// never disposed here (a theme change asks EvenBetterHandbook to drop its row textures, when its API offers that). Every failure is
/// logged once and closes the window (the next open rebuilds it). Main thread.
/// </summary>
internal sealed class EbhHandbookDialog : GuiDialog
{
    public const string OverviewComposerKey = "betteruix-ebh-overview";
    public const string DetailComposerKey = "betteruix-ebh-detail";
    public const string BookmarkKey = "betteruix-ebh-bookmark";

    /// <summary>The remembered category tab (client setting; vanilla's own handbook keeps <c>currentSurvivalHandbookCategoryCode</c>).</summary>
    public const string CategorySettingKey = "betteruixEbhCategoryCode";

    /// <summary>
    /// The remembered item category of the dropdown (client setting; EvenBetterHandbook's category code as offered by <c>GetCategories</c>,
    /// e.g. a creative tab code or <c>mod:&lt;modid&gt;</c>; empty = all categories).
    /// </summary>
    public const string ItemCategorySettingKey = "betteruixEbhItemCategory";

    /// <summary>The remembered search scope (client setting; EvenBetterHandbook's scope code, empty = everything).</summary>
    public const string ScopeSettingKey = "betteruixEbhSearchScope";

    /// <summary>
    /// How often the open overview compares EvenBetterHandbook's revision (ms; <c>Changed</c> is the main trigger), and how often it reads
    /// the build status while the build runs and a change is pending.
    /// </summary>
    private const long PollIntervalMs = 250;

    private readonly EvenBetterHandbookApi api;
    private readonly ILogger logger;
    private readonly UixHandbookBrowseHistory history = new();
    private readonly List<IFlatListItem> shown = new();

    /// <summary>The page code of every row in <see cref="shown"/>; null for a group header row (not clickable).</summary>
    private readonly List<string?> shownKeys = new();

    /// <summary>Group header rows by group code, reused across re-filters (their label texture is baked once).</summary>
    private readonly Dictionary<string, UixFlatListGroupHeader> groupHeaders = new(StringComparer.Ordinal);
    private readonly Action<Exception> logElementFailure;
    private Dictionary<GuiHandbookPage, EbhHandbookListItem> rows = new(ReferenceEqualityComparer.Instance);
    private GuiComposer? overview;
    private GuiComposer? detail;
    private GuiElement? detailPageElement;
    private IReadOnlyList<(string? Code, string Label, float GapBefore)> tabs = Array.Empty<(string?, string, float)>();
    private string searchText = "";
    private string? category;

    // Contract v2: item category dropdown and search scope menu.
    private IReadOnlyList<(string Code, string Label)> itemCategories = Array.Empty<(string, string)>();
    private IReadOnlyList<UixHandbookCategory> itemCategoryOptions = Array.Empty<UixHandbookCategory>();

    /// <summary>The dropdown's options on the current tab (<see cref="UixEvenBetterHandbook.CategoriesFor"/>: Guides lists the mod entries only).</summary>
    private IReadOnlyList<UixHandbookCategory> tabCategoryOptions = Array.Empty<UixHandbookCategory>();
    private string? itemCategory;
    private IReadOnlyList<(string Code, string Label)> scopes = Array.Empty<(string, string)>();
    private string scope = UixEvenBetterHandbook.ScopeAll;

    private UixRuntime? themeRuntime;
    private bool themeRecomposeQueued;
    private bool failureLogged;
    private bool disposed;

    /// <summary>A detail page was requested (history top) and is composed at the start of the next frame.</summary>
    private bool detailComposePending;

    // EvenBetterHandbook changes (overview open).
    // Volatile: also set by MarkDirty (EvenBetterHandbook's Changed event, marshalled to the main thread by EbhHandbookSkin).
    private volatile bool dirty;
    private long lastPollMs;
    private long lastFilterMs;
    private long lastStatusMs = -1;
    private long seenRevision = -1;
    private long seenStatusRevision = -1;

    // Detail page open: its title bar status follows EvenBetterHandbook (RefreshDetailStatus).
    private long lastDetailPollMs = -1;
    private long detailSeenRevision = -1;

    // EvenBetterHandbook's build status, as last read (ReadStatus).
    private UixEbhBuildState buildState = UixEbhBuildState.Loading;
    private string? seenPhase;
    private string statusLine = "";

    public EbhHandbookDialog(ICoreClientAPI capi, EvenBetterHandbookApi api, ILogger logger) : base(capi)
    {
        this.api = api;
        this.logger = logger;
        logElementFailure = ex => LogFailure("an element", ex);
        string? saved = capi.Settings.String[CategorySettingKey];
        category = string.IsNullOrEmpty(saved) ? null : saved;
        string? savedItemCategory = capi.Settings.String[ItemCategorySettingKey];
        itemCategory = string.IsNullOrEmpty(savedItemCategory) ? null : savedItemCategory;
        string? savedScope = capi.Settings.String[ScopeSettingKey];
        scope = string.IsNullOrEmpty(savedScope) ? UixEvenBetterHandbook.ScopeAll : savedScope;
        themeRuntime = UixRuntime.Current;
        if (themeRuntime is not null)
        {
            themeRuntime.ThemeChanged += OnThemeChanged;
        }
    }

    public override string ToggleKeyCombinationCode => "handbook";

    public override double DrawOrder => 0.2;

    public override bool PrefersUngrabbedMouse => true;

    public override bool CaptureAllInputs() => false;

    public string DialogTitle => Lang.Get("Survival Handbook");

    private bool ShowsPause => capi.IsSinglePlayer && !capi.OpenedToLan;

    /// <summary>EvenBetterHandbook reported a change (<c>Changed</c>): the open overview refreshes on one of the next frames.</summary>
    public void MarkDirty() => dirty = true;

    // ---------- open / close ----------

    public override void OnGuiOpened()
    {
        if (TryComposeOverview())
        {
            Filter(resetScroll: true);
        }
        base.OnGuiOpened();
        try
        {
            if (ShowsPause && !capi.Settings.Bool["noHandbookPause"])
            {
                capi.PauseGame(true);
            }
        }
        catch (Exception ex)
        {
            LogFailure("the pause", ex);
        }
    }

    public override void OnGuiClosed()
    {
        history.Clear();
        detailComposePending = false;
        searchText = "";
        try
        {
            // Nothing is drawn while closed; the next open rebuilds the list before drawing. Drop the page references: EvenBetterHandbook
            // disposes retired pages only while no presenter window is open.
            shown.Clear();
            shownKeys.Clear();
            rows.Clear();
            DisposeGroupHeaders();
            if (ShowsPause && !capi.Settings.Bool["noHandbookPause"] && !UixSafeApi.OpenedGuis(capi).Any(d => d is GuiDialogCreateCharacter))
            {
                capi.PauseGame(false);
            }
        }
        catch (Exception ex)
        {
            LogFailure("closing", ex);
        }
        base.OnGuiClosed();
    }

    public override bool TryOpen()
    {
        if (UixRuntime.Current is null)
        {
            return false;
        }
        return base.TryOpen();
    }

    // ---------- composers ----------

    private static ElementBounds Placement()
        => ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.None).WithAlignment(EnumDialogArea.CenterFixed).WithFixedPosition(0.0, 70.0);

    /// <summary>The tabs from EvenBetterHandbook and the selected index; an unknown remembered category falls back to Everything.</summary>
    private GuiTab[] BuildTabs(out int selected)
    {
        tabs = api.GetTabs() ?? Array.Empty<(string?, string, float)>();
        selected = Math.Max(0, UixEvenBetterHandbook.TabIndex(TabCodes(), category));
        if (tabs.Count > 0 && !string.Equals(tabs[selected].Code, category, StringComparison.Ordinal))
        {
            category = tabs[selected].Code;
        }
        var guiTabs = new GuiTab[tabs.Count];
        for (int i = 0; i < tabs.Count; i++)
        {
            guiTabs[i] = new HandbookTab
            {
                DataInt = i,
                Name = tabs[i].Label,
                PaddingTop = tabs[i].GapBefore,
                CategoryCode = tabs[i].Code,
            };
        }
        return guiTabs;
    }

    private string?[] TabCodes()
    {
        var codes = new string?[tabs.Count];
        for (int i = 0; i < tabs.Count; i++)
        {
            codes[i] = tabs[i].Code;
        }
        return codes;
    }

    private UixHandbookGeometry Geometry(UixTheme theme, GuiTab[] guiTabs)
        => UixHandbookDialog.Geometry(theme, UixHandbookLayout.DefaultListHeight, guiTabs, ShowsPause);

    private HandbookFrameContent Frame(GuiTab[] guiTabs, int selected, bool onDetail)
        => new(UixHandbookDialog.TabItems(guiTabs), selected, index => OnTab(index, onDetail), ShowsPause,
            !capi.Settings.Bool["noHandbookPause"], OnTogglePause, OnBack);

    /// <summary>
    /// Builds the overview composer. It becomes <see cref="overview"/> only after a successful <c>Compose()</c>; on failure the field
    /// is null (the same-name composer it replaced is already disposed by <c>CreateCompo</c>) and the exception propagates.
    /// </summary>
    private void ComposeOverview()
    {
        // CreateCompo below disposes the previous composer of this name: never keep a reference to it.
        overview = null;
        UixTheme theme = UixMachineDialogs.Theme();
        GuiTab[] guiTabs = BuildTabs(out int selected);
        UixHandbookGeometry g = Geometry(theme, guiTabs);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, OverviewComposerKey, Placement(), g.Width, g.Height, DialogTitle,
            () => TryClose(), logElementFailure);
        UixHandbookDialog.AddFrame(composer, g, HandbookOrigin.Dialog, Frame(guiTabs, selected, onDetail: false), theme);
        ReadStatus();
        HandbookCategoryContent? categoryContent = ItemCategoryContent();
        HandbookSearchOptionsContent? searchOptions = SearchOptionsContent();
        UixSearchInput search = UixHandbookDialog.AddOverviewContent(composer, capi, g, HandbookOrigin.Dialog, searchText, OnSearchChanged,
            shown, OnListClick, OnOverviewScroll, OnCloseButton, theme, OnBack, categoryContent, emptyCountText: EmptyCountText,
            searchOptions: searchOptions);

        composer.Compose();
        ShowStatusIn(composer);
        overview = composer;
        if (composer.GetElement(UixHandbookDialog.ListKey) is GuiElementFlatList list)
        {
            composer.GetScrollbar(UixHandbookDialog.ScrollbarKey).SetHeights(g.List.Height, (float)list.insideBounds.fixedHeight);
        }
        composer.FocusElement(search.Editor.TabIndex);
    }

    /// <summary>
    /// Reads EvenBetterHandbook's build status into <see cref="buildState"/> and <see cref="statusLine"/> (contained: a failed read keeps
    /// the previous state, line and phase and reports no change, so one bad poll neither drops Loading / Building nor forces a re-filter).
    /// True when the phase differs from the previous read. Remembers the contract v2 <c>StatusRevision</c> read before the status (a change
    /// in between shows on the next poll).
    /// </summary>
    private bool ReadStatus()
    {
        lastStatusMs = capi.ElapsedMilliseconds;
        string? phase;
        try
        {
            long? statusRev = api.StatusRevision is { } statusRevision ? statusRevision() : null;
            bool ready = api.IsReady();
            (string p, _, _, string line) = api.GetStatus();
            phase = p;
            if (statusRev is { } rev)
            {
                seenStatusRevision = rev;
            }
            buildState = UixEvenBetterHandbook.BuildState(ready, p);
            statusLine = line ?? "";
        }
        catch (Exception ex)
        {
            LogFailure("the status", ex);
            return false;
        }
        bool changed = !string.Equals(phase, seenPhase, StringComparison.Ordinal);
        seenPhase = phase;
        return changed;
    }

    /// <summary>The result count of an empty list while the build runs ("Loading…"); null once it settled ("0 results").</summary>
    private string? EmptyCountText() => UixEvenBetterHandbook.EmptyCountText(buildState, UixHandbookDialog.LoadingText());

    /// <summary>
    /// The item category dropdown (contract v2 with <c>GetCategories</c>; null otherwise): "All categories" and EvenBetterHandbook's
    /// categories in its order (item categories, then its <c>mod:&lt;modid&gt;</c> mod entries; codes and labels used as given, never read as
    /// creative tab codes); on Guides only the mod entries (<see cref="UixEvenBetterHandbook.CategoriesFor"/>, EvenBetterHandbook's rule).
    /// The remembered selection is checked against all categories: kept while the build runs and dropped (not saved) once it settled
    /// without that category; a creative item category shows as "All categories" on Guides and stays remembered for the other tabs
    /// (<see cref="UixEvenBetterHandbook.ItemCategoryFor"/>). Enabled where the filter applies and the tab has categories.
    /// </summary>
    private HandbookCategoryContent? ItemCategoryContent()
    {
        if (!api.HasCategories)
        {
            itemCategories = Array.Empty<(string, string)>();
            itemCategoryOptions = Array.Empty<UixHandbookCategory>();
            tabCategoryOptions = Array.Empty<UixHandbookCategory>();
            return null;
        }
        itemCategories = api.GetCategories!() ?? Array.Empty<(string, string)>();
        itemCategoryOptions = CategoryOptions(itemCategories);
        itemCategory = UixHandbookCategoryFilter.Resolve(itemCategoryOptions, itemCategory, buildState == UixEbhBuildState.Settled);
        tabCategoryOptions = CategoryOptions(UixEvenBetterHandbook.CategoriesFor(category, itemCategories));
        return new HandbookCategoryContent(CategorySelectOptions(tabCategoryOptions), TabCategoryIndex(), OnItemCategory, ItemCategoryEnabled());
    }

    /// <summary>The dropdown options of EvenBetterHandbook's (code, label) entries: empty codes left out, an empty label shows the code.</summary>
    private static IReadOnlyList<UixHandbookCategory> CategoryOptions(IReadOnlyList<(string Code, string Label)> entries)
    {
        var options = new List<UixHandbookCategory>(entries.Count);
        foreach ((string code, string label) in entries)
        {
            if (!string.IsNullOrEmpty(code))
            {
                options.Add(new UixHandbookCategory(code, string.IsNullOrEmpty(label) ? code : label));
            }
        }
        return options;
    }

    /// <summary>"All categories" followed by <paramref name="options"/>.</summary>
    private static List<UixSelectOption> CategorySelectOptions(IReadOnlyList<UixHandbookCategory> options)
    {
        var items = new List<UixSelectOption>(options.Count + 1) { new(UixHandbookDialog.AllCategoriesText()) };
        foreach (UixHandbookCategory option in options)
        {
            items.Add(new UixSelectOption(option.Name));
        }
        return items;
    }

    /// <summary>The dropdown index of the item category in effect on the current tab (0 = "All categories").</summary>
    private int TabCategoryIndex()
        => UixHandbookCategoryFilter.IndexOf(tabCategoryOptions, UixEvenBetterHandbook.ItemCategoryFor(category, itemCategory));

    private bool ItemCategoryEnabled() => tabCategoryOptions.Count != 0 && UixEvenBetterHandbook.ItemCategoryAppliesTo(category);

    private void OnItemCategory(int index)
    {
        try
        {
            string? code = UixHandbookCategoryFilter.CodeAt(tabCategoryOptions, index);
            // Compared with the category in effect: picking "All categories" again on Guides keeps a remembered item category.
            if (string.Equals(code, UixEvenBetterHandbook.ItemCategoryFor(category, itemCategory), StringComparison.Ordinal))
            {
                return;
            }
            itemCategory = code;
            capi.Settings.String[ItemCategorySettingKey] = code ?? "";
            Filter(resetScroll: true); // the list only; the dropdown's composer is not recomposed
        }
        catch (Exception ex)
        {
            LogFailure("the item category", ex);
        }
    }

    /// <summary>
    /// After a tab change: the dropdown's options for the new tab (<see cref="UixEvenBetterHandbook.CategoriesFor"/>; replaced in place when
    /// they differ, no recompose), its selection (the item category in effect there) and whether it is enabled.
    /// </summary>
    private void SyncItemCategory()
    {
        if (overview?.GetElement(UixHandbookDialog.CategoryKey) is not UixSelect select)
        {
            return;
        }
        IReadOnlyList<UixHandbookCategory> next = CategoryOptions(UixEvenBetterHandbook.CategoriesFor(category, itemCategories));
        if (!next.SequenceEqual(tabCategoryOptions))
        {
            tabCategoryOptions = next;
            select.SetOptions(CategorySelectOptions(next), TabCategoryIndex());
        }
        else
        {
            select.SelectedIndex = TabCategoryIndex();
        }
        select.Enabled = ItemCategoryEnabled();
    }

    /// <summary>
    /// The search options button's scope menu (contract v2 with <c>GetSearchScopes</c>; null otherwise): one radio item per scope, the
    /// current one checked (<see cref="UixEvenBetterHandbook.ResolveScope"/>).
    /// </summary>
    private HandbookSearchOptionsContent? SearchOptionsContent()
    {
        if (!api.HasSearchScopes)
        {
            scopes = Array.Empty<(string, string)>();
            return null;
        }
        scopes = api.GetSearchScopes!() ?? Array.Empty<(string, string)>();
        if (scopes.Count == 0)
        {
            return null;
        }
        var codes = new string?[scopes.Count];
        for (int i = 0; i < scopes.Count; i++)
        {
            codes[i] = scopes[i].Code;
        }
        scope = UixEvenBetterHandbook.ResolveScope(codes, scope);
        var items = new List<UixMenuItem>(scopes.Count);
        foreach ((string code, string label) in scopes)
        {
            items.Add(UixMenuItem.Radio(string.IsNullOrEmpty(label) ? code ?? "" : label, UixEvenBetterHandbook.ScopeMenuGroup,
                string.Equals(code, scope, StringComparison.Ordinal)));
        }
        return new HandbookSearchOptionsContent(items, OnScope, SearchOptionsText());
    }

    private static string SearchOptionsText() => UixSettingsPages.L("ebh-searchoptions", "Search options");

    private void OnScope(UixMenuActivation activation)
    {
        try
        {
            if (activation.Index < 0 || activation.Index >= scopes.Count || string.IsNullOrEmpty(scopes[activation.Index].Code))
            {
                return;
            }
            string code = scopes[activation.Index].Code;
            if (string.Equals(code, scope, StringComparison.Ordinal))
            {
                return;
            }
            scope = code;
            capi.Settings.String[ScopeSettingKey] = code;
            Filter(resetScroll: true); // the list only; the menu's composer is not recomposed
        }
        catch (Exception ex)
        {
            LogFailure("the search scope", ex);
        }
    }

    /// <summary>
    /// <see cref="ComposeOverview"/> contained: false (logged) when it failed; <see cref="overview"/> is then null and the next frame
    /// closes the dialog (closing from inside <c>TryOpen</c> would leave the game's open-dialog list inconsistent).
    /// </summary>
    private bool TryComposeOverview()
    {
        try
        {
            ComposeOverview();
            SyncSingleComposer();
            return true;
        }
        catch (Exception ex)
        {
            overview = null;
            LogFailure("the overview", ex);
            return false;
        }
    }

    private void ComposeDetail()
    {
        UixHandbookHistoryEntry? entry = history.Top;
        if (entry?.PageCode is not { } code)
        {
            return;
        }
        GuiHandbookPage? page = api.TryGetPage(code);
        if (page is null)
        {
            history.Back();
            return;
        }
        UixTheme theme = UixMachineDialogs.Theme();
        GuiTab[] guiTabs = BuildTabs(out int selected);
        UixHandbookGeometry g = Geometry(theme, guiTabs);
        bool bookmarks = api.HasBookmarks;
        if (bookmarks)
        {
            g = UixHandbookLayout.WithDetailHeader(g);
        }

        UixSafeApi.World(capi)?.FrameProfiler?.Mark("betteruix-ebh-opendetailpage-1");
        // CreateCompo disposes the previous composer of this name: drop our reference first, assign after a successful compose.
        detail = null;
        detailPageElement = null;
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, DetailComposerKey, Placement(), g.Width, g.Height, DialogTitle,
            () => TryClose(), logElementFailure);
        UixHandbookDialog.AddFrame(composer, g, HandbookOrigin.Dialog, Frame(guiTabs, selected, onDetail: true), theme);
        if (bookmarks)
        {
            AddBookmarkToggle(composer, g, theme, code);
        }
        composer.AddUixPanel(HandbookOrigin.Dialog.Bounds(g.PageWell), key: UixHandbookDialog.PageWellKey);

        ElementBounds textBounds = HandbookOrigin.Dialog.Bounds(g.Page);
        composer.BeginClip(textBounds.ForkBoundingParent());
        page.ComposePage(composer, textBounds, api.GetAllStacks() ?? Array.Empty<ItemStack>(), OpenDetailPageFor);
        GuiElement pageElement = composer.LastAddedElement;
        composer.EndClip();
        UixHandbookDialog.AddDetailContent(composer, g, HandbookOrigin.Dialog, OnDetailScroll, OnOverviewButton, OnCloseButton, OnBack);
        composer.Compose();
        ShowStatusIn(composer);
        detail = composer;
        detailPageElement = pageElement;
        UixSafeApi.World(capi)?.FrameProfiler?.Mark("betteruix-ebh-opendetailpage-compose");

        float pageHeight = (float)pageElement.Bounds.fixedHeight;
        string text = searchText;
        float pos = UixHandbookLayout.InitialPageScroll(entry.PosY, pageHeight, g.Page.Height, () => page.GetSearchTextPosRel(text));
        GuiElementScrollbar scrollbar = composer.GetScrollbar(UixHandbookDialog.ScrollbarKey);
        scrollbar.SetHeights(g.Page.Height, pageHeight);
        scrollbar.CurrentYPosition = pos;
        OnDetailScroll(pos);
    }

    /// <summary>
    /// The bookmark toggle in the detail header row (where the overview has its search field): an outline button "Bookmark" when the page
    /// is not bookmarked, a primary button "Bookmarked" when it is (existing button classes <c>button.outline</c> / <c>button.primary</c>).
    /// </summary>
    private void AddBookmarkToggle(GuiComposer composer, UixHandbookGeometry g, UixTheme theme, string pageCode)
    {
        bool on = api.IsBookmarked!(pageCode);
        string label = on ? BookmarkedText() : BookmarkText();
        float width = Math.Max(UixTextDialogs.MeasureButton(BookmarkText(), theme), UixTextDialogs.MeasureButton(BookmarkedText(), theme));
        width = Math.Min(Math.Max(width, UixHandbookLayout.BackWidth), g.ListWell.Width);
        UixRect rect = g.Search with { Width = width };
        composer.AddUixTextButton(label, () => OnToggleBookmark(pageCode), HandbookOrigin.Dialog.Bounds(rect),
            on ? UixButtonVariant.Primary : UixButtonVariant.Outline, key: BookmarkKey);
    }

    private static string BookmarkText() => UixSettingsPages.L("ebh-bookmark", "Bookmark");

    private static string BookmarkedText() => UixSettingsPages.L("ebh-bookmarked", "Bookmarked");

    private bool OnToggleBookmark(string pageCode)
    {
        try
        {
            if (api.IsBookmarked is { } isBookmarked && api.SetBookmarked is { } set)
            {
                set(pageCode, !isBookmarked(pageCode));
                capi.Gui.PlaySound("menubutton_press");
                // The bookmarks tab's list changes with it (also signalled by Changed when EvenBetterHandbook bumps its revision).
                dirty = true;
                // Same page (scroll position kept by the history entry), new toggle state; next frame (this click runs inside the
                // detail composer that the recompose disposes).
                RequestDetailCompose();
            }
        }
        catch (Exception ex)
        {
            LogFailure("the bookmark toggle", ex);
        }
        return true;
    }

    // ---------- list ----------

    /// <summary>
    /// Vanilla <c>FilterItems</c> through EvenBetterHandbook's search: the current tab's category and the search text (empty: vanilla's
    /// page order), duplicates left out, all matches; with contract v2 grouped (<c>SearchGroups</c>, plus the item category and the
    /// scope) with a header row before each group (<see cref="UixEvenBetterHandbook.ListRows"/>). Rows are reused per page object and
    /// headers per group code across refreshes. Without <paramref name="resetScroll"/> the top page stays where it was
    /// (<see cref="UixEvenBetterHandbook.AnchorScroll"/>).
    /// </summary>
    private void Filter(bool resetScroll)
    {
        string?[] oldKeys = resetScroll ? Array.Empty<string?>() : shownKeys.ToArray();
        shown.Clear();
        shownKeys.Clear();
        var next = new Dictionary<GuiHandbookPage, EbhHandbookListItem>(ReferenceEqualityComparer.Instance);
        try
        {
            seenRevision = api.Revision();
            if (api.SearchGroups is { } searchGroups)
            {
                (IReadOnlyList<(string Group, string Label, IReadOnlyList<GuiHandbookPage> Pages)> groups, _) = searchGroups(searchText ?? "",
                    category, UixEvenBetterHandbook.ItemCategoryFor(category, itemCategory), scopes.Count != 0 ? scope : null, 0);
                AddGroups(groups ?? Array.Empty<(string, string, IReadOnlyList<GuiHandbookPage>)>(), next);
            }
            else
            {
                (IReadOnlyList<GuiHandbookPage> pages, _) = api.Search(searchText ?? "", category, 0);
                foreach (GuiHandbookPage page in pages ?? Array.Empty<GuiHandbookPage>())
                {
                    AddPage(page, next);
                }
            }
        }
        catch (Exception ex)
        {
            LogFailure("the search", ex);
        }
        rows = next;
        lastFilterMs = capi.ElapsedMilliseconds;
        if (overview?.GetElement(UixHandbookDialog.ListKey) is not GuiElementFlatList list)
        {
            return;
        }
        GuiElementScrollbar scrollbar = overview.GetScrollbar(UixHandbookDialog.ScrollbarKey);
        float oldScroll = resetScroll ? 0f : scrollbar.CurrentYPosition;
        list.CalcTotalHeight();
        float total = (float)list.insideBounds.fixedHeight;
        scrollbar.SetHeights(UixHandbookLayout.DefaultListHeight, total);
        scrollbar.CurrentYPosition = resetScroll ? 0f : UixEvenBetterHandbook.AnchorScroll(oldKeys, oldScroll, shownKeys,
            list.unscaledCellHeight + list.unscaledCellSpacing, total - UixHandbookLayout.DefaultListHeight);
        OnOverviewScroll(scrollbar.CurrentYPosition);
    }

    /// <summary>
    /// The grouped results in order, a header row before each group when the list shows headers (<see cref="UixEvenBetterHandbook.ShowHeaders"/>);
    /// null pages are left out and a page listed in several tiers shows once, in its first (<see cref="UixEvenBetterHandbook.DistinctGroupPages"/>).
    /// </summary>
    private void AddGroups(IReadOnlyList<(string Group, string Label, IReadOnlyList<GuiHandbookPage> Pages)> groups,
        Dictionary<GuiHandbookPage, EbhHandbookListItem> next)
    {
        var sources = new IReadOnlyList<GuiHandbookPage?>?[groups.Count];
        var codes = new string?[groups.Count];
        for (int i = 0; i < groups.Count; i++)
        {
            sources[i] = groups[i].Pages;
            codes[i] = groups[i].Group;
        }
        List<GuiHandbookPage>[] pagesPerGroup = UixEvenBetterHandbook.DistinctGroupPages(sources, page => page.PageCode);
        var sizes = new int[groups.Count];
        for (int i = 0; i < groups.Count; i++)
        {
            sizes[i] = pagesPerGroup[i].Count;
        }
        foreach (UixEbhListRow row in UixEvenBetterHandbook.ListRows(codes, sizes))
        {
            if (!row.IsHeader)
            {
                AddPage(pagesPerGroup[row.Group][row.Page], next);
                continue;
            }
            (string code, string label, _) = groups[row.Group];
            string key = code ?? "";
            if (!groupHeaders.TryGetValue(key, out UixFlatListGroupHeader? header))
            {
                header = new UixFlatListGroupHeader(capi, label ?? "");
                groupHeaders[key] = header;
            }
            header.Text = label ?? "";
            shown.Add(header);
            shownKeys.Add(null);
        }
    }

    private void AddPage(GuiHandbookPage? page, Dictionary<GuiHandbookPage, EbhHandbookListItem> next)
    {
        if (page is null)
        {
            return;
        }
        if (!next.TryGetValue(page, out EbhHandbookListItem? row) && !rows.TryGetValue(page, out row))
        {
            row = new EbhHandbookListItem(page, logger);
        }
        next[page] = row;
        shown.Add(row);
        shownKeys.Add(page.PageCode);
    }

    private void DisposeGroupHeaders()
    {
        foreach (UixFlatListGroupHeader header in groupHeaders.Values)
        {
            header.Dispose();
        }
        groupHeaders.Clear();
    }

    private void OnSearchChanged(string text)
    {
        if (string.Equals(text, searchText, StringComparison.Ordinal))
        {
            return;
        }
        searchText = text ?? "";
        Filter(resetScroll: true); // contains its own failures
    }

    private void OnListClick(int index)
    {
        // Header rows have no page code (and UixFlatList does not report presses on them).
        if (index < 0 || index >= shownKeys.Count || shownKeys[index] is not { } code)
        {
            return;
        }
        history.PushListClick(code);
        RequestDetailCompose();
    }

    private void OnOverviewScroll(float value)
    {
        if (overview?.GetElement(UixHandbookDialog.ListKey) is GuiElementFlatList list)
        {
            list.insideBounds.fixedY = 3f - value;
            list.insideBounds.CalcWorldBounds();
        }
    }

    private void OnDetailScroll(float value)
    {
        GuiElement? page = detail?.GetElement(UixHandbookDialog.RichtextKey) ?? detailPageElement;
        if (page is null || detail is null)
        {
            return;
        }
        page.Bounds.fixedY = 3f - value;
        page.Bounds.CalcWorldBounds();
        if (history.Top is { IsSearch: false } top && detail.GetElement(UixHandbookDialog.ScrollbarKey) is GuiElementScrollbar bar)
        {
            top.PosY = bar.CurrentYPosition;
        }
    }

    // ---------- navigation (vanilla semantics) ----------

    /// <summary>
    /// Vanilla <c>OpenDetailPageFor</c> (links, item slots in pages, EvenBetterHandbook's <c>openPage</c>): false when the page is unknown;
    /// the same page already on top stays as it is. The page is composed at the start of the next frame (a page link calls this from
    /// inside the detail composer the compose replaces); a failure then is logged and falls back to the overview.
    /// </summary>
    public bool OpenDetailPageFor(string pageCode)
    {
        capi.Gui.PlaySound("menubutton_press");
        if (string.IsNullOrEmpty(pageCode) || !api.HasPage(pageCode))
        {
            return false;
        }
        if (history.PushPage(pageCode))
        {
            RequestDetailCompose();
        }
        return true;
    }

    /// <summary>Composes the history's top page at the start of the next frame (<see cref="OnRenderGUI"/>), outside any click dispatch.</summary>
    private void RequestDetailCompose() => detailComposePending = true;

    private bool TryComposeDetail()
    {
        detailComposePending = false;
        try
        {
            ComposeDetail();
            SyncSingleComposer();
            return !history.ShowsOverview;
        }
        catch (Exception ex)
        {
            LogFailure("a page", ex);
            // The previous detail composer may already be disposed: fall back to the overview.
            detail?.Dispose();
            detail = null;
            detailPageElement = null;
            history.Clear();
            SyncSingleComposer();
            return false;
        }
    }

    /// <summary>The composer to show: the overview, or the detail page when one is on top (the overview when it is missing).</summary>
    private GuiComposer? CurrentComposer() => history.ShowsOverview ? overview : detail ?? overview;

    /// <summary>Points <c>SingleComposer</c> at <see cref="CurrentComposer"/> (after every compose: never leave it on a disposed composer).</summary>
    private void SyncSingleComposer()
    {
        if (CurrentComposer() is { } current && !ReferenceEquals(SingleComposer, current))
        {
            SingleComposer = current;
        }
    }

    /// <summary>Vanilla <c>Search(text)</c> (<c>handbooksearch://</c> links, EvenBetterHandbook's <c>open(text)</c>): all categories, the text in the search box.</summary>
    public void Search(string text)
    {
        text ??= "";
        category = null;
        if (overview is null && !TryComposeOverview())
        {
            return;
        }
        if (history.PushSearch(text))
        {
            capi.Gui.PlaySound("menubutton_press");
        }
        SyncOverviewTab();
        SetSearchBox(text);
    }

    /// <summary>
    /// EvenBetterHandbook's contract 3 <c>openSearch(query, tabCode, category, scope)</c> (<c>OpenSearch</c>, <c>handbooksearch://?q=..&amp;tab=..</c>
    /// links with state): per value null keeps the window's, <c>""</c> resets it (Everything, no item category, scope "all"), a code the
    /// window does not offer is ignored (<see cref="UixEvenBetterHandbook.OpenSearchValue"/>). Remembered like the user's choices and pushed
    /// as a history step, like <see cref="Search"/>.
    /// </summary>
    public void OpenSearch(string? query, string? tabCode, string? itemCategoryCode, string? scopeCode)
    {
        // The overview first: the tabs, categories and scopes it offers are read while composing it.
        if (overview is null && !TryComposeOverview())
        {
            return;
        }
        string text = query ?? searchText ?? "";
        category = UixEvenBetterHandbook.OpenSearchValue(tabCode, category, TabCodes(), null);
        itemCategory = UixEvenBetterHandbook.OpenSearchValue(itemCategoryCode, itemCategory, EntryCodes(itemCategories), null);
        string nextScope = UixEvenBetterHandbook.OpenSearchValue(scopeCode, scope, EntryCodes(scopes), UixEvenBetterHandbook.ScopeAll)
            ?? UixEvenBetterHandbook.ScopeAll;
        bool scopeChanged = !string.Equals(nextScope, scope, StringComparison.Ordinal);
        scope = nextScope;
        capi.Settings.String[CategorySettingKey] = category ?? "";
        capi.Settings.String[ItemCategorySettingKey] = itemCategory ?? "";
        capi.Settings.String[ScopeSettingKey] = scope;
        if (history.PushSearch(text))
        {
            capi.Gui.PlaySound("menubutton_press");
        }
        // The scope menu's radio items are built when composing: recompose for a new scope (the search text goes in from the field).
        searchText = text;
        if (scopeChanged && !TryComposeOverview())
        {
            return; // the next frame closes the window
        }
        SyncOverviewTab();
        SyncItemCategory();
        SetSearchBox(text);
    }

    private static IEnumerable<string?> EntryCodes(IReadOnlyList<(string Code, string Label)> entries)
    {
        foreach ((string code, _) in entries)
        {
            yield return code;
        }
    }

    /// <summary>
    /// A <c>handbook://tab-{code}</c> link (vanilla <c>selectTab</c>, EvenBetterHandbook's <c>selectTab</c>). Unlike vanilla, a detail page on
    /// top is closed, so the selected tab is actually shown.
    /// </summary>
    public void SelectTabFromLink(string code)
    {
        history.Clear();
        SelectCategory(code);
        SyncOverviewTab();
    }

    private void OnTab(int index, bool onDetail)
    {
        try
        {
            if (index < 0 || index >= tabs.Count)
            {
                return;
            }
            if (onDetail)
            {
                history.Clear();
            }
            SelectCategory(tabs[index].Code);
            // Vanilla leaves the overview's tabs on the old category after a tab click on the detail page.
            SyncOverviewTab();
        }
        catch (Exception ex)
        {
            LogFailure("a tab", ex);
        }
    }

    private void SelectCategory(string? code)
    {
        category = code;
        capi.Settings.String[CategorySettingKey] = code ?? "";
        SyncItemCategory();
        Filter(resetScroll: true);
    }

    private void SyncOverviewTab()
    {
        if (overview?.GetElement(UixHandbookDialog.TabsKey) is UixNavList nav && tabs.Count > 0)
        {
            nav.SelectedIndex = Math.Max(0, UixEvenBetterHandbook.TabIndex(TabCodes(), category));
        }
    }

    /// <summary>Puts <paramref name="text"/> into the search box and re-filters (the category may have changed too).</summary>
    private void SetSearchBox(string text)
    {
        // Set first: the editor's change callback then sees no change and does not filter a second time.
        searchText = text;
        if (overview?.GetElement(UixHandbookDialog.SearchKey) is GuiElementEditableTextBase editor)
        {
            editor.SetValue(text);
        }
        Filter(resetScroll: true);
    }

    private bool OnBack()
    {
        try
        {
            GoBack();
        }
        catch (Exception ex)
        {
            LogFailure("Back", ex);
        }
        return true;
    }

    private void GoBack()
    {
        if (history.Count == 0)
        {
            return;
        }
        UixHandbookHistoryEntry? top = history.Back();
        if (top is null)
        {
            return;
        }
        if (top.IsSearch)
        {
            Search(top.SearchText!);
        }
        else
        {
            // Next frame: Back on the detail page runs inside the detail composer the recompose disposes.
            RequestDetailCompose();
        }
    }

    private bool OnOverviewButton()
    {
        history.Clear();
        return true;
    }

    private bool OnCloseButton()
    {
        TryClose();
        return true;
    }

    private void OnTogglePause(bool on)
    {
        try
        {
            capi.PauseGame(on);
            capi.Settings.Bool["noHandbookPause"] = !on;
        }
        catch (Exception ex)
        {
            LogFailure("the pause switch", ex);
        }
    }

    // ---------- frame ----------

    public override void OnRenderGUI(float deltaTime)
    {
        try
        {
            // Composes first (a requested page, a refresh that recomposes the overview), then picks the composer to draw: base.OnRenderGUI
            // must never draw a composer one of these just disposed.
            if (detailComposePending)
            {
                TryComposeDetail(); // contained
            }
            if (overview is not null && ReferenceEquals(CurrentComposer(), overview))
            {
                Refresh(); // contained; may recompose the overview
            }
            else if (detail is not null && ReferenceEquals(CurrentComposer(), detail))
            {
                RefreshDetailStatus(); // contained; in place, never recomposes
            }
            GuiComposer? current = CurrentComposer();
            if (current is null)
            {
                TryClose();
                return;
            }
            SyncSingleComposer();
            if (ReferenceEquals(current, overview) && current.GetElement(UixHandbookDialog.BackKey) is GuiElementTextButton back)
            {
                back.Enabled = history.CanGoBack;
            }
            base.OnRenderGUI(deltaTime);
        }
        catch (Exception ex)
        {
            // Never into the game loop: log once and close (the next open rebuilds everything).
            LogFailure("a frame", ex);
            history.Clear();
            overview = null;
            detail = null;
            detailPageElement = null;
            TryClose();
        }
    }

    /// <summary>
    /// While the overview shows: when EvenBetterHandbook reported a change (<see cref="MarkDirty"/>, or its revision moved, compared every
    /// <see cref="PollIntervalMs"/>), the status line follows (while the build runs at most every <see cref="PollIntervalMs"/>) and the
    /// list is re-filtered (scroll kept) when <see cref="UixEvenBetterHandbook.ShouldRefilter"/> says so (a running build re-filters at
    /// most every <see cref="UixEvenBetterHandbook.BuildingRefilterIntervalMs"/> or on a phase change, a settled one at once); changed
    /// tabs recompose the overview first. With contract v2 the same poll also compares <c>StatusRevision</c>: when only it moved
    /// (progress counts, <see cref="UixEvenBetterHandbook.StatusOnlyChanged"/>) the status line and count text follow without a
    /// re-filter, unless that read shows a phase change (then the list re-filters at once, as on any phase change). At most one refresh per
    /// frame.
    /// </summary>
    private void Refresh()
    {
        long now = capi.ElapsedMilliseconds;
        try
        {
            bool statusPhaseChanged = false;
            if (!dirty && now - lastPollMs >= PollIntervalMs)
            {
                lastPollMs = now;
                dirty = api.Revision() != seenRevision;
                if (UixEvenBetterHandbook.StatusOnlyChanged(dirty, api.StatusRevision?.Invoke(), seenStatusRevision))
                {
                    statusPhaseChanged = ReadStatus();
                    ShowStatus();
                    if (!statusPhaseChanged)
                    {
                        return; // progress only: no re-filter
                    }
                    dirty = true; // a phase change without a Revision move yet: re-filter now, like any phase change
                }
            }
            if (!dirty)
            {
                return;
            }
            bool phaseChanged;
            if (statusPhaseChanged)
            {
                phaseChanged = true; // the status was read and shown just above
            }
            else
            {
                bool statusDue = buildState == UixEbhBuildState.Settled || lastStatusMs < 0 || now < lastStatusMs
                    || now - lastStatusMs >= PollIntervalMs;
                if (!statusDue)
                {
                    return;
                }
                phaseChanged = ReadStatus();
                ShowStatus();
            }
            if (!UixEvenBetterHandbook.ShouldRefilter(dirty, buildState, phaseChanged, now - lastFilterMs))
            {
                return; // still dirty: the status is read again after PollIntervalMs
            }
            dirty = false;
            if (OverviewChanged())
            {
                if (!TryComposeOverview())
                {
                    return; // the next frame closes the window
                }
                SyncOverviewTab();
            }
            Filter(resetScroll: false);
        }
        catch (Exception ex)
        {
            LogFailure("the refresh", ex);
        }
    }

    /// <summary>
    /// While a detail page shows: every <see cref="PollIntervalMs"/> the status line follows EvenBetterHandbook in the detail title bar (and
    /// the hidden overview's, <see cref="ShowStatus"/>), in place without a recompose: with contract v2 when <c>StatusRevision</c> moved,
    /// else (v1: the status follows <c>Revision</c>) when <c>Revision</c> moved since the last read here. The list is not re-filtered (it
    /// is not shown); <see cref="Refresh"/> catches up from <c>Revision</c> when the overview shows again.
    /// </summary>
    private void RefreshDetailStatus()
    {
        long now = capi.ElapsedMilliseconds;
        if (lastDetailPollMs >= 0 && now >= lastDetailPollMs && now - lastDetailPollMs < PollIntervalMs)
        {
            return;
        }
        lastDetailPollMs = now;
        try
        {
            bool changed;
            if (api.StatusRevision is { } statusRevision)
            {
                changed = statusRevision() != seenStatusRevision;
            }
            else
            {
                long revision = api.Revision();
                changed = revision != detailSeenRevision;
                detailSeenRevision = revision;
            }
            if (changed)
            {
                if (ReadStatus())
                {
                    dirty = true; // a phase change: the overview re-filters as soon as it shows again, not after the next poll
                }
                ShowStatus();
            }
        }
        catch (Exception ex)
        {
            LogFailure("the status", ex);
        }
    }

    /// <summary>
    /// Whether the overview must be recomposed for EvenBetterHandbook's changes: other tabs, other item categories (they appear while it
    /// builds its pages) or other search scopes (a language change).
    /// </summary>
    private bool OverviewChanged()
    {
        if (!UixEvenBetterHandbook.SameTabs(tabs, api.GetTabs()))
        {
            return true;
        }
        if (api.HasCategories && !UixEvenBetterHandbook.SameEntries(itemCategories, api.GetCategories!()))
        {
            return true;
        }
        return api.HasSearchScopes && !UixEvenBetterHandbook.SameEntries(scopes, api.GetSearchScopes!());
    }

    /// <summary>
    /// The status line text from the last <see cref="ReadStatus"/>: nothing once the build settled (the title bar then shows the title
    /// only, like EvenBetterHandbook's own window), else EvenBetterHandbook's line, else "Loading…" while nothing is listable.
    /// </summary>
    private string StatusText()
    {
        if (buildState == UixEbhBuildState.Settled)
        {
            return "";
        }
        return statusLine.Length > 0 ? statusLine : buildState == UixEbhBuildState.Loading ? UixHandbookDialog.LoadingText() : "";
    }

    /// <summary>
    /// Shows the last read status: the status line in the title bars (<see cref="ShowStatusIn"/>), and the result count of an empty list
    /// (the flat list only reports count changes, so a list that stays empty would keep the text of the previous phase).
    /// </summary>
    private void ShowStatus()
    {
        if (detail is { } detailComposer)
        {
            ShowStatusIn(detailComposer);
        }
        if (overview is not { } composer)
        {
            return;
        }
        ShowStatusIn(composer);
        if (composer.GetElement(UixHandbookDialog.ResultCountKey) is not UixLabel count)
        {
            return;
        }
        // The flat list reports count changes only: set the text of an empty list here, so it follows the build state ("Loading…" while
        // it runs, "0 results" once it settled).
        int n = VisibleResultRows();
        if (n == 0)
        {
            string countText = EmptyCountText() ?? UixHandbookDialog.ResultCountText(n);
            if (!string.Equals(count.Text, countText, StringComparison.Ordinal))
            {
                count.Text = countText;
            }
        }
    }

    /// <summary>
    /// Puts the last read status line (<see cref="StatusText"/>) into <paramref name="composer"/>'s title bar
    /// (<see cref="UixThemedDialogTitleBar.StatusText"/>: right-aligned, muted, ellipsized; redrawn in place, no recompose).
    /// </summary>
    private void ShowStatusIn(GuiComposer composer)
    {
        if (composer.GetElement(UixMachineDialogs.TitleBarKey) is UixThemedDialogTitleBar bar)
        {
            bar.StatusText = StatusText();
        }
    }

    /// <summary>The number of visible result rows (group headers do not count), as the flat list counts them.</summary>
    private int VisibleResultRows()
    {
        int n = 0;
        foreach (IFlatListItem row in shown)
        {
            if (row.Visible && row is not IUixFlatListPassiveRow)
            {
                n++;
            }
        }
        return n;
    }

    // ---------- theme ----------

    private void OnThemeChanged(UixTheme theme)
    {
        if (themeRecomposeQueued)
        {
            return;
        }
        themeRecomposeQueued = true;
        // Next tick: the bridged GuiStyle values are written by then (DES-0012 tier B rule).
        capi.Event.EnqueueMainThreadTask(() =>
        {
            themeRecomposeQueued = false;
            try
            {
                // The task may run after Dispose (leaving the world): then nothing of this window is touched.
                if (disposed)
                {
                    return;
                }
                ResetRowTextures();
                if (!IsOpened())
                {
                    return;
                }
                if (!TryComposeOverview())
                {
                    TryClose();
                    return;
                }
                Filter(resetScroll: false);
                if (!history.ShowsOverview)
                {
                    TryComposeDetail();
                }
            }
            catch (Exception ex)
            {
                LogFailure("the theme recompose", ex);
                TryClose();
            }
        }, "betteruix-ebh-handbook-theme");
    }

    /// <summary>
    /// The list rows bake the bridged text colour into their textures (like vanilla's GUI-scale watcher): EvenBetterHandbook drops them
    /// through its optional <c>ResetRowTextures</c> (safe per page type; also while this window is closed). Without that member the rows
    /// keep their textures until EvenBetterHandbook rebuilds them; BetterUIX never disposes EvenBetterHandbook's pages. Contained.
    /// </summary>
    private void ResetRowTextures()
    {
        if (api.ResetRowTextures is not { } reset)
        {
            return;
        }
        try
        {
            reset();
        }
        catch (Exception ex)
        {
            LogFailure("the row textures", ex);
        }
    }

    private void LogFailure(string what, Exception ex)
    {
        if (!failureLogged)
        {
            failureLogged = true;
            logger.Error("[BetterUIX] EvenBetterHandbook skin: building {0} failed: {1}", what, ex);
        }
        else
        {
            logger.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: building {0} failed: {1}", what, ex.Message);
        }
    }

    public override void Dispose()
    {
        disposed = true;
        detailComposePending = false;
        if (themeRuntime is not null)
        {
            themeRuntime.ThemeChanged -= OnThemeChanged;
            themeRuntime = null;
        }
        // SingleComposer is one of these two: take it out of the dialog's composers so base.Dispose does not dispose it again.
        Composers.Remove("single");
        GuiComposer? o = overview;
        GuiComposer? dt = detail;
        overview = null;
        detail = null;
        detailPageElement = null;
        o?.Dispose();
        if (dt is not null && !ReferenceEquals(dt, o))
        {
            dt.Dispose();
        }
        shown.Clear();
        shownKeys.Clear();
        rows.Clear();
        DisposeGroupHeaders();
        base.Dispose();
    }
}
