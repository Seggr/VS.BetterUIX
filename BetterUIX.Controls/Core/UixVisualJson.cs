using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Core;

/// <summary>
/// A corner radius in a style document: a number of unscaled pixels or a theme radius token
/// (<c>none</c>, <c>sm</c>, <c>md</c>, <c>lg</c>, <c>full</c>), resolved against the active theme.
/// </summary>
public readonly record struct UixRadiusRef
{
    private UixRadiusRef(float pixels, UixRadius? token)
    {
        Pixels = pixels;
        Token = token;
    }

    /// <summary>The fixed radius (used when <see cref="Token"/> is null).</summary>
    public float Pixels { get; }

    public UixRadius? Token { get; }

    public static UixRadiusRef FromPixels(float pixels) => new(pixels, null);

    public static UixRadiusRef FromToken(UixRadius token) => new(0f, token);

    public float Resolve(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return Token is { } t ? theme.Radii.Get(t) : Pixels;
    }

    /// <summary>Token name (lowercase enum name) for a radius token.</summary>
    public static string TokenName(UixRadius token) => token.ToString().ToLowerInvariant();

    public static bool TryParseToken(string? name, out UixRadius token)
    {
        foreach (UixRadius r in Enum.GetValues<UixRadius>())
        {
            if (string.Equals(TokenName(r), name?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                token = r;
                return true;
            }
        }
        token = default;
        return false;
    }

    public override string ToString()
        => Token is { } t ? TokenName(t) : UixNumberText.Format(Pixels);
}

/// <summary>
/// The fields one state of a style document sets on a <see cref="UixVisual"/>; null = not set (inherited).
/// Colours are <see cref="UixColorExpression"/>s so a style follows the active theme preset.
/// </summary>
public sealed record UixVisualSpec
{
    public static UixVisualSpec Empty { get; } = new();

    public UixColorExpression? FillFrom { get; init; }
    public UixColorExpression? FillTo { get; init; }
    public float? GradientAngle { get; init; }
    public UixColorExpression? BorderColor { get; init; }
    public float? BorderWidth { get; init; }
    public UixColorExpression? TextColor { get; init; }
    public UixRadiusRef? Radius { get; init; }
    public float? Elevation { get; init; }
    public float? OffsetY { get; init; }
    public float? Opacity { get; init; }

    /// <summary>True when no field is set.</summary>
    public bool IsEmpty => this == Empty;

    /// <summary>
    /// Overlays the set fields on <paramref name="visual"/>. Values are clamped to what the renderer accepts:
    /// border width and radius &gt;= 0, elevation 0..<see cref="UixElevation.MaxLevel"/>, opacity 0..1.
    /// </summary>
    public UixVisual ApplyTo(UixVisual visual, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return visual with
        {
            FillFrom = FillFrom?.Resolve(theme) ?? visual.FillFrom,
            FillTo = FillTo?.Resolve(theme) ?? visual.FillTo,
            GradientAngle = GradientAngle ?? visual.GradientAngle,
            BorderColor = BorderColor?.Resolve(theme) ?? visual.BorderColor,
            BorderWidth = BorderWidth is { } bw ? Math.Max(0f, bw) : visual.BorderWidth,
            TextColor = TextColor?.Resolve(theme) ?? visual.TextColor,
            Radius = Radius is { } r ? Math.Max(0f, r.Resolve(theme)) : visual.Radius,
            Elevation = Elevation is { } e ? Math.Clamp(e, 0f, UixElevation.MaxLevel) : visual.Elevation,
            OffsetY = OffsetY ?? visual.OffsetY,
            Opacity = Opacity is { } o ? Math.Clamp(o, 0f, 1f) : visual.Opacity,
        };
    }

    /// <summary>Every field of <paramref name="visual"/> as literal values (hex colours, pixel radius).</summary>
    public static UixVisualSpec FromVisual(UixVisual visual) => new()
    {
        FillFrom = UixColorExpression.Literal(visual.FillFrom),
        FillTo = UixColorExpression.Literal(visual.FillTo),
        GradientAngle = visual.GradientAngle,
        BorderColor = UixColorExpression.Literal(visual.BorderColor),
        BorderWidth = visual.BorderWidth,
        TextColor = UixColorExpression.Literal(visual.TextColor),
        Radius = UixRadiusRef.FromPixels(visual.Radius),
        Elevation = visual.Elevation,
        OffsetY = visual.OffsetY,
        Opacity = visual.Opacity,
    };
}

/// <summary>
/// A data-defined style class (the file format the playground's style exporter writes): a name, an optional base
/// class and per-state <see cref="UixVisualSpec"/>s. Resolution, per state S:
/// start from the base class's S visual (or a default <see cref="UixVisual"/>), apply <see cref="Normal"/>, then
/// apply S's own spec (so a state only lists what differs from normal, like <c>.x:hover</c> over <c>.x</c>).
/// </summary>
public sealed record UixStyleDocument
{
    public UixStyleDocument(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A style needs a name.", nameof(name));
        }
        Name = name.Trim();
    }

    public string Name { get; }

    /// <summary>Registered style class to start from (e.g. <c>button.primary</c>); null = default visual.</summary>
    public string? Base { get; init; }

    public UixVisualSpec Normal { get; init; } = UixVisualSpec.Empty;
    public UixVisualSpec Hover { get; init; } = UixVisualSpec.Empty;
    public UixVisualSpec Active { get; init; } = UixVisualSpec.Empty;
    public UixVisualSpec Disabled { get; init; } = UixVisualSpec.Empty;

    public UixVisualSpec Get(UixInteractionState state) => state switch
    {
        UixInteractionState.Hover => Hover,
        UixInteractionState.Active => Active,
        UixInteractionState.Disabled => Disabled,
        _ => Normal,
    };

    /// <summary>Resolves the per-state visuals for <paramref name="theme"/> on top of <paramref name="baseStyles"/>.</summary>
    public UixStateStyles Resolve(UixTheme theme, UixStateStyles? baseStyles = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual State(UixInteractionState state, UixVisualSpec spec)
        {
            UixVisual start = baseStyles?.Resolve(state) ?? new UixVisual();
            UixVisual normal = Normal.ApplyTo(start, theme);
            return state == UixInteractionState.Normal ? normal : spec.ApplyTo(normal, theme);
        }
        return new UixStateStyles(
            State(UixInteractionState.Normal, Normal),
            State(UixInteractionState.Hover, Hover),
            State(UixInteractionState.Active, Active),
            State(UixInteractionState.Disabled, Disabled));
    }

    /// <summary>A document whose states hold <paramref name="styles"/> as literal values (e.g. to start from a built-in).</summary>
    public static UixStyleDocument FromStateStyles(string name, UixStateStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        return new UixStyleDocument(name)
        {
            Normal = UixVisualSpec.FromVisual(styles.Normal),
            Hover = UixVisualSpec.FromVisual(styles.Hover),
            Active = UixVisualSpec.FromVisual(styles.Active),
            Disabled = UixVisualSpec.FromVisual(styles.Disabled),
        };
    }
}

