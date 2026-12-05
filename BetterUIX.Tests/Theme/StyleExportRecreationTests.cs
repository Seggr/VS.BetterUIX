using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;
using Xunit.Abstractions;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Exporter stress-test recreations: <c>BetterUIX.Tests/Fixtures/StyleExport/recreations/&lt;theme&gt;/k-*.json</c>, listed in
/// <c>recreations/manifest.json</c> (written by <c>playground/dev/recreate.mjs</c> from independent designer CSS). Unlike the
/// goldens these are NOT expected to match the C# classes (known exporter gaps); every fixture must still parse, load and
/// resolve. The per-field comparison with C# is a diagnostic that always passes (<see cref="StyleExportRecreationDiagnostics"/>).
/// </summary>
internal static class StyleExportRecreations
{
    public const string NoTarget = "none";

    public static readonly string[] Presets = { "dark", "ember-ash", "rustbound", "grave-moss" };

    public sealed record Entry(
        string File, string Theme, string Preset, string ThemeFile, string Target, string CSharp, string Element)
    {
        /// <summary>Fixture name (file stem), also the document <c>name</c>.</summary>
        public string Name => Path.GetFileNameWithoutExtension(File);

        public bool HasClass => Target != NoTarget;
    }

    private static readonly Lazy<IReadOnlyList<Entry>> Manifest = new(LoadManifest);

    public static string FixtureDir => Path.Combine(StyleExportGolden.FixtureDir, "recreations");

