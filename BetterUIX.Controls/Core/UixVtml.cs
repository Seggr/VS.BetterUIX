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

    private static readonly char[] Special = { '&', '<', '>' };
}
