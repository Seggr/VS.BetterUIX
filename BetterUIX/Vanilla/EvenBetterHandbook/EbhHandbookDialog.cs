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
/// <item>List: <c>Search(text, tab, all)</c> (vanilla's matching and order); EvenBetterHandbook's pages draw their own rows
/// (<see cref="EbhHandbookListItem"/>). The list and the status line (<c>GetStatus().Line</c>, where the converted handbook has its
/// item category dropdown) refresh while the window is open when EvenBetterHandbook reports a change (<c>Changed</c> / <c>Revision</c>),
/// at most every <see cref="RefilterIntervalMs"/>, scroll kept; changed tabs recompose the overview.</item>
/// <item>Detail pages: <c>TryGetPage(code).ComposePage(composer, bounds, GetAllStacks(), OpenDetailPageFor)</c>. With EvenBetterHandbook's
/// bookmarks, a header row above the page holds the bookmark toggle (button classes <c>button.outline</c> / <c>button.primary</c>).</item>
/// <item>History, Back, Overview, search links and the Pause game switch / pause rule (<c>noHandbookPause</c>) as in vanilla
/// (<see cref="UixHandbookBrowseHistory"/>; this window owns its history).</item>
/// </list>
/// Own composer names (never vanilla's <c>handbook-overview</c>: EvenBetterHandbook's stand-in dialog may compose that one) and vanilla's
/// toggle code <c>handbook</c> (like vanilla and EvenBetterHandbook's own window). Every failure is logged once and closes the window
/// (the next open rebuilds it). Main thread.
/// </summary>
internal sealed class EbhHandbookDialog : GuiDialog
{
    public const string OverviewComposerKey = "betteruix-ebh-overview";
    public const string DetailComposerKey = "betteruix-ebh-detail";
    public const string StatusKey = "betteruix-ebh-status";
    public const string BookmarkKey = "betteruix-ebh-bookmark";

    /// <summary>The remembered category tab (client setting; vanilla's own handbook keeps <c>currentSurvivalHandbookCategoryCode</c>).</summary>
    public const string CategorySettingKey = "betteruixEbhCategoryCode";

    /// <summary>How often the open overview compares EvenBetterHandbook's revision (ms; <c>Changed</c> is the main trigger).</summary>
    private const long PollIntervalMs = 250;

    /// <summary>Re-filtering for EvenBetterHandbook changes happens at most this often (ms).</summary>
    private const long RefilterIntervalMs = 500;

    private readonly EvenBetterHandbookApi api;
    private readonly ILogger logger;
    private readonly UixHandbookBrowseHistory history = new();
    private readonly List<IFlatListItem> shown = new();
    private readonly List<string> shownKeys = new();
    private readonly Action<Exception> logElementFailure;
    private Dictionary<GuiHandbookPage, EbhHandbookListItem> rows = new(ReferenceEqualityComparer.Instance);
    private GuiComposer? overview;
    private GuiComposer? detail;
    private GuiElement? detailPageElement;
    private IReadOnlyList<(string? Code, string Label, float GapBefore)> tabs = Array.Empty<(string?, string, float)>();
    private string searchText = "";
    private string? category;
    private UixRuntime? themeRuntime;
    private bool themeRecomposeQueued;
    private bool failureLogged;

    // EvenBetterHandbook changes (overview open).
    private bool dirty;
    private long lastPollMs;
    private long lastFilterMs;
    private long seenRevision = -1;
    private string statusText = "";

