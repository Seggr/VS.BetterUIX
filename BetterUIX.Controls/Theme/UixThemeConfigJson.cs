using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BetterUIX.Controls.Theme;

/// <summary>The outcome of reading a theme config: the chosen preset, the final theme and any non-fatal warning.</summary>
/// <param name="Preset">The preset the overrides were applied on.</param>
/// <param name="Theme">The preset with the config's token overrides applied.</param>
/// <param name="Warning">Set when the config named an unknown / invalid preset and the fallback was used.</param>
public sealed record UixThemeSelection(UixThemePreset Preset, UixTheme Theme, string? Warning = null);

/// <summary>
/// Reads the theme config file format (<c>ModConfig/betteruix-theme.json</c>): an optional <c>"preset"</c> id
/// (see <see cref="UixThemePresets"/>) plus any theme tokens, which override the preset key by key
/// (<see cref="UixThemeJson.DeserializeOver"/>). A file without <c>"preset"</c> uses the caller's default preset,
/// so pre-preset theme files keep working as overrides.
/// </summary>
public static class UixThemeConfigJson
{
    public const string PresetKey = "preset";

    private static readonly string[] TokenGroups = { "colors", "spacing", "radii", "elevation", "typography", "motion" };

    /// <summary>
    /// Parses a config document. <paramref name="presetOverride"/>, when given, replaces the file's preset (used to
    /// switch presets live while keeping the file's token overrides). An unknown preset id falls back to
    /// <paramref name="defaultPresetId"/> with a <see cref="UixThemeSelection.Warning"/>. Throws
    /// <see cref="JsonException"/> on malformed JSON or invalid token values.
    /// </summary>
    public static UixThemeSelection Parse(string? json, string defaultPresetId, string? presetOverride = null)
    {
        UixThemePreset fallback = UixThemePresets.Get(defaultPresetId);
        JsonObject? root = UixThemeJson.ParseObject(json);
        (UixThemePreset preset, string? warning) = presetOverride is not null
            ? Resolve(presetOverride, fallback)
            : ResolveFromFile(root, fallback);
        UixTheme theme = UixThemeJson.DeserializeOver(preset.Theme, json, PresetKey);
        return new UixThemeSelection(preset, theme, warning);
    }

