using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure rules of the restyled Vintagehosting server dashboard (<see cref="UixServerDashboardStyles"/>): the per-screen / per-key button
/// variant, the label-size token, the shared compact close X and the vanilla constants the in-place repaint keys on.
/// </summary>
public class UixServerDashboardStylesTests
{
    private const string S = UixServerDashboardStyles.ScreenSettings;

    [Theory]
    // Join Server is always the primary action.
    [InlineData("dashboard", "joinButton", UixButtonVariant.Primary)]
    [InlineData(null, "joinButton", UixButtonVariant.Primary)]
    // Destructive actions are Danger on every screen.
    [InlineData("dashboard", "deleteButton", UixButtonVariant.Danger)]
    [InlineData("settings", "deleteButton", UixButtonVariant.Danger)]
    [InlineData(null, "deleteButton", UixButtonVariant.Danger)]
    [InlineData("dashboard", "deleteallButton", UixButtonVariant.Danger)]
    [InlineData("settings", "deleteallButton", UixButtonVariant.Danger)]
    [InlineData(null, "deleteallButton", UixButtonVariant.Danger)]
    [InlineData("dashboard", "killButton", UixButtonVariant.Danger)]
    [InlineData("expired", "killButton", UixButtonVariant.Danger)]
    // Server settings swap the keys: cancelButton is its Save (Primary), saveButton its Cancel (Secondary).
    [InlineData("settings", "cancelButton", UixButtonVariant.Primary)]
    [InlineData("settings", "saveButton", UixButtonVariant.Secondary)]
    // Region / version pickers: saveButton is the Confirm.
    [InlineData("selectregion", "saveButton", UixButtonVariant.Primary)]
    [InlineData("selectversion", "saveButton", UixButtonVariant.Primary)]
    [InlineData("selectregion", "cancelButton", UixButtonVariant.Secondary)]
    [InlineData("selectversion", "cancelButton", UixButtonVariant.Secondary)]
    // Expired screen: both download actions primary, the menu button secondary.
    [InlineData("expired", "requestDlExpired", UixButtonVariant.Primary)]
    [InlineData("expired", "worldDownloadButton", UixButtonVariant.Primary)]
    [InlineData("expired", "menuButton", UixButtonVariant.Secondary)]
    // The same keys elsewhere fall back to Secondary.
    [InlineData("dashboard", "worldDownloadButton", UixButtonVariant.Secondary)]
    [InlineData(null, "requestDlExpired", UixButtonVariant.Secondary)]
    [InlineData("dashboard", "saveButton", UixButtonVariant.Secondary)]
    [InlineData("dashboard", "cancelButton", UixButtonVariant.Secondary)]
    [InlineData(null, "saveButton", UixButtonVariant.Secondary)]
    [InlineData(null, "cancelButton", UixButtonVariant.Secondary)]
    // Everything else Secondary.
    [InlineData("dashboard", "startButton", UixButtonVariant.Secondary)]
    [InlineData("dashboard", "stopButton", UixButtonVariant.Secondary)]
    [InlineData("dashboard", "serverConfigButton", UixButtonVariant.Secondary)]
    [InlineData("logscreen", "backButton", UixButtonVariant.Secondary)]
    [InlineData("settings", null, UixButtonVariant.Secondary)]
    [InlineData(null, null, UixButtonVariant.Secondary)]
    [InlineData("", "", UixButtonVariant.Secondary)]
    public void ButtonVariant_PerScreenAndKey(string? screen, string? key, UixButtonVariant expected)
        => Assert.Equal(expected, UixServerDashboardStyles.ButtonVariant(screen, key));

    [Theory]
    [InlineData("JoinButton")]
    [InlineData("DELETEBUTTON")]
    [InlineData("killbutton ")]
    public void ButtonVariant_KeysAreOrdinal_CaseAndSpaceSensitive(string key)
        => Assert.Equal(UixButtonVariant.Secondary, UixServerDashboardStyles.ButtonVariant("dashboard", key));

    [Fact]
    public void ButtonVariant_SettingsScreenConst_SwapsKeys()
    {
        Assert.Equal(UixButtonVariant.Primary, UixServerDashboardStyles.ButtonVariant(S, UixServerDashboardStyles.CancelKey));
        Assert.Equal(UixButtonVariant.Secondary, UixServerDashboardStyles.ButtonVariant(S, UixServerDashboardStyles.SaveKey));
    }

    [Fact]
    public void ButtonVariant_CloseKey_Secondary_OnEveryScreen()
    {
        foreach (string screen in ScreenConsts())
        {
            Assert.Equal(UixButtonVariant.Secondary, UixServerDashboardStyles.ButtonVariant(screen, UixServerDashboardStyles.CloseKey));
        }
    }

