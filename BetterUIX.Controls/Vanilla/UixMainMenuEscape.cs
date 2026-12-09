using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Where Escape takes a main-menu screen.</summary>
public enum UixMainMenuEscapeRoute
{
    /// <summary>Escape is left alone (home, confirmations, connecting / loading screens, unknown screens).</summary>
    None,

    /// <summary>Back to the home screen, like a click on the logo (<c>ScreenManager.StartMainMenu</c>).</summary>
    Home,

    /// <summary>One level back: the screen's own Back / Cancel handler (<see cref="UixMainMenuEscapeTarget.Method"/>).</summary>
    Back,
}

/// <summary>What one Escape key press does on the main menu.</summary>
public enum UixMainMenuEscapeAction
{
    /// <summary>Nothing: vanilla keeps the key (not Escape, already handled, a key repeat, or no route).</summary>
    None,

    /// <summary>Close the open dropdown list first; the next Escape navigates.</summary>
    ClosePopup,

    /// <summary>Take the focus off the focused text field first; the next Escape navigates.</summary>
    Unfocus,

    /// <summary>Follow the screen's <see cref="UixMainMenuEscapeRoute"/>.</summary>
    Navigate,
}

/// <summary>The Escape route of one screen type and, for <see cref="UixMainMenuEscapeRoute.Back"/>, the parameterless bool method to call.</summary>
public readonly record struct UixMainMenuEscapeTarget(UixMainMenuEscapeRoute Route, string? Method)
{
    public static readonly UixMainMenuEscapeTarget None = new(UixMainMenuEscapeRoute.None, null);
    public static readonly UixMainMenuEscapeTarget Home = new(UixMainMenuEscapeRoute.Home, null);

    public static UixMainMenuEscapeTarget Back(string method) => new(UixMainMenuEscapeRoute.Back, method);
}

/// <summary>
/// Escape on the main menu (FEAT-0057, main-menu gate): vanilla 1.22 never acts on Escape there (its <c>OnBackPressed</c> hook is
/// only reached through a text-input code that Escape never produces). The mod's <c>ScreenManager.OnKeyDown</c> postfix asks
/// <see cref="Decide"/> what to do with an Escape that vanilla left unhandled, and <see cref="Resolve"/> where the current screen goes:
/// <list type="bullet">
/// <item>The sidebar screens (Worlds = Singleplayer / Multiplayer, Settings, Mods, Credits, and the Vintagehosting server dashboard)
/// go home. The dashboard composes all of its sub-states (loading, region / version select, server settings, status, expired, log)
/// on the one <c>GuiScreenServerDashboard</c>, so Escape goes home from any of them (like its close X); the screens it opens
/// (world customize, confirmations) keep their own routes.</item>
/// <item>Their sub-screens go back ONE level through their own Back / Cancel button handler (new world, world customize, world
/// modify, add / edit server, public servers and a public server's page, online mods), so vanilla's and other mods' behaviour on that
/// path is kept (e.g. world customize's Back discards the changes, like its button).</item>
/// <item>BetterMods' own screens (namespace <c>BetterMods.</c>) that override <c>OnBackPressed</c> use it: BetterMods documents it as
/// its Escape handler (its browser goes detail to list to Mods, its confirmations answer Cancel).</item>
/// <item>BetterUIX's own main-menu screens (namespace <c>BetterUIX.</c>, main menu round 2: Worlds, Settings, Mods) that override
/// <c>OnBackPressed</c> use it the same way: the screen decides (close an in-window modal first, else go home).</item>
/// <item>Everything else (home, vanilla confirmations and messages, login, connecting / loading, disconnected, downloads,
/// a running game) is left alone.</item>
/// </list>
/// Pure: the screen is identified by its full type name, so this is testable without the game.
/// </summary>
public static class UixMainMenuEscape
{
    /// <summary>The Escape key code (<see cref="GlKeys.Escape"/>).</summary>
    public const int EscapeKeyCode = (int)GlKeys.Escape;

    /// <summary>The namespace prefix of BetterMods' own screens.</summary>
    public const string BetterModsNamespacePrefix = "BetterMods.";

    /// <summary>The namespace prefix of BetterUIX's own main-menu screens.</summary>
    public const string BetterUixNamespacePrefix = "BetterUIX.";

    /// <summary>The method BetterMods' screens implement for Escape (vanilla <c>GuiScreen.OnBackPressed</c>).</summary>
    public const string BackPressedMethod = "OnBackPressed";

