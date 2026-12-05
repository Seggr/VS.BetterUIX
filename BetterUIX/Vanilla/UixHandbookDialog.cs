using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>Where a handbook content builder places its elements: the dialog itself, or a showcase preview frame.</summary>
/// <param name="X">Offset of the frame's top-left corner.</param>
/// <param name="Y">Offset of the frame's top-left corner.</param>
/// <param name="Suffix">Appended to every element key (showcase previews share one composer).</param>
/// <param name="Clip">Whether the list / page get a clip (the dialog); the showcase is a scroll view itself and shows rows that fit.</param>
internal readonly record struct HandbookOrigin(double X, double Y, string Suffix, bool Clip)
{
    /// <summary>The dialog itself: no offset, vanilla keys unchanged, clipped list and page.</summary>
    public static HandbookOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => ElementBounds.Fixed(X + rect.X, Y + rect.Y, rect.Width, rect.Height);

    public string Key(string key) => key + Suffix;
}

/// <summary>The callbacks and values the handbook frame needs (the dialog's private handlers, or the showcase's reporters).</summary>
internal sealed record HandbookFrameContent(
    IReadOnlyList<UixTabItem> Tabs,
    int SelectedTab,
    Action<int> OnTab,
    bool ShowPause,
    bool PauseOn,
    Action<bool> OnPause,
    ActionConsumable OnBack);

/// <summary>
/// Composes the BetterUIX survival handbook (batch 6a, tier C) in place of vanilla's <c>GuiDialogHandbook.initOverviewGui</c> and
/// <c>initDetailGui</c> (called by <see cref="HandbookDialogPatch"/> for the exact type <see cref="GuiDialogSurvivalHandbook"/>).
/// Both composers keep vanilla's names (<c>handbook-overview</c>, <c>handbook-detail</c>) and are written to the dialog's protected
/// <c>overviewGui</c> / <c>detailViewGui</c> fields (vanilla's <c>OnRenderGUI</c> swaps <c>SingleComposer</c> between them every
/// frame). Every key vanilla reads back keeps a compatible element: <c>backButton</c> = <see cref="UixTextButton"/> (a
/// <see cref="GuiElementTextButton"/>, its Enabled is set every frame), <c>searchField</c> = the <see cref="UixTextEditor"/> of a
/// <see cref="UixSearchInput"/>, <c>stacklist</c> = <see cref="UixFlatList"/>, <c>scrollbar</c> = <see cref="UixScrollbar"/>, and the
/// detail page's own elements (<c>richtext</c> …) come from the page's <c>ComposePage</c> through vanilla's compose-page handler, so
/// pages added by mods (<c>OnInitCustomPages</c>) render as in vanilla inside the themed frame. Layout: <see cref="UixHandbookLayout"/>.
/// </summary>
internal static class UixHandbookDialog
{
    public const string OverviewComposerKey = "handbook-overview";
    public const string DetailComposerKey = "handbook-detail";

    // Vanilla element keys.
    public const string TabsKey = "verticalTabs";
    public const string SearchKey = "searchField";
    public const string ListKey = "stacklist";
    public const string ScrollbarKey = "scrollbar";
    public const string PauseKey = "pausegame";
    public const string BackKey = "backButton";
    public const string RichtextKey = "richtext";

    // BetterUIX-only keys.
    public const string SearchChromeKey = "betteruix-search";
    public const string ResultCountKey = "betteruix-resultcount";
    public const string ListWellKey = "betteruix-listwell";
    public const string PageWellKey = "betteruix-pagewell";
    public const string CloseHandbookKey = "betteruix-closehandbook";
    public const string DetailBackKey = "betteruix-back";
    public const string OverviewKey = "betteruix-overview";
    public const string CloseKey = "betteruix-close";

    private static readonly Type H = typeof(GuiDialogHandbook);

    public static readonly MethodInfo? OverviewMethod = AccessTools.DeclaredMethod(H, "initOverviewGui", Type.EmptyTypes);
    public static readonly MethodInfo? DetailMethod = AccessTools.DeclaredMethod(H, "initDetailGui", Type.EmptyTypes);

