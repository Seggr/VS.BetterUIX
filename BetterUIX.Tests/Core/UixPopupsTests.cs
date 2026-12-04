using System;
using System.Runtime.CompilerServices;
using System.Threading;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

[Collection(GlobalStateCollection.Name)]
public sealed class UixPopupsTests : IDisposable
{
    public UixPopupsTests() => UixPopups.CloseAll();

    public void Dispose() => UixPopups.CloseAll();

    /// <summary>A popup owner without GL: closing unregisters like the real controls do, unless stubborn.</summary>
    private sealed class FakeOwner : IUixPopupOwner
    {
        public GuiElement OwnerElement { get; init; } = null!;

        public bool IsPopupOpen { get; set; }

        public bool Contains { get; set; } = true;

        public bool Stubborn { get; init; }

        public int CloseCount { get; private set; }

        public bool PopupContains(int x, int y) => Contains;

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

    // A GuiElement instance without running its constructor (no ICoreClientAPI needed).
    private static GuiElement NewElement() => (GuiElement)RuntimeHelpers.GetUninitializedObject(typeof(UixPopupLayer));

    [Fact]
    public void OpenedAndClosed_TrackAnyOpen()
    {
        Assert.False(UixPopups.AnyOpen);
        var a = new FakeOwner();
        a.Open();
        Assert.True(UixPopups.AnyOpen);
        a.ClosePopup();
        Assert.False(UixPopups.AnyOpen);
    }

    [Fact]
    public void Opening_ClosesOtherPopups()
    {
        var a = new FakeOwner();
        var b = new FakeOwner();
        a.Open();
        b.Open();
        Assert.Equal(1, a.CloseCount);
        Assert.False(a.IsPopupOpen);
        Assert.Equal(0, b.CloseCount);
        Assert.True(UixPopups.AnyOpen);
    }

    [Fact]
    public void Reopening_SameOwnerDoesNotCloseItself()
    {
        var a = new FakeOwner();
        a.Open();
        a.Open();
        Assert.Equal(0, a.CloseCount);
        Assert.True(UixPopups.AnyOpen);
    }

    [Fact]
    public void HandleEscape_NothingOpen_ReturnsFalse()
    {
        Assert.False(UixPopups.HandleEscape());
    }

    [Fact]
    public void HandleEscape_ClosesPopupAndReturnsTrue()
    {
        var a = new FakeOwner();
        a.Open();
        Assert.True(UixPopups.HandleEscape());
        Assert.Equal(1, a.CloseCount);
        Assert.False(UixPopups.AnyOpen);
        Assert.False(UixPopups.HandleEscape());
    }

    [Fact]
    public void HandleEscape_ClosesTopmostOnly()
    {
        var bottom = new FakeOwner { Stubborn = true };
        var top = new FakeOwner();
        bottom.Open();
        top.Open(); // asks bottom to close, which it ignores: both stay registered
        int bottomClosesBefore = bottom.CloseCount;
        Assert.True(UixPopups.HandleEscape());
        Assert.Equal(1, top.CloseCount);
        Assert.Equal(bottomClosesBefore, bottom.CloseCount);
    }

    [Fact]
    public void OwnerReportingClosed_IsPrunedWithoutClosePopup()
    {
        var a = new FakeOwner();
        a.Open();
        a.IsPopupOpen = false;
        Assert.False(UixPopups.AnyOpen);
        Assert.Equal(0, a.CloseCount);
    }

    [Fact]
    public void StalePopup_ExpiresAfterNotBeingDrawnAndIsClosed()
    {
        Assert.Equal(300L, UixPopups.StaleAfterMs);
        var a = new FakeOwner { Stubborn = true };
        a.Open();
        Thread.Sleep((int)UixPopups.StaleAfterMs + 150);
        Assert.False(UixPopups.AnyOpen);
        Assert.Equal(1, a.CloseCount);
        Assert.False(UixPopups.HandleEscape());
    }

    [Fact]
    public void Touch_KeepsPopupAlive()
    {
        var a = new FakeOwner();
        a.Open();
        Thread.Sleep(150);
        UixPopups.Touch(a);
        Thread.Sleep(150);
        UixPopups.Touch(a);
        Thread.Sleep(100);
        Assert.True(UixPopups.AnyOpen);
        Assert.Equal(0, a.CloseCount);
    }

    [Fact]
    public void CloseAll_ClosesEveryPopup()
    {
        var a = new FakeOwner { Stubborn = true };
        var b = new FakeOwner { Stubborn = true };
        a.Open();
        b.Open();
        int aBefore = a.CloseCount;
        UixPopups.CloseAll();
        Assert.Equal(aBefore + 1, a.CloseCount);
        Assert.Equal(1, b.CloseCount);
        Assert.False(UixPopups.AnyOpen);
    }

    [Fact]
    public void IsBlocked_OtherElementsPopupCoversPoint()
    {
        GuiElement owner = NewElement();
        GuiElement other = NewElement();
        var a = new FakeOwner { OwnerElement = owner };
        Assert.False(UixPopups.IsBlocked(other, 1, 1)); // nothing open
        a.Open();
        Assert.True(UixPopups.IsBlocked(other, 1, 1));
        Assert.False(UixPopups.IsBlocked(owner, 1, 1)); // own popup never blocks its owner
        a.Contains = false;
        Assert.False(UixPopups.IsBlocked(other, 1, 1));
        a.Contains = true;
        a.ClosePopup();
        Assert.False(UixPopups.IsBlocked(other, 1, 1));
    }

    [Fact]
    public void Opened_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixPopups.Opened(null!));
    }

    [Fact]
    public void ClosedAndTouch_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixPopups.Closed(null!));
        Assert.Throws<ArgumentNullException>(() => UixPopups.Touch(null!));
    }
}
