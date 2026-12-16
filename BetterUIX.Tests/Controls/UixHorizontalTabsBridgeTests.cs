using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixHorizontalTabsBridge"/>: the vanilla <c>GuiElementHorizontalTabs</c> face of a <see cref="UixTabs"/> strip, run
/// against the real VintagestoryAPI (vanilla's <c>SetValue</c>). The bridge's constructor passes <c>CairoFont.WhiteSmallText()</c> to
/// vanilla's, whose type initializer needs native libcairo-2, which the test host does not load (DllNotFoundException, see
/// <see cref="UixSliderTextsTests"/>). So the bridge is an uninitialised instance with the field state vanilla's constructor and the
/// bridge's own body set (<see cref="Bridge"/>); the constructor itself is not covered here. The client API fake's <c>Gui</c> records
/// sounds (vanilla's <c>SetValue(i, true)</c> plays one). Mutates the global GUI scale, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHorizontalTabsBridgeTests : IDisposable
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly RecordingClientApi.Recorder recorder = new();
    private readonly ICoreClientAPI capi;
    private readonly float savedScale;
    private readonly List<int> handlerCalls = new();
    private readonly List<int> stripChanges = new();

    public UixHorizontalTabsBridgeTests()
    {
        capi = RecordingClientApi.Create(recorder);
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
        ElementBounds bounds = ElementBounds.Fixed(10, 32, 391, 29);
        bounds.ParentBounds = ElementBounds.Empty;
        bounds.CalcWorldBounds();
        return bounds;
    }

    private static GuiTab[] Tabs() => new[]
    {
        new GuiTab { DataInt = 0, Name = "Character" },
        new GuiTab { DataInt = 1, Name = "Traits" },
        new GuiTab { DataInt = 7, Name = "Gourmand" },
    };

    private static void Set(Type owner, object target, string field, object? value)
    {
        FieldInfo? info = owner.GetField(field, Instance | BindingFlags.DeclaredOnly);
        Assert.True(info is not null, $"{owner.Name}.{field} not found (API changed?)");
        info!.SetValue(target, value);
    }

    /// <summary>
    /// An uninitialised bridge with the state of <c>GuiElementHorizontalTabs(capi, tabs, font, selectedFont, bounds, onTabClicked)</c>
    /// (minus the fonts) plus the bridge constructor's body (<c>Strip</c>, <c>activeElement</c> = strip selection, <c>synced</c>).
    /// </summary>
    private UixHorizontalTabsBridge Bridge(GuiTab[] tabs, UixTabs strip, UixTabIndexMap? map = null)
    {
        UixTabIndexMap m = map ?? UixTabIndexMap.Identity;
        var bridge = (UixHorizontalTabsBridge)RuntimeHelpers.GetUninitializedObject(typeof(UixHorizontalTabsBridge));
        Set(typeof(GuiElement), bridge, "api", capi);
        bridge.Bounds = Bounds();

        Type vanilla = typeof(GuiElementHorizontalTabs);
        Set(vanilla, bridge, "handler", (Action<int>)handlerCalls.Add);
        bridge.tabs = tabs;
        bridge.TabHasAlarm = new bool[tabs.Length];
        var hover = new LoadedTexture[tabs.Length];
        for (int i = 0; i < hover.Length; i++)
        {
            hover[i] = new LoadedTexture(capi);
        }
        Set(vanilla, bridge, "hoverTextures", hover);
        Set(vanilla, bridge, "arrowTextures", new[] { new LoadedTexture(capi), new LoadedTexture(capi) });
        // The bridge constructor fills tabWidths with 1 (by reflection, for WithAlarmTabs); mirrored here, not covered.
        int[] widths = new int[tabs.Length];
        Array.Fill(widths, 1);
        Set(vanilla, bridge, "tabWidths", widths);
        Set(vanilla, bridge, "tabOffsets", new double[tabs.Length]);
        Set(vanilla, bridge, "baseTexture", new LoadedTexture(capi));
        bridge.unscaledTabSpacing = 5.0;
        bridge.unscaledTabPadding = 4.0;

        Set(typeof(UixHorizontalTabsBridge), bridge, "<Strip>k__BackingField", strip);
        // An uninitialised bridge would hold default(UixTabIndexMap) = (0, 0), i.e. an extra tab at 0, not the identity: set it as the
        // constructor does.
        Set(typeof(UixHorizontalTabsBridge), bridge, "<Map>k__BackingField", m);
        bridge.activeElement = m.ToVanilla(strip.SelectedIndex);
        Set(typeof(UixHorizontalTabsBridge), bridge, "synced", bridge.activeElement);
        return bridge;
    }

    private (UixHorizontalTabsBridge Bridge, UixTabs Strip) Create(int selected = 0, bool thirdEnabled = true)
    {
        var items = new[] { new UixTabItem("Character"), new UixTabItem("Traits"), new UixTabItem("Gourmand", Enabled: thirdEnabled) };
        var strip = new UixTabs(capi, Bounds(), items, selected, stripChanges.Add);
        return (Bridge(Tabs(), strip), strip);
    }

    /// <summary>
    /// A strip with an extra BetterUIX tab: Character, Vanity (extra, strip 1, stands for vanilla 0), Traits, Gourmand over the 3 vanilla
    /// tabs Character (0), Traits (1), Gourmand (2, DataInt 7).
    /// </summary>
    private static readonly UixTabIndexMap VanityMap = new(ExtraStripIndex: 1, HostVanillaIndex: 0);

    private (UixHorizontalTabsBridge Bridge, UixTabs Strip) CreateMapped(int stripSelected = 0, bool gourmandEnabled = true)
    {
        var items = new[]
        {
            new UixTabItem("Character"), new UixTabItem("Vanity"), new UixTabItem("Traits"), new UixTabItem("Gourmand", Enabled: gourmandEnabled),
        };
        var strip = new UixTabs(capi, Bounds(), items, stripSelected, stripChanges.Add);
        return (Bridge(Tabs(), strip, VanityMap), strip);
    }

    [Fact]
    public void Mapped_ExtraTabSelected_ReadsAsItsHost()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 1);
        Assert.Equal(0, bridge.activeElement);
        bridge.Sync(); // settled: the strip stays on the extra tab
        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(0, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void Mapped_UserPicksExtraTab_ActiveElementIsTheHost()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 2);
        Assert.Equal(1, bridge.activeElement); // Traits

        strip.Select(1, notify: true);
        bridge.Sync();

        Assert.Equal(0, bridge.activeElement);
        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(new[] { 1 }, stripChanges);
        Assert.Empty(handlerCalls);
    }

    [Theory]
    [InlineData(2, 3)] // Gourmand
    [InlineData(1, 2)] // Traits
    public void Mapped_UserPicksVanillaTabAfterExtra_ActiveElementShiftedBack(int vanilla, int stripIndex)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 0);

        strip.Select(stripIndex, notify: true);
        bridge.Sync();

        Assert.Equal(vanilla, bridge.activeElement);
        Assert.Equal(stripIndex, strip.SelectedIndex);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void Mapped_VanillaIndex_PushesTheShiftedStripItem(int vanilla, int stripIndex)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 0);

        bridge.activeElement = vanilla;
        bridge.Sync();

        Assert.Equal(stripIndex, strip.SelectedIndex);
        Assert.Equal(vanilla, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void Mapped_SetValueFalse_MovesTheShiftedStripItem()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 0);

        bridge.SetValue(2, false);
        bridge.RenderInteractiveElements(0.016f);

        Assert.Equal(3, strip.SelectedIndex);
        Assert.Equal(2, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void Mapped_VanillaHostIndex_FromAnotherTab_PushesTheHostNotTheExtraTab()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 3);

        bridge.activeElement = 0;
        bridge.Sync();

        Assert.Equal(0, strip.SelectedIndex);
        Assert.Equal(0, bridge.activeElement);
    }

    [Fact]
    public void Mapped_RefusedIndex_PulledBackToTheStripsVanillaIndex()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 2, gourmandEnabled: false);

        bridge.activeElement = 2; // Gourmand, disabled on the strip
        bridge.Sync();

        Assert.Equal(2, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
        AssertNoSideEffects();

        bridge.Sync(); // settled
        Assert.Equal(2, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
    }

    [Fact]
    public void Mapped_RefusedIndex_WhileOnExtraTab_PulledBackToTheHost()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 1, gourmandEnabled: false);

        bridge.activeElement = 2;
        bridge.Sync();

        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(0, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Theory]
    [InlineData(3)]  // == vanilla tab count (strip index 4, past the strip)
    [InlineData(9)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Mapped_OutOfRange_StripStays_PulledBack(int written)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = CreateMapped(stripSelected: 2);

        bridge.activeElement = written;
        bridge.Sync();

        Assert.Equal(2, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void Bridge_IsAGuiElementHorizontalTabs()
    {
        // composer.GetHorizontalTabs(key) is a hard cast to GuiElementHorizontalTabs.
        Assert.True(typeof(GuiElementHorizontalTabs).IsAssignableFrom(typeof(UixHorizontalTabsBridge)));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 7)]
    [InlineData(0, 0)]
    public void SetValueTrue_CallsHandlerWithDataInt(int index, int dataInt)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 0);

        bridge.SetValue(index, true);

        Assert.Equal(new[] { dataInt }, handlerCalls);
        Assert.Equal(new[] { "menubutton_wood" }, recorder.Sounds); // vanilla SetValue plays its sound
        Assert.Equal(index, bridge.activeElement);
        bridge.Sync();
        Assert.Equal(index, strip.SelectedIndex);
        Assert.Empty(stripChanges); // the strip's own change handler is not raised by the sync
        Assert.Single(handlerCalls);
    }

    [Fact]
    public void SetValueFalse_MovesStripSelection_WithoutAnyHandler()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 0);

        bridge.SetValue(2, false);
        Assert.Equal(0, strip.SelectedIndex); // the strip follows on the next frame's sync
        bridge.RenderInteractiveElements(0.016f);

        Assert.Equal(2, strip.SelectedIndex);
        Assert.Equal(2, bridge.activeElement);
        Assert.Empty(handlerCalls);
        Assert.Empty(stripChanges);
        Assert.Empty(recorder.Sounds);
    }

    [Fact]
    public void UserPicksOnStrip_ActiveElementFollows()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 0);

        strip.Select(1, notify: true);
        bridge.Sync();

        Assert.Equal(1, bridge.activeElement);
        Assert.Equal(new[] { 1 }, stripChanges);
        Assert.Empty(handlerCalls);
    }

    [Fact]
    public void DirectWriteToDisabledTab_RefusedByStrip_PulledBackInOneSync()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 1, thirdEnabled: false);

        bridge.activeElement = 2;
        bridge.Sync();

        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
        AssertNoSideEffects();

        bridge.Sync(); // settled: a second step changes nothing
        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(1, -1)]
    [InlineData(2, int.MinValue)]
    public void ActiveElementNegative_PulledBackToStripInOneSync(int selected, int written)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected);

        bridge.activeElement = written;
        bridge.Sync();

        Assert.Equal(selected, strip.SelectedIndex);
        Assert.Equal(selected, bridge.activeElement);
        AssertNoSideEffects();

        bridge.Sync();
        Assert.Equal(selected, strip.SelectedIndex);
        Assert.Equal(selected, bridge.activeElement);
    }

    [Theory]
    [InlineData(0, 3)]   // == tab count
    [InlineData(1, 4)]
    [InlineData(2, int.MaxValue)]
    public void ActiveElementPastLastTab_StripStays_PulledBackInOneSync(int selected, int written)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected);

        bridge.activeElement = written;
        bridge.Sync();

        Assert.Equal(selected, strip.SelectedIndex);
        Assert.Equal(strip.SelectedIndex, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void OutOfRangeWrite_WhileUserPickedOnStrip_FollowsTheStripPick()
    {
        // Both sides moved in the same frame: the API side wins, but it cannot be shown, so the user's pick stays.
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 0);

        strip.Select(1, notify: true);
        bridge.activeElement = 9;
        bridge.Sync();

        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
        Assert.Empty(handlerCalls);
    }

    [Fact]
    public void AfterPullBack_ValidWriteStillPushes()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 0);

        bridge.activeElement = 5;
        bridge.Sync();
        bridge.activeElement = 2;
        bridge.Sync();

        Assert.Equal(2, strip.SelectedIndex);
        Assert.Equal(2, bridge.activeElement);
        AssertNoSideEffects();
    }

    [Fact]
    public void DrawOrder_Negative_BeforeDefaultElements()
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create();
        Assert.True(bridge.DrawOrder < 0, $"DrawOrder {bridge.DrawOrder}");
        Assert.True(bridge.DrawOrder < strip.DrawOrder, $"bridge {bridge.DrawOrder} vs strip {strip.DrawOrder}");
    }

    public static TheoryData<string> InputOverrides => new()
    {
        nameof(GuiElement.OnMouseDown), nameof(GuiElement.OnMouseDownOnElement), nameof(GuiElement.OnMouseUp),
        nameof(GuiElement.OnMouseUpOnElement), nameof(GuiElement.OnMouseMove), nameof(GuiElement.OnMouseWheel),
        nameof(GuiElement.OnKeyDown), nameof(GuiElement.OnKeyUp), nameof(GuiElement.OnKeyPress),
    };

    /// <summary>
    /// Every input virtual is overridden by the bridge and inert: with focus and a mouse over the first tab (where vanilla would
    /// select it / move with the arrow keys), no handler, no strip move, no sound, the event is not handled.
    /// </summary>
    [Theory]
    [MemberData(nameof(InputOverrides))]
    public void InputOverride_DoesNothing(string method)
    {
        (UixHorizontalTabsBridge bridge, UixTabs strip) = Create(selected: 1);
        Set(typeof(GuiElement), bridge, "hasFocus", true);

        MethodInfo? info = typeof(UixHorizontalTabsBridge).GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SingleOrDefault(m => m.Name == method && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(ICoreClientAPI));
        Assert.NotNull(info);
        Assert.Equal(typeof(UixHorizontalTabsBridge), info!.DeclaringType);

        Type argType = info.GetParameters()[1].ParameterType;
        var keyArgs = new List<KeyEvent>();
        var mouseArgs = new List<MouseEvent>();
        var wheelArgs = new List<MouseWheelEventArgs>();
        object[] inputs = argType == typeof(KeyEvent)
            ? new object[] { new KeyEvent { KeyCode = 48 }, new KeyEvent { KeyCode = 47 }, new KeyEvent { KeyCode = 49, KeyChar = 'a' } }
            : argType == typeof(MouseEvent)
                ? new object[] { new MouseEvent(12, 40, Vintagestory.API.Common.EnumMouseButton.Left, 0), new MouseEvent(100, 40), new MouseEvent(12, 40, 5, 0) }
                : argType == typeof(MouseWheelEventArgs)
                    ? new object[] { new MouseWheelEventArgs { delta = 1, deltaPrecise = 1f }, new MouseWheelEventArgs { delta = -3, deltaPrecise = -3f } }
                    : throw new InvalidOperationException($"unexpected argument type {argType}");

        foreach (object input in inputs)
        {
            info.Invoke(bridge, new[] { capi, input });
            bool handled = input switch
            {
                KeyEvent k => k.Handled,
                MouseEvent m => m.Handled,
                MouseWheelEventArgs w => w.IsHandled,
                _ => false,
            };
            Assert.False(handled, $"{method} handled {input}");
        }

        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
        AssertNoSideEffects();
        bridge.Sync();
        Assert.Equal(1, strip.SelectedIndex);
        Assert.Equal(1, bridge.activeElement);
    }

    private void AssertNoSideEffects()
    {
        Assert.Empty(handlerCalls);
        Assert.Empty(stripChanges);
        Assert.Empty(recorder.Sounds);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 32)]
    [InlineData(100, 40)]
    [InlineData(int.MaxValue, int.MinValue)]
    public void IsPositionInside_AlwaysFalse(int x, int y)
    {
        (UixHorizontalTabsBridge bridge, _) = Create();
        Assert.True(bridge.Bounds.PointInside(100, 40)); // a vanilla element would be hit there
        Assert.False(bridge.IsPositionInside(x, y));
    }

    [Fact]
    public void NotFocusable()
    {
        (UixHorizontalTabsBridge bridge, _) = Create();
        Assert.False(bridge.Focusable);
    }

    /// <summary>
    /// An <see cref="ICoreClientAPI"/> fake whose interface-typed properties return do-nothing fakes of their own (so
    /// <c>api.Gui.PlaySound(...)</c> works); <c>PlaySound</c> calls are recorded.
    /// </summary>
    public class RecordingClientApi : DispatchProxy
    {
        public sealed class Recorder
        {
            public List<string> Sounds { get; } = new();
        }

        private Recorder recorder = new();

        public static ICoreClientAPI Create(Recorder recorder)
        {
            ICoreClientAPI api = Create<ICoreClientAPI, RecordingClientApi>();
            ((RecordingClientApi)(object)api).recorder = recorder;
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }
            if (targetMethod.Name == "PlaySound" && args is { Length: > 0 })
            {
                recorder.Sounds.Add(args[0]?.ToString() ?? "");
            }
            Type type = targetMethod.ReturnType;
            if (type == typeof(void))
            {
                return null;
            }
            if (type.IsInterface && targetMethod.Name.StartsWith("get_", StringComparison.Ordinal))
            {
                object proxy = DispatchProxy.Create(type, typeof(RecordingClientApi));
                ((RecordingClientApi)proxy).recorder = recorder;
                return proxy;
            }
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