    [Theory]
    [InlineData(24.0, UixButtonSize.Lg)]
    [InlineData(20.0, UixButtonSize.Lg)]
    [InlineData(100.0, UixButtonSize.Lg)]
    [InlineData(19.99, UixButtonSize.Md)]
    [InlineData(16.0, UixButtonSize.Md)]
    [InlineData(0.0, UixButtonSize.Md)]
    [InlineData(-24.0, UixButtonSize.Md)]
    [InlineData(double.NaN, UixButtonSize.Md)]
    [InlineData(double.PositiveInfinity, UixButtonSize.Md)]
    [InlineData(double.NegativeInfinity, UixButtonSize.Md)]
    public void ButtonSize_LargeAtOrAboveThreshold_ElseMd(double fontSize, UixButtonSize expected)
        => Assert.Equal(expected, UixServerDashboardStyles.ButtonSize(fontSize));

    [Fact]
    public void CloseRect_IsTheSharedWindowClose()
    {
        UixRect r = UixServerDashboardStyles.CloseRect(690);
        Assert.Equal(UixModManagerLayout.WindowCloseRect(690), r);
        Assert.Equal(new UixRect(662, 4, 20, 20), r);
        Assert.Equal(20f, r.Width);
        Assert.Equal(20f, r.Height);
        Assert.True(r.Right <= 690f, $"Right {r.Right}");
        Assert.True(r.Y >= 0f, $"Y {r.Y}");
        Assert.Equal(28f, 690f - r.X);
    }

    [Theory]
    [InlineData(650)]
    [InlineData(400)]
    [InlineData(920)]
    public void CloseRect_MatchesWindowCloseRect_AtOtherWidths(double width)
    {
        UixRect r = UixServerDashboardStyles.CloseRect(width);
        Assert.Equal(UixModManagerLayout.WindowCloseRect(width), r);
        Assert.True(r.Right <= width && r.Y >= 0, r.ToString());
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal("mainmenu-servercontrol-dashboard", UixServerDashboardStyles.DialogCode);
        Assert.Equal("card", UixServerDashboardStyles.FrameClass);
        Assert.Equal(UixCardStyles.DefaultClass, UixServerDashboardStyles.FrameClass);
        Assert.Equal("betteruix-dashboard-close", UixServerDashboardStyles.CloseKey);
        Assert.Equal(20.0, UixServerDashboardStyles.LargeLabelThreshold);
        Assert.Equal(4f, UixServerDashboardStyles.LabelInset);

        Assert.Equal("loading", UixServerDashboardStyles.ScreenLoading);
        Assert.Equal("selectregion", UixServerDashboardStyles.ScreenSelectRegion);
        Assert.Equal("selectversion", UixServerDashboardStyles.ScreenSelectVersion);
        Assert.Equal("settings", UixServerDashboardStyles.ScreenSettings);
        Assert.Equal("dashboard", UixServerDashboardStyles.ScreenDashboard);
        Assert.Equal("expired", UixServerDashboardStyles.ScreenExpired);
        Assert.Equal("logscreen", UixServerDashboardStyles.ScreenLog);

        Assert.Equal("joinButton", UixServerDashboardStyles.JoinKey);
        Assert.Equal("startButton", UixServerDashboardStyles.StartKey);
        Assert.Equal("stopButton", UixServerDashboardStyles.StopKey);
        Assert.Equal("killButton", UixServerDashboardStyles.KillKey);
        Assert.Equal("saveButton", UixServerDashboardStyles.SaveKey);
        Assert.Equal("cancelButton", UixServerDashboardStyles.CancelKey);
        Assert.Equal("deleteButton", UixServerDashboardStyles.DeleteSavesKey);
        Assert.Equal("deleteallButton", UixServerDashboardStyles.DeleteAllKey);
        Assert.Equal("requestDlExpired", UixServerDashboardStyles.RequestDownloadExpiredKey);
        Assert.Equal("worldDownloadButton", UixServerDashboardStyles.DownloadWorldKey);
        Assert.Equal("menuButton", UixServerDashboardStyles.MainMenuKey);
    }

