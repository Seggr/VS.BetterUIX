using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>Base of the per-dialog-instance state kept by a <see cref="VanillaDialogPatchKit{TState}"/>.</summary>
internal class VanillaDialogState
{
    /// <summary>Our compose failed once: this dialog instance stays vanilla for the rest of its life.</summary>
    public bool Failed;
}

/// <summary>When a <see cref="VanillaDialogPatchKit{TState}"/> recomposes the open converted dialogs after a theme change.</summary>
internal enum ThemeRecomposeTiming
{
    /// <summary>Inside the <see cref="UixRuntime.ThemeChanged"/> handler.</summary>
    Immediate,

    /// <summary>Queued to the next main-thread tick, once per theme change.</summary>
    NextTick,

    /// <summary>Queued to the next main-thread tick; further theme changes before it ran do not queue another recompose.</summary>
    NextTickCoalesced,
}

/// <summary>Stateless helpers of the tier C dialog patches (see <see cref="VanillaDialogPatchKit{TState}"/>).</summary>
internal static class VanillaDialogPatchKit
{
    /// <summary>The running host's config while a BetterUIX runtime exists (in game), else null (keep vanilla).</summary>
    public static UixVanillaUiConfig? ActiveConfig => UixRuntime.Current is null ? null : VanillaUiHost.Current?.Config;

    /// <summary>Whether <paramref name="dialog"/> is exactly <paramref name="type"/> (subclasses stay vanilla).</summary>
    public static bool IsExact(GuiDialog dialog, Type type) => dialog.GetType() == type;

    /// <summary>The open dialogs (a snapshot: recomposing may open or close dialogs).</summary>
    public static GuiDialog[] OpenDialogs(ICoreClientAPI capi) => capi.OpenedGuis.OfType<GuiDialog>().ToArray();

    /// <summary>One optional element of a converted dialog failed (the dialog itself keeps working).</summary>
    public static void LogElementFailure(string name, Exception ex)
        => VanillaUiHost.Current?.Logger.Error("[BetterUIX] An element of the BetterUIX {0} failed: {1}", name, ex);

    /// <summary>
    /// The set-aside fallback (batch 5, for composers that cannot be rebuilt by re-running vanilla: constructor-composed dialogs, HUD
    /// fields): <paramref name="current"/> is detached from the global composer registry while <paramref name="build"/> creates ours under
    /// the same name, then <paramref name="install"/> puts ours in place and <paramref name="current"/> is disposed. On any exception our
    /// partial composer is disposed, <paramref name="current"/> goes back into the registry and is re-installed, <paramref name="onFailure"/>
    /// is told (log once), and false is returned. Never throws.
    /// </summary>
    public static bool TrySetAside(GuiComposer current, Func<GuiComposer> build, Action<GuiComposer> install, Action<Exception> onFailure, string name)
    {
        string composerName = current.DialogName;
        Dictionary<string, GuiComposer>? registry = UixTextDialogs.Registry(current);
        bool registeredHere = registry is not null && registry.TryGetValue(composerName, out GuiComposer? registered) && ReferenceEquals(registered, current);
        bool detached = registeredHere && registry!.Remove(composerName);
        bool keptAside = registry is not null && (detached || !registeredHere);
        GuiComposer? built = null;
        try
        {
            built = build();
            install(built);
            if (!ReferenceEquals(built, current))
            {
                current.Dispose();
            }
            return true;
        }
        catch (Exception ex)
        {
            try
            {
                onFailure(ex);
            }
            catch
            {
                // Restoring vanilla must happen even when reporting fails.
            }
            ILogger? logger = VanillaUiHost.Current?.Logger;
            try
            {
                if (registry is not null && registry.TryGetValue(composerName, out GuiComposer? partial) && !ReferenceEquals(partial, current))
                {
                    partial.Dispose();
                }
                else if (built is not null && !ReferenceEquals(built, current))
                {
                    built.Dispose();
                }
                if (registry is not null && detached)
                {
                    registry[composerName] = current;
                }
                install(current);
                if (!keptAside)
                {
                    logger?.Warning("[BetterUIX] The previous {0} composer could not be kept aside; the dialog may need to be reopened.", name);
                }
            }
            catch (Exception again)
            {
                logger?.Error("[BetterUIX] Restoring the vanilla {0} failed too: {1}", name, again);
            }
            return false;
        }
    }
}

/// <summary>
/// The scaffolding every tier C dialog patch shares (TODO-0151), one instance per patch class:
/// <list type="bullet">
/// <item>gating: <see cref="VanillaDialogPatchKit.ActiveConfig"/> (a BetterUIX runtime and a running <see cref="VanillaUiHost"/>) and
/// <see cref="VanillaDialogPatchKit.IsExact"/> (only the exact vanilla type; mods derive from vanilla dialogs);</item>
/// <item>per-dialog state in a <see cref="ConditionalWeakTable{TKey,TValue}"/> (<see cref="StateFor"/>, <see cref="TryGetLive"/>),
/// with the "fell back to vanilla" flag;</item>
/// <item>log once: the first failure of a kind is an error with the stack trace, later ones are warnings (<see cref="Fail"/>);</item>
/// <item>theme change: subscribes to the current runtime's <see cref="UixRuntime.ThemeChanged"/> once per runtime and calls the
/// patch's recompose callback (<see cref="ThemeRecomposeTiming"/>);</item>
/// <item>foreign Harmony owners: <see cref="HasForeignPatches"/> (another mod patches the methods we replace: leave vanilla),
/// checked once per key and cached for the session;</item>
/// <item><see cref="Reset"/> for the host's disposal.</item>
/// </list>
/// </summary>
internal sealed class VanillaDialogPatchKit<TState> where TState : VanillaDialogState, new()
{
    private readonly ConditionalWeakTable<GuiDialog, TState> states = new();
    private readonly HashSet<object> loggedFailures = new();
    private readonly Dictionary<object, bool> foreignPatches = new();
    private readonly string noun;
    private readonly ThemeRecomposeTiming timing;
    private readonly string themeTaskCode;
    private readonly Action<ICoreClientAPI> recomposeOpen;
    private UixRuntime? subscribedRuntime;
    private bool recomposeQueued;

