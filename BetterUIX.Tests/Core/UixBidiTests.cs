using System;
using System.Linq;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// The order of one line: <see cref="UixBidi"/> directly (levels, visual order, mirroring) and through <see cref="UixArabicText.ToVisual"/>.
/// Expected values follow UAX #9, except for signs and percent at a number (the class remarks of <see cref="UixBidi"/>).
/// </summary>
public class UixBidiTests
{
    private const string Dar = UixArabicTextTests.Dar;
    private const string DarShown = UixArabicTextTests.DarShown;
    private const string Wad = UixArabicTextTests.Wad;
    private const string WadShown = UixArabicTextTests.WadShown;

    private static void AssertRtl(string expected, string logical)
    {
        Assert.Equal(UixArabicTextTests.Hex(expected), UixArabicTextTests.Hex(UixArabicText.ToVisual(logical, true)));
        // An edited or wrapped line gives the same.
        Assert.Equal(UixArabicTextTests.Hex(expected), UixArabicTextTests.Hex(UixArabicText.Map(logical, true).Text));
    }

    private static string Levels(string line, bool rtl) => string.Concat(UixBidi.Levels(line, rtl).Select(l => l.ToString()));

    // ---------- Right-to-left paragraph ----------

    [Fact]
    public void Rtl_ArabicLatinArabicFullStop()
        => AssertRtl("." + WadShown + " Latin text " + DarShown, Dar + " Latin text " + Wad + ".");

    [Fact]
    public void Rtl_LatinFirst_StillStartsOnTheRight()
        => AssertRtl("!" + DarShown + " Latin text", "Latin text " + Dar + "!");

    [Theory]
    [InlineData('(', ')')]
    [InlineData('[', ']')]
    [InlineData('{', '}')]
    [InlineData('\u00AB', '\u00BB')]
    [InlineData('<', '>')]
    public void Rtl_Brackets_Mirrored(char open, char close)
    {
        AssertRtl(open + WadShown + close + " " + DarShown, Dar + " " + open + Wad + close);
        AssertRtl(open + "Latin" + close + " " + DarShown, Dar + " " + open + "Latin" + close);
        AssertRtl(DarShown + " " + open + "a b" + close, open + "a b" + close + " " + Dar);
    }

    [Theory]
    [InlineData("1.22.7")]
    [InlineData("100,000")]
    [InlineData("16:9")]
    [InlineData("3/4")]
    [InlineData("42")]
    [InlineData("-5")]
    [InlineData("\u22125")]
    [InlineData("+25%")]
    [InlineData("50%")]
    [InlineData("20\u00B0")]
    [InlineData("5 \u00B0C")]
    [InlineData("5\u00B0C")]
    [InlineData("\u0661\u0662\u0663")] // Arabic-Indic digits
    [InlineData("\u0661\u066B\u0665")] // with the Arabic decimal separator
    [InlineData("\u0661\u066C\u0660\u0660\u0660")] // and the thousands separator
    [InlineData("\u06F1\u06F2")] // Persian digits
    public void Rtl_Number_KeepsItsOrder(string number)
    {
        AssertRtl(number + " " + DarShown, Dar + " " + number);
        AssertRtl(WadShown + " " + number + " " + DarShown, Dar + " " + number + " " + Wad);
        AssertRtl("(" + number + ") " + DarShown, Dar + " (" + number + ")");
    }

    [Fact]
    public void Rtl_Range_ReadsRightToLeft()
    {
        AssertRtl("10-5 " + DarShown, Dar + " 5-10");
        AssertRtl("10 - 5 " + DarShown, Dar + " 5 - 10");
        // Before any Arabic letter they are European numbers, which a hyphen joins (W4).
        AssertRtl(DarShown + " 5-10", "5-10 " + Dar);
    }

    [Fact]
    public void Rtl_Placeholder_Readable()
    {
        AssertRtl(WadShown + " {0} " + DarShown, Dar + " {0} " + Wad);
        AssertRtl("{1}/{0} " + DarShown, Dar + " {0}/{1}");
    }

    [Fact]
    public void Rtl_ArabicPunctuation()
    {
        AssertRtl("\u061F" + WadShown + " \u060C" + DarShown, Dar + "\u060C " + Wad + "\u061F");
    }

    [Fact]
    public void Rtl_PureLatinLine_FullStopGoesLeft()
    {
        Assert.Equal(".Latin text", UixArabicText.Map("Latin text.", rtl: true).Text);
        Assert.Equal("Latin text.", UixArabicText.Map("Latin text.", rtl: false).Text);
        Assert.Equal("(ab)", UixArabicText.Map("(ab)", rtl: true).Text);
        Assert.Equal(" ab", UixArabicText.Map("ab ", rtl: true).Text);
    }

    // ---------- Left-to-right paragraph ----------

    [Fact]
    public void FirstStrongLatin_LeftToRightParagraph()
    {
        Assert.Equal("Name: " + DarShown, UixArabicText.ToVisual("Name: " + Dar));
        Assert.Equal("Name: " + DarShown + ".", UixArabicText.ToVisual("Name: " + Dar + "."));
        Assert.Equal("Name (" + WadShown + " " + DarShown + ") x", UixArabicText.ToVisual("Name (" + Dar + " " + Wad + ") x"));
        // UAX #9: the number belongs to the Arabic stretch.
        Assert.Equal("Name: 5 " + DarShown, UixArabicText.ToVisual("Name: " + Dar + " 5"));
    }

