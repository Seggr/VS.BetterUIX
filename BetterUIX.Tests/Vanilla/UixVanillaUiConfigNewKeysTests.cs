using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>The settings-window and stats-drawer switches (<c>ReplaceSettingsWindow</c>, <c>ReplaceCharacterStatsPanel</c>).</summary>
public class UixVanillaUiConfigNewKeysTests
{
    [Fact]
    public void Defaults_On()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceSettingsWindow);
        Assert.True(UixVanillaUiConfig.Default.ReplaceCharacterStatsPanel);
    }

    [Fact]
    public void Keys_NamesAndAppendedLast()
    {
        Assert.Equal("ReplaceSettingsWindow", UixVanillaUiConfigJson.ReplaceSettingsWindowKey);
        Assert.Equal("ReplaceCharacterStatsPanel", UixVanillaUiConfigJson.ReplaceCharacterStatsPanelKey);
        // Appended after the death screen key, in this order (later batches append their keys after them).
        Assert.Equal(new[] { "ReplaceDeathScreen", UixVanillaUiConfigJson.ReplaceCharacterStatsPanelKey, UixVanillaUiConfigJson.ReplaceSettingsWindowKey },
            UixVanillaUiConfigJson.Keys.SkipWhile(k => k != "ReplaceDeathScreen").Take(3));
    }

    [Theory]
    [InlineData("ReplaceSettingsWindow")]
    [InlineData("replacesettingswindow")]
    [InlineData("ReplaceCharacterStatsPanel")]
    [InlineData("REPLACECHARACTERSTATSPANEL")]
    public void IsKnownKey(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Parse_SettingsWindowOff_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceSettingsWindow": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceSettingsWindow = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_StatsPanelOff_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceCharacterStatsPanel": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceCharacterStatsPanel = false }, r.Config);
        Assert.True(r.Config.ReplaceCharacterDialog); // independent of the character dialog switch
    }

    [Fact]
    public void Parse_OldFileWithoutNewKeys_DefaultsOnAndRewrite()
    {
        // A file written before these two keys existed: every other switch present.
        string[] older = UixVanillaUiConfigJson.Keys
            .Where(k => k != UixVanillaUiConfigJson.ReplaceSettingsWindowKey && k != UixVanillaUiConfigJson.ReplaceCharacterStatsPanelKey)
            .ToArray();
        Assert.Equal(UixVanillaUiConfigJson.Keys.Count - 2, older.Length);
        string json = "{ " + string.Join(", ", older.Select(k => $"\"{k}\": true")) + " }";
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.ReplaceSettingsWindow);
        Assert.True(r.Config.ReplaceCharacterStatsPanel);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultWithError()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceSettingsWindow": 3 }""");
        Assert.True(r.Config.ReplaceSettingsWindow);
        Assert.Equal("\"ReplaceSettingsWindow\" must be true or false (got 3); using the default (true).", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_RoundTripsEachNewSwitch()
    {
        var settingsOff = new UixVanillaUiConfig { ReplaceSettingsWindow = false };
        var drawerOff = new UixVanillaUiConfig { ReplaceCharacterStatsPanel = false };
        Assert.Equal(settingsOff, UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(settingsOff)).Config);
        Assert.Equal(drawerOff, UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(drawerOff)).Config);
        Assert.Contains("\"ReplaceSettingsWindow\": false", UixVanillaUiConfigJson.Serialize(settingsOff));
    }

    [Fact]
    public void Equality_DependsOnNewSwitches()
    {
        Assert.NotEqual(UixVanillaUiConfig.Default, new UixVanillaUiConfig { ReplaceSettingsWindow = false });
        Assert.NotEqual(UixVanillaUiConfig.Default, new UixVanillaUiConfig { ReplaceCharacterStatsPanel = false });
        Assert.NotEqual(new UixVanillaUiConfig { ReplaceSettingsWindow = false }, new UixVanillaUiConfig { ReplaceCharacterStatsPanel = false });
    }
}

