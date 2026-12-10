using System;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;
using GuiDialogToolMode = Vintagestory.Client.NoObf.GuiDialogToolMode;

namespace BetterUIX.Vanilla;

/// <summary>The vanilla selector dialogs restyled by <see cref="SelectorDialogPatch"/>.</summary>
internal enum SelectorDialogKind
{
    ToolMode,
    RecipeSelector,
}

/// <summary>
/// Restyles vanilla's tool mode dialog (VintagestoryLib <c>GuiDialogToolMode</c>, F key) and the recipe selector
/// (VSSurvivalMod <c>GuiDialogBlockEntityRecipeSelector</c>), gated by <see cref="UixVanillaUiConfig.ReplaceSelectorDialogs"/>.
/// Same pattern as <see cref="MachineDialogPatch"/>: the dialog objects stay vanilla; a Harmony postfix on the private method
/// that composes them (<c>ComposeDialog()</c>: on open and after a keep-open selection; <c>SetupDialog()</c>: from the
/// constructor) rebuilds <c>SingleComposer</c> under the same key with <see cref="UixSelectorDialogs"/>, keeping every vanilla
/// element key and binding the dialogs' own private click / hover handlers.
/// <para>
/// Only the exact vanilla types are restyled; yield mode, one feature per dialog (<see cref="FeatureOf"/>, re-evaluated per compose): another
/// mod patching the compose method keeps that dialog vanilla. Any exception while composing is logged (once per kind, then as warnings), the
/// instance stays vanilla for the rest of its life and the vanilla compose method is run again with the postfix suppressed.
/// While dialogs are open, a BetterUIX theme change recomposes them.
/// </para>
/// </summary>
internal static class SelectorDialogPatch
{
    public const string ToolModeName = "tool mode dialog";
    public const string RecipeSelectorName = "recipe selector dialog";

    private const string ToolModeMethodName = "ComposeDialog";
    private const string RecipeSelectorMethodName = "SetupDialog";

    private static readonly VanillaDialogPatchKit<DialogState> Kit =
        new("dialog", ThemeRecomposeTiming.Immediate, "betteruix-selectordialogs-theme", RecomposeOpenDialogs);

    [ThreadStatic]
    private static bool suppress;

    /// <summary>Per dialog instance: our composer, vanilla's bounds and whether it fell back to vanilla.</summary>
    private sealed class DialogState : VanillaDialogState
    {
        public GuiComposer? Composer;
        public ElementBounds? VanillaBounds;
    }

    public static MethodBase? ApplyToolMode(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, SelectorDialogKind.ToolMode, nameof(ToolModePostfix));

    public static MethodBase? ApplyRecipeSelector(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, SelectorDialogKind.RecipeSelector, nameof(RecipeSelectorPostfix));