    /// <summary>Vanilla 1.22 screens with an Escape route, by full type name.</summary>
    public static IReadOnlyDictionary<string, UixMainMenuEscapeTarget> VanillaRoutes { get; } =
        new Dictionary<string, UixMainMenuEscapeTarget>(StringComparer.Ordinal)
        {
            // Sidebar screens: home.
            ["Vintagestory.Client.GuiScreenSingleplayer"] = UixMainMenuEscapeTarget.Home,
            ["Vintagestory.Client.GuiScreenMultiplayer"] = UixMainMenuEscapeTarget.Home,
            ["Vintagestory.Client.NoObf.GuiScreenSettings"] = UixMainMenuEscapeTarget.Home,
            ["Vintagestory.Client.GuiScreenMods"] = UixMainMenuEscapeTarget.Home,
            ["Vintagestory.Client.GuiScreenCredits"] = UixMainMenuEscapeTarget.Home,
            // The Vintagehosting server dashboard ("Game server"): home from every sub-state (one screen type).
            ["Vintagestory.Client.GuiScreenServerDashboard"] = UixMainMenuEscapeTarget.Home,

            // Sub-screens: one level back through their own button handler.
            ["Vintagestory.Client.GuiScreenSingleplayerNewWorld"] = UixMainMenuEscapeTarget.Back("OnBack"),
            ["Vintagestory.Client.GuiScreenWorldCustomize"] = UixMainMenuEscapeTarget.Back("OnBack"),
            ["Vintagestory.Client.GuiScreenSingleplayerModify"] = UixMainMenuEscapeTarget.Back("OnCancel"),
            ["Vintagestory.Client.GuiScreenMultiplayerNewServer"] = UixMainMenuEscapeTarget.Back("OnBack"),
            ["Vintagestory.Client.GuiScreenMultiplayerModify"] = UixMainMenuEscapeTarget.Back("OnCancel"),
            ["Vintagestory.Client.NoObf.GuiScreenPublicServers"] = UixMainMenuEscapeTarget.Back("OnBack"),
            ["Vintagestory.Client.NoObf.GuiScreenPublicServerView"] = UixMainMenuEscapeTarget.Back("OnBack"),
            ["Vintagestory.Client.GuiScreenOnlineMods"] = UixMainMenuEscapeTarget.Back("OnBack"),
            // The message screen's only way out is its Back (the caller's continuation, e.g. back to Modify World).
            ["Vintagestory.Client.GuiScreenMessage"] = UixMainMenuEscapeTarget.Back("OnBack"),
        };

    /// <summary>
    /// The Escape route of a screen: the vanilla table first; else a BetterMods or BetterUIX screen that declares its own
    /// <c>OnBackPressed</c> goes <see cref="UixMainMenuEscapeRoute.Back"/> through it; else none.
    /// </summary>
    /// <param name="typeFullName">The screen's full type name (null gives none).</param>
    /// <param name="overridesBackPressed">True when the screen type (or a base other than GuiScreen) overrides <c>OnBackPressed</c>.</param>
    public static UixMainMenuEscapeTarget Resolve(string? typeFullName, bool overridesBackPressed)
    {
        if (string.IsNullOrEmpty(typeFullName))
        {
            return UixMainMenuEscapeTarget.None;
        }
        if (VanillaRoutes.TryGetValue(typeFullName, out UixMainMenuEscapeTarget target))
        {
            return target;
        }
        return overridesBackPressed && HasOwnBackPressedRoute(typeFullName)
            ? UixMainMenuEscapeTarget.Back(BackPressedMethod)
            : UixMainMenuEscapeTarget.None;
    }

    /// <summary>
    /// Vanilla bug fix (the "2" key): <c>ScreenManager.OnKeyPress</c> calls <c>CurrentScreen.OnBackPressed()</c> when the key code is
    /// <see cref="EscapeKeyCode"/> (50), but key PRESS events come from GLFW text input with the Unicode code point as key code, so
    /// 50 is the character '2' (Escape never produces a text-input event). True when that "back" call must be skipped: every
    /// text-input code 50. The character itself is still delivered to the screen.
    /// </summary>
    public static bool IsMisroutedBackPress(int keyPressCode) => keyPressCode == EscapeKeyCode;

    /// <summary>True for a screen type whose own <c>OnBackPressed</c> is trusted as its Escape handler (BetterMods' and BetterUIX's).</summary>
    public static bool HasOwnBackPressedRoute(string? typeFullName)
        => typeFullName is not null
            && (typeFullName.StartsWith(BetterModsNamespacePrefix, StringComparison.Ordinal)
                || typeFullName.StartsWith(BetterUixNamespacePrefix, StringComparison.Ordinal));

    /// <summary>
    /// What an Escape key press does once vanilla had it: nothing unless it is Escape, unhandled, not a key repeat and the screen has a
    /// route; then an open dropdown is closed first, else a focused text field loses the focus first, else the screen navigates.
    /// </summary>
    public static UixMainMenuEscapeAction Decide(int keyCode, bool handled, bool repeat, bool popupOpen, bool textFocused,
        UixMainMenuEscapeRoute route)
    {
        if (keyCode != EscapeKeyCode || handled || repeat || route == UixMainMenuEscapeRoute.None)
        {
            return UixMainMenuEscapeAction.None;
        }
        if (popupOpen)
        {
            return UixMainMenuEscapeAction.ClosePopup;
        }
        return textFocused ? UixMainMenuEscapeAction.Unfocus : UixMainMenuEscapeAction.Navigate;
    }
}
