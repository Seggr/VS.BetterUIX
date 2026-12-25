using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Main menu round 2: the playground's own const modules (<c>playground/js/mainmenu-worlds-consts.js</c>,
/// <c>mainmenu-settings-consts.js</c>, <c>mainmenu-mods-consts.js</c>) mirror the C# constants of the Worlds window, the main-menu
/// Settings placement and the BetterMods Mods screen restyle. Like <see cref="InterfacesPlaygroundJsSyncTests"/>, the flat
/// <c>export const NAME = { ... };</c> blocks are parsed with a regex and compared against the public consts by reflection; every
/// exported object-literal block of these modules must be synced here or listed as playground-only. The JS function ports are not
/// covered (no JS engine).
/// </summary>
public class MainMenuPlaygroundJsSyncTests
{
    private const string WorldsJs = "mainmenu-worlds-consts.js";
    private const string SettingsJs = "mainmenu-settings-consts.js";
    private const string ModsJs = "mainmenu-mods-consts.js";
    internal const string NumberPattern = @"-?[0-9]*\.?[0-9]+";
    internal const string StringPattern = @"'[^']*'|""[^""]*""";
    private static readonly Type[] NumericTypes = { typeof(double), typeof(float), typeof(int) };

    internal static string FindRepoRoot()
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

    internal static string ReadModule(string file)
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", file);
        Assert.True(File.Exists(path), $"Missing playground/js/{file} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    internal static string ObjectLiteralBody(string file, string name)
    {
        Match m = Regex.Match(ReadModule(file), @"(?m)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(m.Success, $"playground/js/{file}: could not find a flat object literal 'export const {name} = {{ ... }};'.");
        return m.Groups["body"].Value;
    }

    /// <summary><c>key: value</c> pairs in source order; comments stripped; every entry must match; keys unique.</summary>
    internal static List<KeyValuePair<string, string>> Entries(string file, string name, string valuePattern)
    {
        string body = ObjectLiteralBody(file, name);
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
            Assert.True(m.Success, $"playground/js/{file}: {name} entry '{entry}' is not a 'key: <{valuePattern}>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"playground/js/{file}: {name}.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"playground/js/{file}: {name} is empty.");
        return result;
    }

    internal static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    private static void AssertSameKeys(string file, string jsName, IEnumerable<string> csNames, IEnumerable<string> jsKeys, string csSource)
    {
        var cs = new SortedSet<string>(csNames, StringComparer.Ordinal);
        var js = new SortedSet<string>(jsKeys.Select(Pascal), StringComparer.Ordinal);
        string[] missing = cs.Except(js).ToArray();
        string[] extra = js.Except(cs).ToArray();
        Assert.True(missing.Length == 0 && extra.Length == 0,
            $"playground/js/{file}: {jsName} keys differ from {csSource}: missing in JS [{string.Join(", ", missing)}], " +
            $"not in C# [{string.Join(", ", extra)}].");
    }

    internal static Dictionary<string, FieldInfo> NumericConsts(Type type)
        => type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && NumericTypes.Contains(f.FieldType))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);

