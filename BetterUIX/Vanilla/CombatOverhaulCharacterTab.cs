using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
/// (<see cref="Applies"/>), the character window draws that tab itself instead of hosting the mod's prefix: the same slots as theirs
/// (vanilla armour while not disabled, misc, left / right gear columns, 6 gear slots, 4 belt and 4 backpack attachment slots; each optional
/// group only while their <c>SlotsStatus</c> says it exists), bound to the character inventory with the dialog's own <c>SendInvPacket</c> and
/// their element keys, as <see cref="UixItemSlotGrid"/>s on one uniform grid in a panel (<see cref="UixCombatOverhaulTabLayout"/>); their hover
/// labels (their lang keys) are <see cref="UixTooltip"/>s; the model well is the dialog's <c>insetSlotBounds</c> (vanilla keeps drawing and
/// rotating the player there).
/// <para>
/// No Vanity view (their "to vanity tab" button is not drawn): checked in overhaulliblegacycompat 1.2.18, the mod never registers its
/// <c>VanityInventory</c> (<c>CombatOverhaulSystem.cs:184-199</c> registers only "character" and "backpack"), so its vanity inventory is always
/// null and the feature does nothing in the source mod, whatever <c>VanityTabEnabled</c> says. Revisit only if a later version registers it.
/// </para>
/// Their prefix is honoured by the yield policy while this applies (<see cref="Register"/>); a missing member logs one Warning (with their
/// version) and their own tab is hosted (<see cref="CharacterTabHosting"/>) or, with hosting off, the window yields as before; a compose
/// failure turns the native tab off for the session (<see cref="Fail"/>).
/// </summary>
internal static class CombatOverhaulCharacterTab
{
    /// <summary>The panel holding the tab.</summary>
    public const string ContainerKey = "betteruix-co-container";

    private const string HintKeyPrefix = "betteruix-co-hint-";

    /// <summary>Everything of theirs the native tab reads or calls, resolved in their assembly.</summary>
    private sealed class Members
    {
        public required Type TabPatch { get; init; }
        public required PropertyInfo SlotsStatus { get; init; }
        public required PropertyInfo[] StatusFlags { get; init; }
        public required FieldInfo DisableVanillaArmor { get; init; }
        public required FieldInfo ArmorSlotsLastIndex { get; init; }
        public required FieldInfo GearSlotsLastIndex { get; init; }
    }

    /// <summary>One compose's decision: the slot groups, the window and the tab geometry.</summary>
    internal sealed record Plan(UixCombatOverhaulSlotFlags Flags, int ArmorSlotsLastIndex, int GearSlotsLastIndex,
        UixCharacterDialogGeometry Window, UixCombatOverhaulTabGeometry Tab);

    private static readonly object Gate = new();
    private static readonly UixBypassedHookLog Log = new();
    private static Members? members;
    private static bool resolved;
    private static volatile bool failed;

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
            (UixCharacterDialogGeometry window, UixCombatOverhaulTabGeometry tab) =
                UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, showArmorSlots, flags);
            return new Plan(flags, (int)m.ArmorSlotsLastIndex.GetValue(null)!, (int)m.GearSlotsLastIndex.GetValue(null)!, window, tab);
        }
        catch (Exception ex)
        {
            Fail(logger, ex);
            return null;
        }
    }

    /// <summary>
    /// Adds the tab to <paramref name="composer"/> at <paramref name="plan"/>'s geometry. A failure turns the native tab off for the session
    /// (<see cref="Fail"/>) and is rethrown (the caller's fallback rebuilds vanilla).
    /// </summary>
    public static void Compose(GuiComposer composer, IInventory inventory, Action<object> send, Action<ElementBounds> setInset, Plan plan,
        ILogger logger)
    {
        try
        {
            _ = members ?? throw new InvalidOperationException("Combat Overhaul's character tab members are not resolved.");
            composer.AddUixPanel(UixMachineDialogs.Bounds(plan.Tab.Container), key: ContainerKey);
            ComposeCharacter(composer, inventory, send, setInset, plan);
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
        if (tab is null || armor is null)
        {
            return null;
        }
        string T(string member) => tab.Name + "." + member;
        string A(string member) => armor.Name + "." + member;

        PropertyInfo? status = Need(tab.GetProperty(UixCombatOverhaulCompat.SlotsStatusPropertyName, Static), T(UixCombatOverhaulCompat.SlotsStatusPropertyName));
        FieldInfo? disable = Need(armor.GetField(UixCombatOverhaulCompat.DisableVanillaArmorFieldName, Static), A(UixCombatOverhaulCompat.DisableVanillaArmorFieldName));
        FieldInfo? armorLast = Need(armor.GetField(UixCombatOverhaulCompat.ArmorSlotsLastIndexFieldName, Static), A(UixCombatOverhaulCompat.ArmorSlotsLastIndexFieldName));
        FieldInfo? gearLast = Need(armor.GetField(UixCombatOverhaulCompat.GearSlotsLastIndexFieldName, Static), A(UixCombatOverhaulCompat.GearSlotsLastIndexFieldName));
        if (status is null || disable is null || armorLast is null || gearLast is null)
        {
            return null;
        }
        if (disable.FieldType != typeof(bool) || armorLast.FieldType != typeof(int) || gearLast.FieldType != typeof(int))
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
        return new Members
        {
            TabPatch = tab,
            SlotsStatus = status,
            StatusFlags = flags,
            DisableVanillaArmor = disable,
            ArmorSlotsLastIndex = armorLast,
            GearSlotsLastIndex = gearLast,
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
        Log.Reset();
    }
}
