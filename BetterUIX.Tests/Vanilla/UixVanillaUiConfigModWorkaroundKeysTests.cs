using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The other-mod compatibility switch group (<see cref="UixVanillaUiConfigJson.ModWorkaroundKeys"/>: <c>FixGourmandSummaryAlignment</c>,
/// <c>BridgeHydrateOrDiedrateStats</c>, <c>SettingsModTabsPage</c>, <c>SettingsNativeModTabs</c>, <c>HostForeignCharacterTab</c> then
/// <c>ReplaceMixingBowlDialog</c>, <c>ReplaceCombatOverhaulCharacterTab</c>, <c>ReplaceCombatOverhaulArmorTab</c>,
/// <c>RestyleHydrateOrDiedrateDeficitBar</c>, <c>FixOverhaulLibUnpatchAll</c>,
/// serialized right after
/// <c>AllowModToasts</c>) with its own
/// <see cref="UixVanillaUiConfigResult.MissingModWorkaroundKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigModWorkaroundKeysTests
{
    private const string Key = "FixGourmandSummaryAlignment";
    private const string HodKey = "BridgeHydrateOrDiedrateStats";
    private const string TabsKey = "SettingsModTabsPage";
    private const string NativeKey = "SettingsNativeModTabs";
    private const string HostKey = "HostForeignCharacterTab";
    private const string BowlKey = "ReplaceMixingBowlDialog";
    private const string CoKey = "ReplaceCombatOverhaulCharacterTab";
    private const string CoArmorKey = "ReplaceCombatOverhaulArmorTab";
    private const string HodDeficitKey = "RestyleHydrateOrDiedrateDeficitBar";
    private const string OlUnpatchKey = "FixOverhaulLibUnpatchAll";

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
        Assert.Equal(new[] { Key, HodKey, TabsKey, NativeKey, HostKey, BowlKey, CoKey, CoArmorKey, HodDeficitKey, OlUnpatchKey },
            UixVanillaUiConfigJson.ModWorkaroundKeys);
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
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys (BridgeHydrateOrDiedrateStats, SettingsModTabsPage) are missing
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
        Assert.StartsWith($"\"{TabsKey}\"", lines[toastsLine + 3]);
        Assert.StartsWith($"\"{NativeKey}\"", lines[toastsLine + 4]);
        Assert.StartsWith($"\"{HostKey}\"", lines[toastsLine + 5]);
        Assert.StartsWith($"\"{BowlKey}\"", lines[toastsLine + 6]);
        Assert.StartsWith($"\"{CoKey}\"", lines[toastsLine + 7]);
        Assert.StartsWith($"\"{CoArmorKey}\"", lines[toastsLine + 8]);
        Assert.StartsWith($"\"{HodDeficitKey}\"", lines[toastsLine + 9]);
        Assert.StartsWith($"\"{OlUnpatchKey}\"", lines[toastsLine + 10]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[toastsLine + 11]);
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
        Assert.Equal(HodKey, UixVanillaUiConfigJson.ModWorkaroundKeys[1]);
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
        Assert.True(r.MissingModWorkaroundKeys); // FixGourmandSummaryAlignment and SettingsModTabsPage are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Hod_Parse_OlderTwoGroupKeysOnly_GroupMissing()
    {
        // A file written before SettingsModTabsPage existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderThreeGroupKeysOnly_GroupMissing()
    {
        // A file written before SettingsNativeModTabs existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.True(r.Config.SettingsNativeModTabs);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderFourGroupKeysOnly_GroupMissing()
    {
        // A file written before HostForeignCharacterTab existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.True(r.Config.HostForeignCharacterTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderFiveGroupKeysOnly_GroupMissing()
    {
        // A file written before ReplaceMixingBowlDialog existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.True(r.Config.ReplaceMixingBowlDialog);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderSixGroupKeysOnly_GroupMissing()
    {
        // A file written before ReplaceCombatOverhaulCharacterTab existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false, "ReplaceMixingBowlDialog": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.False(r.Config.ReplaceMixingBowlDialog);
        Assert.True(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderSevenGroupKeysOnly_GroupMissing()
    {
        // A file written before ReplaceCombatOverhaulArmorTab existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false, "ReplaceMixingBowlDialog": false, "ReplaceCombatOverhaulCharacterTab": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.False(r.Config.ReplaceMixingBowlDialog);
        Assert.False(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.True(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderEightGroupKeysOnly_GroupMissing()
    {
        // A file written before FixOverhaulLibUnpatchAll existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false, "ReplaceMixingBowlDialog": false, "ReplaceCombatOverhaulCharacterTab": false, "ReplaceCombatOverhaulArmorTab": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.False(r.Config.ReplaceMixingBowlDialog);
        Assert.False(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.False(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.True(r.Config.FixOverhaulLibUnpatchAll);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_OlderNineGroupKeysOnly_GroupMissing()
    {
        // A file written before RestyleHydrateOrDiedrateDeficitBar existed: the group is incomplete, so it is rewritten.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false, "ReplaceMixingBowlDialog": false, "ReplaceCombatOverhaulCharacterTab": false, "ReplaceCombatOverhaulArmorTab": false, "FixOverhaulLibUnpatchAll": false }""");
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.False(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.False(r.Config.FixOverhaulLibUnpatchAll);
        Assert.True(r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Hod_Parse_AllTenGroupKeysOnly_GroupNotMissing()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "FixGourmandSummaryAlignment": true, "BridgeHydrateOrDiedrateStats": false, "SettingsModTabsPage": true, "SettingsNativeModTabs": false, "HostForeignCharacterTab": false, "ReplaceMixingBowlDialog": false, "ReplaceCombatOverhaulCharacterTab": false, "ReplaceCombatOverhaulArmorTab": false, "RestyleHydrateOrDiedrateDeficitBar": false, "FixOverhaulLibUnpatchAll": false }""");
        Assert.False(r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.FixGourmandSummaryAlignment);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.False(r.Config.ReplaceMixingBowlDialog);
        Assert.False(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.False(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.False(r.Config.FixOverhaulLibUnpatchAll);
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
        Assert.StartsWith($"\"{TabsKey}\": true", lines[gourmandLine + 2]);
        Assert.StartsWith($"\"{NativeKey}\": true", lines[gourmandLine + 3]);
        Assert.StartsWith($"\"{HostKey}\": true", lines[gourmandLine + 4]);
        Assert.StartsWith($"\"{BowlKey}\": true", lines[gourmandLine + 5]);
        Assert.StartsWith($"\"{CoKey}\": true", lines[gourmandLine + 6]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[gourmandLine + 7]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[gourmandLine + 8]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[gourmandLine + 9]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[gourmandLine + 10]);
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

    // ---------- SettingsModTabsPage (compat bridge for mods adding settings tabs / rows, same group) ----------

    [Fact]
    public void Tabs_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.SettingsModTabsPage);
        Assert.True(new UixVanillaUiConfig().SettingsModTabsPage);
    }

    [Fact]
    public void Tabs_Key_NameAndGroup()
    {
        Assert.Equal(TabsKey, UixVanillaUiConfigJson.SettingsModTabsPageKey);
        Assert.Equal(1, UixVanillaUiConfigJson.ModWorkaroundKeys.Count(k => k == TabsKey));
        Assert.Equal(TabsKey, UixVanillaUiConfigJson.ModWorkaroundKeys[2]);
        Assert.DoesNotContain(TabsKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(TabsKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(TabsKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(TabsKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(TabsKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
    }

    [Theory]
    [InlineData("SettingsModTabsPage")]
    [InlineData("settingsmodtabspage")]
    [InlineData("SETTINGSMODTABSPAGE")]
    public void Tabs_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("SettingsModTabsPages")]
    [InlineData("SettingsModTabs")]
    [InlineData(" SettingsModTabsPage")]
    public void Tabs_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Tabs_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { SettingsModTabsPage = false };
        var offAgain = new UixVanillaUiConfig { SettingsModTabsPage = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { SettingsModTabsPage = true });
        // Independent of the group's other switches.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { BridgeHydrateOrDiedrateStats = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { FixGourmandSummaryAlignment = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Tabs_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(TabsKey, raw));
        Assert.Equal(expected, r.Config.SettingsModTabsPage);
        Assert.Equal(UixVanillaUiConfig.Default with { SettingsModTabsPage = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Tabs_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(TabsKey, null));
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Tabs_Parse_MissingWhileOthersOff_KeepsThem_DefaultsTabsOn()
    {
        string json = KeyLineOf(TabsKey).Replace(CompleteJson(HodKey, "false"), "");
        json = KeyLineOf(Key).Replace(json, $"  \"{Key}\": false,");
        Assert.DoesNotContain(TabsKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.FixGourmandSummaryAlignment);
        Assert.False(r.Config.BridgeHydrateOrDiedrateStats);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Tabs_Parse_EmptyObject_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.SettingsModTabsPage);
    }

    [Fact]
    public void Tabs_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "settingsmodtabspage": false }""");
        Assert.Equal(new UixVanillaUiConfig { SettingsModTabsPage = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // FixGourmandSummaryAlignment and BridgeHydrateOrDiedrateStats are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Tabs_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(TabsKey, raw));
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(TabsKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void Tabs_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(TabsKey, raw));
        Assert.Equal(expected, r.Config.SettingsModTabsPage);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(TabsKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void Tabs_Serialize_RightAfterBridge_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { SettingsModTabsPage = false });
        Assert.Contains($"\"{TabsKey}\": false", text);
        Assert.Contains($"\"{HodKey}\": true", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int bridgeLine = Array.FindIndex(lines, l => l.StartsWith($"\"{HodKey}\"", StringComparison.Ordinal));
        Assert.True(bridgeLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{TabsKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{TabsKey}\": false", lines[bridgeLine + 1]);
        Assert.StartsWith($"\"{NativeKey}\": true", lines[bridgeLine + 2]);
        Assert.StartsWith($"\"{HostKey}\": true", lines[bridgeLine + 3]);
        Assert.StartsWith($"\"{BowlKey}\": true", lines[bridgeLine + 4]);
        Assert.StartsWith($"\"{CoKey}\": true", lines[bridgeLine + 5]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[bridgeLine + 6]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[bridgeLine + 7]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[bridgeLine + 8]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[bridgeLine + 9]);
    }

    public static IEnumerable<object[]> TabsRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { SettingsModTabsPage = false } },
        new object[] { new UixVanillaUiConfig { SettingsModTabsPage = false, BridgeHydrateOrDiedrateStats = false } },
        new object[] { new UixVanillaUiConfig { SettingsModTabsPage = true, FixGourmandSummaryAlignment = false } },
        new object[] { new UixVanillaUiConfig { SettingsModTabsPage = false, ReplaceSettingsWindow = false } },
    };

    [Theory]
    [MemberData(nameof(TabsRoundTripConfigs))]
    public void Tabs_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.SettingsModTabsPage, r.Config.SettingsModTabsPage);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Tabs_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(TabsKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{TabsKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- SettingsNativeModTabs (BetterMods' settings tabs as native pages, same group) ----------

    [Fact]
    public void Native_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.SettingsNativeModTabs);
        Assert.True(new UixVanillaUiConfig().SettingsNativeModTabs);
    }

    [Fact]
    public void Native_Key_NameAndGroup_AfterTabsPage_BeforeHostCharacterTab()
    {
        Assert.Equal(NativeKey, UixVanillaUiConfigJson.SettingsNativeModTabsKey);
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(1, group.Count(k => k == NativeKey));
        int at = Array.IndexOf(group.ToArray(), NativeKey);
        Assert.Equal(TabsKey, group[at - 1]);
        Assert.Equal(HostKey, group[at + 1]);
        Assert.DoesNotContain(NativeKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(NativeKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(NativeKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(NativeKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(NativeKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
    }

    [Theory]
    [InlineData("SettingsNativeModTabs")]
    [InlineData("settingsnativemodtabs")]
    [InlineData("SETTINGSNATIVEMODTABS")]
    public void Native_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("SettingsNativeModTab")]
    [InlineData("SettingsNativeTabs")]
    [InlineData(" SettingsNativeModTabs")]
    public void Native_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Native_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { SettingsNativeModTabs = false };
        var offAgain = new UixVanillaUiConfig { SettingsNativeModTabs = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { SettingsNativeModTabs = true });
        // Independent of the group's other switches (in particular the hand-off page).
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { SettingsModTabsPage = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { BridgeHydrateOrDiedrateStats = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Native_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(NativeKey, raw));
        Assert.Equal(expected, r.Config.SettingsNativeModTabs);
        Assert.Equal(UixVanillaUiConfig.Default with { SettingsNativeModTabs = expected }, r.Config);
        Assert.True(r.Config.SettingsModTabsPage);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Native_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(NativeKey, null));
        Assert.True(r.Config.SettingsNativeModTabs);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Native_Parse_MissingWhileTabsPageOff_KeepsIt_DefaultsNativeOn()
    {
        string json = KeyLineOf(NativeKey).Replace(CompleteJson(TabsKey, "false"), "");
        Assert.DoesNotContain(NativeKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.SettingsModTabsPage);
        Assert.True(r.Config.SettingsNativeModTabs);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Native_Parse_EmptyObject_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.SettingsNativeModTabs);
    }

    [Fact]
    public void Native_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "settingsnativemodtabs": false }""");
        Assert.Equal(new UixVanillaUiConfig { SettingsNativeModTabs = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Native_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(NativeKey, raw));
        Assert.True(r.Config.SettingsNativeModTabs);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(NativeKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void Native_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(NativeKey, raw));
        Assert.Equal(expected, r.Config.SettingsNativeModTabs);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(NativeKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void Native_Serialize_RightAfterTabsPage_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { SettingsNativeModTabs = false });
        Assert.Contains($"\"{NativeKey}\": false", text);
        Assert.Contains($"\"{TabsKey}\": true", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int tabsLine = Array.FindIndex(lines, l => l.StartsWith($"\"{TabsKey}\"", StringComparison.Ordinal));
        Assert.True(tabsLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{NativeKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{NativeKey}\": false", lines[tabsLine + 1]);
        Assert.StartsWith($"\"{HostKey}\": true", lines[tabsLine + 2]);
        Assert.StartsWith($"\"{BowlKey}\": true", lines[tabsLine + 3]);
        Assert.StartsWith($"\"{CoKey}\": true", lines[tabsLine + 4]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[tabsLine + 5]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[tabsLine + 6]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[tabsLine + 7]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[tabsLine + 8]);
    }

    public static IEnumerable<object[]> NativeRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { SettingsNativeModTabs = false } },
        new object[] { new UixVanillaUiConfig { SettingsNativeModTabs = false, SettingsModTabsPage = false } },
        new object[] { new UixVanillaUiConfig { SettingsNativeModTabs = true, SettingsModTabsPage = false } },
        new object[] { new UixVanillaUiConfig { SettingsNativeModTabs = false, ReplaceSettingsWindow = false } },
    };

    [Theory]
    [MemberData(nameof(NativeRoundTripConfigs))]
    public void Native_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.SettingsNativeModTabs, r.Config.SettingsNativeModTabs);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Native_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(NativeKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{NativeKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- HostForeignCharacterTab (host a foreign-patched Character tab in the BetterUIX window, same group, last) ----------

    [Fact]
    public void Host_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.HostForeignCharacterTab);
        Assert.True(new UixVanillaUiConfig().HostForeignCharacterTab);
    }

    [Fact]
    public void Host_Key_NameAndGroup_AfterNativeModTabs_BeforeMixingBowl()
    {
        Assert.Equal(HostKey, UixVanillaUiConfigJson.HostForeignCharacterTabKey);
        Assert.Equal(HostKey, nameof(UixVanillaUiConfig.HostForeignCharacterTab));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(1, group.Count(k => k == HostKey));
        Assert.Equal(OlUnpatchKey, group[group.Count - 1]);
        Assert.Equal(HodDeficitKey, group[group.Count - 2]);
        Assert.Equal(CoArmorKey, group[group.Count - 3]);
        Assert.Equal(CoKey, group[group.Count - 4]);
        Assert.Equal(BowlKey, group[group.Count - 5]);
        Assert.Equal(HostKey, group[group.Count - 6]);
        Assert.Equal(NativeKey, group[group.Count - 7]);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(HostKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("HostForeignCharacterTab")]
    [InlineData("hostforeigncharactertab")]
    [InlineData("HOSTFOREIGNCHARACTERTAB")]
    public void Host_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("HostForeignCharacterTabs")]
    [InlineData("HostCharacterTab")]
    [InlineData(" HostForeignCharacterTab")]
    public void Host_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Host_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { HostForeignCharacterTab = false };
        var offAgain = new UixVanillaUiConfig { HostForeignCharacterTab = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { HostForeignCharacterTab = true });
        // Independent of the group's other switches and of the character window replacement itself.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { SettingsNativeModTabs = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCharacterDialog = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Host_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HostKey, raw));
        Assert.Equal(expected, r.Config.HostForeignCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default with { HostForeignCharacterTab = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Host_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HostKey, null));
        Assert.True(r.Config.HostForeignCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Host_Parse_MissingWhileNativeOff_KeepsIt_DefaultsHostOn()
    {
        string json = KeyLineOf(HostKey).Replace(CompleteJson(NativeKey, "false"), "");
        Assert.DoesNotContain(HostKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.SettingsNativeModTabs);
        Assert.True(r.Config.HostForeignCharacterTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Host_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "hostforeigncharactertab": false }""");
        Assert.Equal(new UixVanillaUiConfig { HostForeignCharacterTab = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void Host_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HostKey, raw));
        Assert.True(r.Config.HostForeignCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(HostKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Host_Serialize_RightAfterNativeModTabs_BeforeCinematicKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { HostForeignCharacterTab = false });
        Assert.Contains($"\"{HostKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int nativeLine = Array.FindIndex(lines, l => l.StartsWith($"\"{NativeKey}\"", StringComparison.Ordinal));
        Assert.True(nativeLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{HostKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{HostKey}\": false", lines[nativeLine + 1]);
        Assert.StartsWith($"\"{BowlKey}\": true", lines[nativeLine + 2]);
        Assert.StartsWith($"\"{CoKey}\": true", lines[nativeLine + 3]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[nativeLine + 4]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[nativeLine + 5]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[nativeLine + 6]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[nativeLine + 7]);
    }

    public static IEnumerable<object[]> HostRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { HostForeignCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { HostForeignCharacterTab = false, SettingsNativeModTabs = false } },
        new object[] { new UixVanillaUiConfig { HostForeignCharacterTab = true, ReplaceCharacterDialog = false } },
        new object[] { new UixVanillaUiConfig { HostForeignCharacterTab = false, ReplaceCharacterDialog = false } },
    };

    [Theory]
    [MemberData(nameof(HostRoundTripConfigs))]
    public void Host_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.HostForeignCharacterTab, r.Config.HostForeignCharacterTab);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Host_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(HostKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{HostKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- ReplaceMixingBowlDialog (A Culinary Artillery mixing bowl conversion, same group, before the Combat Overhaul tab) ----------

    [Fact]
    public void Bowl_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMixingBowlDialog);
        Assert.True(new UixVanillaUiConfig().ReplaceMixingBowlDialog);
    }

    [Fact]
    public void Bowl_Key_NameAndGroup_AfterHostCharacterTab_BeforeCombatOverhaulTab()
    {
        Assert.Equal(BowlKey, UixVanillaUiConfigJson.ReplaceMixingBowlDialogKey);
        Assert.Equal(BowlKey, nameof(UixVanillaUiConfig.ReplaceMixingBowlDialog));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(1, group.Count(k => k == BowlKey));
        Assert.Equal(OlUnpatchKey, group[^1]);
        Assert.Equal(HodDeficitKey, group[^2]);
        Assert.Equal(CoArmorKey, group[^3]);
        Assert.Equal(CoKey, group[^4]);
        Assert.Equal(BowlKey, group[^5]);
        Assert.Equal(HostKey, group[^6]);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(BowlKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("ReplaceMixingBowlDialog")]
    [InlineData("replacemixingbowldialog")]
    [InlineData("REPLACEMIXINGBOWLDIALOG")]
    public void Bowl_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("ReplaceMixingBowlDialogs")]
    [InlineData("ReplaceMixingBowl")]
    [InlineData(" ReplaceMixingBowlDialog")]
    public void Bowl_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Bowl_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { ReplaceMixingBowlDialog = false };
        var offAgain = new UixVanillaUiConfig { ReplaceMixingBowlDialog = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { ReplaceMixingBowlDialog = true });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HostForeignCharacterTab = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Bowl_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(BowlKey, raw));
        Assert.Equal(expected, r.Config.ReplaceMixingBowlDialog);
        Assert.Equal(UixVanillaUiConfig.Default with { ReplaceMixingBowlDialog = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Bowl_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(BowlKey, null));
        Assert.True(r.Config.ReplaceMixingBowlDialog);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Bowl_Parse_MissingWhileHostOff_KeepsIt_DefaultsBowlOn()
    {
        string json = KeyLineOf(BowlKey).Replace(CompleteJson(HostKey, "false"), "");
        Assert.DoesNotContain(BowlKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.HostForeignCharacterTab);
        Assert.True(r.Config.ReplaceMixingBowlDialog);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Bowl_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "replacemixingbowldialog": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMixingBowlDialog = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void Bowl_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(BowlKey, raw));
        Assert.True(r.Config.ReplaceMixingBowlDialog);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(BowlKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Bowl_Serialize_RightAfterHostCharacterTab_BeforeCombatOverhaulTab()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { ReplaceMixingBowlDialog = false });
        Assert.Contains($"\"{BowlKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int hostLine = Array.FindIndex(lines, l => l.StartsWith($"\"{HostKey}\"", StringComparison.Ordinal));
        Assert.True(hostLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{BowlKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{BowlKey}\": false", lines[hostLine + 1]);
        Assert.StartsWith($"\"{CoKey}\": true", lines[hostLine + 2]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[hostLine + 3]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[hostLine + 4]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[hostLine + 5]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[hostLine + 6]);
    }

    public static IEnumerable<object[]> BowlRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { ReplaceMixingBowlDialog = false } },
        new object[] { new UixVanillaUiConfig { ReplaceMixingBowlDialog = false, HostForeignCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceMixingBowlDialog = true, ReplaceMachineDialogs = false } },
        new object[] { new UixVanillaUiConfig { ReplaceMixingBowlDialog = false, ReplaceMachineDialogs = false } },
    };

    [Theory]
    [MemberData(nameof(BowlRoundTripConfigs))]
    public void Bowl_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.ReplaceMixingBowlDialog, r.Config.ReplaceMixingBowlDialog);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Bowl_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(BowlKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{BowlKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- ReplaceCombatOverhaulCharacterTab (Overhaul lib legacy compat's Character tab, native; same group, before its Armor tab) ----------

    [Fact]
    public void Co_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceCombatOverhaulCharacterTab);
        Assert.True(new UixVanillaUiConfig().ReplaceCombatOverhaulCharacterTab);
    }

    [Fact]
    public void Co_Key_NameAndGroup_AfterMixingBowl_BeforeArmorTab()
    {
        Assert.Equal(CoKey, UixVanillaUiConfigJson.ReplaceCombatOverhaulCharacterTabKey);
        Assert.Equal(CoKey, nameof(UixVanillaUiConfig.ReplaceCombatOverhaulCharacterTab));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(10, group.Count);
        Assert.Equal(1, group.Count(k => k == CoKey));
        Assert.Equal(OlUnpatchKey, group[^1]);
        Assert.Equal(HodDeficitKey, group[^2]);
        Assert.Equal(CoArmorKey, group[^3]);
        Assert.Equal(CoKey, group[^4]);
        Assert.Equal(BowlKey, group[^5]);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(CoKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("ReplaceCombatOverhaulCharacterTab")]
    [InlineData("replacecombatoverhaulcharactertab")]
    [InlineData("REPLACECOMBATOVERHAULCHARACTERTAB")]
    public void Co_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("ReplaceCombatOverhaulCharacterTabs")]
    [InlineData("ReplaceCombatOverhaulTab")]
    [InlineData(" ReplaceCombatOverhaulCharacterTab")]
    public void Co_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Co_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { ReplaceCombatOverhaulCharacterTab = false };
        var offAgain = new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { ReplaceCombatOverhaulCharacterTab = true });
        // Independent of the hosting switch it falls back to, the group's other switches and the character window replacement.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HostForeignCharacterTab = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMixingBowlDialog = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCharacterDialog = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Co_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoKey, raw));
        Assert.Equal(expected, r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default with { ReplaceCombatOverhaulCharacterTab = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Co_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoKey, null));
        Assert.True(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Co_Parse_MissingWhileBowlOff_KeepsIt_DefaultsCoOn()
    {
        string json = KeyLineOf(CoKey).Replace(CompleteJson(BowlKey, "false"), "");
        Assert.DoesNotContain(CoKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.ReplaceMixingBowlDialog);
        Assert.True(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Co_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "replacecombatoverhaulcharactertab": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void Co_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoKey, raw));
        Assert.True(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(CoKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void Co_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoKey, raw));
        Assert.Equal(expected, r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(CoKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void Co_Serialize_RightAfterMixingBowl_BeforeArmorTab()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false });
        Assert.Contains($"\"{CoKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int bowlLine = Array.FindIndex(lines, l => l.StartsWith($"\"{BowlKey}\"", StringComparison.Ordinal));
        Assert.True(bowlLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{CoKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{CoKey}\": false", lines[bowlLine + 1]);
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[bowlLine + 2]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[bowlLine + 3]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[bowlLine + 4]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[bowlLine + 5]);
    }

    public static IEnumerable<object[]> CoRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false, HostForeignCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = true, ReplaceCharacterDialog = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulCharacterTab = false, ReplaceMixingBowlDialog = false } },
    };

    [Theory]
    [MemberData(nameof(CoRoundTripConfigs))]
    public void Co_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.ReplaceCombatOverhaulCharacterTab, r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Co_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(CoKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{CoKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- ReplaceCombatOverhaulArmorTab (Overhaul lib legacy compat's Armor tab, native; same group, before the UnpatchAll scope) ----------

    [Fact]
    public void CoArmor_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceCombatOverhaulArmorTab);
        Assert.True(new UixVanillaUiConfig().ReplaceCombatOverhaulArmorTab);
    }

    [Fact]
    public void CoArmor_Key_NameAndGroup_AfterCharacterTab_BeforeUnpatchAllScope()
    {
        Assert.Equal(CoArmorKey, UixVanillaUiConfigJson.ReplaceCombatOverhaulArmorTabKey);
        Assert.Equal(CoArmorKey, nameof(UixVanillaUiConfig.ReplaceCombatOverhaulArmorTab));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(1, group.Count(k => k == CoArmorKey));
        Assert.Equal(OlUnpatchKey, group[^1]);
        Assert.Equal(HodDeficitKey, group[^2]);
        Assert.Equal(CoArmorKey, group[^3]);
        Assert.Equal(CoKey, group[^4]);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(CoArmorKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("ReplaceCombatOverhaulArmorTab")]
    [InlineData("replacecombatoverhaularmortab")]
    [InlineData("REPLACECOMBATOVERHAULARMORTAB")]
    public void CoArmor_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("ReplaceCombatOverhaulArmorTabs")]
    [InlineData("ReplaceCombatOverhaulArmor")]
    [InlineData(" ReplaceCombatOverhaulArmorTab")]
    public void CoArmor_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void CoArmor_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { ReplaceCombatOverhaulArmorTab = false };
        var offAgain = new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { ReplaceCombatOverhaulArmorTab = true });
        // Independent of the Character tab switch, the hosting switch and the character window replacement.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCombatOverhaulCharacterTab = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HostForeignCharacterTab = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCharacterDialog = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void CoArmor_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoArmorKey, raw));
        Assert.Equal(expected, r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.Equal(UixVanillaUiConfig.Default with { ReplaceCombatOverhaulArmorTab = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void CoArmor_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoArmorKey, null));
        Assert.True(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void CoArmor_Parse_MissingWhileCharacterTabOff_KeepsIt_DefaultsArmorOn()
    {
        string json = KeyLineOf(CoArmorKey).Replace(CompleteJson(CoKey, "false"), "");
        Assert.DoesNotContain(CoArmorKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.ReplaceCombatOverhaulCharacterTab);
        Assert.True(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void CoArmor_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "replacecombatoverhaularmortab": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void CoArmor_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoArmorKey, raw));
        Assert.True(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(CoArmorKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void CoArmor_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(CoArmorKey, raw));
        Assert.Equal(expected, r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(CoArmorKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void CoArmor_Serialize_RightAfterCharacterTab_BeforeUnpatchAllScope()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false });
        Assert.Contains($"\"{CoArmorKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int coLine = Array.FindIndex(lines, l => l.StartsWith($"\"{CoKey}\"", StringComparison.Ordinal));
        Assert.True(coLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{CoArmorKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{CoArmorKey}\": false", lines[coLine + 1]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[coLine + 2]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[coLine + 3]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[coLine + 4]);
    }

    public static IEnumerable<object[]> CoArmorRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false, ReplaceCombatOverhaulCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = true, ReplaceCombatOverhaulCharacterTab = false } },
        new object[] { new UixVanillaUiConfig { ReplaceCombatOverhaulArmorTab = false, ReplaceCharacterDialog = false } },
    };

    [Theory]
    [MemberData(nameof(CoArmorRoundTripConfigs))]
    public void CoArmor_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.ReplaceCombatOverhaulArmorTab, r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void CoArmor_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(CoArmorKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{CoArmorKey}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- RestyleHydrateOrDiedrateDeficitBar (HydrateOrDiedrate's deficit bar as a satiety strip; same group, before the UnpatchAll scope) ----------

    [Fact]
    public void HodDeficit_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleHydrateOrDiedrateDeficitBar);
        Assert.True(new UixVanillaUiConfig().RestyleHydrateOrDiedrateDeficitBar);
    }

    [Fact]
    public void HodDeficit_Key_NameAndGroup_AfterArmorTab_BeforeUnpatchAllScope()
    {
        Assert.Equal(HodDeficitKey, UixVanillaUiConfigJson.RestyleHydrateOrDiedrateDeficitBarKey);
        Assert.Equal(HodDeficitKey, nameof(UixVanillaUiConfig.RestyleHydrateOrDiedrateDeficitBar));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(1, group.Count(k => k == HodDeficitKey));
        Assert.Equal(OlUnpatchKey, group[^1]);
        Assert.Equal(HodDeficitKey, group[^2]);
        Assert.Equal(CoArmorKey, group[^3]);
        Assert.Equal(group.ToList().IndexOf(UixVanillaUiConfigJson.FixOverhaulLibUnpatchAllKey) - 1, group.ToList().IndexOf(HodDeficitKey));
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(HodDeficitKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("RestyleHydrateOrDiedrateDeficitBar")]
    [InlineData("restylehydrateordiedratedeficitbar")]
    [InlineData("RESTYLEHYDRATEORDIEDRATEDEFICITBAR")]
    public void HodDeficit_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("RestyleHydrateOrDiedrateDeficitBars")]
    [InlineData("RestyleHydrateOrDiedrateDeficit")]
    [InlineData(" RestyleHydrateOrDiedrateDeficitBar")]
    public void HodDeficit_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void HodDeficit_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { RestyleHydrateOrDiedrateDeficitBar = false };
        var offAgain = new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { RestyleHydrateOrDiedrateDeficitBar = true });
        // Independent of the HydrateOrDiedrate stats bridge and the stat bar restyle it draws into.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { BridgeHydrateOrDiedrateStats = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { RestyleStatbars = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void HodDeficit_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodDeficitKey, raw));
        Assert.Equal(expected, r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.Equal(UixVanillaUiConfig.Default with { RestyleHydrateOrDiedrateDeficitBar = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void HodDeficit_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodDeficitKey, null));
        Assert.True(r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void HodDeficit_Parse_MissingWhileUnpatchScopeOff_KeepsIt_DefaultsStripOn()
    {
        string json = KeyLineOf(HodDeficitKey).Replace(CompleteJson(OlUnpatchKey, "false"), "");
        Assert.DoesNotContain(HodDeficitKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.FixOverhaulLibUnpatchAll);
        Assert.True(r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void HodDeficit_Parse_EmptyObject_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.RestyleHydrateOrDiedrateDeficitBar);
    }

    [Fact]
    public void HodDeficit_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "restylehydrateordiedratedeficitbar": false }""");
        Assert.Equal(new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("[]")]
    public void HodDeficit_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodDeficitKey, raw));
        Assert.True(r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(HodDeficitKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void HodDeficit_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(HodDeficitKey, raw));
        Assert.Equal(expected, r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(HodDeficitKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void HodDeficit_Serialize_RightAfterArmorTab_BeforeUnpatchAllScope()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false });
        Assert.Contains($"\"{HodDeficitKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int armorLine = Array.FindIndex(lines, l => l.StartsWith($"\"{CoArmorKey}\"", StringComparison.Ordinal));
        Assert.True(armorLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{HodDeficitKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[armorLine]);
        Assert.StartsWith($"\"{HodDeficitKey}\": false", lines[armorLine + 1]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[armorLine + 2]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[armorLine + 3]);
    }

    public static IEnumerable<object[]> HodDeficitRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false } },
        new object[] { new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false, BridgeHydrateOrDiedrateStats = false } },
        new object[] { new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = true, FixOverhaulLibUnpatchAll = false } },
        new object[] { new UixVanillaUiConfig { RestyleHydrateOrDiedrateDeficitBar = false, RestyleStatbars = false } },
    };

    [Theory]
    [MemberData(nameof(HodDeficitRoundTripConfigs))]
    public void HodDeficit_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.RestyleHydrateOrDiedrateDeficitBar, r.Config.RestyleHydrateOrDiedrateDeficitBar);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void HodDeficit_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(HodDeficitKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{HodDeficitKey}\": true", rewritten);
        // Put back right after the Armor tab key, where a fresh file has it.
        string[] lines = rewritten.Split('\n').Select(l => l.Trim()).ToArray();
        int armorLine = Array.FindIndex(lines, l => l.StartsWith($"\"{CoArmorKey}\"", StringComparison.Ordinal));
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[armorLine + 1]);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }

    // ---------- FixOverhaulLibUnpatchAll (Overhaul lib legacy compat 1.2.18's UnpatchAll(null) scoped to its own id; same group, last) ----------

    [Fact]
    public void Ol_Default_True()
    {
        Assert.True(UixVanillaUiConfig.Default.FixOverhaulLibUnpatchAll);
        Assert.True(new UixVanillaUiConfig().FixOverhaulLibUnpatchAll);
    }

    [Fact]
    public void Ol_Key_NameAndGroup_LastAfterDeficitBar()
    {
        Assert.Equal(OlUnpatchKey, UixVanillaUiConfigJson.FixOverhaulLibUnpatchAllKey);
        Assert.Equal(OlUnpatchKey, nameof(UixVanillaUiConfig.FixOverhaulLibUnpatchAll));
        IReadOnlyList<string> group = UixVanillaUiConfigJson.ModWorkaroundKeys;
        Assert.Equal(10, group.Count);
        Assert.Equal(1, group.Count(k => k == OlUnpatchKey));
        Assert.Equal(OlUnpatchKey, group[^1]);
        Assert.Equal(HodDeficitKey, group[^2]);
        Assert.Equal(CoArmorKey, group[^3]);
        Assert.Equal(group.Count, group.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(OlUnpatchKey, UixVanillaUiConfigJson.VanillaFixKeys);
    }

    [Theory]
    [InlineData("FixOverhaulLibUnpatchAll")]
    [InlineData("fixoverhaullibunpatchall")]
    [InlineData("FIXOVERHAULLIBUNPATCHALL")]
    public void Ol_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("FixOverhaulLibUnpatchAlls")]
    [InlineData("FixOverhaulLibUnpatch")]
    [InlineData("FixOverhaulLib")]
    [InlineData(" FixOverhaulLibUnpatchAll")]
    public void Ol_IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void Ol_EqualityAndHash_IncludeTheSwitch()
    {
        var off = UixVanillaUiConfig.Default with { FixOverhaulLibUnpatchAll = false };
        var offAgain = new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { FixOverhaulLibUnpatchAll = true });
        // Independent of the same mod's Character / Armor tab switches and of the main menu replacement.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCombatOverhaulArmorTab = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceCombatOverhaulCharacterTab = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Ol_Parse_Complete_NoFlags(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(OlUnpatchKey, raw));
        Assert.Equal(expected, r.Config.FixOverhaulLibUnpatchAll);
        Assert.Equal(UixVanillaUiConfig.Default with { FixOverhaulLibUnpatchAll = expected }, r.Config);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Ol_Parse_Missing_SetsOnlyMissingModWorkaroundKeys_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(OlUnpatchKey, null));
        Assert.True(r.Config.FixOverhaulLibUnpatchAll);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Ol_Parse_MissingWhileArmorTabOff_KeepsIt_DefaultsScopeOn()
    {
        string json = KeyLineOf(OlUnpatchKey).Replace(CompleteJson(CoArmorKey, "false"), "");
        Assert.DoesNotContain(OlUnpatchKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.ReplaceCombatOverhaulArmorTab);
        Assert.True(r.Config.FixOverhaulLibUnpatchAll);
        Assert.True(r.MissingModWorkaroundKeys);
    }

    [Fact]
    public void Ol_Parse_EmptyObject_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingModWorkaroundKeys);
        Assert.True(r.Config.FixOverhaulLibUnpatchAll);
    }

    [Fact]
    public void Ol_Parse_OnlyTheKey_CaseInsensitive_ReadsIt()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "fixoverhaullibunpatchall": false }""");
        Assert.Equal(new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false }, r.Config);
        Assert.True(r.MissingModWorkaroundKeys); // the group's other keys are missing
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"nope\"")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Ol_Parse_InvalidValue_ErrorAndDefaultsOn(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(OlUnpatchKey, raw));
        Assert.True(r.Config.FixOverhaulLibUnpatchAll);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingModWorkaroundKeys); // present but invalid is not missing
        Assert.Contains(OlUnpatchKey, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\" TRUE \"", true)]
    public void Ol_Parse_QuotedBool_LenientWarning_NoError(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(OlUnpatchKey, raw));
        Assert.Equal(expected, r.Config.FixOverhaulLibUnpatchAll);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.Empty(r.Errors);
        Assert.Contains(OlUnpatchKey, Assert.Single(r.Warnings));
    }

    [Fact]
    public void Ol_Serialize_RightAfterDeficitBar_BeforeCinematicKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false });
        Assert.Contains($"\"{OlUnpatchKey}\": false", text);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int armorLine = Array.FindIndex(lines, l => l.StartsWith($"\"{CoArmorKey}\"", StringComparison.Ordinal));
        Assert.True(armorLine >= 0, text);
        Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{OlUnpatchKey}\"", StringComparison.Ordinal)));
        Assert.StartsWith($"\"{CoArmorKey}\": true", lines[armorLine]);
        Assert.StartsWith($"\"{HodDeficitKey}\": true", lines[armorLine + 1]);
        Assert.StartsWith($"\"{OlUnpatchKey}\": false", lines[armorLine + 2]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CinematicKeys[0]}\"", lines[armorLine + 3]);
    }

    public static IEnumerable<object[]> OlRoundTripConfigs() => new[]
    {
        new object[] { new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false } },
        new object[] { new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false, ReplaceCombatOverhaulArmorTab = false } },
        new object[] { new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = true, ReplaceCombatOverhaulArmorTab = false } },
        new object[] { new UixVanillaUiConfig { FixOverhaulLibUnpatchAll = false, ReplaceMainMenu = false } },
    };

    [Theory]
    [MemberData(nameof(OlRoundTripConfigs))]
    public void Ol_Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.FixOverhaulLibUnpatchAll, r.Config.FixOverhaulLibUnpatchAll);
        Assert.False(r.MissingModWorkaroundKeys);
        AssertNoOtherFlag(r);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Ol_Rewrite_FileMissingKey_AddsItAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(OlUnpatchKey, null));
        Assert.True(partial.MissingModWorkaroundKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains($"\"{OlUnpatchKey}\": true", rewritten);
        // Put back right after the HydrateOrDiedrate deficit bar key, where a fresh file has it.
        string[] lines = rewritten.Split('\n').Select(l => l.Trim()).ToArray();
        int deficitLine = Array.FindIndex(lines, l => l.StartsWith($"\"{HodDeficitKey}\"", StringComparison.Ordinal));
        Assert.True(deficitLine >= 0, rewritten);
        Assert.StartsWith($"\"{OlUnpatchKey}\": true", lines[deficitLine + 1]);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.MissingModWorkaroundKeys);
    }
}
