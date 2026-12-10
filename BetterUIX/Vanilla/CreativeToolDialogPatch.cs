using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.ServerMods;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the creative / admin tool dialogs (batch 7b, tier C, <see cref="UixVanillaUiConfig.ReplaceCreativeToolDialogs"/>) to the compact
/// themed shell (<see cref="UixCreativeToolDialogs"/>), each as a POSTFIX after vanilla composed, with the set-aside fallback
/// (<see cref="VanillaDialogPatchKit.TrySetAside"/>: vanilla's composer is detached while ours is built under its name and restored on any
/// failure, logged once per kind, the instance then stays vanilla):
/// <list type="bullet">
/// <item><c>command block dialog</c> / <c>conditional block dialog</c> / <c>ticker block dialog</c>: the constructors of
/// <see cref="GuiDialogBlockEntityCommand"/> / <see cref="GuiDialogBlockEntityConditional"/> / <see cref="GuiDialogBlockEntityTicker"/>
/// (base <see cref="GuiDialogBlockEntity"/>: floaty positioning and the range check keep working on <c>SingleComposer</c>).</item>
/// <item><c>loot randomizer dialog</c>: <see cref="GuiDialogItemLootRandomizer"/>'s private <c>createDialog</c> (both constructors).</item>
/// <item><c>stack randomizer dialog</c> / <c>tile constraint dialog</c>: the constructors of <see cref="GuiDialogItemStackRandomizer"/> /
/// <see cref="GuiDialogTiledDungeon"/>.</item>
/// <item><c>macro editor</c>: the internal <c>GuiDialogMacroEditor</c>'s private <c>ComposeDialog</c> (constructor and every open), plus
/// postfixes on <c>OnSaveMacro</c> (duplicate name = the name field's invalid state) and <c>OnMouseDown</c> / <c>OnKeyUp</c> (vanilla's hotkey
/// capture writes white / error colours: mapped to the theme).</item>
/// <item><c>worldedit scroll tool mode</c> / <c>worldedit file confirmation</c> (VSCreativeMod, resolved by name; skipped silently without the
/// mod): <c>WorldEditScrollToolMode.ComposeDialog</c> and <c>GuiDialogConfirmAcceptFile.Compose</c>.</item>
/// </list>
/// Exact types only. Yield mode, one feature per dialog (<see cref="FeatureOf"/>, re-evaluated per compose): another mod patching a dialog's
/// compose method / constructor (any patch), or a prefix / transpiler on the macro editor's save / hotkey methods, keeps that dialog vanilla.
/// The composers are never disposed on close (the randomizer
/// and tile constraint block entities read <c>Attributes</c> from them after closing). A BetterUIX theme change rebuilds the open converted
/// dialogs on the next tick from their current values (unsaved text, switches, the macro slot).
/// </summary>
internal static class CreativeToolDialogPatch
{
    public const string CommandName = "command block dialog";
    public const string ConditionalName = "conditional block dialog";
    public const string TickerName = "ticker block dialog";
    public const string LootRandomizerName = "loot randomizer dialog";
    public const string StackRandomizerName = "stack randomizer dialog";
    public const string TiledDungeonName = "tile constraint dialog";
    public const string MacroEditorName = "macro editor";
    public const string ScrollToolModeName = "worldedit scroll tool mode";
    public const string ConfirmAcceptFileName = "worldedit file confirmation";

    private static readonly VanillaDialogPatchKit<ToolDialogState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-creativetools-theme", RecomposeOpenDialogs);

    private sealed class ToolDialogState : VanillaDialogState
    {
        /// <summary>Our installed composer (null before the first conversion or after a fallback).</summary>
        public GuiComposer? Composer;

        /// <summary>Vanilla's placement (alignment and offsets), captured from its composer.</summary>
        public ElementBounds? VanillaBounds;

        /// <summary>The command / conditional title (constructor argument; needed again on a theme change).</summary>
        public string? Title;
    }

