using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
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
    public void GapRoles_MatchesUixGapRoles()
    {
        AssertConstBlock("GAP_ROLES", typeof(UixGapRoles), 15);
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

    // ---------- Title bar status line (UixTitleBarMovableLayout.StatusSlot / StatusX) ----------

    /// <summary>
    /// titleBarStatusSlot ports <see cref="UixTitleBarMovableLayout.StatusSlot"/> at GUI scale 1: the JS statements asserted here are
    /// evaluated in C# and compared against the C# slot (title gap after a drawn title, none without one, zero width when the title uses
    /// all its room, non-finite / negative inputs as 0).
    /// </summary>
    [Fact]
    public void TitleBarStatusSlot_JsPort_MatchesStatusSlot()
    {
        Assert.Matches(@"(?m)^export\s+function\s+titleBarStatusSlot\s*\(\s*titleLeft\s*,\s*titleWidth\s*,\s*titleMaxWidth\s*,\s*barHeight\s*\)",
            ReadInterfacesJs());
        AssertJsContains("titleBarStatusSlot", JsFunctionBody("titleBarStatusSlot"),
            "const fin = (v) => (Number.isFinite(v) ? v : 0);",
            "const left0 = Math.max(0, fin(titleLeft));",
            "const shown = Math.max(0, fin(titleWidth));",
            "const end = left0 + Math.max(0, fin(titleMaxWidth));",
            "const left = Math.min(shown > 0 ? left0 + shown + TITLE_BAR_SWITCH.titleGap : left0, end);",
            "return rect(left, 0, end - left, Math.max(0, fin(barHeight)));");

        static float Fin(float v) => float.IsFinite(v) ? v : 0f;
        var cases = new (float TitleLeft, float TitleWidth, float TitleMaxWidth, float BarHeight)[]
        {
            (20f, 100f, 300f, 31f), (20f, 0f, 300f, 31f), (20f, 300f, 300f, 31f), (20f, 288f, 300f, 31f), (20f, 287f, 300f, 31f),
            (20f, 500f, 300f, 31f), (float.NaN, 100f, 300f, 31f), (-20f, 100f, 300f, 31f), (20f, -5f, 300f, 31f),
            (20f, float.NaN, 300f, 31f), (20f, 100f, float.NaN, 31f), (20f, 100f, -50f, 31f), (20f, 100f, float.PositiveInfinity, 31f),
            (20f, 100f, 300f, float.NaN), (20f, 100f, 300f, -31f), (0f, 0f, 0f, 0f),
        };
        foreach ((float titleLeft, float titleWidth, float titleMaxWidth, float barHeight) in cases)
        {
            // The JS statements above, evaluated in C#.
            float left0 = Math.Max(0f, Fin(titleLeft));
            float shown = Math.Max(0f, Fin(titleWidth));
            float end = left0 + Math.Max(0f, Fin(titleMaxWidth));
            float left = Math.Min(shown > 0f ? left0 + shown + UixTitleBarMovableLayout.TitleGap : left0, end);
            var js = new UixRect(left, 0f, end - left, Math.Max(0f, Fin(barHeight)));
            Assert.Equal(js, UixTitleBarMovableLayout.StatusSlot(titleLeft, titleWidth, titleMaxWidth, barHeight, 1f));
        }
    }

    /// <summary>titleBarStatusX ports <see cref="UixTitleBarMovableLayout.StatusX"/>: right-aligned in the slot, never left of it.</summary>
    [Fact]
    public void TitleBarStatusX_JsPort_MatchesStatusX()
    {
        Assert.Equal(
            "(slot, textWidth) => right(slot) - clamp(Number.isFinite(textWidth) ? textWidth : 0, 0, Math.max(0, slot.w))",
            JsConstArrowBody("titleBarStatusX"));

        var slots = new[] { new UixRect(132f, 0f, 188f, 31f), new UixRect(320f, 0f, 0f, 31f), new UixRect(20f, 0f, 300f, 31f) };
        float[] widths = { 0f, 50f, 188f, 300f, 500f, -10f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        foreach (UixRect slot in slots)
        {
            foreach (float textWidth in widths)
            {
                // right(slot) - clamp(finite(textWidth), 0, max(0, slot.w)) with clamp = min(hi, max(lo, v)).
                float js = slot.X + slot.Width - Math.Min(Math.Max(0f, slot.Width), Math.Max(0f, float.IsFinite(textWidth) ? textWidth : 0f));
                Assert.Equal(js, UixTitleBarMovableLayout.StatusX(slot, textWidth), 4);
            }
        }
    }

    /// <summary>
    /// The playground title bar renders the status line as a muted label (<c>label.muted</c>, the class the in-game TitleBarStatusText
    /// reuses) and positions it with the two ports.
    /// </summary>
    [Fact]
    public void TitleBarStatus_PlaygroundViewUsesLabelMutedAndThePorts()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Equal("label.muted", UixFormStyles.LabelMutedClass);
        Assert.Contains("<span class=\"uix-iface-titlebar__status\" data-uix-style=\"label.muted\"", view);
        Assert.Contains("I.titleBarStatusSlot(", view);
        Assert.Contains("I.titleBarStatusX(slot, textWidth)", view);
    }

    /// <summary>
    /// The playground search field's actions (clear button and the optional trailing action icon) carry the
    /// <see cref="UixFormStyles.InputActionClass"/> class, so a Style export targets <c>input.action</c>.
    /// </summary>
    [Fact]
    public void SearchFieldActions_PlaygroundHtmlCarriesInputActionClass()
    {
        string html = ReadRepoFile("playground", "js", "views", "_html.js");
        Assert.Equal("input.action", UixFormStyles.InputActionClass);
        Assert.Contains("data-uix-style=\"input.action\"", html);
        Assert.Equal(2, Regex.Matches(html, Regex.Escape("class=\"uix-input-group__action\" data-uix-style=\"input.action\"")).Count);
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

    /// <summary>ITEM_TOOLTIP_CARD_CLASS (a string scalar) = <see cref="UixItemTooltipStyles.CardClass"/>.</summary>
    [Fact]
    public void ItemTooltipCardClass_MatchesUixItemTooltipStylesCardClass()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+ITEM_TOOLTIP_CARD_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const ITEM_TOOLTIP_CARD_CLASS = '...';\".");
        Assert.Equal(UixItemTooltipStyles.CardClass, m.Groups["v"].Value);
        Assert.Equal("itemtooltip.card", m.Groups["v"].Value);
    }

    /// <summary>
    /// The playground's tooltip demo carries the card class (so a Style export targets <c>itemtooltip.card</c>) and paints the class
    /// default like <see cref="UixItemTooltipStyles.Card"/>: the card.raised gradient (surface-raised lightened 0.02 to surface-raised)
    /// with both stops forced opaque.
    /// </summary>
    [Fact]
    public void ItemTooltipCard_PlaygroundDemoCarriesTheClass_AndPaintsItOpaque()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Contains("data-uix-style=\"${I.ITEM_TOOLTIP_CARD_CLASS}\"", view);
        Assert.Contains("I.itemTooltipCardFill(theme)", view);

        Match fn = Regex.Match(ReadInterfacesJs(), @"export\s+function\s+itemTooltipCardFill\s*\(\s*theme\s*\)\s*\{(?<body>.*?)\r?\n\}",
            RegexOptions.Singleline);
        Assert.True(fn.Success, $"{InterfacesJsRelativePath}: could not find 'export function itemTooltipCardFill(theme) {{ ... }}'.");
        string body = fn.Groups["body"].Value;
        Assert.Contains("'surface-raised'", body);
        Assert.Contains("C.withAlpha(c, 1)", body);
        Assert.Contains("C.lighten(fill, 0.02)", body);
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

    /// <summary>
    /// BLOCK_INFO_HUD mirrors <see cref="UixBlockInfoHudStyles"/>: vanilla's title / detail sizes (20 / 14), only the fallback when the
    /// theme's base / sm size is unusable (RestyleBlockInfoHud draws at the theme's sizes, 2026-12-09 decision).
    /// </summary>
    [Fact]
    public void BlockInfoHud_MatchesUixBlockInfoHudStyles()
    {
        AssertConstBlock("BLOCK_INFO_HUD", typeof(UixBlockInfoHudStyles), 2);
    }

    /// <summary>
    /// HUD_PLACEMENT mirrors <see cref="UixHudPlacement"/> (block info above the gear, tool-mode icon at the crosshair, held-item
    /// name beside the gear); the HUD layout mockup (views/mockups/hud-layout.js) reads its geometry from it.
    /// </summary>
    [Fact]
    public void HudPlacement_MatchesUixHudPlacement()
    {
        AssertConstBlock("HUD_PLACEMENT", typeof(UixHudPlacement), 24);
    }

    /// <summary>HUD_TOOL_MODE_CLASS (a string scalar) = <see cref="UixHudToolModeStyles.IconClass"/>.</summary>
    [Fact]
    public void HudToolModeClass_MatchesUixHudToolModeStylesIconClass()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+HUD_TOOL_MODE_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const HUD_TOOL_MODE_CLASS = '...';\".");
        Assert.Equal(UixHudToolModeStyles.IconClass, m.Groups["v"].Value);
        Assert.Equal("hud.toolmode", m.Groups["v"].Value);
    }

    /// <summary>HUD_EXTRA_STATBAR_CLASS_PREFIX (a string scalar) = <see cref="UixExtraStatbarStyles.ClassPrefix"/>.</summary>
    [Fact]
    public void HudExtraStatbarClassPrefix_MatchesUixExtraStatbarStylesClassPrefix()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+HUD_EXTRA_STATBAR_CLASS_PREFIX\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const HUD_EXTRA_STATBAR_CLASS_PREFIX = '...';\".");
        Assert.Equal(UixExtraStatbarStyles.ClassPrefix, m.Groups["v"].Value);
        Assert.Equal("hud.statbar.", m.Groups["v"].Value);
    }

    /// <summary>HUD_SATIETY_SPLIT = the public numeric consts of <see cref="UixSatietySplitLayout"/> (TODO-0471).</summary>
    [Fact]
    public void HudSatietySplit_MatchesUixSatietySplitLayout()
    {
        AssertConstBlock("HUD_SATIETY_SPLIT", typeof(UixSatietySplitLayout), 3);
        Dictionary<string, string> js = Entries("HUD_SATIETY_SPLIT", NumberPattern).ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        Assert.Equal("3", js["stripParts"]);
        Assert.Equal("2", js["minPartUnits"]);
        Assert.Equal("2", js["minPartPixels"]);
        Assert.False(js.ContainsKey("minInnerPixels"));
    }

    /// <summary>HOD_DEFICIT_CLASS (a string scalar) = <see cref="UixHydrateOrDiedrateDeficitStyles.ClassName"/>.</summary>
    [Fact]
    public void HodDeficitClass_MatchesUixHydrateOrDiedrateDeficitStylesClassName()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+HOD_DEFICIT_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const HOD_DEFICIT_CLASS = '...';\".");
        Assert.Equal(UixHydrateOrDiedrateDeficitStyles.ClassName, m.Groups["v"].Value);
        Assert.Equal("hud.statbar.hydrateordiedrate.nutritiondeficitstatbar", m.Groups["v"].Value);
    }

    /// <summary>HOD_DEFICIT_OWN_COLOR (a string scalar) = <see cref="UixHydrateOrDiedrateDeficitStyles.OwnColor"/> as <c>ToHex()</c>.</summary>
    [Fact]
    public void HodDeficitOwnColor_MatchesUixHydrateOrDiedrateDeficitStylesOwnColorHex()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+HOD_DEFICIT_OWN_COLOR\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const HOD_DEFICIT_OWN_COLOR = '...';\".");
        Assert.Equal(UixHydrateOrDiedrateDeficitStyles.OwnColor.ToHex(), m.Groups["v"].Value);
        Assert.Equal("#ff8000b2", m.Groups["v"].Value);
    }

    /// <summary>The HUD layout mockup takes its geometry and the tool-mode class from interfaces.js, not from local copies.</summary>
    [Fact]
    public void HudLayoutMockup_ImportsHudPlacementAndToolModeClass()
    {
        string mockup = ReadRepoFile("playground", "js", "views", "mockups", "hud-layout.js");
        Assert.Matches(@"import\s*\{[^}]*\bHUD_PLACEMENT\b[^}]*\bHUD_TOOL_MODE_CLASS\b[^}]*\}\s*from\s*'\.\./\.\./interfaces\.js'", mockup);
        Assert.Contains("data-uix-style=\"${HUD_TOOL_MODE_CLASS}\"", mockup);
    }

    [Fact]
    public void TutorialHud_MatchesUixTutorialHudLayout()
    {
        AssertConstBlock("TUTORIAL_HUD", typeof(UixTutorialHudLayout), 7);
    }

    [Fact]
    public void TutorialHudStyle_MatchesUixTutorialHudStyles()
    {
        AssertConstBlock("TUTORIAL_HUD_STYLE", typeof(UixTutorialHudStyles), 1);
    }

    /// <summary>BOSS_BAR_LABEL mirrors <see cref="UixBossBarLabelStyles"/> (strokeAlpha, strokeWidth).</summary>
    [Fact]
    public void BossBarLabel_MatchesUixBossBarLabelStyles()
    {
        AssertConstBlock("BOSS_BAR_LABEL", typeof(UixBossBarLabelStyles), 2);
    }

    /// <summary>BOSS_BAR_LABEL_CLASS (a string scalar) = <see cref="UixBossBarLabelStyles.LabelClass"/>.</summary>
    [Fact]
    public void BossBarLabelClass_MatchesUixBossBarLabelStylesLabelClass()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+BOSS_BAR_LABEL_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const BOSS_BAR_LABEL_CLASS = '...';\".");
        Assert.Equal(UixBossBarLabelStyles.LabelClass, m.Groups["v"].Value);
        Assert.Equal("bossbar.label", m.Groups["v"].Value);
    }

    [Fact]
    public void ControlsCss_HasHudRules()
    {
        Assert.Contains(".uix-iface-hud-bar", ReadRepoFile("playground", "css", "controls.css"));
    }

    /// <summary>RESIZE_GRIP mirrors <see cref="UixResizeGripLayout"/> (the dots of the mod's <c>UixResizeGrip</c>).</summary>
    [Fact]
    public void ResizeGrip_MatchesUixResizeGripLayout()
    {
        AssertConstBlock("RESIZE_GRIP", typeof(UixResizeGripLayout), 3);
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
        AssertConstBlock("MACHINE_DIALOG", typeof(UixMachineDialogLayout), 40);
    }

    [Fact]
    public void SelectorDialog_MatchesUixSelectorDialogLayout()
    {
        AssertConstBlock("SELECTOR_DIALOG", typeof(UixSelectorDialogLayout), 20);
    }

    /// <summary>
    /// recipeSelectorLayout mirrors <see cref="UixSelectorDialogLayout.RecipeSelector"/>: at most recipeMaxVisibleRows rows shown, the
    /// scrollbar part added to the content width only when the grid scrolls, the clip ending at the last visible row's slots, and the
    /// scroll helpers (<see cref="UixRecipeSelectorLayout.MaxScroll"/>, <c>ClampScroll</c>, <c>VisibleRowRange</c>).
    /// </summary>
    [Fact]
    public void RecipeSelectorLayout_JsPort_MirrorsScrollingRecipeSelector()
    {
        AssertJsContains("recipeSelectorLayout", JsFunctionBody("recipeSelectorLayout"),
            "const visibleRows = Math.min(rows, SD.recipeMaxVisibleRows);",
            "const scrolls = rows > visibleRows;",
            "const scrollPart = scrolls ? SD.recipeScrollbarGap + SD.recipeScrollbarWidth : 0;",
            "const contentWidth = Math.max(SD.recipeMinContentWidth, gridWidth + 2 * SD.recipeInsetPadding + scrollPart);",
            "const insetWidth = contentWidth - scrollPart;",
            "const inset = rect(SD.recipePadding, SD.recipePadding + SD.recipeContentTop, insetWidth, visibleGridHeight + 2 * SD.recipeInsetPadding);",
            "const grid = rect(inset.x + centerUnscaled(insetWidth, visibleWidth), inset.y + SD.recipeInsetPadding, gridWidth, gridHeight);",
            "const clip = scrolls ? rect(grid.x, grid.y, gridWidth, visibleGridHeight - (SD.pitch - 48)) : grid;",
            "const scrollbar = rect(inset.x + inset.w + (scrolls ? SD.recipeScrollbarGap : 0), inset.y, scrolls ? SD.recipeScrollbarWidth : 0, inset.h);",
            "const maxScroll = scrolls ? (rows - visibleRows) * SD.pitch : 0;",
            "const clampScroll = (o) => (Number.isNaN(o) ? 0 : Math.min(maxScroll, Math.max(0, o)));",
            "const first = clamp(Math.floor(sc / SD.pitch), 0, rows);",
            "return { first, end: clamp(Math.ceil((sc + clip.h) / SD.pitch), first, rows) };");
        Assert.Equal(6, UixSelectorDialogLayout.RecipeMaxVisibleRows);
        Assert.Equal(4f, UixSelectorDialogLayout.RecipeScrollbarGap);
        Assert.Equal(14f, UixSelectorDialogLayout.RecipeScrollbarWidth);
    }

    // ---------- Mixing bowl (A Culinary Artillery, converted natively) ----------

    /// <summary>MIXING_BOWL = the 7 public consts of <see cref="UixMixingBowlLayout"/> (3 int, 4 float).</summary>
    [Fact]
    public void MixingBowl_MatchesUixMixingBowlLayout()
    {
        AssertConstBlock("MIXING_BOWL", typeof(UixMixingBowlLayout), 7);
    }

    /// <summary>RECIPE_PREVIEW = the 3 public consts of <see cref="UixRecipePreviewLayout"/> (paddingX 8, paddingY 6, badgeGap 6).</summary>
    [Fact]
    public void RecipePreview_MatchesUixRecipePreviewLayout()
    {
        AssertConstBlock("RECIPE_PREVIEW", typeof(UixRecipePreviewLayout), 3);
    }

    /// <summary>SLOT_HINT = <see cref="UixSlotHint.IconSize"/> plus the 2 alphas of <see cref="UixSlotHintStyles"/>.</summary>
    [Fact]
    public void SlotHint_MatchesUixSlotHintAndStyles()
    {
        Dictionary<string, string> js = Entries("SLOT_HINT", NumberPattern).ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        Assert.Equal(new[] { "hoverAlpha", "iconSize", "restAlpha" }, js.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        Assert.Equal(UixSlotHint.IconSize, float.Parse(js["iconSize"], CultureInfo.InvariantCulture));
        Assert.Equal(UixSlotHintStyles.RestAlpha, float.Parse(js["restAlpha"], CultureInfo.InvariantCulture));
        Assert.Equal(UixSlotHintStyles.HoverAlpha, float.Parse(js["hoverAlpha"], CultureInfo.InvariantCulture));
        Assert.Single(NumericConsts(typeof(UixSlotHint)));
        Assert.Equal(2, NumericConsts(typeof(UixSlotHintStyles)).Count);
    }

    [Fact]
    public void MixingBowlClasses_MatchRecipePreviewAndSlotHintClassesInOrder()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+MIXING_BOWL_CLASSES\s*=\s*\[(?<body>[^\]]*)\]\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export const MIXING_BOWL_CLASSES = [ ... ];'.");
        string[] entries = m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        Assert.All(entries, e => Assert.Matches(@"^'[a-z.]+'$", e));
        Assert.Equal(UixRecipePreviewStyles.AllClasses.Concat(UixSlotHintStyles.AllClasses).ToArray(), entries.Select(Unquote).ToArray());
    }

    /// <summary>mixingBowlLayout / recipePreviewGeometry mirror <see cref="UixMixingBowlLayout.Compute"/> / <see cref="UixRecipePreviewLayout.Compute"/>.</summary>
    [Fact]
    public void MixingBowl_JsPorts_MirrorTheCSharpGeometry()
    {
        AssertJsContains("mixingBowlLayout", JsFunctionBody("mixingBowlLayout"),
            "const rowWidth = B.ingredientColumns * M.pitch;",
            "const preview = rect(M.padding, M.padding + M.contentTop, rowWidth - (M.pitch - M.slotSize), B.previewHeight);",
            "const ingredientSlots = rect(M.padding, preview.y + preview.h + B.previewGap, rowWidth, M.pitch);",
            "const machineTop = ingredientSlots.y + ingredientSlots.h + B.machineRowGap;",
            "const potSlot = rect(M.padding + B.potColumn * M.pitch, machineTop, M.pitch, M.pitch);",
            "const outputSlot = rect(M.padding + B.outputColumn * M.pitch, machineTop, M.pitch, M.pitch);",
            "const progressLeft = potSlot.x + M.slotSize + B.progressGap;",
            "Math.max(0, outputSlot.x - B.progressGap - progressLeft), M.progressHeight);");
        string preview = JsFunctionBody("recipePreviewGeometry");
        AssertJsContains("recipePreviewGeometry", preview,
            "const s = safeScale(scale);",
            "const padX = Math.min(Math.floor(RECIPE_PREVIEW.paddingX * s), Math.floor(w * 0.5));",
            "const padY = Math.min(Math.floor(RECIPE_PREVIEW.paddingY * s), Math.floor(h * 0.5));",
            "bw = Math.min(Math.ceil(bw), Math.max(0, right - left));",
            "bh = Math.min(Math.ceil(bh), innerHeight);",
            "const badge = rect(right - bw, top + Math.floor((innerHeight - bh) * 0.5), bw, bh);",
            "const textRight = Math.max(left, badge.x - Math.floor(RECIPE_PREVIEW.badgeGap * s));");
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
        AssertConstBlock("CHARACTER_DIALOG", typeof(UixCharacterDialogLayout), 15);
    }

    /// <summary>
    /// characterModTabArea mirrors <see cref="UixCharacterDialogLayout.ModTabArea"/> (bleed inset, top 25 above the content, sizes
    /// clamped at 0) and characterDialogLayout mirrors <see cref="UixCharacterDialogLayout.Compute"/>'s content size (at least
    /// <see cref="UixCharacterDialogLayout.ContentWidth"/> x <see cref="UixCharacterDialogLayout.ContentHeight"/>, 385 + 2 x bleed and the
    /// columns), centres the Character tab's block both ways (the well keeps the vanilla columns height) and uses the content for
    /// modTabArea.
    /// </summary>
    [Fact]
    public void CharacterDialog_JsPorts_ModTabAreaInsetByBleed()
    {
        AssertJsContains("characterModTabArea", JsFunctionBody("characterModTabArea"),
            "const top = content.y - C2.vanillaTabContentTop;",
            "return rect(content.x + C2.vanillaTabBleed, top, Math.max(0, content.w - 2 * C2.vanillaTabBleed), Math.max(0, bottom(content) - C2.vanillaTabBleed - top));");
        AssertJsContains("characterDialogLayout", JsFunctionBody("characterDialogLayout"),
            "const contentWidth = Math.max(C2.contentWidth, Math.max(C2.modTabContentWidth + 2 * C2.vanillaTabBleed, columns));",
            "const columnsHeight = C2.slotRows * G.pitch - G.slotPadding;",
            "const contentHeight = Math.max(C2.contentHeight, columnsHeight);",
            "let x = content.x + Math.floor((contentWidth - columns) / 2);",
            "const y = content.y + Math.max(0, Math.floor((contentHeight - columnsHeight) / 2));",
            "const inset = rect(x + slot + C2.columnGap, y, C2.insetWidth, columnsHeight);",
            "modTabArea: characterModTabArea(content),",
            "column: rect(0, 0, 0, 0),");
    }

    /// <summary>
    /// The fixed-size character window ports: characterLayoutForCharacterTab (<see cref="UixCharacterDialogLayout.ComputeForCharacterTab"/>
    /// without the screen limit: whole units up, at least the MinCharacterTabArea, Compute itself at its own area), characterWithColumn
    /// (<see cref="UixCharacterDialogLayout.WithColumn"/>), characterViewport / characterAreaInViewport / characterScrollContentHeight
    /// (<see cref="UixCharacterDialogLayout.Viewport"/>, <see cref="UixCharacterDialogLayout.AreaInViewport"/>,
    /// <see cref="UixCharacterDialogLayout.ScrollContentHeight"/>) and environmentLayout following the column.
    /// </summary>
    [Fact]
    public void CharacterDialog_JsPorts_FixedSizeHostedTabAndScrolling()
    {
        string js = ReadInterfacesJs();
        Assert.Matches(
            @"(?m)^export\s+function\s+characterLayoutForCharacterTab\s*\(\s*tabsHeight\s*,\s*showArmorSlots\s*,\s*areaW\s*,\s*areaH\s*,\s*frame\s*=\s*null\s*\)", js);
        AssertJsContains("characterLayoutForCharacterTab", JsFunctionBody("characterLayoutForCharacterTab"),
            "const up = (v) => (Number.isFinite(v) && v > 0 ? Math.ceil(v) : 0);",
            "const w = Math.max(up(areaW), C2.minCharacterTabAreaWidth);",
            "const h = Math.max(up(areaH), C2.minCharacterTabAreaHeight);",
            "const min = characterDialogLayout(tabsHeight, showArmorSlots);",
            "const g = w === min.modTabArea.w && h === min.modTabArea.h ? min : characterDialogResized(min, w + 2 * C2.vanillaTabBleed, h - C2.vanillaTabContentTop + C2.vanillaTabBleed);",
            "return characterWithColumn(g, frame);");
        // The (private) resize helper re-centres the Character tab's block with Compute's floors and recomputes the mod tab area.
        Match resized = Regex.Match(js, @"(?ms)^function\s+characterDialogResized\s*\(\s*g\s*,\s*contentWidth\s*,\s*contentHeight\s*\)\s*\{(?<body>.*?)^\}");
        Assert.True(resized.Success, $"{InterfacesJsRelativePath}: function characterDialogResized(g, contentWidth, contentHeight) not found.");
        string resizedBody = Regex.Replace(resized.Groups["body"].Value, @"\s+", " ");
        Assert.Contains("const dx = Math.floor((contentWidth - columns) / 2) - Math.floor((g.content.w - columns) / 2);", resizedBody);
        Assert.Contains("const dy = Math.max(0, Math.floor((contentHeight - columnsHeight) / 2)) - Math.max(0, Math.floor((g.content.h - columnsHeight) / 2));", resizedBody);
        Assert.Contains("width: contentWidth + 2 * D.padding,", resizedBody);
        Assert.Contains("height: bottom(content) + D.padding,", resizedBody);
        Assert.Contains("modTabArea: characterModTabArea(content),", resizedBody);

        Assert.Matches(@"(?m)^export\s+function\s+characterWithColumn\s*\(\s*g\s*,\s*frame\s*\)", js);
        AssertJsContains("characterWithColumn", JsFunctionBody("characterWithColumn"),
            "if (!frame || !Number.isFinite(frame.x) || !Number.isFinite(frame.w) || frame.w <= 0) return g;",
            "const left = Math.max(g.content.x, g.modTabArea.x + frame.x);",
            "const r = Math.min(right(g.content), g.modTabArea.x + frame.x + frame.w);",
            "return r - left <= 0 ? g : { ...g, column: rect(left, g.content.y, r - left, g.content.h) };");

        AssertJsContains("characterViewport", JsFunctionBody("characterViewport"),
            "const c = g.content;",
            "return rect(c.x, c.y - C2.vanillaTabBleed, c.w + C2.scrollbarOverhang, c.h + C2.vanillaTabBleed);");
        AssertJsContains("characterAreaInViewport", JsFunctionBody("characterAreaInViewport"),
            "const v = characterViewport(g);",
            "return rect(g.modTabArea.x - v.x, g.modTabArea.y - v.y, g.modTabArea.w, g.modTabArea.h);");
        AssertJsContains("characterScrollContentHeight", JsFunctionBody("characterScrollContentHeight"),
            "const v = characterViewport(g);",
            "const h = Number.isFinite(extentHeight) ? Math.max(0, extentHeight) : 0;",
            "return Math.max(v.h, characterAreaInViewport(g).y + h);");

        AssertJsContains("environmentLayout", JsFunctionBody("environmentLayout"),
            "const col = window.column && window.column.w > 0 ? window.column : c;",
            "const innerWidth = Math.max(0, col.w - 2 * E.padding);",
            "const panel = rect(col.x, c.y + c.h + E.gap, col.w, 2 * E.padding + E.headerHeight + list.length * E.rowHeight);");
    }

    /// <summary>
    /// characterScrollContentWidth ports <see cref="UixCharacterDialogLayout.ScrollContentWidth"/> (TODO-0436): viewport left to the extent's
    /// right plus the scrollbar overhang, at least the viewport width, non-finite / negative extents 0. The wide-tab sample in
    /// views/interfaces.js uses it with the two-axis bars at no vertical bar space, like the C# window (VerticalBarSpace 0).
    /// </summary>
    [Fact]
    public void CharacterScrollContentWidth_PortsScrollContentWidth_WideTabSampleUsesIt()
    {
        Assert.Matches(@"(?m)^export\s+function\s+characterScrollContentWidth\s*\(\s*g\s*,\s*extentWidth\s*\)", ReadInterfacesJs());
        AssertJsContains("characterScrollContentWidth", JsFunctionBody("characterScrollContentWidth"),
            "const v = characterViewport(g);",
            "const w = Number.isFinite(extentWidth) ? Math.max(0, extentWidth) : 0;",
            "return Math.max(v.w, characterAreaInViewport(g).x + w + CHARACTER_DIALOG.scrollbarOverhang);");

        string view = Regex.Replace(ReadRepoFile("playground", "js", "views", "interfaces.js"), @"\s+", " ");
        Assert.Contains("import * as Sc from '../widgets/scroll.js';", view);
        Assert.Contains("const bars = Sc.scrollBars(I.characterScrollContentWidth(g, extent.w), I.characterScrollContentHeight(g, extent.h), v.w, v.h, true, 0);", view);
        Assert.Contains("const ox = Math.min(WIDE_OFFSET.x, Sc.scrollMaxOffset(bars.extentWidth, v.w));", view);
        Assert.Contains("const oy = Math.min(WIDE_OFFSET.y, Sc.scrollMaxOffset(bars.extentHeight, v.h));", view);

        // The C# side of the same sample: 9 x 72 columns in the hosted window scroll horizontally.
        string csWindow = Regex.Replace(ReadRepoFile("BetterUIX", "Vanilla", "UixCharacterWindow.cs"), @"\s+", " ");
        Assert.Contains("float contentWidth = UixCharacterDialogLayout.ScrollContentWidth(g, hosted.Extent.Width);", csWindow);
        Assert.Contains("view.HorizontalScroll = true; view.VerticalBarSpace = 0f;", csWindow);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(UixCharacterDialogLayout.TabStripHeight, true, 413f, 375f,
            frame: new UixRect(0, 22, 414, 356));
        UixRect vp = UixCharacterDialogLayout.Viewport(g);
        float width = UixCharacterDialogLayout.ScrollContentWidth(g, 9 * 72f);
        Assert.Equal(UixCharacterDialogLayout.AreaInViewport(g).X + 9 * 72f + UixCharacterDialogLayout.ScrollbarOverhang, width);
        Assert.True(UixScrollAxes.Bars(width, vp.Height, vp.Width, vp.Height, true, 0f).Horizontal);
    }

    /// <summary>
    /// The playground's hosted Character tab sample (views/interfaces.js HOSTED_FRAME / HOSTED_AREA) is the case the C# tests pin:
    /// a 414 x 356 inset at y 22 and a 413 x 375 area give the window 439 wide and the column (13, 65, 414, 353).
    /// </summary>
    [Fact]
    public void CharacterHostedSample_PlaygroundMatchesTheCSharpCase()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Matches(@"(?m)^const\s+HOSTED_FRAME\s*=\s*\{\s*x:\s*0,\s*y:\s*22,\s*w:\s*414,\s*h:\s*356\s*\};", view);
        Assert.Matches(@"(?m)^const\s+HOSTED_AREA\s*=\s*\{\s*w:\s*413,\s*h:\s*375\s*\};", view);
        Assert.Contains("I.characterLayoutForCharacterTab(C2.tabStripHeight, true, HOSTED_AREA.w, HOSTED_AREA.h, HOSTED_FRAME)", view);
        Assert.Contains("I.characterScrollContentHeight(g, extentHeight)", view);

        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(UixCharacterDialogLayout.TabStripHeight, true, 413f, 375f,
            frame: new UixRect(0, 22, 414, 356));
        Assert.Equal(439f, g.Width);
        Assert.Equal(new UixRect(13, 65, 414, 353), g.Column);
    }

    // ---------- Combat Overhaul Character tab (Overhaul lib legacy compat, native) ----------

    /// <summary>COMBAT_OVERHAUL_TAB = the 6 public consts of <see cref="UixCombatOverhaulTabLayout"/> (2 int, 4 float; no Vanity view).</summary>
    [Fact]
    public void CombatOverhaulTab_MatchesUixCombatOverhaulTabLayout()
    {
        AssertConstBlock("COMBAT_OVERHAUL_TAB", typeof(UixCombatOverhaulTabLayout), 6);
    }

    /// <summary>CO_ALL_FLAGS (nested: gear is an array) = <see cref="UixCombatOverhaulSlotFlags.All"/>: every group on, 6 gear slots.</summary>
    [Fact]
    public void CoAllFlags_MatchesUixCombatOverhaulSlotFlagsAll()
    {
        Match m = Regex.Match(ReadInterfacesJs(),
            @"(?m)^export\s+const\s+CO_ALL_FLAGS\s*=\s*\{\s*vanillaArmor:\s*(?<va>true|false)\s*,\s*misc:\s*(?<misc>true|false)\s*,\s*belt:\s*(?<belt>true|false)\s*,"
            + @"\s*backpack:\s*(?<bp>true|false)\s*,\s*gear:\s*\[(?<gear>[^\]]*)\]\s*\}\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: 'export const CO_ALL_FLAGS = {{ vanillaArmor, misc, belt, backpack, gear: [...] }};' not found.");
        UixCombatOverhaulSlotFlags all = UixCombatOverhaulSlotFlags.All;
        Assert.Equal(all.VanillaArmor, bool.Parse(m.Groups["va"].Value));
        Assert.Equal(all.Misc, bool.Parse(m.Groups["misc"].Value));
        Assert.Equal(all.Belt, bool.Parse(m.Groups["belt"].Value));
        Assert.Equal(all.Backpack, bool.Parse(m.Groups["bp"].Value));
        bool[] gear = m.Groups["gear"].Value.Split(',').Select(g => bool.Parse(g.Trim())).ToArray();
        Assert.Equal(Enumerable.Range(0, UixCombatOverhaulTabLayout.ColumnRows).Select(all.Gear).ToArray(), gear);
    }

    /// <summary>
    /// The JS ports mirror <see cref="UixCombatOverhaulTabLayout"/>: coSlotsWidth (<see cref="UixCombatOverhaulTabLayout.SlotsWidth"/>),
    /// coContainerSize (<see cref="UixCombatOverhaulTabLayout.ContainerSize"/>), coTabLayout (<see cref="UixCombatOverhaulTabLayout.Compute"/>:
    /// the approved bottom row - belt from the inner left edge, backpack flush with the inner right edge) and coWindowLayout
    /// (<see cref="UixCombatOverhaulTabLayout.Window"/>). No Vanity view (removed: unfinished in the source mod).
    /// </summary>
    [Fact]
    public void CombatOverhaulTab_JsPorts_MirrorTheCSharpGeometry()
    {
        string js = ReadInterfacesJs();
        Assert.Matches(@"(?m)^export\s+function\s+coSlotsWidth\s*\(\s*count\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coContainerSize\s*\(\s*f\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coTabLayout\s*\(\s*f\s*,\s*x\s*,\s*y\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coWindowLayout\s*\(\s*tabsHeight\s*,\s*showArmorSlots\s*,\s*f\s*\)", js);
        Assert.DoesNotMatch(@"(?m)^export\s+function\s+coVanityMaxScroll\b", js);
        Assert.DoesNotContain("vanity", js, StringComparison.OrdinalIgnoreCase);
        Assert.Matches(@"(?m)^const\s+coAnyGear\s*=\s*\(f\)\s*=>\s*f\.gear\.some\(Boolean\);", js);
        Assert.Matches(@"(?m)^const\s+coFirstColumn\s*=\s*\(f\)\s*=>\s*f\.vanillaArmor\s*\|\|\s*f\.misc;", js);
        Assert.Matches(@"(?m)^const\s+coAttachmentRow\s*=\s*\(f\)\s*=>\s*f\.belt\s*\|\|\s*f\.backpack;", js);

        AssertJsContains("coSlotsWidth", JsFunctionBody("coSlotsWidth"),
            "return count <= 0 ? 0 : count * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;");

        AssertJsContains("coContainerSize", JsFunctionBody("coContainerSize"),
            "let columns = slot + T.columnGap + T.wellWidth + T.columnGap + slot;",
            "if (coFirstColumn(f)) columns += slot + T.columnGap;",
            "if (coAnyGear(f)) columns += T.columnGap + slot;",
            "const row = f.belt && f.backpack ? group + T.columnGap + group : coAttachmentRow(f) ? group : 0;",
            "const inner = Math.max(columns, row);",
            "const innerH = coSlotsWidth(T.columnRows) + (coAttachmentRow(f) ? T.rowGap + slot : 0);",
            "return { w: inner + 2 * T.edgeGap, h: innerH + 2 * T.edgeGap };");

        AssertJsContains("coTabLayout", JsFunctionBody("coTabLayout"),
            "const left = x + T.edgeGap;",
            "const top = y + T.edgeGap;",
            "const innerRight = right(container) - T.edgeGap;",
            "const cell = (cx, row) => rect(cx, top + row * G.pitch, G.pitch, G.pitch);",
            "if (f.vanillaArmor) { armorHead = cell(cursor, 0); armorBody = cell(cursor, 1); armorLegs = cell(cursor, 2); }",
            "if (f.misc) for (let i = 0; i < 3; i++) misc[i] = cell(cursor, 3 + i);",
            "const leftSlots = rect(cursor, top, G.pitch, T.columnRows * G.pitch);",
            "const well = rect(cursor, top, T.wellWidth, coSlotsWidth(T.columnRows));",
            "cursor = right(well) + T.columnGap;",
            "const rightSlots = rect(cursor, top, G.pitch, T.columnRows * G.pitch);",
            "const gear = f.gear.map((on, i) => (on ? cell(cursor, i) : empty));",
            "const rowY = top + coSlotsWidth(T.columnRows) + T.rowGap;",
            "if (f.belt) for (let i = 0; i < T.attachmentSlots; i++) belt[i] = rect(left + i * G.pitch, rowY, G.pitch, G.pitch);",
            "const rowX = f.belt ? innerRight - coSlotsWidth(T.attachmentSlots) : left;",
            "return { container, armorHead, armorBody, armorLegs, misc, leftSlots, well, rightSlots, gear, belt, backpack };");

        AssertJsContains("coWindowLayout", JsFunctionBody("coWindowLayout"),
            "const contentW = Math.ceil(Math.max(size.w, C2.modTabContentWidth + 2 * C2.vanillaTabBleed));",
            "const g = characterDialogResized(characterDialogLayout(tabsHeight, showArmorSlots), contentW, Math.ceil(size.h));",
            "const tab = coTabLayout(f, g.content.x, g.content.y);",
            "return { window: { ...g, column: tab.container }, tab };");
    }

    /// <summary>
    /// The playground sample is the C# showcase's: every group (CO_ALL_FLAGS, UixCombatOverhaulSlotFlags.All); the C# window for it is the
    /// pinned 442 x 381 panel at the content's top-left. Neither side has a Vanity sample any more.
    /// </summary>
    [Fact]
    public void CombatOverhaulSample_PlaygroundMatchesTheShowcase()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Contains("I.coWindowLayout(C2.tabStripHeight, true, I.CO_ALL_FLAGS)", view);
        Assert.DoesNotContain("CO_VANITY_SLOTS", view);
        string showcase = ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.cs");
        Assert.DoesNotContain("CombatOverhaulVanitySlots", showcase);
        Assert.Matches(@"UixCombatOverhaulTabLayout\.Window\(UixCharacterDialogLayout\.TabStripHeight,\s*true,\s*UixCombatOverhaulSlotFlags\.All\)",
            showcase);

        (UixCharacterDialogGeometry g, UixCombatOverhaulTabGeometry t) =
            UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, UixCombatOverhaulSlotFlags.All);
        Assert.Equal(new UixRect(10, 65, 442, 381), t.Container);
        Assert.Equal(t.Container, g.Column);
    }

    // ---------- Combat Overhaul Armor tab (Overhaul lib legacy compat, native) ----------

    /// <summary>COMBAT_OVERHAUL_ARMOR_TAB = the 11 public float consts of <see cref="UixCombatOverhaulArmorTabLayout"/>.</summary>
    [Fact]
    public void CombatOverhaulArmorTab_MatchesUixCombatOverhaulArmorTabLayout()
    {
        AssertConstBlock("COMBAT_OVERHAUL_ARMOR_TAB", typeof(UixCombatOverhaulArmorTabLayout), 11);
    }

    /// <summary>COMBAT_OVERHAUL_ARMOR = the 8 public int consts of <see cref="UixCombatOverhaulArmorCompat"/> (zones, layers, stat columns, first slot id, tier range).</summary>
    [Fact]
    public void CombatOverhaulArmor_MatchesUixCombatOverhaulArmorCompat()
    {
        AssertConstBlock("COMBAT_OVERHAUL_ARMOR", typeof(UixCombatOverhaulArmorCompat), 8);
    }

    /// <summary>
    /// The JS ports mirror the Armor tab's C#: coArmorSlotId (<see cref="UixCombatOverhaulArmorCompat.SlotId"/>), coArmorSlotsWidth /
    /// coArmorRowsHeight / coArmorContentHeight (<see cref="UixCombatOverhaulArmorTabLayout.SlotsWidth"/>, <see cref="UixCombatOverhaulArmorTabLayout.RowsHeight"/>,
    /// <see cref="UixCombatOverhaulArmorTabLayout.ContentHeight"/>), coArmorTabLayout (<see cref="UixCombatOverhaulArmorTabLayout.Compute"/>: the
    /// header, the label column giving up room first, stats sharing the rest, the panel exactly the given width), coArmorInViewport
    /// (<see cref="UixCombatOverhaulArmorTabLayout.InViewport"/>) and coArmorScrollContentHeight (<see cref="UixCombatOverhaulArmorTabLayout.ScrollContentHeight"/>).
    /// </summary>
    [Fact]
    public void CombatOverhaulArmorTab_JsPorts_MirrorTheCSharpGeometry()
    {
        string js = ReadInterfacesJs();
        Assert.Matches(@"(?m)^export\s+function\s+coArmorSlotId\s*\(\s*zone\s*,\s*column\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorSlotsWidth\s*\(\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorRowsHeight\s*\(\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorContentHeight\s*\(\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorTabLayout\s*\(\s*x\s*,\s*y\s*,\s*width\s*,\s*minHeight\s*,\s*m\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorInViewport\s*\(\s*g\s*,\s*m\s*\)", js);
        Assert.Matches(@"(?m)^export\s+function\s+coArmorScrollContentHeight\s*\(\s*g\s*,\s*tab\s*\)", js);

        AssertJsContains("coArmorSlotId", JsFunctionBody("coArmorSlotId"),
            "return zone >= 0 && zone < A.zones && column >= 0 && column < A.layers ? A.firstArmorSlotId + (A.layers - 1 - column) * A.zones + zone : -1;");
        AssertJsContains("coArmorSlotsWidth", JsFunctionBody("coArmorSlotsWidth"),
            "return COMBAT_OVERHAUL_ARMOR.layers * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;");
        AssertJsContains("coArmorRowsHeight", JsFunctionBody("coArmorRowsHeight"),
            "return COMBAT_OVERHAUL_ARMOR.zones * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;");
        AssertJsContains("coArmorContentHeight", JsFunctionBody("coArmorContentHeight"),
            "return T.edgeGap + T.headerHeight + T.rowGap + T.textHeight + T.legendGap + coArmorRowsHeight() + T.edgeGap;");

        // The JS hard-codes the slider height: it must stay UixFormMetrics.SliderHeight.
        Assert.Equal(20f, UixFormMetrics.SliderHeight);
        AssertJsContains("coArmorTabLayout", JsFunctionBody("coArmorTabLayout"),
            "const up = (v) => (Number.isFinite(v) && v > 0 ? Math.ceil(v) : 0);",
            "const sliderHeight = 20;",
            "const w = Number.isFinite(width) && width > 0 ? Math.floor(width) : 0;",
            "const left = x + T.edgeGap;",
            "const rightEdge = Math.max(left, x + w - T.edgeGap);",
            "const inner = rightEdge - left;",
            "const top = y + T.edgeGap;",
            "const tierWidth = Math.min(up(m.tierLabelWidth), inner);",
            "let buttonWidth = up(m.modeButtonWidth);",
            "const sliderX = left + tierWidth + T.tierLabelGap;",
            "let sliderWidth = rightEdge - T.columnGap - buttonWidth - sliderX;",
            "if (sliderWidth < T.minSliderWidth) {",
            "buttonWidth = Math.max(0, buttonWidth - (T.minSliderWidth - sliderWidth));",
            "sliderWidth = Math.max(0, rightEdge - T.columnGap - buttonWidth - sliderX);",
            "const headerTextY = top + Math.floor((T.headerHeight - T.textHeight) / 2);",
            "const tierLabel = rect(left, headerTextY, tierWidth, T.textHeight);",
            "const tierSlider = rect(sliderX, top + Math.floor((T.headerHeight - sliderHeight) / 2), sliderWidth, sliderHeight);",
            "const modeButton = rect(rightEdge - buttonWidth, top, buttonWidth, T.headerHeight);",
            "const measuredLabel = Math.max(T.minLabelColumnWidth, up(m.labelColumnWidth));",
            "const statWidthFor = (label) => Math.floor(Math.max(0, rightEdge - (left + label + T.columnGap + coArmorSlotsWidth() + T.columnGap)) / A.statColumns);",
            "if (statWidth < T.minStatWidth) {",
            "const deficit = (T.minStatWidth - statWidth) * A.statColumns;",
            "labelWidth = Math.max(T.minLabelColumnWidth, labelWidth - deficit);",
            "const slotsX = left + labelWidth + T.columnGap;",
            "const statsX = slotsX + coArmorSlotsWidth() + T.columnGap;",
            "const fits = statWidth >= T.minStatWidth && labelWidth >= measuredLabel && sliderWidth >= T.minSliderWidth && buttonWidth >= up(m.modeButtonWidth);",
            "const legendY = top + T.headerHeight + T.rowGap;",
            "const bodyPartsLegend = rect(left, legendY, labelWidth, T.textHeight);",
            "const layersLegend = rect(slotsX, legendY, coArmorSlotsWidth(), T.textHeight);",
            "const damageLegends = [0, 1, 2].map((i) => rect(statsX + i * statWidth, legendY, statWidth, T.textHeight));",
            "const damageLegendSpan = rect(statsX, legendY, A.statColumns * statWidth, T.textHeight);",
            "const bodyTop = legendY + T.textHeight + T.legendGap;",
            "const textOffset = Math.floor((slot - T.textHeight) / 2);",
            "const rowY = bodyTop + zone * G.pitch;",
            "zoneLabels.push(rect(left, rowY + textOffset, labelWidth, T.textHeight));",
            "for (let c = 0; c < A.layers; c++) slots.push(rect(slotsX + c * G.pitch, rowY, G.pitch, G.pitch));",
            "for (let c = 0; c < A.statColumns; c++) stats.push(rect(statsX + c * statWidth, rowY + textOffset, statWidth, T.textHeight));",
            "const height = Math.max(coArmorContentHeight(), up(minHeight));",
            "panel: rect(x, y, w, height)");
        AssertJsContains("coArmorInViewport", JsFunctionBody("coArmorInViewport"),
            "const v = characterViewport(g);",
            "return coArmorTabLayout(g.content.x - v.x, g.content.y - v.y, g.content.w, g.content.h, m);");
        AssertJsContains("coArmorScrollContentHeight", JsFunctionBody("coArmorScrollContentHeight"),
            "return Math.max(characterViewport(g).h, bottom(tab.panel));");

        // The formulas above, evaluated in C#: 150 / 405 / 487, slot ids 31 / 23 / 15 for the head row.
        Assert.Equal(150f, UixCombatOverhaulArmorTabLayout.SlotsWidth());
        Assert.Equal(405f, UixCombatOverhaulArmorTabLayout.RowsHeight());
        Assert.Equal(487f, UixCombatOverhaulArmorTabLayout.ContentHeight());
        Assert.Equal(new[] { 31, 23, 15 }, Enumerable.Range(0, 3).Select(c => UixCombatOverhaulArmorCompat.SlotId(0, c)).ToArray());
    }

    /// <summary>
    /// The playground's Armor tab demo (views/interfaces.js combatOverhaulArmorWindow) is the showcase's (InterfacesView
    /// ComposeCombatOverhaulArmorWindow): the same Combat Overhaul window (every group), the tab through InViewport and its scroll height, their
    /// zone / mode / legend texts (the showcase's lang fallbacks) and the same sample stats (the showcase's raw factors through
    /// <see cref="UixCombatOverhaulArmorCompat.FormatStats"/> as "Armor protection", en-US), and the panel is exactly the content's width.
    /// </summary>
    [Fact]
    public void CombatOverhaulArmorSample_PlaygroundMatchesTheShowcase()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        string viewFlat = Regex.Replace(view, @"\s+", " ");
        Assert.Contains("function combatOverhaulArmorWindow(theme)", view);
        Assert.Contains("${combatOverhaulArmorWindow(theme)}", view);
        Assert.Contains("const { window: g } = I.coWindowLayout(C2.tabStripHeight, true, I.CO_ALL_FLAGS);", viewFlat);
        Assert.Contains("const t = I.coArmorInViewport(g, m);", viewFlat);
        Assert.Contains("const total = I.coArmorScrollContentHeight(g, t);", viewFlat);
        Assert.Contains("I.coArmorSlotId(zone, c)", viewFlat);

        string showcase = ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.cs");
        string showcaseFlat = Regex.Replace(showcase, @"\s+", " ");
        Assert.Contains("ComposeCombatOverhaulArmorWindow(composer, context, row);", showcaseFlat);
        Assert.Contains("(UixCharacterDialogGeometry g, _) = UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, "
            + "UixCombatOverhaulSlotFlags.All);", showcaseFlat);
        Assert.Contains("UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, measures);", showcaseFlat);
        Assert.Contains("float content = UixCombatOverhaulArmorTabLayout.ScrollContentHeight(g, t);", showcaseFlat);

        // Texts: the playground's lists are the showcase's lang fallbacks.
        string[] JsStrings(string name)
        {
            Match m = Regex.Match(view, @"(?m)^const\s+" + Regex.Escape(name) + @"\s*=\s*\[(?<body>[^\]]*)\]\s*;");
            Assert.True(m.Success, $"views/interfaces.js: const {name} = [ ... ]; not found.");
            return m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).Select(Unquote).ToArray();
        }
        string[] CsStrings(string name)
        {
            Match m = Regex.Match(showcase, @"string\[\]\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^}]*)\}\s*;");
            Assert.True(m.Success, $"InterfacesView.cs: string[] {name} = {{ ... }}; not found.");
            return m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).Select(Unquote).ToArray();
        }
        string[] zones = JsStrings("CO_ARMOR_ZONES");
        Assert.Equal(UixCombatOverhaulArmorCompat.Zones, zones.Length);
        Assert.Equal(CsStrings("zoneFallbacks"), zones);
        string[] modes = JsStrings("CO_ARMOR_MODES");
        Assert.Equal(UixCombatOverhaulArmorCompat.Modes.Count, modes.Length);
        Assert.Equal(CsStrings("modeFallbacks"), modes);
        Assert.Contains("const legend = ['Piercing', 'Slashing', 'Blunt'];", viewFlat);
        Assert.Equal(new[] { "Piercing", "Slashing", "Blunt" }, UixCombatOverhaulArmorCompat.SplitDamageLegend("Piercing  Slashing  Blunt"));
        Assert.Contains("\"Piercing  Slashing  Blunt\"", showcase);

        // Sample stats: the playground's strings are the showcase's factors formatted like theirs (en-US, "Armor protection").
        Match statsJs = Regex.Match(view, @"(?ms)^const\s+CO_ARMOR_STATS\s*=\s*\[(?<body>.*?)\]\s*;");
        Assert.True(statsJs.Success, "views/interfaces.js: const CO_ARMOR_STATS = [ ... ]; not found.");
        string[][] jsStats = Regex.Matches(statsJs.Groups["body"].Value, @"\[(?<row>[^\[\]]*)\]")
            .Select(r => r.Groups["row"].Value.Split(',').Select(e => Unquote(e.Trim())).ToArray()).ToArray();
        Match factorsCs = Regex.Match(showcase, @"(?s)float\[\]\[\]\s+factors\s*=\s*\{(?<body>.*?)\};");
        Assert.True(factorsCs.Success, "InterfacesView.cs: float[][] factors = { ... }; not found.");
        float[][] factors = Regex.Matches(factorsCs.Groups["body"].Value, @"new\[\]\s*\{(?<row>[^}]*)\}")
            .Select(r => r.Groups["row"].Value.Split(',').Select(e => float.Parse(e.Trim().TrimEnd('f'), CultureInfo.InvariantCulture)).ToArray())
            .ToArray();
        Assert.Equal(UixCombatOverhaulArmorCompat.Zones, jsStats.Length);
        Assert.Equal(UixCombatOverhaulArmorCompat.Zones, factors.Length);
        var enUs = CultureInfo.GetCultureInfo("en-US");
        for (int zone = 0; zone < factors.Length; zone++)
        {
            Assert.Equal(3, factors[zone].Length);
            Assert.Equal(UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, factors[zone][0], factors[zone][1],
                factors[zone][2], enUs), jsStats[zone]);
        }

        // The sample window: the panel at the content's top-left (viewport-relative 0 / 3), exactly 442 wide, scrolling 490 - 384 = 106.
        (UixCharacterDialogGeometry g, _) = UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true,
            UixCombatOverhaulSlotFlags.All);
        var measures = new UixCombatOverhaulArmorMeasures(70f, 130f, 72f);
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, measures);
        UixRect v = UixCharacterDialogLayout.Viewport(g);
        Assert.Equal(new UixRect(0, UixCharacterDialogLayout.VanillaTabBleed, 442, 487), t.Panel);
        Assert.Equal(g.Content.Width, t.Panel.Width);
        Assert.Equal(384f, v.Height);
        Assert.Equal(490f, UixCombatOverhaulArmorTabLayout.ScrollContentHeight(g, t));
    }

    [Fact]
    public void CharacterStatsDrawer_MatchesUixCharacterStatsDrawerLayout()
    {
        AssertConstBlock("CHARACTER_STATS_DRAWER", typeof(UixCharacterStatsDrawerLayout), 13);
    }

    /// <summary>
    /// statsDrawerLayout takes <see cref="UixCharacterStatsDrawerLayout.Compute"/>'s extraContentHeight (default 0, negative /
    /// non-finite → 0) and adds it to the content height before the scroll decision; statsDrawerLabelBox mirrors
    /// <see cref="UixCharacterStatsDrawerLayout.LabelBox"/> (one row high, a heading's at the bottom of its taller row) and
    /// statsDrawerLabelTextOffset mirrors <see cref="UixCharacterStatsDrawerLayout.LabelTextOffset"/> (centred and floored in a
    /// one-line box, 0 from two lines up or for a non-positive line); the drawer demo lays its labels out with both.
    /// </summary>
    [Fact]
    public void CharacterStatsDrawer_JsPorts_ExtraContentHeight_LabelBox_LabelTextOffset()
    {
        Assert.Matches(@"(?m)^export\s+function\s+statsDrawerLayout\s*\(\s*windowHeight\s*,\s*kinds\s*,\s*extraContentHeight\s*=\s*0\s*\)",
            ReadInterfacesJs());
        string layout = JsFunctionBody("statsDrawerLayout");
        AssertJsContains("statsDrawerLayout", layout,
            "contentHeight += Number.isFinite(extraContentHeight) ? Math.max(0, extraContentHeight) : 0;",
            "const scrollable = contentHeight > viewportHeight;");
        Assert.True(layout.IndexOf("contentHeight += Number.isFinite(extraContentHeight)", StringComparison.Ordinal)
            < layout.IndexOf("const scrollable = contentHeight > viewportHeight;", StringComparison.Ordinal),
            $"{InterfacesJsRelativePath}: statsDrawerLayout must add extraContentHeight before the scroll decision; body: {layout}");

        AssertJsContains("statsDrawerLabelBox", JsFunctionBody("statsDrawerLabelBox"),
            "const S = CHARACTER_STATS_DRAWER;",
            "const top = row.kind === 'header' ? row.label.y + Math.max(0, row.label.h - S.rowHeight) : row.label.y;",
            "return rect(row.label.x, top, row.label.w, S.rowHeight);");

        AssertJsContains("statsDrawerLabelTextOffset", JsFunctionBody("statsDrawerLabelTextOffset"),
            "const fin0 = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);",
            "const box = fin0(boxHeight);",
            "const line = fin0(lineHeight);",
            "if (line <= 0 || box >= 2 * line) return 0;",
            "return Math.max(0, Math.floor((box - line) / 2));");

        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Contains("I.statsDrawerLabelTextOffset(S.rowHeight, lineH)", view);
        Assert.Contains("I.statsDrawerLabelBox(r)", view);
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
        AssertConstBlock("MAIN_MENU_SCREEN", typeof(UixMainMenuScreenLayout), 25);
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

    /// <summary>
    /// closeIconRect ports <see cref="UixWorldMapFrameLayout.CloseIconRect"/> at GUI scale 1, so the playground's
    /// <c>closeButtonRect(closeIconRect(W))</c> is <see cref="UixModManagerLayout.WindowCloseRect"/>(W) (the Mods / Worlds /
    /// Settings window close). The JS formulas asserted here are evaluated in C# and compared against the C# geometry.
    /// </summary>
    [Fact]
    public void CloseButtonRectOfCloseIconRect_MatchesWindowCloseRect()
    {
        string iconBody = JsFunctionBody("closeIconRect");
        AssertJsContains("closeIconRect", iconBody,
            "const icon = MAP_FRAME.vanillaCloseIconSize;", "rect(barWidth - icon - 12, 5, icon + 2, icon + 2)");
        string rectBody = JsFunctionBody("closeButtonRect");
        AssertJsContains("closeButtonRect", rectBody,
            "const cx = iconRect.x + iconRect.w / 2;", "const cy = iconRect.y + iconRect.h / 2;");

        foreach (double w in new[] { 920d, 1000d, 576d, 808.5d, 808d, 807.9d })
        {
            double icon = UixWorldMapFrameLayout.VanillaCloseIconSize;
            double ix = w - icon - 12, iy = 5, iw = icon + 2, ih = icon + 2; // closeIconRect(w)
            double s = UixCloseButtonStyles.CompactSize;
            double jsX = JsRoundHalfUp(ix + iw / 2 - s / 2), jsY = JsRoundHalfUp(iy + ih / 2 - s / 2); // closeButtonRect
            var cs = UixModManagerLayout.WindowCloseRect(w);
            Assert.True(Math.Abs(jsX - cs.X) < 1e-3 && Math.Abs(jsY - cs.Y) < 1e-3 && cs.Width == s && cs.Height == s,
                $"W {w}: JS ({jsX}, {jsY}, {s}, {s}) vs C# {cs}");
        }
    }

    /// <summary>pixel.js roundHalfUp: floor, plus one when the fraction is at least 0.5.</summary>
    private static double JsRoundHalfUp(double v)
    {
        double r = Math.Floor(v);
        return v - r >= 0.5 ? r + 1 : r;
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

    /// <summary>
    /// mainMenuWorldTabs / mainMenuWorldTabStrip mirror <see cref="UixMainMenuLayout.WorldTabs(UixRect, IReadOnlyList{float}, float)"/> /
    /// <c>WorldTabStrip</c> (R13 row): a count or a list of content widths, each tab the design width grown to its content (rowGrow),
    /// width and spacing rounded each and accumulated on whole px.
    /// </summary>
    [Fact]
    public void MainMenuWorldTabs_JsPort_GrowsToContent_WholePxRow()
    {
        string tabs = JsFunctionBody("mainMenuWorldTabs");
        AssertJsContains("mainMenuWorldTabs", tabs,
            "const s = safeScale(scale);",
            "const contents = Array.isArray(countOrWidths) ? countOrWidths : Array.from({ length: Math.max(0, countOrWidths | 0) }, () => 0);",
            "const y = roundHalfUp(Math.max(0, dialog.y - (M.worldTabDialogGap + M.worldTabStripPadding + M.worldTabHeight) * s - pad) + pad);",
            "const h = roundHalfUp(y + M.worldTabHeight * s) - y;",
            "let x = roundHalfUp(dialog.x + (M.worldTabIndent + M.worldTabStripPadding) * s);",
            "const gap = roundHalfUp(M.worldTabSpacing * s);",
            "const w = roundHalfUp(rowGrow(M.worldTabWidth, c) * s);",
            "const r = rect(x, y, w, h);",
            "x += w + gap;");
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
            "rect(M.padding + M.progressLeft, M.padding + rowTop + centerUnscaled(M.slotSize, M.progressHeight), M.progressRight - M.progressLeft, M.progressHeight)");

        AssertJsContains("firepitLayout", JsFunctionBody("firepitLayout"),
            "fuelTemperature: rect(M.padding + M.progressLeft, fuel.y + centerUnscaled(M.slotSize, M.temperatureHeight), M.fuelTemperatureWidth, M.temperatureHeight),");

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
        "UixSystemDialogLayout.cs", "UixMixingBowl.cs",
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
        AssertConstBlock("MAIN_MENU_STYLE", typeof(UixMainMenuStyles), 10);
    }

    [Fact]
    public void DeathScreen_MatchesUixDeathScreenLayout()
    {
        AssertConstBlock("DEATH_SCREEN", typeof(UixDeathScreenLayout), 8);
    }

    [Fact]
    public void SettingsWindow_MatchesUixSettingsWindowLayout()
    {
        AssertConstBlock("SETTINGS_WINDOW", typeof(UixSettingsWindowLayout), 34);
    }

    [Fact]
    public void NavOverflow_MatchesUixNavOverflow()
    {
        AssertConstBlock("NAV_OVERFLOW", typeof(UixNavOverflow), 4);
    }

    [Fact]
    public void SettingsStyles_MatchesUixSettingsStyles()
    {
        AssertConstBlock("SETTINGS_STYLES", typeof(UixSettingsStyles), 1);
    }

    [Fact]
    public void NavOverflowStep_PortUsesTheEndTolerance_AndClamps()
    {
        // No JS engine: the port's shape must keep the C# rules (tolerance from NAV_OVERFLOW, floor/ceil + 1 entry, clamp 0 .. max).
        string src = ReadInterfacesJs();
        Match m = Regex.Match(src, @"export function navOverflowStep\([^)]*\)\s*\{(?<body>.*?)\n\}", RegexOptions.Singleline);
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export function navOverflowStep(...)'.");
        string body = m.Groups["body"].Value;
        Assert.Contains("NAV_OVERFLOW.endTolerance / pitch", body);
        Assert.Contains("(Math.floor(index + tol) + 1) * pitch", body);
        Assert.Contains("(Math.ceil(index - tol) - 1) * pitch", body);
        Assert.Contains("Math.min(Math.max(target, 0), max)", body);
    }

    [Fact]
    public void SettingsViewportWithBar_PortGuardsNonPositiveAndInfiniteBars_LikeCSharp()
    {
        // C# ViewportWithBar: !(barHeight > 0f) || !float.IsFinite(barHeight) -> no bar. The JS port must keep both guards.
        string src = ReadInterfacesJs();
        Match m = Regex.Match(src, @"export function settingsViewportWithBar\([^)]*\)\s*\{(?<body>.*?)\n\}", RegexOptions.Singleline);
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export function settingsViewportWithBar(...)'.");
        string body = m.Groups["body"].Value;
        Assert.Contains("if (!(barHeight > 0) || !Number.isFinite(barHeight)) return { viewport, bar: null };", body);
        Assert.Contains("Math.min(barHeight, viewport.h)", body);
        Assert.Contains("Math.max(0, viewport.h - bar - SETTINGS_WINDOW.actionBarGap)", body);
    }

    [Fact]
    public void HotkeyInput_MatchesUixHotkeyInput()
    {
        AssertConstBlock("HOTKEY_INPUT", typeof(UixHotkeyInput), 8);
    }

    [Fact]
    public void TextDialog_MatchesUixTextDialogLayout()
    {
        AssertConstBlock("TEXT_DIALOG", typeof(UixTextDialogLayout), 38);
    }

    // ---------- TODO-0421: measured button rows in the text dialog / handbook / character creation / barrel ports ----------

    [Fact]
    public void TextDialog_ButtonGap_IsButtonRowGap8()
    {
        Assert.Equal(8f, UixTextDialogLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixTextDialogLayout.ButtonGap);
        Assert.Contains(Entries("TEXT_DIALOG", NumberPattern), e => e.Key == "buttonGap" && e.Value == "8");
    }

    [Fact]
    public void InterfacesJs_ImportsRowPlaceAndRowTotal()
    {
        Assert.Matches(@"import\s*\{[^}]*\browPlace\b[^}]*\}\s*from\s*'\./controls-consts\.js'", ReadInterfacesJs());
        Assert.Matches(@"import\s*\{[^}]*\browTotal\b[^}]*\}\s*from\s*'\./controls-consts\.js'", ReadInterfacesJs());
    }

    [Fact]
    public void TextInputDialogLayout_JsPort_MeasuredRow()
    {
        Assert.Matches(@"export\s+function\s+textInputDialogLayout\s*\(\s*maxWidth\s*,\s*maxHeight\s*,\s*insets\s*,\s*controlHeight\s*,\s*inkLineHeight\s*,\s*cancelRequired\s*=\s*0\s*,\s*saveRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("textInputDialogLayout", JsFunctionBody("textInputDialogLayout"),
            "const design = [T.textInputButtonWidth, T.fontSizeWidth, T.textInputButtonWidth];",
            "const required = [cancelRequired, T.fontSizeWidth, saveRequired];",
            "const cw = Math.max(fieldW, T.textInputMinContentWidth, rowTotal(rowGrow(design, required), T.buttonGap));",
            "const field = rect(P + Math.floor((cw - fieldW) / 2), DIALOG_SHELL.contentTop, fieldW, fieldH);",
            "const [cancel, fontSize, save] = rowPlace(design, required, 1, 1, P, y, cw, h, T.buttonGap);");
    }

    [Fact]
    public void SignPostLayout_JsPort_MeasuredRow()
    {
        Assert.Matches(@"export\s+function\s+signPostLayout\s*\(\s*labelWidth\s*,\s*inputHeight\s*,\s*buttonHeight\s*,\s*cancelRequired\s*=\s*0\s*,\s*saveRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("signPostLayout", JsFunctionBody("signPostLayout"),
            "const cw = lw + T.signPostLabelGap + T.signPostInputWidth;",
            "const [cancel, save] = rowPlace([T.signPostButtonWidth, T.signPostButtonWidth], [cancelRequired, saveRequired], 1, 1, P, y, cw, bh, T.buttonGap);");
    }

    [Fact]
    public void ReadonlyBookLayout_JsPort_MeasuredRow_PageCentred()
    {
        Assert.Matches(@"export\s+function\s+readonlyBookLayout\s*\([^)]*buttonHeight\s*,\s*closeRequired\s*=\s*0\s*,\s*transcribeRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("readonlyBookLayout", JsFunctionBody("readonlyBookLayout"),
            "const pageW = T.bookPageWidth + 2 * T.bookPagePaddingX;",
            "const design = transcribe ? [T.bookButtonWidth, T.bookWideButtonWidth] : [T.bookButtonWidth];",
            "const required = transcribe ? [closeRequired, transcribeRequired] : [closeRequired];",
            "const cw = Math.max(pageW, rowTotal(rowGrow(design, required), T.buttonGap));",
            "const page = rect(P + Math.floor((cw - pageW) / 2), DIALOG_SHELL.contentTop, pageW, textH + 2 * T.bookPagePaddingY);",
            "const buttons = rowPlace(design, required, 1, transcribe ? 1 : 0, P, y, cw, h, T.buttonGap);",
            "close: buttons[0], action: transcribe ? buttons[1] : tdEmpty()");
    }

    [Fact]
    public void EditableBookLayout_JsPort_MeasuredRow_FieldCentred()
    {
        Assert.Matches(@"export\s+function\s+editableBookLayout\s*\([^)]*buttonHeight\s*,\s*cancelRequired\s*=\s*0\s*,\s*signRequired\s*=\s*0\s*,\s*saveRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("editableBookLayout", JsFunctionBody("editableBookLayout"),
            "const fieldW = T.bookPageWidth + l + tdSize(insets.r);",
            "const design = [T.bookButtonWidth, T.bookButtonWidth, T.bookWideButtonWidth];",
            "const required = [cancelRequired, signRequired, saveRequired];",
            "const cw = Math.max(fieldW, rowTotal(rowGrow(design, required), T.buttonGap));",
            "const title = rect(P, DIALOG_SHELL.contentTop, cw, tdSize(inputHeight));",
            "const page = rect(P + Math.floor((cw - fieldW) / 2), bottom(title) + T.bookTitleGap, fieldW, textH + t + tdSize(insets.b));",
            "const [close, sign, action] = rowPlace(design, required, 1, 1, P, y, cw, h, T.buttonGap);");
    }

    [Fact]
    public void JournalReaderLayout_JsPort_MeasuredRow_NumberBetween()
    {
        Assert.Matches(@"export\s+function\s+journalReaderLayout\s*\(\s*buttonHeight\s*,\s*listWidth\s*,\s*previousRequired\s*=\s*0\s*,\s*nextRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("journalReaderLayout", JsFunctionBody("journalReaderLayout"),
            "const [previous, next] = rowPlace([T.journalNavButtonWidth, T.journalNavButtonWidth], [previousRequired, nextRequired], 1, 1, P, y, T.journalPageWidth, h, 2 * T.journalNavTextGap);",
            "const numberX = previous.x + previous.w + T.journalNavTextGap;",
            "pageNumber: rect(numberX, y, Math.max(0, next.x - T.journalNavTextGap - numberX), h)");
    }

    [Fact]
    public void ConfirmLayout_JsPort_MeasuredRow()
    {
        Assert.Matches(@"export\s+function\s+confirmLayout\s*\(\s*textHeight\s*,\s*buttonHeight\s*,\s*cancelRequired\s*=\s*0\s*,\s*confirmRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("confirmLayout", JsFunctionBody("confirmLayout"),
            "const [cancel, confirm] = rowPlace([T.confirmButtonWidth, T.confirmButtonWidth], [cancelRequired, confirmRequired], 1, 1, P, y, T.confirmTextWidth, h, T.buttonGap);");
    }

    [Fact]
    public void HandbookLayout_JsPort_MeasuredRows_NarrowerBack()
    {
        Assert.Matches(@"export\s+function\s+handbookLayout\s*\(\s*controlHeight\s*,\s*listHeight\s*,\s*backRequired\s*=\s*0\s*,\s*closeHandbookRequired\s*=\s*0\s*,\s*overviewRequired\s*=\s*0\s*,\s*closeRequired\s*=\s*0\s*,\s*navPreferred\s*=\s*0\s*\)",
            ReadInterfacesJs());
        AssertJsContains("handbookLayout", JsFunctionBody("handbookLayout"),
            "const listRow = rowPlace([H.backWidth, H.closeHandbookWidth], [backRequired, closeHandbookRequired], 1, 1, mainX, by, mainW, ch, GAP_ROLES.buttonRow);",
            "const pageRow = rowPlace([H.backWidth, H.overviewWidth, H.closeWidth], [backRequired, overviewRequired, closeRequired], 1, 1, mainX, by, mainW, ch, GAP_ROLES.buttonRow);",
            "back: listRow[0].w <= pageRow[0].w ? listRow[0] : pageRow[0], closeHandbook: listRow[1],",
            "overview: pageRow[1], close: pageRow[2],");
    }

    // ---------- Measured nav / portrait columns (TODO-0428 / 0429 / 0430) ----------

    /// <summary>Whitespace-normalised right-hand side of <c>export const {name} = ...;</c> (an arrow function, possibly multi-line).</summary>
    private static string JsConstArrowBody(string name)
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?ms)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*(?<body>.*?);\s*$");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: export const {name} = ...; not found.");
        return Regex.Replace(m.Groups["body"].Value, @"\s+", " ").Trim();
    }

    /// <summary>handbookNavWidth mirrors <see cref="UixHandbookLayout.NavWidthFor"/>; handbookLayout sizes the nav column and Pause with it.</summary>
    [Fact]
    public void HandbookLayout_JsPort_MeasuredNavColumn()
    {
        Assert.Equal(
            "(preferred) => (Number.isFinite(preferred) && preferred > 0 ? Math.min(Math.max(Math.ceil(preferred), HANDBOOK.navWidth), HANDBOOK.navMaxWidth) : HANDBOOK.navWidth)",
            JsConstArrowBody("handbookNavWidth"));
        AssertJsContains("handbookLayout", JsFunctionBody("handbookLayout"),
            "const navW = handbookNavWidth(navPreferred);",
            "const mainX = P + navW + H.navGap;",
            "nav: rect(P, top, navW, mainH), pause: rect(P, by, navW, ch),");
        Assert.DoesNotContain("H.navWidth", JsFunctionBody("handbookLayout"));
    }

    /// <summary>settingsNavWidth mirrors <see cref="UixSettingsWindowLayout.NavWidthFor"/>; settingsWindowLayout's left column uses it.</summary>
    [Fact]
    public void SettingsWindowLayout_JsPort_MeasuredNavColumn()
    {
        Assert.Matches(@"(?m)^export\s+function\s+settingsNavWidth\s*\(\s*windowWidth\s*,\s*preferred\s*\)", ReadInterfacesJs());
        AssertJsContains("settingsNavWidth", JsFunctionBody("settingsNavWidth"),
            "if (!Number.isFinite(preferred) || preferred <= 0) return S.navWidth;",
            "const win = Number.isFinite(windowWidth) && windowWidth > 0 ? windowWidth : 0;",
            "const max = Math.max(S.navWidth, Math.min(S.navMaxWidth, roundHalfUp(win * S.navMaxRatio)));",
            "return Math.min(Math.max(Math.ceil(preferred), S.navWidth), max);");
        Assert.Matches(@"(?m)^export\s+function\s+settingsWindowLayout\s*\(\s*screenWidth\s*,\s*screenHeight\s*,\s*navPreferred\s*=\s*0\s*\)", ReadInterfacesJs());
        string layout = JsFunctionBody("settingsWindowLayout");
        AssertJsContains("settingsWindowLayout", layout,
            "const navW = settingsNavWidth(width, navPreferred);",
            "const search = rect(pad, top, navW, S.searchHeight);",
            "const back = rect(pad, bottom - S.backHeight, navW, S.backHeight);",
            "const nav = rect(pad, navTop, navW, Math.max(0, back.y - S.navGap - navTop));",
            "const contentX = pad + navW + S.columnGap;");
        Assert.DoesNotContain("S.navWidth", layout);
    }

    /// <summary>npcPortraitColumnWidth mirrors <see cref="UixNpcDialogueLayout.PortraitColumnWidth"/>; npcDialogueLayout's column uses it.</summary>
    [Fact]
    public void NpcDialogueLayout_JsPort_MeasuredPortraitColumn()
    {
        Assert.Equal("(goodbyeRequired) => Math.min(rowGrow(NPC_DIALOGUE.portraitWidth, goodbyeRequired), NPC_DIALOGUE.portraitMaxWidth)",
            JsConstArrowBody("npcPortraitColumnWidth"));
        Assert.Matches(
            @"(?m)^export\s+function\s+npcDialogueLayout\s*\(\s*answerTextHeights\s*,\s*controlHeight\s*,\s*nameHeight\s*,\s*professionHeight\s*,\s*goodbyeRequired\s*=\s*0\s*\)",
            ReadInterfacesJs());
        string layout = JsFunctionBody("npcDialogueLayout");
        AssertJsContains("npcDialogueLayout", layout,
            "const cw = npcPortraitColumnWidth(goodbyeRequired);",
            "const portrait = rect(P, top, cw, N.portraitHeight);",
            "const name = nh > 0 ? rect(P, bottom(portrait) + N.nameGap, cw, nh) : rect(P, bottom(portrait), 0, 0);",
            "const profession = rect(P, profTop, ph > 0 ? cw : 0, ph);",
            "const x = P + cw + N.columnGap;",
            "answers, goodbye: rect(P, top + body - ch, cw, ch),");
        Assert.DoesNotContain("N.portraitWidth", layout);
    }

    /// <summary>
    /// TODO-0431: the Interfaces view measures what the C# dialogs measure: the handbook nav column (category list without icons, or the
    /// Pause game switch), the settings page list (+ the 12 px scroll gutter, <see cref="UixScrollView.Gutter"/>, when it overflows) and the
    /// NPC Goodbye button.
    /// </summary>
    [Fact]
    public void ViewJs_MeasuresNavColumnsAndGoodbye_LikeTheDialogs()
    {
        string view = Regex.Replace(ReadRepoFile("playground", "js", "views", "interfaces.js"), @"\s+", " ");
        Assert.Matches(@"import \{[^}]*\bnavListPreferredWidth\b[^}]*\} from '\.\./controls-consts\.js';", view);

        Assert.Contains("const handbookButtonWidths = () => [buttonWidth('Back'), buttonWidth('Close Handbook'), buttonWidth('Overview'), buttonWidth('Close'), handbookNavPreferred()];", view);
        Assert.Contains("const nav = navListPreferredWidth(HANDBOOK_TABS.map(([name]) => measure(name, fonts.navTab)), lastTheme.spacing.base, { withIcons: false });", view);
        Assert.Contains("return Math.max(nav, switchWidth('Pause game'));", view);
        Assert.Contains("I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT, ...handbookButtonWidths())", view);

        Match gutter = Regex.Match(view, @"return navListPreferredWidth\(labels, lastTheme\.spacing\.base\) \+ \(overflow \? (?<g>\d+) : 0\);");
        Assert.True(gutter.Success, "views/interfaces.js: settingsNavPreferred no longer adds the scroll gutter on overflow.");
        Assert.Equal(UixScrollView.Gutter, float.Parse(gutter.Groups["g"].Value, CultureInfo.InvariantCulture));
        Assert.Contains("I.settingsWindowLayout(SETTINGS_SCREEN.w, SETTINGS_SCREEN.h, settingsNavPreferred(pages, opts.overflow))", view);
        // pages must be defined before the layout call measures them.
        Assert.True(view.IndexOf("const pages = opts.pages ?? SETTINGS_PAGES;", StringComparison.Ordinal)
            < view.IndexOf("settingsNavPreferred(pages, opts.overflow)", StringComparison.Ordinal), "settingsWindow: pages used before defined.");

        Assert.Contains("I.npcDialogueLayout(heights, ch, tdLine(theme, 'base'), tdLine(theme, 'xs'), buttonWidth('Goodbye!'))", view);
    }

    /// <summary>The main-menu settings mock measures its page list too and passes it to settingsWindowLayoutForSize.</summary>
    [Fact]
    public void MainMenuSettingsView_MeasuresThePageList()
    {
        string view = Regex.Replace(ReadRepoFile("playground", "js", "views", "mainmenu-settings.js"), @"\s+", " ");
        Assert.Contains("import { navListPreferredWidth } from '../controls-consts.js';", view);
        Assert.Contains("const navPreferred = navListPreferredWidth(visiblePages().map((p) => measure(p.title, f.navTab)), theme.spacing.base);", view);
        Assert.Contains("const g = settingsWindowLayoutForSize(size.w, size.h, navPreferred);", view);
    }

    /// <summary>
    /// views/mainmenu-worlds.js lays its windows out again once the web fonts load (button widths are measured), without stealing focus:
    /// through font-load.js relayoutWhenFontsReady (TODO-0435), which skips a detached host and a host that holds the focused element, so
    /// relayout itself no longer checks either (covered by <see cref="FontLoadPlaygroundJsSyncTests"/>).
    /// </summary>
    [Fact]
    public void WorldsView_RelaysOutOnFontsReady_SkippingFocusedHosts()
    {
        string raw = ReadRepoFile("playground", "js", "views", "mainmenu-worlds.js");
        Match fn = Regex.Match(raw, @"(?ms)^function\s+relayout\s*\(\s*host\s*\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, "views/mainmenu-worlds.js: function relayout(host) { ... } not found.");
        string body = Regex.Replace(fn.Groups["body"].Value, @"\s+", " ").Trim();
        Assert.Contains("if (!st || !size || !lastTheme) return;", body);
        Assert.Contains("host.innerHTML = windowHtml(lastTheme, st, size.w, size.h);", body);
        Assert.Contains("initWidgets(host);", body);
        Assert.Contains("afterRender(id);", body);
        Assert.DoesNotContain(".focus(", body);

        string view = Regex.Replace(raw, @"\s+", " ");
        Assert.Contains("import { relayoutWhenFontsReady } from '../font-load.js';", view);
        Assert.Contains("relayoutWhenFontsReady([host], relayout);", view);
        Assert.Contains("relayoutWhenFontsReady(() => root.querySelectorAll('[data-wd-host]'), relayout);", view);
        // Every font-ready relayout goes through the shared helper (its connected / focus checks).
        Assert.DoesNotContain("document.fonts", view);
        Assert.DoesNotMatch(@"\.forEach\(relayout\)", view);
    }

    /// <summary>
    /// The waypoint dialog's buttons: the showcase (InterfacesView.ComposeWaypoint) and the playground both place them with the
    /// measured-row helper (<see cref="UixRowFit.Row"/> / rowPlace: design width a minimum, Cancel left, Save right, Delete centred).
    /// </summary>
    [Fact]
    public void Waypoint_ShowcaseAndPlayground_UseTheMeasuredRow()
    {
        string cs = Regex.Replace(ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.cs"), @"\s+", " ");
        Assert.Contains("UixRect[] buttons = UixRowFit.Row(design, required, 1, 1, (float)(x + pad), (float)(y + buttonY), (float)contentWidth, (float)buttonHeight, UixGapRoles.ButtonRow);", cs);
        Assert.Contains("float bw = (float)UixWaypointDialogLayout.ButtonWidth;", cs);
        string js = Regex.Replace(ReadRepoFile("playground", "js", "views", "interfaces.js"), @"\s+", " ");
        Assert.Contains("const row = rowPlace(labels.map(() => W.buttonWidth), labels.map((t) => buttonWidth(t)), 1, 1, P, buttonY, W.contentWidth, buttonHeight, I.GAP_ROLES.buttonRow);", js);

        // At the design widths the measured row puts the buttons where the old fixed layout did (left, centre, right).
        float bw = (float)UixWaypointDialogLayout.ButtonWidth;
        float cw = (float)UixWaypointDialogLayout.ContentWidth;
        UixRect[] row = UixRowFit.Row(new[] { bw, bw, bw }, new[] { 0f, 0f, 0f }, 1, 1, 10f, 0f, cw, 36f, UixGapRoles.ButtonRow);
        Assert.Equal(new UixRect(10f, 0f, bw, 36f), row[0]);
        Assert.Equal(new UixRect(10f + MathF.Floor((cw - bw) / 2f), 0f, bw, 36f), row[1]);
        Assert.Equal(new UixRect(10f + cw - bw, 0f, bw, 36f), row[2]);
    }

    [Fact]
    public void CcShowDressedRect_JsPort_MirrorsShowDressedRect()
    {
        Assert.Matches(@"export\s+function\s+ccShowDressedRect\s*\(\s*previewX\s*,\s*previewBottom\s*,\s*required\s*\)", ReadInterfacesJs());
        AssertJsContains("ccShowDressedRect", JsFunctionBody("ccShowDressedRect"),
            "const w = Math.min(rowGrow(C2.toggleWidth, required), C2.previewWidth);",
            "return rect(previewX + centerUnscaled(C2.previewWidth, w), previewBottom + C2.toggleGap, w, C2.toggleHeight);");
    }

    [Fact]
    public void CharacterCreationAndBarberLayouts_JsPorts_MeasuredRows()
    {
        Assert.Matches(@"export\s+function\s+characterCreationLayout\s*\(\s*parts\s*,\s*controlHeight\s*,\s*labelHeight\s*,\s*tabStripHeight\s*,\s*labels\s*=\s*\{\s*\}\s*\)",
            ReadInterfacesJs());
        AssertJsContains("characterCreationLayout", JsFunctionBody("characterCreationLayout"),
            "const [randomize, lastSelection, confirmSkin] = rowPlace([C2.randomizeWidth, C2.lastSelectionWidth, C2.confirmWidth], [labels.randomize ?? 0, labels.lastSelection ?? 0, labels.confirmSkin ?? 0], 2, 1, P, by, contentWidth, ch, C2.buttonGap);",
            "const [confirmClass] = rowPlace([C2.confirmWidth], [labels.confirmClass ?? 0], 0, 1, P, by, contentWidth, ch, C2.buttonGap);",
            "showDressed: ccShowDressedRect(previewX, preview.y + preview.h, labels.showDressed ?? 0),");
        Assert.Matches(@"export\s+function\s+barberLayout\s*\(\s*parts\s*,\s*controlHeight\s*,\s*labelHeight\s*,\s*noteHeight\s*,\s*labels\s*=\s*\{\s*\}\s*\)",
            ReadInterfacesJs());
        AssertJsContains("barberLayout", JsFunctionBody("barberLayout"),
            "const [cancel, confirm] = rowPlace([C2.cancelWidth, C2.confirmWidth], [labels.cancel ?? 0, labels.confirmSkin ?? 0], 1, 1, P, by, right - P, ch, C2.buttonGap);",
            "showDressed: ccShowDressedRect(previewX, preview.y + preview.h, labels.showDressed ?? 0), cancel, confirm,");
    }

    [Fact]
    public void BarrelLayout_JsPort_SealGrownAndCapped()
    {
        Assert.Matches(@"export\s+function\s+barrelLayout\s*\(\s*sealRequired\s*=\s*0\s*\)", ReadInterfacesJs());
        AssertJsContains("barrelLayout", JsFunctionBody("barrelLayout"),
            "const seal = rect(M.padding, bottom(input) + M.sealGap, Math.min(rowGrow(M.sealWidth, sealRequired), M.barrelMeterX - M.sealGap), M.sealHeight);");
    }

    /// <summary>The C# showcase's scrolling recipe selector uses as many recipes as the playground demo (RECIPE_SCROLL_SAMPLE, TODO-0419).</summary>
    [Fact]
    public void RecipeScrollSample_ShowcaseMatchesPlayground()
    {
        string js = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Match jsSample = Regex.Match(js, @"(?m)^const\s+RECIPE_SCROLL_SAMPLE\s*=\s*(?<n>\d+)\s*;");
        Assert.True(jsSample.Success, "playground/js/views/interfaces.js: const RECIPE_SCROLL_SAMPLE = <n>; not found.");
        string cs = ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.RecipeScroll.cs");
        Match csSample = Regex.Match(cs, @"private\s+const\s+int\s+RecipeScrollSample\s*=\s*(?<n>\d+)\s*;");
        Assert.True(csSample.Success, "InterfacesView.RecipeScroll.cs: private const int RecipeScrollSample = <n>; not found.");
        Assert.Equal(jsSample.Groups["n"].Value, csSample.Groups["n"].Value);
        Assert.Equal("52", csSample.Groups["n"].Value);
        Assert.True(UixSelectorDialogLayout.RecipeSelector(52).MaxScroll > 0f, "52 recipes must scroll (more rows than RecipeMaxVisibleRows).");
    }

    [Fact]
    public void Handbook_MatchesUixHandbookLayout()
    {
        AssertConstBlock("HANDBOOK", typeof(UixHandbookLayout), 19);
    }

    [Fact]
    public void FlatListGroup_MatchesUixFlatListGroupLayout()
    {
        AssertConstBlock("FLAT_LIST_GROUP", typeof(UixFlatListGroupLayout), 4);
    }

    /// <summary>FLAT_LIST_GROUP_CLASS (a string scalar) = <see cref="UixFlatListGroupStyles.GroupClass"/>.</summary>
    [Fact]
    public void FlatListGroupClass_MatchesUixFlatListGroupStylesGroupClass()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+FLAT_LIST_GROUP_CLASS\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find \"export const FLAT_LIST_GROUP_CLASS = '...';\".");
        Assert.Equal(UixFlatListGroupStyles.GroupClass, m.Groups["v"].Value);
        Assert.Equal("flatlist.group", m.Groups["v"].Value);
    }

    /// <summary>The playground's group header demo row carries the class, so a Style export targets <c>flatlist.group</c>.</summary>
    [Fact]
    public void FlatListGroup_PlaygroundDemoCarriesTheClass()
    {
        string view = ReadRepoFile("playground", "js", "views", "interfaces.js");
        Assert.Contains("data-uix-style=\"${I.FLAT_LIST_GROUP_CLASS}\"", view);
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
        AssertConstBlock("NPC_DIALOGUE", typeof(UixNpcDialogueLayout), 25);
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

    [Fact]
    public void DevToolTabs_MatchesUixDevToolTabsLayout()
    {
        AssertConstBlock("DEV_TOOL_TABS", typeof(UixDevToolTabsLayout), 5);
    }

    // ---------- Cinematic title cards (FEAT-0078) ----------

    [Fact]
    public void TitleCardTiming_MatchesUixTitleCardTiming()
    {
        AssertConstBlock("TITLE_CARD_TIMING", typeof(UixTitleCardTiming), 8);
    }

    [Fact]
    public void TitleCardLayout_MatchesUixTitleCardLayout()
    {
        AssertConstBlock("TITLE_CARD_LAYOUT", typeof(UixTitleCardLayout), 11);
    }

    /// <summary>TITLE_CARD_STYLE mirrors the numeric consts of <see cref="UixTitleCardStyles"/> (not the UixTextSize consts).</summary>
    [Fact]
    public void TitleCardStyle_MatchesUixTitleCardStyles()
    {
        AssertConstBlock("TITLE_CARD_STYLE", typeof(UixTitleCardStyles), 6);
        AssertConstSubset("TITLE_CARD_STYLE", typeof(UixTitleCardStyles),
            "ShadowAlpha", "ShadowOffset", "RuleAlpha", "ScrimAlpha", "SubtitleAlpha", "TitleSizeFactor");
    }

    /// <summary>TITLE_CARD_CLASSES (a string array) = <see cref="UixTitleCardStyles.Classes"/>, in registration order.</summary>
    [Fact]
    public void TitleCardClasses_MatchUixTitleCardStylesClassesInOrder()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+TITLE_CARD_CLASSES\s*=\s*\[(?<body>[^\]]*)\]\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export const TITLE_CARD_CLASSES = [ ... ];'.");
        string[] entries = m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        Assert.All(entries, e => Assert.Matches(@"^'[a-z.]+'$", e));
        Assert.Equal(UixTitleCardStyles.Classes.ToArray(), entries.Select(Unquote).ToArray());
    }

    // ---------- Cinematic transitions (FEAT-0077) ----------

    [Fact]
    public void CinematicTiming_MatchesUixCinematicTransitionTiming()
    {
        AssertConstBlock("CINEMATIC_TIMING", typeof(UixCinematicTransitionTiming), 12);
    }

    [Fact]
    public void LetterboxLayout_MatchesUixLetterboxLayout()
    {
        AssertConstBlock("LETTERBOX_LAYOUT", typeof(UixLetterboxLayout), 2);
    }

    [Fact]
    public void CinematicStyle_MatchesUixCinematicStyles()
    {
        AssertConstBlock("CINEMATIC_STYLE", typeof(UixCinematicStyles), 2);
        AssertConstSubset("CINEMATIC_STYLE", typeof(UixCinematicStyles), "FadeAlpha", "LetterboxAlpha");
    }

    /// <summary>CINEMATIC_CLASSES (a string array) = <see cref="UixCinematicStyles.Classes"/>, in registration order.</summary>
    [Fact]
    public void CinematicClasses_MatchUixCinematicStylesClassesInOrder()
    {
        Match m = Regex.Match(ReadInterfacesJs(), @"(?m)^export\s+const\s+CINEMATIC_CLASSES\s*=\s*\[(?<body>[^\]]*)\]\s*;");
        Assert.True(m.Success, $"{InterfacesJsRelativePath}: could not find 'export const CINEMATIC_CLASSES = [ ... ];'.");
        string[] entries = m.Groups["body"].Value.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        Assert.All(entries, e => Assert.Matches(@"^'[a-z.]+'$", e));
        Assert.Equal(UixCinematicStyles.Classes.ToArray(), entries.Select(Unquote).ToArray());
    }

    // ---------- Completeness / wiring ----------

    [Fact]
    public void InterfacesJs_HasNoUnsyncedConstBlocks()
    {
        // Every exported object-literal block is one of the synced blocks above (a new block needs a sync test).
        string[] synced =
        {
            "DIALOG_SHELL", "GAP_ROLES", "TITLE_BAR", "TITLE_BAR_SWITCH", "FORM_SWITCH", "SCROLLBAR", "RESIZE_GRIP", "SLOT_GRID_DIALOG",
            "MACHINE_DIALOG", "SELECTOR_DIALOG", "WAYPOINT_DIALOG", "MAP_SIZING", "MAP_FRAME", "MAP_SIDEBAR",
            "LEGACY_SCROLLBAR", "LEGACY_STYLES", "INVENTORY_DIALOG", "CHARACTER_DIALOG", "CHARACTER_STATS_DRAWER", "DEATH_SCREEN",
            "HUD_PANEL", "HUD_STATBAR", "HUD_STATBAR_STYLE", "ITEM_TOOLTIP", "ITEM_TOOLTIP_CARD_CLASS", "KEY_HINT", "INGAME_ERROR", "INGAME_DISCOVERY",
            "BOSS_BAR_LABEL", "BOSS_BAR_LABEL_CLASS", "TITLE_CARD_TIMING", "TITLE_CARD_LAYOUT", "TITLE_CARD_STYLE",
            "TITLE_CARD_CLASSES", // array, synced by TitleCardClasses_MatchUixTitleCardStylesClassesInOrder
            "CINEMATIC_TIMING", "LETTERBOX_LAYOUT", "CINEMATIC_STYLE",
            "CINEMATIC_CLASSES", // array, synced by CinematicClasses_MatchUixCinematicStylesClassesInOrder
            "BLOCK_INFO_HUD", "HUD_PLACEMENT", "HUD_TOOL_MODE_CLASS", "HUD_EXTRA_STATBAR_CLASS_PREFIX",
            "HUD_SATIETY_SPLIT", "HOD_DEFICIT_CLASS", "HOD_DEFICIT_OWN_COLOR", // HOD_*: string scalars, synced by HodDeficitClass_* / HodDeficitOwnColor_*
            "SETTINGS_WINDOW", "NAV_OVERFLOW", "SETTINGS_STYLES", "HOTKEY_INPUT", "TEXT_DIALOG", "HANDBOOK", "FLAT_LIST", "FLAT_LIST_STYLE",
            "FLAT_LIST_GROUP", "FLAT_LIST_GROUP_CLASS", // FLAT_LIST_GROUP_CLASS: string scalar, synced by FlatListGroupClass_MatchesUixFlatListGroupStylesGroupClass
            "CHARACTER_CREATION", "VTML_COLORS", "NPC_DIALOGUE", "SYSTEM_DIALOGS", "TRADER", "CHAT",
            "CREATIVE_INVENTORY", "CREATIVE_TOOLS", "JSON_DIALOG", "SPAWNER", "VANILLA_CONTROLS",
            "CHARACTER_ENVIRONMENT", "COMBAT_OVERHAUL_TAB", "COMBAT_OVERHAUL_ARMOR_TAB", "COMBAT_OVERHAUL_ARMOR",
            "CO_ALL_FLAGS", // nested object, synced by CoAllFlags_MatchesUixCombatOverhaulSlotFlagsAll
            "NUTRITION_BAR", "NUTRITION_BAR_STYLE", "MAIN_MENU", "MAIN_MENU_SCREEN", "CREDITS_ROLL",
            "MAIN_MENU_STYLE", "CLOSE_BUTTON", "TUTORIAL_HUD", "TUTORIAL_HUD_STYLE", "DEV_TOOL_TABS",
            "NUTRITION_CATEGORIES", // array, synced by NutritionCategories_MatchUixNutritionCategoryInOrder
            "MIXING_BOWL", "RECIPE_PREVIEW", "SLOT_HINT",
            "MIXING_BOWL_CLASSES", // array, synced by MixingBowlClasses_MatchRecipePreviewAndSlotHintClassesInOrder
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
    public void InterfacesView_ComposesThePauseMenuSection_ThroughTheRealBuilder()
    {
        // SH-01: the showcase pause-menu demo composes the real escape menu (home + confirm) via UixPauseMenuBuilder, not a copy.
        // The mod assembly is not loaded by the tests: check the source.
        Assert.Contains("ComposePauseMenuSection(", ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.cs"));
        string pause = ReadRepoFile("BetterUIX", "Showcase", "Views", "InterfacesView.PauseMenu.cs");
        Assert.Contains("UixPauseMenuBuilder.ComposeHome(", pause);
        Assert.Contains("UixPauseMenuBuilder.ComposeConfirm(", pause);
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
