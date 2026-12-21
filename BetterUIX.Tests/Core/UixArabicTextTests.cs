using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Theme;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixArabicText"/>: joined letters (the forms of the Unicode charts Arabic Presentation Forms-A and -B), lam-alef, marks, fonts
/// without some forms, and what <see cref="UixArabicText.ToVisual"/> leaves alone. Expected strings are visual: the first character is the
/// leftmost, so a joined word reads backwards.
/// </summary>
public class UixArabicTextTests
{
    /// <summary>dal alef reh ("house"): no letter joins to the next one, so only the order changes.</summary>
    internal const string Dar = "\u062F\u0627\u0631";
    internal const string DarShown = "\uFEAD\uFE8D\uFEA9";

    /// <summary>waw alef dal ("valley"), also without joins.</summary>
    internal const string Wad = "\u0648\u0627\u062F";
    internal const string WadShown = "\uFEA9\uFE8D\uFEED";

    /// <summary>meem reh hah beh alef ("hello").</summary>
    private const string Marhaba = "\u0645\u0631\u062D\u0628\u0627";

    private static void AssertVisual(string expected, string logical, Func<char, bool>? hasGlyph = null)
        => Assert.Equal(Hex(expected), Hex(UixArabicText.ToVisual(logical, null, hasGlyph)));

    /// <summary>Readable in a failure message, unlike the characters.</summary>
    internal static string Hex(string text)
        => string.Concat(text.Select(c => c is >= ' ' and <= '~' ? c.ToString() : $"\\u{(int)c:X4}"));

    // ---------- Joining ----------

    /// <summary>Alone, and three in a row (final, medial, initial from left to right).</summary>
    [Theory]
    [InlineData('\u0628', "\uFE8F", "\uFE90\uFE92\uFE91")] // beh
    [InlineData('\u0647', "\uFEE9", "\uFEEA\uFEEC\uFEEB")] // heh
    [InlineData('\u064A', "\uFEF1", "\uFEF2\uFEF4\uFEF3")] // yeh
    [InlineData('\u067E', "\uFB56", "\uFB57\uFB59\uFB58")] // peh
    [InlineData('\u0686', "\uFB7A", "\uFB7B\uFB7D\uFB7C")] // tcheh
    [InlineData('\u06A9', "\uFB8E", "\uFB8F\uFB91\uFB90")] // keheh
    [InlineData('\u06AF', "\uFB92", "\uFB93\uFB95\uFB94")] // gaf
    [InlineData('\u06CC', "\uFBFC", "\uFBFD\uFBFF\uFBFE")] // farsi yeh
    [InlineData('\u0679', "\uFB66", "\uFB67\uFB69\uFB68")] // tteh
    public void DualJoiningLetter_AllFourForms(char letter, string alone, string three)
    {
        AssertVisual(alone, letter.ToString());
        AssertVisual(three, new string(letter, 3));
    }

    /// <summary>beh, the letter, beh: the letter joins to the right only, so the second beh stands alone.</summary>
    [Theory]
    [InlineData('\u0627', "\uFE8D", "\uFE8F\uFE8E\uFE91")] // alef
    [InlineData('\u062F', "\uFEA9", "\uFE8F\uFEAA\uFE91")] // dal
    [InlineData('\u0631', "\uFEAD", "\uFE8F\uFEAE\uFE91")] // reh
    [InlineData('\u0648', "\uFEED", "\uFE8F\uFEEE\uFE91")] // waw
    [InlineData('\u0698', "\uFB8A", "\uFE8F\uFB8B\uFE91")] // jeh
    [InlineData('\u06D2', "\uFBAE", "\uFE8F\uFBAF\uFE91")] // yeh barree
    public void RightJoiningLetter_BreaksTheJoin(char letter, string alone, string between)
    {
        AssertVisual(alone, letter.ToString());
        AssertVisual(between, "\u0628" + letter + "\u0628");
    }

