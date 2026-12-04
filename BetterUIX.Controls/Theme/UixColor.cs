using System;
using System.Globalization;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// An sRGB colour with straight (non-premultiplied) alpha, every channel in 0..1.
/// Pure value type: no GL or Cairo dependencies, so all colour maths is unit-testable.
/// </summary>
public readonly record struct UixColor(float R, float G, float B, float A = 1f)
{
    public static readonly UixColor Transparent = new(0f, 0f, 0f, 0f);
    public static readonly UixColor Black = new(0f, 0f, 0f, 1f);
    public static readonly UixColor White = new(1f, 1f, 1f, 1f);

    /// <summary>Creates a colour from 0..255 channel bytes.</summary>
    public static UixColor FromBytes(byte r, byte g, byte b, byte a = 255)
        => new(r / 255f, g / 255f, b / 255f, a / 255f);

    /// <summary>
    /// Parses CSS-style hex: #RGB, #RGBA, #RRGGBB or #RRGGBBAA (the leading # is optional).
    /// </summary>
    public static UixColor FromHex(string hex)
    {
        if (!TryFromHex(hex, out UixColor color))
        {
            throw new FormatException($"'{hex}' is not a valid hex colour (#RGB, #RGBA, #RRGGBB or #RRGGBBAA).");
        }
        return color;
    }

    public static bool TryFromHex(string? hex, out UixColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        ReadOnlySpan<char> s = hex.AsSpan().Trim();
        if (s.Length > 0 && s[0] == '#')
        {
            s = s[1..];
        }

        // Expand short forms (#RGB / #RGBA) to the long forms.
        Span<char> buf = stackalloc char[8];
        int len;
        if (s.Length == 3 || s.Length == 4)
        {
            for (int i = 0; i < s.Length; i++)
            {
                buf[i * 2] = s[i];
                buf[i * 2 + 1] = s[i];
            }
            len = s.Length * 2;
        }
        else if (s.Length == 6 || s.Length == 8)
        {
            s.CopyTo(buf);
            len = s.Length;
        }
        else
        {
            return false;
        }

        if (!byte.TryParse(buf[..2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte r)
            || !byte.TryParse(buf.Slice(2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte g)
            || !byte.TryParse(buf.Slice(4, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte b))
        {
            return false;
        }

        byte a = 255;
        if (len == 8 && !byte.TryParse(buf.Slice(6, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out a))
        {
            return false;
        }

        color = FromBytes(r, g, b, a);
        return true;
    }

    /// <summary>Formats as lowercase #rrggbb when opaque, otherwise #rrggbbaa.</summary>
    public string ToHex()
    {
        static byte ToByte(float v) => (byte)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);
        string rgb = $"#{ToByte(R):x2}{ToByte(G):x2}{ToByte(B):x2}";
        byte alpha = ToByte(A);
        return alpha == 255 ? rgb : rgb + alpha.ToString("x2", CultureInfo.InvariantCulture);
    }

    public UixColor WithAlpha(float alpha) => this with { A = Math.Clamp(alpha, 0f, 1f) };

    /// <summary>Multiplies the alpha channel (e.g. for an element opacity).</summary>
    public UixColor MultiplyAlpha(float factor) => this with { A = Math.Clamp(A * factor, 0f, 1f) };

    /// <summary>Linear interpolation of all four channels; t is clamped to 0..1.</summary>
    public static UixColor Lerp(UixColor a, UixColor b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new UixColor(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>Mixes the RGB channels towards <paramref name="other"/> by <paramref name="amount"/>, keeping this alpha.</summary>
    public UixColor Mix(UixColor other, float amount)
    {
        UixColor mixed = Lerp(this, other, amount);
        return mixed with { A = A };
    }

    /// <summary>Mixes towards white by <paramref name="amount"/> (0..1), keeping alpha.</summary>
    public UixColor Lighten(float amount) => Mix(White, amount);

    /// <summary>Mixes towards black by <paramref name="amount"/> (0..1), keeping alpha.</summary>
    public UixColor Darken(float amount) => Mix(Black, amount);

    /// <summary>Premultiplied channels (rgb * a, a), as the GUI blend mode expects.</summary>
    public UixColor Premultiplied() => new(R * A, G * A, B * A, A);

    /// <summary>WCAG relative luminance of the RGB channels (alpha ignored).</summary>
    public float RelativeLuminance()
    {
        static float Lin(float c) => c <= 0.03928f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * Lin(R) + 0.7152f * Lin(G) + 0.0722f * Lin(B);
    }

    /// <summary>WCAG contrast ratio between two colours (1..21).</summary>
    public static float ContrastRatio(UixColor a, UixColor b)
    {
        float la = a.RelativeLuminance();
        float lb = b.RelativeLuminance();
        float hi = Math.Max(la, lb);
        float lo = Math.Min(la, lb);
        return (hi + 0.05f) / (lo + 0.05f);
    }

    /// <summary>The double[4] RGBA form used by GuiStyle and CairoFont.</summary>
    public double[] ToDoubles() => new double[] { R, G, B, A };

    public override string ToString() => ToHex();
}
