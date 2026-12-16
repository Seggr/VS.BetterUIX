using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>The core vanilla windows converted by <see cref="CoreWindowPatch"/>.</summary>
internal enum CoreWindowKind
{
    Inventory,
    Character,
    DeathScreen,
}

/// <summary>
/// Converts three core vanilla windows (tier C): the survival / guest "Inventory and Crafting" window
/// (<see cref="GuiDialogInventory"/>, private <c>ComposeSurvivalInvDialog</c>, gated by
/// <see cref="UixVanillaUiConfig.ReplaceInventoryDialog"/>), the character window (<see cref="GuiDialogCharacter"/>,
/// <c>ComposeGuis</c>, <see cref="UixVanillaUiConfig.ReplaceCharacterDialog"/>) and the death screen
/// (<see cref="GuiDialogDead"/>, private <c>ComposeDialog</c>, <see cref="UixVanillaUiConfig.ReplaceDeathScreen"/>).
/// None of them has a <c>SingleComposer</c>; each keeps vanilla's named composers (and composer keys, so saved positions
/// keep working) and every element key vanilla reads back.
/// <para>
/// Each patch is a REPLACING prefix: it builds the BetterUIX composer(s), mirrors the vanilla method's side effects on the
/// dialog's private state and returns false. Only the exact vanilla type is converted (mods derive from these dialogs). Any
/// exception while building is logged (once per window, then as warnings), the instance stays vanilla for the rest of the
/// session and the prefix returns true so the vanilla method runs (its composer creation disposes anything we created
/// under the same key). The character window is also left vanilla when another Harmony owner patches <c>ComposeGuis</c>, or
/// <c>ComposeCharacterTab</c> with <see cref="UixVanillaUiConfig.HostForeignCharacterTab"/> off (on: that patched tab is hosted in the
/// BetterUIX window, <see cref="CharacterTabHosting"/>). A BetterUIX theme change recomposes the open converted windows; the death screen also
/// recomposes after a window resize or GUI-scale change (<see cref="RecomposeAfterResize"/>, SC-01).
/// </para>
/// </summary>
internal static class CoreWindowPatch
{
    public const string InventoryName = "inventory dialog";
    public const string CharacterName = "character dialog";
    public const string DeathScreenName = "death screen";

    private static readonly VanillaDialogPatchKit<WindowState> Kit =
        new("window", ThemeRecomposeTiming.NextTick, "betteruix-corewindows-theme", RecomposeOpenWindows);

    /// <summary>Once per session per feature: "another mod's prefix skipped the compose method" (see <see cref="ReportSkipped"/>).</summary>
    private static readonly UixBypassedHookLog SkipLog = new();

    /// <summary>Per dialog instance: whether it fell back to vanilla.</summary>
    private sealed class WindowState : VanillaDialogState
    {
    }

    public static MethodBase? ApplyInventory(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, CoreWindowKind.Inventory, UixInventoryWindow.TargetMethod, UixInventoryWindow.MissingMember(),
            nameof(InventoryPrefix));

    public static MethodBase? ApplyCharacter(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, CoreWindowKind.Character, UixCharacterWindow.TargetMethod, UixCharacterWindow.MissingMember(),
            nameof(CharacterPrefix));

    public static MethodBase? ApplyDeathScreen(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, CoreWindowKind.DeathScreen, UixDeathScreen.TargetMethod, UixDeathScreen.MissingMember(),
            nameof(DeathScreenPrefix));

