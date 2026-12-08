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
        var hits = new List<string>();
        string[] lines = CodeLines(source);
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

    /// <summary>The source split into lines with block comments and <c>&lt;c&gt;</c> doc text blanked (line numbers kept).</summary>
    private static string[] CodeLines(string source)
    {
        string text = source.Replace("\r\n", "\n");
        text = BlockComment.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));
        text = DocCode.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));
        return text.Split('\n');
    }

    // ---------- Raw RuntimeEnv.GUIScale reads (STYLE-GUIDE §9.1 / D10, wave 2) ----------

    /// <summary>
    /// Files (repo-relative) allowed a raw <c>RuntimeEnv.GUIScale</c> read outside <c>UixPixel.SafeScale(...)</c>. Empty: as of
    /// wave 2 every read in the tree is wrapped (UixSettingsWindow.cs:201 only falls back from its built scale to the already
    /// sanitised <c>scale</c>, it does not read the runtime value).
    /// </summary>
    private static readonly Dictionary<string, string> RawRuntimeScaleAllowed = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex RuntimeScaleRead = new(@"\bRuntimeEnv\s*\.\s*GUIScale\b", RegexOptions.Compiled);

    private static readonly Regex SafeScaleOpen =
        new(@"UixPixel\s*\.\s*SafeScale\s*\(\s*(?:Vintagestory\s*\.\s*API\s*\.\s*Config\s*\.\s*)?$", RegexOptions.Compiled);

    private static readonly Regex CloseParen = new(@"^\s*\)", RegexOptions.Compiled);

    /// <summary>
    /// "line: text" for every code occurrence of <c>RuntimeEnv.GUIScale</c> that is not the whole argument of
    /// <c>UixPixel.SafeScale(...)</c> (optionally namespace-qualified) in <paramref name="source"/>.
    /// </summary>
    internal static List<string> RawRuntimeScaleReads(string source)
    {
        var hits = new List<string>();
        string[] lines = CodeLines(source);
        for (int i = 0; i < lines.Length; i++)
        {
            string code = StripLineComment(lines[i]);
            foreach (Match m in RuntimeScaleRead.Matches(code))
            {
                bool wrapped = SafeScaleOpen.IsMatch(code[..m.Index]) && CloseParen.IsMatch(code[(m.Index + m.Length)..]);
                if (!wrapped)
                {
                    hits.Add($"{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        return hits;
    }

    [Fact]
    public void RuntimeEnvGuiScale_IsOnlyReadThroughSafeScale()
    {
        string root = FindRepoRoot();
        var offenders = new List<string>();
        int reads = 0;
        foreach (string file in SourceFiles(root))
        {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            string source = File.ReadAllText(file);
            reads += CodeLines(source).Sum(l => RuntimeScaleRead.Matches(StripLineComment(l)).Count);
            if (RawRuntimeScaleAllowed.ContainsKey(relative))
            {
                continue;
            }
            offenders.AddRange(RawRuntimeScaleReads(source).Select(line => $"{relative}:{line}"));
        }

        Assert.True(reads > 20, $"Found only {reads} RuntimeEnv.GUIScale reads; the guard is blind.");
        Assert.True(offenders.Count == 0,
            $"{offenders.Count} raw RuntimeEnv.GUIScale read(s); wrap them in UixPixel.SafeScale(...) or use UixElement.GuiScale / "
            + "MainMenuUi.GuiScale (STYLE-GUIDE §9.1 / D10):\n" + string.Join("\n", offenders));
    }

    [Theory]
    [InlineData("BetterUIX.Controls/Core/UixElement.cs", "protectedstaticfloatGuiScale=>UixPixel.SafeScale(RuntimeEnv.GUIScale);")]
    [InlineData("BetterUIX/Vanilla/MainMenu/MainMenuUi.cs", "publicstaticfloatGuiScale=>UixPixel.SafeScale(RuntimeEnv.GUIScale);")]
    public void GuiScaleSources_ReadTheRuntimeValueThroughSafeScale(string relative, string expected)
    {
        string path = Path.Combine(FindRepoRoot(), relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), $"Missing {relative}");
        Assert.Contains(expected, Regex.Replace(File.ReadAllText(path), @"\s+", ""));
    }

    [Theory]
    [InlineData("float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);", 0)]
    [InlineData("float s = UixPixel.SafeScale( RuntimeEnv.GUIScale );", 0)]
    [InlineData("float s = UixPixel.SafeScale(Vintagestory.API.Config.RuntimeEnv.GUIScale);", 0)]
    [InlineData("float s = RuntimeEnv.GUIScale;", 1)]
    [InlineData("float s = Vintagestory.API.Config.RuntimeEnv.GUIScale;", 1)]
    [InlineData("float s = RuntimeEnv.GUIScale > 0 ? RuntimeEnv.GUIScale : 1f;", 2)]
    [InlineData("float s = UixPixel.SafeScale(RuntimeEnv.GUIScale * 2f);", 1)]
    [InlineData("float s = Math.Max(1f, UixPixel.SafeScale(RuntimeEnv.GUIScale)) * RuntimeEnv.GUIScale;", 1)]
    [InlineData("float s = MathF.Max(RuntimeEnv.GUIScale, 1f);", 1)]
    [InlineData("// float s = RuntimeEnv.GUIScale;", 0)]
    [InlineData("    /// Reads <c>RuntimeEnv.GUIScale</c> each frame.", 0)]
    [InlineData("/* RuntimeEnv.GUIScale */ float s = 1f;", 0)]
    [InlineData("float s = RuntimeEnv.GUIScaleOld;", 0)]
    public void RawRuntimeScaleDetector_FlagsUnwrappedReads(string source, int expected)
    {
        Assert.Equal(expected, RawRuntimeScaleReads(source).Count);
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
