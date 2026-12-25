using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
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

    /// <summary>Row fill variable to the <c>rowFills</c> field it is written from and that field's formula (the C# class states).</summary>
    private static readonly (string Variable, string Field, string Formula)[] RowFills =
    {
        ("--uix-row-hover", "hover", "C.lighten(C.parseHex(theme.colors['surface-raised']), LIST_ROW.itemHoverLighten)"),
        ("--uix-row-pressed", "pressed", "C.darken(hover, ITEM_STATES.pressDarken)"),
        ("--uix-row-selected", "selected", "C.multiplyAlpha(primary, LIST_ROW.optionSelectedTint)"),
        ("--uix-row-selected-hover", "selectedHover", "C.mix(hover, primary, LIST_ROW.optionSelectedHoverTint)"),
        ("--uix-row-wash", "wash", "C.withAlpha(C.WHITE, LIST_ROW.itemHoverLighten)"),
    };

    [Fact]
    public void RowFillVariables_AreAssignedFromTheirFill()
    {
        string js = ReadThemeJs();
        Dictionary<string, string> assigned = Regex.Matches(js, @"v\['(?<name>--uix-row-[\w-]+)'\]\s*=\s*(?<value>[^;]+);")
            .ToDictionary(m => m.Groups["name"].Value, m => m.Groups["value"].Value.Trim(), StringComparer.Ordinal);
        Assert.Equal(
            RowFills.ToDictionary(f => f.Variable, f => $"C.toHex(row.{f.Field})").OrderBy(p => p.Key, StringComparer.Ordinal),
            assigned.OrderBy(p => p.Key, StringComparer.Ordinal));

        Match fills = Regex.Match(js, @"export function rowFills\(theme\) \{(?<body>.*?)\n\}", RegexOptions.Singleline);
        Assert.True(fills.Success, $"{ThemeJsRelativePath}: no rowFills(theme).");
        string body = fills.Groups["body"].Value;
        Assert.Contains("const primary = C.parseHex(theme.colors.primary);", body);
        foreach ((string _, string field, string formula) in RowFills)
        {
            Assert.Contains(field == "hover" ? $"const hover = {formula};" : $"\n    {field}: {formula},", body);
        }
    }

    /// <summary>controls.css rules (comments stripped): one entry per selector of the selector list, white space collapsed, with its body.</summary>
    private static List<(string Selector, string Body)> ControlsCssRules()
    {
        string css = File.ReadAllText(Path.Combine(FindRepoRoot(), "playground", "css", "controls.css"));
        css = Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);
        var rules = new List<(string, string)>();
        foreach (Match m in Regex.Matches(css, @"(?<selectors>[^{};]+)\{(?<body>[^{}]*)\}"))
        {
            // Commas inside :is(...) / :not(...) do not separate selectors.
            foreach (string selector in Regex.Split(m.Groups["selectors"].Value, @",(?![^(]*\))"))
            {
                rules.Add((Regex.Replace(selector, @"\s+", " ").Trim(), m.Groups["body"].Value));
            }
        }
        return rules;
    }

    /// <summary>Which rule uses which row fill, both ways: a swapped, missing or additional rule fails.</summary>
    [Fact]
    public void ControlsCss_RowsUseTheMirroredFills()
    {
        const string option = ".uix-iface-vdrop__option";
        const string selected = ":not([data-multi]) > .uix-iface-vdrop__menu > .uix-iface-vdrop__option[aria-selected=\"true\"]";
        const string hovered = ":is(:hover, .is-active):not([aria-disabled=\"true\"])";
        string[] expected =
        {
            ".uix-menu__item:hover:not([aria-disabled=\"true\"]) = --uix-row-hover",
            ".uix-menu__item.is-active = --uix-row-hover",
            ".uix-menu__item:focus-visible = --uix-row-hover",
            ".uix-menu__item:active:not([aria-disabled=\"true\"]) = --uix-row-pressed",
            option + hovered + " = --uix-row-hover",
            option + ":active:not([aria-disabled=\"true\"]) = --uix-row-selected",
            selected + " = --uix-row-selected",
            selected + hovered + " = --uix-row-selected-hover",
            ".uix-iface-sidebar__header:is(:hover, .is-hover) = --uix-row-wash",
            ".uix-iface-sidebar__row:is(:hover, .is-hover) = --uix-row-wash",
        };
        List<(string Selector, string Body)> rules = ControlsCssRules();
        string[] actual = rules
            .Select(r => (r.Selector, Fill: Regex.Match(r.Body, @"background:\s*var\((?<name>--uix-row-[\w-]+)\)")))
            .Where(r => r.Fill.Success)
            .Select(r => $"{r.Selector} = {r.Fill.Groups["name"].Value}")
            .ToArray();
        Assert.Equal(expected.OrderBy(s => s, StringComparer.Ordinal), actual.OrderBy(s => s, StringComparer.Ordinal));

        // Same specificity: the Active look (what the style exporter reads) has to come after the hover look.
        Assert.True(Array.IndexOf(actual, expected[5]) > Array.IndexOf(actual, expected[4]), "controls.css: the option's :active rule must follow its hover rule.");
        Assert.All(rules.Where(r => r.Selector.StartsWith(option, StringComparison.Ordinal)), r => Assert.DoesNotContain("filter", r.Body));
    }

    /// <summary>
    /// <c>map.sidebar.row</c> (<see cref="UixMapSidebarStyles"/>): muted text at rest, the text colour on hover and for a layer that
    /// is on, and only the panel surface is see-through (<see cref="UixMapSidebarLayout.PanelOpacity"/>), not the rows and texts on it.
    /// </summary>
    [Fact]
    public void ControlsCss_MapSidebar_ComposesLikeTheGame()
    {
        List<(string Selector, string Body)> rules = ControlsCssRules();
        (string Selector, string Body)[] hover = rules.Where(r => r.Selector.StartsWith(".uix-iface-sidebar__", StringComparison.Ordinal)
            && r.Body.Contains("var(--uix-row-wash)", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, hover.Length);
        Assert.All(hover, r => Assert.Contains("color: var(--uix-color-text);", r.Body));

        string[] TextColors(string selector) => rules.Where(r => r.Selector == selector)
            .SelectMany(r => Regex.Matches(r.Body, @"(?<![\w-])color:\s*(?<value>[^;]+);")).Select(m => m.Groups["value"].Value).ToArray();
        Assert.Equal(new[] { "var(--uix-color-text-muted)" }, TextColors(".uix-iface-sidebar__header"));
        Assert.Equal(new[] { "var(--uix-color-text-muted)" }, TextColors(".uix-iface-sidebar__row"));
        Assert.Equal(new[] { "var(--uix-color-text)" }, TextColors(".uix-iface-sidebar__row[aria-checked=\"true\"]"));

        (string Selector, string Body)[] faded = rules.Where(r => r.Selector.StartsWith(".uix-iface-sidebar", StringComparison.Ordinal)
            && Regex.IsMatch(r.Body, @"(?<![\w-])opacity\s*:")).ToArray();
        (string selector, string body) = Assert.Single(faded);
        Assert.Equal(".uix-iface-sidebar::before", selector);
        Assert.Contains($"opacity: {UixMapSidebarLayout.PanelOpacity.ToString(CultureInfo.InvariantCulture)};", body);

        string js = File.ReadAllText(Path.Combine(FindRepoRoot(), "playground", "js", "views", "interfaces.js"));
        Assert.Contains($"class=\"uix-iface-sidebar__header\" data-uix-style=\"{UixMapSidebarStyles.RowClass}\"", js);
        // Not on a layer that is on: the exporter would write its text colour as the class's rest colour.
        Assert.Contains($"class=\"uix-iface-sidebar__row\"${{on ? '' : ' data-uix-style=\"{UixMapSidebarStyles.RowClass}\"'}} role=", js);
    }

    /// <summary>Every state that gives a menu row the neutral hover fill gives a danger row its danger fill.</summary>
    [Fact]
    public void ControlsCss_DangerRows_OverrideEveryHighlightState()
    {
        string[] danger = ControlsCssRules()
            .Where(r => r.Selector.StartsWith(".uix-menu__item--danger", StringComparison.Ordinal)
                && r.Body.Contains("background: color-mix(in srgb, var(--uix-color-danger) 18%, transparent)", StringComparison.Ordinal))
            .Select(r => r.Selector).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[]
        {
            ".uix-menu__item--danger.is-active",
            ".uix-menu__item--danger:focus-visible",
            ".uix-menu__item--danger:hover:not([aria-disabled=\"true\"])",
        }, danger);
    }

    [Fact]
    public void ButtonStyles_GhostDisabled_UsesFormDisabledMuted()
    {
        // The playground ghost disabled state takes its opacity from the mirror, not a literal (CO-04).
        Assert.Contains("opacity: FORM_DISABLED.disabledMutedOpacity", ReadThemeJs());
    }
}