    private static MethodBase? Apply(Harmony harmony, ILogger logger, CoreWindowKind kind, MethodInfo? target, string? missing, string prefix)
    {
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: the vanilla compose method was not found; keeping the vanilla window.", NameOf(kind));
            return null;
        }
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla window.", NameOf(kind), missing);
            return null;
        }
        string feature = FeatureOf(kind);
        VanillaUiHost.AddCompatTargets(feature, UixTargetRole.Compose, target);
        if (kind == CoreWindowKind.Character)
        {
            VanillaUiHost.AddCompatTargets(feature, UixTargetRole.Compose, UixCharacterWindow.CharacterTabMethod);
            if (VanillaUiHost.Current?.Config is { } config)
            {
                // HostForeignCharacterTab: patches on ComposeCharacterTab are hosted (honoured), not a yield reason.
                CharacterTabHosting.Register(config);
                // ReplaceCombatOverhaulCharacterTab: Overhaul lib legacy compat's prefix there is rebuilt natively (honoured) while it can be.
                CombatOverhaulCharacterTab.Register(config);
            }
        }
        harmony.Patch(target, prefix: VanillaCompat.LastPrefix(typeof(CoreWindowPatch), prefix));
        return target;
    }

    /// <summary>The yield-mode feature id of a window kind (<see cref="UixCompatFeatures"/>).</summary>
    private static string FeatureOf(CoreWindowKind kind) => kind switch
    {
        CoreWindowKind.Inventory => UixCompatFeatures.ReplaceInventoryDialog,
        CoreWindowKind.Character => UixCompatFeatures.ReplaceCharacterDialog,
        _ => UixCompatFeatures.ReplaceDeathScreen,
    };

    public static string NameOf(CoreWindowKind kind) => kind switch
    {
        CoreWindowKind.Inventory => InventoryName,
        CoreWindowKind.Character => CharacterName,
        _ => DeathScreenName,
    };

    private static bool Enabled(CoreWindowKind kind)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { } config)
        {
            return false;
        }
        return kind switch
        {
            CoreWindowKind.Inventory => config.ReplaceInventoryDialog,
            CoreWindowKind.Character => config.ReplaceCharacterDialog,
            _ => config.ReplaceDeathScreen,
        };
    }

    /// <summary>The kind of an exact vanilla window type, or null (subclasses and other dialogs).</summary>
    private static CoreWindowKind? KindOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(GuiDialogInventory))
        {
            return CoreWindowKind.Inventory;
        }
        if (type == typeof(GuiDialogCharacter))
        {
            return CoreWindowKind.Character;
        }
        if (type == typeof(GuiDialogDead))
        {
            return CoreWindowKind.DeathScreen;
        }
        return null;
    }

    /// <summary>
    /// The state of an exact-type window that should be converted now, or null (run vanilla). Yield mode is re-evaluated here (once
    /// per compose): another mod patching the window's compose methods leaves it vanilla.
    /// </summary>
    private static WindowState? StateFor(GuiDialog dialog, CoreWindowKind kind)
        => Kit.StateFor(dialog, Enabled(kind) && KindOf(dialog) == kind && !VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind)));

    /// <summary>
    /// Replaces <c>GuiDialogInventory.ComposeSurvivalInvDialog</c> (survival and guest; creative never calls it). Runs last among the
    /// prefixes: when another prefix already skipped the original, it does nothing.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool InventoryPrefix(GuiDialogInventory __instance, bool __runOriginal, MethodBase __originalMethod)
    {
        if (!__runOriginal)
        {
            ReportSkipped(CoreWindowKind.Inventory, __instance, __originalMethod);
            return false;
        }
        if (StateFor(__instance, CoreWindowKind.Inventory) is not { } state)
        {
            return true;
        }
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        try
        {
            UixInventoryWindow.Compose(__instance, capi, ex => VanillaDialogPatchKit.LogElementFailure(InventoryName, ex));
            Kit.EnsureThemeSubscription();
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, CoreWindowKind.Inventory, InventoryName, ex);
            return true;
        }
    }

    /// <summary>
    /// Replaces <c>GuiDialogCharacter.ComposeGuis</c> (exact type; yields when another mod patches it or the character tab, see
    /// <see cref="StateFor"/>).
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool CharacterPrefix(GuiDialogCharacter __instance, bool __runOriginal, MethodBase __originalMethod)
    {
        if (!__runOriginal)
        {
            ReportSkipped(CoreWindowKind.Character, __instance, __originalMethod);
            return false;
        }
        if (StateFor(__instance, CoreWindowKind.Character) is not { } state)
        {
            return true;
        }
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        CharacterTabContent nativeCharacterTab;
        try
        {
            nativeCharacterTab = UixCharacterWindow.Compose(__instance, capi, ex => VanillaDialogPatchKit.LogElementFailure(CharacterName, ex));
            Kit.EnsureThemeSubscription();
        }
        catch (Exception ex)
        {
            Kit.Fail(state, CoreWindowKind.Character, CharacterName, ex);
            return true;
        }
        // Outside the try (a failure here is not a failure of our window): the ComposeExtraGuis handlers (the game's own
        // environment / stats panels, and mods subscribing through public API) run one at a time, each contained, because the game
        // does not catch exceptions out of ComposeGuis and would close. A failing vanilla or foreign handler is logged once (Warning)
        // and, if the BetterUIX stats drawer was in use, the drawer is switched off for the session as a precaution and the window
        // is recomposed once with vanilla's stats window; BetterUIX's own handlers log an Error without the fallback
        // (UixCharacterWindow.AfterCompose).
        UixCharacterWindow.AfterCompose(__instance, capi);
        // CLAUDE.md replacing-prefix rule: other mods' hooks on the vanilla callees this replacement skips (logged once per owner).
        UixCharacterWindow.ReportBypassedHooks(nativeCharacterTab);
        return false;
    }

    /// <summary>
    /// Replaces <c>GuiDialogDead.ComposeDialog</c>. Runs last among the prefixes: when another prefix already skipped the original,
    /// it does nothing (logged once, <see cref="ReportSkipped"/>).
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool DeathScreenPrefix(GuiDialogDead __instance, bool __runOriginal, MethodBase __originalMethod)
    {
        if (!__runOriginal)
        {
            ReportSkipped(CoreWindowKind.DeathScreen, __instance, __originalMethod);
            return false;
        }
        if (StateFor(__instance, CoreWindowKind.DeathScreen) is not { } state)
        {
            return true;
        }
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        try
        {
            UixDeathScreen.Compose(__instance, capi);
            Kit.EnsureThemeSubscription();
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, CoreWindowKind.DeathScreen, DeathScreenName, ex);
            return true;
        }
    }

    /// <summary>
    /// Recomposes the open converted windows (fonts and metrics are baked at compose time), queued to the next main-thread
    /// tick by <see cref="Kit"/> so the change never runs inside another composer's event loop.
    /// </summary>
    private static void RecomposeOpenWindows(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            TryRecompose(dialog, "a theme change");
        }
    }

    /// <summary>
    /// Recomposes one open converted window whose layout was baked for another frame size or GUI scale (SC-01: the death screen
    /// detects it while rendering and queues this to the next main-thread tick). Skipped when the window closed meanwhile, its
    /// conversion is switched off or it fell back to vanilla.
    /// </summary>
    public static void RecomposeAfterResize(GuiDialog dialog)
    {
        if (dialog.IsOpened())
        {
            TryRecompose(dialog, "a resize or GUI scale change");
        }
    }

    /// <summary>Recomposes <paramref name="dialog"/> when it is a live converted window; a failure is logged as a warning.</summary>
    private static void TryRecompose(GuiDialog dialog, string cause)
    {
        if (KindOf(dialog) is not { } kind || !Enabled(kind) || !Kit.TryGetLive(dialog, out _))
        {
            return;
        }
        try
        {
            switch (kind)
            {
                case CoreWindowKind.Inventory:
                    UixInventoryWindow.Recompose((GuiDialogInventory)dialog);
                    break;
                case CoreWindowKind.Character:
                    UixCharacterWindow.Recompose((GuiDialogCharacter)dialog);
                    break;
                case CoreWindowKind.DeathScreen:
                    UixDeathScreen.Recompose((GuiDialogDead)dialog);
                    break;
            }
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the {0} after {1} failed: {2}", NameOf(kind), cause, ex.Message);
        }
    }

    /// <summary>
    /// Another prefix skipped the window's compose method before ours ran (<c>__runOriginal</c> false), so the enabled conversion
    /// silently did not happen: logs once per session per feature which foreign owner(s) prefix the method (Notification; the other mod
    /// is left alone). Never throws.
    /// </summary>
    private static void ReportSkipped(CoreWindowKind kind, GuiDialog dialog, MethodBase? original)
    {
        try
        {
            if (original is null || !Enabled(kind) || KindOf(dialog) != kind || VanillaUiHost.Current is not { } host)
            {
                return;
            }
            string feature = FeatureOf(kind);
            if (!SkipLog.TryReport(feature))
            {
                return;
            }
            var owners = new List<string?>();
            if (Harmony.GetPatchInfo(original)?.Prefixes is { } prefixes)
            {
                foreach (Patch patch in prefixes)
                {
                    owners.Add(patch.owner);
                }
            }
            string target = original.DeclaringType?.Name + "." + original.Name;
            host.Logger.Notification("[BetterUIX] {0}", UixCompatHints.ForeignPrefixSkipped(feature, target, owners));
        }
        catch (Exception)
        {
            // Diagnostics only: never break the compose path.
        }
    }

    /// <summary>Unsubscribes from the theme, forgets window states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset()
    {
        Kit.Reset();
        SkipLog.Reset();
    }
}