    public EbhHandbookDialog(ICoreClientAPI capi, EvenBetterHandbookApi api, ILogger logger) : base(capi)
    {
        this.api = api;
        this.logger = logger;
        logElementFailure = ex => LogFailure("an element", ex);
        string? saved = capi.Settings.String[CategorySettingKey];
        category = string.IsNullOrEmpty(saved) ? null : saved;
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
        searchText = "";
        try
        {
            // Nothing is drawn while closed; the next open rebuilds the list before drawing. Drop the page references: EvenBetterHandbook
            // disposes retired pages only while no presenter window is open.
            shown.Clear();
            shownKeys.Clear();
            rows.Clear();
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
        UixSearchInput search = UixHandbookDialog.AddOverviewContent(composer, capi, g, HandbookOrigin.Dialog, searchText, OnSearchChanged,
            shown, OnListClick, OnOverviewScroll, OnCloseButton, theme, OnBack, category: null, isLoading: IsLoading);

        // EvenBetterHandbook's status line, where the converted handbook has its item category dropdown (single line, ellipsized).
        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        UixRect statusRect = g.CategoryFilter with
        {
            Y = g.CategoryFilter.Y + MathF.Floor((g.CategoryFilter.Height - line) * 0.5f),
            Height = line,
        };
        statusText = StatusText();
        composer.AddInteractiveElement(new UixLabel(capi, statusText, HandbookOrigin.Dialog.Bounds(statusRect), UixTextSize.Sm, null,
            UixLabelTone.Muted, wrap: false), StatusKey);

        composer.Compose();
        overview = composer;
        if (composer.GetElement(UixHandbookDialog.ListKey) is GuiElementFlatList list)
        {
            composer.GetScrollbar(UixHandbookDialog.ScrollbarKey).SetHeights(g.List.Height, (float)list.insideBounds.fixedHeight);
        }
        composer.FocusElement(search.Editor.TabIndex);
    }

    /// <summary>Whether EvenBetterHandbook has no world handbook yet or is still loading (the result count then reads "Loading…").</summary>
    private bool IsLoading()
    {
        try
        {
            return !api.IsReady() || string.Equals(api.GetStatus().Phase, "loading", StringComparison.Ordinal);
        }
        catch (Exception)
        {
            return false;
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
                // Same page (scroll position kept by the history entry), new toggle state.
                TryComposeDetail();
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
    /// page order), duplicates left out, all matches. Rows are reused per page object across refreshes.
    /// </summary>
    private void Filter(bool resetScroll)
    {
        shown.Clear();
        shownKeys.Clear();
        var next = new Dictionary<GuiHandbookPage, EbhHandbookListItem>(ReferenceEqualityComparer.Instance);
        try
        {
            seenRevision = api.Revision();
            (IReadOnlyList<GuiHandbookPage> pages, _) = api.Search(searchText ?? "", category, 0);
            foreach (GuiHandbookPage page in pages)
            {
                if (page is null)
                {
                    continue;
                }
                if (!rows.TryGetValue(page, out EbhHandbookListItem? row))
                {
                    row = new EbhHandbookListItem(page, logger);
                }
                next[page] = row;
                shown.Add(row);
                shownKeys.Add(page.PageCode);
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
        list.CalcTotalHeight();
        GuiElementScrollbar scrollbar = overview.GetScrollbar(UixHandbookDialog.ScrollbarKey);
        scrollbar.SetHeights(UixHandbookLayout.DefaultListHeight, (float)list.insideBounds.fixedHeight);
        if (resetScroll)
        {
            scrollbar.CurrentYPosition = 0f;
        }
        OnOverviewScroll(scrollbar.CurrentYPosition);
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
        if (index < 0 || index >= shownKeys.Count)
        {
            return;
        }
        history.PushListClick(shownKeys[index]);
        TryComposeDetail();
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
    /// the same page already on top stays as it is.
    /// </summary>
    public bool OpenDetailPageFor(string pageCode)
    {
        capi.Gui.PlaySound("menubutton_press");
        if (string.IsNullOrEmpty(pageCode) || !api.HasPage(pageCode))
        {
            return false;
        }
        if (!history.PushPage(pageCode))
        {
            return true;
        }
        return TryComposeDetail();
    }

    private bool TryComposeDetail()
    {
        try
        {
            ComposeDetail();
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
            return false;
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
            TryComposeDetail();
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
            GuiComposer? current = history.ShowsOverview ? overview : detail ?? overview;
            if (current is null)
            {
                TryClose();
                return;
            }
            if (!ReferenceEquals(SingleComposer, current))
            {
                SingleComposer = current;
            }
            if (ReferenceEquals(current, overview))
            {
                if (current.GetElement(UixHandbookDialog.BackKey) is GuiElementTextButton back)
                {
                    back.Enabled = history.CanGoBack;
                }
                Refresh();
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
    /// <see cref="PollIntervalMs"/>), the status line follows and the list is re-filtered (scroll kept), at most every
    /// <see cref="RefilterIntervalMs"/>; changed tabs recompose the overview first. At most one refresh per frame.
    /// </summary>
    private void Refresh()
    {
        long now = capi.ElapsedMilliseconds;
        try
        {
            if (!dirty && now - lastPollMs >= PollIntervalMs)
            {
                lastPollMs = now;
                dirty = api.Revision() != seenRevision;
            }
            if (!dirty || now - lastFilterMs < RefilterIntervalMs)
            {
                return;
            }
            dirty = false;
            string text = StatusText();
            if (!string.Equals(text, statusText, StringComparison.Ordinal) && overview?.GetElement(StatusKey) is UixLabel label)
            {
                statusText = text;
                label.Text = text;
            }
            if (!UixEvenBetterHandbook.SameTabs(tabs, api.GetTabs()))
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

    private string StatusText()
    {
        try
        {
            string line = api.GetStatus().Line ?? "";
            return line.Length > 0 ? line : IsLoading() ? UixHandbookDialog.LoadingText() : "";
        }
        catch (Exception ex)
        {
            LogFailure("the status", ex);
            return "";
        }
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
            if (!IsOpened())
            {
                return;
            }
            try
            {
                // The shown rows bake the bridged text colour into their textures (like vanilla's GUI-scale watcher).
                foreach (EbhHandbookListItem row in rows.Values)
                {
                    row.ResetTexture();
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
        base.Dispose();
    }
}
