using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixPassiveElement"/> leaves every mouse press unhandled, so a decorative / watcher element added with
/// <c>AddInteractiveElement</c> never swallows the press meant for the controls after it. The paired vanilla checks show that
/// vanilla's default (<see cref="GuiElement.OnMouseDownOnElement"/>) DOES mark the same press handled (they fail if vanilla changes,
/// and the passive checks fail if the base's empty override is removed). The composer test runs a real
/// <see cref="GuiComposer.OnMouseDown"/>, which stops at the first element that handled the press.
/// Mutates the global GUI scale (bounds calculation), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixPassiveElementTests : IDisposable
{
    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixPassiveElementTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private static ElementBounds Calculated(double x, double y, double w, double h)
    {
        ElementBounds b = ElementBounds.Fixed(x, y, w, h);
        b.ParentBounds = ElementBounds.Empty;
        b.CalcWorldBounds();
        return b;
    }

    private bool PressHandled(GuiElement element, int x, int y)
    {
        var press = new MouseEvent(x, y);
        element.OnMouseDown(capi, press);
        return press.Handled;
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(10, 10)]
    [InlineData(110, 110)]
    public void PressInside_IsNotHandled_PlainElementWithTheSameBoundsIsHandled(int x, int y)
    {
        var passive = new TestPassiveElement(capi, Calculated(10, 10, 100, 100));
        var plain = new PlainElement(capi, Calculated(10, 10, 100, 100));

        Assert.True(passive.IsPositionInside(x, y));
        Assert.False(PressHandled(passive, x, y));
        Assert.True(PressHandled(plain, x, y));
    }

    [Fact]
    public void PressOnElement_DirectCall_IsNotHandled()
    {
        var passive = new TestPassiveElement(capi, Calculated(0, 0, 10, 10));
        var press = new MouseEvent(5, 5);

        passive.OnMouseDownOnElement(capi, press);

        Assert.False(press.Handled);
    }

    [Fact]
    public void ZeroSizeAtOrigin_PressAtOrigin_IsNotHandled_PlainZeroSizeElementIsHandled()
    {
        // Bounds tests include the edges: a 0 x 0 element at (0, 0) still "contains" (0, 0), so vanilla's default swallows that press.
        var passive = new TestPassiveElement(capi, Calculated(0, 0, 0, 0));
        var plain = new PlainElement(capi, Calculated(0, 0, 0, 0));

        Assert.True(plain.IsPositionInside(0, 0));
        Assert.True(PressHandled(plain, 0, 0));

        Assert.True(passive.IsPositionInside(0, 0));
        Assert.False(PressHandled(passive, 0, 0));
    }

    [Fact]
    public void OnMouseDownOnElement_IsSealed()
    {
        MethodInfo method = typeof(UixPassiveElement).GetMethod(nameof(GuiElement.OnMouseDownOnElement),
            new[] { typeof(ICoreClientAPI), typeof(MouseEvent) })!;

        Assert.Equal(typeof(UixPassiveElement), method.DeclaringType);
        Assert.True(method.IsVirtual);
        Assert.True(method.IsFinal, "UixPassiveElement.OnMouseDownOnElement must stay sealed so no passive element re-enables handling.");
        Assert.True(typeof(UixPassiveElement).IsAbstract);
    }

    [Fact]
    public void Composer_PassiveElementFirst_TheElementAfterItGetsThePress()
    {
        GuiComposer composer = NewComposer(out ElementBounds parent);
        var passive = new TestPassiveElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        var target = new RecordingElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        composer.AddInteractiveElement(passive, "passive");
        composer.AddInteractiveElement(target, "target");
        parent.CalcWorldBounds();

        var press = new MouseEvent(50, 50);
        composer.OnMouseDown(press);

        Assert.Equal(1, target.Presses);
        Assert.True(press.Handled);
    }

    [Fact]
    public void Composer_PlainElementFirst_SwallowsThePress()
    {
        // The bug the passive base fixes: vanilla's default marks the press handled and the composer stops at that element.
        GuiComposer composer = NewComposer(out ElementBounds parent);
        var plain = new PlainElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        var target = new RecordingElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        composer.AddInteractiveElement(plain, "plain");
        composer.AddInteractiveElement(target, "target");
        parent.CalcWorldBounds();

        var press = new MouseEvent(50, 50);
        composer.OnMouseDown(press);

        Assert.Equal(0, target.Presses);
        Assert.True(press.Handled);
    }

    [Fact]
    public void Composer_ZeroSizePassiveWatcherAtOrigin_TheElementAfterItGetsThePressAtOrigin()
    {
        GuiComposer composer = NewComposer(out ElementBounds parent);
        var watcher = new TestPassiveElement(capi, ElementBounds.Fixed(0, 0, 0, 0));
        var target = new RecordingElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        composer.AddInteractiveElement(watcher, "watcher");
        composer.AddInteractiveElement(target, "target");
        parent.CalcWorldBounds();

        var press = new MouseEvent(0, 0);
        composer.OnMouseDown(press);

        Assert.Equal(1, target.Presses);
    }

    /// <summary>A real composer (internal ctor) whose next-element parent is a calculated 200 x 200 box at the origin.</summary>
    private GuiComposer NewComposer(out ElementBounds parent)
    {
        parent = Calculated(0, 0, 200, 200);
        return (GuiComposer)Activator.CreateInstance(typeof(GuiComposer), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { capi, parent, "uix-passive-test" }, null)!;
    }

    private sealed class TestPassiveElement : UixPassiveElement
    {
        public TestPassiveElement(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds)
        {
        }
    }

    /// <summary>A plain element with vanilla's default input handling (no overrides).</summary>
    private sealed class PlainElement : GuiElement
    {
        public PlainElement(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds)
        {
        }
    }

    /// <summary>A control that handles the press like vanilla and counts it.</summary>
    private sealed class RecordingElement : GuiElement
    {
        public RecordingElement(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds)
        {
        }

        public int Presses { get; private set; }

        public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
        {
            Presses++;
            base.OnMouseDownOnElement(api, args);
        }
    }
}
