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
using Vintagestory.API.Util;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// The merged Worlds window (main menu round 2, FEAT-0061): ONE screen for vanilla's Singleplayer, Multiplayer and public server
/// screens, built from BetterUIX controls on the menu runtime (<see cref="MainMenuUi"/>). Opened by
/// <see cref="MainMenuWorldsFeature"/> instead of <c>GuiScreenSingleplayer</c> / <c>GuiScreenMultiplayer</c> / <c>GuiScreenPublicServers</c>;
/// without the runtime it hands over to those vanilla screens (and the Worlds tab strip) untouched.
/// <para>
/// Shell: compact title bar "Worlds" (close = Escape), Singleplayer | Multiplayer tabs with counts (the mode is remembered in
/// <c>ModConfig/betteruix-worlds.json</c>), then per mode the same toolbar (search, count, sort; the sort is remembered), list well
/// (<see cref="WorldsListElement"/>), and footer (utilities left, collapsing to icon buttons; create + primary right). Click selects;
/// double-click / Enter / the row button / the footer primary plays or joins; Up / Down / Home / End move; Delete asks to delete a
/// saved server. The pen opens vanilla's Modify World screen or the in-window server form; Create opens vanilla's New World screen.
/// Add / Modify / Delete server, Direct connect and the singleplayer Repair / Upgrade / no-write-access prompts are in-window modals
/// (<c>worlds.scrim</c>). The public browser shows list | detail side by side (vanilla's filters, password field, Add to my servers,
/// master-server-down state).
/// </para>
/// <para>
/// Vanilla's data paths are reused: the world list is vanilla's loader (with BetterMods' hover text), saved servers are vanilla's
/// <c>multiplayerservers</c> setting, the public list is vanilla's fetch and filter settings, and EVERY start / join goes through
/// <c>ScreenManager.ConnectToSingleplayer</c> / <c>ConnectToMultiplayer</c> (BetterMods' restart gate and profile check). The screen
/// rebuilds in <see cref="OnScreenLoaded"/> keeping mode, view and selection (BetterMods' prompts return with <c>LoadScreen(backTo)</c>).
/// Escape (main-menu Escape route, namespace <c>BetterUIX.</c>): the open modal first, then the public view, then home.
/// </para>
/// </summary>
internal sealed class GuiScreenUixWorlds : GuiScreen
{
    internal const int RequestRemembered = -1;
    internal const int RequestSingleplayer = 0;
    internal const int RequestSaved = 1;
    internal const int RequestPublic = 2;

    private const string ComposerName = "betteruix-worlds";
    private const string ModalComposerName = "betteruix-worlds-modal";
    private const string TipComposerName = "betteruix-worlds-tip";
    private const string GuideUrl = "https://www.vintagestory.at/multiplayer";
    private const float TipPaddingX = UixWorldsTooltipLayout.PaddingX;
    private const float TipPaddingY = UixWorldsTooltipLayout.PaddingY;

    /// <summary>The narrowest slot of the public filter row's "Show" label (its former fixed width; label plus gap, unscaled).</summary>
    private const float ShowSlotMin = UixWorldsPublicLayout.FilterLabelWidth;

    /// <summary>Space between the "Show" label and the first filter chip.</summary>
    private const float ShowSlotGap = 8f;

    /// <summary>
    /// Ortho depth of the hover text box. Its rich text must render ABOVE it: the menu draws with depth test LEQUAL (larger z in
    /// front), and GuiElementRichtext's default zPos 50 put the text behind the z-300 box (the empty dark rectangle, 2026-12-05).
    /// </summary>
    private const float TipZ = 300f;

    /// <summary>Set by <see cref="MainMenuWorldsFeature"/> right before it loads this screen (which mode / view to show).</summary>
    internal static int PendingRequest = RequestRemembered;

    private int mode = WorldsPrefsStore.Current.Mode;
    private bool publicView;

    private List<WorldEntry> worlds = new();
    private UixWorldInfo[] worldInfos = Array.Empty<UixWorldInfo>();
    private int[] spVisible = Array.Empty<int>();
    private string spQuery = "";
    private string? spSelected;

    private List<UixSavedServer> servers = new();
    private int[] mpVisible = Array.Empty<int>();
    private string mpQuery = "";
    private int mpSelected = -1;

    private PublicState pubState = PublicState.Idle;
    private ServerListEntry[] pubEntries = Array.Empty<ServerListEntry>();
    private UixPublicServerInfo[] pubInfos = Array.Empty<UixPublicServerInfo>();
    private int[] pubOrder = Array.Empty<int>();
    private int[] pubVisible = Array.Empty<int>();
    private string pubQuery = "";
    private int pubSelected = -1;
    private string pubPassword = "";
    private PublicFetch? fetch;

    private readonly float[] scroll = new float[3];
    private ModalState? modal;
    private int seenVersion = -1;
    private float composedScale;
    private int composedWidth;
    private int composedHeight;
    private float composedSidebar;
    private UixRect windowRect;
    private WorldsListElement? list;
    private WorldsShellElement? shell;
    private WorldsDetailElement? detail;
    private UixButton? primaryButton;
    private UixButton? favoriteButton;
    private GuiComposer? modalComposer;
    private GuiComposer? tipComposer;
    private readonly List<ElementBounds> tipChildBounds = new();
    private int tipRow = -1;
    private long tipSince;
    private int tipX;
    private int tipY;
    private bool tipShown;
    private long lastClickMs = long.MinValue / 2;
    private string? lastClickKey;
    private bool failed;

    // Rebuilds requested from element callbacks run at the start of the next frame: a composer must not be disposed while it is
    // still delivering the event that triggered the rebuild.
    private bool composePending;
    private bool modalPending;
    private bool scrollSelectionPending;
    private string? focusAfterCompose;
    private bool homePending;

    public GuiScreenUixWorlds(ScreenManager screenManager, GuiScreen parentScreen)
        : base(screenManager, parentScreen)
    {
        ShowMainMenu = true;
    }

    private enum ListKind
    {
        Worlds,
        Saved,
        Public,
    }

    private enum PublicState
    {
        Idle,
        Loading,
        Ready,
        Down,
    }

    private enum ModalKind
    {
        Add,
        Edit,
        Direct,
        Delete,
        Confirm,
    }

    private sealed class ModalState
    {
        public ModalKind Kind { get; init; }
        public int Index { get; init; } = -1;
        public string Name { get; set; } = "";
        public string Host { get; set; } = "";
        public string Password { get; set; } = "";
        public string? Error { get; set; }
        public bool ShowPassword { get; set; }
        public UixWorldAction Action { get; init; }
        public WorldEntry? World { get; init; }
        public ModalState? Back { get; init; }
    }

    private ICoreClientAPI Api => ScreenManager.api;

    private ListKind Kind => mode == UixWorldsMode.Singleplayer ? ListKind.Worlds : publicView ? ListKind.Public : ListKind.Saved;

    private static string T(string key, string fallback) => MainMenuUi.Text("betteruix:" + key, fallback);

    private static string L(string key, params object[] args) => Lang.Get(key, args);

    /// <summary>The game's translation of <paramref name="key"/>, unformatted (<see cref="UixLang"/>), or <paramref name="fallback"/>.</summary>
    private static string LangOr(string key, string fallback) => UixLang.Template(key, fallback);

    // ------------------------------------------------------------------ lifecycle

    private void ScreenLoaded()
    {
        int request = PendingRequest;
        PendingRequest = RequestRemembered;
        modal = null;
        if (!MainMenuUi.TryGetRuntime(Api, out _))
        {
            FallBack();
            return;
        }
        switch (request)
        {
            case RequestSingleplayer:
                mode = UixWorldsMode.Singleplayer;
                publicView = false;
                break;
            case RequestSaved:
                mode = UixWorldsMode.Multiplayer;
                publicView = false;
                break;
            case RequestPublic:
                mode = UixWorldsMode.Multiplayer;
                publicView = true;
                break;
            default:
                int remembered = WorldsPrefsStore.Current.Mode;
                if (remembered != mode)
                {
                    publicView = false;
                }
                mode = remembered;
                break;
        }
        LoadData();
        if (publicView && pubState is PublicState.Idle or PublicState.Down)
        {
            StartFetch();
        }
        Compose();
    }

    private void LoadData()
    {
        try
        {
            worlds = WorldsData.LoadWorlds(ScreenManager, this);
        }
        catch (Exception ex)
        {
            worlds = new List<WorldEntry>();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: loading the world list failed: {1}", MainMenuWorldsFeature.Name, ex);
        }
        worldInfos = worlds.Select(w => w.Info).ToArray();
        try
        {
            servers = WorldsData.LoadServers();
        }
        catch (Exception ex)
        {
            servers = new List<UixSavedServer>();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: reading the saved servers failed: {1}", MainMenuWorldsFeature.Name, ex.Message);
        }
        if (mpSelected >= servers.Count)
        {
            mpSelected = -1;
        }
    }

    /// <summary>The runtime is gone (theme switch failure, BetterUIX switched off): show vanilla's screen for the current mode.</summary>
    private void FallBack()
    {
        Type target = mode == UixWorldsMode.Singleplayer ? typeof(GuiScreenSingleplayer)
            : publicView ? typeof(GuiScreenPublicServers) : typeof(GuiScreenMultiplayer);
        CloseModal(recompose: false);
        HideTip();
        MainMenuWorldsFeature.LoadVanilla(ScreenManager, target);
    }

    public override void OnWindowResized(int width, int height) => Recompose();

    public override void Dispose()
    {
        fetch?.Drop();
        fetch = null;
        HideTip();
        modalComposer?.Dispose();
        modalComposer = null;
        base.Dispose();
        ElementComposer = null;
    }

    private void Recompose()
    {
        if (IsOpened)
        {
            Compose();
        }
    }

    // ------------------------------------------------------------------ composing

