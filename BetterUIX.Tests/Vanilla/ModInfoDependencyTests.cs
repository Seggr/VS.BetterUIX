using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Guards BetterUIX/modinfo.json: the mod id, the <c>game</c> dependency, the <c>bettermods</c> dependency (at least 1.2.7, the oldest
/// BetterMods the required contracts target) and, when present, the BetterMods early-load block (<c>"betterMods": { "earlyLoad",
/// "earlyUnload" }</c>), whose named entry points must exist as public static parameterless methods. The test project does not
/// reference the mod assembly, so the entry points are checked in the BetterUIX source text.
/// </summary>
public class ModInfoDependencyTests
{
    private static readonly Version MinBetterMods = new(1, 2, 7);

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private static string ModInfoPath => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "modinfo.json");

    private static JsonDocument LoadModInfo()
    {
        string path = ModInfoPath;
        Assert.True(File.Exists(path), $"Missing BetterUIX/modinfo.json at '{path}'.");
        return JsonDocument.Parse(File.ReadAllText(path), JsonOptions);
    }

    /// <summary>The game reads modinfo keys case-insensitively, so the test does too.</summary>
    private static bool TryGet(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty p in obj.EnumerateObject())
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = p.Value;
                    return true;
                }
            }
        }
        value = default;
        return false;
    }

    private static JsonElement Dependencies(JsonDocument doc)
    {
        Assert.True(TryGet(doc.RootElement, "dependencies", out JsonElement deps), "modinfo.json has no 'dependencies' object.");
        Assert.Equal(JsonValueKind.Object, deps.ValueKind);
        return deps;
    }

    /// <summary>"1.2.7", "1.2.7-rc.1" and "1.2.7+build" all parse as 1.2.7; a missing build part counts as 0.</summary>
    internal static Version ParseModVersion(string text)
    {
        string core = text.Trim().Split('-', '+')[0];
        Assert.True(Version.TryParse(core, out Version? v), $"'{text}' is not a version.");
        return new Version(v!.Major, v.Minor, Math.Max(v.Build, 0));
    }

    [Fact]
    public void ModId_IsBetterUix()
    {
        using JsonDocument doc = LoadModInfo();
        Assert.True(TryGet(doc.RootElement, "modid", out JsonElement modid), "modinfo.json has no 'modid'.");
        Assert.Equal("betteruix", modid.GetString());
    }

    [Fact]
    public void Dependencies_NameTheGame()
    {
        using JsonDocument doc = LoadModInfo();
        Assert.True(TryGet(Dependencies(doc), "game", out JsonElement game), "modinfo.json dependencies has no 'game' entry.");
        Assert.Equal(JsonValueKind.String, game.ValueKind);
    }

    [Fact]
    public void Dependencies_BetterMods_AtLeast_1_2_7()
    {
        using JsonDocument doc = LoadModInfo();
        Assert.True(TryGet(Dependencies(doc), "bettermods", out JsonElement bm), "modinfo.json dependencies has no 'bettermods' entry.");
        Assert.Equal(JsonValueKind.String, bm.ValueKind);
        Version v = ParseModVersion(bm.GetString()!);
        Assert.True(v >= MinBetterMods, $"dependencies.bettermods is {v}, expected >= {MinBetterMods}.");
    }

    [Theory]
    [InlineData("1.2.7", 1, 2, 7)]
    [InlineData("1.2.8-rc.1", 1, 2, 8)]
    [InlineData("1.3", 1, 3, 0)]
    public void ParseModVersion_HandlesSuffixesAndShortForms(string text, int major, int minor, int build)
        => Assert.Equal(new Version(major, minor, build), ParseModVersion(text));

    public static TheoryData<string> EarlyEntryKeys => new() { "earlyLoad", "earlyUnload" };

    /// <summary>
    /// Each early-load name in modinfo's <c>betterMods</c> block ("Namespace.Type.Method") resolves to a <c>public static</c>
    /// parameterless method of that type in the BetterUIX source. Passes trivially when the block or the key is absent.
    /// </summary>
    [Theory]
    [MemberData(nameof(EarlyEntryKeys))]
    public void BetterModsEarlyEntry_IsPublicStaticMethodInSource(string key)
    {
        string? qualified;
        using (JsonDocument doc = LoadModInfo())
        {
            if (!TryGet(doc.RootElement, "betterMods", out JsonElement block) || !TryGet(block, key, out JsonElement name))
            {
                return;
            }
            Assert.Equal(JsonValueKind.String, name.ValueKind);
            qualified = name.GetString();
        }

        Assert.False(string.IsNullOrWhiteSpace(qualified), $"betterMods.{key} is empty.");
        string[] parts = qualified!.Split('.');
        Assert.True(parts.Length >= 3, $"betterMods.{key} '{qualified}' is not 'Namespace.Type.Method'.");
        string method = parts[^1];
        string type = parts[^2];
        string ns = string.Join('.', parts[..^2]);

        string srcDir = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX");
        var nsDecl = new Regex(@"\bnamespace\s+" + Regex.Escape(ns) + @"\s*[;{]");
        var typeDecl = new Regex(@"\bclass\s+" + Regex.Escape(type) + @"\b");
        var methodDecl = new Regex(@"\bpublic\s+static\s+(?:\w+\s+)*?[\w.<>\[\]?]+\s+" + Regex.Escape(method) + @"\s*\(\s*\)");

        List<string> typeFiles = Directory.EnumerateFiles(srcDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(srcDir, f))
            .Where(f =>
            {
                string text = File.ReadAllText(f);
                return nsDecl.IsMatch(text) && typeDecl.IsMatch(text);
            })
            .ToList();

        Assert.True(typeFiles.Count > 0, $"betterMods.{key}: no source file under BetterUIX/ declares class {type} in namespace {ns}.");
        Assert.True(typeFiles.Any(f => methodDecl.IsMatch(File.ReadAllText(f))),
            $"betterMods.{key}: {ns}.{type} has no 'public static ... {method}()' declaration (checked {string.Join(", ", typeFiles.Select(Path.GetFileName))}).");
    }

    private static bool IsBuildOutput(string root, string file)
    {
        string[] segments = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(s => s.Equals("bin", StringComparison.OrdinalIgnoreCase) || s.Equals("obj", StringComparison.OrdinalIgnoreCase));
    }
}
