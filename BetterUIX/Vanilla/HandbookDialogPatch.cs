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
/// return false. Only the exact type <see cref="GuiDialogSurvivalHandbook"/> is converted (the command handbook and mods' subclasses
/// stay vanilla), and the whole handbook stays vanilla when another Harmony owner patches either method. Any exception while
/// building is logged (once per page kind, then as warnings), the instance stays vanilla for the rest of the session and the
/// prefix returns true so vanilla's method runs (its <c>CreateCompo</c> disposes our partial composer: same name). A BetterUIX theme
/// change recomposes an open converted handbook on the next tick. Shared scaffolding: <see cref="VanillaDialogPatchKit{TState}"/>.
/// </summary>
internal static class HandbookDialogPatch
{
    public const string Name = "handbook dialog";

    private const string OverviewFailureKey = "overview";
    private const string DetailFailureKey = "detail";
    private const string ForeignKey = "handbook";

    private static readonly VanillaDialogPatchKit<HandbookState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-handbook-theme", RecomposeOpenDialogs);

    private sealed class HandbookState : VanillaDialogState
    {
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
        harmony.Patch(overview, prefix: new HarmonyMethod(typeof(HandbookDialogPatch), nameof(OverviewPrefix)));
        try
        {
            harmony.Patch(detail, prefix: new HarmonyMethod(typeof(HandbookDialogPatch), nameof(DetailPrefix)));
        }
        catch
        {
            harmony.Unpatch(overview, HarmonyPatchType.All, harmony.Id);
            throw;
        }
        return new MethodBase[] { overview, detail };
    }

    private static bool Enabled(GuiDialog dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceHandbookDialog: true } && VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogSurvivalHandbook));

    /// <summary>The state of a handbook that should be converted now, or null (run vanilla).</summary>
    private static HandbookState? StateFor(GuiDialogHandbook dialog)
        => Enabled(dialog) && !HasForeignPatches() ? Kit.StateFor(dialog, true) : null;

    /// <summary>Another mod patches the handbook's compose methods: the handbook stays vanilla (checked once, cached).</summary>
    private static bool HasForeignPatches()
        => Kit.HasForeignPatches(ForeignKey, Name, "the handbook (initOverviewGui / initDetailGui)", UixHandbookDialog.OverviewMethod,
            UixHandbookDialog.DetailMethod);

    /// <summary>Replaces <c>GuiDialogHandbook.initOverviewGui</c>.</summary>
    public static bool OverviewPrefix(GuiDialogHandbook __instance)
    {
        if (StateFor(__instance) is not { } state)
        {
            return true;
        }
        try
        {
            UixHandbookDialog.ComposeOverview(__instance, VanillaUiHost.Current!.Api, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex));
            Kit.EnsureThemeSubscription();
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, OverviewFailureKey, Name + " (overview)", ex);
            return true;
        }
    }

    /// <summary>Replaces <c>GuiDialogHandbook.initDetailGui</c>.</summary>
    public static bool DetailPrefix(GuiDialogHandbook __instance)
    {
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
    public static void Reset() => Kit.Reset();
}
