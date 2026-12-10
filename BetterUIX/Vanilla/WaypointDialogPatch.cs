using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the look of the vanilla waypoint dialogs (VSEssentials <c>GuiDialogAddWayPoint</c> / <c>GuiDialogEditWayPoint</c>).
/// A Harmony postfix on each dialog's <c>ComposeDialog</c> (protected virtual / private, called from the constructor and
/// <c>TryOpen</c>) rebuilds <c>SingleComposer</c> under the same composer key with the BetterUIX layout
/// (<see cref="UixWaypointDialogs"/>); the dialog objects, their open / close / focus / Escape handling stay vanilla.
/// Only the exact vanilla types are restyled (subclasses from other mods keep their own composer); yield mode
/// (<see cref="UixCompatFeatures.ReplaceAddWaypointDialog"/> / <see cref="UixCompatFeatures.ReplaceEditWaypointDialog"/>, re-evaluated per
/// compose) keeps a dialog vanilla while another mod patches its <c>ComposeDialog</c>. Any exception while
/// composing is logged and the vanilla composer is rebuilt by running the original method again with the postfix suppressed.
/// </summary>
internal static class WaypointDialogPatch
{
    public const string AddName = "waypoint add dialog";
    public const string EditName = "waypoint edit dialog";

    private const string ComposeMethodName = "ComposeDialog";

    [ThreadStatic]
    private static bool suppress;

    private static bool loggedAddFailure;
    private static bool loggedEditFailure;

    public static MethodBase? ApplyAdd(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, typeof(GuiDialogAddWayPoint), nameof(AddPostfix), AddName, UixCompatFeatures.ReplaceAddWaypointDialog);

    public static MethodBase? ApplyEdit(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, typeof(GuiDialogEditWayPoint), nameof(EditPostfix), EditName, UixCompatFeatures.ReplaceEditWaypointDialog);

    private static MethodBase? Apply(Harmony harmony, ILogger logger, Type dialogType, string postfix, string name, string feature)
    {
        MethodInfo? target = AccessTools.DeclaredMethod(dialogType, ComposeMethodName, Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2}() was not found; keeping the vanilla dialog.", name, dialogType.Name, ComposeMethodName);
            return null;
        }
        // Our postfix rebuilds the composer the method built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(feature, UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(WaypointDialogPatch), postfix));
        return target;
    }

    private static bool Active
        => !suppress && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.ReplaceWaypointDialogs: true };

    public static void AddPostfix(GuiDialogAddWayPoint __instance)
    {
        if (!Active || __instance.GetType() != typeof(GuiDialogAddWayPoint) || __instance.SingleComposer is null
            || VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceAddWaypointDialog))
        {
            return;
        }
        try
        {
            UixWaypointDialogs.ComposeAdd(__instance, VanillaUiHost.Current!.Api);
        }
        catch (Exception ex)
        {
            Fallback(__instance, typeof(GuiDialogAddWayPoint), AddName, ex, ref loggedAddFailure);
        }
    }

    public static void EditPostfix(GuiDialogEditWayPoint __instance)
    {
        if (!Active || __instance.GetType() != typeof(GuiDialogEditWayPoint) || __instance.SingleComposer is null
            || VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceEditWaypointDialog))
        {
            return;
        }
        try
        {
            UixWaypointDialogs.ComposeEdit(__instance, VanillaUiHost.Current!.Api);
        }
        catch (Exception ex)
        {
            Fallback(__instance, typeof(GuiDialogEditWayPoint), EditName, ex, ref loggedEditFailure);
        }
    }

    /// <summary>
    /// Our compose failed — possibly after creating our composer, which disposed vanilla's (same key). Logs, then runs
    /// the vanilla <c>ComposeDialog</c> again with the postfix suppressed so the dialog gets a working vanilla composer.
    /// </summary>
    private static void Fallback(GuiDialog dialog, Type dialogType, string name, Exception ex, ref bool logged)
    {
        ILogger? logger = VanillaUiHost.Current?.Logger;
        if (!logged)
        {
            logged = true;
            logger?.Error("[BetterUIX] Composing the BetterUIX {0} failed; using the vanilla dialog: {1}", name, ex);
        }
        else
        {
            logger?.Warning("[BetterUIX] Composing the BetterUIX {0} failed again; using the vanilla dialog: {1}", name, ex.Message);
        }
        suppress = true;
        try
        {
            AccessTools.DeclaredMethod(dialogType, ComposeMethodName, Type.EmptyTypes)?.Invoke(dialog, null);
        }
        catch (Exception again)
        {
            logger?.Error("[BetterUIX] Rebuilding the vanilla {0} failed too: {1}", name, again);
        }
        finally
        {
            suppress = false;
        }
    }

    /// <summary>Clears the once-per-session log flags (host disposal).</summary>
    public static void Reset()
    {
        loggedAddFailure = false;
        loggedEditFailure = false;
    }
}