    [Fact]
    public void Words_InVisualOrder()
    {
        // alef final, beh medial, hah initial, reh final, meem initial.
        AssertVisual("\uFE8E\uFE92\uFEA3\uFEAE\uFEE3", Marhaba);
        AssertVisual(DarShown, Dar);
        AssertVisual(WadShown, Wad);
        AssertVisual(DarShown + " " + "\uFE8E\uFE92\uFEA3\uFEAE\uFEE3", Marhaba + " " + Dar);
    }

    [Fact]
    public void Letters_DoNotJoinAcrossSpaceLatinOrDigits()
    {
        AssertVisual("\uFE8F \uFE8F", "\u0628 \u0628");
        AssertVisual("\uFE8Fa\uFE8F", "\u0628a\u0628");
        AssertVisual("\uFE8F1\uFE8F", "\u06281\u0628");
        AssertVisual("\uFE8F\u060C\uFE8F", "\u0628\u060C\u0628");
    }

    [Fact]
    public void Hamza_DoesNotJoin()
    {
        AssertVisual("\uFE80", "\u0621");
        AssertVisual("\uFE8F\uFE80\uFE8F", "\u0628\u0621\u0628");
    }

    [Fact]
    public void Tatweel_JoinsOnBothSides()
    {
        AssertVisual("\u0640\uFE91", "\u0628\u0640");
        AssertVisual("\uFE90\u0640", "\u0640\u0628");
        AssertVisual("\uFE90\u0640\uFE91", "\u0628\u0640\u0628");
        // alef does not join to its left, tatweel or not.
        AssertVisual("\u0640\uFE8D", "\u0627\u0640");
    }

    [Fact]
    public void ZeroWidthNonJoiner_StopsTheJoin_AndIsNotDrawn()
    {
        AssertVisual("\uFE8F\uFE8F", "\u0628\u200C\u0628");
        // Persian "mi-khaham" starts like this: meem, farsi yeh final, ZWNJ, khah initial, waw final.
        AssertVisual("\uFEEE\uFEA7\uFBFD\uFEE3", "\u0645\u06CC\u200C\u062E\u0648");
    }

    [Fact]
    public void ZeroWidthJoiner_ForcesTheJoin_AndIsNotDrawn()
    {
        AssertVisual("\uFE91", "\u0628\u200D");
        AssertVisual("\uFE90", "\u200D\u0628");
        AssertVisual("\uFE92", "\u200D\u0628\u200D");
        AssertVisual("\uFE90\uFE91", "\u0628\u200D\u0628");
    }

    [Fact]
    public void OtherFormatCharacters_AreTransparent_AndNotDrawn()
    {
        foreach (char c in "\u200B\u200E\u200F\u061C\u202A\u202C\u202E\u2060\u2066\u2069\uFEFF")
        {
            Assert.Equal("\uFE90\uFE91", UixArabicText.Map("\u0628" + c + "\u0628", rtl: true).Text);
        }
    }

    /// <summary>
    /// Every letter the class knows, against the compatibility decomposition of the framework's Unicode data: each form is the letter it was
    /// made from, and the four contexts give the chart's order isolated, final, initial, medial.
    /// </summary>
    [Fact]
    public void EveryLetter_FormsDecomposeToIt()
    {
        int joining = 0;
        for (char letter = '\u0621'; letter <= '\u06D5'; letter++)
        {
            string alone = UixArabicText.Map(letter.ToString(), rtl: true).Text;
            if (alone == letter.ToString())
            {
                continue;
            }
            joining++;
            char isolated = Assert.Single(alone);
            string after = UixArabicText.Map("\u0640" + letter, rtl: true).Text;
            string before = UixArabicText.Map(letter + "\u0640", rtl: true).Text;
            string between = UixArabicText.Map("\u0640" + letter + "\u0640", rtl: true).Text;
            char final = after[0];
            char initial = before[1];
            char medial = between[1];
            Assert.All(new[] { isolated, final, initial, medial }, form => Assert.Equal(letter.ToString(), form.ToString().Normalize(NormalizationForm.FormKC)));
            bool dual = initial != isolated;
            bool right = final != isolated;
            Assert.Equal((letter, right ? isolated + 1 : isolated), (letter, final));
            Assert.Equal((letter, dual ? isolated + 2 : isolated), (letter, initial));
            Assert.Equal((letter, dual ? isolated + 3 : final), (letter, medial));
        }
        Assert.True(joining >= 70, $"{joining} letters");
    }

