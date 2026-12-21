using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Newtonsoft.Json;
using Xunit;
using Failures = BetterUIX.Tests.Theme.UixLanguageFontsTests.Failures;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCreditsLineBreak"/>: where translated credits break. Widths in the cases: a full-width character is 1, any other 0.55, a
/// combining mark 0. Expected lines are joined with "|".
/// </summary>
public class UixCreditsLineBreakTests
{
    private static bool IsMark(Rune r)
        => Rune.GetUnicodeCategory(r) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    private static float Measure(string text)
        => text.EnumerateRunes().Sum(r => IsMark(r) ? 0f : r.Value >= 0x2E80 && r.Value is not (>= 0xFF61 and <= 0xFFDC) ? 1f : 0.55f);

    private static string Lines(string? text, float width) => string.Join("|", UixCreditsLineBreak.Wrap(text, width, Measure));

    private static string NoSpaces(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));

    [Theory]
    [InlineData("プログラミング、アート", 10f, "プログラミング、|アート")]
    [InlineData("プログラミング，アート", 10f, "プログラミング，|アート")]
    [InlineData("プログラミング・アート", 10f, "プログラミング・|アート")]
    [InlineData("プログラミング,アート", 10f, "プログラミング,|アート")]
    [InlineData("プログラミング/アート", 10f, "プログラミング/|アート")]
    [InlineData("プログラミング アート", 10f, "プログラミング|アート")]
    [InlineData("プログラミング・キャラクター・アート", 9f, "プログラミング・|キャラクター・|アート")] // two lines would do, inside a word
    [InlineData("アイウエオ、カキ", 5.5f, "アイウエオ、|カキ")] // the comma's blank half hangs over the edge
    public void BreaksAfterASeparator_RatherThanInsideAWord(string text, float width, string expected) => Assert.Equal(expected, Lines(text, width));

    /// <summary>Six words of 5 and a dot: 4 lines at least, 6 when only broken at the dots. That is too many, so one word is cut.</summary>
    [Fact]
    public void Separators_CostAtMostOneMoreLineThanNeeded()
    {
        string[] lines = Lines("アイウエオ・カキクケコ・サシスセソ・タチツテト・ナニヌネノ・ハヒフヘホ", 9f).Split('|');
        Assert.Equal(5, lines.Length);
        Assert.Single(lines.SkipLast(1), l => !l.EndsWith('・'));
    }

    [Theory]
    [InlineData("アイウエデータ", 5f, "アイウエ|データ")]
    [InlineData("スクリーンショット", 6f, "スクリーン|ショット")] // small yo
    [InlineData("アイウエカッタ", 5f, "アイウエ|カッタ")] // small tsu
    [InlineData("アイウエカ\u3099キク", 5f, "アイウエカ\u3099|キク")] // combining voiced mark
    [InlineData("アイウエオ」カキ", 5f, "アイウエ|オ」カキ")]
    [InlineData("アイウエオ）カキ", 5f, "アイウエ|オ）カキ")]
    [InlineData("アイウエオ。カキ", 5f, "アイウエ|オ。カキ")]
    [InlineData("アイウエ（オカ", 5f, "アイウエ|（オカ")]
    [InlineData("アイウエ「オカ", 5f, "アイウエ|「オカ")]
    [InlineData("กกกกกะกก", 2.8f, "กกกก|กะกก")]
    [InlineData("กกกกกำกก", 2.8f, "กกกก|กำกก")]
    [InlineData("กกกกกๆกก", 2.8f, "กกกก|กๆกก")]
    [InlineData("กกกกก\u0E49กก", 2.8f, "กกกกก\u0E49|กก")] // tone mark
    [InlineData("กกกกเกก", 2.8f, "กกกก|เกก")]
    [InlineData("กกกกไกก", 2.8f, "กกกก|ไกก")]
    public void ForbiddenStartsAndEnds(string text, float width, string expected) => Assert.Equal(expected, Lines(text, width));

    /// <summary>A space does not make a sign or closing punctuation a line start (Thai also writes ๆ after a space).</summary>
    [Theory]
    [InlineData("กกกก ๆกกก", 2.8f)]
    [InlineData("アイウエ /カキク", 5f)]
    [InlineData("アイウエ ）カキク", 5f)]
    [InlineData("Lygių statyba / dizainas", 7.8f)] // "Lygių|statyba /|dizainas"
    public void ForbiddenStarts_AlsoAfterASpace(string text, float width)
    {
        const string Forbidden = "ๆ/）";
        Assert.Contains(UixCreditsMovieLayout.Wrap(text, width, Measure), l => Forbidden.Contains(l[0])); // what word wrap alone does
        string[] lines = Lines(text, width).Split('|');
        Assert.True(lines.Length > 1);
        Assert.All(lines, l => Assert.DoesNotContain(l[0], Forbidden));
    }

    [Theory]
    [InlineData("プログラマー", 5f, "プログラ|マー")]
    [InlineData("アイウエオカ", 5f, "アイウエ|オカ")]
    [InlineData("アイウエオ（カ）", 6f, "アイウエ|オ（カ）")] // brackets do not count
    [InlineData("กกกกกก", 2.8f, "กกกก|กก")]
    public void NoLineWithASingleVisibleCharacter(string text, float width, string expected) => Assert.Equal(expected, Lines(text, width));

    [Theory]
    [InlineData("MOD APIドキュメント", 7f, "MOD APIドキュ|メント")]
    [InlineData("新規MOD API", 4f, "新規|MOD API")]
    [InlineData("One Flower、木のテクスチャ", 7f, "One Flower、|木のテクスチャ")]
    [InlineData("One Flower木材", 5.4f, "One|Flower木材")] // no other place
    public void LatinPair_StaysTogether_WhileThereIsAnotherBreak(string text, float width, string expected) => Assert.Equal(expected, Lines(text, width));

    [Theory]
    [InlineData("Produktion, Community und Support")]
    [InlineData("Web- und Gameplay-Entwickler, Systeme")]
    [InlineData("Программирование игрового процесса, системы")]
    [InlineData("  Models,\ttextures \n animation ")]
    public void WordsThatFit_WrapAsWords(string text)
    {
        foreach (float width in new[] { 11.1f, 12f, 13f, 17.5f, 40f })
        {
            Assert.Equal(UixCreditsMovieLayout.Wrap(text, width, Measure), UixCreditsLineBreak.Wrap(text, width, Measure));
        }
    }

    [Theory]
    [InlineData("Programming/documentation", 8f, "Programming/|documentation")]
    [InlineData("Community-Betreuung", 8f, "Community-|Betreuung")]
    [InlineData("Web Programming/documentation", 8f, "Web|Programming/|documentation")]
    [InlineData("abcdefghij", 2.8f, "abcde|fghij")]
    public void LatinWordWiderThanTheLine_BreaksAfterSlashOrHyphenFirst(string text, float width, string expected) => Assert.Equal(expected, Lines(text, width));

    [Fact]
    public void SurrogatePairs_StayWhole()
        => Assert.Equal("\U00020000\U00020001\U00020002\U00020003|\U00020004\U00020005", Lines("\U00020000\U00020001\U00020002\U00020003\U00020004\U00020005", 4f));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n ")]
    public void Empty_NoLines(string? text) => Assert.Empty(UixCreditsLineBreak.Wrap(text, 10f, Measure));

    [Theory]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(0.1f)]
    [InlineData(1f)]
    [InlineData(1.2f)]
    [InlineData(float.NaN)]
    public void TooNarrow_Ends_LosesNoText(float width)
    {
        foreach (string text in new[] { "プログラマー、（アート）", "MOD API ドキュメント", "กำลังเล่น ๆ", "Web Programming/docs", "\U00020000\U00020001ー", "x", "（" })
        {
            IReadOnlyList<string> lines = UixCreditsLineBreak.Wrap(text, width, Measure);
            Assert.Equal(NoSpaces(text), NoSpaces(string.Concat(lines)));
            Assert.All(lines, l => Assert.NotEqual("", l));
        }
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixCreditsLineBreak.Wrap("a", 10f, null!));
        Assert.Throws<ArgumentNullException>(() => UixCreditsLineBreak.VisibleCount(null!));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("、・ /（）", 0)]
    [InlineData("（ア）", 1)]
    [InlineData("マー", 2)]
    [InlineData("カ\u3099", 1)]
    [InlineData("กำ", 1)]
    [InlineData("กะ", 1)]
    [InlineData("ก\u0E49ก", 2)]
    [InlineData("A b2", 3)]
    [InlineData("\U00020000", 1)]
    public void VisibleCount_LettersWithTheirMarks_NoPunctuationOrSpaces(string text, int expected) => Assert.Equal(expected, UixCreditsLineBreak.VisibleCount(text));

    // Written out here, not taken from the class: what no line of a shipped text may start or end with.
    private const string NoStart = "、。，．・：；？！）］｝」』】〉》〕ーｰ々ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ,.:;!?)]}%/ะาำๅๆฯ";
    private const string NoEnd = "（［｛「『【〈《〔([{เแโใไ";

    [Fact]
    public void ShippedTexts_EveryLanguage_KeepTheText_AndTheRules()
    {
        var failures = new Failures();
        foreach (string language in UixLanguageFontsTests.Languages)
        {
            var texts = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(UixCreditsTextsTests.LangFolder, language + ".json")))!;
            foreach ((string key, string text) in texts.Where(p => p.Key.StartsWith("credits-", StringComparison.Ordinal)))
            {
                foreach (float width in new[] { 13f, 14f, 15.5f, 17f, 20f, 24f, 30f })
                {
                    IReadOnlyList<string> lines = UixCreditsLineBreak.Wrap(text, width, Measure);
                    string at = $"{language} {key} at {width}: {string.Join("|", lines)}";
                    failures.Check(at + " text", NoSpaces(text), NoSpaces(string.Concat(lines)));
                    foreach (string line in lines)
                    {
                        failures.Check(at + " start", false, NoStart.Contains(line[0]) || IsMark(Rune.GetRuneAt(line, 0)));
                        failures.Check(at + " end", false, NoEnd.Contains(line[^1]));
                        failures.Check(at + " lone character", false, UixCreditsLineBreak.VisibleCount(line) < 2);
                        failures.Check(at + " width", true, Measure(line) - (line[^1] is '、' or '，' or '。' ? 0.5f : 0f) <= width + 0.001f);
                    }
                }
            }
        }
        failures.AssertNone();
    }
}
