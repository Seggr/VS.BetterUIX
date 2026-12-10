using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the minor system dialogs (batch 6c, tier C, <see cref="UixVanillaUiConfig.ReplaceSystemDialogs"/>) to the compact themed
/// shell (<see cref="UixSystemDialogs"/>), each as a postfix after vanilla composed:
/// <list type="bullet">
/// <item><c>first launch info</c>: <see cref="GuiDialogFirstlaunchInfo"/>'s private Compose (constructor and every open).</item>
/// <item><c>story generation failed dialog</c>: <see cref="GuiDialogStoryGenFailed"/>'s private Compose (open, level finalize).</item>
/// <item><c>confirm remapping dialog</c>: <see cref="GuiDialogConfirmRemapping"/>'s private Compose (open, level finalize).</item>
/// <item><c>log viewer</c>: the <see cref="GuiDialogLogViewer"/> constructor (composed there; <c>.errorreporter</c>).</item>
/// <item><c>host not responding hud</c>: <see cref="HudDisconnected.OnBlockTexturesLoaded"/>; the composer lives in the private field
/// <c>disconnectedDialog</c> that vanilla renders by hand every frame (it keeps writing <c>countertext</c>).</item>
/// </list>
/// Exact types only. Yield mode, one feature per dialog (<see cref="FeatureOf"/>, re-evaluated per compose): another mod patching a dialog's
/// compose method / constructor keeps that dialog vanilla. Every conversion uses the set-aside fallback (<see cref="VanillaDialogPatchKit.TrySetAside"/>): vanilla's composer
/// is detached from the registry while ours is built under its name and restored on any failure (logged once per kind, the
/// instance then stays vanilla). A BetterUIX theme change recomposes the converted ones on the next tick.
/// </summary>
internal static class SystemDialogPatch
{
    public const string FirstLaunchName = "first launch info";
    public const string StoryGenFailedName = "story generation failed dialog";
    public const string ConfirmRemappingName = "confirm remapping dialog";
    public const string LogViewerName = "log viewer";
    public const string DisconnectedName = "host not responding hud";

    private static readonly VanillaDialogPatchKit<SystemDialogState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-systemdialogs-theme", RecomposeOpenDialogs);

    private sealed class SystemDialogState : VanillaDialogState
    {
        /// <summary>Our installed composer (null before the first conversion).</summary>
        public GuiComposer? Composer;

        /// <summary>Vanilla's placement (alignment and offsets), captured from its composer.</summary>
        public ElementBounds? VanillaBounds;

        /// <summary>The log viewer's text (constructor argument; needed again on a theme change).</summary>
        public string? LogText;
    }

    // ---------- apply ----------

    public static IReadOnlyList<MethodBase>? ApplyFirstLaunch(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, SystemDialogKind.FirstLaunch, typeof(GuiDialogFirstlaunchInfo), nameof(FirstLaunchPostfix));

    public static IReadOnlyList<MethodBase>? ApplyStoryGenFailed(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, SystemDialogKind.StoryGenFailed, typeof(GuiDialogStoryGenFailed), nameof(StoryGenFailedPostfix));

    public static IReadOnlyList<MethodBase>? ApplyConfirmRemapping(Harmony harmony, ILogger logger)
        => ApplyMethod(harmony, logger, SystemDialogKind.ConfirmRemapping, typeof(GuiDialogConfirmRemapping), nameof(ConfirmRemappingPostfix));

