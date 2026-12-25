using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// Shared plumbing of the global restyle of legacy vanilla elements (tier B of the legacy UI migration rules): the per-element
/// gate (<see cref="UixRuntime.Current"/> running, the element's <see cref="UixVanillaUiConfig"/> switch on, its drawing not
/// customised by a subclass), Cairo drawing of a <see cref="UixVisual"/> into a static compose context, once-per-session
/// failure logs, and recomposing open vanilla dialogs after a theme change (their restyled static parts and slot textures
/// are baked at compose time). Patches: <see cref="LegacyScrollbarPatch"/>, <see cref="LegacySlotTintPatch"/>,
/// <see cref="LegacyInsetPatch"/>, <see cref="LegacyDialogBackgroundPatch"/>, <see cref="LegacySwitchPatch"/>,
/// <see cref="LegacyGameOverlayPatch"/>, <see cref="LegacyStatbarPatch"/>, <see cref="LegacyItemTooltipPatch"/>,
/// <see cref="LegacyKeyHintPatch"/>, <see cref="LegacyInteractionHelpPatch"/>, <see cref="LegacyTextButtonPatch"/>, <see cref="LegacySliderPatch"/>,
/// <see cref="LegacyDropDownPatch"/>, <see cref="LegacyToggleButtonPatch"/>, <see cref="LegacyTextInputPatch"/>.
/// </summary>
internal static class LegacyRestyle
{
    /// <summary>Per element type and patch (its static vanilla-type and draw-method arrays, compared by reference).</summary>
    private static readonly ConcurrentDictionary<(Type Type, Type[] VanillaTypes, (string Name, Type[] Parameters)[] Methods), bool> VanillaDrawing = new();
    private static readonly ConcurrentDictionary<Type, bool> Wrappers = new();
    private static readonly HashSet<string> LoggedFailures = new(StringComparer.Ordinal);
    private static readonly HashSet<string> FailedPatches = new(StringComparer.Ordinal);

    private static readonly AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? StaticElementsRef =
        TryComposerField("staticElements");

    private static readonly AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? InteractiveElementsRef =
        TryComposerField("interactiveElements");

    private static UixRuntime? subscribedRuntime;
    private static bool recomposeQueued;

    /// <summary>
    /// Like <see cref="Runtime(string, Func{UixVanillaUiConfig, bool})"/>, and null while yield-mode <paramref name="feature"/>
    /// (<see cref="UixCompatFeatures"/>) yields to another mod (cached decision: safe per element and frame).
    /// </summary>
    public static UixRuntime? Runtime(string patch, string feature, Func<UixVanillaUiConfig, bool> enabled)
        => VanillaUiHost.ShouldYield(feature) ? null : Runtime(patch, enabled);

