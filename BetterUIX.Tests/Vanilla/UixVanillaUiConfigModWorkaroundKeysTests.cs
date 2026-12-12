using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The other-mod compatibility switch group (<see cref="UixVanillaUiConfigJson.ModWorkaroundKeys"/>: <c>FixGourmandSummaryAlignment</c>
/// then <c>BridgeHydrateOrDiedrateStats</c>, serialized right after <c>AllowModToasts</c>) with its own
/// <see cref="UixVanillaUiConfigResult.MissingModWorkaroundKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigModWorkaroundKeysTests
{
    private const string Key = "FixGourmandSummaryAlignment";
    private const string HodKey = "BridgeHydrateOrDiedrateStats";

    private static Regex KeyLineOf(string key) =>
        new($"^\\s*\"{key}\"\\s*:\\s*(true|false)\\s*,?\\s*\\r?$", RegexOptions.Multiline);

    /// <summary>The complete default document with the workaround key set to <paramref name="raw"/>, or removed when null.</summary>
    private static string CompleteJson(string? raw) => CompleteJson(Key, raw);

    /// <summary>The complete default document with <paramref name="key"/> set to <paramref name="raw"/>, or removed when null.</summary>
    private static string CompleteJson(string key, string? raw)
    {
        Regex keyLine = KeyLineOf(key);
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        Assert.Single(keyLine.Matches(text));
        string replaced = raw is null
            ? keyLine.Replace(text, "")
            : keyLine.Replace(text, $"  \"{key}\": {raw},");
        Assert.Equal(raw is not null, replaced.Contains($"\"{key}\"", StringComparison.Ordinal));
        return replaced;
    }

    private static void AssertNoOtherFlag(UixVanillaUiConfigResult r)
    {
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.MissingCompatKeys);
        Assert.False(r.MissingFontKeys);
        Assert.False(r.MissingCinematicKeys);
    }

    [Fact]
    public void Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.FixGourmandSummaryAlignment);
        Assert.True(new UixVanillaUiConfig().FixGourmandSummaryAlignment);
    }

    [Fact]
    public void Key_NameAndGroup()
    {
        Assert.Equal(Key, UixVanillaUiConfigJson.FixGourmandSummaryAlignmentKey);
        Assert.Equal(new[] { Key, HodKey }, UixVanillaUiConfigJson.ModWorkaroundKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
    }

    [Theory]
    [InlineData("FixGourmandSummaryAlignment")]
    [InlineData("fixgourmandsummaryalignment")]
    [InlineData("FIXGOURMANDSUMMARYALIGNMENT")]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("FixGourmandSummaryAlignments")]
    [InlineData("FixGourmandSummary")]
    [InlineData(" FixGourmandSummaryAlignment")]
    public void IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void EqualityAndHash_IncludeFixGourmandSummaryAlignment()
    {
        var off = UixVanillaUiConfig.Default with { FixGourmandSummaryAlignment = false };
        var offAgain = new UixVanillaUiConfig { FixGourmandSummaryAlignment = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { FixGourmandSummaryAlignment = true });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(raw));
        Assert.Equal(expected, r.Config.FixGourmandSummaryAlignment);
        Assert.Equal(UixVanillaUiConfig.Default with { FixGourmandSummaryAlignment = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(null));
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_OtherGroupMissing_DoesNotSetMissingModWorkaround()
    {
        string json = CompleteJson("false").Replace("\"AllowModToasts\": true,", "");
        Assert.DoesNotContain("AllowModToasts", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.MissingModApiKeys);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.Config.FixGourmandSummaryAlignment);
    }

    [Fact]
    public void Parse_EmptyObject_SetsMissingModWorkaround()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void Parse_BlankOrMalformed_FlagNotSet(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "fixgourmandsummaryalignment": false }""");
        Assert.Equal(new UixVanillaUiConfig { FixGourmandSummaryAlignment = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other key (BridgeHydrateOrDiedrateStats) is missing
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
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(Key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_RightAfterAllowModToasts_BeforeCinematicKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { FixGourmandSummaryAlignment = false });
        int at = text.IndexOf($"\"{Key}\": false", StringComparison.Ordinal);
        Assert.True(at >= 0, text);
        int toasts = text.IndexOf($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\"", StringComparison.Ordinal);
        int mods = text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal);
        Assert.True(toasts >= 0 && toasts < at, text);
        Assert.True(mods > at, text);
        // Nothing in between: the lines after AllowModToasts are the group's keys in order, then the cinematic group (which precedes
        // the mod list).
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int toastsLine = Array.FindIndex(lines, l => l.StartsWith($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\"", StringComparison.Ordinal));
        Assert.StartsWith($"\"{Key}\"", lines[toastsLine + 1]);
        Assert.StartsWith($"\"{HodKey}\"", lines[toastsLine + 2]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[toastsLine + 3]);
    }

    public static IEnumerable<object[]> RoundTripConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default },
        new object[] { new UixVanillaUiConfig { FixGourmandSummaryAlignment = false } },
        new object[] { new UixVanillaUiConfig { FixGourmandSummaryAlignment = false, AllowModToasts = false, ReplaceCharacterDialog = false } },
    };

    [Theory]
    [MemberData(nameof(RoundTripConfigs))]
    public void Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.FixGourmandSummaryAlignment, r.Config.FixGourmandSummaryAlignment);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- BridgeHydrateOrDiedrateStats (compat bridge, same group) ----------

    [Fact]
    public void Hod_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.BridgeHydrateOrDiedrateStats);
        Assert.True(new UixVanillaUiConfig().BridgeHydrateOrDiedrateStats);
    }

    [Fact]
    public void Hod_Key_NameAndGroup()
    {
        Assert.Equal(HodKey, UixVanillaUiConfigJson.BridgeHydrateOrDiedrateStatsKey);
        Assert.Equal(1, UixVanillaUiConfigJson.ModWorkaroundKeys.Count(k => k == HodKey));
        Assert.Equal(HodKey, UixVanillaUiConfigJson.ModWorkaroundKeys[UixVanillaUiConfigJson.ModWorkaroundKeys.Count - 1]);
        Assert.DoesNotContain(HodKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(HodKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(HodKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(HodKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(HodKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
    }

    [Theory]
    [InlineData("BridgeHydrateOrDiedrateStats")]
    [InlineData("bridgehydrateordiedratestats")]
    [InlineData("BRIDGEHYDRATEORDIEDRATESTATS")]
    public void Hod_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("BridgeHydrateOrDiedrateStat")]
    [InlineData("BridgeHydrateOrDiedrate")]
    [InlineData(" BridgeHydrateOrDiedrateStats")]
    public void Hod_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Hod_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { BridgeHydrateOrDiedrateStats = false };
        var offAgain = new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { BridgeHydrateOrDiedrateStats = true });
        // Independent of the Gourmand switch.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { FixGourmandSummaryAlignment = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Hod_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodKey, raw));
        Assert.Equal(expected, r.Config.BridgeHydrateOrDiedrateStats);
        Assert.Equal(UixVanillaUiConfig.Default with { BridgeHydrateOrDiedrateStats = expected }, r.Config);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Hod_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodKey, null));
        Assert.True(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Hod_Parse_MissingWhileGourmandOff_KeepsGourmand_DefaultsBridgeOn()
    {
        string json = KeyLineOf(HodKey).Replace(CompleteJson("false"), "");
        Assert.DoesNotContain(HodKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_EmptyObject_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.BridgeHydrateOrDiedrateStats);
    }

    [Fact]
    public void Hod_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "bridgehydrateordiedratestats": false }""");
        Assert.Equal(new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // FixGourmandSummaryAlignment is missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Hod_Parse_BothGroupKeysOnly_GroupNotMissing()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.False(r.MissingModWorkaroundKeys);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("\"off\"")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Hod_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodKey, raw));
        Assert.True(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(HodKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void Hod_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodKey, raw));
        Assert.Equal(expected, r.Config.BridgeHydrateOrDiedrateStats);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(HodKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void Hod_Serialize_RightAfterGourmand_BeforeCinematicKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false });
        Assert.Contains($"\"{HodKey}\": false", text);
        Assert.Contains($"\"{Key}\": true", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int gourmandLine = Array.FindIndex(lines, l => l.StartsWith($"\"{Key}\"", StringComparison.Ordinal));
        Assert.True(gourmandLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{HodKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{HodKey}\": false", lines[gourmandLine + 1]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[gourmandLine + 2]);
    }

    public static IEnumerable<object[]> HodRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false } },
        new object[] { new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false, FixGourmandSummaryAlignment = false } },
        new object[] { new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = true, FixGourmandSummaryAlignment = false } },
        new object[] { new UixVanillaUiConfig { BridgeHydrateOrDiedrateStats = false, ReplaceCharacterStatsPanel = false } },
    };

    [Theory]
    [MemberData(nameof(HodRoundTripConfigs))]
    public void Hod_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.BridgeHydrateOrDiedrateStats, r.Config.BridgeHydrateOrDiedrateStats);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Hod_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(HodKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{HodKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }
}
