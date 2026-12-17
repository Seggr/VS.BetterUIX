using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixScrollView.HandOffWheel"/> (TODO-0419): an inner element under the pointer (a clipped grid with its own scrollbar) gets
/// the wheel before the view scrolls; what it leaves unhandled falls through to the view; a hidden UixElement target is skipped. The
/// client API is faked with only the pointer position (<see cref="IInputAPI.MouseX"/> / <see cref="IInputAPI.MouseY"/>).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixScrollViewWheelHandOffTests : IDisposable
{
    private readonly float savedScale;

    public UixScrollViewWheelHandOffTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    /// <summary>An <see cref="ICoreClientAPI"/> whose Input reports a fixed pointer; everything else null / default.</summary>
    public class PointerClientApi : DispatchProxy
    {
        public int X { get; set; }
        public int Y { get; set; }

        public static ICoreClientAPI Create(int x, int y)
        {
            ICoreClientAPI capi = Create<ICoreClientAPI, PointerClientApi>();
            var self = (PointerClientApi)(object)capi;
            self.X = x;
            self.Y = y;
            return capi;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_Input")
            {
                IInputAPI input = DispatchProxy.Create<IInputAPI, PointerInput>();
                ((PointerInput)(object)input).Owner = this;
                return input;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    public class PointerInput : DispatchProxy
    {
        public PointerClientApi? Owner { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_MouseX":
                    return Owner!.X;
                case "get_MouseY":
                    return Owner!.Y;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A plain (non-Uix) element recording the wheel; handles it when <see cref="Handle"/>.</summary>
    private sealed class PlainProbe : GuiElement
    {
        public PlainProbe(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds) { }

        public int Calls { get; private set; }
        public bool Handle { get; set; } = true;

        public override void OnMouseWheel(ICoreClientAPI api, MouseWheelEventArgs args)
        {
            Calls++;
            if (Handle)
            {
                args.SetHandled(true);
            }
        }
    }

    /// <summary>A Uix element recording the wheel (so its <see cref="UixElement.Visible"/> applies).</summary>
    private sealed class UixProbe : UixElement
    {
        public UixProbe(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds, UixSelectionStyles.NavClass) { }

        public int Calls { get; private set; }

        public override void OnMouseWheel(ICoreClientAPI api, MouseWheelEventArgs args)
        {
            Calls++;
            args.SetHandled(true);
        }

        protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime) { }
    }

    private static ElementBounds Calc(double x, double y, double w, double h)
    {
        ElementBounds b = ElementBounds.Fixed(x, y, w, h);
        b.ParentBounds = ElementBounds.Empty;
        b.CalcWorldBounds();
        return b;
    }

    private static UixScrollView View(ICoreClientAPI capi)
    {
        var view = new UixScrollView(capi, ElementBounds.Fixed(0, 0, 200, 100));
        view.Bounds.ParentBounds = ElementBounds.Empty;
        view.Bounds.CalcWorldBounds();
        return view;
    }

    private static MouseWheelEventArgs Wheel() => new() { delta = -1, deltaPrecise = -1f };

    [Fact]
    public void HandOffWheel_NullArguments_Throw()
    {
        ICoreClientAPI capi = FakeClientApi.Create();
        var view = new UixScrollView(capi, ElementBounds.Fixed(0, 0, 200, 100));
        var target = new PlainProbe(capi, ElementBounds.Fixed(0, 0, 10, 10));
        Assert.Throws<ArgumentNullException>(() => view.HandOffWheel(null!, target));
        Assert.Throws<ArgumentNullException>(() => view.HandOffWheel(ElementBounds.Fixed(0, 0, 10, 10), null!));
        view.HandOffWheel(ElementBounds.Fixed(0, 0, 10, 10), target); // valid arguments do not throw
    }

    [Fact]
    public void Wheel_OverHandOffArea_GoesToTarget_AndStops()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var target = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), target);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.Equal(1, target.Calls);
        Assert.True(args.IsHandled);
    }

    [Fact]
    public void Wheel_OutsideHandOffArea_TargetNotCalled()
    {
        ICoreClientAPI capi = PointerClientApi.Create(120, 70);
        UixScrollView view = View(capi);
        var target = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), target);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.Equal(0, target.Calls);
        Assert.False(args.IsHandled); // nothing to scroll yet (no frame measured): CanScroll is false
    }

    [Fact]
    public void Wheel_PointerOutsideView_NoHandOff()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 150);
        UixScrollView view = View(capi);
        var target = new PlainProbe(capi, Calc(0, 0, 50, 300));
        view.HandOffWheel(Calc(0, 0, 50, 300), target);
        view.OnMouseWheel(capi, Wheel());
        Assert.Equal(0, target.Calls);
    }

    [Fact]
    public void Wheel_HiddenView_NoHandOff()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var target = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), target);
        view.Visible = false;
        view.OnMouseWheel(capi, Wheel());
        Assert.Equal(0, target.Calls);
    }

    [Fact]
    public void Wheel_TargetLeavesItUnhandled_NextHandOffGetsIt()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var first = new PlainProbe(capi, Calc(0, 0, 50, 50)) { Handle = false };
        var second = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), first);
        view.HandOffWheel(Calc(0, 0, 50, 50), second);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.Equal(1, first.Calls);
        Assert.Equal(1, second.Calls);
        Assert.True(args.IsHandled);
    }

    [Fact]
    public void Wheel_HandledByFirst_SecondNotCalled()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var first = new PlainProbe(capi, Calc(0, 0, 50, 50));
        var second = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), first);
        view.HandOffWheel(Calc(0, 0, 50, 50), second);
        view.OnMouseWheel(capi, Wheel());
        Assert.Equal(1, first.Calls);
        Assert.Equal(0, second.Calls);
    }

    [Fact]
    public void Wheel_HiddenUixTarget_IsSkipped_VisibleOneCalled()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var target = new UixProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), target);

        target.Visible = false;
        MouseWheelEventArgs hidden = Wheel();
        view.OnMouseWheel(capi, hidden);
        Assert.Equal(0, target.Calls);
        Assert.False(hidden.IsHandled);

        target.Visible = true;
        MouseWheelEventArgs shown = Wheel();
        view.OnMouseWheel(capi, shown);
        Assert.Equal(1, target.Calls);
        Assert.True(shown.IsHandled);
    }

    [Fact]
    public void Wheel_HiddenUixTarget_FallsThroughToNextHandOff()
    {
        ICoreClientAPI capi = PointerClientApi.Create(20, 20);
        UixScrollView view = View(capi);
        var hidden = new UixProbe(capi, Calc(0, 0, 50, 50)) { Visible = false };
        var plain = new PlainProbe(capi, Calc(0, 0, 50, 50));
        view.HandOffWheel(Calc(0, 0, 50, 50), hidden);
        view.HandOffWheel(Calc(0, 0, 50, 50), plain);
        view.OnMouseWheel(capi, Wheel());
        Assert.Equal(0, hidden.Calls);
        Assert.Equal(1, plain.Calls);
    }

    /// <summary>
    /// Source shape of OnMouseWheel: Visible, then the pointer / popup check, then the hand-off loop (skipping a hidden UixElement target
    /// before calling it), and only then the axis choice (TODO-0436: shift read through UixSafeApi.IsKeyDown, only while the horizontal
    /// axis is on; <see cref="UixScrollAxes.WheelAxis"/> replaces the old CanScroll check) and the scroll of that axis.
    /// </summary>
    [Fact]
    public void OnMouseWheel_Source_HandOffBetweenPointerCheckAndAxisChoice()
    {
        string path = Path.Combine(BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX.Controls", "Controls",
            "UixScrollView.cs");
        string src = Regex.Replace(File.ReadAllText(path), @"\s+", " ");
        int start = src.IndexOf("public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)", StringComparison.Ordinal);
        Assert.True(start >= 0, "UixScrollView.OnMouseWheel not found.");
        string body = src[start..src.IndexOf("protected override void OnHidden()", start, StringComparison.Ordinal)];

        int visible = body.IndexOf("if (!Visible) { return; }", StringComparison.Ordinal);
        int pointer = body.IndexOf("if (!IsPositionInside(mx, my) || UixPopups.IsBlocked(this, mx, my))", StringComparison.Ordinal);
        int loop = body.IndexOf("foreach ((ElementBounds area, GuiElement target) in wheelHandOffs)", StringComparison.Ordinal);
        int skipHidden = body.IndexOf("if (target is UixElement { Visible: false }) { continue; }", StringComparison.Ordinal);
        int call = body.IndexOf("target.OnMouseWheel(capi, args);", StringComparison.Ordinal);
        int shift = body.IndexOf("bool shift = HorizontalScroll && (UixSafeApi.IsKeyDown(capi.Input, (int)GlKeys.ShiftLeft) "
            + "|| UixSafeApi.IsKeyDown(capi.Input, (int)GlKeys.ShiftRight));", StringComparison.Ordinal);
        int axis = body.IndexOf("switch (UixScrollAxes.WheelAxis(shift, HorizontalScroll, lastBars))", StringComparison.Ordinal);
        int scroll = body.IndexOf("SetTarget(UixScrollLogic.Wheel(target, args.deltaPrecise, lastContent, lastViewport));", StringComparison.Ordinal);
        int scrollX = body.IndexOf("SetTargetX(UixScrollLogic.Wheel(targetX, args.deltaPrecise, lastContentWidth, lastViewportWidth));",
            StringComparison.Ordinal);
        Assert.True(visible >= 0 && pointer > visible, $"Visible check must precede the pointer check; body: {body}");
        Assert.True(loop > pointer, $"The hand-off loop must run after the pointer / popup check; body: {body}");
        Assert.True(skipHidden > loop && call > skipHidden, $"A hidden UixElement target must be skipped before it is called; body: {body}");
        Assert.True(shift > call && axis > shift, $"The shift state and the wheel axis must be resolved only after the hand-off loop; body: {body}");
        Assert.True(scroll > axis && scrollX > axis, $"Both axes must scroll through UixScrollLogic.Wheel after the axis choice; body: {body}");
        Assert.DoesNotContain("if (!Visible || !CanScroll)", body);
        Assert.DoesNotContain("if (!CanScroll) { return; }", body); // the plain wheel scrolls horizontally when only that axis overflows
        Assert.DoesNotContain("KeyboardKeyStateRaw", body); // key state only through the never-throwing safe wrapper
    }
}
