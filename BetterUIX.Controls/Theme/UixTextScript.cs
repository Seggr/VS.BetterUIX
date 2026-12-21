using System;
using System.Text;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// The language whose font a text needs, told by its characters: for text without a language, such as a person's name. The answer is meant
/// for <see cref="UixLanguageFonts.ForText"/>. Pure.
/// </summary>
public static class UixTextScript
{
    /// <summary>
    /// The game language code of <paramref name="text"/>'s script, or null when no language font is about it (Latin, Cyrillic, digits only):
    /// <list type="bullet">
    /// <item>Hangul <c>ko</c>, kana <c>ja</c>, bopomofo <c>zh-tw</c>, wherever they stand: next to Chinese characters they tell the language;</item>
    /// <item>Thai <c>th</c>, Arabic <c>ar</c>;</item>
    /// <item>Chinese characters alone are shared: <paramref name="hint"/> when it is <c>ja</c>, <c>zh-cn</c> or <c>zh-tw</c>, else <c>zh-cn</c>.</item>
    /// </list>
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="hint">The language the text probably is in (a translator's language, else the loaded one), or null.</param>
    public static string? LanguageOf(string? text, string? hint = null)
    {
        string? other = null;
        bool han = false;
        foreach (Rune rune in (text ?? "").EnumerateRunes())
        {
            switch (rune.Value)
            {
                case >= 0x1100 and <= 0x11FF or >= 0x3130 and <= 0x318F or >= 0xA960 and <= 0xA97F or >= 0xAC00 and <= 0xD7FF:
                    return "ko";
                // Without U+30FB, the middle dot: Chinese uses it in foreign names too.
                case >= 0x3041 and <= 0x30FA or >= 0x30FC and <= 0x30FF or >= 0x31F0 and <= 0x31FF or >= 0xFF66 and <= 0xFF9F:
                    return "ja";
                case >= 0x3105 and <= 0x312F or >= 0x31A0 and <= 0x31BF:
                    return "zh-tw";
                case >= 0x0E01 and <= 0x0E7F:
                    other ??= "th";
                    break;
                case >= 0x0600 and <= 0x06FF or >= 0x0750 and <= 0x077F or >= 0x0870 and <= 0x08FF or >= 0xFB50 and <= 0xFDFF
                    or >= 0xFE70 and <= 0xFEFC:
                    other ??= "ar";
                    break;
                case 0x3005 or 0x3007 or >= 0x3400 and <= 0x4DBF or >= 0x4E00 and <= 0x9FFF or >= 0xF900 and <= 0xFAFF
                    or >= 0x20000 and <= 0x3FFFF:
                    han = true;
                    break;
            }
        }
        return han ? HanLanguage(hint) : other;
    }

    private static string HanLanguage(string? hint)
    {
        string code = hint?.Trim().ToLowerInvariant() ?? "";
        return code is "ja" or "zh-tw" ? code : "zh-cn";
    }
}
