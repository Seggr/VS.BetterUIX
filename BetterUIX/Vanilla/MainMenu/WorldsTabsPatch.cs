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
/// <c>betteruix-worldtabs-*</c>, rebuilt whenever the screen recomposed its dialog, the theme changed or the window size / GUI
/// scale changed: audit SC-02), a PREFIX on <see cref="GuiScreen.OnMouseDown"/>
/// takes presses on a tab (anything else goes to vanilla), a PREFIX on <see cref="GuiScreen.OnMouseUp"/> switches screens when the
/// press is released over the same tab (audit ST-01: like every other BetterUIX tab and vanilla's buttons, a click activates on release,
/// so the pressed look shows while the button is held; without the mouse-up patch the tabs switch on press as before) and a POSTFIX on
/// <see cref="GuiScreen.OnMouseMove"/> tracks the hovered tab.
/// The strip is drawn with Cairo in the look of the other tab strips (underline tabs: muted labels, hover fill, a primary underline
/// under the shown screen) on a <c>mainmenu.worldtabs</c> panel, with the <c>mainmenu.worldtab</c> / <c>mainmenu.worldtab.active</c>
/// style classes (<see cref="UixMainMenuLayout.WorldTabs"/> / <see cref="UixMainMenuLayout.WorldTabStrip"/> geometry). Any exception
/// logs once and hides the strip for the session.
/// </para>
/// <para>
/// Keyboard (audit ST-02, STYLE-GUIDE 10.2; a PREFIX on <see cref="GuiScreen.OnKeyDown"/>, same two screens; without it the strip stays
/// mouse-only): the strip comes first in reading order, so the first Tab while nothing in the screen's dialog has focus focuses the
/// shown screen's tab; Left / Right move the focus between the tabs, Enter / Space open the focused tab's screen (its strip keeps the
/// focus), Tab / Shift+Tab leave the strip to vanilla's own focus order (the dialog's first / last element). Every other key,
/// Escape included, stays vanilla's (Escape also clears the strip focus); a mouse press, a focused dialog element (every key then
/// goes to it), opening the other tab and a hidden screen (a render gap) clear the strip focus. The focused tab shows the inset focus ring
/// (<see cref="UixFocusRing.Inset"/>, App. A D23).
/// </para>
/// </summary>
internal static class WorldsTabsPatch
{
    public const string Name = "main menu worlds tabs";

    private static readonly Type[] Screens = { typeof(GuiScreenSingleplayer), typeof(GuiScreenMultiplayer) };
    private static readonly string[] ComposerNames = { "betteruix-worldtabs-singleplayer", "betteruix-worldtabs-multiplayer" };
    private static readonly ConditionalWeakTable<GuiScreen, Strip> Strips = new();
    private static bool disabled;

    /// <summary>Screen index whose strip takes the keyboard focus on its next frame (a tab opened from the keyboard), -1 for none.</summary>
    private static int carryFocus = -1;

    /// <summary>
    /// Fallback only (when the <c>ScreenManager</c> screen-load postfixes could not be applied): a render gap longer than this (ms)
    /// means the screen was hidden, so its strip focus is cleared on the next render. Large, so a frame hitch never clears it.
    /// </summary>
    private const long HiddenGapMs = 5000;

    /// <summary>Whether the screen-load postfixes (the real "screen changed" signal) are applied.</summary>
    private static bool screenLoadHooked;

    /// <summary>The strip that holds the keyboard focus (at most one), cleared when the current screen changes.</summary>
    private static WeakReference<Strip>? focusedStrip;

