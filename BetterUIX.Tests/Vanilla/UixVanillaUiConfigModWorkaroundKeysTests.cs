using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The other-mod workaround switch group (<see cref="UixVanillaUiConfigJson.ModWorkaroundKeys"/>: <c>FixGourmandSummaryAlignment</c>,
/// serialized right after <c>AllowModToasts</c>) with its own <see cref="UixVanillaUiConfigResult.MissingModWorkaroundKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigModWorkaroundKeysTests
{
    private const string Key = "FixGourmandSummaryAlignment";

    private static readonly Regex KeyLine = new($"^\\s*\"{Key}\"\\s*:\\s*(true|false)\\s*,?\\s*\\r?$", RegexOptions.Multiline);

    /// <summary>The complete default document with the workaround key set to <paramref name="raw"/>, or removed when null.</summary>
    private static string CompleteJson(string? raw)
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        Assert.Single(KeyLine.Matches(text));
        string replaced = raw is null
            ? KeyLine.Replace(text, "")
            : KeyLine.Replace(text, $"  \"{Key}\": {raw},");
        Assert.Equal(raw is not null, replaced.Contains($"\"{Key}\"", StringComparison.Ordinal));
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
        Assert.Equal(new[] { Key }, UixVanillaUiConfigJson.ModWorkaroundKeys);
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
        Assert.False(r.MissingModWorkaroundKeys);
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
    public void Serialize_RightAfterAllowModToasts_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { FixGourmandSummaryAlignment = false });
        int at = text.IndexOf($"\"{Key}\": false", StringComparison.Ordinal);
        Assert.True(at >= 0, text);
        int toasts = text.IndexOf($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\"", StringComparison.Ordinal);
        int mods = text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal);
        Assert.True(toasts >= 0 && toasts < at, text);
        Assert.True(mods > at, text);
        // Nothing in between: the next line after AllowModToasts is the workaround key.
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int toastsLine = Array.FindIndex(lines, l => l.StartsWith($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\"", StringComparison.Ordinal));
        Assert.StartsWith($"\"{Key}\"", lines[toastsLine + 1]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", lines[toastsLine + 2]);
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
}
