using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// BetterMods questions that had no popup id of their own (<c>PopupKind</c> "other") up to BetterMods 1.2.18; later versions give them the
/// ids of <see cref="UixBetterModsQuestions.Ids"/>.
/// </summary>
public enum UixBetterModsQuestion
{
    /// <summary>"Purge unused versions of {0}?", or "Uninstall {0}?" when no copy of the mod would be left.</summary>
    Purge,

    /// <summary>"{0} mods this world uses are not installed"</summary>
    Restore,

    /// <summary>"Not every mod could be restored"</summary>
    RestoreFailed,

    /// <summary>"Restart needed"</summary>
    Restart,
}

/// <summary>
/// The titles BetterMods gives its questions right now, in its own language, asked from BetterMods itself. A null delegate (or a null
/// answer) = this BetterMods has no such title.
/// </summary>
/// <param name="Purge">The purge question's title for a mod name.</param>
/// <param name="Restore">The restore question's title for a number of mods.</param>
/// <param name="RestoreFailed">The title of the message after a restore with failures.</param>
/// <param name="Restart">The title of the restart question after a restore.</param>
/// <param name="Uninstall">The purge question's title for a mod name when every copy goes.</param>
public sealed record UixBetterModsQuestionTitles(Func<string, string?>? Purge, Func<int, string?>? Restore, Func<string?>? RestoreFailed,
    Func<string?>? Restart, Func<string, string?>? Uninstall = null);

/// <summary>
/// Recognises the questions of <see cref="UixBetterModsQuestion"/> in every language: the title on the screen is compared with the
/// title BetterMods would write now, never with an English text. <see cref="Kinds"/> says how each is painted (playground
/// <c>QUESTION_KINDS</c>). Pure.
/// </summary>
public static class UixBetterModsQuestions
{
    /// <summary>Stands in for the mod name when BetterMods is asked for its purge titles.</summary>
    public const string NameProbe = "BetterUixProbe";

    /// <summary>BetterMods cuts a long title and ends it with this.</summary>
    private const string Cut = "...";

    /// <summary>Least length (<see cref="Weight"/>) of the text around the mod name, or before a cut, that tells one title from another.</summary>
    private const int MinAnchor = 4;

    /// <summary>First character of the East Asian scripts, where one character says about as much as two letters.</summary>
    private const char FirstWide = '\u2E80';

    /// <summary>How each question is painted: icon, tone and confirm button.</summary>
    public static readonly IReadOnlyDictionary<UixBetterModsQuestion, UixBetterModsPopupKind> Kinds =
        new Dictionary<UixBetterModsQuestion, UixBetterModsPopupKind>
        {
            [UixBetterModsQuestion.Purge] = new(UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger),
            [UixBetterModsQuestion.Restore] = new(UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary),
            [UixBetterModsQuestion.RestoreFailed] = new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary),
            [UixBetterModsQuestion.Restart] = new(UixIcon.Refresh, UixBetterModsTone.Warning, UixButtonVariant.Primary),
        };

    /// <summary>The popup id BetterMods gives each question in versions after 1.2.18 (<see cref="UixBetterModsPopupKinds.ById"/>).</summary>
    public static readonly IReadOnlyDictionary<UixBetterModsQuestion, string> Ids = new Dictionary<UixBetterModsQuestion, string>
    {
        [UixBetterModsQuestion.Purge] = "purge-versions",
        [UixBetterModsQuestion.Restore] = "missing-world-mods",
        [UixBetterModsQuestion.RestoreFailed] = "restore-incomplete",
        [UixBetterModsQuestion.Restart] = "restart-optional",
    };

    /// <summary>The question a title belongs to, or null.</summary>
    public static UixBetterModsQuestion? Recognise(string? title, UixBetterModsQuestionTitles titles)
    {
        ArgumentNullException.ThrowIfNull(titles);
        string shown = Normalise(title);
        if (shown.Length == 0)
        {
            return null;
        }
        if (Same(shown, titles.RestoreFailed?.Invoke()))
        {
            return UixBetterModsQuestion.RestoreFailed;
        }
        if (Same(shown, titles.Restart?.Invoke()))
        {
            return UixBetterModsQuestion.Restart;
        }
        if (titles.Restore is { } restore && IsRestore(shown, restore))
        {
            return UixBetterModsQuestion.Restore;
        }
        return IsNamed(shown, titles.Purge) || IsNamed(shown, titles.Uninstall) ? UixBetterModsQuestion.Purge : null;
    }

    /// <summary>The title as BetterMods displays it: invisible characters dropped, white space collapsed, trimmed.</summary>
    public static string Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }
        var line = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                if (line.Length > 0 && line[^1] != ' ')
                {
                    line.Append(' ');
                }
            }
            else if (!char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format)
            {
                line.Append(c);
            }
        }
        return line.ToString().TrimEnd();
    }

    private static bool Same(string shown, string? expected)
    {
        string full = Normalise(expected);
        return full.Length > 0
            && (shown == full || (CutOf(shown) is { Length: >= MinAnchor } start && full.StartsWith(start, StringComparison.Ordinal)));
    }

    /// <summary>The kept part of a title BetterMods cut, or null when it is not cut.</summary>
    private static string? CutOf(string shown)
        => shown.EndsWith(Cut, StringComparison.Ordinal) ? shown[..^Cut.Length].TrimEnd() : null;

    /// <summary>The count can stand anywhere in the title, so every number in it is tried.</summary>
    private static bool IsRestore(string shown, Func<int, string?> title)
    {
        int i = 0;
        while (i < shown.Length)
        {
            if (!char.IsAsciiDigit(shown[i]))
            {
                i++;
                continue;
            }
            int start = i;
            while (i < shown.Length && char.IsAsciiDigit(shown[i]))
            {
                i++;
            }
            if (int.TryParse(shown.AsSpan(start, i - start), NumberStyles.None, CultureInfo.InvariantCulture, out int count) && Same(shown, title(count)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The title around the mod name must match. Of a cut title the text before the name is compared, or the start of the text after it:
    /// some languages put the name first.
    /// </summary>
    private static bool IsNamed(string shown, Func<string, string?>? title)
    {
        string probe = Normalise(title?.Invoke(NameProbe));
        int at = probe.IndexOf(NameProbe, StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }
        string before = probe[..at];
        string after = probe[(at + NameProbe.Length)..];
        if (!shown.StartsWith(before, StringComparison.Ordinal))
        {
            return false;
        }
        if (Weight(before) + Weight(after) >= MinAnchor && shown.Length > before.Length + after.Length && shown.EndsWith(after, StringComparison.Ordinal))
        {
            return true;
        }
        return CutOf(shown) is { } kept && (Weight(before) >= MinAnchor || EndsInStartOf(kept, before.Length, after));
    }

    /// <summary>
    /// Whether <paramref name="kept"/>, past its first <paramref name="skip"/> characters and at least one of the name, ends with the
    /// start of <paramref name="after"/>.
    /// </summary>
    private static bool EndsInStartOf(string kept, int skip, string after)
    {
        for (int length = Math.Min(after.Length, kept.Length - skip - 1); length > 0; length--)
        {
            string start = after[..length].TrimEnd();
            if (Weight(start) < MinAnchor)
            {
                return false;
            }
            if (kept.EndsWith(start, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The length of <paramref name="text"/> without the blanks around it; an East Asian character counts twice.</summary>
    private static int Weight(string text)
    {
        int weight = 0;
        foreach (char c in text.AsSpan().Trim())
        {
            weight += c >= FirstWide ? 2 : 1;
        }
        return weight;
    }
}