    /// <summary>
    /// Like <see cref="Parse"/>, but returns false with an <paramref name="error"/> instead of throwing; the
    /// selection is then the default preset without overrides.
    /// </summary>
    public static bool TryParse(string? json, string defaultPresetId, out UixThemeSelection selection, out string? error,
        string? presetOverride = null)
    {
        try
        {
            selection = Parse(json, defaultPresetId, presetOverride);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or NotSupportedException or InvalidOperationException
            or ArgumentException)
        {
            UixThemePreset fallback = UixThemePresets.Get(defaultPresetId);
            selection = new UixThemeSelection(fallback, fallback.Theme);
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// True for a file that the pre-preset mod wrote on first run and nobody edited: no <c>"preset"</c>, every token
    /// group present, and every value equal to <see cref="UixDefaultTheme.Dark"/>. Such a file carries no user intent,
    /// but read as overrides it would pin every token to the old dark theme, so the host replaces it with
    /// <see cref="NewFileText"/>. Files from older versions with fewer keys still match; any changed value does not.
    /// </summary>
    public static bool IsUntouchedLegacyDefault(string? json)
    {
        try
        {
            return IsUntouchedLegacyDefaultCore(json);
        }
        catch (Exception)
        {
            // Never block loading on this check: a file we cannot read this way is simply not the untouched default.
            return false;
        }
    }

    private static bool IsUntouchedLegacyDefaultCore(string? json)
    {
        JsonObject? root = UixThemeJson.ParseObject(json);
        if (root is null || UixThemeJson.FindKey(root, PresetKey) is not null)
        {
            return false;
        }
        foreach (string group in TokenGroups)
        {
            if (UixThemeJson.FindKey(root, group) is null)
            {
                return false;
            }
        }
        // Parsed from text (not SerializeToNode) so both sides hold JsonElement-backed values for DeepEquals.
        JsonObject? defaults = UixThemeJson.ParseObject(UixThemeJson.Serialize(UixDefaultTheme.Dark));
        return defaults is not null && IsSubsetOf(root, defaults);
    }

    /// <summary>
    /// The config file written on first run: just the preset (with comments on how to override tokens), so that
    /// switching presets later is not undone by a full dump of one preset's values.
    /// </summary>
    public static string NewFileText(string presetId)
    {
        UixThemePreset preset = UixThemePresets.Get(presetId);
        var ids = new List<string>();
        foreach (string id in UixThemePresets.Ids)
        {
            ids.Add($"\"{id}\"");
        }
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append($"  // BetterUIX theme. \"preset\" picks the built-in look: {string.Join(", ", ids)}.\n");
        sb.Append("  // Tokens added below override the preset, with the same keys as the playground's theme JSON, e.g.\n");
        sb.Append("  //   \"colors\": { \"primary\": \"#d9712a\", \"on-primary\": \"#1a0c04\" },\n");
        sb.Append("  //   \"radii\": { \"md\": 6 }\n");
        sb.Append($"  \"{PresetKey}\": \"{preset.Id}\"\n");
        sb.Append("}\n");
        return sb.ToString();
    }

    /// <summary>
    /// The config text with its preset set to <paramref name="presetId"/> (canonical id), for saving a preset chosen in
    /// game. Edits the text in place so comments, formatting and token overrides survive: every top-level
    /// <c>"preset"</c> value (key matched case-insensitively, any value kind) is replaced, or <c>"preset"</c> is inserted as
    /// the first member when absent. Blank text gives <see cref="NewFileText"/>. Returns null when the text cannot be edited
    /// safely (not a single JSON object, unterminated string / comment, or the edit would not parse back to the preset):
    /// the caller then leaves the file alone. The result equals <paramref name="json"/> when nothing needs to change, so
    /// <c>result is not null &amp;&amp; result != json</c> is the "write the file" decision. Throws
    /// <see cref="ArgumentException"/> for an unknown preset id.
    /// </summary>
    public static string? WithPreset(string? json, string presetId)
    {
        UixThemePreset preset = UixThemePresets.Get(presetId);
        if (string.IsNullOrWhiteSpace(json))
        {
            return NewFileText(preset.Id);
        }
        if (!TryScanTopLevel(json, out int openBrace, out List<(int Start, int End)> values, out bool hasMembers))
        {
            return null;
        }
        string literal = "\"" + preset.Id + "\"";
        string result;
        if (values.Count > 0)
        {
            var sb = new StringBuilder(json);
            for (int i = values.Count - 1; i >= 0; i--)
            {
                (int start, int end) = values[i];
                sb.Remove(start, end - start).Insert(start, literal);
            }
            result = sb.ToString();
        }
        else
        {
            string newline = json.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string member = $"{newline}  \"{PresetKey}\": {literal}";
            result = json.Insert(openBrace + 1, hasMembers ? member + "," : member + newline);
        }
        return ParsesToPreset(result, preset) ? result : null;
    }

    private static bool ParsesToPreset(string text, UixThemePreset preset)
    {
        try
        {
            JsonObject? root = UixThemeJson.ParseObject(text);
            if (root is null || UixThemeJson.FindKey(root, PresetKey) is null)
            {
                return false;
            }
            (UixThemePreset resolved, string? warning) = ResolveFromFile(root, UixThemePresets.Default);
            return warning is null && ReferenceEquals(resolved, preset);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Scans JSON-with-comments text for its single top-level object: the index of its '{', the value spans of every
    /// top-level <c>"preset"</c> member, and whether the object has any member. False when the text is not exactly one
    /// object (plus whitespace / comments) or a string / comment is unterminated.
    /// </summary>
    private static bool TryScanTopLevel(string text, out int openBrace, out List<(int Start, int End)> presetValues, out bool hasMembers)
    {
        openBrace = -1;
        presetValues = new List<(int Start, int End)>();
        hasMembers = false;
        int depth = 0;
        bool expectKey = false;
        int i = 0;
        int n = text.Length;
        while (i < n)
        {
            int afterComment = SkipComment(text, i);
            if (afterComment < 0)
            {
                return false;
            }
            if (afterComment != i)
            {
                i = afterComment;
                continue;
            }
            char ch = text[i];
            if (ch == '"')
            {
                int end = StringEnd(text, i);
                if (end < 0)
                {
                    return false;
                }
                if (depth == 1 && expectKey)
                {
                    hasMembers = true;
                    expectKey = false;
                    int colon = SkipTrivia(text, end);
                    if (colon < 0 || colon >= n || text[colon] != ':')
                    {
                        return false;
                    }
                    string key = text.Substring(i + 1, end - i - 2);
                    if (string.Equals(key, PresetKey, StringComparison.OrdinalIgnoreCase))
                    {
                        int valueStart = SkipTrivia(text, colon + 1);
                        int valueEnd = valueStart < 0 || valueStart >= n ? -1 : ValueEnd(text, valueStart);
                        if (valueEnd < 0)
                        {
                            return false;
                        }
                        presetValues.Add((valueStart, valueEnd));
                        i = valueEnd;
                    }
                    else
                    {
                        i = colon + 1;
                    }
                    continue;
                }
                if (depth == 0)
                {
                    return false;
                }
                i = end;
                continue;
            }
            switch (ch)
            {
                case '{' or '[':
                    if (depth == 0)
                    {
                        if (ch != '{' || openBrace >= 0)
                        {
                            return false;
                        }
                        openBrace = i;
                        expectKey = true;
                    }
                    depth++;
                    break;
                case '}' or ']':
                    depth--;
                    if (depth < 0)
                    {
                        return false;
                    }
                    expectKey = false;
                    break;
                case ',' when depth == 1:
                    expectKey = true;
                    break;
                default:
                    if (!char.IsWhiteSpace(ch) && (depth == 0 || (depth == 1 && expectKey)))
                    {
                        return false;
                    }
                    break;
            }
            i++;
        }
        return openBrace >= 0 && depth == 0;
    }

    /// <summary>Index after a comment starting at <paramref name="i"/>; <paramref name="i"/> when none starts there; -1 when unterminated.</summary>
    private static int SkipComment(string text, int i)
    {
        if (text[i] != '/' || i + 1 >= text.Length)
        {
            return i;
        }
        if (text[i + 1] == '/')
        {
            int newline = text.IndexOf('\n', i + 2);
            return newline < 0 ? text.Length : newline + 1;
        }
        if (text[i + 1] == '*')
        {
            int close = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
            return close < 0 ? -1 : close + 2;
        }
        return i;
    }

    /// <summary>Index of the first character at or after <paramref name="i"/> that is not whitespace or a comment; -1 on an unterminated comment.</summary>
    private static int SkipTrivia(string text, int i)
    {
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }
            int after = SkipComment(text, i);
            if (after < 0)
            {
                return -1;
            }
            if (after == i)
            {
                return i;
            }
            i = after;
        }
        return i;
    }

    /// <summary>Index after the closing quote of the string starting at <paramref name="start"/>; -1 when unterminated.</summary>
    private static int StringEnd(string text, int start)
    {
        for (int j = start + 1; j < text.Length; j++)
        {
            if (text[j] == '\\')
            {
                j++;
            }
            else if (text[j] == '"')
            {
                return j + 1;
            }
        }
        return -1;
    }

    /// <summary>Index after the JSON value starting at <paramref name="start"/> (string, object / array, or literal); -1 when malformed.</summary>
    private static int ValueEnd(string text, int start)
    {
        char first = text[start];
        if (first == '"')
        {
            return StringEnd(text, start);
        }
        if (first is '{' or '[')
        {
            int depth = 0;
            int i = start;
            while (i < text.Length)
            {
                int afterComment = SkipComment(text, i);
                if (afterComment < 0)
                {
                    return -1;
                }
                if (afterComment != i)
                {
                    i = afterComment;
                    continue;
                }
                char ch = text[i];
                if (ch == '"')
                {
                    i = StringEnd(text, i);
                    if (i < 0)
                    {
                        return -1;
                    }
                    continue;
                }
                if (ch is '{' or '[')
                {
                    depth++;
                }
                else if ((ch is '}' or ']') && --depth == 0)
                {
                    return i + 1;
                }
                i++;
            }
            return -1;
        }
        int end = start;
        while (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] is not (',' or '}' or ']' or '/'))
        {
            end++;
        }
        return end == start ? -1 : end;
    }

    private static (UixThemePreset Preset, string? Warning) ResolveFromFile(JsonObject? root, UixThemePreset fallback)
    {
        string? key = root is null ? null : UixThemeJson.FindKey(root, PresetKey);
        if (key is null)
        {
            return (fallback, null);
        }
        JsonNode? value = root![key];
        if (value is null)
        {
            return (fallback, null);
        }
        if (value.GetValueKind() != JsonValueKind.String)
        {
            return (fallback, $"\"{PresetKey}\" must be a string (one of {string.Join(", ", UixThemePresets.Ids)}); using '{fallback.Id}'.");
        }
        return Resolve(value.GetValue<string>(), fallback);
    }

    private static (UixThemePreset Preset, string? Warning) Resolve(string id, UixThemePreset fallback)
        => UixThemePresets.TryGet(id, out UixThemePreset preset)
            ? (preset, null)
            : (fallback, $"Unknown theme preset '{id}' (known: {string.Join(", ", UixThemePresets.Ids)}); using '{fallback.Id}'.");

    /// <summary>Every value in <paramref name="part"/> exists in <paramref name="whole"/> with an equal value (case-insensitive keys).</summary>
    private static bool IsSubsetOf(JsonObject part, JsonObject whole)
    {
        foreach (KeyValuePair<string, JsonNode?> property in part)
        {
            string? key = UixThemeJson.FindKey(whole, property.Key);
            if (key is null)
            {
                return false;
            }
            JsonNode? expected = whole[key];
            if (property.Value is JsonObject partChild && expected is JsonObject wholeChild)
            {
                if (!IsSubsetOf(partChild, wholeChild))
                {
                    return false;
                }
            }
            else if (!JsonNode.DeepEquals(property.Value, expected))
            {
                return false;
            }
        }
        return true;
    }
}
