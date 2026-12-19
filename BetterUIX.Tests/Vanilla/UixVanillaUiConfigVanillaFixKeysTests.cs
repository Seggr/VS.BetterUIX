using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The vanilla fix switches of the vanilla-UI config (<see cref="UixVanillaUiConfigJson.VanillaFixKeys"/>:
/// <c>CoalesceCraftingGridMatching</c>, the VS 1.22.7 backport of 1.23's crafting grid batching, then <c>CapMainMenuGcCatchUp</c>, covered
/// by <see cref="UixVanillaUiConfigCapMainMenuGcCatchUpKeyTests"/>), written after the cinematic keys and
/// before <c>HotbarIncompatibleMods</c>, with their own <see cref="UixVanillaUiConfigResult.MissingVanillaFixKeys"/> rewrite flag; the
/// migration that gives a file from before the switch the feature's default <c>IncompatibleMods</c> entry
/// (<see cref="UixVanillaUiConfigJson.WithDefaultEntry"/>), and the feature's place in <see cref="UixCompatFeatures"/> (yields to
/// <c>itemsyncfixes</c> by default).
/// </summary>
public class UixVanillaUiConfigVanillaFixKeysTests
{
    private const string CoalesceKey = "CoalesceCraftingGridMatching";
    private const string ItemSyncFixes = "itemsyncfixes";

    /// <summary>A complete document (the serialized defaults) with <paramref name="edit"/> applied to its root object.</summary>
    private static string DefaultJsonWith(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        edit(root);
        return root.ToJsonString();
    }

    private static void SetIncompatible(JsonObject root, string json)
    {
        Assert.True(root.ContainsKey(UixVanillaUiConfigJson.IncompatibleModsKey));
        root[UixVanillaUiConfigJson.IncompatibleModsKey] = JsonNode.Parse(json);
    }

    private static void RemoveCoalesce(JsonObject root)
    {
        Assert.True(root.Remove(CoalesceKey), CoalesceKey);
    }

    private static void AssertOnlyVanillaFixFlag(UixVanillaUiConfigResult r, bool expected)
    {
        Assert.Equal(expected, r.MissingVanillaFixKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.MissingCompatKeys);
        Assert.False(r.MissingFontKeys);
        Assert.False(r.MissingCinematicKeys);
        Assert.False(r.HasRetiredKeys);
    }

    private static Dictionary<string, IReadOnlyList<string>> ModMap(params (string Feature, string[] Ids)[] entries)
        => entries.ToDictionary(e => e.Feature, e => (IReadOnlyList<string>)e.Ids);

    // ---------- Defaults and keys ----------

    [Fact]
    public void Default_CoalesceCraftingGridMatching_IsTrue()
    {
        Assert.True(UixVanillaUiConfig.Default.CoalesceCraftingGridMatching);
        Assert.True(new UixVanillaUiConfig().CoalesceCraftingGridMatching);
    }

    [Fact]
    public void Keys_NameAndGroup()
    {
        Assert.Equal(CoalesceKey, UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey);
        Assert.Equal(new[] { CoalesceKey, UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey }, UixVanillaUiConfigJson.VanillaFixKeys);
        foreach (string key in UixVanillaUiConfigJson.VanillaFixKeys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModWorkaroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.CinematicKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RetiredKeys, StringComparer.OrdinalIgnoreCase);
            Assert.False(UixVanillaUiConfigJson.IsRetiredKey(key), key);
            Assert.Equal(typeof(bool), typeof(UixVanillaUiConfig).GetProperty(key)?.PropertyType);
        }
    }

    [Fact]
    public void IsKnownKey_CaseInsensitive_NearMissFalse()
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(CoalesceKey));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(CoalesceKey.ToLowerInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(CoalesceKey.ToUpperInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey("coalesceCraftingGridMatching"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(CoalesceKey + "s"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(" " + CoalesceKey));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CoalesceCraftingGrid"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CoalesceCraftingMatching"));
    }

    [Fact]
    public void EqualityAndHash_IncludeCoalesceCraftingGridMatching()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { CoalesceCraftingGridMatching = false };

        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, off with { });
        Assert.Equal(off.GetHashCode(), (off with { }).GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { CoalesceCraftingGridMatching = true });
    }

    // ---------- Round trip and order ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Serialize_RoundTrips(bool value)
    {
        var config = new UixVanillaUiConfig { CoalesceCraftingGridMatching = value };

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));

        Assert.Equal(value, r.Config.CoalesceCraftingGridMatching);
        Assert.Equal(config, r.Config);
        AssertOnlyVanillaFixFlag(r, false);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Serialize_WritesJsonBool()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(
            new UixVanillaUiConfig { CoalesceCraftingGridMatching = false }))!.AsObject();
        Assert.False(root[CoalesceKey]!.GetValue<bool>());

        root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        Assert.True(root[CoalesceKey]!.GetValue<bool>());
    }

    [Fact]
    public void Serialize_AfterCinematicHudSatietyCritical_BeforeHotbarIncompatibleMods()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        int at = Array.FindIndex(lines, l => l.StartsWith($"\"{UixVanillaUiConfigJson.CinematicHudSatietyCriticalKey}\"", StringComparison.Ordinal));
        Assert.True(at >= 0, text);

        Assert.StartsWith($"\"{CoalesceKey}\"", lines[at + 1]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey}\"", lines[at + 2]);
        // The chat copy keys (ChatKeys) sit between the vanilla fix switches and HotbarIncompatibleMods.
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.ChatCopyKey}\"", lines[at + 3]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.ChatCopyHistoryMaxKey}\"", lines[at + 4]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", lines[at + 5]);

        // Once at the top level (it also appears nested, as an IncompatibleMods entry), between the same neighbours.
        using var doc = System.Text.Json.JsonDocument.Parse(text);
        string[] topLevel = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(1, topLevel.Count(k => k == CoalesceKey));
        int key = Array.IndexOf(topLevel, CoalesceKey);
        Assert.Equal(UixVanillaUiConfigJson.CinematicHudSatietyCriticalKey, topLevel[key - 1]);
        Assert.Equal(UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey, topLevel[key + 1]);
        Assert.Equal(UixVanillaUiConfigJson.ChatCopyKey, topLevel[key + 2]);
    }

    // ---------- Parse ----------

    [Fact]
    public void Parse_MissingKey_SetsOnlyMissingVanillaFixKeys_DefaultTrue()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(RemoveCoalesce));

        Assert.True(r.Config.CoalesceCraftingGridMatching);
        AssertOnlyVanillaFixFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("\"Force\"", "Force")]
    [InlineData("\"off\"", "off")]
    [InlineData("\"yes\"", "yes")]
    [InlineData("1", null)]
    [InlineData("0", null)]
    [InlineData("null", null)]
    [InlineData("[]", null)]
    [InlineData("{}", null)]
    public void Parse_NonBoolValue_SwitchValueError_DefaultKept(string raw, string? stringValue)
    {
        string json = DefaultJsonWith(root => root[CoalesceKey] = JsonNode.Parse(raw));

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.True(r.Config.CoalesceCraftingGridMatching);
        string error = Assert.Single(r.Errors);
        Assert.Equal(UixCompatHints.SwitchValueError(CoalesceKey, stringValue, raw, true), error);
        Assert.StartsWith($"\"{CoalesceKey}\" must be true or false", error);
        AssertOnlyVanillaFixFlag(r, false);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\"true\"", true)]
    public void Parse_QuotedBool_LenientWithWarning(string raw, bool expected)
    {
        string json = DefaultJsonWith(root => root[CoalesceKey] = JsonNode.Parse(raw));

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(expected, r.Config.CoalesceCraftingGridMatching);
        Assert.Contains(r.Warnings, w => w.Contains($"\"{CoalesceKey}\"", StringComparison.Ordinal));
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_KeyCaseInsensitive()
    {
        string json = DefaultJsonWith(root =>
        {
            RemoveCoalesce(root);
            root[CoalesceKey.ToLowerInvariant()] = false;
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.False(r.Config.CoalesceCraftingGridMatching);
        Assert.False(r.MissingVanillaFixKeys);
    }

    // ---------- Migration: the default IncompatibleMods entry ----------

    [Fact]
    public void Parse_LacksKey_UserIncompatibleModsWithoutEntry_KeepsUserEntries_AddsDefaultEntry()
    {
        string json = DefaultJsonWith(root =>
        {
            RemoveCoalesce(root);
            SetIncompatible(root, "{\"RestyleInsets\":[\"a\"]}");
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        IReadOnlyDictionary<string, IReadOnlyList<string>> map = r.Config.IncompatibleMods;
        Assert.Equal(2, map.Count);
        Assert.Equal(new[] { "a" }, map[UixCompatFeatures.RestyleInsets]);
        Assert.Equal(new[] { ItemSyncFixes }, map[UixCompatFeatures.CoalesceCraftingGridMatching]);
        Assert.Equal(new[] { ItemSyncFixes }, r.Config.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching));
        AssertOnlyVanillaFixFlag(r, true);
        Assert.Empty(r.Warnings);

        // The rewrite shows the added entry in the file.
        JsonObject written = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(r.Config))!.AsObject();
        JsonObject incompatible = written[UixVanillaUiConfigJson.IncompatibleModsKey]!.AsObject();
        Assert.Equal(ItemSyncFixes, incompatible[CoalesceKey]!.AsArray().Single()!.GetValue<string>());
        Assert.Equal("a", incompatible[UixCompatFeatures.RestyleInsets]!.AsArray().Single()!.GetValue<string>());
    }

    [Theory]
    [InlineData("{\"CoalesceCraftingGridMatching\":[]}")]
    [InlineData("{\"coalescecraftinggridmatching\":[]}")]
    [InlineData("{\"COALESCECRAFTINGGRIDMATCHING\":[]}")]
    public void Parse_LacksKey_UserAlreadyHasFeatureEntry_AnyCase_UserValueKept(string incompatible)
    {
        string json = DefaultJsonWith(root =>
        {
            RemoveCoalesce(root);
            SetIncompatible(root, incompatible);
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        IReadOnlyList<string> entry = Assert.Single(r.Config.IncompatibleMods).Value;
        Assert.Empty(entry);
        Assert.Empty(r.Config.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching));
        Assert.True(r.MissingVanillaFixKeys);
    }

    [Fact]
    public void Parse_LacksKey_UserEntryWithOtherMods_Kept()
    {
        string json = DefaultJsonWith(root =>
        {
            RemoveCoalesce(root);
            SetIncompatible(root, "{\"CoalesceCraftingGridMatching\":[\"othermod\"]}");
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(new[] { "othermod" }, r.Config.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching));
    }

    [Fact]
    public void Parse_HasKey_UserIncompatibleModsWithoutEntry_Unchanged()
    {
        string json = DefaultJsonWith(root => SetIncompatible(root, "{\"RestyleInsets\":[\"a\"]}"));

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        KeyValuePair<string, IReadOnlyList<string>> only = Assert.Single(r.Config.IncompatibleMods);
        Assert.Equal(UixCompatFeatures.RestyleInsets, only.Key);
        Assert.Equal(new[] { "a" }, only.Value);
        Assert.Empty(r.Config.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching));
        AssertOnlyVanillaFixFlag(r, false);
    }

    [Fact]
    public void Parse_LacksKeyAndIncompatibleMods_DefaultsMapUnchanged()
    {
        string json = DefaultJsonWith(root =>
        {
            RemoveCoalesce(root);
            Assert.True(root.Remove(UixVanillaUiConfigJson.IncompatibleModsKey));
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Same(UixCompatFeatures.DefaultIncompatibleMods, r.Config.IncompatibleMods);
        Assert.True(r.MissingVanillaFixKeys);
        Assert.True(r.MissingCompatKeys);
    }

    // ---------- WithDefaultEntry ----------

    [Fact]
    public void WithDefaultEntry_NullMap_ReturnsDefaults()
    {
        Assert.Same(UixCompatFeatures.DefaultIncompatibleMods,
            UixVanillaUiConfigJson.WithDefaultEntry(null, UixCompatFeatures.CoalesceCraftingGridMatching));
        Assert.Same(UixCompatFeatures.DefaultIncompatibleMods,
            UixVanillaUiConfigJson.WithDefaultEntry(null, UixCompatFeatures.RestyleInsets));
    }

    [Theory]
    [InlineData("RestyleInsets")] // a feature without a default entry
    [InlineData("ReplaceHotbar")] // the hotbar keeps its own list
    [InlineData("GuiStyleBridge")]
    [InlineData("NotAFeature")]
    public void WithDefaultEntry_FeatureWithoutDefault_MapUnchanged(string feature)
    {
        var map = ModMap(("RestyleInsets", new[] { "a" }));

        IReadOnlyDictionary<string, IReadOnlyList<string>> result = UixVanillaUiConfigJson.WithDefaultEntry(map, feature);

        Assert.Same(map, result);
        Assert.Single(map);
    }

    [Fact]
    public void WithDefaultEntry_AddsEntry_NeverMutatesInput()
    {
        var map = ModMap(("RestyleInsets", new[] { "a" }));

        IReadOnlyDictionary<string, IReadOnlyList<string>> result =
            UixVanillaUiConfigJson.WithDefaultEntry(map, UixCompatFeatures.CoalesceCraftingGridMatching);

        Assert.NotSame(map, result);
        Assert.Single(map);
        Assert.False(map.ContainsKey(UixCompatFeatures.CoalesceCraftingGridMatching));
        Assert.Equal(2, result.Count);
        Assert.Equal(new[] { "a" }, result["RestyleInsets"]);
        Assert.Equal(new[] { ItemSyncFixes }, result[UixCompatFeatures.CoalesceCraftingGridMatching]);
        Assert.Equal(new[] { ItemSyncFixes }, result["coalescecraftinggridmatching"]); // case-insensitive lookup
        Assert.Throws<NotSupportedException>(
            () => ((IDictionary<string, IReadOnlyList<string>>)result)[UixCompatFeatures.RestyleInsets] = Array.Empty<string>());
    }

    [Fact]
    public void WithDefaultEntry_EmptyMap_GetsOnlyTheDefaultEntry()
    {
        var map = new Dictionary<string, IReadOnlyList<string>>();

        IReadOnlyDictionary<string, IReadOnlyList<string>> result =
            UixVanillaUiConfigJson.WithDefaultEntry(map, UixCompatFeatures.CoalesceCraftingGridMatching);

        KeyValuePair<string, IReadOnlyList<string>> only = Assert.Single(result);
        Assert.Equal(UixCompatFeatures.CoalesceCraftingGridMatching, only.Key);
        Assert.Equal(new[] { ItemSyncFixes }, only.Value);
        Assert.Empty(map);
    }

    [Theory]
    [InlineData("CoalesceCraftingGridMatching")]
    [InlineData("coalescecraftinggridmatching")]
    [InlineData("COALESCECRAFTINGGRIDMATCHING")]
    public void WithDefaultEntry_EntryPresentAnyCase_MapUnchanged(string existingKey)
    {
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            [existingKey] = Array.Empty<string>(),
        };

        IReadOnlyDictionary<string, IReadOnlyList<string>> result =
            UixVanillaUiConfigJson.WithDefaultEntry(map, UixCompatFeatures.CoalesceCraftingGridMatching);

        Assert.Same(map, result);
        Assert.Empty(Assert.Single(map).Value);
    }

    // ---------- UixCompatFeatures ----------

    [Fact]
    public void Features_All_ContainsCoalesce_BeforeGuiStyleBridge()
    {
        List<string> all = UixCompatFeatures.All.ToList();
        int at = all.IndexOf(UixCompatFeatures.CoalesceCraftingGridMatching);

        Assert.True(at >= 0);
        Assert.Equal(CoalesceKey, UixCompatFeatures.CoalesceCraftingGridMatching);
        Assert.Equal(UixCompatFeatures.GuiStyleBridge, all[at + 1]);
        Assert.Equal(1, all.Count(f => string.Equals(f, CoalesceKey, StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData("CoalesceCraftingGridMatching")]
    [InlineData("coalescecraftinggridmatching")]
    [InlineData("  COALESCECRAFTINGGRIDMATCHING ")]
    public void Features_Canonical_FindsCoalesce(string input)
    {
        Assert.Equal(UixCompatFeatures.CoalesceCraftingGridMatching, UixCompatFeatures.Canonical(input));
        Assert.True(UixCompatFeatures.IsKnown(input));
    }

    [Fact]
    public void Features_DefaultIncompatibleMods_Coalesce_IsItemSyncFixes()
    {
        Assert.Equal(new[] { ItemSyncFixes }, UixCompatFeatures.DefaultIncompatibleMods[UixCompatFeatures.CoalesceCraftingGridMatching]);
        Assert.Equal(new[] { ItemSyncFixes }, UixCompatFeatures.DefaultIncompatibleMods["coalescecraftinggridmatching"]);
    }

    [Fact]
    public void Features_ConfigKeyOf_Coalesce_IsItsOwnId()
    {
        Assert.Equal(CoalesceKey, UixCompatFeatures.ConfigKeyOf(UixCompatFeatures.CoalesceCraftingGridMatching));
    }

    [Fact]
    public void IncompatibleModsOf_Default_Coalesce_IsItemSyncFixes()
    {
        Assert.Equal(new[] { ItemSyncFixes }, UixVanillaUiConfig.Default.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching));
        Assert.Equal(new[] { ItemSyncFixes }, UixVanillaUiConfig.Default.IncompatibleModsOf("coalescecraftinggridmatching"));
    }

    [Fact]
    public void Decide_ItemSyncFixesEnabled_Yields_OtherwiseApplied()
    {
        IReadOnlyList<string> listed = UixVanillaUiConfig.Default.IncompatibleModsOf(UixCompatFeatures.CoalesceCraftingGridMatching);
        string[] enabled = { "somemod", ItemSyncFixes };
        IEnumerable<string> hits = listed.Where(id => enabled.Contains(id, StringComparer.OrdinalIgnoreCase));

        UixCompatDecision yielded = UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, hits);

        Assert.Equal(UixCompatOutcome.Yielded, yielded.Outcome);
        Assert.Equal(ItemSyncFixes, yielded.Owner);

        IEnumerable<string> noHits = listed.Where(id => id == "somemod");
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, noHits));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Force, null, null, hits));
    }
}
