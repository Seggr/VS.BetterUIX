using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Escape routing for converted vanilla dialogs (TODO-0150): a PREFIX on the GUI manager's internal <c>GuiManager.OnEscapePressed</c>
/// (called once per Escape press while dialogs are open, before any dialog sees the key; it then calls
/// <c>GuiDialog.OnEscapePressed</c> on every open dialog, which closes them). While a BetterUIX popup is open (the handbook's item
/// category dropdown, a text dialog's font-size dropdown, any dropdown in a converted dialog) the press closes the topmost popup
/// and is consumed (<see cref="UixEscapeRouting"/>); otherwise vanilla runs. Shared by every converted dialog: no per-dialog
/// <c>OnEscapePressed</c> hook (vanilla dialogs do not override it). Dialogs that capture all input (a focused text field) still get
/// the key first, as in vanilla. Any exception falls back to vanilla for that press. Applied only with
/// <see cref="BetterUIX.Controls.Vanilla.UixVanillaUiConfig.RouteEscapeToPopups"/> (batch 7b; default true).
/// </summary>
internal static class EscapeRoutingPatch
{
    public const string Name = "escape routing";

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? target = AccessTools.DeclaredMethod(typeof(GuiManager), "OnEscapePressed", Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiManager.OnEscapePressed was not found; Escape keeps closing dialogs with an open dropdown.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RouteEscapeToPopups, UixTargetRole.Other, target);
        harmony.Patch(target, prefix: VanillaCompat.LastPrefix(typeof(EscapeRoutingPatch), nameof(Prefix)));
        return target;
    }

    /// <summary>
    /// Returns false (skip vanilla: no dialog closes) when the press closed a BetterUIX popup. Runs last among the prefixes; nothing
    /// when another prefix already consumed the press, or while the feature yields to another mod patching the escape handling.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool Prefix(bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            bool active = UixRuntime.Current is not null && VanillaUiHost.Current is not null
                && !VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.RouteEscapeToPopups);
            return !UixEscapeRouting.HandleGlobalEscape(active);
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: closing the open dropdown failed: {1}", Name, ex.Message);
            return true;
        }
    }
}
