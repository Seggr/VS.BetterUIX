using System;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Lang lookups with an English fallback that return the translation UNFORMATTED. A fallback helper must not go through
/// <c>Lang.Get(key)</c> without arguments: for a template with placeholders (<c>"No settings match \"{0}\"."</c>) the game's
/// translation service runs <c>string.Format</c> with an empty argument list, which throws inside it and logs an error plus a
/// "Translation string format exception" warning on every call (it then returns the raw template). Callers fetch the template
/// here and format it themselves with the real arguments (<c>string.Format</c> / <c>Replace</c>); a template without
/// placeholders is the final text as it is.
/// </summary>
public static class UixLang
{
    private const string EnglishLanguage = "en";

    private static readonly UixLangSources Live = new(GameText, OwnText, GameEnglishText, key => files?.Get(EnglishLanguage, key));
    private static volatile UixLangFiles? files;

    /// <summary>The language of the loaded texts (<c>Lang.CurrentLocale</c>); null before the game has loaded any.</summary>
    public static string? Language => Lang.CurrentLocale;

    /// <summary>
    /// The library's own lang files, asked for the keys of their domain that the game does not have (null: none). The game reads a mod's lang
    /// files with the first world only, so on the main menu before it none of our keys exist there. They stay a table of our own: nothing is
    /// added to the game's translation service, and as soon as the game has a key its text (also another mod's override) wins.
    /// </summary>
    public static UixLangFiles? Files
    {
        get => files;
        set => files = value;
    }

    /// <summary>
    /// The unformatted translation of <paramref name="key"/> (with its domain, e.g. <c>betteruix:settings-noresults</c>): the game's, else
    /// our own file's (<see cref="Files"/>), else for one of our keys the English text of the game or of our file, else
    /// <paramref name="fallback"/>. Never throws.
    /// </summary>
    public static string Template(string key, string fallback) => Find(key, null, fallback, Live);

    /// <summary>
    /// A label of our own that the game has under <paramref name="gameKey"/> too: our text when the loaded language has
    /// <paramref name="key"/> (in the game or in our own file), else the game's translation when the loaded language has one, else the English
    /// text (<see cref="Template(string, string)"/>); in English never the game's. Unformatted; never throws. <c>Lang.HasTranslation</c> looks
    /// in the loaded language only; <c>Lang.Get</c> and <c>Lang.GetUnformatted</c> also find our English file, so they cannot tell.
    /// </summary>
    public static string OwnOrGame(string key, string gameKey, string fallback)
        => Find(key, IsEnglish(Lang.CurrentLocale) ? null : gameKey, fallback, Live);

    /// <summary>
    /// <see cref="OwnOrGame(string, string, string)"/> over the game's lookup only; <paramref name="hasTranslation"/> must answer for
    /// <paramref name="language"/> only. Pure.
    /// </summary>
    public static string OwnOrGame(string key, string gameKey, string fallback, string? language, Func<string, bool> hasTranslation,
        Func<string, string?> getUnformatted)
    {
        ArgumentNullException.ThrowIfNull(hasTranslation);
        ArgumentNullException.ThrowIfNull(getUnformatted);
        return Find(key, IsEnglish(language) ? null : gameKey, fallback, new UixLangSources(k => hasTranslation(k) ? getUnformatted(k) : null));
    }

    /// <summary>
    /// The lookup order over given sources: <paramref name="key"/> in the loaded language (game, own file), then <paramref name="gameKey"/> in
    /// it when not null, then <paramref name="key"/> in English (game, own file), then <paramref name="fallback"/>. A source that throws has
    /// no text. Pure.
    /// </summary>
    public static string Find(string key, string? gameKey, string fallback, UixLangSources sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        if (string.IsNullOrEmpty(key))
        {
            return fallback;
        }
        return Ask(sources.Game, key) ?? Ask(sources.Own, key)
            ?? (string.IsNullOrEmpty(gameKey) ? null : Ask(sources.Game, gameKey))
            ?? Ask(sources.GameEnglish, key) ?? Ask(sources.OwnEnglish, key) ?? fallback;
    }

    private static string? Ask(Func<string, string?>? source, string key)
    {
        try
        {
            return source?.Invoke(key);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool IsEnglish(string? language)
        => string.IsNullOrWhiteSpace(language) || string.Equals(language.Trim(), EnglishLanguage, StringComparison.OrdinalIgnoreCase);

    private static string? GameText(string key)
        => Lang.HasTranslation(key, findWildcarded: false, logErrors: false) ? Lang.GetUnformatted(key) : null;

    private static string? OwnText(string key) => files?.Get(Lang.CurrentLocale, key);

    /// <summary>The game's English text of one of our keys (another mod may override it); null for the game's own keys.</summary>
    private static string? GameEnglishText(string key)
        => files?.Owns(key) == true && Lang.AvailableLanguages.TryGetValue(EnglishLanguage, out ITranslationService? english)
            && english.HasTranslation(key, findWildcarded: false, logErrors: false)
            ? english.GetUnformatted(key)
            : null;

    /// <summary>
    /// A template over a given lookup: <paramref name="getUnformatted"/>(<paramref name="key"/>) when
    /// <paramref name="hasTranslation"/> says the key exists, else <paramref name="fallback"/>; also the fallback when the lookup
    /// throws or returns null. Pure (no game state of its own).
    /// </summary>
    public static string Template(string key, string fallback, Func<string, bool> hasTranslation, Func<string, string?> getUnformatted)
    {
        ArgumentNullException.ThrowIfNull(hasTranslation);
        ArgumentNullException.ThrowIfNull(getUnformatted);
        if (string.IsNullOrEmpty(key))
        {
            return fallback;
        }
        try
        {
            return hasTranslation(key) ? getUnformatted(key) ?? fallback : fallback;
        }
        catch (Exception)
        {
            return fallback;
        }
    }
}

/// <summary>
/// Where <see cref="UixLang.Find"/> looks for an unformatted text; each returns null for a key it does not have. <paramref name="Game"/> and
/// <paramref name="Own"/> answer for the loaded language only.
/// </summary>
/// <param name="Game">The game's translations.</param>
/// <param name="Own">Our own lang file (<see cref="UixLangFiles"/>).</param>
/// <param name="GameEnglish">The game's English translations of our keys.</param>
/// <param name="OwnEnglish">Our own English file.</param>
public sealed record UixLangSources(Func<string, string?> Game, Func<string, string?>? Own = null, Func<string, string?>? GameEnglish = null,
    Func<string, string?>? OwnEnglish = null);
