using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Api;

/// <summary>
/// What a mod asks <see cref="BetterUixApi.ShowToast"/> to show. Text comes either raw (<see cref="Title"/>, <see cref="Body"/>) or
/// from a lang key (<see cref="TitleLangKey"/>, <see cref="BodyLangKey"/>, formatted with <see cref="Args"/> at show time); when a key
/// has no translation the raw text is used instead (the key itself when there is no raw text).
/// </summary>
public sealed class UixToastRequest
{
    /// <summary>Colour role and default icon.</summary>
    public UixFeedbackTone Tone { get; init; } = UixFeedbackTone.Info;

    /// <summary>Heading line (cut at <see cref="UixApiValidation.MaxTitleLength"/> characters).</summary>
    public string? Title { get; init; }

    /// <summary>Muted body text (cut at <see cref="UixApiValidation.MaxToastBodyLength"/> characters).</summary>
    public string? Body { get; init; }

    /// <summary>Lang key for the title (e.g. <c>mymod:toast-saved</c>); wins over <see cref="Title"/> when it resolves.</summary>
    public string? TitleLangKey { get; init; }

    /// <summary>Lang key for the body; wins over <see cref="Body"/> when it resolves.</summary>
    public string? BodyLangKey { get; init; }

    /// <summary>Format arguments for both lang keys (at most <see cref="UixApiValidation.MaxLangArgs"/>).</summary>
    public object[]? Args { get; init; }

    /// <summary>
    /// Seconds before it leaves on its own (5 by default; clamped to 1.5 .. 60). 0 keeps it until the player closes it or the mod
    /// dismisses it.
    /// </summary>
    public float LifeSeconds { get; init; } = UixToastStack.DefaultLifeSeconds;

    /// <summary>
    /// Dedup key: a toast of the same mod and group that is still on screen is replaced in place (same id, timer restarted)
    /// instead of stacking a new one. Null = always a new toast.
    /// </summary>
    public string? Group { get; init; }

    /// <summary>Icon instead of the tone icon.</summary>
    public UixIcon? Icon { get; init; }

    /// <summary>Called on the main thread when the player clicks the toast body; the toast then leaves. Exceptions are logged.</summary>
    public Action? OnClick { get; init; }
}

/// <summary>Pure text resolution of the modder API (lang key first, raw text as the fallback).</summary>
public static class UixApiText
{
    /// <summary>
    /// The text to show: with a <paramref name="langKey"/>, <paramref name="lang"/>(key, args) unless that returns the key itself
    /// (no translation) or throws (bad format arguments), in which case <paramref name="raw"/> is used when set, else the key.
    /// Without a key, <paramref name="raw"/> (null as empty).
    /// </summary>
    public static string Resolve(string? raw, string? langKey, object[]? args, Func<string, object[], string> lang)
    {
        ArgumentNullException.ThrowIfNull(lang);
        if (string.IsNullOrWhiteSpace(langKey))
        {
            return raw ?? string.Empty;
        }
        string key = langKey.Trim();
        object[] a = args is null ? Array.Empty<object>()
            : args.Length > UixApiValidation.MaxLangArgs ? args[..UixApiValidation.MaxLangArgs] : args;
        string? resolved;
        try
        {
            resolved = lang(key, a);
        }
        catch (FormatException)
        {
            resolved = null;
        }
        if (!string.IsNullOrEmpty(resolved) && !string.Equals(resolved, key, StringComparison.Ordinal))
        {
            return resolved;
        }
        return string.IsNullOrEmpty(raw) ? key : raw;
    }
}
