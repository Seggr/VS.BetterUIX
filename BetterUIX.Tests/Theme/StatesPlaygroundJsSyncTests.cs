using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity (no Node) for the UI audit wave 5 state constants mirrored in <c>playground/js/theme.js</c>:
/// <c>export const ITEM_STATES = { ... };</c> must hold exactly the public float consts of <see cref="UixItemStates"/>, and
/// <c>export const FORM_DISABLED = { ... };</c> exactly the public <c>Disabled*</c> float consts of <see cref="UixFormStyles"/>
/// (camelCase keys, equal values). <c>LIST_ROW</c> mirrors the row fill consts of <see cref="UixSelectionStyles"/> and
/// <see cref="UixVanillaControlStyles"/>.
/// </summary>
public class StatesPlaygroundJsSyncTests
{
    private const string ThemeJsRelativePath = "playground/js/theme.js";
    private const string NumberPattern = @"-?[0-9]*\.?[0-9]+";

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
        throw new InvalidOperationException($"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string ReadThemeJs()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "theme.js");
        Assert.True(File.Exists(path), $"Missing {ThemeJsRelativePath} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    /// <summary><c>key: number</c> pairs of the flat <c>export const NAME = { ... };</c> literal, comments stripped.</summary>
    private static List<KeyValuePair<string, string>> Entries(string constName)
    {
        Match block = Regex.Match(ReadThemeJs(), @"(?m)^export\s+const\s+" + constName + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(block.Success, $"{ThemeJsRelativePath}: could not find a flat object literal 'export const {constName} = {{ ... }};'.");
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
            Assert.True(m.Success, $"{ThemeJsRelativePath}: {constName} entry '{entry}' is not a 'key: <number>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{ThemeJsRelativePath}: {constName}.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{ThemeJsRelativePath}: {constName} is empty.");
        return result;
    }

    private static void AssertMirrors(string constName, Type type, Func<FieldInfo, bool> include, int expectedCount)
    {
        Dictionary<string, FieldInfo> cs = type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(float) && include(f))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.True(cs.Count == expectedCount,
            $"{type.Name} has {cs.Count} mirrored float consts [{string.Join(", ", cs.Keys)}], the sync table lists {expectedCount}; update the table / {constName}.");

        List<KeyValuePair<string, string>> js = Entries(constName);
        string[] jsKeys = js.Select(e => Pascal(e.Key)).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        string[] csKeys = cs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.True(jsKeys.SequenceEqual(csKeys),
            $"{ThemeJsRelativePath}: {constName} keys [{string.Join(", ", jsKeys)}] differ from the {type.Name} consts [{string.Join(", ", csKeys)}].");

        foreach ((string key, string raw) in js)
        {
            float expected = (float)cs[Pascal(key)].GetRawConstantValue()!;
            Assert.True(float.Parse(raw, CultureInfo.InvariantCulture) == expected,
                $"{ThemeJsRelativePath}: {constName}.{key} = {raw} but {type.Name}.{Pascal(key)} = {expected.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    [Fact]
    public void ItemStates_MatchesUixItemStatesConsts()
        => AssertMirrors("ITEM_STATES", typeof(UixItemStates), _ => true, 2);

    [Fact]
    public void FormDisabled_MatchesUixFormStylesDisabledConsts()
        => AssertMirrors("FORM_DISABLED", typeof(UixFormStyles), f => f.Name.StartsWith("Disabled", StringComparison.Ordinal), 3);

    [Fact]
    public void ListRow_MatchesRowFillConsts()
    {
        Dictionary<string, float> js = Entries("LIST_ROW").ToDictionary(e => e.Key, e => float.Parse(e.Value, CultureInfo.InvariantCulture));
        Assert.Equal(3, js.Count);
        Assert.Equal(UixSelectionStyles.ItemHoverLighten, js["itemHoverLighten"]);
        Assert.Equal(UixVanillaControlStyles.OptionSelectedTint, js["optionSelectedTint"]);
        Assert.Equal(UixVanillaControlStyles.OptionSelectedHoverTint, js["optionSelectedHoverTint"]);
    }

    [Fact]
    public void ControlsCss_RowsUseTheMirroredFills()
    {
        string css = File.ReadAllText(Path.Combine(FindRepoRoot(), "playground", "css", "controls.css")).Replace("\r\n", "\n");
        foreach (string name in new[] { "hover", "pressed", "selected", "selected-hover" })
        {
            Assert.Contains($"v['--uix-row-{name}']", ReadThemeJs());
            Assert.Contains($"background: var(--uix-row-{name});", css);
        }
        Match rule = Regex.Match(css, @"(?m)^\.uix-iface-vdrop__option:is\(:hover[^{]*\{(?<body>[^}]*)\}");
        Assert.True(rule.Success, "controls.css: no hover rule for .uix-iface-vdrop__option.");
        Assert.DoesNotContain("filter", rule.Groups["body"].Value);
    }

    [Fact]
    public void ButtonStyles_GhostDisabled_UsesFormDisabledMuted()
    {
        // The playground ghost disabled state takes its opacity from the mirror, not a literal (CO-04).
        Assert.Contains("opacity: FORM_DISABLED.disabledMutedOpacity", ReadThemeJs());
    }
}
