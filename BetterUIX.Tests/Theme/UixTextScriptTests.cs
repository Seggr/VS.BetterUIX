using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary><see cref="UixTextScript.LanguageOf"/>: the language whose font a text needs, told by its characters.</summary>
public class UixTextScriptTests
{
    [Theory]
    [InlineData("\uBC15\uBBF8\uB974 (mireu)", "ko")] // Hangul syllables
    [InlineData("\u1112\u1161", "ko")] // Hangul letters, combining
    [InlineData("\u3131", "ko")] // Hangul letter, stand-alone
    [InlineData("\u3072\u3089", "ja")] // hiragana
    [InlineData("x \u30AB\u30CA", "ja")] // katakana
    [InlineData("\uFF76\uFF85", "ja")] // half width katakana
    [InlineData("\u0E44\u0E17\u0E22", "th")]
    [InlineData("\u0639\u0628\u062F (dhomrrad)", "ar")]
    [InlineData("\uFEEE", "ar")] // presentation form B
    [InlineData("\uFB51", "ar")] // presentation form A
    [InlineData("\u3105\u3106", "zh-tw")] // bopomofo
    public void ScriptOfOneLanguage_BeatsAnyHint(string text, string expected)
    {
        foreach (string? hint in new[] { null, "ja", "zh-cn", "zh-tw", "ko", "de" })
        {
            Assert.Equal(expected, UixTextScript.LanguageOf(text, hint));
        }
    }

    /// <summary>Chinese characters: the hint tells which language, else Simplified Chinese.</summary>
    [Theory]
    [InlineData("ja", "ja")]
    [InlineData("zh-cn", "zh-cn")]
    [InlineData("zh-tw", "zh-tw")]
    [InlineData(" ZH-TW ", "zh-tw")]
    [InlineData("de", "zh-cn")]
    [InlineData("ko", "zh-cn")]
    [InlineData("", "zh-cn")]
    [InlineData(null, "zh-cn")]
    public void Han_FollowsTheHint(string? hint, string expected)
    {
        // The last three: two characters outside the basic plane, and a name with the middle dot.
        foreach (string text in new[] { "\u77F3\u5049\u5448", "Kerocate_\u8ECD", "\u3400", "\uF900", "\U00020000", "a \U0002A6D6 b", "\u5C3C\u30FB\u514B" })
        {
            Assert.Equal(expected, UixTextScript.LanguageOf(text, hint));
        }
    }

    [Theory]
    [InlineData("\u7FFB\u8A33\u306E", "zh-cn", "ja")]
    [InlineData("\u30AB\u7FFB", "zh-tw", "ja")]
    [InlineData("\u91D1\uAE40", "ja", "ko")]
    [InlineData("\u5C0F\u3105", "zh-cn", "zh-tw")]
    public void KanaHangulOrBopomofo_NextToHan_BeatTheHint(string text, string hint, string expected)
        => Assert.Equal(expected, UixTextScript.LanguageOf(text, hint));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Tyron 123 (x_y)")]
    [InlineData("0123")]
    [InlineData("\u0141ukasz \u1EA1 \u00DF")]
    [InlineData("\u0404\u0432\u0433\u0435\u043D\u0456\u0439")] // Cyrillic
    [InlineData("\u30FB")] // the middle dot alone
    [InlineData("\U0001F600")]
    public void NoLanguageFont_Null_WhateverTheHint(string? text)
    {
        Assert.Null(UixTextScript.LanguageOf(text));
        Assert.Null(UixTextScript.LanguageOf(text, "ja"));
    }

    /// <summary>Every shipped name outside Latin and Cyrillic is in its translator group's language; the others need no font.</summary>
    [Fact]
    public void ShippedNames_GetTheLanguageOfTheirGroup()
    {
        var foreign = new Regex(@"[\p{L}-[\u0000-\u052F\u1E00-\u1EFF]]");
        int found = 0;
        foreach (UixCreditsMovieLine line in UixCreditsMovieLayout.Lines(CreditsFiles.Data())
            .Where(l => l.Kind is UixCreditsMovieKind.Name or UixCreditsMovieKind.Credit))
        {
            string name = line.Kind == UixCreditsMovieKind.Credit ? line.Name : line.Text;
            string? expected = null;
            if (foreign.IsMatch(name))
            {
                found++;
                expected = line.Language;
                Assert.True(expected is not null, $"'{name}': its group has no language.");
            }
            string? actual = UixTextScript.LanguageOf(name, line.Language);
            Assert.True(expected == actual, $"'{name}': expected {expected ?? "null"}, got {actual ?? "null"}");
        }
        Assert.True(found >= 10, $"Only {found} names found.");
    }
}
