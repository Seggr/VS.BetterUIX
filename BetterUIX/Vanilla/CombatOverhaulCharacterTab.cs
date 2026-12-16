using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// BetterUIX's native version of Overhaul lib legacy compat's Character tab (<see cref="UixCombatOverhaulCompat"/>; built against
/// overhaulliblegacycompat 1.2.18, <see cref="UixCombatOverhaulCompat.BuiltAgainstVersion"/>). Not a workaround (the mod does nothing wrong)
/// and not a yield: while that mod is loaded, <see cref="UixVanillaUiConfig.ReplaceCombatOverhaulCharacterTab"/> is on, every member below
/// resolves in the mod's own assembly and its prefix is the only foreign patch on <c>GuiDialogCharacter.ComposeCharacterTab</c>
/// (<see cref="Applies"/>), the character window draws that tab itself instead of hosting the mod's prefix:
/// <list type="bullet">
/// <item>Character view: the same slots as theirs (vanilla armour while not disabled, misc, left / right gear columns, 6 gear slots, 4 belt and
/// 4 backpack attachment slots; each optional group only while their <c>SlotsStatus</c> says it exists), bound to the character inventory
/// with the dialog's own <c>SendInvPacket</c> and their element keys, as <see cref="UixItemSlotGrid"/>s on one uniform grid in a panel
/// (<see cref="UixCombatOverhaulTabLayout"/>); their hover labels (their lang keys) are <see cref="UixTooltip"/>s; the model well is the
/// dialog's <c>insetSlotBounds</c> (vanilla keeps drawing and rotating the player there).</item>
/// <item>Vanity view (only while their public <c>VanityTabEnabled</c> is set): its own "Vanity" tab in the strip right after Character (it is
/// the Character tab's other view: <c>curTab</c> stays 0, so vanilla draws the model). Their vanity inventory recoloured and its clickable
/// slots given their click callback exactly like their compose, the same slot filter, a scrolling 4-column <see cref="UixItemSlotGrid"/> that
/// sends through the client network like theirs, and their "Hide backpack" toggle as a <see cref="UixSwitch"/> calling their own
/// <c>IsBackpackHidden</c> / <c>SetHideBackpack</c>. Their "to vanity tab" / "to clothes tab" button is not drawn (the tab strip switches).
/// The Vanity tab closes with the window (vanilla resets <c>curTab</c> on close).</item>
/// </list>
/// Their prefix is honoured by the yield policy while this applies (<see cref="Register"/>); a missing member logs one Warning (with their
/// version) and their own tab is hosted (<see cref="CharacterTabHosting"/>) or, with hosting off, the window yields as before; a compose
/// failure turns the native tab off for the session (<see cref="Fail"/>).
/// </summary>
internal static class CombatOverhaulCharacterTab
{
    /// <summary>The panel holding the tab.</summary>
    public const string ContainerKey = "betteruix-co-container";

    /// <summary>The Vanity view's "Hide backpack" switch (a <see cref="UixSwitch"/>, so not under their toggle button key).</summary>
    public const string HideBackpackKey = "betteruix-co-hidebackpack";

    private const string HintKeyPrefix = "betteruix-co-hint-";

    /// <summary>Everything of theirs the native tab reads or calls, resolved in their assembly.</summary>
    private sealed class Members
    {
        public required Type TabPatch { get; init; }
        public required PropertyInfo SlotsStatus { get; init; }
        public required PropertyInfo[] StatusFlags { get; init; }
        public required PropertyInfo VanityTabEnabled { get; init; }
        public required System.Func<bool> IsBackpackHidden { get; init; }
        public required Action<bool> SetHideBackpack { get; init; }
        public required Type ClickableSlot { get; init; }
        public required PropertyInfo ClickableCallback { get; init; }
        public required Delegate SlotClicked { get; init; }
        public required FieldInfo DisableVanillaArmor { get; init; }
        public required FieldInfo ArmorSlotsLastIndex { get; init; }
        public required FieldInfo GearSlotsLastIndex { get; init; }
        public required System.Func<int, bool> IsVanillaArmorSlot { get; init; }
        public required System.Func<int, bool> IsModdedArmorSlot { get; init; }
        public required Type VanityInventory { get; init; }
        public required MethodInfo RecolorSlots { get; init; }
    }