    private static MethodBase? Apply(Harmony harmony, ILogger logger, SelectorDialogKind kind, string postfix)
    {
        MethodInfo? target = TargetMethod(kind);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2}() was not found; keeping the vanilla dialog.", NameOf(kind), DialogType(kind).Name,
                MethodName(kind));
            return null;
        }
        string? missing = UixSelectorDialogs.MissingMember(kind);
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", NameOf(kind), missing);
            return null;
        }
        // Our postfix rebuilds the composer the method built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(SelectorDialogPatch), postfix));
        return target;
    }

    private static MethodInfo? TargetMethod(SelectorDialogKind kind)
        => AccessTools.DeclaredMethod(DialogType(kind), MethodName(kind), Type.EmptyTypes);

    private static string MethodName(SelectorDialogKind kind)
        => kind == SelectorDialogKind.ToolMode ? ToolModeMethodName : RecipeSelectorMethodName;

    private static Type DialogType(SelectorDialogKind kind)
        => kind == SelectorDialogKind.ToolMode ? typeof(GuiDialogToolMode) : typeof(GuiDialogBlockEntityRecipeSelector);

    public static string NameOf(SelectorDialogKind kind) => kind == SelectorDialogKind.ToolMode ? ToolModeName : RecipeSelectorName;

    /// <summary>The yield-mode feature id of a dialog kind (<see cref="UixCompatFeatures"/>).</summary>
    public static string FeatureOf(SelectorDialogKind kind)
        => kind == SelectorDialogKind.ToolMode ? UixCompatFeatures.ReplaceToolModeDialog : UixCompatFeatures.ReplaceRecipeSelectorDialog;

    /// <summary>The kind of an exact vanilla dialog type, or null (subclasses and other dialogs).</summary>
    private static SelectorDialogKind? KindOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(GuiDialogToolMode))
        {
            return SelectorDialogKind.ToolMode;
        }
        if (type == typeof(GuiDialogBlockEntityRecipeSelector))
        {
            return SelectorDialogKind.RecipeSelector;
        }
        return null;
    }

    private static bool Enabled()
        => !suppress && VanillaDialogPatchKit.ActiveConfig is { ReplaceSelectorDialogs: true };

    /// <summary>The state of an exact-type dialog that should be restyled now, or null (yield mode re-evaluated per compose).</summary>
    private static DialogState? StateFor(GuiDialog dialog, SelectorDialogKind kind)
        // ComposeDialog returns without a composer when the held item has no tool modes.
        => Kit.StateFor(dialog, Enabled() && KindOf(dialog) == kind && dialog.SingleComposer is not null
            && !VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind)));

    public static void ToolModePostfix(GuiDialogToolMode __instance)
    {
        if (StateFor(__instance, SelectorDialogKind.ToolMode) is { } state)
        {
            Rebuild(__instance, state, SelectorDialogKind.ToolMode, fromVanilla: true);
        }
    }

    public static void RecipeSelectorPostfix(GuiDialogBlockEntityRecipeSelector __instance)
    {
        if (StateFor(__instance, SelectorDialogKind.RecipeSelector) is { } state)
        {
            Rebuild(__instance, state, SelectorDialogKind.RecipeSelector, fromVanilla: true);
        }
    }

    /// <summary>
    /// Builds our composer for <paramref name="dialog"/>. <paramref name="fromVanilla"/>: the current composer is the one
    /// vanilla just built (its pristine bounds are captured); otherwise it is ours (theme change).
    /// </summary>
    private static void Rebuild(GuiDialog dialog, DialogState state, SelectorDialogKind kind, bool fromVanilla)
    {
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        try
        {
            if (fromVanilla || state.VanillaBounds is null)
            {
                state.VanillaBounds = UixBlockEntityInventoryDialog.PristineBounds(dialog.SingleComposer);
            }
            Action<Exception> log = ex => LogElementFailure(kind, ex);
            if (kind == SelectorDialogKind.ToolMode)
            {
                UixSelectorDialogs.ComposeToolMode((GuiDialogToolMode)dialog, capi, state.VanillaBounds, log);
            }
            else
            {
                UixSelectorDialogs.ComposeRecipeSelector((GuiDialogBlockEntityRecipeSelector)dialog, capi, state.VanillaBounds, log);
            }
            state.Composer = dialog.SingleComposer;
            Kit.EnsureThemeSubscription();
        }
        catch (Exception ex)
        {
            Fallback(dialog, state, kind, ex);
        }
    }

    /// <summary>
    /// Our compose failed, possibly after creating our composer (which disposed vanilla's: same key). Logs, marks the
    /// instance vanilla-only and runs the vanilla compose method again with the postfix suppressed (both vanilla methods
    /// rebuild their composer from scratch).
    /// </summary>
    private static void Fallback(GuiDialog dialog, DialogState state, SelectorDialogKind kind, Exception ex)
    {
        Kit.Fail(state, kind, NameOf(kind), ex);
        state.Composer = null;
        ILogger? logger = VanillaUiHost.Current?.Logger;
        suppress = true;
        try
        {
            TargetMethod(kind)?.Invoke(dialog, null);
        }
        catch (Exception again)
        {
            logger?.Error("[BetterUIX] Rebuilding the vanilla {0} failed too: {1}", NameOf(kind), again);
        }
        finally
        {
            suppress = false;
        }
    }

    private static void LogElementFailure(SelectorDialogKind kind, Exception ex) => VanillaDialogPatchKit.LogElementFailure(NameOf(kind), ex);

    /// <summary>Recomposes every open dialog that currently shows our composer (fonts and metrics are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (!Enabled())
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (KindOf(dialog) is not { } kind || !Kit.TryGetLive(dialog, out DialogState? state)
                || state.Composer is null || !ReferenceEquals(dialog.SingleComposer, state.Composer))
            {
                continue;
            }
            Rebuild(dialog, state, kind, fromVanilla: false);
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session log flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
