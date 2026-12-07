using System;
using BetterUIX.Api;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>Pure input rules of the modder API (<see cref="UixApiValidation"/>).</summary>
public class UixApiValidationTests
{
    // ---------- Mod ids ----------

    [Theory]
    [InlineData("mymod", "mymod")]
    [InlineData("  MyMod  ", "mymod")]
    [InlineData("a", "a")]
    [InlineData("mod2", "mod2")]
    [InlineData("A1B2", "a1b2")]
    public void TryNormalizeModId_Valid_TrimmedAndLowerCase(string input, string expected)
    {
        Assert.True(UixApiValidation.TryNormalizeModId(input, out string normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1mod")]
    [InlineData("_mod")]
    [InlineData("my-mod")]
    [InlineData("my_mod")]
    [InlineData("my mod")]
    [InlineData("my:mod")]
    [InlineData("mod.x")]
    [InlineData("modé")]
    public void TryNormalizeModId_Invalid_FalseAndEmpty(string? input)
    {
        Assert.False(UixApiValidation.TryNormalizeModId(input, out string normalized));
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void TryNormalizeModId_LengthLimit()
    {
        string max = "a" + new string('b', UixApiValidation.MaxModIdLength - 1);
        Assert.True(UixApiValidation.TryNormalizeModId(max, out string n));
        Assert.Equal(64, n.Length);
        Assert.False(UixApiValidation.TryNormalizeModId(max + "c", out _));
        // Length is checked after trimming.
        Assert.True(UixApiValidation.TryNormalizeModId("  " + max + "  ", out _));
    }

    // ---------- Class names ----------

    [Theory]
    [InlineData("mymod:panel")]
    [InlineData("MYMOD:Panel")]
    [InlineData("mymod:panel.raised")]
    [InlineData("mymod:a-b_c.9")]
    [InlineData("mymod:x")]
    public void IsValidClassName_Valid(string name)
    {
        Assert.True(UixApiValidation.IsValidClassName("mymod", name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("mymod")]
    [InlineData("mymod:")]
    [InlineData("panel")]
    [InlineData("button.primary")]
    [InlineData("othermod:panel")]
    [InlineData("mymodx:panel")]
    [InlineData("mymod.panel")]
    [InlineData("mymod:pa nel")]
    [InlineData("mymod:pa:nel")]
    [InlineData("mymod:panel/x")]
    [InlineData(":panel")]
    public void IsValidClassName_Invalid(string? name)
    {
        Assert.False(UixApiValidation.IsValidClassName("mymod", name));
    }

    [Fact]
    public void IsValidClassName_EmptyModId_False()
    {
        Assert.False(UixApiValidation.IsValidClassName("", ":panel"));
    }

    [Fact]
    public void IsValidClassName_LengthLimit()
    {
        string prefix = "mymod:";
        string max = prefix + new string('a', UixApiValidation.MaxClassNameLength - prefix.Length);
        Assert.Equal(128, max.Length);
        Assert.True(UixApiValidation.IsValidClassName("mymod", max));
        Assert.False(UixApiValidation.IsValidClassName("mymod", max + "a"));
    }

    [Fact]
    public void ClassName_JoinsWithColon()
    {
        Assert.Equal("mymod:panel", UixApiValidation.ClassName("mymod", "panel"));
        Assert.Equal(':', UixApiValidation.ClassNameSeparator);
    }

    // ---------- Event names ----------

    [Theory]
    [InlineData("mymod:clicked")]
    [InlineData("anything")]
    [InlineData("betteruix-ish")]
    [InlineData("mymod:betteruix:x")]
    public void IsValidEventName_Valid(string name)
    {
        Assert.True(UixApiValidation.IsValidEventName(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("betteruix:toast")]
    [InlineData("BetterUIX:Toast")]
    [InlineData("betteruix:")]
    [InlineData("my event")]
    [InlineData(" lead")]
    [InlineData("tab\tname")]
    [InlineData("line\nbreak")]
    [InlineData("ctrl\u0001")]
    public void IsValidEventName_Invalid(string? name)
    {
        Assert.False(UixApiValidation.IsValidEventName(name));
    }

    [Fact]
    public void IsValidEventName_LengthLimit()
    {
        Assert.True(UixApiValidation.IsValidEventName(new string('e', UixApiValidation.MaxEventNameLength)));
        Assert.False(UixApiValidation.IsValidEventName(new string('e', UixApiValidation.MaxEventNameLength + 1)));
    }

    // ---------- Truncate ----------

    [Theory]
    [InlineData(null, 5, "")]
    [InlineData("", 5, "")]
    [InlineData("abc", 0, "")]
    [InlineData("abc", -1, "")]
    [InlineData("abc", 5, "abc")]
    [InlineData("abcde", 5, "abcde")]
    [InlineData("abcdef", 5, "abcd…")]
    [InlineData("abcdef", 1, "…")]
    public void Truncate_CutsWithEllipsis(string? text, int max, string expected)
    {
        Assert.Equal(expected, UixApiValidation.Truncate(text, max));
    }

    [Fact]
    public void Truncate_DoesNotSplitSurrogatePair()
    {
        // "ab" + U+1F600 (2 chars) + "cd": cut at 4 keeps 3 chars before the ellipsis, which would end on a high surrogate.
        string text = "ab\U0001F600cd";
        Assert.Equal(6, text.Length);
        string cut = UixApiValidation.Truncate(text, 4);
        Assert.Equal("ab…", cut);
        Assert.False(char.IsHighSurrogate(cut[^2]));

        // Cutting after the full pair keeps it whole.
        Assert.Equal("ab\U0001F600…", UixApiValidation.Truncate(text, 5));
    }

    // ---------- Life ----------

    [Theory]
    [InlineData(float.NaN, 5f)]
    [InlineData(0f, 0f)]
    [InlineData(-3f, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    [InlineData(0.1f, 1.5f)]
    [InlineData(1.5f, 1.5f)]
    [InlineData(7f, 7f)]
    [InlineData(60f, 60f)]
    [InlineData(600f, 60f)]
    [InlineData(float.PositiveInfinity, 60f)]
    public void ClampLife(float input, float expected)
    {
        Assert.Equal(expected, UixApiValidation.ClampLife(input));
    }

    [Fact]
    public void ClampLife_NaN_IsStackDefault()
    {
        Assert.Equal(UixToastStack.DefaultLifeSeconds, UixApiValidation.ClampLife(float.NaN));
    }

    // ---------- Group ----------

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" save ", "save")]
    [InlineData("Save", "Save")]
    public void NormalizeGroup(string? input, string? expected)
    {
        Assert.Equal(expected, UixApiValidation.NormalizeGroup(input));
    }

    [Fact]
    public void NormalizeGroup_CutToMax()
    {
        string g = UixApiValidation.NormalizeGroup(new string('g', 100))!;
        Assert.Equal(UixApiValidation.MaxGroupLength, g.Length);
        Assert.DoesNotContain("…", g);
    }

    // ---------- Tones ----------

    [Theory]
    [InlineData("info", UixFeedbackTone.Info)]
    [InlineData("INFO", UixFeedbackTone.Info)]
    [InlineData(" success ", UixFeedbackTone.Success)]
    [InlineData("warning", UixFeedbackTone.Warning)]
    [InlineData("Warn", UixFeedbackTone.Warning)]
    [InlineData("danger", UixFeedbackTone.Danger)]
    [InlineData("error", UixFeedbackTone.Danger)]
    public void TryParseTone_Valid(string text, UixFeedbackTone expected)
    {
        Assert.True(UixApiValidation.TryParseTone(text, out UixFeedbackTone tone));
        Assert.Equal(expected, tone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("critical")]
    [InlineData("0")]
    [InlineData("1")]
    public void TryParseTone_Invalid_FalseAndInfo(string? text)
    {
        Assert.False(UixApiValidation.TryParseTone(text, out UixFeedbackTone tone));
        Assert.Equal(UixFeedbackTone.Info, tone);
    }

    [Theory]
    [InlineData(UixFeedbackTone.Info, "info")]
    [InlineData(UixFeedbackTone.Success, "success")]
    [InlineData(UixFeedbackTone.Warning, "warning")]
    [InlineData(UixFeedbackTone.Danger, "danger")]
    public void ToneName_RoundTrips(UixFeedbackTone tone, string name)
    {
        Assert.Equal(name, UixApiValidation.ToneName(tone));
        Assert.True(UixApiValidation.TryParseTone(name, out UixFeedbackTone back));
        Assert.Equal(tone, back);
    }

    [Fact]
    public void ToneName_EveryToneParsesBack()
    {
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            Assert.True(UixApiValidation.TryParseTone(UixApiValidation.ToneName(tone), out UixFeedbackTone back));
            Assert.Equal(tone, back);
        }
    }

    // ---------- Icons / variants ----------

    [Theory]
    [InlineData("bell", UixIcon.Bell)]
    [InlineData("Bell", UixIcon.Bell)]
    [InlineData("check-circle", UixIcon.CheckCircle)]
    [InlineData("check_circle", UixIcon.CheckCircle)]
    [InlineData("CheckCircle", UixIcon.CheckCircle)]
    [InlineData("CHECK CIRCLE", UixIcon.CheckCircle)]
    [InlineData(" alert-triangle ", UixIcon.AlertTriangle)]
    [InlineData("external-link", UixIcon.ExternalLink)]
    public void TryParseIcon_Valid(string text, UixIcon expected)
    {
        Assert.True(UixApiValidation.TryParseIcon(text, out UixIcon icon));
        Assert.Equal(expected, icon);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("-")]
    [InlineData("0")]
    [InlineData("3")]
    [InlineData("+1")]
    [InlineData("-1")]
    [InlineData("nosuchicon")]
    public void TryParseIcon_Invalid(string? text)
    {
        Assert.False(UixApiValidation.TryParseIcon(text, out _));
    }

    [Theory]
    [InlineData("bell,check")]
    [InlineData("dash,minus")]
    [InlineData("primary,secondary")]
    [InlineData("bell , check")]
    [InlineData("bell,")]
    [InlineData(",bell")]
    public void TryParseName_CommaList_Rejected(string text)
    {
        Assert.False(UixApiValidation.TryParseIcon(text, out _));
        Assert.False(UixApiValidation.TryParseVariant(text, out _));
    }

    [Fact]
    public void TryParseIcon_EveryIconByKebabName()
    {
        foreach (UixIcon icon in Enum.GetValues<UixIcon>())
        {
            string kebab = System.Text.RegularExpressions.Regex.Replace(icon.ToString(), "(?<!^)([A-Z])", "-$1").ToLowerInvariant();
            Assert.True(UixApiValidation.TryParseIcon(kebab, out UixIcon parsed), kebab);
            Assert.Equal(icon, parsed);
        }
    }

    [Theory]
    [InlineData("primary", UixButtonVariant.Primary)]
    [InlineData("Secondary", UixButtonVariant.Secondary)]
    [InlineData("OUTLINE", UixButtonVariant.Outline)]
    [InlineData(" ghost ", UixButtonVariant.Ghost)]
    [InlineData("danger", UixButtonVariant.Danger)]
    public void TryParseVariant_Valid(string text, UixButtonVariant expected)
    {
        Assert.True(UixApiValidation.TryParseVariant(text, out UixButtonVariant v));
        Assert.Equal(expected, v);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("4")]
    [InlineData("link")]
    public void TryParseVariant_Invalid(string? text)
    {
        Assert.False(UixApiValidation.TryParseVariant(text, out _));
    }
}