    [Fact]
    public void CloseKey_DiffersFromEveryVanillaKeyAndTheDialogCode()
    {
        List<string> vanillaKeys = KeyConsts().Where(kv => kv.Key != nameof(UixServerDashboardStyles.CloseKey)).Select(kv => kv.Value).ToList();
        Assert.Equal(11, vanillaKeys.Count);
        Assert.Equal(vanillaKeys.Count, vanillaKeys.Distinct(StringComparer.Ordinal).Count());
        foreach (string key in vanillaKeys)
        {
            Assert.NotEqual(UixServerDashboardStyles.CloseKey, key, StringComparer.OrdinalIgnoreCase);
        }
        Assert.NotEqual(UixServerDashboardStyles.DialogCode, UixServerDashboardStyles.CloseKey);
        Assert.StartsWith("betteruix-", UixServerDashboardStyles.CloseKey, StringComparison.Ordinal);
    }

    [Fact]
    public void ScreenConstants_Distinct()
    {
        List<string> screens = ScreenConsts().ToList();
        Assert.Equal(7, screens.Count);
        Assert.Equal(screens.Count, screens.Distinct(StringComparer.Ordinal).Count());
    }

    private static IEnumerable<KeyValuePair<string, string>> KeyConsts()
        => typeof(UixServerDashboardStyles).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string) && f.Name.EndsWith("Key", StringComparison.Ordinal))
            .Select(f => new KeyValuePair<string, string>(f.Name, (string)f.GetRawConstantValue()!));

    private static IEnumerable<string> ScreenConsts()
        => typeof(UixServerDashboardStyles).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string) && f.Name.StartsWith("Screen", StringComparison.Ordinal))
            .Select(f => (string)f.GetRawConstantValue()!);
}

/// <summary>
/// The <c>ReplaceMainMenuServerDashboard</c> switch of <c>betteruix-vanilla.json</c> (the Vintagehosting server dashboard repainted in
/// place; default on, appended last after ShowHomeLayerBehindScreens, a plain replacement key so a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigServerDashboardKeyTests
{
    private const string Key = "ReplaceMainMenuServerDashboard";

    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuServerDashboard);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuServerDashboard);
        Assert.Equal(Key, UixVanillaUiConfigJson.ReplaceMainMenuServerDashboardKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceMainMenuServerDashboard), UixVanillaUiConfigJson.ReplaceMainMenuServerDashboardKey);
    }

    [Fact]
    public void Keys_AfterReplaceMainMenuLoginUpdate_Once_NotInOtherGroups()
    {
        // Merge-stable (main-menu run 2 append order): only the predecessor is pinned, never the distance from the end.
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        Assert.True(keys.IndexOf("ReplaceMainMenuLoginUpdate") >= 0, "ReplaceMainMenuLoginUpdate missing from Keys");
        Assert.Equal(keys.IndexOf("ReplaceMainMenuLoginUpdate") + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuServerDashboard")]
    [InlineData("replacemainmenuserverdashboard")]
    [InlineData("REPLACEMAINMENUSERVERDASHBOARD")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuServerDashboards")]
    [InlineData("ReplaceServerDashboard")]
    [InlineData("ReplaceMainMenuServer")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuServerDashboard = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuServerDashboard);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleScrollbars()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int dashboard = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && dashboard > layer && scrollbars > dashboard, text);
        Assert.Equal(dashboard, text.LastIndexOf($"\"{Key}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{Key}}": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuServerDashboard = false }, r.Config);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""ReplaceMainMenuServerDashboard""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuServerDashboard);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError_NoRewrite()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuServerDashboard = false })
            .Replace($"\"{Key}\": false", $"\"{Key}\": \"host\"");
        Assert.Contains($"\"{Key}\": \"host\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenuServerDashboard);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(Key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuServerDashboard = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuServerDashboard = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuServerDashboard = false }.GetHashCode());
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ShowHomeLayerBehindScreens = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
    }

    [Fact]
    public void Playground_VanillaUiSwitches_FollowsLoginUpdate_DefaultTrue()
    {
        string path = Path.Combine(BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js", "inventory.js");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+VANILLA_UI_SWITCHES\s*=\s*\{(?<body>[^{}]*)\}");
        Assert.True(m.Success, "VANILLA_UI_SWITCHES not found in playground/js/inventory.js.");
        string[] keys = Regex.Matches(m.Groups["body"].Value, @"(?m)^\s*(?<k>[A-Za-z]\w*)\s*:\s*(?<v>true|false)")
            .Select(x => x.Groups["k"].Value + "=" + x.Groups["v"].Value).ToArray();
        // Merge-stable: the predecessor in key order, not the distance from the end.
        int previous = Array.IndexOf(keys, "replaceMainMenuLoginUpdate=true");
        Assert.True(previous >= 0, string.Join(", ", keys));
        Assert.Equal(previous + 1, Array.IndexOf(keys, "replaceMainMenuServerDashboard=true"));
        Assert.Single(keys, k => k.StartsWith("replaceMainMenuServerDashboard=", StringComparison.Ordinal));
    }
}
