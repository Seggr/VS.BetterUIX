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
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The home layer behind the other menu screens (<see cref="UixVanillaUiConfig.ShowHomeLayerBehindScreens"/>, user decision
/// 2026-12-08, reverses FEAT-0057's "other screens: no logo, no credits"): a POSTFIX on <c>GuiCompositeMainMenuLeft.Render</c> (vanilla's
/// menu background + particles, drawn by <c>ScreenManager</c> right before the current screen renders) draws, while a screen other
/// than home shows the menu (<see cref="UixMainMenuHome.ShowsLayerBehind"/>), the home screen's full-window logo and credits roll
/// (<see cref="MainMenuHomePatch.RenderLayerBehind"/>: the same renderers, so the roll keeps its clock and respects motion as on home),
/// then the <c>mainmenu.home.scrim</c> overlay (<see cref="UixMainMenuStyles.HomeScrimClass"/>) over the whole window. The screen's own
/// composers and the sidebar draw after it, so its windows read as drawn on top of the home screen. The layer is drawn with the depth
/// test off (painter's order only: it neither hides nor is hidden by anything through the depth buffer) and is a plain draw (no
/// element: no hover, no clicks). The greeting box and the bar quote stay home-only. Any exception logs once and switches the layer
/// off for the activation (the screens then show vanilla's background as before).
/// </summary>
internal static class MainMenuHomeLayerFeature
{
    public const string Name = "main menu home layer behind screens";

    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ScreenManager>? screenManagerRef;
    private static LoadedTexture? scrim;
    private static (UixTheme? Theme, int Generation) scrimKey;
    private static bool failed;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type left = typeof(GuiCompositeMainMenuLeft);
        MethodInfo? render = AccessTools.DeclaredMethod(left, "Render", new[] { typeof(float), typeof(long), typeof(bool), typeof(bool) });
        FieldInfo? sm = AccessTools.Field(left, "screenManager");
        string? missing = render is null ? "GuiCompositeMainMenuLeft.Render(float, long, bool, bool)"
            : sm?.FieldType != typeof(ScreenManager) ? "GuiCompositeMainMenuLeft.screenManager"
            : !HomeRefsResolve() ? "ScreenManager.mainScreen / CurrentScreen"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; the other menu screens keep vanilla's background.", Name, missing);
            return null;
        }
        screenManagerRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, ScreenManager>(sm!);
        harmony.Patch(render, postfix: new HarmonyMethod(typeof(MainMenuHomeLayerFeature), nameof(RenderPostfix)));
        return new MethodBase[] { render! };
    }

    /// <summary>Patches removed: the scrim texture freed, the failure switch cleared.</summary>
    public static void Reset()
    {
        scrim?.Dispose();
        scrim = null;
        scrimKey = default;
        failed = false;
    }

    /// <summary>True when vanilla's <c>mainScreen</c> and <c>CurrentScreen</c> fields resolve (checked at apply).</summary>
    private static bool HomeRefsResolve()
        => AccessTools.Field(typeof(ScreenManager), "mainScreen")?.FieldType == typeof(GuiScreenMainRight)
            && AccessTools.Field(typeof(ScreenManager), "CurrentScreen")?.FieldType == typeof(GuiScreen);

    /// <summary>After vanilla's background: the home layer and the scrim behind a menu screen other than home.</summary>
    private static void RenderPostfix(GuiCompositeMainMenuLeft __instance, bool __3)
    {
        if (failed || __3 || screenManagerRef is null)
        {
            return;
        }
        ICoreClientAPI? api = null;
        bool depthOff = false;
        try
        {
            ScreenManager manager = screenManagerRef(__instance);
            GuiScreen? screen = MainMenuHomeReturn.CurrentScreen(manager);
            GuiScreen? home = MainMenuHomeReturn.HomeScreen(manager);
            if (screen is null || !UixMainMenuHome.ShowsLayerBehind(MainMenuLeftPatch.IsLive, screen.ShowMainMenu, ReferenceEquals(screen, home)))
            {
                return;
            }
            api = manager.api;
            api.Render.GLDisableDepthTest();
            depthOff = true;
            // The scrim only over a layer that drew: a failed home screen leaves vanilla's background undimmed.
            if (MainMenuHomePatch.RenderLayerBehind(manager))
            {
                DrawScrim(api, manager);
            }
        }
        catch (Exception ex)
        {
            failed = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the home layer failed; the other menu screens show vanilla's background this session: {1}", Name, ex);
        }
        finally
        {
            if (depthOff)
            {
                try
                {
                    api!.Render.GLEnableDepthTest();
                }
                catch (Exception)
                {
                    // Vanilla enables the depth test again before its next GUI pass.
                }
            }
        }
    }

    /// <summary>The scrim over the whole window: a small texture of the class's fill (re-baked on a theme or style change), stretched.</summary>
    private static void DrawScrim(ICoreClientAPI api, ScreenManager manager)
    {
        int width = manager.GamePlatform.WindowSize.Width;
        int height = manager.GamePlatform.WindowSize.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }
        UixTheme theme = MainMenuUi.Theme;
        int generation = UixStyleRegistry.Generation;
        if (scrim is null || !ReferenceEquals(scrimKey.Theme, theme) || scrimKey.Generation != generation)
        {
            scrim?.Dispose();
            scrim = null;
            UixVisual visual = UixStyleRegistry.Resolve(UixMainMenuStyles.HomeScrimClass, theme).Normal;
            // The fill only (a full-window overlay has no corners, border or shadow); 64 rows keep a vertical gradient smooth.
            visual = visual with { Radius = 0f, BorderWidth = 0f, Elevation = 0f };
            using var surface = new ImageSurface(Format.Argb32, 4, 64);
            using (var ctx = new Context(surface))
            {
                UixCairo.FillVisual(ctx, visual, 0, 0, 4, 64, 1f);
            }
            var texture = new LoadedTexture(api);
            api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            scrim = texture;
            scrimKey = (theme, generation);
        }
        api.Render.Render2DTexturePremultipliedAlpha(scrim.TextureId, 0f, 0f, width, height, UixZ.ModalScrim);
    }
}
