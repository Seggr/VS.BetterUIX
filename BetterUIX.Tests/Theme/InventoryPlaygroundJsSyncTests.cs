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
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the inventory controls (no Node): every constant in <c>playground/js/inventory.js</c>
/// (slot grid, slot styles, hotbar, choice grid, waypoint cells, vanilla UI switches) must equal its C# counterpart.
/// Parses only flat <c>export const NAME = { key: value, ... };</c> literals, so a missing block, a missing / extra key
/// or a changed JS shape fails loudly instead of silently passing.
/// </summary>
public class InventoryPlaygroundJsSyncTests
{
    private const string InventoryJsRelativePath = "playground/js/inventory.js";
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
        throw new InvalidOperationException(
            $"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string ReadPlaygroundFile(params string[] parts)
    {
        string path = Path.Combine(new[] { FindRepoRoot(), "playground" }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing playground/{string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string ReadInventoryJs() => ReadPlaygroundFile("js", "inventory.js");

    /// <summary>Body of <c>export const {name} = { ... };</c> (a flat object literal, no nested braces).</summary>
    private static string ObjectLiteralBody(string name)
    {
        Match m = Regex.Match(ReadInventoryJs(),
            @"(?m)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(m.Success, $"{InventoryJsRelativePath}: could not find a flat object literal 'export const {name} = {{ ... }};'.");
        return m.Groups["body"].Value;
    }

    /// <summary>
    /// <c>key: value</c> pairs of a flat object literal, in source order. Comments are stripped first; every
    /// non-blank entry must match <paramref name="valuePattern"/> (no silently skipped entries) and keys are unique.
    /// </summary>
    private static List<KeyValuePair<string, string>> Entries(string name, string valuePattern)
    {
        string body = ObjectLiteralBody(name);
        body = Regex.Replace(body, @"/\*.*?\*/", "", RegexOptions.Singleline);
        body = Regex.Replace(body, @"//[^\n]*", "");
        var result = new List<KeyValuePair<string, string>>();
        foreach (string raw in body.Split(','))
        {
            string entry = raw.Trim();
            if (entry.Length == 0)
            {
                continue;
            }
            Match m = Regex.Match(entry, @"^(?<key>[A-Za-z_]\w*)\s*:\s*(?<value>" + valuePattern + @")$");
            Assert.True(m.Success, $"{InventoryJsRelativePath}: {name} entry '{entry}' is not a 'key: <{valuePattern}>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{InventoryJsRelativePath}: {name}.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{InventoryJsRelativePath}: {name} is empty.");
        return result;
    }

    private static Dictionary<string, string> EntryMap(string name, string valuePattern)
        => Entries(name, valuePattern).ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    /// <summary><c>text-muted</c> -> <c>TextMuted</c>.</summary>
    private static string PascalFromKebab(string kebab)
        => string.Concat(kebab.Split('-').Select(Pascal));

    private static string Unquote(string raw) => raw.Trim('\'', '"');

    private static void AssertSameKeys(string jsName, IEnumerable<string> csNames, IEnumerable<string> jsKeys, string csSource)
    {
        var cs = new SortedSet<string>(csNames, StringComparer.Ordinal);
        var js = new SortedSet<string>(jsKeys.Select(Pascal), StringComparer.Ordinal);
        string[] missing = cs.Except(js).ToArray();
        string[] extra = js.Except(cs).ToArray();
        Assert.True(missing.Length == 0 && extra.Length == 0,
            $"{jsName} keys differ from {csSource}: missing in JS [{string.Join(", ", missing)}], " +
            $"not in C# [{string.Join(", ", extra)}].");
    }

    /// <summary>Public literal (const) numeric fields of <paramref name="type"/>, by name.</summary>
    private static Dictionary<string, FieldInfo> NumericConsts(Type type, params Type[] fieldTypes)
        => type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && fieldTypes.Contains(f.FieldType))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);

    /// <summary>Asserts the JS number equals the C# const, parsed in the C# field's own type.</summary>
    private static void AssertConstEquals(string jsName, string key, string raw, FieldInfo field)
    {
        object cs = field.GetRawConstantValue()!;
        string csText = Convert.ToString(cs, CultureInfo.InvariantCulture)!;
        bool equal = field.FieldType == typeof(float)
            ? float.Parse(raw, CultureInfo.InvariantCulture) == (float)cs
            : field.FieldType == typeof(double)
                ? double.Parse(raw, CultureInfo.InvariantCulture) == (double)cs
                : int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int i) && i == (int)cs;
        Assert.True(equal,
            $"{jsName}.{key} = {raw} but {field.DeclaringType!.Name}.{field.Name} ({field.FieldType.Name}) = {csText}.");
    }

    private static void AssertConstBlock(string jsName, Type csType, params Type[] fieldTypes)
    {
        List<KeyValuePair<string, string>> js = Entries(jsName, NumberPattern);
        Dictionary<string, FieldInfo> cs = NumericConsts(csType, fieldTypes);
        Assert.NotEmpty(cs);
        AssertSameKeys(jsName, cs.Keys, js.Select(e => e.Key), $"the public consts of {csType.Name}");
        foreach ((string key, string raw) in js)
        {
            AssertConstEquals(jsName, key, raw, cs[Pascal(key)]);
        }
    }

    // ---------- Slot grid / slot styles ----------

    [Fact]
    public void SlotGrid_MatchesUixSlotGridLayout()
    {
        AssertConstBlock("SLOT_GRID", typeof(UixSlotGridLayout), typeof(double), typeof(float), typeof(int));
    }

    [Fact]
    public void SlotGrid_HasExpectedConsts()
    {
        // Pins the hand-over's list so a const removed from C# (and JS) does not go unnoticed.
        Assert.Equal(
            new[] { "DefaultMaxVisibleRows", "ItemSize", "Pitch", "SlotPadding", "SlotSize" },
            NumericConsts(typeof(UixSlotGridLayout), typeof(double), typeof(float), typeof(int)).Keys.OrderBy(k => k, StringComparer.Ordinal));
    }

    [Fact]
    public void SlotStyle_MatchesUixSlotStylesFloatConsts()
    {
        AssertConstBlock("SLOT_STYLE", typeof(UixSlotStyles), typeof(float));
    }

    [Fact]
    public void SlotStyles_RecipeConsts_KeepPreviousLiterals()
    {
        Assert.Equal(0.35f, UixSlotStyles.WellTopMix);
        Assert.Equal(0.15f, UixSlotStyles.HoverDarken);
        Assert.Equal(0.25f, UixSlotStyles.HighlightMix);
    }

    private static UixTheme DistinctTheme()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColorTokens c = theme.Colors;
        UixColor[] tokens = { c.Border, c.TextMuted, c.Primary, c.FocusRing };
        Assert.Equal(tokens.Length, tokens.Distinct().Count()); // otherwise the border check could not tell tokens apart
        return theme;
    }

    private static UixSlotState StateFromJsKey(string key)
    {
        Assert.True(Enum.TryParse(Pascal(key), ignoreCase: false, out UixSlotState state),
            $"{InventoryJsRelativePath}: '{key}' is not a UixSlotState.");
        return state;
    }

    [Fact]
    public void SlotStateBorder_MatchesResolveBorderColour()
    {
        UixTheme theme = DistinctTheme();
        List<KeyValuePair<string, string>> js = Entries("SLOT_STATE_BORDER", @"'[a-z-]+'");
        AssertSameKeys("SLOT_STATE_BORDER", Enum.GetNames<UixSlotState>(), js.Select(e => e.Key), "UixSlotState");

        foreach ((string key, string raw) in js)
        {
            string token = Unquote(raw);
            PropertyInfo? prop = typeof(UixColorTokens).GetProperty(PascalFromKebab(token));
            Assert.True(prop is not null && prop.PropertyType == typeof(UixColor),
                $"SLOT_STATE_BORDER.{key} = '{token}' is not a UixColorTokens colour.");
            UixColor expected = (UixColor)prop!.GetValue(theme.Colors)!;
            UixColor actual = UixSlotStyles.Resolve(theme, StateFromJsKey(key)).BorderColor;
            Assert.True(expected == actual,
                $"SLOT_STATE_BORDER.{key} = '{token}' ({expected.ToHex()}) but UixSlotStyles.Resolve uses {actual.ToHex()}.");
        }
    }

    [Fact]
    public void SlotStateBorderWidth_MatchesResolve()
    {
        UixTheme theme = DistinctTheme();
        List<KeyValuePair<string, string>> js = Entries("SLOT_STATE_BORDER_WIDTH", NumberPattern);
        AssertSameKeys("SLOT_STATE_BORDER_WIDTH", Enum.GetNames<UixSlotState>(), js.Select(e => e.Key), "UixSlotState");

        foreach ((string key, string raw) in js)
        {
            float expected = UixSlotStyles.Resolve(theme, StateFromJsKey(key)).BorderWidth;
            Assert.True(float.Parse(raw, CultureInfo.InvariantCulture) == expected,
                $"SLOT_STATE_BORDER_WIDTH.{key} = {raw} but UixSlotStyles.Resolve gives {expected.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    /// <summary>The fill recipes of SLOT_STATE_FILL, computed in C# from the UixSlotStyles consts.</summary>
    private static (UixColor From, UixColor To) Recipe(string name, UixColorTokens c)
    {
        UixColor wellTop = c.Background.Mix(c.SurfaceRaised, UixSlotStyles.WellTopMix).WithAlpha(UixSlotStyles.WellAlpha);
        UixColor wellBottom = c.Background.WithAlpha(UixSlotStyles.WellAlpha);
        return name switch
        {
            "well" => (wellTop, wellBottom),
            "raised" => (c.SurfaceRaised.WithAlpha(UixSlotStyles.WellAlpha),
                c.SurfaceRaised.Darken(UixSlotStyles.HoverDarken).WithAlpha(UixSlotStyles.WellAlpha)),
            "well-primary" => (wellTop.Mix(c.Primary, UixSlotStyles.HighlightMix).WithAlpha(UixSlotStyles.WellAlpha),
                wellBottom.Mix(c.Primary, UixSlotStyles.HighlightMix).WithAlpha(UixSlotStyles.WellAlpha)),
            _ => throw new Xunit.Sdk.XunitException($"SLOT_STATE_FILL uses unknown recipe '{name}' (known: well, raised, well-primary)."),
        };
    }

    [Fact]
    public void SlotStateFill_RecipesMatchResolve()
    {
        UixTheme theme = DistinctTheme();
        List<KeyValuePair<string, string>> js = Entries("SLOT_STATE_FILL", @"'[a-z-]+'");
        AssertSameKeys("SLOT_STATE_FILL", Enum.GetNames<UixSlotState>(), js.Select(e => e.Key), "UixSlotState");

        // The recipes must differ in this theme, or a wrong recipe name could still pass.
        string[] names = { "well", "raised", "well-primary" };
        Assert.Equal(names.Length, names.Select(n => Recipe(n, theme.Colors)).Distinct().Count());

        foreach ((string key, string raw) in js)
        {
            string recipe = Unquote(raw);
            (UixColor from, UixColor to) = Recipe(recipe, theme.Colors);
            UixVisual v = UixSlotStyles.Resolve(theme, StateFromJsKey(key));
            Assert.True(from == v.FillFrom && to == v.FillTo,
                $"SLOT_STATE_FILL.{key} = '{recipe}' ({from.ToHex()} -> {to.ToHex()}) but UixSlotStyles.Resolve fills " +
                $"{v.FillFrom.ToHex()} -> {v.FillTo.ToHex()}.");
        }
    }

    // ---------- Hotbar ----------

    [Fact]
    public void HotbarLayout_MatchesUixHotbarLayoutConsts()
    {
        Assert.Equal(24, NumericConsts(typeof(UixHotbarLayout), typeof(int), typeof(float), typeof(double)).Count);
        AssertConstBlock("HOTBAR_LAYOUT", typeof(UixHotbarLayout), typeof(int), typeof(float), typeof(double));
    }

    [Fact]
    public void HotbarPanel_MatchesUixHotbarStylesPanel()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Dictionary<string, string> js = EntryMap("HOTBAR_PANEL", @"'[a-z]+'|" + NumberPattern);
        Assert.Equal(new[] { "elevation", "radius" }, js.Keys.OrderBy(k => k, StringComparer.Ordinal));

        UixVisual panel = UixHotbarStyles.Panel(theme);
        string radiusToken = Unquote(js["radius"]);
        Assert.True(Enum.TryParse(Pascal(radiusToken), ignoreCase: false, out UixRadius radius),
            $"HOTBAR_PANEL.radius = '{radiusToken}' is not a UixRadius token.");
        // Radii must be distinct in this theme so a wrong token cannot pass by coincidence.
        Assert.Equal(1, new[] { UixRadius.Sm, UixRadius.Md, UixRadius.Lg, UixRadius.Full }.Count(r => theme.Radii.Get(r) == panel.Radius));
        Assert.True(theme.Radii.Get(radius) == panel.Radius,
            $"HOTBAR_PANEL.radius = '{radiusToken}' ({theme.Radii.Get(radius)}) but UixHotbarStyles.Panel radius = {panel.Radius}.");

        float elevation = float.Parse(js["elevation"], CultureInfo.InvariantCulture);
        Assert.True(elevation == panel.Elevation,
            $"HOTBAR_PANEL.elevation = {js["elevation"]} but UixHotbarStyles.Panel elevation = {panel.Elevation}.");
    }

    // ---------- Choice grid / waypoint cells ----------

    [Fact]
    public void SlotTag_MatchesUixSlotTagLayout()
    {
        AssertConstBlock("SLOT_TAG", typeof(UixSlotTagLayout), typeof(float));
    }

    /// <summary>The slot tag icon is on the icon scale (xs 12, TY-09) on both sides.</summary>
    [Fact]
    public void SlotTag_IconSize_IsIconScaleXs()
    {
        Assert.Equal(12f, UixSlotTagLayout.IconSize);
        Assert.Equal(UixIconScale.Xs, UixSlotTagLayout.IconSize);
        Assert.Equal("12", EntryMap("SLOT_TAG", NumberPattern)["iconSize"]);
    }

    /// <summary>The slot tag text is 12 on both sides (was 10).</summary>
    [Fact]
    public void SlotTag_FontSize_Is12()
    {
        Assert.Equal(12f, UixSlotTagLayout.FontSize);
        Assert.Equal("12", EntryMap("SLOT_TAG", NumberPattern)["fontSize"]);
    }

    [Fact]
    public void ChoiceGrid_MatchesUixChoiceGridFloatConsts()
    {
        AssertConstBlock("CHOICE_GRID", typeof(UixChoiceGrid), typeof(float));
    }

    [Fact]
    public void WaypointCells_MatchUixWaypointDialogLayout()
    {
        List<KeyValuePair<string, string>> js = Entries("WAYPOINT_CELLS", NumberPattern);
        Assert.Equal(new[] { "colorCell", "colorGap", "iconCell", "iconGap" }, js.Select(e => e.Key).OrderBy(k => k, StringComparer.Ordinal));
        Dictionary<string, FieldInfo> cs = NumericConsts(typeof(UixWaypointDialogLayout), typeof(float), typeof(double), typeof(int));
        foreach ((string key, string raw) in js)
        {
            Assert.True(cs.TryGetValue(Pascal(key), out FieldInfo? field),
                $"WAYPOINT_CELLS.{key} has no UixWaypointDialogLayout.{Pascal(key)} const.");
            AssertConstEquals("WAYPOINT_CELLS", key, raw, field!);
        }
    }

    // ---------- Vanilla UI switches ----------

    [Fact]
    public void VanillaUiSwitches_MatchConfigKeysOrderAndDefaults()
    {
        List<KeyValuePair<string, string>> js = Entries("VANILLA_UI_SWITCHES", "true|false");
        Assert.Equal(UixVanillaUiConfigJson.Keys, js.Select(e => Pascal(e.Key)).ToArray());

        foreach ((string key, string raw) in js)
        {
            PropertyInfo? prop = typeof(UixVanillaUiConfig).GetProperty(Pascal(key));
            Assert.True(prop is not null && prop.PropertyType == typeof(bool),
                $"VANILLA_UI_SWITCHES.{key} has no bool UixVanillaUiConfig.{Pascal(key)} property.");
            bool expected = (bool)prop!.GetValue(UixVanillaUiConfig.Default)!;
            Assert.True(bool.Parse(raw) == expected,
                $"VANILLA_UI_SWITCHES.{key} = {raw} but UixVanillaUiConfig.Default.{Pascal(key)} = {expected.ToString().ToLowerInvariant()}.");
        }
    }

    // ---------- Scalars and the unsynced-block guard (PG-04) ----------

    /// <summary>SLOT_TINTED_CLASS (a string scalar) = <see cref="UixSlotStyles.TintedClass"/>.</summary>
    [Fact]
    public void SlotTintedClass_MatchesUixSlotStylesTintedClass()
    {
        Match m = Regex.Match(ReadInventoryJs(), @"(?m)^export\s+const\s+SLOT_TINTED_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InventoryJsRelativePath}: could not find \"export const SLOT_TINTED_CLASS = '...';\".");
        Assert.Equal(UixSlotStyles.TintedClass, m.Groups["v"].Value);
        Assert.Equal("slot.tinted", m.Groups["v"].Value);
    }

    /// <summary>SLOT_CLASS (a string scalar) = <see cref="UixSlotStyles.ClassName"/>.</summary>
    [Fact]
    public void SlotClass_MatchesUixSlotStylesClassName()
    {
        Match m = Regex.Match(ReadInventoryJs(), @"(?m)^export\s+const\s+SLOT_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InventoryJsRelativePath}: could not find \"export const SLOT_CLASS = '...';\".");
        Assert.Equal(UixSlotStyles.ClassName, m.Groups["v"].Value);
        Assert.Equal("slot", m.Groups["v"].Value);
    }

    /// <summary>SLOT_SELECTED_CLASS (a string scalar) = <see cref="UixSlotStyles.SelectedClass"/>.</summary>
    [Fact]
    public void SlotSelectedClass_MatchesUixSlotStylesSelectedClass()
    {
        Match m = Regex.Match(ReadInventoryJs(), @"(?m)^export\s+const\s+SLOT_SELECTED_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InventoryJsRelativePath}: could not find \"export const SLOT_SELECTED_CLASS = '...';\".");
        Assert.Equal(UixSlotStyles.SelectedClass, m.Groups["v"].Value);
        Assert.Equal("slot.selected", m.Groups["v"].Value);
    }

    /// <summary>SLOT_STATES is derived (Object.keys(SLOT_STATE_BORDER), whose keys are pinned to UixSlotState above), not a literal.</summary>
    [Fact]
    public void SlotStates_IsDerivedFromSlotStateBorder()
        => Assert.Matches(@"(?m)^export\s+const\s+SLOT_STATES\s*=\s*Object\.keys\(\s*SLOT_STATE_BORDER\s*\)\s*;", ReadInventoryJs());

    [Fact]
    public void InventoryJs_HasNoUnsyncedConstBlocks()
        => MainMenuPlaygroundJsSyncTests.AssertNoUnsyncedBlocks("inventory.js",
            new[]
            {
                "SLOT_GRID", "SLOT_STYLE", "SLOT_STATE_BORDER", "SLOT_STATE_BORDER_WIDTH", "SLOT_STATE_FILL", "HOTBAR_LAYOUT", "HOTBAR_PANEL",
                "CHOICE_GRID", "WAYPOINT_CELLS", "SLOT_TAG", "VANILLA_UI_SWITCHES", "SLOT_TINTED_CLASS", "SLOT_CLASS",
                "SLOT_SELECTED_CLASS",
            },
            // Intentionally unsynced: SLOT_STATES is derived from SLOT_STATE_BORDER's keys (no literal; pinned by
            // SlotStates_IsDerivedFromSlotStateBorder and SlotStateBorder_MatchesResolveBorderColour).
            new[] { "SLOT_STATES" });

    // ---------- Wiring (CSS / theme.js take the values from inventory.js) ----------

    [Fact]
    public void ThemeJs_TakesSlotValuesFromInventoryJs()
    {
        string theme = ReadPlaygroundFile("js", "theme.js");
        Match import = Regex.Match(theme, @"import\s*\{(?<names>[^}]*)\}\s*from\s*'\./inventory\.js'");
        Assert.True(import.Success, "playground/js/theme.js does not import from './inventory.js'.");
        string[] names = import.Groups["names"].Value.Split(',').Select(n => n.Trim()).ToArray();
        Assert.Contains("SLOT_GRID", names);
        Assert.Contains("slotStyles", names);
        Assert.Contains("--uix-slot-size", theme);
    }

    [Fact]
    public void ControlsCss_SlotRulesUseThemeVariables()
    {
        string css = ReadPlaygroundFile("css", "controls.css");
        Assert.Contains("var(--uix-slot-size)", css);
        foreach (string state in new[] { "normal", "hover", "highlighted", "selected" })
        {
            Assert.Contains($"var(--uix-slot-{state}-from)", css);
            Assert.Contains($"var(--uix-slot-{state}-border)", css);
        }
        // The slot size must come from the variable (C# UixSlotGridLayout.SlotSize), not a hard-coded px.
        Assert.DoesNotMatch(@"\.uix-slot\s*\{[^}]*width:\s*48px", css);
    }
}
