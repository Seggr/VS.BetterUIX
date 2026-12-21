using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;

namespace BetterUIX.Fonts;

/// <summary>
/// The per-language fonts (<see cref="UixLanguageFonts"/>), registered the first time their language is active: nothing is read
/// for a language nobody uses. Process-wide and never unregistered: the main menu and every session share one registration, and switching
/// back to a language used earlier costs nothing. Sources: the folder of BetterUIX.dll (the game loads a zipped mod's dll from its unpack
/// folder, assets included), else the session's mod folder or zip (<see cref="SetModSource"/>). They are searched once per language, found
/// or not, and again only for a new mod source. Never throws.
/// </summary>
internal static class LanguageFonts
{
    private static readonly object Gate = new();

    /// <summary>Per language code: null when the font is usable, else why not.</summary>
    private static readonly Dictionary<string, string?> Problems = new(StringComparer.Ordinal);
    private static string? modSource;

    /// <summary>
    /// Per family: what is shown for a missing character, and which characters it has (asked for the same few texts at each build of a
    /// settings page). Dropped when a font is registered or removed (<see cref="glyphsAt"/>): an unknown family draws in a fallback.
    /// </summary>
    private static readonly Dictionary<string, (byte[][] Missing, Dictionary<Rune, bool> Has)> Glyphs = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The <see cref="FontRegistrar.Changes"/> count <see cref="Glyphs"/> was filled at.</summary>
    private static int glyphsAt;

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

    /// <summary>
    /// Registers <paramref name="font"/>'s files if needed. Null when Cairo then finds the family with its script, else why not
    /// (<see cref="UixLanguageFonts.NoFiles"/>: there are none). A fault (<see cref="UixLanguageFonts.IsProblem"/>) is logged once per search.
    /// </summary>
    public static string? Problem(UixLanguageFont font, ILogger logger)
    {
        lock (Gate)
        {
            if (!Problems.TryGetValue(font.Language, out string? problem))
            {
                // Registered before Cairo is asked for the family: Cairo may keep the face an unknown name resolved to.
                problem = Load(font, logger);
                Problems[font.Language] = problem;
                if (UixLanguageFonts.IsProblem(font, problem))
                {
                    logger.Warning("[BetterUIX] The font '{0}' for language '{1}' is not usable: {2}.", font.Family, font.Language, problem);
                }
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

    /// <summary>
    /// Whether text drawn with <paramref name="family"/> shows every visible character of <paramref name="text"/>. An unknown family counts
    /// as the fallback Cairo draws it in (<c>sans-serif</c> is one on Windows). Each character is drawn once per family and remembered.
    /// </summary>
    public static bool DrawsText(string family, string text)
    {
        try
        {
            lock (Gate)
            {
                if (glyphsAt != FontRegistrar.Changes)
                {
                    glyphsAt = FontRegistrar.Changes;
                    Glyphs.Clear();
                }
                if (!Glyphs.TryGetValue(family, out (byte[][] Missing, Dictionary<Rune, bool> Has) glyphs))
                {
                    glyphs = (FontRegistrar.MissingCharacterPictures(family), new Dictionary<Rune, bool>());
                    Glyphs[family] = glyphs;
                }
                foreach (Rune character in UixGlyphCheck.VisibleCharacters(text))
                {
                    if (!glyphs.Has.TryGetValue(character, out bool has))
                    {
                        has = UixGlyphCheck.AllDrawn(new[] { FontRegistrar.CharacterPicture(family, character.ToString()) }, glyphs.Missing);
                        glyphs.Has[character] = has;
                    }
                    if (!has)
                    {
                        return false;
                    }
                }
                return true;
            }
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
            int? count = null;
            foreach (string? source in new[] { dllFolder, modSource })
            {
                if (count is null or 0 && !string.IsNullOrEmpty(source))
                {
                    count = new FontRegistrar(logger).RegisterLanguageFonts(source, BetterUixModSystem.AssetDomain, font.Language) ?? count;
                }
            }
            if (count is null or 0)
            {
                return count is null ? UixLanguageFonts.NoFiles : "no font file could be loaded";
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
