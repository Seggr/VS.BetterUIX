using System;
using System.Collections.Generic;
using System.Text.Json;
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
        return Normalize(theme ?? UixDefaultTheme.Dark);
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

    /// <summary>Replaces token groups that were explicitly set to null in JSON with their defaults.</summary>
    private static UixTheme Normalize(UixTheme theme)
    {
        UixTheme defaults = UixDefaultTheme.Dark;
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
