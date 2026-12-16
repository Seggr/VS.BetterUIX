using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixTabs"/>' keyboard-only focus ring: a composer focusing the strip on compose (no Tab held) shows no ring and still hides
/// vanilla's focus overlay (<see cref="UixElement.DrawsOwnFocusRing"/> true); focus gained while Tab is held (read through
/// <see cref="UixSafeApi.IsKeyDown"/>), or a navigation / activation key while focused, shows it; losing focus resets it. The protected
/// <c>ShowFocusRing</c> is read through a test subclass. Mutates the global GUI scale, the style registry, <see cref="UixSafeApi"/> and
/// <see cref="UixRuntime.Current"/>, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixTabsKeyboardFocusTests : IDisposable
{
    private readonly float savedScale;
    private readonly IInputAPI input;
    private readonly UixSafeApiIsKeyDownTests.FakeKeyInput keys;
    private readonly ICoreClientAPI capi;

    public UixTabsKeyboardFocusTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
        UixStyleRegistry.ResetToBuiltIns();
        UixSafeApi.Reset();
        (input, keys) = UixSafeApiIsKeyDownTests.FakeKeyInput.Create();
        capi = UixSafeApiTests.FakeApi.Create(input);
    }

    public void Dispose()
    {
        RuntimeEnv.GUIScale = savedScale;
        UixStyleRegistry.ResetToBuiltIns();
        UixSafeApi.Reset();
    }

    /// <summary>A strip that exposes its protected <c>ShowFocusRing</c>.</summary>
    private sealed class ProbeTabs : UixTabs
    {
        public ProbeTabs(ICoreClientAPI capi, ElementBounds bounds, UixTabActivation activation)
            : base(capi, bounds, new[] { new UixTabItem("Character"), new UixTabItem("Traits"), new UixTabItem("Mod") }, 0, null,
                UixTabsVariant.Underline, activation)
        {
            PlaySound = false; // no game sound API in tests
        }

        public bool Ring => ShowFocusRing;
    }

    /// <summary>
    /// Makes an uninitialised <see cref="UixRuntime"/> <see cref="UixRuntime.Current"/> until disposed (only presence is observed by the
    /// focus-ring owners; the stand-in is never drawn with). Same technique as <c>UixHitFollowsOffsetTests</c>.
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

    private ProbeTabs Create(UixTabActivation activation = UixTabActivation.Automatic)
    {
        ElementBounds bounds = ElementBounds.Fixed(10, 10, 300, 29);
        bounds.ParentBounds = ElementBounds.Empty;
        var tabs = new ProbeTabs(capi, bounds, activation);
        tabs.Bounds.CalcWorldBounds();
        return tabs;
    }

    private void HoldTab(bool held) => keys.Keys![(int)GlKeys.Tab] = held;

    private void Press(UixTabs tabs, GlKeys key) => tabs.OnKeyDown(capi, new KeyEvent { KeyCode = (int)key });

    // ---------- automatic (programmatic) focus ----------

    [Fact]
    public void AutomaticFocus_NoTabHeld_NoRing_ButDrawsOwnFocusRing()
    {
        ProbeTabs tabs = Create();
        HoldTab(false);
        tabs.OnFocusGained();

        Assert.True(tabs.HasFocus);
        Assert.True(tabs.IsFocusVisible); // no pending press: the element itself counts it as focus-visible ...
        Assert.False(tabs.Ring);          // ... but the strip shows no ring until the keyboard is used
        using (new FakeRuntimeScope())
        {
            Assert.True(tabs.DrawsOwnFocusRing); // vanilla's focus overlay stays hidden as well
        }
    }

    [Fact]
    public void AutomaticFocus_WithoutRuntime_DoesNotClaimTheRing()
    {
        Assert.Null(UixRuntime.Current);
        ProbeTabs tabs = Create();
        tabs.OnFocusGained();
        Assert.False(tabs.DrawsOwnFocusRing);
    }

    [Fact]
    public void AutomaticFocus_KeyInputThrows_TreatedAsNotHeld()
    {
        ProbeTabs tabs = Create();
        HoldTab(true);
        keys.Throw = new NotImplementedException();
        tabs.OnFocusGained();
        Assert.True(tabs.HasFocus);
        Assert.False(tabs.Ring);
    }

    // ---------- Tab into the strip ----------

    [Fact]
    public void FocusGained_WhileTabHeld_ShowsRing()
    {
        ProbeTabs tabs = Create();
        HoldTab(true);
        tabs.OnFocusGained();

        Assert.True(tabs.Ring);
        using (new FakeRuntimeScope())
        {
            Assert.True(tabs.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void FocusGained_TabReleasedLater_RingStays()
    {
        ProbeTabs tabs = Create();
        HoldTab(true);
        tabs.OnFocusGained();
        HoldTab(false);
        Assert.True(tabs.Ring);
    }

    // ---------- keys while focused ----------

    [Theory]
    [InlineData(GlKeys.Right)]
    [InlineData(GlKeys.Left)]
    [InlineData(GlKeys.Home)]
    [InlineData(GlKeys.End)]
    [InlineData(GlKeys.Enter)]
    [InlineData(GlKeys.KeypadEnter)]
    [InlineData(GlKeys.Space)]
    [InlineData(GlKeys.Tab)]
    public void FocusKey_WhileAutomaticallyFocused_ShowsRing(GlKeys key)
    {
        ProbeTabs tabs = Create();
        tabs.OnFocusGained();
        Assert.False(tabs.Ring);

        Press(tabs, key);

        Assert.True(tabs.Ring);
        using (new FakeRuntimeScope())
        {
            Assert.True(tabs.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void ArrowKey_WhileFocused_ShowsRing_AndMovesSelection()
    {
        ProbeTabs tabs = Create(UixTabActivation.Automatic);
        tabs.OnFocusGained();
        Press(tabs, GlKeys.Right);
        Assert.True(tabs.Ring);
        Assert.Equal(1, tabs.SelectedIndex);
    }

    [Fact]
    public void ArrowKey_ManualActivation_ShowsRing_SelectionUnchanged()
    {
        ProbeTabs tabs = Create(UixTabActivation.Manual);
        tabs.OnFocusGained();
        Press(tabs, GlKeys.Right);
        Assert.True(tabs.Ring);
        Assert.Equal(0, tabs.SelectedIndex);
    }

    [Theory]
    [InlineData(GlKeys.A)]
    [InlineData(GlKeys.Escape)]
    [InlineData(GlKeys.Up)]   // not a navigation key of a horizontal strip, but listed as a focus key
    public void OtherKeys_WhileFocused(GlKeys key)
    {
        ProbeTabs tabs = Create();
        tabs.OnFocusGained();
        Press(tabs, key);
        // Up / Down are in the focus-key list (they navigate a vertical strip); letters and Escape are not.
        Assert.Equal(key is GlKeys.Up, tabs.Ring);
    }

    [Fact]
    public void FocusKey_WithoutFocus_DoesNotArmTheRing()
    {
        ProbeTabs tabs = Create();
        Press(tabs, GlKeys.Right); // not focused: ignored
        tabs.OnFocusGained();      // then focused programmatically
        Assert.False(tabs.Ring);
    }

    // ---------- focus lost ----------

    [Fact]
    public void FocusLost_ResetsKeyboardFocus()
    {
        ProbeTabs tabs = Create();
        HoldTab(true);
        tabs.OnFocusGained();
        Assert.True(tabs.Ring);

        tabs.OnFocusLost();
        Assert.False(tabs.HasFocus);
        Assert.False(tabs.Ring);

        HoldTab(false);
        tabs.OnFocusGained(); // a later programmatic focus (window recomposed after a tab click)
        Assert.False(tabs.Ring);
        using (new FakeRuntimeScope())
        {
            Assert.True(tabs.DrawsOwnFocusRing);
        }
    }

    [Fact]
    public void FocusLost_AfterArrowKey_ResetsKeyboardFocus()
    {
        ProbeTabs tabs = Create();
        tabs.OnFocusGained();
        Press(tabs, GlKeys.Right);
        Assert.True(tabs.Ring);

        tabs.OnFocusLost();
        tabs.OnFocusGained();
        Assert.False(tabs.Ring);
    }

    [Fact]
    public void NotFocused_NoRing_StillHidesVanillaOverlay()
    {
        ProbeTabs tabs = Create();
        Assert.False(tabs.Ring);
        using (new FakeRuntimeScope())
        {
            // The base rule: not focus-visible -> our "ring" is nothing, and the (absent) vanilla overlay is hidden.
            Assert.True(tabs.DrawsOwnFocusRing);
        }
    }
}