    /// <param name="noun">"dialog" or "window": used in the log lines ("using the vanilla dialog").</param>
    /// <param name="timing">When the theme-change recompose runs.</param>
    /// <param name="themeTaskCode">Main-thread task code of a queued recompose.</param>
    /// <param name="recomposeOpen">Recomposes the open converted dialogs (fonts and metrics are baked at compose time).</param>
    public VanillaDialogPatchKit(string noun, ThemeRecomposeTiming timing, string themeTaskCode, Action<ICoreClientAPI> recomposeOpen)
    {
        this.noun = noun ?? throw new ArgumentNullException(nameof(noun));
        this.timing = timing;
        this.themeTaskCode = themeTaskCode ?? throw new ArgumentNullException(nameof(themeTaskCode));
        this.recomposeOpen = recomposeOpen ?? throw new ArgumentNullException(nameof(recomposeOpen));
    }

    /// <summary>
    /// The state of a dialog that should be converted now (<paramref name="convert"/>: the caller's gating passed), or null
    /// when it should stay vanilla (gating failed, or the instance fell back before).
    /// </summary>
    public TState? StateFor(GuiDialog dialog, bool convert)
    {
        if (!convert)
        {
            return null;
        }
        TState state = states.GetOrCreateValue(dialog);
        return state.Failed ? null : state;
    }

    /// <summary>The existing state of a converted dialog that has not fallen back (theme recompose loops).</summary>
    public bool TryGetLive(GuiDialog dialog, [NotNullWhen(true)] out TState? state)
    {
        if (states.TryGetValue(dialog, out state) && !state.Failed)
        {
            return true;
        }
        state = null;
        return false;
    }

    /// <summary>Marks <paramref name="state"/> vanilla-only and logs the failure (once per <paramref name="key"/> as an error).</summary>
    public void Fail(TState state, object key, string name, Exception ex)
    {
        state.Failed = true;
        LogFailure(key, name, ex);
    }

    /// <summary>Logs a compose failure: the first one per <paramref name="key"/> as an error with the stack trace, then warnings.</summary>
    public void LogFailure(object key, string name, Exception ex)
    {
        ILogger? logger = VanillaUiHost.Current?.Logger;
        if (loggedFailures.Add(key))
        {
            logger?.Error("[BetterUIX] Composing the BetterUIX {0} failed; using the vanilla {1}: {2}", name, noun, ex);
        }
        else
        {
            logger?.Warning("[BetterUIX] Composing the BetterUIX {0} failed again; using the vanilla {1}: {2}", name, noun, ex.Message);
        }
    }

    /// <summary>
    /// Whether a Harmony owner other than <see cref="VanillaUiHost.HarmonyId"/> patches any of <paramref name="methods"/> (another
    /// mod reshaping the dialog: leave it vanilla). Checked on the first call per <paramref name="key"/> (all mods have started by
    /// the first compose) and cached for the session; logged once as "{name}: Harmony owner '…' also patches {what}".
    /// </summary>
    public bool HasForeignPatches(object key, string name, string what, params MethodBase?[] methods)
    {
        if (foreignPatches.TryGetValue(key, out bool known))
        {
            return known;
        }
        string? owner = null;
        foreach (MethodBase? method in methods)
        {
            if (method is null || Harmony.GetPatchInfo(method) is not { } info)
            {
                continue;
            }
            owner ??= info.Owners.FirstOrDefault(o => !string.Equals(o, VanillaUiHost.HarmonyId, StringComparison.Ordinal));
        }
        foreignPatches[key] = owner is not null;
        if (owner is not null)
        {
            VanillaUiHost.Current?.Logger.Notification("[BetterUIX] {0}: Harmony owner '{1}' also patches {2}; keeping the vanilla {3}.",
                name, owner, what, noun);
        }
        return owner is not null;
    }

    /// <summary>Subscribes the theme-change handler to the current runtime (once per runtime). Call after a successful build.</summary>
    public void EnsureThemeSubscription()
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (ReferenceEquals(runtime, subscribedRuntime))
        {
            return;
        }
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
        }
        subscribedRuntime = runtime;
        if (runtime is not null)
        {
            runtime.ThemeChanged += OnThemeChanged;
        }
    }

    private void OnThemeChanged(UixTheme theme)
    {
        ICoreClientAPI? capi = VanillaUiHost.Current?.Api;
        if (capi is null)
        {
            return;
        }
        switch (timing)
        {
            case ThemeRecomposeTiming.Immediate:
                recomposeOpen(capi);
                break;
            case ThemeRecomposeTiming.NextTick:
                capi.Event.EnqueueMainThreadTask(() => recomposeOpen(capi), themeTaskCode);
                break;
            default:
                if (recomposeQueued)
                {
                    return;
                }
                recomposeQueued = true;
                capi.Event.EnqueueMainThreadTask(() =>
                {
                    recomposeQueued = false;
                    recomposeOpen(capi);
                }, themeTaskCode);
                break;
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public void Reset()
    {
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
            subscribedRuntime = null;
        }
        states.Clear();
        loggedFailures.Clear();
        foreignPatches.Clear();
        recomposeQueued = false;
    }
}