/// <summary>
/// (De)serialises <see cref="UixStyleDocument"/> (a <c>ModConfig/betteruix-styles/*.json</c> file):
/// <code>
/// {
///   "format": "betteruix-style", "version": 1,          // optional; another format value is rejected
///   "name": "button.brand",                              // required
///   "base": "button.primary",                            // optional registered class
///   "states": {
///     "normal":   { "fill-from": "lighten(primary, 0.08)", "fill-to": "darken(primary, 0.06)", "gradient-angle": 180,
///                   "border-color": "transparent", "border-width": 0, "text-color": "on-primary",
///                   "radius": "md", "elevation": 1, "offset-y": 0, "opacity": 1 },
///     "hover":    { "fill": "lighten(primary, 0.16)", "elevation": 2 },   // "fill" sets fill-from and fill-to
///     "active":   { ... }, "disabled": { ... }
///   }
/// }
/// </code>
/// Same conventions as the theme JSON (<see cref="UixThemeJson"/>): kebab-case keys, case-insensitive, comments and
/// trailing commas allowed, hex colours. Unknown keys (e.g. the exporter's <c>report</c> and <c>source</c>) are
/// ignored. Invalid values throw <see cref="JsonException"/> naming the key path.
/// Mirrored by <c>playground/js/style-export.js</c> (<c>STYLE_FORMAT</c>, <c>STYLE_STATES</c>, <c>STYLE_FIELDS</c>).
/// </summary>
public static class UixVisualJson
{
    public const string Format = "betteruix-style";
    public const int Version = 1;