    [Fact]
    public void PresentationForms_DistinctAndReadOnly()
    {
        IReadOnlyList<char> forms = UixArabicText.PresentationForms;
        Assert.Equal(forms.Count, forms.Distinct().Count());
        Assert.All(forms, c => Assert.True(c is (>= '\uFB50' and <= '\uFDFF') or (>= '\uFE70' and <= '\uFEFC'), Hex(c.ToString())));
        Assert.Throws<NotSupportedException>(() => ((IList<char>)forms)[0] = 'x');
        foreach (char c in "\uFE91\uFEFB\uFEFC\uFC60")
        {
            Assert.Contains(c, forms);
        }
    }

    [ArialFact]
    public void PresentationForms_AreInArial()
    {
        IReadOnlySet<int> has = new UixShippedLanguageFontsTests.FontFile(File.ReadAllBytes(ArialFactAttribute.File)).Characters();
        Assert.False(has.Contains(0xFFFF));
        Assert.Equal("", Hex(string.Concat(UixArabicText.PresentationForms.Where(c => !has.Contains(c)))));
    }

    // ---------- Lam-alef ----------

    [Theory]
    [InlineData('\u0622', "\uFEF5", "\uFEF6")] // with madda above
    [InlineData('\u0623', "\uFEF7", "\uFEF8")] // with hamza above
    [InlineData('\u0625', "\uFEF9", "\uFEFA")] // with hamza below
    [InlineData('\u0627', "\uFEFB", "\uFEFC")]
    public void LamAlef_OneGlyph(char alef, string isolated, string final)
    {
        AssertVisual(isolated, "\u0644" + alef);
        AssertVisual(final + "\uFE91", "\u0628\u0644" + alef);
        // The ligature does not join to what follows.
        AssertVisual("\uFE8F" + isolated, "\u0644" + alef + "\u0628");
    }

    [Fact]
    public void LamAlef_NotAcrossZeroWidthNonJoiner() => AssertVisual("\uFE8D\uFEDD", "\u0644\u200C\u0627");

    [Fact]
    public void LamAlef_NotWithoutItsGlyphs()
    {
        AssertVisual("\uFE8E\uFEDF", "\u0644\u0627", c => c is not ('\uFEFB' or '\uFEFC'));
        AssertVisual("\uFE8E\uFEDF", "\u0644\u0627", c => c != '\uFEFC');
    }

    [Fact]
    public void LamAlef_KeepsTheMarksBetween()
    {
        // lam fatha alef; beh lam kasra alef.
        AssertVisual("\u064E\uFEFB", "\u0644\u064E\u0627");
        AssertVisual("\u0650\uFEFC\uFE91", "\u0628\u0644\u0650\u0627");
        // A mark after the alef.
        AssertVisual("\u064B\uFEFB", "\u0644\u0627\u064B");
    }

    /// <summary>Shadda and vowel between lam and alef are on top of each other like anywhere else, so they need their one glyph too.</summary>
    [Fact]
    public void LamAlef_ShaddaAndVowelBetween_OneGlyph()
    {
        AssertVisual("\uFC60\uFEFB", "\u0644\u0651\u064E\u0627");
        AssertVisual("\uFC60\uFEFB", "\u0644\u064E\u0651\u0627");
    }

    // ---------- Marks ----------

    [Theory]
    [InlineData('\u064B')] // fathatan
    [InlineData('\u064E')] // fatha
    [InlineData('\u064F')] // damma
    [InlineData('\u0650')] // kasra
    [InlineData('\u0651')] // shadda
    [InlineData('\u0652')] // sukun
    [InlineData('\u0670')] // superscript alef
    public void Mark_LettersJoinAcrossIt(char mark)
        => AssertVisual("\uFE90" + mark + "\uFE91", "\u0628" + mark + "\u0628");

