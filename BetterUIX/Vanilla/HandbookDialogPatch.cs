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
/// Converts the survival handbook (batch 6a, tier C, <see cref="UixVanillaUiConfig.ReplaceHandbookDialog"/>): REPLACING prefixes on
/// <c>GuiDialogHandbook.initOverviewGui</c> (called from the constructor, on open, on GUI scale / hotkey changes, by ReloadPage) and
/// <c>initDetailGui</c> (opening a page, Back, ReloadPage) build the BetterUIX composers with <see cref="UixHandbookDialog"/> and
/// return false. Only the exact types <see cref="GuiDialogSurvivalHandbook"/> and (batch 7a) <see cref="GuiDialogCommandHandbook"/> are
/// converted (mods' subclasses stay vanilla), and the whole handbook stays vanilla when another Harmony owner patches either method.
/// The command handbook (command pages only) has no item category dropdown and the category filter never touches its list.
/// Any exception while building is logged (once per page kind, then as warnings), the instance stays vanilla for the rest of the session and the
/// prefix returns true so vanilla's method runs (its <c>CreateCompo</c> disposes our partial composer: same name). A BetterUIX theme
/// change recomposes an open converted handbook on the next tick. A POSTFIX on <c>GuiDialogHandbook.FilterItems</c> narrows the
/// converted handbook's list to the overview's item category dropdown (<see cref="UixHandbookCategoryFilter"/>). A converted
/// handbook opened while its pages are still loading (vanilla loads them on a worker thread and never re-filters afterwards) is
/// refreshed when they finish (<see cref="HandbookLoadWatcher"/>, no Harmony target); its result count reads "Loading…" until then.
/// Shared scaffolding: <see cref="VanillaDialogPatchKit{TState}"/>.
/// </summary>
internal static class HandbookDialogPatch
{
    public const string Name = "handbook dialog";

    private const string OverviewFailureKey = "overview";
    private const string DetailFailureKey = "detail";
    private const string Feature = UixCompatFeatures.ReplaceHandbookDialog;

