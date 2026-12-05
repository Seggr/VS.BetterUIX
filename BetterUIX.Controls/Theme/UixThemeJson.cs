using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// (De)serialises <see cref="UixTheme"/> to the CSS-like JSON format used by
/// <c>ModConfig/betteruix-theme.json</c>: kebab-case keys (<c>surface-raised</c>, <c>on-primary</c>),
/// colours as hex strings, enums as kebab-case strings. Missing keys keep their built-in defaults.
/// </summary>
public static class UixThemeJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.KebabCaseLower,
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
        };
        options.Converters.Add(new UixColorJsonConverter());
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower));
        return options;
    }

    public static string Serialize(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return JsonSerializer.Serialize(theme, Options);
    }

    /// <summary>
    /// Parses a theme. Throws <see cref="JsonException"/> on malformed JSON or invalid colours.
    /// An empty document or a JSON <c>null</c> yields the default theme.
    /// </summary>
    public static UixTheme Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return UixDefaultTheme.Dark;
        }
        UixTheme? theme = JsonSerializer.Deserialize<UixTheme>(json, Options);
        return Normalize(theme ?? UixDefaultTheme.Dark, UixDefaultTheme.Dark);
    }

    /// <summary>
    /// Parses <paramref name="json"/> as overrides on top of <paramref name="baseTheme"/> (a preset): every key the
    /// document sets replaces the base value, objects merge key by key (case-insensitively), arrays such as
    /// <c>elevation.levels</c> replace the whole list, and an explicit JSON <c>null</c> keeps the base value.
    /// Top-level keys in <paramref name="ignoredKeys"/> (e.g. a config file's <c>preset</c>) are skipped.
    /// An empty document or a JSON <c>null</c> yields <paramref name="baseTheme"/>. Throws
    /// <see cref="JsonException"/> on malformed JSON, a non-object document or invalid values.
    /// </summary>
    public static UixTheme DeserializeOver(UixTheme baseTheme, string? json, params string[] ignoredKeys)
    {
        ArgumentNullException.ThrowIfNull(baseTheme);
        JsonObject? overrides = ParseObject(json);
        if (overrides is null)
        {
            return baseTheme;
        }
        JsonObject merged = JsonSerializer.SerializeToNode(baseTheme, Options)?.AsObject()
            ?? throw new InvalidOperationException("The base theme did not serialise to a JSON object.");
        MergeInto(merged, overrides, ignoredKeys);
        UixTheme? theme = merged.Deserialize<UixTheme>(Options);
        return Normalize(theme ?? baseTheme, baseTheme);
    }

    /// <summary>
    /// Parses a theme or config document (comments and trailing commas allowed). Returns null for an empty
    /// document or a JSON <c>null</c>; throws <see cref="JsonException"/> when it is not a JSON object.
    /// Duplicate keys (exact or differing only in case) resolve last-wins, like <see cref="JsonSerializer"/>:
    /// a later duplicate replaces the earlier value wholesale (objects are not merged).
    /// </summary>
    internal static JsonObject? ParseObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        // Built by hand rather than JsonNode.Parse: a case-insensitive JsonObject parsed that way initialises lazily
        // and throws ArgumentException on the first enumeration when the document repeats a key.
        JsonElement root;
        using (JsonDocument document = JsonDocument.Parse(json, DocumentOptions))
        {
            root = document.RootElement.Clone();
        }
        return root.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.Object => ToObject(root),
            _ => throw new JsonException($"A theme must be a JSON object, not {root.ValueKind}."),
        };
    }

    private static JsonNode? ToNode(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.Object => ToObject(element),
        JsonValueKind.Array => ToArray(element),
        _ => JsonValue.Create(element, NodeOptions),
    };

    private static JsonObject ToObject(JsonElement element)
    {
        var obj = new JsonObject(NodeOptions);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            // Last wins; Remove is case-insensitive (NodeOptions), so "Primary" replaces an earlier "primary".
            obj.Remove(property.Name);
            obj.Add(property.Name, ToNode(property.Value));
        }
        return obj;
    }

    private static JsonArray ToArray(JsonElement element)
    {
        var array = new JsonArray(NodeOptions);
        foreach (JsonElement item in element.EnumerateArray())
        {
            array.Add(ToNode(item));
        }
        return array;
    }

    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Finds a property name case-insensitively (the serializer reads keys that way too).</summary>
    internal static string? FindKey(JsonObject obj, string key)
    {
        foreach (KeyValuePair<string, JsonNode?> property in obj)
        {
            if (string.Equals(property.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return property.Key;
            }
        }
        return null;
    }

    private static void MergeInto(JsonObject target, JsonObject source, IReadOnlyCollection<string> ignoredKeys)
    {
        foreach (KeyValuePair<string, JsonNode?> property in source)
        {
            if (property.Value is null || IsIgnored(property.Key, ignoredKeys))
            {
                continue;
            }
            string key = FindKey(target, property.Key) ?? property.Key;
            if (property.Value is JsonObject sourceChild && target[key] is JsonObject targetChild)
            {
                MergeInto(targetChild, sourceChild, Array.Empty<string>());
            }
            else
            {
                target[key] = property.Value.DeepClone();
            }
        }
    }

    private static bool IsIgnored(string key, IReadOnlyCollection<string> ignoredKeys)
    {
        foreach (string ignored in ignoredKeys)
        {
            if (string.Equals(key, ignored, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static bool TryDeserialize(string json, out UixTheme theme, out string? error)
    {
        try
        {
            theme = Deserialize(json);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or NotSupportedException)
        {
            theme = UixDefaultTheme.Dark;
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Replaces token groups that were explicitly set to null in JSON with those of <paramref name="defaults"/>.</summary>
    private static UixTheme Normalize(UixTheme theme, UixTheme defaults)
    {
        return theme with
        {
            Name = theme.Name ?? defaults.Name,
            Colors = theme.Colors ?? defaults.Colors,
            Spacing = theme.Spacing ?? defaults.Spacing,
            Radii = theme.Radii ?? defaults.Radii,
            Elevation = theme.Elevation is null
                ? defaults.Elevation
                : theme.Elevation with { Levels = NormalizeLevels(theme.Elevation.Levels, defaults.Elevation.Levels) },
            Typography = NormalizeTypography(theme.Typography ?? defaults.Typography, defaults.Typography),
            Motion = NormalizeMotion(theme.Motion ?? defaults.Motion, defaults.Motion),
        };
    }

    /// <summary>
    /// Drops <c>null</c> entries (<c>"levels": [null, ...]</c>), which would otherwise throw in
    /// <see cref="UixElevation.Sample"/> on every rendered frame.
    /// </summary>
    private static IReadOnlyList<UixShadowToken> NormalizeLevels(IReadOnlyList<UixShadowToken>? levels, IReadOnlyList<UixShadowToken> defaults)
    {
        if (levels is null)
        {
            return defaults;
        }
        var kept = new List<UixShadowToken>(levels.Count);
        foreach (UixShadowToken? level in levels)
        {
            if (level is not null)
            {
                kept.Add(level);
            }
        }
        return kept.Count == levels.Count ? levels : kept;
    }

    private static UixTypography NormalizeTypography(UixTypography t, UixTypography d) => t with
    {
        FontFamily = string.IsNullOrWhiteSpace(t.FontFamily) ? d.FontFamily : t.FontFamily,
        MediumFontFamily = t.MediumFontFamily ?? d.MediumFontFamily,
        DecorativeFontFamily = string.IsNullOrWhiteSpace(t.DecorativeFontFamily) ? d.DecorativeFontFamily : t.DecorativeFontFamily,
        Sizes = t.Sizes ?? d.Sizes,
    };

    private static UixMotion NormalizeMotion(UixMotion m, UixMotion d) => m with
    {
        EasingStandard = string.IsNullOrWhiteSpace(m.EasingStandard) ? d.EasingStandard : m.EasingStandard,
        EasingEmphasized = string.IsNullOrWhiteSpace(m.EasingEmphasized) ? d.EasingEmphasized : m.EasingEmphasized,
    };
}

/// <summary>Reads/writes <see cref="UixColor"/> as a CSS hex string (#RRGGBB or #RRGGBBAA).</summary>
public sealed class UixColorJsonConverter : JsonConverter<UixColor>
{
    public override UixColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a hex colour string but found {reader.TokenType}.");
        }
        string? text = reader.GetString();
        if (!UixColor.TryFromHex(text, out UixColor color))
        {
            throw new JsonException($"'{text}' is not a valid hex colour (#RGB, #RGBA, #RRGGBB or #RRGGBBAA).");
        }
        return color;
    }

    public override void Write(Utf8JsonWriter writer, UixColor value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToHex());
}
