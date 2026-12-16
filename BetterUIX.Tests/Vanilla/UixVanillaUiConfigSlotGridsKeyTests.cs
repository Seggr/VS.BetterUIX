using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The global slot grid restyle switch <c>RestyleSlotGrids</c> (default on): a <see cref="UixVanillaUiConfigJson.RestyleKeys"/> member
/// appended right after <c>RestyleTextInputs</c>, with the restyle group's <see cref="UixVanillaUiConfigResult.MissingRestyleKeys"/>
/// rewrite flag; read, written, compared and hashed like the other switches.
/// </summary>
public class UixVanillaUiConfigSlotGridsKeyTests
{
    private const string Key = "RestyleSlotGrids";

    private static string WithoutKey(UixVanillaUiConfig config)
    {
        string text = UixVanillaUiConfigJson.Serialize(config);
        string json = Regex.Replace(text, @"\s*""RestyleSlotGrids"": (true|false),?", "");
        Assert.DoesNotContain(Key, json);
        return json;
    }

    [Fact]
    public void Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleSlotGrids);
        Assert.True(new UixVanillaUiConfig().RestyleSlotGrids);
    }

    [Fact]
    public void Key_Name_InRestyleGroup_RightAfterTextInputs()
    {
        Assert.Equal(Key, UixVanillaUiConfigJson.RestyleSlotGridsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleSlotGrids), UixVanillaUiConfigJson.RestyleSlotGridsKey);
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        Assert.Single(keys, k => k == Key);
        int at = keys.ToList().IndexOf(Key);
        Assert.Equal(UixVanillaUiConfigJson.RestyleTextInputsKey, keys[at - 1]);
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor(Key);
    }

    [Fact]
    public void Key_NotInAnyOtherGroup()
    {
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModWorkaroundKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("RestyleSlotGrids")]
    [InlineData("restyleslotgrids")]
    [InlineData("RESTYLESLOTGRIDS")]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("RestyleSlotGrid")]
    [InlineData("RestyleSlotGridss")]
    [InlineData(" RestyleSlotGrids")]
    public void IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void EqualityAndHash_IncludeTheSwitch()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleSlotGrids = false };
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { RestyleSlotGrids = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { RestyleSlotGrids = true });
        // Independent of its neighbours (the slot tint restyle in particular).
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { RestyleSlotTints = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { RestyleTextInputs = false });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips_NoFlags(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleSlotGrids = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.RestyleSlotGrids);
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Serialize_RightAfterTextInputs()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleSlotGrids = false });
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int inputs = Array.FindIndex(lines, l => l.StartsWith($"\"{UixVanillaUiConfigJson.RestyleTextInputsKey}\"", StringComparison.Ordinal));
        Assert.True(inputs >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{Key}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{Key}\": false", lines[inputs + 1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingKey_DefaultsTrue_SetsMissingRestyleKeysOnly(bool othersOff)
    {
        UixVanillaUiConfig source = othersOff
            ? UixVanillaUiConfig.Default with { RestyleSlotTints = false, RestyleTextInputs = false }
            : UixVanillaUiConfig.Default;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(WithoutKey(source with { RestyleSlotGrids = false }));
        Assert.True(r.Config.RestyleSlotGrids);
        Assert.Equal(source, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(WithoutKey(UixVanillaUiConfig.Default));
        Assert.True(partial.MissingRestyleKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingRestyleKeys);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        string json = Regex.Replace(text, @"""RestyleSlotGrids"": true", $"\"{Key}\": {raw}");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestyleSlotGrids);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingRestyleKeys); // present but invalid is not missing
        Assert.Contains(Key, Assert.Single(r.Errors));
    }

    [Fact]
    public void OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "restyleslotgrids": false }""");
        Assert.Equal(new UixVanillaUiConfig { RestyleSlotGrids = false }, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }
}
