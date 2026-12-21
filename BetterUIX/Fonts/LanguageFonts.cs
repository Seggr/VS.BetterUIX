using System;
using System.Collections.Generic;
using System.IO;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;

namespace BetterUIX.Fonts;

/// <summary>
/// The shipped per-language fonts (<see cref="UixLanguageFonts"/>), registered the first time their language is active: nothing is read
/// for a language nobody uses. Process-wide and never unregistered: the main menu and every session share one registration, and switching
/// back to a language used earlier costs nothing. Sources: the folder of BetterUIX.dll (the game loads a zipped mod's dll from its unpack
/// folder, assets included), else the session's mod folder or zip (<see cref="SetModSource"/>). Never throws.
/// </summary>
internal static class LanguageFonts
{
    private static readonly object Gate = new();

    /// <summary>Per language code: null when the font is usable, else why not.</summary>
    private static readonly Dictionary<string, string?> Problems = new(StringComparer.Ordinal);
    private static string? modSource;

    /// <summary>The session's mod folder or zip. A new one gives languages whose font could not be loaded before another try.</summary>
    public static void SetModSource(string? path)
    {
        lock (Gate)
        {
            if (string.IsNullOrEmpty(path) || path == modSource)
            {
                return;
            }
            modSource = path;
            foreach (UixLanguageFont font in UixLanguageFonts.All)
            {
                if (Problems.TryGetValue(font.Language, out string? problem) && problem is not null)
                {
                    Problems.Remove(font.Language);
                }
            }
        }
    }

    /// <summary>Registers <paramref name="font"/>'s files if needed. Null when Cairo then finds the family with its script, else why not.</summary>
    public static string? Problem(UixLanguageFont font, ILogger logger)
    {
        lock (Gate)
        {
            if (!Problems.TryGetValue(font.Language, out string? problem))
            {
                // Registered before Cairo is asked for the family: Cairo may keep the face an unknown name resolved to.
                problem = Load(font, logger);
                Problems[font.Language] = problem;
            }
            return problem;
        }
    }

    /// <summary>Whether Cairo resolves <paramref name="family"/> (<see cref="FontRegistrar.CairoResolvesFamily"/>).</summary>
    public static bool Resolves(string family)
    {
        try
        {
            return FontRegistrar.CairoResolvesFamily(family);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Whether Cairo resolves <paramref name="family"/> and it has every character of <paramref name="sample"/>.</summary>
    public static bool Draws(string family, string sample)
    {
        try
        {
            return FontRegistrar.CairoResolvesFamily(family) && FontRegistrar.CairoDrawsCharacters(family, sample);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string? Load(UixLanguageFont font, ILogger logger)
    {
        try
        {
            string location = typeof(LanguageFonts).Assembly.Location;
            string? dllFolder = string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
            int count = 0;
            foreach (string? source in new[] { dllFolder, modSource })
            {
                if (count == 0 && !string.IsNullOrEmpty(source))
                {
                    count = new FontRegistrar(logger).RegisterLanguageFonts(source, BetterUixModSystem.AssetDomain, font.Language);
                }
            }
            if (count == 0)
            {
                return "no font file could be loaded";
            }
            if (!Resolves(font.Family))
            {
                return "Cairo does not find the family";
            }
            return Draws(font.Family, font.Sample) ? null : "it does not have the language's characters";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }
}
