using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Search;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// The handbook search preview window (DES-0018): vanilla's survival handbook behaviour (VS 1.22.7 <c>GuiDialogHandbook</c> /
/// <c>GuiDialogSurvivalHandbook</c>) in BetterUIX's converted handbook frame, built with the same helpers as the converted handbook
/// (<see cref="UixHandbookDialog.AddFrame"/>, <see cref="UixHandbookDialog.AddOverviewContent"/>,
/// <see cref="UixHandbookDialog.AddDetailContent"/>, <see cref="UixHandbookLayout"/>), so both look the same. Differences from vanilla:
/// the list comes from the Lucene index (<see cref="UixHandbookIndex.Search"/>: vanilla's matching and order), is usable while the game
/// is still loading its pages, refreshes itself as the index grows, and a status label shows how far the index is.
/// <list type="bullet">
/// <item>Tabs: Tutorials, Everything, the custom page categories, Blocks and Items (<see cref="UixHandbookTabs"/>); the selection is
/// remembered in its own client setting (<see cref="CategorySettingKey"/>).</item>
/// <item>Detail pages: the game's page objects compose themselves (<c>ComposePage</c>) with this dialog's
/// <see cref="OpenDetailPageFor"/>; before the game loaded its pages an item page is built on demand
/// (<see cref="LuceneHandbookPages.PageFor"/>).</item>
/// <item>History, Back, Overview, search links and the Pause game switch / pause rule as in vanilla
/// (<see cref="UixHandbookBrowseHistory"/>).</item>
/// </list>
/// Own composer names (never vanilla's: a same-name composer would dispose the game handbook's) and toggle code
/// (<see cref="LuceneHandbookFeature.HotkeyCode"/>, never <c>handbook</c>). Main thread.
/// </summary>
internal sealed class UixLuceneHandbookDialog : GuiDialog
{
    public const string OverviewComposerKey = "betteruix-handbook2-overview";
    public const string DetailComposerKey = "betteruix-handbook2-detail";
    public const string StatusKey = "betteruix-handbook2-status";

    /// <summary>The remembered category tab (client setting; vanilla's own handbook keeps <c>currentSurvivalHandbookCategoryCode</c>).</summary>
    public const string CategorySettingKey = "betteruixHandbook2CategoryCode";

    /// <summary>How often the open overview checks the index for new pages (ms).</summary>
    private const long PollIntervalMs = 250;

    /// <summary>Re-filtering for index growth happens at most this often (ms).</summary>
    private const long RefilterIntervalMs = 500;

    private readonly LuceneHandbookSession session;
    private readonly UixHandbookBrowseHistory history = new();
    private readonly List<IFlatListItem> shown = new();
    private readonly List<string> shownKeys = new();
    private readonly Action<Exception> logElementFailure;
    private GuiComposer? overview;
    private GuiComposer? detail;
    private GuiElement? detailPageElement;
    private IReadOnlyList<UixHandbookTab> tabs = Array.Empty<UixHandbookTab>();
    private string searchText = "";
    private string? category;
    private UixRuntime? themeRuntime;
    private bool themeRecomposeQueued;
    private bool failureLogged;

    // Index polling (overview open).
    private long lastPollMs;
    private long lastFilterMs;
    private int seenRevision = -1;
    private int seenCount = -1;
    private UixHandbookSearchPhase seenPhase;
    private bool seenIdle;
    private string statusText = "";

    public UixLuceneHandbookDialog(ICoreClientAPI capi, LuceneHandbookSession session) : base(capi)
    {
        this.session = session;
        logElementFailure = ex => LogFailure("an element", ex);
        string? saved = capi.Settings.String[CategorySettingKey];
        category = string.IsNullOrEmpty(saved) ? null : saved;
        themeRuntime = UixRuntime.Current;
        if (themeRuntime is not null)
        {
            themeRuntime.ThemeChanged += OnThemeChanged;
        }
    }

    public override string ToggleKeyCombinationCode => LuceneHandbookFeature.HotkeyCode;

    public override double DrawOrder => 0.2;

    public override bool PrefersUngrabbedMouse => true;

    public override bool CaptureAllInputs() => false;

    public string DialogTitle => UixSettingsPages.L("handbook2-title", "Handbook (search preview)");

    private bool ShowsPause => capi.IsSinglePlayer && !capi.OpenedToLan;

    private UixHandbookIndex Index => session.Indexer.Index;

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
            // Nothing is drawn while closed; the next open rebuilds the list before drawing.
            shown.Clear();
            shownKeys.Clear();
            session.Pages.FlushDisposals(shown);
            if (ShowsPause && !capi.Settings.Bool["noHandbookPause"] && !OtherPausingDialogOpen())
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