    [Theory]
    [InlineData('\u064C', '\uFC5E')]
    [InlineData('\u064D', '\uFC5F')]
    [InlineData('\u064E', '\uFC60')]
    [InlineData('\u064F', '\uFC61')]
    [InlineData('\u0650', '\uFC62')]
    [InlineData('\u0670', '\uFC63')]
    public void ShaddaWithVowel_OneGlyph_EitherOrder(char vowel, char both)
    {
        AssertVisual("\uFE90" + both + "\uFE91", "\u0628\u0651" + vowel + "\u0628");
        AssertVisual("\uFE90" + both + "\uFE91", "\u0628" + vowel + "\u0651\u0628");
        // Without the glyph: both marks, still transparent for the join.
        AssertVisual("\uFE90" + vowel + "\u0651\uFE91", "\u0628\u0651" + vowel + "\u0628", c => c != both);
        AssertVisual("\uFE90\u0651" + vowel + "\uFE91", "\u0628" + vowel + "\u0651\u0628", c => c != both);
    }

    [Fact]
    public void TwoShaddasOrTwoVowels_StayTwoMarks()
    {
        AssertVisual("\u0651\u0651\uFE8F", "\u0628\u0651\u0651");
        AssertVisual("\u064F\u064E\uFE8F", "\u0628\u064E\u064F");
    }

    // ---------- Fonts without some forms ----------

    [Fact]
    public void MissingForms_BaseLetterKept_NeighboursDoNotReachToIt()
    {
        // tcheh between two behs; all four forms missing, then only the medial one.
        AssertVisual("\uFE8F\u0686\uFE8F", "\u0628\u0686\u0628", c => c is not (>= '\uFB7A' and <= '\uFB7D'));
        AssertVisual("\uFE8F\u0686\uFE8F", "\u0628\u0686\u0628", c => c != '\uFB7D');
        // The other letters of the word still join: beh beh tcheh.
        AssertVisual("\u0686\uFE90\uFE91", "\u0628\u0628\u0686", c => c != '\uFB7D');
    }

    [Fact]
    public void NoFormsAtAll_OnlyTheOrderChanges()
        => AssertVisual("\u0627\u0628\u062D\u0631\u0645", Marhaba, _ => false);

    // ---------- ToVisual: what stays ----------

    [Fact]
    public void NoArabic_SameInstance()
    {
        foreach (string text in new[]
        {
            "", " ", ": ", "Hello, world (1.22.7).", "\u041F\u0440\u0438\u0432\u0435\u0442", "\u65E5\u672C\u8A9E", "a\r\nb", "\uFDFC", "\uFDF2",
        })
        {
            foreach (bool? rtl in new bool?[] { null, false, true })
            {
                Assert.Same(text, UixArabicText.ToVisual(text, rtl));
            }
        }
    }

