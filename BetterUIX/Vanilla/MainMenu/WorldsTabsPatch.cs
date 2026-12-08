using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The Worlds screen (<see cref="UixVanillaUiConfig.ReplaceMainMenu"/>): the sidebar's single Worlds button opens vanilla's
/// <see cref="GuiScreenSingleplayer"/>, and a thin Singleplayer / Multiplayer tab strip sits above the dialog of BOTH real screens
/// (<see cref="GuiScreenSingleplayer"/>, <see cref="GuiScreenMultiplayer"/>); clicking the other tab switches screens with vanilla's
/// <c>ScreenManager.LoadAndCacheScreen</c>. Nothing of the world / server lists is reimplemented, so vanilla's behaviour and every
/// patch on those screens (BetterMods' save hover text on <c>GuiScreenSingleplayer.getHoverText</c>, its
/// <c>ScreenManager.ConnectToSingleplayer</c> / <c>ConnectToMultiplayer</c> hooks) keep working.
/// <para>
/// Neither screen overrides rendering or mouse input, so the base <see cref="GuiScreen"/> methods are patched and act only for
/// those two exact types: a POSTFIX on <see cref="GuiScreen.RenderToDefaultFramebuffer"/> renders the strip (its own small composer,
/// <c>betteruix-worldtabs-*</c>, rebuilt whenever the screen recomposed its dialog), a PREFIX on <see cref="GuiScreen.OnMouseDown"/>
/// takes clicks on a tab (anything else goes to vanilla) and a POSTFIX on <see cref="GuiScreen.OnMouseMove"/> tracks the hovered tab.
/// The strip is drawn with Cairo in the look of the other tab strips (underline tabs: muted labels, hover fill, a primary underline
/// under the shown screen) on a <c>mainmenu.worldtabs</c> panel, with the <c>mainmenu.worldtab</c> / <c>mainmenu.worldtab.active</c>
/// style classes (<see cref="UixMainMenuLayout.WorldTabs"/> / <see cref="UixMainMenuLayout.WorldTabStrip"/> geometry). Any exception
/// logs once and hides the strip for the session.
/// </para>
/// </summary>
internal static class WorldsTabsPatch
{
    public const string Name = "main menu worlds tabs";

