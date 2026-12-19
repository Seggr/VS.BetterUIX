using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixContextMenuArea.Overlay"/> (chat copy's invisible menu layer over the chat history): never focusable, no link cursor, and a
/// right-click that <see cref="UixContextMenuArea.BeforeOpen"/> declines leaves the press unhandled for the content underneath (a normal
/// area still claims it). Construction and the declined-open path only, no compose or rendering (opening needs a composed panel).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixContextMenuAreaOverlayTests
{
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    private UixContextMenuArea Make(bool overlay, bool enabled = true)
        => new(capi, "hint", new[] { UixMenuItem.Action("Copy message"), UixMenuItem.Action("Copy all") }, null,
            ElementBounds.Fixed(0, 0, 200, 100), enabled)
        {
            Overlay = overlay,
        };

    [Fact]
    public void Overlay_DefaultFalse()
        => Assert.False(new UixContextMenuArea(capi, "hint", new[] { UixMenuItem.Action("a") }, null, ElementBounds.Fixed(0, 0, 10, 10)).Overlay);

    [Fact]
    public void Overlay_NotFocusable()
    {
        UixContextMenuArea area = Make(overlay: true);
        Assert.True(area.Overlay);
        Assert.True(area.Enabled);
        Assert.False(area.Focusable);
    }

    [Fact]
    public void NotOverlay_Enabled_Focusable_Disabled_NotFocusable()
    {
        Assert.True(Make(overlay: false).Focusable);
        Assert.False(Make(overlay: false, enabled: false).Focusable);
        Assert.False(Make(overlay: true, enabled: false).Focusable);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NoLinkCursor(bool overlay)
        => Assert.Null(Make(overlay).MouseOverCursor);

    [Fact]
    public void Overlay_RightClickDeclinedByBeforeOpen_NotHandled_NotOpen_HookSawThePoint()
    {
        var seen = new List<(int X, int Y)>();
        UixContextMenuArea area = Make(overlay: true);
        area.BeforeOpen = (x, y) =>
        {
            seen.Add((x, y));
            return false;
        };
        var press = new MouseEvent(40, 30, EnumMouseButton.Right, 0);

        area.OnMouseDownOnElement(capi, press);

        Assert.False(press.Handled);
        Assert.False(area.IsPopupOpen);
        Assert.Equal(new[] { (40, 30) }, seen);
    }

    [Fact]
    public void NotOverlay_RightClickDeclinedByBeforeOpen_StillHandled_NotOpen()
    {
        UixContextMenuArea area = Make(overlay: false);
        area.BeforeOpen = (_, _) => false;
        var press = new MouseEvent(40, 30, EnumMouseButton.Right, 0);

        area.OnMouseDownOnElement(capi, press);

        Assert.True(press.Handled);
        Assert.False(area.IsPopupOpen);
    }

    [Fact]
    public void OpenAt_DeclinedByBeforeOpen_StaysClosed()
    {
        int calls = 0;
        UixContextMenuArea area = Make(overlay: true);
        area.BeforeOpen = (_, _) =>
        {
            calls++;
            return false;
        };

        area.OpenAt(5, 6);

        Assert.False(area.IsPopupOpen);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SetItems_Null_Throws()
        => Assert.Throws<System.ArgumentNullException>(() => Make(overlay: true).SetItems(null!));
}