    private static readonly FieldInfo? OverviewField = AccessTools.Field(H, "overviewGui");
    private static readonly FieldInfo? DetailField = AccessTools.Field(H, "detailViewGui");
    private static readonly FieldInfo? TabsField = AccessTools.Field(H, "tabs");
    private static readonly FieldInfo? ListHeightField = AccessTools.Field(H, "listHeight");
    private static readonly FieldInfo? HistoryField = AccessTools.Field(H, "browseHistory");
    private static readonly FieldInfo? SearchTextField = AccessTools.Field(H, "currentSearchText");
    private static readonly FieldInfo? ShownPagesField = AccessTools.Field(H, "shownHandbookPages");
    private static readonly FieldInfo? ComposePageField = AccessTools.Field(H, "composePageHandler");
    private static readonly MethodInfo? GenTabsMethod = AccessTools.Method(H, "genTabs", new[] { typeof(int).MakeByRefType() });
    private static readonly MethodInfo? TabClickedMethod = AccessTools.Method(H, "OnTabClicked", new[] { typeof(int), typeof(GuiTab) });
    private static readonly MethodInfo? DetailTabClickedMethod = AccessTools.Method(H, "OnDetailViewTabClicked", new[] { typeof(int), typeof(GuiTab) });
    private static readonly MethodInfo? TogglePauseMethod = AccessTools.Method(H, "onTogglePause", new[] { typeof(bool) });
    private static readonly MethodInfo? BackMethod = AccessTools.Method(H, "OnButtonBack", Type.EmptyTypes);
    private static readonly MethodInfo? CloseMethod = AccessTools.Method(H, "OnButtonClose", Type.EmptyTypes);
    private static readonly MethodInfo? OverviewButtonMethod = AccessTools.Method(H, "OnButtonOverview", Type.EmptyTypes);
    private static readonly MethodInfo? SearchChangedMethod = AccessTools.Method(H, "FilterItemsBySearchText", new[] { typeof(string) });
    private static readonly MethodInfo? ListClickMethod = AccessTools.Method(H, "onLeftClickListElement", new[] { typeof(int) });
    private static readonly MethodInfo? OverviewScrollMethod = AccessTools.Method(H, "OnNewScrollbarvalueOverviewPage", new[] { typeof(float) });
    private static readonly MethodInfo? DetailScrollMethod = AccessTools.Method(H, "OnNewScrollbarvalueDetailPage", new[] { typeof(float) });

    /// <summary>The first vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("GuiDialogHandbook.initOverviewGui", OverviewMethod), ("GuiDialogHandbook.initDetailGui", DetailMethod),
            ("GuiDialogHandbook.overviewGui", OverviewField), ("GuiDialogHandbook.detailViewGui", DetailField),
            ("GuiDialogHandbook.tabs", TabsField), ("GuiDialogHandbook.listHeight", ListHeightField),
            ("GuiDialogHandbook.browseHistory", HistoryField), ("GuiDialogHandbook.currentSearchText", SearchTextField),
            ("GuiDialogHandbook.shownHandbookPages", ShownPagesField), ("GuiDialogHandbook.composePageHandler", ComposePageField),
            ("GuiDialogHandbook.genTabs", GenTabsMethod), ("GuiDialogHandbook.OnTabClicked", TabClickedMethod),
            ("GuiDialogHandbook.OnDetailViewTabClicked", DetailTabClickedMethod), ("GuiDialogHandbook.onTogglePause", TogglePauseMethod),
            ("GuiDialogHandbook.OnButtonBack", BackMethod), ("GuiDialogHandbook.OnButtonClose", CloseMethod),
            ("GuiDialogHandbook.OnButtonOverview", OverviewButtonMethod), ("GuiDialogHandbook.FilterItemsBySearchText", SearchChangedMethod),
            ("GuiDialogHandbook.onLeftClickListElement", ListClickMethod),
            ("GuiDialogHandbook.OnNewScrollbarvalueOverviewPage", OverviewScrollMethod),
            ("GuiDialogHandbook.OnNewScrollbarvalueDetailPage", DetailScrollMethod),
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    // ---------- the dialog ----------

