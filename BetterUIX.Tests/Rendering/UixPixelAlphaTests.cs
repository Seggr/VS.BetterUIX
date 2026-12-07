using System;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// Straight-to-premultiplied alpha conversion and detection: <see cref="UixPixelAlpha"/> (Cairo ARGB32, memory order B, G, R, A).
/// </summary>
public class UixPixelAlphaTests
{
    private static byte[] Image(int width, int height, int stride, byte b, byte g, byte r, byte a = 255, byte pad = 0)
    {
        byte[] px = new byte[stride * height];
        Array.Fill(px, pad);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Set(px, stride, x, y, b, g, r, a);
            }
        }
        return px;
    }

    private static void Set(byte[] px, int stride, int x, int y, byte b, byte g, byte r, byte a = 255)
    {
        int i = y * stride + x * 4;
        px[i] = b;
        px[i + 1] = g;
        px[i + 2] = r;
        px[i + 3] = a;
    }

    private static byte[] Get(byte[] px, int stride, int x, int y)
    {
        int i = y * stride + x * 4;
        return new[] { px[i], px[i + 1], px[i + 2], px[i + 3] };
    }

    private static byte Expected(int c, int a) => (byte)Math.Round(c * a / 255.0, MidpointRounding.AwayFromZero);

    // ---------- Premultiply ----------

    [Fact]
    public void Premultiply_OpaquePixel_Unchanged()
    {
        byte[] px = Image(3, 2, 12, 10, 200, 255);
        byte[] before = (byte[])px.Clone();
        Assert.Equal(0, UixPixelAlpha.Premultiply(px, 3, 2, 12));
        Assert.Equal(before, px);
    }

    [Fact]
    public void Premultiply_FullyTransparentColour_BecomesZero()
    {
        byte[] px = Image(1, 1, 4, 50, 128, 255, 0);
        Assert.Equal(1, UixPixelAlpha.Premultiply(px, 1, 1, 4));
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, px);
    }

    [Theory]
    [InlineData(255, 128, 128)]
    [InlineData(255, 1, 1)]
    [InlineData(1, 254, 1)]
    [InlineData(0, 128, 0)]
    [InlineData(1, 127, 0)] // 127/255 < 0.5 rounds down
    [InlineData(1, 128, 1)] // 128/255 > 0.5 rounds up
    [InlineData(200, 100, 78)] // 78.43
    public void Premultiply_SpotValues(byte c, byte a, byte expected)
    {
        byte[] px = Image(1, 1, 4, c, c, c, a);
        UixPixelAlpha.Premultiply(px, 1, 1, 4);
        Assert.Equal(new[] { expected, expected, expected, a }, px);
    }

    [Fact]
    public void Premultiply_ChannelsScaledIndependently()
    {
        byte[] px = Image(1, 1, 4, 255, 100, 10, 128);
        UixPixelAlpha.Premultiply(px, 1, 1, 4);
        Assert.Equal(new byte[] { Expected(255, 128), Expected(100, 128), Expected(10, 128), 128 }, px);
    }

    [Fact]
    public void Premultiply_EveryColourAlphaPair_MatchesRoundedProduct()
    {
        // One pixel per (c, a): x = c, y = a. G and R carry shifted values so each channel is checked on its own.
        const int w = 256, h = 256, stride = w * 4;
        byte[] px = new byte[stride * h];
        for (int a = 0; a < 256; a++)
        {
            for (int c = 0; c < 256; c++)
            {
                Set(px, stride, c, a, (byte)c, (byte)((c + 85) & 255), (byte)((c + 170) & 255), (byte)a);
            }
        }
        byte[] before = (byte[])px.Clone();

        int changed = UixPixelAlpha.Premultiply(px, w, h, stride);

        int expectedChanged = 0;
        for (int a = 0; a < 256; a++)
        {
            for (int c = 0; c < 256; c++)
            {
                byte[] orig = Get(before, stride, c, a);
                byte[] want = a == 255
                    ? orig
                    : new[] { Expected(orig[0], a), Expected(orig[1], a), Expected(orig[2], a), (byte)a };
                byte[] got = Get(px, stride, c, a);
                if (!want.AsSpan().SequenceEqual(got))
                {
                    Assert.Fail($"c={c} a={a}: expected [{string.Join(",", want)}] got [{string.Join(",", got)}]");
                }
                if (!orig.AsSpan().SequenceEqual(got))
                {
                    expectedChanged++;
                }
            }
        }
        Assert.Equal(expectedChanged, changed);
    }

    [Fact]
    public void Premultiply_StridePadding_Untouched()
    {
        // 2 x 3 pixels in 12-byte rows: 4 padding bytes per row, filled with a marker.
        byte[] px = Image(2, 3, 12, 255, 255, 255, 64, pad: 0xAB);
        UixPixelAlpha.Premultiply(px, 2, 3, 12);
        for (int y = 0; y < 3; y++)
        {
            for (int i = 8; i < 12; i++)
            {
                Assert.Equal(0xAB, px[y * 12 + i]);
            }
            for (int x = 0; x < 2; x++)
            {
                Assert.Equal(new byte[] { 64, 64, 64, 64 }, Get(px, 12, x, y));
            }
        }
    }

    [Fact]
    public void Premultiply_ReturnsChangedPixelCount()
    {
        byte[] px = Image(5, 1, 20, 255, 255, 255);
        Set(px, 20, 0, 0, 255, 255, 255, 128); // changes
        Set(px, 20, 1, 0, 0, 0, 0, 0); // already transparent black: unchanged, not counted
        Set(px, 20, 2, 0, 9, 9, 9, 0); // transparent with colour: changes
        Set(px, 20, 3, 0, 0, 0, 0, 100); // black at partial alpha: unchanged, not counted
        // x = 4 opaque: untouched
        Assert.Equal(2, UixPixelAlpha.Premultiply(px, 5, 1, 20));
        Assert.Equal(new byte[] { 128, 128, 128, 128 }, Get(px, 20, 0, 0));
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, Get(px, 20, 1, 0));
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, Get(px, 20, 2, 0));
        Assert.Equal(new byte[] { 0, 0, 0, 100 }, Get(px, 20, 3, 0));
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, Get(px, 20, 4, 0));
    }

    [Fact]
    public void Premultiply_LastRowWithoutPadding_Valid()
    {
        // Buffer ends right after the last pixel of the last row (no trailing padding).
        byte[] px = new byte[12 + 8];
        Set(px, 12, 0, 0, 255, 255, 255, 128);
        Set(px, 12, 1, 1, 255, 255, 255, 128);
        Assert.Equal(2, UixPixelAlpha.Premultiply(px, 2, 2, 12));
        Assert.Equal(new byte[] { 128, 128, 128, 128 }, Get(px, 12, 1, 1));
    }

    [Theory]
    [InlineData(0, 6, 32)] // no width
    [InlineData(8, 0, 32)] // no height
    [InlineData(-1, 6, 32)]
    [InlineData(8, -1, 32)]
    [InlineData(8, 6, 28)] // stride shorter than a row
    [InlineData(8, 7, 32)] // buffer too small for the rows
    [InlineData(9, 6, 36)] // last row longer than the buffer
    public void Premultiply_InvalidBuffer_ReturnsZeroAndUnchanged(int width, int height, int stride)
    {
        byte[] px = Image(8, 6, 32, 255, 200, 100, 64);
        byte[] before = (byte[])px.Clone();
        Assert.Equal(0, UixPixelAlpha.Premultiply(px, width, height, stride));
        Assert.Equal(before, px);
    }

    [Fact]
    public void Premultiply_EmptyBuffer_ReturnsZero()
    {
        Assert.Equal(0, UixPixelAlpha.Premultiply(Span<byte>.Empty, 1, 1, 4));
    }

    // ---------- CountStraightPixels / IsDefinitelyStraight ----------

    [Fact]
    public void CountStraight_ColourAboveAlpha_Detected()
    {
        byte[] px = Image(4, 2, 16, 0, 0, 0, 0); // transparent black: premultiplied-consistent
        Set(px, 16, 0, 0, 255, 255, 255, 128); // all channels above alpha
        Set(px, 16, 3, 1, 10, 129, 10, 128); // only G above alpha
        Set(px, 16, 2, 0, 128, 128, 128, 128); // equal to alpha: valid premultiplied, not counted
        Assert.Equal(2, UixPixelAlpha.CountStraightPixels(px, 4, 2, 16));
        Assert.True(UixPixelAlpha.IsDefinitelyStraight(px, 4, 2, 16));
    }

    [Fact]
    public void CountStraight_PremultiplyOutput_Zero()
    {
        const int w = 256, h = 256, stride = w * 4;
        byte[] px = new byte[stride * h];
        for (int a = 0; a < 256; a++)
        {
            for (int c = 0; c < 256; c++)
            {
                Set(px, stride, c, a, (byte)c, (byte)(255 - c), (byte)((c * 7) & 255), (byte)a);
            }
        }
        Assert.True(UixPixelAlpha.IsDefinitelyStraight(px, w, h, stride));

        UixPixelAlpha.Premultiply(px, w, h, stride);

        Assert.Equal(0, UixPixelAlpha.CountStraightPixels(px, w, h, stride));
        Assert.False(UixPixelAlpha.IsDefinitelyStraight(px, w, h, stride));
    }

    [Fact]
    public void CountStraight_OpaqueOnly_Zero()
    {
        byte[] px = Image(5, 3, 24, 255, 0, 255, pad: 0xFF);
        Assert.Equal(0, UixPixelAlpha.CountStraightPixels(px, 5, 3, 24));
        Assert.False(UixPixelAlpha.IsDefinitelyStraight(px, 5, 3, 24));
    }

    [Fact]
    public void CountStraight_IgnoresStridePadding()
    {
        // Padding bytes look like a straight pixel (colour 255, alpha 0) but lie outside the row.
        byte[] px = Image(1, 2, 8, 0, 0, 0, 0);
        Set(px, 8, 1, 0, 255, 255, 255, 0);
        Set(px, 8, 1, 1, 255, 255, 255, 0);
        Assert.Equal(0, UixPixelAlpha.CountStraightPixels(px, 1, 2, 8));
    }

    [Theory]
    [InlineData(0, 6, 32)]
    [InlineData(8, 0, 32)]
    [InlineData(-1, 6, 32)]
    [InlineData(8, 6, 28)]
    [InlineData(8, 7, 32)]
    [InlineData(9, 6, 36)]
    public void CountStraight_InvalidBuffer_ZeroAndFalse(int width, int height, int stride)
    {
        byte[] px = Image(8, 6, 32, 255, 255, 255, 0); // straight everywhere if it were read
        Assert.Equal(0, UixPixelAlpha.CountStraightPixels(px, width, height, stride));
        Assert.False(UixPixelAlpha.IsDefinitelyStraight(px, width, height, stride));
    }

    [Fact]
    public void CountStraight_EmptyBuffer_ZeroAndFalse()
    {
        Assert.Equal(0, UixPixelAlpha.CountStraightPixels(ReadOnlySpan<byte>.Empty, 1, 1, 4));
        Assert.False(UixPixelAlpha.IsDefinitelyStraight(ReadOnlySpan<byte>.Empty, 1, 1, 4));
    }
}