    /// <summary>The running runtime when <paramref name="enabled"/> holds for the host config and <paramref name="patch"/> has not failed.</summary>
    public static UixRuntime? Runtime(string patch, Func<UixVanillaUiConfig, bool> enabled)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || VanillaUiHost.Current is not { } host || !enabled(host.Config))
        {
            return null;
        }
        lock (FailedPatches)
        {
            if (FailedPatches.Contains(patch))
            {
                return null;
            }
        }
        EnsureThemeSubscription(runtime);
        return runtime;
    }

    /// <summary>
    /// Whether <paramref name="type"/> still draws with the vanilla methods <paramref name="methods"/> (each declared by one of
    /// <paramref name="vanillaTypes"/>). A subclass that overrides any of them (BetterUIX's own <see cref="UixScrollbar"/>, a
    /// mod's custom element) keeps its own drawing. Cached per type and per array pair, which are keyed by REFERENCE: pass the patch's
    /// static readonly arrays (never arrays built per call). Allocation free once cached (called per element and frame).
    /// </summary>
    public static bool DrawsLikeVanilla(Type type, Type[] vanillaTypes, (string Name, Type[] Parameters)[] methods)
    {
        var key = (type, vanillaTypes, methods);
        if (VanillaDrawing.TryGetValue(key, out bool vanilla))
        {
            return vanilla;
        }
        vanilla = Declares(type, vanillaTypes, methods);
        VanillaDrawing.TryAdd(key, vanilla);
        return vanilla;
    }

    /// <summary>
    /// Types that only wrap a vanilla control (their overrides call the base method): <see cref="DrawsLikeVanilla"/> looks at the control
    /// they wrap. For mods BetterUIX knows; call it before such an element is made (a drop-down decides in its constructor).
    /// </summary>
    public static void AcceptWrapper(Type type)
    {
        if (type.BaseType is null || !Wrappers.TryAdd(type, true))
        {
            return;
        }
        VanillaDrawing.Clear();
        LegacySliderPatch.ForgetTypes();
        LegacyTextButtonPatch.ForgetTypes();
    }

    private static bool Declares(Type type, Type[] vanillaTypes, (string Name, Type[] Parameters)[] methods)
    {
        while (Wrappers.ContainsKey(type) && type.BaseType is { } wrapped)
        {
            type = wrapped;
        }
        foreach ((string name, Type[] parameters) in methods)
        {
            MethodInfo? method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, parameters, null);
            if (method is null || Array.IndexOf(vanillaTypes, method.DeclaringType) < 0)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// After a render-time restyle (dropdowns, text fields) failed mid-session: its elements composed themed skipped vanilla's baked well,
    /// so every open dialog composer holding one that <paramref name="drewThemed"/> is recomposed on the next main-thread tick (never
    /// inside a render); the failed patch's compose prefix lets vanilla bake its well again. Top-level composer elements only (an element
    /// nested in a container keeps no well until its dialog recomposes). Never throws.
    /// </summary>
    public static void RecomposeHolding(Func<GuiElement, bool> drewThemed)
    {
        try
        {
            if (VanillaUiHost.Current is not { } host)
            {
                return;
            }
            host.Api.Event.EnqueueMainThreadTask(() => RecomposeHoldingNow(drewThemed), "betteruix-legacy-restyle-fallback");
        }
        catch (Exception)
        {
            // The well stays missing until the dialog recomposes on its own.
        }
    }

    private static void RecomposeHoldingNow(Func<GuiElement, bool> drewThemed)
    {
        if (VanillaUiHost.Current is not { } host || StaticElementsRef is null || InteractiveElementsRef is null)
        {
            return;
        }
        foreach (GuiDialog dialog in host.Api.OpenedGuis.OfType<GuiDialog>().ToArray())
        {
            foreach (GuiComposer composer in dialog.Composers.Values.ToArray())
            {
                try
                {
                    if (composer is not null && InteractiveElementsRef(composer).Values.Any(drewThemed))
                    {
                        composer.ReCompose();
                    }
                }
                catch (Exception ex)
                {
                    host.Logger.Warning("[BetterUIX] Recomposing {0} after a restyle failure failed: {1}", composer?.DialogName ?? "?", ex.Message);
                }
            }
        }
    }

    /// <summary>
    /// Marks <paramref name="patch"/> as failed for the session (its elements draw like vanilla from now on) and logs the first
    /// failure.
    /// </summary>
    public static void Fail(string patch, Exception ex)
    {
        bool first;
        lock (FailedPatches)
        {
            FailedPatches.Add(patch);
            first = LoggedFailures.Add(patch);
        }
        if (first)
        {
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] The global restyle '{0}' failed; those elements draw like vanilla again: {1}", patch, ex);
        }
    }

    /// <summary>
    /// Paints <paramref name="visual"/> (gradient fill top to bottom, hairline border inside the rect, radius) into a Cairo
    /// context at (<paramref name="x"/>, <paramref name="y"/>) of <paramref name="w"/> x <paramref name="h"/> context pixels;
    /// lengths of the visual are unscaled and multiplied by <paramref name="scale"/>. Delegates to the one pixel-snapped Cairo
    /// fill, <see cref="UixCairo.FillVisual"/> (STYLE-GUIDE R2, R3, R5; audit PX-02).
    /// </summary>
    public static void FillVisual(Context ctx, in UixVisual visual, double x, double y, double w, double h, double scale)
        => UixCairo.FillVisual(ctx, visual, x, y, w, h, scale);

    /// <summary>Appends a rounded rectangle sub-path (radius clamped to half the shorter side).</summary>
    public static void RoundedRect(Context ctx, double x, double y, double w, double h, double r)
    {
        r = Math.Max(0, Math.Min(r, Math.Min(w, h) * 0.5));
        ctx.NewSubPath();
        ctx.Arc(x + w - r, y + r, r, -Math.PI / 2, 0);
        ctx.Arc(x + w - r, y + h - r, r, 0, Math.PI / 2);
        ctx.Arc(x + r, y + h - r, r, Math.PI / 2, Math.PI);
        ctx.Arc(x + r, y + r, r, Math.PI, 1.5 * Math.PI);
        ctx.ClosePath();
    }

    // ---------- theme change: recompose open vanilla dialogs with restyled baked parts ----------

    private static void EnsureThemeSubscription(UixRuntime runtime)
    {
        if (ReferenceEquals(runtime, subscribedRuntime))
        {
            return;
        }
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
        }
        subscribedRuntime = runtime;
        runtime.ThemeChanged += OnThemeChanged;
    }

    /// <summary>
    /// Queued to the next main-thread tick: the theme host writes the new theme into GuiStyle right after
    /// <see cref="UixRuntime.SetTheme"/>, and vanilla parts of the recomposed dialogs must bake with those values too.
    /// </summary>
    private static void OnThemeChanged(UixTheme theme)
    {
        if (recomposeQueued || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        recomposeQueued = true;
        host.Api.Event.EnqueueMainThreadTask(RecomposeOpenDialogs, "betteruix-legacy-restyle-recompose");
    }

    private static void RecomposeOpenDialogs()
    {
        recomposeQueued = false;
        if (VanillaUiHost.Current is not { } host || UixRuntime.Current is null || StaticElementsRef is null || InteractiveElementsRef is null)
        {
            return;
        }
        foreach (GuiDialog dialog in host.Api.OpenedGuis.OfType<GuiDialog>().ToArray())
        {
            foreach (GuiComposer composer in dialog.Composers.Values.ToArray())
            {
                try
                {
                    if (composer is not null && HasBakedRestyle(composer))
                    {
                        BetterModsDialogs.ApplyTheme(composer);
                        composer.ReCompose();
                    }
                }
                catch (Exception ex)
                {
                    host.Logger.Warning("[BetterUIX] Recomposing {0} after a theme change failed: {1}", composer?.DialogName ?? "?", ex.Message);
                }
            }
        }
    }

    /// <summary>
    /// Whether the composer holds a vanilla element whose restyled look is baked at compose time. Tinted slot textures of
    /// its vanilla slot grids are dropped on the way (vanilla caches them for the element's lifetime).
    /// </summary>
    private static bool HasBakedRestyle(GuiComposer composer)
    {
        // The world interaction help lines (key chips + pills) are static custom draws of these composers.
        bool baked = composer.DialogName?.StartsWith("worldInteractionHelp", StringComparison.Ordinal) == true;
        foreach (GuiElement element in StaticElementsRef!(composer).Values.Concat(InteractiveElementsRef!(composer).Values).ToArray())
        {
            if (element is GuiElementInset or GuiElementDialogBackground or GuiElementGameOverlay)
            {
                baked = true;
            }
            else if (element is GuiElementItemSlotGridBase grid and not UixItemSlotGrid and not UixItemSlotGridExcl)
            {
                LegacySlotTintPatch.InvalidateTints(grid);
                baked = true;
            }
        }
        return baked;
    }

    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? TryComposerField(string name)
    {
        try
        {
            return AccessTools.Field(typeof(GuiComposer), name) is null
                ? null
                : AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>(name);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Unsubscribes and clears the session state (host disposal).</summary>
    public static void Reset()
    {
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
            subscribedRuntime = null;
        }
        recomposeQueued = false;
        lock (FailedPatches)
        {
            FailedPatches.Clear();
            LoggedFailures.Clear();
        }
        Wrappers.Clear();
        VanillaDrawing.Clear();
    }
}
