using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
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
/// <item>any other handler (mod tabs, e.g. the traits tab) → called with our composer inside a child area laid out like
/// vanilla's padded area (<see cref="UixCharacterDialogGeometry.ModTabArea"/>: content at y 25, fixed width / height, room for
/// vanilla's small bleed past it), its legacy elements restyled by tiers A / B.</item>
/// </list>
/// Then vanilla's <c>ComposeExtraGuis</c> event is raised and <c>mainTabInnerSize</c> stored (<see cref="AfterCompose"/>); the
/// stats panel becomes the collapsible drawer of <see cref="UixCharacterStatsDrawer"/> (collapsed: its open tab is added here) and,
/// with <see cref="UixVanillaUiConfig.MergeEnvironmentPanel"/>, the environment panel becomes a strip under the content
/// (<see cref="UixCharacterEnvironment"/>; the window grows by it). Geometry: <see cref="UixCharacterDialogLayout"/> and
/// <see cref="UixCharacterEnvironmentLayout"/>.
/// </summary>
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

    /// <summary>Builds and installs the window composer (vanilla's ComposeGuis up to and including <c>Compose()</c>).</summary>
    public static void Compose(GuiDialogCharacter dialog, ICoreClientAPI capi, Action<Exception> log)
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
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, showArmor);
        // Merged environment panel: the window grows by the strip under its content (vanilla's Environment window is skipped).
        UixCharacterEnvironment? environment = CharacterEnvironmentPatch.BeginStrip(dialog, capi);
        UixCharacterEnvironmentGeometry? envGeometry = environment?.Layout(g);
        float height = envGeometry?.WindowHeight ?? g.Height;

        dialog.ClearComposers();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey,
            UixMachineDialogs.Placement(EnumDialogArea.LeftMiddle, GuiStyle.DialogToScreenPadding, 0), g.Width, height, Title(capi),
            dialog.OnTitleBarClose, log);

        GuiTab[] tabArray = tabs.ToArray();
        int[] dataInts = tabArray.Select(t => t.DataInt).ToArray();
        int selected = Math.Max(0, UixCharacterDialogLayout.TabIndexForData(dataInts, curTab));
        var items = tabArray.Select(t => new UixTabItem(t.Name ?? "")).ToArray();
        var strip = new UixTabs(capi, UixMachineDialogs.Bounds(g.Tabs), items, selected, index => QueueTab(dialog, capi, dataInts, index),
            UixTabsVariant.Underline)
        {
            TabHeightOverride = UixCharacterDialogLayout.TabHeight,
        };
        // Vanilla's "tabs" key for mods (GetHorizontalTabs("tabs") is a hard cast; Gourmand redraws its tab with
        // SetValue(activeElement, true) from its own mouse handlers). Its bounds are their own instance, attached to the shell like
        // the strip's (AddInteractiveElement → parent WithChild, calculated by Compose); DrawOrder −1 runs its sync before the strip.
        composer.AddInteractiveElement(new UixHorizontalTabsBridge(capi, tabArray, UixMachineDialogs.Bounds(g.Tabs),
            data => QueueTabData(dialog, capi, data), strip), VanillaTabsKey);
        composer.AddInteractiveElement(strip, TabsKey);

        Action<GuiComposer> handler = handlers[handlerIndex];
        if (IsOwnCharacterTab(dialog, handler))
        {
            ComposeCharacterTab(dialog, capi, composer, inventory, g);
        }
        else
        {
            composer.BeginChildElements(UixMachineDialogs.Bounds(g.ModTabArea));
            handler(composer);
            composer.EndChildElements();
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

        if (curTab == 0 && MainTabSizeField!.GetValue(dialog) is Size2d size)
        {
            // Vanilla: the unscaled inner size of the padded area tab handlers draw into (reused by the other tabs).
            size.Width = g.ModTabArea.Width;
            size.Height = g.ModTabArea.Height;
        }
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
