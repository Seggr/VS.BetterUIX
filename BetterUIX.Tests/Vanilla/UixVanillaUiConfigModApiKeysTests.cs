using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The modder API switch group (<see cref="UixVanillaUiConfigJson.ModApiKeys"/>: <c>AllowModToasts</c>) with its own
/// <see cref="UixVanillaUiConfigResult.MissingModApiKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigModApiKeysTests
{
    /// <summary>A complete document (every other group true) with AllowModToasts = <paramref name="raw"/>, or omitted when null.</summary>
    private static string CompleteJson(string? raw)
    {
        var entries = UixVanillaUiConfigJson.Keys
            .Concat(UixVanillaUiConfigJson.RestyleKeys)
            .Concat(UixVanillaUiConfigJson.HudKeys)
            .Select(k => $"\"{k}\": true")
            .ToList();
        if (raw is not null)
        {
            entries.Add($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\": {raw}");
        }
        return "{\n  " + string.Join(",\n  ", entries) + "\n}";
    }

    [Fact]
    public void Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.AllowModToasts);
        Assert.True(new UixVanillaUiConfig().AllowModToasts);
    }

    [Fact]
    public void Key_NameAndGroup()
    {
        Assert.Equal("AllowModToasts", UixVanillaUiConfigJson.AllowModToastsKey);
        Assert.Equal(new[] { "AllowModToasts" }, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain("AllowModToasts", UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain("AllowModToasts", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("AllowModToasts", UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData("AllowModToasts")]
    [InlineData("allowmodtoasts")]
    [InlineData("ALLOWMODTOASTS")]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("AllowModToast")]
    [InlineData(" AllowModToasts")]
    public void IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void EqualityAndHash_IncludeAllowModToasts()
    {
        var off = UixVanillaUiConfig.Default with { AllowModToasts = false };
        var offAgain = new UixVanillaUiConfig { AllowModToasts = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(raw));
        Assert.Equal(expected, r.Config.AllowModToasts);
        Assert.Equal(UixVanillaUiConfig.Default with { AllowModToasts = expected }, r.Config);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_Missing_SetsMissingModApiOnly_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(null));
        Assert.True(r.Config.AllowModToasts);
        Assert.True(r.MissingModApiKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_OtherGroupMissing_DoesNotSetMissingModApi()
    {
        string json = CompleteJson("false").Replace("\"ReplaceIngameError\": true,", "");
        Assert.DoesNotContain("ReplaceIngameError", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.Config.AllowModToasts);
    }

    [Fact]
    public void Parse_EmptyObject_SetsMissingModApi()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModApiKeys);
        Assert.True(r.Config.AllowModToasts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void Parse_BlankOrMalformed_FlagNotSet(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModApiKeys);
    }

    [Fact]
    public void Parse_OnlyAllowModToasts_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "allowmodtoasts": false }""");
        Assert.Equal(new UixVanillaUiConfig { AllowModToasts = false }, r.Config);
        Assert.False(r.MissingModApiKeys);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("{}")]
    public void Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(raw));
        Assert.True(r.Config.AllowModToasts);
        Assert.False(r.MissingModApiKeys); // present but invalid is not missing
        Assert.Contains("AllowModToasts", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_AfterHudKeys_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { AllowModToasts = false });
        int at = text.IndexOf("\"AllowModToasts\": false", StringComparison.Ordinal);
        Assert.True(at >= 0, text);
        foreach (string hud in UixVanillaUiConfigJson.HudKeys)
        {
            Assert.True(text.IndexOf($"\"{hud}\"", StringComparison.Ordinal) < at, $"{hud} must precede AllowModToasts:\n{text}");
        }
        Assert.True(text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal) > at, text);
    }

    public static IEnumerable<object[]> RoundTripConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default },
        new object[] { new UixVanillaUiConfig { AllowModToasts = false } },
        new object[] { new UixVanillaUiConfig { AllowModToasts = false, ReplaceIngameError = false, ReplaceHotbar = false } },
    };

    [Theory]
    [MemberData(nameof(RoundTripConfigs))]
    public void Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(null));
        Assert.True(partial.MissingModApiKeys);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(partial.Config));
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModApiKeys);
    }
}