    /// <summary>Replaces <c>initOverviewGui</c>: builds <c>handbook-overview</c> with the same side effects on the dialog's state.</summary>
    public static void ComposeOverview(GuiDialogHandbook dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixHandbookGeometry g = Geometry(dialog, theme);
        GuiTab[] tabs = GenTabs(dialog, out int curTab);
        TabsField!.SetValue(dialog, tabs);
        var shown = (List<IFlatListItem>)(ShownPagesField!.GetValue(dialog) ?? throw new InvalidOperationException("The handbook has no page list."));
        string searchText = SearchTextField!.GetValue(dialog) as string ?? "";

        GuiComposer composer = UixMachineDialogs.BeginShell(capi, OverviewComposerKey, Placement(), g.Width, g.Height, dialog.DialogTitle,
            () => dialog.TryClose(), log);
        OverviewField!.SetValue(dialog, composer);
        HandbookFrameContent frame = Frame(dialog, capi, tabs, curTab, detail: false);
        AddFrame(composer, g, HandbookOrigin.Dialog, frame, theme);
        UixSearchInput search = AddOverviewContent(composer, capi, g, HandbookOrigin.Dialog, searchText,
            Bind<Action<string>>(dialog, SearchChangedMethod!), shown, Bind<Action<int>>(dialog, ListClickMethod!),
            Bind<Action<float>>(dialog, OverviewScrollMethod!), Bind<ActionConsumable>(dialog, CloseMethod!), theme, frame.OnBack);
        composer.Compose();

        GuiElementFlatList list = composer.GetFlatList(ListKey);
        composer.GetScrollbar(ScrollbarKey).SetHeights(g.List.Height, (float)list.insideBounds.fixedHeight);
        if (tabs.Length != 0)
        {
            dialog.currentCatgoryCode = (tabs[curTab] as HandbookTab)?.CategoryCode;
        }
        composer.FocusElement(search.Editor.TabIndex);
    }

    /// <summary>
    /// Replaces <c>initDetailGui</c>: builds <c>handbook-detail</c> around the page of the top browse-history entry. The page is
    /// composed by vanilla's compose-page handler into our composer; its last added element (vanilla reads
    /// <c>LastAddedElement</c> right after the handler: nothing is added in between) sizes the scrollbar.
    /// </summary>
    public static void ComposeDetail(GuiDialogHandbook dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixHandbookGeometry g = Geometry(dialog, theme);
        var history = (Stack<BrowseHistoryElement>)(HistoryField!.GetValue(dialog) ?? throw new InvalidOperationException("The handbook has no history."));
        BrowseHistoryElement entry = history.Peek();
        var composePage = (OnComposePageDelegate)(ComposePageField!.GetValue(dialog)
            ?? throw new InvalidOperationException("The handbook has no compose-page handler."));
        GuiTab[] tabs = GenTabs(dialog, out int curTab);

        capi.World.FrameProfiler.Mark("handbook-opendetailpage-1");
        (DetailField!.GetValue(dialog) as GuiComposer)?.Dispose();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, DetailComposerKey, Placement(), g.Width, g.Height, dialog.DialogTitle,
            () => dialog.TryClose(), log);
        DetailField.SetValue(dialog, composer);
        HandbookFrameContent frame = Frame(dialog, capi, tabs, curTab, detail: true);
        AddFrame(composer, g, HandbookOrigin.Dialog, frame, theme);
        composer.AddUixPanel(HandbookOrigin.Dialog.Bounds(g.PageWell), key: PageWellKey);

        ElementBounds textBounds = HandbookOrigin.Dialog.Bounds(g.Page);
        composer.BeginClip(textBounds.ForkBoundingParent());
        capi.World.FrameProfiler.Mark("handbook-opendetailpage-2");
        composePage(entry.Page, composer, textBounds, dialog.OpenDetailPageFor);
        GuiElement page = composer.LastAddedElement;
        capi.World.FrameProfiler.Mark("handbook-opendetailpage-3");
        composer.EndClip();
        AddDetailContent(composer, g, HandbookOrigin.Dialog, Bind<Action<float>>(dialog, DetailScrollMethod!),
            Bind<ActionConsumable>(dialog, OverviewButtonMethod!), Bind<ActionConsumable>(dialog, CloseMethod!), frame.OnBack);
        composer.Compose();
        capi.World.FrameProfiler.Mark("handbook-opendetailpage-compose");