    /// <summary>
    /// Vanilla unpauses on close unless character creation is open; with two handbooks, the game's own one also keeps the pause.
    /// </summary>
    private bool OtherPausingDialogOpen()
        => UixSafeApi.OpenedGuis(capi).Any(d => !ReferenceEquals(d, this) && (d is GuiDialogCreateCharacter || d is GuiDialogHandbook));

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

    /// <summary>The tabs (from the custom page categories of the last build) and the selected index; drops an unknown remembered category.</summary>
    private GuiTab[] BuildTabs(out int selected)
    {
        tabs = UixHandbookTabs.For(session.Pages.CustomCategories);
        selected = UixHandbookTabs.IndexOf(tabs, category);
        if (!string.Equals(tabs[selected].CategoryCode, category, StringComparison.Ordinal))
        {
            category = tabs[selected].CategoryCode;
        }
        var guiTabs = new GuiTab[tabs.Count];
        for (int i = 0; i < tabs.Count; i++)
        {
            guiTabs[i] = new HandbookTab
            {
                DataInt = i,
                Name = Lang.Get(tabs[i].LangKey),
                PaddingTop = tabs[i].GapBefore,
                CategoryCode = tabs[i].CategoryCode,
            };
        }
        return guiTabs;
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
            shown, OnListClick, OnOverviewScroll, OnCloseButton, theme, OnBack, category: null, isLoading: () => Index.Count == 0);

        // The status of the index, where the converted handbook has its item category dropdown (single line, ellipsized + tooltip).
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
        GuiHandbookPage? page = session.Pages.PageFor(code);
        if (page is null)
        {
            history.Back();
            return;
        }
        UixTheme theme = UixMachineDialogs.Theme();
        GuiTab[] guiTabs = BuildTabs(out int selected);
        UixHandbookGeometry g = Geometry(theme, guiTabs);

