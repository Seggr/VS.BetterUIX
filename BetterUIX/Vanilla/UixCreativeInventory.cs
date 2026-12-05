using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla;

/// <summary>Where the creative inventory content builder places its elements: the dialog itself, or a showcase preview frame.</summary>
/// <param name="X">Offset of the frame's top-left corner.</param>
/// <param name="Y">Offset of the frame's top-left corner.</param>
/// <param name="Suffix">Appended to every element key (showcase previews share one composer).</param>
/// <param name="Clip">Whether the grid gets its clip and the nav may scroll (the dialog); the showcase is a scroll view itself (no
/// nested clips / scroll views) and shows only the rows that fit.</param>
internal readonly record struct CreativeOrigin(double X, double Y, string Suffix, bool Clip)
{
    public static CreativeOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => ElementBounds.Fixed(X + rect.X, Y + rect.Y, rect.Width, rect.Height);

    public string Key(string key) => key + Suffix;
}

/// <summary>The values and callbacks the creative inventory content needs (the dialog's handlers, or the showcase's reporters).</summary>
internal sealed record CreativeContent(
    IReadOnlyList<UixTabItem> Tabs,
    int SelectedTab,
    Action<int> OnTab,
    string SearchText,
    Action<string> OnSearch,
    IInventory Inventory,
    Action<object> Send,
    Action<float> OnScroll,
    string ResultText = "");

/// <summary>What <see cref="UixCreativeInventory.AddContent"/> created (for the caller's wiring after compose).</summary>
internal sealed record CreativeParts(UixSearchInput Search, ElementBounds ClipBounds, UixScrollView? NavScroll, UixCreativeNavGeometry Nav,
    float[] TabOffsets);

/// <summary>
/// Composes the BetterUIX creative inventory (batch 7a, tier C, <see cref="UixVanillaUiConfig.ReplaceCreativeInventory"/>) in place of
/// vanilla's private <c>GuiDialogInventory.ComposeCreativeInvDialog</c> (called by <see cref="CreativeInventoryPatch"/>; vanilla runs it
/// on EVERY open, on a game mode change and on the first player data). Same composer key (<c>inventory-creative</c>, saved positions
/// and the saved window size), stored in vanilla's private <c>creativeInvDialog</c> (vanilla's <c>ComposeGui</c> then installs it as
/// <c>Composers["maininventory"]</c>, <c>PrefersUngrabbedMouse</c> compares against it). Vanilla keys and types kept: <c>slotgrid</c>
/// (<see cref="UixItemSlotGrid"/>, a <see cref="GuiElementItemSlotGrid"/>), <c>scrollbar</c> (<see cref="UixScrollbar"/>),
/// <c>searchbox</c> (the <see cref="UixTextEditor"/> of a <see cref="UixSearchInput"/>, a <see cref="GuiElementTextInput"/>: Ctrl+F focuses
/// it, <c>CaptureAllInputs</c> / the toggle key read its focus, closing clears it), <c>searchResults</c> (a themed
/// <see cref="GuiElementDynamicText"/>). The category tabs (vanilla <c>verticalTabs</c> / <c>verticalTabsR</c>, only read inside
/// vanilla's compose) become one <see cref="UixNavList"/> INSIDE the window (key <c>betteruix-tabs</c>), shrinking / scrolling when mods
/// add many tabs. Private fields written like vanilla: <c>creativeClippingBounds</c> (vanilla's <c>OnMouseDown</c> deletes the held
/// stack on a click inside it that no slot took), <c>cols</c> (the resizable window's columns), <c>currentTabIndex</c> (tab clicks).
/// Search, tab clicks and scrolling use our own handlers (vanilla's scroll handler puts the grid 7 px low). Geometry:
/// <see cref="UixCreativeInventoryLayout"/>; resizing: <see cref="SlotGridResizer"/> with <see cref="UixCreativeInventoryResizeLayout"/>.
/// </summary>
internal static class UixCreativeInventory
{
    public const string ComposerKey = "inventory-creative";
    public const string MainInventoryKey = "maininventory";

    // Vanilla element keys.
    public const string SlotGridKey = "slotgrid";
    public const string ScrollbarKey = "scrollbar";
    public const string SearchKey = "searchbox";
    public const string ResultsKey = "searchResults";

