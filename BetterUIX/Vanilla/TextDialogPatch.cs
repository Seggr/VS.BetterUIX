using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the vanilla text dialogs (batch 5, tier C) to BetterUIX windows composed by <see cref="UixTextDialogs"/>:
/// <list type="bullet">
/// <item><c>text input dialog</c> (<see cref="UixVanillaUiConfig.ReplaceTextInputDialogs"/>): postfixes on the constructors of
/// <see cref="GuiDialogTextInput"/> (writing surfaces) and <see cref="GuiDialogBlockEntityTextInput"/> (signs, labelled chests,
/// chiseled block names), which compose in their constructors.</item>
/// <item><c>sign post dialog</c> (same key): postfix on the <see cref="GuiDialogSignPost"/> constructor.</item>
/// <item><c>readonly book dialog</c> / <c>editable book dialog</c> (<see cref="UixVanillaUiConfig.ReplaceBookDialogs"/>): postfixes on
/// <see cref="GuiDialogReadonlyBook"/>.Compose and <see cref="GuiDialogEditableBook"/>.Compose.</item>
/// <item><c>journal dialog</c> (<see cref="UixVanillaUiConfig.ReplaceJournalDialog"/>): postfixes on <see cref="GuiDialogJournal"/>'s
/// private ComposeDialog (entry list, composer <c>loreList</c>) and onClickItem (reading window, <c>loreItem</c>).</item>
/// <item><c>confirm dialog</c> (<see cref="UixVanillaUiConfig.ReplaceConfirmDialog"/>): postfix on <see cref="GuiDialogConfirm"/>'s
/// private Compose.</item>
/// </list>
/// The dialog objects stay vanilla: their own private handlers run every button, save, packet and page turn. Only the exact
/// vanilla types are converted (mods' subclasses stay vanilla). Yield mode, one feature per dialog (<see cref="FeatureOf"/>, re-evaluated per
/// compose): another mod patching a dialog's compose method / constructor keeps that dialog vanilla. The composer vanilla just built is detached from the global
/// composer registry while ours is built under the same name, so a failure (logged once per kind, then as warnings) restores
/// vanilla's composer untouched and leaves that dialog instance vanilla for the rest of its life. While dialogs are open, a
/// BetterUIX theme change recomposes them (queued to the next tick).
/// </summary>
internal static class TextDialogPatch
{
    public const string TextInputName = "text input dialog";
    public const string SignPostName = "sign post dialog";
    public const string ReadonlyBookName = "readonly book dialog";
    public const string EditableBookName = "editable book dialog";
    public const string JournalName = "journal dialog";
    public const string ConfirmName = "confirm dialog";

    private static readonly VanillaDialogPatchKit<DialogState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-textdialogs-theme", RecomposeOpenDialogs);

    /// <summary>Per dialog instance: our composers (by slot), vanilla's placements (by slot) and whether it fell back to vanilla.</summary>
    private sealed class DialogState : VanillaDialogState
    {
        public readonly Dictionary<string, GuiComposer> Composers = new();
        public readonly Dictionary<string, ElementBounds> VanillaBounds = new();
    }

    // ---------- apply ----------

    public static IReadOnlyList<MethodBase>? ApplyTextInput(Harmony harmony, ILogger logger)
    {
        if (!Ready(logger, TextDialogKind.TextInput, TextInputName))
        {
            return null;
        }
        ConstructorInfo? plain = AccessTools.DeclaredConstructor(typeof(GuiDialogTextInput),
            new[] { typeof(string), typeof(string), typeof(ICoreClientAPI), typeof(TextAreaConfig) });
        ConstructorInfo? blockEntity = AccessTools.DeclaredConstructor(typeof(GuiDialogBlockEntityTextInput),
            new[] { typeof(string), typeof(BlockPos), typeof(string), typeof(ICoreClientAPI), typeof(TextAreaConfig) });
        if (plain is null || blockEntity is null)
        {
            logger.Warning("[BetterUIX] {0}: a GuiDialogTextInput / GuiDialogBlockEntityTextInput constructor was not found; keeping the vanilla dialog.",
                TextInputName);
            return null;
        }
        return PatchAll(harmony, TextDialogKind.TextInput, (plain, nameof(TextInputPostfix)), (blockEntity, nameof(BlockEntityTextInputPostfix)));
    }

