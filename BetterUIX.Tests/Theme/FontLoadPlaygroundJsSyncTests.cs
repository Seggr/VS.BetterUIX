using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The playground's web-font loading (TODO-0435; no JS engine, whitespace-normalised source checked): <c>playground/js/font-load.js</c>
/// (themeFontSpecs, loadFonts with its timeout, loadThemeFonts, relayoutWhenFontsReady skipping detached and focused hosts), main.js loading
/// the theme's fonts before the first render and before a theme re-render (rendering only if the theme is still current), and the worlds /
/// world-edit views relaying out through the shared helper.
/// </summary>
public class FontLoadPlaygroundJsSyncTests
{
    private const string FontLoadRelativePath = "playground/js/font-load.js";

    private static string ReadRepoFile(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string Normalise(string source) => Regex.Replace(Regex.Replace(source, @"//[^\n]*", ""), @"\s+", " ").Trim();

    private static string FontLoadJs() => ReadRepoFile("playground", "js", "font-load.js");

    private static string FunctionBody(string source, string signaturePattern, string what)
    {
        Match fn = Regex.Match(source, @"(?ms)^" + signaturePattern + @"\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, $"{what} not found.");
        return Normalise(fn.Groups["body"].Value);
    }

    private static void AssertContains(string where, string body, params string[] statements)
    {
        foreach (string statement in statements)
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal), $"{where} no longer contains '{statement}'; body: {body}");
        }
    }

    // ---------- font-load.js ----------

    [Fact]
    public void ThemeFontSpecs_EveryRoleFace_BaseAndMediumFamily()
    {
        string body = FunctionBody(FontLoadJs(), @"export\s+function\s+themeFontSpecs\s*\(\s*theme\s*\)", $"{FontLoadRelativePath}: export function themeFontSpecs(theme)");
        AssertContains("themeFontSpecs", body,
            "const v = themeToCssVars(theme);",
            "const specs = new Set([`400 16px ${v['--uix-font-family']}`, `500 16px ${v['--uix-font-family-medium']}`]);",
            "for (const role of ['body', 'heading', 'button']) specs.add(`${v[`--uix-weight-${role}`]} 16px ${v[`--uix-font-${role}`]}`);",
            "return [...specs];");
        Assert.Matches(@"(?m)^import\s*\{\s*themeToCssVars\s*\}\s*from\s*'\./theme\.js';", FontLoadJs());
    }

    /// <summary>
    /// loadFonts starts the downloads (FontFaceSet.load, unlike a canvas measure), only for fonts not loaded yet, never rejects (a failed
    /// load is null) and gives up after timeoutMs (default 3000), resolving true when something had to load. No FontFaceSet: false.
    /// </summary>
    [Fact]
    public void LoadFonts_LoadsMissingFonts_WithTimeout_NeverRejects()
    {
        string js = FontLoadJs();
        string body = FunctionBody(js, @"export\s+function\s+loadFonts\s*\(\s*specs\s*,\s*timeoutMs\s*=\s*3000\s*\)",
            $"{FontLoadRelativePath}: export function loadFonts(specs, timeoutMs = 3000)");
        AssertContains("loadFonts", body,
            "const set = typeof document !== 'undefined' ? document.fonts : null;",
            "if (!set?.load) return Promise.resolve(false);",
            "const missing = specs.filter((spec) => { try { return !set.check(spec); } catch { return false; } });",
            "if (!missing.length) return Promise.resolve(false);",
            "const loads = Promise.all(missing.map((spec) => set.load(spec).catch(() => null)));",
            "return Promise.race([loads, new Promise((resolve) => setTimeout(resolve, timeoutMs))]).then(() => true);");
        Assert.DoesNotContain("measureText", body);

        string normalised = Normalise(js);
        Assert.Contains("export const loadThemeFonts = (theme, timeoutMs) => loadFonts(themeFontSpecs(theme), timeoutMs);", normalised);
    }

    /// <summary>
    /// relayoutWhenFontsReady waits for document.fonts.ready, evaluates a host function only then, and relays out only hosts still in the
    /// page that do not hold the focus (nothing moves under the user).
    /// </summary>
    [Fact]
    public void RelayoutWhenFontsReady_SkipsDisconnectedAndFocusedHosts()
    {
        string body = FunctionBody(FontLoadJs(), @"export\s+function\s+relayoutWhenFontsReady\s*\(\s*hosts\s*,\s*relayout\s*\)",
            $"{FontLoadRelativePath}: export function relayoutWhenFontsReady(hosts, relayout)");
        AssertContains("relayoutWhenFontsReady", body,
            "if (typeof document === 'undefined' || !document.fonts?.ready) return;",
            "document.fonts.ready.then(() => {",
            "for (const host of typeof hosts === 'function' ? hosts() : hosts) {",
            "if (host?.isConnected && !host.contains(document.activeElement)) relayout(host);");
        int ready = body.IndexOf("document.fonts.ready.then(", StringComparison.Ordinal);
        int evaluated = body.IndexOf("hosts()", StringComparison.Ordinal);
        Assert.True(ready >= 0 && evaluated > ready, $"The host function must be evaluated when the fonts are ready; body: {body}");
        Assert.DoesNotContain(".focus(", body);
    }

    // ---------- main.js ----------

    /// <summary>boot awaits the theme's fonts before the first renderView (a fresh page measured the fallback font: TODO-0435).</summary>
    [Fact]
    public void MainJs_Boot_LoadsThemeFontsBeforeTheFirstRender()
    {
        string main = ReadRepoFile("playground", "js", "main.js");
        Assert.Matches(@"(?m)^import\s*\{\s*loadThemeFonts\s*\}\s*from\s*'\./font-load\.js';", main);
        string boot = FunctionBody(main, @"async\s+function\s+boot\s*\(\s*\)", "playground/js/main.js: async function boot()");
        int load = boot.IndexOf("await loadThemeFonts(state.theme);", StringComparison.Ordinal);
        int render = boot.IndexOf("renderView(viewFromHash());", StringComparison.Ordinal);
        Assert.True(load >= 0, $"main.js boot no longer awaits loadThemeFonts(state.theme); body: {boot}");
        Assert.True(render > load, $"main.js boot must render the first view only after the theme fonts loaded; body: {boot}");
    }

    /// <summary>
    /// setTheme re-renders a theme-dependent view only after the new theme's fonts loaded, and only if that theme is still the current one
    /// (a later change wins).
    /// </summary>
    [Fact]
    public void MainJs_SetTheme_LoadsFontsFirst_RendersOnlyIfThemeUnchanged()
    {
        string main = ReadRepoFile("playground", "js", "main.js");
        string body = FunctionBody(main, @"function\s+setTheme\s*\(\s*theme\s*,\s*reason\s*\)", "playground/js/main.js: function setTheme(theme, reason)");
        AssertContains("setTheme", body,
            "if (state.view?.themeDependent && reason !== 'init') {",
            "clearTimeout(rerenderTimer);",
            "rerenderTimer = setTimeout(() => loadThemeFonts(theme).then(() => { if (state.theme === theme) renderView(state.view, { keepScroll: true }); }), 120);");
        Assert.DoesNotContain("setTimeout(() => renderView(", body);
    }

    // ---------- views ----------

    /// <summary>The world-edit galleries relay out through relayoutWhenFontsReady (no own fonts.ready / connected / focus handling).</summary>
    [Fact]
    public void WorldEditView_RelaysOutThroughTheSharedHelper()
    {
        string view = Normalise(ReadRepoFile("playground", "js", "views", "mainmenu-worldedit.js"));
        Assert.Contains("import { relayoutWhenFontsReady } from '../font-load.js';", view);
        Assert.Contains("relayoutWhenFontsReady(() => root.querySelectorAll('[data-we-host]'), (host) => {", view);
        Assert.DoesNotContain("document.fonts", view);
        Assert.DoesNotContain("if (!root.isConnected) return; root.querySelectorAll('[data-we-host]')", view);

        Match call = Regex.Match(view, @"relayoutWhenFontsReady\(\(\) => root\.querySelectorAll\('\[data-we-host\]'\), \(host\) => \{(?<body>.*?)\}\);");
        Assert.True(call.Success, "views/mainmenu-worldedit.js: relayoutWhenFontsReady(..., (host) => { ... }); not found.");
        string body = call.Groups["body"].Value;
        AssertContains("mainmenu-worldedit.js relayout", body,
            "const id = host.dataset.weHost;",
            "if (!st || !size) return;",
            "host.innerHTML = windowHtml(st, size.w, size.h);",
            "initWidgets(host);",
            "afterRender(id);");
        Assert.DoesNotContain(".focus(", body);
    }

    /// <summary>font-load.js is a playground module shared by main.js and the views (both main-menu views import it).</summary>
    [Fact]
    public void FontLoad_ImportedByMainAndBothWorldsViews()
    {
        string js = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js");
        string[] importers = Directory.EnumerateFiles(js, "*.js", SearchOption.AllDirectories)
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"from\s*'(\./|\.\./)font-load\.js'"))
            .Select(f => Path.GetRelativePath(js, f).Replace('\\', '/'))
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Contains("main.js", importers);
        Assert.Contains("views/mainmenu-worlds.js", importers);
        Assert.Contains("views/mainmenu-worldedit.js", importers);
    }
}