    [Fact]
    public void FirstStrongArabic_RightToLeftParagraph()
    {
        Assert.Equal(".ok " + DarShown, UixArabicText.ToVisual(Dar + " ok."));
        // Digits and punctuation are not strong.
        Assert.Equal(".ok " + DarShown + " 5", UixArabicText.ToVisual("5 " + Dar + " ok."));
        // A given direction wins.
        Assert.Equal(DarShown + " ok.", UixArabicText.ToVisual(Dar + " ok.", false));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("123 (.)", false)]
    [InlineData("a\u0628", false)]
    [InlineData("\u0628a", true)]
    [InlineData("12. \u0628", true)]
    [InlineData("\u0661\u0662", false)] // Arabic-Indic digits are not strong
    [InlineData("\u05D0", true)] // Hebrew
    [InlineData("\u064E a", false)] // a mark alone
    [InlineData("\u200Fa", true)] // right-to-left mark
    [InlineData("\u200E\u0628", false)] // left-to-right mark
    public void FirstStrongIsRtl(string line, bool expected) => Assert.Equal(expected, UixBidi.FirstStrongIsRtl(line));

    // ---------- Levels ----------

    [Fact]
    public void Levels_Runs()
    {
        Assert.Equal("", Levels("", true));
        Assert.Equal("00", Levels("ab", false));
        Assert.Equal("22", Levels("ab", true));
        Assert.Equal("000111", Levels("ab " + Dar, false));
        Assert.Equal("111122", Levels(Dar + " ab", true));
        Assert.Equal("111122", Levels(Dar + " 12", true));
        Assert.Equal("111122", Levels(Dar + " 12", false));
        // W7: a number after Latin is Latin.
        Assert.Equal("22222", Levels("ab 12", true));
    }

    [Fact]
    public void Levels_WhiteSpaceAtTheEnd_IsTheParagraphs()
    {
        Assert.Equal("221", Levels("ab ", true));
        Assert.Equal("11100", Levels(Dar + "  ", false));
        Assert.Equal("1", Levels(" ", true));
    }

    /// <summary>The bracket examples of UAX #9 (N0), Hebrew letters for its capitals.</summary>
    [Fact]
    public void Levels_PairedBrackets()
    {
        // AB(CD[&ef]!)gh
        Assert.Equal("11111112211122", Levels("\u05D0\u05D1(\u05D2\u05D3[&ef]!)gh", true));
        // smith (fabrikam ARABIC) HEBREW
        Assert.Equal("22222" + "1" + "1" + "22222222" + "1" + "111" + "1" + "1" + "11", Levels("smith (fabrikam " + Dar + ") \u05D0\u05D1", true));
        // ARABIC book(s)
        Assert.Equal("111" + "1" + "2222222", Levels(Dar + " book(s)", true));
    }

    [Fact]
    public void Levels_MarksAndFormatCharacters_GoWithTheCharacterBefore()
    {
        Assert.Equal("112211", Levels("\u0628\u064Ea\u0301\u0628\u064E", true));
        Assert.Equal("22211", Levels("a\u200Bb\u0628\u0628", true));
    }

    [Fact]
    public void Levels_ManyBrackets_DoNotThrow()
    {
        string line = new string('(', 200) + "a" + new string(')', 200);
        Assert.Equal(line.Length, UixBidi.Levels(line, true).Length);
        Assert.Equal(line.Length, UixBidi.Levels(new string(')', 200) + new string('(', 200) + "a", true).Length);
    }

    // ---------- Visual order, mirroring ----------

    [Fact]
    public void VisualOrder_ReversesFromTheHighestLevel()
    {
        Assert.Empty(UixBidi.VisualOrder(ReadOnlySpan<byte>.Empty));
        Assert.Equal(new[] { 0, 1, 2 }, UixBidi.VisualOrder(new byte[] { 0, 0, 0 }));
        Assert.Equal(new[] { 2, 1, 0 }, UixBidi.VisualOrder(new byte[] { 1, 1, 1 }));
        Assert.Equal(new[] { 0, 1, 2 }, UixBidi.VisualOrder(new byte[] { 2, 2, 2 }));
        Assert.Equal(new[] { 0, 1, 6, 4, 5, 3, 2, 7 }, UixBidi.VisualOrder(new byte[] { 0, 0, 1, 1, 2, 2, 1, 0 }));
    }

    [Fact]
    public void Mirror_BothWays()
    {
        foreach (string pair in new[] { "()", "[]", "{}", "<>", "\u00AB\u00BB", "\u2039\u203A", "\u2264\u2265", "\u300C\u300D" })
        {
            Assert.Equal(pair[1], UixBidi.Mirror(pair[0]));
            Assert.Equal(pair[0], UixBidi.Mirror(pair[1]));
        }
        foreach (char c in "a1.-/\\\"'\u0628\u201C\u201D")
        {
            Assert.Equal(c, UixBidi.Mirror(c));
        }
    }
}
