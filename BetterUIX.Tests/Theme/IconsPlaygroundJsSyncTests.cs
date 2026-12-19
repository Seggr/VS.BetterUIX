using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the icon size scale (no Node): the flat <c>export const ICON_SCALE = { ... };</c> block in
/// <c>playground/js/icons.js</c> must hold exactly the public float consts of <see cref="UixIconScale"/> (camelCase keys, equal
/// values), and the function ports of Snap / StrokePx / ViewBoxStroke must be exported. Function bodies are not covered.
/// </summary>
public class IconsPlaygroundJsSyncTests
{
    private const string IconsJsRelativePath = "playground/js/icons.js";
    private const string NumberPattern = @"-?[0-9]*\.?[0-9]+";

    private static string ReadIconsJs()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js", "icons.js");
        Assert.True(File.Exists(path), $"Missing {IconsJsRelativePath} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    /// <summary><c>key: number</c> pairs of the flat <c>export const ICON_SCALE = { ... };</c> literal, comments stripped.</summary>
    private static List<KeyValuePair<string, string>> IconScaleEntries()
    {
        Match block = Regex.Match(ReadIconsJs(), @"(?m)^export\s+const\s+ICON_SCALE\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(block.Success, $"{IconsJsRelativePath}: could not find a flat object literal 'export const ICON_SCALE = {{ ... }};'.");
        string body = Regex.Replace(block.Groups["body"].Value, @"/\*.*?\*/", "", RegexOptions.Singleline);
        body = Regex.Replace(body, @"//[^\n]*", "");
        var result = new List<KeyValuePair<string, string>>();
        foreach (string raw in body.Split(','))
        {
            string entry = raw.Trim();
            if (entry.Length == 0)
            {
                continue;
            }
            Match m = Regex.Match(entry, @"^(?<key>[A-Za-z_]\w*)\s*:\s*(?<value>" + NumberPattern + @")$");
            Assert.True(m.Success, $"{IconsJsRelativePath}: ICON_SCALE entry '{entry}' is not a 'key: <number>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{IconsJsRelativePath}: ICON_SCALE.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{IconsJsRelativePath}: ICON_SCALE is empty.");
        return result;
    }

    [Fact]
    public void IconScale_MatchesUixIconScaleConsts()
    {
        Dictionary<string, FieldInfo> cs = typeof(UixIconScale).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(float))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.True(cs.Count == 7,
            $"UixIconScale has {cs.Count} public float consts [{string.Join(", ", cs.Keys)}], the sync table lists 7; update the table / ICON_SCALE.");

        List<KeyValuePair<string, string>> js = IconScaleEntries();
        string[] jsKeys = js.Select(e => Pascal(e.Key)).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        string[] csKeys = cs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.True(jsKeys.SequenceEqual(csKeys),
            $"{IconsJsRelativePath}: ICON_SCALE keys [{string.Join(", ", jsKeys)}] differ from the UixIconScale consts [{string.Join(", ", csKeys)}].");

        foreach ((string key, string raw) in js)
        {
            float expected = (float)cs[Pascal(key)].GetRawConstantValue()!;
            Assert.True(float.Parse(raw, CultureInfo.InvariantCulture) == expected,
                $"{IconsJsRelativePath}: ICON_SCALE.{key} = {raw} but UixIconScale.{Pascal(key)} = {expected.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    [Fact]
    public void IconsJs_ExportsFunctionPorts()
    {
        string[] js = Regex.Matches(ReadIconsJs(), @"(?m)^export\s+function\s+(?<name>[A-Za-z_]\w*)\s*\(")
            .Select(m => m.Groups["name"].Value).ToArray();
        Assert.Contains("snapIconSize", js);
        Assert.Contains("iconStrokePx", js);
        Assert.Contains("iconViewBoxStroke", js);
    }

    /// <summary>The cooking pot (empty-slot hint of the mixing bowl's pot slot) has the same SVG body in C# and icons.js ('cooking-pot').</summary>
    [Fact]
    public void CookingPot_BodyMatchesIconsJs()
    {
        Assert.Equal("cooking-pot", BetterUIX.Controls.Controls.UixIconNames.Name(UixIcon.CookingPot));
        Match m = Regex.Match(ReadIconsJs(), @"(?m)^\s*'cooking-pot'\s*:\s*'(?<body>[^']*)'\s*,?\s*$");
        Assert.True(m.Success, $"{IconsJsRelativePath}: 'cooking-pot' entry not found.");
        Assert.Equal(UixIconPaths.Body(UixIcon.CookingPot), m.Groups["body"].Value);
        Assert.NotNull(UixIconPaths.Commands(UixIcon.CookingPot));
    }

    [Fact]
    public void Activity_BodyMatchesIconsJs()
    {
        Assert.Equal("activity", BetterUIX.Controls.Controls.UixIconNames.Name(UixIcon.Activity));
        Match m = Regex.Match(ReadIconsJs(), @"(?m)^\s*'?activity'?\s*:\s*'(?<body>[^']*)'\s*,?\s*$");
        Assert.True(m.Success, $"{IconsJsRelativePath}: 'activity' entry not found.");
        Assert.Equal(UixIconPaths.Body(UixIcon.Activity), m.Groups["body"].Value);
        Assert.Equal("""<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>""", UixIconPaths.Body(UixIcon.Activity));
        Assert.NotNull(UixIconPaths.Commands(UixIcon.Activity));
    }
}
