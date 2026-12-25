using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main menu round 2 switches of <see cref="UixVanillaUiConfig"/>: <c>ReplaceMainMenuWorlds</c>, <c>ReplaceMainMenuSettings</c> and
/// <c>RestyleBetterModsScreen</c> (default on, appended last to <see cref="UixVanillaUiConfigJson.Keys"/> after <c>ReplaceMainMenu</c>).
/// </summary>
public class UixVanillaUiConfigMainMenuRound2KeysTests
{
    // RestyleLoadingScreens (world loading screens, main-menu gate) follows the round 2 keys and shares their behaviour.
    private static readonly string[] Round2Keys =
        { "ReplaceMainMenuWorlds", "ReplaceMainMenuSettings", "RestyleBetterModsScreen", "RestyleLoadingScreens" };

    public static IEnumerable<object[]> KeyNames() => Round2Keys.Select(k => new object[] { k });

    private static UixVanillaUiConfig With(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "ReplaceMainMenuWorlds" => c with { ReplaceMainMenuWorlds = value },
        "ReplaceMainMenuSettings" => c with { ReplaceMainMenuSettings = value },
        "RestyleBetterModsScreen" => c with { RestyleBetterModsScreen = value },
        "RestyleLoadingScreens" => c with { RestyleLoadingScreens = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static bool Get(UixVanillaUiConfig c, string key) => key switch
    {
        "ReplaceMainMenuWorlds" => c.ReplaceMainMenuWorlds,
        "ReplaceMainMenuSettings" => c.ReplaceMainMenuSettings,
        "RestyleBetterModsScreen" => c.RestyleBetterModsScreen,
        "RestyleLoadingScreens" => c.RestyleLoadingScreens,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    [Fact]
    public void Defaults_On_KeyConstants()
    {
        UixVanillaUiConfig d = UixVanillaUiConfig.Default;
        Assert.True(d.ReplaceMainMenuWorlds);
        Assert.True(d.ReplaceMainMenuSettings);
        Assert.True(d.RestyleBetterModsScreen);
        Assert.True(d.RestyleLoadingScreens);
        Assert.True(new UixVanillaUiConfig().RestyleLoadingScreens);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuWorlds);
        Assert.Equal("ReplaceMainMenuWorlds", UixVanillaUiConfigJson.ReplaceMainMenuWorldsKey);
        Assert.Equal("ReplaceMainMenuSettings", UixVanillaUiConfigJson.ReplaceMainMenuSettingsKey);
        Assert.Equal("RestyleBetterModsScreen", UixVanillaUiConfigJson.RestyleBetterModsScreenKey);
        Assert.Equal("RestyleLoadingScreens", UixVanillaUiConfigJson.RestyleLoadingScreensKey);
    }

    [Fact]
    public void Keys_Appended_InOrder_AfterReplaceMainMenu()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // RestylePauseMenu (in-game pause menu), then CustomizePlaystyleAsDialog, then ShowMovieCredits, then ReplaceMainMenuWorldEdit
        // (audit CF-01), then QuickReturnHome and ShowHomeLayerBehindScreens (main menu continuity, 2026-12-08) are appended after the
        // round 2 keys, then the main-menu run 2 keys (ReplaceMainMenuConfirm, ReplaceMainMenuMessage, ReplaceMainMenuModDownloads,
        // ReplaceMainMenuLoginUpdate, ReplaceMainMenuServerDashboard, RestyleMainMenuDevLog), then SkinEvenBetterHandbook (EvenBetterHandbook
        // skin), then RestyleBetterModsIconButtons (BetterMods icon card buttons), then the eleven
        // RestyleBetterMods... window keys (approved 2026-12-24). Merge-stable: the chain from
        // ReplaceMainMenu in order (neighbours, not distances from the end).
        string[] chain = new[] { "ReplaceMainMenu" }.Concat(Round2Keys).Concat(new[]
        {
            "RestylePauseMenu", "CustomizePlaystyleAsDialog", "ShowMovieCredits", "ReplaceMainMenuWorldEdit", "QuickReturnHome",
            "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm", "ReplaceMainMenuMessage", "ReplaceMainMenuModDownloads",
            "ReplaceMainMenuLoginUpdate", "ReplaceMainMenuServerDashboard", "RestyleMainMenuDevLog", "SkinEvenBetterHandbook",
            "RestyleBetterModsIconButtons", "RestyleBetterModsLicense", "RestyleBetterModsInstallQueue", "RestyleBetterModsLog",
            "RestyleBetterModsProgress", "RestyleBetterModsToasts", "RestyleBetterModsLicenseDialog", "RestyleBetterModsOpenPageDialog",
            "RestyleBetterModsPerformanceDialog", "RestyleBetterModsProfilesDialog", "RestyleBetterModsBrowserDialog",
            "RestyleBetterModsConfigDialog",
        }).ToArray();
        Assert.Equal(chain, keys.SkipWhile(k => k != "ReplaceMainMenu").Take(chain.Length));
        Assert.Equal(58, keys.Count);
        foreach (string key in Round2Keys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
        }
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"));
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void EqualityAndHash_DifferPerKey(string key)
    {
        UixVanillaUiConfig off = With(UixVanillaUiConfig.Default, key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, With(UixVanillaUiConfig.Default, key, false));
        Assert.Equal(off.GetHashCode(), With(UixVanillaUiConfig.Default, key, false).GetHashCode());
        foreach (string other in Round2Keys.Where(k => k != key))
        {
            Assert.NotEqual(off, With(UixVanillaUiConfig.Default, other, false));
        }
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt(string key)
    {
        UixVanillaUiConfig allOff = Round2Keys.Aggregate(UixVanillaUiConfig.Default, (c, k) => With(c, k, false));
        string full = UixVanillaUiConfigJson.Serialize(allOff);
        string old = Regex.Replace(full, $@",?\s*""{key}""\s*:\s*false", string.Empty);
        Assert.DoesNotContain($"\"{key}\"", old);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.Equal(With(allOff, key, true), r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void Parse_FileWithoutAnyRound2Key_AllDefaultOn_NeedsRewrite()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false, ReplaceHotbar = false });
        string old = full;
        foreach (string key in Round2Keys)
        {
            old = Regex.Replace(old, $@",?\s*""{key}""\s*:\s*true", string.Empty);
        }
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.False(r.Config.ReplaceHotbar);
        Assert.All(Round2Keys, k => Assert.True(Get(r.Config, k)));
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void SerializeParse_RoundTrip_EachKeyOff(string key)
    {
        UixVanillaUiConfig config = With(UixVanillaUiConfig.Default, key, false);
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{key}\": false", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.False(Get(r.Config, key));
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenInOrder_AfterReplaceMainMenu_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int previous = text.IndexOf("\"ReplaceMainMenu\"", StringComparison.Ordinal);
        Assert.True(previous >= 0, text);
        foreach (string key in Round2Keys)
        {
            int at = text.IndexOf($"\"{key}\"", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order:\n{text}");
            previous = at;
        }
        foreach (string restyle in UixVanillaUiConfigJson.RestyleKeys)
        {
            Assert.True(text.IndexOf($"\"{restyle}\"", StringComparison.Ordinal) > previous, $"{restyle} before the round 2 keys:\n{text}");
        }
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_InvalidValue_DefaultOnWithOneError(string key)
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default).Replace($"\"{key}\": true", $"\"{key}\": 1");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(Get(r.Config, key));
        Assert.False(r.NeedsRewrite);
        Assert.Equal($"\"{key}\" must be true or false (got 1); using the default (true).", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_LenientString_ReadWithWarning(string key)
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default).Replace($"\"{key}\": true", $"\"{key}\": \"false\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.False(Get(r.Config, key));
        Assert.Contains(key, Assert.Single(r.Warnings));
    }

    [Fact]
    public void ReplaceMainMenuKey_NotConfusedWithPrefixedKeys()
    {
        // "ReplaceMainMenuWorlds" / "ReplaceMainMenuSettings" start with "ReplaceMainMenu": each must be read as its own key.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false }));
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.Config.ReplaceMainMenuWorlds);
        Assert.True(r.Config.ReplaceMainMenuSettings);
        Assert.Empty(r.Warnings);
    }
}
