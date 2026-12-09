using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the ornate buttons (no Node): the constants in <c>playground/js/ornate.js</c>
/// must equal their C# counterparts. Parses only flat <c>key: number</c> / <c>key: '#hex'</c> object literals and
/// <c>export const NAME = number;</c> lines, so it fails loudly (not silently) if the JS shape changes.
/// </summary>
public class OrnatePlaygroundJsSyncTests
{
    private const string OrnateJsRelativePath = "playground/js/ornate.js";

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

    private static string ReadOrnateJs()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "ornate.js");
        Assert.True(File.Exists(path), $"Missing {OrnateJsRelativePath} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    /// <summary>Body of <c>[export] const {name} = { ... };</c> (a flat object literal, no nested braces).</summary>
    private static string ObjectLiteralBody(string js, string name)
    {
        Match m = Regex.Match(js, @"(?m)^(?:export\s+)?const\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(m.Success, $"{OrnateJsRelativePath}: could not find a flat object literal 'const {name} = {{ ... }};'.");
        return m.Groups["body"].Value;
    }

    private static Dictionary<string, string> Entries(string body, string valuePattern)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(body, @"(?<key>[A-Za-z_]\w*)\s*:\s*(?<value>" + valuePattern + ")"))
        {
            result.Add(m.Groups["key"].Value, m.Groups["value"].Value);
        }
        return result;
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    [Fact]
    public void SmallCapsScale_MatchesJs()
    {
        string js = ReadOrnateJs();
        Match m = Regex.Match(js, @"(?m)^export\s+const\s+ORNATE_SMALL_CAPS_SCALE\s*=\s*(?<v>[0-9]*\.?[0-9]+)\s*;");
        Assert.True(m.Success, $"{OrnateJsRelativePath}: 'export const ORNATE_SMALL_CAPS_SCALE = <number>;' not found.");
        float jsValue = float.Parse(m.Groups["v"].Value, CultureInfo.InvariantCulture);
        Assert.Equal(UixOrnateButtonStyles.SmallCapsScale, jsValue);
    }

    /// <summary>
    /// ORNATE_ELEVATION { n, h, a, d } equals the Elevation of the Normal / Hover / Active / Disabled visuals
    /// <see cref="UixOrnateButtonStyles.For"/> produces (by behaviour, for every built-in palette): 2 / 3 / 1 / 0.
    /// </summary>
    [Fact]
    public void Elevation_MatchesForStateElevations()
    {
        string body = ObjectLiteralBody(ReadOrnateJs(), "ORNATE_ELEVATION");
        Dictionary<string, string> js = Entries(body, @"-?[0-9]*\.?[0-9]+");
        Assert.Equal(new[] { "a", "d", "h", "n" }, js.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal(4, Regex.Matches(body, ":").Count); // no entry the number pattern skipped

        Assert.NotEmpty(UixOrnatePalette.All);
        foreach (UixOrnatePalette palette in UixOrnatePalette.All)
        {
            UixStateStyles s = UixOrnateButtonStyles.For(palette);
            var cs = new Dictionary<string, float>(StringComparer.Ordinal)
            {
                ["n"] = s.Normal.Elevation,
                ["h"] = s.Hover.Elevation,
                ["a"] = s.Active.Elevation,
                ["d"] = s.Disabled.Elevation,
            };
            foreach ((string key, float expected) in cs)
            {
                float jsValue = float.Parse(js[key], CultureInfo.InvariantCulture);
                Assert.True(jsValue == expected,
                    $"ORNATE_ELEVATION.{key} = {js[key]} but UixOrnateButtonStyles.For({palette.Name}) gives {expected.ToString(CultureInfo.InvariantCulture)}.");
            }
        }
        Assert.Equal(new[] { 2f, 3f, 1f, 0f }, new[] { "n", "h", "a", "d" }.Select(k => float.Parse(js[k], CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Every exported constant of ornate.js is synced (metrics, small caps, elevation, FromColor) or intentionally unsynced
    /// (PG-04; the widened guard also sees arrays and scalars).
    /// </summary>
    [Fact]
    public void OrnateJs_HasNoUnsyncedConstBlocks()
        => MainMenuPlaygroundJsSyncTests.AssertNoUnsyncedBlocks("ornate.js",
            new[] { "ORNATE_METRICS", "ORNATE_SMALL_CAPS_SCALE", "ORNATE_ELEVATION", "ORNATE_FROM_COLOR" },
            // Intentionally unsynced: ORNATE_CUSTOM_EXAMPLES is showcase demo data; its C# copy is private in the mod's
            // BetterUIX/Showcase/Views/OrnateButtonsView.cs (the mod assembly is not loaded by the tests, no public const to sync).
            new[] { "ORNATE_CUSTOM_EXAMPLES" });

    [Fact]
    public void FromColorConstants_MatchJs()
    {
        string body = ObjectLiteralBody(ReadOrnateJs(), "ORNATE_FROM_COLOR");
        Dictionary<string, string> js = Entries(body, @"[0-9]*\.?[0-9]+");
        Assert.NotEmpty(js);

        Dictionary<string, float> cs = typeof(UixOrnatePalette)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(float))
            .ToDictionary(f => f.Name, f => (float)f.GetRawConstantValue()!);

        Assert.Equal(
            cs.Keys.OrderBy(k => k, StringComparer.Ordinal),
            js.Keys.Select(Pascal).OrderBy(k => k, StringComparer.Ordinal));

        foreach ((string key, string raw) in js)
        {
            float jsValue = float.Parse(raw, CultureInfo.InvariantCulture);
            Assert.True(cs[Pascal(key)] == jsValue,
                $"ORNATE_FROM_COLOR.{key} = {raw} but UixOrnatePalette.{Pascal(key)} = {cs[Pascal(key)].ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    // ---------- Metrics (ornate.js ORNATE_METRICS, controls.css --orn-*) ----------

    /// <summary>JS key (ORNATE_METRICS entries) to the C# metric; every JS key must be mapped.</summary>
    private static readonly Dictionary<string, Func<UixOrnateButtonMetrics, float>> JsMetricKeys = new(StringComparer.Ordinal)
    {
        ["h"] = m => m.Height,
        ["minW"] = m => m.MinWidth,
        ["px"] = m => m.PaddingX,
        ["fs"] = m => m.FontSize,
        ["rim"] = m => m.Rim,
        ["cut"] = m => m.Cut,
        ["lo"] = m => m.LineInset,
        ["lw"] = m => m.LineWidth,
        ["gem"] = m => m.GemSize,
    };

    /// <summary>CSS custom property suffix (<c>--orn-{suffix}</c>) to the C# metric.</summary>
    private static readonly Dictionary<string, Func<UixOrnateButtonMetrics, float>> CssMetricKeys = new(StringComparer.Ordinal)
    {
        ["h"] = m => m.Height,
        ["minw"] = m => m.MinWidth,
        ["px"] = m => m.PaddingX,
        ["fs"] = m => m.FontSize,
        ["rim"] = m => m.Rim,
        ["cut"] = m => m.Cut,
        ["lo"] = m => m.LineInset,
        ["lw"] = m => m.LineWidth,
        ["gem"] = m => m.GemSize,
    };

    /// <summary>Keys the JS / CSS must carry at minimum (height, min width, rim, cut, line inset, font size).</summary>
    private static readonly string[] RequiredJsKeys = { "h", "minW", "rim", "cut", "lo", "fs" };

    public static IEnumerable<object[]> MetricSizes() => new[]
    {
        new object[] { "sm", UixButtonSize.Sm },
        new object[] { "md", UixButtonSize.Md },
        new object[] { "lg", UixButtonSize.Lg },
    };

    /// <summary>Entries of <c>ORNATE_METRICS.{size}</c> (one level of nesting: <c>{ sm: { h: 33, ... }, ... }</c>).</summary>
    private static Dictionary<string, string> JsMetricsFor(string size)
    {
        string js = ReadOrnateJs();
        Match outer = Regex.Match(js,
            @"(?m)^(?:export\s+)?const\s+ORNATE_METRICS\s*=\s*\{(?<body>(?:[^{}]|\{[^{}]*\})*)\}\s*;");
        Assert.True(outer.Success,
            $"{OrnateJsRelativePath}: could not find 'const ORNATE_METRICS = {{ sm: {{ ... }}, ... }};' (one level of nesting).");
        Match inner = Regex.Match(outer.Groups["body"].Value,
            @"(?<![\w$])['""]?" + Regex.Escape(size) + @"['""]?\s*:\s*\{(?<inner>[^{}]*)\}");
        Assert.True(inner.Success, $"{OrnateJsRelativePath}: ORNATE_METRICS has no '{size}: {{ ... }}' entry.");
        return Entries(inner.Groups["inner"].Value, @"-?[0-9]*\.?[0-9]+");
    }

    [Theory]
    [MemberData(nameof(MetricSizes))]
    public void Metrics_MatchJs(string jsSize, UixButtonSize size)
    {
        Dictionary<string, string> js = JsMetricsFor(jsSize);
        UixOrnateButtonMetrics cs = UixOrnateButtonStyles.Metrics(size);

        foreach (string required in RequiredJsKeys)
        {
            Assert.True(js.ContainsKey(required),
                $"ORNATE_METRICS.{jsSize} has no '{required}' key (found: {string.Join(", ", js.Keys)}).");
        }
        foreach ((string key, string raw) in js)
        {
            Assert.True(JsMetricKeys.TryGetValue(key, out Func<UixOrnateButtonMetrics, float>? get),
                $"ORNATE_METRICS.{jsSize}.{key} has no known C# UixOrnateButtonMetrics counterpart; map it in {nameof(JsMetricKeys)}.");
            float jsValue = float.Parse(raw, CultureInfo.InvariantCulture);
            Assert.True(get!(cs) == jsValue,
                $"ORNATE_METRICS.{jsSize}.{key} = {raw} but C# Metrics({size}) has {get(cs).ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    /// <summary>
    /// Declarations of the CSS rule whose selector list is exactly <paramref name="selector"/> (whitespace-normalised),
    /// as <c>--orn-{suffix}</c> to raw px value.
    /// </summary>
    private static Dictionary<string, string> CssOrnateVars(string selector)
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "css", "controls.css");
        Assert.True(File.Exists(path), $"Missing playground/css/controls.css at '{path}'.");
        string css = Regex.Replace(File.ReadAllText(path), @"/\*.*?\*/", "", RegexOptions.Singleline);

        string wanted = Regex.Replace(selector, @"\s+", "");
        Dictionary<string, string>? found = null;
        foreach (Match rule in Regex.Matches(css, @"(?<sel>[^{}]+)\{(?<body>[^{}]*)\}"))
        {
            if (Regex.Replace(rule.Groups["sel"].Value, @"\s+", "").Replace('\'', '"') != wanted)
            {
                continue;
            }
            Assert.True(found is null, $"controls.css: more than one '{selector}' rule.");
            found = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Match d in Regex.Matches(rule.Groups["body"].Value, @"--orn-(?<key>[a-z]+)\s*:\s*(?<value>-?[0-9]*\.?[0-9]+)px\s*;"))
            {
                found[d.Groups["key"].Value] = d.Groups["value"].Value;
            }
        }
        Assert.True(found is not null, $"controls.css: no rule with selector '{selector}'.");
        return found!;
    }

    private static string CssSelector(string jsSize) => jsSize == "md"
        ? ".uix-btn--ornate"
        : $".uix-btn--ornate[data-size=\"{jsSize}\"]";

    [Theory]
    [MemberData(nameof(MetricSizes))]
    public void Metrics_MatchCss(string jsSize, UixButtonSize size)
    {
        string selector = CssSelector(jsSize);
        Dictionary<string, string> css = CssOrnateVars(selector);
        UixOrnateButtonMetrics cs = UixOrnateButtonStyles.Metrics(size);

        Assert.True(css.ContainsKey("h"), $"controls.css '{selector}' does not set --orn-h in px.");
        Assert.True(float.Parse(css["h"], CultureInfo.InvariantCulture) == cs.Height,
            $"controls.css '{selector}' --orn-h = {css["h"]}px but C# Metrics({size}).Height = {cs.Height.ToString(CultureInfo.InvariantCulture)}.");

        // The size rules repeat every geometry var, so check all that are present against C#.
        foreach ((string key, string raw) in css)
        {
            if (!CssMetricKeys.TryGetValue(key, out Func<UixOrnateButtonMetrics, float>? get))
            {
                continue; // non-metric --orn-* var (none expected in px, but tolerate)
            }
            float cssValue = float.Parse(raw, CultureInfo.InvariantCulture);
            Assert.True(get(cs) == cssValue,
                $"controls.css '{selector}' --orn-{key} = {raw}px but C# Metrics({size}) has {get(cs).ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    [Fact]
    public void FromColorBaseColours_MatchBuiltInPalettes()
    {
        string body = ObjectLiteralBody(ReadOrnateJs(), "ORNATE_FROM_COLOR_BASE");
        Dictionary<string, string> js = Entries(body, @"'#[0-9A-Fa-f]{3,8}'");

        UixOrnatePalette a = UixOrnatePalette.Adventure, q = UixOrnatePalette.Quests;
        var expected = new Dictionary<string, UixColor>(StringComparer.Ordinal)
        {
            ["frameLight"] = a.FrameLight,
            ["frameMid"] = a.FrameMid,
            ["frameDark"] = a.FrameDark,
            ["gemCore"] = a.GemCore,
            ["gemCoreDark"] = a.GemCoreDark,
            ["goldInk"] = a.Ink,
            ["inkShadow"] = a.InkShadow,
            ["inkHighlight"] = a.InkHighlight,
            ["darkInk"] = q.Ink,
            ["reversedInkShadow"] = q.InkShadow,
            ["reversedInkHighlight"] = q.InkHighlight,
        };

        Assert.Equal(
            expected.Keys.OrderBy(k => k, StringComparer.Ordinal),
            js.Keys.OrderBy(k => k, StringComparer.Ordinal));
        foreach ((string key, UixColor colour) in expected)
        {
            string jsHex = UixColor.FromHex(js[key].Trim('\'')).ToHex();
            Assert.True(colour.ToHex() == jsHex, $"ORNATE_FROM_COLOR_BASE.{key} = {jsHex} but C# has {colour.ToHex()}.");
        }
    }
}
