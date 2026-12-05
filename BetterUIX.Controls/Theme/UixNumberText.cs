using System;
using System.Globalization;
using System.Text;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// Canonical text of a number in style documents and colour expressions: plain fixed-point decimal (never exponent
/// form), invariant culture, the shortest digits that round-trip the <see cref="float"/> exactly, no trailing zeros,
/// <c>-0</c> written as <c>0</c>. Examples: <c>0.00001</c>, <c>0.08</c>, <c>1</c>, <c>-0.5</c>, <c>100000000000000000000</c>.
/// Mirrored by <c>formatPlainFloat</c> in <c>playground/js/theme.js</c>.
/// </summary>
public static class UixNumberText
{
    /// <summary>Formats a finite float in the canonical plain-decimal form. Throws for NaN / infinity.</summary>
    public static string Format(float value)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Only finite numbers have a canonical text.");
        }
        if (value == 0f)
        {
            return "0"; // also -0
        }
        // "R" = shortest round-trippable digits (may use exponent form, e.g. 1E-05 or 1E+20).
        return ExpandExponent(value.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>Rewrites invariant numeric text with an optional exponent (<c>1.5E-05</c>) as plain decimal.</summary>
    private static string ExpandExponent(string text)
    {
        int e = text.IndexOfAny(new[] { 'E', 'e' });
        if (e < 0)
        {
            return text;
        }
        int exponent = int.Parse(text.AsSpan(e + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = text[..e];
        bool negative = mantissa.StartsWith('-');
        if (negative)
        {
            mantissa = mantissa[1..];
        }
        int dot = mantissa.IndexOf('.');
        string digits = dot < 0 ? mantissa : mantissa.Remove(dot, 1);
        int point = (dot < 0 ? mantissa.Length : dot) + exponent; // position of the decimal point within digits

        var sb = new StringBuilder(digits.Length + Math.Abs(exponent) + 3);
        if (negative)
        {
            sb.Append('-');
        }
        if (point <= 0)
        {
            sb.Append("0.").Append('0', -point).Append(digits);
        }
        else if (point >= digits.Length)
        {
            sb.Append(digits).Append('0', point - digits.Length);
        }
        else
        {
            sb.Append(digits, 0, point).Append('.').Append(digits, point, digits.Length - point);
        }
        string result = sb.ToString();
        if (result.Contains('.'))
        {
            result = result.TrimEnd('0').TrimEnd('.');
        }
        return result;
    }
}
