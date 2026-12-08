using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the menu icon + Fixed / Movable list of EVERY vanilla <see cref="GuiElementDialogTitleBar"/> (every dialog
/// built with <c>AddDialogTitleBar</c> / <c>AddDialogTitleBarWithBg</c>; vanilla shows the icon unconditionally) with the
/// inline BetterUIX "Movable" label + switch (<see cref="TitleBarMovableSwitch"/>), right-aligned just left of the close
/// icon. The rest of the vanilla bar (background, title, close, drag) stays vanilla; the title is ellipsized when it would
/// run into the switch. Gated on <see cref="UixVanillaUiConfig.ReplaceTitleBarMovableMenu"/> and a running
/// <see cref="UixRuntime"/>; BetterUIX's own <see cref="UixThemedDialogTitleBar"/> handles itself and is skipped.
/// <list type="bullet">
/// <item><c>IconUtil.Drawmenuicon_svg</c> PREFIX: skipped while a replaced bar composes (static icon and hover texture).</item>
/// <item><c>ComposeTextElements</c> PREFIX + FINALIZER: bakes the label, lays out the switch, temporarily swaps in the
/// ellipsized title for vanilla's drawing (restored afterwards).</item>
/// <item><c>RenderInteractiveElements</c> POSTFIX: draws label + switch, and the full-title tooltip while an ellipsized
/// title is hovered (<see cref="TitleBarTitleTooltip"/>).</item>
/// <item><c>OnMouseDown</c> PREFIX: a press on the switch is handled (no drag start). <c>OnMouseUpOnElement</c> PREFIX:
/// release on the switch toggles via vanilla's handler; the old menu icon no longer opens the list; close stays vanilla.
/// <c>OnMouseUp</c> POSTFIX clears the press. <c>Dispose</c> POSTFIX frees the per-bar state.</item>
/// </list>
/// Every patch body is wrapped in try/catch: a failure is logged once and that bar behaves like vanilla from then on.
/// </summary>
internal static class TitleBarMovablePatch
{
    public const string Name = "title bar movable switch";

    /// <summary>Per-bar switch state (weak: dies with the bar).</summary>
    private static readonly ConditionalWeakTable<GuiElementDialogTitleBar, TitleBarMovableSwitch> Switches = new();

    private static readonly AccessTools.FieldRef<GuiElementDialogTitleBar, GuiComposer>? BaseComposerRef = TryFieldRef("baseComposer");

    [ThreadStatic]
    private static int suppressMenuIcon;

    private static bool loggedFailure;

    /// <summary>State handed from the compose prefix to its finalizer.</summary>
    internal sealed class ComposeState
    {
        public ComposeState(string? originalText, bool textSwapped)
        {
            OriginalText = originalText;
            TextSwapped = textSwapped;
        }

        public string? OriginalText { get; }

        public bool TextSwapped { get; }
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        if (!TitleBarMovableSwitch.CanSetMovable)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementDialogTitleBar.onSelectionChanged not found; keeping vanilla's Fixed / Movable menu.", Name);
            return null;
        }
        Type bar = typeof(GuiElementDialogTitleBar);
        MethodInfo? menuIcon = AccessTools.DeclaredMethod(typeof(IconUtil), nameof(IconUtil.Drawmenuicon_svg),
            new[] { typeof(Context), typeof(double), typeof(double), typeof(float), typeof(float), typeof(double[]) });
        MethodInfo? compose = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.ComposeTextElements), new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? render = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.RenderInteractiveElements), new[] { typeof(float) });
        MethodInfo? mouseDown = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.OnMouseDown), new[] { typeof(ICoreClientAPI), typeof(MouseEvent) });
        MethodInfo? mouseUp = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.OnMouseUp), new[] { typeof(ICoreClientAPI), typeof(MouseEvent) });
        MethodInfo? mouseUpOn = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.OnMouseUpOnElement), new[] { typeof(ICoreClientAPI), typeof(MouseEvent) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(bar, nameof(GuiElementDialogTitleBar.Dispose), Type.EmptyTypes);
        if (menuIcon is null || compose is null || render is null || mouseDown is null || mouseUp is null || mouseUpOn is null || dispose is null)
        {
            logger.Warning("[BetterUIX] {0}: a GuiElementDialogTitleBar / IconUtil method was not found; keeping vanilla's Fixed / Movable menu.", Name);
            return null;
        }

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(menuIcon, prefix: Hm(nameof(MenuIconPrefix)));
            patched.Add(menuIcon);
            harmony.Patch(compose, prefix: Hm(nameof(ComposePrefix)), finalizer: Hm(nameof(ComposeFinalizer)));
            patched.Add(compose);
            harmony.Patch(render, postfix: Hm(nameof(RenderPostfix)));
            patched.Add(render);
            harmony.Patch(mouseDown, prefix: Hm(nameof(MouseDownPrefix)));
            patched.Add(mouseDown);
            harmony.Patch(mouseUpOn, prefix: Hm(nameof(MouseUpOnElementPrefix)));
            patched.Add(mouseUpOn);
            harmony.Patch(mouseUp, postfix: Hm(nameof(MouseUpPostfix)));
            patched.Add(mouseUp);
            harmony.Patch(dispose, postfix: Hm(nameof(DisposePostfix)));
            patched.Add(dispose);
        }
        catch
        {
            // All or nothing: a bar without its icon but without the switch would lose the option.
            foreach (MethodBase method in patched)
            {
                harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            }
            throw;
        }
        return patched;
    }

    private static HarmonyMethod Hm(string name) => new(typeof(TitleBarMovablePatch), name);

    private static AccessTools.FieldRef<GuiElementDialogTitleBar, GuiComposer>? TryFieldRef(string name)
    {
        try
        {
            return AccessTools.Field(typeof(GuiElementDialogTitleBar), name) is null
                ? null
                : AccessTools.FieldRefAccess<GuiElementDialogTitleBar, GuiComposer>(name);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The gate: not BetterUIX's own bar, runtime running, switch configured on.</summary>
    private static bool Applies(GuiElementDialogTitleBar? bar)
        => bar is not null and not UixThemedDialogTitleBar
            && UixRuntime.Current is not null
            && VanillaUiHost.Current is { Config.ReplaceTitleBarMovableMenu: true };

    /// <summary>The bar's switch when it is in use (composed, no failure), else null.</summary>
    private static TitleBarMovableSwitch? ActiveSwitch(GuiElementDialogTitleBar bar)
        => Applies(bar) && Switches.TryGetValue(bar, out TitleBarMovableSwitch? sw) && sw.IsReady && !sw.Failed ? sw : null;

    public static bool MenuIconPrefix() => suppressMenuIcon <= 0;

    public static void ComposePrefix(GuiElementDialogTitleBar __instance, out ComposeState? __state)
    {
        __state = null;
        if (!Applies(__instance) || UixRuntime.Current is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        TitleBarMovableSwitch? sw = null;
        try
        {
            sw = Switches.GetValue(__instance, _ => new TitleBarMovableSwitch(host.Api));
            if (sw.Failed)
            {
                return;
            }
            sw.Compose(runtime.Theme);
            __instance.Bounds.CalcWorldBounds();
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            float titleLeft = (float)GuiElement.scaled(GuiStyle.ElementToDialogPadding);
            float titleMax = sw.UpdateLayout(__instance, titleLeft, scale).TitleMaxWidth;
            string? original = __instance.Text;
            CairoFont? font = __instance.Font;
            string fitted = font is null || original is null
                ? original ?? ""
                : UixTitleBarMovableLayout.Ellipsize(original, titleMax, s => font.GetTextExtents(s).XAdvance);
            bool swap = original is not null && !string.Equals(fitted, original, StringComparison.Ordinal);
            sw.TitleTooltip.Update(original, fitted, titleLeft, font is null ? 0f : (float)font.GetTextExtents(fitted).XAdvance,
                (float)__instance.Bounds.OuterHeight);
            suppressMenuIcon++;
            __state = new ComposeState(original, swap);
            if (swap)
            {
                __instance.Text = fitted;
            }
        }
        catch (Exception ex)
        {
            Fail(sw, ex);
        }
    }

    public static void ComposeFinalizer(GuiElementDialogTitleBar __instance, ComposeState? __state)
    {
        if (__state is null)
        {
            return;
        }
        suppressMenuIcon = Math.Max(0, suppressMenuIcon - 1);
        if (__state.TextSwapped)
        {
            __instance.Text = __state.OriginalText!;
        }
    }

    public static void RenderPostfix(GuiElementDialogTitleBar __instance, float __0)
    {
        if (ActiveSwitch(__instance) is not { } sw || UixRuntime.Current is not { } runtime)
        {
            return;
        }
        try
        {
            float z = BaseComposerRef?.Invoke(__instance) is { } composer ? composer.zDepth : 50f;
            sw.Render(runtime, __instance, __0, z);
            sw.TitleTooltip.Render(runtime, __instance, __0);
        }
        catch (Exception ex)
        {
            Fail(sw, ex);
        }
    }

    public static bool MouseDownPrefix(GuiElementDialogTitleBar __instance, MouseEvent __1)
    {
        if (ActiveSwitch(__instance) is not { } sw)
        {
            return true;
        }
        try
        {
            if (__1.Handled || !sw.Contains(__instance, __1.X, __1.Y))
            {
                return true;
            }
            // A press on the switch must not start a drag.
            sw.Pressed = true;
            __1.Handled = true;
            return false;
        }
        catch (Exception ex)
        {
            Fail(sw, ex);
            return true;
        }
    }

    public static bool MouseUpOnElementPrefix(GuiElementDialogTitleBar __instance, MouseEvent __1)
    {
        if (ActiveSwitch(__instance) is not { } sw)
        {
            return true;
        }
        try
        {
            if (sw.Contains(__instance, __1.X, __1.Y))
            {
                if (sw.Pressed)
                {
                    sw.Toggle(__instance);
                }
                __1.Handled = true;
                return false;
            }
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            float rx = (float)(__1.X - __instance.Bounds.absX);
            float ry = (float)(__1.Y - __instance.Bounds.absY);
            UixRect menu = UixWorldMapFrameLayout.MenuIconRect(__instance.Bounds.OuterWidth, scale);
            UixRect close = UixWorldMapFrameLayout.CloseIconRect(__instance.Bounds.OuterWidth, scale);
            bool onMenu = rx >= menu.X && rx < menu.Right && ry >= menu.Y && ry < menu.Bottom;
            bool onClose = rx >= close.X && rx < close.Right && ry >= close.Y && ry < close.Bottom;
            // The (hidden) menu icon no longer opens vanilla's list; close and everything else stay vanilla.
            return onClose || !onMenu;
        }
        catch (Exception ex)
        {
            Fail(sw, ex);
            return true;
        }
    }

    public static void MouseUpPostfix(GuiElementDialogTitleBar __instance)
    {
        if (Switches.TryGetValue(__instance, out TitleBarMovableSwitch? sw))
        {
            sw.Pressed = false;
        }
    }

    public static void DisposePostfix(GuiElementDialogTitleBar __instance)
    {
        try
        {
            if (Switches.TryGetValue(__instance, out TitleBarMovableSwitch? sw))
            {
                Switches.Remove(__instance);
                sw.Dispose();
            }
        }
        catch (Exception ex)
        {
            Fail(null, ex);
        }
    }

    private static void Fail(TitleBarMovableSwitch? sw, Exception ex)
    {
        if (sw is not null)
        {
            sw.Failed = true;
        }
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] The inline title bar Movable switch failed; that title bar keeps vanilla's menu: {0}", ex);
    }

    /// <summary>Clears the per-bar state and the once-per-session log flag (host disposal).</summary>
    public static void Reset()
    {
        Switches.Clear();
        suppressMenuIcon = 0;
        loggedFailure = false;
    }
}