    /// <summary>
    /// Once the code is optimised: the runtime's first, unoptimised version of the vectorised search allocates, so the measurement is repeated
    /// until the runtime has replaced it.
    /// </summary>
    [Fact]
    public void NoArabic_AllocatesNothing()
    {
        const string text = "The quick brown fox (1.22.7) jumps over 100% of the lazy dogs.";
        Func<char, bool> hasGlyph = _ => true;
        long allocated = long.MaxValue;
        for (int round = 0; round < 100 && allocated > 0; round++)
        {
            if (round > 0)
            {
                Thread.Sleep(50);
            }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                UixArabicText.ToVisual(text, true, hasGlyph);
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void AlreadyShaped_SameInstance()
    {
        foreach (string logical in new[] { Marhaba, Dar + " (1.22.7).", "Name: " + Marhaba, "\u0628\u0651\u064E \u0661\u0662", Dar + "\n" + Wad })
        {
            foreach (bool? rtl in new bool?[] { null, false, true })
            {
                string once = UixArabicText.ToVisual(logical, rtl);
                Assert.NotEqual(logical, once);
                Assert.Same(once, UixArabicText.ToVisual(once, rtl));
            }
        }
    }

    [Fact]
    public void IsShaped_NotForWordLigaturesAndOrnateBrackets()
    {
        Assert.False(UixArabicText.IsShaped(null));
        Assert.False(UixArabicText.IsShaped(""));
        Assert.False(UixArabicText.IsShaped(Marhaba));
        // rial sign, Allah ligature, ornate parentheses.
        foreach (string text in new[] { "\uFDFC", "\uFDF2", "\uFD3E\uFD3F" })
        {
            Assert.False(UixArabicText.IsShaped(text), Hex(text));
        }
        Assert.True(UixArabicText.IsShaped("a\uFE8F"));
        Assert.True(UixArabicText.IsShaped("\uFB56"));
        Assert.True(UixArabicText.IsShaped("\uFDFC\uFEFB"));
        // So a price is still ordered: beh, space, rial sign.
        AssertVisual("\uFDFC \uFE8F", "\u0628 \uFDFC");
    }

    [Fact]
    public void Contains_ArabicBlocksOnly()
    {
        Assert.False(UixArabicText.Contains(null));
        Assert.False(UixArabicText.Contains("abc \u05D0 \uFE8F"));
        Assert.True(UixArabicText.Contains("abc \u0628"));
        Assert.True(UixArabicText.Contains("\u0600"));
        Assert.True(UixArabicText.Contains("\u08FF"));
    }

    [Fact]
    public void OuterWhiteSpace_StaysOnItsSide()
    {
        foreach (bool? rtl in new bool?[] { null, true })
        {
            Assert.Equal("  " + DarShown + " ", UixArabicText.ToVisual("  " + Dar + " ", rtl));
            Assert.Equal("\t" + DarShown + "\u00A0 ", UixArabicText.ToVisual("\t" + Dar + "\u00A0 ", rtl));
        }
    }

    [Fact]
    public void LeadingColon_StaysOnTheLeft()
    {
        foreach (bool? rtl in new bool?[] { null, true })
        {
            Assert.Equal(": " + DarShown, UixArabicText.ToVisual(": " + Dar, rtl));
            Assert.Equal(":  " + DarShown, UixArabicText.ToVisual(":  " + Dar, rtl));
        }
        // Without the space it is the line's punctuation.
        Assert.Equal(DarShown + ":", UixArabicText.ToVisual(":" + Dar, true));
    }

    [Fact]
    public void Lines_OrderedAlone_BreaksStay()
    {
        Assert.Equal(DarShown + "\n" + WadShown, UixArabicText.ToVisual(Dar + "\n" + Wad));
        Assert.Equal("a " + DarShown + "\r\nplain.\n\n" + WadShown + "\n",
            UixArabicText.ToVisual(Dar + " a\r\nplain.\n\n" + Wad + "\n", true));
        // Each line has its own direction without a given one.
        Assert.Equal("a " + DarShown + ".\n." + WadShown, UixArabicText.ToVisual("a " + Dar + ".\n" + Wad + "."));
        // Letters do not join across a break.
        Assert.Equal("\uFE8F\n\uFE8F", UixArabicText.ToVisual("\u0628\n\u0628"));
    }

    [Fact]
    public void SurrogatePairs_Survive()
    {
        // An emoji (neutral) and a letter outside the BMP (U+1D400, left to right).
        Assert.Equal("\uD83D\uDE00 " + DarShown, UixArabicText.ToVisual(Dar + " \uD83D\uDE00"));
        Assert.Equal("\uD835\uDC00\uD835\uDC01 " + DarShown, UixArabicText.ToVisual(Dar + " \uD835\uDC00\uD835\uDC01"));
        Assert.Equal("\uFE8F\uD83D\uDE00\uFE8F", UixArabicText.ToVisual("\u0628\uD83D\uDE00\u0628"));
    }

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixArabicText.ToVisual(null!));
        Assert.Throws<ArgumentNullException>(() => UixArabicText.Map(null!, true));
    }

