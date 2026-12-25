using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

/// <summary>BetterMods questions that have no popup id of their own (<c>PopupKind</c> "other").</summary>
public enum UixBetterModsQuestion
{
    /// <summary>"Purge unused versions of {0}?"</summary>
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
public sealed record UixBetterModsQuestionTitles(Func<string, string?>? Purge, Func<int, string?>? Restore, Func<string?>? RestoreFailed,
    Func<string?>? Restart);

/// <summary>
/// Recognises the four questions of <see cref="UixBetterModsQuestion"/> in every language: the title on the screen is compared with the
/// title BetterMods would write now, never with an English text. <see cref="Kinds"/> says how each is painted (playground
/// <c>QUESTION_KINDS</c>). Pure.
/// </summary>
public static class UixBetterModsQuestions
{
    /// <summary>Stands in for the mod name when BetterMods is asked for its purge title.</summary>
    public const string NameProbe = "BetterUixProbe";

    /// <summary>BetterMods cuts a long title and ends it with this.</summary>
    private const string Cut = "...";

    /// <summary>Least number of characters around the mod name (or before a cut) that tell one title from another.</summary>
    private const int MinAnchor = 4;

    /// <summary>How each question is painted: icon, tone and confirm button.</summary>
    public static readonly IReadOnlyDictionary<UixBetterModsQuestion, UixBetterModsPopupKind> Kinds =
        new Dictionary<UixBetterModsQuestion, UixBetterModsPopupKind>
        {
            [UixBetterModsQuestion.Purge] = new(UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger),
            [UixBetterModsQuestion.Restore] = new(UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary),
            [UixBetterModsQuestion.RestoreFailed] = new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary),
            [UixBetterModsQuestion.Restart] = new(UixIcon.Refresh, UixBetterModsTone.Warning, UixButtonVariant.Primary),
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
        return titles.Purge is { } purge && IsPurge(shown, purge) ? UixBetterModsQuestion.Purge : null;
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

    /// <summary>The title around the mod name must match; of a cut title only the part before the name can be compared.</summary>
    private static bool IsPurge(string shown, Func<string, string?> title)
    {
        string probe = Normalise(title(NameProbe));
        int at = probe.IndexOf(NameProbe, StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }
        string before = probe[..at];
        string after = probe[(at + NameProbe.Length)..];
        if (before.Trim().Length + after.Trim().Length >= MinAnchor && shown.Length > before.Length + after.Length
            && shown.StartsWith(before, StringComparison.Ordinal) && shown.EndsWith(after, StringComparison.Ordinal))
        {
            return true;
        }
        return before.Trim().Length >= MinAnchor && CutOf(shown) is not null && shown.StartsWith(before, StringComparison.Ordinal);
    }
}
