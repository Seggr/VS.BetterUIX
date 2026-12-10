using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the generic JSON dialogs (batch 7c, tier C, <see cref="UixVanillaUiConfig.ReplaceJsonDialogs"/>), see <see cref="UixJsonDialogs"/>:
/// <c>json dialog</c> = REPLACING prefix on the public <c>GuiJsonDialog.ComposeDialog(bool)</c> (both constructors and <c>Recompose</c>). Gated on
/// the exact <see cref="GuiJsonDialog"/> type, the allow-list of dialog codes (<see cref="UixJsonDialogLayout.IsAllowed"/>: <c>tpManager</c> and
/// <c>worldedit-*</c>; other mods' JSON dialogs stay vanilla) and yield mode (<see cref="UixCompatFeatures.ReplaceJsonDialogs"/>, re-evaluated per
/// compose: another mod patching <c>ComposeDialog</c> keeps it vanilla; the prefix runs last and does nothing when another prefix already
/// skipped the original). Any exception logs once and runs
/// vanilla's compose (its <c>CreateCompo</c> replaces our partial composer); that dialog instance then stays vanilla. A theme change recomposes
/// the open converted dialogs on the next tick with <c>OnSet</c> held back (vanilla's compose would echo every value to it) and the number fields'
/// <see cref="GuiElementNumberInput.DisableButtonFocus"/> kept (WorldEdit sets it on <c>numberinput-5</c> after opening).
/// </summary>
internal static class JsonDialogPatch
{
    public const string Name = "json dialog";

    private static readonly VanillaDialogPatchKit<JsonDialogState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-jsondialog-theme", RecomposeOpenDialogs);

    private sealed class JsonDialogState : VanillaDialogState
    {
        /// <summary>Our composer is installed (the last compose was ours).</summary>
        public bool Composed;
    }

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        if (UixJsonDialogs.MissingMember() is { } missing)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla JSON dialogs.", Name, missing);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceJsonDialogs, UixTargetRole.Compose, UixJsonDialogs.ComposeMethod);
        harmony.Patch(UixJsonDialogs.ComposeMethod!, prefix: VanillaCompat.LastPrefix(typeof(JsonDialogPatch), nameof(ComposePrefix)));
        return UixJsonDialogs.ComposeMethod;
    }

    /// <summary>Replaces <c>GuiJsonDialog.ComposeDialog</c>; returns true (run vanilla) on any problem (runs last; nothing when skipped).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiJsonDialog __instance, bool focusFirstElement, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceJsonDialogs: true } || !VanillaDialogPatchKit.IsExact(__instance, typeof(GuiJsonDialog))
                || UixJsonDialogs.SettingsOf(__instance) is not { } settings || !UixJsonDialogLayout.IsAllowed(settings.Code)
                || VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceJsonDialogs)
                || Kit.StateFor(__instance, true) is not { } state || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            bool composed = UixComposeFallback.TryCompose(() => UixJsonDialogs.Compose(__instance, settings, capi, focusFirstElement),
                ex => Kit.Fail(state, Name, $"{Name} '{settings.Code}'", ex));
            state.Composed = composed;
            if (composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !composed;
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", Name, ex.Message);
            return true;
        }
    }

    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceJsonDialogs: true })
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiJsonDialog json || !VanillaDialogPatchKit.IsExact(dialog, typeof(GuiJsonDialog)) || !Kit.TryGetLive(dialog, out JsonDialogState? state)
                || !state.Composed || UixJsonDialogs.SettingsOf(json) is not { } settings)
            {
                continue;
            }
            OnValueSetDelegate? onSet = settings.OnSet;
            try
            {
                var noFocusButtons = new List<string>();
                if (dialog.Composers[UixJsonDialogs.ComposerPrefix + settings.Code] is { } old)
                {
                    foreach (string key in NumberInputKeys(settings))
                    {
                        if (old.GetElement(key) is GuiElementNumberInput { DisableButtonFocus: true })
                        {
                            noFocusButtons.Add(key);
                        }
                    }
                }
                settings.OnSet = null;
                json.ComposeDialog(focusFirstElement: false);
                if (dialog.Composers[UixJsonDialogs.ComposerPrefix + settings.Code] is { } now)
                {
                    foreach (string key in noFocusButtons)
                    {
                        if (now.GetElement(key) is GuiElementNumberInput input)
                        {
                            input.DisableButtonFocus = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the JSON dialog '{0}' after a theme change failed: {1}", settings.Code, ex.Message);
            }
            finally
            {
                settings.OnSet = onSet;
            }
        }
    }

    /// <summary>The <c>numberinput-n</c> keys of a dialog (vanilla numbering: every element counts).</summary>
    private static IEnumerable<string> NumberInputKeys(JsonDialogSettings settings)
    {
        int n = 1;
        foreach (DialogRow row in settings.Rows ?? Array.Empty<DialogRow>())
        {
            foreach (DialogElement element in row.Elements ?? Array.Empty<DialogElement>())
            {
                if (element.Type == EnumDialogElementType.NumberInput)
                {
                    yield return "numberinput-" + n;
                }
                n++;
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
