using System;
using System.Collections.Generic;
using System.Text;
using BetterUIX.Controls.Core;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure logic of the chat copy feature (<see cref="UixVanillaUiConfig.ChatCopy"/>, BetterUIX chat only): the history-cap range, which groups
/// a chat line belongs to, the right-click to message mapping, the reconciliation with vanilla's own (30-line) history and the plain text
/// that goes to the clipboard. The mod wires it (<c>ChatCopyFeature</c>); everything here is Harmony- and game-state-free.
/// </summary>
public static class UixChatCopy
{
    /// <summary>Default per-group cap of BetterUIX's own chat log (<see cref="UixVanillaUiConfig.ChatCopyHistoryMax"/>).</summary>
    public const int DefaultHistoryMax = 500;

    /// <summary>Smallest allowed cap (vanilla's own history length: below it "Copy all" would reach less than the chat shows).</summary>
    public const int MinHistoryMax = 30;

    /// <summary>Largest allowed cap per group.</summary>
    public const int MaxHistoryMax = 5000;

    /// <summary>Vanilla's history length per group (<c>HudDialogChat.historyMax</c> in 1.22.7), the fallback when it cannot be read.</summary>
    public const int VanillaHistoryMax = 30;

    /// <summary>The cap clamped to [<see cref="MinHistoryMax"/>, <see cref="MaxHistoryMax"/>].</summary>
    public static int ClampHistoryMax(int value) => Math.Clamp(value, MinHistoryMax, MaxHistoryMax);

    /// <summary>
    /// The groups a chat line of <paramref name="groupId"/> lands in, like vanilla's <c>OnNewServerToClientChatLine</c>:
    /// <see cref="GlobalConstants.AllChatGroups"/> = every group in <paramref name="knownGroups"/> (distinct, in order),
    /// <see cref="GlobalConstants.CurrentChatGroup"/> = <paramref name="currentGroupId"/>, any other id = itself.
    /// </summary>
    public static IReadOnlyList<int> TargetGroups(int groupId, int currentGroupId, IEnumerable<int> knownGroups)
    {
        ArgumentNullException.ThrowIfNull(knownGroups);
        if (groupId == GlobalConstants.AllChatGroups)
        {
            var all = new List<int>();
            foreach (int id in knownGroups)
            {
                if (!all.Contains(id))
                {
                    all.Add(id);
                }
            }
            return all;
        }
        return new[] { groupId == GlobalConstants.CurrentChatGroup ? currentGroupId : groupId };
    }

    /// <summary>
    /// Per-message heights from the messages' top edges (<paramref name="tops"/>, ascending, same unit) and the laid-out text's total height:
    /// message k spans [tops[k], tops[k+1]) and the last one [tops[^1], <paramref name="total"/>). Negative spans (bad input) become 0.
    /// </summary>
    public static double[] HeightsFromTops(IReadOnlyList<double> tops, double total)
    {
        ArgumentNullException.ThrowIfNull(tops);
        var heights = new double[tops.Count];
        for (int k = 0; k < tops.Count; k++)
        {
            double next = k + 1 < tops.Count ? tops[k + 1] : total;
            heights[k] = Math.Max(0.0, next - tops[k]);
        }
        return heights;
    }

    /// <summary>
    /// The message under a click in the chat history, or -1. <paramref name="clickY"/> is relative to the top of the visible history area
    /// (the viewport, <paramref name="viewportHeight"/> tall); <paramref name="scrollOffset"/> is how far the text is scrolled up (viewport top
    /// minus text top, 0 = top of the text visible); <paramref name="heights"/> are the messages' laid-out heights in order. A click outside
    /// the viewport, above the first or below the last message gives -1. Non-finite inputs give -1.
    /// </summary>
    public static int MessageIndexAt(IReadOnlyList<double> heights, double scrollOffset, double clickY, double viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(heights);
        if (!double.IsFinite(scrollOffset) || !double.IsFinite(clickY) || !double.IsFinite(viewportHeight)
            || clickY < 0.0 || clickY >= viewportHeight)
        {
            return -1;
        }
        double y = clickY + scrollOffset;
        if (y < 0.0)
        {
            return -1;
        }
        double top = 0.0;
        for (int k = 0; k < heights.Count; k++)
        {
            double h = heights[k];
            if (!double.IsFinite(h) || h < 0.0)
            {
                h = 0.0;
            }
            if (y < top + h)
            {
                return k;
            }
            top += h;
        }
        return -1;
    }

    /// <summary>
    /// How many of BetterUIX's own <paramref name="ownCount"/> logged lines of a group still belong to the chat, given vanilla's current line
    /// count for it (<paramref name="vanillaCount"/>, capped at <paramref name="vanillaMax"/>). Both logs receive the same lines, so vanilla only
    /// holds fewer than min(<paramref name="vanillaMax"/>, own) when it was cleared since (<c>.clearchat</c>, a group left and joined again):
    /// then only the newest <paramref name="vanillaCount"/> lines are kept. Otherwise all <paramref name="ownCount"/>.
    /// </summary>
    public static int KeepCount(int ownCount, int vanillaCount, int vanillaMax)
    {
        int own = Math.Max(0, ownCount);
        int vanilla = Math.Max(0, vanillaCount);
        int expected = Math.Min(Math.Max(1, vanillaMax), own);
        return vanilla < expected ? vanilla : own;
    }

