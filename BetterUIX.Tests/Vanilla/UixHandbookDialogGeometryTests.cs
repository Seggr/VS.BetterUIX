using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// TODO-0429: the SHIPPED mod's <c>UixHandbookDialog.Geometry(theme, listHeight, tabs, showPause)</c> / <c>NavPreferredWidth</c> (internal,
/// shared with the showcase) measure the category list (<c>UixTabs.PreferredVerticalWidth</c>) and the Pause game switch with real Cairo
/// text and size the nav column with <see cref="UixHandbookLayout.NavWidthFor"/>. Runs through the crash-repro host (mod assembly loaded
/// by reflection, native cairo, fake "en" Lang) with the mod's own dark theme; skipped when the game is not installed. Mutates the global
/// GUI scale and Lang, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHandbookDialogGeometryTests
{
    private const string Dialog = "BetterUIX.Vanilla.UixHandbookDialog";

    private static object Theme() => CrashReproHost.Static(CrashReproHost.ModType("BetterUIX.Controls.Theme.UixDefaultTheme"), "Dark")!;

    private static GuiTab[] Tabs(params string[] names)
    {
        var tabs = new GuiTab[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            tabs[i] = new GuiTab { Name = names[i], DataInt = i };
        }
        return tabs;
    }

    /// <summary>The static method <paramref name="name"/> whose parameter types have these names (the mod's own UixTheme type).</summary>
    private static MethodInfo Method(string name, params string[] parameterTypeNames)
    {
        foreach (MethodInfo m in CrashReproHost.ModType(Dialog).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
        {
            string[] actual = Array.ConvertAll(m.GetParameters(), p => p.ParameterType.Name);
            if (m.Name == name && actual.AsSpan().SequenceEqual(parameterTypeNames))
            {
                return m;
            }
        }
        throw new MissingMethodException(Dialog, $"{name}({string.Join(", ", parameterTypeNames)})");
    }

    /// <summary>Geometry(theme, listHeight, tabs, showPause) as (nav width, pause width, window width, search x).</summary>
    private static (float Nav, float Pause, float Width, float SearchX) Geometry(object theme, float listHeight, IReadOnlyList<GuiTab> tabs,
        bool showPause)
    {
        object g = CrashReproHost.Invoke(Method("Geometry", "UixTheme", "Single", "IReadOnlyList`1", "Boolean"), null, new object?[] { theme, listHeight, tabs, showPause })!;
        return (Width(Prop(g, "Nav")), Width(Prop(g, "Pause")), (float)Prop(g, "Width"), (float)Prop(Prop(g, "Search"), "X"));
    }

    private static float NavPreferred(object theme, IReadOnlyList<GuiTab> tabs, bool showPause)
        => (float)CrashReproHost.Invoke(Method("NavPreferredWidth", "IReadOnlyList`1", "Boolean", "UixTheme"), null, new object?[] { tabs, showPause, theme })!;

    private static object Prop(object target, string name) => target.GetType().GetProperty(name)!.GetValue(target)!;

    private static float Width(object rect) => (float)Prop(rect, "Width");

    [GameInstalledFact]
    public void NoTabsNoPause_NotMeasured_DesignNavWidth()
    {
        using var h = new MachineDialogHarness();
        object theme = Theme();
        Assert.Equal(0f, NavPreferred(theme, Array.Empty<GuiTab>(), false));
        (float nav, float pause, float width, float searchX) = Geometry(theme, 500f, Array.Empty<GuiTab>(), false);
        Assert.Equal(UixHandbookLayout.NavWidth, nav);
        Assert.Equal(nav, pause);
        Assert.Equal(UixDialogShellLayout.Padding + nav + UixHandbookLayout.NavGap, searchX);
        Assert.True(width >= 738f, $"window {width}");
    }

    [GameInstalledFact]
    public void VanillaCategories_FitTheDesignColumn_OrGrowItWithinTheMaximum()
    {
        using var h = new MachineDialogHarness();
        object theme = Theme();
        GuiTab[] tabs = Tabs("Tutorials", "Everything", "Guides", "Blocks and Items");
        float preferred = NavPreferred(theme, tabs, false);
        Assert.True(preferred > 0f && float.IsFinite(preferred), $"preferred {preferred}");
        (float nav, float pause, _, float searchX) = Geometry(theme, 500f, tabs, false);
        Assert.Equal(UixHandbookLayout.NavWidthFor(preferred), nav);
        Assert.Equal(nav, pause);
        Assert.InRange(nav, UixHandbookLayout.NavWidth, UixHandbookLayout.NavMaxWidth);
        Assert.Equal(MathF.Floor(nav), nav); // whole units
        Assert.Equal(UixDialogShellLayout.Padding + nav + UixHandbookLayout.NavGap, searchX);
    }

    [GameInstalledFact]
    public void VeryLongCategory_CappedAtNavMaxWidth_WindowGrowsByTheDifference()
    {
        using var h = new MachineDialogHarness();
        object theme = Theme();
        GuiTab[] shortTabs = Tabs("A");
        GuiTab[] longTabs = Tabs("A", new string('W', 80));
        Assert.True(NavPreferred(theme, longTabs, false) > UixHandbookLayout.NavMaxWidth);

        (float shortNav, _, float shortWidth, _) = Geometry(theme, 500f, shortTabs, false);
        (float longNav, float longPause, float longWidth, _) = Geometry(theme, 500f, longTabs, false);
        Assert.Equal(UixHandbookLayout.NavWidth, shortNav);
        Assert.Equal(UixHandbookLayout.NavMaxWidth, longNav);
        Assert.Equal(longNav, longPause);
        Assert.Equal(shortWidth + (UixHandbookLayout.NavMaxWidth - UixHandbookLayout.NavWidth), longWidth);
    }

    [GameInstalledFact]
    public void PauseSwitch_CountsOnlyWhenShown_AndNeverShrinksTheColumn()
    {
        using var h = new MachineDialogHarness();
        object theme = Theme();
        GuiTab[] tabs = Tabs("A");
        float withoutPause = NavPreferred(theme, tabs, false);
        float withPause = NavPreferred(theme, tabs, true);
        Assert.True(withPause >= withoutPause, $"{withPause} < {withoutPause}");
        float pauseOnly = NavPreferred(theme, Array.Empty<GuiTab>(), true);
        Assert.True(pauseOnly > 0f, "the Pause game switch with its label must be measured");
        Assert.Equal(Math.Max(withoutPause, pauseOnly), withPause);
        Assert.Equal(UixHandbookLayout.NavWidthFor(withPause), Geometry(theme, 500f, tabs, true).Nav);
    }
}