    // BetterUIX-only keys.
    public const string TabsKey = "betteruix-tabs";
    public const string NavScrollKey = "betteruix-tabs-scroll";
    public const string SearchChromeKey = "betteruix-search";
    public const string InsetKey = "betteruix-inset";

    private const string ComposeMethodName = "ComposeCreativeInvDialog";

    private static readonly Type D = typeof(GuiDialogInventory);

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(D, ComposeMethodName, Type.EmptyTypes);

    /// <summary>Vanilla's search handler (foreign-patch check only).</summary>
    public static readonly MethodInfo? TextChangedMethod = AccessTools.DeclaredMethod(D, "OnTextChanged", new[] { typeof(string) });

    /// <summary>Vanilla's tab handler (foreign-patch check only).</summary>
    public static readonly MethodInfo? TabClickedMethod = AccessTools.DeclaredMethod(D, "OnTabClicked", new[] { typeof(int), typeof(GuiTab) });

    private static readonly FieldInfo? InventoryField = AccessTools.Field(D, "creativeInv");
    private static readonly FieldInfo? ComposerField = AccessTools.Field(D, "creativeInvDialog");
    private static readonly FieldInfo? ClipField = AccessTools.Field(D, "creativeClippingBounds");
    private static readonly FieldInfo? CurrentTabField = AccessTools.Field(D, "currentTabIndex");
    private static readonly FieldInfo? ColsField = AccessTools.Field(D, "cols");
    private static readonly MethodInfo? SendMethod = AccessTools.Method(D, "SendInvPacket", new[] { typeof(object) });
    private static readonly FieldInfo? DeleteOnRefocusField = AccessTools.Field(typeof(GuiElementTextInput), "DeleteOnRefocusBackSpace");

    /// <summary>config/creativetabs.json, read once per session (vanilla reads it on every compose).</summary>
    private static CreativeTabsConfig? tabsConfig;

    /// <summary>The first vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("GuiDialogInventory.ComposeCreativeInvDialog", TargetMethod), ("GuiDialogInventory.OnTextChanged", TextChangedMethod),
            ("GuiDialogInventory.OnTabClicked", TabClickedMethod), ("GuiDialogInventory.creativeInv", InventoryField),
            ("GuiDialogInventory.creativeInvDialog", ComposerField), ("GuiDialogInventory.creativeClippingBounds", ClipField),
            ("GuiDialogInventory.currentTabIndex", CurrentTabField), ("GuiDialogInventory.cols", ColsField),
            ("GuiDialogInventory.SendInvPacket", SendMethod),
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    /// <summary>Whether the dialog has a creative inventory (vanilla logs and skips the compose otherwise: let it).</summary>
    public static bool HasInventory(GuiDialogInventory dialog) => InventoryField?.GetValue(dialog) is not null;

    /// <summary>The dialog's creative composer (ours or vanilla's), or null.</summary>
    public static GuiComposer? Composer(GuiDialogInventory dialog) => ComposerField?.GetValue(dialog) as GuiComposer;

    /// <summary>Forgets the session caches (host disposal).</summary>
    public static void Reset() => tabsConfig = null;

    // ---------- the dialog ----------