    // ---------- apply ----------

    public static IReadOnlyList<MethodBase>? ApplyCommand(Harmony harmony, ILogger logger)
        => ApplyConstructor(harmony, logger, CreativeToolKind.Command, typeof(GuiDialogBlockEntityCommand),
            new[] { typeof(BlockPos), typeof(string), typeof(bool), typeof(ICoreClientAPI), typeof(string) }, nameof(CommandPostfix));

    public static IReadOnlyList<MethodBase>? ApplyConditional(Harmony harmony, ILogger logger)
        => ApplyConstructor(harmony, logger, CreativeToolKind.Conditional, typeof(GuiDialogBlockEntityConditional),
            new[] { typeof(BlockPos), typeof(string), typeof(bool), typeof(ICoreClientAPI), typeof(string) }, nameof(ConditionalPostfix));

    public static IReadOnlyList<MethodBase>? ApplyTicker(Harmony harmony, ILogger logger)
        => ApplyConstructor(harmony, logger, CreativeToolKind.Ticker, typeof(GuiDialogBlockEntityTicker),
            new[] { typeof(BlockPos), typeof(int), typeof(bool), typeof(ICoreClientAPI) }, nameof(TickerPostfix));

    public static IReadOnlyList<MethodBase>? ApplyLootRandomizer(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, CreativeToolKind.LootRandomizer, typeof(GuiDialogItemLootRandomizer), "createDialog",
            new[] { typeof(float[]), typeof(string) }, nameof(LootPostfix));

    public static IReadOnlyList<MethodBase>? ApplyStackRandomizer(Harmony harmony, ILogger logger)
        => ApplyConstructor(harmony, logger, CreativeToolKind.StackRandomizer, typeof(GuiDialogItemStackRandomizer),
            new[] { typeof(float), typeof(ICoreClientAPI) }, nameof(DialogPostfix));

    public static IReadOnlyList<MethodBase>? ApplyTiledDungeon(Harmony harmony, ILogger logger)
        => ApplyConstructor(harmony, logger, CreativeToolKind.TiledDungeon, typeof(GuiDialogTiledDungeon),
            new[] { typeof(string), typeof(string), typeof(string), typeof(ICoreClientAPI) }, nameof(DialogPostfix));

