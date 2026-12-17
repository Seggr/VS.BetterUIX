using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// BetterUIX's native version of Overhaul lib legacy compat's Armor character tab (<see cref="UixCombatOverhaulArmorCompat"/>; built against
/// overhaulliblegacycompat 1.2.18). Not a workaround (the mod does nothing wrong) and not a yield: while that mod is loaded,
/// <see cref="UixVanillaUiConfig.ReplaceCombatOverhaulArmorTab"/> is on, every member below resolves in the mod's own assembly, the current tab's
/// handler is their <c>GuiDialogPatches.composeArmorTab</c> (matched by method, not by tab index) and no other mod patches it
/// (<see cref="TryPlan"/>), the character window draws the tab itself instead of hosting their handler:
/// <list type="bullet">
/// <item>in the window's tab viewport (<see cref="UixCharacterDialogLayout.Viewport"/>, the scroll view under <see cref="UixCharacterWindow.ScrollKey"/>,
/// vertical only: the panel is exactly the content's width, <see cref="UixCombatOverhaulArmorTabLayout"/>), a panel with their attack tier
/// slider (0..12, their private static <c>_currentAttackTier</c>, read and written so the choice is shared with their tab), their mode button
/// (cycles their private static <c>_calculationType</c>), the legends and zone labels (their lang keys and hover texts), one
/// <see cref="UixItemSlotGrid"/> per armour slot of the player's <c>ArmorInventory</c> (their slot ids through their own
/// <c>IndexFromArmorType</c>, sent through the client network like theirs; their unavailable-slot tint and their render postfix's highlight keep
/// working on our slots) and the three stat columns, computed with their public <c>PlayerDamageModelBehavior.GetDamageReductionFactor</c> and
/// formatted exactly like their <c>SetStatsValues</c> (<see cref="UixCombatOverhaulArmorCompat.FormatStats"/>);</item>
/// <item>the stats refresh on the slider, the mode button and their inventory's <c>OnSlotModified</c> (subscribed while the tab is shown,
/// <see cref="Detach"/> on every rebuild and on close).</item>
/// </list>
/// A missing member logs one Warning (with their version) and their tab is hosted as before; a foreign patch on their handler logs one
/// Notification per owner set and hosts it; a compose or refresh failure turns the native tab off for the session (<see cref="Fail"/>) and the
/// window hosts their tab (the same compose is rebuilt hosted).
/// </summary>
internal static class CombatOverhaulArmorTab
{
    /// <summary>The panel holding the tab.</summary>
    public const string ContainerKey = "betteruix-coarmor-container";

    /// <summary>The attack tier slider (a <see cref="UixSlider"/>).</summary>
    public const string SliderKey = "betteruix-coarmor-tier";

    /// <summary>The mode button (a <see cref="UixButton"/>).</summary>
    public const string ModeKey = "betteruix-coarmor-mode";

    private const string KeyPrefix = "betteruix-coarmor-";
    private const string GuardBeginKey = "betteruix-coarmor-guard-begin";
    private const string GuardEndKey = "betteruix-coarmor-guard-end";

    /// <summary>Everything of theirs the native tab reads or calls, resolved in their assembly.</summary>
    private sealed class Members
    {
        public required MethodInfo Compose { get; init; }
        public required FieldInfo Tier { get; init; }
        public required FieldInfo Mode { get; init; }
        public required Type ModeType { get; init; }
        public required Type ArmorInventory { get; init; }
        public required FieldInfo DisableVanillaArmor { get; init; }
        public required MethodInfo IndexFromArmorType { get; init; }
        public required Type ArmorLayers { get; init; }
        public required Type DamageZone { get; init; }
        public required EventInfo SlotModified { get; init; }
        public required MethodInfo DamageReduction { get; init; }

        /// <summary>Their private callees of <c>composeArmorTab</c> the native tab skips (bypass report; a missing one is just not checked).</summary>
        public required MethodBase?[] Callees { get; init; }
    }

    /// <summary>One compose's decision: the player's armour inventory the tab binds to.</summary>
    internal sealed record Plan(IInventory Inventory);

