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
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX character window in place of vanilla's <c>GuiDialogCharacter.ComposeGuis</c> (called by
/// <see cref="CoreWindowPatch"/>): composer <c>"playercharacter"</c> (same key: saved position, and the environment / stats
/// panels of <c>CharacterExtraDialogs</c> place themselves from its bounds), the compact themed frame, a
/// <see cref="UixTabs"/> list built from the dialog's <c>Tabs</c> (a click runs vanilla's <c>OnTabClicked(DataInt)</c>, so
/// <c>TabClicked</c> listeners and <c>curTab</c> behave as in vanilla), vanilla's <c>"tabs"</c> key kept for mods as a
/// <see cref="UixHorizontalTabsBridge"/> (<c>GetHorizontalTabs("tabs")</c>, <c>SetValue</c>, <c>activeElement</c>, <c>tabs</c>; its
/// <c>SetValue(i, true)</c> takes the same queued <c>OnTabClicked</c> path) and the current tab's content:
/// <list type="bullet">
/// <item>the dialog's own <c>ComposeCharacterTab</c> handler → the themed character tab (gear / armour slot grids under the
/// vanilla keys, <see cref="UixItemSlotGrid"/>s; the entity preview well becomes vanilla's protected <c>insetSlotBounds</c>,
/// so vanilla keeps drawing and rotating the player model there);</item>
/// <item>any other handler (mod tabs, e.g. the traits tab), and the dialog's own <c>ComposeCharacterTab</c> while another mod patches it
/// (<see cref="UixVanillaUiConfig.HostForeignCharacterTab"/>, <see cref="CharacterTabHosting"/>) → called with our composer inside a child
/// area laid out like vanilla's padded area (<see cref="UixCharacterDialogGeometry.ModTabArea"/>: content at y 25, fixed width / height,
/// room for vanilla's small bleed past it), its legacy elements restyled by tiers A / B, its static elements drawn above the card
/// (<see cref="ComposerStaticLayer"/>), inside a scroll view over the content (<see cref="UixCharacterDialogLayout.Viewport"/>, key
/// <see cref="ScrollKey"/>): content taller than the window scrolls (wheel, thumb), content wider than it scrolls horizontally (shift + wheel,
/// bottom thumb), clipped, with no pointer outside the viewport or over its bars (<see cref="HostedInputGuard"/>); the scroll position (both
/// axes) is kept per tab for the session.</item>
/// </list>
/// The window has one size for every tab, so switching tabs never resizes it: the Character tab's (BetterUIX's own:
/// <see cref="UixCharacterDialogLayout.Compute"/>; a hosted Character tab: its measured size, <see cref="UixCharacterDialogLayout.ComputeForCharacterTab"/>,
/// at most the screen, with the environment card lined up with its frame).
/// Then vanilla's <c>ComposeExtraGuis</c> event is raised and <c>mainTabInnerSize</c> stored (<see cref="AfterCompose"/>); the
/// stats panel becomes the collapsible drawer of <see cref="UixCharacterStatsDrawer"/> (collapsed: its open tab is added here) and,
/// with <see cref="UixVanillaUiConfig.MergeEnvironmentPanel"/>, the environment panel becomes a strip under the content
/// (<see cref="UixCharacterEnvironment"/>; the window grows by it). Geometry: <see cref="UixCharacterDialogLayout"/> and
/// <see cref="UixCharacterEnvironmentLayout"/>.
/// </summary>
/// <summary>What the character window drew as the current tab's content (<see cref="UixCharacterWindow.ReportBypassedHooks"/>).</summary>
internal enum CharacterTabContent
{
    /// <summary>A tab handler called inside the tab area (mod tabs, a patched Character tab).</summary>
    Hosted,

    /// <summary>BetterUIX's native vanilla Character tab (the dialog's own <c>ComposeCharacterTab</c> skipped).</summary>
    Native,

    /// <summary>BetterUIX's native version of Overhaul lib legacy compat's Character tab (<see cref="CombatOverhaulCharacterTab"/>).</summary>
    CombatOverhaul,

    /// <summary>BetterUIX's native version of Overhaul lib legacy compat's Armor tab (<see cref="CombatOverhaulArmorTab"/>; their handler skipped).</summary>
    CombatOverhaulArmor,
}

internal static class UixCharacterWindow
{
    public const string ComposerKey = "playercharacter";
    /// <summary>The <see cref="UixTabs"/> strip that draws and handles the tabs.</summary>
    public const string TabsKey = "betteruix-tabs";

    /// <summary>Vanilla's tab key: the <see cref="UixHorizontalTabsBridge"/> (a <c>GuiElementHorizontalTabs</c>) for mods.</summary>
    public const string VanillaTabsKey = "tabs";
    public const string PreviewKey = "betteruix-preview";
    public const string LeftSlotsKey = "leftSlots";
    public const string RightSlotsKey = "rightSlots";
    public const string ArmorHeadKey = "armorSlotsHead";
    public const string ArmorBodyKey = "armorSlotsBody";
    public const string ArmorLegsKey = "armorSlotsLegs";

    /// <summary>The <see cref="UixScrollView"/> a hosted tab scrolls in.</summary>
    public const string ScrollKey = "betteruix-tab-scroll";