    public static IReadOnlyList<MethodBase>? ApplyMacroEditor(Harmony harmony, ILogger logger)
    {
        Type? type = UixCreativeToolDialogs.MacroEditorType;
        if (Missing(logger, CreativeToolKind.MacroEditor))
        {
            return null;
        }
        MethodInfo? compose = AccessTools.DeclaredMethod(type!, "ComposeDialog", Type.EmptyTypes);
        MethodInfo? save = AccessTools.DeclaredMethod(type!, "OnSaveMacro", Type.EmptyTypes);
        MethodInfo? mouseDown = AccessTools.DeclaredMethod(type!, nameof(GuiDialog.OnMouseDown), new[] { typeof(MouseEvent) });
        MethodInfo? keyUp = AccessTools.DeclaredMethod(type!, nameof(GuiDialog.OnKeyUp), new[] { typeof(KeyEvent) });
        if (compose is null || save is null || mouseDown is null || keyUp is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiDialogMacroEditor.ComposeDialog / OnSaveMacro / OnMouseDown / OnKeyUp was not found; keeping the vanilla dialog.",
                MacroEditorName);
            return null;
        }
        MethodBase[] targets = { compose, save, mouseDown, keyUp };
        string feature = FeatureOf(CreativeToolKind.MacroEditor);
        VanillaUiHost.AddCompatTargets(feature, UixTargetRole.Compose, compose);
        VanillaUiHost.AddCompatTargets(feature, UixTargetRole.Other, save, mouseDown, keyUp);
        try
        {
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), nameof(MacroComposePostfix)));
            harmony.Patch(save, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), nameof(MacroSavePostfix)));
            harmony.Patch(mouseDown, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), nameof(MacroHotkeyPostfix)));
            harmony.Patch(keyUp, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), nameof(MacroHotkeyPostfix)));
        }
        catch
        {
            // Only this class's own patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, targets, typeof(CreativeToolDialogPatch));
            throw;
        }
        return targets;
    }

    public static IReadOnlyList<MethodBase>? ApplyScrollToolMode(Harmony harmony, ILogger logger)
        => UixCreativeToolDialogs.ScrollToolModeType is not { } type ? null
            : ApplyMethod(harmony, logger, CreativeToolKind.ScrollToolMode, type, "ComposeDialog", Type.EmptyTypes, nameof(DialogPostfix));

    public static IReadOnlyList<MethodBase>? ApplyConfirmAcceptFile(Harmony harmony, ILogger logger)
        => UixCreativeToolDialogs.ConfirmAcceptFileType is not { } type ? null
            : ApplyMethod(harmony, logger, CreativeToolKind.ConfirmAcceptFile, type, "Compose", Type.EmptyTypes, nameof(DialogPostfix));

    private static IReadOnlyList<MethodBase>? ApplyConstructor(Harmony harmony, ILogger logger, CreativeToolKind kind, Type type, Type[] parameters,
        string postfix)
    {
        if (Missing(logger, kind))
        {
            return null;
        }
        ConstructorInfo? ctor = AccessTools.DeclaredConstructor(type, parameters);
        if (ctor is null)
        {
            logger.Warning("[BetterUIX] {0}: the {1} constructor was not found; keeping the vanilla dialog.", NameOf(kind), type.Name);
            return null;
        }
        // Our postfix rebuilds the composer the constructor built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, ctor);
        harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), postfix));
        return new MethodBase[] { ctor };
    }

    private static IReadOnlyList<MethodBase>? ApplyMethod(Harmony harmony, ILogger logger, CreativeToolKind kind, Type type, string name, Type[] parameters,
        string postfix)
    {
        if (Missing(logger, kind))
        {
            return null;
        }
        MethodInfo? target = AccessTools.DeclaredMethod(type, name, parameters);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2} was not found; keeping the vanilla dialog.", NameOf(kind), type.Name, name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(CreativeToolDialogPatch), postfix));
        return new MethodBase[] { target };
    }

    private static bool Missing(ILogger logger, CreativeToolKind kind)
    {
        string? missing = UixCreativeToolDialogs.MissingMember(kind);
        if (missing is null)
        {
            return false;
        }
        logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", NameOf(kind), missing);
        return true;
    }

    /// <summary>The yield-mode feature id of a dialog kind (<see cref="UixCompatFeatures"/>).</summary>
    public static string FeatureOf(CreativeToolKind kind) => kind switch
    {
        CreativeToolKind.Command => UixCompatFeatures.ReplaceCommandBlockDialog,
        CreativeToolKind.Conditional => UixCompatFeatures.ReplaceConditionalBlockDialog,
        CreativeToolKind.Ticker => UixCompatFeatures.ReplaceTickerBlockDialog,
        CreativeToolKind.LootRandomizer => UixCompatFeatures.ReplaceLootRandomizerDialog,
        CreativeToolKind.StackRandomizer => UixCompatFeatures.ReplaceStackRandomizerDialog,
        CreativeToolKind.TiledDungeon => UixCompatFeatures.ReplaceTiledDungeonDialog,
        CreativeToolKind.MacroEditor => UixCompatFeatures.ReplaceMacroEditorDialog,
        CreativeToolKind.ScrollToolMode => UixCompatFeatures.ReplaceScrollToolModeDialog,
        _ => UixCompatFeatures.ReplaceConfirmAcceptFileDialog,
    };

    public static string NameOf(CreativeToolKind kind) => kind switch
    {
        CreativeToolKind.Command => CommandName,
        CreativeToolKind.Conditional => ConditionalName,
        CreativeToolKind.Ticker => TickerName,
        CreativeToolKind.LootRandomizer => LootRandomizerName,
        CreativeToolKind.StackRandomizer => StackRandomizerName,
        CreativeToolKind.TiledDungeon => TiledDungeonName,
        CreativeToolKind.MacroEditor => MacroEditorName,
        CreativeToolKind.ScrollToolMode => ScrollToolModeName,
        _ => ConfirmAcceptFileName,
    };

    // ---------- gating ----------

    /// <summary>The kind of an exact vanilla type (subclasses stay vanilla), or null.</summary>
    private static CreativeToolKind? KindOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(GuiDialogBlockEntityCommand))
        {
            return CreativeToolKind.Command;
        }
        if (type == typeof(GuiDialogBlockEntityConditional))
        {
            return CreativeToolKind.Conditional;
        }
        if (type == typeof(GuiDialogBlockEntityTicker))
        {
            return CreativeToolKind.Ticker;
        }
        if (type == typeof(GuiDialogItemLootRandomizer))
        {
            return CreativeToolKind.LootRandomizer;
        }
        if (type == typeof(GuiDialogItemStackRandomizer))
        {
            return CreativeToolKind.StackRandomizer;
        }
        if (type == typeof(GuiDialogTiledDungeon))
        {
            return CreativeToolKind.TiledDungeon;
        }
        if (type == UixCreativeToolDialogs.MacroEditorType)
        {
            return CreativeToolKind.MacroEditor;
        }
        if (type == UixCreativeToolDialogs.ScrollToolModeType)
        {
            return CreativeToolKind.ScrollToolMode;
        }
        return type == UixCreativeToolDialogs.ConfirmAcceptFileType ? CreativeToolKind.ConfirmAcceptFile : null;
    }

    private static bool Enabled => VanillaDialogPatchKit.ActiveConfig is { ReplaceCreativeToolDialogs: true };

    /// <summary>Yield mode of one dialog kind, re-evaluated now (once per compose).</summary>
    private static bool Yields(CreativeToolKind kind) => VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind));

    // ---------- postfixes ----------

    public static void CommandPostfix(GuiDialogBlockEntityCommand __instance, string title) => Convert(__instance, CreativeToolKind.Command, title);

    public static void ConditionalPostfix(GuiDialogBlockEntityConditional __instance, string title) => Convert(__instance, CreativeToolKind.Conditional, title);

    public static void TickerPostfix(GuiDialogBlockEntityTicker __instance) => Convert(__instance, CreativeToolKind.Ticker, null);

    public static void LootPostfix(GuiDialogItemLootRandomizer __instance) => Convert(__instance, CreativeToolKind.LootRandomizer, null);

    /// <summary>Kinds without extra arguments (the kind comes from the exact type).</summary>
    public static void DialogPostfix(GuiDialog __instance)
    {
        if (KindOf(__instance) is { } kind)
        {
            Convert(__instance, kind, null);
        }
    }

    public static void MacroComposePostfix(GuiDialog __instance) => Convert(__instance, CreativeToolKind.MacroEditor, null);

    /// <summary>Converts the composer vanilla just built. Never throws into vanilla.</summary>
    private static void Convert(GuiDialog dialog, CreativeToolKind kind, string? title)
    {
        try
        {
            if (!Enabled || KindOf(dialog) != kind || dialog.SingleComposer is null || Yields(kind) || Kit.StateFor(dialog, true) is not { } state)
            {
                return;
            }
            if (title is not null)
            {
                state.Title = title;
            }
            Rebuild(dialog, state, kind, fromVanilla: true);
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", NameOf(kind), ex.Message);
        }
    }

    /// <summary>Builds ours from the current composer (vanilla's, or ours on a theme change) with the set-aside fallback.</summary>
    private static void Rebuild(GuiDialog dialog, ToolDialogState state, CreativeToolKind kind, bool fromVanilla)
    {
        if (VanillaUiHost.Current?.Api is not { } capi || dialog.SingleComposer is not { } current)
        {
            return;
        }
        if (fromVanilla || state.VanillaBounds is null)
        {
            state.VanillaBounds = UixBlockEntityInventoryDialog.PristineBounds(current);
        }
        ElementBounds placement = state.VanillaBounds;
        var gate = new ToolDialogGate();
        string name = NameOf(kind);
        bool ok = VanillaDialogPatchKit.TrySetAside(current,
            () => UixCreativeToolDialogs.Build(kind, dialog, capi, current, placement, state.Title, gate, ex => VanillaDialogPatchKit.LogElementFailure(name, ex)),
            composer => dialog.SingleComposer = composer,
            ex => Kit.Fail(state, kind, name, ex),
            name);
        state.Composer = ok ? dialog.SingleComposer : null;
        if (ok)
        {
            gate.Live = true;
            Kit.EnsureThemeSubscription();
        }
    }

    /// <summary>Our composer is installed on this live (not fallen back) dialog.</summary>
    private static bool Installed(GuiDialog dialog, out GuiComposer composer)
    {
        if (Kit.TryGetLive(dialog, out ToolDialogState? state) && state.Composer is { } own && ReferenceEquals(dialog.SingleComposer, own))
        {
            composer = own;
            return true;
        }
        composer = null!;
        return false;
    }

    /// <summary>After vanilla's Save: its duplicate-name colour becomes the name field's invalid state; the editor keeps the theme text colour.</summary>
    public static void MacroSavePostfix(GuiDialog __instance)
    {
        try
        {
            if (!Installed(__instance, out GuiComposer composer) || UixRuntime.Current?.Theme is not { } theme
                || composer.GetElement(UixCreativeToolDialogs.MacroNameKey) is not UixTextEditor editor)
            {
                return;
            }
            bool error = UixCreativeToolDialogLayout.SameColor(editor.Font.Color, GuiStyle.ErrorTextColor);
            if (composer.GetElement(UixCreativeToolDialogs.MacroNameChromeKey) is UixTextFieldBase chrome)
            {
                chrome.Invalid = error;
            }
            double[] text = theme.Colors.Text.ToDoubles();
            text[3] = editor.Font.Color is { Length: 4 } c ? c[3] : text[3];
            if (!UixCreativeToolDialogLayout.SameColor(editor.Font.Color, text))
            {
                editor.Font.Color = text;
                editor.SetValueSilently(editor.GetText());
            }
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(MacroEditorName + " name", ex);
        }
    }

    /// <summary>After vanilla's hotkey capture code ran: its white / error text colours become the theme's (the capture itself is vanilla).</summary>
    public static void MacroHotkeyPostfix(GuiDialog __instance)
    {
        try
        {
            if (!Installed(__instance, out GuiComposer composer) || UixRuntime.Current?.Theme is not { } theme
                || composer.GetElement(UixCreativeToolDialogs.HotkeyKey) is not GuiElementDynamicText hotkey
                || !UixCreativeToolDialogs.IsVanillaHotkeyColor(hotkey.Font.Color))
            {
                return;
            }
            hotkey.Font.Color = UixCreativeToolDialogs.HotkeyColor(hotkey.Font.Color, theme);
            hotkey.RecomposeText();
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(MacroEditorName + " hotkey", ex);
        }
    }

    // ---------- theme ----------

    /// <summary>Rebuilds every open dialog that still shows our composer (from its current values).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (!Enabled)
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (KindOf(dialog) is not { } kind || !Kit.TryGetLive(dialog, out ToolDialogState? state) || state.Composer is null
                || !ReferenceEquals(dialog.SingleComposer, state.Composer))
            {
                continue;
            }
            try
            {
                Rebuild(dialog, state, kind, fromVanilla: false);
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the {0} after a theme change failed: {1}", NameOf(kind), ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset()
    {
        Kit.Reset();
    }
}
