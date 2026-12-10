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
/// Converts character creation and the barber (batch 6b, tier C, <see cref="UixVanillaUiConfig.ReplaceCharacterCreation"/>): a
/// REPLACING prefix on the protected <c>GuiDialogCreateCharacter.ComposeGuis</c> (called on open, on a tab click and by Confirm Skin)
/// builds the BetterUIX composer with <see cref="UixCharacterCreationDialog"/> and returns false. Only the exact types
/// <see cref="GuiDialogCreateCharacter"/> (first join, <c>.charsel</c>) and <see cref="GuiDialogHairStyling"/> (barber) are converted;
/// mods' subclasses stay vanilla, and both stay vanilla in yield mode (<see cref="UixCompatFeatures.ReplaceCharacterCreation"/>, re-evaluated per
/// compose) when another mod patches <c>ComposeGuis</c>, <c>changeClass</c> or <c>OnRandomizeSkin</c> (any patch kind: the latter two read
/// element keys our composer changes). The prefix runs last and does nothing when another prefix already skipped the original. The first-join dialog must never block play: any exception while building is logged (once per dialog kind,
/// then as warnings), the instance stays vanilla for the rest of its life and the prefix returns true so vanilla's
/// <c>ComposeGuis</c> runs (its <c>CreateCompo</c> disposes our partial composer: same name) — see <see cref="UixComposeFallback"/>. A
/// BetterUIX theme change recomposes an open converted dialog on the next tick. Shared scaffolding:
/// <see cref="VanillaDialogPatchKit{TState}"/>.
/// </summary>
internal static class CharacterCreationPatch
{
    public const string Name = "character creation";

    private const string CreateFailureKey = "create";
    private const string BarberFailureKey = "barber";
    private const string Feature = UixCompatFeatures.ReplaceCharacterCreation;

    private static readonly VanillaDialogPatchKit<CharacterCreationState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-charcreate-theme", RecomposeOpenDialogs);

    private sealed class CharacterCreationState : VanillaDialogState
    {
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        string? missing = UixCharacterCreationDialog.MissingMember();
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", Name, missing);
            return null;
        }
        MethodInfo target = UixCharacterCreationDialog.TargetMethod!;
        // changeClass / OnRandomizeSkin read element keys our composer changes: any foreign patch there (postfix too) yields, like the compose.
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Compose, target, UixCharacterCreationDialog.ChangeClassMethod,
            UixCharacterCreationDialog.RandomizeMethod);
        harmony.Patch(target, prefix: VanillaCompat.LastPrefix(typeof(CharacterCreationPatch), nameof(ComposePrefix)));
        return new MethodBase[] { target };
    }

    private static bool Enabled(GuiDialog dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceCharacterCreation: true }
            && (VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogCreateCharacter)) || VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogHairStyling)));

    /// <summary>Replaces <c>GuiDialogCreateCharacter.ComposeGuis</c>; returns true (run vanilla) on any problem (runs last; nothing when skipped).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiDialogCreateCharacter __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (!Enabled(__instance) || VanillaUiHost.ShouldYieldOnOpen(Feature) || Kit.StateFor(__instance, true) is not { } state
                || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            bool barber = __instance is GuiDialogHairStyling;
            bool composed = UixComposeFallback.TryCompose(
                () => UixCharacterCreationDialog.Compose(__instance, capi, ex => VanillaDialogPatchKit.LogElementFailure(Name, ex)),
                ex => Kit.Fail(state, barber ? BarberFailureKey : CreateFailureKey, Name + (barber ? " (barber)" : " (character creation)"), ex));
            if (composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !composed;
        }
        catch (Exception ex)
        {
            // The gating itself failed: never block the (first-join) dialog.
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", Name, ex.Message);
            return true;
        }
    }

    /// <summary>Recomposes the open converted dialogs (fonts and metrics are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiDialogCreateCharacter character || !Enabled(dialog) || !Kit.TryGetLive(dialog, out _))
            {
                continue;
            }
            try
            {
                UixCharacterCreationDialog.Recompose(character);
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
