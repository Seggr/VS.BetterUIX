using System;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixTooltipPresenter"/> draws through the client API (textures, render loop), so only its contract without a
/// client is tested here; the timing it uses is <see cref="UixTooltipTimer"/> (see <c>UixTooltipTimerTests</c>).
/// </summary>
public class UixTooltipPresenterTests
{
    [Fact]
    public void ZDepth_AboveDialogs()
    {
        Assert.Equal(350f, UixTooltipPresenter.ZDepth);
        Assert.True(UixTooltipPresenter.ZDepth > 50f); // dialogs are drawn around z 50
    }

    [Fact]
    public void Constructor_NullCapiThrows()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new UixTooltipPresenter(null!, "text"));
        Assert.Equal("capi", ex.ParamName);
    }

    [Fact]
    public void UsesTheSharedTooltipDelay()
    {
        Assert.Equal(0.45f, UixTooltipTimer.DefaultDelaySeconds);
        Assert.Equal(UixTooltipTimer.DefaultDelaySeconds, new UixTooltipTimer().Delay);
    }
}
