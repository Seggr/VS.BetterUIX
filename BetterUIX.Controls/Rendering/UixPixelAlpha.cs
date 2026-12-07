using System;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Alpha-format helpers for 32-bit pixel buffers in Cairo ARGB32 memory order (B, G, R, A per pixel, little-endian), rows
/// <c>stride</c> bytes apart. Cairo surfaces and <c>Render2DTexturePremultipliedAlpha</c> expect premultiplied colour, while
/// the game's PNG decoder (<c>Platform.CreateBitmapFromPng</c>) yields straight alpha and its <c>ImageSurface.Image</c> extension
/// copies those channels unchanged — so a decoded image must be premultiplied before Cairo filters, composites or uploads it, or
/// anti-aliased edges come out too bright. Pure byte maths.
/// </summary>
public static class UixPixelAlpha
{
    /// <summary>
    /// Converts straight alpha to premultiplied in place: every pixel with alpha below 255 gets each colour channel
    /// <c>round(c * a / 255)</c>; alpha 0 gives (0, 0, 0, 0); opaque pixels are untouched. Returns how many pixels changed.
    /// Returns 0 (and changes nothing) for an empty or too small buffer. Not idempotent: run it once per decoded image.
    /// </summary>
    public static int Premultiply(Span<byte> bgra, int width, int height, int stride)
    {
        if (!ValidBuffer(bgra.Length, width, height, stride))
        {
            return 0;
        }
        int changed = 0;
        for (int y = 0; y < height; y++)
        {
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int i = row + x * 4;
                int a = bgra[i + 3];
                if (a == 255)
                {
                    continue;
                }
                byte b = Scale(bgra[i], a);
                byte g = Scale(bgra[i + 1], a);
                byte r = Scale(bgra[i + 2], a);
                if (b != bgra[i] || g != bgra[i + 1] || r != bgra[i + 2])
                {
                    bgra[i] = b;
                    bgra[i + 1] = g;
                    bgra[i + 2] = r;
                    changed++;
                }
            }
        }
        return changed;
    }

    /// <summary>
    /// How many pixels have a colour channel above their alpha — impossible in premultiplied data, so any such pixel proves the
    /// buffer is straight alpha. 0 for an empty or too small buffer (and for straight data whose colours never exceed alpha).
    /// </summary>
    public static int CountStraightPixels(ReadOnlySpan<byte> bgra, int width, int height, int stride)
    {
        if (!ValidBuffer(bgra.Length, width, height, stride))
        {
            return 0;
        }
        int count = 0;
        for (int y = 0; y < height; y++)
        {
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int i = row + x * 4;
                byte a = bgra[i + 3];
                if (bgra[i] > a || bgra[i + 1] > a || bgra[i + 2] > a)
                {
                    count++;
                }
            }
        }
        return count;
    }

    /// <summary>Whether the buffer is definitely straight alpha (<see cref="CountStraightPixels"/> &gt; 0).</summary>
    public static bool IsDefinitelyStraight(ReadOnlySpan<byte> bgra, int width, int height, int stride)
        => CountStraightPixels(bgra, width, height, stride) > 0;

    // (c * a + 127) / 255 is exactly round(c * a / 255): c * a / 255 is never a half for integers.
    private static byte Scale(byte c, int a) => (byte)((c * a + 127) / 255);

    private static bool ValidBuffer(int length, int width, int height, int stride)
        => width > 0 && height > 0 && stride >= width * 4 && (long)(height - 1) * stride + width * 4L <= length;
}
