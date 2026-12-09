using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Escape on the main menu (main menu round 2): <see cref="UixMainMenuEscape"/> routes (vanilla table, BetterMods / BetterUIX screens
/// that override OnBackPressed), the per-press decision and the vanilla "2" key (text-input code 50) misroute guard.
/// </summary>
public class UixMainMenuEscapeTests
{
    private static readonly string[] HomeScreens =
    {
        "Vintagestory.Client.GuiScreenSingleplayer",
        "Vintagestory.Client.GuiScreenMultiplayer",
        "Vintagestory.Client.NoObf.GuiScreenSettings",
        "Vintagestory.Client.GuiScreenMods",
        "Vintagestory.Client.GuiScreenCredits",
        // The Vintagehosting server dashboard ("Game server"): one screen type for every sub-state, home like its close X.
        "Vintagestory.Client.GuiScreenServerDashboard",
    };

    public static IEnumerable<object[]> BackScreens() => new[]
    {
        new object[] { "Vintagestory.Client.GuiScreenSingleplayerNewWorld", "OnBack" },
        new object[] { "Vintagestory.Client.GuiScreenWorldCustomize", "OnBack" },
        new object[] { "Vintagestory.Client.GuiScreenSingleplayerModify", "OnCancel" },
        new object[] { "Vintagestory.Client.GuiScreenMultiplayerNewServer", "OnBack" },
        new object[] { "Vintagestory.Client.GuiScreenMultiplayerModify", "OnCancel" },
        new object[] { "Vintagestory.Client.NoObf.GuiScreenPublicServers", "OnBack" },
        new object[] { "Vintagestory.Client.NoObf.GuiScreenPublicServerView", "OnBack" },
        new object[] { "Vintagestory.Client.GuiScreenOnlineMods", "OnBack" },
        new object[] { "Vintagestory.Client.GuiScreenMessage", "OnBack" },
    };

    public static IEnumerable<object[]> HomeScreenNames() => HomeScreens.Select(s => new object[] { s });

    // ---------- Constants / table ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(50, UixMainMenuEscape.EscapeKeyCode);
        Assert.Equal("BetterMods.", UixMainMenuEscape.BetterModsNamespacePrefix);
        Assert.Equal("BetterUIX.", UixMainMenuEscape.BetterUixNamespacePrefix);
        Assert.Equal("OnBackPressed", UixMainMenuEscape.BackPressedMethod);
    }

    [Fact]
    public void VanillaRoutes_Exactly15_6Home_9Back()
    {
        IReadOnlyDictionary<string, UixMainMenuEscapeTarget> routes = UixMainMenuEscape.VanillaRoutes;
        Assert.Equal(15, routes.Count);
        Assert.Equal(6, routes.Values.Count(t => t.Route == UixMainMenuEscapeRoute.Home));
        Assert.Equal(9, routes.Values.Count(t => t.Route == UixMainMenuEscapeRoute.Back));
        Assert.All(routes.Values.Where(t => t.Route == UixMainMenuEscapeRoute.Home), t => Assert.Null(t.Method));
        Assert.All(routes.Values.Where(t => t.Route == UixMainMenuEscapeRoute.Back), t => Assert.False(string.IsNullOrEmpty(t.Method)));
    }

    [Fact]
    public void Target_Factories()
    {
        Assert.Equal(new UixMainMenuEscapeTarget(UixMainMenuEscapeRoute.None, null), UixMainMenuEscapeTarget.None);
        Assert.Equal(new UixMainMenuEscapeTarget(UixMainMenuEscapeRoute.Home, null), UixMainMenuEscapeTarget.Home);
        Assert.Equal(new UixMainMenuEscapeTarget(UixMainMenuEscapeRoute.Back, "X"), UixMainMenuEscapeTarget.Back("X"));
    }

    // ---------- Resolve ----------

    [Theory]
    [MemberData(nameof(HomeScreenNames))]
    public void Resolve_SidebarScreens_Home(string type)
    {
        Assert.Equal(UixMainMenuEscapeTarget.Home, UixMainMenuEscape.Resolve(type, false));
        // The vanilla table wins over the override flag.
        Assert.Equal(UixMainMenuEscapeTarget.Home, UixMainMenuEscape.Resolve(type, true));
    }

    [Fact]
    public void Resolve_ServerDashboard_Home()
    {
        const string Dashboard = "Vintagestory.Client.GuiScreenServerDashboard";
        Assert.Equal(UixMainMenuEscapeTarget.Home, UixMainMenuEscape.VanillaRoutes[Dashboard]);
        Assert.Equal(UixMainMenuEscapeTarget.Home, UixMainMenuEscape.Resolve(Dashboard, false));
        Assert.Equal(UixMainMenuEscapeTarget.Home, UixMainMenuEscape.Resolve(Dashboard, true));
    }

    [Theory]
    [MemberData(nameof(BackScreens))]
    public void Resolve_SubScreens_BackThroughTheirOwnHandler(string type, string method)
    {
        Assert.Equal(UixMainMenuEscapeTarget.Back(method), UixMainMenuEscape.Resolve(type, false));
        Assert.Equal(UixMainMenuEscapeTarget.Back(method), UixMainMenuEscape.Resolve(type, true));
    }

    [Theory]
    [InlineData("BetterMods.Gui.GuiScreenModDbBrowser")]
    [InlineData("BetterMods.Gui.GuiScreenConfigEditor")]
    [InlineData("BetterUIX.Vanilla.MainMenu.WorldsWindow.GuiScreenUixWorlds")]
    [InlineData("BetterUIX.Vanilla.MainMenu.SettingsScreen.GuiScreenUixSettings")]
    [InlineData("BetterUIX.Vanilla.MainMenu.WorldsWindow.X")]
    public void Resolve_OwnScreenOverridingBackPressed_BackViaOnBackPressed(string type)
    {
        Assert.Equal(UixMainMenuEscapeTarget.Back("OnBackPressed"), UixMainMenuEscape.Resolve(type, true));
    }

    [Theory]
    [InlineData("BetterMods.Gui.GuiScreenModDbBrowser")]
    [InlineData("BetterUIX.Vanilla.MainMenu.WorldsWindow.GuiScreenUixWorlds")]
    public void Resolve_OwnScreenWithoutOverride_None(string type)
    {
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve(type, false));
    }

    [Theory]
    [InlineData("Vintagestory.Client.GuiScreenConfirmAction")]
    [InlineData("Vintagestory.Client.GuiScreenMainRight")]
    [InlineData("Vintagestory.Client.NoObf.GuiScreenRunningGame")]
    [InlineData("SomeOtherMod.GuiScreenX")]
    [InlineData("BetterUIXy.GuiScreenX")]
    [InlineData("bettermods.Gui.X")]
    public void Resolve_OtherScreens_None_EvenWithOverride(string type)
    {
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve(type, true));
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve(type, false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Resolve_NullOrEmpty_None(string? type)
    {
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve(type, true));
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve(type, false));
    }

    [Fact]
    public void Resolve_IsOrdinal_CaseSensitive()
    {
        Assert.Equal(UixMainMenuEscapeTarget.None, UixMainMenuEscape.Resolve("vintagestory.client.guiscreensingleplayer", false));
    }

    // ---------- HasOwnBackPressedRoute ----------

    [Theory]
    [InlineData("BetterMods.Gui.X", true)]
    [InlineData("BetterUIX.Vanilla.X", true)]
    [InlineData("BetterUIX.", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Vintagestory.X", false)]
    [InlineData("BetterUIXy", false)]
    [InlineData("BetterUIXy.X", false)]
    [InlineData("BetterMods", false)]
    [InlineData("betteruix.X", false)]
    public void HasOwnBackPressedRoute(string? type, bool expected)
    {
        Assert.Equal(expected, UixMainMenuEscape.HasOwnBackPressedRoute(type));
    }

    // ---------- IsMisroutedBackPress (the vanilla "2" key) ----------

    [Theory]
    [InlineData(50, true)] // also the character '2'
    [InlineData(27, false)]
    [InlineData(49, false)]
    [InlineData(51, false)]
    [InlineData(0, false)]
    [InlineData(-50, false)]
    public void IsMisroutedBackPress(int code, bool expected)
    {
        Assert.Equal(expected, UixMainMenuEscape.IsMisroutedBackPress(code));
    }

    [Fact]
    public void IsMisroutedBackPress_IsTheEscapeKeyCode()
    {
        Assert.True(UixMainMenuEscape.IsMisroutedBackPress(UixMainMenuEscape.EscapeKeyCode));
    }

    // ---------- Decide ----------

    private const int Esc = UixMainMenuEscape.EscapeKeyCode;

    [Theory]
    [InlineData(UixMainMenuEscapeRoute.Home)]
    [InlineData(UixMainMenuEscapeRoute.Back)]
    public void Decide_OtherKey_None(UixMainMenuEscapeRoute route)
    {
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(49, false, false, true, true, route));
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(0, false, false, false, false, route));
    }

    [Theory]
    [InlineData(UixMainMenuEscapeRoute.Home)]
    [InlineData(UixMainMenuEscapeRoute.Back)]
    public void Decide_HandledOrRepeat_None(UixMainMenuEscapeRoute route)
    {
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(Esc, true, false, false, false, route));
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(Esc, false, true, false, false, route));
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(Esc, true, true, true, true, route));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Decide_RouteNone_None(bool popup, bool text)
    {
        Assert.Equal(UixMainMenuEscapeAction.None, UixMainMenuEscape.Decide(Esc, false, false, popup, text, UixMainMenuEscapeRoute.None));
    }

    [Theory]
    [InlineData(UixMainMenuEscapeRoute.Home, false)]
    [InlineData(UixMainMenuEscapeRoute.Home, true)]
    [InlineData(UixMainMenuEscapeRoute.Back, false)]
    [InlineData(UixMainMenuEscapeRoute.Back, true)]
    public void Decide_PopupOpen_ClosePopup_EvenWithTextFocused(UixMainMenuEscapeRoute route, bool text)
    {
        Assert.Equal(UixMainMenuEscapeAction.ClosePopup, UixMainMenuEscape.Decide(Esc, false, false, true, text, route));
    }

    [Theory]
    [InlineData(UixMainMenuEscapeRoute.Home)]
    [InlineData(UixMainMenuEscapeRoute.Back)]
    public void Decide_TextFocusedOnly_Unfocus(UixMainMenuEscapeRoute route)
    {
        Assert.Equal(UixMainMenuEscapeAction.Unfocus, UixMainMenuEscape.Decide(Esc, false, false, false, true, route));
    }

    [Theory]
    [InlineData(UixMainMenuEscapeRoute.Home)]
    [InlineData(UixMainMenuEscapeRoute.Back)]
    public void Decide_NothingOpen_Navigate(UixMainMenuEscapeRoute route)
    {
        Assert.Equal(UixMainMenuEscapeAction.Navigate, UixMainMenuEscape.Decide(Esc, false, false, false, false, route));
    }
}
