using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixInteractionStateMachineTests
{
    [Fact]
    public void Initial_IsNormal()
    {
        var sm = new UixInteractionStateMachine();
        Assert.Equal(UixInteractionState.Normal, sm.State);
        Assert.False(sm.IsHovered || sm.IsPressed || sm.IsFocused || sm.IsFocusVisible || sm.IsDisabled);
    }

    [Fact]
    public void Priority_ActiveOverHoverOverFocused()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        Assert.Equal(UixInteractionState.Focused, sm.State);

        sm.SetHovered(true);
        Assert.Equal(UixInteractionState.Hover, sm.State);

        sm.PointerDown();
        Assert.Equal(UixInteractionState.Active, sm.State);

        sm.PointerUp(releasedInside: true);
        Assert.Equal(UixInteractionState.Hover, sm.State);

        sm.SetHovered(false);
        Assert.Equal(UixInteractionState.Focused, sm.State);
    }

    [Fact]
    public void Priority_DisabledOverEverything()
    {
        var sm = new UixInteractionStateMachine();
        sm.SetHovered(true);
        sm.Focus(viaPointer: false);
        sm.PointerDown();
        sm.SetDisabled(true);

        Assert.Equal(UixInteractionState.Disabled, sm.State);
        Assert.False(sm.IsPressed);
        Assert.False(sm.IsFocused);
        Assert.False(sm.IsFocusVisible);
        Assert.True(sm.IsHovered);
    }

    [Fact]
    public void Click_ReleasedInside_Activates()
    {
        var sm = new UixInteractionStateMachine();
        Assert.True(sm.PointerDown());
        Assert.True(sm.IsPressed);
        Assert.True(sm.PointerUp(releasedInside: true));
        Assert.False(sm.IsPressed);
    }

    [Fact]
    public void Click_ReleasedOutside_DoesNotActivate()
    {
        var sm = new UixInteractionStateMachine();
        sm.PointerDown();
        Assert.False(sm.PointerUp(releasedInside: false));
        Assert.False(sm.IsPressed);
    }

    [Fact]
    public void PointerUp_WithoutPress_DoesNotActivate()
    {
        var sm = new UixInteractionStateMachine();
        Assert.False(sm.PointerUp(releasedInside: true));
    }

    [Fact]
    public void Disabled_StaysDisabled()
    {
        var sm = new UixInteractionStateMachine();
        sm.SetDisabled(true);

        Assert.False(sm.PointerDown());
        Assert.False(sm.IsPressed);
        Assert.False(sm.PointerUp(releasedInside: true));

        sm.Focus(viaPointer: false);
        Assert.False(sm.IsFocused);

        Assert.Equal(UixKeyResult.Ignored, sm.KeyDown(UixActivationKey.Enter));
        Assert.Equal(UixKeyResult.Ignored, sm.KeyDown(UixActivationKey.Space));
        Assert.Equal(UixKeyResult.Ignored, sm.KeyUp(UixActivationKey.Space));

        sm.SetHovered(true);
        Assert.Equal(UixInteractionState.Disabled, sm.State);
    }

    [Fact]
    public void DisabledWhilePressed_ReleaseDoesNotActivate()
    {
        var sm = new UixInteractionStateMachine();
        sm.PointerDown();
        sm.SetDisabled(true);
        Assert.False(sm.PointerUp(releasedInside: true));
    }

    [Fact]
    public void ReEnabled_ReturnsToDerivedState()
    {
        var sm = new UixInteractionStateMachine();
        sm.SetHovered(true);
        sm.SetDisabled(true);
        sm.SetDisabled(false);
        Assert.Equal(UixInteractionState.Hover, sm.State);
    }

    [Fact]
    public void PointerFocus_HidesFocusRing_KeyboardFocusShowsIt()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: true);
        Assert.True(sm.IsFocused);
        Assert.False(sm.IsFocusVisible);

        sm.Focus(viaPointer: false);
        Assert.True(sm.IsFocusVisible);
    }

    [Fact]
    public void KeyAfterPointerFocus_MakesFocusVisible()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: true);
        sm.KeyDown(UixActivationKey.Enter);
        Assert.True(sm.IsFocusVisible);
    }

    [Fact]
    public void Enter_ActivatesOnKeyDown()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        Assert.Equal(UixKeyResult.Activated, sm.KeyDown(UixActivationKey.Enter));
        Assert.False(sm.IsPressed);
        Assert.Equal(UixKeyResult.Ignored, sm.KeyUp(UixActivationKey.Enter));
    }

    [Fact]
    public void Space_ActivatesOnKeyUp()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);

        Assert.Equal(UixKeyResult.Consumed, sm.KeyDown(UixActivationKey.Space));
        Assert.True(sm.IsPressed);
        Assert.Equal(UixInteractionState.Active, sm.State);

        Assert.Equal(UixKeyResult.Activated, sm.KeyUp(UixActivationKey.Space));
        Assert.False(sm.IsPressed);
        Assert.Equal(UixInteractionState.Focused, sm.State);
    }

    [Fact]
    public void Keys_WithoutFocus_AreIgnored()
    {
        var sm = new UixInteractionStateMachine();
        Assert.Equal(UixKeyResult.Ignored, sm.KeyDown(UixActivationKey.Enter));
        Assert.Equal(UixKeyResult.Ignored, sm.KeyDown(UixActivationKey.Space));
        Assert.False(sm.IsPressed);
    }

    [Fact]
    public void OtherKey_IsIgnored()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        Assert.Equal(UixKeyResult.Ignored, sm.KeyDown(UixActivationKey.Other));
        Assert.Equal(UixKeyResult.Ignored, sm.KeyUp(UixActivationKey.Other));
    }

    [Fact]
    public void Blur_CancelsHeldSpace()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        sm.KeyDown(UixActivationKey.Space);

        sm.Blur();
        Assert.False(sm.IsPressed);
        Assert.False(sm.IsFocused);
        Assert.Equal(UixInteractionState.Normal, sm.State);
        Assert.NotEqual(UixKeyResult.Activated, sm.KeyUp(UixActivationKey.Space));
    }

    [Fact]
    public void Disable_CancelsHeldSpace()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        sm.KeyDown(UixActivationKey.Space);
        sm.SetDisabled(true);
        Assert.False(sm.IsPressed);
        Assert.NotEqual(UixKeyResult.Activated, sm.KeyUp(UixActivationKey.Space));
    }

    [Fact]
    public void PointerUp_WhileSpaceHeld_DoesNotActivateOrRelease()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: false);
        sm.KeyDown(UixActivationKey.Space);

        Assert.False(sm.PointerUp(releasedInside: true));
        Assert.True(sm.IsPressed);
        Assert.Equal(UixKeyResult.Activated, sm.KeyUp(UixActivationKey.Space));
    }

    [Fact]
    public void Blur_WhilePointerPressed_KeepsPointerPress()
    {
        var sm = new UixInteractionStateMachine();
        sm.Focus(viaPointer: true);
        sm.PointerDown();
        sm.Blur();
        Assert.True(sm.IsPressed);
        Assert.True(sm.PointerUp(releasedInside: true));
    }
}
