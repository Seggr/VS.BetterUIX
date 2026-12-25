using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Recognising BetterMods' four questions without a popup id by its own titles (<see cref="UixBetterModsQuestions"/>).</summary>
public class UixBetterModsQuestionsTests
{
    private static readonly UixBetterModsQuestionTitles English = Titles("Purge unused versions of {0}?", "{0} mods this world uses are not installed",
        "Not every mod could be restored", "Restart needed");

    private static UixBetterModsQuestionTitles Titles(string purge, string restore, string failed, string restart)
        => new(name => purge.Replace("{0}", name, StringComparison.Ordinal), count => restore.Replace("{0}", count.ToString(), StringComparison.Ordinal),
            () => failed, () => restart);

    [Theory]
    [InlineData("Purge unused versions of Stone Quarry?", UixBetterModsQuestion.Purge)]
    [InlineData("3 mods this world uses are not installed", UixBetterModsQuestion.Restore)]
    [InlineData("Not every mod could be restored", UixBetterModsQuestion.RestoreFailed)]
    [InlineData("Restart needed", UixBetterModsQuestion.Restart)]
    [InlineData("  Restart   needed ", UixBetterModsQuestion.Restart)]
    [InlineData("Restart needed - version changed", null)]
    [InlineData("mods this world uses are not installed", null)]
    [InlineData("Purge unused versions of ?", null)] // no name
    [InlineData("Delete the profile Old frontier?", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Recognise_English(string? title, UixBetterModsQuestion? expected)
        => Assert.Equal(expected, UixBetterModsQuestions.Recognise(title, English));

    /// <summary>The titles are BetterMods' own, so an English title says nothing while BetterMods writes another language.</summary>
    [Fact]
    public void Recognise_TheLanguageBetterModsUsesNow()
    {
        UixBetterModsQuestionTitles german = Titles("Unbenutzte Versionen von {0} entfernen?", "{0} Mods dieser Welt sind nicht installiert",
            "Nicht alle Mods konnten wiederhergestellt werden", "Neustart erforderlich");
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("Unbenutzte Versionen von Stone Quarry entfernen?", german));
        Assert.Equal(UixBetterModsQuestion.Restore, UixBetterModsQuestions.Recognise("12 Mods dieser Welt sind nicht installiert", german));
        Assert.Equal(UixBetterModsQuestion.Restart, UixBetterModsQuestions.Recognise("Neustart erforderlich", german));
        Assert.Null(UixBetterModsQuestions.Recognise("Restart needed", german));
        Assert.Null(UixBetterModsQuestions.Recognise("Purge unused versions of Stone Quarry?", german));
    }

    /// <summary>The name first, the count last, two numbers in one title: the words around them decide.</summary>
    [Fact]
    public void Recognise_NameAndCountAnywhere()
    {
        UixBetterModsQuestionTitles t = Titles("{0}: remove old versions", "This world (7 days) misses {0}", "failed", "restart");
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("Stone Quarry: remove old versions", t));
        Assert.Equal(UixBetterModsQuestion.Restore, UixBetterModsQuestions.Recognise("This world (7 days) misses 42", t));
        Assert.Null(UixBetterModsQuestions.Recognise("This world (8 days) misses 42", t));
    }

    /// <summary>BetterMods cuts a long title and ends it with "...".</summary>
    [Theory]
    [InlineData("Purge unused versions of The Very Long Na...", UixBetterModsQuestion.Purge)]
    [InlineData("Not every mod could b...", UixBetterModsQuestion.RestoreFailed)]
    [InlineData("12 mods this world us...", UixBetterModsQuestion.Restore)]
    [InlineData("Res...", null)] // too short to tell
    [InlineData("Purge unu...", null)] // cut before the name: could be another title
    public void Recognise_CutTitles(string title, UixBetterModsQuestion? expected)
        => Assert.Equal(expected, UixBetterModsQuestions.Recognise(title, English));

