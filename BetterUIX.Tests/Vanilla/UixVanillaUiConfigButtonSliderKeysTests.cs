using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The <c>RestyleTextButtons</c> and <c>RestyleSliders</c> switches of <c>betteruix-vanilla.json</c> (TODO-0127: global tier B restyle
/// of vanilla text buttons and sliders; default on, appended to <see cref="UixVanillaUiConfigJson.RestyleKeys"/> after
/// HideVanillaFocusOverlay (in the append-order table), so a missing one sets <see cref="UixVanillaUiConfigResult.MissingRestyleKeys"/>, not NeedsRewrite).
/// </summary>
public class UixVanillaUiConfigButtonSliderKeysTests
{
    private static readonly string[] Names = { "RestyleTextButtons", "RestyleSliders" };

    public static IEnumerable<object[]> KeyNames() => Names.Select(k => new object[] { k });

    public static IEnumerable<object[]> KeyValues() => Names.SelectMany(k => new[] { new object[] { k, true }, new object[] { k, false } });

    private static UixVanillaUiConfig With(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "RestyleTextButtons" => c with { RestyleTextButtons = value },
        "RestyleSliders" => c with { RestyleSliders = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static bool Get(UixVanillaUiConfig c, string key) => key switch
    {
        "RestyleTextButtons" => c.RestyleTextButtons,
        "RestyleSliders" => c.RestyleSliders,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Default_On(string key)
    {
        Assert.True(Get(UixVanillaUiConfig.Default, key));
        Assert.True(Get(new UixVanillaUiConfig(), key));
    }

    [Fact]
    public void KeyConstants_MatchPropertyNames()
    {
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleTextButtons), UixVanillaUiConfigJson.RestyleTextButtonsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleSliders), UixVanillaUiConfigJson.RestyleSlidersKey);
        Assert.Equal("RestyleTextButtons", UixVanillaUiConfigJson.RestyleTextButtonsKey);
        Assert.Equal("RestyleSliders", UixVanillaUiConfigJson.RestyleSlidersKey);
    }

    [Fact]
    public void RestyleKeys_TextButtonsThenSliders_FollowPredecessorInAppendOrder_OnceAndOnlyThere()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        // Merge-stable: each key directly follows its predecessor in the append-order table (never "last").
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleTextButtons");
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleSliders");
        Assert.Equal(keys.ToList().IndexOf("RestyleTextButtons") + 1, keys.ToList().IndexOf("RestyleSliders"));
        foreach (string name in Names)
        {
            Assert.Single(keys, k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(name, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(name, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(name, UixVanillaUiConfigJson.ModApiKeys);
        }
    }

    [Theory]
    [InlineData("RestyleTextButtons")]
    [InlineData("restyletextbuttons")]
    [InlineData("RESTYLETEXTBUTTONS")]
    [InlineData("RestyleSliders")]
    [InlineData("restylesliders")]
    [InlineData("RESTYLESLIDERS")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("RestyleTextButton")]
    [InlineData("RestyleButtons")]
    [InlineData("RestyleSlider")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [MemberData(nameof(KeyValues))]
    public void SerializeParse_RoundTrips(string key, bool value)
    {
        UixVanillaUiConfig config = With(UixVanillaUiConfig.Default, key, value);
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, Get(r.Config, key));
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_MissingKey_DefaultsOn_MissingRestyleKeysOnly(string key)
    {
        string text = UixVanillaUiConfigJson.Serialize(With(UixVanillaUiConfig.Default, key, false));
        string json = Regex.Replace(text, $@",?\s*""{key}""\s*:\s*false", string.Empty);
        Assert.DoesNotContain(key, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(Get(r.Config, key));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void EqualityAndHash_IncludeTheKey(string key)
    {
        UixVanillaUiConfig off = With(UixVanillaUiConfig.Default, key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = With(new UixVanillaUiConfig(), key, false);
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
    }

    [Fact]
    public void EqualityAndHash_TheTwoKeysAreIndependent()
    {
        UixVanillaUiConfig buttonsOff = UixVanillaUiConfig.Default with { RestyleTextButtons = false };
        UixVanillaUiConfig slidersOff = UixVanillaUiConfig.Default with { RestyleSliders = false };
        Assert.NotEqual(buttonsOff, slidersOff);
        Assert.NotEqual(buttonsOff.GetHashCode(), slidersOff.GetHashCode());
    }
}
