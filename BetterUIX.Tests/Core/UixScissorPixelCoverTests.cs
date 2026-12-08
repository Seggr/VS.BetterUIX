using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixScissor.PixelCover"/>: the whole-pixel clip covering a render rect (left / top floored, right / bottom ceiled,
/// size = difference of those edges, R2); an empty, negative or NaN size stays 0 instead of growing to a 1 px clip.
/// </summary>
public class UixScissorPixelCoverTests
{
    [Theory]
    // Zero width stays 0; the height is ceil(20.6 + 5) - floor(20.6) = 26 - 20 = 6 (the edges, not the rounded size 5).
    [InlineData(10.4f, 20.6f, 0f, 5f, 10f, 20f, 0f, 6f)]
    [InlineData(10.4f, 20.6f, 5.2f, -1f, 10f, 20f, 6f, 0f)]    // width ceil(15.6) - 10 = 6, negative height 0
    [InlineData(10.4f, 20.6f, 5.2f, 3.1f, 10f, 20f, 6f, 4f)]   // height ceil(23.7) - 20 = 4
    [InlineData(10.4f, 20.6f, float.NaN, 3.1f, 10f, 20f, 0f, 4f)]
    [InlineData(10.4f, 20.6f, 5.2f, float.NaN, 10f, 20f, 6f, 0f)]
    [InlineData(10f, 20f, 30f, 40f, 10f, 20f, 30f, 40f)]       // whole rect unchanged
    [InlineData(-2.5f, -0.5f, 3f, 1f, -3f, -1f, 4f, 2f)]       // floor / ceil on negative coordinates
    [InlineData(10.9f, 20.1f, 0.2f, 0.2f, 10f, 20f, 2f, 1f)]   // a sliver across a pixel edge covers both pixels
    public void PixelCover_FloorsOriginCeilsFarEdges(float x, float y, float w, float h, float ex, float ey, float ew, float eh)
    {
        Assert.Equal(new UixRect(ex, ey, ew, eh), UixScissor.PixelCover(new UixRect(x, y, w, h)));
    }

    [Fact]
    public void PixelCover_AlwaysCoversThePositiveRect()
    {
        var rng = new Random(1234);
        for (int i = 0; i < 2000; i++)
        {
            var r = new UixRect((float)(rng.NextDouble() * 400 - 50), (float)(rng.NextDouble() * 400 - 50),
                (float)(rng.NextDouble() * 120 + 0.01), (float)(rng.NextDouble() * 120 + 0.01));
            UixRect c = UixScissor.PixelCover(r);
            Assert.True(c.X <= r.X && c.Y <= r.Y && c.Right >= r.Right && c.Bottom >= r.Bottom, $"{c} does not cover {r}");
            Assert.True(c.X == MathF.Floor(c.X) && c.Y == MathF.Floor(c.Y) && c.Width == MathF.Floor(c.Width) && c.Height == MathF.Floor(c.Height),
                $"{c} is not on whole pixels");
            Assert.True(c.Width - r.Width < 2f && c.Height - r.Height < 2f, $"{c} grows {r} by 2 px or more");
        }
    }

    [Fact]
    public void PixelCover_IsIdempotent()
    {
        UixRect once = UixScissor.PixelCover(new UixRect(10.4f, 20.6f, 5.2f, 3.1f));
        Assert.Equal(once, UixScissor.PixelCover(once));
    }
}
