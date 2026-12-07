using System;
using System.IO;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// <c>ModConfig/betteruix-mainmenu.json</c> (<see cref="UixMainMenuPrefs"/>): the main menu's remembered state (the hash of the
/// greeting text the player closed). <c>GamePaths.ModConfig</c> works on the main menu (the vanilla UI config and the Worlds
/// prefs use it there too). Read once per activation, written on every change; file errors are logged once and the menu keeps
/// working with the in-memory values.
/// </summary>
internal static class MainMenuPrefsStore
{
    private static UixMainMenuPrefs? prefs;
    private static bool loggedFailure;

    public static string FilePath => Path.Combine(GamePaths.ModConfig, UixMainMenuPrefs.FileName);

    public static UixMainMenuPrefs Current
    {
        get
        {
            if (prefs is null)
            {
                try
                {
                    prefs = File.Exists(FilePath) ? UixMainMenuPrefs.Parse(File.ReadAllText(FilePath)) : UixMainMenuPrefs.Default;
                }
                catch (Exception ex)
                {
                    LogOnce("reading", ex);
                    prefs = UixMainMenuPrefs.Default;
                }
            }
            return prefs;
        }
    }

    public static void Update(UixMainMenuPrefs value)
    {
        if (value == Current)
        {
            return;
        }
        prefs = value;
        try
        {
            Directory.CreateDirectory(GamePaths.ModConfig);
            File.WriteAllText(FilePath, value.Serialize());
        }
        catch (Exception ex)
        {
            LogOnce("writing", ex);
        }
    }

    /// <summary>Forgets the cached values (the next read loads the file again).</summary>
    public static void Reset()
    {
        prefs = null;
        loggedFailure = false;
    }

    private static void LogOnce(string what, Exception ex)
    {
        if (!loggedFailure)
        {
            loggedFailure = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1} {2} failed: {3}", MainMenuHomePatch.Name, what, UixMainMenuPrefs.FileName, ex.Message);
        }
    }
}