    // ---------- Fuzz ----------

    [Fact]
    public void Fuzz_NeverThrows_CellsCoverTheText()
    {
        const string alphabet = "\u0621\u0622\u0623\u0625\u0627\u0628\u062A\u062D\u062F\u0631\u0633\u0644\u0644\u0645\u0648\u064A\u067E\u06AF\u06CC\u06D2"
            + "\u064B\u064E\u0650\u0651\u0651\u0670\u0301\u0640\u060C\u061F\u0661\u0665\u066B\u06F4\u05D0\uFE8F\uFDFC"
            + "abZ\u00E9059 +-%\u00B0$.,:/'\"!?()[]{}<>\u00AB\u00BB \t\n\r\u00A0\u200B\u200C\u200D\u200E\u200F\u061C\u202B\u2067\uFEFF\u65E5";
        char[] characters = alphabet.Concat(new[] { '\uD83D', '\uDE00', '\uD800', '\uDC00' }).ToArray();
        var random = new Random(20240607);
        var text = new StringBuilder();
        for (int n = 0; n < 20000; n++)
        {
            text.Clear();
            for (int length = random.Next(0, 24); length > 0; length--)
            {
                text.Append(characters[random.Next(characters.Length)]);
            }
            string logical = text.ToString();
            Func<char, bool>? hasGlyph = random.Next(3) == 0 ? c => c % 5 != 0 : null;
            try
            {
                foreach (bool? rtl in new bool?[] { null, false, true })
                {
                    UixArabicText.ToVisual(logical, rtl, hasGlyph);
                }
                CheckLine(UixArabicText.Map(logical, random.Next(2) == 0, hasGlyph), random);
            }
            catch (Exception e)
            {
                Assert.Fail($"#{n} \"{Hex(logical)}\": {e}");
            }
        }
    }

    private static void CheckLine(UixVisualLine line, Random random)
    {
        int at = 0;
        var covered = new bool[line.Logical.Length];
        foreach (UixVisualCell cell in line.Cells)
        {
            Assert.Equal(at, cell.VisualStart);
            Assert.InRange(cell.VisualLength, 1, 2);
            Assert.True(cell.LogicalLength >= 1);
            covered.AsSpan(cell.LogicalStart, cell.LogicalLength).Fill(true);
            at += cell.VisualLength;
        }
        Assert.Equal(line.Text.Length, at);
        for (int i = 0; i < covered.Length; i++)
        {
            Assert.True(covered[i] || UixArabicGameTextTests.IsFormatCharacter(line.Logical[i]), $"character {i} is not drawn");
        }
        double width = UixVisualLineTests.Advance(line.Text);
        for (int p = -1; p <= line.Logical.Length + 1; p++)
        {
            Assert.InRange(line.CaretX(p, UixVisualLineTests.Advance), 0, width);
        }
        for (double x = -5; x <= width + 5; x += 5)
        {
            Assert.InRange(line.PositionAt(x, UixVisualLineTests.Advance), 0, line.Logical.Length);
        }
        double right = double.NegativeInfinity;
        foreach ((double Left, double Right) span in line.Spans(random.Next(-2, 26), random.Next(-2, 26), UixVisualLineTests.Advance))
        {
            Assert.True(span.Left > right && span.Right > span.Left && span.Left >= 0 && span.Right <= width);
            right = span.Right;
        }
    }

    /// <summary>A fact that skips when Windows' Arial is not there.</summary>
    private sealed class ArialFactAttribute : FactAttribute
    {
        internal const string File = @"C:\Windows\Fonts\arial.ttf";

        public ArialFactAttribute()
        {
            if (!System.IO.File.Exists(File))
            {
                Skip = $"No {File}.";
            }
        }
    }
}