    /// <summary>One compose's decision: the slot groups, whether the Vanity tab is offered, the window and the tab geometry.</summary>
    internal sealed record Plan(UixCombatOverhaulSlotFlags Flags, bool VanityEnabled, int ArmorSlotsLastIndex, int GearSlotsLastIndex,
        UixCharacterDialogGeometry Window, UixCombatOverhaulTabGeometry Tab);

    private static readonly object Gate = new();
    private static readonly UixBypassedHookLog Log = new();
    private static readonly ConditionalWeakTable<GuiDialogCharacter, object> ClosedHooked = new();
    private static Members? members;
    private static bool resolved;
    private static volatile bool failed;
    private static volatile bool vanityShown;
    private static float vanityScroll;
    private static int vanityCount;

    /// <summary>
    /// Registers their prefix as an honoured hook of <see cref="UixCompatFeatures.ReplaceCharacterDialog"/> (the character patch's Apply), so the
    /// window does not yield to it while the native tab applies. Only while the switch is on and the mod is loaded.
    /// </summary>
    public static void Register(UixVanillaUiConfig config)
    {
        if (config.ReplaceCombatOverhaulCharacterTab && UixCharacterWindow.CharacterTabMethod is not null
            && ModCompat.IsActive(UixCombatOverhaulCompat.ModId))
        {
            VanillaUiHost.AddCompatHonouredSource(UixCompatFeatures.ReplaceCharacterDialog, HonouredHooks);
        }
    }

    /// <summary>Their patches on <c>ComposeCharacterTab</c> while the native tab can apply (members resolved, not failed); else none. Never throws.</summary>
    private static IEnumerable<UixHonouredHook> HonouredHooks()
    {
        try
        {
            if (failed || VanillaUiHost.Current is not { } host || !host.Config.ReplaceCombatOverhaulCharacterTab
                || Resolve(host.Api, host.Logger) is not { } m || UixCharacterWindow.CharacterTabMethod is not { } method
                || Harmony.GetPatchInfo(method) is not { } info)
            {
                return Array.Empty<UixHonouredHook>();
            }
            string target = method.DeclaringType?.Name + "." + method.Name;
            var hooks = new List<UixHonouredHook>();
            void Add(IEnumerable<Patch>? patches, UixPatchKind kind)
            {
                foreach (Patch patch in patches ?? Enumerable.Empty<Patch>())
                {
                    if (patch.PatchMethod?.DeclaringType == m.TabPatch && !string.IsNullOrWhiteSpace(patch.owner))
                    {
                        hooks.Add(new UixHonouredHook(patch.owner, kind, target));
                    }
                }
            }
            Add(info.Prefixes, UixPatchKind.Prefix);
            Add(info.Postfixes, UixPatchKind.Postfix);
            Add(info.Finalizers, UixPatchKind.Finalizer);
            Add(info.Transpilers, UixPatchKind.Transpiler);
            return hooks;
        }
        catch (Exception)
        {
            return Array.Empty<UixHonouredHook>();
        }
    }

