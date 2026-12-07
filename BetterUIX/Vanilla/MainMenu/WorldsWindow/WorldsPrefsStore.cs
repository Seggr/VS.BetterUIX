using System;
using System.IO;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// <c>ModConfig/betteruix-worlds.json</c> (<see cref="UixWorldsPrefs"/>): the Worlds window's remembered mode and sorts. Read once per
/// activation, written on every change. File errors are logged once and the window keeps working with the in-memory values.
/// </summary>
internal static class WorldsPrefsStore
{
    private static UixWorldsPrefs? prefs;
    private static bool loggedFailure;

    public static string FilePath => Path.Combine(GamePaths.ModConfig, UixWorldsPrefs.FileName);

    public static UixWorldsPrefs Current
    {
        get
        {
            if (prefs is null)
            {
                try
                {
                    prefs = File.Exists(FilePath) ? UixWorldsPrefs.Parse(File.ReadAllText(FilePath)) : UixWorldsPrefs.Default;
                }
                catch (Exception ex)
                {
                    LogOnce("reading", ex);
                    prefs = UixWorldsPrefs.Default;
                }
            }
            return prefs;
        }
    }

    public static void Update(UixWorldsPrefs value)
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
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1} {2} failed: {3}", MainMenuWorldsFeature.Name, what, UixWorldsPrefs.FileName, ex.Message);
        }
    }
}