        UixSafeApi.World(capi)?.FrameProfiler?.Mark("handbook2-opendetailpage-1");
        // CreateCompo disposes the previous composer of this name: drop our reference first, assign after a successful compose.
        detail = null;
        detailPageElement = null;
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, DetailComposerKey, Placement(), g.Width, g.Height, DialogTitle,
            () => TryClose(), logElementFailure);
        UixHandbookDialog.AddFrame(composer, g, HandbookOrigin.Dialog, Frame(guiTabs, selected, onDetail: true), theme);
        composer.AddUixPanel(HandbookOrigin.Dialog.Bounds(g.PageWell), key: UixHandbookDialog.PageWellKey);

        ElementBounds textBounds = HandbookOrigin.Dialog.Bounds(g.Page);
        composer.BeginClip(textBounds.ForkBoundingParent());
        page.ComposePage(composer, textBounds, LuceneHandbookVanilla.AllStacks(capi) ?? Array.Empty<ItemStack>(), OpenDetailPageFor);
        GuiElement pageElement = composer.LastAddedElement;
        composer.EndClip();
        UixHandbookDialog.AddDetailContent(composer, g, HandbookOrigin.Dialog, OnDetailScroll, OnOverviewButton, OnCloseButton, OnBack);
        composer.Compose();
        detail = composer;
        detailPageElement = pageElement;
        UixSafeApi.World(capi)?.FrameProfiler?.Mark("handbook2-opendetailpage-compose");

        float pageHeight = (float)pageElement.Bounds.fixedHeight;
        string text = searchText;
        float pos = UixHandbookLayout.InitialPageScroll(entry.PosY, pageHeight, g.Page.Height, () => page.GetSearchTextPosRel(text));
        GuiElementScrollbar scrollbar = composer.GetScrollbar(UixHandbookDialog.ScrollbarKey);
        scrollbar.SetHeights(g.Page.Height, pageHeight);
        scrollbar.CurrentYPosition = pos;
        OnDetailScroll(pos);
    }

    // ---------- list ----------

    /// <summary>
    /// Vanilla <c>FilterItems</c> over the index: the current tab's category and the search text (empty: vanilla's page order), duplicates
    /// left out; each hit becomes the game's page (it draws its own row) or a lightweight stack row.
    /// </summary>
    private void Filter(bool resetScroll)
    {
        shown.Clear();
        shownKeys.Clear();
        try
        {
            var query = new UixHandbookQuery { Text = searchText ?? "", CategoryCode = category };
            UixHandbookResults results = Index.Search(query);
            foreach (UixHandbookHit hit in results.Hits)
            {
                if (session.Pages.RowFor(hit.Key) is { } row)
                {
                    shown.Add(row);
                    shownKeys.Add(hit.Key);
                }
            }
        }
        catch (Exception ex)
        {
            LogFailure("the search", ex);
        }
        try
        {
            // Owned pages a game page replaced are disposed only once the rebuilt list no longer draws them.
            session.Pages.FlushDisposals(shown);
        }
        catch (Exception ex)
        {
            LogFailure("the page cleanup", ex);
        }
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
    /// Vanilla <c>OpenDetailPageFor</c> (links, item slots in pages, the hotkey): false when the page is unknown; the same page already
    /// on top stays as it is.
    /// </summary>
    public bool OpenDetailPageFor(string pageCode)
    {
        capi.Gui.PlaySound("menubutton_press");
        if (string.IsNullOrEmpty(pageCode) || !session.Pages.Knows(pageCode))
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

    /// <summary>Vanilla <c>Search(text)</c> (<c>handbooksearch://</c> links, <c>.uixhandbook text</c>): all categories, the text in the search box.</summary>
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
    /// A <c>handbook://tab-{code}</c> link (vanilla <c>selectTab</c>). Unlike vanilla, a detail page on top is closed, so the selected
    /// tab is actually shown.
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
            SelectCategory(tabs[index].CategoryCode);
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
            nav.SelectedIndex = UixHandbookTabs.IndexOf(tabs, category);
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
                PollIndex();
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
    /// While the overview shows: every <see cref="PollIntervalMs"/> the status label follows the index, and the list is re-filtered
    /// (scroll kept) when pages arrived or the writer went idle (its last refresh made them searchable), at most every
    /// <see cref="RefilterIntervalMs"/>.
    /// </summary>
    private void PollIndex()
    {
        long now = capi.ElapsedMilliseconds;
        if (now - lastPollMs < PollIntervalMs)
        {
            return;
        }
        lastPollMs = now;
        try
        {
            UixHandbookSearchStatus status = session.Indexer.Status;
            string text = StatusText(status);
            if (!string.Equals(text, statusText, StringComparison.Ordinal) && overview?.GetElement(StatusKey) is UixLabel label)
            {
                statusText = text;
                label.Text = text;
            }
            bool idle = status.PendingWork == 0;
            bool changed = session.Ingest.Revision != seenRevision || status.IndexedCount != seenCount || status.Phase != seenPhase
                || (idle && !seenIdle);
            if (changed && now - lastFilterMs >= RefilterIntervalMs)
            {
                seenRevision = session.Ingest.Revision;
                seenCount = status.IndexedCount;
                seenPhase = status.Phase;
                seenIdle = idle;
                Filter(resetScroll: false);
            }
        }
        catch (Exception ex)
        {
            LogFailure("the index status", ex);
        }
    }

    private string StatusText() => StatusText(session.Indexer.Status);

    private string StatusText(UixHandbookSearchStatus status)
    {
        UixHandbookStatusKind kind = UixHandbookStatusLine.Kind(status, session.Ingest.Stage);
        return kind switch
        {
            UixHandbookStatusKind.Loading => UixHandbookDialog.LoadingText(),
            UixHandbookStatusKind.IndexingNames => UixSettingsPages.L("handbook2-status-indexing-names", "Indexing names… {0}")
                .Replace("{0}", status.IndexedCount.ToString()),
            UixHandbookStatusKind.NamesReady => UixSettingsPages.L("handbook2-status-names-ready", "Names ready — full text when the game finishes"),
            UixHandbookStatusKind.IndexingFullText => FullTextProgressText(),
            UixHandbookStatusKind.FullTextReady => UixSettingsPages.L("handbook2-status-fulltext-ready", "Full text ready"),
            _ => UixSettingsPages.L("handbook2-status-failed", "Search index failed"),
        };
    }

    private string FullTextProgressText()
    {
        (int done, int total) = session.Ingest.FullTextProgress;
        return UixSettingsPages.L("handbook2-status-indexing-fulltext", "Indexing full text… {0} / {1}")
            .Replace("{0}", done.ToString()).Replace("{1}", total.ToString());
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
                session.Pages.DisposeTextures();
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
        }, "betteruix-handbook2-theme");
    }

    private void LogFailure(string what, Exception ex)
    {
        if (!failureLogged)
        {
            failureLogged = true;
            session.Logger.Error("[BetterUIX] handbook search preview: building {0} failed: {1}", what, ex);
        }
        else
        {
            session.Logger.VerboseDebug("[BetterUIX] handbook search preview: building {0} failed: {1}", what, ex.Message);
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
        base.Dispose();
    }
}
