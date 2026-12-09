using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Global form-element restyle switches (tier B, TODO-0208): <c>RestyleDropDowns</c>, <c>RestyleToggleButtons</c> and
/// <c>RestyleTextInputs</c> (default on, appended to <see cref="UixVanillaUiConfigJson.RestyleKeys"/> after <c>HideVanillaFocusOverlay</c>).
/// Assertions are order-stable (relative positions, not absolute indices or counts) so later appended keys do not break them.
/// </summary>
public class UixVanillaUiConfigFormRestyleKeysTests
{
    private static readonly string[] FormKeys = { "RestyleDropDowns", "RestyleToggleButtons", "RestyleTextInputs" };

    public static IEnumerable<object[]> KeyNames() => FormKeys.Select(k => new object[] { k });

    /// <summary>All 8 on/off combinations of the three keys.</summary>
    public static IEnumerable<object[]> Combinations()
    {
        for (int mask = 0; mask < 8; mask++)
        {
            yield return new object[] { (mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0 };
        }
    }

    private static UixVanillaUiConfig With(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "RestyleDropDowns" => c with { RestyleDropDowns = value },
        "RestyleToggleButtons" => c with { RestyleToggleButtons = value },
        "RestyleTextInputs" => c with { RestyleTextInputs = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static bool Get(UixVanillaUiConfig c, string key) => key switch
    {
        "RestyleDropDowns" => c.RestyleDropDowns,
        "RestyleToggleButtons" => c.RestyleToggleButtons,
        "RestyleTextInputs" => c.RestyleTextInputs,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    // ---------- Defaults / key lists ----------

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Default_On(string key)
    {
        Assert.True(Get(UixVanillaUiConfig.Default, key));
        Assert.True(Get(new UixVanillaUiConfig(), key));
    }

    [Fact]
    public void KeyConstants_EqualPropertyNames()
    {
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleDropDowns), UixVanillaUiConfigJson.RestyleDropDownsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleToggleButtons), UixVanillaUiConfigJson.RestyleToggleButtonsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleTextInputs), UixVanillaUiConfigJson.RestyleTextInputsKey);
        Assert.Equal(FormKeys, new[]
        {
            UixVanillaUiConfigJson.RestyleDropDownsKey, UixVanillaUiConfigJson.RestyleToggleButtonsKey, UixVanillaUiConfigJson.RestyleTextInputsKey,
        });
    }

    [Fact]
    public void RestyleKeys_ContainTheThree_Consecutive_InOrder_AfterPredecessorInAppendOrder()
    {
        List<string> keys = UixVanillaUiConfigJson.RestyleKeys.ToList();
        int first = keys.IndexOf("RestyleDropDowns");
        Assert.True(first >= 0, string.Join(", ", keys));
        Assert.Equal(FormKeys, keys.Skip(first).Take(3));
        // Merge-stable: RestyleDropDowns directly follows its predecessor in the append-order table.
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleDropDowns");
        foreach (string key in FormKeys)
        {
            Assert.Single(keys, k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void NotInOtherGroups(string key)
    {
        Assert.DoesNotContain(UixVanillaUiConfigJson.Keys, k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(UixVanillaUiConfigJson.HudKeys, k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(UixVanillaUiConfigJson.ModApiKeys, k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(" " + key));
    }

    // ---------- Serialize / Parse ----------

    [Theory]
    [MemberData(nameof(Combinations))]
    public void SerializeParse_RoundTrip_AllCombinations(bool dropDowns, bool toggleButtons, bool textInputs)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with
        {
            RestyleDropDowns = dropDowns,
            RestyleToggleButtons = toggleButtons,
            RestyleTextInputs = textInputs,
        };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"RestyleDropDowns\": {(dropDowns ? "true" : "false")}", text);
        Assert.Contains($"\"RestyleToggleButtons\": {(toggleButtons ? "true" : "false")}", text);
        Assert.Contains($"\"RestyleTextInputs\": {(textInputs ? "true" : "false")}", text);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(dropDowns, r.Config.RestyleDropDowns);
        Assert.Equal(toggleButtons, r.Config.RestyleToggleButtons);
        Assert.Equal(textInputs, r.Config.RestyleTextInputs);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_FileWithoutTheThree_MissingRestyleOnly_AllDefaultOn_RewriteParsesClean()
    {
        UixVanillaUiConfig allOff = FormKeys.Aggregate(UixVanillaUiConfig.Default, (c, k) => With(c, k, false))
            with { ReplaceHotbar = false, RestyleScrollbars = false };
        string old = UixVanillaUiConfigJson.Serialize(allOff);
        foreach (string key in FormKeys)
        {
            old = Regex.Replace(old, $@",?\s*""{key}""\s*:\s*false", string.Empty);
            Assert.DoesNotContain($"\"{key}\"", old);
        }

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
        Assert.All(FormKeys, k => Assert.True(Get(r.Config, k)));
        Assert.False(r.Config.ReplaceHotbar);
        Assert.False(r.Config.RestyleScrollbars);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        foreach (string key in FormKeys)
        {
            Assert.Contains($"\"{key}\": true", rewritten);
        }
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.False(again.MissingRestyleKeys);
        Assert.Empty(again.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_OneMissing_DefaultsOn_SetsMissingRestyleOnly(string key)
    {
        UixVanillaUiConfig allOff = FormKeys.Aggregate(UixVanillaUiConfig.Default, (c, k) => With(c, k, false));
        string old = Regex.Replace(UixVanillaUiConfigJson.Serialize(allOff), $@",?\s*""{key}""\s*:\s*false", string.Empty);
        Assert.DoesNotContain($"\"{key}\"", old);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.Equal(With(allOff, key, true), r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_Order_AfterHideVanillaFocusOverlay_BeforeReplaceIngameErrorAndHotbarIncompatibleMods()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int previous = text.IndexOf("\"HideVanillaFocusOverlay\"", StringComparison.Ordinal);
        Assert.True(previous >= 0, text);
        foreach (string key in FormKeys)
        {
            int at = text.IndexOf($"\"{key}\"", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order:\n{text}");
            previous = at;
        }
        Assert.True(text.IndexOf("\"ReplaceIngameError\"", StringComparison.Ordinal) > previous, text);
        Assert.True(text.IndexOf("\"HotbarIncompatibleMods\"", StringComparison.Ordinal) > previous, text);
    }

    // ---------- Equality / hash ----------

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void EqualityAndHash_DifferPerKey(string key)
    {
        UixVanillaUiConfig off = With(UixVanillaUiConfig.Default, key, false);
        UixVanillaUiConfig offAgain = With(new UixVanillaUiConfig(), key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        foreach (string other in FormKeys.Where(k => k != key))
        {
            Assert.NotEqual(off, With(UixVanillaUiConfig.Default, other, false));
        }
    }
}
