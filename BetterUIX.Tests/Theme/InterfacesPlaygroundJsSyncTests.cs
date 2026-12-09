using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the Interfaces view (no Node): every constant block in <c>playground/js/interfaces.js</c>
/// (window shell, title bar + Movable switch, form switch, scrollbar, resize grip, slot grid / machine / selector /
/// waypoint dialogs, world map sizing / frame / layer sidebar, global restyle of vanilla elements) must equal its C# counterpart. Parses only flat
/// <c>export const NAME = { key: value, ... };</c> literals, so a missing block, a missing / extra key or a changed JS
/// shape fails loudly instead of silently passing. The JS function ports are not covered (no JS engine).
/// </summary>
[Collection(GlobalStateCollection.Name)] // reads GuiStyle.TitleBarHeight (a mutable static)
public class InterfacesPlaygroundJsSyncTests
{
    private const string InterfacesJsRelativePath = "playground/js/interfaces.js";
    private const string NumberPattern = @"-?[0-9]*\.?[0-9]+";
    private static readonly Type[] NumericTypes = { typeof(double), typeof(float), typeof(int) };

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

    private static string ReadRepoFile(params string[] parts)
    {
        string path = Path.Combine(new[] { FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string ReadInterfacesJs() => ReadRepoFile("playground", "js", "interfaces.js");

    /// <summary>Body of <c>export const {name} = { ... };</c> (a flat object literal, no nested braces).</summary>
    private static string ObjectLiteralBody(string name)
    {
        Match m = Regex.Match(ReadInterfacesJs(),
            @"(?m)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find a flat object literal 'export const {name} = {{ ... }};'.");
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
            Assert.True(m.Success, $"{InterfacesJsRelativePath}: {name} entry '{entry}' is not a 'key: <{valuePattern}>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{InterfacesJsRelativePath}: {name}.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{InterfacesJsRelativePath}: {name} is empty.");
        return result;
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    private static string Unquote(string raw) => raw.Trim('\'', '"');

    private static void AssertSameKeys(string jsName, IEnumerable<string> csNames, IEnumerable<string> jsKeys, string csSource)
    {
        var cs = new SortedSet<string>(csNames, StringComparer.Ordinal);
        var js = new SortedSet<string>(jsKeys.Select(Pascal), StringComparer.Ordinal);
        string[] missing = cs.Except(js).ToArray();
        string[] extra = js.Except(cs).ToArray();
        Assert.True(missing.Length == 0 && extra.Length == 0,
            $"{InterfacesJsRelativePath}: {jsName} keys differ from {csSource}: missing in JS [{string.Join(", ", missing)}], " +
            $"not in C# [{string.Join(", ", extra)}].");
    }

    /// <summary>Literal (const) numeric fields of <paramref name="type"/>, by name (public only unless <paramref name="flags"/> say otherwise).</summary>
    private static Dictionary<string, FieldInfo> NumericConsts(Type type, BindingFlags flags = BindingFlags.Public)
        => type.GetFields(flags | BindingFlags.Static)
            .Where(f => f.IsLiteral && NumericTypes.Contains(f.FieldType))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);

    private static bool NumberEquals(string raw, object cs)
        => cs switch
        {
            float f => float.Parse(raw, CultureInfo.InvariantCulture) == f,
            double d => double.Parse(raw, CultureInfo.InvariantCulture) == d,
            int i => int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int j) && j == i,
            _ => throw new Xunit.Sdk.XunitException($"Unsupported C# constant type {cs.GetType().Name}."),
        };

    /// <summary>Asserts the JS number equals the C# const, parsed in the C# field's own type.</summary>
    private static void AssertConstEquals(string jsName, string key, string raw, FieldInfo field)
    {
        object cs = field.GetRawConstantValue()!;
        Assert.True(NumberEquals(raw, cs),
            $"{InterfacesJsRelativePath}: {jsName}.{key} = {raw} but {field.DeclaringType!.Name}.{field.Name} ({field.FieldType.Name}) = " +
            $"{Convert.ToString(cs, CultureInfo.InvariantCulture)}.");
    }

    /// <summary>The JS block holds exactly the public numeric consts of <paramref name="csType"/>, each equal.</summary>
    private static void AssertConstBlock(string jsName, Type csType, int expectedCount)
    {
        List<KeyValuePair<string, string>> js = Entries(jsName, NumberPattern);
        Dictionary<string, FieldInfo> cs = NumericConsts(csType);
        Assert.True(cs.Count == expectedCount,
            $"{csType.Name} has {cs.Count} public numeric consts, the sync table lists {expectedCount} " +
            $"([{string.Join(", ", cs.Keys.OrderBy(k => k, StringComparer.Ordinal))}]); update the table / {jsName}.");
        AssertSameKeys(jsName, cs.Keys, js.Select(e => e.Key), $"the public consts of {csType.Name}");
        foreach ((string key, string raw) in js)
        {
            AssertConstEquals(jsName, key, raw, cs[Pascal(key)]);
        }
    }

    /// <summary>The JS block holds exactly <paramref name="csNames"/> (a subset of <paramref name="csType"/>'s consts), each equal.</summary>
    private static void AssertConstSubset(string jsName, Type csType, params string[] csNames)
    {
        List<KeyValuePair<string, string>> js = Entries(jsName, NumberPattern);
        AssertSameKeys(jsName, csNames, js.Select(e => e.Key), $"the {csType.Name} subset [{string.Join(", ", csNames)}]");
        Dictionary<string, FieldInfo> cs = NumericConsts(csType);
        foreach ((string key, string raw) in js)
        {
            Assert.True(cs.TryGetValue(Pascal(key), out FieldInfo? field),
                $"{InterfacesJsRelativePath}: {jsName}.{key} has no public numeric const {csType.Name}.{Pascal(key)}.");
            AssertConstEquals(jsName, key, raw, field!);
        }
    }

    // ---------- Window shell / title bar ----------

    [Fact]
    public void DialogShell_MatchesUixDialogShellLayout()
    {
        AssertConstBlock("DIALOG_SHELL", typeof(UixDialogShellLayout), 5);
    }

    [Fact]
    public void TitleBar_MatchesModalPaddingAndVanillaTitleBarHeight()
    {
        Dictionary<string, string> js = Entries("TITLE_BAR", NumberPattern).ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        Assert.True(js.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(new[] { "titlePaddingLeft", "vanillaTitleBarHeight" }),
            $"{InterfacesJsRelativePath}: TITLE_BAR keys are [{string.Join(", ", js.Keys)}], expected [titlePaddingLeft, vanillaTitleBarHeight].");

        Assert.True(NumberEquals(js["titlePaddingLeft"], UixModalLayout.TitlePaddingLeft),
            $"{InterfacesJsRelativePath}: TITLE_BAR.titlePaddingLeft = {js["titlePaddingLeft"]} but UixModalLayout.TitlePaddingLeft = {UixModalLayout.TitlePaddingLeft}.");
        Assert.True(NumberEquals(js["vanillaTitleBarHeight"], GuiStyle.TitleBarHeight),
            $"{InterfacesJsRelativePath}: TITLE_BAR.vanillaTitleBarHeight = {js["vanillaTitleBarHeight"]} but GuiStyle.TitleBarHeight = {GuiStyle.TitleBarHeight}.");
    }

    [Fact]
    public void TitleBarSwitch_MatchesUixTitleBarMovableLayout()
    {
        List<KeyValuePair<string, string>> js = Entries("TITLE_BAR_SWITCH", NumberPattern + @"|'[^']*'");
        FieldInfo[] consts = typeof(UixTitleBarMovableLayout).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && (f.FieldType == typeof(float) || f.FieldType == typeof(string)))
            .ToArray();
        Assert.True(consts.Count(f => f.FieldType == typeof(float)) == 9,
            $"UixTitleBarMovableLayout has {consts.Count(f => f.FieldType == typeof(float))} float consts, the sync table lists 9.");
        AssertSameKeys("TITLE_BAR_SWITCH", consts.Select(f => f.Name), js.Select(e => e.Key), "the float + string consts of UixTitleBarMovableLayout");

        foreach ((string key, string raw) in js)
        {
            FieldInfo field = consts.Single(f => f.Name == Pascal(key));
            if (field.FieldType == typeof(string))
            {
                string cs = (string)field.GetRawConstantValue()!;
                Assert.True(raw.StartsWith('\'') && Unquote(raw) == cs,
                    $"{InterfacesJsRelativePath}: TITLE_BAR_SWITCH.{key} = {raw} but UixTitleBarMovableLayout.{field.Name} = \"{cs}\".");
            }
            else
            {
                Assert.False(raw.StartsWith('\''), $"{InterfacesJsRelativePath}: TITLE_BAR_SWITCH.{key} = {raw} must be a number.");
                AssertConstEquals("TITLE_BAR_SWITCH", key, raw, field);
            }
        }
    }

    // ---------- Form switch / scrollbar / resize grip ----------

    [Fact]
    public void FormSwitch_MatchesUixFormMetricsSubset()
    {
        AssertConstSubset("FORM_SWITCH", typeof(UixFormMetrics),
            "SwitchWidth", "SwitchHeight", "SwitchThumbSize", "SwitchThumbInset", "SwitchTravel");
    }

    [Fact]
    public void Scrollbar_MatchesUixScrollViewSubset()
    {
        AssertConstSubset("SCROLLBAR", typeof(UixScrollView), "ThumbWidth", "ThumbHoverWidth");
    }

    // ---------- Global restyle of vanilla elements (tier B) ----------

    [Fact]
    public void LegacyScrollbar_MatchesUixLegacyScrollbarLayout()
    {
        AssertConstBlock("LEGACY_SCROLLBAR", typeof(UixLegacyScrollbarLayout), 2);
    }

    [Fact]
    public void LegacyStyles_MatchesUixLegacyStyles()
    {
        AssertConstBlock("LEGACY_STYLES", typeof(UixLegacyStyles), 2);
    }

    [Fact]
    public void ControlsCss_HasLegacyRestyleRules()
    {
        Assert.Contains(".uix-iface-legacy-slot", ReadRepoFile("playground", "css", "controls.css"));
    }

    // ---------- HUD (batch 2) ----------

    [Fact]
    public void HudPanel_MatchesUixHudPanelStyles()
    {
        AssertConstBlock("HUD_PANEL", typeof(UixHudPanelStyles), 4);
    }

    [Fact]
    public void HudStatbar_MatchesUixStatbarLayout()
    {
        AssertConstBlock("HUD_STATBAR", typeof(UixStatbarLayout), 8);
    }

    [Fact]
    public void HudStatbarStyle_MatchesUixStatbarStyles()
    {
        AssertConstBlock("HUD_STATBAR_STYLE", typeof(UixStatbarStyles), 14);
    }

    [Fact]
    public void ItemTooltip_MatchesUixItemTooltipLayout()
    {
        AssertConstBlock("ITEM_TOOLTIP", typeof(UixItemTooltipLayout), 2);
    }

    [Fact]
    public void KeyHint_MatchesUixKeyHintLayout()
    {
        AssertConstBlock("KEY_HINT", typeof(UixKeyHintLayout), 6);
    }

    [Fact]
    public void IngameError_MatchesUixIngameErrorLayout()
    {
        AssertConstBlock("INGAME_ERROR", typeof(UixIngameErrorLayout), 10);
    }

    [Fact]
    public void IngameDiscovery_MatchesUixIngameDiscoveryLayout()
    {
        AssertConstBlock("INGAME_DISCOVERY", typeof(UixIngameDiscoveryLayout), 8);
    }

    [Fact]
    public void ControlsCss_HasHudRules()
    {
        Assert.Contains(".uix-iface-hud-bar", ReadRepoFile("playground", "css", "controls.css"));
    }

    /// <summary>
    /// <c>const float Name = value;</c> declarations of <paramref name="className"/> in a mod source file. The mod
    /// assembly (game-only references) is not loaded by the tests, so its consts are read from the C# source.
    /// </summary>
    private static Dictionary<string, string> SourceConsts(string relativePath, string className)
    {
        string source = ReadRepoFile(relativePath.Split('/'));
        Match cls = Regex.Match(source, @"(?m)^[^\n]*\bclass\s+" + Regex.Escape(className) + @"\b[^\n]*\n\{(?<body>.*?)\n\}", RegexOptions.Singleline);
        Assert.True(cls.Success, $"{relativePath}: could not find 'class {className}' (needed for the RESIZE_GRIP sync).");
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(cls.Groups["body"].Value, @"\bconst\s+(?<type>\w+)\s+(?<name>\w+)\s*=\s*(?<value>[^;]+);"))
        {
            string value = m.Groups["value"].Value.Trim();
            Match literal = Regex.Match(value, @"^(?<n>" + NumberPattern + @")[fFdD]?$");
            Assert.True(literal.Success,
                $"{relativePath}: {className}.{m.Groups["name"].Value} = '{value}' is not a plain numeric literal; the sync test cannot read it.");
            result.Add(m.Groups["name"].Value, literal.Groups["n"].Value);
        }
        return result;
    }

