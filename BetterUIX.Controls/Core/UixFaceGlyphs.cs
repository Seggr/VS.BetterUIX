using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using BetterUIX.Controls.Theme;
using Cairo;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Which characters a Cairo face can draw, found out from pixels (<see cref="UixGlyphCheck"/>: Cairo reports no missing characters) and
/// remembered per character.
/// </summary>
internal sealed class UixFaceGlyphs
{
    private const int Size = 48;

    [ThreadStatic]
    private static bool probing;

    private readonly Dictionary<char, bool> known = new();
    private byte[][]? missing;

    public UixFaceGlyphs(FontFace face)
    {
        Face = face;
    }

    /// <summary>Whether this thread is drawing a test picture: such a character must reach Cairo as it is, in the face being asked about.</summary>
    public static bool IsProbing => probing;

    public FontFace Face { get; }

    public bool Has(char c)
    {
        lock (known)
        {
            if (!known.TryGetValue(c, out bool has))
            {
                try
                {
                    // An unassigned character and a private-use one: what the font shows for a character it does not have.
                    missing ??= new[] { Draw("\u0378"), Draw("\uE83A") };
                    has = UixGlyphCheck.AllDrawn(new[] { Draw(c.ToString()) }, missing);
                }
                catch (Exception)
                {
                    has = false;
                }
                known.Add(c, has);
            }
            return has;
        }
    }

    private byte[] Draw(string text)
    {
        using var surface = new ImageSurface(Format.Argb32, Size, Size);
        bool outer = probing;
        probing = true;
        try
        {
            using var ctx = new Context(surface);
            ctx.SetContextFontFace(Face);
            ctx.SetFontSize(26.0);
            ctx.MoveTo(8.0, 32.0);
            ctx.ShowText(text);
        }
        finally
        {
            probing = outer;
        }
        surface.Flush();
        var pixels = new byte[surface.Stride * Size];
        Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        return pixels;
    }
}
