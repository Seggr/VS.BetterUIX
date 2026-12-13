using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// Named ortho depths of the STYLE-GUIDE section 11 bands (<see cref="UixZ"/>, audit LZ-01 / LZ-02): the values, their order (a
/// larger z is in front) and the owner-relative offsets (slot tags at owner + 200, popups at owner + 250).
/// </summary>
public class UixZTests
{
    [Fact]
    public void Values()
    {
        Assert.Equal(40f, UixZ.ModalScrim);
        Assert.Equal(50f, UixZ.Base);
        Assert.Equal(59f, UixZ.Discovery);
        Assert.Equal(99f, UixZ.ErrorToast);
        Assert.Equal(200f, UixZ.SlotTagOffset);
        Assert.Equal(250f, UixZ.PopupOffset);
        Assert.Equal(300f, UixZ.ScreenTooltip);
        Assert.Equal(1000f, UixZ.TopHudTooltip);
        Assert.Equal(1000.5f, UixZ.TopHudTooltipInner);
    }

    /// <summary>The cinematic layers (FEAT-0077 / FEAT-0078): fade 90, letterbox 92, title cards 95; the fade under the death screen at 40.</summary>
    [Fact]
    public void CinematicValues()
    {
        Assert.Equal(90f, UixZ.CinematicFade);
        Assert.Equal(92f, UixZ.CinematicLetterbox);
        Assert.Equal(95f, UixZ.TitleCard);
        Assert.Equal(40f, UixZ.CinematicFadeUnderDialog);
        Assert.Equal(UixZ.ModalScrim, UixZ.CinematicFadeUnderDialog);
    }

    [Fact]
    public void Bands_AreOrdered()
    {
        Assert.True(UixZ.ModalScrim < UixZ.Base);
        Assert.True(UixZ.Base < UixZ.Discovery);
        Assert.True(UixZ.Discovery < UixZ.ErrorToast);
        Assert.True(UixZ.ErrorToast < UixZ.ScreenTooltip);
        Assert.True(UixZ.ScreenTooltip < UixZ.TopHudTooltip);
        Assert.True(UixZ.TopHudTooltip < UixZ.TopHudTooltipInner);
    }

    /// <summary>Title cards above the letterbox above the fade, all inside the HUD overlay band; the death-screen fade below its card (z 50).</summary>
    [Fact]
    public void CinematicLayers_AreOrdered()
    {
        Assert.True(UixZ.Discovery < UixZ.CinematicFade);
        Assert.True(UixZ.CinematicFade < UixZ.CinematicLetterbox);
        Assert.True(UixZ.CinematicLetterbox < UixZ.TitleCard);
        Assert.True(UixZ.TitleCard < UixZ.ErrorToast);
        Assert.True(UixZ.CinematicFadeUnderDialog < UixZ.Base);
    }

    [Theory]
    [InlineData(50f, 250f, 300f)] // default depth: vanilla's "unavailable" cross 250, popups 300
    [InlineData(0f, 200f, 250f)]
    [InlineData(120f, 320f, 370f)]
    public void OwnerRelativeOffsets(float ownerZ, float tagZ, float popupZ)
    {
        Assert.Equal(tagZ, ownerZ + UixZ.SlotTagOffset);
        Assert.Equal(popupZ, ownerZ + UixZ.PopupOffset);
    }

    [Theory]
    [InlineData(50f, 250f, 300f)]
    [InlineData(0f, 200f, 250f)]
    [InlineData(-10f, 190f, 240f)]
    [InlineData(120.5f, 320.5f, 370.5f)]
    public void TagAndPopup_AreOwnerRelative(float ownerZ, float tagZ, float popupZ)
    {
        Assert.Equal(tagZ, UixZ.Tag(ownerZ));
        Assert.Equal(popupZ, UixZ.Popup(ownerZ));
        Assert.Equal(ownerZ + UixZ.SlotTagOffset, UixZ.Tag(ownerZ));
        Assert.Equal(ownerZ + UixZ.PopupOffset, UixZ.Popup(ownerZ));
    }

    [Fact]
    public void TagAndPopup_AtBase_Are250And300()
    {
        Assert.Equal(250f, UixZ.Tag(UixZ.Base));
        Assert.Equal(300f, UixZ.Popup(UixZ.Base));
    }

    [Fact]
    public void DefaultDepth_TagsAt250_PopupsAt300()
    {
        Assert.Equal(250f, UixZ.Base + UixZ.SlotTagOffset);
        Assert.Equal(300f, UixZ.Base + UixZ.PopupOffset);
        Assert.Equal(UixZ.ScreenTooltip, UixZ.Base + UixZ.PopupOffset);
    }

    [Fact]
    public void ElementZDepth_DefaultsToBase()
    {
        ICoreClientAPI capi = FakeClientApi.Create();
        var element = new UixHotkeyInput(capi, ElementBounds.Fixed(0, 0, 200, 32), "CTRL + Q");
        Assert.Equal(UixZ.Base, element.ZDepth);
    }
}
