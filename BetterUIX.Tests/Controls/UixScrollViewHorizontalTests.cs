using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixScrollView"/>'s opt-in horizontal axis (TODO-0436): off, the content's <c>fixedX</c> is never written and the wheel only
/// scrolls vertically; on, shift + wheel scrolls horizontally, the plain wheel too while only the horizontal axis overflows; a press on the
/// corner between two bars is taken by neither; <see cref="UixScrollView.IsOverScrollbar"/>. The per-frame measure needs a GL runtime, so
/// the measured state (<c>lastBars</c> and the extents) is injected as the render loop would set it (<see cref="UixScrollAxes.Bars"/>).
/// The client API is faked with the pointer and the raw key state only.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixScrollViewHorizontalTests : IDisposable
{
    private const int W = 200, H = 100;

    private readonly float savedScale;

    public UixScrollViewHorizontalTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
        UixPopups.CloseAll();
    }

    public void Dispose()
    {
        RuntimeEnv.GUIScale = savedScale;
        UixPopups.CloseAll();
    }

    /// <summary>An <see cref="ICoreClientAPI"/> whose Input reports a pointer and a raw key state; everything else null / default.</summary>
    public class KeyClientApi : DispatchProxy
    {
        public int X { get; set; }
        public int Y { get; set; }
        public bool[] Keys { get; } = new bool[512];

        public static ICoreClientAPI Create(int x, int y, params GlKeys[] held)
        {
            ICoreClientAPI capi = Create<ICoreClientAPI, KeyClientApi>();
            var self = (KeyClientApi)(object)capi;
            self.X = x;
            self.Y = y;
            foreach (GlKeys key in held)
            {
                self.Keys[(int)key] = true;
            }
            return capi;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_Input")
            {
                IInputAPI input = DispatchProxy.Create<IInputAPI, KeyInput>();
                ((KeyInput)(object)input).Owner = this;
                return input;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    public class KeyInput : DispatchProxy
    {
        public KeyClientApi? Owner { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_MouseX":
                    return Owner!.X;
                case "get_MouseY":
                    return Owner!.Y;
                case "get_KeyboardKeyStateRaw":
                    return Owner!.Keys;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    private static UixScrollView View(ICoreClientAPI capi, bool horizontal)
    {
        var view = new UixScrollView(capi, ElementBounds.Fixed(0, 0, W, H)) { HorizontalScroll = horizontal };
        view.Bounds.ParentBounds = ElementBounds.Empty;
        view.Bounds.CalcWorldBounds();
        view.ContentBounds.ParentBounds = view.Bounds;
        view.ContentBounds.CalcWorldBounds();
        return view;
    }

    private static FieldInfo Field(string name)
    {
        FieldInfo? field = typeof(UixScrollView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.True(field is not null, $"UixScrollView.{name} not found (the measured state the render loop sets).");
        return field!;
    }

    /// <summary>What RenderElement measures for content of <paramref name="cw"/> x <paramref name="ch"/> in the 200 x 100 viewport.</summary>
    private static UixScrollBars Measured(UixScrollView view, float cw, float ch)
    {
        UixScrollBars bars = UixScrollAxes.Bars(view.HorizontalScroll ? cw : 0f, ch, W, H, view.HorizontalScroll, view.VerticalBarSpace,
            view.HorizontalBarSpace);
        Field("lastViewport").SetValue(view, (float)H);
        Field("lastViewportWidth").SetValue(view, (float)W);
        Field("lastBars").SetValue(view, bars);
        Field("lastContent").SetValue(view, bars.ExtentHeight);
        Field("lastContentWidth").SetValue(view, bars.ExtentWidth);
        return bars;
    }

    private static void Apply(UixScrollView view, float y, float x)
    {
        MethodInfo? apply = typeof(UixScrollView).GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic, new[] { typeof(float), typeof(float) });
        Assert.NotNull(apply);
        apply!.Invoke(view, new object[] { y, x });
    }

    private static MouseWheelEventArgs Wheel() => new() { delta = -1, deltaPrecise = -1f };

    private static MouseEvent Press(int x, int y) => new(x, y, EnumMouseButton.Left, 0);

    // ---------- Defaults ----------

    [Fact]
    public void Defaults_HorizontalOff_BarSpacesGutter()
    {
        var view = new UixScrollView(FakeClientApi.Create(), ElementBounds.Fixed(0, 0, W, H));
        Assert.False(view.HorizontalScroll);
        Assert.Equal(0d, view.ContentWidth);
        Assert.Equal(UixScrollView.Gutter, view.VerticalBarSpace);
        Assert.Equal(UixScrollView.Gutter, view.HorizontalBarSpace);
        Assert.Equal(0f, view.HorizontalScrollOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
        Assert.False(view.CanScrollHorizontally);
        view.ContentWidth = -5;
        Assert.Equal(0d, view.ContentWidth);
        view.ContentWidth = 640;
        Assert.Equal(640d, view.ContentWidth);
    }

    // ---------- Horizontal off never touches fixedX ----------

    [Fact]
    public void HorizontalOff_Apply_NeverWritesContentFixedX()
    {
        ICoreClientAPI capi = FakeClientApi.Create();
        UixScrollView view = View(capi, horizontal: false);
        view.ComposeElements(null!, null!);
        view.ContentBounds.fixedX = 5;

        Apply(view, 10f, 30f);
        Assert.Equal(5d, view.ContentBounds.fixedX);
        Assert.Equal(-10d, view.ContentBounds.fixedY);

        view.ScrollHorizontallyTo(50f, animate: false);
        Assert.Equal(0f, view.HorizontalTargetOffset);
        Assert.Equal(0f, view.HorizontalScrollOffset);
        Apply(view, 20f, 40f);
        Assert.Equal(5d, view.ContentBounds.fixedX);
        Assert.Equal(-20d, view.ContentBounds.fixedY);

        view.ComposeElements(null!, null!); // a recompose resets the applied offsets: still no fixedX write
        Apply(view, 20f, 70f);
        Assert.Equal(5d, view.ContentBounds.fixedX);
    }

    [Fact]
    public void HorizontalOn_Apply_WritesContentFixedX()
    {
        UixScrollView view = View(FakeClientApi.Create(), horizontal: true);
        view.ComposeElements(null!, null!);
        Apply(view, 0f, 30f);
        Assert.Equal(-30d, view.ContentBounds.fixedX);
    }

    [Fact]
    public void HorizontalOff_ShiftWheel_ScrollsVertically()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50, GlKeys.ShiftLeft);
        UixScrollView view = View(capi, horizontal: false);
        UixScrollBars bars = Measured(view, 500f, 300f);
        Assert.False(bars.Horizontal);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.True(args.IsHandled);
        Assert.Equal(UixScrollLogic.WheelStep, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
    }

    // ---------- Wheel with the horizontal axis on ----------

    [Theory]
    [InlineData(GlKeys.ShiftLeft)]
    [InlineData(GlKeys.ShiftRight)]
    public void ShiftWheel_BothOverflow_ScrollsHorizontally(GlKeys shift)
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50, shift);
        UixScrollView view = View(capi, horizontal: true);
        Assert.Equal(new UixScrollBars(true, true, 512f, 312f), Measured(view, 500f, 300f));
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.True(args.IsHandled);
        Assert.Equal(UixScrollLogic.WheelStep, view.HorizontalTargetOffset);
        Assert.Equal(0f, view.TargetOffset);
    }

    [Fact]
    public void PlainWheel_BothOverflow_ScrollsVertically()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 300f);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.True(args.IsHandled);
        Assert.Equal(UixScrollLogic.WheelStep, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
    }

    [Fact]
    public void PlainWheel_OnlyHorizontalOverflows_ScrollsHorizontally()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50);
        UixScrollView view = View(capi, horizontal: true);
        Assert.Equal(new UixScrollBars(false, true, 500f, 62f), Measured(view, 500f, 50f));
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.True(args.IsHandled);
        Assert.Equal(UixScrollLogic.WheelStep, view.HorizontalTargetOffset);
        Assert.Equal(0f, view.TargetOffset);
    }

    [Fact]
    public void ShiftWheel_OnlyVerticalOverflows_ScrollsVertically()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50, GlKeys.ShiftLeft);
        UixScrollView view = View(capi, horizontal: true);
        Assert.Equal(new UixScrollBars(true, false, 162f, 300f), Measured(view, 150f, 300f));
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.True(args.IsHandled);
        Assert.Equal(UixScrollLogic.WheelStep, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
    }

    [Fact]
    public void Wheel_NothingOverflows_NotHandled()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50, GlKeys.ShiftLeft);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 150f, 80f);
        MouseWheelEventArgs args = Wheel();
        view.OnMouseWheel(capi, args);
        Assert.False(args.IsHandled);
        Assert.Equal(0f, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
    }

    [Fact]
    public void ShiftWheel_ClampsToTheHorizontalExtent()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50, GlKeys.ShiftLeft);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 230f, 300f); // extent 242: at most 42
        view.OnMouseWheel(capi, Wheel());
        Assert.Equal(42f, view.HorizontalTargetOffset);
    }

    // ---------- Presses on the bars ----------

    [Fact]
    public void CornerPress_BothBars_HandledButTakenByNeitherBar()
    {
        ICoreClientAPI capi = KeyClientApi.Create(195, 95);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 300f);
        MouseEvent press = Press(195, 95);
        view.OnMouseDown(capi, press);
        Assert.True(press.Handled);
        Assert.Equal(0f, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);

        // No drag started: moving does not scroll and the release is not ours.
        view.OnMouseMove(capi, new MouseEvent(100, 20));
        Assert.Equal(0f, view.TargetOffset);
        Assert.Equal(0f, view.HorizontalTargetOffset);
        MouseEvent up = Press(100, 20);
        view.OnMouseUp(capi, up);
        Assert.False(up.Handled);
    }

    [Fact]
    public void HorizontalTrackPress_PastTheThumb_PagesRight()
    {
        ICoreClientAPI capi = KeyClientApi.Create(150, 95);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 300f);
        MouseEvent press = Press(150, 95);
        view.OnMouseDown(capi, press);
        Assert.True(press.Handled);
        Assert.Equal(UixScrollLogic.Page(0f, 1, 512f, W), view.HorizontalTargetOffset);
        Assert.Equal(0f, view.TargetOffset);
    }

    [Fact]
    public void HorizontalThumbDrag_ScrollsHorizontally_WritesFixedX()
    {
        ICoreClientAPI capi = KeyClientApi.Create(5, 95);
        UixScrollView view = View(capi, horizontal: true);
        view.ComposeElements(null!, null!);
        Measured(view, 500f, 300f);
        MouseEvent press = Press(5, 95); // on the thumb (at the track's start)
        view.OnMouseDown(capi, press);
        Assert.True(press.Handled);
        Assert.Equal(0f, view.HorizontalTargetOffset);
        view.OnMouseMove(capi, new MouseEvent(45, 95));
        Assert.True(view.HorizontalTargetOffset > 0f);
        Assert.Equal(0f, view.TargetOffset);
        Assert.Equal(-Math.Round(view.HorizontalTargetOffset), view.ContentBounds.fixedX);
        MouseEvent up = Press(45, 95);
        view.OnMouseUp(capi, up);
        Assert.True(up.Handled);
    }

    /// <summary>
    /// Only the horizontal bar shows: its track runs to the right edge (no corner), so a press at the bottom-right is on that bar's track
    /// and pages it, like anywhere else past the thumb.
    /// </summary>
    [Fact]
    public void BottomRightPress_OnlyHorizontalBar_PagesTheHorizontalBar()
    {
        ICoreClientAPI capi = KeyClientApi.Create(195, 95);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 50f);
        MouseEvent press = Press(195, 95);
        view.OnMouseDown(capi, press);
        Assert.True(press.Handled);
        Assert.Equal(UixScrollLogic.Page(0f, 1, 500f, W), view.HorizontalTargetOffset);
    }

    [Fact]
    public void ContentPress_NotHandled()
    {
        ICoreClientAPI capi = KeyClientApi.Create(50, 50);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 300f);
        MouseEvent press = Press(50, 50);
        view.OnMouseDown(capi, press);
        Assert.False(press.Handled);
    }

    [Fact]
    public void RightStripPress_NoVerticalBar_NotHandled()
    {
        ICoreClientAPI capi = KeyClientApi.Create(195, 50);
        UixScrollView view = View(capi, horizontal: true);
        Measured(view, 500f, 50f);
        MouseEvent press = Press(195, 50);
        view.OnMouseDown(capi, press);
        Assert.False(press.Handled);
    }

    // ---------- IsOverScrollbar ----------

    [Theory]
    [InlineData(195, 50, true)]  // vertical bar
    [InlineData(50, 95, true)]   // horizontal bar
    [InlineData(195, 95, true)]  // corner
    [InlineData(50, 50, false)]  // content
    [InlineData(250, 50, false)] // outside
    public void IsOverScrollbar_BothBars(int x, int y, bool expected)
    {
        UixScrollView view = View(FakeClientApi.Create(), horizontal: true);
        Measured(view, 500f, 300f);
        Assert.Equal(expected, view.IsOverScrollbar(x, y));
    }

    [Theory]
    [InlineData(195, 50, false)] // right strip, no vertical bar shown
    [InlineData(50, 95, true)]
    public void IsOverScrollbar_HorizontalBarOnly(int x, int y, bool expected)
    {
        UixScrollView view = View(FakeClientApi.Create(), horizontal: true);
        Measured(view, 500f, 50f);
        Assert.Equal(expected, view.IsOverScrollbar(x, y));
    }

    [Theory]
    [InlineData(195, 50, true)]
    [InlineData(50, 95, false)] // horizontal off: no bottom strip
    [InlineData(195, 95, true)]
    public void IsOverScrollbar_HorizontalOff_VerticalBar(int x, int y, bool expected)
    {
        UixScrollView view = View(FakeClientApi.Create(), horizontal: false);
        Measured(view, 500f, 300f);
        Assert.Equal(expected, view.IsOverScrollbar(x, y));
    }

    [Fact]
    public void IsOverScrollbar_NoBarsOrHidden_False()
    {
        UixScrollView view = View(FakeClientApi.Create(), horizontal: true);
        Measured(view, 50f, 50f);
        Assert.False(view.IsOverScrollbar(195, 50));
        Assert.False(view.IsOverScrollbar(50, 95));
        Measured(view, 500f, 300f);
        view.Visible = false;
        Assert.False(view.IsOverScrollbar(195, 50));
        Assert.False(view.IsOverScrollbar(195, 95));
    }
}
