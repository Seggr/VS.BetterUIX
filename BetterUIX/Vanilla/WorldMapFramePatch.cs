using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// Restyles the frame of the world map in dialog mode (vanilla <c>GuiDialogWorldMap</c>, composer key
/// <c>"worldmapDialog"</c>, rebuilt on every open). Prefixes on the three vanilla frame helpers —
/// <c>GuiComposerHelpers.AddShadedDialogBG</c>, <c>GuiComposerHelpers.AddDialogTitleBar</c> and
/// <c>GuiElementInsetHelper.AddInset</c> — add BetterUIX equivalents with the same bounds instead, but only for a composer
/// whose <c>DialogName</c> is exactly <c>"worldmapDialog"</c> (an ordinal string compare is the first check, so every other
/// composer, including the minimap <c>"worldmapHUD"</c>, runs vanilla untouched). The rest of the chain — hover text,
/// vertical layer tabs (including other mods' tabs), <c>GuiElementMap</c> and the per-layer extra composers — is vanilla.
/// <list type="bullet">
/// <item>shaded background → <see cref="UixCard"/> (elevation 4) over the same bounds;</item>
/// <item>title bar → <see cref="UixThemedDialogTitleBar"/>, a subclass of vanilla's title bar that keeps its behaviour
/// (close, Fixed / Movable, drag, saved position), draws itself themed and replaces vanilla's menu icon + Fixed / Movable
/// list with an inline "Movable" label and switch (<see cref="TitleBarMovableSwitch"/>);</item>
/// <item>map inset → <see cref="UixMapWell"/>, a themed well drawn slightly outside the map bounds (the map covers the inside).</item>
/// </list>
/// Any exception in a prefix → that helper runs vanilla (logged once).
/// </summary>
internal static class WorldMapFramePatch
{
    public const string Name = "world map frame";

    private static bool loggedFailure;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? background = AccessTools.DeclaredMethod(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddShadedDialogBG),
            new[] { typeof(GuiComposer), typeof(ElementBounds), typeof(bool), typeof(double), typeof(float) });
        MethodInfo? titleBar = AccessTools.DeclaredMethod(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddDialogTitleBar),
            new[] { typeof(GuiComposer), typeof(string), typeof(Action), typeof(CairoFont), typeof(ElementBounds), typeof(string) });
        MethodInfo? inset = AccessTools.DeclaredMethod(typeof(GuiElementInsetHelper), nameof(GuiElementInsetHelper.AddInset),
            new[] { typeof(GuiComposer), typeof(ElementBounds), typeof(int), typeof(float) });
        if (background is null || titleBar is null || inset is null)
        {
            logger.Warning("[BetterUIX] {0}: AddShadedDialogBG / AddDialogTitleBar / AddInset not found; keeping the vanilla world map frame.", Name);
            return null;
        }

        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceWorldMapFrame, UixTargetRole.Other, background, titleBar, inset);
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(background, prefix: VanillaCompat.LastPrefix(typeof(WorldMapFramePatch), nameof(BackgroundPrefix)));
            patched.Add(background);
            harmony.Patch(titleBar, prefix: VanillaCompat.LastPrefix(typeof(WorldMapFramePatch), nameof(TitleBarPrefix)));
            patched.Add(titleBar);
            harmony.Patch(inset, prefix: VanillaCompat.LastPrefix(typeof(WorldMapFramePatch), nameof(InsetPrefix)));
            patched.Add(inset);
        }
        catch
        {
            // All or nothing: a half-themed frame would look broken. Only this class's own prefixes: these helpers are shared by every
            // dialog, and other owners of the id (TODO-0295) keep theirs.
            VanillaUiPatching.RollBack(harmony, patched, typeof(WorldMapFramePatch));
            throw;
        }
        return patched;
    }

    /// <summary>The gate: cheap ordinal compare first, then the runtime / config checks.</summary>
    private static bool Applies(GuiComposer? composer)
        => composer is not null
            && UixWorldMapFrameLayout.IsWorldMapDialog(composer.DialogName)
            && UixRuntime.Current is not null
            && VanillaUiHost.Current is { Config.ReplaceWorldMapFrame: true }
            && !VanillaUiHost.ShouldYield(UixCompatFeatures.ReplaceWorldMapFrame);

    [HarmonyPriority(Priority.Last)]
    public static bool BackgroundPrefix(GuiComposer composer, ElementBounds bounds, ref GuiComposer __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(composer))
        {
            return true;
        }
        try
        {
            if (!composer.Composed)
            {
                composer.AddUixCard(bounds, elevation: 4f);
            }
            __result = composer;
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static bool TitleBarPrefix(GuiComposer composer, string text, Action onClose, CairoFont font, ElementBounds bounds, string key,
        ref GuiComposer __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(composer))
        {
            return true;
        }
        try
        {
            if (!composer.Composed)
            {
                composer.AddInteractiveElement(
                    new UixThemedDialogTitleBar(composer.Api, text, composer, onClose, font, bounds, LogFailure), key);
            }
            __result = composer;
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static bool InsetPrefix(GuiComposer composer, ElementBounds bounds, ref GuiComposer __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(composer))
        {
            return true;
        }
        try
        {
            if (!composer.Composed)
            {
                composer.AddInteractiveElement(new UixMapWell(composer.Api, bounds));
            }
            __result = composer;
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    internal static void LogFailure(Exception ex)
    {
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] Restyling the world map frame failed; that part stays vanilla: {0}", ex);
    }

    /// <summary>Clears the once-per-session log flag (host disposal).</summary>
    public static void Reset() => loggedFailure = false;
}

/// <summary>
/// The map well of the BetterUIX world map frame: the theme's well (as in pickers) drawn
/// <see cref="UixWorldMapFrameLayout.InsetOutset"/> outside the bounds it shares with <c>GuiElementMap</c>, so its border
/// stays visible around the map. Not interactive.
/// </summary>
internal sealed class UixMapWell : UixElement
{
    public UixMapWell(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect rect = LayoutRect.Inflate(UixWorldMapFrameLayout.InsetOutset * scale);
        runtime.Shapes.Draw(UixDataStyles.Well(theme).ToShapeStyle(rect, theme, scale) with { Opacity = visual.Opacity }, ZDepth);
    }
}