    private static readonly Type[] Screens = { typeof(GuiScreenSingleplayer), typeof(GuiScreenMultiplayer) };
    private static readonly string[] ComposerNames = { "betteruix-worldtabs-singleplayer", "betteruix-worldtabs-multiplayer" };
    private static readonly ConditionalWeakTable<GuiScreen, Strip> Strips = new();
    private static bool disabled;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) });
        MethodInfo? down = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) });
        MethodInfo? move = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseMove), new[] { typeof(MouseEvent) });
        if (render is null || down is null || move is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiScreen.RenderToDefaultFramebuffer / OnMouseDown / OnMouseMove was not found; no Worlds tabs.", Name);
            return null;
        }
        // The tab strip relies on the screens using GuiScreen's own render and mouse handling: check that they still do.
        foreach (Type screen in Screens)
        {
            foreach (MethodInfo method in new[] { render, down, move })
            {
                MethodInfo? own = AccessTools.DeclaredMethod(screen, method.Name, new[] { method.GetParameters()[0].ParameterType });
                if (own is not null)
                {
                    logger.Warning("[BetterUIX] {0}: {1} overrides {2}; no Worlds tabs.", Name, screen.Name, method.Name);
                    return null;
                }
            }
        }
        disabled = false;

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(render, postfix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(RenderPostfix)));
            patched.Add(render);
            harmony.Patch(down, prefix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(MouseDownPrefix)));
            patched.Add(down);
            harmony.Patch(move, postfix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(MouseMovePostfix)));
            patched.Add(move);
        }
        catch
        {
            foreach (MethodBase method in patched)
            {
                harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            }
            throw;
        }
        return patched;
    }

    public static void Reset()
    {
        Strips.Clear();
        disabled = false;
        foreach (string name in ComposerNames)
        {
            try
            {
                ScreenManager.GuiComposers?.Dispose(name);
            }
            catch (Exception)
            {
                // Best effort: the next main menu clears the composer cache anyway.
            }
        }
    }

    private static int ScreenIndex(GuiScreen screen)
    {
        Type type = screen.GetType();
        return type == Screens[0] ? 0 : type == Screens[1] ? 1 : -1;
    }

    private static void RenderPostfix(GuiScreen __instance, float __0)
    {
        int index;
        if (disabled || (index = ScreenIndex(__instance)) < 0)
        {
            return;
        }
        try
        {
            Strip? strip = Ensure(__instance, index);
            if (strip?.Composer is { } composer)
            {
                composer.Render(__0);
                composer.PostRender(__0);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static bool MouseDownPrefix(GuiScreen __instance, MouseEvent __0)
    {
        int index;
        if (disabled || (index = ScreenIndex(__instance)) < 0 || !Strips.TryGetValue(__instance, out Strip? strip) || strip.Composer is null)
        {
            return true;
        }
        try
        {
            int hit = UixMainMenuLayout.HitTest(strip.Tabs, __0.X, __0.Y);
            if (hit < 0)
            {
                return true;
            }
            __0.Handled = true;
            if (hit != index)
            {
                __instance.ScreenManager.LoadAndCacheScreen(Screens[hit]);
            }
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    private static void MouseMovePostfix(GuiScreen __instance, MouseEvent __0)
    {
        if (disabled || ScreenIndex(__instance) < 0 || !Strips.TryGetValue(__instance, out Strip? strip) || strip.Composer is null)
        {
            return;
        }
        try
        {
            int hover = UixMainMenuLayout.HitTest(strip.Tabs, __0.X, __0.Y);
            if (hover != strip.Hover)
            {
                strip.Hover = hover;
                strip.Draw?.Redraw();
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>The screen's strip, (re)built when the screen's dialog composer changed (screen opened, resized, GUI scale).</summary>
    private static Strip? Ensure(GuiScreen screen, int index)
    {
        GuiComposer? dialog = screen.ElementComposer;
        if (dialog is null)
        {
            return null;
        }
        Strip strip = Strips.GetValue(screen, _ => new Strip());
        if (ReferenceEquals(strip.Owner, dialog) && strip.Composer is not null && ReferenceEquals(strip.Theme, MainMenuHost.Theme))
        {
            return strip;
        }

        float scale = MainMenuUi.GuiScale;
        ElementBounds bounds = dialog.Bounds;
        var dialogRect = new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.OuterWidth, (float)bounds.OuterHeight);
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(dialogRect, Screens.Length, scale);
        UixRect area = UixMainMenuLayout.WorldTabStrip(tabs, scale);

        strip.Api = screen.ScreenManager.api;
        strip.Owner = dialog;
        strip.Theme = MainMenuHost.Theme;
        strip.Tabs = tabs;
        strip.Area = area;
        strip.Active = index;
        strip.Hover = -1;
        strip.Labels = new[]
        {
            MainMenuHost.Text("betteruix:mainmenu-tab-singleplayer", Lang.Get("mainmenu-sp")),
            MainMenuHost.Text("betteruix:mainmenu-tab-multiplayer", Lang.Get("mainmenu-mp")),
        };
        GuiComposer composer = ScreenManager.GuiComposers.Create(ComposerNames[index],
                UixFixedBounds.OfScreen(area, scale)) // §9.4 rounded conversion (PX-08)
            .AddDynamicCustomDraw(ElementBounds.Fill, strip.DrawTabs, "tabs")
            .Compose();
        strip.Composer = composer;
        strip.Draw = composer.GetElement("tabs") as GuiElementCustomDraw;
        return strip;
    }

    private static void Fail(Exception ex)
    {
        if (!disabled)
        {
            disabled = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: the Worlds tab strip failed and is hidden this session: {1}", Name, ex);
        }
    }

    /// <summary>One screen's tab strip: geometry (screen pixels), labels, hover / active tab and its composer.</summary>
    private sealed class Strip
    {
        public ICoreClientAPI? Api;
        public GuiComposer? Owner;
        public GuiComposer? Composer;
        public GuiElementCustomDraw? Draw;
        public UixTheme? Theme;
        public UixRect[] Tabs = Array.Empty<UixRect>();
        public UixRect Area;
        public string[] Labels = Array.Empty<string>();
        public int Active;
        public int Hover = -1;

        /// <summary>Dynamic custom draw: the element's own surface, origin at the strip's top-left.</summary>
        public void DrawTabs(Context ctx, ImageSurface surface, ElementBounds bounds)
        {
            UixTheme theme = Theme ?? MainMenuHost.Theme;
            float scale = MainMenuUi.GuiScale;
            UixVisual panel = UixStyleRegistry.Resolve(UixMainMenuStyles.WorldTabsClass, theme).Normal;
            UixCairo.FillVisual(ctx, panel, 0, 0, Area.Width, Area.Height, scale);
            if (Tabs.Length > 0)
            {
                // The underline tab strips' base line, in the panel's border colour, under the tabs.
                UixColor line = panel.BorderColor.MultiplyAlpha(Math.Clamp(panel.Opacity, 0f, 1f));
                float hair = UixPixel.Line(1f, scale);
                float lineY = UixPixel.RoundHalfUp(Tabs[0].Bottom - Area.Y) - hair;
                float lineX = UixPixel.RoundHalfUp(Tabs[0].X - Area.X);
                ctx.SetSourceRGBA(line.R, line.G, line.B, line.A);
                ctx.Rectangle(lineX, lineY, UixPixel.RoundHalfUp(Tabs[^1].Right - Area.X) - lineX, hair);
                ctx.Fill();
            }
            for (int i = 0; i < Tabs.Length && i < Labels.Length; i++)
            {
                bool active = i == Active;
                UixStateStyles styles = UixStyleRegistry.Resolve(active ? UixMainMenuStyles.WorldTabActiveClass : UixMainMenuStyles.WorldTabClass, theme);
                UixVisual visual = i == Hover && !active ? styles.Hover : styles.Normal;
                UixRect tab = UixPixel.Snap(new UixRect(Tabs[i].X - Area.X, Tabs[i].Y - Area.Y, Tabs[i].Width, Tabs[i].Height));
                float opacity = Math.Clamp(visual.Opacity, 0f, 1f);
                float radius = visual.Radius * scale;
                UixCairo.FillShape(ctx, new UixShapeStyle
                {
                    Rect = tab,
                    Radii = new UixCornerRadii(radius, radius, 0f, 0f),
                    FillFrom = visual.FillFrom,
                    FillTo = visual.FillTo,
                    Opacity = opacity,
                });
                if (active && visual.BorderColor.A > 0f && visual.BorderWidth > 0f)
                {
                    // The underline indicator (the active class's border colour and width).
                    float thickness = UixPixel.Line(visual.BorderWidth, scale);
                    UixColor indicator = visual.BorderColor.MultiplyAlpha(opacity);
                    ctx.SetSourceRGBA(indicator.R, indicator.G, indicator.B, indicator.A);
                    ctx.Rectangle(tab.X, tab.Bottom - thickness, tab.Width, thickness);
                    ctx.Fill();
                }

                CairoFont font = MainMenuUi.Font(UixMainMenuLayout.WorldTabFontSize, MainMenuUi.Theme.Typography.BodyWeight); // theme face (TY-04)
                font.Color = visual.TextColor.MultiplyAlpha(opacity).ToDoubles();
                font.SetupContext(ctx);
                TextExtents extents = font.GetTextExtents(Labels[i]);
                FontExtents fontExtents = font.GetFontExtents();
                double tx = tab.X + (tab.Width - extents.Width) / 2.0 - extents.XBearing;
                double ty = tab.Y + (tab.Height - fontExtents.Height) / 2.0;
                Api?.Gui.Text.DrawTextLine(ctx, font, Labels[i], tx, ty);
            }
        }
    }
}
