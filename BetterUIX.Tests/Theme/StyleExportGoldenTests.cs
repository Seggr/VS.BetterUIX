using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Golden tests for the playground style exporter: the exported style documents in
/// <c>BetterUIX.Tests/Fixtures/StyleExport/&lt;theme&gt;/&lt;class&gt;.json</c> (listed in <c>manifest.json</c>) must
/// parse, load and resolve — against the preset theme they were exported from — to the same per-state
/// <see cref="UixVisual"/>s as the built-in C# style class. Colours compare per channel within 1/255, floats within
/// <see cref="FloatEpsilon"/>. The fixture <c>report</c> / <c>source</c> keys are exporter metadata and are ignored.
/// </summary>
internal static class StyleExportGolden
{
    public const string FixtureRelativeDir = "BetterUIX.Tests/Fixtures/StyleExport";
    public const float ColorTolerance = 1f / 255f + 1e-5f;
    public const float FloatEpsilon = 1e-4f;

    public static readonly UixInteractionState[] States =
    {
        UixInteractionState.Normal, UixInteractionState.Hover, UixInteractionState.Active, UixInteractionState.Disabled,
    };

    /// <summary>The C# factory calls the manifest may name, keyed by the exact <c>csharp</c> text.</summary>
    private static readonly Dictionary<string, Func<UixTheme, UixStateStyles>> Factories = new(StringComparer.Ordinal)
    {
        ["UixButtonStyles.For(UixButtonVariant.Primary, theme)"] = t => UixButtonStyles.For(UixButtonVariant.Primary, t),
        ["UixButtonStyles.For(UixButtonVariant.Secondary, theme)"] = t => UixButtonStyles.For(UixButtonVariant.Secondary, t),
        ["UixButtonStyles.For(UixButtonVariant.Outline, theme)"] = t => UixButtonStyles.For(UixButtonVariant.Outline, t),
        ["UixButtonStyles.For(UixButtonVariant.Ghost, theme)"] = t => UixButtonStyles.For(UixButtonVariant.Ghost, t),
        ["UixButtonStyles.For(UixButtonVariant.Danger, theme)"] = t => UixButtonStyles.For(UixButtonVariant.Danger, t),
        ["UixCardStyles.Card(theme, raised: false)"] = t => UixCardStyles.Card(t, raised: false),
        ["UixCardStyles.Card(theme, raised: true)"] = t => UixCardStyles.Card(t, raised: true),
    };

    public sealed record Entry(
        string File, string Theme, string Preset, string ThemeFile, string Builtin, string CSharp, string Element);