    /// <summary>The shown tab's live parts (stats texts, mode button) and its inventory subscription.</summary>
    private sealed class Live
    {
        public Live(Members m, IPlayer player, object inventory, UixStaticText[] stats, UixButton mode)
        {
            M = m;
            Player = player;
            Inventory = inventory;
            Stats = stats;
            ModeButton = mode;
        }

        public Members M { get; }
        public IPlayer Player { get; }
        public object Inventory { get; }
        public UixStaticText[] Stats { get; }
        public UixButton ModeButton { get; }
        public Delegate? Handler { get; set; }

        /// <summary>Their <c>SlotModifiedDelegate(bool itemChanged, bool durabilityChanged, bool isArmorSlot)</c>: recompute the stats.</summary>
        public void OnSlotModified(bool itemChanged, bool durabilityChanged, bool isArmorSlot)
        {
            if (!ReferenceEquals(live, this))
            {
                return;
            }
            try
            {
                Refresh(this);
            }
            catch (Exception ex)
            {
                Fail(VanillaUiHost.Current?.Logger, ex);
            }
        }
    }

    private static readonly object Gate = new();
    private static readonly UixBypassedHookLog Log = new();
    private static readonly UixBypassedHookLog BypassLog = new();
    private static readonly ConditionalWeakTable<GuiDialogCharacter, object> ClosedHooked = new();
    private static Members? members;
    private static bool resolved;
    private static volatile bool failed;
    private static Live? live;

