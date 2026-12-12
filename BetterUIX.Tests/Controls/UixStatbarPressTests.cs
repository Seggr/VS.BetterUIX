using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixStatbar"/> leaves every mouse press unhandled (a stat bar never acts on one; its value-on-hover text reads the mouse
/// position at render time), so an element added after it in the same composer still gets a press inside the bar. The paired vanilla
/// check shows that vanilla's <see cref="GuiElementStatbar"/> DOES mark the same press handled (GuiElement's default). Instances are
/// uninitialised with bounds set: vanilla's constructor passes <c>CairoFont.WhiteDetailText()</c>, whose type initializer needs native
/// libcairo-2. Mutates the global GUI scale (bounds calculation), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixStatbarPressTests : IDisposable
{
    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixStatbarPressTests()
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

    private static T Uninitialised<T>(ElementBounds bounds) where T : GuiElement
    {
        var element = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        element.Bounds = bounds;
        return element;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 4)]
    [InlineData(100, 8)]
    public void PressInside_IsNotHandled_VanillaStatbarWithTheSameBoundsIsHandled(int x, int y)
    {
        UixStatbar bar = Uninitialised<UixStatbar>(Calculated(0, 0, 100, 8));
        GuiElementStatbar vanilla = Uninitialised<GuiElementStatbar>(Calculated(0, 0, 100, 8));

        Assert.True(bar.IsPositionInside(x, y));
        var press = new MouseEvent(x, y);
        bar.OnMouseDown(capi, press);
        Assert.False(press.Handled);

        var vanillaPress = new MouseEvent(x, y);
        vanilla.OnMouseDown(capi, vanillaPress);
        Assert.True(vanillaPress.Handled);
    }

    [Fact]
    public void OnMouseDownOnElement_IsDeclaredByUixStatbar()
    {
        MethodInfo method = typeof(UixStatbar).GetMethod(nameof(GuiElement.OnMouseDownOnElement),
            new[] { typeof(ICoreClientAPI), typeof(MouseEvent) })!;

        Assert.Equal(typeof(UixStatbar), method.DeclaringType);
    }

    [Fact]
    public void Composer_StatbarFirst_TheOverlappingElementAfterItGetsThePress()
    {
        ElementBounds parent = Calculated(0, 0, 200, 200);
        var composer = (GuiComposer)Activator.CreateInstance(typeof(GuiComposer), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { capi, parent, "uix-statbar-press-test" }, null)!;
        UixStatbar bar = Uninitialised<UixStatbar>(ElementBounds.Fixed(0, 0, 100, 8));
        var target = new RecordingElement(capi, ElementBounds.Fixed(0, 0, 100, 100));
        composer.AddInteractiveElement(bar, "bar");
        composer.AddInteractiveElement(target, "target");
        parent.CalcWorldBounds();

        Assert.True(bar.IsPositionInside(50, 4));
        var press = new MouseEvent(50, 4);
        composer.OnMouseDown(press);

        Assert.Equal(1, target.Presses);
        Assert.True(press.Handled);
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