    public const string FormatKey = "format";
    public const string VersionKey = "version";
    public const string NameKey = "name";
    public const string BaseKey = "base";
    public const string StatesKey = "states";

    public const string FillKey = "fill";
    public const string FillFromKey = "fill-from";
    public const string FillToKey = "fill-to";
    public const string GradientAngleKey = "gradient-angle";
    public const string BorderColorKey = "border-color";
    public const string BorderWidthKey = "border-width";
    public const string TextColorKey = "text-color";
    public const string RadiusKey = "radius";
    public const string ElevationKey = "elevation";
    public const string OffsetYKey = "offset-y";
    public const string OpacityKey = "opacity";

    /// <summary>State keys in document order (normal first).</summary>
    public static IReadOnlyList<string> StateKeys { get; } = new[] { "normal", "hover", "active", "disabled" };

    /// <summary>The <see cref="UixVisual"/> field keys in write order (the <c>fill</c> shorthand is read-only input).</summary>
    public static IReadOnlyList<string> FieldKeys { get; } = new[]
    {
        FillFromKey, FillToKey, GradientAngleKey, BorderColorKey, BorderWidthKey, TextColorKey, RadiusKey, ElevationKey,
        OffsetYKey, OpacityKey,
    };

    private static readonly UixInteractionState[] StateOrder =
    {
        UixInteractionState.Normal, UixInteractionState.Hover, UixInteractionState.Active, UixInteractionState.Disabled,
    };

    public static UixStyleDocument Parse(string json)
    {
        JsonObject root;
        try
        {
            root = UixThemeJson.ParseObject(json) ?? throw new JsonException("The style document is empty.");
        }
        catch (JsonException ex) when (ex.Message.StartsWith("A theme must", StringComparison.Ordinal))
        {
            throw new JsonException("A style document must be a JSON object.", ex);
        }

        if (Get(root, FormatKey) is { } formatNode)
        {
            string format = ReadString(formatNode, FormatKey);
            if (!string.Equals(format, Format, StringComparison.OrdinalIgnoreCase))
            {
                throw new JsonException($"{FormatKey}: expected \"{Format}\" but found \"{format}\".");
            }
        }
        if (Get(root, VersionKey) is { } versionNode)
        {
            float version = ReadNumber(versionNode, VersionKey);
            if (version > Version)
            {
                throw new JsonException($"{VersionKey}: {version} is newer than the supported version {Version}.");
            }
        }

        string name = Get(root, NameKey) is { } nameNode ? ReadString(nameNode, NameKey) : string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new JsonException($"{NameKey}: a style needs a non-empty name.");
        }
        string? baseName = Get(root, BaseKey) is { } baseNode ? ReadString(baseNode, BaseKey) : null;