    private static ElementBounds B(UixRect r) => ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);

    private void Compose()
    {
        HideTip();
        if (!MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            FallBack();
            return;
        }
        try
        {
            ComposeWindow(runtime.Theme);
            failed = false;
        }
        catch (Exception ex)
        {
            // Never leave the player in a broken window: log once and show vanilla's screens for this session.
            if (!failed)
            {
                failed = true;
                MainMenuHost.Logger.Error("[BetterUIX] {0}: composing the Worlds window failed; using the vanilla screens: {1}", MainMenuWorldsFeature.Name, ex);
            }
            MainMenuWorldsFeature.Disable();
            FallBack();
        }
    }

    private void ComposeWindow(UixTheme theme)
    {
        float scale = MainMenuUi.GuiScale;
        int screenW = ScreenManager.GamePlatform.WindowSize.Width;
        int screenH = ScreenManager.GamePlatform.WindowSize.Height;
        float sidebar = MainMenuLeftPatch.SidebarWidth > 0f ? MainMenuLeftPatch.SidebarWidth : (float)UixModsScreenLayout.MenuColumn * scale;
        float barH = MainMenuLeftPatch.IsLive ? Math.Min(screenH, UixMainMenuScreenLayout.BarHeight * scale) : 0f;
        windowRect = UixWorldsWindowLayout.WindowRect(screenW, screenH, scale, sidebar, barH);
        composedScale = scale;
        composedWidth = screenW;
        composedHeight = screenH;
        composedSidebar = sidebar;
        if (list is not null)
        {
            scroll[(int)Kind] = list.ScrollOffset;
        }

        float w = windowRect.Width;
        float h = windowRect.Height;
        ListKind kind = Kind;
        bool offline = kind == ListKind.Saved && ScreenManager.ClientIsOffline;
        float extraH = kind == ListKind.Public ? UixWorldsPublicLayout.FiltersHeight : offline ? UixWorldsWindowLayout.AlertHeight : 0f;
        UixWorldsPane pane = UixWorldsWindowLayout.Pane(w, h, extraH, kind == ListKind.Public);

        // GuiComposers.Create disposes the previous composer of this name.
        GuiComposer c = ScreenManager.GuiComposers.Create(ComposerName, ElementBounds.Fixed(windowRect.X, windowRect.Y, w, h));

        // Shell: surface, title bar, tabs, count text.
        var tabs = new[]
        {
            new WorldsTab(WorldsGlyph.Of(UixIcon.User), MainMenuUi.Text("betteruix:mainmenu-tab-singleplayer", L("mainmenu-sp")), worlds.Count.ToString()),
            new WorldsTab(WorldsGlyphs.Globe, MainMenuUi.Text("betteruix:mainmenu-tab-multiplayer", L("mainmenu-mp")), servers.Count.ToString()),
        };
        shell = new WorldsShellElement(Api, ElementBounds.Fixed(0, 0, w, h), T("worlds-title", "Worlds"), tabs, mode, pane.Shell)
        {
            OnClose = () => homePending = true,
            OnTab = SetMode,
        };
        c.AddInteractiveElement(shell, "shell");

        // Toolbar. The back button's design width grows to its label at the drawn font (UI font weight included, UixRowFit.Grow).
        string backLabel = T("worlds-yourservers", "Your servers");
        UixWorldsToolbar tb = kind == ListKind.Public
            ? UixWorldsWindowLayout.Toolbar(pane.Toolbar,
                UixRowFit.Grow(UixWorldsButtonWidths.BackWidth, (float)UixButton.MeasureWidth(backLabel, UixIcon.ChevronLeft, UixButtonSize.Md, theme)),
                UixWorldsPublicLayout.SearchWidth, UixWorldsWindowLayout.IconButtonSize)
            : UixWorldsWindowLayout.Toolbar(pane.Toolbar);
        if (kind == ListKind.Public)
        {
            c.AddUixButton(backLabel, () => { BackToSaved(); return true; }, B(tb.Lead), UixButtonVariant.Ghost, icon: UixIcon.ChevronLeft, key: "back");
            c.AddUixTooltipForLast(T("worlds-yourservers-tip", "Back to your servers (Escape)"));
        }
        string query = kind switch { ListKind.Worlds => spQuery, ListKind.Saved => mpQuery, _ => pubQuery };
        string placeholder = kind switch
        {
            ListKind.Worlds => T("worlds-search-worlds", "Search worlds..."),
            ListKind.Saved => T("worlds-search-servers", "Search your servers..."),
            _ => T("worlds-search-public", "Search public servers..."),
        };
        c.AddUixSearchInput(B(tb.Search), query, placeholder, OnSearch, key: "search");
        shell.CountRect = tb.Count;
        if (kind == ListKind.Public)
        {
            c.AddUixButton("", () => { StartFetch(); RequestCompose(); return true; }, B(tb.Trailing), UixButtonVariant.Ghost, icon: UixIcon.Refresh,
                key: "reload");
            c.AddUixTooltipForLast(T("worlds-reload", "Reload the list"));
        }
        else
        {
            (string[] values, string[] names) = SortOptions(kind);
            int selectedSort = kind == ListKind.Worlds ? WorldsPrefsStore.Current.WorldSort : WorldsPrefsStore.Current.ServerSort;
            c.AddUixDropDown(values, names, Math.Clamp(selectedSort, 0, values.Length - 1), (code, selected) => OnSort(code), B(tb.Trailing), "sort");
        }

        // Extra row: offline alert or the public filter chips.
        if (offline)
        {
            c.AddUixAlert(B(pane.Extra), UixFeedbackTone.Warning, L("offlinemultiplayerwarning"), icon: UixIcon.AlertTriangle, key: "offline");
        }
        else if (kind == ListKind.Public)
        {
            AddFilterChips(c, pane.Extra, theme);
        }

        // The list.
        list = new WorldsListElement(Api, B(pane.List))
        {
            OnRowClick = OnRowClick,
            OnPrimary = row => { Select(row); Primary(); },
            OnEdit = Edit,
            OnHover = OnListHover,
            // The worlds list has its own row hover text (full title, file, size; OnListHover): no second tooltip for a cut name.
            TextTips = kind != ListKind.Worlds,
        };
        c.AddInteractiveElement(list, "list");
        (IReadOnlyList<WorldsRowModel> rows, WorldsEmptyState? empty, int selectedRow) = BuildRows(kind);
        list.SetRows(rows, empty, selectedRow);
        list.ScrollOffset = scroll[(int)kind];
        if (empty is not null)
        {
            AddEmptyActions(c, kind, empty, pane.List, theme);
        }
        if (kind == ListKind.Public && pubState == PublicState.Loading)
        {
            UixWorldsRows skeleton = UixWorldsListLayout.Rows(UixWorldsPublicLayout.LoadingRows, pane.List.Width, pane.List.Height, MainMenuUi.GuiScale);
            for (int i = 0; i < skeleton.Rows.Length; i++)
            {
                UixRect r = skeleton.Rows[i];
                if (r.Bottom > pane.List.Height)
                {
                    break;
                }
                c.AddUixSkeleton(ElementBounds.Fixed(pane.List.X + r.X, pane.List.Y + r.Y, r.Width, r.Height), key: "skeleton-" + i);
            }
        }
        if (kind == ListKind.Public && pubState == PublicState.Down)
        {
            UixRect row = UixWorldsListLayout.Rows(1, pane.List.Width, pane.List.Height, MainMenuUi.GuiScale).Rows[0];
            float bh = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
            string retry = T("worlds-retry", "Retry");
            float bw = (float)UixButton.MeasureWidth(retry, UixIcon.Refresh, UixButtonSize.Sm, theme);
            c.AddUixButton(retry, () => { StartFetch(); RequestCompose(); return true; },
                ElementBounds.Fixed(pane.List.X + row.Right - UixWorldsListLayout.RowPaddingX - bw, pane.List.Y + row.Y + (row.Height - bh) / 2f, bw, bh),
                UixButtonVariant.Outline, UixButtonSize.Sm, icon: UixIcon.Refresh, key: "retry");
        }

        // Detail panel (public browser).
        detail = null;
        if (kind == ListKind.Public)
        {
            detail = new WorldsDetailElement(Api, B(pane.Detail));
            c.AddInteractiveElement(detail, "detail");
            ServerListEntry? entry = SelectedPublic();
            detail.SetModel(entry is null ? null : DetailModel(entry), DetailHint());
            if (entry is { hasPassword: true })
            {
                float top = WorldsDetailElement.PasswordFieldTop(theme);
                c.AddUixTextInput(ElementBounds.Fixed(pane.Detail.X + WorldsDetailElement.Padding, pane.Detail.Y + top,
                        pane.Detail.Width - 2f * WorldsDetailElement.Padding, WorldsDetailElement.PasswordFieldHeight(theme)),
                    pubPassword, T("worlds-password-required", "Required to join"), v => pubPassword = v ?? "", key: "pubpw");
            }
        }

        AddFooter(c, kind, pane.Shell.Footer, theme);
        c.Compose(focusFirstElement: false);
        ElementComposer = c;
        if (c.GetElement("pubpw-editor") is GuiElementTextInput pw)
        {
            pw.HideCharacters();
        }
        shell.CountText = CountText(kind);
        if (kind == ListKind.Public)
        {
            shell.ExtraLabelRect = new UixRect(pane.Extra.X, pane.Extra.Y, ShowSlot(pane.Extra, theme) - ShowSlotGap, pane.Extra.Height);
            shell.ExtraLabelText = ShowText;
        }
        seenVersion = MainMenuUi.Version;
        composePending = false;
        if (modal is not null)
        {
            ComposeModal();
        }
    }

    /// <summary>Rebuilds the window at the start of the next frame (optionally focusing an element key afterwards).</summary>
    private void RequestCompose(string? focus = null)
    {
        composePending = true;
        if (focus is not null)
        {
            focusAfterCompose = focus;
        }
    }

    private (string[] Values, string[] Names) SortOptions(ListKind kind) => kind == ListKind.Worlds
        ? (new[] { "0", "1", "2", "3" }, new[]
        {
            T("worlds-sort-lastplayed", "Last played"),
            T("worlds-sort-name", "Name"),
            T("worlds-sort-timeplayed", "Time played"),
            T("worlds-sort-size", "Size on disk"),
        })
        : (new[] { "0", "1" }, new[] { T("worlds-sort-savedorder", "Saved order"), T("worlds-sort-name", "Name") });

    private string ShowText => T("worlds-show", "Show");

    /// <summary>
    /// TY-06: the public filter row's "Show" slot (label + gap, unscaled) follows the label's text instead of a fixed 60: at least
    /// <see cref="ShowSlotMin"/> (the English look is unchanged), at most a quarter of the row; a label still wider ellipsizes with its
    /// full text on hover (<see cref="WorldsShellElement"/>). The filter chips start after it.
    /// </summary>
    private static float ShowSlot(UixRect extra, UixTheme theme, string text)
    {
        float textW = UixTextTexture.Measure(text, WorldsFonts.Body(theme)).Width / UixPixel.SafeScale(MainMenuUi.GuiScale);
        float max = Math.Max(ShowSlotMin, extra.Width * 0.25f);
        return Math.Clamp(MathF.Ceiling(textW) + ShowSlotGap, ShowSlotMin, max);
    }

    private float ShowSlot(UixRect extra, UixTheme theme) => ShowSlot(extra, theme, ShowText);

    private void AddFilterChips(GuiComposer c, UixRect extra, UixTheme theme)
    {
        (string Label, bool On, Action<bool> Set)[] chips =
        {
            (L("Open for all"), ClientSettings.ShowOpenForAllServers, v => ClientSettings.ShowOpenForAllServers = v),
            (L("Password protected"), ClientSettings.ShowPasswordProtectedServers, v => ClientSettings.ShowPasswordProtectedServers = v),
            (L("Whitelisted"), ClientSettings.ShowWhitelistedServers, v => ClientSettings.ShowWhitelistedServers = v),
            (L("Modded"), ClientSettings.ShowModdedServers, v => ClientSettings.ShowModdedServers = v),
        };
        float x = extra.X + ShowSlot(extra, theme);
        float chipH = Math.Min(extra.Height, (float)UixChip.Measure("Ag", false, false, UixChipSize.Md, theme).Height);
        // TY-06: never drop a chip silently; when the row is too narrow the widest chips share the room (whole units) and the chip
        // ellipsizes its label with the full text in a tooltip.
        float[] natural = chips.Select(chip => (float)UixChip.Measure(chip.Label, true, false, UixChipSize.Md, theme).Width).ToArray();
        float minWidth = (float)UixChip.Measure(UixTextFit.Ellipsis, true, false, UixChipSize.Md, theme).Width;
        float[] widths = UixChipLayout.ShareWidths(natural, extra.Right - x, UixWorldsWindowLayout.ToolbarGap, minWidth);
        for (int i = 0; i < chips.Length; i++)
        {
            (string label, bool on, Action<bool> set) = chips[i];
            // Never 0: UixChip treats a fixed width of 0 as "content size" and would overflow. A 1-unit chip (only when the row has
            // less than 1 unit per chip) draws an empty label; its tooltip still names it.
            float cw = Math.Max(1f, MathF.Floor(widths[i]));
            Action<bool> setter = set;
            c.AddUixChip(label, ElementBounds.Fixed(x, extra.Y + (extra.Height - chipH) / 2f, cw, chipH), UixIcon.Check, UixChipSize.Md,
                selectable: true, selected: on, onToggled: v => { setter(v); RefreshList(); }, enabled: pubState == PublicState.Ready, key: "filter-" + i);
            x += cw + UixWorldsWindowLayout.ToolbarGap;
        }
    }

    private void AddEmptyActions(GuiComposer c, ListKind kind, WorldsEmptyState empty, UixRect listRect, UixTheme theme)
    {
        var actions = new List<(string Text, UixIcon? Icon, UixButtonVariant Variant, Action Run)>();
        switch (kind)
        {
            case ListKind.Worlds when worlds.Count == 0:
                actions.Add((L("singleplayer-newworld"), UixIcon.Plus, UixButtonVariant.Primary, NewWorld));
                actions.Add((L("Open Saves Folder"), UixIcon.Folder, UixButtonVariant.Outline, OpenSavesFolder));
                break;
            case ListKind.Saved when servers.Count == 0:
                actions.Add((T("worlds-addserver", "Add server"), UixIcon.Plus, UixButtonVariant.Primary, () => OpenModal(new ModalState { Kind = ModalKind.Add })));
                actions.Add((T("worlds-publicservers", "Public servers"), UixIcon.Compass, UixButtonVariant.Outline, OpenPublic));
                break;
            case ListKind.Public:
                actions.Add((T("worlds-resetfilters", "Reset search and filters"), UixIcon.Refresh, UixButtonVariant.Ghost, ResetPublicFilters));
                break;
            default:
                actions.Add((T("worlds-clearsearch", "Clear search"), UixIcon.Close, UixButtonVariant.Ghost, ClearSearch));
                break;
        }
        WorldsEmptyLayout layout = WorldsListElement.EmptyLayout(empty, listRect.Width, listRect.Height, theme);
        float bh = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float[] widths = actions.Select(a => (float)UixButton.MeasureWidth(a.Text, a.Icon, UixButtonSize.Md, theme)).ToArray();
        float total = widths.Sum() + Math.Max(0, widths.Length - 1) * UixWorldsListLayout.EmptyButtonGap;
        float x = listRect.X + (listRect.Width - total) / 2f;
        for (int i = 0; i < actions.Count; i++)
        {
            Action run = actions[i].Run;
            c.AddUixButton(actions[i].Text, () => { run(); return true; }, ElementBounds.Fixed(x, listRect.Y + layout.ActionsTop, widths[i], bh),
                actions[i].Variant, icon: actions[i].Icon, key: "empty-" + i);
            x += widths[i] + UixWorldsListLayout.EmptyButtonGap;
        }
    }

    private void AddFooter(GuiComposer c, ListKind kind, UixRect footer, UixTheme theme)
    {
        var left = new List<(float Width, string Label, UixIcon Icon, Action Run, bool Enabled, bool IconOnly)>();
        var right = new List<(float Width, string Label, UixIcon? Icon, UixButtonVariant Variant, Action Run, bool Enabled, string Key)>();
        switch (kind)
        {
            case ListKind.Worlds:
            {
                left.Add((UixWorldsButtonWidths.OpenFolderWidth, L("Open Saves Folder"), UixIcon.Folder, OpenSavesFolder, true, false));
                right.Add((UixWorldsButtonWidths.CreateWidth, L("singleplayer-newworld"), UixIcon.Plus, UixButtonVariant.Secondary, NewWorld, true, "create"));
                UixWorldAction action = UixWorldListFormat.WorldPrimaryAction(SelectedWorld()?.Info);
                right.Add((UixWorldsButtonWidths.PrimaryWidth, PrimaryLabel(action), null, UixButtonVariant.Primary, Primary,
                    action != UixWorldAction.None, "primary"));
                break;
            }
            case ListKind.Saved:
                left.Add((UixWorldsButtonWidths.PublicServersWidth, T("worlds-publicservers", "Public servers"), UixIcon.Compass, OpenPublic, true, false));
                left.Add((UixWorldsButtonWidths.DirectConnectWidth, T("worlds-directconnect", "Direct connect"), UixIcon.ChevronRight,
                    () => OpenModal(new ModalState { Kind = ModalKind.Direct }), true, false));
                left.Add((UixWorldsWindowLayout.IconButtonSize, T("worlds-guide", "Guide: host your own server (vintagestory.at/multiplayer)"),
                    UixIcon.ExternalLink, () => Api.Gui.OpenLink(GuideUrl), true, true));
                right.Add((UixWorldsButtonWidths.AddServerWidth, T("worlds-addserver", "Add server"), UixIcon.Plus, UixButtonVariant.Secondary,
                    () => OpenModal(new ModalState { Kind = ModalKind.Add }), true, "add"));
                right.Add((UixWorldsButtonWidths.PrimaryWidth, L("Join Server"), null, UixButtonVariant.Primary, Primary, SelectedServerIndex() >= 0, "primary"));
                break;
            default:
                left.Add((UixWorldsButtonWidths.SaveServerWidth, T("worlds-favorite", "Add to my servers"), UixIcon.Star, AddFavorite,
                    SelectedPublic() is not null, false));
                right.Add((UixWorldsButtonWidths.PrimaryWidth, L("Join Server"), null, UixButtonVariant.Primary, Primary, SelectedPublic() is not null, "primary"));
                break;
        }
        // The design widths are minimums: every button grows to its label measured at the drawn font (the player's UI font weight
        // included), so a heavier weight widens the buttons instead of ellipsizing them; the footer squeezes the right group only when
        // the row cannot hold it even with the utilities collapsed (UixRowFit).
        float[] leftWidths = left.Select(b => b.IconOnly ? b.Width
            : UixRowFit.Grow(b.Width, (float)UixButton.MeasureWidth(b.Label, b.Icon, UixButtonSize.Md, theme))).ToArray();
        float[] rightRequired = right.Select(b => (float)UixButton.MeasureWidth(b.Label, b.Icon, UixButtonSize.Md, theme)).ToArray();
        float[] rightWidths = UixRowFit.Grow(right.Select(b => b.Width).ToArray(), rightRequired);
        UixWorldsFooter layout = UixWorldsWindowLayout.Footer(footer, leftWidths, rightWidths, rightRequired);
        favoriteButton = null;
        for (int i = 0; i < left.Count; i++)
        {
            (_, string label, UixIcon icon, Action run, bool enabled, bool iconOnly) = left[i];
            bool compact = layout.Compact || iconOnly;
            Action r = run;
            c.AddUixButton(compact ? "" : label, () => { r(); return true; }, B(layout.Left[i]),
                iconOnly ? UixButtonVariant.Ghost : UixButtonVariant.Outline, enabled: enabled, icon: icon, key: "left-" + i);
            if (kind == ListKind.Public && i == 0)
            {
                favoriteButton = c.LastAddedElement as UixButton;
            }
            if (compact)
            {
                c.AddUixTooltipForLast(label);
            }
        }
        primaryButton = null;
        for (int i = 0; i < right.Count; i++)
        {
            (_, string label, UixIcon? icon, UixButtonVariant variant, Action run, bool enabled, string key) = right[i];
            Action r = run;
            c.AddUixButton(label, () => { r(); return true; }, B(layout.Right[i]), variant, enabled: enabled, icon: icon, key: key);
            if (key == "primary")
            {
                primaryButton = c.LastAddedElement as UixButton;
            }
        }
    }

    private static string PrimaryLabel(UixWorldAction action) => action switch
    {
        UixWorldAction.Upgrade => T("worlds-upgrade", "Upgrade..."),
        UixWorldAction.Repair => T("worlds-repair", "Repair..."),
        _ => T("worlds-play", "Play"),
    };

    // ------------------------------------------------------------------ rows

    private (IReadOnlyList<WorldsRowModel> Rows, WorldsEmptyState? Empty, int Selected) BuildRows(ListKind kind)
    {
        switch (kind)
        {
            case ListKind.Worlds:
            {
                spVisible = UixWorldListFormat.SortWorlds(worldInfos, UixWorldListFormat.FilterWorlds(worldInfos, spQuery), WorldsPrefsStore.Current.WorldSort);
                var rows = spVisible.Select(i => WorldRow(worlds[i])).ToList();
                int selected = Array.FindIndex(spVisible, i => worlds[i].Filename == spSelected);
                WorldsEmptyState? empty = rows.Count > 0 ? null : worlds.Count == 0
                    ? new WorldsEmptyState(WorldsGlyph.Of(UixIcon.Map), L("singleplayer-noworldsfound"),
                        T("worlds-empty-worlds", "Create a world to start playing. Saves live in the saves folder; copy a .vcdbs file there and it shows up here."), 2)
                    : new WorldsEmptyState(WorldsGlyph.Of(UixIcon.Search), string.Format(T("worlds-nomatch-worlds", "No worlds match \"{0}\""), spQuery.Trim()),
                        T("worlds-nomatch-worlds-body", "Search looks at the world name, the file name and the playstyle."), 1);
                return (rows, empty, selected);
            }
            case ListKind.Saved:
            {
                mpVisible = UixWorldListFormat.SortServers(servers, UixWorldListFormat.FilterServers(servers, mpQuery), WorldsPrefsStore.Current.ServerSort);
                var rows = mpVisible.Select(i => SavedRow(servers[i])).ToList();
                int selected = Array.IndexOf(mpVisible, mpSelected);
                WorldsEmptyState? empty = rows.Count > 0 ? null : servers.Count == 0
                    ? new WorldsEmptyState(WorldsGlyphs.Server, T("worlds-empty-servers", "No saved servers yet"),
                        T("worlds-empty-servers-body", "Add a server by its address, pick one from the public list, or connect directly."), 2,
                        LangOr("multiplayer-help", "If you want to host a world, start a singleplayer world and click 'Open To LAN'."))
                    : new WorldsEmptyState(WorldsGlyph.Of(UixIcon.Search), string.Format(T("worlds-nomatch-servers", "No servers match \"{0}\""), mpQuery.Trim()),
                        T("worlds-nomatch-servers-body", "Search looks at the server name and the address."), 1);
                return (rows, empty, selected);
            }
            default:
            {
                if (pubState == PublicState.Down)
                {
                    pubVisible = Array.Empty<int>();
                    var down = new WorldsRowModel
                    {
                        Name = "Could not connect to master server",
                        Glyph = WorldsGlyph.Of(UixIcon.XCircle),
                        Error = true,
                        Editable = false,
                        HasPlay = false,
                        Details = new[] { new WorldsDetailSpec(null, T("worlds-masterdown-body", "The public list could not be loaded. Saved servers and direct connect still work.")) },
                    };
                    return (new[] { down }, null, -1);
                }
                if (pubState != PublicState.Ready)
                {
                    pubVisible = Array.Empty<int>();
                    return (Array.Empty<WorldsRowModel>(), null, -1);
                }
                var filters = new UixPublicFilters(ClientSettings.ShowOpenForAllServers, ClientSettings.ShowPasswordProtectedServers,
                    ClientSettings.ShowWhitelistedServers, ClientSettings.ShowModdedServers);
                pubVisible = pubOrder.Where(i => UixWorldListFormat.PublicServerVisible(pubInfos[i], filters, pubQuery)).ToArray();
                var rows = pubVisible.Select(i => PublicRow(pubEntries[i])).ToList();
                int selected = Array.IndexOf(pubVisible, pubSelected);
                WorldsEmptyState? empty = rows.Count > 0 ? null
                    : new WorldsEmptyState(WorldsGlyph.Of(UixIcon.Search), T("worlds-nomatch-public", "No server matches"),
                        T("worlds-nomatch-public-body", "Nothing matches the search and the filters."), 1);
                return (rows, empty, selected);
            }
        }
    }

    private static WorldsRowModel WorldRow(WorldEntry w)
    {
        UixWorldInfo info = w.Info;
        bool error = info.State != UixWorldState.Ok;
        var badges = new List<WorldsBadgeSpec>();
        if (!string.IsNullOrEmpty(info.PlaystyleName))
        {
            badges.Add(new WorldsBadgeSpec(info.PlaystyleName, UixBadgeVariant.Outline));
        }
        switch (info.State)
        {
            case UixWorldState.Corrupt:
                badges.Add(new WorldsBadgeSpec(T("worlds-badge-corrupt", "Corrupted"), UixBadgeVariant.Danger));
                break;
            case UixWorldState.InUse:
                badges.Add(new WorldsBadgeSpec(T("worlds-badge-inuse", "In use"), UixBadgeVariant.Danger));
                break;
            case UixWorldState.ChunkVersion:
                badges.Add(new WorldsBadgeSpec(T("worlds-badge-incompatible", "Incompatible"), UixBadgeVariant.Danger));
                break;
        }
        if (info.DbUpgrade)
        {
            badges.Add(new WorldsBadgeSpec(T("worlds-badge-upgrade", "Needs upgrade"), UixBadgeVariant.Warning));
        }
        if (w.NewerVersion)
        {
            badges.Add(new WorldsBadgeSpec(T("worlds-badge-newer", "Newer version"), UixBadgeVariant.Warning));
        }
        if (info.ReadOnly && !error)
        {
            badges.Add(new WorldsBadgeSpec(T("worlds-badge-readonly", "Read-only"), UixBadgeVariant.Warning));
        }
        IReadOnlyList<WorldsDetailSpec> details = error
            ? new[] { new WorldsDetailSpec(null, w.ErrorText ?? "", Danger: true) }
            : new[]
            {
                new WorldsDetailSpec(WorldsGlyph.Of(UixIcon.Clock), L("Time played: {0}", GuiScreenSingleplayer.PrettyTime(info.Seconds ?? 0))),
                new WorldsDetailSpec(WorldsGlyph.Of(UixIcon.Refresh), UixWorldListFormat.FormatLastPlayed(info.LastPlayed, DateTime.Now,
                    T("worlds-today", "today {0}"), T("worlds-yesterday", "yesterday"), T("worlds-daysago", "{0} days ago"))),
                new WorldsDetailSpec(WorldsGlyph.Of(UixIcon.Folder), UixWorldListFormat.FormatSize(info.SizeBytes)),
            };
        return new WorldsRowModel
        {
            Name = info.Name,
            Glyph = error ? WorldsGlyph.Of(UixIcon.AlertTriangle) : WorldsGlyphs.Playstyle(w.PlaystyleCode),
            Error = error,
            Editable = true,
            HasPlay = UixWorldListFormat.WorldPrimaryAction(info) != UixWorldAction.None,
            Badges = badges,
            Details = details,
        };
    }

    private static WorldsRowModel SavedRow(UixSavedServer s)
    {
        string mono = UixWorldListFormat.ServerMonogram(s.Name, s.Host);
        return new WorldsRowModel
        {
            Name = s.Name,
            Glyph = mono.Length == 0 ? WorldsGlyphs.Server : null,
            Monogram = mono,
            Editable = true,
            Badges = string.IsNullOrEmpty(s.Password) ? Array.Empty<WorldsBadgeSpec>() : new[] { new WorldsBadgeSpec(null, UixBadgeVariant.Outline, WorldsGlyphs.Lock) },
            Details = new[] { new WorldsDetailSpec(null, s.Host) },
        };
    }

    private static WorldsRowModel PublicRow(ServerListEntry e)
    {
        string mono = UixWorldListFormat.ServerMonogram(e.serverName, e.serverIp);
        var badges = new List<WorldsBadgeSpec>();
        if (e.hasPassword)
        {
            badges.Add(new WorldsBadgeSpec(null, UixBadgeVariant.Outline, WorldsGlyphs.Lock));
        }
        if (e.whitelisted)
        {
            badges.Add(new WorldsBadgeSpec(null, UixBadgeVariant.Outline, WorldsGlyph.Of(UixIcon.Shield)));
        }
        int mods = e.mods?.Length ?? 0;
        if (mods > 0)
        {
            badges.Add(new WorldsBadgeSpec(mods.ToString(), UixBadgeVariant.Outline, WorldsGlyphs.Puzzle));
        }
        bool sameVersion = e.gameVersion == GameVersion.ShortGameVersion;
        badges.Add(new WorldsBadgeSpec("v" + e.gameVersion, sameVersion ? UixBadgeVariant.Secondary : UixBadgeVariant.Warning,
            sameVersion ? null : WorldsGlyph.Of(UixIcon.AlertTriangle)));
        return new WorldsRowModel
        {
            Name = e.serverName ?? "",
            Glyph = mono.Length == 0 ? WorldsGlyphs.Server : null,
            Monogram = mono,
            Editable = false,
            Badges = badges,
            Details = new[] { new WorldsDetailSpec(null, PublicDetailLine(e)) },
        };
    }

    /// <summary>Vanilla's detail line of a public row (GuiScreenPublicServers.popCells), in vanilla's lang.</summary>
    private static string PublicDetailLine(ServerListEntry e)
    {
        var parts = new List<string> { L("{0}/{1} players online", e.players, e.maxPlayers) };
        if (e.hasPassword)
        {
            parts.Add(L("password protected"));
        }
        if (e.mods is { Length: > 0 })
        {
            parts.Add(L("modded"));
        }
        if (e.whitelisted)
        {
            parts.Add(L("whitelisted"));
        }
        return string.Join(", ", parts);
    }

    /// <summary>Vanilla GuiScreenPublicServerView's lines for the detail panel.</summary>
    private static WorldsDetailModel DetailModel(ServerListEntry e)
    {
        var lines = new List<WorldsDetailLine>
        {
            new(L("Description"), string.IsNullOrEmpty(e.gameDescription) ? T("worlds-nodescription", "No description") : e.gameDescription,
                Small: string.IsNullOrEmpty(e.gameDescription)),
            new(L("Playstyle"), e.playstyle is null ? "" : L(e.playstyle.langCode == null ? "playstyle-" + e.playstyle.id : "playstyle-" + e.playstyle.langCode)),
            new(L("Currently online"), e.players + " / " + e.maxPlayers),
        };
        var config = new List<string>();
        if (e.hasPassword)
        {
            config.Add(L("Password protected"));
        }
        if (e.whitelisted)
        {
            config.Add(L("Whitelisted players only"));
        }
        if (config.Count > 0)
        {
            lines.Add(new WorldsDetailLine(L("Configuration"), string.Join(", ", config)));
        }
        lines.Add(new WorldsDetailLine(L("Game version"), e.gameVersion ?? "", Warning: e.gameVersion != GameVersion.ShortGameVersion));
        ModPacket[] mods = e.mods ?? Array.Empty<ModPacket>();
        string modLine;
        if (mods.Length == 0)
        {
            modLine = L("server-nomods");
        }
        else
        {
            int shown = UixWorldListFormat.PublicModsShown(mods.Length);
            modLine = string.Join(", ", mods.Take(shown).Select(m => m.id));
            if (shown < mods.Length)
            {
                modLine += L("modlist-space-and-moremodcount", mods.Length - shown);
            }
        }
        lines.Add(new WorldsDetailLine(L("Mods", mods.Length), modLine, Small: true));
        return new WorldsDetailModel(e.serverName ?? "", e.hasPassword, L("Password"), lines);
    }

    private string DetailHint() => pubState switch
    {
        PublicState.Loading => T("worlds-detail-loading", "Loading the public server list..."),
        PublicState.Down => T("worlds-detail-down", "No server details while the master server is unreachable."),
        _ => T("worlds-detail-none", "Select a server to see its description, playstyle, mods and version."),
    };

    private string CountText(ListKind kind)
    {
        switch (kind)
        {
            case ListKind.Worlds:
                return Count(spVisible.Length, worlds.Count, T("worlds-count-world", "1 world"), T("worlds-count-worlds", "{0} worlds"),
                    T("worlds-count-worlds-filtered", "{0} of {1} worlds"));
            case ListKind.Saved:
                return Count(mpVisible.Length, servers.Count, T("worlds-count-server", "1 server"), T("worlds-count-servers", "{0} servers"),
                    T("worlds-count-servers-filtered", "{0} of {1} servers"));
            default:
                if (pubState == PublicState.Loading)
                {
                    return L("multiplayer-loadingpublicservers");
                }
                if (pubState != PublicState.Ready)
                {
                    return "";
                }
                int players = pubEntries.Sum(e => e.players);
                return L("multiplayer-publicservers-stats", players, pubEntries.Length);
        }
    }

    private static string Count(int shown, int all, string one, string many, string filtered)
        => shown == all ? (all == 1 ? one : string.Format(many, all)) : string.Format(filtered, shown, all);

    /// <summary>Rebuilds the rows after a search / filter change without recomposing (the search keeps its focus).</summary>
    private void RefreshList()
    {
        if (list is null || ElementComposer is null)
        {
            return;
        }
        ListKind kind = Kind;
        (IReadOnlyList<WorldsRowModel> rows, WorldsEmptyState? empty, int selected) = BuildRows(kind);
        bool hadEmpty = list.Count == 0;
        if ((rows.Count == 0) != hadEmpty || rows.Count == 0)
        {
            // The empty state's buttons are composer elements: recompose, keeping the search focus.
            RequestCompose(SearchFocused() ? "search-editor" : null);
            return;
        }
        list.ScrollOffset = 0f;
        list.SetRows(rows, empty, selected);
        if (shell is not null)
        {
            shell.CountText = CountText(kind);
        }
        UpdateFooter();
    }

    // ------------------------------------------------------------------ selection and actions

    private WorldEntry? SelectedWorld() => spSelected is null ? null : worlds.FirstOrDefault(w => w.Filename == spSelected);

    private int SelectedServerIndex() => mpSelected >= 0 && mpSelected < servers.Count ? mpSelected : -1;

    private ServerListEntry? SelectedPublic()
        => pubState == PublicState.Ready && pubSelected >= 0 && pubSelected < pubEntries.Length && Array.IndexOf(pubVisible, pubSelected) >= 0
            ? pubEntries[pubSelected]
            : null;

    private string? RowKey(int row) => Kind switch
    {
        ListKind.Worlds => row >= 0 && row < spVisible.Length ? worlds[spVisible[row]].Filename : null,
        ListKind.Saved => row >= 0 && row < mpVisible.Length ? "s" + mpVisible[row] : null,
        _ => row >= 0 && row < pubVisible.Length ? "p" + pubVisible[row] : null,
    };

    private void OnRowClick(int row)
    {
        string? key = RowKey(row);
        if (key is null)
        {
            return;
        }
        long now = Environment.TickCount64;
        bool doubleClick = key == lastClickKey && now - lastClickMs <= UixWorldsListLayout.DoubleClickMs;
        lastClickMs = doubleClick ? long.MinValue / 2 : now;
        lastClickKey = key;
        bool changed = Select(row);
        if (changed)
        {
            Api.Gui.PlaySound("toggleswitch");
        }
        if (doubleClick)
        {
            Primary();
        }
    }

    /// <summary>Selects visible row <paramref name="row"/>; true when the selection changed.</summary>
    private bool Select(int row)
    {
        ListKind kind = Kind;
        string? before = kind switch { ListKind.Worlds => spSelected, ListKind.Saved => mpSelected.ToString(), _ => pubSelected.ToString() };
        bool passwordBefore = SelectedPublic()?.hasPassword ?? false;
        switch (kind)
        {
            case ListKind.Worlds:
                spSelected = row >= 0 && row < spVisible.Length ? worlds[spVisible[row]].Filename : null;
                break;
            case ListKind.Saved:
                mpSelected = row >= 0 && row < mpVisible.Length ? mpVisible[row] : -1;
                break;
            default:
                int next = row >= 0 && row < pubVisible.Length ? pubVisible[row] : -1;
                if (next != pubSelected)
                {
                    pubPassword = "";
                }
                pubSelected = next;
                break;
        }
        string? after = kind switch { ListKind.Worlds => spSelected, ListKind.Saved => mpSelected.ToString(), _ => pubSelected.ToString() };
        if (list is not null)
        {
            list.Selected = row;
            list.ScrollToSelected();
        }
        if (kind == ListKind.Public && before != after)
        {
            bool passwordAfter = SelectedPublic()?.hasPassword ?? false;
            if (passwordBefore != passwordAfter || passwordAfter)
            {
                // The password field comes and goes with the selection (a fresh field per server).
                RequestCompose();
            }
            else
            {
                detail?.SetModel(SelectedPublic() is { } e ? DetailModel(e) : null, DetailHint());
                UpdateFooter();
            }
        }
        else
        {
            UpdateFooter();
        }
        return before != after;
    }

    /// <summary>Footer state that follows the selection (no recompose: a double-click must stay on the same elements).</summary>
    private void UpdateFooter()
    {
        switch (Kind)
        {
            case ListKind.Worlds:
                UixWorldAction action = UixWorldListFormat.WorldPrimaryAction(SelectedWorld()?.Info);
                if (primaryButton is not null)
                {
                    primaryButton.Enabled = action != UixWorldAction.None;
                    primaryButton.Text = PrimaryLabel(action);
                }
                break;
            case ListKind.Saved:
                if (primaryButton is not null)
                {
                    primaryButton.Enabled = SelectedServerIndex() >= 0;
                }
                break;
            default:
                bool any = SelectedPublic() is not null;
                if (primaryButton is not null)
                {
                    primaryButton.Enabled = any;
                }
                if (favoriteButton is not null)
                {
                    favoriteButton.Enabled = any;
                }
                break;
        }
    }

    /// <summary>Double-click / Enter / row button / footer primary: play, repair / upgrade prompt, message, or join.</summary>
    private void Primary()
    {
        switch (Kind)
        {
            case ListKind.Worlds:
            {
                WorldEntry? w = SelectedWorld();
                UixWorldAction action = UixWorldListFormat.WorldPrimaryAction(w?.Info);
                if (w is null || action == UixWorldAction.None)
                {
                    return;
                }
                if (action == UixWorldAction.Play)
                {
                    StartWorld(w, repair: false);
                }
                else
                {
                    OpenModal(new ModalState { Kind = ModalKind.Confirm, Action = action, World = w });
                }
                return;
            }
            case ListKind.Saved:
            {
                int i = SelectedServerIndex();
                if (i >= 0)
                {
                    UixSavedServer s = servers[i];
                    Leave();
                    ScreenManager.ConnectToMultiplayer(s.Host, s.Password);
                }
                return;
            }
            default:
            {
                ServerListEntry? e = SelectedPublic();
                if (e is null)
                {
                    return;
                }
                if (e.hasPassword && pubPassword.Length == 0)
                {
                    // Vanilla would connect and fail with "Password is invalid": ask for it first.
                    if (ElementComposer?.GetElement("pubpw-editor") is null)
                    {
                        RequestCompose("pubpw-editor");
                    }
                    else
                    {
                        Focus(ElementComposer, "pubpw-editor");
                    }
                    return;
                }
                Leave();
                ScreenManager.ConnectToMultiplayer(e.serverIp, e.hasPassword ? pubPassword : null);
                return;
            }
        }
    }

    private void StartWorld(WorldEntry w, bool repair)
    {
        Leave();
        ScreenManager.ConnectToSingleplayer(WorldsData.StartArgs(w.Filename, repair));
    }

    /// <summary>Before a start / join or a vanilla screen: no modal or tooltip left behind.</summary>
    private void Leave()
    {
        HideTip();
        CloseModal(recompose: false);
    }

    private void Edit(int row)
    {
        switch (Kind)
        {
            case ListKind.Worlds:
            {
                if (row < 0 || row >= spVisible.Length)
                {
                    return;
                }
                WorldEntry w = worlds[spVisible[row]];
                if (UixWorldListFormat.WorldEditAction(w.Info) == UixWorldAction.ReadOnly)
                {
                    OpenModal(new ModalState { Kind = ModalKind.Confirm, Action = UixWorldAction.ReadOnly, World = w });
                    return;
                }
                Leave();
                ScreenManager.LoadScreen(new GuiScreenSingleplayerModify(w.Filename, ScreenManager, this));
                return;
            }
            case ListKind.Saved:
            {
                if (row < 0 || row >= mpVisible.Length)
                {
                    return;
                }
                int index = mpVisible[row];
                Select(row);
                UixSavedServer s = servers[index];
                OpenModal(new ModalState { Kind = ModalKind.Edit, Index = index, Name = s.Name, Host = s.Host, Password = s.Password });
                return;
            }
        }
    }

    private void NewWorld()
    {
        Leave();
        ScreenManager.LoadAndCacheScreen(typeof(GuiScreenSingleplayerNewWorld));
    }

    private static void OpenSavesFolder()
    {
        GamePaths.EnsurePathExists(GamePaths.Saves);
        NetUtil.OpenUrlInBrowser(GamePaths.Saves);
    }

    private void SetMode(int value)
    {
        if (value == mode)
        {
            return;
        }
        if (list is not null)
        {
            scroll[(int)Kind] = list.ScrollOffset;
        }
        mode = value;
        publicView = false;
        modal = null;
        WorldsPrefsStore.Update(WorldsPrefsStore.Current with { Mode = value });
        RequestCompose();
    }

    private void OpenPublic()
    {
        if (list is not null)
        {
            scroll[(int)Kind] = list.ScrollOffset;
        }
        publicView = true;
        if (pubState is PublicState.Idle or PublicState.Down)
        {
            StartFetch();
        }
        RequestCompose();
    }

    private void BackToSaved()
    {
        if (list is not null)
        {
            scroll[(int)Kind] = list.ScrollOffset;
        }
        publicView = false;
        RequestCompose();
    }

    private void OnSearch(string text)
    {
        text ??= "";
        switch (Kind)
        {
            case ListKind.Worlds when text != spQuery:
                spQuery = text;
                break;
            case ListKind.Saved when text != mpQuery:
                mpQuery = text;
                break;
            case ListKind.Public when text != pubQuery:
                pubQuery = text;
                break;
            default:
                return;
        }
        RefreshList();
    }

    private void OnSort(string code)
    {
        if (!int.TryParse(code, out int value))
        {
            return;
        }
        WorldsPrefsStore.Update(Kind == ListKind.Worlds
            ? WorldsPrefsStore.Current with { WorldSort = value }
            : WorldsPrefsStore.Current with { ServerSort = value });
        RefreshList();
    }

    private void ClearSearch()
    {
        if (Kind == ListKind.Worlds)
        {
            spQuery = "";
        }
        else
        {
            mpQuery = "";
        }
        RequestCompose("search-editor");
    }

    private void ResetPublicFilters()
    {
        pubQuery = "";
        ClientSettings.ShowOpenForAllServers = true;
        ClientSettings.ShowPasswordProtectedServers = true;
        ClientSettings.ShowWhitelistedServers = true;
        ClientSettings.ShowModdedServers = true;
        RequestCompose();
    }

    private void AddFavorite()
    {
        ServerListEntry? e = SelectedPublic();
        if (e is null)
        {
            return;
        }
        // Vanilla OnAddToFavorites: name without commas, the address, the typed password.
        WorldsData.AddServer((e.serverName ?? "").Replace(",", ""), e.serverIp ?? "", pubPassword);
        servers = WorldsData.LoadServers();
        mpSelected = servers.Count - 1;
        mpQuery = "";
        publicView = false;
        scrollSelectionPending = true;
        RequestCompose();
    }

    private void StartFetch()
    {
        fetch?.Drop();
        pubState = PublicState.Loading;
        pubSelected = -1;
        pubPassword = "";
        fetch = WorldsData.FetchPublic(ScreenManager, this);
    }

    private void OnPublicList(ResponsePacket? packet)
    {
        if (packet?.status != "ok" || packet.data is null)
        {
            pubState = PublicState.Down;
            pubEntries = Array.Empty<ServerListEntry>();
        }
        else
        {
            pubState = PublicState.Ready;
            pubEntries = packet.data.Where(e => e is not null).ToArray();
        }
        pubInfos = pubEntries.Select(e => new UixPublicServerInfo(e.serverName ?? "", e.players, e.maxPlayers, e.hasPassword, e.whitelisted,
            e.mods?.Length ?? 0)).ToArray();
        pubOrder = UixWorldListFormat.PublicServerOrder(pubInfos);
        if (Kind == ListKind.Public)
        {
            RequestCompose(SearchFocused() ? "search-editor" : null);
        }
    }

    // ------------------------------------------------------------------ modals

    /// <summary>Opens (or replaces) the modal; it is composed at the start of the next frame.</summary>
    private void OpenModal(ModalState state)
    {
        HideTip();
        modal = state;
        modalPending = true;
    }

    /// <summary>Closes the modal; its composer is disposed at the start of the next frame (it may be delivering this click).</summary>
    private void CloseModal(bool recompose = true)
    {
        modal = null;
        modalPending = false;
        if (recompose)
        {
            RequestCompose();
        }
    }

    /// <summary>The modal composer receiving input, or null when no modal is open.</summary>
    private GuiComposer? ActiveModal => modal is not null ? modalComposer : null;

    private void ComposeModal()
    {
        modalPending = false;
        // GuiComposers.Create disposes the previous modal composer of this name.
        modalComposer = null;
        if (modal is null || !MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        ModalState m = modal;
        float w = windowRect.Width;
        float h = windowRect.Height;
        float pad = UixWorldsModalLayout.Padding;
        bool form = m.Kind is ModalKind.Add or ModalKind.Edit or ModalKind.Direct;
        float titleBarH = UixDialogShellLayout.TitleBarHeight;
        var scrim = new UixRect(0f, titleBarH, w, Math.Max(0f, h - titleBarH));
        // D17 presets (SP-05): forms M, confirmations S; clamped to the scrim minus the modal margin on both axes.
        float cardW = UixModalLayout.Width(form ? UixWorldsModalLayout.FormWidth : UixWorldsModalLayout.ConfirmWidth, scrim.Width);
        float inner = cardW - 2f * pad;
        float fieldH = UixWorldsModalLayout.FieldHeight;
        float gap = UixWorldsModalLayout.RowGap;
        float fieldX = pad + UixWorldsModalLayout.LabelWidth + gap;
        float fieldW = inner - UixWorldsModalLayout.LabelWidth - gap;
        float y = WorldsModalElement.BodyTop(theme);
        var blocks = new List<WorldsModalText>();
        var fields = new List<(string Key, UixRect Rect, string Value, string? Placeholder, Action<string> Set, bool Password)>();
        var iconButtons = new List<(UixRect Rect, UixIcon Icon, string Tip, Action Run, UixButtonVariant Variant)>();
        string title;
        WorldsGlyph? glyph = null;
        if (form)
        {
            title = m.Kind switch
            {
                ModalKind.Add => L("multiplayer-addserver"),
                ModalKind.Edit => L("multiplayer-modifyserver"),
                _ => T("worlds-direct-title", "Direct connect"),
            };
            if (m.Kind == ModalKind.Direct)
            {
                glyph = WorldsGlyphs.Plug;
            }
            if (m.Kind != ModalKind.Direct)
            {
                blocks.Add(new WorldsModalText(L("multiplayer-servername"), new UixRect(pad, y, UixWorldsModalLayout.LabelWidth, fieldH)));
                fields.Add(("m-name", new UixRect(fieldX, y, fieldW, fieldH), m.Name, T("worlds-name-placeholder", "(defaults to the address)"), v => m.Name = v, false));
                y += fieldH + gap;
            }
            blocks.Add(new WorldsModalText(L("multiplayer-address"), new UixRect(pad, y, UixWorldsModalLayout.LabelWidth, fieldH)));
            float hostW = m.Kind == ModalKind.Edit ? fieldW - UixWorldsModalLayout.CopyButtonSize - UixWorldsModalLayout.ButtonGap : fieldW;
            fields.Add(("m-host", new UixRect(fieldX, y, hostW, fieldH), m.Host, "play.example.org:42420", v => m.Host = v, false));
            if (m.Kind == ModalKind.Edit)
            {
                iconButtons.Add((new UixRect(fieldX + hostW + UixWorldsModalLayout.ButtonGap, y, UixWorldsModalLayout.CopyButtonSize, fieldH), UixIcon.Copy,
                    L("Copies the server address to your clipboard"), () => ScreenManager.Platform.XPlatInterface.SetClipboardText(m.Host),
                    UixButtonVariant.Outline));
            }
            y += fieldH + gap;
            blocks.Add(new WorldsModalText(L("multiplayer-serverpassword"), new UixRect(pad, y, UixWorldsModalLayout.LabelWidth, fieldH)));
            float pwW = fieldW - UixWorldsModalLayout.CopyButtonSize - UixWorldsModalLayout.ButtonGap;
            fields.Add(("m-pw", new UixRect(fieldX, y, pwW, fieldH), m.Password, T("worlds-password-placeholder", "(if any)"), v => m.Password = v, !m.ShowPassword));
            iconButtons.Add((new UixRect(fieldX + pwW + UixWorldsModalLayout.ButtonGap, y, UixWorldsModalLayout.CopyButtonSize, fieldH), UixIcon.Eye,
                m.ShowPassword ? T("worlds-hidepassword", "Hide password") : T("worlds-showpassword", "Show password"),
                () => { m.ShowPassword = !m.ShowPassword; modalPending = true; }, UixButtonVariant.Ghost));
            y += fieldH + gap;
            if (m.Kind == ModalKind.Direct)
            {
                string note = T("worlds-direct-note", "Connects once without saving the server.");
                float nh = WorldsModalElement.MeasureHeight(note, inner, theme, small: true);
                blocks.Add(new WorldsModalText(note, new UixRect(pad, y, inner, 0f), Muted: true, Small: true));
                y += nh + gap;
            }
            if (!string.IsNullOrEmpty(m.Error))
            {
                blocks.Add(new WorldsModalText(m.Error, new UixRect(pad, y, inner, UixWorldsModalLayout.ErrorHeight), Danger: true));
            }
            y += UixWorldsModalLayout.ErrorHeight + gap;
        }
        else
        {
            string text;
            if (m.Kind == ModalKind.Delete)
            {
                title = T("worlds-delete-title", "Delete server");
                glyph = WorldsGlyph.Of(UixIcon.Trash);
                string name = m.Index >= 0 && m.Index < servers.Count ? servers[m.Index].Name : "";
                text = L("multiplayer-deleteserver-confirmation", name);
            }
            else
            {
                glyph = WorldsGlyph.Of(UixIcon.AlertTriangle);
                title = m.Action switch
                {
                    UixWorldAction.Repair => T("worlds-repair-title", "Repair world"),
                    UixWorldAction.Upgrade => T("worlds-upgrade-title", "Upgrade world"),
                    _ => T("worlds-readonly-title", "No write access"),
                };
                string message = m.Action switch
                {
                    UixWorldAction.Repair => L("savegame-corrupt-confirmrepair"),
                    UixWorldAction.Upgrade => L("This world uses an old file format that needs upgrading. This might take a while. It is also suggested to first back up your savegame in case the upgrade fails. Proceed?"),
                    _ => L("Have no write access to this file, it seems in use. Make sure no other client or server is currently using this savegame."),
                };
                text = (m.World?.Title ?? "") + ": " + message;
            }
            float th = WorldsModalElement.MeasureHeight(text, inner, theme);
            blocks.Add(new WorldsModalText(text, new UixRect(pad, y, inner, 0f)));
            y += th + gap + UixWorldsModalLayout.FooterGap;
        }

        // Buttons: cancel / back on the left, the rest right-aligned (primary last).
        var leftButton = (Text: "", Variant: UixButtonVariant.Outline, Run: (Action)(() => { }));
        var rightButtons = new List<(string Text, UixIcon? Icon, UixButtonVariant Variant, Action Run)>();
        switch (m.Kind)
        {
            case ModalKind.Add:
                leftButton = (L("general-back"), UixButtonVariant.Outline, () => CloseModal());
                rightButtons.Add((L("general-create"), UixIcon.Plus, UixButtonVariant.Primary, () => SubmitForm(m, connect: false)));
                break;
            case ModalKind.Edit:
                leftButton = (L("general-cancel"), UixButtonVariant.Outline, () => CloseModal());
                rightButtons.Add((L("general-delete"), UixIcon.Trash, UixButtonVariant.Danger,
                    () => OpenModal(new ModalState { Kind = ModalKind.Delete, Index = m.Index, Back = m })));
                rightButtons.Add((L("general-save"), null, UixButtonVariant.Primary, () => SubmitForm(m, connect: false)));
                break;
            case ModalKind.Direct:
                leftButton = (L("general-cancel"), UixButtonVariant.Outline, () => CloseModal());
                rightButtons.Add((T("worlds-direct-save", "Save as server"), UixIcon.Plus, UixButtonVariant.Outline, () => SubmitForm(m, connect: false)));
                rightButtons.Add((T("worlds-connect", "Connect"), null, UixButtonVariant.Primary, () => SubmitForm(m, connect: true)));
                break;
            case ModalKind.Delete:
                leftButton = (L("general-cancel"), UixButtonVariant.Outline, () => BackFromDelete(m));
                rightButtons.Add((L("general-delete"), UixIcon.Trash, UixButtonVariant.Danger, () => ConfirmDelete(m)));
                break;
            default:
                if (m.Action == UixWorldAction.ReadOnly)
                {
                    rightButtons.Add((T("worlds-ok", "Ok"), null, UixButtonVariant.Primary, () => CloseModal()));
                }
                else
                {
                    leftButton = (L("general-cancel"), UixButtonVariant.Outline, () => CloseModal());
                    rightButtons.Add((m.Action == UixWorldAction.Repair ? T("worlds-repair-start", "Start in repair mode") : T("worlds-upgrade-start", "Upgrade and play"),
                        null, UixButtonVariant.Primary, () => ConfirmWorld(m)));
                }
                break;
        }
        float bh = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float leftW = leftButton.Text.Length > 0 ? (float)UixButton.MeasureWidth(leftButton.Text, null, UixButtonSize.Md, theme) : 0f;
        var rightWidths = new float[rightButtons.Count];
        for (int i = 0; i < rightButtons.Count; i++)
        {
            rightWidths[i] = (float)UixButton.MeasureWidth(rightButtons[i].Text, rightButtons[i].Icon, UixButtonSize.Md, theme);
        }
        // SP-05: the footer never overlaps (one row while it fits, else full-width rows); the card is clamped to the scrim and, when
        // clamped, keeps its footer at the bottom and clips the body above it.
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(cardW, leftW, rightWidths, bh);
        UixRect card = UixWorldsModalLayout.Card(cardW, y + footer.Height + pad, scrim);
        float buttonsY = card.Height - pad - footer.Height;

        GuiComposer c = ScreenManager.GuiComposers.Create(ModalComposerName, ElementBounds.Fixed(windowRect.X, windowRect.Y, w, h));
        c.AddInteractiveElement(new WorldsModalElement(Api, ElementBounds.Fixed(0, 0, w, h), scrim, card, title, glyph, blocks, buttonsY), "modal");
        foreach ((string key, UixRect r, string value, string? placeholder, Action<string> set, _) in fields)
        {
            if (r.Bottom > buttonsY)
            {
                continue; // clipped body (below the fit budget): never draw an input over the footer
            }
            Action<string> setter = set;
            c.AddUixTextInput(ElementBounds.Fixed(card.X + r.X, card.Y + r.Y, r.Width, r.Height), value, placeholder, v => setter(v ?? ""), key: key);
        }
        int n = 0;
        foreach ((UixRect r, UixIcon icon, string tip, Action run, UixButtonVariant variant) in iconButtons)
        {
            if (r.Bottom > buttonsY)
            {
                continue;
            }
            Action action = run;
            c.AddUixButton("", () => { action(); return true; }, ElementBounds.Fixed(card.X + r.X, card.Y + r.Y, r.Width, r.Height), variant, icon: icon,
                key: "m-icon-" + n++);
            c.AddUixTooltipForLast(tip);
        }
        if (leftButton.Text.Length > 0)
        {
            UixRect lr = footer.Left;
            Action run = leftButton.Run;
            c.AddUixButton(leftButton.Text, () => { run(); return true; }, ElementBounds.Fixed(card.X + lr.X, card.Y + buttonsY + lr.Y, lr.Width, lr.Height),
                leftButton.Variant, key: "m-left");
        }
        for (int i = rightButtons.Count - 1; i >= 0; i--)
        {
            (string text, UixIcon? icon, UixButtonVariant variant, Action run) = rightButtons[i];
            UixRect br = footer.Right[i];
            Action action = run;
            c.AddUixButton(text, () => { action(); return true; }, ElementBounds.Fixed(card.X + br.X, card.Y + buttonsY + br.Y, br.Width, br.Height), variant,
                icon: icon, key: i == rightButtons.Count - 1 ? "m-primary" : "m-right-" + i);
        }
        c.Compose(focusFirstElement: form);
        foreach ((string key, _, _, _, _, bool password) in fields)
        {
            if (password && c.GetElement(key + "-editor") is GuiElementTextInput input)
            {
                input.HideCharacters();
            }
        }
        if (form && !string.IsNullOrEmpty(m.Error))
        {
            Focus(c, "m-host-editor");
        }
        modalComposer = c;
    }

    /// <summary>Add / Save / Save as server / Connect: vanilla's host check (NetUtil.getUriInfo, empty host), then store or connect.</summary>
    private void SubmitForm(ModalState m, bool connect)
    {
        string host = m.Host.Trim();
        NetUtil.getUriInfo(host, out string error);
        if (error is null && host.Length == 0)
        {
            error = L("No host / ip address supplied");
        }
        if (error is not null)
        {
            m.Error = error;
            modalPending = true;
            return;
        }
        if (connect)
        {
            Leave();
            ScreenManager.ConnectToMultiplayer(host, m.Password.Length > 0 ? m.Password : null);
            return;
        }
        string name = m.Name.Trim().Length > 0 ? m.Name.Trim() : host;
        if (m.Kind == ModalKind.Edit)
        {
            WorldsData.ReplaceServer(m.Index, name, host, m.Password);
            mpSelected = m.Index;
        }
        else
        {
            WorldsData.AddServer(name, host, m.Password);
            mpSelected = WorldsData.LoadServers().Count - 1;
        }
        servers = WorldsData.LoadServers();
        mpQuery = "";
        scrollSelectionPending = true;
        CloseModal();
    }

    private void ConfirmDelete(ModalState m)
    {
        if (WorldsData.DeleteServer(m.Index))
        {
            servers = WorldsData.LoadServers();
            mpSelected = -1;
        }
        CloseModal();
    }

    private void BackFromDelete(ModalState m)
    {
        if (m.Back is { } back)
        {
            OpenModal(back);
        }
        else
        {
            CloseModal();
        }
    }

    private void ConfirmWorld(ModalState m)
    {
        if (m.World is { } w)
        {
            StartWorld(w, repair: m.Action == UixWorldAction.Repair);
        }
        else
        {
            CloseModal();
        }
    }

    /// <summary>Enter in a modal: its primary button (forms submit, confirmations confirm).</summary>
    private void ModalPrimary()
    {
        if (ActiveModal?.GetElement("m-primary") is UixButton button && button.Enabled)
        {
            button.OnClick?.Invoke();
        }
    }

    // ------------------------------------------------------------------ hover text (singleplayer)

    private void OnListHover(int row, int x, int y)
    {
        if (Kind != ListKind.Worlds || modal is not null || row < 0 || row >= spVisible.Length)
        {
            if (tipRow >= 0)
            {
                HideTip();
            }
            return;
        }
        tipX = x;
        tipY = y;
        if (row != tipRow)
        {
            HideTip();
            tipRow = row;
            tipSince = Environment.TickCount64;
            return;
        }
        if (tipShown)
        {
            PlaceTip();
        }
    }

    private void ShowTip()
    {
        if (tipRow < 0 || tipRow >= spVisible.Length || !MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            return;
        }
        WorldEntry w = worlds[spVisible[tipRow]];
        string file = $"<font opacity=\"{UixWorldsStyles.DimTextAlpha.ToString(System.Globalization.CultureInfo.InvariantCulture)}\">{w.Info.File} · {UixWorldListFormat.FormatSize(w.Info.SizeBytes)}</font>";
        string vtml = "<strong>" + w.Title + "</strong>\r\n" + (string.IsNullOrEmpty(w.HoverText) ? "" : w.HoverText + "\r\n") + file;
        CairoFont font = MainMenuUi.Font(MainMenuUi.DetailFontSize, runtime.Theme.Typography.BodyWeight); // theme face, size kept (TY-04)
        font.Color = runtime.Theme.Colors.Text.ToDoubles();
        RichTextComponentBase[] components = VtmlUtil.Richtextify(Api, vtml, font);
        float width = UixWorldsTooltipLayout.Width;
        var probeBounds = ElementBounds.Fixed(0, 0, width, 100);
        probeBounds.ParentBounds = ElementBounds.Empty;
        var probe = new GuiElementRichtext(Api, components, probeBounds);
        probe.BeforeCalcBounds();
        float textH = (float)Math.Ceiling(probeBounds.fixedY + probeBounds.fixedHeight);
        probe.Dispose();
        tipComposer = null;
        tipChildBounds.Clear();
        if (components.Length == 0 || textH < 1f)
        {
            // Nothing to show: no box (marked shown so it is not retried every frame; HideTip resets it).
            tipShown = true;
            return;
        }
        float boxW = width + 2f * TipPaddingX;
        float boxH = textH + 2f * TipPaddingY;

        var outer = ElementBounds.Fixed(0, 0, boxW, boxH);
        GuiComposer c = ScreenManager.GuiComposers.Create(TipComposerName, outer);
        var bg = ElementBounds.Fixed(0, 0, boxW, boxH);
        var text = ElementBounds.Fixed(TipPaddingX, TipPaddingY, width, textH);
        c.AddInteractiveElement(new WorldsPanelElement(Api, bg, UixWorldsStyles.TooltipClass) { ZDepth = TipZ }, "bg");
        c.AddRichtext(VtmlUtil.Richtextify(Api, vtml, font), text, "text");
        c.Compose(focusFirstElement: false);
        c.zDepth = TipZ;
        if (c.GetElement("text") is GuiElementRichtext richtext)
        {
            richtext.zPos = TipZ + 1f;
        }
        tipChildBounds.Add(bg);
        tipChildBounds.Add(text);
        tipComposer = c;
        tipShown = true;
        PlaceTip();
    }

    /// <summary>
    /// Follows the pointer (offset, flipped / clamped to stay on screen) like vanilla's hover text, but never over the rows' play / pen
    /// column (<see cref="UixWorldsTooltipLayout.Place"/>), so the hovered and the selected row always show their play button.
    /// </summary>
    private void PlaceTip()
    {
        if (tipComposer is null)
        {
            return;
        }
        float scale = MainMenuUi.GuiScale;
        ElementBounds b = tipComposer.Bounds;
        float column = list?.ActionColumnLeft() ?? float.PositiveInfinity;
        (float x, float y) = UixWorldsTooltipLayout.Place(tipX / scale, tipY / scale, (float)b.fixedWidth, (float)b.fixedHeight,
            ScreenManager.GamePlatform.WindowSize.Width / scale, ScreenManager.GamePlatform.WindowSize.Height / scale, column / scale);
        b.fixedX = x;
        b.fixedY = y;
        b.CalcWorldBounds();
        foreach (ElementBounds child in tipChildBounds)
        {
            child.CalcWorldBounds();
        }
    }

    private void HideTip()
    {
        tipRow = -1;
        tipShown = false;
        tipComposer?.Dispose();
        tipComposer = null;
        tipChildBounds.Clear();
    }

    // ------------------------------------------------------------------ frame and input

    // Crash containment (crash fix round 2): every entry point vanilla's ScreenManager calls goes through Guard. An exception from the
    // window (or anything it draws) is logged once, the Worlds window is switched off for this activation and vanilla's screen for the
    // current mode is shown instead (or the home screen when even that fails), so the game never crashes and the player is never left
    // in a half-dead window.

    public override void OnScreenLoaded()
    {
        try
        {
            ScreenLoaded();
        }
        catch (Exception ex)
        {
            Crashed("opening", ex);
        }
    }

    public override void RenderToDefaultFramebuffer(float dt)
    {
        try
        {
            RenderFrame(dt);
        }
        catch (Exception ex)
        {
            Crashed("rendering", ex);
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        try
        {
            MouseDownCore(e);
        }
        catch (Exception ex)
        {
            Crashed("mouse down", ex);
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        try
        {
            MouseUpCore(e);
        }
        catch (Exception ex)
        {
            Crashed("mouse up", ex);
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        try
        {
            MouseMoveCore(e);
        }
        catch (Exception ex)
        {
            Crashed("mouse move", ex);
        }
    }

    public override void OnMouseWheel(MouseWheelEventArgs e)
    {
        try
        {
            MouseWheelCore(e);
        }
        catch (Exception ex)
        {
            Crashed("mouse wheel", ex);
        }
    }

    public override void OnKeyPress(KeyEvent e)
    {
        try
        {
            KeyPressCore(e);
        }
        catch (Exception ex)
        {
            Crashed("key press", ex);
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        try
        {
            KeyDownCore(e);
        }
        catch (Exception ex)
        {
            Crashed("key down", ex);
        }
    }

    public override bool OnBackPressed()
    {
        try
        {
            return BackPressed();
        }
        catch (Exception ex)
        {
            Crashed("Escape", ex);
            return true;
        }
    }

    /// <summary>
    /// The window threw from <paramref name="where"/>: log once (<see cref="MainMenuScreenGuard"/>), switch the feature off for this
    /// activation and show vanilla's screen for the current mode; home when that fails too.
    /// </summary>
    private void Crashed(string where, Exception ex)
    {
        MainMenuScreenGuard.Report(MainMenuWorldsFeature.Name, where, ex);
        MainMenuWorldsFeature.Disable();
        failed = true;
        try
        {
            modal = null;
            modalComposer?.Dispose();
            modalComposer = null;
        }
        catch (Exception)
        {
            modalComposer = null;
        }
        try
        {
            FallBack();
        }
        catch (Exception fallbackEx)
        {
            MainMenuScreenGuard.Report(MainMenuWorldsFeature.Name + " fallback", "loading the vanilla screen", fallbackEx);
            MainMenuScreenGuard.GoHomeSafely(ScreenManager);
        }
    }


    private void RenderFrame(float dt)
    {
        ICoreClientAPI api = Api;
        if (homePending)
        {
            // The close icon (deferred: going home disposes this screen's composers).
            homePending = false;
            HideTip();
            MainMenuUi.GoHome(ScreenManager);
            return;
        }
        if (MainMenuUi.Poll(api, ref seenVersion) || SizeChanged() || composePending)
        {
            if (!MainMenuUi.TryGetRuntime(api, out _))
            {
                FallBack();
                return;
            }
            Compose();
            if (!IsOpened || ElementComposer is null)
            {
                return;
            }
            if (focusAfterCompose is { } focus)
            {
                Focus(ElementComposer, focus);
            }
            if (scrollSelectionPending)
            {
                list?.ScrollToSelected();
            }
        }
        focusAfterCompose = null;
        scrollSelectionPending = false;
        if (fetch is not null && fetch.TryTake(out ResponsePacket? packet))
        {
            fetch = null;
            OnPublicList(packet);
        }
        if (ElementComposer is null)
        {
            return;
        }
        if (modal is null && modalComposer is not null)
        {
            modalComposer.Dispose();
            modalComposer = null;
        }
        if (modal is not null && (modalPending || modalComposer is null))
        {
            ComposeModal();
        }
        if (tipRow >= 0 && !tipShown && Environment.TickCount64 - tipSince >= UixWorldsTooltipLayout.ShowDelayMs)
        {
            try
            {
                ShowTip();
            }
            catch (Exception ex)
            {
                tipRow = -1;
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: the world hover text failed: {1}", MainMenuWorldsFeature.Name, ex.Message);
            }
        }
        GuiComposer? modalLayer = ActiveModal;
        if (modalLayer is null)
        {
            base.RenderToDefaultFramebuffer(dt);
        }
        else
        {
            // The window underneath ignores the pointer while the modal is open (Uix hover), the modal renders on its own layer.
            UixOverlays.ModalOpened();
            try
            {
                base.RenderToDefaultFramebuffer(dt);
                using (UixOverlays.EnterLayer(1))
                {
                    modalLayer.Render(dt);
                    modalLayer.PostRender(dt);
                }
            }
            finally
            {
                UixOverlays.ModalClosed();
            }
        }
        if (tipComposer is not null && modalLayer is null)
        {
            tipComposer.Render(dt);
            tipComposer.PostRender(dt);
        }
    }

    private bool SizeChanged()
    {
        float scale = MainMenuUi.GuiScale;
        float sidebar = MainMenuLeftPatch.SidebarWidth > 0f ? MainMenuLeftPatch.SidebarWidth : (float)UixModsScreenLayout.MenuColumn * scale;
        return scale != composedScale || ScreenManager.GamePlatform.WindowSize.Width != composedWidth
            || ScreenManager.GamePlatform.WindowSize.Height != composedHeight || Math.Abs(sidebar - composedSidebar) > 0.5f;
    }

    private void MouseDownCore(MouseEvent e)
    {
        HideTip();
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnMouseDown(e);
            return;
        }
        base.OnMouseDown(e);
    }

    private void MouseUpCore(MouseEvent e)
    {
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnMouseUp(e);
            return;
        }
        base.OnMouseUp(e);
    }

    private void MouseMoveCore(MouseEvent e)
    {
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnMouseMove(e);
            return;
        }
        base.OnMouseMove(e);
    }

    private void MouseWheelCore(MouseWheelEventArgs e)
    {
        HideTip();
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnMouseWheel(e);
            return;
        }
        base.OnMouseWheel(e);
    }

    private void KeyPressCore(KeyEvent e)
    {
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnKeyPress(e);
            return;
        }
        base.OnKeyPress(e);
    }

    private void KeyDownCore(KeyEvent e)
    {
        bool enter = e.KeyCode is (int)GlKeys.Enter or (int)GlKeys.KeypadEnter;
        if (ActiveModal is { } modalInput)
        {
            modalInput.OnKeyDown(e, haveFocus: true);
            if (!e.Handled && enter)
            {
                e.Handled = true;
                ModalPrimary();
            }
            else if (!e.Handled && e.KeyCode == (int)GlKeys.Tab)
            {
                // Tab between the modal's fields.
                GuiComposer mc = modalInput;
                int index = mc.CurrentTabIndexElement is { } current ? current.TabIndex + 1 : 0;
                if (!mc.FocusElement(index))
                {
                    mc.FocusElement(0);
                }
                e.Handled = true;
            }
            return;
        }
        if (enter && ElementComposer?.GetElement("pubpw-editor") is { HasFocus: true })
        {
            e.Handled = true;
            Primary();
            return;
        }
        base.OnKeyDown(e);
        if (e.Handled || TextFocused() || list is null)
        {
            return;
        }
        int count = list.Count;
        switch (e.KeyCode)
        {
            case (int)GlKeys.Down:
            case (int)GlKeys.Up:
                MoveSelection(UixWorldListFormat.MoveSelection(list.Selected, count, e.KeyCode == (int)GlKeys.Down ? 1 : -1));
                e.Handled = true;
                break;
            case (int)GlKeys.Home:
            case (int)GlKeys.End:
                MoveSelection(UixWorldListFormat.MoveSelection(list.Selected, count, 0, e.KeyCode == (int)GlKeys.Home ? -1 : 1));
                e.Handled = true;
                break;
            case (int)GlKeys.Enter:
            case (int)GlKeys.KeypadEnter:
                e.Handled = true;
                Primary();
                break;
            case (int)GlKeys.Delete when Kind == ListKind.Saved && SelectedServerIndex() >= 0:
                e.Handled = true;
                OpenModal(new ModalState { Kind = ModalKind.Delete, Index = SelectedServerIndex() });
                break;
        }
    }

    private void MoveSelection(int row)
    {
        if (row < 0 || Kind == ListKind.Public && pubState != PublicState.Ready)
        {
            return;
        }
        HideTip();
        Select(row);
    }

    private bool TextFocused()
        => ElementComposer is { } c && (c.GetElement("search-editor") is { HasFocus: true } || c.GetElement("pubpw-editor") is { HasFocus: true });

    private bool SearchFocused() => ElementComposer?.GetElement("search-editor") is { HasFocus: true };

    private void FocusSearch() => Focus(ElementComposer, "search-editor");

    /// <summary>Moves the composer's keyboard focus to the element <paramref name="key"/> (its tab index, like Tab would).</summary>
    private static void Focus(GuiComposer? composer, string key)
    {
        if (composer?.GetElement(key) is { Focusable: true } element)
        {
            composer.FocusElement(element.TabIndex);
        }
    }

    /// <summary>Escape (main-menu Escape route): the modal first (a delete asked from the form goes back to it), then the public view, then home.</summary>
    private bool BackPressed()
    {
        if (modal is not null)
        {
            if (modal.Kind == ModalKind.Delete && modal.Back is { } back)
            {
                OpenModal(back);
            }
            else
            {
                CloseModal();
            }
            return true;
        }
        if (Kind == ListKind.Public)
        {
            BackToSaved();
            return true;
        }
        HideTip();
        MainMenuUi.GoHome(ScreenManager);
        return true;
    }
}
