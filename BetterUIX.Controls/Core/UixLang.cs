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
    /// <summary>
    /// The unformatted translation of <paramref name="key"/> (with its domain, e.g. <c>betteruix:settings-noresults</c>), or
    /// <paramref name="fallback"/> when the key has none or the game's translation service is not available. Never throws.
    /// </summary>
    public static string Template(string key, string fallback)
        => Template(key, fallback, k => Lang.HasTranslation(k, findWildcarded: false, logErrors: false), Lang.GetUnformatted);

    /// <summary>
    /// A label of our own that the game has under <paramref name="gameKey"/> too: our text when the loaded language itself has
    /// <paramref name="key"/> (a translated lang file always wins), else <paramref name="fallback"/> in English, else the game's translation
    /// when the loaded language has one, else <paramref name="fallback"/>. Unformatted; never throws. <c>Lang.HasTranslation</c> looks in the
    /// loaded language only; <c>Lang.Get</c> and <c>Lang.GetUnformatted</c> also find our English file, so they cannot tell.
    /// </summary>
    public static string OwnOrGame(string key, string gameKey, string fallback)
        => OwnOrGame(key, gameKey, fallback, Lang.CurrentLocale, k => Lang.HasTranslation(k, findWildcarded: false, logErrors: false), Lang.GetUnformatted);

    /// <summary>
    /// <see cref="OwnOrGame(string, string, string)"/> over a given lookup; <paramref name="hasTranslation"/> must answer for
    /// <paramref name="language"/> only. Pure.
    /// </summary>
    public static string OwnOrGame(string key, string gameKey, string fallback, string? language, Func<string, bool> hasTranslation,
        Func<string, string?> getUnformatted)
    {
        bool english = string.IsNullOrWhiteSpace(language) || string.Equals(language.Trim(), "en", StringComparison.OrdinalIgnoreCase);
        return Template(key, english ? fallback : Template(gameKey, fallback, hasTranslation, getUnformatted), hasTranslation, getUnformatted);
    }

    /// <summary>
    /// <see cref="Template(string, string)"/> over a given lookup: <paramref name="getUnformatted"/>(<paramref name="key"/>) when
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