    [Fact]
    public void ResizeGrip_MatchesUixResizeGripSourceConsts()
    {
        const string path = "BetterUIX/Vanilla/SlotGridWindow.cs";
        Dictionary<string, string> cs = SourceConsts(path, "UixResizeGrip");
        Assert.True(cs.Count == 2, $"{path}: UixResizeGrip has {cs.Count} consts [{string.Join(", ", cs.Keys)}], the sync table lists 2 (DotSize, DotStep).");
        List<KeyValuePair<string, string>> js = Entries("RESIZE_GRIP", NumberPattern);
        AssertSameKeys("RESIZE_GRIP", cs.Keys, js.Select(e => e.Key), "the consts of BetterUIX.Vanilla.UixResizeGrip");
        foreach ((string key, string raw) in js)
        {
            string expected = cs[Pascal(key)];
            Assert.True(float.Parse(raw, CultureInfo.InvariantCulture) == float.Parse(expected, CultureInfo.InvariantCulture),
                $"{InterfacesJsRelativePath}: RESIZE_GRIP.{key} = {raw} but UixResizeGrip.{Pascal(key)} = {expected} ({path}).");
        }
    }

    // ---------- Replacement dialogs ----------

    [Fact]
    public void SlotGridDialog_MatchesUixSlotGridDialogLayout()
    {
        AssertConstBlock("SLOT_GRID_DIALOG", typeof(UixSlotGridDialogLayout), 11);
    }