    private static IReadOnlyList<Entry> LoadManifest()
    {
        string path = Path.Combine(FixtureDir, "manifest.json");
        if (!System.IO.File.Exists(path))
        {
            throw new FileNotFoundException($"Missing recreation manifest at '{path}'.", path);
        }
        JsonNode root = JsonNode.Parse(System.IO.File.ReadAllText(path))
            ?? throw new JsonException("recreations/manifest.json is empty.");
        JsonArray fixtures = root["fixtures"]?.AsArray()
            ?? throw new JsonException("recreations/manifest.json: no 'fixtures' array.");
        static string Req(JsonNode node, string key)
            => node[key]?.GetValue<string>() ?? throw new JsonException($"recreations/manifest.json: entry without '{key}'.");
        return fixtures
            .Select(n => new Entry(Req(n!, "file"), Req(n!, "theme"), Req(n!, "preset"), Req(n!, "themeFile"),
                Req(n!, "target"), Req(n!, "csharp"), Req(n!, "element")))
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

    public static string ReadFixture(Entry entry)
    {
        string path = Path.Combine(FixtureDir, entry.File.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(System.IO.File.Exists(path), $"Missing fixture '{entry.File}' at '{path}'.");
        return System.IO.File.ReadAllText(path);
    }

    public static UixTheme LoadTheme(Entry entry) => StyleExportGolden.LoadThemeFile(entry.ThemeFile);

    /// <summary>The preset theme of a theme name (as used in the manifest).</summary>
    public static UixTheme ThemeFor(string themeName) => LoadTheme(Entries.First(e => e.Theme == themeName));
}

/// <summary>Hard checks: every recreation fixture parses, loads and resolves without error. No global state.</summary>
public class StyleExportRecreationTests
{
    public static TheoryData<string> AllFiles() => StyleExportRecreations.AllFiles();

    [Fact]
    public void Manifest_ListsEveryFixtureOnDisk_FilesExist_PresetsKnown()
    {
        IReadOnlyList<StyleExportRecreations.Entry> entries = StyleExportRecreations.Entries;
        Assert.NotEmpty(entries);
        Assert.Equal(entries.Count, entries.Select(e => e.File).Distinct().Count());
        Assert.Equal(
            StyleExportRecreations.Presets.OrderBy(t => t, StringComparer.Ordinal),
            entries.Select(e => e.Theme).Distinct().OrderBy(t => t, StringComparer.Ordinal));
        foreach (StyleExportRecreations.Entry e in entries)
        {
            Assert.Equal($"{e.Theme}/{e.Name}.json", e.File);
            Assert.True(File.Exists(Path.Combine(StyleExportRecreations.FixtureDir, e.File)), $"Missing fixture {e.File}.");
            Assert.True(File.Exists(Path.Combine(StyleExportGolden.FixtureDir, "..", "..", "..", e.ThemeFile)),
                $"{e.File}: missing theme file {e.ThemeFile}.");
        }
        string[] onDisk = Directory.GetFiles(StyleExportRecreations.FixtureDir, "*.json", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(StyleExportRecreations.FixtureDir, p).Replace('\\', '/'))
            .Where(p => p != "manifest.json")
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(entries.Select(e => e.File).OrderBy(p => p, StringComparer.Ordinal), onDisk);
    }

    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Fixture_ParsesAndLoadsWithoutErrors(string file)
    {
        StyleExportRecreations.Entry entry = StyleExportRecreations.Get(file);
        string json = StyleExportRecreations.ReadFixture(entry);

        Assert.True(UixVisualJson.TryParse(json, out UixStyleDocument? doc, out string? error), $"{file}: {error}");
        Assert.Null(error);
        Assert.NotNull(doc);
        Assert.Equal(entry.Name, doc!.Name);
        Assert.Null(doc.Base);

        var registered = new List<UixStyleDocument>();
        UixStyleLoadResult result = UixStyleLoader.RegisterAll(
            new[] { new UixStyleSource(file, json) }, registered.Add, _ => false);
        Assert.True(result.Errors.Count == 0, string.Join("\n", result.Errors.Select(e => $"{e.Source}: {e.Message}")));
        UixLoadedStyle loaded = Assert.Single(result.Loaded);
        Assert.Equal(entry.Name, loaded.Name);
        Assert.Equal(file, loaded.Source);
        Assert.False(loaded.Replaced);
        Assert.Single(registered);
    }

    /// <summary>Every colour expression of every state resolves under every preset (token names exist everywhere).</summary>
    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Fixture_ResolvesUnderEveryPreset(string file)
    {
        StyleExportRecreations.Entry entry = StyleExportRecreations.Get(file);
        UixStyleDocument doc = UixVisualJson.Parse(StyleExportRecreations.ReadFixture(entry));
        foreach (string preset in StyleExportRecreations.Presets)
        {
            UixStateStyles styles = doc.Resolve(StyleExportRecreations.ThemeFor(preset));
            foreach (UixInteractionState state in StyleExportGolden.States)
            {
                UixVisual v = styles.Resolve(state);
                Assert.True(float.IsFinite(v.FillFrom.A) && float.IsFinite(v.FillTo.A) && float.IsFinite(v.BorderColor.A)
                    && float.IsFinite(v.TextColor.A) && float.IsFinite(v.Radius) && float.IsFinite(v.Opacity),
                    $"{file} under {preset} [{state}]: non-finite value in {v}.");
            }
        }
    }
}

/// <summary>
/// DIAGNOSTIC (always passes): per recreation with a real C# style class, each state resolved against its preset is
/// compared field by field with what the C# control paints, and the dark (default-preset) export is re-resolved under
/// the other presets (portability). The diff table goes to the test output; set the environment variable
/// <c>BETTERUIX_RECREATION_DIFF</c> to a file path to also write it there. Comparison is paint-equivalent like
/// playground/dev/recreate.js: colours within 1/255 per byte (two near-transparent colours are equal), a gradient equals
/// its 180-degree-turned twin with swapped stops, the angle of solid fills and the colour of 0-width borders are ignored.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class StyleExportRecreationDiagnostics : IDisposable
{
    private readonly ITestOutputHelper output;

    public StyleExportRecreationDiagnostics(ITestOutputHelper output)
    {
        this.output = output;
        UixStyleRegistry.ResetToBuiltIns();
    }

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public sealed record FieldDiff(string Field, string Exported, string CSharp);

    /// <summary>
    /// What the C# control paints for the entry's class: the registered class, plus the control-level adjustments the
    /// manifest names (UixButton: WithSizeRadius(Md); UixAnswerButton: WithSizeRadius(UixAnswerButton.ButtonSize); the
    /// k-card UixCard: WithElevation(1, hoverLift: true)).
    /// </summary>
    internal static UixStateStyles Expected(StyleExportRecreations.Entry entry, UixTheme theme)
    {
        UixStateStyles s = UixStyleRegistry.Resolve(entry.Target, theme);
        if (entry.CSharp.StartsWith("UixButtonStyles.For(", StringComparison.Ordinal))
        {
            s = UixButtonStyles.WithSizeRadius(s, UixButtonSize.Md, theme);
        }
        else if (entry.CSharp.StartsWith("UixAnswerButton", StringComparison.Ordinal))
        {
            s = UixButtonStyles.WithSizeRadius(s, UixAnswerButton.ButtonSize, theme);
        }
        if (entry.CSharp.Contains("WithElevation(1, hoverLift: true)", StringComparison.Ordinal))
        {
            s = UixCardStyles.WithElevation(s, 1f, hoverLift: true);
        }
        return s;
    }

    private static int Byte(float v) => (int)Math.Round(Math.Clamp(v, 0f, 1f) * 255f, MidpointRounding.AwayFromZero);

    private static int ColorDelta(UixColor a, UixColor b)
    {
        if (a.A <= 0.002f && b.A <= 0.002f)
        {
            return 0;
        }
        return new[]
        {
            Math.Abs(Byte(a.R) - Byte(b.R)), Math.Abs(Byte(a.G) - Byte(b.G)), Math.Abs(Byte(a.B) - Byte(b.B)),
            Math.Abs(Byte(a.A) - Byte(b.A)),
        }.Max();
    }

    private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Hex(UixColor c) => c.ToHex();

    public static List<FieldDiff> Compare(UixVisual exported, UixVisual csharp)
    {
        var diffs = new List<FieldDiff>();
        UixColor gf = exported.FillFrom;
        UixColor gt = exported.FillTo;
        bool solidGot = ColorDelta(gf, gt) == 0;
        bool solidExp = ColorDelta(csharp.FillFrom, csharp.FillTo) == 0;
        if (!solidGot && !solidExp && Math.Abs(Math.Abs(exported.GradientAngle - csharp.GradientAngle) - 180f) < 0.5f)
        {
            (gf, gt) = (gt, gf);
        }
        void Col(string field, UixColor got, UixColor want)
        {
            int d = ColorDelta(got, want);
            if (d > 1)
            {
                diffs.Add(new FieldDiff(field, Hex(got), $"{Hex(want)} (d{d})"));
            }
        }
        Col(nameof(UixVisual.FillFrom), gf, csharp.FillFrom);
        Col(nameof(UixVisual.FillTo), gt, csharp.FillTo);
        if (!solidGot && !solidExp)
        {
            float da = Math.Abs(exported.GradientAngle - csharp.GradientAngle) % 180f;
            if (Math.Min(da, 180f - da) > 0.5f)
            {
                diffs.Add(new FieldDiff(nameof(UixVisual.GradientAngle), F(exported.GradientAngle), F(csharp.GradientAngle)));
            }
        }
        if (exported.BorderWidth > 0f || csharp.BorderWidth > 0f)
        {
            Col(nameof(UixVisual.BorderColor), exported.BorderColor, csharp.BorderColor);
        }
        void Num(string field, float got, float want, float tol)
        {
            if (Math.Abs(got - want) > tol)
            {
                diffs.Add(new FieldDiff(field, F(got), F(want)));
            }
        }
        Num(nameof(UixVisual.BorderWidth), exported.BorderWidth, csharp.BorderWidth, 0.01f);
        Col(nameof(UixVisual.TextColor), exported.TextColor, csharp.TextColor);
        Num(nameof(UixVisual.Radius), exported.Radius, csharp.Radius, 0.01f);
        Num(nameof(UixVisual.Elevation), exported.Elevation, csharp.Elevation, 0.05f);
        Num(nameof(UixVisual.OffsetY), exported.OffsetY, csharp.OffsetY, 0.01f);
        Num(nameof(UixVisual.Opacity), exported.Opacity, csharp.Opacity, 0.01f);
        return diffs;
    }

    private static string Raw(UixVisualSpec spec, string field) => field switch
    {
        nameof(UixVisual.FillFrom) => spec.FillFrom?.ToString() ?? "-",
        nameof(UixVisual.FillTo) => spec.FillTo?.ToString() ?? "-",
        nameof(UixVisual.BorderColor) => spec.BorderColor?.ToString() ?? "-",
        nameof(UixVisual.TextColor) => spec.TextColor?.ToString() ?? "-",
        nameof(UixVisual.Radius) => spec.Radius?.ToString() ?? "-",
        _ => "",
    };

    /// <summary>
    /// Known causes of the current mismatches, keyed <c>fixture-name.Field</c> (all states / presets share the cause).
    /// TODO-nnnn = tracked exporter / renderer item; "deviation" = the recreation CSS deliberately or necessarily paints
    /// something else than C# (documented in playground/dev/recreate.js); "css" = the recreation CSS itself is wrong;
    /// "new" = not tracked yet. Unlisted mismatches print as UNCLASSIFIED. Portability-only mismatches (the dark export
    /// differs under another preset although that preset's own export does not) are TODO-0191.
    /// </summary>
    private static readonly Dictionary<string, string> KnownCauses = new(StringComparer.Ordinal)
    {
        ["k-callout.BorderWidth"] = "TODO-0196", ["k-callout.BorderColor"] = "TODO-0196",
        ["k-count.BorderWidth"] = "deviation: ring shadow mapped to border; C# button.count has border 0 and UixBadges draws the ring separately",
        ["k-count.BorderColor"] = "deviation: ring shadow mapped to border; C# button.count has border 0 and UixBadges draws the ring separately",
        ["k-thumb.Elevation"] = "deviation: CSS hover elevation 2",
        ["k-ornate.FillFrom"] = "TODO-0197", ["k-ornate.FillTo"] = "TODO-0197",
        ["k-ghost.OffsetY"] = "TODO-0188",
        ["k-switch.Opacity"] = "TODO-0189", ["k-switch-on.Opacity"] = "TODO-0189",
        ["k-pill.Opacity"] = "TODO-0190", ["k-pill-on.Opacity"] = "TODO-0190",
        ["k-card.BorderColor"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-card.Elevation"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-card.OffsetY"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-sheet.BorderColor"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-sheet.Elevation"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-sheet.OffsetY"] = "deviation: CSS :active implies :hover (C# card Active = Normal)",
        ["k-cta.FillFrom"] = "deviation: CSS hard-codes the darkening hover (C# HoverDarkens per preset)",
        ["k-cta.FillTo"] = "deviation: CSS hard-codes the darkening hover (C# HoverDarkens per preset)",
        ["k-pill-on.FillFrom"] = "deviation: CSS mixes in OKLab, C# lerps sRGB (literal export: TODO-0191 under other presets)",
        ["k-pill-on.FillTo"] = "deviation: CSS mixes in OKLab, C# lerps sRGB (literal export: TODO-0191 under other presets)",
        ["k-label.Opacity"] = "new: disabled look via a sibling (.k-field:has(:disabled) .k-label) is unreachable (cf. TODO-0190)",
        ["k-tab-boxed.Radius"] = "TODO-0168 (per-corner radii)",
    };

    private static string Cause(string name, string field)
        => KnownCauses.TryGetValue($"{name}.{field}", out string? cause) ? cause : "UNCLASSIFIED";

    [Fact]
    public void Diagnostic_RecreationsVsCSharp_AndPortability()
    {
        UixStyleRegistry.ResetToBuiltIns();
        var sb = new StringBuilder();
        int compared = 0, mismatchedFields = 0, portCompared = 0, portFields = 0;
        var perField = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var perCause = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var portPerCause = new SortedDictionary<string, int>(StringComparer.Ordinal);

        sb.AppendLine("# OWN PRESET: entry | state | field | exported (expression) | C# | cause");
        var ownDiffs = new Dictionary<(string Name, string Theme, UixInteractionState State), HashSet<string>>();
        foreach (StyleExportRecreations.Entry e in StyleExportRecreations.Entries.Where(x => x.HasClass))
        {
            Assert.True(UixStyleRegistry.TryGet(e.Target, out _), $"{e.File}: target '{e.Target}' is not a registered class.");
            UixTheme theme = StyleExportRecreations.LoadTheme(e);
            UixStyleDocument doc = UixVisualJson.Parse(StyleExportRecreations.ReadFixture(e));
            UixStateStyles exported = doc.Resolve(theme);
            UixStateStyles csharp = Expected(e, theme);
            foreach (UixInteractionState state in StyleExportGolden.States)
            {
                compared++;
                List<FieldDiff> diffs = Compare(exported.Resolve(state), csharp.Resolve(state));
                ownDiffs[(e.Name, e.Theme, state)] = diffs.Select(d => d.Field).ToHashSet();
                foreach (FieldDiff d in diffs)
                {
                    mismatchedFields++;
                    perField[d.Field] = perField.GetValueOrDefault(d.Field) + 1;
                    string cause = Cause(e.Name, d.Field);
                    perCause[cause] = perCause.GetValueOrDefault(cause) + 1;
                    string raw = Raw(doc.Get(state), d.Field);
                    sb.AppendLine($"{e.File} [{e.Target}] | {state} | {d.Field} | {d.Exported}{(raw.Length > 0 ? $" ({raw})" : "")} | {d.CSharp} | {cause}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("# PORTABILITY (dark export under preset): entry | preset | state | field | exported | C# | own-preset export same field? | cause");
        foreach (StyleExportRecreations.Entry e in StyleExportRecreations.Entries.Where(x => x.HasClass && x.Theme == "dark"))
        {
            UixStyleDocument doc = UixVisualJson.Parse(StyleExportRecreations.ReadFixture(e));
            foreach (string preset in StyleExportRecreations.Presets.Where(p => p != "dark"))
            {
                UixTheme theme = StyleExportRecreations.ThemeFor(preset);
                UixStateStyles exported = doc.Resolve(theme);
                UixStateStyles csharp = Expected(e, theme);
                foreach (UixInteractionState state in StyleExportGolden.States)
                {
                    portCompared++;
                    bool hasOwn = ownDiffs.TryGetValue((e.Name, preset, state), out HashSet<string>? own);
                    foreach (FieldDiff d in Compare(exported.Resolve(state), csharp.Resolve(state)))
                    {
                        portFields++;
                        string ownNote = !hasOwn ? "no own export" : own!.Contains(d.Field) ? "own also differs" : "PORT-ONLY";
                        string cause = hasOwn && !own!.Contains(d.Field) ? "TODO-0191 (portability)" : Cause(e.Name, d.Field);
                        portPerCause[cause] = portPerCause.GetValueOrDefault(cause) + 1;
                        string raw = Raw(doc.Get(state), d.Field);
                        sb.AppendLine($"{e.Name} [{e.Target}] | {preset} | {state} | {d.Field} | {d.Exported}{(raw.Length > 0 ? $" ({raw})" : "")} | {d.CSharp} | {ownNote} | {cause}");
                    }
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine($"# SUMMARY own: {compared} entry-states compared, {mismatchedFields} field mismatches; "
            + $"by field: {string.Join(", ", perField.Select(kv => $"{kv.Key}={kv.Value}"))}");
        sb.AppendLine("#   own by cause: " + string.Join("; ", perCause.Select(kv => $"{kv.Key} = {kv.Value}")));
        sb.AppendLine($"# SUMMARY portability: {portCompared} entry-states compared, {portFields} field mismatches");
        sb.AppendLine("#   portability by cause: " + string.Join("; ", portPerCause.Select(kv => $"{kv.Key} = {kv.Value}")));

        string text = sb.ToString();
        output.WriteLine(text);
        if (Environment.GetEnvironmentVariable("BETTERUIX_RECREATION_DIFF") is { Length: > 0 } path)
        {
            File.WriteAllText(path, text);
        }
        Assert.True(compared > 0);
    }
}
