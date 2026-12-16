using System;
using System.Reflection;
using BetterUIX.Compat;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Native BetterUIX conversion (tier C) of another mod's window: A Culinary Artillery's mixing bowl dialog
/// (<c>ACulinaryArtillery.GuiDialogBlockEntityMixingBowl</c>, mod id <c>aculinaryartillery</c>; built and checked against ACA 2.0.0-dev.33,
/// <see cref="UixMixingBowlCompat.BuiltAgainstVersion"/>), gated by <see cref="UixVanillaUiConfig.ReplaceMixingBowlDialog"/> and applied only
/// while ACA is loaded. Not a workaround (ACA does nothing wrong): no <c>ModCompat.Used</c>.
/// <para>
/// Same shape as the quern (<see cref="MachineDialogPatch"/>): the dialog object stays ACA's; a postfix on its private <c>SetupDialog()</c>
/// (constructor and, queued, every slot change) rebuilds <c>SingleComposer</c> under ACA's key with <see cref="UixMixingBowlDialog"/>, keeping
/// ACA's element keys so its <c>Update</c> (recipe text, progress redraw) and <c>OnGuiClosed</c> keep working. Only the exact type is
/// converted (subclasses keep their composer). The type, the method or a private member missing (ACA is a dev build) keeps ACA's own dialog
/// for the session, logged once with ACA's version. Any exception while composing is logged (once, then warnings), the instance stays ACA's
/// and ACA's <c>SetupDialog</c> runs again with the postfix suppressed. A theme change recomposes open dialogs. Yield: another mod's patch on
/// ACA's <c>SetupDialog</c> (compat target, <see cref="UixCompatFeatures.ReplaceMixingBowlDialog"/>) makes the dialog stay ACA's.
/// </para>
/// </summary>
internal static class MixingBowlDialogPatch
{
    public const string Name = "mixing bowl dialog (A Culinary Artillery)";

    private static readonly VanillaDialogPatchKit<DialogState> Kit =
        new("dialog", ThemeRecomposeTiming.Immediate, "betteruix-mixingbowl-theme", RecomposeOpenDialogs);

    [ThreadStatic]
    private static bool suppress;

    private static Type? dialogType;
    private static MethodInfo? setupMethod;

    /// <summary>Per dialog instance: our composer and ACA's bounds.</summary>
    private sealed class DialogState : VanillaDialogState
    {
        /// <summary>The composer we built (null before the first build and after a fallback).</summary>
        public GuiComposer? Composer;

        /// <summary>ACA's dialog bounds before any saved position (alignment / offsets for our composer).</summary>
        public ElementBounds? VanillaBounds;
    }

    /// <summary>
    /// Patches ACA's <c>SetupDialog</c> when the type and every member BetterUIX uses exist; otherwise logs one warning naming ACA's version
    /// and returns null (ACA's dialog stays). Call only while ACA is loaded.
    /// </summary>
    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        string? version = ModCompat.VersionOf(UixMixingBowlCompat.ModId);
        Type? type = AccessTools.TypeByName(UixMixingBowlCompat.DialogTypeName);
        if (type is null || !typeof(GuiDialogBlockEntity).IsAssignableFrom(type))
        {
            logger.Warning("{0}", UixMixingBowlCompat.MissingMemberMessage("type " + UixMixingBowlCompat.DialogTypeName, version));
            return null;
        }
        MethodInfo? target = AccessTools.DeclaredMethod(type, UixMixingBowlCompat.SetupMethodName, Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("{0}", UixMixingBowlCompat.MissingMemberMessage("method " + UixMixingBowlCompat.SetupMethodName + "()", version));
            return null;
        }
        string? missing = UixMixingBowlDialog.Bind(type);
        if (missing is not null)
        {
            logger.Warning("{0}", UixMixingBowlCompat.MissingMemberMessage(missing, version));
            return null;
        }
        dialogType = type;
        setupMethod = target;
        // Our postfix rebuilds the composer the method built: another owner's patch there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceMixingBowlDialog, UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(MixingBowlDialogPatch), nameof(SetupPostfix)));
        logger.Notification("[BetterUIX] {0}: converting A Culinary Artillery {1}'s mixing bowl dialog (built against {2}).", Name,
            version ?? "(unknown version)", UixMixingBowlCompat.BuiltAgainstVersion);
        return target;
    }

    private static bool Enabled() => !suppress && VanillaDialogPatchKit.ActiveConfig is { ReplaceMixingBowlDialog: true };

    /// <summary>The state of an exact-type dialog that should be converted now, or null (yield mode re-evaluated per compose).</summary>
    private static DialogState? StateFor(GuiDialog dialog)
        => Kit.StateFor(dialog, Enabled() && dialogType is not null && dialog.GetType() == dialogType && dialog.SingleComposer is not null
            && !VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceMixingBowlDialog));

    public static void SetupPostfix(GuiDialogBlockEntity __instance)
    {
        if (StateFor(__instance) is { } state)
        {
            Rebuild(__instance, state, fromVanilla: true);
        }
    }

    /// <summary>
    /// Builds our composer. <paramref name="fromVanilla"/>: the current composer is the one ACA just built (its pristine bounds are captured);
    /// otherwise it is ours (theme change).
    /// </summary>
    private static void Rebuild(GuiDialogBlockEntity dialog, DialogState state, bool fromVanilla)
    {
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        try
        {
            if (fromVanilla || state.VanillaBounds is null)
            {
                state.VanillaBounds = UixBlockEntityInventoryDialog.PristineBounds(dialog.SingleComposer);
            }
            UixMixingBowlDialog.Compose(dialog, capi, state.VanillaBounds, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex));
            state.Composer = dialog.SingleComposer;
            Kit.EnsureThemeSubscription();
        }
        catch (Exception ex)
        {
            Fallback(dialog, state, ex);
        }
    }

    /// <summary>
    /// Our compose failed, possibly after creating our composer (which disposed ACA's: same key). Logs, marks the instance ACA-only and runs
    /// ACA's <c>SetupDialog</c> again with the postfix suppressed.
    /// </summary>
    private static void Fallback(GuiDialogBlockEntity dialog, DialogState state, Exception ex)
    {
        Kit.Fail(state, Name, Name, ex);
        state.Composer = null;
        suppress = true;
        try
        {
            setupMethod?.Invoke(dialog, null);
        }
        catch (Exception again)
        {
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] Rebuilding A Culinary Artillery's mixing bowl dialog failed too: {0}", again);
        }
        finally
        {
            suppress = false;
        }
    }

    /// <summary>Recomposes every open mixing bowl dialog that currently shows our composer (fonts and metrics are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (dialogType is null || !Enabled())
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog.GetType() != dialogType || dialog is not GuiDialogBlockEntity blockDialog || !Kit.TryGetLive(dialog, out DialogState? state)
                || state.Composer is null || !ReferenceEquals(dialog.SingleComposer, state.Composer))
            {
                continue;
            }
            Rebuild(blockDialog, state, fromVanilla: false);
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states, the resolved ACA members and the once-per-session log flags (host disposal).</summary>
    public static void Reset()
    {
        Kit.Reset();
        dialogType = null;
        setupMethod = null;
        UixMixingBowlDialog.Reset();
    }
}
