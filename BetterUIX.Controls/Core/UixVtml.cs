using System;
using System.Collections.Generic;
using System.Text;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Plain text to VTML (vanilla's rich-text markup: chat messages, command results, rich-text elements). A literal <c>&lt;</c> starts
/// a tag and swallows the rest of the text, so anything not meant as markup (mod ids, owner names, method names, report lines) goes
/// through <see cref="Escape"/> before it reaches chat. Log output stays plain (unescaped).
/// </summary>
public static class UixVtml
{
    /// <summary>
    /// Escapes <c>&amp;</c>, <c>&lt;</c> and <c>&gt;</c> as entities (<c>&amp;amp;</c>, <c>&amp;lt;</c>, <c>&amp;gt;</c>); everything
    /// else, newlines included, is kept. Null gives "".
    /// </summary>
    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        if (text.IndexOfAny(Special) < 0)
        {
            return text;
        }
        var sb = new StringBuilder(text.Length + 16);
        foreach (char c in text)
        {
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// A multi-line chat message: each line escaped (<see cref="Escape"/>), joined with <c>\n</c> (one line per entry in chat). Null
    /// entries become empty lines.
    /// </summary>
    public static string EscapeLines(IEnumerable<string?> lines)
    {
        var sb = new StringBuilder();
        bool first = true;
        foreach (string? line in lines)
        {
            if (!first)
            {
                sb.Append('\n');
            }
            first = false;
            sb.Append(Escape(line));
        }
        return sb.ToString();
    }

    /// <summary>
    /// The visible text of a VTML string (the reverse of <see cref="Escape"/>, for copying or measuring): <c>&lt;br&gt;</c> (any case, with or
    /// without a slash) becomes a line break, every other tag is dropped (its inner text kept), and the entities <c>&amp;lt;</c>
    /// <c>&amp;gt;</c> <c>&amp;quot;</c> <c>&amp;apos;</c> <c>&amp;nbsp;</c> <c>&amp;amp;</c> are decoded in one pass (so <c>&amp;amp;lt;</c>
    /// gives <c>&amp;lt;</c>). An unclosed <c>&lt;</c> stays as text with everything after it. With <paramref name="hotkey"/>, a
    /// <c>&lt;hk&gt;code&lt;/hk&gt;</c> pair (any case) becomes <paramref name="hotkey"/>(code) (code trimmed), or the trimmed code when it
    /// returns null; without it the inner text is kept like any other tag's. Whitespace and line breaks are kept. Null gives "".
    /// </summary>
    public static string ToPlainText(string? vtml, Func<string, string?>? hotkey = null)
    {
        if (string.IsNullOrEmpty(vtml))
        {
            return "";
        }
        var sb = new StringBuilder(vtml.Length);
        int i = 0;
        while (i < vtml.Length)
        {
            char ch = vtml[i];
            if (ch == '<')
            {
                int end = vtml.IndexOf('>', i + 1);
                if (end < 0)
                {
                    sb.Append(vtml, i, vtml.Length - i);
                    break;
                }
                string tag = vtml.Substring(i + 1, end - i - 1).Trim().TrimEnd('/').Trim();
                if (string.Equals(tag, "br", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append('\n');
                }
                else if (hotkey is not null && string.Equals(tag, "hk", StringComparison.OrdinalIgnoreCase))
                {
                    int close = vtml.IndexOf(HotkeyClose, end + 1, StringComparison.OrdinalIgnoreCase);
                    if (close >= 0)
                    {
                        string code = vtml.Substring(end + 1, close - end - 1).Trim();
                        sb.Append(hotkey(code) ?? code);
                        i = close + HotkeyClose.Length;
                        continue;
                    }
                }
                i = end + 1;
                continue;
            }
            if (ch == '&' && TryEntity(vtml, i, out char decoded, out int length))
            {
                sb.Append(decoded);
                i += length;
                continue;
            }
            sb.Append(ch);
            i++;
        }
        return sb.ToString();
    }

    private const string HotkeyClose = "</hk>";

    private static bool TryEntity(string text, int at, out char decoded, out int length)
    {
        foreach ((string name, char value) in Entities)
        {
            if (string.CompareOrdinal(text, at, name, 0, name.Length) == 0)
            {
                decoded = value;
                length = name.Length;
                return true;
            }
        }
        decoded = '\0';
        length = 0;
        return false;
    }

    private static readonly (string Name, char Value)[] Entities =
    {
        ("&lt;", '<'), ("&gt;", '>'), ("&quot;", '"'), ("&apos;", '\''), ("&nbsp;", ' '), ("&amp;", '&'),
    };

    private static readonly char[] Special = { '&', '<', '>' };
}