        var doc = new UixStyleDocument(name) { Base = string.IsNullOrWhiteSpace(baseName) ? null : baseName.Trim() };
        if (Get(root, StatesKey) is { } statesNode)
        {
            if (statesNode is not JsonObject states)
            {
                throw new JsonException($"{StatesKey}: expected an object.");
            }
            UixVisualSpec Spec(int index)
            {
                string key = StateKeys[index];
                return Get(states, key) is { } node ? ReadSpec(node, $"{StatesKey}.{key}") : UixVisualSpec.Empty;
            }
            doc = doc with { Normal = Spec(0), Hover = Spec(1), Active = Spec(2), Disabled = Spec(3) };
        }
        return doc;
    }

    public static bool TryParse(string json, out UixStyleDocument? document, out string? error)
    {
        try
        {
            document = Parse(json);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException)
        {
            document = null;
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Writes the document (only set fields; empty states are omitted) with the theme JSON options.</summary>
    public static string Serialize(UixStyleDocument document) => ToJsonObject(document).ToJsonString(UixThemeJson.Options);

    public static JsonObject ToJsonObject(UixStyleDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var root = new JsonObject
        {
            [FormatKey] = Format,
            [VersionKey] = Version,
            [NameKey] = document.Name,
        };
        if (document.Base is not null)
        {
            root[BaseKey] = document.Base;
        }
        var states = new JsonObject();
        for (int i = 0; i < StateOrder.Length; i++)
        {
            UixVisualSpec spec = document.Get(StateOrder[i]);
            if (!spec.IsEmpty)
            {
                states[StateKeys[i]] = WriteSpec(spec);
            }
        }
        root[StatesKey] = states;
        return root;
    }

    private static JsonObject WriteSpec(UixVisualSpec s)
    {
        var o = new JsonObject();
        void Color(string key, UixColorExpression? value)
        {
            if (value is not null)
            {
                o[key] = value.Text;
            }
        }
        void Number(string key, float? value)
        {
            if (value is { } v)
            {
                o[key] = NumberNode(v);
            }
        }
        Color(FillFromKey, s.FillFrom);
        Color(FillToKey, s.FillTo);
        Number(GradientAngleKey, s.GradientAngle);
        Color(BorderColorKey, s.BorderColor);
        Number(BorderWidthKey, s.BorderWidth);
        Color(TextColorKey, s.TextColor);
        if (s.Radius is { } r)
        {
            o[RadiusKey] = r.Token is { } token ? JsonValue.Create(UixRadiusRef.TokenName(token)) : NumberNode(r.Pixels);
        }
        Number(ElevationKey, s.Elevation);
        Number(OffsetYKey, s.OffsetY);
        Number(OpacityKey, s.Opacity);
        return o;
    }

    /// <summary>
    /// A JSON number written as its canonical plain-decimal text (<see cref="UixNumberText.Format"/>) instead of
    /// System.Text.Json's float form, which switches to exponent notation (<c>1E-05</c>). Parsed nodes keep their raw
    /// token when written, so the text survives serialisation verbatim.
    /// </summary>
    private static JsonNode NumberNode(float value) => JsonNode.Parse(UixNumberText.Format(value))!;

    private static UixVisualSpec ReadSpec(JsonNode node, string path)
    {
        if (node is not JsonObject o)
        {
            throw new JsonException($"{path}: expected an object.");
        }
        UixColorExpression? Color(string key) => Get(o, key) is { } n ? ReadColor(n, $"{path}.{key}") : null;
        float? Number(string key) => Get(o, key) is { } n ? ReadNumber(n, $"{path}.{key}") : null;

        UixColorExpression? fill = Color(FillKey);
        return new UixVisualSpec
        {
            FillFrom = Color(FillFromKey) ?? fill,
            FillTo = Color(FillToKey) ?? fill,
            GradientAngle = Number(GradientAngleKey),
            BorderColor = Color(BorderColorKey),
            BorderWidth = Number(BorderWidthKey),
            TextColor = Color(TextColorKey),
            Radius = Get(o, RadiusKey) is { } r ? ReadRadius(r, $"{path}.{RadiusKey}") : null,
            Elevation = Number(ElevationKey),
            OffsetY = Number(OffsetYKey),
            Opacity = Number(OpacityKey),
        };
    }

    /// <summary>Case-insensitive lookup; a JSON null counts as "not set".</summary>
    private static JsonNode? Get(JsonObject obj, string key)
    {
        string? actual = UixThemeJson.FindKey(obj, key);
        return actual is null ? null : obj[actual];
    }

    private static string ReadString(JsonNode node, string path)
    {
        if (node is JsonValue v && v.TryGetValue(out string? s))
        {
            return s;
        }
        throw new JsonException($"{path}: expected a string but found {node.ToJsonString()}.");
    }

    private static float ReadNumber(JsonNode node, string path)
    {
        if (node is JsonValue v && v.GetValueKind() == JsonValueKind.Number)
        {
            float f = v.GetValue<float>();
            if (float.IsFinite(f))
            {
                return f;
            }
        }
        throw new JsonException($"{path}: expected a number but found {node.ToJsonString()}.");
    }

    private static UixColorExpression ReadColor(JsonNode node, string path)
    {
        string text = ReadString(node, path);
        if (!UixColorExpression.TryParse(text, out UixColorExpression? color, out string? error))
        {
            throw new JsonException($"{path}: {error}");
        }
        return color!;
    }

    private static UixRadiusRef ReadRadius(JsonNode node, string path)
    {
        if (node is JsonValue v && v.GetValueKind() == JsonValueKind.String)
        {
            string name = v.GetValue<string>();
            if (UixRadiusRef.TryParseToken(name, out UixRadius token))
            {
                return UixRadiusRef.FromToken(token);
            }
            throw new JsonException($"{path}: '{name}' is not a radius token (none, sm, md, lg, full) or a number.");
        }
        return UixRadiusRef.FromPixels(ReadNumber(node, path));
    }
}
