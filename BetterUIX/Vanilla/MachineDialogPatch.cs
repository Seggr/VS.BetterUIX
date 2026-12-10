using System;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>The vanilla dialogs restyled by <see cref="MachineDialogPatch"/>.</summary>
internal enum MachineDialogKind
{
    Creature,
    Quern,
    Barrel,
    Firepit,
}

/// <summary>
/// Restyles vanilla's creature contents dialog (VSEssentials <c>GuiDialogCreatureContents</c>, gated by
/// <see cref="UixVanillaUiConfig.ReplaceContainerDialog"/>) and the quern / barrel / firepit dialogs (VSSurvivalMod, gated by
/// <see cref="UixVanillaUiConfig.ReplaceMachineDialogs"/>). The dialog objects stay vanilla (mods checking their types keep
/// working); a Harmony postfix on the method that composes them (<c>Compose(string)</c>, called from the constructor;
/// the private <c>SetupDialog()</c>, called from the constructor / on open / on slot changes) rebuilds <c>SingleComposer</c>
/// under the same key with <see cref="UixMachineDialogs"/>, keeping every vanilla element key, so vanilla's own updates
/// (block entity packets, <c>Redraw()</c> / <c>SetNewText</c> by key, the firepit's fast path that reuses
/// <c>"outputText"</c> / <c>"symbolDrawer"</c>) keep driving the themed elements.
/// <para>
/// Only the exact vanilla types are restyled (subclasses from other mods keep their composer). Any exception while composing
/// is logged (once per dialog kind, then as warnings), the dialog instance stays vanilla for the rest of its life and the
/// vanilla composer is rebuilt by running the original method again with the postfix suppressed. While dialogs are open, a
/// BetterUIX theme change recomposes them.
/// </para>
/// </summary>
internal static class MachineDialogPatch
{
    public const string CreatureName = "creature contents dialog";
    public const string QuernName = "quern dialog";
    public const string BarrelName = "barrel dialog";
    public const string FirepitName = "firepit dialog";

    private const string SetupMethodName = "SetupDialog";
    private const string CreatureComposeMethodName = "Compose";

    private static readonly VanillaDialogPatchKit<DialogState> Kit =
        new("dialog", ThemeRecomposeTiming.Immediate, "betteruix-machinedialogs-theme", RecomposeOpenDialogs);

    [ThreadStatic]
    private static bool suppress;

    /// <summary>Per dialog instance: our composer, vanilla's bounds and whether it fell back to vanilla.</summary>
    private sealed class DialogState : VanillaDialogState
    {
        /// <summary>The composer we built (null before the first build and after a fallback).</summary>
        public GuiComposer? Composer;

        /// <summary>Vanilla's dialog bounds before any saved position (alignment / offsets for our composer).</summary>
        public ElementBounds? VanillaBounds;

        /// <summary>The creature dialog's <c>code</c> argument (title fallback, re-running vanilla's Compose).</summary>
        public string? CreatureCode;

        /// <summary>Creature contents: the window size / resize state (created on the first build).</summary>
        public SlotGridResizer? Resizer;
    }

    public static MethodBase? ApplyCreature(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, MachineDialogKind.Creature, nameof(CreaturePostfix), null);

    public static MethodBase? ApplyQuern(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, MachineDialogKind.Quern, nameof(QuernPostfix), null);

    public static MethodBase? ApplyBarrel(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, MachineDialogKind.Barrel, nameof(BarrelPostfix), null);

    public static MethodBase? ApplyFirepit(Harmony harmony, ILogger logger)
        => Apply(harmony, logger, MachineDialogKind.Firepit, nameof(FirepitPostfix), nameof(FirepitPrefix));

