using System;
using System.IO;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX;

/// <summary>Loads the theme from <c>ModConfig/betteruix-theme.json</c>, creating it with defaults if missing.</summary>
internal static class ThemeConfig
{
    public const string FileName = "betteruix-theme.json";

    public static string FilePath => Path.Combine(GamePaths.ModConfig, FileName);

    public static UixTheme Load(ILogger logger)
    {
        string path = FilePath;
        try
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(GamePaths.ModConfig);
                File.WriteAllText(path, UixThemeJson.Serialize(UixDefaultTheme.Dark));
                logger.Notification("[BetterUIX] Wrote default theme to {0}", path);
                return UixDefaultTheme.Dark;
            }

            string json = File.ReadAllText(path);
            if (UixThemeJson.TryDeserialize(json, out UixTheme theme, out string? error))
            {
                logger.Notification("[BetterUIX] Loaded theme '{0}' from {1}", theme.Name, path);
                return theme;
            }
            // Keep the user's file untouched so they can fix it; run with defaults meanwhile.
            logger.Error("[BetterUIX] Invalid theme file {0}: {1}. Using the built-in dark theme.", path, error ?? "unknown error");
            return UixDefaultTheme.Dark;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Error("[BetterUIX] Could not read/write theme file {0}: {1}. Using the built-in dark theme.", path, ex.Message);
            return UixDefaultTheme.Dark;
        }
    }
}
