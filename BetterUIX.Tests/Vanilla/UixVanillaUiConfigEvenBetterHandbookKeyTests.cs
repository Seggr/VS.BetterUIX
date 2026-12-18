using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The <c>SkinEvenBetterHandbook</c> switch of <c>betteruix-vanilla.json</c> (EvenBetterHandbook skin): default on, appended last after
/// RestyleMainMenuDevLog, a plain replacement key (a missing one requests a rewrite), not in the restyle / HUD / mod API groups, and
/// mirrored in the playground's <c>VANILLA_UI_SWITCHES</c>.
/// </summary>
public class UixVanillaUiConfigEvenBetterHandbookKeyTests
{
    private const string Key = "SkinEvenBetterHandbook";

    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.SkinEvenBetterHandbook);
        Assert.True(new UixVanillaUiConfig().SkinEvenBetterHandbook);
        Assert.Equal(Key, UixVanillaUiConfigJson.SkinEvenBetterHandbookKey);
        Assert.Equal(nameof(UixVanillaUiConfig.SkinEvenBetterHandbook), UixVanillaUiConfigJson.SkinEvenBetterHandbookKey);
    }

    [Fact]
    public void Keys_AfterRestyleMainMenuDevLog_Once_NotInOtherGroups()
    {
        // Merge-stable: only the predecessor is pinned, never the distance from the end.
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        Assert.True(keys.IndexOf("RestyleMainMenuDevLog") >= 0, "RestyleMainMenuDevLog missing from Keys");
        Assert.Equal(keys.IndexOf("RestyleMainMenuDevLog") + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("SkinEvenBetterHandbook")]
    [InlineData("skinevenbetterhandbook")]
    [InlineData("SKINEVENBETTERHANDBOOK")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("SkinEvenBetterHandbooks")]
    [InlineData("SkinEvenBetterHandbok")]
    [InlineData("SkinEvenBetterHandbookEnabled")]
    [InlineData("EvenBetterHandbook")]
    [InlineData("SkinHandbook")]
    [InlineData("EnableLuceneHandbook")] // the removed prototype key is unknown again
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { SkinEvenBetterHandbook = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.SkinEvenBetterHandbook);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public void Parse_OnlyThatSwitch(string json, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{Key}}": {{json}} }""");
        Assert.Equal(expected, r.Config.SkinEvenBetterHandbook);
        Assert.Equal(UixVanillaUiConfig.Default with { SkinEvenBetterHandbook = expected }, r.Config);
    }

    [Fact]
    public void Serialize_WrittenAfterRestyleMainMenuDevLog_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int devLog = text.IndexOf("\"RestyleMainMenuDevLog\"", StringComparison.Ordinal);
        int skin = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(devLog >= 0 && skin > devLog && scrollbars > skin, text);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + Key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.SkinEvenBetterHandbook);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultsOnWithOneError()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{Key}}": "ebh" }""");
        Assert.True(r.Config.SkinEvenBetterHandbook);
        Assert.Contains(Key, Assert.Single(r.Errors));
    }

    [Fact]
    public void Parse_FileWithTheRemovedLuceneKey_WarnsUnknown_AddsTheSkinKeyOnRewrite()
    {
        // A file written by the Lucene handbook prototype: EnableLuceneHandbook sat where SkinEvenBetterHandbook sits now.
        string current = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = current.Replace($"\"{Key}\": true", "\"EnableLuceneHandbook\": false", StringComparison.Ordinal);
        Assert.Contains("EnableLuceneHandbook", old);
        Assert.DoesNotContain(Key, old);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.Equal(UixVanillaUiConfig.Default with { ReplaceMainMenu = false }, r.Config); // the old value does not carry over
        Assert.True(r.NeedsRewrite);
        Assert.Contains("EnableLuceneHandbook", Assert.Single(r.Warnings));
        Assert.Empty(r.Errors);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        Assert.DoesNotContain("EnableLuceneHandbook", rewritten);
    }

    [Fact]
    public void Off_LeavesEveryOtherSwitchOn()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { SkinEvenBetterHandbook = false });
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(UixVanillaUiConfig.Default with { SkinEvenBetterHandbook = false }, r.Config);
        Assert.True(r.Config.ReplaceHandbookDialog); // the vanilla handbook replacement is a separate switch
        Assert.True(r.Config.RestyleMainMenuDevLog);
    }

    [Fact]
    public void EqualityAndHash_IncludeKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { SkinEvenBetterHandbook = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.Equal(off, new UixVanillaUiConfig { SkinEvenBetterHandbook = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { SkinEvenBetterHandbook = false }.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default.GetHashCode(), new UixVanillaUiConfig { SkinEvenBetterHandbook = true }.GetHashCode());
    }

    [Fact]
    public void Playground_VanillaUiSwitches_ListsItLast_DefaultTrue()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js", "inventory.js");
        Assert.True(File.Exists(path), $"Missing playground/js/inventory.js at '{path}'.");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+VANILLA_UI_SWITCHES\s*=\s*\{(?<body>[^{}]*)\}");
        Assert.True(m.Success, "VANILLA_UI_SWITCHES not found in playground/js/inventory.js.");
        string[] keys = Regex.Matches(m.Groups["body"].Value, @"(?m)^\s*(?<k>[A-Za-z]\w*)\s*:\s*(?<v>true|false)")
            .Select(x => x.Groups["k"].Value + "=" + x.Groups["v"].Value).ToArray();
        Assert.Equal(new[] { "restyleMainMenuDevLog=true", "skinEvenBetterHandbook=true" },
            keys.SkipWhile(k => k != "restyleMainMenuDevLog=true").Take(2));
        Assert.Single(keys, k => k.StartsWith("skinEvenBetterHandbook=", StringComparison.Ordinal));
    }
}