    /// <summary>
    /// The native tab's plan for this compose, or null (host their tab / BetterUIX's vanilla tab as before): switch on, mod loaded, not failed,
    /// members resolved and only their patch on <c>ComposeCharacterTab</c> (another mod's patch there: one Notification per owner set, then
    /// null). Never throws.
    /// </summary>
    public static Plan? TryPlan(ICoreClientAPI capi, ILogger logger, bool showArmorSlots)
    {
        try
        {
            if (failed || VanillaUiHost.Current?.Config.ReplaceCombatOverhaulCharacterTab != true
                || !ModCompat.IsActive(UixCombatOverhaulCompat.ModId) || Resolve(capi, logger) is not { } m || !OnlyTheirPatches(logger))
            {
                return null;
            }
            object? status = m.SlotsStatus.GetValue(null);
            bool Flag(int i) => status is not null && m.StatusFlags[i].GetValue(status) is true;
            var flags = new UixCombatOverhaulSlotFlags(
                VanillaArmor: m.DisableVanillaArmor.GetValue(null) is not true,
                Misc: Flag(0), Belt: Flag(1), Backpack: Flag(2), Headgear: Flag(3), FrontGear: Flag(4), BackGear: Flag(5),
                RightShoulderGear: Flag(6), LeftShoulderGear: Flag(7), WaistGear: Flag(8));
            bool vanity = m.VanityTabEnabled.GetValue(null) is true;
            (UixCharacterDialogGeometry window, UixCombatOverhaulTabGeometry tab) =
                UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, showArmorSlots, flags, vanity);
            return new Plan(flags, vanity, (int)m.ArmorSlotsLastIndex.GetValue(null)!, (int)m.GearSlotsLastIndex.GetValue(null)!, window, tab);
        }
        catch (Exception ex)
        {
            Fail(logger, ex);
            return null;
        }
    }

    /// <summary>Whether the Vanity view is the current view of the Character tab (and still offered by <paramref name="plan"/>).</summary>
    public static bool ShowsVanity(Plan plan) => vanityShown && plan.VanityEnabled;

    /// <summary>
    /// Switches the Character tab between its Character and Vanity view (the strip's Vanity tab; any other tab click switches back). The view
    /// returns to Character when <paramref name="dialog"/> closes (vanilla resets <c>curTab</c> then).
    /// </summary>
    public static void SetVanity(GuiDialogCharacter dialog, bool shown)
    {
        vanityShown = shown;
        if (!shown)
        {
            return;
        }
        lock (Gate)
        {
            if (!ClosedHooked.TryGetValue(dialog, out _))
            {
                ClosedHooked.Add(dialog, Gate);
                dialog.OnClosed += () => vanityShown = false;
            }
        }
    }

    /// <summary>
    /// Adds the current view (Character or Vanity) to <paramref name="composer"/> at <paramref name="plan"/>'s geometry. A failure turns the
    /// native tab off for the session (<see cref="Fail"/>) and is rethrown (the caller's fallback rebuilds vanilla).
    /// </summary>
    public static void Compose(ICoreClientAPI capi, GuiComposer composer, IInventory inventory, Action<object> send,
        Action<ElementBounds> setInset, Plan plan, bool vanity, ILogger logger)
    {
        try
        {
            Members m = members ?? throw new InvalidOperationException("Combat Overhaul's character tab members are not resolved.");
            composer.AddUixPanel(UixMachineDialogs.Bounds(plan.Tab.Container), key: ContainerKey);
            if (vanity)
            {
                ComposeVanity(capi, composer, setInset, plan, m);
            }
            else
            {
                ComposeCharacter(composer, inventory, send, setInset, plan);
            }
        }
        catch (Exception ex)
        {
            Fail(logger, ex);
            throw;
        }
    }

    private static void ComposeCharacter(GuiComposer composer, IInventory inventory, Action<object> send, Action<ElementBounds> setInset, Plan plan)
    {
        UixCombatOverhaulSlotFlags f = plan.Flags;
        UixCombatOverhaulTabGeometry t = plan.Tab;
        void Slot(int id, UixRect cell, string key, string? langKey = null)
        {
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { id }, UixMachineDialogs.Bounds(cell), key);
            if (langKey is not null)
            {
                composer.AddUixTooltip(key, Lang.Get(langKey), key: HintKeyPrefix + key);
            }
        }

        if (f.VanillaArmor)
        {
            int[] armor = UixCombatOverhaulCompat.ArmorSlotIds();
            Slot(armor[0], t.ArmorHead, UixCombatOverhaulCompat.ArmorHeadKey);
            Slot(armor[1], t.ArmorBody, UixCombatOverhaulCompat.ArmorBodyKey);
            Slot(armor[2], t.ArmorLegs, UixCombatOverhaulCompat.ArmorLegsKey);
        }
        if (f.Misc)
        {
            for (int i = 0; i < t.Misc.Length; i++)
            {
                Slot(UixCombatOverhaulCompat.MiscSlotId(plan.GearSlotsLastIndex, i), t.Misc[i], UixCombatOverhaulCompat.MiscSlotKey(i));
            }
        }
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCombatOverhaulCompat.LeftSlotIds(), UixMachineDialogs.Bounds(t.LeftSlots),
            UixCombatOverhaulCompat.LeftSlotsKey);
        ElementBounds well = UixMachineDialogs.Bounds(t.Well);
        composer.AddUixPanel(well, key: UixCharacterWindow.PreviewKey);
        setInset(well);
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCombatOverhaulCompat.RightSlotIds(), UixMachineDialogs.Bounds(t.RightSlots),
            UixCombatOverhaulCompat.RightSlotsKey);
        for (int i = 0; i < t.Gear.Length; i++)
        {
            if (f.Gear(i))
            {
                Slot(UixCombatOverhaulCompat.GearSlotId(plan.ArmorSlotsLastIndex, i), t.Gear[i], UixCombatOverhaulCompat.GearSlotKey(i),
                    UixCombatOverhaulCompat.GearLangKeys[i]);
            }
        }
        for (int i = 0; i < UixCombatOverhaulTabLayout.AttachmentSlots; i++)
        {
            if (f.Belt)
            {
                Slot(UixCombatOverhaulCompat.BeltSlotId(plan.ArmorSlotsLastIndex, i), t.Belt[i], UixCombatOverhaulCompat.BeltSlotKey(i),
                    UixCombatOverhaulCompat.BeltLangKeys[i]);
            }
        }
        for (int i = 0; i < UixCombatOverhaulTabLayout.AttachmentSlots; i++)
        {
            if (f.Backpack)
            {
                Slot(UixCombatOverhaulCompat.BackpackSlotId(plan.ArmorSlotsLastIndex, i), t.Backpack[i], UixCombatOverhaulCompat.BackpackSlotKey(i),
                    UixCombatOverhaulCompat.BackpackLangKeys[i]);
            }
        }
    }

    /// <summary>
    /// Their Vanity view natively: recolour, slot callbacks and slot filter exactly like their <c>ComposeVanityTab</c>, the model well, their
    /// "Hide backpack" toggle as a switch, and the scrolling vanity grid (pixel scroll, position kept for the session). No vanity inventory
    /// (theirs then draws nothing): the panel and the well only.
    /// </summary>
    private static void ComposeVanity(ICoreClientAPI capi, GuiComposer composer, Action<ElementBounds> setInset, Plan plan, Members m)
    {
        UixCombatOverhaulTabGeometry t = plan.Tab;
        ElementBounds well = UixMachineDialogs.Bounds(t.VanityWell);
        composer.AddUixPanel(well, key: UixCharacterWindow.PreviewKey);
        setInset(well);
        vanityCount = 0;
        if (capi.World.Player.InventoryManager.GetOwnInventory(UixCombatOverhaulCompat.VanityInventoryCode) is not InventoryBase inventory
            || !m.VanityInventory.IsInstanceOfType(inventory))
        {
            return;
        }
        m.RecolorSlots.Invoke(inventory, null);
        foreach (ItemSlot slot in inventory)
        {
            if (m.ClickableSlot.IsInstanceOfType(slot))
            {
                m.ClickableCallback.SetValue(slot, m.SlotClicked);
            }
        }
        int[] ids = UixCombatOverhaulCompat.VanitySlotIds(inventory.Count, m.DisableVanillaArmor.GetValue(null) is true, m.IsVanillaArmorSlot,
            m.IsModdedArmorSlot);
        vanityCount = ids.Length;

        // Theirs: a vanilla toggle button "Hide backpack" bound to the same two calls.
        float switchY = t.VanityToggle.Y + MathF.Floor((t.VanityToggle.Height - UixFormMetrics.SwitchHeight) / 2f);
        composer.AddUixSwitch(Lang.Get(UixCombatOverhaulCompat.HideBackpackLangKey), m.IsBackpackHidden(), hide => m.SetHideBackpack(hide),
            UixMachineDialogs.Bounds(t.VanityToggle with { Y = switchY, Height = UixFormMetrics.SwitchHeight }), key: HideBackpackKey);

        int count = ids.Length;
        float clipHeight = t.VanityClip.Height;
        Action<object> send = packet => capi.Network.SendPacketClient(packet);
        float gridHeight = UixSlotGridDialogLayout.RowsFor(count, UixCombatOverhaulTabLayout.VanityColumns) * UixSlotGridDialogLayout.Pitch;
        composer.AddUixScrollbar(value => ApplyVanityScroll(composer, count, clipHeight, value), UixMachineDialogs.Bounds(t.VanityScrollbar),
                UixCombatOverhaulCompat.VanityScrollbarKey)
            .BeginClip(UixMachineDialogs.Bounds(t.VanityClip))
            .AddUixItemSlotGrid(inventory, send, UixCombatOverhaulTabLayout.VanityColumns, ids,
                ElementBounds.Fixed(0, 0, t.VanityClip.Width, gridHeight), UixCombatOverhaulCompat.VanitySlotsKey)
            .EndClip();
    }

    /// <summary>After the window composed with the Vanity view: the scrollbar's range and the remembered scroll position (an inert track when it fits).</summary>
    public static void AfterCompose(GuiComposer composer, Plan plan)
    {
        if (composer.GetElement(UixCombatOverhaulCompat.VanityScrollbarKey) is not GuiElementScrollbar scrollbar)
        {
            return;
        }
        float clip = plan.Tab.VanityClip.Height;
        float content = UixCombatOverhaulTabLayout.VanityContentHeight(vanityCount);
        if (content <= clip)
        {
            scrollbar.SetHeights(clip, clip);
            return;
        }
        scrollbar.SetHeights(clip, content);
        float clamped = UixCombatOverhaulTabLayout.ClampVanityScroll(vanityScroll, vanityCount, clip);
        if (clamped > 0f)
        {
            scrollbar.CurrentYPosition = clamped;
            scrollbar.TriggerChanged();
        }
    }

    private static void ApplyVanityScroll(GuiComposer composer, int count, float clipHeight, float value)
    {
        if (composer.GetElement(UixCombatOverhaulCompat.VanitySlotsKey) is not GuiElementItemSlotGridBase grid)
        {
            return;
        }
        float offset = UixCombatOverhaulTabLayout.ClampVanityScroll(value, count, clipHeight);
        vanityScroll = offset;
        grid.Bounds.fixedY = -offset;
        grid.Bounds.CalcWorldBounds();
    }

    /// <summary>Whether only their patch is on <c>ComposeCharacterTab</c> (<see cref="UixCombatOverhaulCompat.OnlyTheirPatches"/>); else one Notification per owner set.</summary>
    private static bool OnlyTheirPatches(ILogger logger)
    {
        if (UixCharacterWindow.CharacterTabMethod is not { } method || Harmony.GetPatchInfo(method) is not { } info)
        {
            return false;
        }
        Patch[] patches = info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers).Concat(info.Transpilers).Concat(info.InnerPrefixes)
            .Concat(info.InnerPostfixes).ToArray();
        if (UixCombatOverhaulCompat.OnlyTheirPatches(patches.Select(p => ((string?)p.owner, p.PatchMethod?.DeclaringType?.FullName))))
        {
            return true;
        }
        string[] others = patches.Where(p => p.PatchMethod?.DeclaringType?.FullName != UixCombatOverhaulCompat.TabPatchTypeName
                && !UixBypassedHooks.IsOwn(p.owner)).Select(p => p.owner ?? "?").Distinct().OrderBy(o => o, StringComparer.Ordinal).ToArray();
        if (others.Length > 0 && Log.TryReport("others|" + string.Join("|", others)))
        {
            logger.Notification("[BetterUIX] Character window: {0} also patch GuiDialogCharacter.ComposeCharacterTab, so {1}'s Character tab is "
                + "not rebuilt natively (that would skip their patches); it is shown as {1} draws it.", string.Join(", ", others),
                UixCombatOverhaulCompat.ModId);
        }
        return false;
    }

    /// <summary>Resolves their members once per session in the mod's own assembly; a missing one: one Warning (their version), then null.</summary>
    private static Members? Resolve(ICoreClientAPI capi, ILogger logger)
    {
        lock (Gate)
        {
            if (resolved)
            {
                return members;
            }
            resolved = true;
            var missing = new MissingMember();
            try
            {
                members = TryResolve(capi, missing);
            }
            catch (Exception ex)
            {
                members = null;
                missing.Name ??= "(resolving failed: " + ex.Message + ")";
            }
            if (members is null)
            {
                logger.Warning("{0}", UixCombatOverhaulCompat.MissingMemberMessage(ModCompat.VersionOf(UixCombatOverhaulCompat.ModId),
                    missing.Name ?? "?", UixVanillaUiConfigJson.ReplaceCombatOverhaulCharacterTabKey, VanillaUiConfig.FileName));
            }
            return members;
        }
    }

    /// <summary>The first member <see cref="TryResolve"/> did not find.</summary>
    private sealed class MissingMember
    {
        public string? Name;
    }

    private static Members? TryResolve(ICoreClientAPI capi, MissingMember missing)
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Assembly? assembly = capi.ModLoader.GetMod(UixCombatOverhaulCompat.ModId)?.Systems?.FirstOrDefault()?.GetType().Assembly;
        if (assembly is null)
        {
            missing.Name = "its mod assembly";
            return null;
        }
        Type? Find(string name)
        {
            Type? type = assembly.GetType(name, throwOnError: false);
            missing.Name ??= type is null ? name : null;
            return type;
        }
        T? Need<T>(T? value, string name) where T : class
        {
            missing.Name ??= value is null ? name : null;
            return value;
        }

        Type? tab = Find(UixCombatOverhaulCompat.TabPatchTypeName);
        Type? armor = Find(UixCombatOverhaulCompat.ArmorInventoryTypeName);
        Type? vanity = Find(UixCombatOverhaulCompat.VanityInventoryTypeName);
        Type? clickable = Find(UixCombatOverhaulCompat.ClickableSlotTypeName);
        if (tab is null || armor is null || vanity is null || clickable is null)
        {
            return null;
        }
        string T(string member) => tab.Name + "." + member;
        string A(string member) => armor.Name + "." + member;

        PropertyInfo? status = Need(tab.GetProperty(UixCombatOverhaulCompat.SlotsStatusPropertyName, Static), T(UixCombatOverhaulCompat.SlotsStatusPropertyName));
        PropertyInfo? vanityEnabled = Need(tab.GetProperty(UixCombatOverhaulCompat.VanityTabEnabledPropertyName, Static),
            T(UixCombatOverhaulCompat.VanityTabEnabledPropertyName));
        MethodInfo? hidden = Need(tab.GetMethod(UixCombatOverhaulCompat.IsBackpackHiddenMethodName, Static, Type.EmptyTypes),
            T(UixCombatOverhaulCompat.IsBackpackHiddenMethodName));
        MethodInfo? setHide = Need(tab.GetMethod(UixCombatOverhaulCompat.SetHideBackpackMethodName, Static, new[] { typeof(bool) }),
            T(UixCombatOverhaulCompat.SetHideBackpackMethodName));
        MethodInfo? clicked = Need(tab.GetMethod(UixCombatOverhaulCompat.OnSlotClickedMethodName, Static), T(UixCombatOverhaulCompat.OnSlotClickedMethodName));
        PropertyInfo? callback = Need(clickable.GetProperty(UixCombatOverhaulCompat.OnSlotClickedPropertyName),
            clickable.Name + "." + UixCombatOverhaulCompat.OnSlotClickedPropertyName);
        FieldInfo? disable = Need(armor.GetField(UixCombatOverhaulCompat.DisableVanillaArmorFieldName, Static), A(UixCombatOverhaulCompat.DisableVanillaArmorFieldName));
        FieldInfo? armorLast = Need(armor.GetField(UixCombatOverhaulCompat.ArmorSlotsLastIndexFieldName, Static), A(UixCombatOverhaulCompat.ArmorSlotsLastIndexFieldName));
        FieldInfo? gearLast = Need(armor.GetField(UixCombatOverhaulCompat.GearSlotsLastIndexFieldName, Static), A(UixCombatOverhaulCompat.GearSlotsLastIndexFieldName));
        MethodInfo? isVanilla = Need(armor.GetMethod(UixCombatOverhaulCompat.IsVanillaArmorSlotMethodName, Static, new[] { typeof(int) }),
            A(UixCombatOverhaulCompat.IsVanillaArmorSlotMethodName));
        MethodInfo? isModded = Need(armor.GetMethod(UixCombatOverhaulCompat.IsModdedArmorSlotMethodName, Static, new[] { typeof(int) }),
            A(UixCombatOverhaulCompat.IsModdedArmorSlotMethodName));
        MethodInfo? recolor = Need(vanity.GetMethod(UixCombatOverhaulCompat.RecolorSlotsMethodName, BindingFlags.Instance | BindingFlags.Public,
            Type.EmptyTypes), vanity.Name + "." + UixCombatOverhaulCompat.RecolorSlotsMethodName);
        if (status is null || vanityEnabled is null || hidden is null || setHide is null || clicked is null || callback is null || disable is null
            || armorLast is null || gearLast is null || isVanilla is null || isModded is null || recolor is null)
        {
            return null;
        }
        if (vanityEnabled.PropertyType != typeof(bool) || disable.FieldType != typeof(bool) || armorLast.FieldType != typeof(int)
            || gearLast.FieldType != typeof(int) || !callback.CanWrite)
        {
            missing.Name = "the expected member types";
            return null;
        }
        var flags = new PropertyInfo[UixCombatOverhaulCompat.SlotsStatusPropertyNames.Count];
        for (int i = 0; i < flags.Length; i++)
        {
            string name = UixCombatOverhaulCompat.SlotsStatusPropertyNames[i];
            PropertyInfo? flag = status.PropertyType.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (flag is null || flag.PropertyType != typeof(bool))
            {
                missing.Name = status.PropertyType.Name + "." + name;
                return null;
            }
            flags[i] = flag;
        }
        Delegate slotClicked;
        try
        {
            slotClicked = Delegate.CreateDelegate(callback.PropertyType, clicked);
        }
        catch (ArgumentException)
        {
            missing.Name = T(UixCombatOverhaulCompat.OnSlotClickedMethodName) + " (signature)";
            return null;
        }
        return new Members
        {
            TabPatch = tab,
            SlotsStatus = status,
            StatusFlags = flags,
            VanityTabEnabled = vanityEnabled,
            IsBackpackHidden = (System.Func<bool>)Delegate.CreateDelegate(typeof(System.Func<bool>), hidden),
            SetHideBackpack = (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), setHide),
            ClickableSlot = clickable,
            ClickableCallback = callback,
            SlotClicked = slotClicked,
            DisableVanillaArmor = disable,
            ArmorSlotsLastIndex = armorLast,
            GearSlotsLastIndex = gearLast,
            IsVanillaArmorSlot = (System.Func<int, bool>)Delegate.CreateDelegate(typeof(System.Func<int, bool>), isVanilla),
            IsModdedArmorSlot = (System.Func<int, bool>)Delegate.CreateDelegate(typeof(System.Func<int, bool>), isModded),
            VanityInventory = vanity,
            RecolorSlots = recolor,
        };
    }

    /// <summary>
    /// The native tab failed: off for the session (their tab is hosted, or the window yields, from the next compose on); one Warning. Never
    /// throws.
    /// </summary>
    public static void Fail(ILogger logger, Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        vanityShown = false;
        try
        {
            VanillaUiHost.InvalidateCompat(UixCompatFeatures.ReplaceCharacterDialog);
            logger.Warning("[BetterUIX] Character window: BetterUIX's native version of {0}'s Character tab failed; showing that mod's own tab for "
                + "this session: {1}", UixCombatOverhaulCompat.ModId, ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
        }
        catch (Exception)
        {
            // Logging must never take the game down.
        }
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            members = null;
            resolved = false;
        }
        failed = false;
        vanityShown = false;
        vanityScroll = 0f;
        vanityCount = 0;
        Log.Reset();
    }
}