    private const string GuardBeginKey = "betteruix-tab-guard-begin";
    private const string GuardEndKey = "betteruix-tab-guard-end";

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "ComposeGuis", Type.EmptyTypes);

    public static readonly MethodInfo? CharacterTabMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "ComposeCharacterTab", new[] { typeof(GuiComposer) });

    private static readonly MethodInfo? RegisterArmorIconsMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "RegisterArmorIcons", Type.EmptyTypes);
    private static readonly MethodInfo? SendMethod = AccessTools.Method(typeof(GuiDialogCharacter), "SendInvPacket", new[] { typeof(object) });
    private static readonly MethodInfo? TabClickedMethod = AccessTools.Method(typeof(GuiDialogCharacter), "OnTabClicked", new[] { typeof(int) });
    private static readonly FieldInfo? InventoryField = AccessTools.Field(typeof(GuiDialogCharacter), "characterInv");
    private static readonly FieldInfo? InsetField = AccessTools.Field(typeof(GuiDialogCharacter), "insetSlotBounds");
    private static readonly FieldInfo? CurTabField = AccessTools.Field(typeof(GuiDialogCharacter), "curTab");
    private static readonly FieldInfo? ShowArmorField = AccessTools.Field(typeof(GuiDialogCharacter), "showArmorSlots");
    private static readonly FieldInfo? MainTabSizeField = AccessTools.Field(typeof(GuiDialogCharacter), "mainTabInnerSize");
    // Field-like event: the compiler-generated backing field has the event's name.
    private static readonly FieldInfo? ExtraGuisField = AccessTools.Field(typeof(GuiDialogCharacter), "ComposeExtraGuis");

    // Vanilla ComposeGuis / ComposeCharacterTab callees BetterUIX skips (ReportBypassedHooks); a missing one is just not checked.
    private static readonly MethodInfo? ShadedBgMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddShadedDialogBG),
        new[] { typeof(GuiComposer), typeof(ElementBounds), typeof(bool), typeof(double), typeof(float) });
    private static readonly MethodInfo? TitleBarMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddDialogTitleBar),
        new[] { typeof(GuiComposer), typeof(string), typeof(Action), typeof(CairoFont), typeof(ElementBounds), typeof(string) });
    private static readonly MethodInfo? HorizontalTabsMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddHorizontalTabs),
        new[] { typeof(GuiComposer), typeof(GuiTab[]), typeof(ElementBounds), typeof(Action<int>), typeof(CairoFont), typeof(CairoFont), typeof(string) });
    private static readonly MethodInfo? GetHorizontalTabsMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.GetHorizontalTabs),
        new[] { typeof(GuiComposer), typeof(string) });
    private static readonly MethodInfo? SlotGridMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddItemSlotGrid),
        new[] { typeof(GuiComposer), typeof(IInventory), typeof(Action<object>), typeof(int), typeof(int[]), typeof(ElementBounds), typeof(string) });
    private static readonly MethodInfo? InsetMethod = AccessTools.Method(typeof(GuiElementInsetHelper), nameof(GuiElementInsetHelper.AddInset),
        new[] { typeof(GuiComposer), typeof(ElementBounds), typeof(int), typeof(float) });

    // Vanilla helpers Overhaul lib legacy compat's ComposeCharacterTab prefix calls (skipped with its native version).
    private static readonly MethodInfo? ButtonMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddButton),
        new[] { typeof(GuiComposer), typeof(string), typeof(ActionConsumable), typeof(ElementBounds), typeof(CairoFont), typeof(EnumButtonStyle),
            typeof(string) });
    private static readonly MethodInfo? ToggleButtonMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddToggleButton),
        new[] { typeof(GuiComposer), typeof(string), typeof(CairoFont), typeof(Action<bool>), typeof(ElementBounds), typeof(string) });
    private static readonly MethodInfo? HoverTextMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddAutoSizeHoverText),
        new[] { typeof(GuiComposer), typeof(string), typeof(CairoFont), typeof(int), typeof(ElementBounds), typeof(string) });
    private static readonly MethodInfo? ScrollbarMethod = AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddVerticalScrollbar),
        new[] { typeof(GuiComposer), typeof(Action<float>), typeof(ElementBounds), typeof(string) });

    /// <summary>Once per foreign owner per session: hooks on the vanilla methods the replaced <c>ComposeGuis</c> skips.</summary>
    private static readonly UixBypassedHookLog BypassLog = new();

    /// <summary>Display name of the dialog's public <c>ComposeExtraGuis</c> event (logs, compat report).</summary>
    public const string ExtraGuisEventName = "GuiDialogCharacter.ComposeExtraGuis";

    // Session state (Reset on host disposal): failing handlers logged once each, the stats fallback recompose done at most once,
    // and the mod id of each handler assembly.
    private static readonly UixBypassedHookLog HandlerFailureLog = new();
    private static bool statsFallbackQueued;
    private static readonly Dictionary<Assembly, string?> ModIds = new();
    private static readonly object ModIdsGate = new();

    /// <summary>The first vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
        => CharacterTabMethod is null ? "GuiDialogCharacter.ComposeCharacterTab"
            : RegisterArmorIconsMethod is null ? "GuiDialogCharacter.RegisterArmorIcons"
            : SendMethod is null ? "GuiDialogCharacter.SendInvPacket"
            : TabClickedMethod is null ? "GuiDialogCharacter.OnTabClicked"
            : InventoryField is null ? "GuiDialogCharacter.characterInv"
            : InsetField is null ? "GuiDialogCharacter.insetSlotBounds"
            : CurTabField is null ? "GuiDialogCharacter.curTab"
            : ShowArmorField is null ? "GuiDialogCharacter.showArmorSlots"
            : MainTabSizeField is null ? "GuiDialogCharacter.mainTabInnerSize"
            : ExtraGuisField is null || !typeof(Delegate).IsAssignableFrom(ExtraGuisField.FieldType) ? "GuiDialogCharacter.ComposeExtraGuis (backing field)"
            : null;

    /// <summary>
    /// Builds and installs the window composer (vanilla's ComposeGuis up to and including <c>Compose()</c>). Returns what the current tab's content
    /// was (<see cref="CharacterTabContent"/>: BetterUIX's native Character tab or its native version of Overhaul lib legacy compat's Character
    /// tab skip the dialog's own <c>ComposeCharacterTab</c>: <see cref="ReportBypassedHooks"/>).
    /// <para>
    /// The window has the Character tab's size for every tab (<see cref="WindowGeometry"/>). Hosted tabs (every tab handler that is not the
    /// dialog's own <c>ComposeCharacterTab</c>, and that method itself while another mod patches it, <see cref="CharacterTabHosting.ShouldHost"/>)
    /// are called with our composer inside the tab area of a scroll view and scroll when taller. A hosted Character tab (handler 0) sizes the
    /// window: the first build uses the size remembered this session (else BetterUIX's Character tab size), then the content is measured
    /// (<see cref="CharacterTabHosting.Measure"/>) and, when the area needs another size (<see cref="UixCharacterDialogLayout.ComputeForCharacterTab"/>:
    /// at least <see cref="UixCharacterDialogLayout.MinCharacterTabAreaWidth"/> x <see cref="UixCharacterDialogLayout.MinCharacterTabAreaHeight"/>,
    /// at most the screen) or its frame moved, the window is built once more (the handler runs twice that one time; vanilla also re-runs handlers
    /// on every compose). Vanilla composes the Character tab first on every open (<c>curTab</c> 0), so the other tabs find its size remembered.
    /// </para>
    /// </summary>
    public static CharacterTabContent Compose(GuiDialogCharacter dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        IInventory inventory = capi.World.Player.InventoryManager.GetOwnInventory("character");
        InventoryField!.SetValue(dialog, inventory);
        List<GuiTab> tabs = dialog.Tabs ?? throw new InvalidOperationException("The character dialog has no tabs.");
        List<Action<GuiComposer>> handlers = dialog.RenderTabHandlers ?? throw new InvalidOperationException("The character dialog has no tab handlers.");
        int curTab = (int)(CurTabField!.GetValue(dialog) ?? 0);
        int handlerIndex = UixCharacterDialogLayout.HandlerIndex(curTab, handlers.Count);
        if (handlerIndex < 0)
        {
            throw new InvalidOperationException("The character dialog has no tab handlers.");
        }
        if (handlerIndex != curTab)
        {
            CurTabField.SetValue(dialog, handlerIndex);
            curTab = handlerIndex;
        }

        _ = UixMachineDialogs.Theme(); // throws without a runtime (→ vanilla fallback)
        bool showArmor = (bool)(ShowArmorField!.GetValue(dialog) ?? true);
        Action<GuiComposer> handler = handlers[handlerIndex];
        bool ownTab = IsOwnCharacterTab(dialog, handler);
        ILogger logger = VanillaUiHost.Current?.Logger ?? capi.Logger;

        // The Character tab (handler 0) decides the window size for every tab. Overhaul lib legacy compat's Character tab (its prefix on the
        // dialog's own ComposeCharacterTab) is rebuilt natively when it can be (CombatOverhaulCharacterTab.TryPlan); otherwise a patched
        // Character tab is hosted.
        Action<GuiComposer> characterHandler = handlers[0];
        bool characterOwn = IsOwnCharacterTab(dialog, characterHandler);
        CombatOverhaulCharacterTab.Plan? co = characterOwn ? CombatOverhaulCharacterTab.TryPlan(capi, logger, showArmor) : null;
        bool hostOwnTab = ownTab && co is null && CharacterTabHosting.ShouldHost(logger);
        string tabKey = CharacterTabHosting.TabKey(handlerIndex, handler, hostOwnTab);
        bool characterNative = characterOwn && (co is not null || !(handlerIndex == 0 ? hostOwnTab : CharacterTabHosting.ShouldHost(logger)));
        string characterKey = CharacterTabHosting.TabKey(0, characterHandler, characterOwn && !characterNative);
        (float maxWidth, float maxHeight) = characterNative ? (float.PositiveInfinity, float.PositiveInfinity) : MaxWindowSize(dialog, capi, showArmor);
        UixCharacterDialogGeometry g = co?.Window ?? WindowGeometry(showArmor, characterNative, characterKey, maxWidth, maxHeight);
        // Overhaul lib legacy compat's Armor tab (its composeArmorTab handler) is rebuilt natively when it can be; otherwise it is hosted.
        CombatOverhaulArmorTab.Plan? armor = ownTab ? null : CombatOverhaulArmorTab.TryPlan(capi, logger, handler);

        if (ownTab && !hostOwnTab)
        {
            Build(dialog, capi, log, inventory, tabs, curTab, null, g, tabKey, co);
        }
        else if (armor is not null)
        {
            try
            {
                Build(dialog, capi, log, inventory, tabs, curTab, null, g, tabKey, co, armor);
            }
            catch (Exception) when (CombatOverhaulArmorTab.HasFailed)
            {
                // The native Armor tab failed (off for the session, logged once): this compose hosts their tab instead.
                armor = null;
                Build(dialog, capi, log, inventory, tabs, curTab, new HostedTab(handler, false, logger), g, tabKey, co);
            }
        }
        else
        {
            var hosted = new HostedTab(handler, hostOwnTab, logger);
            Build(dialog, capi, log, inventory, tabs, curTab, hosted, g, tabKey, co);
            if (handlerIndex == 0)
            {
                g = SettleCharacterTab(dialog, capi, log, inventory, tabs, curTab, hosted, g, tabKey, showArmor, maxWidth, maxHeight);
            }
        }

        if (curTab == 0 && MainTabSizeField!.GetValue(dialog) is Size2d size)
        {
            // Vanilla: the unscaled inner size of the padded area tab handlers draw into (reused by the other tabs).
            size.Width = g.ModTabArea.Width;
            size.Height = g.ModTabArea.Height;
        }
        return armor is not null ? CharacterTabContent.CombatOverhaulArmor
            : !ownTab || hostOwnTab ? CharacterTabContent.Hosted
            : co is not null ? CharacterTabContent.CombatOverhaul : CharacterTabContent.Native;
    }

    /// <summary>
    /// The window geometry every tab uses: BetterUIX's Character tab size, or (hosted Character tab) the size and frame remembered for it this
    /// session (<see cref="UixCharacterDialogLayout.ComputeForCharacterTab"/>; not measured yet: BetterUIX's size until it is).
    /// </summary>
    private static UixCharacterDialogGeometry WindowGeometry(bool showArmor, bool characterNative, string characterKey, float maxWidth,
        float maxHeight)
    {
        if (!characterNative && CharacterTabHosting.RememberedArea(characterKey) is { } remembered)
        {
            return UixCharacterDialogLayout.ComputeForCharacterTab(UixCharacterDialogLayout.TabStripHeight, showArmor, remembered.Area.Width,
                remembered.Area.Height, maxWidth, maxHeight, remembered.Frame);
        }
        return UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, showArmor);
    }

    /// <summary>
    /// After a build of a hosted Character tab at <paramref name="g"/>: its measured need (the content may reach
    /// <see cref="UixCharacterDialogLayout.VanillaTabBleed"/> past the area: only the rest needs a larger area) and frame are remembered
    /// (<see cref="UixHostedTabLayout.Settle"/> caps growth in a row), and when they differ from what <paramref name="g"/> used the window is
    /// built once more. Returns the geometry the window ended with.
    /// </summary>
    private static UixCharacterDialogGeometry SettleCharacterTab(GuiDialogCharacter dialog, ICoreClientAPI capi, Action<Exception> log,
        IInventory inventory, List<GuiTab> tabs, int curTab, HostedTab hosted, UixCharacterDialogGeometry g, string tabKey, bool showArmor,
        float maxWidth, float maxHeight)
    {
        int growths = CharacterTabHosting.RememberedArea(tabKey)?.Growths ?? 0;
        UixTabExtent need = UixHostedTabLayout.AreaFor(hosted.Extent, UixCharacterDialogLayout.VanillaTabBleed);
        UixCharacterDialogGeometry fit = UixCharacterDialogLayout.ComputeForCharacterTab(UixCharacterDialogLayout.TabStripHeight, showArmor,
            need.Width, need.Height, maxWidth, maxHeight);
        var used = new UixTabExtent(g.ModTabArea.Width, g.ModTabArea.Height);
        UixTabExtent settled = UixHostedTabLayout.Settle(used, new UixTabExtent(fit.ModTabArea.Width, fit.ModTabArea.Height), growths,
            out int nextGrowths);
        CharacterTabHosting.Remember(tabKey, settled, nextGrowths, hosted.Frame);
        UixCharacterDialogGeometry next = UixCharacterDialogLayout.ComputeForCharacterTab(UixCharacterDialogLayout.TabStripHeight, showArmor,
            settled.Width, settled.Height, maxWidth, maxHeight, hosted.Frame);
        if (next == g)
        {
            return g;
        }
        Build(dialog, capi, log, inventory, tabs, curTab, new HostedTab(hosted.Handler, hosted.OwnCharacterTab, hosted.Logger), next, tabKey);
        return next;
    }

    /// <summary>A hosted tab of one build: its handler, whether it is the dialog's own patched Character tab, and (set by the build) its area bounds.</summary>
    private sealed class HostedTab
    {
        public HostedTab(Action<GuiComposer> handler, bool ownCharacterTab, ILogger logger)
        {
            Handler = handler;
            OwnCharacterTab = ownCharacterTab;
            Logger = logger;
        }

        public Action<GuiComposer> Handler { get; }

        public bool OwnCharacterTab { get; }

        public ILogger Logger { get; }

        public ElementBounds? Area { get; set; }

        /// <summary>The measured extent of the composed content (area-relative, unscaled; set by the build).</summary>
        public UixTabExtent Extent { get; set; }

        /// <summary>The content's frame (its outer inset, area-relative; set by the build), or null.</summary>
        public UixRect? Frame { get; set; }
    }

    /// <summary>
    /// The largest window that fits on screen (unscaled: frame size / GUI scale, minus vanilla's dialog-to-screen padding on both sides; the
    /// merged environment strip's height is taken off the height). Unknown frame size: no limit.
    /// </summary>
    private static (float Width, float Height) MaxWindowSize(GuiDialogCharacter dialog, ICoreClientAPI capi, bool showArmor)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int frameWidth = capi.Render.FrameWidth;
        int frameHeight = capi.Render.FrameHeight;
        if (frameWidth <= 0 || frameHeight <= 0)
        {
            return (float.PositiveInfinity, float.PositiveInfinity);
        }
        float margin = 2f * (float)GuiStyle.DialogToScreenPadding;
        float strip = 0f;
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, showArmor);
        if (CharacterEnvironmentPatch.BeginStrip(dialog, capi) is { } environment)
        {
            strip = Math.Max(0f, environment.Layout(min).WindowHeight - min.Height);
        }
        return (frameWidth / scale - margin, frameHeight / scale - margin - strip);
    }

    /// <summary>
    /// One build of the window at geometry <paramref name="g"/>: shell, tab strip, the current tab's content (BetterUIX's native Armor tab with
    /// <paramref name="armor"/>, else BetterUIX's native Character tab when <paramref name="hosted"/> is null, else the hosted handler inside the
    /// tab area of a scroll view), environment strip and collapsed drawer tab; composed and installed as <see cref="ComposerKey"/>.
    /// <paramref name="tabKey"/> names the tab whose scroll position is kept.
    /// </summary>
    private static void Build(GuiDialogCharacter dialog, ICoreClientAPI capi, Action<Exception> log, IInventory inventory, List<GuiTab> tabs,
        int curTab, HostedTab? hosted, UixCharacterDialogGeometry g, string tabKey, CombatOverhaulCharacterTab.Plan? co = null,
        CombatOverhaulArmorTab.Plan? armor = null)
    {
        // The previous build's native Armor tab (if any) stops listening to the armour inventory.
        CombatOverhaulArmorTab.Detach();
        // Merged environment panel: the window grows by the strip under its content (vanilla's Environment window is skipped).
        UixCharacterEnvironment? environment = CharacterEnvironmentPatch.BeginStrip(dialog, capi);
        UixCharacterEnvironmentGeometry? envGeometry = environment?.Layout(g);
        float height = envGeometry?.WindowHeight ?? g.Height;
        // Every tab click rebuilds the window: the new strip keeps the old one's overflow scroll (then brings the selected tab into view), and
        // the tab that was shown keeps its content scroll for when it comes back.
        GuiComposer? previous = dialog.Composers[ComposerKey];
        float tabScroll = (previous?.GetElement(TabsKey) as UixTabs)?.ScrollOffset ?? 0f;
        if (previous?.GetElement(ScrollKey) is UixScrollView previousView && shownTabKey is { } shown)
        {
            CharacterTabHosting.RememberScroll(shown, previousView.TargetOffset, previousView.HorizontalTargetOffset);
        }
        shownTabKey = null;

        dialog.ClearComposers();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey,
            UixMachineDialogs.Placement(EnumDialogArea.LeftMiddle, GuiStyle.DialogToScreenPadding, 0), g.Width, height, Title(capi),
            dialog.OnTitleBarClose, log);

        GuiTab[] tabArray = tabs.ToArray();
        int[] dataInts = tabArray.Select(t => t.DataInt).ToArray();
        int selected = Math.Max(0, UixCharacterDialogLayout.TabIndexForData(dataInts, curTab));
        var items = tabArray.Select(t => new UixTabItem(t.Name ?? "")).ToArray();
        var strip = new UixTabs(capi, UixMachineDialogs.Bounds(g.Tabs), items, selected,
            index => QueueTab(dialog, capi, dataInts, index), UixTabsVariant.Underline)
        {
            TabHeightOverride = UixCharacterDialogLayout.TabHeight,
            ScrollOffset = tabScroll,
        };
        // Vanilla's "tabs" key for mods (GetHorizontalTabs("tabs") is a hard cast; Gourmand redraws its tab with
        // SetValue(activeElement, true) from its own mouse handlers). Its bounds are their own instance, attached to the shell like
        // the strip's (AddInteractiveElement → parent WithChild, calculated by Compose); DrawOrder −1 runs its sync before the strip.
        composer.AddInteractiveElement(new UixHorizontalTabsBridge(capi, tabArray, UixMachineDialogs.Bounds(g.Tabs),
            data => QueueTabData(dialog, capi, data), strip), VanillaTabsKey);
        composer.AddInteractiveElement(strip, TabsKey);

        if (armor is not null)
        {
            CombatOverhaulArmorTab.Compose(dialog, capi, composer, armor, g, VanillaUiHost.Current?.Logger ?? capi.Logger);
        }
        else if (hosted is null && co is not null)
        {
            Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!);
            // Their prefix registers the armour icons on every compose, armour slots shown or not (same icons as vanilla's method).
            if (!capi.Gui.Icons.CustomIcons.ContainsKey("armorhead"))
            {
                RegisterArmorIconsMethod!.Invoke(dialog, null);
            }
            CombatOverhaulCharacterTab.Compose(composer, inventory, send, bounds => InsetField!.SetValue(dialog, bounds), co,
                VanillaUiHost.Current?.Logger ?? capi.Logger);
        }
        else if (hosted is null)
        {
            ComposeCharacterTab(dialog, capi, composer, inventory, g);
        }
        else
        {
            ComposeHostedTab(capi, composer, hosted, g);
        }
        if (environment is not null)
        {
            try
            {
                environment.Add(composer, capi, envGeometry!);
            }
            catch (Exception ex)
            {
                // The rest of the window stays; vanilla's Environment window returns from the next compose on.
                CharacterEnvironmentPatch.Fail(ex);
            }
        }
        if (CharacterStatsDrawerPatch.ShowsCollapsedToggle(dialog, capi))
        {
            // Collapsed stats drawer: its open tab sits on the window's right edge (expanded, the drawer carries it).
            UixCharacterStatsDrawer.AddCollapsedToggle(composer, dialog, capi, g.Width, height);
        }
        dialog.Composers[ComposerKey] = composer.Compose();
        if (hosted is not null)
        {
            InitHostedScroll(composer, hosted, g, tabKey);
        }
        else if (armor is not null)
        {
            CombatOverhaulArmorTab.AfterCompose(composer, g, tabKey);
        }
        shownTabKey = tabKey;
    }

    /// <summary>The tab the current window composer shows (its scroll position is remembered when the window is rebuilt).</summary>
    private static string? shownTabKey;

    /// <summary>
    /// After composing a hosted tab: its extent and frame are measured (<see cref="HostedTab.Extent"/>, <see cref="HostedTab.Frame"/>), the
    /// scroll view's ranges set from the extent (<see cref="UixCharacterDialogLayout.ScrollContentHeight"/>,
    /// <see cref="UixCharacterDialogLayout.ScrollContentWidth"/>) and the tab's remembered scroll position (both axes) restored at once (the
    /// content bounds are moved before the first frame, so nothing jumps).
    /// </summary>
    private static void InitHostedScroll(GuiComposer composer, HostedTab hosted, UixCharacterDialogGeometry g, string tabKey)
    {
        if (hosted.Area is not { } area)
        {
            return;
        }
        hosted.Extent = CharacterTabHosting.Measure(composer, area);
        hosted.Frame = CharacterTabHosting.Frame(composer, area, hosted.Extent);
        if (composer.GetElement(ScrollKey) is not UixScrollView view)
        {
            return;
        }
        UixRect viewport = UixCharacterDialogLayout.Viewport(g);
        float content = UixCharacterDialogLayout.ScrollContentHeight(g, hosted.Extent.Height);
        float contentWidth = UixCharacterDialogLayout.ScrollContentWidth(g, hosted.Extent.Width);
        view.ContentHeight = content;
        view.ContentWidth = contentWidth;
        // The ranges the view will clamp to on its first frame (the horizontal bar takes room below the content while it shows).
        UixScrollBars bars = UixScrollAxes.Bars(contentWidth, content, viewport.Width, viewport.Height, view.HorizontalScroll,
            view.VerticalBarSpace, view.HorizontalBarSpace);
        (float rememberedY, float rememberedX) = CharacterTabHosting.RememberedScroll(tabKey);
        float offset = UixScrollLogic.Clamp(rememberedY, bars.ExtentHeight, viewport.Height);
        float offsetX = view.HorizontalScroll ? UixScrollLogic.Clamp(rememberedX, bars.ExtentWidth, viewport.Width) : 0f;
        view.ScrollTo(offset, animate: false);
        view.ScrollHorizontallyTo(offsetX, animate: false);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        view.ContentBounds.fixedY = -UixPixel.RoundHalfUp(offset * scale) / scale;
        view.ContentBounds.fixedX = -UixPixel.RoundHalfUp(offsetX * scale) / scale;
        view.ContentBounds.CalcWorldBounds();
    }

    /// <summary>
    /// A hosted tab's content: a scroll view over the content (<see cref="UixCharacterDialogLayout.Viewport"/>, key <see cref="ScrollKey"/>), in
    /// it the handler called with our composer inside the tab area (vanilla's convention: content from y
    /// <see cref="UixCharacterDialogLayout.VanillaTabContentTop"/>, laid out from the area's fixed size; <see cref="UixCharacterDialogLayout.AreaInViewport"/>),
    /// between the two <see cref="HostedInputGuard"/>s; then whatever it left open closed (<see cref="CharacterTabHosting.CloseOpenScopes"/>, back
    /// to the scrolled content), elements left without a clip given the viewport (<see cref="CharacterTabHosting.AdoptClip"/>) and its static
    /// elements drawn above the card, clipped and scrolled (<see cref="ComposerStaticLayer"/>). A failure of the dialog's own patched Character
    /// tab stops hosting for the session (<see cref="CharacterTabHosting.Fail"/>); either way the exception goes to the caller's fallback
    /// (vanilla window).
    /// </summary>
    private static void ComposeHostedTab(ICoreClientAPI capi, GuiComposer composer, HostedTab hosted, UixCharacterDialogGeometry g)
    {
        ElementBounds viewport = UixMachineDialogs.Bounds(UixCharacterDialogLayout.Viewport(g));
        composer.BeginUixScroll(viewport, 0, ScrollKey);
        var view = (UixScrollView)composer.GetElement(ScrollKey);
        // Wide hosted content scrolls horizontally (TODO-0436). The vertical thumb sits in the viewport's overhang right of the content, which
        // ScrollContentWidth already counts, so the vertical bar needs no extra room.
        view.HorizontalScroll = true;
        view.VerticalBarSpace = 0f;
        (HostedInputGuard guardBegin, HostedInputGuard guardEnd) = HostedInputGuard.Pair(capi, viewport, view);
        composer.AddInteractiveElement(guardBegin, GuardBeginKey);
        ElementBounds area = UixMachineDialogs.Bounds(UixCharacterDialogLayout.AreaInViewport(g));
        hosted.Area = area;
        var before = new HashSet<GuiElement>(CharacterTabHosting.Elements(composer), ReferenceEqualityComparer.Instance);
        composer.BeginChildElements(area);
        try
        {
            hosted.Handler(composer);
        }
        catch (Exception ex) when (hosted.OwnCharacterTab)
        {
            CharacterTabHosting.Fail(hosted.Logger, ex);
            throw;
        }
        composer.EndChildElements();
        GuiElement[] added = CharacterTabHosting.Elements(composer).Where(e => !before.Contains(e)).ToArray();
        CharacterTabHosting.CloseOpenScopes(composer, added, view.ContentBounds);
        CharacterTabHosting.AdoptClip(added, viewport);
        HandOffInnerScrollbars(view, added);
        composer.AddInteractiveElement(guardEnd, GuardEndKey);
        composer.EndUixScroll();
        ComposerStaticLayer.TryInstall(capi, composer, viewport, view.ContentBounds);
    }

    /// <summary>
    /// A hosted tab's own vanilla scrollbars (a mod's scrolling list inside its tab) get the wheel over their parent bounds before the window's
    /// scroll view (<see cref="UixScrollView.HandOffWheel"/>; the view sits first in the composer); what they leave unhandled scrolls the window.
    /// </summary>
    private static void HandOffInnerScrollbars(UixScrollView view, IEnumerable<GuiElement> added)
    {
        foreach (GuiElement element in added)
        {
            if (element is GuiElementScrollbar scrollbar && scrollbar.Bounds?.ParentBounds is { } parent)
            {
                view.HandOffWheel(parent, scrollbar);
            }
        }
    }

    /// <summary>
    /// The CLAUDE.md replacing-prefix rule for <c>ComposeGuis</c>: one Notification per foreign Harmony owner per session whose hooks the
    /// replacement skips (<see cref="VanillaBypassedHooks"/>). Skipped: the body of <c>ComposeGuis</c> itself (its transpilers; our prefix sorts
    /// last, so the other prefixes, postfixes and finalizers still run) and the vanilla callees we never call: <c>AddShadedDialogBG</c>,
    /// <c>AddDialogTitleBar</c>, <c>AddHorizontalTabs</c>, <c>GetHorizontalTabs</c>; with the native Character tab
    /// (<see cref="CharacterTabContent.Native"/>) also the dialog's own <c>ComposeCharacterTab</c> and its <c>AddItemSlotGrid</c> /
    /// <c>AddInset</c>; with the native Combat Overhaul tab (<see cref="CharacterTabContent.CombatOverhaul"/>) the helpers its prefix calls
    /// (<c>AddItemSlotGrid</c>, <c>AddInset</c>, <c>AddButton</c>, <c>AddToggleButton</c>, <c>AddAutoSizeHoverText</c>,
    /// <c>AddVerticalScrollbar</c>). Called (so not bypassed): <c>ClearComposers</c>, <c>CreateCompo</c>, the tab handlers (<c>RenderTabHandlers</c>,
    /// the hosted <c>ComposeCharacterTab</c>), <c>BeginChildElements</c> / <c>EndChildElements</c>, <c>Compose</c>, <c>ComposeExtraGuis</c>.
    /// Never throws.
    /// </summary>
    public static void ReportBypassedHooks(CharacterTabContent content)
    {
        var skipped = new List<VanillaSkippedMethod>
        {
            new(TargetMethod, BodyOnly: true),
            new(ShadedBgMethod),
            new(TitleBarMethod),
            new(HorizontalTabsMethod),
            new(GetHorizontalTabsMethod),
        };
        if (content == CharacterTabContent.Native)
        {
            skipped.Add(new VanillaSkippedMethod(CharacterTabMethod));
            skipped.Add(new VanillaSkippedMethod(SlotGridMethod));
            skipped.Add(new VanillaSkippedMethod(InsetMethod));
        }
        else if (content == CharacterTabContent.CombatOverhaul)
        {
            // ComposeCharacterTab itself is not listed: the native version applies only while Overhaul lib legacy compat's prefix (which it
            // rebuilds) is the only foreign patch there. Listed: the vanilla helpers that prefix would have called.
            skipped.Add(new VanillaSkippedMethod(SlotGridMethod));
            skipped.Add(new VanillaSkippedMethod(InsetMethod));
            skipped.Add(new VanillaSkippedMethod(ButtonMethod));
            skipped.Add(new VanillaSkippedMethod(ToggleButtonMethod));
            skipped.Add(new VanillaSkippedMethod(HoverTextMethod));
            skipped.Add(new VanillaSkippedMethod(ScrollbarMethod));
        }
        else if (content == CharacterTabContent.CombatOverhaulArmor)
        {
            // Not calling Overhaul lib legacy compat's composeArmorTab skips its callees (reported by the tab, its own log and restore hint).
            CombatOverhaulArmorTab.ReportBypassedHooks();
        }
        VanillaBypassedHooks.Report(VanillaUiHost.Current?.Logger, BypassLog, "BetterUIX's character window",
            $"Set \"{UixVanillaUiConfigJson.ReplaceCharacterDialogKey}\": false in {VanillaUiConfig.FileName} for the vanilla character window",
            skipped);
    }

    /// <summary>Whether the dialog's current window composer was built by <see cref="Compose"/> (not vanilla's fallback).</summary>
    public static bool IsComposedByBetterUix(GuiDialogCharacter dialog)
        => dialog.Composers[ComposerKey]?.GetElement(TabsKey) is UixTabs;

    /// <summary>
    /// Raises vanilla's <c>ComposeExtraGuis</c> (environment / stats panels place themselves next to our composer) one handler at a
    /// time, then drops the merged environment panel's placeholder composer (<see cref="CharacterEnvironmentPatch.RemovePlaceholder"/>).
    /// Every handler is contained: an exception never leaves <c>ComposeGuis</c> (the game does not catch it there and would close),
    /// and the remaining handlers still run. Each failing handler is logged once per session:
    /// <list type="bullet">
    /// <item>vanilla or foreign (<see cref="UixSubscriberOrigin"/>, from the method's and the target's assembly): Warning. Vanilla code
    /// counts too: the bug class here is code reading composers BetterUIX replaced. When the stats drawer was in use
    /// (<see cref="CharacterStatsDrawerPatch.ConvertsFor"/>), it is turned off for the session as a precaution and the window is
    /// recomposed once (next tick) with vanilla's stats window, so the handler gets a second chance on the vanilla contract; at most
    /// one such recompose per session;</item>
    /// <item>BetterUIX's own: Error (our bug), no stats fallback.</item>
    /// </list>
    /// Describing the handlers (assemblies, mod ids) is contained as well: if it fails, a Warning is logged once and the raw handlers
    /// run, each contained and treated as foreign. After the handlers, what they added to the stats drawer through vanilla's
    /// <c>"playerstats"</c> contract is adopted (<see cref="UixCharacterStatsDrawer.AfterExtraGuis"/>); if that fails (our bug): one Error
    /// and the same once-per-session vanilla stats fallback.
    /// </summary>
    public static void AfterCompose(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        try
        {
            Delegate[] handlers;
            try
            {
                handlers = ExtraGuisField?.GetValue(dialog) is Delegate list ? list.GetInvocationList() : Array.Empty<Delegate>();
            }
            catch (Exception ex)
            {
                LogOnce(capi, "\0read", "[BetterUIX] Character window: reading the ComposeExtraGuis handlers failed; none ran: " + ex);
                return;
            }
            foreach (Delegate handler in handlers)
            {
                UixEventSubscriber who = SafeDescribe(handler, capi);
                try
                {
                    Invoke(handler);
                }
                catch (Exception ex)
                {
                    HandlerFailed(dialog, capi, who, ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
                }
            }
            try
            {
                // What the handlers added to the stats drawer through the vanilla contract gets our look and scroll range (TODO-0370).
                UixCharacterStatsDrawer.AfterExtraGuis(dialog, capi);
            }
            catch (Exception ex)
            {
                AdoptionFailed(dialog, capi, ex);
            }
        }
        finally
        {
            CharacterEnvironmentPatch.RemovePlaceholder(dialog);
        }
    }

    private static void Invoke(Delegate handler)
    {
        if (handler is Action action)
        {
            action();
        }
        else
        {
            handler.DynamicInvoke();
        }
    }

    /// <summary>
    /// A contained handler failure. Vanilla / foreign: stats fallback when the drawer was in use (once per session; the state changes
    /// only after the recompose was queued) and one Warning per handler. Own: one Error per handler, no fallback. Never throws.
    /// </summary>
    private static void HandlerFailed(GuiDialogCharacter dialog, ICoreClientAPI capi, UixEventSubscriber who, Exception ex)
    {
        bool own = who.EffectiveOrigin == UixSubscriberOrigin.Own;
        bool fallback = !own && QueueStatsFallback(dialog, capi);
        try
        {
            if (HandlerFailureLog.TryReport(who.DisplayOwner + "|" + who.Handler))
            {
                ILogger logger = VanillaUiHost.Current?.Logger ?? capi.Logger;
                string text = UixEventSubscribers.FailureMessage(ExtraGuisEventName, who, ex.ToString(), fallback);
                if (own)
                {
                    logger.Error("{0}", text);
                }
                else
                {
                    logger.Warning("{0}", text);
                }
            }
        }
        catch (Exception)
        {
            // Logging must never take the game down either.
        }
    }

    /// <summary>
    /// When the stats drawer is in use: turns it off for the session and queues one recompose of the window with vanilla's stats
    /// window (at most once per session; the state changes only after the recompose was queued). Returns whether it did. Never throws.
    /// </summary>
    internal static bool QueueStatsFallback(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        try
        {
            if (!statsFallbackQueued && CharacterStatsDrawerPatch.ConvertsFor(dialog))
            {
                // Queued: we are inside ComposeGuis; the recompose runs our prefix again, now with vanilla's stats window. Enqueued
                // first: if that throws, nothing is marked.
                capi.Event.EnqueueMainThreadTask(() => RecomposeContained(dialog, capi, "stats panel fallback"), "betteruix-character-stats-fallback");
                statsFallbackQueued = true;
                CharacterStatsDrawerPatch.FailForSession();
                return true;
            }
        }
        catch (Exception check)
        {
            LogOnce(capi, "\0fallback", "[BetterUIX] Character window: switching the stats panel to vanilla failed: " + check.Message);
        }
        return false;
    }

    /// <summary>
    /// Adopting the handlers' elements into the stats drawer failed (our bug): one Error per session, and the vanilla stats window from
    /// the next compose on (<see cref="QueueStatsFallback"/>). Never throws.
    /// </summary>
    private static void AdoptionFailed(GuiDialogCharacter dialog, ICoreClientAPI capi, Exception ex)
    {
        bool fallback = QueueStatsFallback(dialog, capi);
        try
        {
            if (HandlerFailureLog.TryReport("\0adopt"))
            {
                (VanillaUiHost.Current?.Logger ?? capi.Logger).Error(
                    "[BetterUIX] Character window: adopting other mods' stats panel elements into the stats drawer failed{0}: {1}",
                    fallback ? "; switching the stats panel to the vanilla window for this session" : "", ex);
            }
        }
        catch (Exception)
        {
            // Logging must never take the game down either.
        }
    }

    /// <summary>One Warning per <paramref name="key"/> per session (shares the handler failure gate); never throws.</summary>
    private static void LogOnce(ICoreClientAPI capi, string key, string text)
    {
        try
        {
            if (HandlerFailureLog.TryReport(key))
            {
                (VanillaUiHost.Current?.Logger ?? capi.Logger).Warning("{0}", text);
            }
        }
        catch (Exception)
        {
        }
    }

    /// <summary>
    /// The handlers of the dialog's <c>ComposeExtraGuis</c> in invocation order, each with its assembly, the mod that ships it and its
    /// origin (<see cref="UixEventSubscriber"/>). Empty when the backing field is missing or nobody subscribed. A handler that cannot be
    /// described keeps null assembly / mod and counts as foreign.
    /// </summary>
    public static IReadOnlyList<(Delegate Handler, UixEventSubscriber Subscriber)> ExtraGuiSubscribers(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (ExtraGuisField?.GetValue(dialog) is not Delegate list)
        {
            return Array.Empty<(Delegate, UixEventSubscriber)>();
        }
        return list.GetInvocationList().Select(d => (d, SafeDescribe(d, capi))).ToArray();
    }

    /// <summary><see cref="Describe"/>, or (logged once) an unknown foreign subscriber when describing throws.</summary>
    private static UixEventSubscriber SafeDescribe(Delegate handler, ICoreClientAPI capi)
    {
        try
        {
            return Describe(handler, capi);
        }
        catch (Exception ex)
        {
            LogOnce(capi, "\0describe", "[BetterUIX] Character window: describing a ComposeExtraGuis handler failed; treating it as another mod's: " + ex.Message);
            string name;
            try
            {
                name = handler.Method.Name;
            }
            catch (Exception)
            {
                name = "?";
            }
            return new UixEventSubscriber(null, null, name, UixSubscriberOrigin.Foreign);
        }
    }

    /// <summary>
    /// A handler's assembly name, mod id and origin: <see cref="UixEventSubscribers.Combine"/> of the method's assembly and the target's
    /// type assembly (a foreign one on either side makes it foreign); BetterUIX counts as own only for the running BetterUIX assemblies
    /// themselves (<see cref="OwnIdentities"/>).
    /// </summary>
    private static UixEventSubscriber Describe(Delegate handler, ICoreClientAPI capi)
    {
        MethodInfo method = handler.Method;
        string name = (method.DeclaringType?.FullName ?? "?") + "." + method.Name;
        Assembly? assembly = null;
        try
        {
            assembly = method.Module.Assembly;
        }
        catch (Exception)
        {
            // Dynamic code without a nameable assembly: unknown, counts as foreign.
        }
        UixSubscriberOrigin methodOrigin = OriginOf(assembly);
        UixSubscriberOrigin origin = handler.Target is { } target
            ? UixEventSubscribers.Combine(methodOrigin, OriginOf(target.GetType().Assembly))
            : methodOrigin;
        return new UixEventSubscriber(assembly?.GetName().Name, assembly is null ? null : ModIdOf(assembly, capi), name, origin);
    }

    /// <summary>The identities (<see cref="UixEventSubscribers.Identity"/>) of the running BetterUIX assemblies (mod and library).</summary>
    private static readonly string[] OwnIdentities = new[] { typeof(UixCharacterWindow).Assembly, typeof(UixEventSubscribers).Assembly }
        .Distinct()
        .Select(IdentityOf)
        .ToArray();

    private static string IdentityOf(Assembly assembly) => UixEventSubscribers.Identity(assembly.FullName, assembly.ManifestModule.ModuleVersionId);

    private static UixSubscriberOrigin OriginOf(Assembly? assembly)
        => assembly is null ? UixSubscriberOrigin.Foreign
            : UixEventSubscribers.Classify(assembly.GetName().Name, IdentityOf(assembly), OwnIdentities);

    /// <summary>
    /// The id of the loaded mod one of whose mod systems lives in <paramref name="assembly"/>, or null. Cached per session only when
    /// the lookup completed (a failed lookup is retried next time).
    /// </summary>
    private static string? ModIdOf(Assembly assembly, ICoreClientAPI capi)
    {
        lock (ModIdsGate)
        {
            if (ModIds.TryGetValue(assembly, out string? cached))
            {
                return cached;
            }
        }
        string? id;
        try
        {
            id = capi.ModLoader.Mods.FirstOrDefault(m => m.Systems.Any(s => s.GetType().Assembly == assembly))?.Info?.ModID;
        }
        catch (Exception)
        {
            return null; // the assembly name is reported instead; not cached
        }
        lock (ModIdsGate)
        {
            ModIds[assembly] = id;
        }
        return id;
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        HandlerFailureLog.Reset();
        BypassLog.Reset();
        CharacterTabHosting.Reset();
        CombatOverhaulCharacterTab.Reset();
        CombatOverhaulArmorTab.Reset();
        shownTabKey = null;
        statsFallbackQueued = false;
        lock (ModIdsGate)
        {
            ModIds.Clear();
        }
    }

    /// <summary>
    /// <see cref="Recompose"/> for queued main-thread tasks: nothing escapes (an exception out of a main-thread task is not ours to
    /// throw); a failure is logged as an Error once per <paramref name="what"/> per session.
    /// </summary>
    internal static void RecomposeContained(GuiDialogCharacter dialog, ICoreClientAPI capi, string what)
    {
        try
        {
            Recompose(dialog);
        }
        catch (Exception ex)
        {
            try
            {
                if (HandlerFailureLog.TryReport("\0task|" + what))
                {
                    (VanillaUiHost.Current?.Logger ?? capi.Logger).Error("[BetterUIX] Character window: recomposing for the {0} failed: {1}", what,
                        ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
                }
            }
            catch (Exception)
            {
                // Logging must never take the game down either.
            }
        }
    }

    /// <summary>Recomposes the open window (theme change): vanilla's ComposeGuis, i.e. our prefix, plus the extra panels.</summary>
    public static void Recompose(GuiDialogCharacter dialog)
    {
        if (dialog.IsOpened())
        {
            TargetMethod?.Invoke(dialog, null);
        }
    }

    /// <summary>The themed character tab: armour column, gear columns and the entity preview well (vanilla keys and slot ids).</summary>
    private static void ComposeCharacterTab(GuiDialogCharacter dialog, ICoreClientAPI capi, GuiComposer composer, IInventory inventory,
        UixCharacterDialogGeometry g)
    {
        if (!capi.Gui.Icons.CustomIcons.ContainsKey("armorhead"))
        {
            RegisterArmorIconsMethod!.Invoke(dialog, null);
        }
        Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!);
        if (g.ShowArmorSlots)
        {
            int[] armor = UixCharacterDialogLayout.ArmorSlotIds();
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[0] }, UixMachineDialogs.Bounds(g.ArmorHead), ArmorHeadKey);
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[1] }, UixMachineDialogs.Bounds(g.ArmorBody), ArmorBodyKey);
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[2] }, UixMachineDialogs.Bounds(g.ArmorLegs), ArmorLegsKey);
        }
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCharacterDialogLayout.LeftSlotIds(), UixMachineDialogs.Bounds(g.LeftSlots), LeftSlotsKey);
        // Vanilla renders and rotates the player model relative to insetSlotBounds: point it at our well.
        ElementBounds preview = UixMachineDialogs.Bounds(g.Inset);
        composer.AddUixPanel(preview, key: PreviewKey);
        InsetField!.SetValue(dialog, preview);
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCharacterDialogLayout.RightSlotIds(), UixMachineDialogs.Bounds(g.RightSlots), RightSlotsKey);
    }

    /// <summary>Whether <paramref name="handler"/> is this dialog's own <c>ComposeCharacterTab</c> (not a mod's replacement).</summary>
    private static bool IsOwnCharacterTab(GuiDialogCharacter dialog, Action<GuiComposer> handler)
        => CharacterTabMethod is not null && ReferenceEquals(handler.Target, dialog)
            && handler.Method.MethodHandle == CharacterTabMethod.MethodHandle;

    /// <summary>
    /// A tab click: vanilla's <c>OnTabClicked(tab.DataInt)</c> (TabClicked event, curTab, ComposeGuis), queued to the next
    /// main-thread tick because it replaces the composer whose tab list is handling the click.
    /// </summary>
    private static void QueueTab(GuiDialogCharacter dialog, ICoreClientAPI capi, IReadOnlyList<int> dataInts, int index)
    {
        if (index < 0 || index >= dataInts.Count)
        {
            return;
        }
        QueueTabData(dialog, capi, dataInts[index]);
    }

    /// <summary>
    /// Vanilla's <c>OnTabClicked(data)</c> for a tab's <c>DataInt</c>, queued like <see cref="QueueTab"/>: the strip's clicks and the
    /// vanilla-API <see cref="UixHorizontalTabsBridge"/> (<c>SetValue(i, true)</c>, possibly called from a mouse handler inside the
    /// current tab's content, which the recompose disposes) both go through here.
    /// </summary>
    private static void QueueTabData(GuiDialogCharacter dialog, ICoreClientAPI capi, int data)
    {
        capi.Event.EnqueueMainThreadTask(() =>
        {
            if (dialog.IsOpened())
            {
                TabClickedMethod!.Invoke(dialog, new object[] { data });
            }
        }, "betteruix-character-tab");
    }

    /// <summary>Vanilla's title: "name - class" when the class has a translation, else the player name.</summary>
    private static string Title(ICoreClientAPI capi)
    {
        IClientPlayer player = capi.World.Player;
        string characterClass = player.Entity.WatchedAttributes.GetString("characterClass");
        return Lang.HasTranslation("characterclass-" + characterClass)
            ? Lang.Get("characterdialog-title-nameandclass", player.PlayerName, Lang.Get("characterclass-" + characterClass))
            : player.PlayerName;
    }
}