    /// <summary>An older BetterMods has no such titles; a title of almost only the name tells nothing.</summary>
    [Fact]
    public void Recognise_MissingOrUselessTitles_Null()
    {
        var none = new UixBetterModsQuestionTitles(null, null, null, null);
        Assert.Null(UixBetterModsQuestions.Recognise("Restart needed", none));
        Assert.Null(UixBetterModsQuestions.Recognise("3 mods", none));
        var empty = new UixBetterModsQuestionTitles(_ => null, _ => "", () => null, () => " ");
        Assert.Null(UixBetterModsQuestions.Recognise("3 mods", empty));
        Assert.Null(UixBetterModsQuestions.Recognise(" ", empty));
        Assert.Null(UixBetterModsQuestions.Recognise("Stone Quarry?", Titles("{0}?", "x", "y", "z")));
        Assert.Throws<ArgumentNullException>(() => UixBetterModsQuestions.Recognise("x", null!));
    }

    [Fact]
    public void Recognise_NumberTooLargeForACount_Null()
        => Assert.Null(UixBetterModsQuestions.Recognise("99999999999999999999 mods this world uses are not installed", English));

    [Theory]
    [InlineData(null, "")]
    [InlineData(" \t\r\n", "")]
    [InlineData("  a \r\n  b\t", "a b")]
    [InlineData("a\u200Eb\u0007c", "abc")] // a direction mark and a control character
    [InlineData("a\u00A0b", "a b")]
    public void Normalise(string? text, string expected) => Assert.Equal(expected, UixBetterModsQuestions.Normalise(text));

    [Fact]
    public void Kinds_EveryQuestion_OnlyPurgeIsDanger()
    {
        Assert.Equal(Enum.GetValues<UixBetterModsQuestion>().Order(), UixBetterModsQuestions.Kinds.Keys.Order());
        foreach ((UixBetterModsQuestion question, UixBetterModsPopupKind kind) in UixBetterModsQuestions.Kinds)
        {
            bool purge = question == UixBetterModsQuestion.Purge;
            Assert.NotNull(kind.Icon);
            Assert.Equal(purge ? UixBetterModsTone.Danger : UixBetterModsTone.Warning, kind.Tone);
            Assert.Equal(purge ? UixButtonVariant.Danger : UixButtonVariant.Primary, kind.Confirm);
        }
    }

    /// <summary>Every language the installed BetterMods ships; a version without the questions has nothing to check.</summary>
    [BetterModsInstalledFact]
    public void Recognise_EveryLanguageOfTheInstalledBetterMods()
    {
        const string purge = "Purge unused versions of {0}?", restore = "{0} mods this world uses are not installed",
            failed = "Not every mod could be restored", restart = "Restart needed";
        var wrong = new List<string>();
        foreach ((string language, IReadOnlyDictionary<string, string[]> texts) in BetterModsMetadata.Instance.Languages)
        {
            if (new[] { purge, restore, failed, restart }.Any(t => texts.GetValueOrDefault(t) is not { Length: > 0 }))
            {
                continue;
            }
            foreach (string form in texts[restore]) // every plural form
            {
                UixBetterModsQuestionTitles titles = Titles(texts[purge][0], form, texts[failed][0], texts[restart][0]);
                void Check(string? shown, UixBetterModsQuestion expected)
                {
                    if (UixBetterModsQuestions.Recognise(shown, titles) is var found && found != expected)
                    {
                        wrong.Add($"{language}: \"{shown}\" is {found?.ToString() ?? "unknown"}, not {expected}");
                    }
                }
                Check(titles.Purge!("Stone Quarry 2"), UixBetterModsQuestion.Purge);
                Check(titles.RestoreFailed!(), UixBetterModsQuestion.RestoreFailed);
                Check(titles.Restart!(), UixBetterModsQuestion.Restart);
                if (form.Contains("{0}", StringComparison.Ordinal)) // else the form spells its number out
                {
                    Check(titles.Restore!(5), UixBetterModsQuestion.Restore);
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }
}
