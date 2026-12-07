using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Api;

/// <summary>
/// Pure input rules of the modder API (no game needed): mod id and style class name rules, text caps, life time clamping,
/// event name rules and the lenient name parsing (tones, icons, button variants) the event bus uses.
/// </summary>
public static class UixApiValidation
{
    /// <summary>Longest accepted mod id.</summary>
    public const int MaxModIdLength = 64;

    /// <summary>Toast and modal titles are cut (with an ellipsis) beyond this many characters.</summary>
    public const int MaxTitleLength = 120;

    /// <summary>Toast bodies are cut beyond this many characters.</summary>
    public const int MaxToastBodyLength = 500;

    /// <summary>Modal bodies are cut beyond this many characters.</summary>
    public const int MaxModalBodyLength = 4000;

    /// <summary>Toast group names are cut beyond this many characters.</summary>
    public const int MaxGroupLength = 64;

    /// <summary>Longest accepted event name (click / action / close events).</summary>
    public const int MaxEventNameLength = 128;

    /// <summary>Modal action texts are cut beyond this many characters.</summary>
    public const int MaxActionTextLength = 48;

    /// <summary>Modal actions beyond this count are dropped.</summary>
    public const int MaxModalActions = 4;

    /// <summary>Lang format arguments beyond this count are dropped.</summary>
    public const int MaxLangArgs = 16;

    /// <summary>Shortest toast life (seconds) for a timed toast.</summary>
    public const float MinLifeSeconds = 1.5f;

    /// <summary>Longest toast life (seconds); 0 keeps a toast until dismissed.</summary>
    public const float MaxLifeSeconds = 60f;

    /// <summary>Longest accepted style class name (prefix included).</summary>
    public const int MaxClassNameLength = 128;

    /// <summary>Separator between the owning mod id and the rest of an API style class name (<c>mymod:panel</c>).</summary>
    public const char ClassNameSeparator = ':';

    /// <summary>Event names starting with this are reserved for BetterUIX (a mod may not make BetterUIX push them).</summary>
    public const string ReservedEventPrefix = "betteruix:";

