using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Newtonsoft.Json.Linq;
using Xunit;
using Failures = BetterUIX.Tests.Theme.UixLanguageFontsTests.Failures;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The main menu labels the game translates too (Worlds, Mods, Singleplayer, Multiplayer): a language without our text shows the game's
/// (<see cref="UixLang.OwnOrGame(string, string, string)"/>), and every place that draws one asks <c>MainMenuHost</c> for it. The mod assembly
/// is not referenced here, so the call sites are checked in the source.
/// </summary>
public class MainMenuLabelTests
{
    /// <summary>MainMenuHost's property, our key, the game's key and the English text; written down here, checked against the source.</summary>
    private static readonly (string Property, string Key, string GameKey, string English)[] Labels =
    {
        ("WorldsButton", "betteruix:mainmenu-worlds", "singleplayer-worlds", "Worlds"),
        ("WorldsTitle", "betteruix:worlds-title", "singleplayer-worlds", "Worlds"),
        ("ModsTitle", "betteruix:mainmenu-mods", "mainmenu-mods", "Mods"),
        ("SingleplayerTab", "betteruix:mainmenu-tab-singleplayer", "mainmenu-sp", "Singleplayer"),
        ("MultiplayerTab", "betteruix:mainmenu-tab-multiplayer", "mainmenu-mp", "Multiplayer"),
    };

    /// <summary>The files that draw the labels, with the properties each uses.</summary>
    private static readonly Dictionary<string, string> CallSites = new(StringComparer.Ordinal)
    {
        ["MainMenuLeftPatch.cs"] = "ModsTitle,WorldsButton",
        ["ModsScreen/ModManagerLayout.cs"] = "ModsTitle",
        ["WorldsTabsPatch.cs"] = "MultiplayerTab,SingleplayerTab",
        ["WorldsWindow/GuiScreenUixWorlds.cs"] = "MultiplayerTab,SingleplayerTab,WorldsTitle",
        ["WorldsWindow/WorldEditModifyView.cs"] = "WorldsTitle",
        ["WorldsWindow/WorldEditNewWorldView.cs"] = "WorldsTitle",
        ["WorldsWindow/WorldEditView.cs"] = "WorldsTitle",
    };

    private static string Folder => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla", "MainMenu");

    /// <summary>The file without whole-line comments (which may name the labels).</summary>
    private static string Code(string path)
        => string.Join("\n", File.ReadAllLines(path).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    // ---------- Source ----------

    [Fact]
    public void Host_AsksForTheseKeys()
    {
        string code = Code(Path.Combine(Folder, "MainMenuHost.cs"));
        foreach ((string property, string key, string gameKey, string english) in Labels)
        {
            string fallback = property == "ModsTitle" ? "UixModManagerText.Title" : $"\"{english}\"";
            Assert.Contains($"public static string {property} => TextOrGame(\"{key}\", \"{gameKey}\", {fallback});", code, StringComparison.Ordinal);
        }
        Assert.Contains("string TextOrGame(string key, string gameKey, string fallback) => UixLang.OwnOrGame(key, gameKey, fallback);", code,
            StringComparison.Ordinal);
        Assert.Equal("Mods", UixModManagerText.Title);
    }

    [Fact]
    public void CallSites_UseTheHostsLabels()
    {
        foreach ((string file, string properties) in CallSites)
        {
            IEnumerable<string> used = Regex.Matches(Code(Path.Combine(Folder, file)), @"\bMainMenuHost\.(\w+)\b").Select(m => m.Groups[1].Value)
                .Where(name => Labels.Any(label => label.Property == name)).Distinct().Order(StringComparer.Ordinal);
            Assert.Equal((file, properties), (file, string.Join(",", used)));
        }
    }

    /// <summary>No main menu file but the host looks one of our keys up itself or writes the English label.</summary>
    [Fact]
    public void MainMenuFiles_NoLiteralLabel()
    {
        // T("worlds-title", ...) in the Worlds window adds the domain itself; "mainmenu-mods" without a domain is the game's own key.
        string own = string.Join("|", Labels.Select(l => l.Key).Concat(Labels.Where(l => l.Property != "ModsTitle").Select(l => l.Key["betteruix:".Length..])));
        var failures = new Failures();
        string[] files = Directory.GetFiles(Folder, "*.cs", SearchOption.AllDirectories);
        Assert.True(files.Length > CallSites.Count, $"Only {files.Length} files in {Folder}.");
        foreach (string file in files.Where(f => Path.GetFileName(f) != "MainMenuHost.cs"))
        {
            string name = Path.GetRelativePath(Folder, file);
            string code = Code(file);
            failures.Check(name + " own key", "", string.Join(" ", Regex.Matches(code, $"\"({own})\"").Select(m => m.Value)));
            // L("Mods", n) in the Worlds window is a game key with a count ("Mods: {0}").
            failures.Check(name + " literal label", "",
                string.Join(" ", Regex.Matches(code, "(?<!\\bL\\()\"(Worlds|Your Worlds|Mods|Mod Manager|Singleplayer|Multiplayer)\"").Select(m => m.Value)));
        }
        failures.AssertNone();
    }

    // ---------- The game's texts ----------

    private static JObject GameLang(string language)
        => JObject.Parse(File.ReadAllText(Path.Combine(GameLangFilesTheoryAttribute.Folder, language + ".json")));

    /// <summary>The label with the game's file of the language as the only translations (no lang file of ours).</summary>
    private static string Label(JObject game, string language, (string Property, string Key, string GameKey, string English) label)
        => UixLang.OwnOrGame(label.Key, label.GameKey, label.English, language, key => game.ContainsKey(key), key => (string?)game[key]);

    [GameLangFilesFact]
    public void EveryLanguageButEnglish_ShowsTheGamesText()
    {
        var failures = new Failures();
        string[] languages = UixLanguageFontsTests.Languages.Where(l => l != "en").ToArray();
        Assert.Equal(32, languages.Length);
        foreach (string language in languages)
        {
            JObject game = GameLang(language);
            foreach (var label in Labels)
            {
                string? translated = (string?)game[label.GameKey];
                failures.Check($"{language} lacks {label.GameKey}", false, string.IsNullOrWhiteSpace(translated));
                failures.Check($"{language} {label.Property}", translated, Label(game, language, label));
            }
        }
        failures.AssertNone();
    }

    /// <summary>A lang file the game does not offer (not in languages.json), with only one of the texts.</summary>
    [GameLangFilesFact]
    public void Romanian_MissingTexts_AreTheFallback()
    {
        JObject game = GameLang("ro");
        Assert.Equal(new[] { "mainmenu-mp" }, Labels.Select(l => l.GameKey).Distinct().Where(game.ContainsKey));
        foreach (var label in Labels)
        {
            Assert.Equal(label.GameKey == "mainmenu-mp" ? (string?)game["mainmenu-mp"] : label.English, Label(game, "ro", label));
        }
    }

    /// <summary>In English the game says "Your Worlds" and "Mod Manager"; our labels stay short.</summary>
    [GameLangFilesFact]
    public void English_KeepsOurLabels()
    {
        JObject game = GameLang("en");
        Assert.Equal(("Your Worlds", "Mod Manager"), ((string?)game["singleplayer-worlds"], (string?)game["mainmenu-mods"]));
        foreach (var label in Labels)
        {
            Assert.Equal(label.English, Label(game, "en", label));
        }
    }
}
