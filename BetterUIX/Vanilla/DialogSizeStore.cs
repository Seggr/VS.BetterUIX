using System;
using System.IO;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Persists the sizes of resizable BetterUIX windows in <c>ModConfig/betteruix-dialogsizes.json</c>, keyed by the composer
/// key vanilla uses for the saved dialog position (so a size is remembered per container / creature, like vanilla's
/// positions). Loaded on first use; written whenever a size changes (end of a resize drag). File errors are logged once
/// and never break a dialog (the size then lasts for the session only). Format and limits: <see cref="UixDialogSizeMemory"/>.
/// </summary>
internal static class DialogSizeStore
{
    public const string FileName = "betteruix-dialogsizes.json";

    private static UixDialogSizeMemory? memory;
    private static bool loggedFailure;

    public static string FilePath => Path.Combine(GamePaths.ModConfig, FileName);

    /// <summary>The remembered size for a composer key, if any.</summary>
    public static bool TryGet(string? key, out UixGridSize size) => Memory.TryGet(key, out size);

    /// <summary>Remembers a size and writes the file when it changed.</summary>
    public static void Set(string? key, UixGridSize size)
    {
        if (!Memory.Set(key, size))
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(GamePaths.ModConfig);
            File.WriteAllText(FilePath, Memory.Serialize());
        }
        catch (Exception ex)
        {
            LogOnce("[BetterUIX] Could not write {0}: {1}", ex);
        }
    }

    private static UixDialogSizeMemory Memory
    {
        get
        {
            if (memory is not null)
            {
                return memory;
            }
            try
            {
                memory = File.Exists(FilePath) ? UixDialogSizeMemory.Parse(File.ReadAllText(FilePath)) : new UixDialogSizeMemory();
            }
            catch (Exception ex)
            {
                LogOnce("[BetterUIX] Could not read {0}: {1}", ex);
                memory = new UixDialogSizeMemory();
            }
            return memory;
        }
    }

    private static void LogOnce(string format, Exception ex)
    {
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Warning(format, FilePath, ex.Message);
    }

    /// <summary>Forgets the loaded sizes (re-read on next use) and the log flag (host disposal).</summary>
    public static void Reset()
    {
        memory = null;
        loggedFailure = false;
    }
}
