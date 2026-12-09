using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>Caret blink clock (public since the global text input restyle, TODO-0208). Draw needs a live runtime and is not tested.</summary>
public class UixCaretTests
{
    [Fact]
    public void Advance_StartsVisible()
    {
        Assert.True(new UixCaret().Advance(0f));
    }

    [Fact]
    public void Advance_BlinksWithHalfPeriod()
    {
        var caret = new UixCaret();
        Assert.True(caret.Advance(0.1f));   // 0.10
        Assert.True(caret.Advance(0.4f));   // 0.50
        Assert.False(caret.Advance(0.1f));  // 0.60: hidden half
        Assert.False(caret.Advance(0.4f));  // 1.00
        Assert.True(caret.Advance(0.1f));   // 1.10 wraps to 0.04
    }

    [Fact]
    public void Advance_IgnoresNonPositiveAndNaN()
    {
        var caret = new UixCaret();
        Assert.False(caret.Advance(0.6f));
        Assert.False(caret.Advance(-5f));
        Assert.False(caret.Advance(float.NaN));
        Assert.False(caret.Advance(0f));
    }

    [Fact]
    public void Restart_MakesVisibleAgain()
    {
        var caret = new UixCaret();
        Assert.False(caret.Advance(0.6f));
        caret.Restart();
        Assert.True(caret.Advance(0f));
    }

    [Fact]
    public void Advance_LargeDeltaWraps()
    {
        var caret = new UixCaret();
        // 10.7 s = 10 full periods of 1.06 s + 0.1 s -> visible half.
        Assert.True(caret.Advance(10.6f + 0.1f));
    }

    [Theory]
    [InlineData(20.0, 2f, 16f)]
    [InlineData(10.0, 1f, 8f)]
    [InlineData(0.0, 0f, 0f)]
    public void Shorten_EightyPercentCentred(double lineHeight, float offset, float height)
    {
        (float o, float h) = UixCaret.Shorten(lineHeight);
        Assert.Equal(offset, o, 4);
        Assert.Equal(height, h, 4);
        Assert.Equal((float)lineHeight, o * 2f + h, 4);
    }
}
