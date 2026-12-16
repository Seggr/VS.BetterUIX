using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main menu welcome screen (FEAT-0057) pure logic: <see cref="UixCreditsText"/> (vanilla credits VTML to headings / names).
/// The real-credits test reads the string literal from the installed game's <c>VintagestoryLib.dll</c> (the
/// <c>GuiScreenCredits</c> constructor's <c>ldstr</c>), like the mod does, without loading the assembly.
/// </summary>
public class UixCreditsTextTests
{
    private static UixCreditLine H(string text) => new(UixCreditLineKind.Heading, text);

    private static UixCreditLine N(string text) => new(UixCreditLineKind.Name, text);

    // ---------- Clean ----------

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("  a \t b\n c  ", "a b c")]
    [InlineData("Tom &amp; Jerry", "Tom & Jerry")]
    [InlineData("A&nbsp;&nbsp;B", "A B")]
    [InlineData("&nbsp;Lead and trail&nbsp;", "Lead and trail")]
    [InlineData("&lt;b&gt;", "<b>")]
    [InlineData("Jörg  石偉呈", "Jörg 石偉呈")]
    public void Clean_DecodesEntities_CollapsesWhiteSpace(string input, string expected)
    {
        Assert.Equal(expected, UixCreditsText.Clean(input));
    }

    [Fact]
    public void Clean_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCreditsText.Clean(null!));
    }

    // ---------- Parse: empty / malformed ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\n\r\n   \n\t")]
    [InlineData("<font color='#AAE0CFBB'>{0}</font>")]
    [InlineData("More credits are in the credits.txt file")]
    [InlineData("<font size='22'>Lonely heading</font>")]
    [InlineData("<font color='#AAE0CFBB'>(Textures)</font>")]
    [InlineData("<br/><i></i>")]
    public void Parse_NothingToShow_Empty(string? vtml)
    {
        Assert.Empty(UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_HeadingsAndNames_RolesStripped_CrLfTolerated()
    {
        const string vtml = "<font color='#AAE0CFBB'>{0}</font>\r\n\r\n"
            + "<font color='#99E0CFBB' size='22'>Active Team Members</font>\r\n"
            + "Aranai Ra <font color='#AAE0CFBB'>(Customer support)</font>\r\n"
            + "Arkaik <font color='#AAE0CFBB'>(Textures)</font>\r\n"
            + "\r\n"
            + "<font size=\"22\">Former Contributors</font>\r\n"
            + "Luke Young (tagwin) \r\n"
            + "More credits are in the CREDITS.TXT file";
        Assert.Equal(
            new[] { H("Active Team Members"), N("Aranai Ra"), N("Arkaik"), H("Former Contributors"), N("Luke Young (tagwin)") },
            UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_SeveralFontElements_AllStripped()
    {
        const string vtml = "<font size='22'>Former</font>\n"
            + "J. W. Bjerk <font color='#AAE0CFBB'>(eleazzaar)</font> <font color='#AAE0CFBB'>(One Flower, generic wood texture)</font>";
        Assert.Equal(new[] { H("Former"), N("J. W. Bjerk") }, UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_HeadingTagsInsideStripped_EntitiesDecoded()
    {
        const string vtml = "<font size=22><strong>Wiki &amp; Docs</strong></font>\n<a href='x'>Carol</a> &amp; Dave\nEve&nbsp;&nbsp;Smith";
        Assert.Equal(new[] { H("Wiki & Docs"), N("Carol & Dave"), N("Eve Smith") }, UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_SizedFontCaseInsensitive_FontsizeAttributeIsNotAHeading()
    {
        const string vtml = "<FONT SIZE = '22'>Team</FONT>\nAlice\n<font fontsize='3'>Bob</font> Carol";
        // "fontsize" is not a size attribute: the line is a name whose font element (with its content) is removed.
        Assert.Equal(new[] { H("Team"), N("Alice"), N("Carol") }, UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_DuplicateNames_KeptOncePerSection_AgainInTheNext()
    {
        const string vtml = "<font size='22'>A</font>\nAlice\nAlice <font color='#fff'>(Role)</font>\n  Alice  \nBob\n"
            + "<font size='22'>B</font>\nAlice\nalice";
        // Ordinal comparison: a different case is a different name.
        Assert.Equal(new[] { H("A"), N("Alice"), N("Bob"), H("B"), N("Alice"), N("alice") }, UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_HeadingsWithoutNames_Dropped_AnywhereIncludingTheEnd()
    {
        const string vtml = "<font size='22'>Empty 1</font>\n<font size='22'>Empty 2</font>\n<font size='22'>Real</font>\nAlice\n"
            + "<font size='22'>Empty 3</font>\n\n<font size='22'>Empty 4</font>";
        Assert.Equal(new[] { H("Real"), N("Alice") }, UixCreditsText.Parse(vtml));
    }

    [Fact]
    public void Parse_NamesBeforeAnyHeading_Kept()
    {
        Assert.Equal(new[] { N("Alice"), H("Team"), N("Bob") }, UixCreditsText.Parse("Alice\n<font size='22'>Team</font>\nBob"));
    }

    [Fact]
    public void Parse_EmptySizedFont_IsNotAHeading_DoesNotResetTheSection()
    {
        // A sized font with no text adds nothing; the duplicate check of the running section still applies.
        Assert.Equal(new[] { H("Team"), N("Alice") }, UixCreditsText.Parse("<font size='22'>Team</font>\nAlice\n<font size='22'> </font>\nAlice"));
    }

    [Theory]
    [InlineData("Eve < 3", "Eve < 3")]
    [InlineData("Eve <", "Eve <")]
    [InlineData("> Frank", "> Frank")]
    public void Parse_StrayAngleBrackets_KeptAsText(string line, string expected)
    {
        Assert.Equal(new[] { N(expected) }, UixCreditsText.Parse(line));
    }

    [Fact]
    public void Parse_NoLineHasRawMarkup_OrSurroundingWhiteSpace()
    {
        const string vtml = "<font size='22'> Team  One </font>\n\t<i>Alice</i>\t\n<font color='#fff'>(x)</font>Bob<font color='#fff'>(y)</font>";
        IReadOnlyList<UixCreditLine> lines = UixCreditsText.Parse(vtml);
        Assert.Equal(new[] { H("Team One"), N("Alice"), N("Bob") }, lines);
    }

    // ---------- Parse: the real 1.22.7 credits ----------

    [Fact]
    public void Parse_RealVanillaCredits_428Lines_5Headings_RolesStripped()
    {
        string vtml = VanillaCredits.Read();
        IReadOnlyList<UixCreditLine> lines = UixCreditsText.Parse(vtml);

        Assert.Equal(428, lines.Count);
        Assert.Equal(
            new[] { "Active Team Members", "Former Contributors", "Moderators", "Wiki Contributors", "Major Translators" },
            lines.Where(l => l.Kind == UixCreditLineKind.Heading).Select(l => l.Text));
        Assert.Equal(UixCreditLineKind.Heading, lines[0].Kind);
        Assert.Equal(new UixCreditLine(UixCreditLineKind.Name, "Aranai Ra"), lines[1]);
        Assert.Contains(new UixCreditLine(UixCreditLineKind.Name, "J. W. Bjerk"), lines);
        Assert.Contains(new UixCreditLine(UixCreditLineKind.Name, "Luke Young (tagwin)"), lines);

        Assert.All(lines, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.Text));
            Assert.Equal(l.Text.Trim(), l.Text);
            Assert.DoesNotContain("<", l.Text);
            Assert.DoesNotContain(">", l.Text);
            Assert.DoesNotContain("{0}", l.Text);
            Assert.DoesNotContain("credits.txt", l.Text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("  ", l.Text);
        });
        // No role survived: every vanilla role is a font element, and none of these roles appears as text.
        Assert.DoesNotContain(lines, l => l.Text.Contains("(Customer support)") || l.Text.Contains("(Textures)") || l.Text.Contains("eleazzaar"));

        // No duplicate within a section; no heading without names.
        int section = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Kind == UixCreditLineKind.Heading)
            {
                section++;
                seen.Clear();
                Assert.True(i + 1 < lines.Count && lines[i + 1].Kind == UixCreditLineKind.Name, $"heading '{lines[i].Text}' has no names");
                continue;
            }
            Assert.True(seen.Add(lines[i].Text), $"'{lines[i].Text}' twice in section {section}");
        }
    }

    /// <summary>Reads the credits string literal of vanilla's <c>GuiScreenCredits</c> constructor from the game install.</summary>
    internal static class VanillaCredits
    {
        private static string? cached;

        public static string Read() => cached ??= Load();

        private static string GameDir()
        {
            string? env = Environment.GetEnvironmentVariable("VINTAGE_STORY");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env;
            }
            // Same default as the build: Directory.Build.props.
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                dir = dir.Parent;
            }
            Assert.True(dir is not null, "Directory.Build.props not found above the test output.");
            Match m = Regex.Match(File.ReadAllText(Path.Combine(dir!.FullName, "Directory.Build.props")), @"<VINTAGE_STORY[^>]*>(?<dir>[^<]+)</VINTAGE_STORY>");
            Assert.True(m.Success, "Directory.Build.props has no VINTAGE_STORY default.");
            return m.Groups["dir"].Value.Trim();
        }

        private static string Load()
        {
            string path = Path.Combine(GameDir(), "VintagestoryLib.dll");
            Assert.True(File.Exists(path), $"VintagestoryLib.dll not found at '{path}' (set VINTAGE_STORY).");
            using FileStream fs = File.OpenRead(path);
            using var pe = new PEReader(fs);
            MetadataReader md = pe.GetMetadataReader();
            string best = string.Empty;
            foreach (TypeDefinitionHandle th in md.TypeDefinitions)
            {
                TypeDefinition td = md.GetTypeDefinition(th);
                if (md.GetString(td.Name) != "GuiScreenCredits")
                {
                    continue;
                }
                foreach (MethodDefinitionHandle mh in td.GetMethods())
                {
                    MethodDefinition method = md.GetMethodDefinition(mh);
                    if (md.GetString(method.Name) != ".ctor" || method.RelativeVirtualAddress == 0)
                    {
                        continue;
                    }
                    byte[] il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
                    for (int i = 0; i + 4 < il.Length; i++)
                    {
                        // ldstr <user string token 0x70xxxxxx>
                        if (il[i] != 0x72 || il[i + 4] != 0x70)
                        {
                            continue;
                        }
                        int offset = BitConverter.ToInt32(il, i + 1) & 0xFFFFFF;
                        string s;
                        try
                        {
                            s = md.GetUserString(MetadataTokens.UserStringHandle(offset));
                        }
                        catch (BadImageFormatException)
                        {
                            continue;
                        }
                        if (s.Length > best.Length)
                        {
                            best = s;
                        }
                    }
                }
            }
            Assert.True(best.Contains("credits.txt", StringComparison.Ordinal), "GuiScreenCredits' credits literal not found in VintagestoryLib.dll.");
            return best;
        }
    }
}

/// <summary>Scrolling credits geometry and timing: <see cref="UixCreditsRoll"/>.</summary>
public class UixCreditsRollTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static UixCreditLine H(string text) => new(UixCreditLineKind.Heading, text);

    private static UixCreditLine N(string text) => new(UixCreditLineKind.Name, text);

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixCreditsRoll.NameLineHeight);
        Assert.Equal(34f, UixCreditsRoll.HeadingLineHeight);
        Assert.Equal(22f, UixCreditsRoll.SectionGap);
        Assert.Equal(14f, UixCreditsRoll.ScrollSpeed);
        Assert.Equal(64f, UixCreditsRoll.FadeHeight);
        Assert.Equal(16f, UixCreditsRoll.NameFontSize);
        Assert.Equal(20f, UixCreditsRoll.HeadingFontSize);
    }

    [Fact]
    public void LineHeight_PerKind()
    {
        Assert.Equal(34f, UixCreditsRoll.LineHeight(UixCreditLineKind.Heading));
        Assert.Equal(24f, UixCreditsRoll.LineHeight(UixCreditLineKind.Name));
    }

    // ---------- LineTops ----------

    [Fact]
    public void LineTops_SectionGapNotBeforeFirstHeading_FinalEntryIsContentHeight()
    {
        float[] tops = UixCreditsRoll.LineTops(new[] { H("A"), N("a"), N("b"), H("B"), N("c") }, 1f);
        Assert.Equal(new[] { 0f, 34f, 58f, 104f, 138f, 162f }, tops);
    }

    [Fact]
    public void LineTops_ScaleMultipliesEverything()
    {
        float[] tops = UixCreditsRoll.LineTops(new[] { H("A"), N("a"), N("b"), H("B"), N("c") }, 2f);
        Assert.Equal(new[] { 0f, 68f, 116f, 208f, 276f, 324f }, tops);
    }

    [Fact]
    public void LineTops_NameFirst_HeadingLaterGetsGap()
    {
        Assert.Equal(new[] { 0f, 46f, 80f }, UixCreditsRoll.LineTops(new[] { N("a"), H("B") }, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void LineTops_InvalidScale_TreatedAsOne(float scale)
    {
        Assert.Equal(new[] { 0f, 24f, 48f }, UixCreditsRoll.LineTops(new[] { N("a"), N("b") }, scale));
    }

    [Fact]
    public void LineTops_Empty_SingleZero()
    {
        Assert.Equal(new[] { 0f }, UixCreditsRoll.LineTops(Array.Empty<UixCreditLine>(), 1f));
    }

    [Fact]
    public void LineTops_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCreditsRoll.LineTops(null!, 1f));
    }

    // ---------- ContentTop ----------

    // content 200, viewport 100, speed 10: one cycle = 300 px = 30 s.

    [Theory]
    [InlineData(100f)]
    [InlineData(0f)]
    [InlineData(-50f)]
    [InlineData(-199f)]
    [InlineData(99.5f)]
    public void ContentTop_AtTimeZero_IsStartTop(float startTop)
    {
        Near(startTop, UixCreditsRoll.ContentTop(0d, 10f, 200f, 100f, startTop));
    }

    [Theory]
    [InlineData(1d, 90f)]
    [InlineData(10d, 0f)]
    [InlineData(29d, -190f)]
    [InlineData(29.9d, -199f)]
    [InlineData(30d, 100f)] // content bottom left the top edge: re-enters from the bottom
    [InlineData(31d, 90f)]
    [InlineData(65d, 50f)]
    public void ContentTop_ScrollsUpAndLoops(double t, float expected)
    {
        Near(expected, UixCreditsRoll.ContentTop(t, 10f, 200f, 100f, 100f));
    }

    [Fact]
    public void ContentTop_PeriodicWithCycle_AlwaysInRange()
    {
        for (double t = 0d; t < 120d; t += 0.37d)
        {
            float a = UixCreditsRoll.ContentTop(t, 10f, 200f, 100f, 40f);
            float b = UixCreditsRoll.ContentTop(t + 30d, 10f, 200f, 100f, 40f);
            Near(a, b);
            Assert.InRange(a, -200f - Eps, 100f + Eps);
        }
    }

    [Fact]
    public void ContentTop_LargeElapsed_StaysInRange()
    {
        float top = UixCreditsRoll.ContentTop(1e7d, UixCreditsRoll.ScrollSpeed, 10000f, 400f, 400f);
        Assert.InRange(top, -10000f, 400f);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-5d)]
    public void ContentTop_InvalidElapsed_TreatedAsZero(double t)
    {
        Near(40f, UixCreditsRoll.ContentTop(t, 10f, 200f, 100f, 40f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-10f)]
    [InlineData(0f)]
    public void ContentTop_InvalidOrZeroSpeed_Stands(float speed)
    {
        Near(40f, UixCreditsRoll.ContentTop(12d, speed, 200f, 100f, 40f));
    }

    [Theory]
    [InlineData(500f, 100f)] // below the column: clamped to the bottom edge
    [InlineData(-1000f, 100f)] // above the content height: clamped to -content, the same loop position as the bottom edge
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    public void ContentTop_StartTopClampedOrZero(float startTop, float expected)
    {
        Near(expected, UixCreditsRoll.ContentTop(0d, 10f, 200f, 100f, startTop));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(-5f, -5f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.NaN, float.NaN)]
    public void ContentTop_NoContentNoViewport_Zero(float content, float viewport)
    {
        Assert.Equal(0f, UixCreditsRoll.ContentTop(3d, 10f, content, viewport, 50f));
    }

    [Fact]
    public void ContentTop_ZeroViewport_LoopsOverContentOnly()
    {
        // cycle = content (200): stays within [-200, 0].
        for (double t = 0d; t < 60d; t += 1.3d)
        {
            Assert.InRange(UixCreditsRoll.ContentTop(t, 10f, 200f, 0f, 0f), -200f - Eps, 0f + Eps);
        }
        Near(-50f, UixCreditsRoll.ContentTop(5d, 10f, 200f, 0f, 0f));
    }

    [Fact]
    public void ContentTop_ZeroContent_LoopsOverViewport()
    {
        Near(60f, UixCreditsRoll.ContentTop(4d, 10f, 0f, 100f, 100f));
        Near(100f, UixCreditsRoll.ContentTop(10d, 10f, 0f, 100f, 100f));
    }

    // ---------- FadeAlpha ----------

    [Theory]
    [InlineData(-0.01f)]
    [InlineData(200.01f)]
    [InlineData(-1000f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void FadeAlpha_OutsideColumn_Zero(float centerY)
    {
        Assert.Equal(0f, UixCreditsRoll.FadeAlpha(centerY, 200f, 64f));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(200f, 0f)]
    [InlineData(32f, 0.5f)]
    [InlineData(168f, 0.5f)]
    [InlineData(64f, 1f)]
    [InlineData(100f, 1f)]
    [InlineData(136f, 1f)]
    [InlineData(16f, 0.15625f)] // smoothstep(0.25)
    public void FadeAlpha_EdgesZero_MiddleOne_SmoothBetween(float centerY, float expected)
    {
        Near(expected, UixCreditsRoll.FadeAlpha(centerY, 200f, 64f));
    }

    [Fact]
    public void FadeAlpha_SymmetricAndMonotonicIntoTheMiddle()
    {
        float previous = -1f;
        for (float y = 0f; y <= 100f; y += 0.5f)
        {
            float a = UixCreditsRoll.FadeAlpha(y, 200f, 64f);
            Near(a, UixCreditsRoll.FadeAlpha(200f - y, 200f, 64f));
            Assert.InRange(a, 0f, 1f);
            Assert.True(a >= previous - 1e-6f, $"not monotonic at {y}");
            previous = a;
        }
    }

    [Fact]
    public void FadeAlpha_ViewportShorterThanTwoFades_PeaksBelowOne()
    {
        Near(0.5f, UixCreditsRoll.FadeAlpha(32f, 64f, 64f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    public void FadeAlpha_NoFade_OneInsideZeroOutside(float fade)
    {
        Assert.Equal(1f, UixCreditsRoll.FadeAlpha(0f, 200f, fade));
        Assert.Equal(1f, UixCreditsRoll.FadeAlpha(200f, 200f, fade));
        Assert.Equal(1f, UixCreditsRoll.FadeAlpha(50f, 200f, fade));
        Assert.Equal(0f, UixCreditsRoll.FadeAlpha(201f, 200f, fade));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void FadeAlpha_NoViewport_Zero(float viewport)
    {
        Assert.Equal(0f, UixCreditsRoll.FadeAlpha(0f, viewport, 64f));
    }

    // ---------- VisibleRange ----------

    private static readonly float[] FiveNames = { 0f, 24f, 48f, 72f, 96f, 120f };

    [Theory]
    [InlineData(0f, 50f, 0, 3)] // line 2 (48..72) partly inside at the bottom
    [InlineData(-30f, 50f, 1, 4)] // line 1 partly at the top, line 3 (72..96 -> 42..66) starts inside
    [InlineData(-24f, 50f, 1, 4)] // line 0 ends exactly at the top edge: not visible
    [InlineData(-23.9f, 50f, 0, 4)]
    [InlineData(26f, 50f, 0, 1)] // line 1 would start exactly at the bottom edge: not visible
    [InlineData(10f, 500f, 0, 5)] // everything
    [InlineData(-110f, 50f, 4, 5)] // only the last line's tail
    public void VisibleRange_PartialLinesAtBothEdges(float contentTop, float viewport, int first, int end)
    {
        Assert.Equal((first, end), UixCreditsRoll.VisibleRange(FiveNames, contentTop, viewport));
    }

    [Theory]
    [InlineData(50f)] // content starts at the bottom edge
    [InlineData(1000f)] // far below
    [InlineData(-120f)] // content bottom exactly at the top edge
    [InlineData(-5000f)] // far above
    public void VisibleRange_ContentOutside_Empty(float contentTop)
    {
        (int first, int end) = UixCreditsRoll.VisibleRange(FiveNames, contentTop, 50f);
        Assert.Equal(first, end);
        Assert.InRange(first, 0, 5);
    }

    [Fact]
    public void VisibleRange_Degenerate_Empty()
    {
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(new[] { 0f }, 0f, 100f));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(Array.Empty<float>(), 0f, 100f));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(FiveNames, 0f, 0f));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(FiveNames, 0f, -10f));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(FiveNames, 0f, float.NaN));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(FiveNames, float.NaN, 100f));
        Assert.Equal((0, 0), UixCreditsRoll.VisibleRange(FiveNames, float.NegativeInfinity, 100f));
        Assert.Throws<ArgumentNullException>(() => UixCreditsRoll.VisibleRange(null!, 0f, 100f));
    }

    [Fact]
    public void VisibleRange_MatchesBruteForce_OverAFullScrollCycle()
    {
        // Mixed headings / names with section gaps; a line's extent is [tops[i], tops[i + 1]).
        var lines = new List<UixCreditLine>();
        for (int s = 0; s < 6; s++)
        {
            lines.Add(H("H" + s));
            for (int n = 0; n < 3 + s; n++)
            {
                lines.Add(N($"n{s}.{n}"));
            }
        }
        float[] tops = UixCreditsRoll.LineTops(lines, 1.5f);
        float content = tops[^1];
        const float viewport = 173f;
        for (double t = 0d; t < (content + viewport) / 14d + 2d; t += 0.211d)
        {
            float top = UixCreditsRoll.ContentTop(t, 14f, content, viewport, viewport);
            (int first, int end) = UixCreditsRoll.VisibleRange(tops, top, viewport);
            int[] expected = Enumerable.Range(0, lines.Count)
                .Where(i => tops[i] < viewport - top && tops[i + 1] > -top)
                .ToArray();
            if (expected.Length == 0)
            {
                Assert.Equal(first, end);
            }
            else
            {
                Assert.True(expected[0] == first && expected[^1] + 1 == end,
                    $"t={t} top={top}: got [{first}, {end}), expected [{expected[0]}, {expected[^1] + 1})");
            }
        }
    }
}

/// <summary>Main menu geometry: <see cref="UixMainMenuLayout"/>.</summary>
public class UixMainMenuLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(160f, UixMainMenuLayout.WorldTabWidth);
        Assert.Equal(34f, UixMainMenuLayout.WorldTabHeight);
        Assert.Equal(4f, UixMainMenuLayout.WorldTabSpacing);
        Assert.Equal(6f, UixMainMenuLayout.WorldTabDialogGap);
        Assert.Equal(0f, UixMainMenuLayout.WorldTabIndent);
        Assert.Equal(4f, UixMainMenuLayout.WorldTabStripPadding);
        Assert.Equal(16f, UixMainMenuLayout.WorldTabFontSize);
    }

    // ---------- WorldTabs / WorldTabStrip ----------

    private static readonly UixRect Dialog = new(100f, 200f, 600f, 400f);

    [Fact]
    public void WorldTabs_InStripAboveDialog_PaddedAndSpaced()
    {
        // Strip top = 200 - (6 + 4 + 34) - 4 = 152; tabs 4 in: y 156, x 104 / 268 (160 wide, 4 apart).
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 2, 1f);
        Assert.Equal(new[] { new UixRect(104f, 156f, 160f, 34f), new UixRect(268f, 156f, 160f, 34f) }, tabs);
        Near(4f, tabs[1].X - tabs[0].Right);
        // The strip's bottom (tab bottom + padding) sits WorldTabDialogGap above the dialog.
        Near(Dialog.Y - 6f, tabs[0].Bottom + 4f);
    }

    [Fact]
    public void WorldTabs_PaddingSpacingAndSizeScaled()
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 2, 2f);
        Assert.Equal(new[] { new UixRect(108f, 112f, 320f, 68f), new UixRect(436f, 112f, 320f, 68f) }, tabs);
        Near(8f, tabs[1].X - tabs[0].Right);
        Near(Dialog.Y - 12f, tabs[0].Bottom + 8f);
    }

    [Theory]
    [InlineData(20f)]
    [InlineData(0f)]
    [InlineData(-50f)]
    public void WorldTabs_StripClampedAtWindowTop(float dialogY)
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog with { Y = dialogY }, 2, 1f);
        Assert.All(tabs, t => Assert.Equal(4f, t.Y)); // strip at y 0, tabs one padding below
        Assert.All(tabs, t => Assert.Equal(34f, t.Height));
        Assert.Equal(0f, UixMainMenuLayout.WorldTabStrip(tabs, 1f).Y);
    }

    [Fact]
    public void WorldTabs_ExactlyFits_NotClamped()
    {
        // The strip needs 6 + 4 + 34 + 4 = 48 above the dialog.
        Assert.Equal(4f, UixMainMenuLayout.WorldTabs(Dialog with { Y = 48f }, 1, 1f)[0].Y);
        Assert.Equal(5f, UixMainMenuLayout.WorldTabs(Dialog with { Y = 49f }, 1, 1f)[0].Y);
        Assert.Equal(1f, UixMainMenuLayout.WorldTabStrip(UixMainMenuLayout.WorldTabs(Dialog with { Y = 49f }, 1, 1f), 1f).Y);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void WorldTabs_NoTabs_Empty(int count)
    {
        Assert.Empty(UixMainMenuLayout.WorldTabs(Dialog, count, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void WorldTabs_InvalidScale_TreatedAsOne(float scale)
    {
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 2, 1f), UixMainMenuLayout.WorldTabs(Dialog, 2, scale));
    }

    // ---------- WorldTabs(contentWidths): tabs grown to their content (ExtraBold / long translations) ----------

    public static IEnumerable<object[]> Scales() => new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f }.Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(Scales))]
    public void WorldTabs_CountOverload_SameAsOldPixelStack(float scale)
    {
        // Before the content overload the row was UixPixel.Stack(dialog.X + (indent + padding) * s, 160, 4, s).
        UixPixelStack row = UixPixel.Stack(Dialog.X + (0f + 4f) * scale, 160f, 4f, scale);
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 3, scale);
        Assert.Equal(3, tabs.Length);
        for (int i = 0; i < tabs.Length; i++)
        {
            Assert.Equal(row.Start(i), tabs[i].X);
            Assert.Equal(row.Size, tabs[i].Width);
        }
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void WorldTabs_ContentsWithinDesignWidth_EqualCountOverload(float scale)
    {
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 2, scale), UixMainMenuLayout.WorldTabs(Dialog, new[] { 0f, 0f }, scale));
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 2, scale), UixMainMenuLayout.WorldTabs(Dialog, new[] { 100f, 160f }, scale));
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 3, scale), UixMainMenuLayout.WorldTabs(Dialog, new[] { 160f, 12.5f, 159.9f }, scale));
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 2, scale),
            UixMainMenuLayout.WorldTabs(Dialog, new[] { float.NaN, float.NegativeInfinity }, scale));
    }

    [Fact]
    public void WorldTabs_WiderContent_GrowsThatTab_Scale1()
    {
        // 200.3 -> ceil 201; the next tab follows 4 px after it.
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, new[] { 100f, 200.3f, 120f }, 1f);
        Assert.Equal(new[]
        {
            new UixRect(104f, 156f, 160f, 34f),
            new UixRect(268f, 156f, 201f, 34f),
            new UixRect(473f, 156f, 160f, 34f),
        }, tabs);
    }

    [Fact]
    public void WorldTabs_WiderContent_Scale1_5_WholePx()
    {
        // x = R(100 + 4 * 1.5) = 106; widths R(160 * 1.5) = 240 and R(201 * 1.5) = R(301.5) = 302; gap R(6) = 6.
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, new[] { 100f, 200.3f }, 1.5f);
        Assert.Equal(106f, tabs[0].X);
        Assert.Equal(240f, tabs[0].Width);
        Assert.Equal(352f, tabs[1].X);
        Assert.Equal(302f, tabs[1].Width);
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void WorldTabs_MixedContent_EqualWholePxGaps_SameRowGeometry(float scale)
    {
        float[] contents = { 171.2f, 90f, 250.7f, 160.01f };
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, contents, scale);
        UixRect[] equal = UixMainMenuLayout.WorldTabs(Dialog, contents.Length, scale);
        float gap = UixPixel.RoundHalfUp(4f * scale);
        Assert.Equal(equal[0].X, tabs[0].X);
        for (int i = 0; i < tabs.Length; i++)
        {
            Assert.Equal(MathF.Round(tabs[i].X), tabs[i].X);
            Assert.Equal(MathF.Round(tabs[i].Width), tabs[i].Width);
            Assert.Equal(UixPixel.RoundHalfUp(Math.Max(160f, MathF.Ceiling(contents[i])) * scale), tabs[i].Width);
            Assert.True(tabs[i].Width >= equal[i].Width);
            Assert.Equal(equal[i].Y, tabs[i].Y);
            Assert.Equal(equal[i].Height, tabs[i].Height);
            if (i > 0)
            {
                Assert.Equal(gap, tabs[i].X - tabs[i - 1].Right);
            }
        }
    }

    [Fact]
    public void WorldTabs_EmptyContents_Empty_NullThrows()
    {
        Assert.Empty(UixMainMenuLayout.WorldTabs(Dialog, Array.Empty<float>(), 1f));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuLayout.WorldTabs(Dialog, (IReadOnlyList<float>)null!, 1f));
    }

    [Fact]
    public void WorldTabStrip_GrowsWithWiderTabs()
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, new[] { 100f, 200.3f }, 1f);
        // 104 .. 469 grown by the 4 px padding.
        Assert.Equal(new UixRect(100f, 152f, 373f, 42f), UixMainMenuLayout.WorldTabStrip(tabs, 1f));
    }

    [Fact]
    public void WorldTabStrip_TabsUnionGrownByPadding()
    {
        Assert.Equal(new UixRect(100f, 152f, 332f, 42f), UixMainMenuLayout.WorldTabStrip(UixMainMenuLayout.WorldTabs(Dialog, 2, 1f), 1f));
        Assert.Equal(new UixRect(100f, 104f, 664f, 84f), UixMainMenuLayout.WorldTabStrip(UixMainMenuLayout.WorldTabs(Dialog, 2, 2f), 2f));
        // Starts at the dialog's left edge (indent 0), ends WorldTabDialogGap above it.
        UixRect strip = UixMainMenuLayout.WorldTabStrip(UixMainMenuLayout.WorldTabs(Dialog, 2, 1f), 1f);
        Assert.Equal(Dialog.X, strip.X);
        Assert.Equal(Dialog.Y - 6f, strip.Bottom);
    }

    [Fact]
    public void WorldTabStrip_Empty_Default_Null_Throws()
    {
        Assert.Equal(default, UixMainMenuLayout.WorldTabStrip(Array.Empty<UixRect>(), 1f));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuLayout.WorldTabStrip(null!, 1f));
    }

    // R13: tab width and spacing rounded each, tabs placed by the whole-px pitch, so every space between two tabs is equal.
    [Theory]
    [InlineData(1.125f, 180f, 5f)]
    [InlineData(1.25f, 200f, 5f)]
    [InlineData(1.375f, 220f, 6f)]
    [InlineData(1.5f, 240f, 6f)]
    public void WorldTabs_FractionalScale_WholePx_EqualSpacing(float scale, float width, float spacing)
    {
        static bool Whole(float v) => float.IsFinite(v) && v == MathF.Floor(v);
        foreach (UixRect dialog in new[] { Dialog, new UixRect(100.3f, 200.7f, 600f, 400f), new UixRect(33.6f, 512.25f, 640f, 480f) })
        {
            UixRect[] tabs = UixMainMenuLayout.WorldTabs(dialog, 4, scale);
            Assert.Equal(4, tabs.Length);
            foreach (UixRect t in tabs)
            {
                Assert.True(Whole(t.X) && Whole(t.Y) && Whole(t.Width) && Whole(t.Height), $"tab {t} not on whole px at scale {scale}");
                Assert.Equal(width, t.Width);
                Assert.Equal(tabs[0].Y, t.Y);
                Assert.Equal(tabs[0].Height, t.Height);
            }
            for (int i = 1; i < tabs.Length; i++)
            {
                Assert.Equal(spacing, tabs[i].X - tabs[i - 1].Right);
                Assert.Equal(width + spacing, tabs[i].X - tabs[i - 1].X);
            }

            UixRect strip = UixMainMenuLayout.WorldTabStrip(tabs, scale);
            Assert.True(Whole(strip.X) && Whole(strip.Y) && Whole(strip.Width) && Whole(strip.Height), $"strip {strip} not on whole px");
            float pad = UixPixel.RoundHalfUp(4f * scale);
            Assert.Equal(UixMainMenuLayout.Union(tabs).Inflate(pad), strip);
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void WorldTabs_AndStrip_NonFiniteScale_TreatedAsOne(float scale)
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 3, scale);
        Assert.Equal(UixMainMenuLayout.WorldTabs(Dialog, 3, 1f), tabs);
        Assert.Equal(UixMainMenuLayout.WorldTabStrip(tabs, 1f), UixMainMenuLayout.WorldTabStrip(tabs, scale));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void WorldTabStrip_InvalidScale_TreatedAsOne(float scale)
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 2, 1f);
        Assert.Equal(UixMainMenuLayout.WorldTabStrip(tabs, 1f), UixMainMenuLayout.WorldTabStrip(tabs, scale));
    }

    // ---------- HitTest / Union ----------

    private static readonly UixRect[] Pair = { new(0f, 0f, 10f, 10f), new(10f, 0f, 10f, 10f) };

    [Theory]
    [InlineData(0f, 0f, 0)]
    [InlineData(9.99f, 9.99f, 0)]
    [InlineData(10f, 5f, 1)] // right edge of the first is exclusive
    [InlineData(19.99f, 0f, 1)]
    [InlineData(20f, 5f, -1)]
    [InlineData(5f, 10f, -1)] // bottom edge exclusive
    [InlineData(-0.01f, 5f, -1)]
    [InlineData(5f, -0.01f, -1)]
    [InlineData(float.NaN, 5f, -1)]
    public void HitTest_RightAndBottomExclusive(float x, float y, int expected)
    {
        Assert.Equal(expected, UixMainMenuLayout.HitTest(Pair, x, y));
    }

    [Fact]
    public void HitTest_Overlap_FirstWins_EmptyList_None()
    {
        UixRect[] overlap = { new(0f, 0f, 10f, 10f), new(5f, 5f, 10f, 10f) };
        Assert.Equal(0, UixMainMenuLayout.HitTest(overlap, 7f, 7f));
        Assert.Equal(1, UixMainMenuLayout.HitTest(overlap, 12f, 12f));
        Assert.Equal(-1, UixMainMenuLayout.HitTest(Array.Empty<UixRect>(), 0f, 0f));
        Assert.Equal(-1, UixMainMenuLayout.HitTest(new[] { default(UixRect) }, 0f, 0f)); // zero-size rect never hit
        Assert.Throws<ArgumentNullException>(() => UixMainMenuLayout.HitTest(null!, 0f, 0f));
    }

    [Fact]
    public void HitTest_WorldTabs_FindsEachTab_GapBetweenMisses()
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 2, 1f);
        Assert.Equal(0, UixMainMenuLayout.HitTest(tabs, tabs[0].CenterX, tabs[0].CenterY));
        Assert.Equal(1, UixMainMenuLayout.HitTest(tabs, tabs[1].CenterX, tabs[1].CenterY));
        Assert.Equal(-1, UixMainMenuLayout.HitTest(tabs, tabs[0].Right + 2f, tabs[0].CenterY));
    }

    [Fact]
    public void Union_BoundingBox()
    {
        Assert.Equal(new UixRect(0f, 0f, 25f, 35f), UixMainMenuLayout.Union(new[] { new UixRect(0f, 0f, 10f, 10f), new UixRect(20f, 5f, 5f, 30f) }));
        Assert.Equal(new UixRect(-5f, -3f, 15f, 13f), UixMainMenuLayout.Union(new[] { new UixRect(0f, 0f, 10f, 10f), new UixRect(-5f, -3f, 1f, 1f) }));
        Assert.Equal(new UixRect(1f, 2f, 3f, 4f), UixMainMenuLayout.Union(new[] { new UixRect(1f, 2f, 3f, 4f) }));
    }

    [Fact]
    public void Union_WorldTabs_IsTheStrip()
    {
        UixRect[] tabs = UixMainMenuLayout.WorldTabs(Dialog, 2, 1f);
        Assert.Equal(new UixRect(104f, 156f, 324f, 34f), UixMainMenuLayout.Union(tabs));
        Assert.Equal(UixMainMenuLayout.Union(tabs).Inflate(4f), UixMainMenuLayout.WorldTabStrip(tabs, 1f));
    }

    [Fact]
    public void Union_Empty_Default_Null_Throws()
    {
        Assert.Equal(default, UixMainMenuLayout.Union(Array.Empty<UixRect>()));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuLayout.Union(null!));
    }

    // Vanilla 1.22.7 GuiCompositeMainMenuLeft.updateButtonActiveFlag reads, in this order: singleplayer, multiplayer,
    // gameserver (null-safe "?."), settings, credits, mods, quit. Every non-null-safe key must exist in the rebuilt sidebar.
    private static readonly string[] VanillaKeysInOrder = { "singleplayer", "multiplayer", "settings", "credits", "mods", "quit" };

    [Fact]
    public void VanillaRequiredButtonKeys_ExactVanillaOrder()
    {
        Assert.Equal(VanillaKeysInOrder, UixMainMenuLayout.VanillaRequiredButtonKeys);
    }

    [Fact]
    public void VanillaRequiredButtonKeys_ExcludesNullSafeGameserver_NoDuplicates()
    {
        Assert.DoesNotContain("gameserver", UixMainMenuLayout.VanillaRequiredButtonKeys);
        Assert.Equal(UixMainMenuLayout.VanillaRequiredButtonKeys.Count, UixMainMenuLayout.VanillaRequiredButtonKeys.Distinct().Count());
    }

    [Fact]
    public void MissingVanillaButtonKeys_WorldsLayout_MultiplayerAndCredits()
    {
        // Worlds mode: one "singleplayer" (Worlds) button, no multiplayer, no credits.
        Assert.Equal(new[] { "multiplayer", "credits" },
            UixMainMenuLayout.MissingVanillaButtonKeys(new[] { "singleplayer", "settings", "mods", "quit" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_WorldsLayoutWithGameserver_MultiplayerAndCredits()
    {
        Assert.Equal(new[] { "multiplayer", "credits" },
            UixMainMenuLayout.MissingVanillaButtonKeys(new[] { "singleplayer", "gameserver", "settings", "mods", "quit" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_SingleplayerAndMultiplayer_OnlyCredits()
    {
        Assert.Equal(new[] { "credits" },
            UixMainMenuLayout.MissingVanillaButtonKeys(new[] { "singleplayer", "multiplayer", "settings", "mods", "quit" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_AllPresent_Empty()
    {
        Assert.Empty(UixMainMenuLayout.MissingVanillaButtonKeys(VanillaKeysInOrder));
        Assert.Empty(UixMainMenuLayout.MissingVanillaButtonKeys(
            new[] { "quit", "gameserver", "mods", "credits", "settings", "multiplayer", "singleplayer", "extra" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_NonePresent_AllInVanillaOrder()
    {
        Assert.Equal(VanillaKeysInOrder, UixMainMenuLayout.MissingVanillaButtonKeys(Array.Empty<string>()));
    }

    [Fact]
    public void MissingVanillaButtonKeys_ResultInVanillaOrder_RegardlessOfInputOrder()
    {
        Assert.Equal(new[] { "multiplayer", "credits", "quit" },
            UixMainMenuLayout.MissingVanillaButtonKeys(new[] { "mods", "settings", "singleplayer" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_CaseSensitive_LikeGetButton()
    {
        Assert.Equal(new[] { "credits" },
            UixMainMenuLayout.MissingVanillaButtonKeys(new[] { "singleplayer", "multiplayer", "settings", "Credits", "mods", "quit" }));
    }

    [Fact]
    public void MissingVanillaButtonKeys_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixMainMenuLayout.MissingVanillaButtonKeys(null!));
    }

    // ---------- StripKey (audit ST-02) ----------

    private const int KeyTab = (int)Vintagestory.API.Client.GlKeys.Tab;

    [Fact]
    public void StripKey_Unfocused_TabWithoutShiftAndDialogFocus_Enters()
    {
        Assert.Equal(UixStripKey.Enter, UixMainMenuLayout.StripKey(KeyTab, shift: false, stripFocused: false, dialogHasFocus: false));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void StripKey_Unfocused_ShiftTabOrDialogFocus_IsVanillas(bool shift, bool dialogHasFocus)
    {
        Assert.Equal(UixStripKey.None, UixMainMenuLayout.StripKey(KeyTab, shift, stripFocused: false, dialogHasFocus));
    }

    [Theory]
    [InlineData(Vintagestory.API.Client.GlKeys.Left)]
    [InlineData(Vintagestory.API.Client.GlKeys.Right)]
    [InlineData(Vintagestory.API.Client.GlKeys.Enter)]
    [InlineData(Vintagestory.API.Client.GlKeys.Space)]
    [InlineData(Vintagestory.API.Client.GlKeys.Escape)]
    public void StripKey_Unfocused_OtherKeys_AreVanillas(Vintagestory.API.Client.GlKeys key)
    {
        Assert.Equal(UixStripKey.None, UixMainMenuLayout.StripKey((int)key, false, stripFocused: false, dialogHasFocus: false));
    }

    [Theory]
    [InlineData(Vintagestory.API.Client.GlKeys.Left, false, UixStripKey.Previous)]
    [InlineData(Vintagestory.API.Client.GlKeys.Right, false, UixStripKey.Next)]
    [InlineData(Vintagestory.API.Client.GlKeys.Enter, false, UixStripKey.Activate)]
    [InlineData(Vintagestory.API.Client.GlKeys.KeypadEnter, false, UixStripKey.Activate)]
    [InlineData(Vintagestory.API.Client.GlKeys.Space, false, UixStripKey.Activate)]
    [InlineData(Vintagestory.API.Client.GlKeys.Tab, false, UixStripKey.Leave)]
    [InlineData(Vintagestory.API.Client.GlKeys.Tab, true, UixStripKey.Leave)]
    [InlineData(Vintagestory.API.Client.GlKeys.Escape, false, UixStripKey.Leave)] // leaves the strip (and stays vanilla's)
    [InlineData(Vintagestory.API.Client.GlKeys.Up, false, UixStripKey.None)]
    [InlineData(Vintagestory.API.Client.GlKeys.A, false, UixStripKey.None)]
    public void StripKey_Focused(Vintagestory.API.Client.GlKeys key, bool shift, UixStripKey expected)
    {
        Assert.Equal(expected, UixMainMenuLayout.StripKey((int)key, shift, stripFocused: true, dialogHasFocus: false));
    }

    [Theory]
    [InlineData(Vintagestory.API.Client.GlKeys.Left, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Right, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Enter, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.KeypadEnter, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Space, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Tab, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Tab, true)]
    [InlineData(Vintagestory.API.Client.GlKeys.Escape, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.Up, false)]
    [InlineData(Vintagestory.API.Client.GlKeys.A, true)]
    public void StripKey_FocusedWhileDialogElementFocused_EveryKeyLeaves(Vintagestory.API.Client.GlKeys key, bool shift)
    {
        // A focused dialog element (e.g. a text field the screen focused) gets every key: the strip gives up its focus.
        Assert.Equal(UixStripKey.Leave, UixMainMenuLayout.StripKey((int)key, shift, stripFocused: true, dialogHasFocus: true));
    }
}

/// <summary>
/// The main menu screen (screen layout port 2026-12-05): <see cref="UixMainMenuScreenLayout"/>. Window sizes 1280x720 /
/// 1920x1080 / 2560x1440 at several GUI scales; vanilla's sidebar is 303 px times the GUI scale wide; the logo is the shipped
/// 2000 x 1022 PNG; the buttons are ornate Md bars (44 px).
/// </summary>
public class UixMainMenuScreenLayoutTests
{
    private const float Eps = 1e-3f;
    private const float Aspect = 2000f / 1022f;
    private const float Md = 44f;
    private const float Sidebar = 303f;

    private static void Near(float expected, float actual, string? what = null) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual, string? what = null)
    {
        Near(expected.X, actual.X, $"{what} x");
        Near(expected.Y, actual.Y, $"{what} y");
        Near(expected.Width, actual.Width, $"{what} width");
        Near(expected.Height, actual.Height, $"{what} height");
    }

    private static UixMainMenuScreen Compute(float w, float h, float scale, int count = 4, float aspect = Aspect)
        => UixMainMenuScreenLayout.Compute(w, h, scale, Sidebar * scale, count, Md, aspect);

    /// <summary>The expected logo: the whole image contained in the whole window, centred on it.</summary>
    private static UixRect ExpectedLogo(float w, float h)
    {
        float logoH = Math.Min(w / Aspect, h);
        float logoW = logoH * Aspect;
        return new UixRect((w - logoW) / 2f, (h - logoH) / 2f, logoW, logoH);
    }

    private static void AssertFinite(UixRect r, string what)
    {
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), $"{what}: {r}");
        Assert.True(r.Width >= 0f && r.Height >= 0f, $"{what}: {r}");
    }

    private static void AssertAllFinite(UixMainMenuScreen m)
    {
        AssertFinite(m.Bar, "bar");
        AssertFinite(m.Credits, "credits");
        AssertFinite(m.Logo, "logo");
        AssertFinite(m.Greeting, "greeting");
        Assert.NotNull(m.Buttons);
        foreach (UixRect b in m.Buttons)
        {
            AssertFinite(b, "button");
        }
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixMainMenuScreenLayout.Padding);
        Assert.Equal(230f, UixMainMenuScreenLayout.HomeClickBottom);
        Assert.Equal(10f, UixMainMenuScreenLayout.ButtonGap);
        Assert.Equal(32f, UixMainMenuScreenLayout.BarHeight);
        Assert.Equal(12f, UixMainMenuScreenLayout.BarPadding);
        Assert.Equal(16f, UixMainMenuScreenLayout.ButtonsBarGap);
        Assert.Equal(24f, UixMainMenuScreenLayout.CenterGap);
        Assert.Equal(24f, UixMainMenuScreenLayout.Top);
        Assert.Equal(490f, UixMainMenuScreenLayout.GreetingWidth);
        Assert.Equal(210f, UixMainMenuScreenLayout.GreetingHeight);
        Assert.Equal(24f, UixMainMenuScreenLayout.GreetingBarGap);
        Assert.Equal(400f, UixMainMenuScreenLayout.CreditsWidth); // movie credits (FEAT-0057 c6, was 240)
        Assert.Equal(24f, UixMainMenuScreenLayout.CreditsMargin);
        Assert.Equal(96f, UixMainMenuScreenLayout.CreditsMinHeight);
        Assert.Equal(20f, UixMainMenuScreenLayout.GreetingCloseSize);
        Assert.Equal(6f, UixMainMenuScreenLayout.GreetingCloseInset);
    }

    // ---------- Reference layouts (playground mock sizes) ----------

    [Fact]
    public void Compute_1280x720_Scale1()
    {
        UixMainMenuScreen m = Compute(1280f, 720f, 1f);
        NearRect(new UixRect(0f, 688f, 1280f, 32f), m.Bar, "bar");
        // Stack 4 * 44 + 3 * 10 = 206 centred on the window (h / 2 = 360): 257.
        Assert.Equal(4, m.Buttons.Length);
        for (int i = 0; i < 4; i++)
        {
            NearRect(new UixRect(24f, 257f + i * 54f, 255f, 44f), m.Buttons[i], $"button {i}");
        }
        NearRect(new UixRect(856f, 0f, 400f, 688f), m.Credits, "credits");
        // Whole-window contain: as wide as the window (1280 x 654.1), centred vertically (y 33.0).
        NearRect(ExpectedLogo(1280f, 720f), m.Logo, "logo");
        Assert.Equal(0f, m.Logo.X);
        Assert.Equal(654f, MathF.Round(m.Logo.Height));
        Assert.Equal(33f, MathF.Round(m.Logo.Y));
        // Centre (640 + 856) / 2 = 748 would put the box at 503; clamped to 856 - 24 - 490 = 342 (still fits: zone 327..832).
        NearRect(new UixRect(342f, 454f, 490f, 210f), m.Greeting, "greeting");
        NearRect(new UixRect(806f, 460f, 20f, 20f), m.GreetingClose, "close");
    }

    [Fact]
    public void Compute_1920x1080_Scale1()
    {
        UixMainMenuScreen m = Compute(1920f, 1080f, 1f);
        NearRect(new UixRect(0f, 1048f, 1920f, 32f), m.Bar, "bar");
        NearRect(new UixRect(24f, 437f, 255f, 44f), m.Buttons[0], "button 0");
        NearRect(new UixRect(1496f, 0f, 400f, 1048f), m.Credits, "credits");
        // 1920 x 981.1 at y 49.4.
        NearRect(ExpectedLogo(1920f, 1080f), m.Logo, "logo");
        Assert.Equal(981f, MathF.Round(m.Logo.Height));
        Assert.Equal(49f, MathF.Round(m.Logo.Y));
        // Centre (960 + 1496) / 2 = 1228 would put the box at 983; clamped to 1496 - 24 - 490 = 982.
        NearRect(new UixRect(982f, 814f, 490f, 210f), m.Greeting, "greeting");
        NearRect(new UixRect(1446f, 820f, 20f, 20f), m.GreetingClose, "close");
    }

    [Fact]
    public void Compute_2000x800_Scale1()
    {
        UixMainMenuScreen m = Compute(2000f, 800f, 1f);
        NearRect(new UixRect(0f, 768f, 2000f, 32f), m.Bar, "bar");
        NearRect(new UixRect(24f, 297f, 255f, 44f), m.Buttons[0], "button 0");
        NearRect(new UixRect(1576f, 0f, 400f, 768f), m.Credits, "credits");
        // Centre (1000 + 1576) / 2 = 1288, not clamped.
        NearRect(new UixRect(1043f, 534f, 490f, 210f), m.Greeting, "greeting");
        NearRect(new UixRect(1507f, 540f, 20f, 20f), m.GreetingClose, "close");
    }

    [Fact]
    public void Compute_800x400_Scale1_ButtonsCentred_GreetingHidden()
    {
        UixMainMenuScreen m = Compute(800f, 400f, 1f);
        NearRect(new UixRect(0f, 368f, 800f, 32f), m.Bar, "bar");
        NearRect(new UixRect(24f, 97f, 255f, 44f), m.Buttons[0], "button 0");
        Assert.Equal(default, m.Greeting);
        Assert.Equal(default, m.GreetingClose);
    }

    [Fact]
    public void Compute_1920x1080_Scale2_GreetingHidden()
    {
        UixMainMenuScreen m = Compute(1920f, 1080f, 2f);
        NearRect(new UixRect(0f, 1016f, 1920f, 64f), m.Bar, "bar");
        // Stack 4 * 88 + 3 * 20 = 412 centred on the window: 540 - 206 = 334.
        for (int i = 0; i < 4; i++)
        {
            NearRect(new UixRect(48f, 334f + i * 108f, 510f, 88f), m.Buttons[i], $"button {i}");
        }
        NearRect(new UixRect(1072f, 0f, 800f, 1016f), m.Credits, "credits");
        // The logo ignores the GUI scale: whole-window contain.
        NearRect(ExpectedLogo(1920f, 1080f), m.Logo, "logo");
        // The 980 px greeting does not fit the 370 px zone.
        Assert.Equal(default, m.Greeting);
        Assert.Equal(default, m.GreetingClose);
    }

    [Fact]
    public void Compute_2560x1440_Scale2()
    {
        UixMainMenuScreen m = Compute(2560f, 1440f, 2f);
        NearRect(new UixRect(0f, 1376f, 2560f, 64f), m.Bar, "bar");
        NearRect(new UixRect(48f, 514f, 510f, 88f), m.Buttons[0], "button 0");
        NearRect(new UixRect(48f, 514f + 3f * 108f, 510f, 88f), m.Buttons[3], "button 3");
        NearRect(new UixRect(1712f, 0f, 800f, 1376f), m.Credits, "credits");
        // 2560 x 1308.2 at y 65.9.
        NearRect(ExpectedLogo(2560f, 1440f), m.Logo, "logo");
        Assert.Equal(1308f, MathF.Round(m.Logo.Height));
        Assert.Equal(66f, MathF.Round(m.Logo.Y));
        // Centre (1280 + 1712) / 2 = 1496 would put the box at 1006; clamped to 1712 - 48 - 980 = 684.
        NearRect(new UixRect(684f, 908f, 980f, 420f), m.Greeting, "greeting");
        NearRect(new UixRect(1612f, 920f, 40f, 40f), m.GreetingClose, "close");
    }

    // ---------- Invariants over sizes x GUI scales x button counts ----------

    public static IEnumerable<object[]> Sizes()
    {
        foreach ((float w, float h) in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1440f) })
        {
            foreach (float s in new[] { 1f, 1.25f, 1.5f, 2f })
            {
                foreach (int n in new[] { 4, 5 })
                {
                    yield return new object[] { w, h, s, n };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_BarEdgeToEdge_NothingOverlapsIt(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        NearRect(new UixRect(0f, h - 32f * s, w, 32f * s), m.Bar, "bar");
        float barTop = m.Bar.Y;
        Assert.False(m.Credits.Intersects(m.Bar), "credits");
        Assert.False(m.Greeting.Intersects(m.Bar), "greeting");
        Assert.All(m.Buttons, b => Assert.False(b.Intersects(m.Bar), $"button {b}"));
        Assert.True(m.Buttons[^1].Bottom <= barTop - 16f * s + Eps, "buttons keep their gap above the bar");
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_Buttons_LeftColumn_GapApart_CentredOnWindow(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        // R13: button height and gap rounded each, stacked by the whole-px pitch; column edges snapped (R2).
        float bh = UixPixel.RoundHalfUp(Md * s);
        float gap = UixPixel.RoundHalfUp(10f * s);
        float stack = count * bh + (count - 1) * gap;
        float latest = m.Bar.Y - 16f * s - stack;
        float x = UixPixel.RoundHalfUp(24f * s);
        float width = UixPixel.RoundHalfUp(Sidebar * s - 24f * s) - x;
        Assert.Equal(count, m.Buttons.Length);
        for (int i = 0; i < count; i++)
        {
            NearRect(new UixRect(x, m.Buttons[0].Y + i * (bh + gap), width, bh), m.Buttons[i], $"button {i}");
        }
        // Centred on the window (not on the space above the bar), kept clear of the bar, never above Top; the top snapped.
        Near(UixPixel.RoundHalfUp(Math.Max(24f * s, Math.Min(h / 2f - stack / 2f, latest))), m.Buttons[0].Y, "buttons top");
        // Every gap between two buttons is the same whole-px gap.
        for (int i = 1; i < count; i++)
        {
            Near(gap, m.Buttons[i].Y - m.Buttons[i - 1].Bottom, $"gap {i}");
        }
    }

    // ---------- R13 button stack at fractional GUI scales ----------

    private static bool Whole(float v) => float.IsFinite(v) && v == MathF.Floor(v);

    [Theory]
    [InlineData(1.125f, 50f, 61f)] // R(49.5) = 50, R(11.25) = 11
    [InlineData(1.25f, 55f, 68f)] // 55, R(12.5) = 13
    [InlineData(1.375f, 61f, 75f)] // R(60.5) = 61, R(13.75) = 14
    public void Compute_Buttons_FractionalScale_EqualPitch_WholePx(float s, float height, float pitch)
    {
        foreach ((float w, float h) in new[] { (1280f, 720f), (1920f, 1080f), (1366f, 768f), (2560f, 1440f), (1105f, 721f) })
        {
            foreach (int count in new[] { 4, 5, 6 })
            {
                UixMainMenuScreen m = Compute(w, h, s, count);
                Assert.Equal(count, m.Buttons.Length);
                foreach (UixRect b in m.Buttons)
                {
                    Assert.True(Whole(b.X) && Whole(b.Y) && Whole(b.Width) && Whole(b.Height), $"button {b} not on whole px at {w}x{h} s{s}");
                    Assert.Equal(height, b.Height);
                    Assert.Equal(m.Buttons[0].X, b.X);
                    Assert.Equal(m.Buttons[0].Width, b.Width);
                }
                for (int i = 1; i < count; i++)
                {
                    Assert.Equal(pitch, m.Buttons[i].Y - m.Buttons[i - 1].Y);
                    Assert.Equal(pitch - height, m.Buttons[i].Y - m.Buttons[i - 1].Bottom);
                }
            }
        }
    }

    [Fact]
    public void Compute_Buttons_Scale1125_ExactRects()
    {
        // 1920 x 1080, 5 buttons at 1.125: h 50, gap 11, stack 5 x 50 + 4 x 11 = 294, centred: 540 - 147 = 393. Column x R(27) = 27,
        // right edge R(303 x 1.125 - 27) = R(313.875) = 314 -> width 287.
        UixMainMenuScreen m = Compute(1920f, 1080f, 1.125f, 5);
        Assert.Equal(
            new[] { 393f, 454f, 515f, 576f, 637f }.Select(y => new UixRect(27f, y, 287f, 50f)).ToArray(),
            m.Buttons);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Compute_InvalidScale_ButtonsAsAtScaleOne(float s)
    {
        UixMainMenuScreen bad = UixMainMenuScreenLayout.Compute(1920f, 1080f, s, Sidebar, 5, Md, Aspect);
        UixMainMenuScreen one = UixMainMenuScreenLayout.Compute(1920f, 1080f, 1f, Sidebar, 5, Md, Aspect);
        Assert.Equal(one.Buttons, bad.Buttons);
        Assert.Equal(one.Bar, bad.Bar);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_Credits_RightColumn_TopToBar(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        // The 400 px column needs w - 424 s >= 303 s + 24 s; else the 240 px narrow column (w - 264 s >= 327 s, the old rule):
        // 1280 x 720 at GUI scale 2 gets the narrow one; hidden only when neither fits.
        float clear = Sidebar * s + 24f * s;
        bool wide = w - 424f * s >= clear;
        if (!wide && w - 264f * s < clear)
        {
            Assert.Equal(default, m.Credits);
            Assert.Equal(UixMainMenuCreditsMode.Hidden, m.CreditsMode);
            return;
        }
        NearRect(wide ? new UixRect(w - 424f * s, 0f, 400f * s, m.Bar.Y) : new UixRect(w - 264f * s, 0f, 240f * s, m.Bar.Y), m.Credits,
            "credits");
        Assert.Equal(wide ? UixMainMenuCreditsMode.Wide : UixMainMenuCreditsMode.Narrow, m.CreditsMode);
        Near(m.Bar.Y, m.Credits.Bottom, "credits end at the bar");
        Assert.True(m.Credits.X >= Sidebar * s + 24f * s - Eps, "credits clear the column");
        Assert.All(m.Buttons, b => Assert.False(b.Intersects(m.Credits)));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_Logo_UniformScale_ContainsInWholeWindow_Centred(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        Assert.True(m.Logo.Width > 0f && m.Logo.Height > 0f, "logo shown");

        // Uniform scale: the image's aspect is kept.
        Assert.True(Math.Abs(Aspect - m.Logo.Width / m.Logo.Height) <= 1e-4f, $"aspect {m.Logo.Width / m.Logo.Height}");
        // As large as the window allows: touches it on one axis, inside it on both.
        Assert.True(Math.Abs(m.Logo.Width - w) <= Eps || Math.Abs(m.Logo.Height - h) <= Eps, "logo fills the window on one axis");
        Assert.True(new UixRect(0f, 0f, w, h).Inflate(Eps).Contains(m.Logo), "logo in window");
        // Centred on the window, independent of the GUI scale and the button count.
        Near(w / 2f, m.Logo.CenterX, "logo centre x");
        Near(h / 2f, m.Logo.CenterY, "logo centre y");
        NearRect(ExpectedLogo(w, h), m.Logo, "logo");
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Compute_Greeting_RightOfCentre_AboveBar_OrHiddenWhenItDoesNotFit(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        float creditsLeft = m.Credits.Width > 0f ? m.Credits.X : w;
        float zoneLeft = Sidebar * s + 24f * s;
        float zoneRight = creditsLeft - 24f * s;
        bool fits = 490f * s <= zoneRight - zoneLeft + Eps && m.Bar.Y - 24f * s - 210f * s >= 24f * s - Eps;
        if (!fits)
        {
            Assert.Equal(default, m.Greeting);
            Assert.Equal(default, m.GreetingClose);
            return;
        }
        // Centred between the window centre and the credits' left edge, shifted left to clear the credits.
        float cx = (w / 2f + creditsLeft) / 2f;
        float x = Math.Clamp(cx - 245f * s, zoneLeft, zoneRight - 490f * s);
        NearRect(new UixRect(x, m.Bar.Y - 24f * s - 210f * s, 490f * s, 210f * s), m.Greeting, "greeting");
        Assert.True(m.Greeting.X >= Sidebar * s + 24f * s - Eps, "greeting clears the column");
        Assert.True(m.Greeting.Right <= m.Credits.X - 24f * s + Eps, "greeting clears the credits");
        Assert.All(m.Buttons, b => Assert.False(b.Intersects(m.Greeting)));
    }

    // ---------- Greeting fit boundaries ----------

    [Fact]
    public void Compute_Greeting_WidthBoundary()
    {
        // Zone width at scale 1 = w - 303 - 24 - 24 - 424 = w - 775: the 490 box needs w >= 1265.
        Near(490f, Compute(1265f, 720f, 1f).Greeting.Width, "fits exactly");
        Assert.Equal(default, Compute(1264f, 720f, 1f).Greeting);
    }

    [Fact]
    public void Compute_Greeting_HeightBoundary()
    {
        // Needs bar top - 24 - 210 >= 24: bar top 258, window 290.
        UixMainMenuScreen fits = Compute(1920f, 290f, 1f);
        Near(210f, fits.Greeting.Height, "fits exactly");
        Near(24f, fits.Greeting.Y, "greeting top at the zone top");
        Assert.Equal(default, Compute(1920f, 289f, 1f).Greeting);
    }

    // ---------- Small windows ----------

    [Fact]
    public void Compute_ShortWindow_ButtonsCentred_KeepBarGap()
    {
        // 1280x400: centred 200 - 103 = 97, inside vanilla's home zone (the mod hands button clicks to the button).
        UixMainMenuScreen m = Compute(1280f, 400f, 1f);
        Near(97f, m.Buttons[0].Y, "buttons top");
        Assert.True(m.Buttons[^1].Bottom <= 368f - 16f + Eps, "last button keeps the bar gap");
        Assert.True(m.Credits.Width > 0f, "credits still shown");
    }

    [Fact]
    public void Compute_LowWindow_StackPushedUpByTheBarGap()
    {
        // 1280x300: centred would be 150 - 103 = 47, but the bar (top 268) forces 268 - 16 - 206 = 46.
        UixMainMenuScreen m = Compute(1280f, 300f, 1f);
        Near(46f, m.Buttons[0].Y, "buttons top");
        Near(268f - 16f, m.Buttons[^1].Bottom, "last button bottom");
    }

    [Fact]
    public void Compute_TinyWindow_ButtonsNotAboveTop_CreditsAndGreetingHidden()
    {
        UixMainMenuScreen m = Compute(400f, 200f, 1f);
        // No room at all: the buttons start at Top (they may overlap the bar).
        Near(24f, m.Buttons[0].Y, "buttons top");
        Assert.Equal(default, m.Credits);
        Assert.Equal(default, m.Greeting);
        AssertAllFinite(m);
    }

    [Fact]
    public void Compute_NarrowWindow_CreditsHidden_LogoSpansWindowWidth()
    {
        // The wide credits need w - 424 >= 303 + 24 (w >= 751), the narrow fallback w - 264 >= 327 (w >= 591); below that, hidden.
        UixMainMenuScreen hidden = Compute(590f, 720f, 1f);
        Assert.Equal(default, hidden.Credits);
        Assert.Equal(UixMainMenuCreditsMode.Hidden, hidden.CreditsMode);
        Near(0f, hidden.Logo.X, "logo starts at the window's left edge");
        Near(590f, hidden.Logo.Right, "logo ends at the window's right edge");
        Near(240f, Compute(591f, 720f, 1f).Credits.Width, "narrow credits shown at the boundary");
        NearRect(new UixRect(486f, 0f, 240f, 688f), Compute(750f, 720f, 1f).Credits, "750: narrow");
        Near(400f, Compute(751f, 720f, 1f).Credits.Width, "wide credits shown at the boundary");
    }

    // ---------- Credits mode: wide 400 -> narrow 240 (stacked) -> hidden ----------

    /// <summary>Reference rects (x, y, w, h) per window size and GUI scale for the narrow-fallback rule.</summary>
    [Theory]
    [InlineData(1280f, 720f, 1f, UixMainMenuCreditsMode.Wide, 856f, 0f, 400f, 688f)]
    [InlineData(1280f, 720f, 1.25f, UixMainMenuCreditsMode.Wide, 750f, 0f, 500f, 680f)]
    [InlineData(1280f, 720f, 1.5f, UixMainMenuCreditsMode.Wide, 644f, 0f, 600f, 672f)]
    [InlineData(1280f, 720f, 1.75f, UixMainMenuCreditsMode.Narrow, 818f, 0f, 420f, 664f)]
    [InlineData(1280f, 720f, 2f, UixMainMenuCreditsMode.Narrow, 752f, 0f, 480f, 656f)]
    [InlineData(1280f, 720f, 2.5f, UixMainMenuCreditsMode.Hidden, 0f, 0f, 0f, 0f)]
    [InlineData(1366f, 768f, 2f, UixMainMenuCreditsMode.Narrow, 838f, 0f, 480f, 704f)]
    [InlineData(1600f, 900f, 2f, UixMainMenuCreditsMode.Wide, 752f, 0f, 800f, 836f)]
    [InlineData(1920f, 1080f, 1f, UixMainMenuCreditsMode.Wide, 1496f, 0f, 400f, 1048f)]
    [InlineData(1920f, 1080f, 2f, UixMainMenuCreditsMode.Wide, 1072f, 0f, 800f, 1016f)]
    [InlineData(1920f, 1080f, 2.5f, UixMainMenuCreditsMode.Wide, 860f, 0f, 1000f, 1000f)]
    [InlineData(1920f, 1080f, 3f, UixMainMenuCreditsMode.Narrow, 1128f, 0f, 720f, 984f)]
    [InlineData(2560f, 1440f, 2f, UixMainMenuCreditsMode.Wide, 1712f, 0f, 800f, 1376f)]
    [InlineData(2560f, 1440f, 3f, UixMainMenuCreditsMode.Wide, 1288f, 0f, 1200f, 1344f)]
    // Width cut-offs at H 720, scale 1: wide >= 751, narrow 591..750, hidden <= 590.
    [InlineData(751f, 720f, 1f, UixMainMenuCreditsMode.Wide, 327f, 0f, 400f, 688f)]
    [InlineData(750f, 720f, 1f, UixMainMenuCreditsMode.Narrow, 486f, 0f, 240f, 688f)]
    [InlineData(591f, 720f, 1f, UixMainMenuCreditsMode.Narrow, 327f, 0f, 240f, 688f)]
    [InlineData(590f, 720f, 1f, UixMainMenuCreditsMode.Hidden, 0f, 0f, 0f, 0f)]
    // Width cut-offs at H 720, scale 2: wide >= 1502, narrow 1182..1501, hidden <= 1181.
    [InlineData(1502f, 720f, 2f, UixMainMenuCreditsMode.Wide, 654f, 0f, 800f, 656f)]
    [InlineData(1501f, 720f, 2f, UixMainMenuCreditsMode.Narrow, 973f, 0f, 480f, 656f)]
    [InlineData(1182f, 720f, 2f, UixMainMenuCreditsMode.Narrow, 654f, 0f, 480f, 656f)]
    [InlineData(1181f, 720f, 2f, UixMainMenuCreditsMode.Hidden, 0f, 0f, 0f, 0f)]
    // Height cut-off (1280 wide, scale 1): bar top 96 keeps the column, 95 hides it.
    [InlineData(1280f, 128f, 1f, UixMainMenuCreditsMode.Wide, 856f, 0f, 400f, 96f)]
    [InlineData(1280f, 127f, 1f, UixMainMenuCreditsMode.Hidden, 0f, 0f, 0f, 0f)]
    public void Compute_CreditsMode_WideThenNarrowThenHidden(float w, float h, float s, UixMainMenuCreditsMode mode, float x, float y,
        float cw, float ch)
    {
        UixMainMenuScreen m = Compute(w, h, s);
        Assert.Equal(mode, m.CreditsMode);
        if (mode == UixMainMenuCreditsMode.Hidden)
        {
            Assert.Equal(default, m.Credits);
            return;
        }
        NearRect(new UixRect(x, y, cw, ch), m.Credits, $"{w}x{h} s{s} credits");
        Assert.True(m.Credits.X >= Sidebar * s + 24f * s - Eps, "credits clear the column");
    }

    [Fact]
    public void Compute_CreditsMode_GreetingAt1280x720_WideShownAtScale1_HiddenAtScale2()
    {
        UixMainMenuScreen wide = Compute(1280f, 720f, 1f);
        Assert.Equal(UixMainMenuCreditsMode.Wide, wide.CreditsMode);
        NearRect(new UixRect(342f, 454f, 490f, 210f), wide.Greeting, "greeting s1");
        UixMainMenuScreen narrow = Compute(1280f, 720f, 2f);
        Assert.Equal(UixMainMenuCreditsMode.Narrow, narrow.CreditsMode);
        Assert.Equal(default, narrow.Greeting);
        Assert.Equal(default, narrow.GreetingClose);
    }

    [Theory]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(-1280f, -720f)]
    [InlineData(0f, 0f)]
    [InlineData(float.PositiveInfinity, float.PositiveInfinity)]
    [InlineData(1280f, 0f)]
    [InlineData(0f, 720f)]
    public void Compute_CreditsMode_InvalidSize_Hidden(float w, float h)
    {
        UixMainMenuScreen m = Compute(w, h, 1f);
        Assert.Equal(UixMainMenuCreditsMode.Hidden, m.CreditsMode);
        Assert.Equal(default, m.Credits);
    }

    public static IEnumerable<object[]> ModeSweep()
    {
        foreach (float s in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f })
        {
            foreach (float w in new[] { 400f, 590f, 591f, 750f, 751f, 1024f, 1181f, 1182f, 1280f, 1366f, 1501f, 1502f, 1600f, 1920f, 2560f })
            {
                foreach (float h in new[] { 127f, 128f, 600f, 720f, 1080f })
                {
                    yield return new object[] { w, h, s };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ModeSweep))]
    public void Compute_CreditsMode_AgreesWithCreditsWidth(float w, float h, float s)
    {
        UixMainMenuScreen m = Compute(w, h, s);
        Assert.Equal(m.Credits.Width > 0f, m.CreditsMode != UixMainMenuCreditsMode.Hidden);
        float expectedWidth = m.CreditsMode switch
        {
            UixMainMenuCreditsMode.Wide => UixMainMenuScreenLayout.CreditsWidth * s,
            UixMainMenuCreditsMode.Narrow => UixMainMenuScreenLayout.CreditsNarrowWidth * s,
            _ => 0f,
        };
        Near(expectedWidth, m.Credits.Width, $"{w}x{h} s{s} {m.CreditsMode} width");
    }

    [Fact]
    public void CreditsNarrowWidth_Is240_AndTheMovieNarrowColumn()
    {
        Assert.Equal(240f, UixMainMenuScreenLayout.CreditsNarrowWidth);
        Assert.Equal(UixMainMenuScreenLayout.CreditsNarrowWidth, UixCreditsMovieLayout.NarrowColumnWidth);
    }

    [Fact]
    public void Compute_LowWindow_CreditsHiddenBelowMinHeight()
    {
        // Bar top 96 keeps them (window 128), 95 hides them.
        Near(96f, Compute(1920f, 128f, 1f).Credits.Height, "credits at the minimum height");
        Assert.Equal(default, Compute(1920f, 127f, 1f).Credits);
    }

    [Fact]
    public void Compute_WindowLowerThanBar_BarFillsWindow()
    {
        UixMainMenuScreen m = Compute(1280f, 20f, 1f);
        NearRect(new UixRect(0f, 0f, 1280f, 20f), m.Bar, "bar");
        // The logo is height-limited by the window (about 39.1 x 20 at 620.4, 0), under the bar.
        NearRect(ExpectedLogo(1280f, 20f), m.Logo, "logo");
        Near(0f, m.Logo.Y, "logo y");
        Near(20f, m.Logo.Height, "logo height");
        Assert.Equal(default, m.Credits);
        Assert.Equal(default, m.Greeting);
        AssertAllFinite(m);
    }

    // ---------- Invalid inputs ----------

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidLogoAspect_EmptyLogo_RestUnchanged(float aspect)
    {
        UixMainMenuScreen m = Compute(1280f, 720f, 1f, 4, aspect);
        UixMainMenuScreen reference = Compute(1280f, 720f, 1f);
        Assert.Equal(default, m.Logo);
        Assert.Equal(reference.Bar, m.Bar);
        Assert.Equal(reference.Buttons, m.Buttons);
        Assert.Equal(reference.Credits, m.Credits);
        Assert.Equal(reference.Greeting, m.Greeting);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidScale_TreatedAsOne(float scale)
    {
        UixMainMenuScreen m = UixMainMenuScreenLayout.Compute(1280f, 720f, scale, Sidebar, 4, Md, Aspect);
        UixMainMenuScreen reference = UixMainMenuScreenLayout.Compute(1280f, 720f, 1f, Sidebar, 4, Md, Aspect);
        Assert.Equal(reference.Bar, m.Bar);
        Assert.Equal(reference.Buttons, m.Buttons);
        Assert.Equal(reference.Credits, m.Credits);
        Assert.Equal(reference.Logo, m.Logo);
        Assert.Equal(reference.Greeting, m.Greeting);
    }

    [Theory]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(-1280f, -720f)]
    [InlineData(0f, 0f)]
    [InlineData(float.PositiveInfinity, float.PositiveInfinity)]
    public void Compute_InvalidWindow_FiniteAndEmpty(float w, float h)
    {
        UixMainMenuScreen m = Compute(w, h, 1f);
        AssertAllFinite(m);
        Assert.Equal(default, m.Bar);
        Assert.Equal(default, m.Logo);
        Assert.Equal(default, m.Credits);
        Assert.Equal(default, m.Greeting);
        Assert.Equal(4, m.Buttons.Length);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-303f)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidSidebar_ZeroWideColumn_Finite(float sidebar)
    {
        UixMainMenuScreen m = UixMainMenuScreenLayout.Compute(1280f, 720f, 1f, sidebar, 4, Md, Aspect);
        AssertAllFinite(m);
        Assert.All(m.Buttons, b => Assert.Equal(0f, b.Width));
        // The logo does not depend on the sidebar: whole-window contain.
        NearRect(ExpectedLogo(1280f, 720f), m.Logo, "logo");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Compute_NoButtons_EmptyArray(int count)
    {
        UixMainMenuScreen m = Compute(1280f, 720f, 1f, count);
        Assert.NotNull(m.Buttons);
        Assert.Empty(m.Buttons);
        AssertAllFinite(m);
        Assert.True(m.Logo.Width > 0f);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-44f)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidButtonHeight_ZeroHighButtons(float buttonHeight)
    {
        UixMainMenuScreen m = UixMainMenuScreenLayout.Compute(1280f, 720f, 1f, Sidebar, 3, buttonHeight, Aspect);
        AssertAllFinite(m);
        Assert.All(m.Buttons, b => Assert.Equal(0f, b.Height));
        Near(10f, m.Buttons[1].Y - m.Buttons[0].Bottom, "gap");
    }

    // ---------- Static logo (no motion) ----------

    [Fact]
    public void Compute_IdenticalInputs_IdenticalLogo()
    {
        // The welcome-screen logo is static: the layout takes no time input, so repeated calls must agree exactly.
        UixMainMenuScreen first = Compute(1920f, 1080f, 1.5f);
        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(first.Logo, Compute(1920f, 1080f, 1.5f).Logo);
        }
    }
}

/// <summary>Logo colour key for images without alpha: <see cref="UixChromaKey"/> (Cairo ARGB32, memory order B, G, R, A).</summary>
public class UixChromaKeyTests
{
    private const byte KeyB = 200, KeyG = 220, KeyR = 240; // a flat beige

    private static byte[] Image(int width, int height, int stride, byte b, byte g, byte r, byte a = 255)
    {
        byte[] px = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Set(px, stride, x, y, b, g, r, a);
            }
        }
        return px;
    }

    private static void Set(byte[] px, int stride, int x, int y, byte b, byte g, byte r, byte a = 255)
    {
        int i = y * stride + x * 4;
        px[i] = b;
        px[i + 1] = g;
        px[i + 2] = r;
        px[i + 3] = a;
    }

    private static byte[] Get(byte[] px, int stride, int x, int y)
    {
        int i = y * stride + x * 4;
        return new[] { px[i], px[i + 1], px[i + 2], px[i + 3] };
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(16, UixChromaKey.InnerTolerance);
        Assert.Equal(64, UixChromaKey.OuterTolerance);
        Assert.Equal(24, UixChromaKey.CornerTolerance);
    }

    // ---------- ShouldKey ----------

    [Fact]
    public void ShouldKey_OpaqueSimilarCorners_True()
    {
        byte[] px = Image(8, 6, 40, KeyB, KeyG, KeyR); // stride with padding
        Set(px, 40, 3, 3, 0, 0, 0); // the logo itself does not matter
        Set(px, 40, 7, 5, KeyB - 24, KeyG, KeyR); // a corner exactly at the tolerance
        Assert.True(UixChromaKey.ShouldKey(px, 8, 6, 40));
    }

    [Theory]
    [InlineData(7, 0)]
    [InlineData(0, 5)]
    [InlineData(7, 5)]
    public void ShouldKey_DifferentCorner_False(int x, int y)
    {
        byte[] px = Image(8, 6, 32, KeyB, KeyG, KeyR);
        Set(px, 32, x, y, KeyB, KeyG, KeyR - 25);
        Assert.False(UixChromaKey.ShouldKey(px, 8, 6, 32));
        Assert.True(UixChromaKey.ShouldKey(px, 8, 6, 32, tolerance: 25));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 0)]
    [InlineData(0, 5)]
    [InlineData(7, 5)]
    public void ShouldKey_TransparentCorner_False(int x, int y)
    {
        byte[] px = Image(8, 6, 32, KeyB, KeyG, KeyR);
        Set(px, 32, x, y, KeyB, KeyG, KeyR, 254);
        Assert.False(UixChromaKey.ShouldKey(px, 8, 6, 32));
    }

    [Fact]
    public void ShouldKey_SinglePixel_True()
    {
        Assert.True(UixChromaKey.ShouldKey(Image(1, 1, 4, 1, 2, 3), 1, 1, 4));
    }

    [Theory]
    [InlineData(0, 6, 32)] // no width
    [InlineData(8, 0, 32)] // no height
    [InlineData(-1, 6, 32)]
    [InlineData(8, 6, 28)] // stride shorter than a row
    [InlineData(8, 7, 32)] // buffer too small for the rows
    [InlineData(9, 6, 36)] // last row longer than the buffer
    public void ShouldKey_InvalidBuffer_False(int width, int height, int stride)
    {
        byte[] px = Image(8, 6, 32, KeyB, KeyG, KeyR);
        Assert.False(UixChromaKey.ShouldKey(px, width, height, stride));
    }

    [Fact]
    public void ShouldKey_EmptyBuffer_False()
    {
        Assert.False(UixChromaKey.ShouldKey(ReadOnlySpan<byte>.Empty, 1, 1, 4));
    }

    // ---------- Apply ----------

    [Fact]
    public void Apply_InnerTransparent_OuterOpaque_BetweenPremultiplied()
    {
        const int w = 4, h = 1, stride = 16;
        byte[] px = Image(w, h, stride, KeyB, KeyG, KeyR);
        Set(px, stride, 1, 0, KeyB - 16, KeyG, KeyR); // d = 16: inner (inclusive)
        Set(px, stride, 2, 0, 10, 20, 30); // far: outer
        Set(px, stride, 3, 0, KeyB - 40, KeyG - 40, KeyR - 40); // d = 40: in between

        int changed = UixChromaKey.Apply(px, w, h, stride, KeyB, KeyG, KeyR);

        Assert.Equal(3, changed);
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, Get(px, stride, 0, 0));
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, Get(px, stride, 1, 0));
        Assert.Equal(new byte[] { 10, 20, 30, 255 }, Get(px, stride, 2, 0));

        byte[] mid = Get(px, stride, 3, 0);
        // a = (40 - 16) / 48 = 0.5 -> alpha 128 (round half to even: 127.5 -> 128).
        Assert.Equal(128, mid[3]);
        Assert.InRange(mid[3], 1, 254);
        Assert.True(mid[0] <= mid[3] && mid[1] <= mid[3] && mid[2] <= mid[3], $"premultiplied channels above alpha: {string.Join(",", mid)}");
        // channel = clamp(round(v - key * 0.5), 0, 255), then <= alpha: B 160 - 100 = 60, G 180 - 110 = 70, R 200 - 120 = 80.
        Assert.Equal(new byte[] { 60, 70, 80, 128 }, mid);
    }

    [Fact]
    public void Apply_ExactlyOuter_StaysOpaque()
    {
        byte[] px = Image(1, 1, 4, KeyB - 64, KeyG, KeyR);
        Assert.Equal(0, UixChromaKey.Apply(px, 1, 1, 4, KeyB, KeyG, KeyR));
        Assert.Equal(new byte[] { KeyB - 64, KeyG, KeyR, 255 }, px);
    }

    [Fact]
    public void Apply_AlphaGrowsWithDistance_PremultipliedNeverAboveAlpha()
    {
        int previous = -1;
        for (int d = 0; d <= 80; d++)
        {
            byte[] px = Image(1, 1, 4, (byte)(KeyB - d), (byte)(KeyG - d / 2), (byte)Math.Min(255, KeyR + d / 4));
            UixChromaKey.Apply(px, 1, 1, 4, KeyB, KeyG, KeyR);
            Assert.True(px[3] >= previous, $"alpha dropped at d={d}");
            Assert.True(px[0] <= px[3] && px[1] <= px[3] && px[2] <= px[3], $"d={d}: {string.Join(",", px)}");
            if (d <= UixChromaKey.InnerTolerance)
            {
                Assert.Equal(0, px[3]);
            }
            if (d >= UixChromaKey.OuterTolerance)
            {
                Assert.Equal(255, px[3]);
            }
            previous = px[3];
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(128)]
    [InlineData(254)]
    public void Apply_NonOpaquePixels_Untouched(byte alpha)
    {
        byte[] px = Image(2, 1, 8, KeyB, KeyG, KeyR, alpha);
        byte[] before = (byte[])px.Clone();
        Assert.Equal(0, UixChromaKey.Apply(px, 2, 1, 8, KeyB, KeyG, KeyR));
        Assert.Equal(before, px);
    }

    [Fact]
    public void Apply_StridePadding_Untouched()
    {
        const int stride = 12; // 2 pixels + 4 padding bytes
        byte[] px = Image(2, 2, stride, KeyB, KeyG, KeyR);
        for (int y = 0; y < 2; y++)
        {
            for (int k = 8; k < 12; k++)
            {
                px[y * stride + k] = KeyB; // padding that looks like a pixel
            }
        }
        Assert.Equal(4, UixChromaKey.Apply(px, 2, 2, stride, KeyB, KeyG, KeyR));
        for (int y = 0; y < 2; y++)
        {
            Assert.Equal(new byte[] { KeyB, KeyB, KeyB, KeyB }, px.Skip(y * stride + 8).Take(4).ToArray());
        }
    }

    [Fact]
    public void Apply_OuterNotAboveInner_KeysExactlyWithinInner()
    {
        byte[] px = Image(3, 1, 12, KeyB, KeyG, KeyR);
        Set(px, 12, 1, 0, KeyB - 10, KeyG, KeyR); // within inner 10
        Set(px, 12, 2, 0, KeyB - 11, KeyG, KeyR); // just beyond: untouched
        Assert.Equal(2, UixChromaKey.Apply(px, 3, 1, 12, KeyB, KeyG, KeyR, innerTolerance: 10, outerTolerance: 5));
        Assert.Equal(0, Get(px, 12, 0, 0)[3]);
        Assert.Equal(0, Get(px, 12, 1, 0)[3]);
        Assert.Equal(new byte[] { KeyB - 11, KeyG, KeyR, 255 }, Get(px, 12, 2, 0));
    }

    [Fact]
    public void Apply_NegativeInner_OnlyExactKey()
    {
        byte[] px = Image(2, 1, 8, KeyB, KeyG, KeyR);
        Set(px, 8, 1, 0, KeyB - 1, KeyG, KeyR);
        UixChromaKey.Apply(px, 2, 1, 8, KeyB, KeyG, KeyR, innerTolerance: -5, outerTolerance: 0);
        Assert.Equal(0, Get(px, 8, 0, 0)[3]);
        Assert.Equal(255, Get(px, 8, 1, 0)[3]);
    }

    [Theory]
    [InlineData(0, 1, 4)]
    [InlineData(1, 0, 4)]
    [InlineData(1, 1, 3)]
    [InlineData(2, 1, 8)] // buffer holds one pixel only
    public void Apply_InvalidBuffer_NoChange(int width, int height, int stride)
    {
        byte[] px = Image(1, 1, 4, KeyB, KeyG, KeyR);
        Assert.Equal(0, UixChromaKey.Apply(px, width, height, stride, KeyB, KeyG, KeyR));
        Assert.Equal(new byte[] { KeyB, KeyG, KeyR, 255 }, px);
    }

    [Fact]
    public void ShouldKeyThenApply_FlatBackgroundLogo_BackgroundGone_LogoKept_Idempotent()
    {
        const int w = 6, h = 4, stride = 24;
        byte[] px = Image(w, h, stride, KeyB, KeyG, KeyR);
        Set(px, stride, 2, 1, 20, 40, 60);
        Set(px, stride, 3, 2, 20, 40, 60);
        Assert.True(UixChromaKey.ShouldKey(px, w, h, stride));
        Assert.Equal(w * h - 2, UixChromaKey.Apply(px, w, h, stride, px[0], px[1], px[2]));
        Assert.Equal(new byte[] { 20, 40, 60, 255 }, Get(px, stride, 2, 1));
        Assert.Equal(0, Get(px, stride, 0, 0)[3]);
        // Now the corners are transparent: a second load is not keyed again.
        Assert.False(UixChromaKey.ShouldKey(px, w, h, stride));
    }
}

/// <summary>The main menu switch (<c>ReplaceMainMenu</c>) in <c>betteruix-vanilla.json</c>.</summary>
public class UixVanillaUiConfigMainMenuKeyTests
{
    [Fact]
    public void Default_On_KeyName_AfterMergeEnvironmentPanel()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenu);
        Assert.Equal("ReplaceMainMenu", UixVanillaUiConfigJson.ReplaceMainMenuKey);
        // Main menu round 2 appended its three switches after ReplaceMainMenu, then RestyleLoadingScreens, RestylePauseMenu
        // CustomizePlaystyleAsDialog, ShowMovieCredits, ReplaceMainMenuWorldEdit, QuickReturnHome, ShowHomeLayerBehindScreens and the
        // main-menu run 2 keys. Merge-stable: ReplaceMainMenu directly follows MergeEnvironmentPanel.
        List<string> keys = UixVanillaUiConfigJson.Keys.ToList();
        Assert.True(keys.IndexOf("MergeEnvironmentPanel") >= 0, "MergeEnvironmentPanel missing from Keys");
        Assert.Equal(keys.IndexOf("MergeEnvironmentPanel") + 1, keys.IndexOf("ReplaceMainMenu"));
        Assert.Equal("ReplaceMainMenuWorlds", keys[keys.IndexOf("ReplaceMainMenu") + 1]);
        Assert.DoesNotContain("ReplaceMainMenu", UixVanillaUiConfigJson.RestyleKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenu")]
    [InlineData("replacemainmenu")]
    [InlineData("REPLACEMAINMENU")]
    public void IsKnownKey(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch_MissingOthersRewrite()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceMainMenu": false }""");
        Assert.Equal(UixVanillaUiConfig.Default with { ReplaceMainMenu = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_FileWithoutTheKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceHotbar = false });
        string old = Regex.Replace(full, @",\s*""ReplaceMainMenu""\s*:\s*true", string.Empty);
        Assert.DoesNotContain("\"ReplaceMainMenu\"", old);
        Assert.Contains("\"ReplaceMainMenuWorlds\"", old);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.False(r.Config.ReplaceHotbar);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains("\"ReplaceMainMenu\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrip_KeyWrittenLast(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenu = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"ReplaceMainMenu\": {(value ? "true" : "false")}", text);
        Assert.True(text.IndexOf("\"ReplaceMainMenu\"", StringComparison.Ordinal) > text.IndexOf("\"MergeEnvironmentPanel\"", StringComparison.Ordinal));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheSwitch()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenu = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.Equal(off, UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        Assert.Equal(off.GetHashCode(), (UixVanillaUiConfig.Default with { ReplaceMainMenu = false }).GetHashCode());
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"no\"")]
    [InlineData("null")]
    public void Parse_InvalidValue_DefaultOnWithError(string value)
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default)
            .Replace("\"ReplaceMainMenu\": true", $"\"ReplaceMainMenu\": {value}");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.StartsWith("\"ReplaceMainMenu\" must be true or false", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }
}