    /// <summary>
    /// One chat line as plain text (<see cref="UixVtml.ToPlainText"/>; <paramref name="hotkey"/> maps <c>&lt;hk&gt;</c> codes to the
    /// player's key names) with its line breaks (CR LF, CR, LF) turned into <paramref name="newline"/>.
    /// </summary>
    public static string PlainLine(string? vtml, Func<string, string?>? hotkey, string newline)
    {
        ArgumentNullException.ThrowIfNull(newline);
        string text = UixVtml.ToPlainText(vtml, hotkey);
        if (text.IndexOfAny(LineBreaks) < 0)
        {
            return text;
        }
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\n", newline, StringComparison.Ordinal);
    }

    /// <summary>The lines as plain text (<see cref="PlainLine"/>), oldest first, one per line, joined with <paramref name="newline"/>.</summary>
    public static string PlainText(IEnumerable<string?> vtmlLines, Func<string, string?>? hotkey, string newline)
    {
        ArgumentNullException.ThrowIfNull(vtmlLines);
        ArgumentNullException.ThrowIfNull(newline);
        var sb = new StringBuilder();
        bool first = true;
        foreach (string? line in vtmlLines)
        {
            if (!first)
            {
                sb.Append(newline);
            }
            first = false;
            sb.Append(PlainLine(line, hotkey, newline));
        }
        return sb.ToString();
    }

    private static readonly char[] LineBreaks = { '\r', '\n' };
}

/// <summary>
/// BetterUIX's own per-group chat log (session only, never persisted): the newest <see cref="Capacity"/> lines of each chat group, oldest
/// first, so "Copy all" reaches further back than vanilla's 30-line history. Not thread-safe (the chat runs on the main thread).
/// </summary>
public sealed class UixChatLog
{
    private readonly Dictionary<int, Queue<string>> groups = new();
    private int capacity;

    /// <summary>A log keeping <paramref name="capacity"/> lines per group (clamped, <see cref="UixChatCopy.ClampHistoryMax"/>).</summary>
    public UixChatLog(int capacity = UixChatCopy.DefaultHistoryMax)
    {
        this.capacity = UixChatCopy.ClampHistoryMax(capacity);
    }

    /// <summary>Lines kept per group (clamped on set); lowering it drops each group's oldest lines at once.</summary>
    public int Capacity
    {
        get => capacity;
        set
        {
            capacity = UixChatCopy.ClampHistoryMax(value);
            foreach (Queue<string> lines in groups.Values)
            {
                Trim(lines, capacity);
            }
        }
    }

    /// <summary>The groups that have a log (possibly empty).</summary>
    public IEnumerable<int> Groups => groups.Keys;

    /// <summary>Appends <paramref name="line"/> (null as "") to <paramref name="groupId"/>'s log, dropping its oldest line past the cap.</summary>
    public void Add(int groupId, string? line)
    {
        Queue<string> lines = GetOrCreate(groupId);
        lines.Enqueue(line ?? "");
        Trim(lines, capacity);
    }

    /// <summary>
    /// Fills <paramref name="groupId"/>'s log with <paramref name="lines"/> (oldest first, the newest <see cref="Capacity"/> kept) when it has no
    /// lines yet; returns false (nothing changed) when it already has some.
    /// </summary>
    public bool Seed(int groupId, IEnumerable<string?> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        Queue<string> log = GetOrCreate(groupId);
        if (log.Count > 0)
        {
            return false;
        }
        foreach (string? line in lines)
        {
            log.Enqueue(line ?? "");
        }
        Trim(log, capacity);
        return true;
    }

    /// <summary>Number of lines logged for <paramref name="groupId"/> (0 for an unknown group).</summary>
    public int Count(int groupId) => groups.TryGetValue(groupId, out Queue<string>? lines) ? lines.Count : 0;

    /// <summary>A copy of <paramref name="groupId"/>'s lines, oldest first (empty for an unknown group).</summary>
    public IReadOnlyList<string> Lines(int groupId)
        => groups.TryGetValue(groupId, out Queue<string>? lines) ? lines.ToArray() : Array.Empty<string>();

    /// <summary>Keeps only the newest <paramref name="keep"/> lines of <paramref name="groupId"/> (0 or less empties it).</summary>
    public void KeepNewest(int groupId, int keep)
    {
        if (groups.TryGetValue(groupId, out Queue<string>? lines))
        {
            Trim(lines, Math.Max(0, keep));
        }
    }

    /// <summary>Forgets every group.</summary>
    public void Clear() => groups.Clear();

    private Queue<string> GetOrCreate(int groupId)
    {
        if (!groups.TryGetValue(groupId, out Queue<string>? lines))
        {
            lines = new Queue<string>();
            groups[groupId] = lines;
        }
        return lines;
    }

    private static void Trim(Queue<string> lines, int max)
    {
        while (lines.Count > max)
        {
            lines.Dequeue();
        }
    }
}
