using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Batch 2 (HUD) config switches: the four tier-B restyle keys appended to <see cref="UixVanillaUiConfigJson.RestyleKeys"/>
/// (RestyleGameOverlays, RestyleStatbars, RestyleItemTooltips, RestyleKeyHints) and the per-HUD
/// <see cref="UixVanillaUiConfigJson.HudKeys"/> group (ReplaceIngameError, ReplaceIngameDiscovery) with its own
/// <see cref="UixVanillaUiConfigResult.MissingHudKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigHudKeysTests
{
    private static readonly string[] HudNames =
    {
        "ReplaceIngameError", "ReplaceIngameDiscovery", "MoveBlockInfoHud", "MoveToolModeIcon", "MoveHeldItemName",
    };

    private static readonly string[] NewRestyleNames = { "RestyleGameOverlays", "RestyleStatbars", "RestyleItemTooltips", "RestyleKeyHints" };

    public static IEnumerable<object[]> HudKeyNames() => HudNames.Select(k => new object[] { k });

    public static IEnumerable<object[]> NewSwitchNames() => HudNames.Concat(NewRestyleNames).Select(k => new object[] { k });

    private static UixVanillaUiConfig With(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "ReplaceIngameError" => c with { ReplaceIngameError = value },
        "ReplaceIngameDiscovery" => c with { ReplaceIngameDiscovery = value },
        "MoveBlockInfoHud" => c with { MoveBlockInfoHud = value },
        "MoveToolModeIcon" => c with { MoveToolModeIcon = value },
        "MoveHeldItemName" => c with { MoveHeldItemName = value },
        "RestyleGameOverlays" => c with { RestyleGameOverlays = value },
        "RestyleStatbars" => c with { RestyleStatbars = value },
        "RestyleItemTooltips" => c with { RestyleItemTooltips = value },
        "RestyleKeyHints" => c with { RestyleKeyHints = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static bool Get(UixVanillaUiConfig c, string key) => key switch
    {
        "ReplaceIngameError" => c.ReplaceIngameError,
        "ReplaceIngameDiscovery" => c.ReplaceIngameDiscovery,
        "MoveBlockInfoHud" => c.MoveBlockInfoHud,
        "MoveToolModeIcon" => c.MoveToolModeIcon,
        "MoveHeldItemName" => c.MoveHeldItemName,
        "RestyleGameOverlays" => c.RestyleGameOverlays,
        "RestyleStatbars" => c.RestyleStatbars,
        "RestyleItemTooltips" => c.RestyleItemTooltips,
        "RestyleKeyHints" => c.RestyleKeyHints,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    /// <summary>The config with every HUD key off (everything else default).</summary>
    private static readonly UixVanillaUiConfig HudOff = new()
    {
        ReplaceIngameError = false, ReplaceIngameDiscovery = false, MoveBlockInfoHud = false, MoveToolModeIcon = false,
        MoveHeldItemName = false,
    };

    /// <summary>
    /// A complete document: every replacement and restyle key true, every HUD key false, except <paramref name="omit"/> (left
    /// out) and <paramref name="overrides"/> (raw JSON after the key).
    /// </summary>
    private static string CompleteJson(string? omit = null, params (string Key, string Raw)[] overrides)
    {
        var entries = new List<string>();
        foreach (string key in UixVanillaUiConfigJson.Keys.Concat(UixVanillaUiConfigJson.RestyleKeys))
        {
            if (key != omit)
            {
                entries.Add($"\"{key}\": {overrides.FirstOrDefault(o => o.Key == key).Raw ?? "true"}");
            }
        }
        foreach (string key in UixVanillaUiConfigJson.HudKeys)
        {
            if (key != omit)
            {
                entries.Add($"\"{key}\": {overrides.FirstOrDefault(o => o.Key == key).Raw ?? "false"}");
            }
        }
        return "{\n  " + string.Join(",\n  ", entries) + "\n}";
    }

    // ---------- Defaults / key lists ----------

    [Theory]
    [MemberData(nameof(NewSwitchNames))]
    public void NewSwitches_DefaultTrue(string key)
    {
        Assert.True(Get(UixVanillaUiConfig.Default, key));
        Assert.True(Get(new UixVanillaUiConfig(), key));
    }

    [Fact]
    public void KeyConstants_MatchPropertyNames()
    {
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleGameOverlays), UixVanillaUiConfigJson.RestyleGameOverlaysKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleStatbars), UixVanillaUiConfigJson.RestyleStatbarsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleItemTooltips), UixVanillaUiConfigJson.RestyleItemTooltipsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleKeyHints), UixVanillaUiConfigJson.RestyleKeyHintsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceIngameError), UixVanillaUiConfigJson.ReplaceIngameErrorKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceIngameDiscovery), UixVanillaUiConfigJson.ReplaceIngameDiscoveryKey);
        Assert.Equal(nameof(UixVanillaUiConfig.MoveBlockInfoHud), UixVanillaUiConfigJson.MoveBlockInfoHudKey);
        Assert.Equal(nameof(UixVanillaUiConfig.MoveToolModeIcon), UixVanillaUiConfigJson.MoveToolModeIconKey);
        Assert.Equal(nameof(UixVanillaUiConfig.MoveHeldItemName), UixVanillaUiConfigJson.MoveHeldItemNameKey);
    }

    /// <summary>
    /// The fixed order in which later branches append their keys to <see cref="UixVanillaUiConfigJson.RestyleKeys"/> after
    /// HideVanillaFocusOverlay (WINDOWS-ITEMS.md). Order assertions are relative to this table, never "last key" or exact
    /// counts, so each merge only has to add its own key here.
    /// </summary>
    internal static readonly string[] AppendedRestyleOrder =
    {
        "RestyleBlockInfoHud", "RestyleTutorialHud", "RestyleBossBarLabel", "RestyleDevToolDialogs", "RestyleTextButtons",
        "RestyleSliders", "RestyleDropDowns", "RestyleToggleButtons", "RestyleTextInputs", "RestyleSlotGrids",
    };

    private static int IndexOf(IReadOnlyList<string> keys, string key)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] == key)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Asserts <paramref name="key"/> sits directly after its predecessor in <see cref="AppendedRestyleOrder"/> (the nearest
    /// earlier table entry present in <see cref="UixVanillaUiConfigJson.RestyleKeys"/>; HideVanillaFocusOverlay when none is).
    /// </summary>
    internal static void AssertRestyleKeyFollowsPredecessor(string key)
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        int table = Array.IndexOf(AppendedRestyleOrder, key);
        Assert.True(table >= 0, $"{key} is not in the append-order table");
        string previous = "HideVanillaFocusOverlay";
        for (int i = table - 1; i >= 0; i--)
        {
            if (IndexOf(keys, AppendedRestyleOrder[i]) >= 0)
            {
                previous = AppendedRestyleOrder[i];
                break;
            }
        }
        int at = IndexOf(keys, key);
        Assert.True(at >= 0, $"{key} missing from RestyleKeys");
        Assert.True(IndexOf(keys, previous) >= 0, $"{previous} missing from RestyleKeys");
        Assert.Equal(IndexOf(keys, previous) + 1, at);
    }

    [Fact]
    public void RestyleKeys_NewKeysAppendedAfterDialogBackgrounds_TailFollowsAppendOrder()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        Assert.Equal("RestyleDialogBackgrounds", keys[4]);
        Assert.Equal(NewRestyleNames.Append("HideVanillaFocusOverlay"), keys.Skip(5).Take(5));
        string[] tail = keys.Skip(10).ToArray();
        Assert.True(tail.Length <= AppendedRestyleOrder.Length, $"Unexpected restyle keys: {string.Join(", ", tail)}");
        Assert.Equal(AppendedRestyleOrder.Take(tail.Length), tail);
    }

    /// <summary>All run 2 restyle branches are merged: every key of the append-order table is present, in table order.</summary>
    [Fact]
    public void RestyleKeys_Tail_IsTheCompleteAppendOrderTable()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        Assert.Equal(20, keys.Count);
        Assert.Equal(AppendedRestyleOrder, keys.Skip(10));
        foreach (string key in AppendedRestyleOrder)
        {
            AssertRestyleKeyFollowsPredecessor(key);
        }
    }

    [Fact]
    public void HudKeys_InOrder_DisjointFromOtherGroups()
    {
        Assert.Equal(HudNames, UixVanillaUiConfigJson.HudKeys);
        Assert.Empty(UixVanillaUiConfigJson.HudKeys.Intersect(UixVanillaUiConfigJson.Keys, StringComparer.OrdinalIgnoreCase));
        Assert.Empty(UixVanillaUiConfigJson.HudKeys.Intersect(UixVanillaUiConfigJson.RestyleKeys, StringComparer.OrdinalIgnoreCase));
        Assert.DoesNotContain(UixVanillaUiConfigJson.HotbarIncompatibleModsKey, UixVanillaUiConfigJson.HudKeys);
        int total = UixVanillaUiConfigJson.Keys.Count + UixVanillaUiConfigJson.RestyleKeys.Count + UixVanillaUiConfigJson.HudKeys.Count;
        Assert.Equal(total, UixVanillaUiConfigJson.Keys.Concat(UixVanillaUiConfigJson.RestyleKeys).Concat(UixVanillaUiConfigJson.HudKeys)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [MemberData(nameof(NewSwitchNames))]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(" " + key));
    }

    // ---------- Equality / hash ----------

    [Theory]
    [MemberData(nameof(NewSwitchNames))]
    public void EqualityAndHash_IncludeEachNewSwitch(string key)
    {
        UixVanillaUiConfig off = With(UixVanillaUiConfig.Default, key, false);
        UixVanillaUiConfig offAgain = With(new UixVanillaUiConfig(), key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
    }

    [Fact]
    public void Equality_HudSwitchesDistinguishedFromEachOther()
    {
        UixVanillaUiConfig[] singleOff = HudNames.Select(k => With(UixVanillaUiConfig.Default, k, false)).ToArray();
        for (int i = 0; i < singleOff.Length; i++)
        {
            for (int j = i + 1; j < singleOff.Length; j++)
            {
                Assert.NotEqual(singleOff[i], singleOff[j]);
            }
        }
    }

    // ---------- Parse ----------

    [Fact]
    public void Parse_Complete_NoFlagsNoWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson());
        Assert.Equal(HudOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(HudKeyNames))]
    public void Parse_OneHudKeyMissing_SetsMissingHudOnly_DefaultsOn(string key)
    {
        string json = CompleteJson(omit: key);
        Assert.DoesNotContain(key, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(With(HudOff, key, true), r.Config);
        Assert.True(r.MissingHudKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(NewSwitchNames))]
    public void Parse_EachNewSwitchReadIndependently(string key)
    {
        // Flip only this key relative to the complete document.
        bool documentValue = HudNames.Contains(key) ? false : true;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(null, (key, documentValue ? "false" : "true")));
        Assert.Equal(With(HudOff, key, !documentValue), r.Config);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_RestyleKeyMissing_DoesNotSetMissingHud()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(omit: "RestyleStatbars"));
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.NeedsRewrite);
    }

    [Fact]
    public void Parse_ReplaceKeyMissing_DoesNotSetMissingHud()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(omit: "ReplaceHotbar"));
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
    }

    [Theory]
    [MemberData(nameof(HudKeyNames))]
    public void Parse_HudKeyCaseInsensitive(string key)
    {
        string json = CompleteJson().Replace($"\"{key}\"", $"\"{key.ToLowerInvariant()}\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(HudOff, r.Config);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"no\"")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("1.5")]
    public void Parse_InvalidHudValue_ErrorAndDefaultsOn(string raw)
    {
        foreach (string key in HudNames)
        {
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(null, (key, raw)));
            Assert.True(Get(r.Config, key), $"{key} = {raw}");
            Assert.Equal(With(HudOff, key, true), r.Config); // neighbours unaffected
            Assert.False(r.MissingHudKeys); // present but invalid is not missing
            Assert.False(r.NeedsRewrite);
            Assert.Contains(key, Assert.Single(r.Errors));
            Assert.Empty(r.Warnings);
        }
    }

    [Theory]
    [InlineData("\"true\"", true)]
    [InlineData("\" FALSE \"", false)]
    public void Parse_HudBoolString_LenientWithWarning(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(null, ("ReplaceIngameError", raw)));
        Assert.Equal(expected, r.Config.ReplaceIngameError);
        Assert.False(r.Config.ReplaceIngameDiscovery);
        Assert.Contains("ReplaceIngameError", Assert.Single(r.Warnings));
    }

    [Theory]
    [MemberData(nameof(HudKeyNames))]
    public void Parse_DuplicateHudKey_FirstWinsWithOneWarning(string key)
    {
        string json = CompleteJson(null, (key, $"false, \"{key.ToUpperInvariant()}\": true, \"{key}\": true"));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(HudOff, r.Config);
        Assert.False(r.MissingHudKeys);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains($"\"{key}\"", warning);
        Assert.Contains("more than once", warning);
    }

    [Fact]
    public void Parse_OldFileWithOnlyReplaceKeys_AllThreeFlagsCorrect()
    {
        // Written before the restyle and HUD groups (and before the batch 4 core-window keys).
        const string json = """
            {
              "ReplaceContainerDialog": false,
              "ReplaceHotbar": true,
              "ReplaceWaypointDialogs": false,
              "ReplaceWorldMapFrame": true,
              "ReplaceTitleBarMovableMenu": false,
              "ReplaceMachineDialogs": true,
              "ReplaceSelectorDialogs": false
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.True(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
        Assert.True(r.Config.ReplaceIngameError && r.Config.ReplaceIngameDiscovery);
        Assert.True(r.Config.MoveBlockInfoHud && r.Config.MoveToolModeIcon && r.Config.MoveHeldItemName);
        Assert.True(r.Config.RestyleGameOverlays && r.Config.RestyleStatbars && r.Config.RestyleItemTooltips && r.Config.RestyleKeyHints);
    }

    [Fact]
    public void Parse_FileWithReplaceAndRestyleKeysOnly_MissingHudOnly()
    {
        string json = CompleteJson(omit: "ReplaceIngameError");
        foreach (string key in HudNames.Skip(1))
        {
            json = json.Replace($",\n  \"{key}\": false", "");
        }
        Assert.DoesNotContain("Ingame", json);
        Assert.DoesNotContain("\"Move", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.True(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_EmptyObject_AllThreeFlags()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.True(r.MissingHudKeys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("42")]
    public void Parse_BlankOrMalformed_MissingHudNotSet(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingHudKeys);
    }

    [Fact]
    public void Parse_OnlyHudKeys_ReadsThemAndFlagsTheOthers()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceIngameError": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceIngameError = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.True(r.MissingHudKeys); // ReplaceIngameDiscovery missing
        Assert.Empty(r.Warnings);
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_HudKeysAfterRestyleKeys_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(HudOff);
        int previous = -1;
        foreach (string key in UixVanillaUiConfigJson.Keys.Concat(UixVanillaUiConfigJson.RestyleKeys))
        {
            int at = text.IndexOf($"\"{key}\": true", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order in:\n{text}");
            previous = at;
        }
        foreach (string key in UixVanillaUiConfigJson.HudKeys)
        {
            int at = text.IndexOf($"\"{key}\": false", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order in:\n{text}");
            previous = at;
        }
        Assert.True(text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal) > previous,
            $"HotbarIncompatibleMods must follow the HUD keys in:\n{text}");
    }

    public static IEnumerable<object[]> NewSwitchCombinations() =>
        Enumerable.Range(0, 64).Select(bits => new object[]
        {
            new UixVanillaUiConfig
            {
                ReplaceIngameError = (bits & 1) != 0,
                ReplaceIngameDiscovery = (bits & 2) != 0,
                RestyleGameOverlays = (bits & 4) != 0,
                RestyleStatbars = (bits & 8) != 0,
                RestyleItemTooltips = (bits & 16) != 0,
                RestyleKeyHints = (bits & 32) != 0,
                ReplaceHotbar = (bits & 1) == 0,
                // The three placement switches ride on the same 64 combinations with distinct bit patterns.
                MoveBlockInfoHud = (bits & 3) == 1,
                MoveToolModeIcon = (bits & 12) != 4,
                MoveHeldItemName = (bits & 48) == 32,
            },
        });

    [Theory]
    [MemberData(nameof(NewSwitchCombinations))]
    public void Serialize_RoundTripsThroughParse(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_FileMissingHudKeys_PreservesValuesAndClearsFlag()
    {
        // The host's rewrite path: parse (MissingHudKeys), write Serialize(result.Config), parse again.
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson(omit: "ReplaceIngameDiscovery",
            ("RestyleKeyHints", "false")));
        Assert.True(partial.MissingHudKeys);
        Assert.False(partial.Config.ReplaceIngameError);
        Assert.True(partial.Config.ReplaceIngameDiscovery);

        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        Assert.Contains("\"ReplaceIngameDiscovery\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.False(again.Config.RestyleKeyHints);
        Assert.False(again.MissingHudKeys);
        Assert.False(again.MissingRestyleKeys);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }
}