    private static void AssertConstEquals(string file, string jsName, string key, string raw, FieldInfo field)
    {
        object cs = field.GetRawConstantValue()!;
        bool equal = cs switch
        {
            float f => float.Parse(raw, CultureInfo.InvariantCulture) == f,
            double d => double.Parse(raw, CultureInfo.InvariantCulture) == d,
            int i => int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int j) && j == i,
            _ => throw new Xunit.Sdk.XunitException($"Unsupported C# constant type {cs.GetType().Name}."),
        };
        Assert.True(equal,
            $"playground/js/{file}: {jsName}.{key} = {raw} but {field.DeclaringType!.Name}.{field.Name} ({field.FieldType.Name}) = " +
            $"{Convert.ToString(cs, CultureInfo.InvariantCulture)}.");
    }

    /// <summary>The JS block holds exactly the public numeric consts of <paramref name="csType"/> (count checked), each equal.</summary>
    internal static void AssertConstBlock(string file, string jsName, Type csType, int expectedCount)
    {
        List<KeyValuePair<string, string>> js = Entries(file, jsName, NumberPattern);
        Dictionary<string, FieldInfo> cs = NumericConsts(csType);
        Assert.True(cs.Count == expectedCount,
            $"{csType.Name} has {cs.Count} public numeric consts, the sync table lists {expectedCount} " +
            $"([{string.Join(", ", cs.Keys.OrderBy(k => k, StringComparer.Ordinal))}]); update the table / {jsName}.");
        AssertSameKeys(file, jsName, cs.Keys, js.Select(e => e.Key), $"the public consts of {csType.Name}");
        foreach ((string key, string raw) in js)
        {
            AssertConstEquals(file, jsName, key, raw, cs[Pascal(key)]);
        }
    }

    /// <summary>The JS block holds exactly <paramref name="csNames"/> (a subset of <paramref name="csType"/>'s consts), each equal.</summary>
    internal static void AssertConstSubset(string file, string jsName, Type csType, params string[] csNames)
    {
        List<KeyValuePair<string, string>> js = Entries(file, jsName, NumberPattern);
        AssertSameKeys(file, jsName, csNames, js.Select(e => e.Key), $"the {csType.Name} subset");
        Dictionary<string, FieldInfo> cs = NumericConsts(csType);
        foreach ((string key, string raw) in js)
        {
            Assert.True(cs.TryGetValue(Pascal(key), out FieldInfo? field), $"{jsName}.{key} has no public numeric const {csType.Name}.{Pascal(key)}.");
            AssertConstEquals(file, jsName, key, raw, field!);
        }
    }

    /// <summary>
    /// Names of every exported UPPER_CASE binding (<c>export const|let|var NAME = ...</c>) whatever its initialiser: object literals,
    /// arrays, scalars and expressions (<c>Object.keys(...)</c>, <c>Object.freeze({...})</c>) alike (PG-04: the guard used to see
    /// only <c>= {</c>, so exported arrays and scalars escaped it). lowerCamel exports (arrow-function ports) are not constants.
    /// </summary>
    internal static string[] ExportedBlockNames(string source)
        => Regex.Matches(source.Replace("\r\n", "\n"), @"(?m)^export\s+(?:const|let|var)\s+(?<name>[A-Z][A-Z0-9_]*)\s*=")
            .Select(m => m.Groups["name"].Value).ToArray();

    private static string[] ExportedBlocks(string file) => ExportedBlockNames(ReadModule(file));

    /// <summary>
    /// Every exported constant of <paramref name="file"/> is either <paramref name="synced"/> (has a sync row) or
    /// <paramref name="playgroundOnly"/> (intentionally unsynced; give the reason at the call site), and every listed name exists.
    /// </summary>
    internal static void AssertNoUnsyncedBlocks(string file, string[] synced, string[] playgroundOnly)
    {
        string[] both = synced.Intersect(playgroundOnly).ToArray();
        Assert.True(both.Length == 0, $"playground/js/{file}: [{string.Join(", ", both)}] listed as both synced and playground-only.");
        string[] blocks = ExportedBlocks(file);
        Assert.True(blocks.Length == blocks.Distinct().Count(), $"playground/js/{file}: an exported constant is declared twice.");
        string[] known = synced.Concat(playgroundOnly).ToArray();
        string[] unsynced = blocks.Except(known).ToArray();
        string[] missing = known.Except(blocks).ToArray();
        Assert.True(unsynced.Length == 0 && missing.Length == 0,
            $"playground/js/{file}: const blocks without a sync test [{string.Join(", ", unsynced)}], listed blocks missing [{string.Join(", ", missing)}].");
    }

    /// <summary>The widened guard regex sees objects, arrays, scalars and expressions, but not lowerCamel exports or non-exports.</summary>
    [Fact]
    public void ExportedBlockNames_CatchObjectsArraysScalarsAndExpressions()
    {
        const string source = "export const OBJ = {\n  a: 1,\n};\nexport const ARR = ['x', 'y'];\nexport const NUM = 0.70;\n"
            + "export const STR = 'slot.tinted';\nexport const KEYS = Object.keys(OBJ);\nexport const FROZEN = Object.freeze({ a: 1 });\n"
            + "export let LATE = 2;\nexport const MULTI =\n  [1, 2];\nconst PRIVATE = { b: 2 };\nexport const lowerFn = (x) => x;\n"
            + "export function fn() {}\n  export const INDENTED = 1;\n// export const COMMENTED = 1;\n";
        Assert.Equal(new[] { "OBJ", "ARR", "NUM", "STR", "KEYS", "FROZEN", "LATE", "MULTI" }, ExportedBlockNames(source));
    }

    // ---------- Worlds window (FEAT-0061) ----------

    [Fact]
    public void WorldsWindow_MatchesUixWorldsWindowLayout() => AssertConstBlock(WorldsJs, "WORLDS_WINDOW", typeof(UixWorldsWindowLayout), 20);

    [Fact]
    public void WorldsList_MatchesUixWorldsListLayout() => AssertConstBlock(WorldsJs, "WORLDS_LIST", typeof(UixWorldsListLayout), 26);

    /// <summary>WORLDS_BADGE = the 4 public consts of <see cref="UixWorldsBadgeLayout"/> (height 18, paddingX 6, glyphSize 12, glyphGap 3; PG-01/02).</summary>
    [Fact]
    public void WorldsBadge_MatchesUixWorldsBadgeLayout() => AssertConstBlock(WorldsJs, "WORLDS_BADGE", typeof(UixWorldsBadgeLayout), 4);

    /// <summary>The badge glyph is on the icon scale (xs 12, TY-09).</summary>
    [Fact]
    public void WorldsBadge_GlyphSize_IsIconScaleXs()
    {
        Assert.Equal(12f, UixWorldsBadgeLayout.GlyphSize);
        Assert.Equal(BetterUIX.Controls.Core.UixIconScale.Xs, UixWorldsBadgeLayout.GlyphSize);
        Assert.Equal("12", Entries(WorldsJs, "WORLDS_BADGE", NumberPattern).Single(e => e.Key == "glyphSize").Value);
    }

    [Fact]
    public void WorldsButtons_MatchesUixWorldsButtonWidths() => AssertConstBlock(WorldsJs, "WORLDS_BUTTONS", typeof(UixWorldsButtonWidths), 8);

    [Fact]
    public void WorldsPublic_MatchesUixWorldsPublicLayout() => AssertConstBlock(WorldsJs, "WORLDS_PUBLIC", typeof(UixWorldsPublicLayout), 13);

    [Fact]
    public void WorldsModal_MatchesUixWorldsModalLayout() => AssertConstBlock(WorldsJs, "WORLDS_MODAL", typeof(UixWorldsModalLayout), 10);

    [Fact]
    public void WorldsTooltip_MatchesUixWorldsTooltipLayout() => AssertConstBlock(WorldsJs, "WORLDS_TOOLTIP", typeof(UixWorldsTooltipLayout), 6);

    [Fact]
    public void WorldsStyle_MatchesUixWorldsStyles() => AssertConstBlock(WorldsJs, "WORLDS_STYLE", typeof(UixWorldsStyles), 16);

    [Fact]
    public void WorldsSort_MatchesUixWorldSort() => AssertConstBlock(WorldsJs, "WORLDS_SORT", typeof(UixWorldSort), 4);

    [Fact]
    public void WorldsServerSort_MatchesUixServerSort() => AssertConstBlock(WorldsJs, "WORLDS_SERVER_SORT", typeof(UixServerSort), 2);

    [Fact]
    public void WorldsMode_MatchesUixWorldsMode() => AssertConstBlock(WorldsJs, "WORLDS_MODE", typeof(UixWorldsMode), 2);

    /// <summary>
    /// The JS port <c>tooltipPlace</c> mirrors <see cref="UixWorldsTooltipLayout.Place"/> statement for statement (no JS engine: the
    /// whitespace-normalised source is checked): same parameters (column defaulting to +infinity), the private C# edge margin, the
    /// pointer offset from <c>WORLDS_TOOLTIP</c>, the finite / NaN handling, the flip rule and both clamps.
    /// </summary>
    [Fact]
    public void WorldsTooltipPlace_JsPortMatchesUixWorldsTooltipLayoutPlace()
    {
        Match fn = Regex.Match(ReadModule(WorldsJs),
            @"(?ms)^export\s+function\s+tooltipPlace\s*\((?<params>[^)]*)\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, $"playground/js/{WorldsJs}: export function tooltipPlace(...) not found.");
        string Norm(string v) => Regex.Replace(Regex.Replace(v, @"//[^
]*", ""), @"\s+", " ").Trim();
        string body = Norm(fn.Groups["body"].Value);

        MethodInfo place = typeof(UixWorldsTooltipLayout).GetMethod(nameof(UixWorldsTooltipLayout.Place))!;
        ParameterInfo[] cs = place.GetParameters();
        string[] js = fn.Groups["params"].Value.Split(',').Select(Norm).ToArray();
        Assert.Equal(cs.Length, js.Length);
        Assert.Equal("actionColumnLeft = Infinity", js[^1]);
        Assert.Equal(float.PositiveInfinity, (float)cs[^1].DefaultValue!);
        Assert.Equal(new[] { "pointerX", "pointerY", "width", "height", "screenW", "screenH" }, js[..^1]);

        float margin = (float)typeof(UixWorldsTooltipLayout).GetField("EdgeMargin", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        Match m = Regex.Match(body, @"const m = (?<v>[0-9.]+);");
        Assert.True(m.Success, "tooltipPlace: 'const m = <margin>;' not found.");
        Assert.Equal(margin, float.Parse(m.Groups["v"].Value, CultureInfo.InvariantCulture));

        foreach (string statement in new[]
        {
            "const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);",
            "const o = WORLDS_TOOLTIP.pointerOffset;",
            "const [px, py, w, h, sw, sh] = [pointerX, pointerY, width, height, screenW, screenH].map(fin);",
            "const column = Number.isNaN(actionColumnLeft) ? Infinity : actionColumnLeft;",
            "const right = px + o; let x = right;",
            "if (right + w > sw - m || right + w > column) { const left = px - o - w; x = left >= m ? left : Math.max(m, Math.min(right, sw - m - w)); }",
            "let y = py + o; if (y + h > sh - m) y = Math.max(m, sh - m - h);",
            "return { x, y };",
        })
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal),
                $"playground/js/{WorldsJs}: tooltipPlace no longer contains '{statement}' (C# UixWorldsTooltipLayout.Place); body: {body}");
        }
    }

    /// <summary>Whitespace-normalised body (line comments stripped) of <c>export function {name}(...) { ... }</c> in <paramref name="file"/>.</summary>
    internal static string ModuleFunctionBody(string file, string name)
    {
        Match fn = Regex.Match(ReadModule(file), @"(?ms)^export\s+function\s+" + Regex.Escape(name) + @"\s*\([^)]*\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, $"playground/js/{file}: export function {name}(...) not found.");
        return Regex.Replace(Regex.Replace(fn.Groups["body"].Value, @"//[^\n]*", ""), @"\s+", " ").Trim();
    }

    internal static void AssertModuleContains(string file, string function, string body, params string[] statements)
    {
        foreach (string statement in statements)
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal),
                $"playground/js/{file}: {function} no longer contains '{statement}'; body: {body}");
        }
    }

    /// <summary>worldsTabContentWidth / worldsTabsLayout mirror <see cref="UixWorldsWindowLayout.TabContentWidth"/> / <see cref="UixWorldsWindowLayout.Tabs"/>.</summary>
    [Fact]
    public void WorldsTabs_JsPorts_MirrorTabContentWidthAndTabs()
    {
        AssertModuleContains(WorldsJs, "worldsTabContentWidth", ModuleFunctionBody(WorldsJs, "worldsTabContentWidth"),
            "const count = fin(countTextWidth);",
            "return 2 * fin(sidePadding) + W.tabGlyphSize + W.tabInnerGap + fin(labelWidth) + (count > 0 ? W.tabInnerGap + count + W.tabCountPadding : 0);");
        AssertModuleContains(WorldsJs, "worldsTabsLayout", ModuleFunctionBody(WorldsJs, "worldsTabsLayout"),
            "const grown = rowGrow(contentWidths.map(() => MAIN_MENU.worldTabWidth), contentWidths);",
            "const widths = rowFit(grown, contentWidths, strip.w, MAIN_MENU.worldTabSpacing);",
            "const r = rect(x, strip.y, w, strip.h);",
            "x += w + MAIN_MENU.worldTabSpacing;");
    }

    /// <summary>worldsFooterLayout mirrors <see cref="UixWorldsWindowLayout.Footer"/>: the right group fitted (rowFit) into the room right of the utilities.</summary>
    [Fact]
    public void WorldsFooter_JsPort_FitsRightGroupIntoRoomRightOfUtilities()
    {
        string body = ModuleFunctionBody(WorldsJs, "worldsFooterLayout");
        AssertModuleContains(WorldsJs, "worldsFooterLayout", body,
            "const leftEnd = left.length ? left[left.length - 1].x + left[left.length - 1].w + g : footer.x;",
            "const fr = footer.x + footer.w;",
            "const rw = rowFit(rightWidths, rightRequired ?? rightWidths, Math.max(0, fr - leftEnd), g);");
        // Regression (narrow footers): the right group never starts left of leftEnd, and every rect is clipped to the footer's
        // right edge (UixWorldsWindowLayout.InFooter).
        AssertModuleContains(WorldsJs, "worldsFooterLayout", body,
            "x = Math.max(fr - rowTotal(rw, g), leftEnd);",
            "const inFooter = (x, w) => { const cx = Math.min(x, fr); return rect(cx, footer.y, Math.max(0, Math.min(w, fr - cx)), footer.h); };",
            "left.push(inFooter(x, w));",
            "right.push(inFooter(x, w));");
        Assert.DoesNotContain("x = fr - rowTotal(rw, g);", body, StringComparison.Ordinal);
        Assert.Matches(@"(?m)^export\s+function\s+worldsFooterLayout\s*\(footer,\s*leftWidths,\s*rightWidths,\s*rightRequired\s*=\s*null\)",
            ReadModule(WorldsJs));
    }

    /// <summary>worldsWindowRect mirrors <see cref="UixWorldsWindowLayout.WindowRect"/> (wave 2): R9 floor centring, edges snapped.</summary>
    [Fact]
    public void WorldsWindowRect_JsPort_FloorCentresAndSnapsEdges()
    {
        string body = ModuleFunctionBody(WorldsJs, "worldsWindowRect");
        AssertModuleContains(WorldsJs, "worldsWindowRect", body,
            "const x = roundHalfUp(left + centerUnscaled(areaW, w));",
            "const y = roundHalfUp(centerUnscaled(areaH, h));",
            "return rect(x, y, roundHalfUp(left + centerUnscaled(areaW, w) + w) - x, roundHalfUp(centerUnscaled(areaH, h) + h) - y);");
        Assert.DoesNotContain("(areaW - w) / 2", body);
    }

    /// <summary>
    /// The R13 row-stack ports (worldsRowStack / worldsContentHeightPx / worldsContentHeight / worldsRowAtPx) mirror
    /// <see cref="UixWorldsListLayout.RowStack"/>, <see cref="UixWorldsListLayout.ContentHeightPx"/>,
    /// <see cref="UixWorldsListLayout.ContentHeight"/> and <see cref="UixWorldsListLayout.RowAtPx"/>.
    /// </summary>
    [Fact]
    public void WorldsRowStack_JsPorts_MatchUixWorldsListLayout()
    {
        AssertModuleContains(WorldsJs, "worldsRowStack", ModuleFunctionBody(WorldsJs, "worldsRowStack"),
            "const s = safeScale(scale);",
            "return stack(WORLDS_LIST.listPadding * s, WORLDS_LIST.rowHeight, WORLDS_LIST.rowGap, s);");
        AssertModuleContains(WorldsJs, "worldsContentHeightPx", ModuleFunctionBody(WorldsJs, "worldsContentHeightPx"),
            "if (count <= 0) return 0;",
            "return 2 * st.origin + stackTotal(st, count);");
        AssertModuleContains(WorldsJs, "worldsRowAtPx", ModuleFunctionBody(WorldsJs, "worldsRowAtPx"),
            "if (count <= 0 || !Number.isFinite(contentYPx)) return -1;",
            "if (contentYPx < st.origin || st.pitch <= 0) return -1;",
            "const i = Math.floor((contentYPx - st.origin) / st.pitch);",
            "if (i < 0 || i >= count) return -1;",
            "return contentYPx - stackStart(st, i) < st.size ? i : -1;");
        Assert.Matches(@"(?m)^export\s+const\s+worldsContentHeight\s*=\s*\(count,\s*scale\)\s*=>\s*worldsContentHeightPx\(count,\s*scale\)\s*/\s*safeScale\(scale\);",
            ReadModule(WorldsJs));
    }

    /// <summary>worldsRowsLayout mirrors <see cref="UixWorldsListLayout.Rows"/>: scale parameter (default 1), scaled content height and gate.</summary>
    [Fact]
    public void WorldsRowsLayout_JsPort_UsesScaledContentHeight()
    {
        Assert.Matches(@"(?m)^export\s+function\s+worldsRowsLayout\s*\(\s*count\s*,\s*listW\s*,\s*listH\s*,\s*scale\s*=\s*1\s*\)", ReadModule(WorldsJs));
        AssertModuleContains(WorldsJs, "worldsRowsLayout", ModuleFunctionBody(WorldsJs, "worldsRowsLayout"),
            "const content = worldsContentHeight(Math.max(0, count), scale);",
            "const scrolls = content > listH;",
            "const rowW = Math.max(0, listW - 2 * L.listPadding - (scrolls ? L.scrollGutter : 0));",
            "return { rows, contentHeight: content, scrolls };");
    }

    [Fact]
    public void WorldsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(WorldsJs,
            new[]
            {
                "WORLDS_WINDOW", "WORLDS_LIST", "WORLDS_BADGE", "WORLDS_BUTTONS", "WORLDS_PUBLIC", "WORLDS_MODAL", "WORLDS_TOOLTIP", "WORLDS_STYLE",
                "WORLDS_SORT", "WORLDS_SERVER_SORT", "WORLDS_MODE",
            },
            Array.Empty<string>());

    // ---------- Main-menu Settings (FEAT-0062) ----------

    [Fact]
    public void MainMenuSettings_MatchesUixMainMenuSettingsLayout()
        => AssertConstBlock(SettingsJs, "MAIN_MENU_SETTINGS", typeof(UixMainMenuSettingsLayout), 8);

    [Fact]
    public void SettingsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(SettingsJs, new[] { "MAIN_MENU_SETTINGS" }, Array.Empty<string>());

    /// <summary>
    /// settingsWindowLayoutForSize mirrors <see cref="UixSettingsWindowLayout.ComputeForSize"/> with its navPreferred parameter: the left
    /// column is interfaces.js settingsNavWidth (<see cref="UixSettingsWindowLayout.NavWidthFor"/>) and the content takes the rest.
    /// </summary>
    [Fact]
    public void SettingsWindowLayoutForSize_JsPort_MeasuredNavColumn()
    {
        string source = ReadModule(SettingsJs);
        Assert.Matches(@"(?m)^export\s+function\s+settingsWindowLayoutForSize\s*\(\s*width\s*,\s*height\s*,\s*navPreferred\s*=\s*0\s*\)", source);
        Assert.Matches(@"import\s*\{[^}]*\bsettingsNavWidth\b[^}]*\}\s*from\s*'\./interfaces\.js'", source);
        string body = ModuleFunctionBody(SettingsJs, "settingsWindowLayoutForSize");
        AssertModuleContains(SettingsJs, "settingsWindowLayoutForSize", body,
            "const navW = settingsNavWidth(width, navPreferred);",
            "const search = rect(pad, top, navW, S.searchHeight);",
            "const back = rect(pad, bottom - S.backHeight, navW, S.backHeight);",
            "const nav = rect(pad, navTop, navW, Math.max(0, back.y - S.navGap - navTop));",
            "const contentX = pad + navW + S.columnGap;",
            "const content = rect(contentX, top, Math.max(0, width - pad - contentX), Math.max(0, bottom - top));");
        Assert.DoesNotContain("S.navWidth", body);
    }

    // ---------- BetterMods Mods screen (FEAT-0063) ----------

    [Fact]
    public void ModsWindow_MatchesUixModsScreenLayout_ExceptDerivedPaneExtent()
    {
        string[] names = NumericConsts(typeof(UixModsScreenLayout)).Keys.Where(k => k != nameof(UixModsScreenLayout.PaneExtent)).ToArray();
        Assert.Equal(13, names.Length);
        AssertConstSubset(ModsJs, "MODS_WINDOW", typeof(UixModsScreenLayout), names);
    }

    [Fact]
    public void ModsCard_MatchesUixModCardLayout() => AssertConstBlock(ModsJs, "MODS_CARD", typeof(UixModCardLayout), 18);

    [Fact]
    public void ModsStyle_MatchesUixModsScreenStyles() => AssertConstBlock(ModsJs, "MODS_STYLE", typeof(UixModsScreenStyles), 8);

    [Fact]
    public void ModsText_MatchesUixModsScreenText()
    {
        List<KeyValuePair<string, string>> js = Entries(ModsJs, "MODS_TEXT", StringPattern);
        Dictionary<string, string> cs = typeof(UixModsScreenText).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        Assert.Equal(7, cs.Count);
        AssertSameKeys(ModsJs, "MODS_TEXT", cs.Keys, js.Select(e => e.Key), "the public string consts of UixModsScreenText");
        foreach ((string key, string raw) in js)
        {
            string value = raw[1..^1];
            Assert.True(value == cs[Pascal(key)], $"playground/js/{ModsJs}: MODS_TEXT.{key} = {raw} but UixModsScreenText.{Pascal(key)} = \"{cs[Pascal(key)]}\".");
        }
    }

    [Fact]
    public void ModsMock_IconBackground_MatchesUixModsScreenStylesVanillaIconBackground()
    {
        Match m = Regex.Match(ObjectLiteralBody(ModsJs, "MODS_MOCK"), @"\biconBackground\s*:\s*'(?<hex>[^']*)'");
        Assert.True(m.Success, $"playground/js/{ModsJs}: MODS_MOCK.iconBackground (string) not found.");
        Assert.Equal(UixModsScreenStyles.VanillaIconBackground, m.Groups["hex"].Value, ignoreCase: true);
    }

    // ---------- Mod manager layout of the Mods screen (variant C) ----------

    /// <summary>MODS_MANAGER = every public numeric const of <see cref="UixModManagerLayout"/> (incl. the derived MinContentWidth).</summary>
    [Fact]
    public void ModsManager_MatchesUixModManagerLayout() => AssertConstBlock(ModsJs, "MODS_MANAGER", typeof(UixModManagerLayout), 27);

    [Fact]
    public void ModsRow_MatchesUixModRowLayout() => AssertConstBlock(ModsJs, "MODS_ROW", typeof(UixModRowLayout), 16);

    /// <summary>STATUS_BAR = the 4 public float consts of <see cref="BetterUIX.Controls.Controls.UixStatusBarStyles"/> (the class name is a string).</summary>
    [Fact]
    public void StatusBar_MatchesUixStatusBarStyles()
        => AssertConstBlock(ModsJs, "STATUS_BAR", typeof(BetterUIX.Controls.Controls.UixStatusBarStyles), 4);

    /// <summary>The playground's class list (views/mainmenu-mods.js MODS_STYLE_CLASSES) equals <see cref="UixModsScreenStyles.AllClasses"/>.</summary>
    [Fact]
    public void ModsStyleClasses_PlaygroundListMatchesAllClasses()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "views", "mainmenu-mods.js");
        Assert.True(File.Exists(path), $"Missing {path}.");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+MODS_STYLE_CLASSES\s*=\s*\[(?<body>[^\]]*)\]");
        Assert.True(m.Success, "MODS_STYLE_CLASSES not found.");
        string[] js = Regex.Matches(m.Groups["body"].Value, @"'(?<n>[^']*)'").Select(x => x.Groups["n"].Value).ToArray();
        Assert.Equal(UixModsScreenStyles.AllClasses, js);
    }

    [Fact]
    public void ModsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(ModsJs, new[] { "MODS_WINDOW", "MODS_CARD", "MODS_STYLE", "MODS_TEXT", "MODS_MANAGER", "MODS_ROW", "STATUS_BAR" },
            // Playground-only (mock sizes / sort labels, no C# counterpart). SORT_MODES: the mock list's sort keys (BetterMods'
            // ModListView decides the in-game order; BetterUIX has no C# sort enum to sync against).
            new[] { "MODS_MOCK", "SORT_LABELS", "SORT_MODES" });

    // ---------- Worlds window sub-screens (decision 12) ----------

    private const string WorldEditJs = "mainmenu-worldedit-consts.js";

    [Fact]
    public void WorldEditLayout_MatchesUixWorldEditLayout() => AssertConstBlock(WorldEditJs, "WORLDEDIT_LAYOUT", typeof(UixWorldEditLayout), 71);

    [Fact]
    public void WorldEditButtons_MatchesUixWorldEditButtonWidths()
        => AssertConstBlock(WorldEditJs, "WORLDEDIT_BUTTONS", typeof(UixWorldEditButtonWidths), 11);

    [Fact]
    public void WorldEditStyle_MatchesUixWorldEditStyles() => AssertConstBlock(WorldEditJs, "WORLDEDIT_STYLE", typeof(UixWorldEditStyles), 11);

    /// <summary>WORLD_HEIGHT: the 8 int consts of <see cref="UixWorldHeightRules"/> plus the string <c>creativeCode</c>.</summary>
    [Fact]
    public void WorldHeight_MatchesUixWorldHeightRules()
    {
        List<KeyValuePair<string, string>> js = Entries(WorldEditJs, "WORLD_HEIGHT", NumberPattern + "|" + StringPattern);
        Dictionary<string, FieldInfo> numeric = NumericConsts(typeof(UixWorldHeightRules));
        Assert.True(numeric.Count == 8, $"UixWorldHeightRules has {numeric.Count} public numeric consts, expected 8.");
        Assert.All(numeric.Values, f => Assert.Equal(typeof(int), f.FieldType));
        AssertSameKeys(WorldEditJs, "WORLD_HEIGHT", numeric.Keys.Append(nameof(UixWorldHeightRules.CreativeCode)), js.Select(e => e.Key),
            "the public consts of UixWorldHeightRules");
        foreach ((string key, string raw) in js)
        {
            if (key == "creativeCode")
            {
                Assert.Equal(UixWorldHeightRules.CreativeCode, raw[1..^1]);
                continue;
            }
            AssertConstEquals(WorldEditJs, "WORLD_HEIGHT", key, raw, numeric[Pascal(key)]);
        }
    }

    /// <summary>worldEditShellLayout mirrors <see cref="UixWorldEditLayout.Shell"/>: the back button grown to its measured width, at most a third of the header (TODO-0421).</summary>
    [Fact]
    public void WorldEditShellLayout_JsPort_BackGrownAndCapped()
    {
        string src = ReadModule(WorldEditJs);
        Assert.Matches(@"(?m)^export\s+function\s+worldEditShellLayout\s*\(\s*w\s*,\s*h\s*,\s*backRequired\s*=\s*0\s*\)", src);
        Assert.Matches(@"import\s*\{[^}]*\browGrow\b[^}]*\}\s*from\s*'\./controls-consts\.js'", src);
        AssertModuleContains(WorldEditJs, "worldEditShellLayout", ModuleFunctionBody(WorldEditJs, "worldEditShellLayout"),
            "const back = rect(hd.x, hd.y, Math.min(rowGrow(L.backButtonWidth, backRequired), hd.w / 3), hd.h);",
            "const titleX = back.x + back.w + L.headerGap;");
    }

    [Fact]
    public void WorldEditJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(WorldEditJs, new[] { "WORLDEDIT_LAYOUT", "WORLDEDIT_BUTTONS", "WORLDEDIT_STYLE", "WORLD_HEIGHT", "CUSTOMIZE_DIALOG" },
            Array.Empty<string>());

    /// <summary>CUSTOMIZE_DIALOG: the 7 public consts of <see cref="UixCustomizeDialogLayout"/> (Customize Playstyle as a dialog).</summary>
    [Fact]
    public void CustomizeDialog_MatchesUixCustomizeDialogLayout()
        => AssertConstBlock(WorldEditJs, "CUSTOMIZE_DIALOG", typeof(UixCustomizeDialogLayout), 7);

    // ---------- BetterMods popups / screens (main menu round 3) ----------

    private const string BetterModsJs = "mainmenu-bettermods-consts.js";

    [Fact]
    public void BmPopup_MatchesUixBetterModsPopupLayout() => AssertConstBlock(BetterModsJs, "BM_POPUP", typeof(UixBetterModsPopupLayout), 27);

    [Fact]
    public void BmEditor_MatchesUixBetterModsEditorLayout() => AssertConstBlock(BetterModsJs, "BM_EDITOR", typeof(UixBetterModsEditorLayout), 26);

    [Fact]
    public void BmBrowser_MatchesUixBetterModsBrowserLayout() => AssertConstBlock(BetterModsJs, "BM_BROWSER", typeof(UixBetterModsBrowserLayout), 30);

    [Fact]
    public void BmWindow_MatchesUixBetterModsWindowLayout() => AssertConstBlock(BetterModsJs, "BM_WINDOW", typeof(UixBetterModsWindowLayout), 5);

    [Fact]
    public void BmQueue_MatchesUixBetterModsQueueCardLayout() => AssertConstBlock(BetterModsJs, "BM_QUEUE", typeof(UixBetterModsQueueCardLayout), 14);

    [Fact]
    public void BmToast_MatchesUixBetterModsToastLayout() => AssertConstBlock(BetterModsJs, "BM_TOAST", typeof(UixBetterModsToastLayout), 10);

    [Fact]
    public void BmSlider_MatchesUixTallSliderLayout() => AssertConstBlock(BetterModsJs, "BM_SLIDER", typeof(UixTallSliderLayout), 7);

    /// <summary>BM_STYLE = the public float consts of <see cref="UixBetterModsStyles"/> (its private ones are not mirrored).</summary>
    [Fact]
    public void BmStyle_MatchesUixBetterModsStyles() => AssertConstBlock(BetterModsJs, "BM_STYLE", typeof(UixBetterModsStyles), 20);

    /// <summary>
    /// QUESTION_KINDS ({ name: { id, icon, tone, confirm } }) equals <see cref="UixBetterModsQuestions.Ids"/> and <see cref="UixBetterModsQuestions.Kinds"/>.
    /// </summary>
    [Fact]
    public void QuestionKinds_JsTableMatchesUixBetterModsQuestions()
    {
        // A table of rows, not a flat literal: ObjectLiteralBody does not read it.
        Match block = Regex.Match(ReadModule(BetterModsJs), @"(?ms)^export\s+const\s+QUESTION_KINDS\s*=\s*\{(?<body>.*?)^\};");
        Assert.True(block.Success, $"playground/js/{BetterModsJs}: export const QUESTION_KINDS = {{ ... }}; not found.");
        Dictionary<string, string> js = Regex.Matches(block.Groups["body"].Value,
                @"(?<key>\w+):\s*\{\s*id:\s*'(?<id>[^']*)'\s*,\s*icon:\s*'(?<icon>[^']*)'\s*,\s*tone:\s*'(?<tone>[^']*)'\s*,\s*confirm:\s*'(?<confirm>[^']*)'\s*\}")
            .ToDictionary(m => Pascal(m.Groups["key"].Value),
                m => $"{m.Groups["id"].Value} {m.Groups["icon"].Value} {m.Groups["tone"].Value} {m.Groups["confirm"].Value}");
        Dictionary<string, string> cs = UixBetterModsQuestions.Kinds.ToDictionary(k => k.Key.ToString(),
            k => $"{UixBetterModsQuestions.Ids[k.Key]} {BetterUIX.Controls.Controls.UixIconNames.Name(k.Value.Icon!.Value)} {k.Value.Tone} {k.Value.Confirm}".ToLowerInvariant());
        Assert.Equal(cs.OrderBy(k => k.Key, StringComparer.Ordinal), js.OrderBy(k => k.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void BmText_MatchesUixBetterModsText()
    {
        // Values contain commas ("Enter saves, Esc cancels"), so the entries are matched instead of split on ','.
        string body = Regex.Replace(ObjectLiteralBody(BetterModsJs, "BM_TEXT"), @"(?m)^\s*//[^\n]*", "");
        List<KeyValuePair<string, string>> js = Regex.Matches(body, @"(?<key>[A-Za-z_]\w*)\s*:\s*(?<value>" + StringPattern + ")")
            .Select(m => new KeyValuePair<string, string>(m.Groups["key"].Value, m.Groups["value"].Value)).ToList();
        string leftover = Regex.Replace(Regex.Replace(body, @"(?<key>[A-Za-z_]\w*)\s*:\s*(" + StringPattern + ")", ""), @"[\s,]", "");
        Assert.True(leftover.Length == 0, $"playground/js/{BetterModsJs}: BM_TEXT has entries that are not 'key: string' pairs: '{leftover}'.");
        Assert.Equal(js.Count, js.Select(e => e.Key).Distinct().Count());
        Dictionary<string, string> cs = typeof(UixBetterModsText).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        Assert.Equal(26, cs.Count);
        AssertSameKeys(BetterModsJs, "BM_TEXT", cs.Keys, js.Select(e => e.Key), "the public string consts of UixBetterModsText");
        foreach ((string key, string raw) in js)
        {
            string value = raw[1..^1];
            Assert.True(value == cs[Pascal(key)], $"playground/js/{BetterModsJs}: BM_TEXT.{key} = {raw} but UixBetterModsText.{Pascal(key)} = \"{cs[Pascal(key)]}\".");
        }
    }

    [Fact]
    public void BetterModsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(BetterModsJs, new[] { "BM_POPUP", "BM_EDITOR", "BM_BROWSER", "BM_WINDOW", "BM_QUEUE", "BM_TOAST",
                "BM_SLIDER", "BM_STYLE", "BM_TEXT", "POPUP_KINDS", "QUESTION_KINDS" },
            // Playground-only: BM_MOCK (the mock stage, no C# counterpart). BROWSER_SORTS / BROWSER_DEFAULT_SORT / BROWSER_FACETS /
            // BROWSER_CLEAR_WIDTH mirror BetterMods' own ModDbBrowserUi.SortOptions / ModDbBrowserLayout.AddTopBar (BetterMods code, not a
            // BetterUIX C# const; BetterUIX restyles the screen BetterMods builds), so there is nothing in BetterUIX.Controls to sync with.
            new[] { "BM_MOCK", "BROWSER_SORTS", "BROWSER_DEFAULT_SORT", "BROWSER_FACETS", "BROWSER_CLEAR_WIDTH" });

    // ---------- BetterMods dialogs in a world ----------

    private const string IngameBetterModsJs = "ingame-bettermods-consts.js";

    [Fact]
    public void BmIngame_MatchesUixBetterModsIngameLayout() => AssertConstBlock(IngameBetterModsJs, "BM_INGAME", typeof(UixBetterModsIngameLayout), 29);

    [Fact]
    public void BmAccent_MatchesUixProfileAccent() => AssertConstBlock(IngameBetterModsJs, "BM_ACCENT", typeof(UixProfileAccent), 4);

    [Fact]
    public void IngameBetterModsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(IngameBetterModsJs, new[] { "BM_INGAME", "BM_ACCENT" }, Array.Empty<string>());

    /// <summary>The ports place the accent bar, the end of a profile's name and the text of an empty list by the synced blocks, like the C# ones.</summary>
    [Fact]
    public void IngameBetterModsPorts_UseTheSyncedBlocks()
    {
        AssertModuleContains(IngameBetterModsJs, "profileAccent", ModuleFunctionBody(IngameBetterModsJs, "profileAccent"),
            "const h = item.h - 2 * BM_ACCENT.insetY * s;",
            "x: item.x + BM_ACCENT.x * s, y: item.y + BM_ACCENT.insetY * s, w: BM_ACCENT.width * s, h");
        AssertModuleContains(IngameBetterModsJs, "profileTextRight", ModuleFunctionBody(IngameBetterModsJs, "profileTextRight"),
            "return width - (BM_INGAME.dotRight + (applied ? BM_INGAME.dot + BM_INGAME.dotGap : 0)) * scale;");
        AssertModuleContains(IngameBetterModsJs, "emptyPlaces", ModuleFunctionBody(IngameBetterModsJs, "emptyPlaces"),
            "return height >= 2 * (G.emptyIcon / 2 - G.emptyIconY)",
            "lineY: (G.emptyLineY - G.emptyHintY) / 2, hintY: (G.emptyHintY - G.emptyLineY) / 2");
    }

    /// <summary>editorColumns reads the ConfigEditor.FillRows column rules from BM_EDITOR (PG-04: they were literals 60 / 8 / 40 / 10).</summary>
    [Fact]
    public void EditorColumns_JsPort_UsesBmEditorColumnRules()
    {
        string body = ModuleFunctionBody(BetterModsJs, "editorColumns");
        AssertModuleContains(BetterModsJs, "editorColumns", body,
            "const E = BM_EDITOR;",
            "const controlX = Math.max(E.controlMinX, innerWidth - resetWidth - (anyReset ? E.resetGap : 0) - controlWidth);",
            "const labelWidth = Math.max(E.labelMinWidth, controlX - E.labelGap);");
        Assert.DoesNotMatch(@"Math\.max\(\s*(60|40)\s*,", body);
        Assert.Equal(60d, UixBetterModsEditorLayout.ControlMinX);
        Assert.Equal(8d, UixBetterModsEditorLayout.ResetGap);
        Assert.Equal(40d, UixBetterModsEditorLayout.LabelMinWidth);
        Assert.Equal(10d, UixBetterModsEditorLayout.LabelGap);
    }

    /// <summary>browserFacetLayout advances by BM_BROWSER.facetGap (PG-04: was the literal 14).</summary>
    [Fact]
    public void BrowserFacetLayout_JsPort_UsesBmBrowserFacetGap()
    {
        string body = ModuleFunctionBody(BetterModsJs, "browserFacetLayout");
        AssertModuleContains(BetterModsJs, "browserFacetLayout", body, "x += unitW + B.facetGap;");
        Assert.DoesNotContain("unitW + 14", body);
        Assert.Equal(14d, UixBetterModsBrowserLayout.FacetGap);
    }

    /// <summary>modsWindowLayout's padding / content top default to the shared DIALOG_SHELL (interfaces.js; PG-04: were literals 10 / 32).</summary>
    [Fact]
    public void ModsWindowLayout_JsPort_DefaultsToDialogShell()
    {
        string src = ReadModule(ModsJs);
        Assert.Matches(@"(?m)^import\s*\{[^}]*\bDIALOG_SHELL\b[^}]*\}\s*from\s*'\./interfaces\.js'", src);
        Assert.Matches(@"(?m)^export\s+function\s+modsWindowLayout\s*\(\s*w\s*,\s*h\s*,\s*\{\s*padding\s*=\s*DIALOG_SHELL\.padding\s*,\s*contentTop\s*=\s*DIALOG_SHELL\.contentTop\s*,\s*banners\s*=\s*0\s*\}\s*=\s*\{\s*\}\s*\)", src);
        Assert.Equal(10f, UixDialogShellLayout.Padding);
        Assert.Equal(32f, UixDialogShellLayout.ContentTop);
    }

    /// <summary>POPUP_KINDS (JS array of { match, icon, tone, confirm }) row for row equals <see cref="UixBetterModsPopupKinds.Table"/>.</summary>
    [Fact]
    public void PopupKinds_JsTableMatchesUixBetterModsPopupKindsTable()
    {
        Match block = Regex.Match(ReadModule(BetterModsJs), @"(?ms)^export\s+const\s+POPUP_KINDS\s*=\s*\[(?<body>.*?)^\];");
        Assert.True(block.Success, $"playground/js/{BetterModsJs}: export const POPUP_KINDS = [ ... ]; not found.");
        MatchCollection rows = Regex.Matches(block.Groups["body"].Value,
            @"\{\s*match:\s*/(?<re>.*?)/\s*,\s*icon:\s*'(?<icon>[^']*)'\s*,\s*tone:\s*'(?<tone>[^']*)'\s*,\s*confirm:\s*'(?<confirm>[^']*)'\s*\}");
        IReadOnlyList<(Regex Match, UixBetterModsPopupKind Kind)> table = UixBetterModsPopupKinds.Table;
        Assert.Equal(table.Count, rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            Match r = rows[i];
            (Regex re, UixBetterModsPopupKind kind) = table[i];
            string where = $"POPUP_KINDS[{i}] /{r.Groups["re"].Value}/";
            Assert.True(r.Groups["re"].Value == re.ToString(), $"{where}: C# pattern is '{re}'.");
            Assert.True(kind.Icon is not null && r.Groups["icon"].Value == BetterUIX.Controls.Controls.UixIconNames.Name(kind.Icon.Value),
                $"{where}: icon '{r.Groups["icon"].Value}' vs C# {kind.Icon}.");
            Assert.True(r.Groups["tone"].Value == kind.Tone.ToString().ToLowerInvariant(), $"{where}: tone '{r.Groups["tone"].Value}' vs C# {kind.Tone}.");
            Assert.True(r.Groups["confirm"].Value == kind.Confirm.ToString().ToLowerInvariant(),
                $"{where}: confirm '{r.Groups["confirm"].Value}' vs C# {kind.Confirm}.");
        }
    }

    // ---------- In-game pause menu (RestylePauseMenu) ----------

    private const string PauseJs = "ingame-pause-consts.js";

    [Fact]
    public void PauseMenu_MatchesUixPauseMenuLayout() => AssertConstBlock(PauseJs, "PAUSE_MENU", typeof(UixPauseMenuLayout), 16);

    [Fact]
    public void PauseConfirm_MatchesUixPauseConfirmLayout() => AssertConstBlock(PauseJs, "PAUSE_CONFIRM", typeof(UixPauseConfirmLayout), 11);

    [Fact]
    public void PauseStyle_MatchesUixPauseMenuStyles() => AssertConstBlock(PauseJs, "PAUSE_STYLE", typeof(UixPauseMenuStyles), 5);

    /// <summary>
    /// pauseMenuLayout mirrors <see cref="UixPauseMenuLayout.Compute"/>'s R13 column (wave 2 review): every vertical metric rounded
    /// first, avail floored, the shrink steps floored, the panel top rounded, the column accumulated from panel.y + padY.
    /// </summary>
    [Fact]
    public void PauseMenuLayout_JsPort_UsesWholePixelPitch()
    {
        string body = ModuleFunctionBody(PauseJs, "pauseMenuLayout");
        AssertModuleContains(PauseJs, "pauseMenuLayout", body,
            "const R = roundHalfUp;",
            "const padY = R(P.panelPaddingY * s);",
            "const headingH = R(P.headingHeight * s);",
            "const headingGap = R(P.headingGap * s);",
            "const statusRowH = R(P.statusHeight * s);",
            "const statusGap = R(P.statusGap * s);",
            "const statusButtonsGap = R(P.statusButtonsGap * s);",
            "const bh = R(P.buttonHeight * s);",
            "const avail = Math.floor(Math.max(0, H - 2 * P.margin * s));",
            "const statusH = statusLines > 0 ? statusLines * statusRowH + (statusLines - 1) * statusGap + statusButtonsGap : 0;",
            "const fixed = 2 * padY + headingH + headingGap + statusH + n * bh;",
            "let rowGap = R(P.buttonGap * s);",
            "let groupGap = R(P.groupGap * s);",
            "if (fixed + gaps() > avail) groupGap = Math.floor(Math.max(0, avail - fixed - Math.max(0, n - 1) * rowGap) / Math.max(1, breaks));",
            "if (fixed + gaps() > avail) { groupGap = 0; rowGap = Math.max(R(P.minButtonGap * s), Math.floor((avail - fixed) / Math.max(1, n - 1))); }",
            "const panelH = fixed + gaps();",
            "const y = R(Math.max(P.margin * s, (H - panelH) / 2));",
            "let cy = panel.y + padY;",
            "cy += statusRowH + (i < statusLines - 1 ? statusGap : statusButtonsGap);",
            "if (i > 0 && g !== groups[i - 1]) groupBreaks++;",
            "return rect(x, cy + i * (bh + rowGap) + groupBreaks * groupGap, cw, bh);");
        Assert.Matches(@"(?m)^import\s*\{[^}]*\broundHalfUp\b[^}]*\}\s*from\s*'\./pixel\.js'", ReadModule(PauseJs));
    }

    [Fact]
    public void PauseJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(PauseJs, new[] { "PAUSE_MENU", "PAUSE_CONFIRM", "PAUSE_STYLE" }, new[] { "PAUSE_TEXT", "PAUSE_MOCK" });

    /// <summary>The playground's class list (views/ingame-pause.js PAUSE_STYLE_CLASSES) equals <see cref="UixPauseMenuStyles.AllClasses"/>, same order.</summary>
    [Fact]
    public void PauseStyleClasses_PlaygroundListMatchesAllClasses()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "views", "ingame-pause.js");
        Assert.True(File.Exists(path), $"Missing {path}.");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+PAUSE_STYLE_CLASSES\s*=\s*\[(?<body>[^\]]*)\]");
        Assert.True(m.Success, "PAUSE_STYLE_CLASSES not found.");
        string[] js = Regex.Matches(m.Groups["body"].Value, @"'(?<n>[^']*)'").Select(x => x.Groups["n"].Value).ToArray();
        Assert.Equal(UixPauseMenuStyles.AllClasses, js);
    }

    /// <summary>The playground's class list (views/mainmenu-bettermods.js BETTERMODS_STYLE_CLASSES) equals <see cref="UixBetterModsStyles.AllClasses"/>.</summary>
    [Fact]
    public void BetterModsStyleClasses_PlaygroundListMatchesAllClasses()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "views", "mainmenu-bettermods.js");
        Assert.True(File.Exists(path), $"Missing {path}.");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+BETTERMODS_STYLE_CLASSES\s*=\s*\[(?<body>[^\]]*)\]");
        Assert.True(m.Success, "BETTERMODS_STYLE_CLASSES not found.");
        string[] js = Regex.Matches(m.Groups["body"].Value, @"'(?<n>[^']*)'").Select(x => x.Groups["n"].Value).ToArray();
        Assert.Equal(UixBetterModsStyles.AllClasses, js);
    }

    /// <summary>Every worldedit.* class the world edit mock uses (data-uix-style / style names) is a registered C# class.</summary>
    [Fact]
    public void WorldEditMock_UsesOnlyKnownWorldEditClasses()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "views", "mainmenu-worldedit.js");
        Assert.True(File.Exists(path), $"Missing {path}.");
        string[] used = Regex.Matches(File.ReadAllText(path), @"'(?<n>worldedit\.[a-z.]+[a-z])'|""(?<n>worldedit\.[a-z.]+[a-z])""")
            .Select(x => x.Groups["n"].Value).Distinct().ToArray();
        string[] known = typeof(UixWorldEditStyles).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!).ToArray();
        Assert.Equal(9, known.Length);
        string[] unknown = used.Except(known).ToArray();
        Assert.True(unknown.Length == 0, $"views/mainmenu-worldedit.js uses unknown classes [{string.Join(", ", unknown)}].");
        Assert.NotEmpty(used);
    }

    // ---------- World loading screens (RestyleLoadingScreens) ----------

    private const string LoadingJs = "mainmenu-loading-consts.js";

    [Fact]
    public void LoadingScreen_MatchesUixLoadingScreenLayout() => AssertConstBlock(LoadingJs, "LOADING_SCREEN", typeof(UixLoadingScreenLayout), 28);

    [Fact]
    public void LoadingDisconnected_MatchesUixDisconnectedLayout()
        => AssertConstBlock(LoadingJs, "LOADING_DISCONNECTED", typeof(UixDisconnectedLayout), 12);

    [Fact]
    public void LoadingStyle_MatchesUixLoadingScreenStyles() => AssertConstBlock(LoadingJs, "LOADING_STYLE", typeof(UixLoadingScreenStyles), 4);

    [Fact]
    public void LoadingDevLog_MatchesUixDevLogLayout() => AssertConstBlock(LoadingJs, "LOADING_DEVLOG", typeof(UixDevLogLayout), 14);

    [Fact]
    public void LoadingJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(LoadingJs, new[] { "LOADING_SCREEN", "LOADING_DISCONNECTED", "LOADING_STYLE", "LOADING_DEVLOG" },
            // Playground-only (vanilla's English strings for the mock; C# keeps Lang.Get) and the mock timing.
            new[] { "LOADING_TEXT", "LOADING_MOCK" });

    /// <summary>The playground's class list (views/mainmenu-loading.js LOADING_STYLE_CLASSES) equals <see cref="UixLoadingScreenStyles.AllClasses"/>.</summary>
    [Fact]
    public void LoadingStyleClasses_PlaygroundListMatchesAllClasses()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "views", "mainmenu-loading.js");
        Assert.True(File.Exists(path), $"Missing {path}.");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+LOADING_STYLE_CLASSES\s*=\s*\[(?<body>[^\]]*)\]");
        Assert.True(m.Success, "LOADING_STYLE_CLASSES not found.");
        string[] js = Regex.Matches(m.Groups["body"].Value, @"'(?<n>[^']*)'").Select(x => x.Groups["n"].Value).ToArray();
        Assert.Equal(UixLoadingScreenStyles.AllClasses, js);
    }

    // ---------- Movie credits (FEAT-0057 c6) ----------

    private const string CreditsJs = "mainmenu-credits-consts.js";

    [Fact]
    public void CreditsMovie_MatchesUixCreditsMovieLayout() => AssertConstBlock(CreditsJs, "CREDITS_MOVIE", typeof(UixCreditsMovieLayout), 18);

    [Fact]
    public void CreditsMovieStyle_MatchesUixCreditsMovieStyle() => AssertConstBlock(CreditsJs, "CREDITS_MOVIE_STYLE", typeof(UixCreditsMovieStyle), 4);

    /// <summary>CREDITS_OUTLINE = the 2 public consts of <see cref="UixCreditsOutline"/> (width 1.5, alpha 1).</summary>
    [Fact]
    public void CreditsOutline_MatchesUixCreditsOutline() => AssertConstBlock(CreditsJs, "CREDITS_OUTLINE", typeof(UixCreditsOutline), 2);

    /// <summary>creditsOutline(s) is the JS port of <see cref="BetterUIX.Controls.Core.UixTextOutline.Of"/> for the default outline: black at alpha, line(width, safeScale(s)).</summary>
    [Fact]
    public void CreditsOutline_JsPort_BlackAtAlpha_LineWidthPerScale()
    {
        string body = ModuleFunctionBody(CreditsJs, "creditsOutline");
        AssertModuleContains(CreditsJs, "creditsOutline", body,
            "C.withAlpha(C.parseHex('#000000'), CREDITS_OUTLINE.alpha)",
            "width: line(CREDITS_OUTLINE.width, safeScale(s))");
    }

    /// <summary>The JS block holds exactly the public string consts of <paramref name="csType"/> (count checked), each equal.</summary>
    private static void AssertStringBlock(string file, string jsName, Type csType, int expectedCount)
    {
        List<KeyValuePair<string, string>> js = Entries(file, jsName, StringPattern);
        Dictionary<string, string> cs = csType.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        Assert.True(cs.Count == expectedCount, $"{csType.Name} has {cs.Count} public string consts, the sync table lists {expectedCount}.");
        AssertSameKeys(file, jsName, cs.Keys, js.Select(e => e.Key), $"the public string consts of {csType.Name}");
        foreach ((string key, string raw) in js)
        {
            string value = raw[1..^1];
            Assert.True(value == cs[Pascal(key)], $"playground/js/{file}: {jsName}.{key} = {raw} but {csType.Name}.{Pascal(key)} = \"{cs[Pascal(key)]}\".");
        }
    }

    [Fact]
    public void CreditsMovieSize_MatchesUixCreditsMovieSize() => AssertStringBlock(CreditsJs, "CREDITS_MOVIE_SIZE", typeof(UixCreditsMovieSize), 6);

    [Fact]
    public void CreditsMovieWeight_MatchesUixCreditsMovieWeight()
        => AssertStringBlock(CreditsJs, "CREDITS_MOVIE_WEIGHT", typeof(UixCreditsMovieWeight), 6);

    [Fact]
    public void CreditsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(CreditsJs,
            new[]
            {
                "CREDITS_MOVIE", "CREDITS_MOVIE_SIZE", "CREDITS_MOVIE_WEIGHT", "CREDITS_MOVIE_STYLE", "CREDITS_OUTLINE",
                // Synced by CreditsDataFile_IsTheShippedRelativePath / CreditsStyleClasses_PlaygroundListMatchesCreditsClasses.
                "CREDITS_DATA_FILE", "MAIN_MENU_CREDITS_STYLE_CLASSES",
            },
            Array.Empty<string>());

    /// <summary>MAIN_MENU_CREDITS_STYLE_CLASSES equals <see cref="UixMainMenuStyles.CreditsClasses"/>, same order.</summary>
    [Fact]
    public void CreditsStyleClasses_PlaygroundListMatchesCreditsClasses()
    {
        Match m = Regex.Match(ReadModule(CreditsJs), @"export\s+const\s+MAIN_MENU_CREDITS_STYLE_CLASSES\s*=\s*\[(?<body>[^\]]*)\]");
        Assert.True(m.Success, "MAIN_MENU_CREDITS_STYLE_CLASSES not found.");
        string[] js = Regex.Matches(m.Groups["body"].Value, @"'(?<n>[^']*)'").Select(x => x.Groups["n"].Value).ToArray();
        Assert.Equal(UixMainMenuStyles.CreditsClasses, js);
    }

    /// <summary>CREDITS_MOVIE.columnWidth == MAIN_MENU_SCREEN.creditsWidth (interfaces.js) == 400 == the C# source.</summary>
    [Fact]
    public void CreditsMovieColumnWidth_EqualsMainMenuScreenCreditsWidth_400()
    {
        string column = Entries(CreditsJs, "CREDITS_MOVIE", NumberPattern).Single(e => e.Key == "columnWidth").Value;
        string screen = Entries("interfaces.js", "MAIN_MENU_SCREEN", NumberPattern).Single(e => e.Key == "creditsWidth").Value;
        Assert.Equal("400", column);
        Assert.Equal("400", screen);
        Assert.Equal(400f, UixMainMenuScreenLayout.CreditsWidth);
        Assert.Equal(UixMainMenuScreenLayout.CreditsWidth, UixCreditsMovieLayout.ColumnWidth);
    }

    /// <summary>CREDITS_MOVIE.narrowColumnWidth == MAIN_MENU_SCREEN.creditsNarrowWidth (interfaces.js) == 240 == the C# source.</summary>
    [Fact]
    public void CreditsMovieNarrowColumnWidth_EqualsMainMenuScreenCreditsNarrowWidth_240()
    {
        string column = Entries(CreditsJs, "CREDITS_MOVIE", NumberPattern).Single(e => e.Key == "narrowColumnWidth").Value;
        string screen = Entries("interfaces.js", "MAIN_MENU_SCREEN", NumberPattern).Single(e => e.Key == "creditsNarrowWidth").Value;
        Assert.Equal("240", column);
        Assert.Equal("240", screen);
        Assert.Equal(240f, UixMainMenuScreenLayout.CreditsNarrowWidth);
        Assert.Equal(UixMainMenuScreenLayout.CreditsNarrowWidth, UixCreditsMovieLayout.NarrowColumnWidth);
    }

    /// <summary>The playground fetches the same data file the mod ships (CREDITS_DATA_FILE = BetterUIX/ + <see cref="UixCreditsData.RelativePath"/>).</summary>
    [Fact]
    public void CreditsDataFile_IsTheShippedRelativePath()
    {
        Match m = Regex.Match(ReadModule(CreditsJs), @"export\s+const\s+CREDITS_DATA_FILE\s*=\s*'(?<p>[^']*)'");
        Assert.True(m.Success, "CREDITS_DATA_FILE not found.");
        Assert.Equal("BetterUIX/" + UixCreditsData.RelativePath, m.Groups["p"].Value);
        Assert.True(File.Exists(Path.Combine(FindRepoRoot(), m.Groups["p"].Value.Replace('/', Path.DirectorySeparatorChar))));
    }

    // ---------- Message screen (GuiScreenMessage, ReplaceMainMenuMessage) ----------

    private const string MessageJs = "mainmenu-message-consts.js";

    [Fact]
    public void MainMenuMessage_MatchesUixMainMenuMessageLayout()
        => AssertConstBlock(MessageJs, "MAIN_MENU_MESSAGE", typeof(UixMainMenuMessageLayout), 2);

    [Fact]
    public void MessageJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(MessageJs, new[] { "MAIN_MENU_MESSAGE" }, Array.Empty<string>());

    /// <summary>MAIN_MENU_MESSAGE.width == MODAL_LAYOUT.defaultWidth (controls-consts.js) == 480 == the C# modal preset M.</summary>
    [Fact]
    public void MainMenuMessageWidth_IsTheModalDefaultWidth()
    {
        string width = Entries(MessageJs, "MAIN_MENU_MESSAGE", NumberPattern).Single(e => e.Key == "width").Value;
        string modal = Entries("controls-consts.js", "MODAL_LAYOUT", NumberPattern).Single(e => e.Key == "defaultWidth").Value;
        Assert.Equal("480", width);
        Assert.Equal(width, modal);
    }

    // ---------- Mod downloads (main menu run 2, ReplaceMainMenuModDownloads) ----------

    private const string ModDownloadsJs = "mainmenu-moddownloads-consts.js";

    /// <summary>MOD_DOWNLOADS = the 15 public consts of <see cref="UixModDownloadsLayout"/> (incl. the derived RowHeight / ListMinHeight).</summary>
    [Fact]
    public void ModDownloads_MatchesUixModDownloadsLayout()
        => AssertConstBlock(ModDownloadsJs, "MOD_DOWNLOADS", typeof(UixModDownloadsLayout), 15);

    [Fact]
    public void ModDownloadsJs_HasNoUnsyncedConstBlocks()
        => AssertNoUnsyncedBlocks(ModDownloadsJs, new[] { "MOD_DOWNLOADS" }, Array.Empty<string>());

    // ---------- Account screens: login and update (ReplaceMainMenuLoginUpdate, run 2 item m4) ----------

    private const string LoginJs = "mainmenu-login-consts.js";

    [Fact]
    public void LoginScreen_MatchesUixLoginScreenLayout() => AssertConstBlock(LoginJs, "LOGIN_SCREEN", typeof(UixLoginScreenLayout), 14);

    [Fact]
    public void LoginJs_HasNoUnsyncedConstBlocks() => AssertNoUnsyncedBlocks(LoginJs, new[] { "LOGIN_SCREEN" }, Array.Empty<string>());
}