    /// <summary>
    /// Normalises a mod id (trimmed, lower case) and checks Vintage Story's rule (<c>ModInfo.IsValidModID</c>): it starts with
    /// a letter a-z and holds only a-z and 0-9, at most <see cref="MaxModIdLength"/> characters.
    /// </summary>
    public static bool TryNormalizeModId(string? modId, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(modId))
        {
            return false;
        }
        string id = modId.Trim().ToLowerInvariant();
        if (id.Length > MaxModIdLength || id[0] < 'a' || id[0] > 'z')
        {
            return false;
        }
        foreach (char c in id)
        {
            if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')))
            {
                return false;
            }
        }
        normalized = id;
        return true;
    }

    /// <summary>The class name <c>{modId}:{name}</c> (no validation).</summary>
    public static string ClassName(string modId, string name) => modId + ClassNameSeparator + name;

    /// <summary>
    /// Whether <paramref name="className"/> is a valid API style class of <paramref name="modId"/> (already normalised): it starts
    /// with <c>{modId}:</c> (case-insensitive), the rest is 1+ characters of a-z, 0-9, <c>.</c>, <c>-</c> or <c>_</c>
    /// (case-insensitive), and the whole name is at most <see cref="MaxClassNameLength"/> characters. Built-in classes never contain
    /// a colon, so an API class can never replace one.
    /// </summary>
    public static bool IsValidClassName(string modId, string? className)
    {
        if (string.IsNullOrEmpty(modId) || string.IsNullOrEmpty(className) || className.Length > MaxClassNameLength)
        {
            return false;
        }
        int prefix = modId.Length + 1;
        if (className.Length <= prefix
            || !className.StartsWith(modId, StringComparison.OrdinalIgnoreCase)
            || className[modId.Length] != ClassNameSeparator)
        {
            return false;
        }
        for (int i = prefix; i < className.Length; i++)
        {
            char c = char.ToLowerInvariant(className[i]);
            if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c is '.' or '-' or '_'))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Whether <paramref name="eventName"/> may be used as a click / action / close event: non-blank, no whitespace, at most
    /// <see cref="MaxEventNameLength"/> characters, and not in BetterUIX's reserved <c>betteruix:</c> namespace.
    /// </summary>
    public static bool IsValidEventName(string? eventName)
    {
        if (string.IsNullOrEmpty(eventName) || eventName.Length > MaxEventNameLength
            || eventName.StartsWith(ReservedEventPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        foreach (char c in eventName)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary><paramref name="text"/> (null as empty) cut to <paramref name="max"/> characters, the last one an ellipsis when cut.</summary>
    public static string Truncate(string? text, int max)
    {
        if (string.IsNullOrEmpty(text) || max <= 0)
        {
            return string.Empty;
        }
        if (text.Length <= max)
        {
            return text;
        }
        int cut = max - 1;
        // Do not split a surrogate pair.
        if (cut > 0 && char.IsHighSurrogate(text[cut - 1]))
        {
            cut--;
        }
        return text.Substring(0, cut) + "…";
    }

    /// <summary>
    /// A toast life time as the API applies it: NaN gives the default (5 s); 0 or less keeps the toast until dismissed (0); a
    /// positive value is clamped to <see cref="MinLifeSeconds"/> .. <see cref="MaxLifeSeconds"/>.
    /// </summary>
    public static float ClampLife(float lifeSeconds)
    {
        if (float.IsNaN(lifeSeconds))
        {
            return UixToastStack.DefaultLifeSeconds;
        }
        if (lifeSeconds <= 0f)
        {
            return 0f;
        }
        return Math.Clamp(lifeSeconds, MinLifeSeconds, MaxLifeSeconds);
    }

    /// <summary>A toast group (trimmed, cut to <see cref="MaxGroupLength"/>); null when blank.</summary>
    public static string? NormalizeGroup(string? group)
    {
        if (string.IsNullOrWhiteSpace(group))
        {
            return null;
        }
        string g = group.Trim();
        return g.Length > MaxGroupLength ? g.Substring(0, MaxGroupLength) : g;
    }

    /// <summary>Parses <c>info</c>, <c>success</c>, <c>warning</c> (<c>warn</c>), <c>danger</c> (<c>error</c>); case-insensitive.</summary>
    public static bool TryParseTone(string? text, out UixFeedbackTone tone)
    {
        tone = UixFeedbackTone.Info;
        switch (text?.Trim().ToLowerInvariant())
        {
            case "info":
                tone = UixFeedbackTone.Info;
                return true;
            case "success":
                tone = UixFeedbackTone.Success;
                return true;
            case "warning":
            case "warn":
                tone = UixFeedbackTone.Warning;
                return true;
            case "danger":
            case "error":
                tone = UixFeedbackTone.Danger;
                return true;
            default:
                return false;
        }
    }

    /// <summary>The bus name of <paramref name="tone"/> (<c>info</c>, <c>success</c>, <c>warning</c>, <c>danger</c>).</summary>
    public static string ToneName(UixFeedbackTone tone) => tone switch
    {
        UixFeedbackTone.Success => "success",
        UixFeedbackTone.Warning => "warning",
        UixFeedbackTone.Danger => "danger",
        _ => "info",
    };

    /// <summary>
    /// Parses a <see cref="UixIcon"/> name, case-insensitive, ignoring <c>-</c>, <c>_</c> and spaces (<c>check-circle</c>,
    /// <c>CheckCircle</c>). Numbers are rejected.
    /// </summary>
    public static bool TryParseIcon(string? text, out UixIcon icon) => TryParseName(text, out icon);

    /// <summary>Parses a <see cref="UixButtonVariant"/> name (<c>primary</c>, <c>secondary</c>, <c>outline</c>, <c>ghost</c>, <c>danger</c>).</summary>
    public static bool TryParseVariant(string? text, out UixButtonVariant variant) => TryParseName(text, out variant);

    private static bool TryParseName<T>(string? text, out T value)
        where T : struct, Enum
    {
        value = default;
        // Enum.TryParse accepts comma-separated flag lists ("bell,check"); only a single name is allowed.
        if (string.IsNullOrWhiteSpace(text) || text.Contains(',', StringComparison.Ordinal))
        {
            return false;
        }
        string compact = text.Trim().Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal)
            .Replace(" ", "", StringComparison.Ordinal);
        if (compact.Length == 0 || char.IsDigit(compact[0]) || compact[0] == '+')
        {
            return false;
        }
        return Enum.TryParse(compact, ignoreCase: true, out value) && Enum.IsDefined(value);
    }
}
