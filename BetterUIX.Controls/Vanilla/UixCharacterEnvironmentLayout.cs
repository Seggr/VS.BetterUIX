using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// One line of vanilla's environment text (<c>CharacterExtraDialogs.getEnvText</c>: lang <c>character-envtext</c>, e.g.
/// "Date: …", "Outside Temperature: …", "Rainfall in this Area: …", plus any lines mods append through <c>OnEnvText</c>), split
/// at its first label separator. A line without a separator is a note (<see cref="Label"/> empty, the whole line in
/// <see cref="Value"/>).
/// </summary>
public readonly record struct UixEnvironmentLine(string Label, string Value)
{
    /// <summary>Whether the line had no label (shown across the full row width).</summary>
    public bool IsNote => Label.Length == 0;
}

/// <summary>The label and value rects of one environment row (window-relative, unscaled; a note row has an empty label).</summary>
public readonly record struct UixEnvironmentRow(UixRect Label, UixRect Value);

/// <summary>The environment strip of the character window (window-relative, unscaled).</summary>
/// <param name="WindowHeight">The character window's height with the strip (strip bottom + the shell padding).</param>
/// <param name="Panel">The strip's panel, under the window content, as wide as the window's column (the content, or a hosted Character tab's frame).</param>
/// <param name="Header">The heading row ("Environment") inside the panel.</param>
/// <param name="Rows">One entry per line, in order.</param>
public sealed record UixCharacterEnvironmentGeometry(float WindowHeight, UixRect Panel, UixRect Header, UixEnvironmentRow[] Rows);

/// <summary>
/// The character window's environment strip (config <c>MergeEnvironmentPanel</c>): instead of vanilla's separate "Environment"
/// window under the character window, its lines are parsed (<see cref="Parse"/>) into label / value rows and shown in a panel
/// <see cref="Gap"/> below the window content, lined up with its column (<see cref="Compute"/>); the window grows by the strip. Values are
/// updated in place while the row shape (count and labels, <see cref="SameShape"/>) stays the same. All values are unscaled GUI
/// units.
/// </summary>
public static class UixCharacterEnvironmentLayout
{
    /// <summary>Gap between the window content (tab area) and the panel.</summary>
    public const float Gap = 8f;

    /// <summary>Padding inside the panel.</summary>
    public const float Padding = 8f;

    /// <summary>Height of the heading row.</summary>
    public const float HeaderHeight = 20f;

    /// <summary>Height of one line row.</summary>
    public const float RowHeight = 20f;

    /// <summary>Label column width (room for "Rainfall in this Area").</summary>
    public const float LabelWidth = 150f;

    /// <summary>Gap between the label and value columns.</summary>
    public const float ColumnGap = 8f;

    /// <summary>How often vanilla refreshes the environment text while the window is open (its 2 s game tick), in seconds.</summary>
    public const float RefreshSeconds = 2f;

    /// <summary>
    /// Splits <paramref name="text"/> into lines (\n; a trailing \r is dropped; blank lines skipped) and each line at its first
    /// ": " (or a full-width colon "："): label = text before it, value = text after it, both trimmed. A line without a
    /// separator, or with an empty label, is a note. Null / blank text gives no lines.
    /// </summary>
    public static UixEnvironmentLine[] Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<UixEnvironmentLine>();
        }
        var lines = new List<UixEnvironmentLine>();
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0)
            {
                continue;
            }
            int ascii = line.IndexOf(": ", StringComparison.Ordinal);
            int wide = line.IndexOf('：');
            int at = ascii < 0 ? wide : wide < 0 ? ascii : Math.Min(ascii, wide);
            int length = at == ascii && ascii >= 0 ? 2 : 1;
            string label = at > 0 ? line[..at].Trim() : "";
            lines.Add(label.Length == 0 ? new UixEnvironmentLine("", line) : new UixEnvironmentLine(label, line[(at + length)..].Trim()));
        }
        return lines.ToArray();
    }

    /// <summary>
    /// Whether <paramref name="a"/> and <paramref name="b"/> have the same row shape: same count, and per row the same label
    /// (ordinal) and the same note-ness. Values may differ. Null counts as empty.
    /// </summary>
    public static bool SameShape(IReadOnlyList<UixEnvironmentLine>? a, IReadOnlyList<UixEnvironmentLine>? b)
    {
        int count = a?.Count ?? 0;
        if (count != (b?.Count ?? 0))
        {
            return false;
        }
        for (int i = 0; i < count; i++)
        {
            if (!string.Equals(a![i].Label, b![i].Label, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// The strip under <paramref name="window"/>'s content for <paramref name="lines"/> (negative counts as 0; note rows are
    /// marked by <paramref name="notes"/> where given, by index): panel at (column x, content bottom + <see cref="Gap"/>), column
    /// width (the column is <see cref="UixCharacterDialogGeometry.Column"/>, a hosted Character tab's frame, so the card lines up with it;
    /// empty: the content), height 2 x <see cref="Padding"/> + <see cref="HeaderHeight"/> + lines x <see cref="RowHeight"/>; label column
    /// <see cref="LabelWidth"/> (clamped to the inner width), value column the rest after <see cref="ColumnGap"/>; a note row's
    /// value spans the inner width. Window height = panel bottom + the shell padding.
    /// </summary>
    public static UixCharacterEnvironmentGeometry Compute(UixCharacterDialogGeometry window, int lines, IReadOnlyList<bool>? notes = null)
    {
        ArgumentNullException.ThrowIfNull(window);
        int count = Math.Max(0, lines);
        UixRect content = window.Content;
        UixRect column = window.Column.Width > 0f ? window.Column : content;
        float innerWidth = Math.Max(0f, column.Width - 2f * Padding);
        float labelWidth = Math.Min(LabelWidth, innerWidth);
        float valueX = labelWidth + ColumnGap;
        float valueWidth = Math.Max(0f, innerWidth - valueX);

        var panel = new UixRect(column.X, content.Bottom + Gap, column.Width, 2f * Padding + HeaderHeight + count * RowHeight);
        float x = panel.X + Padding;
        var header = new UixRect(x, panel.Y + Padding, innerWidth, HeaderHeight);
        var rows = new UixEnvironmentRow[count];
        for (int i = 0; i < count; i++)
        {
            float y = header.Bottom + i * RowHeight;
            bool note = notes is not null && i < notes.Count && notes[i];
            rows[i] = note
                ? new UixEnvironmentRow(new UixRect(x, y, 0f, RowHeight), new UixRect(x, y, innerWidth, RowHeight))
                : new UixEnvironmentRow(new UixRect(x, y, labelWidth, RowHeight), new UixRect(x + valueX, y, valueWidth, RowHeight));
        }
        return new UixCharacterEnvironmentGeometry(panel.Bottom + UixDialogShellLayout.Padding, panel, header, rows);
    }
}
