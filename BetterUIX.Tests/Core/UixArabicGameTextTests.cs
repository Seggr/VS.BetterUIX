using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Theme;
using BetterUIX.Tests.Vanilla;
using Newtonsoft.Json;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// Every Arabic text of the game and of BetterUIX through <see cref="UixArabicText"/>: no character is lost or added, and no letter that has
/// joined forms is left unjoined.
/// </summary>
public class UixArabicGameTextTests
{
    private const int MaxReported = 10;

    /// <summary>Bracket pairs that are mirrored; both of a pair count as the same character here.</summary>
    private const string Pairs = "()[]{}<>\u00AB\u00BB\u2039\u203A\u2264\u2265";

    /// <summary>Characters that only control joining and direction and are not drawn.</summary>
    internal static bool IsFormatCharacter(char c)
        => c is '\u061C' or '\uFEFF' or (>= '\u200B' and <= '\u200F') or (>= '\u202A' and <= '\u202E') or (>= '\u2060' and <= '\u206F');

    [GameLangFilesFact]
    public void GameTexts_NothingLost_EverythingJoined()
        => CheckFile(Path.Combine(GameLangFilesTheoryAttribute.Folder, "ar.json"), 5000);

    [Fact]
    public void OwnTexts_NothingLost_EverythingJoined()
        => CheckFile(OwnFile, 100);

    /// <summary>As in real use: the values are put in first, then the whole text is ordered.</summary>
    [Fact]
    public void OwnTexts_WithValues_NothingLost_EverythingJoined()
    {
        HashSet<char> joining = LettersWithForms();
        var problems = new List<string>();
        List<string> texts = Texts(OwnFile).Where(t => t.Contains("{0}")).ToList();
        foreach (string text in texts)
        {
            foreach (object[] values in new[]
            {
                new object[] { 12, 345 },
                new object[] { "My World (v1.22.7)", "a-b_c.vcdbs" },
                new object[] { UixArabicTextTests.Dar + " \u0644\u0627", "[" + UixArabicTextTests.Dar + "] 7%" },
                new object[] { "", " " },
            })
            {
                string shown = string.Format(text, values);
                Assert.DoesNotContain("{0}", shown);
                Check(shown, joining, problems);
            }
        }
        Assert.True(problems.Count == 0, $"{problems.Count} problems:\n{string.Join("\n", problems.Take(MaxReported))}");
        Assert.True(texts.Count >= 30, $"Only {texts.Count} texts with a value.");
    }

    internal static string OwnFile
        => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "ar.json");

    private static void CheckFile(string file, int atLeast)
    {
        HashSet<char> joining = LettersWithForms();
        var problems = new List<string>();
        int arabic = 0;
        foreach (string text in Texts(file))
        {
            Check(text, joining, problems);
            foreach (string line in text.Split('\n'))
            {
                if (UixArabicText.Contains(line))
                {
                    arabic++;
                }
                Check(line, joining, problems);
            }
        }
        Assert.True(problems.Count == 0, $"{problems.Count} problems:\n{string.Join("\n", problems.Take(MaxReported))}");
        Assert.True(arabic >= atLeast, $"Only {arabic} lines with Arabic in {file}.");
    }

    private static void Check(string text, HashSet<char> joining, List<string> problems)
    {
        string wanted = Characters(text);
        foreach (bool? rtl in new bool?[] { true, false, null })
        {
            Compare("ToVisual", () => UixArabicText.ToVisual(text, rtl), !UixArabicText.IsShaped(text));
            if (rtl is { } direction)
            {
                Compare("Map", () => UixArabicText.Map(text, direction).Text, true);
            }

            void Compare(string method, Func<string> shape, bool joined)
            {
                string context = $"{method} rtl={rtl?.ToString() ?? "null"} \"{UixArabicTextTests.Hex(text)}\"";
                string shown;
                try
                {
                    shown = shape();
                }
                catch (Exception e)
                {
                    problems.Add($"{context}: {e}");
                    return;
                }
                if (Characters(shown) != wanted)
                {
                    problems.Add($"{context}: other characters in \"{UixArabicTextTests.Hex(shown)}\"");
                }
                if (joined && shown.Any(joining.Contains))
                {
                    problems.Add($"{context}: unjoined letters in \"{UixArabicTextTests.Hex(shown)}\"");
                }
            }
        }
    }

    /// <summary>The characters of a text in a fixed order: joined forms as the letters they show, without the ones that are not drawn.</summary>
    private static string Characters(string text)
    {
        var characters = new List<char>(text.Length);
        foreach (char c in text)
        {
            if (IsFormatCharacter(c))
            {
                continue;
            }
            if (c is (>= '\uFB50' and <= '\uFBFF') or (>= '\uFE70' and <= '\uFEFC'))
            {
                characters.AddRange(c.ToString().Normalize(NormalizationForm.FormKC));
            }
            else if (c is >= '\uFC5E' and <= '\uFC63')
            {
                // A space and the two marks.
                characters.AddRange(c.ToString().Normalize(NormalizationForm.FormKD).Where(m => m != ' '));
            }
            else
            {
                int pair = Pairs.IndexOf(c);
                characters.Add(pair < 0 ? c : Pairs[pair & ~1]);
            }
        }
        characters.Sort();
        return new string(characters.ToArray());
    }

    /// <summary>The letters the joined forms stand for, from the framework's Unicode data.</summary>
    internal static HashSet<char> LettersWithForms()
    {
        var letters = new HashSet<char>();
        foreach (char form in UixArabicText.PresentationForms.Where(c => c is not (>= '\uFC5E' and <= '\uFC63')))
        {
            letters.UnionWith(form.ToString().Normalize(NormalizationForm.FormKC));
        }
        // The letters of the Arabic alphabet, whatever the table under test holds.
        letters.UnionWith("\u0621\u0622\u0623\u0624\u0625\u0626\u0627\u0628\u0629\u062A\u062B\u062C\u062D\u062E\u062F\u0630\u0631\u0632\u0633\u0634\u0635\u0636"
            + "\u0637\u0638\u0639\u063A\u0641\u0642\u0643\u0644\u0645\u0646\u0647\u0648\u0649\u064A");
        return letters;
    }

    /// <summary>All string values; comments, trailing commas and repeated keys are fine for this reader.</summary>
    internal static List<string> Texts(string file)
    {
        var texts = new List<string>();
        using var reader = new JsonTextReader(new StreamReader(file)) { DateParseHandling = DateParseHandling.None };
        while (reader.Read())
        {
            if (reader.TokenType == JsonToken.String)
            {
                texts.Add((string)reader.Value!);
            }
        }
        return texts;
    }
}
