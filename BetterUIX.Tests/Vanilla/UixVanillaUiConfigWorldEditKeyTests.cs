using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The <c>ReplaceMainMenuWorldEdit</c> switch of <c>betteruix-vanilla.json</c> (audit CF-01: Create New World / Modify World /
/// Customize Playstyle inside the Worlds window, split out of <c>ReplaceMainMenuWorlds</c>; default on, appended last after
/// ShowMovieCredits, a plain replacement key so a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigWorldEditKeyTests
{
    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuWorldEdit);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuWorldEdit);
        Assert.Equal("ReplaceMainMenuWorldEdit", UixVanillaUiConfigJson.ReplaceMainMenuWorldEditKey);
    }

    [Fact]
    public void Keys_Appended_AfterShowMovieCredits_Once_NotInOtherGroups()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // QuickReturnHome and ShowHomeLayerBehindScreens (main menu continuity, 2026-12-08), then the main-menu run 2 keys are
        // appended after it. Merge-stable: ReplaceMainMenuWorldEdit directly follows ShowMovieCredits and precedes QuickReturnHome.
        List<string> list = keys.ToList();
        Assert.True(list.IndexOf("ShowMovieCredits") >= 0, "ShowMovieCredits missing from Keys");
        Assert.Equal(list.IndexOf("ShowMovieCredits") + 1, list.IndexOf("ReplaceMainMenuWorldEdit"));
        Assert.Equal(list.IndexOf("ReplaceMainMenuWorldEdit") + 1, list.IndexOf("QuickReturnHome"));
        Assert.Single(keys, k => string.Equals(k, "ReplaceMainMenuWorldEdit", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("ReplaceMainMenuWorldEdit", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("ReplaceMainMenuWorldEdit", UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain("ReplaceMainMenuWorldEdit", UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuWorldEdit")]
    [InlineData("replacemainmenuworldedit")]
    [InlineData("REPLACEMAINMENUWORLDEDIT")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuWorldEdits")]
    [InlineData("ReplaceMainMenuWorld")]
    [InlineData("ReplaceMainMenuEdit")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuWorldEdit = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"ReplaceMainMenuWorldEdit\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuWorldEdit);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowMovieCredits_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int credits = text.IndexOf("\"ShowMovieCredits\"", StringComparison.Ordinal);
        int edit = text.IndexOf("\"ReplaceMainMenuWorldEdit\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(credits >= 0 && edit > credits && scrollbars > edit, text);
        Assert.Equal(edit, text.LastIndexOf("\"ReplaceMainMenuWorldEdit\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceMainMenuWorldEdit": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuWorldEdit = false }, r.Config);
        Assert.True(r.Config.ReplaceMainMenuWorlds);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""ReplaceMainMenuWorldEdit""\s*:\s*true", string.Empty);
        Assert.DoesNotContain("ReplaceMainMenuWorldEdit", old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuWorldEdit);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains("\"ReplaceMainMenuWorldEdit\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError_NoRewrite()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuWorldEdit = false })
            .Replace("\"ReplaceMainMenuWorldEdit\": false", "\"ReplaceMainMenuWorldEdit\": \"edit\"");
        Assert.Contains("\"ReplaceMainMenuWorldEdit\": \"edit\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenuWorldEdit);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains("ReplaceMainMenuWorldEdit", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuWorldEdit = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuWorldEdit = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuWorldEdit = false }.GetHashCode());
        // Independent of the Worlds switch it was split from.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMainMenuWorlds = false });
    }

    [Fact]
    public void Parse_WorldsKeyAlone_DoesNotSetWorldEdit_ReportedMissing()
    {
        // Prefix safety: ReplaceMainMenuWorlds must not be read as (or shadow) ReplaceMainMenuWorldEdit.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceMainMenuWorlds": false }""");
        Assert.False(r.Config.ReplaceMainMenuWorlds);
        Assert.True(r.Config.ReplaceMainMenuWorldEdit);
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuWorlds = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_BothKeysOpposite_EachReadIndependently()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuWorlds = true, ReplaceMainMenuWorldEdit = false }));
        Assert.True(r.Config.ReplaceMainMenuWorlds);
        Assert.False(r.Config.ReplaceMainMenuWorldEdit);

        r = UixVanillaUiConfigJson.Parse(
            UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuWorlds = false, ReplaceMainMenuWorldEdit = true }));
        Assert.False(r.Config.ReplaceMainMenuWorlds);
        Assert.True(r.Config.ReplaceMainMenuWorldEdit);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }
}