    /// <summary>Replaces <c>ComposeCreativeInvDialog</c>: builds <c>inventory-creative</c> with vanilla's side effects on the dialog's state.</summary>
    public static void Compose(GuiDialogInventory dialog, ICoreClientAPI capi, CreativeInventoryState state, Action<Exception> log)
    {
        var inventory = InventoryField!.GetValue(dialog) as InventoryPlayerCreative
            ?? throw new InvalidOperationException("The creative inventory is not a vanilla InventoryPlayerCreative.");
        UixTheme theme = UixMachineDialogs.Theme();
        float controlHeight = UixHandbookDialog.ControlHeight(theme);
        int currentTab = CurrentTabField!.GetValue(dialog) is int t ? t : 0;
        GuiTab[] tabs = Tabs(capi, inventory, currentTab, out int selected);
        UixTabItem[] items = TabItems(tabs);
        string navKey = string.Join('|', items.Select(i => i.Label)) + "|" + RuntimeEnv.GUIScale + "|"
            + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(theme);
        if (state.NavWidthKey != navKey)
        {
            state.NavWidth = NavWidth(items, theme);
            state.NavWidthKey = navKey;
        }
        float navWidth = state.NavWidth;

        var resizeLayout = new UixCreativeInventoryResizeLayout(navWidth, controlHeight);
        if (state.Resizer is null)
        {
            state.Resizer = new SlotGridResizer(capi, ComposerKey, resizeLayout, UixCreativeInventoryLayout.DefaultSize,
                // Runs as a queued main-thread task already (outside the composer's mouse loop).
                _ => Recompose(dialog, state, keepCorner: true));
        }
        else
        {
            state.Resizer.Layout = resizeLayout;
        }
        SlotGridResizer resizer = state.Resizer;
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(resizer.FittedSize, navWidth, controlHeight);

        // The previous composer (ours or vanilla's) is replaced below: read what we carry over first. Vanilla clears the search when
        // the window closes, so a normal open starts empty; theme / size recomposes keep the text and (KeepScroll) both scroll offsets.
        GuiComposer? previous = ComposerField!.GetValue(dialog) as GuiComposer;
        string searchText = (previous?.GetElement(SearchKey) as GuiElementTextInput)?.GetText() ?? "";
        bool keep = state.KeepScroll;
        state.KeepScroll = false;
        float scroll = keep ? SlotGridWindow.ScrollOf(previous, ScrollbarKey) : 0f;
        float? navScroll = keep && previous?.GetElement(NavScrollKey) is UixScrollView oldNav ? oldNav.TargetOffset : null;
        previous?.Dispose();

        // Vanilla selects the tab after composing; the grid reads the current tab's slots while composing, so select it first.
        inventory.SetTab(currentTab);
        Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!);
        GuiComposer composer = UixMachineDialogs.CreateShellComposer(capi, ComposerKey, Placement(), g.Width, g.Height);
        composer.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 4f, key: UixMachineDialogs.SurfaceKey);
        // The grip goes before the title bar and the content: presses on the edges / corner reach it first.
        composer.AddInteractiveElement(new UixResizeGrip(capi, resizer, composer, ElementBounds.Fixed(0, 0, g.Width, g.Height)), SlotGridWindow.GripKey);
        var titleBar = new UixThemedDialogTitleBar(capi, Lang.Get("Creative Inventory"), composer, () => dialog.TryClose(), null,
            UixMachineDialogs.TitleBarBounds(), log);
        composer.AddInteractiveElement(titleBar, UixMachineDialogs.TitleBarKey);

        var content = new CreativeContent(items, selected,
            index => OnTab(dialog, inventory, tabs, index),
            searchText,
            text => Filter(dialog, inventory, text),
            inventory, send,
            value => ApplyScroll(dialog, value));
        CreativeParts parts = AddContent(composer, capi, g, CreativeOrigin.Dialog, content, theme);
        composer.Compose();
        // Vanilla: Backspace after refocusing the search clears it (internal field; optional).
        DeleteOnRefocusField?.SetValue(parts.Search.TextEditor, true);

        ComposerField.SetValue(dialog, composer);
        ClipField!.SetValue(dialog, parts.ClipBounds);
        ColsField!.SetValue(dialog, g.Columns);
        composer.UnfocusOwnElements();
        resizer.AfterCompose(composer, titleBar);

        // Vanilla's update(): filter with the current text (sizes the grid, scrollbar and result count), then restore the offsets.
        Filter(dialog, inventory, searchText);
        RestoreScroll(composer, g, scroll);
        if (parts.NavScroll is { } view)
        {
            view.ScrollTo(navScroll ?? UixCreativeInventoryLayout.NavScrollFor(parts.TabOffsets, selected, parts.Nav.TabHeight, g.Nav.Height,
                parts.Nav.ContentHeight), animate: false);
        }
    }

    /// <summary>
    /// Recomposes the creative window while it shows (theme or size change), keeping search text, grid and nav scroll: runs vanilla's
    /// compose method (our prefix, or vanilla after a failure) and re-installs the new composer as <c>Composers["maininventory"]</c> when
    /// the old one was installed there.
    /// </summary>
    public static void Recompose(GuiDialogInventory dialog, CreativeInventoryState state, bool keepCorner)
    {
        if (TargetMethod is null || ComposerField?.GetValue(dialog) is not GuiComposer current || !dialog.IsOpened())
        {
            return;
        }
        bool shown = ReferenceEquals(dialog.Composers[MainInventoryKey], current);
        if (!shown)
        {
            return;
        }
        if (keepCorner)
        {
            state.Resizer?.CaptureCorner(current);
        }
        state.KeepScroll = true;
        try
        {
            TargetMethod.Invoke(dialog, null);
        }
        finally
        {
            state.KeepScroll = false;
        }
        if (ComposerField.GetValue(dialog) is GuiComposer rebuilt && !ReferenceEquals(rebuilt, current))
        {
            dialog.Composers[MainInventoryKey] = rebuilt;
        }
    }

    /// <summary>Vanilla's placement: centred, 100 above the bottom of the screen.</summary>
    private static ElementBounds Placement() => UixMachineDialogs.Placement(EnumDialogArea.CenterBottom, 0, -100);

    /// <summary>
    /// The tabs in vanilla's order (config/creativetabs.json <c>ListOrder</c>, see <see cref="UixCreativeInventoryLayout.TabOrder"/>) with
    /// vanilla's names (<c>tabname-{code}</c>), data (the tab index) and group spacing (<c>PaddingTop</c>); <paramref name="selected"/> is
    /// the position of the tab whose index is <paramref name="currentTabIndex"/> (0 when none matches, like vanilla).
    /// </summary>
    private static GuiTab[] Tabs(ICoreClientAPI capi, InventoryPlayerCreative inventory, int currentTabIndex, out int selected)
    {
        CreativeTabsConfig config = TabsConfig(capi);
        CreativeTab[] tabs = inventory.CreativeTabs.Tabs.ToArray();
        TabConfig?[] configs = tabs.Select(tab => config.TabConfigs?.FirstOrDefault(c => c?.Code == tab.Code)).ToArray();
        int[] order = UixCreativeInventoryLayout.TabOrder(configs.Select(c => c?.ListOrder ?? 1.0).ToArray());
        var result = new GuiTab[order.Length];
        selected = 0;
        for (int i = 0; i < order.Length; i++)
        {
            CreativeTab tab = tabs[order[i]];
            if (tab.Index == currentTabIndex)
            {
                selected = i;
            }
            result[i] = new GuiTab { DataInt = tab.Index, Name = Lang.Get("tabname-" + tab.Code), PaddingTop = configs[order[i]]?.PaddingTop ?? 0 };
        }
        return result;
    }

    private static CreativeTabsConfig TabsConfig(ICoreClientAPI capi)
    {
        if (tabsConfig is null)
        {
            try
            {
                tabsConfig = capi.Assets.Get<CreativeTabsConfig>(new AssetLocation("config/creativetabs.json"));
            }
            catch (Exception ex)
            {
                // Vanilla would throw here too; without the file every tab gets list order 1 and no group gap.
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: config/creativetabs.json could not be read: {1}", CreativeInventoryPatch.Name, ex.Message);
            }
            tabsConfig ??= new CreativeTabsConfig { TabConfigs = Array.Empty<TabConfig>() };
        }
        return tabsConfig;
    }

    /// <summary>The nav items of the tabs: name, and the tab's <c>PaddingTop</c> as a group gap.</summary>
    public static UixTabItem[] TabItems(IReadOnlyList<GuiTab> tabs)
        => tabs.Select(t => new UixTabItem(t.Name ?? "", GapBefore: (float)t.PaddingTop)).ToArray();

    /// <summary>The nav width that fits the widest tab label in the nav's font (<see cref="UixCreativeInventoryLayout.NavWidthFor"/>).</summary>
    public static float NavWidth(IReadOnlyList<UixTabItem> items, UixTheme theme)
    {
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);
        float scale = RuntimeEnv.GUIScale > 0f ? RuntimeEnv.GUIScale : 1f;
        float widest = 0f;
        foreach (UixTabItem item in items)
        {
            widest = Math.Max(widest, (float)(UixTextTexture.Measure(item.Label, font).Width / scale));
        }
        return UixCreativeInventoryLayout.NavWidthFor(widest, UixNavigationStyles.TabPaddingX(theme), UixNavigationStyles.VerticalListPaddingRight(theme));
    }

    /// <summary>A nav tab click: vanilla's <c>OnTabClicked</c> (current tab, available slots) followed by vanilla's <c>update()</c> (filter).</summary>
    private static void OnTab(GuiDialogInventory dialog, InventoryPlayerCreative inventory, GuiTab[] tabs, int index)
    {
        if (index < 0 || index >= tabs.Length || Composer(dialog)?.GetElement(SlotGridKey) is not GuiElementItemSlotGrid grid)
        {
            return;
        }
        GuiTab tab = tabs[index];
        CurrentTabField!.SetValue(dialog, tab.DataInt);
        inventory.SetTab(tab.DataInt);
        grid.DetermineAvailableSlots();
        string text = (Composer(dialog)?.GetElement(SearchKey) as GuiElementTextInput)?.GetText() ?? "";
        Filter(dialog, inventory, text);
    }

    /// <summary>
    /// Vanilla's <c>OnTextChanged</c>: filters the grid by the search text (the current tab's search cache), sizes the grid (its hit area)
    /// to the rendered rows, resets the scrollbar to the new content and the top, and updates the result count.
    /// </summary>
    private static void Filter(GuiDialogInventory dialog, InventoryPlayerCreative inventory, string text)
    {
        GuiComposer? composer = Composer(dialog);
        if (composer?.GetElement(SlotGridKey) is not GuiElementItemSlotGrid grid)
        {
            return;
        }
        CreativeTab tab = inventory.CurrentTab;
        grid.FilterItemsBySearchText(text ?? "", tab?.SearchCache, tab?.SearchCacheNames);
        int count = grid.renderedSlots.Count;
        UixGridSize size = SizeOf(dialog);
        UixSlotGridLayout layout = UixCreativeInventoryLayout.ScrollLayout(count, size);
        grid.Bounds.fixedHeight = Math.Max(1, layout.Rows) * UixSlotGridLayout.Pitch;
        grid.Bounds.fixedY = 0;
        grid.Bounds.CalcWorldBounds();
        if (composer.GetElement(ScrollbarKey) is GuiElementScrollbar scrollbar)
        {
            float visible = (float)(size.VisibleRows * UixSlotGridLayout.Pitch);
            scrollbar.SetHeights(visible, layout.IsScrollable ? (float)(layout.ContentHeight + UixSlotGridLayout.SlotPadding) : visible);
            scrollbar.CurrentYPosition = 0f;
        }
        composer.GetDynamicText(ResultsKey)?.SetNewText(Lang.Get("creative-searchresults", count));
    }

    /// <summary>Scrolls the grid inside its clip: starts at the clip top, the last row ends inside the clip (vanilla starts 7 px low).</summary>
    private static void ApplyScroll(GuiDialogInventory dialog, float value)
    {
        if (Composer(dialog)?.GetElement(SlotGridKey) is not GuiElementItemSlotGrid grid)
        {
            return;
        }
        grid.Bounds.fixedY = -UixCreativeInventoryLayout.ScrollLayout(grid.renderedSlots.Count, SizeOf(dialog)).ClampScroll(value);
        grid.Bounds.CalcWorldBounds();
    }

    /// <summary>The composed grid size (columns from vanilla's <c>cols</c>, visible rows from the clip height).</summary>
    private static UixGridSize SizeOf(GuiDialogInventory dialog)
    {
        int cols = ColsField?.GetValue(dialog) is int c ? c : UixCreativeInventoryLayout.DefaultColumns;
        int rows = ClipField?.GetValue(dialog) is ElementBounds clip
            ? (int)Math.Round((clip.fixedHeight + UixSlotGridLayout.SlotPadding) / UixSlotGridLayout.Pitch)
            : UixCreativeInventoryLayout.DefaultVisibleRows;
        return UixCreativeInventoryLayout.Clamp(new UixGridSize(cols, rows));
    }

    private static void RestoreScroll(GuiComposer composer, UixCreativeInventoryGeometry g, float scroll)
    {
        if (scroll <= 0f || composer.GetElement(ScrollbarKey) is not GuiElementScrollbar scrollbar
            || composer.GetElement(SlotGridKey) is not GuiElementItemSlotGrid grid)
        {
            return;
        }
        float clamped = (float)UixCreativeInventoryLayout.ScrollLayout(grid.renderedSlots.Count, g.Size).ClampScroll(scroll);
        if (clamped > 0f)
        {
            scrollbar.CurrentYPosition = clamped;
            scrollbar.TriggerChanged();
        }
    }

    // ---------- content builder (shared with the showcase) ----------

    /// <summary>
    /// The window content inside the shell: the category nav (shrunk to fit; in the dialog it scrolls when it still does not fit), the
    /// search field (editor under <c>searchbox</c>), the result count (<c>searchResults</c>), the grid well, the grid's scrollbar
    /// (<c>scrollbar</c>) and the slot grid (<c>slotgrid</c>, clipped in the dialog). The scrollbar goes before the nav so the wheel
    /// anywhere but over the nav scrolls the grid (vanilla).
    /// </summary>
    internal static CreativeParts AddContent(GuiComposer composer, ICoreClientAPI capi, UixCreativeInventoryGeometry g, CreativeOrigin o,
        CreativeContent content, UixTheme theme)
    {
        // Search row.
        var search = new UixSearchInput(capi, o.Bounds(g.Search), content.SearchText, Lang.Get("Search..."), content.OnSearch);
        composer.AddInteractiveElement(search.Editor, o.Key(SearchKey));
        composer.AddInteractiveElement(search, o.Key(SearchChromeKey));
        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        UixRect countRect = g.ResultCount with { Y = g.ResultCount.Y + MathF.Floor((g.ResultCount.Height - line) * 0.5f), Height = line };
        composer.AddDynamicText(content.ResultText, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted)
            .WithOrientation(EnumTextOrientation.Right), o.Bounds(countRect), o.Key(ResultsKey));

        // Grid well, scrollbar, grid.
        composer.AddUixPanel(o.Bounds(g.Inset), key: o.Key(InsetKey));
        composer.AddUixScrollbar(content.OnScroll, o.Bounds(g.Scrollbar), o.Key(ScrollbarKey));
        ElementBounds clip = o.Bounds(g.Clip);
        var gridBounds = ElementBounds.Fixed(0, 0, g.Clip.Width, g.VisibleRows * UixSlotGridLayout.Pitch);
        if (o.Clip)
        {
            composer.BeginClip(clip);
            composer.AddUixItemSlotGrid(content.Inventory, content.Send, g.Columns, gridBounds, o.Key(SlotGridKey));
            composer.EndClip();
        }
        else
        {
            composer.AddUixItemSlotGrid(content.Inventory, content.Send, g.Columns, o.Bounds(g.Clip with { Height = g.VisibleRows * (float)UixSlotGridLayout.Pitch }),
                o.Key(SlotGridKey));
        }

        // Category nav.
        float themeHeight = UixNavigationStyles.TabHeight(UixTabsVariant.Vertical, theme);
        float gap = UixNavigationStyles.TabGap(UixTabsVariant.Vertical, theme);
        float groups = content.Tabs.Sum(t => float.IsFinite(t.GapBefore) && t.GapBefore > 0f ? t.GapBefore : 0f);
        UixCreativeNavGeometry nav = UixCreativeInventoryLayout.Nav(content.Tabs.Count, groups, g.Nav.Height, themeHeight, gap);
        float[] offsets = UixTabsLayout.Offsets(Enumerable.Repeat(nav.TabHeight, content.Tabs.Count).ToArray(), 0f, gap,
            content.Tabs.Select(t => t.GapBefore).ToArray());
        UixScrollView? view = null;
        if (content.Tabs.Count != 0)
        {
            int selected = Math.Clamp(content.SelectedTab, 0, content.Tabs.Count - 1);
            bool scrolls = nav.Scrolls && o.Clip;
            if (scrolls)
            {
                composer.BeginUixScroll(o.Bounds(g.Nav), nav.ContentHeight, o.Key(NavScrollKey));
                view = composer.GetUixScrollView(o.Key(NavScrollKey));
                var list = new UixNavList(capi, ElementBounds.Fixed(0, 0, g.Nav.Width - UixScrollView.Gutter, 0), content.Tabs, selected, content.OnTab)
                {
                    TabHeightOverride = nav.TabHeight,
                };
                composer.AddInteractiveElement(list, o.Key(TabsKey));
                composer.EndUixScroll();
            }
            else
            {
                var list = new UixNavList(capi, o.Bounds(g.Nav with { Height = 0f }), content.Tabs, selected, content.OnTab)
                {
                    TabHeightOverride = nav.TabHeight,
                };
                composer.AddInteractiveElement(list, o.Key(TabsKey));
            }
        }
        return new CreativeParts(search, clip, view, nav, offsets);
    }
}
