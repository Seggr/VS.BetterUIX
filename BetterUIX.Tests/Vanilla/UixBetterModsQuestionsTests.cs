using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Recognising BetterMods' questions without a popup id by its own titles (<see cref="UixBetterModsQuestions"/>).</summary>
public class UixBetterModsQuestionsTests
{
    private static readonly UixBetterModsQuestionTitles English = Titles("Purge unused versions of {0}?", "{0} mods this world uses are not installed",
        "Not every mod could be restored", "Restart needed", "Uninstall {0}?");

    private static UixBetterModsQuestionTitles Titles(string purge, string restore, string failed, string restart, string? uninstall = null)
        => new(name => purge.Replace("{0}", name, StringComparison.Ordinal), count => restore.Replace("{0}", count.ToString(), StringComparison.Ordinal),
            () => failed, () => restart, uninstall is null ? null : name => uninstall.Replace("{0}", name, StringComparison.Ordinal));

    /// <summary>A title as BetterMods' question screen shows it: at most 80 characters, a longer one ends in "..." (<c>ModUpdateRules.Cut</c>).</summary>
    private static string OnScreen(string title) => title.Length <= 80 ? title : title[..77].TrimEnd() + "...";

    /// <summary>A mod name of <paramref name="length"/> characters (BetterMods cuts names at 60).</summary>
    private static string Name(int length) => string.Concat(Enumerable.Repeat("Stone Quarry and Kiln ", 4))[..(length - 1)] + "x";

    [Theory]
    [InlineData("Purge unused versions of Stone Quarry?", UixBetterModsQuestion.Purge)]
    [InlineData("Uninstall Stone Quarry?", UixBetterModsQuestion.Purge)] // no copy would be left
    [InlineData("Uninstall ?", null)]
    [InlineData("Uninstall", null)]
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

    /// <summary>
    /// The name comes first in some languages, so a cut title says something only after it: the start of that text is enough, unless it is
    /// too short to tell.
    /// </summary>
    [Theory]
    [InlineData(20)]
    [InlineData(31)]
    [InlineData(45)]
    [InlineData(60)]
    public void Recognise_CutTitle_NameFirst(int nameLength)
    {
        UixBetterModsQuestionTitles turkish = Titles("{0} eklentisinin kullan\u0131lmayan s\u00FCr\u00FCmleri silinsin mi?", "x {0}", "y", "z",
            "{0} kald\u0131r\u0131ls\u0131n m\u0131?");
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise(OnScreen(turkish.Purge!(Name(nameLength))!), turkish));
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise(OnScreen(turkish.Uninstall!(Name(nameLength))!), turkish));
        Assert.Null(UixBetterModsQuestions.Recognise(Name(nameLength) + " profili silinsin mi, ge...", turkish));
        Assert.Null(UixBetterModsQuestions.Recognise(Name(nameLength) + " ek...", turkish)); // two letters
        Assert.Null(UixBetterModsQuestions.Recognise("eklentisinin...", turkish)); // no name
    }

    /// <summary>Two Chinese characters say as much as a short word; one letter or a question mark says nothing.</summary>
    [Fact]
    public void Recognise_ShortEastAsianTitle()
    {
        UixBetterModsQuestionTitles chinese = Titles("\u6E05\u7406 {0}", "x {0}", "y", "z", "\u5378\u8F7D {0}\uFF1F");
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("\u5378\u8F7D Stone Quarry\uFF1F", chinese));
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("\u6E05\u7406 Stone Quarry", chinese));
        Assert.Null(UixBetterModsQuestions.Recognise("\u5220\u9664 Stone Quarry\uFF1F", chinese));
        Assert.Null(UixBetterModsQuestions.Recognise("Ab Stone Quarry", Titles("Ab {0}", "x {0}", "y", "z")));
    }

    /// <summary>The uninstall title is optional: BetterMods before 1.2.9 has none, and the purge title still works.</summary>
    [Fact]
    public void Recognise_WithoutAnUninstallTitle()
    {
        UixBetterModsQuestionTitles older = English with { Uninstall = null };
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("Purge unused versions of Stone Quarry?", older));
        Assert.Null(UixBetterModsQuestions.Recognise("Uninstall Stone Quarry?", older));
        Assert.Equal(UixBetterModsQuestion.Purge, UixBetterModsQuestions.Recognise("Uninstall Stone Quarry?", English with { Purge = null }));
    }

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

    /// <summary>BetterMods versions with ids for these questions give them the same look as their titles do.</summary>
    [Fact]
    public void Ids_EveryQuestionHasOne_WithTheSameLook()
    {
        Assert.Equal(Enum.GetValues<UixBetterModsQuestion>().Order(), UixBetterModsQuestions.Ids.Keys.Order());
        Assert.Equal(UixBetterModsQuestions.Ids.Count, UixBetterModsQuestions.Ids.Values.Distinct().Count());
        foreach ((UixBetterModsQuestion question, string id) in UixBetterModsQuestions.Ids)
        {
            Assert.Equal(UixBetterModsQuestions.Kinds[question], UixBetterModsPopupKinds.ById[id]);
        }
    }

    [Theory]
    [InlineData("purge-versions", UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger)]
    [InlineData("missing-world-mods", UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary)]
    [InlineData("restore-incomplete", UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary)]
    [InlineData("restart-optional", UixIcon.Refresh, UixBetterModsTone.Warning, UixButtonVariant.Primary)]
    public void Ids_ApprovedLook(string id, UixIcon icon, UixBetterModsTone tone, UixButtonVariant confirm)
        => Assert.Equal(new UixBetterModsPopupKind(icon, tone, confirm), UixBetterModsPopupKinds.For(id, "Whatever it says"));

    /// <summary>
    /// Every language the installed BetterMods ships, with a short mod name and with the longest BetterMods shows, whose title it may cut; a
    /// version without the questions has nothing to check.
    /// </summary>
    [BetterModsInstalledFact]
    public void Recognise_EveryLanguageOfTheInstalledBetterMods()
    {
        const string purge = "Purge unused versions of {0}?", restore = "{0} mods this world uses are not installed",
            failed = "Not every mod could be restored", restart = "Restart needed", uninstall = "Uninstall {0}?";
        var wrong = new List<string>();
        foreach ((string language, IReadOnlyDictionary<string, string[]> texts) in BetterModsMetadata.Instance.Languages)
        {
            if (new[] { purge, restore, failed, restart }.Any(t => texts.GetValueOrDefault(t) is not { Length: > 0 }))
            {
                continue;
            }
            foreach (string form in texts[restore]) // every plural form
            {
                UixBetterModsQuestionTitles titles = Titles(texts[purge][0], form, texts[failed][0], texts[restart][0],
                    texts.GetValueOrDefault(uninstall)?.FirstOrDefault());
                void Check(string? shown, UixBetterModsQuestion expected)
                {
                    if (UixBetterModsQuestions.Recognise(shown, titles) is var found && found != expected)
                    {
                        wrong.Add($"{language}: \"{shown}\" is {found?.ToString() ?? "unknown"}, not {expected}");
                    }
                }
                foreach (string name in new[] { "Stone Quarry 2", Name(31), Name(60), Name(56).TrimEnd() + " ..." })
                {
                    Check(OnScreen(titles.Purge!(name)!), UixBetterModsQuestion.Purge);
                    if (titles.Uninstall is { } uninstallTitle)
                    {
                        Check(OnScreen(uninstallTitle(name)!), UixBetterModsQuestion.Purge);
                    }
                }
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