    public static IReadOnlyList<MethodBase>? ApplySignPost(Harmony harmony, ILogger logger)
    {
        if (!Ready(logger, TextDialogKind.SignPost, SignPostName))
        {
            return null;
        }
        ConstructorInfo? ctor = AccessTools.DeclaredConstructor(typeof(GuiDialogSignPost),
            new[] { typeof(string), typeof(BlockPos), typeof(string[]), typeof(ICoreClientAPI), typeof(CairoFont) });
        if (ctor is null)
        {
            logger.Warning("[BetterUIX] {0}: the GuiDialogSignPost constructor was not found; keeping the vanilla dialog.", SignPostName);
            return null;
        }
        return PatchAll(harmony, TextDialogKind.SignPost, (ctor, nameof(SignPostPostfix)));
    }

    public static IReadOnlyList<MethodBase>? ApplyReadonlyBook(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, TextDialogKind.ReadonlyBook, ReadonlyBookName, typeof(GuiDialogReadonlyBook), "Compose", nameof(ReadonlyBookPostfix));

    public static IReadOnlyList<MethodBase>? ApplyEditableBook(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, TextDialogKind.EditableBook, EditableBookName, typeof(GuiDialogEditableBook), "Compose", nameof(EditableBookPostfix));

    public static IReadOnlyList<MethodBase>? ApplyJournal(Harmony harmony, ILogger logger)
    {
        if (!Ready(logger, TextDialogKind.JournalList, JournalName))
        {
            return null;
        }
        MethodInfo? list = AccessTools.DeclaredMethod(typeof(GuiDialogJournal), "ComposeDialog", Type.EmptyTypes);
        MethodInfo? item = AccessTools.DeclaredMethod(typeof(GuiDialogJournal), "onClickItem", new[] { typeof(int) });
        if (list is null || item is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiDialogJournal.ComposeDialog / onClickItem was not found; keeping the vanilla dialog.", JournalName);
            return null;
        }
        return PatchAll(harmony, TextDialogKind.JournalList, (list, nameof(JournalListPostfix)), (item, nameof(JournalReaderPostfix)));
    }

    public static IReadOnlyList<MethodBase>? ApplyConfirm(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, TextDialogKind.Confirm, ConfirmName, typeof(GuiDialogConfirm), "Compose", nameof(ConfirmPostfix));