    // Vanilla helpers their composeArmorTab calls (skipped with the native tab; a missing one is just not checked).
    private static readonly MethodInfo?[] VanillaCallees =
    {
        AccessTools.Method(typeof(GuiElementInsetHelper), nameof(GuiElementInsetHelper.AddInset),
            new[] { typeof(GuiComposer), typeof(ElementBounds), typeof(int), typeof(float) }),
        AccessTools.Method(typeof(GuiElementDynamicTextHelper), nameof(GuiElementDynamicTextHelper.AddDynamicText),
            new[] { typeof(GuiComposer), typeof(string), typeof(CairoFont), typeof(ElementBounds), typeof(string) }),
        AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddHoverText),
            new[] { typeof(GuiComposer), typeof(string), typeof(CairoFont), typeof(int), typeof(ElementBounds), typeof(string) }),
        AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddSlider),
            new[] { typeof(GuiComposer), typeof(ActionConsumable<int>), typeof(ElementBounds), typeof(string) }),
        AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddButton),
            new[] { typeof(GuiComposer), typeof(string), typeof(ActionConsumable), typeof(ElementBounds), typeof(CairoFont), typeof(EnumButtonStyle),
                typeof(string) }),
        AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddItemSlotGrid),
            new[] { typeof(GuiComposer), typeof(IInventory), typeof(Action<object>), typeof(int), typeof(int[]), typeof(ElementBounds), typeof(string) }),
        AccessTools.Method(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddVerticalScrollbar),
            new[] { typeof(GuiComposer), typeof(Action<float>), typeof(ElementBounds), typeof(string) }),
    };

    /// <summary>Whether the native tab failed this session (it is off; their tab is hosted).</summary>
    public static bool HasFailed => failed;

    /// <summary>
    /// The native tab's plan when <paramref name="handler"/> (the current tab's handler) is their <c>composeArmorTab</c> and the native tab
    /// applies: switch on, mod loaded, not failed, members resolved, no foreign patch on their handler (else one Notification per owner set),
    /// their vanilla-armour switch set (else their handler draws nothing: hosted, so it stays theirs) and the player's character inventory their
    /// <c>ArmorInventory</c>. Null: host their handler as before. Never throws.
    /// </summary>
    public static Plan? TryPlan(ICoreClientAPI capi, ILogger logger, Action<GuiComposer> handler)
    {
        try
        {
            if (failed || !IsTheirHandler(handler) || VanillaUiHost.Current?.Config.ReplaceCombatOverhaulArmorTab != true
                || !ModCompat.IsActive(UixCombatOverhaulArmorCompat.ModId) || Resolve(capi, logger) is not { } m
                || handler.Method.MethodHandle != m.Compose.MethodHandle || !NoForeignPatches(m, logger)
                || m.DisableVanillaArmor.GetValue(null) is not true)
            {
                return null;
            }
            IInventory? inventory = capi.World.Player?.InventoryManager.GetOwnInventory(UixCombatOverhaulArmorCompat.CharacterInventoryCode);
            return inventory is not null && m.ArmorInventory.IsInstanceOfType(inventory) ? new Plan(inventory) : null;
        }
        catch (Exception ex)
        {
            Fail(logger, ex);
            return null;
        }
    }

    /// <summary>Whether <paramref name="handler"/> is declared as their tab handler (by name: cheap, before anything is resolved).</summary>
    private static bool IsTheirHandler(Action<GuiComposer> handler)
    {
        MethodInfo method = handler.Method;
        return method.Name == UixCombatOverhaulArmorCompat.ComposeMethodName
            && method.DeclaringType?.FullName == UixCombatOverhaulArmorCompat.GuiPatchesTypeName;
    }

    /// <summary>
    /// Adds the tab to <paramref name="composer"/> for the window geometry <paramref name="g"/>: the scroll view over the tab viewport (key
    /// <see cref="UixCharacterWindow.ScrollKey"/>, vertical only), between two <see cref="HostedInputGuard"/>s, the panel and its elements, then
    /// the first stats and the inventory subscription (released on <see cref="Detach"/>, also when <paramref name="dialog"/> closes). A failure
    /// turns the native tab off for the session (<see cref="Fail"/>) and is rethrown (the caller rebuilds the window with their tab hosted).
    /// </summary>
    public static void Compose(GuiDialogCharacter dialog, ICoreClientAPI capi, GuiComposer composer, Plan plan, UixCharacterDialogGeometry g,
        ILogger logger)
    {
        try
        {
            Members m = members ?? throw new InvalidOperationException("Combat Overhaul's armor tab members are not resolved.");
            ComposeTab(dialog, capi, composer, plan, g, m);
        }
        catch (Exception ex)
        {
            Fail(logger, ex);
            throw;
        }
    }

    private static void ComposeTab(GuiDialogCharacter dialog, ICoreClientAPI capi, GuiComposer composer, Plan plan, UixCharacterDialogGeometry g,
        Members m)
    {
        string tierText = Lang.Get(UixCombatOverhaulArmorCompat.TierLangKey);
        string bodyParts = Lang.Get(UixCombatOverhaulArmorCompat.LegendLeftLangKey);
        string layers = Lang.Get(UixCombatOverhaulArmorCompat.LegendMiddleLangKey);
        IReadOnlyList<string> damage = UixCombatOverhaulArmorCompat.SplitDamageLegend(Lang.Get(UixCombatOverhaulArmorCompat.LegendRightLangKey));
        string[] zones = UixCombatOverhaulArmorCompat.ZoneLangKeys.Select(k => Lang.Get(k)).ToArray();
        UixCombatOverhaulDamageMode mode = ReadMode(m);
        int tier = UixCombatOverhaulArmorCompat.ClampTier(ReadTier(m));

        // Measured at the fonts actually drawn (UixRowFit convention): the button at its widest mode, so it keeps its width while cycling.
        float labelColumn = zones.Append(bodyParts).Max(z => (float)UixLabel.Measure(z, UixTextSize.Sm).Width);
        float button = UixCombatOverhaulArmorCompat.Modes
            .Max(mo => (float)UixButton.MeasureWidth(Lang.Get(UixCombatOverhaulArmorCompat.ModeLangKey(mo)), null, UixButtonSize.Sm));
        var measures = new UixCombatOverhaulArmorMeasures((float)UixLabel.Measure(tierText, UixTextSize.Sm).Width, button, labelColumn);
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, measures);

        ElementBounds viewport = UixMachineDialogs.Bounds(UixCharacterDialogLayout.Viewport(g));
        composer.BeginUixScroll(viewport, UixCombatOverhaulArmorTabLayout.ScrollContentHeight(g, t), UixCharacterWindow.ScrollKey);
        var view = (UixScrollView)composer.GetElement(UixCharacterWindow.ScrollKey);
        // Vertical only (HorizontalScroll stays off: the panel is the content's width); the thumb sits in the viewport's overhang.
        view.VerticalBarSpace = 0f;
        (HostedInputGuard guardBegin, HostedInputGuard guardEnd) = HostedInputGuard.Pair(capi, viewport, view);
        composer.AddInteractiveElement(guardBegin, GuardBeginKey);

        composer.AddUixPanel(UixMachineDialogs.Bounds(t.Panel), key: ContainerKey);

        // Header: attack tier (their hint on the label), slider, mode button (every mode's hint on hover).
        AddText(composer, tierText, t.TierLabel, UixFormStyles.LabelClass, EnumTextOrientation.Left, KeyPrefix + "tier-label",
            Lang.Get(UixCombatOverhaulArmorCompat.TierHintLangKey));
        composer.AddUixSlider(UixCombatOverhaulArmorCompat.MinTier, UixCombatOverhaulArmorCompat.MaxTier, tier, OnTierChanged,
            UixMachineDialogs.Bounds(t.TierSlider), UixCombatOverhaulArmorCompat.TierStep, "{v}", UixSliderTooltip.Auto,
            UixCombatOverhaulArmorTabLayout.TierValueWidth, key: SliderKey);
        var modeButton = new UixButton(capi, Lang.Get(UixCombatOverhaulArmorCompat.ModeLangKey(mode)), OnModeClicked,
            UixMachineDialogs.Bounds(t.ModeButton), UixButtonVariant.Secondary, UixButtonSize.Sm);
        composer.AddInteractiveElement(modeButton, ModeKey);
        composer.AddUixTooltip(ModeKey, UixCombatOverhaulArmorCompat.ModeHoverText(UixCombatOverhaulArmorCompat.Modes
            .Select(mo => Lang.Get(UixCombatOverhaulArmorCompat.ModeHintLangKey(mo)))), key: KeyPrefix + "mode-hint");

        // Legends (muted, centred over their columns; their hover texts).
        AddText(composer, bodyParts, t.BodyPartsLegend, UixFormStyles.LabelMutedClass, EnumTextOrientation.Center, KeyPrefix + "legend-body",
            Lang.Get(UixCombatOverhaulArmorCompat.LegendLeftHintLangKey));
        AddText(composer, layers, t.LayersLegend, UixFormStyles.LabelMutedClass, EnumTextOrientation.Center, KeyPrefix + "legend-layers",
            Lang.Get(UixCombatOverhaulArmorCompat.LegendMiddleHintLangKey));
        string damageHint = Lang.Get(UixCombatOverhaulArmorCompat.LegendRightHintLangKey);
        if (damage.Count == UixCombatOverhaulArmorCompat.StatColumns)
        {
            for (int i = 0; i < damage.Count; i++)
            {
                AddText(composer, damage[i], t.DamageLegends[i], UixFormStyles.LabelMutedClass, EnumTextOrientation.Center,
                    KeyPrefix + "legend-damage-" + i, damageHint);
            }
        }
        else
        {
            AddText(composer, damage[0], t.DamageLegendSpan, UixFormStyles.LabelMutedClass, EnumTextOrientation.Center, KeyPrefix + "legend-damage",
                damageHint);
        }

        // One row per zone: label (right-aligned like theirs), the Outer / Middle / Skin slots, the three stats (centred).
        Action<object> send = packet => capi.Network.SendPacketClient(packet);
        var stats = new UixStaticText[UixCombatOverhaulArmorCompat.Zones * UixCombatOverhaulArmorCompat.StatColumns];
        for (int zone = 0; zone < UixCombatOverhaulArmorCompat.Zones; zone++)
        {
            AddText(composer, zones[zone], t.ZoneLabels[zone], UixFormStyles.LabelClass, EnumTextOrientation.Right, KeyPrefix + "zone-" + zone, null);
            object zoneValue = Enum.ToObject(m.DamageZone, UixCombatOverhaulArmorCompat.ZoneFlag(zone));
            for (int column = 0; column < UixCombatOverhaulArmorCompat.Layers; column++)
            {
                object layer = Enum.ToObject(m.ArmorLayers, UixCombatOverhaulArmorCompat.ColumnLayerFlag(column));
                int id = (int)m.IndexFromArmorType.Invoke(null, new[] { layer, zoneValue })!;
                composer.AddUixItemSlotGrid(plan.Inventory, send, 1, new[] { id }, UixMachineDialogs.Bounds(t.Slot(zone, column)),
                    KeyPrefix + "slot-" + id);
            }
            for (int column = 0; column < UixCombatOverhaulArmorCompat.StatColumns; column++)
            {
                stats[zone * UixCombatOverhaulArmorCompat.StatColumns + column] = AddText(composer, "", t.Stat(zone, column), UixFormStyles.LabelClass,
                    EnumTextOrientation.Center, KeyPrefix + "stat-" + zone + "-" + column, null);
            }
        }

        composer.AddInteractiveElement(guardEnd, GuardEndKey);
        composer.EndUixScroll();

        var shown = new Live(m, capi.World.Player, plan.Inventory, stats, modeButton);
        Refresh(shown);
        Attach(dialog, shown);
    }

    /// <summary>A <see cref="UixStaticText"/> (one ellipsized line, full text on hover) in <paramref name="styleClass"/>; with a hint: its tooltip.</summary>
    private static UixStaticText AddText(GuiComposer composer, string text, UixRect rect, string styleClass, EnumTextOrientation orientation, string key,
        string? hint)
    {
        var label = new UixStaticText(composer.Api, text, UixMachineDialogs.Bounds(rect), UixTextSize.Sm, styleClass: styleClass, wrap: false)
        {
            Orientation = orientation,
        };
        composer.AddInteractiveElement(label, key);
        if (!string.IsNullOrWhiteSpace(hint))
        {
            composer.AddUixTooltip(key, UixSettingsText.StripVtml(hint), key: key + "-hint");
        }
        return label;
    }

    /// <summary>After the window composed with the tab: the scroll position remembered for <paramref name="tabKey"/> restored at once.</summary>
    public static void AfterCompose(GuiComposer composer, UixCharacterDialogGeometry g, string tabKey)
    {
        if (composer.GetElement(UixCharacterWindow.ScrollKey) is not UixScrollView view)
        {
            return;
        }
        UixRect viewport = UixCharacterDialogLayout.Viewport(g);
        float offset = UixScrollLogic.Clamp(CharacterTabHosting.RememberedScroll(tabKey).Y, (float)view.ContentHeight, viewport.Height);
        view.ScrollTo(offset, animate: false);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        view.ContentBounds.fixedY = -UixPixel.RoundHalfUp(offset * scale) / scale;
        view.ContentBounds.CalcWorldBounds();
    }

    private static void OnTierChanged(float value)
    {
        if (live is not { } shown)
        {
            return;
        }
        try
        {
            int tier = UixCombatOverhaulArmorCompat.TierFromSlider(value);
            if (tier == ReadTier(shown.M))
            {
                return;
            }
            shown.M.Tier.SetValue(null, tier);
            Refresh(shown);
        }
        catch (Exception ex)
        {
            Fail(VanillaUiHost.Current?.Logger, ex);
        }
    }

    private static bool OnModeClicked()
    {
        if (live is not { } shown)
        {
            return false;
        }
        try
        {
            UixCombatOverhaulDamageMode next = UixCombatOverhaulArmorCompat.NextMode(ReadMode(shown.M));
            shown.M.Mode.SetValue(null, Enum.ToObject(shown.M.ModeType, (int)next));
            shown.ModeButton.Text = Lang.Get(UixCombatOverhaulArmorCompat.ModeLangKey(next));
            Refresh(shown);
        }
        catch (Exception ex)
        {
            Fail(VanillaUiHost.Current?.Logger, ex);
        }
        return true;
    }

    /// <summary>Their attack tier (<c>_currentAttackTier</c>).</summary>
    private static int ReadTier(Members m) => m.Tier.GetValue(null) is int tier ? tier : UixCombatOverhaulArmorCompat.DefaultTier;

    /// <summary>Their mode (<c>_calculationType</c>; an unknown value reads as Armor protection).</summary>
    private static UixCombatOverhaulDamageMode ReadMode(Members m)
        => m.Mode.GetValue(null) is { } value ? UixCombatOverhaulArmorCompat.ModeFromValue(Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture))
            : UixCombatOverhaulDamageMode.OnlyArmor;

    /// <summary>Every stat text from their <c>GetDamageReductionFactor</c> at their current tier and mode (their <c>SetStatsValues</c>).</summary>
    private static void Refresh(Live shown)
    {
        Members m = shown.M;
        int tier = UixCombatOverhaulArmorCompat.ClampTier(ReadTier(m));
        UixCombatOverhaulDamageMode mode = ReadMode(m);
        object calc = Enum.ToObject(m.ModeType, (int)mode);
        var factors = new float[UixCombatOverhaulArmorCompat.StatColumns];
        for (int zone = 0; zone < UixCombatOverhaulArmorCompat.Zones; zone++)
        {
            object zoneValue = Enum.ToObject(m.DamageZone, UixCombatOverhaulArmorCompat.ZoneFlag(zone));
            for (int column = 0; column < factors.Length; column++)
            {
                var type = (EnumDamageType)UixCombatOverhaulArmorCompat.StatDamageTypes[column];
                factors[column] = m.DamageReduction.Invoke(null, new object[] { shown.Player, zoneValue, type, tier, calc }) is float f ? f : 0f;
            }
            string[] texts = UixCombatOverhaulArmorCompat.FormatStats(mode, factors[0], factors[1], factors[2]);
            for (int column = 0; column < texts.Length; column++)
            {
                shown.Stats[zone * UixCombatOverhaulArmorCompat.StatColumns + column].Text = texts[column];
            }
        }
    }

    /// <summary>Makes <paramref name="shown"/> the live tab: subscribes to their inventory's slot event; <paramref name="dialog"/>'s close detaches it.</summary>
    private static void Attach(GuiDialogCharacter dialog, Live shown)
    {
        Detach();
        MethodInfo handler = typeof(Live).GetMethod(nameof(Live.OnSlotModified))!;
        Type eventType = shown.M.SlotModified.EventHandlerType ?? throw new InvalidOperationException("Their slot event has no handler type.");
        Delegate d = Delegate.CreateDelegate(eventType, shown, handler);
        shown.M.SlotModified.AddEventHandler(shown.Inventory, d);
        shown.Handler = d;
        live = shown;
        lock (Gate)
        {
            if (!ClosedHooked.TryGetValue(dialog, out _))
            {
                ClosedHooked.Add(dialog, Gate);
                dialog.OnClosed += Detach;
            }
        }
    }

    /// <summary>Releases the live tab's inventory subscription (every window rebuild, the window closing, a failure). Never throws.</summary>
    public static void Detach()
    {
        Live? shown = live;
        live = null;
        if (shown?.Handler is not { } d)
        {
            return;
        }
        shown.Handler = null;
        try
        {
            shown.M.SlotModified.RemoveEventHandler(shown.Inventory, d);
        }
        catch (Exception)
        {
            // Their inventory is gone or changed: nothing left to release.
        }
    }

    /// <summary>Whether no foreign mod patches their handler (<see cref="UixCombatOverhaulArmorCompat.NoForeignPatches"/>); else one Notification per owner set.</summary>
    private static bool NoForeignPatches(Members m, ILogger logger)
    {
        if (Harmony.GetPatchInfo(m.Compose) is not { } info)
        {
            return true;
        }
        Patch[] patches = info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers).Concat(info.Transpilers).Concat(info.InnerPrefixes)
            .Concat(info.InnerPostfixes).ToArray();
        if (UixCombatOverhaulArmorCompat.NoForeignPatches(patches.Select(p => (string?)p.owner)))
        {
            return true;
        }
        string[] others = patches.Where(p => !UixBypassedHooks.IsOwn(p.owner)).Select(p => p.owner ?? "?").Distinct()
            .OrderBy(o => o, StringComparer.Ordinal).ToArray();
        if (Log.TryReport("others|" + string.Join("|", others)))
        {
            logger.Notification("[BetterUIX] Character window: {0} patch {1}.{2}, so {3}'s Armor tab is not rebuilt natively (that would skip their "
                + "patches); it is shown as {3} draws it.", string.Join(", ", others), m.Compose.DeclaringType?.Name, m.Compose.Name,
                UixCombatOverhaulArmorCompat.ModId);
        }
        return false;
    }

    /// <summary>
    /// The CLAUDE.md replacing-prefix rule for the native tab: one Notification per foreign Harmony owner per session whose hooks it skips by not
    /// calling their <c>composeArmorTab</c> (that method itself is never skipped while patched: <see cref="TryPlan"/> hosts it then): their
    /// callees (<c>SetStatsValues</c>, <c>ToggleBodyPartsMultipliers</c>, <c>GetCalcTypeText</c>, <c>GetCalcTypeHoverText</c>, <c>AddSlot</c>,
    /// <c>AddSlotHere</c>) and the vanilla helpers it calls (<c>AddInset</c>, <c>AddDynamicText</c>, <c>AddHoverText</c>, <c>AddSlider</c>,
    /// <c>AddButton</c>, <c>AddItemSlotGrid</c>, <c>AddVerticalScrollbar</c>). Never throws.
    /// </summary>
    public static void ReportBypassedHooks()
    {
        if (members is not { } m)
        {
            return;
        }
        VanillaBypassedHooks.Report(VanillaUiHost.Current?.Logger, BypassLog, $"BetterUIX's native {UixCombatOverhaulArmorCompat.ModId} Armor tab",
            $"Set \"{UixVanillaUiConfigJson.ReplaceCombatOverhaulArmorTabKey}\": false in {VanillaUiConfig.FileName} for that mod's own Armor tab",
            m.Callees.Concat(VanillaCallees).Select(c => new VanillaSkippedMethod(c)));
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
            string? missing = null;
            try
            {
                members = TryResolve(capi, ref missing);
            }
            catch (Exception ex)
            {
                members = null;
                missing ??= "(resolving failed: " + ex.Message + ")";
            }
            if (members is null)
            {
                logger.Warning("{0}", UixCombatOverhaulArmorCompat.MissingMemberMessage(ModCompat.VersionOf(UixCombatOverhaulArmorCompat.ModId),
                    missing ?? "?", UixVanillaUiConfigJson.ReplaceCombatOverhaulArmorTabKey, VanillaUiConfig.FileName));
            }
            return members;
        }
    }

    private static Members? TryResolve(ICoreClientAPI capi, ref string? missing)
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Assembly? assembly = capi.ModLoader.GetMod(UixCombatOverhaulArmorCompat.ModId)?.Systems?.FirstOrDefault()?.GetType().Assembly;
        if (assembly is null)
        {
            missing = "its mod assembly";
            return null;
        }
        string? first = null;
        Type? Find(string name)
        {
            Type? type = assembly.GetType(name, throwOnError: false);
            first ??= type is null ? name : null;
            return type;
        }
        T? Need<T>(T? value, string name) where T : class
        {
            first ??= value is null ? name : null;
            return value;
        }

        Type? patches = Find(UixCombatOverhaulArmorCompat.GuiPatchesTypeName);
        Type? armor = Find(UixCombatOverhaulArmorCompat.ArmorInventoryTypeName);
        Type? layers = Find(UixCombatOverhaulArmorCompat.ArmorLayersTypeName);
        Type? zone = Find(UixCombatOverhaulArmorCompat.DamageZoneTypeName);
        Type? modeType = Find(UixCombatOverhaulArmorCompat.CalculationTypeTypeName);
        Type? model = Find(UixCombatOverhaulArmorCompat.DamageModelTypeName);
        if (patches is null || armor is null || layers is null || zone is null || modeType is null || model is null)
        {
            missing = first;
            return null;
        }
        string P(string member) => patches.Name + "." + member;
        string A(string member) => armor.Name + "." + member;

        MethodInfo? compose = Need(patches.GetMethod(UixCombatOverhaulArmorCompat.ComposeMethodName, Static, new[] { typeof(GuiComposer) }),
            P(UixCombatOverhaulArmorCompat.ComposeMethodName));
        FieldInfo? tier = Need(patches.GetField(UixCombatOverhaulArmorCompat.AttackTierFieldName, Static), P(UixCombatOverhaulArmorCompat.AttackTierFieldName));
        FieldInfo? mode = Need(patches.GetField(UixCombatOverhaulArmorCompat.CalculationTypeFieldName, Static),
            P(UixCombatOverhaulArmorCompat.CalculationTypeFieldName));
        FieldInfo? disable = Need(armor.GetField(UixCombatOverhaulArmorCompat.DisableVanillaArmorFieldName, Static),
            A(UixCombatOverhaulArmorCompat.DisableVanillaArmorFieldName));
        MethodInfo? index = Need(armor.GetMethod(UixCombatOverhaulArmorCompat.IndexFromArmorTypeMethodName, BindingFlags.Static | BindingFlags.Public, null,
            new[] { layers, zone }, null), A(UixCombatOverhaulArmorCompat.IndexFromArmorTypeMethodName));
        EventInfo? slotEvent = Need(armor.GetEvent(UixCombatOverhaulArmorCompat.SlotModifiedEventName, BindingFlags.Instance | BindingFlags.Public),
            A(UixCombatOverhaulArmorCompat.SlotModifiedEventName));
        MethodInfo? reduction = Need(model.GetMethod(UixCombatOverhaulArmorCompat.DamageReductionMethodName, BindingFlags.Static | BindingFlags.Public, null,
            new[] { typeof(IPlayer), zone, typeof(EnumDamageType), typeof(int), modeType }, null),
            model.Name + "." + UixCombatOverhaulArmorCompat.DamageReductionMethodName);
        if (compose is null || tier is null || mode is null || disable is null || index is null || slotEvent is null || reduction is null)
        {
            missing = first;
            return null;
        }
        if (tier.FieldType != typeof(int) || mode.FieldType != modeType || !modeType.IsEnum || !layers.IsEnum || !zone.IsEnum
            || disable.FieldType != typeof(bool) || index.ReturnType != typeof(int) || reduction.ReturnType != typeof(float)
            || !SlotHandlerMatches(slotEvent.EventHandlerType))
        {
            missing = "the expected member types";
            return null;
        }
        MethodBase?[] callees =
        {
            patches.GetMethod(UixCombatOverhaulArmorCompat.SetStatsValuesMethodName, Static),
            patches.GetMethod(UixCombatOverhaulArmorCompat.ToggleModeMethodName, Static),
            patches.GetMethod(UixCombatOverhaulArmorCompat.CalcTypeTextMethodName, Static),
            patches.GetMethod(UixCombatOverhaulArmorCompat.CalcTypeHoverTextMethodName, Static),
            patches.GetMethod(UixCombatOverhaulArmorCompat.AddSlotMethodName, Static),
            patches.GetMethod(UixCombatOverhaulArmorCompat.AddSlotHereMethodName, Static),
        };
        return new Members
        {
            Compose = compose,
            Tier = tier,
            Mode = mode,
            ModeType = modeType,
            ArmorInventory = armor,
            DisableVanillaArmor = disable,
            IndexFromArmorType = index,
            ArmorLayers = layers,
            DamageZone = zone,
            SlotModified = slotEvent,
            DamageReduction = reduction,
            Callees = callees,
        };
    }

    /// <summary>Whether their slot event's delegate is <c>void (bool, bool, bool)</c> (what <see cref="Live.OnSlotModified"/> binds to).</summary>
    private static bool SlotHandlerMatches(Type? delegateType)
    {
        if (delegateType?.GetMethod("Invoke") is not { } invoke || invoke.ReturnType != typeof(void))
        {
            return false;
        }
        ParameterInfo[] parameters = invoke.GetParameters();
        return parameters.Length == 3 && parameters.All(p => p.ParameterType == typeof(bool));
    }

    /// <summary>
    /// The native tab failed: off for the session (their tab is hosted from the next compose on, or at once by the caller of
    /// <see cref="Compose"/>); the live subscription released; one Warning. Never throws.
    /// </summary>
    public static void Fail(ILogger? logger, Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        Detach();
        try
        {
            logger?.Warning("[BetterUIX] Character window: BetterUIX's native version of {0}'s Armor tab failed; showing that mod's own tab for "
                + "this session: {1}", UixCombatOverhaulArmorCompat.ModId, ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
        }
        catch (Exception)
        {
            // Logging must never take the game down.
        }
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        Detach();
        lock (Gate)
        {
            members = null;
            resolved = false;
        }
        failed = false;
        Log.Reset();
        BypassLog.Reset();
    }
}
