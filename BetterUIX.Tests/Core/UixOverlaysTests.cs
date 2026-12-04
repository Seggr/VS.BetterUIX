using System;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

[Collection(GlobalStateCollection.Name)]
public sealed class UixOverlaysTests : IDisposable
{
    public UixOverlaysTests() => UixOverlays.Reset();

    public void Dispose() => UixOverlays.Reset();

    [Fact]
    public void Defaults()
    {
        Assert.Equal(0, UixOverlays.OpenModalCount);
        Assert.Equal(0, UixOverlays.RenderLayer);
        Assert.Equal(1f, UixOverlays.RenderOpacity);
        Assert.False(UixOverlays.IsPointerCovered);
        Assert.Equal(250L, UixOverlays.EscapeWindowMs);
    }

    [Fact]
    public void ModalOpened_ReturnsIncreasingLayers_ClosedNeverBelowZero()
    {
        Assert.Equal(1, UixOverlays.ModalOpened());
        Assert.Equal(2, UixOverlays.ModalOpened());
        Assert.Equal(2, UixOverlays.OpenModalCount);
        UixOverlays.ModalClosed();
        Assert.Equal(1, UixOverlays.OpenModalCount);
        UixOverlays.ModalClosed();
        UixOverlays.ModalClosed();
        Assert.Equal(0, UixOverlays.OpenModalCount);
        Assert.Equal(1, UixOverlays.ModalOpened());
    }

    [Fact]
    public void IsPointerCovered_WhenAModalIsAboveTheRenderedLayer()
    {
        int first = UixOverlays.ModalOpened();
        Assert.True(UixOverlays.IsPointerCovered);              // ordinary dialog under a modal
        using (UixOverlays.EnterLayer(first))
        {
            Assert.False(UixOverlays.IsPointerCovered);         // the topmost modal itself
            int second = UixOverlays.ModalOpened();
            Assert.True(UixOverlays.IsPointerCovered);          // first modal under the second
            using (UixOverlays.EnterLayer(second))
            {
                Assert.False(UixOverlays.IsPointerCovered);
            }
        }
        Assert.True(UixOverlays.IsPointerCovered);
        UixOverlays.ModalClosed();
        UixOverlays.ModalClosed();
        Assert.False(UixOverlays.IsPointerCovered);
    }

    [Fact]
    public void EnterLayer_RestoresPreviousLayerAndOpacity_Nested()
    {
        using (UixOverlays.EnterLayer(1, 0.5f))
        {
            Assert.Equal(1, UixOverlays.RenderLayer);
            Assert.Equal(0.5f, UixOverlays.RenderOpacity);
            using (UixOverlays.EnterLayer(2, 0.25f))
            {
                Assert.Equal(2, UixOverlays.RenderLayer);
                Assert.Equal(0.25f, UixOverlays.RenderOpacity);
            }
            Assert.Equal(1, UixOverlays.RenderLayer);
            Assert.Equal(0.5f, UixOverlays.RenderOpacity);
        }
        Assert.Equal(0, UixOverlays.RenderLayer);
        Assert.Equal(1f, UixOverlays.RenderOpacity);
    }

    [Theory]
    [InlineData(-3, 0.5f, 0, 0.5f)]
    [InlineData(1, float.NaN, 1, 1f)]
    [InlineData(1, 2f, 1, 1f)]
    [InlineData(1, -1f, 1, 0f)]
    public void EnterLayer_SanitizesArguments(int layer, float opacity, int expectedLayer, float expectedOpacity)
    {
        using (UixOverlays.EnterLayer(layer, opacity))
        {
            Assert.Equal(expectedLayer, UixOverlays.RenderLayer);
            Assert.Equal(expectedOpacity, UixOverlays.RenderOpacity);
        }
        Assert.Equal(0, UixOverlays.RenderLayer);
        Assert.Equal(1f, UixOverlays.RenderOpacity);
    }

    [Fact]
    public void EnterLayer_DefaultOpacityIsOne()
    {
        using (UixOverlays.EnterLayer(1, 0.3f))
        {
            using (UixOverlays.EnterLayer(2))
            {
                Assert.Equal(1f, UixOverlays.RenderOpacity);
            }
            Assert.Equal(0.3f, UixOverlays.RenderOpacity);
        }
    }

    [Fact]
    public void ShouldIgnoreEscape_FalseWithoutModalOrRecentModalEscape()
    {
        Assert.False(UixOverlays.ShouldIgnoreEscape(1000L));
        Assert.False(UixOverlays.ShouldIgnoreEscape(0L));
        Assert.False(UixOverlays.ShouldIgnoreEscape(Environment.TickCount64));
        Assert.False(UixOverlays.ShouldIgnoreEscape());
    }

    [Fact]
    public void ShouldIgnoreEscape_TrueWhileAModalIsOpen()
    {
        UixOverlays.ModalOpened();
        Assert.True(UixOverlays.ShouldIgnoreEscape(1000L));
        Assert.True(UixOverlays.ShouldIgnoreEscape());
        UixOverlays.ModalClosed();
        Assert.False(UixOverlays.ShouldIgnoreEscape(1000L));
    }

    [Theory]
    [InlineData(1000L, true)]
    [InlineData(1100L, true)]
    [InlineData(1250L, true)]   // window inclusive
    [InlineData(1251L, false)]
    [InlineData(5000L, false)]
    public void ShouldIgnoreEscape_TimeWindowAfterModalEscape(long now, bool expected)
    {
        UixOverlays.NoteModalEscape(1000L);
        Assert.Equal(expected, UixOverlays.ShouldIgnoreEscape(now));
    }

    [Fact]
    public void ShouldIgnoreEscape_CurrentTimeOverload_UsesTickCount()
    {
        UixOverlays.NoteModalEscape(Environment.TickCount64);
        Assert.True(UixOverlays.ShouldIgnoreEscape());
        UixOverlays.NoteModalEscape(Environment.TickCount64 - 10_000);
        Assert.False(UixOverlays.ShouldIgnoreEscape());
    }

    [Fact]
    public void Reset_ForgetsEverything()
    {
        UixOverlays.ModalOpened();
        UixOverlays.ModalOpened();
        UixOverlays.NoteModalEscape(1000L);
        UixOverlays.EnterLayer(2, 0.4f);   // deliberately not disposed
        UixOverlays.Reset();
        Assert.Equal(0, UixOverlays.OpenModalCount);
        Assert.Equal(0, UixOverlays.RenderLayer);
        Assert.Equal(1f, UixOverlays.RenderOpacity);
        Assert.False(UixOverlays.IsPointerCovered);
        Assert.False(UixOverlays.ShouldIgnoreEscape(1100L));
    }
}
