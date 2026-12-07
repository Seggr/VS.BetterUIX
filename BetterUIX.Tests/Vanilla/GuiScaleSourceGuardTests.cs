using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Source-scan guard for the single GUI-scale source. STYLE-GUIDE §9.1 / App. A D10 (revised 2026-12-07):
/// <c>RuntimeEnv.GUIScale</c> is the one GUI-scale source, read through <c>UixElement.GuiScale</c> / <c>MainMenuUi.GuiScale</c>
/// (both via <c>UixPixel.SafeScale</c>). Reading the stored setting <c>ClientSettings.GUIScale</c> directly can disagree with the
/// runtime value (e.g. a fresh settings file's first session), so it is forbidden in every <c>.cs</c> file under
/// <c>BetterUIX/</c> and <c>BetterUIX.Controls/</c> except <c>BetterUIX/Vanilla/UixSettingsPages.cs</c> (the GUI-scale slider,
/// which edits the stored setting). Occurrences in comments (<c>//</c>, <c>///</c>, <c>/* */</c>) and in <c>&lt;c&gt;</c> doc text
/// are ignored.
/// </summary>
public sealed class GuiScaleSourceGuardTests
{
    /// <summary>Source roots scanned, relative to the repo root.</summary>
    private static readonly string[] ScannedRoots = { "BetterUIX", "BetterUIX.Controls" };

    /// <summary>Files (repo-relative, '/' separated) allowed to touch the stored setting, each with the reason.</summary>
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BetterUIX/Vanilla/UixSettingsPages.cs"] = "the GUI-scale slider reads and writes the stored setting",
    };

    private static readonly Regex StoredScaleRead = new(@"\bClientSettings\s*\.\s*GUIScale\b", RegexOptions.Compiled);
    private static readonly Regex DocCode = new(@"<c>.*?</c>", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex BlockComment = new(@"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);

    [Fact]
    public void ClientSettingsGuiScale_IsOnlyReadByTheSettingsSlider()
    {
        string root = FindRepoRoot();
        var offenders = new List<string>();
        int scanned = 0;
        foreach (string file in SourceFiles(root))
        {
            scanned++;
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (Allowed.ContainsKey(relative))
            {
                continue;
            }
            offenders.AddRange(Offenders(File.ReadAllText(file)).Select(line => $"{relative}:{line}"));
        }

        Assert.True(scanned > 50, $"Scanned only {scanned} .cs files under {string.Join(", ", ScannedRoots)}; the guard is blind.");
        Assert.True(offenders.Count == 0,
            $"{offenders.Count} direct ClientSettings.GUIScale read(s); use UixElement.GuiScale / MainMenuUi.GuiScale "
            + "(RuntimeEnv.GUIScale via UixPixel.SafeScale, STYLE-GUIDE §9.1 / D10):\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void AllowedFiles_StillContainTheStoredSettingAccess()
    {
        // Positive control: the detector must see the slider's access, or the allowlist entry is stale / the regex is blind.
        string root = FindRepoRoot();
        foreach (string relative in Allowed.Keys)
        {
            string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), $"Allowlisted file missing: {relative}");
            Assert.True(Offenders(File.ReadAllText(path)).Count > 0, $"Stale allowlist entry (no ClientSettings.GUIScale access): {relative}");
        }
    }

    [Theory]
    [InlineData("float s = ClientSettings.GUIScale;", 1)]
    [InlineData("float s = Vintagestory.Client.ClientSettings.GUIScale * 2f;", 1)]
    [InlineData("float s = ClientSettings . GUIScale;", 1)]
    [InlineData("Foo(\"x//y\", ClientSettings.GUIScale);", 1)]
    [InlineData("float s = ClientSettings.GUIScale; // see ClientSettings.GUIScale", 1)]
    [InlineData("// ClientSettings.GUIScale is the stored value", 0)]
    [InlineData("    /// Mirrors <c>ClientSettings.GUIScale</c> on change.", 0)]
    [InlineData("float s = RuntimeEnv.GUIScale; // not ClientSettings.GUIScale", 0)]
    [InlineData("/* ClientSettings.GUIScale */ float s = RuntimeEnv.GUIScale;", 0)]
    [InlineData("/*\n ClientSettings.GUIScale\n*/", 0)]
    [InlineData("float s = ClientSettings.GUIScaleOld;", 0)]
    [InlineData("float s = MyClientSettings.GUIScale;", 0)]
    public void Detector_FlagsCodeReads_AndIgnoresComments(string source, int expected)
    {
        Assert.Equal(expected, Offenders(source).Count);
    }

    /// <summary>"line: text" for every code (non-comment, non-doc) occurrence of <c>ClientSettings.GUIScale</c> in <paramref name="source"/>.</summary>
    internal static List<string> Offenders(string source)
    {
        // Blank out block comments and <c> doc text while keeping line numbers.
        string text = source.Replace("\r\n", "\n");
        text = BlockComment.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));
        text = DocCode.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));

        var hits = new List<string>();
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string code = StripLineComment(lines[i]);
            if (StoredScaleRead.IsMatch(code))
            {
                hits.Add($"{i + 1}: {lines[i].Trim()}");
            }
        }
        return hits;
    }

    /// <summary>The line up to a <c>//</c> comment that is not inside a string or char literal.</summary>
    private static string StripLineComment(string line)
    {
        bool inString = false, verbatim = false, inChar = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inString)
            {
                if (verbatim)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        i++;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                }
                else if (c == '\\')
                {
                    i++;
                }
                else if (c == '"')
                {
                    inString = false;
                }
                continue;
            }
            if (inChar)
            {
                if (c == '\\')
                {
                    i++;
                }
                else if (c == '\'')
                {
                    inChar = false;
                }
                continue;
            }
            switch (c)
            {
                case '"':
                    inString = true;
                    verbatim = i > 0 && line[i - 1] == '@' || i > 1 && line[i - 1] == '$' && line[i - 2] == '@';
                    break;
                case '\'':
                    inChar = true;
                    break;
                case '/' when i + 1 < line.Length && line[i + 1] == '/':
                    return line[..i];
            }
        }
        return line;
    }

    private static IEnumerable<string> SourceFiles(string root)
    {
        foreach (string dir in ScannedRoots)
        {
            string path = Path.Combine(root, dir);
            Assert.True(Directory.Exists(path), $"Source root missing: {path}");
            foreach (string file in Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(path, file).Replace('\\', '/');
                if (rel.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("obj/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                yield return file;
            }
        }
    }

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
}
