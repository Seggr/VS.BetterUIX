using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the style exporter (no Node): the flat <c>export const</c> blocks of
/// <c>playground/js/style-export.js</c> must equal <see cref="UixVisualJson"/>, <see cref="UixColorExpression"/>,
/// <see cref="UixVisual"/> defaults and <see cref="UixRadius"/>; <see cref="UixColorExpression.TokenNames"/> must equal
/// <c>COLOR_KEYS</c> in <c>playground/js/theme.js</c>. A missing block, a missing / extra key or a changed JS shape fails.
/// </summary>
public class StyleExportPlaygroundJsSyncTests
{
    private const string StyleExportJs = "playground/js/style-export.js";
    private const string ThemeJs = "playground/js/theme.js";
    private const string NumberPattern = @"-?[0-9]*\.?[0-9]+";
    private const string StringPattern = @"'[^']*'";

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException(
            $"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string ReadRepoFile(string relative)
    {
        string path = Path.Combine(FindRepoRoot(), relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), $"Missing {relative} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string StripComments(string body)
    {
        body = Regex.Replace(body, @"/\*.*?\*/", "", RegexOptions.Singleline);
        return Regex.Replace(body, @"//[^\n]*", "");
    }

    /// <summary>
    /// <c>key: value</c> pairs of <c>export const {name} = { ... };</c> (flat, no nested braces) in source order.
    /// Keys may be bare identifiers or single-quoted; every entry must match <paramref name="valuePattern"/>.
    /// </summary>
    private static List<KeyValuePair<string, string>> Entries(string name, string valuePattern)
    {
        Match block = Regex.Match(ReadRepoFile(StyleExportJs),
            @"(?m)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(block.Success, $"{StyleExportJs}: could not find a flat object literal 'export const {name} = {{ ... }};'.");
        var result = new List<KeyValuePair<string, string>>();
        foreach (string raw in StripComments(block.Groups["body"].Value).Split(','))
        {
            string entry = raw.Trim();
            if (entry.Length == 0)
            {
                continue;
            }
            Match m = Regex.Match(entry, @"^(?:(?<key>[A-Za-z_]\w*)|'(?<key>[^']+)')\s*:\s*(?<value>" + valuePattern + @")$");
            Assert.True(m.Success, $"{StyleExportJs}: {name} entry '{entry}' is not a 'key: <{valuePattern}>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{StyleExportJs}: {name}.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{StyleExportJs}: {name} is empty.");
        return result;
    }

    private static string Unquote(string raw)
    {
        Assert.True(raw.StartsWith('\'') && raw.EndsWith('\''), $"Expected a quoted string, found {raw}.");
        return raw[1..^1];
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    private static string Camel(string kebab)
        => Regex.Replace(kebab, "-([a-z])", m => m.Groups[1].Value.ToUpperInvariant());

    private static string Show(IEnumerable<string> items) => "[" + string.Join(", ", items) + "]";

    [Fact]
    public void StyleFormat_MatchesUixVisualJson()
    {
        Dictionary<string, string> js = Entries("STYLE_FORMAT", StringPattern + "|" + NumberPattern).ToDictionary(e => e.Key, e => e.Value);
        Assert.True(js.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(new[] { "format", "version" }),
            $"{StyleExportJs}: STYLE_FORMAT keys are {Show(js.Keys)}, expected [format, version].");
        Assert.Equal(UixVisualJson.Format, Unquote(js["format"]));
        Assert.Equal(UixVisualJson.Version, int.Parse(js["version"], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void StyleKeys_MatchUixVisualJsonKeyConsts()
    {
        var cs = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["format"] = UixVisualJson.FormatKey,
            ["version"] = UixVisualJson.VersionKey,
            ["name"] = UixVisualJson.NameKey,
            ["base"] = UixVisualJson.BaseKey,
            ["states"] = UixVisualJson.StatesKey,
            ["fill"] = UixVisualJson.FillKey,
        };
        Dictionary<string, string> js = Entries("STYLE_KEYS", StringPattern).ToDictionary(e => e.Key, e => Unquote(e.Value));
        Assert.True(cs.Keys.OrderBy(k => k).SequenceEqual(js.Keys.OrderBy(k => k)),
            $"{StyleExportJs}: STYLE_KEYS keys are {Show(js.Keys)}, expected {Show(cs.Keys)}.");
        foreach ((string key, string value) in cs)
        {
            Assert.True(js[key] == value, $"{StyleExportJs}: STYLE_KEYS.{key} = '{js[key]}' but UixVisualJson has \"{value}\".");
        }
    }

    [Fact]
    public void StyleStates_MatchStateKeysInOrder()
    {
        List<KeyValuePair<string, string>> js = Entries("STYLE_STATES", StringPattern);
        string[] values = js.Select(e => Unquote(e.Value)).ToArray();
        Assert.True(values.SequenceEqual(UixVisualJson.StateKeys),
            $"{StyleExportJs}: STYLE_STATES values {Show(values)} differ from UixVisualJson.StateKeys {Show(UixVisualJson.StateKeys)}.");
        Assert.All(js, e => Assert.Equal(e.Key, Unquote(e.Value)));
        // Every state key names a UixInteractionState.
        Assert.All(values, v => Assert.True(Enum.TryParse(Pascal(v), out UixInteractionState _), $"'{v}' is not a UixInteractionState."));
    }

    [Fact]
    public void StyleFields_MatchFieldKeysInOrder()
    {
        List<KeyValuePair<string, string>> js = Entries("STYLE_FIELDS", StringPattern);
        string[] values = js.Select(e => Unquote(e.Value)).ToArray();
        Assert.True(values.SequenceEqual(UixVisualJson.FieldKeys),
            $"{StyleExportJs}: STYLE_FIELDS values {Show(values)} differ from UixVisualJson.FieldKeys {Show(UixVisualJson.FieldKeys)}.");
        foreach ((string key, string raw) in js)
        {
            string value = Unquote(raw);
            Assert.True(key == Camel(value), $"{StyleExportJs}: STYLE_FIELDS.{key} should be named {Camel(value)} for '{value}'.");
            Assert.True(typeof(UixVisual).GetProperty(Pascal(key)) is not null,
                $"{StyleExportJs}: STYLE_FIELDS.{key} has no UixVisual.{Pascal(key)} property.");
        }
        // ... and every UixVisual property has a field key.
        string[] props = typeof(UixVisual).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(props, js.Select(e => Pascal(e.Key)).OrderBy(n => n).ToArray());
    }

    [Fact]
    public void StyleVisualDefaults_MatchNewUixVisualNumericFields()
    {
        var visual = new UixVisual();
        PropertyInfo[] numeric = typeof(UixVisual).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(float))
            .ToArray();
        Dictionary<string, string> js = Entries("STYLE_VISUAL_DEFAULTS", NumberPattern).ToDictionary(e => Pascal(e.Key), e => e.Value);
        Assert.True(numeric.Select(p => p.Name).OrderBy(n => n).SequenceEqual(js.Keys.OrderBy(n => n)),
            $"{StyleExportJs}: STYLE_VISUAL_DEFAULTS keys {Show(js.Keys)} differ from the float properties of UixVisual " +
            $"{Show(numeric.Select(p => p.Name))}.");
        foreach (PropertyInfo p in numeric)
        {
            float cs = (float)p.GetValue(visual)!;
            float parsed = float.Parse(js[p.Name], CultureInfo.InvariantCulture);
            Assert.True(parsed == cs, $"{StyleExportJs}: STYLE_VISUAL_DEFAULTS.{Camel(p.Name)} = {js[p.Name]} but new UixVisual().{p.Name} = {cs}.");
        }
    }

    [Fact]
    public void StyleColorFunctions_MatchFunctionArity()
    {
        Dictionary<string, int> js = Entries("STYLE_COLOR_FUNCTIONS", NumberPattern)
            .ToDictionary(e => e.Key, e => int.Parse(e.Value, CultureInfo.InvariantCulture), StringComparer.Ordinal);
        Assert.True(UixColorExpression.FunctionArity.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(js.Keys.OrderBy(k => k, StringComparer.Ordinal)),
            $"{StyleExportJs}: STYLE_COLOR_FUNCTIONS keys {Show(js.Keys)} differ from UixColorExpression.FunctionArity " +
            $"{Show(UixColorExpression.FunctionArity.Keys)}.");
        foreach ((string fn, int arity) in UixColorExpression.FunctionArity)
        {
            Assert.True(js[fn] == arity, $"{StyleExportJs}: STYLE_COLOR_FUNCTIONS['{fn}'] = {js[fn]} but C# arity is {arity}.");
        }
    }

    [Fact]
    public void StyleRadiusTokens_MatchUixRadiusEnum()
    {
        List<KeyValuePair<string, string>> js = Entries("STYLE_RADIUS_TOKENS", NumberPattern);
        UixRadius[] cs = Enum.GetValues<UixRadius>();
        Assert.Equal(cs.Select(UixRadiusRef.TokenName).ToArray(), js.Select(e => e.Key).ToArray());
        foreach ((string key, string raw) in js)
        {
            Assert.True(UixRadiusRef.TryParseToken(key, out UixRadius token), $"{StyleExportJs}: STYLE_RADIUS_TOKENS.{key} is not a UixRadius.");
            Assert.True((int)token == int.Parse(raw, CultureInfo.InvariantCulture),
                $"{StyleExportJs}: STYLE_RADIUS_TOKENS.{key} = {raw} but UixRadius.{token} = {(int)token}.");
        }
    }

    /// <summary>
    /// Every exported constant of style-export.js is synced above or intentionally unsynced (PG-04; the widened guard also sees
    /// arrays and scalars).
    /// </summary>
    [Fact]
    public void StyleExportJs_HasNoUnsyncedConstBlocks()
        => MainMenuPlaygroundJsSyncTests.AssertNoUnsyncedBlocks("style-export.js",
            new[]
            {
                "STYLE_FORMAT", "STYLE_KEYS", "STYLE_STATES", "STYLE_FIELDS", "STYLE_VISUAL_DEFAULTS", "STYLE_COLOR_FUNCTIONS",
                "STYLE_RADIUS_TOKENS",
            },
            // Intentionally unsynced: COLOR_MATCH_TOLERANCE is the exporter's own 1-byte slack between browser half-up and C#
            // half-to-even colour rounding when it matches a computed colour to a token recipe; C# never matches colours back.
            new[] { "COLOR_MATCH_TOLERANCE" });

    [Fact]
    public void ColorTokenNames_MatchThemeJsColorKeysInOrder()
    {
        Match m = Regex.Match(ReadRepoFile(ThemeJs), @"(?m)^export\s+const\s+COLOR_KEYS\s*=\s*\[(?<body>[^\]]*)\]\s*;");
        Assert.True(m.Success, $"{ThemeJs}: could not find 'export const COLOR_KEYS = [ ... ];'.");
        string[] js = StripComments(m.Groups["body"].Value).Split(',')
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Select(Unquote)
            .ToArray();
        Assert.True(js.SequenceEqual(UixColorExpression.TokenNames),
            $"{ThemeJs}: COLOR_KEYS {Show(js)} differ from UixColorExpression.TokenNames {Show(UixColorExpression.TokenNames)}.");
    }

    /// <summary>
    /// A text outline (<c>-webkit-text-stroke</c>) of a classed element exports to the border fields, which a text class draws as the
    /// glyph outline (<see cref="UixTextOutline.Of"/>): the snapshot reads both stroke properties and mapSnapshot writes
    /// borderWidth / borderColor only when the element has no border of its own.
    /// </summary>
    [Fact]
    public void TextStroke_ExportsToBorderFields_UixTextOutlineConvention()
    {
        string js = StripComments(ReadRepoFile(StyleExportJs));
        Match props = Regex.Match(js, @"(?ms)const\s+SNAPSHOT_PROPS\s*=\s*\[(?<body>.*?)^\];");
        Assert.True(props.Success, $"{StyleExportJs}: SNAPSHOT_PROPS not found.");
        Assert.Contains("'-webkit-text-stroke-width'", props.Groups["body"].Value);
        Assert.Contains("'-webkit-text-stroke-color'", props.Groups["body"].Value);
        string flat = Regex.Replace(js, @"\s+", " ");
        foreach (string statement in new[]
        {
            "const strokeW = px(snap['-webkit-text-stroke-width'] ?? '0');",
            "if (strokeC && strokeC.a > 0) {",
            "if (v.borderWidth === 0) {",
            "v.borderWidth = round(strokeW);",
            "v.borderColor = strokeC;",
        })
        {
            Assert.True(flat.Contains(statement, StringComparison.Ordinal), $"{StyleExportJs}: mapSnapshot no longer contains '{statement}'.");
        }
    }
}
