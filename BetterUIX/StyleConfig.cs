using System;
using System.Collections.Generic;
using System.IO;
using BetterUIX.Controls.Core;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX;

/// <summary>
/// Loads data-defined style classes from <c>ModConfig/betteruix-styles/*.json</c> (one <see cref="UixVisualJson"/>
/// document per file, as written by the playground's style exporter) into <see cref="UixStyleRegistry"/>. Files load in
/// ordinal file-name order; a file can restyle a built-in class by using its name. Missing directory: created empty.
/// A bad file is logged and skipped; nothing here ever throws.
/// </summary>
internal static class StyleConfig
{
    public const string DirectoryName = "betteruix-styles";

    public static string DirectoryPath => Path.Combine(GamePaths.ModConfig, DirectoryName);

    public static void Load(ILogger logger)
    {
        string dir = DirectoryPath;
        try
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                logger.Notification("[BetterUIX] Created the style folder {0} (drop exported *.json styles there).", dir);
                return;
            }

            string[] files = Directory.GetFiles(dir, "*.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            var sources = new List<UixStyleSource>(files.Length);
            foreach (string file in files)
            {
                try
                {
                    sources.Add(new UixStyleSource(file, File.ReadAllText(file)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    logger.Error("[BetterUIX] Could not read style file {0}: {1}. Skipped.", file, ex.Message);
                }
            }
            if (sources.Count == 0)
            {
                return;
            }

            UixStyleLoadResult result = UixStyleLoader.RegisterAll(sources);
            foreach (UixLoadedStyle style in result.Loaded)
            {
                logger.Notification("[BetterUIX] Loaded style class '{0}' from {1}{2}", style.Name, style.Source,
                    style.Replaced ? " (replaces the existing class)" : string.Empty);
            }
            foreach (UixStyleLoadError error in result.Errors)
            {
                logger.Error("[BetterUIX] Invalid style file {0}: {1}. Skipped.", error.Source, error.Message);
            }
        }
        catch (Exception ex)
        {
            // Defence in depth: a bad style folder must never crash the mod.
            logger.Error("[BetterUIX] Could not load styles from {0}: {1}", dir, ex.Message);
        }
    }
}