/// <summary>
/// <see cref="UixArabicDrawing"/> without Cairo: which languages are right-to-left, and that everything stays as it is while the patch is not
/// active. Changes <see cref="UixArabicDrawing.IsActive"/> and the game's loaded language, and restores both.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixArabicDrawingInactiveTests : IDisposable
{
    private readonly bool savedActive = UixArabicDrawing.IsActive;
    private readonly bool savedFields = UixArabicDrawing.OrdersTextFields;
    private readonly string savedLocale = Lang.CurrentLocale;

    public void Dispose()
    {
        UixArabicDrawing.IsActive = savedActive;
        UixArabicDrawing.OrdersTextFields = savedFields;
        SetLocale(savedLocale);
    }

    private static void SetLocale(string locale)
        => typeof(Lang).GetProperty(nameof(Lang.CurrentLocale), BindingFlags.Static | BindingFlags.Public)!.SetValue(null, locale);

    [Theory]
    [InlineData("ar", true)]
    [InlineData("AR", true)]
    [InlineData(" ar ", true)]
    [InlineData("ar-sa", true)]
    [InlineData("fa_IR", true)]
    [InlineData("fa", true)]
    [InlineData("ur", true)]
    [InlineData("ckb", true)]
    [InlineData("ps", true)]
    [InlineData("ug", true)]
    [InlineData("en", false)]
    [InlineData("es-ar", false)]
    [InlineData("arn", false)]
    [InlineData("a", false)]
    [InlineData("-ar", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsRtlLocale(string? locale, bool expected) => Assert.Equal(expected, UixArabicDrawing.IsRtlLocale(locale));

    [Fact]
    public void IsRtlLanguage_FollowsTheLoadedLanguage_OnlyWhileActive()
    {
        foreach (string locale in new[] { "ar", "en" })
        {
            SetLocale(locale);
            UixArabicDrawing.IsActive = false;
            Assert.False(UixArabicDrawing.IsRtlLanguage);
            UixArabicDrawing.IsActive = true;
            Assert.Equal(locale == "ar", UixArabicDrawing.IsRtlLanguage);
        }
    }

    [Fact]
    public void Inactive_OnDraw_SameInstance()
    {
        SetLocale("ar");
        UixArabicDrawing.IsActive = false;
        UixArabicDrawing.OrdersTextFields = true;
        foreach (string text in new[] { "", "abc", UixArabicTextTests.Dar, UixArabicTextTests.Dar + " abc." })
        {
            // The context is not touched.
            Assert.Same(text, UixArabicDrawing.OnDraw(null!, text));
            Assert.False(UixArabicDrawing.ReadsRightToLeft(text));
        }
    }

    [Fact]
    public void Active_OnDraw_WithoutArabicOrOnFailure_SameInstance()
    {
        SetLocale("ar");
        UixArabicDrawing.IsActive = true;
        foreach (string text in new[] { "abc.", UixArabicTextTests.DarShown, UixArabicTextTests.Dar })
        {
            Assert.Same(text, UixArabicDrawing.OnDraw(null!, text));
        }
    }

    [Fact]
    public void ReadsRightToLeft_OnlyPlainArabicInAnRtlLanguage()
    {
        UixArabicDrawing.IsActive = true;
        UixArabicDrawing.OrdersTextFields = true;
        SetLocale("ar");
        Assert.True(UixArabicDrawing.ReadsRightToLeft("a " + UixArabicTextTests.Dar));
        Assert.False(UixArabicDrawing.ReadsRightToLeft("abc"));
        Assert.False(UixArabicDrawing.ReadsRightToLeft(null));
        Assert.False(UixArabicDrawing.ReadsRightToLeft(UixArabicTextTests.DarShown));
        SetLocale("en");
        Assert.False(UixArabicDrawing.ReadsRightToLeft(UixArabicTextTests.Dar));
        SetLocale("ar");
        UixArabicDrawing.OrdersTextFields = false;
        Assert.False(UixArabicDrawing.ReadsRightToLeft(UixArabicTextTests.Dar));
    }
}
