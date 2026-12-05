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
