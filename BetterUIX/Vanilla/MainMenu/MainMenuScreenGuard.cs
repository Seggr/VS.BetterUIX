using System;
using System.Collections.Generic;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Crash containment for BetterUIX's main-menu screens (crash fix round 2). Vanilla's <c>ScreenManager</c> calls a screen's
/// <c>RenderToDefaultFramebuffer</c> / <c>OnMouse*</c> / <c>OnKey*</c> / <c>OnBackPressed</c> straight from the game loop, so an exception
/// there is fatal. The screens catch it, <see cref="Report"/> it (logged ONCE per feature for the activation, with the full exception),
/// switch their feature off and show vanilla's screen; <see cref="GoHomeSafely"/> is the last resort when even that fails.
/// </summary>
internal static class MainMenuScreenGuard
{
    private static readonly HashSet<string> Logged = new(StringComparer.Ordinal);

    /// <summary>Logs the first failure of <paramref name="feature"/> (later ones are dropped). Never throws.</summary>
    public static void Report(string feature, string where, Exception ex)
    {
        try
        {
            if (Logged.Add(feature))
            {
                MainMenuHost.Logger.Error("[BetterUIX] {0}: {1} failed; switched off for this session, vanilla's screen is used instead: {2}",
                    feature, where, ex);
            }
        }
        catch (Exception)
        {
            // Logging must never be the thing that crashes the menu.
        }
    }

    /// <summary>
    /// Goes to the home screen through a full menu rebuild (<see cref="MainMenuUi.RebuildMenu"/>, never the quick switch: the failed
    /// screen is cached and must be dropped so the sidebar opens vanilla's screen next); logs and swallows a failure (the player can
    /// still use the sidebar).
    /// </summary>
    public static void GoHomeSafely(ScreenManager? manager)
    {
        try
        {
            MainMenuUi.RebuildMenu(manager);
        }
        catch (Exception ex)
        {
            Report("main menu home", "going home after a failure", ex);
        }
    }

    /// <summary>Forgets what was logged (main-menu patches re-applied).</summary>
    public static void Reset() => Logged.Clear();
}