    private static IReadOnlyList<MethodBase>? ApplyMethod(Harmony harmony, ILogger logger, TextDialogKind kind, string name, Type type, string method,
        string postfix)
    {
        if (!Ready(logger, kind, name))
        {
            return null;
        }
        MethodInfo? target = AccessTools.DeclaredMethod(type, method, Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2}() was not found; keeping the vanilla dialog.", name, type.Name, method);
            return null;
        }
        return PatchAll(harmony, kind, (target, postfix));
    }

    private static bool Ready(ILogger logger, TextDialogKind kind, string name)
    {
        string? missing = UixTextDialogs.MissingMember(kind);
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", name, missing);
            return false;
        }
        return true;
    }

    /// <summary>
    /// Patches every target (all or nothing: undoes its own patches when one fails, then rethrows) and registers them as the yield-mode
    /// targets of <paramref name="kind"/>'s feature (compose role: our postfix rebuilds the composer they built).
    /// </summary>
    private static IReadOnlyList<MethodBase> PatchAll(Harmony harmony, TextDialogKind kind, params (MethodBase Target, string Postfix)[] targets)
    {
        var done = new List<MethodBase>();
        foreach ((MethodBase target, string _) in targets)
        {
            VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, target);
        }
        try
        {
            foreach ((MethodBase target, string postfix) in targets)
            {
                done.Add(target);
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(TextDialogPatch), postfix));
            }
            return done;
        }
        catch
        {
            // Only this class's own patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, done, typeof(TextDialogPatch));
            throw;
        }
    }

    /// <summary>The yield-mode feature id of a dialog kind (<see cref="UixCompatFeatures"/>; the journal's two windows share one).</summary>
    public static string FeatureOf(TextDialogKind kind) => kind switch
    {
        TextDialogKind.TextInput => UixCompatFeatures.ReplaceTextInputDialog,
        TextDialogKind.SignPost => UixCompatFeatures.ReplaceSignPostDialog,
        TextDialogKind.ReadonlyBook => UixCompatFeatures.ReplaceReadonlyBookDialog,
        TextDialogKind.EditableBook => UixCompatFeatures.ReplaceEditableBookDialog,
        TextDialogKind.JournalList or TextDialogKind.JournalReader => UixCompatFeatures.ReplaceJournalDialog,
        _ => UixCompatFeatures.ReplaceConfirmDialog,
    };

    public static string NameOf(TextDialogKind kind) => kind switch
    {
        TextDialogKind.TextInput => TextInputName,
        TextDialogKind.SignPost => SignPostName,
        TextDialogKind.ReadonlyBook => ReadonlyBookName,
        TextDialogKind.EditableBook => EditableBookName,
        TextDialogKind.JournalList or TextDialogKind.JournalReader => JournalName,
        _ => ConfirmName,
    };

    // ---------- gating ----------

    /// <summary>Whether <paramref name="kind"/> applies to the exact type of <paramref name="dialog"/> (subclasses stay vanilla).</summary>
    private static bool IsExact(GuiDialog dialog, TextDialogKind kind)
    {
        Type type = dialog.GetType();
        return kind switch
        {
            TextDialogKind.TextInput => type == typeof(GuiDialogTextInput) || type == typeof(GuiDialogBlockEntityTextInput),
            TextDialogKind.SignPost => type == typeof(GuiDialogSignPost),
            TextDialogKind.ReadonlyBook => type == typeof(GuiDialogReadonlyBook),
            TextDialogKind.EditableBook => type == typeof(GuiDialogEditableBook),
            TextDialogKind.JournalList or TextDialogKind.JournalReader => type == typeof(GuiDialogJournal),
            TextDialogKind.Confirm => type == typeof(GuiDialogConfirm),
            _ => false,
        };
    }

    private static bool Enabled(TextDialogKind kind)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { } c)
        {
            return false;
        }
        return kind switch
        {
            TextDialogKind.TextInput or TextDialogKind.SignPost => c.ReplaceTextInputDialogs,
            TextDialogKind.ReadonlyBook or TextDialogKind.EditableBook => c.ReplaceBookDialogs,
            TextDialogKind.JournalList or TextDialogKind.JournalReader => c.ReplaceJournalDialog,
            TextDialogKind.Confirm => c.ReplaceConfirmDialog,
            _ => false,
        };
    }

    /// <summary>The state of an exact-type dialog that should be converted now, or null (yield mode re-evaluated per compose).</summary>
    private static DialogState? StateFor(GuiDialog dialog, TextDialogKind kind)
        => Kit.StateFor(dialog, Enabled(kind) && IsExact(dialog, kind) && dialog.Composers[UixTextDialogs.SlotOf(kind)] is not null
            && !VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind)));

    // ---------- postfixes ----------

    /// <summary>
    /// <see cref="GuiDialogTextInput"/>'s constructor. Also runs as the base constructor of <see cref="GuiDialogBlockEntityTextInput"/>,
    /// which is converted after its own constructor instead (<see cref="BlockEntityTextInputPostfix"/>, its fields are set by then).
    /// </summary>
    public static void TextInputPostfix(GuiDialogTextInput __instance)
    {
        if (__instance.GetType() == typeof(GuiDialogTextInput))
        {
            ConvertTextInput(__instance);
        }
    }

    public static void BlockEntityTextInputPostfix(GuiDialogBlockEntityTextInput __instance)
    {
        if (__instance.GetType() == typeof(GuiDialogBlockEntityTextInput))
        {
            ConvertTextInput(__instance);
        }
    }

    private static void ConvertTextInput(GuiDialogTextInput dialog)
    {
        // A sign config with its own scrollbar (JSON option, no vanilla block uses it) keeps vanilla's scrolling text area.
        if (!TextInputHasScrollbar(dialog))
        {
            Convert(dialog, TextDialogKind.TextInput);
        }
    }

    public static void SignPostPostfix(GuiDialogSignPost __instance) => Convert(__instance, TextDialogKind.SignPost);

    public static void ReadonlyBookPostfix(GuiDialogReadonlyBook __instance) => Convert(__instance, TextDialogKind.ReadonlyBook);

    public static void EditableBookPostfix(GuiDialogEditableBook __instance) => Convert(__instance, TextDialogKind.EditableBook);

    public static void JournalListPostfix(GuiDialogJournal __instance) => Convert(__instance, TextDialogKind.JournalList);

    public static void JournalReaderPostfix(GuiDialogJournal __instance) => Convert(__instance, TextDialogKind.JournalReader);

    public static void ConfirmPostfix(GuiDialogConfirm __instance) => Convert(__instance, TextDialogKind.Confirm);

    private static readonly FieldInfo? SignConfigField = AccessTools.Field(typeof(GuiDialogTextInput), "signConfig");

    private static bool TextInputHasScrollbar(GuiDialogTextInput dialog) => (SignConfigField?.GetValue(dialog) as TextAreaConfig)?.WithScrollbar == true;

    /// <summary>Converts the composer vanilla just built (pristine placement captured).</summary>
    private static void Convert(GuiDialog dialog, TextDialogKind kind)
    {
        if (StateFor(dialog, kind) is { } state)
        {
            Rebuild(dialog, state, kind, fromVanilla: true);
        }
    }

    /// <summary>
    /// Builds our composer for <paramref name="kind"/> from the dialog's current composer in that slot (vanilla's, or ours on a
    /// theme change) and installs it. The current composer is detached from the global registry first, so on any failure it is
    /// put back and reinstalled (the dialog keeps working with it) and the instance is marked vanilla-only.
    /// </summary>
    private static void Rebuild(GuiDialog dialog, DialogState state, TextDialogKind kind, bool fromVanilla)
    {
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        string slot = UixTextDialogs.SlotOf(kind);
        GuiComposer current = dialog.Composers[slot];
        string name = current.DialogName;
        Dictionary<string, GuiComposer>? registry = UixTextDialogs.Registry(current);
        // Detached: creating ours under the same name must not dispose the current composer (it is the fallback).
        bool registeredHere = registry is not null && registry.TryGetValue(name, out GuiComposer? registered) && ReferenceEquals(registered, current);
        bool detached = registeredHere && registry!.Remove(name);
        bool keptAside = registry is not null && (detached || !registeredHere);
        GuiComposer? built = null;
        try
        {
            if (fromVanilla || !state.VanillaBounds.ContainsKey(slot))
            {
                state.VanillaBounds[slot] = UixBlockEntityInventoryDialog.PristineBounds(current);
            }
            built = UixTextDialogs.Build(kind, dialog, capi, current, state.VanillaBounds[slot], ex => LogElementFailure(kind, ex));
            dialog.Composers[slot] = built;
            UixTextDialogs.AfterInstall(kind, dialog, built);
            state.Composers[slot] = built;
            if (!ReferenceEquals(built, current))
            {
                current.Dispose();
            }
            Kit.EnsureThemeSubscription();
        }
        catch (Exception ex)
        {
            Fallback(dialog, state, kind, slot, current, built, registry, detached, keptAside, ex);
        }
    }

    /// <summary>
    /// Our compose failed: disposes our partial composer, puts the previous composer back in the registry and the dialog,
    /// marks the instance vanilla-only and logs (once per kind as an error, then as warnings).
    /// </summary>
    private static void Fallback(GuiDialog dialog, DialogState state, TextDialogKind kind, string slot, GuiComposer previous, GuiComposer? built,
        Dictionary<string, GuiComposer>? registry, bool detached, bool keptAside, Exception ex)
    {
        Kit.Fail(state, kind, NameOf(kind), ex);
        state.Composers.Clear();
        ILogger? logger = VanillaUiHost.Current?.Logger;
        try
        {
            string name = previous.DialogName;
            if (registry is not null && registry.TryGetValue(name, out GuiComposer? partial) && !ReferenceEquals(partial, previous))
            {
                partial.Dispose();
            }
            else if (built is not null && !ReferenceEquals(built, previous))
            {
                built.Dispose();
            }
            if (registry is not null && detached)
            {
                registry[name] = previous;
            }
            dialog.Composers[slot] = previous;
            if (!keptAside)
            {
                logger?.Warning("[BetterUIX] The previous {0} composer could not be kept aside; the dialog may need to be reopened.", NameOf(kind));
            }
        }
        catch (Exception again)
        {
            logger?.Error("[BetterUIX] Restoring the vanilla {0} failed too: {1}", NameOf(kind), again);
        }
    }

    private static void LogElementFailure(TextDialogKind kind, Exception ex) => VanillaDialogPatchKit.LogElementFailure(NameOf(kind), ex);

    // ---------- theme ----------

    /// <summary>Recomposes every open dialog slot that still shows our composer (fonts and metrics are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (!Kit.TryGetLive(dialog, out DialogState? state))
            {
                continue;
            }
            foreach (TextDialogKind kind in Enum.GetValues<TextDialogKind>())
            {
                string slot = UixTextDialogs.SlotOf(kind);
                if (state.Failed || !Enabled(kind) || !IsExact(dialog, kind) || !state.Composers.TryGetValue(slot, out GuiComposer? ours)
                    || !ReferenceEquals(dialog.Composers[slot], ours))
                {
                    continue;
                }
                Rebuild(dialog, state, kind, fromVanilla: false);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session log flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
