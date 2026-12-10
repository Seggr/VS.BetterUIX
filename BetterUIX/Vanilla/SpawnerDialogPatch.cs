using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the spawner config (batch 7c, tier C, under <see cref="UixVanillaUiConfig.ReplaceCreativeToolDialogs"/>), see
/// <see cref="UixSpawnerDialog"/>: <c>spawner dialog</c> = REPLACING prefix on the private <c>GuiDialogSpawner.Compose</c> (every open). Exact type
/// only; yield mode (<see cref="UixCompatFeatures.ReplaceSpawnerDialog"/>, re-evaluated per compose) keeps it vanilla when another mod patches
/// <c>Compose</c> (any patch) or puts a prefix / transpiler on <c>UpdateFromServer</c> / <c>OnButtonSave</c> (they read the elements). The prefix
/// runs last and does nothing when another prefix already skipped the original.
/// Any exception logs once and runs vanilla's compose (it clears our composers first); that dialog instance then stays vanilla. A theme change
/// rebuilds the open converted dialog on the next tick keeping the unsaved edits (numbers, switches, dropdowns).
/// </summary>
internal static class SpawnerDialogPatch
{
    public const string Name = "spawner dialog";

    private const string Feature = UixCompatFeatures.ReplaceSpawnerDialog;

    private static readonly VanillaDialogPatchKit<SpawnerState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-spawner-theme", RecomposeOpenDialogs);

    private sealed class SpawnerState : VanillaDialogState
    {
        /// <summary>Our composer is installed (the last compose was ours).</summary>
        public bool Composed;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        if (UixSpawnerDialog.MissingMember() is { } missing)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", Name, missing);
            return null;
        }
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Compose, UixSpawnerDialog.ComposeMethod);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Other, UixSpawnerDialog.UpdateMethod, UixSpawnerDialog.SaveMethod);
        harmony.Patch(UixSpawnerDialog.ComposeMethod!, prefix: VanillaCompat.LastPrefix(typeof(SpawnerDialogPatch), nameof(ComposePrefix)));
        return new MethodBase[] { UixSpawnerDialog.ComposeMethod! };
    }

    /// <summary>Replaces <c>GuiDialogSpawner.Compose</c>; returns true (run vanilla) on any problem (runs last; nothing when skipped).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiDialogSpawner __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceCreativeToolDialogs: true } || !VanillaDialogPatchKit.IsExact(__instance, typeof(GuiDialogSpawner))
                || VanillaUiHost.ShouldYieldOnOpen(Feature) || Kit.StateFor(__instance, true) is not { } state || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            bool composed = false;
            bool ok = UixComposeFallback.TryCompose(() => composed = UixSpawnerDialog.Compose(__instance, capi, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex)),
                ex => Kit.Fail(state, Name, Name, ex));
            state.Composed = ok && composed;
            if (state.Composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !state.Composed;
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", Name, ex.Message);
            return true;
        }
    }

    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceCreativeToolDialogs: true })
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiDialogSpawner spawner || !VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogSpawner))
                || !Kit.TryGetLive(dialog, out SpawnerState? state) || !state.Composed || dialog.SingleComposer is not { } current)
            {
                continue;
            }
            try
            {
                UixSpawnerDialog.SpawnerEdits edits = UixSpawnerDialog.Capture(current);
                UixSpawnerDialog.ComposeMethod!.Invoke(spawner, null);
                if (state.Composed && dialog.SingleComposer is { } rebuilt)
                {
                    UixSpawnerDialog.Restore(rebuilt, edits);
                }
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the spawner config after a theme change failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
