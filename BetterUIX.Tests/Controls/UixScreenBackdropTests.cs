using System;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixScreenBackdrop"/> (the death screen's full-screen backdrop) is passive to input: it never marks a mouse press,
/// release or wheel event handled and never takes focus, so the menu composer walked after it still gets every click. The paired
/// vanilla-contract checks show that vanilla's default (<see cref="GuiElement.OnMouseDownOnElement"/>) DOES mark a press inside
/// handled, so the backdrop's empty override is what lets the press pass on (they fail if the override is removed).
/// Mutates the global GUI scale (bounds calculation), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixScreenBackdropTests : IDisposable
{
    private const double ScreenW = 1920, ScreenH = 1080;

    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixScreenBackdropTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private static T Uninitialised<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static ElementBounds Calculated(double x, double y, double w, double h)
    {
        ElementBounds b = ElementBounds.Fixed(x, y, w, h);
        b.ParentBounds = ElementBounds.Empty;
        b.CalcWorldBounds();
        return b;
    }

    private static ElementBounds FullScreen() => Calculated(0, 0, ScreenW, ScreenH);

    private UixScreenBackdrop NewBackdrop(float startOpacity = 0f)
        => new(capi, FullScreen(), Uninitialised<GuiComposer>(), startOpacity);

    [Fact]
    public void PressInside_IsNotHandled_VanillaElementWithTheSameBoundsIsHandled()
    {
        UixScreenBackdrop backdrop = NewBackdrop();

        Assert.True(backdrop.IsPositionInside(960, 540));
        var press = new MouseEvent(960, 540);
        backdrop.OnMouseDown(capi, press);
        Assert.False(press.Handled);

        // Vanilla's default (GuiElement.OnMouseDownOnElement) marks a press inside handled: the backdrop's override is what lets it
        // pass on to the menu composer walked after it. Both a plain GuiElement and a vanilla type show it.
        var plain = new PlainElement(FullScreen());
        var plainPress = new MouseEvent(960, 540);
        plain.OnMouseDown(capi, plainPress);
        Assert.True(plainPress.Handled);

        var staticText = Uninitialised<GuiElementStaticText>();
        staticText.Bounds = FullScreen();
        var staticPress = new MouseEvent(960, 540);
        staticText.OnMouseDown(capi, staticPress);
        Assert.True(staticPress.Handled);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(1919, 1079)]
    public void PressAnywhereOnTheScreen_IsNotHandled(int x, int y)
    {
        UixScreenBackdrop backdrop = NewBackdrop();

        Assert.True(backdrop.IsPositionInside(x, y));
        var press = new MouseEvent(x, y);
        backdrop.OnMouseDown(capi, press);
        Assert.False(press.Handled);
    }

    [Fact]
    public void MouseUpInside_IsNotHandled()
    {
        UixScreenBackdrop backdrop = NewBackdrop();

        var release = new MouseEvent(960, 540);
        backdrop.OnMouseUp(capi, release);
        Assert.False(release.Handled);
    }

    [Fact]
    public void MouseWheelInside_IsNotHandled()
    {
        UixScreenBackdrop backdrop = NewBackdrop();

        foreach (MouseWheelEventArgs wheel in new[]
                 {
                     new MouseWheelEventArgs { delta = 1, deltaPrecise = 1f },
                     new MouseWheelEventArgs { delta = -3, deltaPrecise = -3f },
                 })
        {
            backdrop.OnMouseWheel(capi, wheel);
            Assert.False(wheel.IsHandled);
        }
    }

    [Fact]
    public void IsNotFocusable()
    {
        Assert.False(NewBackdrop().Focusable);
        Assert.False(Uninitialised<UixScreenBackdrop>().Focusable);
    }

    [Theory]
    [InlineData(1.5f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(1f, 1f)]
    [InlineData(0.25f, 0.25f)]
    public void Opacity_ClampsTheStartOpacity(float start, float expected)
    {
        Assert.Equal(expected, NewBackdrop(start).Opacity, 6);
    }

    [Fact]
    public void NullComposer_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixScreenBackdrop(capi, FullScreen(), null!));
    }

    /// <summary>A plain element with vanilla's default input handling (no overrides).</summary>
    private sealed class PlainElement : GuiElement
    {
        public PlainElement(ElementBounds bounds) : base(null!, bounds)
        {
        }
    }
}
