using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary><see cref="UixClickLatch"/>: only a left press and a left release that both land on the element are a click.</summary>
public class UixClickLatchTests
{
    [Fact]
    public void PressAndReleaseInside_IsOneClick()
    {
        var latch = new UixClickLatch();
        latch.Down(left: true, inside: true);
        Assert.True(latch.Pressed);
        Assert.True(latch.Up(left: true, inside: true));
        Assert.False(latch.Pressed);
        Assert.False(latch.Up(left: true, inside: true)); // the next release needs its own press
    }

    /// <summary>A drag of the scrollbar that ends over the close X: the X only ever saw the release.</summary>
    [Fact]
    public void ReleaseWithoutAPress_IsNoClick() => Assert.False(new UixClickLatch().Up(left: true, inside: true));

    [Fact]
    public void PressBeside_ReleaseInside_IsNoClick()
    {
        var latch = new UixClickLatch();
        latch.Down(left: true, inside: false);
        Assert.False(latch.Up(left: true, inside: true));
    }

    /// <summary>Dragging away cancels, and the press does not wait for a later release.</summary>
    [Fact]
    public void PressInside_ReleaseBeside_IsNoClick_AndIsForgotten()
    {
        var latch = new UixClickLatch();
        latch.Down(left: true, inside: true);
        Assert.False(latch.Up(left: true, inside: false));
        Assert.False(latch.Pressed);
        Assert.False(latch.Up(left: true, inside: true));
    }

    [Fact]
    public void OtherButtons_AreNoClick_AndDoNotDisturbTheLeftOne()
    {
        var latch = new UixClickLatch();
        latch.Down(left: false, inside: true);
        Assert.False(latch.Up(left: false, inside: true));
        Assert.False(latch.Up(left: true, inside: true));

        latch.Down(left: true, inside: true);
        latch.Down(left: false, inside: false);
        Assert.False(latch.Up(left: false, inside: true));
        Assert.True(latch.Up(left: true, inside: true));
    }

    /// <summary>A release that never arrived (outside the game window) is made up for by the next press.</summary>
    [Fact]
    public void NewPressBeside_ForgetsAnOldOne()
    {
        var latch = new UixClickLatch();
        latch.Down(left: true, inside: true);
        latch.Down(left: true, inside: false);
        Assert.False(latch.Up(left: true, inside: true));
    }
}