/// <summary>The shared mod lang file after main menu round 2: valid JSON, unique keys, the round 2 blocks in order, sentinel last.</summary>
public class MainMenuRound2LangTests
{
    private static List<string> Keys()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "en.json");
        Assert.True(File.Exists(path), $"Missing en.json at '{path}'.");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
        var keys = new List<string>();
        foreach (JsonProperty p in doc.RootElement.EnumerateObject())
        {
            Assert.Equal(JsonValueKind.String, p.Value.ValueKind);
            keys.Add(p.Name);
        }
        return keys;
    }

    [Fact]
    public void Parses_UniqueKeys()
    {
        List<string> keys = Keys();
        string[] duplicates = keys.GroupBy(k => k, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        Assert.True(duplicates.Length == 0, $"en.json duplicate keys: [{string.Join(", ", duplicates)}]");
    }

    [Fact]
    public void Round2Blocks_InOrder_SentinelLast()
    {
        List<string> keys = Keys();
        Assert.Equal("mainmenu-round2--end", keys[^1]);
        int worlds = keys.IndexOf("worlds--block");
        int settings = keys.IndexOf("mmsettings--block");
        int mods = keys.IndexOf("modsscreen--block");
        int end = keys.Count - 1;
        Assert.True(worlds >= 0 && worlds < settings && settings < mods && mods < end, $"markers at {worlds}, {settings}, {mods}, {end}");

        for (int i = 0; i < keys.Count; i++)
        {
            string k = keys[i];
            if (k.EndsWith("--block", StringComparison.Ordinal))
            {
                continue;
            }
            if (k.StartsWith("worlds-", StringComparison.Ordinal))
            {
                Assert.True(i > worlds && i < settings, $"{k} outside the worlds block");
            }
            else if (k.StartsWith("mmsettings-", StringComparison.Ordinal))
            {
                Assert.True(i > settings && i < mods, $"{k} outside the mmsettings block");
            }
            else if (k.StartsWith("modsscreen-", StringComparison.Ordinal))
            {
                Assert.True(i > mods && i < end, $"{k} outside the modsscreen block");
            }
        }
        Assert.Contains(keys, k => k.StartsWith("worlds-", StringComparison.Ordinal));
        Assert.Contains(keys, k => k.StartsWith("modsscreen-", StringComparison.Ordinal));
    }

    /// <summary>The loading screens' block (<c>loading--block</c> marker, <c>loading-saving-world</c>) sits before the end sentinel.</summary>
    [Fact]
    public void LoadingBlock_SavingWorld_BeforeSentinel()
    {
        List<string> keys = Keys();
        int block = keys.IndexOf("loading--block");
        int saving = keys.IndexOf("loading-saving-world");
        Assert.True(block >= 0 && block < saving && saving < keys.Count - 1, $"loading--block at {block}, loading-saving-world at {saving}");
        Assert.Equal("mainmenu-round2--end", keys[^1]);
    }

    /// <summary>The world edit screens' 55 <c>worlds-edit-*</c> keys sit inside the worlds block (checked above) and are sorted.</summary>
    [Fact]
    public void WorldsEditKeys_55_Alphabetical()
    {
        List<string> keys = Keys();
        string[] edit = keys.Where(k => k.StartsWith("worlds-edit-", StringComparison.Ordinal)).ToArray();
        Assert.Equal(55, edit.Length);
        Assert.Equal(edit.OrderBy(k => k, StringComparer.Ordinal), edit);
    }
}