        float pageHeight = (float)page.Bounds.fixedHeight;
        string? searchText = SearchTextField!.GetValue(dialog) as string;
        float pos = UixHandbookLayout.InitialPageScroll(entry.PosY, pageHeight, g.Page.Height, () => entry.Page.GetSearchTextPosRel(searchText));
        GuiElementScrollbar scrollbar = composer.GetScrollbar(ScrollbarKey);
        scrollbar.SetHeights(g.Page.Height, pageHeight);
        scrollbar.CurrentYPosition = pos;
        Bind<Action<float>>(dialog, DetailScrollMethod!)(pos);
        capi.World.FrameProfiler.Mark("handbook-opendetailpage-scrollbars");
    }

    /// <summary>
    /// Recomposes an open handbook after a theme change: the overview (search text and filter kept), the detail page when it is
    /// the one shown (scroll position kept: vanilla remembers it in the history entry), and drops the shown pages' cached list
    /// textures (they bake the bridged text colour), like vanilla's GUI-scale watcher.
    /// </summary>
    public static void Recompose(GuiDialogHandbook dialog)
    {
        OverviewMethod!.Invoke(dialog, null);
        dialog.FilterItems();
        var history = HistoryField!.GetValue(dialog) as Stack<BrowseHistoryElement>;
        if (history is { Count: > 0 } && history.Peek().SearchText is null && history.Peek().Page is not null)
        {
            DetailMethod!.Invoke(dialog, null);
        }
        if (ShownPagesField!.GetValue(dialog) is List<IFlatListItem> shown)
        {
            foreach (IFlatListItem page in shown)
            {
                page.Dispose();
            }
        }
    }

    /// <summary>Vanilla's placement: horizontally centred, 70 below the top of the screen.</summary>
    private static ElementBounds Placement()
        => ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.None).WithAlignment(EnumDialogArea.CenterFixed).WithFixedPosition(0.0, 70.0);

    private static UixHandbookGeometry Geometry(GuiDialogHandbook dialog, UixTheme theme)
    {
        double listHeight = ListHeightField!.GetValue(dialog) is double h ? h : UixHandbookLayout.DefaultListHeight;
        return UixHandbookLayout.Compute(ControlHeight(theme), (float)listHeight);
    }

    public static float ControlHeight(UixTheme theme) => UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;

    private static GuiTab[] GenTabs(GuiDialogHandbook dialog, out int curTab)
    {
        object?[] args = { 0 };
        var tabs = (GuiTab[]?)GenTabsMethod!.Invoke(dialog, args) ?? Array.Empty<GuiTab>();
        curTab = args[0] is int i ? i : 0;
        return tabs;
    }

    /// <summary>The nav items of vanilla's tabs: name, and the tab's <c>PaddingTop</c> as a group gap.</summary>
    public static UixTabItem[] TabItems(IReadOnlyList<GuiTab> tabs)
        => tabs.Select(t => new UixTabItem(t.Name ?? "", GapBefore: (float)t.PaddingTop)).ToArray();

    private static HandbookFrameContent Frame(GuiDialogHandbook dialog, ICoreClientAPI capi, GuiTab[] tabs, int curTab, bool detail)
    {
        Action<int, GuiTab> tabClicked = Bind<Action<int, GuiTab>>(dialog, detail ? DetailTabClickedMethod! : TabClickedMethod!);
        Action<int> onTab = index =>
        {
            if (index < 0 || index >= tabs.Length)
            {
                return;
            }
            tabClicked(index, tabs[index]);
            if (detail && OverviewField!.GetValue(dialog) is GuiComposer overview && overview.GetElement(TabsKey) is UixNavList nav)
            {
                // Vanilla leaves the overview's tabs on the old category after a tab click on the detail page.
                nav.SelectedIndex = index;
            }
        };
        bool showPause = capi.IsSinglePlayer && !capi.OpenedToLan;
        ActionConsumable back = Bind<ActionConsumable>(dialog, BackMethod!);
        return new HandbookFrameContent(TabItems(tabs), curTab, onTab, showPause, !capi.Settings.Bool["noHandbookPause"],
            Bind<Action<bool>>(dialog, TogglePauseMethod!), back);
    }

    // ---------- content builders (shared with the showcase) ----------

    /// <summary>The frame both pages share: category nav (when there are tabs), Pause game switch and Back.</summary>
    internal static void AddFrame(GuiComposer composer, UixHandbookGeometry g, HandbookOrigin o, HandbookFrameContent content, UixTheme theme)
    {
        if (content.Tabs.Count != 0)
        {
            float groups = content.Tabs.Sum(t => float.IsFinite(t.GapBefore) && t.GapBefore > 0f ? t.GapBefore : 0f);
            float tabHeight = UixHandbookLayout.NavTabHeight(content.Tabs.Count, groups, g.Nav.Height,
                UixNavigationStyles.TabHeight(UixTabsVariant.Vertical, theme), UixNavigationStyles.TabGap(UixTabsVariant.Vertical, theme));
            var nav = new UixNavList(composer.Api, o.Bounds(g.Nav with { Height = 0f }), content.Tabs,
                Math.Clamp(content.SelectedTab, 0, content.Tabs.Count - 1), content.OnTab)
            {
                TabHeightOverride = tabHeight,
            };
            composer.AddInteractiveElement(nav, o.Key(TabsKey));
        }
        if (content.ShowPause)
        {
            composer.AddUixSwitch(Lang.Get("Pause game"), content.PauseOn, content.OnPause, o.Bounds(g.Pause), key: o.Key(PauseKey));
        }
    }

    /// <summary>
    /// The overview page: search field (its editor under <c>searchField</c>), result count, list well, the themed flat list
    /// (<c>stacklist</c>, clipped in the dialog), its scrollbar, Back (<c>backButton</c>) and Close Handbook. Returns the search field.
    /// </summary>
    internal static UixSearchInput AddOverviewContent(GuiComposer composer, ICoreClientAPI capi, UixHandbookGeometry g, HandbookOrigin o,
        string searchText, Action<string> onSearch, List<IFlatListItem> pages, Action<int> onClickPage, Action<float> onScroll,
        ActionConsumable onClose, UixTheme theme, ActionConsumable? onBack = null)
    {
        var search = new UixSearchInput(capi, o.Bounds(g.Search), searchText, Lang.Get("Search..."), onSearch);
        composer.AddInteractiveElement(search.Editor, o.Key(SearchKey));
        composer.AddInteractiveElement(search, o.Key(SearchChromeKey));

        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        UixRect countRect = g.ResultCount with { Y = g.ResultCount.Y + MathF.Floor((g.ResultCount.Height - line) * 0.5f), Height = line };
        composer.AddUixLabel("", o.Bounds(countRect), UixTextSize.Sm, null, UixLabelTone.Muted, key: o.Key(ResultCountKey));
        UixLabel count = composer.GetUixLabel(o.Key(ResultCountKey));

        composer.AddUixPanel(o.Bounds(g.ListWell), key: o.Key(ListWellKey));
        ElementBounds listBounds = o.Bounds(g.List);
        var list = new UixFlatList(capi, listBounds, onClickPage, pages)
        {
            VisibleCountChanged = n => count.Text = ResultCountText(n),
        };
        if (o.Clip)
        {
            composer.BeginClip(listBounds.ForkBoundingParent());
            composer.AddInteractiveElement(list, o.Key(ListKey));
            composer.EndClip();
        }
        else
        {
            composer.AddInteractiveElement(list, o.Key(ListKey));
        }
        composer.AddUixScrollbar(onScroll, o.Bounds(g.ListScrollbar), o.Key(ScrollbarKey));
        if (onBack is not null)
        {
            composer.AddUixTextButton(Lang.Get("general-back"), onBack, o.Bounds(g.Back), UixButtonVariant.Outline, key: o.Key(BackKey));
        }
        composer.AddUixTextButton(Lang.Get("Close Handbook"), onClose, o.Bounds(g.CloseHandbook), UixButtonVariant.Secondary,
            key: o.Key(CloseHandbookKey));
        return search;
    }

    /// <summary>The detail page around the composed page: scrollbar (<c>scrollbar</c>), Back, Overview and Close.</summary>
    internal static void AddDetailContent(GuiComposer composer, UixHandbookGeometry g, HandbookOrigin o, Action<float> onScroll,
        ActionConsumable onOverview, ActionConsumable onClose, ActionConsumable? onBack = null)
    {
        composer.AddUixScrollbar(onScroll, o.Bounds(g.PageScrollbar), o.Key(ScrollbarKey));
        if (onBack is not null)
        {
            composer.AddUixTextButton(Lang.Get("general-back"), onBack, o.Bounds(g.Back), UixButtonVariant.Outline, key: o.Key(DetailBackKey));
        }
        composer.AddUixTextButton(Lang.Get("handbook-overview"), onOverview, o.Bounds(g.Overview), UixButtonVariant.Secondary, key: o.Key(OverviewKey));
        composer.AddUixTextButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Secondary, key: o.Key(CloseKey));
    }

    /// <summary>"n results" / "1 result" (BetterUIX lang keys, English fallback).</summary>
    public static string ResultCountText(int count)
        => count == 1
            ? UixSettingsPages.L("handbook-result", "1 result")
            : UixSettingsPages.L("handbook-results", "{0} results").Replace("{0}", count.ToString());

    private static T Bind<T>(object target, MethodInfo method) where T : Delegate => UixMachineDialogs.Bind<T>(target, method);
}