    private static MethodBase? Apply(Harmony harmony, ILogger logger, MachineDialogKind kind, string postfix, string? prefix)
    {
        MethodInfo? target = TargetMethod(kind);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2} was not found; keeping the vanilla dialog.", NameOf(kind), DialogType(kind).Name,
                kind == MachineDialogKind.Creature ? CreatureComposeMethodName + "(string)" : SetupMethodName + "()");
            return null;
        }
        string? missing = UixMachineDialogs.MissingMember(kind);
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", NameOf(kind), missing);
            return null;
        }
        // Our postfix rebuilds the composer the method built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, target);
        harmony.Patch(target,
            prefix: prefix is null ? null : new HarmonyMethod(typeof(MachineDialogPatch), prefix),
            postfix: new HarmonyMethod(typeof(MachineDialogPatch), postfix));
        return target;
    }

    /// <summary>The yield-mode feature id of a dialog kind (<see cref="UixCompatFeatures"/>).</summary>
    private static string FeatureOf(MachineDialogKind kind) => kind switch
    {
        MachineDialogKind.Creature => UixCompatFeatures.ReplaceCreatureContents,
        MachineDialogKind.Quern => UixCompatFeatures.ReplaceQuernDialog,
        MachineDialogKind.Barrel => UixCompatFeatures.ReplaceBarrelDialog,
        _ => UixCompatFeatures.ReplaceFirepitDialog,
    };

    private static MethodInfo? TargetMethod(MachineDialogKind kind) => kind == MachineDialogKind.Creature
        ? AccessTools.DeclaredMethod(typeof(GuiDialogCreatureContents), CreatureComposeMethodName, new[] { typeof(string) })
        : AccessTools.DeclaredMethod(DialogType(kind), SetupMethodName, Type.EmptyTypes);

    private static Type DialogType(MachineDialogKind kind) => kind switch
    {
        MachineDialogKind.Creature => typeof(GuiDialogCreatureContents),
        MachineDialogKind.Quern => typeof(GuiDialogBlockEntityQuern),
        MachineDialogKind.Barrel => typeof(GuiDialogBarrel),
        _ => typeof(GuiDialogBlockEntityFirepit),
    };

    public static string NameOf(MachineDialogKind kind) => kind switch
    {
        MachineDialogKind.Creature => CreatureName,
        MachineDialogKind.Quern => QuernName,
        MachineDialogKind.Barrel => BarrelName,
        _ => FirepitName,
    };

    /// <summary>The kind of an exact vanilla dialog type, or null (subclasses and other dialogs).</summary>
    private static MachineDialogKind? KindOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(GuiDialogCreatureContents))
        {
            return MachineDialogKind.Creature;
        }
        if (type == typeof(GuiDialogBlockEntityQuern))
        {
            return MachineDialogKind.Quern;
        }
        if (type == typeof(GuiDialogBarrel))
        {
            return MachineDialogKind.Barrel;
        }
        if (type == typeof(GuiDialogBlockEntityFirepit))
        {
            return MachineDialogKind.Firepit;
        }
        return null;
    }

    private static bool Enabled(MachineDialogKind kind)
    {
        if (suppress || VanillaDialogPatchKit.ActiveConfig is not { } config)
        {
            return false;
        }
        return kind == MachineDialogKind.Creature ? config.ReplaceContainerDialog : config.ReplaceMachineDialogs;
    }

    /// <summary>The state of an exact-type dialog that should be restyled now, or null (yield mode re-evaluated per compose).</summary>
    private static DialogState? StateFor(GuiDialog dialog, MachineDialogKind kind)
        => Kit.StateFor(dialog, Enabled(kind) && KindOf(dialog) == kind && dialog.SingleComposer is not null
            && !VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind)));

    public static void CreaturePostfix(GuiDialogCreatureContents __instance, string code)
    {
        if (StateFor(__instance, MachineDialogKind.Creature) is not { } state)
        {
            return;
        }
        state.CreatureCode = code;
        Rebuild(__instance, state, MachineDialogKind.Creature, fromVanilla: true);
    }

    public static void QuernPostfix(GuiDialogBlockEntityQuern __instance)
    {
        if (StateFor(__instance, MachineDialogKind.Quern) is { } state)
        {
            Rebuild(__instance, state, MachineDialogKind.Quern, fromVanilla: true);
        }
    }

    public static void BarrelPostfix(GuiDialogBarrel __instance)
    {
        if (StateFor(__instance, MachineDialogKind.Barrel) is { } state)
        {
            Rebuild(__instance, state, MachineDialogKind.Barrel, fromVanilla: true);
        }
    }

    /// <summary>Remembers the composer before <c>SetupDialog</c>: unchanged afterwards = vanilla took its fast path.</summary>
    public static void FirepitPrefix(GuiDialogBlockEntityFirepit __instance, out GuiComposer? __state)
    {
        __state = __instance.SingleComposer;
    }

    public static void FirepitPostfix(GuiDialogBlockEntityFirepit __instance, GuiComposer? __state)
    {
        if (StateFor(__instance, MachineDialogKind.Firepit) is not { } state)
        {
            return;
        }
        if (ReferenceEquals(__instance.SingleComposer, __state))
        {
            // Fast path: vanilla updated "outputText" / "symbolDrawer" in place. On our composer, re-apply the theme's
            // text sizes (vanilla forces 14 / 12 px); on any other composer there is nothing of ours to style.
            if (state.Composer is not null && ReferenceEquals(__state, state.Composer))
            {
                try
                {
                    UixMachineDialogs.StyleFirepitOutputText(__instance);
                }
                catch (Exception ex)
                {
                    Fallback(__instance, state, MachineDialogKind.Firepit, ex);
                }
            }
            return;
        }
        Rebuild(__instance, state, MachineDialogKind.Firepit, fromVanilla: true);
    }

    /// <summary>
    /// Builds our composer for <paramref name="dialog"/>. <paramref name="fromVanilla"/>: the current composer is the one
    /// vanilla just built (its pristine bounds are captured); otherwise it is ours (theme change).
    /// </summary>
    private static void Rebuild(GuiDialog dialog, DialogState state, MachineDialogKind kind, bool fromVanilla)
    {
        ICoreClientAPI capi = VanillaUiHost.Current!.Api;
        try
        {
            if (fromVanilla || state.VanillaBounds is null)
            {
                state.VanillaBounds = UixBlockEntityInventoryDialog.PristineBounds(dialog.SingleComposer);
            }
            Action<Exception> log = ex => LogElementFailure(kind, ex);
            switch (kind)
            {
                case MachineDialogKind.Creature:
                    ComposeCreature((GuiDialogCreatureContents)dialog, capi, state, fromVanilla, log);
                    break;
                case MachineDialogKind.Quern:
                    UixMachineDialogs.ComposeQuern((GuiDialogBlockEntityQuern)dialog, capi, state.VanillaBounds, log);
                    break;
                case MachineDialogKind.Barrel:
                    UixMachineDialogs.ComposeBarrel((GuiDialogBarrel)dialog, capi, state.VanillaBounds, log);
                    break;
                case MachineDialogKind.Firepit:
                    UixMachineDialogs.ComposeFirepit((GuiDialogBlockEntityFirepit)dialog, capi, state.VanillaBounds, log);
                    break;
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
    /// The creature dialog: creates its resizer on the first build (opens at vanilla's 4 columns with all rows visible; a
    /// remembered size wins) and keeps the scroll position on a rebuild of our own composer.
    /// </summary>
    private static void ComposeCreature(GuiDialogCreatureContents dialog, ICoreClientAPI capi, DialogState state, bool fromVanilla,
        Action<Exception> log)
    {
        if (state.Resizer is null)
        {
            int count = UixMachineDialogs.CreatureInventory(dialog).Count;
            state.Resizer = new SlotGridResizer(capi, dialog.SingleComposer.DialogName ?? "", count,
                UixSlotGridDialogLayout.DefaultSize(count, UixMachineDialogLayout.CreatureColumns, int.MaxValue),
                _ => ResizeCreature(dialog, state));
        }
        float scroll = fromVanilla ? 0f : SlotGridWindow.ScrollOf(dialog.SingleComposer, UixMachineDialogs.ScrollbarKey);
        UixMachineDialogs.ComposeCreature(dialog, capi, state.CreatureCode ?? "", state.VanillaBounds!, state.Resizer, scroll, log);
    }

    /// <summary>Rebuilds an open creature dialog for its new size (only while it shows our composer), keeping its top-left corner.</summary>
    private static void ResizeCreature(GuiDialogCreatureContents dialog, DialogState state)
    {
        if (!dialog.IsOpened() || state.Failed || state.Composer is null || !ReferenceEquals(dialog.SingleComposer, state.Composer))
        {
            return;
        }
        state.Resizer?.CaptureCorner(dialog.SingleComposer);
        Rebuild(dialog, state, MachineDialogKind.Creature, fromVanilla: false);
    }

    /// <summary>
    /// Our compose failed, possibly after creating our composer (which disposed vanilla's: same key). Logs, marks the
    /// instance vanilla-only and runs the vanilla compose method again with the postfix suppressed. The firepit's composer
    /// entry is removed first so vanilla takes its full path instead of the fast path on our composer.
    /// </summary>
    private static void Fallback(GuiDialog dialog, DialogState state, MachineDialogKind kind, Exception ex)
    {
        Kit.Fail(state, kind, NameOf(kind), ex);
        state.Composer = null;
        ILogger? logger = VanillaUiHost.Current?.Logger;
        suppress = true;
        try
        {
            MethodInfo? vanilla = TargetMethod(kind);
            if (kind == MachineDialogKind.Creature)
            {
                vanilla?.Invoke(dialog, new object?[] { state.CreatureCode ?? "" });
            }
            else
            {
                if (kind == MachineDialogKind.Firepit)
                {
                    dialog.Composers.Remove("single");
                }
                vanilla?.Invoke(dialog, null);
            }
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

    private static void LogElementFailure(MachineDialogKind kind, Exception ex) => VanillaDialogPatchKit.LogElementFailure(NameOf(kind), ex);

    /// <summary>Recomposes every open dialog that currently shows our composer (fonts and metrics are baked at compose time).</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (KindOf(dialog) is not { } kind || !Enabled(kind) || !Kit.TryGetLive(dialog, out DialogState? state)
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