    /// <summary>
    /// Whether the mouse-up prefix is applied: a tab press then switches on release over the same tab (ST-01); otherwise (a screen
    /// overrides <c>OnMouseUp</c>) the press switches at once, as before.
    /// </summary>
    private static bool switchOnRelease;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) });
        MethodInfo? down = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) });
        MethodInfo? move = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseMove), new[] { typeof(MouseEvent) });
        MethodInfo? up = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseUp), new[] { typeof(MouseEvent) });
        MethodInfo? key = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnKeyDown), new[] { typeof(KeyEvent) });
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
        carryFocus = -1;
        // Switching on release is optional (ST-01): only when the screens still use GuiScreen's own OnMouseUp.
        if (up is not null)
        {
            foreach (Type screen in Screens)
            {
                if (AccessTools.DeclaredMethod(screen, up.Name, new[] { typeof(MouseEvent) }) is not null)
                {
                    logger.Warning("[BetterUIX] {0}: {1} overrides OnMouseUp; the Worlds tabs switch on press.", Name, screen.Name);
                    up = null;
                    break;
                }
            }
        }
        // Keyboard is optional: only when the screens still use GuiScreen's own OnKeyDown.
        if (key is not null)
        {
            foreach (Type screen in Screens)
            {
                if (AccessTools.DeclaredMethod(screen, key.Name, new[] { typeof(KeyEvent) }) is not null)
                {
                    logger.Warning("[BetterUIX] {0}: {1} overrides OnKeyDown; the Worlds tabs stay mouse-only.", Name, screen.Name);
                    key = null;
                    break;
                }
            }
        }
        else
        {
            logger.Warning("[BetterUIX] {0}: GuiScreen.OnKeyDown was not found; the Worlds tabs stay mouse-only.", Name);
        }

        // The real hide signal for the strip focus: every screen change goes through these ScreenManager methods (optional; without
        // them a long render gap is the fallback).
        var loads = new List<MethodInfo>();
        if (key is not null)
        {
            foreach ((string method, Type[] args) in new[]
                     {
                         (nameof(ScreenManager.LoadAndCacheScreen), new[] { typeof(Type) }),
                         (nameof(ScreenManager.LoadScreen), new[] { typeof(GuiScreen) }),
                         (nameof(ScreenManager.LoadScreenNoLoadCall), new[] { typeof(GuiScreen) }),
                     })
            {
                if (AccessTools.DeclaredMethod(typeof(ScreenManager), method, args) is { } load)
                {
                    loads.Add(load);
                }
            }
        }

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(render, postfix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(RenderPostfix)));
            patched.Add(render);
            harmony.Patch(down, prefix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(MouseDownPrefix)));
            patched.Add(down);
            harmony.Patch(move, postfix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(MouseMovePostfix)));
            patched.Add(move);
            if (up is not null)
            {
                harmony.Patch(up, prefix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(MouseUpPrefix)));
                patched.Add(up);
            }
            switchOnRelease = up is not null;
            if (key is not null)
            {
                harmony.Patch(key, prefix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(KeyDownPrefix)));
                patched.Add(key);
            }
            foreach (MethodInfo load in loads)
            {
                harmony.Patch(load, postfix: new HarmonyMethod(typeof(WorldsTabsPatch), nameof(ScreenLoadPostfix)));
                patched.Add(load);
            }
            screenLoadHooked = loads.Count > 0;
        }
        catch
        {
            // Only this piece's own patch methods: other patches of the same id on the shared GuiScreen / ScreenManager methods stay
            // (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(WorldsTabsPatch));
            throw;
        }
        return patched;
    }

    public static void Reset()
    {
        foreach (KeyValuePair<GuiScreen, Strip> entry in Strips)
        {
            entry.Value.Tips?.Dispose();
            entry.Value.Tips = null;
        }
        Strips.Clear();
        disabled = false;
        carryFocus = -1;
        focusedStrip = null;
        screenLoadHooked = false;
        switchOnRelease = false;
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
            long now = Environment.TickCount64;
            if (!screenLoadHooked && strip is not null && strip.Focus >= 0 && carryFocus != index && now - strip.LastRenderMs > HiddenGapMs)
            {
                // Fallback (no screen-load hook): the screen was not shown for a long while, its old keyboard focus is gone.
                SetFocus(strip, -1);
            }
            if (strip is not null)
            {
                strip.LastRenderMs = now;
            }
            if (carryFocus == index && strip is not null)
            {
                // A tab opened from the keyboard: consumed on the first render of the target screen that has its strip (kept while the
                // strip is not built yet; ScreenLoadPostfix drops it when another screen loads, so it cannot linger).
                carryFocus = -1;
                SetFocus(strip, index);
            }
            if (strip?.Composer is { } composer)
            {
                composer.Render(__0);
                composer.PostRender(__0);
                RenderTips(strip, __0);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>
    /// TY-06: an ellipsized tab label shows its full text on hover (the strip's one tooltip; hit rect = the drawn label, recorded by
    /// <see cref="Strip.DrawTabs"/> relative to the strip's top-left).
    /// </summary>
    private static void RenderTips(Strip strip, float deltaTime)
    {
        if (strip.Tips is not { } tips || strip.Api is not { } api || strip.Draw is not { } draw || !MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
        {
            return;
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool inside = mx >= strip.Area.X && mx < strip.Area.Right && my >= strip.Area.Y && my < strip.Area.Bottom;
        tips.Render(runtime, mx, my, inside, UixSafeApi.IsLeftMouseDown(api), deltaTime, (float)draw.Bounds.renderX, (float)draw.Bounds.renderY);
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
            if (strip.Focus >= 0)
            {
                // A pointer press ends the keyboard focus on the strip.
                SetFocus(strip, -1);
            }
            int hit = UixMainMenuLayout.HitTest(strip.Tabs, __0.X, __0.Y);
            SetPressed(strip, -1);
            if (hit < 0)
            {
                return true;
            }
            __0.Handled = true;
            if (switchOnRelease)
            {
                // ST-01: show the pressed tab; MouseUpPrefix switches when the press is released over it.
                SetPressed(strip, hit);
            }
            else if (hit != index)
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

    /// <summary>
    /// ST-01: a press that started on a tab ends here: released over the same tab it opens that tab's screen (the shown screen's tab does
    /// nothing), released elsewhere it is cancelled. The release is consumed either way (vanilla never saw its press).
    /// </summary>
    private static bool MouseUpPrefix(GuiScreen __instance, MouseEvent __0)
    {
        int index;
        if (disabled || (index = ScreenIndex(__instance)) < 0 || !Strips.TryGetValue(__instance, out Strip? strip) || strip.Pressed < 0)
        {
            return true;
        }
        try
        {
            int pressed = strip.Pressed;
            SetPressed(strip, -1);
            __0.Handled = true;
            if (UixMainMenuLayout.HitTest(strip.Tabs, __0.X, __0.Y) == pressed && pressed != index && pressed < Screens.Length)
            {
                __instance.ScreenManager.LoadAndCacheScreen(Screens[pressed]);
            }
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    /// <summary>Sets a strip's pressed tab (-1 = none) and redraws when it changed.</summary>
    private static void SetPressed(Strip strip, int pressed)
    {
        if (strip.Pressed != pressed)
        {
            strip.Pressed = pressed;
            strip.Draw?.Redraw();
        }
    }

    /// <summary>Keyboard on the strip (ST-02): see the class remarks. Returns false only for the keys the strip handles.</summary>
    private static bool KeyDownPrefix(GuiScreen __instance, KeyEvent __0)
    {
        int index;
        if (disabled || __0.Handled || (index = ScreenIndex(__instance)) < 0 || !Strips.TryGetValue(__instance, out Strip? strip)
            || strip.Composer is null || strip.Tabs.Length == 0)
        {
            return true;
        }
        try
        {
            UixStripKey action = UixMainMenuLayout.StripKey(__0.KeyCode, __0.ShiftPressed, strip.Focus >= 0,
                __instance.ElementComposer?.CurrentTabIndexElement is not null);
            switch (action)
            {
                case UixStripKey.Enter:
                    SetFocus(strip, Math.Clamp(strip.Active, 0, strip.Tabs.Length - 1));
                    break;
                case UixStripKey.Previous:
                    strip.Focus = (strip.Focus - 1 + strip.Tabs.Length) % strip.Tabs.Length;
                    break;
                case UixStripKey.Next:
                    strip.Focus = (strip.Focus + 1) % strip.Tabs.Length;
                    break;
                case UixStripKey.Activate:
                    __0.Handled = true;
                    if (strip.Focus != index)
                    {
                        int target = strip.Focus;
                        // This (cached) screen's strip forgets the focus: coming back to it must not keep a ring that swallows keys.
                        SetFocus(strip, -1);
                        carryFocus = target;
                        __instance.ScreenManager.api.Gui.PlaySound("menubutton_press");
                        try
                        {
                            __instance.ScreenManager.LoadAndCacheScreen(Screens[target]);
                        }
                        catch
                        {
                            carryFocus = -1; // the target never showed: nothing to carry
                            throw;
                        }
                    }
                    return false;
                case UixStripKey.Leave:
                    SetFocus(strip, -1);
                    return true; // vanilla handles the key: Tab focuses the dialog's first (Shift: last) element, Escape stays vanilla's
                default:
                    return true;
            }
            __0.Handled = true;
            if (strip.Focus >= 0)
            {
                focusedStrip = new WeakReference<Strip>(strip);
            }
            strip.Draw?.Redraw();
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    /// <summary>Sets a strip's keyboard focus (-1 = none), tracks the focused strip and redraws.</summary>
    private static void SetFocus(Strip strip, int focus)
    {
        if (focus >= 0)
        {
            focusedStrip = new WeakReference<Strip>(strip);
        }
        else if (focusedStrip is not null && focusedStrip.TryGetTarget(out Strip? held) && ReferenceEquals(held, strip))
        {
            focusedStrip = null;
        }
        if (strip.Focus != focus)
        {
            strip.Focus = focus;
            strip.Draw?.Redraw();
        }
    }

    /// <summary>
    /// The real hide signal (review item 4): the current screen changed, so a strip's keyboard focus is gone (a cached screen shown again
    /// starts unfocused); a keyboard-opened tab keeps its focus through <see cref="carryFocus"/>, which is dropped when the load did not
    /// show that tab's screen.
    /// </summary>
    private static void ScreenLoadPostfix(GuiScreen? ___CurrentScreen) // ScreenManager.CurrentScreen (internal field)
    {
        try
        {
            if (focusedStrip is not null && focusedStrip.TryGetTarget(out Strip? strip))
            {
                SetFocus(strip, -1);
            }
            focusedStrip = null;
            if (carryFocus >= 0 && (___CurrentScreen is not { } current || ScreenIndex(current) != carryFocus))
            {
                carryFocus = -1;
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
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

    /// <summary>
    /// The screen's strip, (re)built when its key changed (SC-02, STYLE-GUIDE §9.4): the screen's dialog composer (screen opened or
    /// recomposed), the theme, the window size and GUI scale (<see cref="UixRebuildKey"/>; a dialog recomposed in place, e.g. by
    /// vanilla's recompose-all on a scale change, keeps its composer) or the dialog's screen rectangle the tabs are placed from.
    /// </summary>
    private static Strip? Ensure(GuiScreen screen, int index)
    {
        GuiComposer? dialog = screen.ElementComposer;
        if (dialog is null)
        {
            return null;
        }
        Strip strip = Strips.GetValue(screen, _ => new Strip());
        float scale = MainMenuUi.GuiScale;
        ElementBounds bounds = dialog.Bounds;
        var dialogRect = new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.OuterWidth, (float)bounds.OuterHeight);
        var window = screen.ScreenManager.GamePlatform.WindowSize; // the size GuiScreenUixWorlds.SizeChanged keys on
        UixRebuildKey size = UixRebuildKey.Of(window.Width, window.Height, scale);
        if (ReferenceEquals(strip.Owner, dialog) && strip.Composer is not null && ReferenceEquals(strip.Theme, MainMenuHost.Theme)
            && strip.Size.Matches(size) && strip.DialogRect == dialogRect)
        {
            return strip;
        }

        string[] labels =
        {
            MainMenuHost.Text("betteruix:mainmenu-tab-singleplayer", Lang.Get("mainmenu-sp")),
            MainMenuHost.Text("betteruix:mainmenu-tab-multiplayer", Lang.Get("mainmenu-mp")),
        };
        // Each tab grows to its label measured at the drawn font (the player's UI font weight included; DrawTabs' font) plus the side
        // padding, so a heavier weight never cuts "Singleplayer"; the theme is part of the rebuild key, so a weight change re-lays it out.
        CairoFont measureFont = MainMenuUi.Font(UixMainMenuLayout.WorldTabFontSize, MainMenuUi.Theme.Typography.BodyWeight);
        float side = 2f * MainMenuHost.Theme.Spacing.Get(3);
        var contentWidths = new float[Math.Min(Screens.Length, labels.Length)];
        for (int i = 0; i < contentWidths.Length; i++)
        {
            contentWidths[i] = (float)measureFont.GetTextExtents(labels[i]).Width / scale + side;
        }
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(dialogRect, contentWidths, scale);
        UixRect area = UixMainMenuLayout.WorldTabStrip(tabs, scale);

        strip.Api = screen.ScreenManager.api;
        // A rebuilt strip (resize, GUI scale, theme) lets its tooltip go; the next hover makes it again at the new scale.
        strip.Tips?.Release();
        strip.Tips ??= new UixTextTips(strip.Api);
        strip.Owner = dialog;
        strip.Theme = MainMenuHost.Theme;
        strip.Size = size;
        strip.DialogRect = dialogRect;
        strip.Tabs = tabs;
        strip.Area = area;
        strip.Active = index;
        strip.Hover = -1;
        // A rebuild of the same strip (recompose, resize, GUI scale) keeps its keyboard focus and a pointer press in progress (ST-01),
        // clamped to the tab count: the release still belongs to the strip (vanilla never saw the press) and hit-tests the new tab rects.
        strip.Focus = strip.Focus >= 0 ? Math.Min(strip.Focus, tabs.Length - 1) : -1;
        strip.Pressed = strip.Pressed >= 0 && strip.Pressed < tabs.Length ? strip.Pressed : -1;
        strip.Labels = labels;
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

        /// <summary>Window size and GUI scale the strip was built for (SC-02 rebuild key; default = never built).</summary>
        public UixRebuildKey Size;

        /// <summary>The dialog's screen rectangle (device px) the tabs were placed from.</summary>
        public UixRect DialogRect;
        public UixRect[] Tabs = Array.Empty<UixRect>();
        public UixRect Area;
        public string[] Labels = Array.Empty<string>();
        public int Active;
        public int Hover = -1;

        /// <summary>The ellipsized tab labels (strip-relative rects, full texts) and the strip's one tooltip (TY-06).</summary>
        public UixTextTips? Tips;

        /// <summary>The tab a pointer press started on (ST-01; switches on release over it), -1 for none.</summary>
        public int Pressed = -1;

        /// <summary>The tab with the keyboard focus (ST-02), -1 when the strip is not focused.</summary>
        public int Focus = -1;

        /// <summary><see cref="Environment.TickCount64"/> of the strip's last render (a gap means the screen was hidden).</summary>
        public long LastRenderMs;

        /// <summary>Dynamic custom draw: the element's own surface, origin at the strip's top-left.</summary>
        public void DrawTabs(Context ctx, ImageSurface surface, ElementBounds bounds)
        {
            UixTheme theme = Theme ?? MainMenuHost.Theme;
            float scale = MainMenuUi.GuiScale;
            UixVisual panel = UixStyleRegistry.Resolve(UixMainMenuStyles.WorldTabsClass, theme).Normal;
            UixCairo.FillVisual(ctx, panel, 0, 0, Area.Width, Area.Height, scale);
            Tips?.Clear();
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
                // ST-01: the pressed tab (pointer still over it) shows the class's Active state: the fill darkens in place and only the
                // label moves down (OffsetY); hit-testing uses the unmoved tab rects.
                UixVisual visual = i == Pressed && i == Hover ? styles.Active : i == Hover && !active ? styles.Hover : styles.Normal;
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
                if (i == Focus)
                {
                    // ST-02: the inset focus ring (D23), inside the tab so the strip's padding and the neighbour never cut it.
                    UixCairo.FillShape(ctx, UixFocusRing.Inset(tab, visual.Radius, theme.Colors.FocusRing, scale, 1f));
                }

                CairoFont font = MainMenuUi.Font(UixMainMenuLayout.WorldTabFontSize, MainMenuUi.Theme.Typography.BodyWeight); // theme face (TY-04)
                font.Color = visual.TextColor.MultiplyAlpha(opacity).ToDoubles();
                font.SetupContext(ctx);
                // TY-06: the tab was sized to its label (UixMainMenuLayout.WorldTabs); only a label that still does not fit ellipsizes
                // (side padding space-3) and shows its full text on hover. + 0.5 device px: rounding noise never cuts a fitting label.
                float room = tab.Width - 2f * theme.Spacing.Get(3) * scale + 0.5f;
                UixFittedText fit = UixTextFit.Label(Labels[i], room, UixMainMenuLayout.WorldTabFontSize, s => (float)font.GetTextExtents(s).Width);
                if (fit.Text.Length == 0)
                {
                    Tips?.Add(tab, fit.Tooltip);
                    continue;
                }
                TextExtents extents = font.GetTextExtents(fit.Text);
                FontExtents fontExtents = font.GetFontExtents();
                double tx = tab.X + (tab.Width - extents.Width) / 2.0 - extents.XBearing;
                double ty = tab.Y + (tab.Height - fontExtents.Height) / 2.0;
                // ST-01: a pressed tab's label moves down by the Active state's OffsetY; its tooltip rect stays at the rest position.
                Api?.Gui.Text.DrawTextLine(ctx, font, fit.Text, tx, ty + visual.OffsetPx(scale));
                if (fit.Tooltip is not null)
                {
                    Tips?.Add((float)(tx + extents.XBearing), (float)ty, (float)extents.Width, (float)fontExtents.Height, fit.Tooltip);
                }
            }
        }
    }
}