    [Fact]
    public void MachineDialog_MatchesUixMachineDialogLayout()
    {
        AssertConstBlock("MACHINE_DIALOG", typeof(UixMachineDialogLayout), 25);
    }

    [Fact]
    public void SelectorDialog_MatchesUixSelectorDialogLayout()
    {
        AssertConstBlock("SELECTOR_DIALOG", typeof(UixSelectorDialogLayout), 17);
    }

    [Fact]
    public void WaypointDialog_MatchesUixWaypointDialogLayout()
    {
        AssertConstBlock("WAYPOINT_DIALOG", typeof(UixWaypointDialogLayout), 14);
    }

    [Fact]
    public void WaypointDialog_DialogWidthFollowsFromJsBlock()
    {
        // DialogWidth is a property (not mirrored): the JS view derives it as contentWidth + 2 * padding.
        Dictionary<string, string> js = Entries("WAYPOINT_DIALOG", NumberPattern).ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        double width = double.Parse(js["contentWidth"], CultureInfo.InvariantCulture) + 2 * double.Parse(js["padding"], CultureInfo.InvariantCulture);
        Assert.Equal(380d, UixWaypointDialogLayout.DialogWidth);
        Assert.True(width == UixWaypointDialogLayout.DialogWidth,
            $"{InterfacesJsRelativePath}: WAYPOINT_DIALOG.contentWidth + 2 * padding = {width} but UixWaypointDialogLayout.DialogWidth = {UixWaypointDialogLayout.DialogWidth}.");
    }

    // ---------- World map ----------

    [Fact]
    public void MapSizing_MatchesUixWorldMapSizing()
    {
        AssertConstBlock("MAP_SIZING", typeof(UixWorldMapSizing), 11);
    }

    [Fact]
    public void MapFrame_MatchesUixWorldMapFrameLayoutFloatConsts()
    {
        // String consts (composer keys, menu values) are excluded; the numeric consts are InsetOutset and VanillaCloseIconSize.
        AssertConstBlock("MAP_FRAME", typeof(UixWorldMapFrameLayout), 2);
    }

    [Fact]
    public void MapSidebar_MatchesUixMapSidebarLayout()
    {
        AssertConstBlock("MAP_SIDEBAR", typeof(UixMapSidebarLayout), 15);
    }

    // ---------- Core windows (inventory, character, death screen) ----------

    [Fact]
    public void InventoryDialog_MatchesUixInventoryDialogLayout()
    {
        AssertConstBlock("INVENTORY_DIALOG", typeof(UixInventoryDialogLayout), 13);
    }

    [Fact]
    public void CharacterDialog_MatchesUixCharacterDialogLayout()
    {
        AssertConstBlock("CHARACTER_DIALOG", typeof(UixCharacterDialogLayout), 9);
    }