    private static readonly Lazy<string> RepoRoot = new(FindRepoRoot);
    private static readonly Lazy<IReadOnlyList<Entry>> Manifest = new(LoadManifest);
    private static readonly Dictionary<string, UixTheme> ThemeCache = new(StringComparer.Ordinal);
    private static readonly object ThemeGate = new();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (System.IO.File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException(
            $"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    public static string FixtureDir => Path.Combine(RepoRoot.Value, FixtureRelativeDir);

    private static IReadOnlyList<Entry> LoadManifest()
    {
        string path = Path.Combine(FixtureDir, "manifest.json");
        if (!System.IO.File.Exists(path))
        {
            throw new FileNotFoundException($"Missing style-export manifest at '{path}'.", path);
        }
        JsonNode root = JsonNode.Parse(System.IO.File.ReadAllText(path))
            ?? throw new JsonException("manifest.json is empty.");
        JsonArray fixtures = root["fixtures"]?.AsArray() ?? throw new JsonException("manifest.json: no 'fixtures' array.");
        static string Req(JsonNode node, string key)
            => node[key]?.GetValue<string>() ?? throw new JsonException($"manifest.json: entry without '{key}'.");
        return fixtures
            .Select(n => new Entry(Req(n!, "file"), Req(n!, "theme"), Req(n!, "preset"), Req(n!, "themeFile"),
                Req(n!, "builtin"), Req(n!, "csharp"), Req(n!, "element")))
            .ToList();
    }

    public static IReadOnlyList<Entry> Entries => Manifest.Value;

    public static Entry Get(string file) => Entries.Single(e => e.File == file);

    public static TheoryData<string> AllFiles()
    {
        var data = new TheoryData<string>();
        foreach (Entry e in Entries)
        {
            data.Add(e.File);
        }
        return data;
    }

    public static TheoryData<string> ThemeNames()
    {
        var data = new TheoryData<string>();
        foreach (string t in Entries.Select(e => e.Theme).Distinct())
        {
            data.Add(t);
        }
        return data;
    }

    public static string ReadFixture(Entry entry)
    {
        string path = Path.Combine(FixtureDir, entry.File.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(System.IO.File.Exists(path), $"Missing fixture '{entry.File}' at '{path}'.");
        return System.IO.File.ReadAllText(path);
    }

    public static UixTheme LoadTheme(Entry entry) => LoadThemeFile(entry.ThemeFile);

    /// <summary>A preset theme file by repo-relative path (e.g. <c>playground/themes/rustbound.json</c>), cached.</summary>
    public static UixTheme LoadThemeFile(string themeFile)
    {
        lock (ThemeGate)
        {
            if (!ThemeCache.TryGetValue(themeFile, out UixTheme? theme))
            {
                string path = Path.Combine(RepoRoot.Value, themeFile.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(System.IO.File.Exists(path), $"Missing theme file '{themeFile}' at '{path}'.");
                theme = UixThemeJson.Deserialize(System.IO.File.ReadAllText(path));
                ThemeCache[themeFile] = theme;
            }
            return theme;
        }
    }

    public static UixTheme ThemeFor(string themeName) => LoadTheme(Entries.First(e => e.Theme == themeName));

    public static Func<UixTheme, UixStateStyles> Factory(Entry entry)
    {
        Assert.True(Factories.TryGetValue(entry.CSharp, out Func<UixTheme, UixStateStyles>? factory),
            $"{entry.File}: unknown C# factory '{entry.CSharp}' in manifest.json.");
        return factory!;
    }

    public static bool IsButton(Entry entry) => entry.Builtin.StartsWith("button.", StringComparison.Ordinal);

    public static bool IsCard(Entry entry)
        => entry.Builtin is UixCardStyles.DefaultClass or UixCardStyles.RaisedClass;

    /// <summary>Fixture JSON with its <c>name</c> replaced (to register beside the built-ins without replacing them).</summary>
    public static string Rename(string json, string newName)
    {
        JsonNode root = JsonNode.Parse(json)!;
        root[UixVisualJson.NameKey] = newName;
        return root.ToJsonString();
    }

    /// <summary>
    /// Asserts every <see cref="UixVisual"/> field matches. <paramref name="expectedRadius"/> overrides the expected
    /// radius (buttons: the class leaves 0, <see cref="UixButton"/> paints <c>Metrics(size).Radius</c>).
    /// </summary>
    public static void AssertVisual(UixVisual expected, UixVisual actual, string context, float? expectedRadius = null)
    {
        var diffs = new List<string>();
        void Color(string field, UixColor e, UixColor a)
        {
            if (Math.Abs(e.R - a.R) > ColorTolerance || Math.Abs(e.G - a.G) > ColorTolerance
                || Math.Abs(e.B - a.B) > ColorTolerance || Math.Abs(e.A - a.A) > ColorTolerance)
            {
                diffs.Add($"{field}: expected {e.ToHex()} ({e}) but exported resolves to {a.ToHex()}");
            }
        }
        void Float(string field, float e, float a)
        {
            if (Math.Abs(e - a) > FloatEpsilon)
            {
                diffs.Add($"{field}: expected {e} but exported resolves to {a}");
            }
        }
        Color(nameof(UixVisual.FillFrom), expected.FillFrom, actual.FillFrom);
        Color(nameof(UixVisual.FillTo), expected.FillTo, actual.FillTo);
        Float(nameof(UixVisual.GradientAngle), expected.GradientAngle, actual.GradientAngle);
        Color(nameof(UixVisual.BorderColor), expected.BorderColor, actual.BorderColor);
        Float(nameof(UixVisual.BorderWidth), expected.BorderWidth, actual.BorderWidth);
        Color(nameof(UixVisual.TextColor), expected.TextColor, actual.TextColor);
        Float(nameof(UixVisual.Radius), expectedRadius ?? expected.Radius, actual.Radius);
        Float(nameof(UixVisual.Elevation), expected.Elevation, actual.Elevation);
        Float(nameof(UixVisual.OffsetY), expected.OffsetY, actual.OffsetY);
        Float(nameof(UixVisual.Opacity), expected.Opacity, actual.Opacity);
        Assert.True(diffs.Count == 0, $"{context}:\n  " + string.Join("\n  ", diffs));
    }

    /// <summary>Compares all four states (buttons: radius against theme radii.md).</summary>
    public static void AssertStyles(Entry entry, UixTheme theme, UixStateStyles expected, UixStateStyles actual,
        string context, Func<UixInteractionState, bool>? includeState = null)
    {
        float? radius = IsButton(entry) ? theme.Radii.Md : null;
        foreach (UixInteractionState state in States)
        {
            if (includeState is null || includeState(state))
            {
                AssertVisual(expected.Resolve(state), actual.Resolve(state), $"{context} [{state}]", radius);
            }
        }
    }
}

/// <summary>Per-fixture checks that touch no global state.</summary>
public class StyleExportGoldenTests
{
    public static TheoryData<string> AllFiles() => StyleExportGolden.AllFiles();

    [Fact]
    public void Manifest_Lists35Fixtures_7ClassesBy5Presets_AllFilesExist()
    {
        IReadOnlyList<StyleExportGolden.Entry> entries = StyleExportGolden.Entries;
        Assert.Equal(35, entries.Count);
        Assert.Equal(35, entries.Select(e => e.File).Distinct().Count());
        Assert.Equal(
            new[] { "ash-blood", "dark", "ember-ash", "grave-moss", "rustbound" },
            entries.Select(e => e.Theme).Distinct().OrderBy(t => t, StringComparer.Ordinal));
        Assert.Equal(
            new[] { "button.danger", "button.ghost", "button.outline", "button.primary", "button.secondary", "card", "card.raised" },
            entries.Select(e => e.Builtin).Distinct().OrderBy(t => t, StringComparer.Ordinal));
        foreach (StyleExportGolden.Entry e in entries)
        {
            Assert.Equal($"{e.Theme}/{e.Builtin}.json", e.File);
            Assert.True(File.Exists(Path.Combine(StyleExportGolden.FixtureDir, e.File)), $"Missing fixture {e.File}.");
            StyleExportGolden.Factory(e); // every csharp call is known
        }
        // Every fixture file on disk is listed.
        string[] onDisk = Directory.GetFiles(StyleExportGolden.FixtureDir, "*.json", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(StyleExportGolden.FixtureDir, p).Replace('\\', '/'))
            .Where(p => p != "manifest.json")
            .Where(p => !p.StartsWith("recreations/", StringComparison.Ordinal)) // stress-test recreations, own manifest
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(entries.Select(e => e.File).OrderBy(p => p, StringComparer.Ordinal), onDisk);
    }

    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Fixture_ParsesAndLoadsWithoutErrors(string file)
    {
        StyleExportGolden.Entry entry = StyleExportGolden.Get(file);
        string json = StyleExportGolden.ReadFixture(entry);

        Assert.True(UixVisualJson.TryParse(json, out UixStyleDocument? doc, out string? error), $"{file}: {error}");
        Assert.Null(error);
        Assert.NotNull(doc);
        Assert.Equal(entry.Builtin, doc!.Name);
        Assert.Null(doc.Base);
        foreach (UixInteractionState state in StyleExportGolden.States)
        {
            UixVisualSpec spec = doc.Get(state);
            // The exporter writes every field of every state (no reliance on inheritance or defaults).
            Assert.True(spec.FillFrom is not null && spec.FillTo is not null && spec.GradientAngle is not null
                && spec.BorderColor is not null && spec.BorderWidth is not null && spec.TextColor is not null
                && spec.Radius is not null && spec.Elevation is not null && spec.OffsetY is not null
                && spec.Opacity is not null, $"{file} [{state}]: incomplete state spec {spec}.");
        }

        var registered = new List<UixStyleDocument>();
        UixStyleLoadResult result = UixStyleLoader.RegisterAll(
            new[] { new UixStyleSource(file, json) }, registered.Add, _ => false);
        Assert.Empty(result.Errors);
        UixLoadedStyle loaded = Assert.Single(result.Loaded);
        Assert.Equal(entry.Builtin, loaded.Name);
        Assert.Equal(file, loaded.Source);
        Assert.False(loaded.Replaced);
        Assert.Single(registered);
    }

    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Fixture_ResolvesToBuiltInClass_UnderItsPresetTheme(string file)
    {
        StyleExportGolden.Entry entry = StyleExportGolden.Get(file);
        UixTheme theme = StyleExportGolden.LoadTheme(entry);
        UixStyleDocument doc = UixVisualJson.Parse(StyleExportGolden.ReadFixture(entry));

        UixStateStyles exported = doc.Resolve(theme);
        UixStateStyles builtin = StyleExportGolden.Factory(entry)(theme);

        StyleExportGolden.AssertStyles(entry, theme, builtin, exported, $"{file} vs {entry.CSharp} ({entry.ThemeFile})");
    }

    /// <summary>
    /// By-design difference: buttons export radius token <c>md</c> while the C# class leaves Radius 0 (UixButton
    /// substitutes <c>UixButtonStyles.Metrics(size).Radius</c>, = radii.md for the exported md size).
    /// </summary>
    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Fixture_Radius_ButtonsUseRadiiMdToken_CardsMatchClass(string file)
    {
        StyleExportGolden.Entry entry = StyleExportGolden.Get(file);
        UixTheme theme = StyleExportGolden.LoadTheme(entry);
        UixStyleDocument doc = UixVisualJson.Parse(StyleExportGolden.ReadFixture(entry));
        UixStateStyles exported = doc.Resolve(theme);
        UixStateStyles builtin = StyleExportGolden.Factory(entry)(theme);

        foreach (UixInteractionState state in StyleExportGolden.States)
        {
            UixRadiusRef? radius = doc.Get(state).Radius;
            Assert.NotNull(radius);
            if (StyleExportGolden.IsButton(entry))
            {
                Assert.Equal(UixRadius.Md, radius!.Value.Token);
                Assert.Equal(0f, builtin.Resolve(state).Radius); // the class leaves it to UixButton
                Assert.Equal(theme.Radii.Md, exported.Resolve(state).Radius, StyleExportGolden.FloatEpsilon);
                Assert.Equal(UixButtonStyles.Metrics(UixButtonSize.Md, theme).Radius, exported.Resolve(state).Radius,
                    StyleExportGolden.FloatEpsilon);
            }
            else
            {
                Assert.Equal(UixRadius.Lg, radius!.Value.Token);
                Assert.Equal(builtin.Resolve(state).Radius, exported.Resolve(state).Radius, StyleExportGolden.FloatEpsilon);
                Assert.Equal(theme.Radii.Lg, exported.Resolve(state).Radius, StyleExportGolden.FloatEpsilon);
            }
        }
    }

    /// <summary>User decision: a pressed card is flat — Active equals Normal, in the export and in C#.</summary>
    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Card_ActiveEqualsNormal(string file)
    {
        StyleExportGolden.Entry entry = StyleExportGolden.Get(file);
        if (!StyleExportGolden.IsCard(entry))
        {
            return;
        }
        UixTheme theme = StyleExportGolden.LoadTheme(entry);
        UixStyleDocument doc = UixVisualJson.Parse(StyleExportGolden.ReadFixture(entry));
        UixStateStyles exported = doc.Resolve(theme);
        UixStateStyles builtin = StyleExportGolden.Factory(entry)(theme);

        Assert.Equal(exported.Normal, exported.Active);
        Assert.Equal(builtin.Normal, builtin.Active);
    }

    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Buttons_PrimaryDangerGhost_HaveZeroBorderWidth(string file)
    {
        StyleExportGolden.Entry entry = StyleExportGolden.Get(file);
        if (entry.Builtin is not ("button.primary" or "button.danger" or "button.ghost"))
        {
            return;
        }
        UixTheme theme = StyleExportGolden.LoadTheme(entry);
        UixStyleDocument doc = UixVisualJson.Parse(StyleExportGolden.ReadFixture(entry));
        UixStateStyles exported = doc.Resolve(theme);
        UixStateStyles builtin = StyleExportGolden.Factory(entry)(theme);
        foreach (UixInteractionState state in StyleExportGolden.States)
        {
            Assert.Equal(0f, doc.Get(state).BorderWidth);
            Assert.Equal(0f, exported.Resolve(state).BorderWidth);
            Assert.Equal(0f, builtin.Resolve(state).BorderWidth);
        }
    }
}

/// <summary>
/// End to end through the real <see cref="UixStyleRegistry"/>: all fixtures of a preset registered with
/// <see cref="UixStyleLoader.RegisterAll(IEnumerable{UixStyleSource})"/> under a test prefix, resolved by name, and
/// re-resolved after a theme switch (the fixtures hold token expressions, so colours must follow the preset).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class StyleExportGoldenRegistryTests : IDisposable
{
    private const string Prefix = "golden-export.";

    public StyleExportGoldenRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static TheoryData<string> ThemeNames() => StyleExportGolden.ThemeNames();

    private static string ClassName(StyleExportGolden.Entry e) => $"{Prefix}{e.Theme}.{e.Builtin}";

    private static List<StyleExportGolden.Entry> RegisterPreset(string themeName)
    {
        List<StyleExportGolden.Entry> entries = StyleExportGolden.Entries.Where(e => e.Theme == themeName).ToList();
        Assert.Equal(7, entries.Count);
        UixStyleSource[] sources = entries
            .Select(e => new UixStyleSource(e.File, StyleExportGolden.Rename(StyleExportGolden.ReadFixture(e), ClassName(e))))
            .ToArray();

        UixStyleLoadResult result = UixStyleLoader.RegisterAll(sources);

        Assert.True(result.Errors.Count == 0,
            string.Join("\n", result.Errors.Select(err => $"{err.Source}: {err.Message}")));
        Assert.Equal(entries.Select(ClassName), result.Loaded.Select(l => l.Name));
        Assert.All(result.Loaded, l => Assert.False(l.Replaced));
        return entries;
    }

    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void RegisterAll_ThenResolveByName_MatchesBuiltIns(string themeName)
    {
        List<StyleExportGolden.Entry> entries = RegisterPreset(themeName);
        UixTheme theme = StyleExportGolden.ThemeFor(themeName);

        foreach (StyleExportGolden.Entry e in entries)
        {
            UixStateStyles byName = UixStyleRegistry.Resolve(ClassName(e), theme);
            UixStateStyles builtin = UixStyleRegistry.Resolve(e.Builtin, theme); // untouched built-in class
            UixStateStyles factory = StyleExportGolden.Factory(e)(theme);
            foreach (UixInteractionState state in StyleExportGolden.States)
            {
                Assert.Equal(factory.Resolve(state), builtin.Resolve(state)); // the registry's built-in is the factory
            }
            StyleExportGolden.AssertStyles(e, theme, builtin, byName, $"registry {ClassName(e)} vs built-in {e.Builtin}");
        }
    }

    /// <summary>
    /// Registers the dark (default preset) export and resolves the same class names under each other preset: token
    /// colours must re-resolve to that preset and still match the C# class for it. Exception: button.primary hover,
    /// whose lighten/darken direction is chosen per preset by <see cref="UixButtonStyles.HoverDarkens"/> and baked
    /// into the exported expression (dark: light on-primary text, so darken; the other presets: lighten).
    /// </summary>
    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void ThemeSwitch_ReResolvesTokenColours(string targetTheme)
    {
        List<StyleExportGolden.Entry> entries = RegisterPreset("dark");
        UixTheme dark = StyleExportGolden.ThemeFor("dark");
        UixTheme target = StyleExportGolden.ThemeFor(targetTheme);

        foreach (StyleExportGolden.Entry e in entries)
        {
            UixStateStyles underDark = UixStyleRegistry.Resolve(ClassName(e), dark);
            UixStateStyles underTarget = UixStyleRegistry.Resolve(ClassName(e), target);
            bool primary = e.Builtin == "button.primary";
            StyleExportGolden.AssertStyles(e, target, StyleExportGolden.Factory(e)(target), underTarget,
                $"dark export {e.Builtin} resolved under {targetTheme}",
                s => !(primary && s == UixInteractionState.Hover && UixButtonStyles.HoverDarkens(target.Colors.Primary, target.Colors.OnPrimary) is false));

            if (targetTheme != "dark")
            {
                // The class really re-resolved (not a cached dark result): text colours differ between presets.
                Assert.NotEqual(underDark.Normal.TextColor, underTarget.Normal.TextColor);
                Assert.NotEqual(underDark.Normal.FillTo, underTarget.Normal.FillTo);
            }
        }
    }
}
