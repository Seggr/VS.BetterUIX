using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Newtonsoft.Json;
using Xunit;
using Failures = BetterUIX.Tests.Theme.UixLanguageFontsTests.Failures;

namespace BetterUIX.Tests.Core;

/// <summary>
/// Our own lang files on the main menu (<see cref="UixLangFiles"/>), the lookup order with and without the game's translations
/// (<see cref="UixLang.Find"/>), and the shipped files themselves: same keys and placeholders in every language.
/// </summary>
public sealed class UixLangFilesTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "betteruix-lang-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> warnings = new();

    public UixLangFilesTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string RepoFolder => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang");

    private UixLangFiles Files() => new("betteruix", folder, warnings.Add);

    private void Write(string language, string json, Encoding? encoding = null)
        => File.WriteAllText(Path.Combine(folder, language + ".json"), json, encoding ?? new UTF8Encoding(false));

    // ---------- Reading ----------

    [Fact]
    public void Get_TextOfTheLanguage_Unformatted()
    {
        Write("de", "{ \"worlds-play\": \"Spielen\", \"settings-noresults\": \"Nichts passt zu \\\"{0}\\\".\", \"betteruix:full\": \"voll\", \"game:other\": \"x\" }");
        UixLangFiles files = Files();
        Assert.Equal("Spielen", files.Get("de", "betteruix:worlds-play"));
        Assert.Equal("Nichts passt zu \"{0}\".", files.Get("de", "betteruix:settings-noresults"));
        Assert.Equal("voll", files.Get("de", "betteruix:full"));
        Assert.Null(files.Get("de", "betteruix:missing"));
        Assert.Null(files.Get("de", "game:other"));
        Assert.Null(files.Get("de", "worlds-play"));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Get_AsLenientAsTheGame_CommentsTrailingCommaByteOrderMarkAndDoubleKeys()
    {
        Write("fr", "{\n // comment\n /* more */ \"a\": \"1\",\n \"b\": null, \"a\": \"2\",\n}", new UTF8Encoding(true));
        UixLangFiles files = Files();
        Assert.Equal("2", files.Get("fr", "betteruix:a"));
        Assert.Null(files.Get("fr", "betteruix:b"));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Get_ReadsEachLanguageOnce_AndFollowsTheLanguage()
    {
        Write("de", "{ \"a\": \"Deutsch\" }");
        Write("tr", "{ \"a\": \"Turkce\" }");
        UixLangFiles files = Files();
        Assert.Equal("Deutsch", files.Get("de", "betteruix:a"));
        Write("de", "{ \"a\": \"neu\" }");
        Assert.Equal("Turkce", files.Get("tr", "betteruix:a"));
        Assert.Equal("Deutsch", files.Get("de", "betteruix:a"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("xx")]
    [InlineData("../de")]
    [InlineData("a\0b")]
    public void Get_UnknownLanguage_Null(string? language)
    {
        Write("en", "{ \"a\": \"1\" }");
        Assert.Null(Files().Get(language, "betteruix:a"));
    }

    [Theory]
    [InlineData("{ \"a\": ")]
    [InlineData("[1, 2]")]
    public void Get_BrokenFile_NoTexts_OneWarningNamesIt_OthersStillWork(string json)
    {
        Write("de", json);
        Write("en", "{ \"a\": \"1\" }");
        UixLangFiles files = Files();
        for (int i = 0; i < 3; i++)
        {
            Assert.Null(files.Get("de", "betteruix:a"));
        }
        Assert.Equal("1", files.Get("en", "betteruix:a"));
        Assert.Contains("'de'", Assert.Single(warnings));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("C:/no/such/folder")]
    public void Get_NoFolder_OneWarningForAllLanguages(string? missing)
    {
        var files = new UixLangFiles("betteruix", missing, warnings.Add);
        Assert.Null(files.Get("de", "betteruix:a"));
        Assert.Null(files.Get("en", "betteruix:a"));
        Assert.Single(warnings);
    }

    [Fact]
    public void Get_ThrowingLog_StillNoException()
        => Assert.Null(new UixLangFiles("betteruix", null, _ => throw new InvalidOperationException("log")).Get("de", "betteruix:a"));

    // ---------- Order ----------

    private const string Key = "betteruix:worlds-title";
    private const string GameKey = "singleplayer-worlds";

    /// <summary>The live lookups with the game's part given: <paramref name="game"/> in the loaded language, <paramref name="gameEnglish"/> in English.</summary>
    private UixLangSources Sources(string language, Dictionary<string, string> game, Dictionary<string, string>? gameEnglish = null)
    {
        UixLangFiles files = Files();
        return new UixLangSources(k => game.GetValueOrDefault(k), k => files.Get(language, k), k => gameEnglish?.GetValueOrDefault(k), k => files.Get("en", k));
    }

    [Fact]
    public void Find_MainMenu_OwnText_BeforeTheGamesLabelAndEnglish()
    {
        Write("de", "{ \"worlds-title\": \"Welten\" }");
        Write("en", "{ \"worlds-title\": \"Worlds!\" }");
        var game = new Dictionary<string, string> { [GameKey] = "Deine Welten" };
        Assert.Equal("Welten", UixLang.Find(Key, null, "Worlds", Sources("de", game)));
        Assert.Equal("Welten", UixLang.Find(Key, GameKey, "Worlds", Sources("de", game)));
    }

    [Fact]
    public void Find_MainMenu_LanguageWithoutOwnText_GameLabel_ElseEnglishFile_ElseFallback()
    {
        Write("en", "{ \"worlds-title\": \"Worlds!\" }");
        var game = new Dictionary<string, string> { [GameKey] = "Deine Welten" };
        Assert.Equal("Deine Welten", UixLang.Find(Key, GameKey, "Worlds", Sources("de", game)));
        Assert.Equal("Worlds!", UixLang.Find(Key, null, "Worlds", Sources("de", game)));
        Assert.Equal("Worlds!", UixLang.Find(Key, GameKey, "Worlds", Sources("de", new())));
        Assert.Equal("Coded", UixLang.Find("betteruix:unknown", null, "Coded", Sources("de", game)));
        Assert.Equal("Coded", UixLang.Find("unknown", null, "Coded", Sources("de", game)));
    }

    [Fact]
    public void Find_InAWorld_TheGamesText_AlsoAnotherModsOverride_Wins()
    {
        Write("de", "{ \"worlds-title\": \"Welten\" }");
        Write("en", "{ \"worlds-title\": \"Worlds!\" }");
        Assert.Equal("Override", UixLang.Find(Key, GameKey, "Worlds", Sources("de", new() { [Key] = "Override", [GameKey] = "Deine Welten" })));
        // English overridden by another mod: only where the language has no text at all.
        var english = new Dictionary<string, string> { [Key] = "English override" };
        Assert.Equal("Welten", UixLang.Find(Key, null, "Worlds", Sources("de", new(), english)));
        Assert.Equal("English override", UixLang.Find(Key, null, "Worlds", Sources("eo", new(), english)));
    }

    [Fact]
    public void Find_FailingSources_AreSkipped_EmptyKeyIsTheFallback()
    {
        static string? Fail(string key) => throw new KeyNotFoundException(key);
        Assert.Equal("own", UixLang.Find(Key, GameKey, "x", new UixLangSources(Fail, _ => "own")));
        Assert.Equal("x", UixLang.Find(Key, GameKey, "x", new UixLangSources(Fail, Fail, Fail, Fail)));
        Assert.Equal("x", UixLang.Find("", GameKey, "x", new UixLangSources(_ => "wrong")));
        Assert.Throws<ArgumentNullException>(() => UixLang.Find(Key, null, "x", null!));
    }

    [Fact]
    public void Find_PlaceholdersStayForTheCaller()
    {
        Write("de", "{ \"worlds-count-worlds\": \"{0} Welten\" }");
        string template = UixLang.Find("betteruix:worlds-count-worlds", null, "{0} worlds", Sources("de", new()));
        Assert.Equal("{0} Welten", template);
        Assert.Equal("3 Welten", string.Format(template, 3));
    }

    // ---------- The mod's side (not referenced here: checked in the source) ----------

    /// <summary>A direct <c>Lang.Get</c> of our key shows the bare key on the main menu before the first world.</summary>
    [Fact]
    public void MainMenuAndSettings_AskForOurKeysThroughUixLang()
    {
        string vanilla = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla");
        string[] files = Directory.GetFiles(Path.Combine(vanilla, "MainMenu"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(vanilla, "UixSettings*.cs")).ToArray();
        Assert.True(files.Length > 50, $"Only {files.Length} files.");
        var failures = new Failures();
        foreach (string file in files)
        {
            failures.Check(Path.GetFileName(file), "", string.Join(" ",
                Regex.Matches(File.ReadAllText(file), @"(?:\bLang\.\w+|\bHelp|(?<!\.)\bL)\(""betteruix:[^""]*""").Select(m => m.Value)));
        }
        failures.AssertNone();
        Assert.Contains("            UseOwnLangFiles();", File.ReadAllText(Path.Combine(vanilla, "MainMenu", "MainMenuHost.cs")));
    }

    /// <summary>The mod's sources without the showcase (its demo texts stay English).</summary>
    private static IEnumerable<(string Name, string Text)> ModSources()
    {
        string mod = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX");
        string[] skipped = { "bin", "obj", "Showcase" };
        foreach (string file in Directory.GetFiles(mod, "*.cs", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(mod, file);
            if (!skipped.Contains(relative.Split(Path.DirectorySeparatorChar)[0]))
            {
                yield return (relative, File.ReadAllText(file));
            }
        }
    }

    /// <summary>
    /// Every text the mod looks up with an English fallback in the source has its key in en.json with the same English text; a new label
    /// thus needs a key, and <see cref="ShippedFiles_EveryKeyIsInEnglish_WithTheSamePlaceholders_AndFormats"/> then its 32 translations.
    /// </summary>
    [Fact]
    public void ModSource_EveryKeyWithAFallback_IsInEnglish_WithTheSameText()
    {
        var lookup = new Regex(@"\b(?:L|T|Text|TextOrGame)\(\s*""(?:betteruix:)?(?<key>[a-z][\w-]*)"",\s*(?:""(?<game>[^""]*)"",\s*)?""(?<text>(?:[^""\\]|\\.)*)""");
        Dictionary<string, string> english = Shipped("en");
        var failures = new Failures();
        int found = 0;
        foreach ((string name, string source) in ModSources())
        {
            string prefix = Path.GetFileName(name) == "UixSpawnerDialog.cs" ? "spawner-" : "";
            foreach (Match m in lookup.Matches(source))
            {
                string key = prefix + m.Groups["key"].Value;
                if (key == "mainmenu-mods")
                {
                    continue; // its fallback is UixModManagerText.Title: MainMenuLabelTests
                }
                found++;
                failures.Check($"{name} {key}", JsonConvert.DeserializeObject<string>("\"" + m.Groups["text"].Value + "\""), english.GetValueOrDefault(key));
            }
        }
        failures.AssertNone();
        Assert.True(found > 250, $"Only {found} texts found.");
    }

    /// <summary>No label, button or line of the mod's windows is a literal: it goes through a lang key.</summary>
    [Fact]
    public void ModSource_NoLiteralTextInLabelsAndButtons()
    {
        var literal = new Regex(@"\.Add(?:Uix(?:Button|TextButton|Label)|DynamicText|StaticText)\(\s*\$?""[^""]*[A-Za-z]{2}[^""]*""");
        var failures = new Failures();
        foreach ((string name, string source) in ModSources())
        {
            failures.Check(name, "", string.Join(" ", literal.Matches(source).Select(m => m.Value)));
        }
        failures.AssertNone();
    }

    /// <summary>The status line, badges and the library's texts: defaults in constants, so compared with en.json here.</summary>
    [Fact]
    public void ShippedEnglish_IsTheModManagersDefaultText()
    {
        Dictionary<string, string> english = Shipped("en");
        UixModStatusTexts status = UixModStatusTexts.English;
        Assert.Equal(status, new UixModStatusTexts(english["modsscreen-status-enabled"], english["modsscreen-status-update"],
            english["modsscreen-status-updates"], english["modsscreen-status-applied"]));
        Assert.Equal(UixModManagerText.CoreBadge, english["modsscreen-badge-core"]);
        Assert.Equal(UixModManagerText.UpdateBadge, english["modsscreen-badge-update"]);
        Assert.Equal(UixModManagerText.UpdatingBadge, english["modsscreen-badge-updating"]);
        Assert.Equal(UixModManagerText.ViewingApplied, english["modsscreen-viewing-applied"]);
        Assert.Equal(UixModManagerText.ViewingOther, english["modsscreen-viewing-other"]);
        Assert.Equal(UixModManagerText.ViewingUnnamed, english["modsscreen-viewing-unnamed"]);
        Assert.Equal(UixThemePresets.Default.Label, english["setting-theme-default"]);
    }

    // ---------- The shipped files ----------

    private static Dictionary<string, string> Shipped(string language)
        => JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(RepoFolder, language + ".json")))!;

    /// <summary>Developer notes that keep parallel edits apart; no text.</summary>
    private static bool IsMarker(string key) => key.Contains("--", StringComparison.Ordinal);

    /// <summary>Left out of the other languages on purpose: product names, a layout template and the showcase's demo texts.</summary>
    private const string EnglishOnly = "settings-section-betteruix settings-komet-page settings-modsettings-source titlecard-showcase-title "
        + "titlecard-showcase-subtitle api-demo-toast-title api-demo-toast-body api-demo-clicked";

    private static string Placeholders(string text) => string.Join(" ", Regex.Matches(text, @"\{[^}]*\}").Select(m => m.Value).Distinct().Order(StringComparer.Ordinal));

    [Fact]
    public void ShippedFiles_AreTheGamesLanguages()
        => Assert.Equal(UixLanguageFontsTests.Languages.Order(StringComparer.Ordinal),
            Directory.GetFiles(RepoFolder, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal));

    [Fact]
    public void ShippedFiles_EveryKeyIsInEnglish_WithTheSamePlaceholders_AndFormats()
    {
        Dictionary<string, string> english = Shipped("en");
        var failures = new Failures();
        object[] args = Enumerable.Range(0, 10).Select(i => (object)i).ToArray();
        foreach (string language in UixLanguageFontsTests.Languages)
        {
            Dictionary<string, string> texts = Shipped(language);
            failures.Check(language + " keys not translated", language == "en" ? "" : EnglishOnly, string.Join(" ", english.Keys.Where(k => !IsMarker(k) && !texts.ContainsKey(k))));
            foreach ((string key, string text) in texts)
            {
                failures.Check($"{language} {key} in en.json", true, english.ContainsKey(key));
                failures.Check($"{language} {key} is blank", false, string.IsNullOrWhiteSpace(text));
                if (english.TryGetValue(key, out string? source))
                {
                    failures.Check($"{language} {key} placeholders", Placeholders(source), Placeholders(text));
                }
                failures.Check($"{language} {key} formats", null, Record.Exception(() => string.Format(text, args))?.Message);
            }
        }
        failures.AssertNone();
    }

    /// <summary>The order of en.json and no byte order mark, so the files stay comparable.</summary>
    [Fact]
    public void ShippedFiles_SameKeyOrder_NoByteOrderMark()
    {
        string[] english = Shipped("en").Keys.ToArray();
        var failures = new Failures();
        foreach (string language in UixLanguageFontsTests.Languages)
        {
            string[] keys = Shipped(language).Keys.ToArray();
            failures.Check(language + " order", string.Join(" ", english.Intersect(keys)), string.Join(" ", keys));
            failures.Check(language + " byte order mark", false, File.ReadAllBytes(Path.Combine(RepoFolder, language + ".json")).AsSpan().StartsWith(Encoding.UTF8.Preamble));
        }
        failures.AssertNone();
    }

    [Fact]
    public void ShippedFiles_ReadThroughUixLangFiles()
    {
        var files = new UixLangFiles("betteruix", RepoFolder, warnings.Add);
        var failures = new Failures();
        foreach (string language in UixLanguageFontsTests.Languages)
        {
            foreach ((string key, string text) in Shipped(language))
            {
                failures.Check($"{language} {key}", text, files.Get(language, "betteruix:" + key));
            }
        }
        failures.AssertNone();
        Assert.Empty(warnings);
    }
}