    public static IReadOnlyList<MethodBase>? ApplyLogViewer(Harmony harmony, ILogger logger)
    {
        if (!Ready(logger, SystemDialogKind.LogViewer))
        {
            return null;
        }
        ConstructorInfo? ctor = AccessTools.DeclaredConstructor(typeof(GuiDialogLogViewer), new[] { typeof(string), typeof(ICoreClientAPI) });
        if (ctor is null)
        {
            logger.Warning("[BetterUIX] {0}: the GuiDialogLogViewer constructor was not found; keeping the vanilla dialog.", LogViewerName);
            return null;
        }
        VanillaUiHost.AddCompatTargets(FeatureOf(SystemDialogKind.LogViewer), UixTargetRole.Compose, ctor);
        harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(SystemDialogPatch), nameof(LogViewerPostfix)));
        return new MethodBase[] { ctor };
    }

    public static IReadOnlyList<MethodBase>? ApplyDisconnected(Harmony harmony, ILogger logger)
    {
        if (!Ready(logger, SystemDialogKind.Disconnected))
        {
            return null;
        }
        MethodInfo? target = AccessTools.DeclaredMethod(typeof(HudDisconnected), nameof(HudDisconnected.OnBlockTexturesLoaded), Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: HudDisconnected.OnBlockTexturesLoaded() was not found; keeping the vanilla HUD.", DisconnectedName);
            return null;
        }
        VanillaUiHost.AddCompatTargets(FeatureOf(SystemDialogKind.Disconnected), UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(SystemDialogPatch), nameof(DisconnectedPostfix)));
        return new MethodBase[] { target };
    }

    private static IReadOnlyList<MethodBase>? ApplyMethod(Harmony harmony, ILogger logger, SystemDialogKind kind, Type type, string postfix)
    {
        if (!Ready(logger, kind))
        {
            return null;
        }
        MethodInfo? target = AccessTools.DeclaredMethod(type, "Compose", Type.EmptyTypes);
        if (target is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.Compose() was not found; keeping the vanilla dialog.", NameOf(kind), type.Name);
            return null;
        }
        // Our postfix rebuilds the composer the method built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(FeatureOf(kind), UixTargetRole.Compose, target);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(SystemDialogPatch), postfix));
        return new MethodBase[] { target };
    }

    private static bool Ready(ILogger logger, SystemDialogKind kind)
    {
        string? missing = UixSystemDialogs.MissingMember(kind);
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", NameOf(kind), missing);
            return false;
        }
        return true;
    }

    /// <summary>The yield-mode feature id of a dialog kind (<see cref="UixCompatFeatures"/>).</summary>
    public static string FeatureOf(SystemDialogKind kind) => kind switch
    {
        SystemDialogKind.FirstLaunch => UixCompatFeatures.ReplaceFirstLaunchDialog,
        SystemDialogKind.StoryGenFailed => UixCompatFeatures.ReplaceStoryGenFailedDialog,
        SystemDialogKind.ConfirmRemapping => UixCompatFeatures.ReplaceConfirmRemappingDialog,
        SystemDialogKind.LogViewer => UixCompatFeatures.ReplaceLogViewerDialog,
        _ => UixCompatFeatures.ReplaceDisconnectedHud,
    };

    public static string NameOf(SystemDialogKind kind) => kind switch
    {
        SystemDialogKind.FirstLaunch => FirstLaunchName,
        SystemDialogKind.StoryGenFailed => StoryGenFailedName,
        SystemDialogKind.ConfirmRemapping => ConfirmRemappingName,
        SystemDialogKind.LogViewer => LogViewerName,
        _ => DisconnectedName,
    };

    // ---------- gating ----------

    /// <summary>The kind of an exact vanilla type (subclasses stay vanilla), or null.</summary>
    private static SystemDialogKind? KindOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(GuiDialogFirstlaunchInfo))
        {
            return SystemDialogKind.FirstLaunch;
        }
        if (type == typeof(GuiDialogStoryGenFailed))
        {
            return SystemDialogKind.StoryGenFailed;
        }
        if (type == typeof(GuiDialogConfirmRemapping))
        {
            return SystemDialogKind.ConfirmRemapping;
        }
        if (type == typeof(GuiDialogLogViewer))
        {
            return SystemDialogKind.LogViewer;
        }
        return type == typeof(HudDisconnected) ? SystemDialogKind.Disconnected : null;
    }

    private static bool Enabled => VanillaDialogPatchKit.ActiveConfig is { ReplaceSystemDialogs: true };

    private static GuiComposer? CurrentComposer(GuiDialog dialog, SystemDialogKind kind)
        => kind == SystemDialogKind.Disconnected ? UixSystemDialogs.DisconnectedComposer((HudDisconnected)dialog) : dialog.SingleComposer;

    private static void Install(GuiDialog dialog, SystemDialogKind kind, GuiComposer composer)
    {
        if (kind == SystemDialogKind.Disconnected)
        {
            UixSystemDialogs.SetDisconnectedComposer((HudDisconnected)dialog, composer);
        }
        else
        {
            dialog.SingleComposer = composer;
        }
    }

    // ---------- postfixes ----------

    public static void FirstLaunchPostfix(GuiDialogFirstlaunchInfo __instance) => Convert(__instance, SystemDialogKind.FirstLaunch, null);

    public static void StoryGenFailedPostfix(GuiDialogStoryGenFailed __instance) => Convert(__instance, SystemDialogKind.StoryGenFailed, null);

    public static void ConfirmRemappingPostfix(GuiDialogConfirmRemapping __instance) => Convert(__instance, SystemDialogKind.ConfirmRemapping, null);

    public static void LogViewerPostfix(GuiDialogLogViewer __instance, string text) => Convert(__instance, SystemDialogKind.LogViewer, text ?? "");

    public static void DisconnectedPostfix(HudDisconnected __instance) => Convert(__instance, SystemDialogKind.Disconnected, null);

    /// <summary>Converts the composer vanilla just built. Never throws into vanilla.</summary>
    private static void Convert(GuiDialog dialog, SystemDialogKind kind, string? logText)
    {
        try
        {
            if (!Enabled || KindOf(dialog) != kind || CurrentComposer(dialog, kind) is null
                || VanillaUiHost.ShouldYieldOnOpen(FeatureOf(kind)) || Kit.StateFor(dialog, true) is not { } state)
            {
                return;
            }
            if (logText is not null)
            {
                state.LogText = logText;
            }
            Rebuild(dialog, state, kind, fromVanilla: true);
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", NameOf(kind), ex.Message);
        }
    }

    /// <summary>Builds ours from the current composer (vanilla's, or ours on a theme change) with the set-aside fallback.</summary>
    private static void Rebuild(GuiDialog dialog, SystemDialogState state, SystemDialogKind kind, bool fromVanilla)
    {
        if (VanillaUiHost.Current?.Api is not { } capi || CurrentComposer(dialog, kind) is not { } current)
        {
            return;
        }
        if (fromVanilla || state.VanillaBounds is null)
        {
            state.VanillaBounds = UixBlockEntityInventoryDialog.PristineBounds(current);
        }
        ElementBounds placement = state.VanillaBounds;
        bool ok = VanillaDialogPatchKit.TrySetAside(current,
            () => UixSystemDialogs.Build(kind, dialog, capi, current, placement, state.LogText, ex => VanillaDialogPatchKit.LogElementFailure(NameOf(kind), ex)),
            composer => Install(dialog, kind, composer),
            ex => Kit.Fail(state, kind, NameOf(kind), ex),
            NameOf(kind));
        state.Composer = ok ? CurrentComposer(dialog, kind) : null;
        if (ok)
        {
            Kit.EnsureThemeSubscription();
        }
    }

    // ---------- theme ----------

    /// <summary>Recomposes every open dialog (and the HUD) that still shows our composer.</summary>
    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (!Enabled)
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (KindOf(dialog) is not { } kind || !Kit.TryGetLive(dialog, out SystemDialogState? state) || state.Composer is null
                || !ReferenceEquals(CurrentComposer(dialog, kind), state.Composer))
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

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session log flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
