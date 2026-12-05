using System;
using System.IO;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX;

/// <summary>
/// Loads the theme from <c>ModConfig/betteruix-theme.json</c>: <c>"preset"</c> picks a built-in theme
/// (<see cref="UixThemePresets"/>, <see cref="DefaultPreset"/> when absent) and any tokens in the file override it.
/// A missing file is created with just the preset; an untouched file written by a pre-preset version (a full dump
/// of the old dark defaults) is replaced the same way, so it does not pin every token to the old look.
/// <see cref="SavePreset"/> writes a preset chosen in game (settings window, <c>.uixtheme</c>) back into the same file.
/// </summary>
internal static class ThemeConfig
{
    public const string FileName = "betteruix-theme.json";

    /// <summary>The mod's look when the config names no preset.</summary>
    public const string DefaultPreset = UixThemePresets.AshBloodId;

    public static string FilePath => Path.Combine(GamePaths.ModConfig, FileName);

    /// <summary>Reads (or creates) the config file. Returns the selection and the file text (the token overrides).</summary>
    public static (UixThemeSelection Selection, string Json) Load(ILogger logger)
    {
        string path = FilePath;
        string json;
        try
        {
            if (!File.Exists(path))
            {
                json = WriteNewFile(path);
                logger.Notification("[BetterUIX] Wrote theme config with preset '{0}' to {1}", DefaultPreset, path);
            }
            else
            {
                json = File.ReadAllText(path);
                if (UixThemeConfigJson.IsUntouchedLegacyDefault(json))
                {
                    json = WriteNewFile(path);
                    logger.Notification("[BetterUIX] Replaced the unedited pre-preset theme file {0} with preset '{1}' "
                        + "(set \"preset\": \"{2}\" for the previous look).", path, DefaultPreset, UixThemePresets.DefaultId);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Error("[BetterUIX] Could not read/write theme file {0}: {1}. Using the built-in '{2}' preset.", path, ex.Message, DefaultPreset);
            return (Fallback(), string.Empty);
        }
        catch (Exception ex)
        {
            // Defence in depth: a bad config must never crash the mod. The file is left as is so the user can fix it.
            logger.Error("[BetterUIX] Could not load theme file {0}: {1}. Using the built-in '{2}' preset.", path, ex.Message, DefaultPreset);
            return (Fallback(), string.Empty);
        }

        UixThemeSelection? selection;
        try
        {
            selection = Select(logger, json, presetOverride: null, path);
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] Invalid theme file {0}: {1}. Using the built-in '{2}' preset.", path, ex.Message, DefaultPreset);
            selection = null;
        }
        if (selection is null)
        {
            // Keep the user's file untouched so they can fix it; run with the preset meanwhile.
            return (Fallback(), string.Empty);
        }
        return (selection, json);
    }

    /// <summary>
    /// Applies <paramref name="json"/>'s token overrides on the file's preset, or on <paramref name="presetOverride"/>
    /// when given. Logs the outcome; returns null (after logging the error) when the overrides are invalid.
    /// </summary>
    public static UixThemeSelection? Select(ILogger logger, string json, string? presetOverride, string source)
    {
        if (!UixThemeConfigJson.TryParse(json, DefaultPreset, out UixThemeSelection selection, out string? error, presetOverride))
        {
            logger.Error("[BetterUIX] Invalid theme file {0}: {1}. Using the built-in '{2}' preset.", source, error ?? "unknown error", DefaultPreset);
            return null;
        }
        if (selection.Warning is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1}", source, selection.Warning);
        }
        logger.Notification("[BetterUIX] Loaded theme preset '{0}' ({1}), theme name '{2}', from {3}",
            selection.Preset.Id, selection.Preset.Label, selection.Theme.Name, source);
        return selection;
    }

    /// <summary>
    /// Persists <paramref name="presetId"/> as the file's <c>"preset"</c> (<see cref="UixThemeConfigJson.WithPreset"/>:
    /// only that value changes, comments and token overrides are kept; a missing file is created). Returns false (logged)
    /// when the file could not be edited safely or written; the running session keeps the chosen preset either way.
    /// </summary>
    public static bool SavePreset(ILogger logger, string presetId)
    {
        string path = FilePath;
        try
        {
            string? current = File.Exists(path) ? File.ReadAllText(path) : null;
            string? updated = UixThemeConfigJson.WithPreset(current, presetId);
            if (updated is null)
            {
                logger.Warning("[BetterUIX] Theme file {0} could not be edited safely; preset '{1}' applies to this session only "
                    + "(set \"preset\": \"{1}\" in the file to keep it).", path, presetId);
                return false;
            }
            if (updated != current)
            {
                Directory.CreateDirectory(GamePaths.ModConfig);
                File.WriteAllText(path, updated);
                logger.Notification("[BetterUIX] Saved theme preset '{0}' to {1}", presetId, path);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.Error("[BetterUIX] Could not save theme preset '{0}' to {1}: {2}", presetId, path, ex.Message);
            return false;
        }
    }

    private static UixThemeSelection Fallback()
    {
        UixThemePreset preset = UixThemePresets.Get(DefaultPreset);
        return new UixThemeSelection(preset, preset.Theme);
    }

    private static string WriteNewFile(string path)
    {
        string json = UixThemeConfigJson.NewFileText(DefaultPreset);
        Directory.CreateDirectory(GamePaths.ModConfig);
        File.WriteAllText(path, json);
        return json;
    }
}