    [Fact]
    public void CharacterStatsDrawer_MatchesUixCharacterStatsDrawerLayout()
    {
        AssertConstBlock("CHARACTER_STATS_DRAWER", typeof(UixCharacterStatsDrawerLayout), 12);
    }

    /// <summary>CLOSE_BUTTON = the 4 public float consts of <see cref="UixCloseButtonStyles"/> (size 28, compact 20, icon 14, min hit 24).</summary>
    [Fact]
    public void CloseButton_MatchesUixCloseButtonStyles()
    {
        AssertConstBlock("CLOSE_BUTTON", typeof(UixCloseButtonStyles), 4);
    }

    [Fact]
    public void CharacterEnvironment_MatchesUixCharacterEnvironmentLayout()
    {
        AssertConstBlock("CHARACTER_ENVIRONMENT", typeof(UixCharacterEnvironmentLayout), 7);
    }

    [Fact]
    public void NutritionBar_MatchesUixNutritionBarLayout()
    {
        AssertConstBlock("NUTRITION_BAR", typeof(UixNutritionBarLayout), 8);
    }

    [Fact]
    public void NutritionBarStyle_MatchesUixNutritionBarStyles()
    {
        AssertConstBlock("NUTRITION_BAR_STYLE", typeof(UixNutritionBarStyles), 7);
    }

