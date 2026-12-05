using System;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Xunit;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixAnswerButton"/> state and activation without rendering or composing (no Cairo / textures; the fake client API
/// returns null, so sounds stay off). Uses the global GUI scale, hence the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixAnswerButtonTests : IDisposable
{
    private const int Width = 618;
    private const int Height = 32;

    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly float savedScale;

    public UixAnswerButtonTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private UixAnswerButton NewButton(string keyCap = "1", string text = "What's your name?", ActionConsumable? onClick = null, bool muted = false)
    {
        ElementBounds bounds = ElementBounds.Fixed(0, 0, Width, Height);
        var button = new UixAnswerButton(capi, keyCap, text, onClick, bounds, muted) { PlaySound = false };
        bounds.ParentBounds = ElementBounds.Empty;
        bounds.CalcWorldBounds();
        return button;
    }

    private static MouseEvent Mouse(int x, EnumMouseButton button = EnumMouseButton.Left) => new(x, Height / 2, button, 0);

    [Fact]
    public void Constructor_StoresValues()
    {
        ActionConsumable handler = () => true;
        UixAnswerButton button = NewButton("3", "Bye", handler, muted: true);
        Assert.Equal("3", button.KeyCap);
        Assert.Equal("Bye", button.Text);
        Assert.Same(handler, button.OnClick);
        Assert.True(button.Muted);
        Assert.Equal(UixButtonStyles.ClassName(UixButtonVariant.Ghost), button.StyleClass);
    }

    [Fact]
    public void ButtonSize_IsSm_SoTheShapeUsesTheSmButtonRadius()
    {
        Assert.Equal(UixButtonSize.Sm, UixAnswerButton.ButtonSize);
    }

    [Fact]
    public void Constructor_Defaults()
    {
        var button = new UixAnswerButton(capi, "1", "x", null, ElementBounds.Fixed(0, 0, Width, Height));
        Assert.False(button.Muted);
        Assert.True(button.PlaySound);
        Assert.Null(button.OnClick);
        Assert.True(button.Enabled);
    }

    [Fact]
    public void Constructor_NullStrings_BecomeEmpty()
    {
        UixAnswerButton button = NewButton(null!, null!);
        Assert.Equal("", button.KeyCap);
        Assert.Equal("", button.Text);
    }

    [Fact]
    public void Setters_BeforeCompose_StoreValuesAndNormaliseNull()
    {
        UixAnswerButton button = NewButton();
        button.Text = "Tell me about this place.";
        button.KeyCap = "8";
        button.Muted = true;
        Assert.Equal("Tell me about this place.", button.Text);
        Assert.Equal("8", button.KeyCap);
        Assert.True(button.Muted);
        button.Text = null!;
        button.KeyCap = null!;
        Assert.Equal("", button.Text);
        Assert.Equal("", button.KeyCap);
    }

    [Fact]
    public void BeforeCalcBounds_FixedHeightKept()
    {
        UixAnswerButton button = NewButton();
        button.BeforeCalcBounds();
        Assert.Equal(Height, button.Bounds.fixedHeight);
    }

    [Fact]
    public void Click_InvokesOnClick()
    {
        int clicks = 0;
        UixAnswerButton button = NewButton(onClick: () => { clicks++; return true; });
        button.OnMouseDownOnElement(capi, Mouse(10));
        button.OnMouseUp(capi, Mouse(10));
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Click_ReleasedOutside_DoesNotInvoke()
    {
        int clicks = 0;
        UixAnswerButton button = NewButton(onClick: () => { clicks++; return true; });
        button.OnMouseDownOnElement(capi, Mouse(10));
        button.OnMouseUp(capi, Mouse(Width + 50));
        Assert.Equal(0, clicks);
    }

    [Fact]
    public void Click_RightButton_DoesNotInvoke()
    {
        int clicks = 0;
        UixAnswerButton button = NewButton(onClick: () => { clicks++; return true; });
        button.OnMouseDownOnElement(capi, Mouse(10, EnumMouseButton.Right));
        button.OnMouseUp(capi, Mouse(10, EnumMouseButton.Right));
        Assert.Equal(0, clicks);
    }

    [Fact]
    public void Click_Disabled_DoesNotInvoke()
    {
        int clicks = 0;
        UixAnswerButton button = NewButton(onClick: () => { clicks++; return true; });
        button.Enabled = false;
        button.OnMouseDownOnElement(capi, Mouse(10));
        button.OnMouseUp(capi, Mouse(10));
        Assert.Equal(0, clicks);
        Assert.False(button.Focusable);
    }

    [Fact]
    public void Click_NullHandler_DoesNotThrow()
    {
        UixAnswerButton button = NewButton(onClick: null);
        button.OnMouseDownOnElement(capi, Mouse(10));
        button.OnMouseUp(capi, Mouse(10));
    }

    [Fact]
    public void Focusable_WhenEnabled()
    {
        Assert.True(NewButton().Focusable);
    }
}
