using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Wave 5 review: <c>UixElement.HitFollowsOffset</c>. Buttons keep the PX-10 hit area (rest rect plus the rect shifted by the current
/// <see cref="UixVisual.OffsetY"/>); toggles (checkbox / radio / switch) and chips hit-test on the rest rect only, so the 1 px strip
/// below a pressed one does not hit. The pressed visual is injected into the element's animated visual (pressing needs a render
/// loop with a GL runtime). Also <see cref="IUixFocusRingOwner"/> on real elements. Mutates the global GUI scale, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHitFollowsOffsetTests : IDisposable
{
    private const double X = 100, Y = 100, W = 60, H = 24;

    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly float savedScale;

    public UixHitFollowsOffsetTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
        UixStyleRegistry.ResetToBuiltIns();
    }

    public void Dispose()
    {
        RuntimeEnv.GUIScale = savedScale;
        UixStyleRegistry.ResetToBuiltIns();
    }

    private static ElementBounds Bounds()
    {
        ElementBounds bounds = ElementBounds.Fixed(X, Y, W, H);
        bounds.ParentBounds = ElementBounds.Empty;
        return bounds;
    }

    private static T Placed<T>(T element) where T : UixElement
    {
        element.Bounds.CalcWorldBounds();
        return element;
    }

    /// <summary>Sets the element's current animated visual (what the render loop would hold mid-press).</summary>
    private static void SetVisual(UixElement element, UixVisual visual)
    {
        FieldInfo? field = typeof(UixElement).GetField("visual", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        Assert.Equal(typeof(AnimatedValue<UixVisual>), field!.FieldType);
        field.SetValue(element, new AnimatedValue<UixVisual>(visual, UixVisual.Lerp));
    }

    private static bool HitFollowsOffset(UixElement element)
    {
        PropertyInfo? prop = typeof(UixElement).GetProperty("HitFollowsOffset", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(prop);
        return (bool)prop!.GetValue(element)!;
    }

    private static readonly UixVisual Pressed = new UixVisual { OffsetY = UixItemStates.PressOffsetY };

    private UixElement Create(string kind) => kind switch
    {
        "button" => new UixButton(capi, "OK", null, Bounds()),
        "checkbox" => new UixCheckbox(capi, "Check", false, null, Bounds()),
        "radio" => new UixRadio(capi, "Radio", false, Bounds()),
        "switch" => new UixSwitch(capi, "Switch", false, null, Bounds()),
        "chip" => new UixChip(capi, "Chip", Bounds()),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    [Theory]
    [InlineData("button", true)]
    [InlineData("checkbox", false)]
    [InlineData("radio", false)]
    [InlineData("switch", false)]
    [InlineData("chip", false)]
    public void HitFollowsOffset_PerControl(string kind, bool expected)
    {
        Assert.Equal(expected, HitFollowsOffset(Create(kind)));
    }

    /// <summary>
    /// GUI scale 2: the press shift is 2 device px (<see cref="UixVisual.OffsetPx"/>). At scale 1 the 1 px shifted rect adds no
    /// whole-pixel row, because vanilla's <c>GuiElement.IsPositionInside</c> already includes the bottom edge row (absY + height).
    /// </summary>
    [Theory]
    [InlineData("button", true)]
    [InlineData("checkbox", false)]
    [InlineData("radio", false)]
    [InlineData("switch", false)]
    [InlineData("chip", false)]
    public void Pressed_StripBelowRestRect_HitsOnlyWhenHitFollowsOffset(string kind, bool stripHits)
    {
        RuntimeEnv.GUIScale = 2f;
        UixElement e = Placed(Create(kind));
        int x = (int)(e.Bounds.absX + e.Bounds.OuterWidth / 2);
        int top = (int)e.Bounds.absY;
        int bottom = (int)(e.Bounds.absY + e.Bounds.OuterHeight);

        Assert.True(e.IsPositionInside(x, bottom)); // vanilla's inclusive bottom edge
        Assert.False(e.IsPositionInside(x, bottom + 1)); // at rest (no visual yet): rest rect only
        SetVisual(e, Pressed);

        Assert.Equal(stripHits, e.IsPositionInside(x, bottom + 1)); // inside the rect shifted 2 device px down
        Assert.False(e.IsPositionInside(x, bottom + 2)); // never beyond the shift
        Assert.True(e.IsPositionInside(x, top)); // the rest rect keeps hitting (union, no flicker)
        Assert.True(e.IsPositionInside(x, bottom - 1));
    }

    [Theory]
    [InlineData("button")]
    [InlineData("checkbox")]
    [InlineData("chip")]
    public void Pressed_Scale1_OnePixelShift_AddsNoRowBeyondInclusiveEdge(string kind)
    {
        UixElement e = Placed(Create(kind));
        SetVisual(e, Pressed);
        int x = (int)(X + W / 2);
        Assert.True(e.IsPositionInside(x, (int)(Y + H)));
        Assert.False(e.IsPositionInside(x, (int)(Y + H) + 1));
    }

    // ---------- IUixFocusRingOwner ----------

    /// <summary>
    /// Makes an uninitialised <see cref="UixRuntime"/> <see cref="UixRuntime.Current"/> until disposed (the real
    /// <see cref="UixRuntime.Start"/> compiles a GL shader). Only presence is observed by the focus-ring owners; the stand-in is never
    /// drawn with and never disposed. Safe here: the collection never runs in parallel with anything.
    /// </summary>
    private sealed class FakeRuntimeScope : IDisposable
    {
        private static readonly MethodInfo Setter =
            typeof(UixRuntime).GetProperty(nameof(UixRuntime.Current))!.GetSetMethod(nonPublic: true)!;

        public FakeRuntimeScope()
        {
            Assert.Null(UixRuntime.Current);
            Setter.Invoke(null, new object?[] { RuntimeHelpers.GetUninitializedObject(typeof(UixRuntime)) });
        }

        public void Dispose() => Setter.Invoke(null, new object?[] { null });
    }

    [Theory]
    [InlineData("button")]
    [InlineData("checkbox")]
    [InlineData("chip")]
    public void UixElement_DrawsOwnFocusRing_FalseWithoutRuntime(string kind)
    {
        Assert.Null(UixRuntime.Current);
        UixElement e = Create(kind);
        Assert.IsAssignableFrom<IUixFocusRingOwner>(e);
        Assert.False(((IUixFocusRingOwner)e).DrawsOwnFocusRing); // nothing drawn: vanilla's overlay stays
    }

    [Theory]
    [InlineData("button")]
    [InlineData("checkbox")]
    [InlineData("chip")]
    public void UixElement_DrawsOwnFocusRing_TrueWithRuntimeWhileVisible(string kind)
    {
        UixElement e = Create(kind);
        using (new FakeRuntimeScope())
        {
            Assert.True(e.Visible);
            Assert.True(e.DrawsOwnFocusRing);
            e.Visible = false;
            Assert.False(e.DrawsOwnFocusRing);
            e.Visible = true;
            Assert.True(e.DrawsOwnFocusRing);
        }
        Assert.False(e.DrawsOwnFocusRing);
    }

    [Fact]
    public void DropDownAndNumberEditor_AreFocusRingOwners()
    {
        Assert.True(typeof(IUixFocusRingOwner).IsAssignableFrom(typeof(UixDropDown)));
        Assert.True(typeof(IUixFocusRingOwner).IsAssignableFrom(typeof(UixNumberEditor)));
    }

    [Fact]
    public void NumberEditor_NotThemed_DoesNotDrawOwnRing()
    {
        // No UixRuntime in tests: the editor is not themed, so vanilla's focus overlay stays.
        // The real constructor needs native cairo (CairoFont); an uninitialised instance has the not-themed field state.
        Assert.Null(UixRuntime.Current);
        var editor = (UixNumberEditor)RuntimeHelpers.GetUninitializedObject(typeof(UixNumberEditor));
        Assert.False(editor.DrawsOwnFocusRing);
    }

    [Fact]
    public void DropDown_NotThemed_DoesNotDrawOwnRing()
    {
        Assert.Null(UixRuntime.Current);
        var dropDown = (UixDropDown)RuntimeHelpers.GetUninitializedObject(typeof(UixDropDown));
        Assert.False(dropDown.IsThemed);
        Assert.False(dropDown.DrawsOwnFocusRing);
        using (new FakeRuntimeScope())
        {
            Assert.False(dropDown.DrawsOwnFocusRing); // a runtime alone is not enough: not themed
        }
    }

    /// <summary>
    /// A themed, enabled dropdown (the constructor needs native cairo, so the state is set on an uninitialised instance: <c>themed</c>,
    /// and vanilla's protected <c>GuiElementControl.enabled</c>, false on an uninitialised object): draws its own ring only with a
    /// runtime, closed or open with the themed <see cref="UixListMenu"/> (which then owns the visible focus); never while disabled.
    /// <see cref="UixDropDown.HasThemedList"/> is <c>listMenu is UixListMenu</c>; vanilla's <c>IsOpened</c> reads <c>expanded</c>.
    /// </summary>
    [Fact]
    public void DropDown_Themed_DrawsOwnRingClosedOrOpenWithTheThemedList()
    {
        var dropDown = (UixDropDown)RuntimeHelpers.GetUninitializedObject(typeof(UixDropDown));
        FieldInfo? themed = typeof(UixDropDown).GetField("themed", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo? enabled = typeof(GuiElementControl).GetField("enabled", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo? expanded = typeof(GuiElementListMenu).GetField("expanded", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(themed);
        Assert.NotNull(enabled);
        Assert.NotNull(expanded);
        themed!.SetValue(dropDown, true);
        enabled!.SetValue(dropDown, true);
        var list = (UixListMenu)RuntimeHelpers.GetUninitializedObject(typeof(UixListMenu));
        dropDown.listMenu = list;

        Assert.True(dropDown.IsThemed);
        Assert.True(dropDown.HasThemedList);
        Assert.False(dropDown.DrawsOwnFocusRing); // themed and enabled but no runtime
        using (new FakeRuntimeScope())
        {
            Assert.False(dropDown.IsPopupOpen);
            Assert.True(dropDown.DrawsOwnFocusRing); // closed: the field ring

            expanded!.SetValue(list, true);
            Assert.True(dropDown.IsPopupOpen);
            Assert.True(dropDown.DrawsOwnFocusRing); // open with the themed list: the list shows the focus

            expanded.SetValue(list, false);
            enabled.SetValue(dropDown, false);
            Assert.False(dropDown.DrawsOwnFocusRing); // disabled: no ring of ours
        }
    }

    [Fact]
    public void DropDown_ThemedButVanillaList_OpenKeepsVanillaOverlay()
    {
        var dropDown = (UixDropDown)RuntimeHelpers.GetUninitializedObject(typeof(UixDropDown));
        typeof(UixDropDown).GetField("themed", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dropDown, true);
        typeof(GuiElementControl).GetField("enabled", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dropDown, true);
        var list = (GuiElementListMenu)RuntimeHelpers.GetUninitializedObject(typeof(GuiElementListMenu));
        dropDown.listMenu = list;
        FieldInfo expanded = typeof(GuiElementListMenu).GetField("expanded", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.False(dropDown.HasThemedList);
        using (new FakeRuntimeScope())
        {
            Assert.True(dropDown.DrawsOwnFocusRing); // closed: the field ring
            expanded.SetValue(list, true);
            Assert.False(dropDown.DrawsOwnFocusRing); // open with vanilla's list: no ring of ours
        }
    }

    // ---------- UixElement: keyboard focus without our ring keeps vanilla's overlay ----------

    /// <summary>A clickable element whose <c>ShowFocusRing</c> the test controls (null = the base rule).</summary>
    private sealed class FocusProbe : UixElement
    {
        public FocusProbe(ICoreClientAPI capi, ElementBounds bounds)
            : base(capi, bounds, UixButtonStyles.ClassName(UixButtonVariant.Primary))
        {
        }

        public bool? Ring { get; set; }

        protected override bool IsClickable => true;

        protected override bool ShowFocusRing => Ring ?? base.ShowFocusRing;

        protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
        {
        }
    }

    [Fact]
    public void Element_KeyboardFocused_ShowsRing_DrawsOwn()
    {
        var e = new FocusProbe(capi, Bounds());
        e.OnFocusGained(); // no pending press: keyboard focus (focus-visible)
        Assert.True(e.IsFocusVisible);
        using (new FakeRuntimeScope())
        {
            Assert.True(e.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void Element_KeyboardFocused_WithoutOurRing_KeepsVanillaOverlay()
    {
        var e = new FocusProbe(capi, Bounds()) { Ring = false };
        e.OnFocusGained();
        Assert.True(e.IsFocusVisible);
        using (new FakeRuntimeScope())
        {
            Assert.False(e.DrawsOwnFocusRing);
            e.Ring = true;
            Assert.True(e.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void Element_NotFocusVisible_WithoutOurRing_StillHidesOverlay()
    {
        // No focus (or a pointer focus): focus-visible is false, so the overlay is hidden even though no ring of ours shows.
        var e = new FocusProbe(capi, Bounds()) { Ring = false };
        using (new FakeRuntimeScope())
        {
            Assert.True(e.DrawsOwnFocusRing);
            e.OnFocusGained();
            Assert.False(e.DrawsOwnFocusRing);
            e.OnFocusLost();
            Assert.True(e.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void MenuList_KeyboardFocused_NoRingOfOurs_KeepsVanillaOverlay()
    {
        // A real control whose ShowFocusRing is always false (UixMenuList: the rows show the focus).
        var menu = new UixMenuList(capi, Bounds(), new[] { UixMenuItem.Action("A") });
        menu.OnFocusGained();
        Assert.True(menu.IsFocusVisible);
        using (new FakeRuntimeScope())
        {
            Assert.False(menu.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void NumberEditor_Themed_DrawsOwnRingOnlyWithRuntime()
    {
        var editor = (UixNumberEditor)RuntimeHelpers.GetUninitializedObject(typeof(UixNumberEditor));
        FieldInfo? themed = typeof(UixNumberEditor).GetField("themed", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(themed);
        themed!.SetValue(editor, true);
        Assert.False(editor.DrawsOwnFocusRing);
        using (new FakeRuntimeScope())
        {
            Assert.True(editor.DrawsOwnFocusRing);
        }
    }
}
