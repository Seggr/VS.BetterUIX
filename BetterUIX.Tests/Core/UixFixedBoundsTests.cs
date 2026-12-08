using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixFixedBounds"/> (STYLE-GUIDE §8.1 R2 / R9, §9.4; audit PX-07 / PX-08): layout rects become
/// <c>ElementBounds.Fixed</c> with snapped edges; screen-px rects are snapped in device px and divided by the GUI scale, so
/// <c>fixed * scale</c> lands back on whole device pixels.
/// </summary>
public class UixFixedBoundsTests
{
    private static readonly UixRect Fractional = new(10.4f, 20.5f, 100.3f, 50.6f);

    // left R(10.4) = 10, top R(20.5) = 21, right R(110.7) = 111, bottom R(71.1) = 71.
    private static readonly UixRect FractionalSnapped = new(10f, 21f, 101f, 50f);

    private static void AssertFixed(double x, double y, double w, double h, ElementBounds b, int precision = 9)
    {
        Assert.Equal(x, b.fixedX, precision);
        Assert.Equal(y, b.fixedY, precision);
        Assert.Equal(w, b.fixedWidth, precision);
        Assert.Equal(h, b.fixedHeight, precision);
    }

    [Fact]
    public void Snap_EdgesNotSize()
    {
        Assert.Equal(FractionalSnapped, UixFixedBounds.Snap(Fractional));
        Assert.Equal(UixPixel.Snap(Fractional), UixFixedBounds.Snap(Fractional));
    }

    [Fact]
    public void Snap_WholeRect_Unchanged()
    {
        var r = new UixRect(10f, 20f, 300f, 40f);
        Assert.Equal(r, UixFixedBounds.Snap(r));
    }

    [Fact]
    public void Of_WritesSnappedWholeUnits()
    {
        AssertFixed(10, 21, 101, 50, UixFixedBounds.Of(Fractional));
    }

    [Fact]
    public void Of_WithOrigin_OffsetsThenSnaps()
    {
        // (0.3, 0.2, 50.4, 20.4) + (10.25, 5.5) = (10.55, 5.7, 50.4, 20.4): left 11, top 6, right R(60.95) = 61, bottom R(26.1) = 26.
        AssertFixed(11, 6, 50, 20, UixFixedBounds.Of(10.25, 5.5, new UixRect(0.3f, 0.2f, 50.4f, 20.4f)));
    }

    [Fact]
    public void Of_NeighboursSharingAnEdge_StaySeamless()
    {
        var left = new UixRect(10.4f, 0f, 50.3f, 10f);
        var right = new UixRect(left.Right, 0f, 40.2f, 10f);
        ElementBounds a = UixFixedBounds.Of(left);
        ElementBounds b = UixFixedBounds.Of(right);
        Assert.Equal(a.fixedX + a.fixedWidth, b.fixedX, 9);
    }

    /// <summary>(100.4, 50.6, 200.2, 30.3) device px at 1.125: snapped (100, 51, 201, 30), / 1.125 = (88.889, 45.333, 178.667, 26.667).</summary>
    [Fact]
    public void FromScreen_SnapsInDevicePxThenDivides()
    {
        UixRect r = UixFixedBounds.FromScreen(new UixRect(100.4f, 50.6f, 200.2f, 30.3f), 1.125f);
        Assert.Equal(100f / 1.125f, r.X, 4);
        Assert.Equal(51f / 1.125f, r.Y, 4);
        Assert.Equal(201f / 1.125f, r.Width, 4);
        Assert.Equal(30f / 1.125f, r.Height, 4);
        Assert.Equal(88.889f, r.X, 3);
        Assert.Equal(45.333f, r.Y, 3);
        Assert.Equal(178.667f, r.Width, 3);
        Assert.Equal(26.667f, r.Height, 3);
    }

    [Fact]
    public void OfScreen_SameNumbersInDoublePrecision()
    {
        ElementBounds b = UixFixedBounds.OfScreen(new UixRect(100.4f, 50.6f, 200.2f, 30.3f), 1.125f);
        AssertFixed(100 / 1.125, 51 / 1.125, 201 / 1.125, 30 / 1.125, b);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.25f)]
    [InlineData(1.375f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void OfScreen_FixedTimesScale_IsWholeDevicePx(float scale)
    {
        var screen = new UixRect(333.3f, 77.7f, 412.45f, 61.2f);
        UixRect snapped = UixPixel.Snap(screen);
        ElementBounds b = UixFixedBounds.OfScreen(screen, scale);
        Assert.Equal(snapped.X, b.fixedX * scale, 6);
        Assert.Equal(snapped.Y, b.fixedY * scale, 6);
        Assert.Equal(snapped.Width, b.fixedWidth * scale, 6);
        Assert.Equal(snapped.Height, b.fixedHeight * scale, 6);

        UixRect f = UixFixedBounds.FromScreen(screen, scale);
        Assert.Equal(snapped.X, f.X * scale, 3);
        Assert.Equal(snapped.Width, f.Width * scale, 3);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void FromScreen_InvalidScale_IsScaleOne(float scale)
    {
        Assert.Equal(FractionalSnapped, UixFixedBounds.FromScreen(Fractional, scale));
        AssertFixed(10, 21, 101, 50, UixFixedBounds.OfScreen(Fractional, scale));
    }
}