    /// <summary>NUTRITION_CATEGORIES (a string array) = the <see cref="UixNutritionCategory"/> names lower-cased, in enum order.</summary>
    [Fact]
    public void NutritionCategories_MatchUixNutritionCategoryInOrder()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+NUTRITION_CATEGORIES\s*=\s*\[(?<body>[^\]]*)\]\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export const NUTRITION_CATEGORIES = [ ... ];'.");
        string[] entries = m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        Assert.All(entries, e => Assert.Matches(@"^'[a-z]+'$", e));
        string[] expected = Enum.GetNames<UixNutritionCategory>().Select(n => n.ToLowerInvariant()).ToArray();
        Assert.Equal(5, expected.Length);
        Assert.Equal(expected, entries.Select(Unquote).ToArray());
    }

    [Fact]
    public void MainMenu_MatchesUixMainMenuLayout()
    {
        AssertConstBlock("MAIN_MENU", typeof(UixMainMenuLayout), 7);
    }

    [Fact]
    public void MainMenuScreen_MatchesUixMainMenuScreenLayout()
    {
        AssertConstBlock("MAIN_MENU_SCREEN", typeof(UixMainMenuScreenLayout), 22);
    }

    /// <summary>The bar text keeps vanilla's detail size (§6 exception, PG-01): BarFontSize 14 == GuiStyle.DetailFontSize.</summary>
    [Fact]
    public void MainMenuScreen_BarFontSize_IsVanillaDetailFontSize()
    {
        Assert.Equal(14f, UixMainMenuScreenLayout.BarFontSize);
        Assert.Equal((double)UixMainMenuScreenLayout.BarFontSize, (double)GuiStyle.DetailFontSize);
        Assert.Equal("14", Entries("MAIN_MENU_SCREEN", NumberPattern).Single(e => e.Key == "barFontSize").Value);
    }

    /// <summary>The greeting padding is the box's spare width split evenly (GreetingWidth = 450 text + 2 x GreetingPadding).</summary>
    [Fact]
    public void MainMenuScreen_GreetingPadding_IsHalfTheSpareGreetingWidth()
    {
        Assert.Equal(20f, UixMainMenuScreenLayout.GreetingPadding);
        Assert.Equal(UixMainMenuScreenLayout.GreetingWidth, 450f + 2f * UixMainMenuScreenLayout.GreetingPadding);
    }

    /// <summary>
    /// mainMenuBarStyle (PG-01) draws the bar like C# MainMenuBarElement: text MAIN_MENU_SCREEN.barFontSize x s and a line(1, s) top
    /// border; every playground uix-mainmenu__bar uses it and none carries the old 13 px text.
    /// </summary>
    [Fact]
    public void MainMenuBarStyle_JsPort_UsesBarFontSizeAndLine_EveryBarUsesIt()
    {
        string body = JsFunctionBody("mainMenuBarStyle");
        AssertJsContains("mainMenuBarStyle", body, "const M = MAIN_MENU_SCREEN;", "font-size:${M.barFontSize * s}px;", "border-top:${line(1, s)}px solid");
        Assert.DoesNotMatch(@"\b13\s*\*\s*s\b|font-size:\s*13px", body);
        Assert.Matches(@"(?m)^import\s*\{[^}]*\bline\b[^}]*\}\s*from\s*'\./pixel\.js'", ReadInterfacesJs());

        string viewsDir = Path.Combine(FindRepoRoot(), "playground", "js", "views");
        int bars = 0;
        foreach (string file in Directory.EnumerateFiles(viewsDir, "*.js"))
        {
            foreach (string lineText in File.ReadAllLines(file).Where(l => l.Contains("class=\"uix-mainmenu__bar\"", StringComparison.Ordinal)))
            {
                bars++;
                string where = $"playground/js/views/{Path.GetFileName(file)}: {lineText.Trim()}";
                Assert.True(lineText.Contains("mainMenuBarStyle(", StringComparison.Ordinal), $"{where} does not use mainMenuBarStyle.");
                Assert.DoesNotMatch(@"\b13\s*\*\s*s\b|font-size:\s*13px", lineText);
            }
        }
        Assert.True(bars >= 5, $"Only {bars} uix-mainmenu__bar elements found in playground/js/views; the scan is blind.");
    }

    /// <summary>
    /// mainMenuScreen's creditsMode strings ('wide' | 'narrow' | 'hidden') are exactly the <see cref="UixMainMenuCreditsMode"/> names
    /// lowercased, and every <c>creditsMode === '...'</c> comparison in the playground names one of them.
    /// </summary>
    [Fact]
    public void MainMenuScreen_CreditsModeStrings_MatchUixMainMenuCreditsMode()
    {
        string[] expected = Enum.GetNames<UixMainMenuCreditsMode>().Select(n => n.ToLowerInvariant()).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        string body = JsFunctionBody("mainMenuScreen");
        Match assign = Regex.Match(body, @"const creditsMode = (?<expr>[^;]*);");
        Assert.True(assign.Success, $"{InterfacesJsRelativePath}: mainMenuScreen no longer assigns 'const creditsMode = ...;'; body: {body}");
        string[] assigned = Regex.Matches(assign.Groups["expr"].Value, @"'(?<m>[^']*)'").Select(m => m.Groups["m"].Value)
            .Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, assigned);
        Assert.Contains("creditsMode };", body);

        string jsDir = Path.Combine(FindRepoRoot(), "playground", "js");
        var compared = new List<string>();
        foreach (string file in Directory.EnumerateFiles(jsDir, "*.js", SearchOption.AllDirectories))
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"creditsMode\s*[!=]==\s*'(?<m>[^']*)'"))
            {
                compared.Add(m.Groups["m"].Value);
                Assert.True(expected.Contains(m.Groups["m"].Value),
                    $"{Path.GetRelativePath(FindRepoRoot(), file)}: creditsMode compared with '{m.Groups["m"].Value}', not a UixMainMenuCreditsMode name.");
            }
        }
        Assert.NotEmpty(compared);
    }

    // ---------- R13 stack in the main-menu JS ports (no JS engine: whitespace-normalised source checked) ----------

    /// <summary>Whitespace-normalised body (line comments stripped) of <c>export function {name}(...) { ... }</c> in interfaces.js.</summary>
    private static string JsFunctionBody(string name)
    {
        Match fn = Regex.Match(ReadInterfacesJs(),
            @"(?ms)^export\s+function\s+" + Regex.Escape(name) + @"\s*\([^)]*\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, $"{InterfacesJsRelativePath}: export function {name}(...) not found.");
        return Regex.Replace(Regex.Replace(fn.Groups["body"].Value, @"//[^\n]*", ""), @"\s+", " ").Trim();
    }

    private static void AssertJsContains(string function, string body, params string[] statements)
    {
        foreach (string statement in statements)
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal),
                $"{InterfacesJsRelativePath}: {function} no longer contains '{statement}'; body: {body}");
        }
    }

    /// <summary>closeButtonRect / closeHitRect port UixCloseButtonStyles.CompactRect / HitRect at GUI scale 1 (R6 centring, even growth).</summary>
    [Fact]
    public void CloseButtonRect_And_CloseHitRect_PortTheCSharpGeometry()
    {
        string rectBody = JsFunctionBody("closeButtonRect");
        AssertJsContains("closeButtonRect", rectBody,
            "const s = CLOSE_BUTTON.compactSize;", "roundHalfUp(cx - s / 2)", "roundHalfUp(cy - s / 2)", "s, s)");
        string hitBody = JsFunctionBody("closeHitRect");
        AssertJsContains("closeHitRect", hitBody,
            "Math.max(drawn.w, minHit)", "Math.max(drawn.h, minHit)", "drawn.x + drawn.w / 2 - w / 2", "drawn.y + drawn.h / 2 - h / 2");
        Assert.Matches(@"export\s+function\s+closeHitRect\s*\(\s*drawn\s*,\s*minHit\s*=\s*CLOSE_BUTTON\.minHit\s*\)", ReadInterfacesJs());
    }

    [Fact]
    public void InterfacesJs_ImportsStackHelpersFromPixelJs()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^import\s*\{(?<names>[^}]*)\}\s*from\s*'\./pixel\.js'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: no named import from './pixel.js'.");
        string[] names = m.Groups["names"].Value.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
        foreach (string needed in new[] { "roundHalfUp", "safeScale", "stack", "stackStart", "stackTotal" })
        {
            Assert.Contains(needed, names);
        }
    }

    /// <summary>mainMenuScreen mirrors <see cref="UixMainMenuScreenLayout.Compute"/>'s R13 column: rounded total, Stack from the clamped top.</summary>
    [Fact]
    public void MainMenuScreen_JsPort_UsesPixelStack()
    {
        string body = JsFunctionBody("mainMenuScreen");
        AssertJsContains("mainMenuScreen", body,
            "const s = safeScale(scale);",
            "const colLeft = roundHalfUp(M.padding * s);",
            "const colW = Math.max(0, roundHalfUp(side - M.padding * s) - colLeft);",
            "const total = stackTotal(stack(0, fin(buttonHeight), M.buttonGap, s), n);",
            "const latest = barTop - M.buttonsBarGap * s - total;",
            "const buttonsTop = Math.max(M.top * s, Math.min(H / 2 - total / 2, latest));",
            "const column = stack(buttonsTop, fin(buttonHeight), M.buttonGap, s);",
            "rect(colLeft, stackStart(column, i), colW, column.size)");
        Assert.DoesNotMatch(@"scale\s*>\s*0\s*\?", body);
    }

    /// <summary>mainMenuWorldTabs / mainMenuWorldTabStrip mirror <see cref="UixMainMenuLayout.WorldTabs"/> / <c>WorldTabStrip</c> (R13 row).</summary>
    [Fact]
    public void MainMenuWorldTabs_JsPort_UsesPixelStack()
    {
        string tabs = JsFunctionBody("mainMenuWorldTabs");
        AssertJsContains("mainMenuWorldTabs", tabs,
            "const s = safeScale(scale);",
            "const y = roundHalfUp(Math.max(0, dialog.y - (M.worldTabDialogGap + M.worldTabStripPadding + M.worldTabHeight) * s - pad) + pad);",
            "const h = roundHalfUp(y + M.worldTabHeight * s) - y;",
            "const row = stack(dialog.x + (M.worldTabIndent + M.worldTabStripPadding) * s, M.worldTabWidth, M.worldTabSpacing, s);",
            "rect(stackStart(row, i), y, row.size, h)");
        Assert.DoesNotMatch(@"scale\s*>\s*0\s*\?", tabs);

        string strip = JsFunctionBody("mainMenuWorldTabStrip");
        AssertJsContains("mainMenuWorldTabStrip", strip, "const pad = roundHalfUp(MAIN_MENU.worldTabStripPadding * safeScale(scale));");
    }

    /// <summary>legacyScrollbarGeometry mirrors <see cref="UixLegacyScrollbarLayout.Compute"/> (wave 2, PX-11): whole-px width and left edge.</summary>
    [Fact]
    public void LegacyScrollbarGeometry_JsPort_RoundsWidthAndLeftEdge()
    {
        string body = JsFunctionBody("legacyScrollbarGeometry");
        AssertJsContains("legacyScrollbarGeometry", body,
            "const width = Math.min(Math.floor(innerW), roundHalfUp(legacyThumbWidth(compact, hover)));",
            "const x = roundHalfUp(inner.x + (innerW - width) / 2);");
    }

    /// <summary>Machine dialog ports mirror the PX-07 tier C centring of <see cref="UixMachineDialogLayout"/> (R9 floor centring).</summary>
    [Fact]
    public void MachineDialog_JsPorts_FloorCentre()
    {
        Match between = Regex.Match(ReadInterfacesJs(), @"(?ms)^function\s+progressBetween\s*\(rowTop\)\s*\{(?<body>.*?)^\}");
        Assert.True(between.Success, $"{InterfacesJsRelativePath}: function progressBetween(rowTop) not found.");
        AssertJsContains("progressBetween", Regex.Replace(between.Groups["body"].Value, @"\s+", " ").Trim(),
            "rect(M.padding + M.progressLeft, M.padding + rowTop + centerUnscaled(M.pitch - 3, M.progressHeight), M.progressRight - M.progressLeft, M.progressHeight)");

        AssertJsContains("firepitLayout", JsFunctionBody("firepitLayout"),
            "fuelTemperature: rect(M.padding + M.progressLeft, fuel.y + centerUnscaled(M.pitch - 3, 20), 90, 20),");

        AssertJsContains("progressArrow", JsFunctionBody("progressArrow"),
            "const head = Math.min(Math.min(h, M.arrowHeadSize), w);",
            "const headTop = fin(r.y) + centerUnscaled(h, head);",
            "let trackH = Math.min(h, M.arrowTrackHeight);",
            "if (Number.isInteger(head) && Number.isInteger(trackH) && trackH > 0 && (head - trackH) % 2 !== 0) trackH -= 1;",
            "track: rect(fin(r.x), headTop + (head - trackH) / 2, Math.max(0, w - head - M.arrowHeadGap), trackH),",
            "head: rect(fin(r.x) + w - head, headTop, head, head),");

        AssertJsContains("flameGauge", JsFunctionBody("flameGauge"),
            "const top = fin(r.y) + Math.max(0, centerUnscaled(h, icon + gap + barH));",
            "bar: rect(fin(r.x) + centerUnscaled(w, barW), top + icon + gap, barW, barH),");
    }

    /// <summary>Character creation and spawner ports mirror their C# whole-unit splits (PickerParts floor, spawner half, cell labels).</summary>
    [Fact]
    public void CharacterCreationAndSpawner_JsPorts_WholeUnits()
    {
        AssertJsContains("ccPickerParts", JsFunctionBody("ccPickerParts"),
            "const ch = Math.min(tdSize(controlHeight), Math.max(0, Math.floor((control.w - 2 * g) / 2)));");
        AssertJsContains("spawnerLayout", JsFunctionBody("spawnerLayout"),
            "const half = Math.floor((S.columnWidth - S.pairGap) / 2);");
        AssertJsContains("spawnerCells", JsFunctionBody("spawnerCells"),
            "labels.push(rect(cx, y + centerUnscaled(ch, lh), lw, lh));");
    }

    /// <summary>C# tier C layouts mirrored in interfaces.js (the Worlds window lives in mainmenu-worlds-consts.js).</summary>
    private static readonly string[] TierCLayoutFiles =
    {
        "UixCharacterCreationLayout.cs", "UixChatLayout.cs", "UixCreativeToolDialogLayout.cs", "UixHandbookLayout.cs",
        "UixMachineDialogLayout.cs", "UixNpcDialogueLayout.cs", "UixSelectorDialogLayout.cs", "UixSpawnerLayout.cs",
        "UixSystemDialogLayout.cs",
    };

    /// <summary>
    /// PX-07 tier C centring: interfaces.js imports <c>centerUnscaled</c> and calls it exactly as often as the mirrored C# layouts
    /// call <c>UixPixel.CenterUnscaled</c> (comments stripped on both sides), so a C# site centred without a JS twin (or the
    /// reverse) is caught.
    /// </summary>
    [Fact]
    public void InterfacesJs_CenterUnscaledCallsMatchTheTierCLayouts()
    {
        string src = ReadInterfacesJs();
        Match m = Regex.Match(src, @"(?m)^import\s*\{(?<names>[^}]*)\}\s*from\s*'\./pixel\.js'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: no named import from './pixel.js'.");
        Assert.Contains("centerUnscaled", m.Groups["names"].Value.Split(',').Select(n => n.Trim()));
        static string StripComments(string s) => Regex.Replace(Regex.Replace(s, @"/\*.*?\*/", "", RegexOptions.Singleline), @"//[^\n]*", "");
        int js = Regex.Matches(StripComments(src.Replace("\r\n", "\n")), @"\bcenterUnscaled\s*\(").Count;

        string dir = Path.Combine(FindRepoRoot(), "BetterUIX.Controls", "Vanilla");
        int cs = 0;
        foreach (string file in TierCLayoutFiles)
        {
            string path = Path.Combine(dir, file);
            Assert.True(File.Exists(path), $"Missing {path}");
            cs += Regex.Matches(StripComments(File.ReadAllText(path).Replace("\r\n", "\n")), @"\bUixPixel\s*\.\s*CenterUnscaled\s*\(").Count;
        }
        Assert.True(cs >= 31, $"Only {cs} UixPixel.CenterUnscaled calls in the tier C layouts; the scan is blind.");
        Assert.True(js == cs, $"{InterfacesJsRelativePath} has {js} centerUnscaled( calls, the mirrored C# layouts have {cs}.");
    }

    /// <summary>The stage's <c>at(r)</c> snaps edges to whole units like <c>UixFixedBounds.Of</c> (R2 edges, R9; PG-05).</summary>
    [Fact]
    public void At_JsPort_SnapsEdgesLikeUixFixedBounds()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?ms)^export\s+const\s+at\s*=\s*\(r\)\s*=>\s*\{(?<body>.*?)^\};");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: export const at = (r) => {{ ... }}; not found.");
        string body = Regex.Replace(m.Groups["body"].Value, @"\s+", " ").Trim();
        AssertJsContains("at", body,
            "const left = roundHalfUp(r.x);",
            "const top = roundHalfUp(r.y);",
            "width:${roundHalfUp(r.x + r.w) - left}px;height:${roundHalfUp(r.y + r.h) - top}px");
    }

    [Fact]
    public void CreditsRoll_MatchesUixCreditsRoll()
    {
        AssertConstBlock("CREDITS_ROLL", typeof(UixCreditsRoll), 7);
    }

    [Fact]
    public void MainMenuStyle_MatchesUixMainMenuStyles()
    {
        AssertConstBlock("MAIN_MENU_STYLE", typeof(UixMainMenuStyles), 9);
    }

    [Fact]
    public void DeathScreen_MatchesUixDeathScreenLayout()
    {
        AssertConstBlock("DEATH_SCREEN", typeof(UixDeathScreenLayout), 8);
    }

    [Fact]
    public void SettingsWindow_MatchesUixSettingsWindowLayout()
    {
        AssertConstBlock("SETTINGS_WINDOW", typeof(UixSettingsWindowLayout), 20);
    }

    [Fact]
    public void HotkeyInput_MatchesUixHotkeyInput()
    {
        AssertConstBlock("HOTKEY_INPUT", typeof(UixHotkeyInput), 6);
    }

    [Fact]
    public void TextDialog_MatchesUixTextDialogLayout()
    {
        AssertConstBlock("TEXT_DIALOG", typeof(UixTextDialogLayout), 37);
    }

    [Fact]
    public void Handbook_MatchesUixHandbookLayout()
    {
        AssertConstBlock("HANDBOOK", typeof(UixHandbookLayout), 18);
    }

    [Fact]
    public void FlatList_MatchesUixFlatListLayout()
    {
        AssertConstBlock("FLAT_LIST", typeof(UixFlatListLayout), 5);
    }

    [Fact]
    public void FlatListStyle_MatchesUixFlatListStyles()
    {
        AssertConstBlock("FLAT_LIST_STYLE", typeof(UixFlatListStyles), 3);
    }

    [Fact]
    public void CharacterCreation_MatchesUixCharacterCreationLayout()
    {
        AssertConstBlock("CHARACTER_CREATION", typeof(UixCharacterCreationLayout), 29);
    }

    [Fact]
    public void VtmlColors_MatchesUixVtmlColors()
    {
        AssertConstBlock("VTML_COLORS", typeof(UixVtmlColors), 2);
    }

    [Fact]
    public void NpcDialogue_MatchesUixNpcDialogueLayout()
    {
        AssertConstBlock("NPC_DIALOGUE", typeof(UixNpcDialogueLayout), 24);
    }

    [Fact]
    public void SystemDialogs_MatchesUixSystemDialogLayout()
    {
        AssertConstBlock("SYSTEM_DIALOGS", typeof(UixSystemDialogLayout), 27);
    }

    [Fact]
    public void Trader_MatchesUixTraderLayout()
    {
        AssertConstBlock("TRADER", typeof(UixTraderLayout), 29);
    }

    [Fact]
    public void Chat_MatchesUixChatLayout()
    {
        AssertConstBlock("CHAT", typeof(UixChatLayout), 16);
    }

    [Fact]
    public void CreativeInventory_MatchesUixCreativeInventoryLayout()
    {
        AssertConstBlock("CREATIVE_INVENTORY", typeof(UixCreativeInventoryLayout), 16);
    }

    [Fact]
    public void CreativeTools_MatchesUixCreativeToolDialogLayout()
    {
        AssertConstBlock("CREATIVE_TOOLS", typeof(UixCreativeToolDialogLayout), 40);
    }

    [Fact]
    public void JsonDialog_MatchesUixJsonDialogLayout()
    {
        AssertConstBlock("JSON_DIALOG", typeof(UixJsonDialogLayout), 10);
    }

    [Fact]
    public void Spawner_MatchesUixSpawnerLayout()
    {
        AssertConstBlock("SPAWNER", typeof(UixSpawnerLayout), 14);
    }

    [Fact]
    public void VanillaControls_MatchesUixVanillaControlLayout()
    {
        AssertConstBlock("VANILLA_CONTROLS", typeof(BetterUIX.Controls.Controls.UixVanillaControlLayout), 16);
    }

    // ---------- Completeness / wiring ----------

    [Fact]
    public void InterfacesJs_HasNoUnsyncedConstBlocks()
    {
        // Every exported object-literal block is one of the synced blocks above (a new block needs a sync test).
        string[] synced =
        {
            "DIALOG_SHELL", "TITLE_BAR", "TITLE_BAR_SWITCH", "FORM_SWITCH", "SCROLLBAR", "RESIZE_GRIP", "SLOT_GRID_DIALOG",
            "MACHINE_DIALOG", "SELECTOR_DIALOG", "WAYPOINT_DIALOG", "MAP_SIZING", "MAP_FRAME", "MAP_SIDEBAR",
            "LEGACY_SCROLLBAR", "LEGACY_STYLES", "INVENTORY_DIALOG", "CHARACTER_DIALOG", "CHARACTER_STATS_DRAWER", "DEATH_SCREEN",
            "HUD_PANEL", "HUD_STATBAR", "HUD_STATBAR_STYLE", "ITEM_TOOLTIP", "KEY_HINT", "INGAME_ERROR", "INGAME_DISCOVERY",
            "SETTINGS_WINDOW", "HOTKEY_INPUT", "TEXT_DIALOG", "HANDBOOK", "FLAT_LIST", "FLAT_LIST_STYLE",
            "CHARACTER_CREATION", "VTML_COLORS", "NPC_DIALOGUE", "SYSTEM_DIALOGS", "TRADER", "CHAT",
            "CREATIVE_INVENTORY", "CREATIVE_TOOLS", "JSON_DIALOG", "SPAWNER", "VANILLA_CONTROLS",
            "CHARACTER_ENVIRONMENT", "NUTRITION_BAR", "NUTRITION_BAR_STYLE", "MAIN_MENU", "MAIN_MENU_SCREEN", "CREDITS_ROLL",
            "MAIN_MENU_STYLE", "CLOSE_BUTTON",
            "NUTRITION_CATEGORIES", // array, synced by NutritionCategories_MatchUixNutritionCategoryInOrder
        };
        // PG-04: every exported UPPER_CASE constant (objects, arrays, scalars), not only '= {' blocks.
        string[] blocks = MainMenuPlaygroundJsSyncTests.ExportedBlockNames(ReadInterfacesJs());
        string[] unsynced = blocks.Except(synced).ToArray();
        string[] missing = synced.Except(blocks).ToArray();
        Assert.True(unsynced.Length == 0 && missing.Length == 0,
            $"{InterfacesJsRelativePath}: const blocks without a sync test [{string.Join(", ", unsynced)}], " +
            $"synced blocks missing [{string.Join(", ", missing)}].");
    }

    private static string[] ViewOrder(string text, string pattern)
        => Regex.Matches(text, pattern).Select(m => m.Groups["id"].Value).ToArray();

    [Fact]
    public void MainJs_RegistersInterfacesBetweenInventoryAndTokens()
    {
        string main = ReadRepoFile("playground", "js", "main.js");
        Assert.Matches(@"import\s+interfaces\s+from\s+'\./views/interfaces\.js'", main);
        Match views = Regex.Match(main, @"const\s+VIEWS\s*=\s*\[(?<list>[^\]]*)\]");
        Assert.True(views.Success, "playground/js/main.js: could not find 'const VIEWS = [ ... ]'.");
        string[] order = views.Groups["list"].Value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0).ToArray();
        int i = Array.IndexOf(order, "interfaces");
        Assert.True(i > 0 && order[i - 1] == "inventory" && i + 1 < order.Length && order[i + 1] == "tokens",
            $"playground/js/main.js: VIEWS = [{string.Join(", ", order)}]; 'interfaces' must sit between 'inventory' and 'tokens'.");
    }

    [Fact]
    public void ShowcaseViews_ListInterfacesBetweenInventoryAndTokens_LikeThePlayground()
    {
        // The mod assembly is not loaded by the tests: read ShowcaseViews.All from the source.
        string source = ReadRepoFile("BetterUIX", "Showcase", "Views", "ShowcaseViews.cs");
        Match all = Regex.Match(source, @"All\s*\{\s*get;\s*\}\s*=\s*new\s+IShowcaseView\[\]\s*\{(?<list>[^}]*)\}");
        Assert.True(all.Success, "BetterUIX/Showcase/Views/ShowcaseViews.cs: could not find 'All { get; } = new IShowcaseView[] { ... }'.");
        string[] order = ViewOrder(all.Groups["list"].Value, @"new\s+(?<id>\w+)View\(\)");
        int i = Array.IndexOf(order, "Interfaces");
        Assert.True(i > 0 && order[i - 1] == "Inventory" && i + 1 < order.Length && order[i + 1] == "Tokens",
            $"ShowcaseViews.All = [{string.Join(", ", order)}]; InterfacesView must sit between InventoryView and TokensView.");

        Assert.Contains("public string Id => \"interfaces\";", ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.cs"));
        Assert.Matches(@"id:\s*'interfaces'", ReadRepoFile("playground", "js", "views", "interfaces.js"));
    }

    [Fact]
    public void ViewJs_ImportsTheSyncModule()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Matches(@"from\s+'\.\./interfaces\.js'", view);
    }

    [Fact]
    public void ViewJs_NpcAnswerButton_UsesTheAnswerButtonSize()
    {
        // UixAnswerButton paints button.ghost with WithSizeRadius(ButtonSize): the playground answer must carry the same size class.
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Match answer = Regex.Match(view, @"class=""(?<cls>[^""$]*uix-iface-answer[^""$]*)");
        Assert.True(answer.Success, "playground/js/views/interfaces.js: could not find the NPC answer button (class \"... uix-iface-answer ...\").");
        string[] classes = answer.Groups["cls"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("uix-btn", classes);
        Assert.Contains("uix-btn--ghost", classes);
        string expected = "uix-btn--" + UixAnswerButton.ButtonSize.ToString().ToLowerInvariant();
        Assert.Contains(expected, classes);
        Assert.Single(classes, c => c is "uix-btn--sm" or "uix-btn--md" or "uix-btn--lg");
    }

    [Fact]
    public void ControlsCss_HasInterfaceWindowRules()
    {
        Assert.Contains(".uix-iface-window", ReadRepoFile("playground", "css", "controls.css"));
    }
}
