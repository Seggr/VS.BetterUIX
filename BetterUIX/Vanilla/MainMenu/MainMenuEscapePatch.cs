using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Escape on the main menu (main-menu gate: <see cref="UixVanillaUiConfig.ReplaceMainMenu"/> + BetterMods present, applied by
/// <see cref="MainMenuHost"/>). Vanilla 1.22 never acts on Escape there. A POSTFIX on <c>ScreenManager.OnKeyDown(KeyEvent)</c> (the one
/// dispatch point of every main-menu key press; 124 IL bytes, reached only through the platform's interface call, so no stale inlined
/// copy exists when the early load patches it) looks at an Escape that vanilla left unhandled (a key-binding capture in Settings,
/// BetterMods' rename / version menus and any element that consumes Escape win) and, per <see cref="UixMainMenuEscape"/>:
/// closes an open dropdown first, else takes the focus off a focused text field, else navigates (sidebar screens home through
/// <see cref="MainMenuUi.GoHome"/>: like a click on the logo, or <c>StartMainMenu</c> when the menu needs a rebuild; sub-screens
/// one level back through their own Back / Cancel handler, BetterMods' screens through their <c>OnBackPressed</c>). A PREFIX reads <c>ScreenManager.KeyboardKeyState</c> before vanilla sets it, so a held key's
/// repeats do not walk up several levels. Any exception logs once and turns the feature off for the session (vanilla Escape).
/// </summary>
internal static class MainMenuEscapePatch
{
    public const string Name = "main menu escape";

    private static readonly Dictionary<(Type, string), MethodInfo?> BackMethods = new();
    private static readonly Dictionary<Type, bool> BackPressedOverrides = new();
    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreen;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static bool disabled;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? keyDown = AccessTools.DeclaredMethod(typeof(ScreenManager), nameof(ScreenManager.OnKeyDown), new[] { typeof(KeyEvent) });
        FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
        FieldInfo? elements = AccessTools.Field(typeof(GuiComposer), "interactiveElements");
        MethodInfo? start = AccessTools.DeclaredMethod(typeof(ScreenManager), "StartMainMenu", Type.EmptyTypes);
        if (keyDown is null || current?.FieldType != typeof(GuiScreen) || elements?.FieldType != typeof(Dictionary<string, GuiElement>)
            || start is null)
        {
            logger.Warning("[BetterUIX] {0}: ScreenManager.OnKeyDown / CurrentScreen / StartMainMenu or GuiComposer.interactiveElements not found; Escape stays vanilla.", Name);
            return null;
        }
        currentScreen = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
        interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>(elements);
        disabled = false;

        harmony.Patch(keyDown,
            prefix: new HarmonyMethod(typeof(MainMenuEscapePatch), nameof(KeyDownPrefix)),
            postfix: new HarmonyMethod(typeof(MainMenuEscapePatch), nameof(KeyDownPostfix)));
        return new MethodBase[] { keyDown };
    }

    public static void Reset()
    {
        BackMethods.Clear();
        BackPressedOverrides.Clear();
        disabled = false;
    }

    /// <summary>Remembers whether Escape was already down (a key repeat) before vanilla marks it down.</summary>
    private static void KeyDownPrefix(KeyEvent __0, out bool __state)
    {
        __state = false;
        if (__0 is not null && __0.KeyCode == UixMainMenuEscape.EscapeKeyCode)
        {
            bool[] keys = ScreenManager.KeyboardKeyState;
            __state = keys is not null && __0.KeyCode < keys.Length && keys[__0.KeyCode];
        }
    }

    private static void KeyDownPostfix(ScreenManager __instance, KeyEvent __0, bool __state)
    {
        if (disabled || __0 is null || __0.KeyCode != UixMainMenuEscape.EscapeKeyCode || __0.Handled)
        {
            return;
        }
        try
        {
            GuiScreen? screen = currentScreen!(__instance);
            if (screen is null)
            {
                return;
            }
            Type type = screen.GetType();
            UixMainMenuEscapeTarget target = UixMainMenuEscape.Resolve(type.FullName, OverridesBackPressed(type));
            if (target.Route == UixMainMenuEscapeRoute.None)
            {
                return;
            }
            GuiElement? popup = null;
            GuiElement? text = null;
            if (screen.ElementComposer is { } composer && interactiveElements!(composer) is { } elements)
            {
                Scan(elements.Values, ref popup, ref text);
            }
            switch (UixMainMenuEscape.Decide(__0.KeyCode, __0.Handled, __state, popup is not null, text is not null, target.Route))
            {
                case UixMainMenuEscapeAction.ClosePopup:
                    popup!.OnFocusLost();
                    __0.Handled = true;
                    break;
                case UixMainMenuEscapeAction.Unfocus:
                    text!.OnFocusLost();
                    __0.Handled = true;
                    break;
                case UixMainMenuEscapeAction.Navigate:
                    __0.Handled = Navigate(__instance, screen, type, target);
                    break;
            }
        }
        catch (Exception ex)
        {
            disabled = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: Escape handling failed, Escape stays vanilla this session: {1}", Name, ex);
        }
    }

    private static bool Navigate(ScreenManager manager, GuiScreen screen, Type type, UixMainMenuEscapeTarget target)
    {
        if (target.Route == UixMainMenuEscapeRoute.Home)
        {
            // Quick return home (QuickReturnHome) or, when the menu needs it or the switch is off, the full StartMainMenu rebuild.
            return MainMenuUi.GoHome(manager);
        }
        MethodInfo? back = BackMethod(type, target.Method!);
        if (back is null)
        {
            return false;
        }
        back.Invoke(screen, null);
        return true;
    }

    /// <summary>The open dropdown and the focused text field among the composer's elements (one level into containers).</summary>
    private static void Scan(IEnumerable<GuiElement> elements, ref GuiElement? popup, ref GuiElement? text)
    {
        foreach (GuiElement element in elements)
        {
            switch (element)
            {
                case GuiElementDropDown dropDown when dropDown.listMenu?.IsOpened == true:
                    popup ??= dropDown;
                    break;
                case GuiElementEditableTextBase when element.HasFocus:
                    text ??= element;
                    break;
                case GuiElementContainer container:
                    foreach (GuiElement child in container.Elements)
                    {
                        if (child is GuiElementDropDown inner && inner.listMenu?.IsOpened == true)
                        {
                            popup ??= inner;
                        }
                        else if (child is GuiElementEditableTextBase && child.HasFocus)
                        {
                            text ??= child;
                        }
                    }
                    break;
            }
        }
    }

    /// <summary>A parameterless instance method (bool or void) of the screen type or a base, cached; null when it is missing.</summary>
    private static MethodInfo? BackMethod(Type type, string name)
    {
        if (!BackMethods.TryGetValue((type, name), out MethodInfo? method))
        {
            method = AccessTools.Method(type, name, Type.EmptyTypes);
            if (method is null || method.IsStatic)
            {
                method = null;
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1}.{2}() not found; Escape does nothing there.", Name, type.FullName, name);
            }
            BackMethods[(type, name)] = method;
        }
        return method;
    }

    /// <summary>
    /// True when a BetterMods or BetterUIX screen type overrides <c>GuiScreen.OnBackPressed</c> (cached; false for every other type).
    /// </summary>
    private static bool OverridesBackPressed(Type type)
    {
        if (!BackPressedOverrides.TryGetValue(type, out bool overrides))
        {
            overrides = UixMainMenuEscape.HasOwnBackPressedRoute(type.FullName)
                && AccessTools.Method(type, UixMainMenuEscape.BackPressedMethod, Type.EmptyTypes) is { } m
                && m.DeclaringType != typeof(GuiScreen);
            BackPressedOverrides[type] = overrides;
        }
        return overrides;
    }
}