    /// <summary>Vanilla's render (swaps <c>SingleComposer</c> between the overview and detail composers): a yield-mode target.</summary>
    private static readonly MethodInfo? RenderMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialogHandbook), nameof(GuiDialogHandbook.OnRenderGUI), new[] { typeof(float) });

    private static readonly VanillaDialogPatchKit<HandbookState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-handbook-theme", RecomposeOpenDialogs);

    /// <summary>The item category filter failed once this session (logged once; the list then keeps vanilla's results).</summary>
    private static bool filterFailureLogged;

    /// <summary>Refreshing after the page load failed once this session (logged once as a warning, then VerboseDebug).</summary>
    private static bool refreshFailureLogged;

    /// <summary>Refreshes an open converted handbook whose pages finish loading (vanilla never re-filters after the load).</summary>
    private static readonly HandbookLoadWatcher LoadWatcher = new(OnPagesLoaded);

    private sealed class HandbookState : VanillaDialogState
    {
        /// <summary>The overview's item category filter (survives theme recomposes: they rebuild the overview from it).</summary>
        public HandbookItemFilter Filter { get; } = new();
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        string? missing = UixHandbookDialog.MissingMember();
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", Name, missing);
            return null;
        }
        MethodInfo overview = UixHandbookDialog.OverviewMethod!;
        MethodInfo detail = UixHandbookDialog.DetailMethod!;
        MethodInfo filter = UixHandbookDialog.FilterItemsMethod;
        // Yield mode: another mod patching the compose methods (or a prefix / transpiler on the render, which swaps the composers)
        // leaves the handbook vanilla.
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Compose, overview, detail);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Render, RenderMethod);
        harmony.Patch(overview, prefix: VanillaCompat.LastPrefix(typeof(HandbookDialogPatch), nameof(OverviewPrefix)));
        try
        {
            harmony.Patch(detail, prefix: VanillaCompat.LastPrefix(typeof(HandbookDialogPatch), nameof(DetailPrefix)));
            harmony.Patch(filter, postfix: new HarmonyMethod(typeof(HandbookDialogPatch), nameof(FilterItemsPostfix)));
        }
        catch
        {
            // Only this class's patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, new MethodBase[] { overview, detail, filter }, typeof(HandbookDialogPatch));
            throw;
        }
        return new MethodBase[] { overview, detail, filter };
    }

    private static bool Enabled(GuiDialog dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceHandbookDialog: true }
            && (VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogSurvivalHandbook)) || VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogCommandHandbook)));

    /// <summary>
    /// Whether the handbook gets the item category dropdown / filter: the survival handbook (item pages). The command handbook lists
    /// command pages only (its "All" tab has no category code, which the filter would otherwise narrow to nothing).
    /// </summary>
    private static bool HasItemFilter(GuiDialog dialog) => VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogSurvivalHandbook));

    /// <summary>
    /// The state of a handbook that should be converted now, or null (run vanilla). Yield mode is re-evaluated here (once per compose):
    /// another mod patching the handbook's compose / render methods (or an enabled incompatible mod) leaves it vanilla.
    /// </summary>
    private static HandbookState? StateFor(GuiDialogHandbook dialog)
        => Enabled(dialog) && !VanillaUiHost.ShouldYieldOnOpen(Feature) ? Kit.StateFor(dialog, true) : null;

    /// <summary>Replaces <c>GuiDialogHandbook.initOverviewGui</c> (last prefix; nothing when another prefix skipped the original).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool OverviewPrefix(GuiDialogHandbook __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (StateFor(__instance) is not { } state)
        {
            return true;
        }
        try
        {
            ICoreClientAPI capi = VanillaUiHost.Current!.Api;
            HandbookItemFilter? filter = HasItemFilter(__instance) ? state.Filter : null;
            UixHandbookDialog.ComposeOverview(__instance, capi, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex), filter);
            Kit.EnsureThemeSubscription();
            // Vanilla's OnGuiOpened composes the overview (the dialog already counts as opened) before FilterItems.
            if (__instance.IsOpened())
            {
                capi.Logger.VerboseDebug("[BetterUIX] {0}: overview composed on open ({1}): {2}", Name, __instance.GetType().Name,
                    UixHandbookDialog.DescribeState(__instance, filter));
                if (UixHandbookDialog.IsLoading(__instance))
                {
                    LoadWatcher.Watch(capi, __instance);
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, OverviewFailureKey, Name + " (overview)", ex);
            return true;
        }
    }

    /// <summary>Replaces <c>GuiDialogHandbook.initDetailGui</c> (last prefix; nothing when another prefix skipped the original).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool DetailPrefix(GuiDialogHandbook __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (StateFor(__instance) is not { } state)
        {
            return true;
        }
        try
        {
            UixHandbookDialog.ComposeDetail(__instance, VanillaUiHost.Current!.Api, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex));
            Kit.EnsureThemeSubscription();
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, DetailFailureKey, Name + " (detail page)", ex);
            return true;
        }
    }

    /// <summary>
    /// Postfix on <c>GuiDialogHandbook.FilterItems</c> (tab click, search typing, open, recompose): narrows the converted
    /// handbook's list to the selected item category. Vanilla / fallen-back handbooks are untouched; a failure only logs.
    /// </summary>
    public static void FilterItemsPostfix(GuiDialogHandbook __instance)
    {
        if (!Enabled(__instance) || !HasItemFilter(__instance) || !Kit.TryGetLive(__instance, out HandbookState? state))
        {
            return;
        }
        try
        {
            int vanillaShown = UixHandbookDialog.ShownCount(__instance);
            UixHandbookDialog.ApplyItemFilter(__instance, state.Filter);
            if (__instance.IsOpened())
            {
                // Diagnostics for "empty handbook" reports: vanilla's result vs. after the category filter, and why.
                VanillaUiHost.Current?.Logger.VerboseDebug("[BetterUIX] {0}: FilterItems: vanilla shown={1}, after category filter: {2}", Name,
                    vanillaShown, UixHandbookDialog.DescribeState(__instance, state.Filter));
            }
        }
        catch (Exception ex)
        {
            if (!filterFailureLogged)
            {
                filterFailureLogged = true;
                VanillaUiHost.Current?.Logger.Error("[BetterUIX] {0}: the item category filter failed; the list shows vanilla's results: {1}", Name, ex);
            }
        }
    }

    /// <summary>
    /// The watched handbook's pages finished loading while it was open (main thread, <see cref="HandbookLoadWatcher"/>): rebuild the
    /// overview (category dropdown from the loaded pages) and re-run the filter. Skipped when the handbook is no longer converted.
    /// </summary>
    private static void OnPagesLoaded(GuiDialogHandbook dialog)
    {
        if (!Enabled(dialog) || !Kit.TryGetLive(dialog, out HandbookState? state))
        {
            return;
        }
        try
        {
            UixHandbookDialog.RefreshAfterLoad(dialog);
            VanillaUiHost.Current?.Logger.VerboseDebug("[BetterUIX] {0}: refreshed after the page load: {1}", Name,
                UixHandbookDialog.DescribeState(dialog, HasItemFilter(dialog) ? state.Filter : null));
        }
        catch (Exception ex)
        {
            ILogger? logger = VanillaUiHost.Current?.Logger;
            if (!refreshFailureLogged)
            {
                refreshFailureLogged = true;
                logger?.Warning("[BetterUIX] {0}: refreshing the list after the pages loaded failed; reopen the handbook to see them: {1}", Name, ex);
            }
            else
            {
                logger?.VerboseDebug("[BetterUIX] {0}: refreshing the list after the pages loaded failed again: {1}", Name, ex.Message);
            }
        }
    }

    /// <summary>Recomposes the open converted handbook (fonts, metrics and list textures are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiDialogHandbook handbook || !Enabled(dialog) || !Kit.TryGetLive(dialog, out _))
            {
                continue;
            }
            try
            {
                UixHandbookDialog.Recompose(handbook);
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the {0} after a theme change failed: {1}", Name, ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset()
    {
        Kit.Reset();
        LoadWatcher.Reset();
        filterFailureLogged = false;
        refreshFailureLogged = false;
    }
}
