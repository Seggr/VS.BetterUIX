using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the main menu Settings screen (main menu round 2, <see cref="UixVanillaUiConfig.ReplaceMainMenuSettings"/>). OWNED BY
/// THE SETTINGS AGENT. The approved mock reuses the in-game settings window's classes, so this may stay empty; if a main-menu-only look
/// is needed, add its class-name const (<c>mmsettings.*</c>) and builder here and register it in <see cref="RegisterBuiltIns"/>
/// (<see cref="UixStyleRegistry"/> calls it once from its built-in list, also after <see cref="UixStyleRegistry.ResetToBuiltIns"/>).
/// </summary>
public static class UixMainMenuSettingsStyles
{
    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>; use <see cref="UixStyleRegistry.Register(string, System.Func{Theme.UixTheme, UixStateStyles})"/>).</summary>
    internal static void RegisterBuiltIns()
    {
    }
}
