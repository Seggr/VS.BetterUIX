using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Regression guard for the swallowed-click bug class: vanilla's <see cref="GuiElement.OnMouseDownOnElement"/> marks every press
/// inside an element handled, and <see cref="GuiComposer.OnMouseDown"/> / <see cref="GuiDialog.OnMouseDown"/> stop at the first handled
/// element / composer, so a decorative or watcher element added with <c>AddInteractiveElement</c> swallowed clicks meant for the
/// controls after it. Every such element derives from <see cref="UixPassiveElement"/>. Reflects over the SHIPPED mod assembly
/// (<see cref="CrashReproHost.Mod"/>, which carries its own copy of the Controls sources) and over BetterUIX.Controls; skipped when the
/// game is not installed. Mutates the global GUI scale (bounds calculation), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixPassiveElementGuardTests : IDisposable
{
    private const string PassiveBaseName = "BetterUIX.Controls.Core.UixPassiveElement";

    /// <summary>Every known decorative / watcher element (full names; '+' = nested) that must stay passive.</summary>
    public static readonly TheoryData<string> PassiveTypes = new()
    {
        "BetterUIX.Controls.Controls.UixScreenBackdrop",
        "BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingPanelElement",
        "BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingWindowWatcher",
        "BetterUIX.Vanilla.MainMenu.LoginScreens.MenuScreenWatcher",
        "BetterUIX.Vanilla.MainMenu.ModsScreen.ModsStatusBar",
        "BetterUIX.Vanilla.MainMenu.ModsScreen.ModsNoticeBanners",
        "BetterUIX.Vanilla.MainMenu.ModsScreen.ModsTextTipLayer",
        "BetterUIX.Vanilla.EnvironmentStripUpdater",
        "BetterUIX.Vanilla.StatsDrawerFollower",
        "BetterUIX.Vanilla.UixEntityPortraitElement",
        "BetterUIX.Showcase.Views.ShowcaseStatbarValues",
        "BetterUIX.Showcase.Views.ShowcaseNutritionStrip",
        "BetterUIX.Vanilla.UixSettingsWindow+SettingsTicker",
        "BetterUIX.Vanilla.ComposerStaticLayer",
        "BetterUIX.Vanilla.HostedInputGuard",
    };

    /// <summary>
    /// Concrete elements with vanilla's default press handling (no OnMouseDown / OnMouseDownOnElement override anywhere below
    /// GuiElement) that are NOT passive: allowed only because they are only ever added with <c>AddStaticElement</c>, which never sees
    /// mouse events. Value = where they are added (verified by grep).
    /// </summary>
    private static readonly Dictionary<string, string> StaticOnlyAllowList = new(StringComparer.Ordinal)
    {
        ["BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingBarElement"] = "LoadingScreenBuilder.cs:79/143/183/248 AddStaticElement",
        ["BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingDevLogFrame"] = "LoadingScreenBuilder.cs:142 AddStaticElement",
        ["BetterUIX.Vanilla.MainMenu.MainMenuGreetingBackground"] = "MainMenuScreen.cs:310 AddStaticElement",
        ["BetterUIX.Vanilla.MainMenu.ModsScreen.ModsLayoutChrome"] = "ModManagerLayout.cs:493 AddStaticElement",
        ["BetterUIX.Vanilla.MainMenu.ModsScreen.BetterModsTitleIcon"] = "BetterModsPopups.cs:427/441 AddStaticElement",
    };

    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixPassiveElementGuardTests()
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

    private static Type ModPassiveBase => CrashReproHost.ModType(PassiveBaseName);

    /// <summary>The type by full name: Controls types from the mod's own compiled-in copy (that is what ships).</summary>
    private static Type ModType(string fullName) => CrashReproHost.ModType(fullName);

    [GameInstalledTheory]
    [MemberData(nameof(PassiveTypes))]
    public void KnownDecorativeElement_DerivesFromUixPassiveElement(string fullName)
    {
        Type type = ModType(fullName);

        Assert.True(type.IsSubclassOf(ModPassiveBase),
            $"{fullName} must derive from UixPassiveElement: as an interactive element with vanilla's default it swallows every press "
            + $"inside its bounds (base is {type.BaseType?.FullName}).");
    }

    [GameInstalledTheory]
    [MemberData(nameof(PassiveTypes))]
    public void KnownDecorativeElement_PressInside_IsNotHandled(string fullName)
    {
        GuiElement[] elements = fullName == HostedInputGuardName
            ? HostedInputGuardPair(Calculated(0, 0, 10, 10)) // keeps state (its pair's shared position): built, not uninitialised
            : new[] { (GuiElement)RuntimeHelpers.GetUninitializedObject(ModType(fullName)) };
        ICoreClientAPI api = fullName == HostedInputGuardName ? InputApi : capi;
        foreach (GuiElement element in elements)
        {
            element.Bounds = Calculated(0, 0, 10, 10);
            foreach ((int x, int y) in new[] { (0, 0), (5, 5), (10, 10) })
            {
                var press = new MouseEvent(x, y);
                element.OnMouseDown(api, press);
                Assert.False(press.Handled, $"{fullName}: press at ({x}, {y}) was marked handled.");
            }
        }
    }

    // ---------- HostedInputGuard (the character window's scroll viewport pointer guard) ----------

    private const string HostedInputGuardName = "BetterUIX.Vanilla.HostedInputGuard";

    /// <summary>A fake client API whose <c>Input</c> is a fake too (MouseButton null = no button held), as the guard reads it.</summary>
    private static ICoreClientAPI InputApi => InputClientApi.Create();

    /// <summary>The mod's HostedInputGuard.Pair(capi, viewport, view): [Begin, End] (<paramref name="view"/>: the mod's UixScrollView or null).</summary>
    private static GuiElement[] HostedInputGuardPair(ElementBounds viewport, object? view = null)
    {
        object pair = CrashReproHost.Static(ModType(HostedInputGuardName), "Pair", InputApi, viewport, view)!;
        var tuple = (System.Runtime.CompilerServices.ITuple)pair;
        return new[] { (GuiElement)tuple[0]!, (GuiElement)tuple[1]! };
    }

    /// <summary>
    /// A UixScrollView of the SHIPPED mod over <paramref name="viewport"/> with the bars the render loop would have measured
    /// (<c>lastBars</c> injected: the per-frame measure needs a GL runtime). The mod carries its own copy of the Controls types.
    /// </summary>
    private static GuiElement ModScrollView(ElementBounds viewport, bool vertical, bool horizontal)
    {
        Type viewType = ModType("BetterUIX.Controls.Controls.UixScrollView");
        Type barsType = ModType("BetterUIX.Controls.Controls.UixScrollBars");
        var view = (GuiElement)Activator.CreateInstance(viewType, InputApi, viewport, 0d, null)!;
        viewType.GetProperty("HorizontalScroll")!.SetValue(view, horizontal);
        FieldInfo? lastBars = viewType.GetField("lastBars", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.True(lastBars is not null, "UixScrollView.lastBars not found (the bars measured by the render loop).");
        lastBars!.SetValue(view, Activator.CreateInstance(barsType, vertical, horizontal, 0f, 0f));
        return view;
    }

    /// <summary>
    /// The guard with the scroll view (TODO-0436): a point counts as inside only when it is in the viewport and not over a shown bar or
    /// the corner between two; over a bar the content does not hover or take presses (hidden), the content beside it does.
    /// </summary>
    [GameInstalledTheory]
    [InlineData(true, true, 50, 50, false)]   // content
    [InlineData(true, true, 95, 50, true)]    // vertical bar
    [InlineData(true, true, 50, 95, true)]    // horizontal bar
    [InlineData(true, true, 95, 95, true)]    // corner
    [InlineData(true, true, 150, 40, true)]   // outside the viewport
    [InlineData(true, false, 95, 50, true)]   // vertical bar only
    [InlineData(true, false, 50, 95, false)]  // no horizontal bar: the bottom strip is content
    [InlineData(false, true, 95, 50, false)]  // no vertical bar: the right strip is content
    [InlineData(false, true, 50, 95, true)]
    [InlineData(false, false, 95, 50, false)] // no bars at all
    [InlineData(false, false, 50, 95, false)]
    public void HostedInputGuard_WithScrollView_PointerOverAShownBarOrTheCorner_Hidden(bool vertical, bool horizontal, int x, int y, bool hidden)
    {
        ElementBounds viewport = Calculated(0, 0, 100, 100);
        GuiElement view = ModScrollView(Calculated(0, 0, 100, 100), vertical, horizontal);
        GuiElement[] pair = HostedInputGuardPair(viewport, view);
        int offscreen = (int)CrashReproHost.Static(ModType(HostedInputGuardName), "Offscreen")!;

        var press = new MouseEvent(x, y);
        pair[0].OnMouseDown(InputApi, press);
        Assert.Equal(hidden ? offscreen : x, press.X);
        Assert.Equal(hidden ? offscreen : y, press.Y);
        Assert.False(press.Handled);
        pair[1].OnMouseDown(InputApi, press);
        Assert.Equal(x, press.X);
        Assert.Equal(y, press.Y);
        Assert.False(press.Handled);

        var move = new MouseEvent(x, y);
        pair[0].OnMouseMove(InputApi, move); // no button held
        Assert.Equal(hidden ? offscreen : x, move.X);
        pair[1].OnMouseMove(InputApi, move);
        Assert.Equal(x, move.X);
    }

    [GameInstalledFact]
    public void HostedInputGuard_WithHiddenScrollView_BarsNoLongerHide()
    {
        GuiElement view = ModScrollView(Calculated(0, 0, 100, 100), true, true);
        view.GetType().GetProperty("Visible")!.SetValue(view, false);
        GuiElement[] pair = HostedInputGuardPair(Calculated(0, 0, 100, 100), view);
        var press = new MouseEvent(95, 95);
        pair[0].OnMouseDown(InputApi, press);
        Assert.Equal(95, press.X);
        Assert.Equal(95, press.Y);
    }

    [GameInstalledFact]
    public void HostedInputGuard_PressOutsideTheViewport_HiddenFromTheContent_EndRestoresIt_NeverHandled()
    {
        GuiElement[] pair = HostedInputGuardPair(Calculated(0, 0, 100, 100));
        int offscreen = (int)CrashReproHost.Static(ModType(HostedInputGuardName), "Offscreen")!;
        Assert.Equal(-1_000_000, offscreen);

        var press = new MouseEvent(150, 40);
        pair[0].OnMouseDown(InputApi, press);
        Assert.Equal(offscreen, press.X);
        Assert.Equal(offscreen, press.Y);
        Assert.False(press.Handled);
        pair[1].OnMouseDown(InputApi, press); // the end element puts the real position back for the window's own elements
        Assert.Equal(150, press.X);
        Assert.Equal(40, press.Y);
        Assert.False(press.Handled);
    }

    [GameInstalledFact]
    public void HostedInputGuard_PressInsideTheViewport_PassesUnchanged()
    {
        GuiElement[] pair = HostedInputGuardPair(Calculated(0, 0, 100, 100));
        var press = new MouseEvent(50, 40);
        pair[0].OnMouseDown(InputApi, press);
        Assert.Equal(50, press.X);
        Assert.Equal(40, press.Y);
        pair[1].OnMouseDown(InputApi, press);
        Assert.Equal(50, press.X);
        Assert.False(press.Handled);
    }

    [GameInstalledFact]
    public void HostedInputGuard_HoverOutside_Hidden_NextEventRestoresAHiddenOneLeftBehind()
    {
        GuiElement[] pair = HostedInputGuardPair(Calculated(0, 0, 100, 100));
        int offscreen = (int)CrashReproHost.Static(ModType(HostedInputGuardName), "Offscreen")!;

        var move = new MouseEvent(150, 40);
        pair[0].OnMouseMove(InputApi, move); // no button held: hidden
        Assert.Equal(offscreen, move.X);
        // A hosted element handled it, so the end element never ran: the next event restores the first one.
        var next = new MouseEvent(20, 20);
        pair[0].OnMouseMove(InputApi, next);
        Assert.Equal(150, move.X);
        Assert.Equal(40, move.Y);
        Assert.Equal(20, next.X);
        // ... and so does the next frame.
        pair[0].OnMouseMove(InputApi, move);
        Assert.Equal(offscreen, move.X);
        pair[0].RenderInteractiveElements(0.016f);
        Assert.Equal(150, move.X);
    }

    [Fact]
    public void ControlsLibrary_UixScreenBackdrop_DerivesFromUixPassiveElement()
    {
        Assert.True(typeof(BetterUIX.Controls.Controls.UixScreenBackdrop).IsSubclassOf(typeof(UixPassiveElement)));
    }

    [GameInstalledFact]
    public void Sweep_EveryElementWithVanillaPressHandling_IsPassiveOrStaticOnly()
    {

        var offenders = new SortedSet<string>(StringComparer.Ordinal);
        Collect(typeof(UixPassiveElement).Assembly, typeof(UixPassiveElement), offenders);
        Collect(CrashReproHost.Mod, ModPassiveBase, offenders);

        string[] unexpected = offenders.Where(n => !StaticOnlyAllowList.ContainsKey(n)).ToArray();
        string[] stale = StaticOnlyAllowList.Keys.Where(n => !offenders.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        Assert.True(unexpected.Length == 0,
            "These GuiElement subclasses keep vanilla's default OnMouseDownOnElement (marks every press inside handled) and are not "
            + "UixPassiveElement. Derive from UixPassiveElement, or add to the allow-list if only ever added as static "
            + "(AddStaticElement):\n  " + string.Join("\n  ", unexpected));
        Assert.True(stale.Length == 0,
            "Allow-list entries that no longer match a non-passive element with vanilla press handling (renamed, removed, now passive "
            + "or now handling presses): remove them:\n  " + string.Join("\n  ", stale));
    }

    /// <summary>
    /// Non-abstract GuiElement subclasses of <paramref name="assembly"/> whose OnMouseDown and OnMouseDownOnElement are both still
    /// GuiElement's own (no override anywhere below GuiElement) and that are not <paramref name="passiveBase"/>. Not counted:
    /// <list type="bullet">
    /// <item>cells (<see cref="IGuiElementCell"/>): <c>GuiElementCellList</c> drives them through
    /// <c>IGuiElementCell.OnMouseDownOnElement(MouseEvent, int)</c>; no composer walks them as interactive elements;</item>
    /// <item>never-hit elements: <see cref="GuiElement.IsPositionInside"/> overridden below GuiElement and an uninitialised instance
    /// with 10 x 10 bounds handles no press at its corners / centre (GuiElement.OnMouseDown only calls OnMouseDownOnElement when
    /// inside), e.g. <c>UixTooltip</c>, <c>TutorialHudPatch.StyleWatcher</c>.</item>
    /// </list>
    /// </summary>
    private void Collect(Assembly assembly, Type passiveBase, ISet<string> offenders)
    {
        foreach (Type type in LoadableTypes(assembly))
        {
            if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters || !type.IsSubclassOf(typeof(GuiElement))
                || type.IsSubclassOf(passiveBase) || typeof(IGuiElementCell).IsAssignableFrom(type))
            {
                continue;
            }
            if (DeclaredBelowGuiElement(type, nameof(GuiElement.OnMouseDownOnElement), typeof(ICoreClientAPI), typeof(MouseEvent))
                || DeclaredBelowGuiElement(type, nameof(GuiElement.OnMouseDown), typeof(ICoreClientAPI), typeof(MouseEvent)))
            {
                continue;
            }
            if (DeclaredBelowGuiElement(type, nameof(GuiElement.IsPositionInside), typeof(int), typeof(int)) && NeverHandlesAPress(type))
            {
                continue;
            }
            offenders.Add(type.FullName ?? type.Name);
        }
    }

    /// <summary>An uninitialised instance with calculated 10 x 10 bounds at the origin handles no press (false if probing throws).</summary>
    private bool NeverHandlesAPress(Type type)
    {
        try
        {
            var element = (GuiElement)RuntimeHelpers.GetUninitializedObject(type);
            element.Bounds = Calculated(0, 0, 10, 10);
            foreach ((int x, int y) in new[] { (0, 0), (5, 5), (10, 10) })
            {
                var press = new MouseEvent(x, y);
                element.OnMouseDown(capi, press);
                if (press.Handled)
                {
                    return false;
                }
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool DeclaredBelowGuiElement(Type type, string name, params Type[] parameters)
    {
        MethodInfo? method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, parameters, null);
        Assert.NotNull(method);
        return method!.DeclaringType != typeof(GuiElement);
    }

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    [GameInstalledFact]
    public void LoadingText_WithoutOnClick_LeavesThePressUnhandled()
    {
        GuiElementDynamicText text = NewLoadingText();
        Assert.Null(text.OnClick);

        foreach ((int x, int y) in new[] { (0, 0), (50, 50), (100, 100) })
        {
            Assert.True(text.IsPositionInside(x, y));
            var press = new MouseEvent(x, y);
            text.OnMouseDown(capi, press);
            Assert.False(press.Handled, $"LoadingText without OnClick handled the press at ({x}, {y}).");
        }
    }

    [GameInstalledFact]
    public void LoadingText_WithOnClick_HandlesThePressAndInvokesIt()
    {
        GuiElementDynamicText text = NewLoadingText();
        int clicks = 0;
        text.OnClick = () => clicks++;

        var press = new MouseEvent(50, 50);
        text.OnMouseDown(capi, press);

        Assert.True(press.Handled);
        Assert.Equal(1, clicks);

        var outside = new MouseEvent(150, 150);
        text.OnMouseDown(capi, outside);
        Assert.False(outside.Handled);
        Assert.Equal(1, clicks);
    }

    [GameInstalledFact]
    public void LoadingText_IsStillAGuiElementDynamicText()
    {
        Assert.True(ModType("BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingText").IsSubclassOf(typeof(GuiElementDynamicText)));
    }

    /// <summary>The mod's internal LoadingText, uninitialised (its ctor reads the loading screen's scale) with 100 x 100 bounds.</summary>
    private static GuiElementDynamicText NewLoadingText()
    {
        var text = (GuiElementDynamicText)RuntimeHelpers.GetUninitializedObject(ModType("BetterUIX.Vanilla.MainMenu.LoadingScreens.LoadingText"));
        text.Bounds = Calculated(0, 0, 100, 100);
        return text;
    }
}

/// <summary>A do-nothing <see cref="ICoreClientAPI"/> like <see cref="FakeClientApi"/>, except that <c>Input</c> is a do-nothing <see cref="IInputAPI"/>.</summary>
public class InputClientApi : System.Reflection.DispatchProxy
{
    private static readonly IInputAPI Input = Create<IInputAPI, FakeInputApi>();

    public static ICoreClientAPI Create() => Create<ICoreClientAPI, InputClientApi>();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        Type? type = targetMethod?.ReturnType;
        if (type == typeof(IInputAPI))
        {
            return Input;
        }
        return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
    }

    /// <summary>Every member null / default (MouseButton null: no button held).</summary>
    public class FakeInputApi : System.Reflection.DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }
}
