using System;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

[Collection(GlobalStateCollection.Name)]
public sealed class UixEscapeRoutingTests : IDisposable
{
    public UixEscapeRoutingTests() => UixPopups.CloseAll();

    public void Dispose() => UixPopups.CloseAll();

    /// <summary>A popup owner without GL (same contract as UixPopupsTests' fake): closing unregisters unless stubborn.</summary>
    private sealed class FakeOwner : IUixPopupOwner
    {
        public GuiElement OwnerElement => null!;

        public bool IsPopupOpen { get; private set; }

        public bool Stubborn { get; init; }

        public int CloseCount { get; private set; }

        public bool PopupContains(int x, int y) => true;

        public void ClosePopup()
        {
            CloseCount++;
            if (Stubborn)
            {
                return;
            }
            IsPopupOpen = false;
            UixPopups.Closed(this);
        }

        public void Open()
        {
            IsPopupOpen = true;
            UixPopups.Opened(this);
        }
    }

    [Theory]
    [InlineData(true, true, UixEscapeRoute.Popup)]
    [InlineData(true, false, UixEscapeRoute.Dialogs)]
    [InlineData(false, true, UixEscapeRoute.Dialogs)]
    [InlineData(false, false, UixEscapeRoute.Dialogs)]
    public void Route(bool active, bool popupOpen, UixEscapeRoute expected)
        => Assert.Equal(expected, UixEscapeRouting.Route(active, popupOpen));

    [Fact]
    public void HandleGlobalEscape_Inactive_PopupStaysOpen()
    {
        var a = new FakeOwner();
        a.Open();
        Assert.False(UixEscapeRouting.HandleGlobalEscape(false));
        Assert.Equal(0, a.CloseCount);
        Assert.True(a.IsPopupOpen);
        Assert.True(UixPopups.AnyOpen);
    }

    [Fact]
    public void HandleGlobalEscape_ActiveNothingOpen_NotConsumed()
        => Assert.False(UixEscapeRouting.HandleGlobalEscape(true));

    [Fact]
    public void HandleGlobalEscape_ActiveOnePopup_ConsumedAndClosed_NextPressGoesToDialogs()
    {
        var a = new FakeOwner();
        a.Open();
        Assert.True(UixEscapeRouting.HandleGlobalEscape(true));
        Assert.Equal(1, a.CloseCount);
        Assert.False(a.IsPopupOpen);
        Assert.False(UixPopups.AnyOpen);
        Assert.False(UixEscapeRouting.HandleGlobalEscape(true));
    }

    [Fact]
    public void HandleGlobalEscape_TwoOpen_ClosesTopmostOnly()
    {
        var bottom = new FakeOwner { Stubborn = true };
        var top = new FakeOwner();
        bottom.Open();
        top.Open(); // asks bottom to close, which it ignores: both stay registered
        int bottomClosesBefore = bottom.CloseCount;
        Assert.True(UixEscapeRouting.HandleGlobalEscape(true));
        Assert.Equal(1, top.CloseCount);
        Assert.False(top.IsPopupOpen);
        Assert.Equal(bottomClosesBefore, bottom.CloseCount);
        Assert.True(bottom.IsPopupOpen);
        Assert.True(UixPopups.AnyOpen);
    }
}
