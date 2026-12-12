using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Yield-mode settings of the vanilla-UI config: <see cref="UixVanillaUiConfig.CompatModes"/>,
/// <see cref="UixVanillaUiConfig.CompatIgnoreOwners"/> and <see cref="UixVanillaUiConfig.IncompatibleMods"/>
/// (<see cref="UixVanillaUiConfigJson.CompatKeys"/>, written last after MainMenuBackgroundFile, with their own
/// <see cref="UixVanillaUiConfigResult.MissingCompatKeys"/> rewrite flag), plus <see cref="UixVanillaUiConfig.CompatModeOf"/> and
/// <see cref="UixVanillaUiConfig.IncompatibleModsOf"/>.
/// </summary>
public class UixVanillaUiConfigCompatKeysTests
{
    private const string ModesKey = UixVanillaUiConfigJson.CompatModesKey;
    private const string OwnersKey = UixVanillaUiConfigJson.CompatIgnoreOwnersKey;
    private const string IncompatibleKey = UixVanillaUiConfigJson.IncompatibleModsKey;

    private static Dictionary<string, UixCompatMode> Modes(params (string Feature, UixCompatMode Mode)[] entries)
        => entries.ToDictionary(e => e.Feature, e => e.Mode);

    private static Dictionary<string, IReadOnlyList<string>> ModMap(params (string Feature, string[] Ids)[] entries)
        => entries.ToDictionary(e => e.Feature, e => (IReadOnlyList<string>)e.Ids);

    /// <summary>The default document with <paramref name="edit"/> applied to its root object.</summary>
    private static string DefaultJsonWith(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        edit(root);
        return root.ToJsonString();
    }

    private static UixVanillaUiConfigResult ParseWith(string key, string raw)
        => UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[key] = JsonNode.Parse(raw)));

    private static void AssertNoOtherFlags(UixVanillaUiConfigResult r)
    {
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
    }

    // ---------- Defaults and keys ----------

    [Fact]
    public void Defaults()
    {
        foreach (UixVanillaUiConfig c in new[] { UixVanillaUiConfig.Default, new UixVanillaUiConfig() })
        {
            Assert.Empty(c.CompatModes);
            Assert.Empty(c.CompatIgnoreOwners);
            Assert.Same(UixCompatFeatures.DefaultIncompatibleMods, c.IncompatibleMods);
        }
    }

    [Fact]
    public void CompatKeys_NamesOrderAndGroup()
    {
        Assert.Equal("CompatModes", ModesKey);
        Assert.Equal("CompatIgnoreOwners", OwnersKey);
        Assert.Equal("IncompatibleMods", IncompatibleKey);
        Assert.Equal(new[] { ModesKey, OwnersKey, IncompatibleKey }, UixVanillaUiConfigJson.CompatKeys);
        foreach (string key in UixVanillaUiConfigJson.CompatKeys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        }
    }

    [Theory]
    [InlineData("CompatModes")]
    [InlineData("compatmodes")]
    [InlineData("COMPATMODES")]
    [InlineData("CompatIgnoreOwners")]
    [InlineData("compatignoreowners")]
    [InlineData("IncompatibleMods")]
    [InlineData("incompatiblemods")]
    public void IsKnownKey_CompatKeys_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("CompatMode")]
    [InlineData("CompatIgnoreOwner")]
    [InlineData("IncompatibleMod")]
    [InlineData(" CompatModes")]
    public void IsKnownKey_CompatNearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    // ---------- CompatModeOf ----------

    [Fact]
    public void CompatModeOf_DefaultIsAuto_ForEveryFeature()
    {
        foreach (string feature in UixCompatFeatures.All)
        {
            Assert.Equal(UixCompatMode.Auto, UixVanillaUiConfig.Default.CompatModeOf(feature, enabled: true));
        }
    }

    [Fact]
    public void CompatModeOf_SwitchFalse_IsOff_WhateverTheEntry()
    {
        var config = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force)) };
        Assert.Equal(UixCompatMode.Off, config.CompatModeOf("ReplaceHotbar", enabled: false));
        Assert.Equal(UixCompatMode.Off, UixVanillaUiConfig.Default.CompatModeOf("ReplaceHotbar", enabled: false));
    }

    [Theory]
    [InlineData(UixCompatMode.Auto)]
    [InlineData(UixCompatMode.Force)]
    [InlineData(UixCompatMode.Off)]
    public void CompatModeOf_OwnEntry(UixCompatMode mode)
    {
        var config = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceHotbar", mode)) };
        Assert.Equal(mode, config.CompatModeOf("ReplaceHotbar", enabled: true));
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf("RestyleInsets", enabled: true));
    }

    [Theory]
    [InlineData("ReplaceMachineDialogs", "ReplaceQuernDialog")]
    [InlineData("ReplaceMachineDialogs", "ReplaceBarrelDialog")]
    [InlineData("ReplaceMachineDialogs", "ReplaceFirepitDialog")]
    [InlineData("ReplaceContainerDialog", "ReplaceCreatureContents")]
    [InlineData("RestyleKeyHints", "RestyleInteractionHelp")]
    public void CompatModeOf_SubFeature_InheritsSwitchKeyMode(string switchKey, string subFeature)
    {
        var config = new UixVanillaUiConfig { CompatModes = Modes((switchKey, UixCompatMode.Force)) };
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf(subFeature, enabled: true));
        Assert.Equal(UixCompatMode.Off, config.CompatModeOf(subFeature, enabled: false));
    }

    [Fact]
    public void CompatModeOf_OwnEntry_BeatsSwitchKeyEntry()
    {
        var config = new UixVanillaUiConfig
        {
            CompatModes = Modes(("ReplaceContainerDialog", UixCompatMode.Off), ("ReplaceCreatureContents", UixCompatMode.Force)),
        };
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf("ReplaceCreatureContents", enabled: true));
        Assert.Equal(UixCompatMode.Off, config.CompatModeOf("ReplaceContainerDialog", enabled: true));

        // Order of the entries does not matter.
        var reversed = new UixVanillaUiConfig
        {
            CompatModes = Modes(("ReplaceCreatureContents", UixCompatMode.Force), ("ReplaceContainerDialog", UixCompatMode.Off)),
        };
        Assert.Equal(UixCompatMode.Force, reversed.CompatModeOf("ReplaceCreatureContents", enabled: true));
    }

    [Fact]
    public void CompatModeOf_SwitchKeyEntry_DoesNotLeakToUnrelatedFeatures()
    {
        var config = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceMachineDialogs", UixCompatMode.Off)) };
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf("ReplaceContainerDialog", enabled: true));
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf("ReplaceCreatureContents", enabled: true));
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf("GuiStyleBridge", enabled: true));
    }

    [Fact]
    public void CompatModeOf_CaseInsensitive_EvenWithOrdinalDictionary()
    {
        var config = new UixVanillaUiConfig
        {
            CompatModes = new Dictionary<string, UixCompatMode>(StringComparer.Ordinal)
            {
                ["replacehotbar"] = UixCompatMode.Force,
                ["REPLACEMACHINEDIALOGS"] = UixCompatMode.Off,
            },
        };
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf("ReplaceHotbar", enabled: true));
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf("REPLACEHOTBAR", enabled: true));
        Assert.Equal(UixCompatMode.Off, config.CompatModeOf("ReplaceQuernDialog", enabled: true));
    }

    [Fact]
    public void CompatModeOf_GuiStyleBridge_OwnEntryOnly()
    {
        var config = new UixVanillaUiConfig { CompatModes = Modes(("GuiStyleBridge", UixCompatMode.Force)) };
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf(UixCompatFeatures.GuiStyleBridge, enabled: true));
    }

    [Fact]
    public void CompatModeOf_NullModes_IsAuto()
    {
        var config = new UixVanillaUiConfig { CompatModes = null! };
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf("ReplaceQuernDialog", enabled: true));
        Assert.Equal(UixCompatMode.Off, config.CompatModeOf("ReplaceQuernDialog", enabled: false));
    }

    // ---------- IncompatibleModsOf ----------

    [Fact]
    public void IncompatibleModsOf_Hotbar_Default_IsHotbarList()
    {
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, UixVanillaUiConfig.Default.IncompatibleModsOf("ReplaceHotbar"));
        Assert.Equal(new[] { "hudui", "openhand", "esconfiggui" }, UixVanillaUiConfig.Default.IncompatibleModsOf("replacehotbar"));
    }

    [Fact]
    public void IncompatibleModsOf_Hotbar_MergesMapEntry_HotbarListFirst_NoDuplicates()
    {
        var config = new UixVanillaUiConfig
        {
            HotbarIncompatibleMods = new[] { "hudui", "openhand" },
            IncompatibleMods = ModMap(("ReplaceHotbar", new[] { "openhand", "extra", "HUDUI", "extra" })),
        };
        Assert.Equal(new[] { "hudui", "openhand", "extra" }, config.IncompatibleModsOf("ReplaceHotbar"));
    }

    [Fact]
    public void IncompatibleModsOf_Hotbar_NullLists()
    {
        var noHotbarList = new UixVanillaUiConfig
        {
            HotbarIncompatibleMods = null!,
            IncompatibleMods = ModMap(("ReplaceHotbar", new[] { "x" })),
        };
        Assert.Equal(new[] { "x" }, noHotbarList.IncompatibleModsOf("ReplaceHotbar"));

        var noMap = new UixVanillaUiConfig { IncompatibleMods = null! };
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, noMap.IncompatibleModsOf("ReplaceHotbar"));
        Assert.Empty(noMap.IncompatibleModsOf("RestyleBlockInfoHud"));
    }

    [Fact]
    public void IncompatibleModsOf_OtherFeatures_FromMapOnly()
    {
        UixVanillaUiConfig d = UixVanillaUiConfig.Default;
        Assert.Equal(new[] { "fancyhud" }, d.IncompatibleModsOf("RestyleBlockInfoHud"));
        Assert.Equal(new[] { "fancyhud" }, d.IncompatibleModsOf("restyleblockinfohud"));
        Assert.Equal(new[] { "esconfiggui" }, d.IncompatibleModsOf("RestyleSlotTints"));
        Assert.Empty(d.IncompatibleModsOf("RestyleInsets"));
        Assert.Empty(d.IncompatibleModsOf("NotAFeature"));
    }

    [Fact]
    public void IncompatibleModsOf_MapLookup_CaseInsensitive_WithOrdinalDictionary()
    {
        var config = new UixVanillaUiConfig
        {
            IncompatibleMods = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["restyleinsets"] = new[] { "a", "b" },
            },
        };
        Assert.Equal(new[] { "a", "b" }, config.IncompatibleModsOf("RestyleInsets"));
    }

    // ---------- Equality ----------

    [Fact]
    public void Equality_NewCollections_ComparedByContent()
    {
        var a = new UixVanillaUiConfig
        {
            CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force), ("RestyleInsets", UixCompatMode.Off)),
            CompatIgnoreOwners = new List<string> { "a.mod", "b.mod" },
            IncompatibleMods = ModMap(("ReplaceHotbar", new[] { "x" }), ("RestyleInsets", new[] { "y", "z" })),
        };
        var b = new UixVanillaUiConfig
        {
            CompatModes = Modes(("RestyleInsets", UixCompatMode.Off), ("ReplaceHotbar", UixCompatMode.Force)),
            CompatIgnoreOwners = new[] { "a.mod", "b.mod" },
            IncompatibleMods = ModMap(("RestyleInsets", new[] { "y", "z" }), ("ReplaceHotbar", new[] { "x" })),
        };
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_MapKeys_CaseInsensitive()
    {
        var a = new UixVanillaUiConfig
        {
            CompatModes = Modes(("replacehotbar", UixCompatMode.Force)),
            IncompatibleMods = ModMap(("restyleinsets", new[] { "y" })),
        };
        var b = new UixVanillaUiConfig
        {
            CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force)),
            IncompatibleMods = ModMap(("RestyleInsets", new[] { "y" })),
        };
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DefaultIncompatibleMods_CopyEqualsDefault()
    {
        var copy = new UixVanillaUiConfig
        {
            IncompatibleMods = UixCompatFeatures.DefaultIncompatibleMods.ToDictionary(p => p.Key, p => (IReadOnlyList<string>)p.Value.ToArray()),
        };
        Assert.Equal(UixVanillaUiConfig.Default, copy);
        Assert.Equal(UixVanillaUiConfig.Default.GetHashCode(), copy.GetHashCode());
    }

    public static IEnumerable<object[]> ChangedConfigs() => new[]
    {
        new object[] { "mode added", UixVanillaUiConfig.Default with { CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force)) } },
        new object[] { "owner added", UixVanillaUiConfig.Default with { CompatIgnoreOwners = new[] { "a.mod" } } },
        new object[] { "map emptied", UixVanillaUiConfig.Default with { IncompatibleMods = ModMap() } },
        new object[] { "map entry changed", UixVanillaUiConfig.Default with
        {
            IncompatibleMods = UixCompatFeatures.DefaultIncompatibleMods
                .ToDictionary(p => p.Key, p => p.Key == "RestyleBlockInfoHud" ? (IReadOnlyList<string>)new[] { "other" } : p.Value),
        } },
    };

    [Theory]
    [MemberData(nameof(ChangedConfigs))]
    public void Equality_DiffersFromDefault(string label, UixVanillaUiConfig changed)
    {
        Assert.NotEqual(UixVanillaUiConfig.Default, changed);
        UixVanillaUiConfig copy = changed with { };
        Assert.Equal(changed, copy);
        Assert.Equal(changed.GetHashCode(), copy.GetHashCode());
        Assert.NotNull(label);
    }

    [Fact]
    public void Equality_DifferentModeValue_NotEqual()
    {
        var force = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force)) };
        var off = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Off)) };
        var other = new UixVanillaUiConfig { CompatModes = Modes(("RestyleInsets", UixCompatMode.Force)) };
        Assert.NotEqual(force, off);
        Assert.NotEqual(force, other);
    }

    [Fact]
    public void Equality_OwnersOrderAndCase_Matter()
    {
        var ab = new UixVanillaUiConfig { CompatIgnoreOwners = new[] { "a", "b" } };
        Assert.NotEqual(ab, new UixVanillaUiConfig { CompatIgnoreOwners = new[] { "b", "a" } });
        Assert.NotEqual(ab, new UixVanillaUiConfig { CompatIgnoreOwners = new[] { "A", "b" } });
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_CompatKeysWrittenLast_AfterMainMenuBackgroundFile()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        List<string> names = root.Select(p => p.Key).ToList();
        int file = names.IndexOf(UixVanillaUiConfigJson.MainMenuBackgroundFileKey);
        Assert.True(file >= 0);
        // The UI font keys (UiFontWeight, UiFontItalic) sit between MainMenuBackgroundFile and the compat keys, which stay last.
        Assert.Equal(UixVanillaUiConfigJson.FontKeys.Concat(new[] { ModesKey, OwnersKey, IncompatibleKey }), names.Skip(file + 1));
    }

    [Fact]
    public void Serialize_Default_WritesEmptyModesOwners_AndDefaultMap()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        Assert.Empty(root[ModesKey]!.AsObject());
        Assert.Empty(root[OwnersKey]!.AsArray());
        JsonObject map = root[IncompatibleKey]!.AsObject();
        Assert.Equal(UixCompatFeatures.DefaultIncompatibleMods.Count, map.Count);
        Assert.Equal(new[] { "fancyhud" }, map["RestyleBlockInfoHud"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    [Fact]
    public void Serialize_CanonicalisesFeatureNames_DropsUnknown()
    {
        var config = new UixVanillaUiConfig
        {
            CompatModes = Modes(("replacehotbar", UixCompatMode.Off), ("Bogus", UixCompatMode.Force)),
            IncompatibleMods = ModMap(("restyleinsets", new[] { " A ", "a", "" }), ("Bogus", new[] { "x" })),
        };
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(config))!.AsObject();
        JsonObject modes = root[ModesKey]!.AsObject();
        Assert.Equal(new[] { "ReplaceHotbar" }, modes.Select(p => p.Key));
        Assert.Equal("Off", modes["ReplaceHotbar"]!.GetValue<string>());
        JsonObject map = root[IncompatibleKey]!.AsObject();
        Assert.Equal(new[] { "RestyleInsets" }, map.Select(p => p.Key));
        Assert.Equal(new[] { "a" }, map["RestyleInsets"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    // ---------- Parse: round trip and missing keys ----------

    [Fact]
    public void RoundTrip_Default_NoWarningsNoFlags()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default));
        Assert.Empty(r.Warnings);
        AssertNoOtherFlags(r);
        Assert.False(r.MissingCompatKeys);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void RoundTrip_Custom_NoWarningsNoFlags()
    {
        var config = new UixVanillaUiConfig
        {
            CompatModes = Modes(("ReplaceHotbar", UixCompatMode.Force), ("ReplaceContainerDialog", UixCompatMode.Off),
                ("GuiStyleBridge", UixCompatMode.Auto)),
            CompatIgnoreOwners = new[] { "Some.Mod", "other" },
            IncompatibleMods = ModMap(("ReplaceHotbar", new[] { "x" }), ("RestyleInsets", new[] { "a", "b" }),
                ("RestyleKeyHints", Array.Empty<string>())),
        };
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Empty(r.Warnings);
        AssertNoOtherFlags(r);
        Assert.False(r.MissingCompatKeys);
        Assert.Equal(config, r.Config);
        Assert.Equal(UixCompatMode.Off, r.Config.CompatModeOf("ReplaceCreatureContents", enabled: true));
    }

    /// <summary>
    /// The machine-dialog sub-features (quern / barrel / firepit) inherit a mode set for their switch key ReplaceMachineDialogs
    /// (<see cref="UixCompatFeatures.ConfigKeyOf"/>, <see cref="UixVanillaUiConfig.CompatModeOf"/>), so the file must accept that key.
    /// </summary>
    [Fact]
    public void Parse_Modes_SwitchKeyOfSubFeatures_IsAcceptedAndRoundTrips()
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "{\"ReplaceMachineDialogs\": \"Off\"}");
        Assert.Empty(r.Warnings);
        Assert.Equal(UixCompatMode.Off, r.Config.CompatModeOf("ReplaceQuernDialog", enabled: true));

        var config = new UixVanillaUiConfig { CompatModes = Modes(("ReplaceMachineDialogs", UixCompatMode.Off)) };
        UixVanillaUiConfigResult round = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(UixCompatMode.Off, round.Config.CompatModeOf("ReplaceFirepitDialog", enabled: true));
    }

    [Theory]
    [InlineData(ModesKey)]
    [InlineData(OwnersKey)]
    [InlineData(IncompatibleKey)]
    public void Parse_MissingCompatKey_SetsOnlyMissingCompatKeys(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root.Remove(key)));
        Assert.True(r.MissingCompatKeys);
        AssertNoOtherFlags(r);
        Assert.Empty(r.Warnings);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_AllCompatKeysMissing_DefaultsAndFlag()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root =>
        {
            foreach (string key in UixVanillaUiConfigJson.CompatKeys)
            {
                root.Remove(key);
            }
        }));
        Assert.True(r.MissingCompatKeys);
        AssertNoOtherFlags(r);
        Assert.Empty(r.Warnings);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.Equal(new[] { "fancyhud" }, r.Config.IncompatibleModsOf("RestyleBlockInfoHud"));
    }

    [Fact]
    public void Parse_CompatKeyNames_CaseInsensitive()
    {
        string json = DefaultJsonWith(root =>
        {
            root.Remove(ModesKey);
            root["compatmodes"] = JsonNode.Parse("{\"ReplaceHotbar\": \"Force\"}");
        });
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Empty(r.Warnings);
        Assert.False(r.MissingCompatKeys);
        Assert.Equal(UixCompatMode.Force, r.Config.CompatModeOf("ReplaceHotbar", enabled: true));
    }

    // ---------- Parse: CompatModes ----------

    [Fact]
    public void Parse_Modes_CaseInsensitiveValuesAndCanonicalFeatureNames()
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "{\"replacehotbar\": \"FORCE\", \"RestyleInsets\": \" off \", \"GUISTYLEBRIDGE\": \"auto\"}");
        Assert.Empty(r.Warnings);
        Assert.Equal(3, r.Config.CompatModes.Count);
        Assert.Contains("ReplaceHotbar", r.Config.CompatModes.Keys);
        Assert.Contains("GuiStyleBridge", r.Config.CompatModes.Keys);
        Assert.Equal(UixCompatMode.Force, r.Config.CompatModeOf("ReplaceHotbar", enabled: true));
        Assert.Equal(UixCompatMode.Off, r.Config.CompatModeOf("RestyleInsets", enabled: true));
    }

    [Fact]
    public void Parse_Modes_UnknownFeature_WarnsAndIgnored()
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "{\"Bogus\": \"Force\", \"ReplaceHotbar\": \"Off\"}");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("Bogus", warning);
        Assert.Contains("unknown feature", warning);
        Assert.Equal(new[] { "ReplaceHotbar" }, r.Config.CompatModes.Keys);
        Assert.False(r.MissingCompatKeys);
    }

    [Theory]
    [InlineData("\"sometimes\"")]
    [InlineData("\"\"")]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[\"Force\"]")]
    public void Parse_Modes_InvalidMode_WarnsAndUsesAuto(string raw)
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "{\"ReplaceHotbar\": " + raw + ", \"RestyleInsets\": \"Force\"}");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("ReplaceHotbar", warning);
        Assert.Equal(UixCompatMode.Auto, r.Config.CompatModeOf("ReplaceHotbar", enabled: true));
        Assert.Equal(UixCompatMode.Force, r.Config.CompatModeOf("RestyleInsets", enabled: true));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"Force\"")]
    [InlineData("1")]
    [InlineData("true")]
    public void Parse_Modes_NonObject_WarnsAndEmpty(string raw)
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, raw);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains(ModesKey, warning);
        Assert.Empty(r.Config.CompatModes);
        Assert.False(r.MissingCompatKeys);
    }

    [Fact]
    public void Parse_Modes_Null_AcceptedSilently()
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "null");
        Assert.Empty(r.Warnings);
        Assert.False(r.MissingCompatKeys);
        Assert.Empty(r.Config.CompatModes);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_Modes_SameFeatureTwiceDifferentCase_FirstWinsWithWarning()
    {
        UixVanillaUiConfigResult r = ParseWith(ModesKey, "{\"ReplaceHotbar\": \"Force\", \"replacehotbar\": \"Off\"}");
        Assert.Single(r.Warnings);
        Assert.Equal(UixCompatMode.Force, r.Config.CompatModeOf("ReplaceHotbar", enabled: true));
    }

    // ---------- Parse: CompatIgnoreOwners ----------

    [Fact]
    public void Parse_Owners_TrimmedAndDeduplicated_CaseKept_FirstWins()
    {
        UixVanillaUiConfigResult r = ParseWith(OwnersKey, "[\" Some.Mod \", \"some.mod\", \"other\", \"SOME.MOD\", \"other \"]");
        Assert.Empty(r.Warnings);
        Assert.Equal(new[] { "Some.Mod", "other" }, r.Config.CompatIgnoreOwners);
    }

    [Fact]
    public void Parse_Owners_InvalidEntries_WarnAndAreSkipped()
    {
        UixVanillaUiConfigResult r = ParseWith(OwnersKey, "[\"a\", \"\", \"  \", 5, null, {}, \"b\"]");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains(OwnersKey, warning);
        Assert.Equal(new[] { "a", "b" }, r.Config.CompatIgnoreOwners);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("\"a.mod\"")]
    [InlineData("3")]
    public void Parse_Owners_NonArray_WarnsAndEmpty(string raw)
    {
        UixVanillaUiConfigResult r = ParseWith(OwnersKey, raw);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains(OwnersKey, warning);
        Assert.Empty(r.Config.CompatIgnoreOwners);
        Assert.False(r.MissingCompatKeys);
    }

    [Fact]
    public void Parse_Owners_Null_AcceptedSilently()
    {
        UixVanillaUiConfigResult r = ParseWith(OwnersKey, "null");
        Assert.Empty(r.Warnings);
        Assert.False(r.MissingCompatKeys);
        Assert.Empty(r.Config.CompatIgnoreOwners);
    }

    // ---------- Parse: IncompatibleMods ----------

    [Fact]
    public void Parse_IncompatibleMods_ObjectReplacesDefaults()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"ReplaceHotbar\": [\"x\"]}");
        Assert.Empty(r.Warnings);
        Assert.Equal(new[] { "ReplaceHotbar" }, r.Config.IncompatibleMods.Keys);
        Assert.Empty(r.Config.IncompatibleModsOf("RestyleBlockInfoHud")); // default entry not merged back
        Assert.Equal(new[] { "hudui", "openhand", "esconfiggui", "x" }, r.Config.IncompatibleModsOf("ReplaceHotbar"));
    }

    [Fact]
    public void Parse_IncompatibleMods_EmptyObject_NoEntries()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{}");
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Config.IncompatibleMods);
        Assert.NotEqual(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_IncompatibleMods_IdsSanitisedAndDeduplicated_FeatureCanonical()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"restyleinsets\": [\" FancyHud \", \"fancyhud\", \"other\"]}");
        Assert.Empty(r.Warnings);
        Assert.Equal(new[] { "RestyleInsets" }, r.Config.IncompatibleMods.Keys);
        Assert.Equal(new[] { "fancyhud", "other" }, r.Config.IncompatibleMods["RestyleInsets"]);
    }

    [Fact]
    public void Parse_IncompatibleMods_InvalidEntries_WarnAndAreSkipped()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"RestyleInsets\": [\"a\", 1, \"\", null, \"b\"]}");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("RestyleInsets", warning);
        Assert.Equal(new[] { "a", "b" }, r.Config.IncompatibleMods["RestyleInsets"]);
    }

    [Fact]
    public void Parse_IncompatibleMods_UnknownFeature_WarnsAndIgnored()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"Bogus\": [\"x\"], \"RestyleInsets\": [\"y\"]}");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("Bogus", warning);
        Assert.Contains("unknown feature", warning);
        Assert.Equal(new[] { "RestyleInsets" }, r.Config.IncompatibleMods.Keys);
    }

    [Theory]
    [InlineData("\"x\"")]
    [InlineData("{}")]
    [InlineData("1")]
    [InlineData("null")]
    public void Parse_IncompatibleMods_FeatureValueNotArray_WarnsAndIgnored(string raw)
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"RestyleInsets\": " + raw + ", \"RestyleSlotTints\": [\"y\"]}");
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("RestyleInsets", warning);
        Assert.Equal(new[] { "RestyleSlotTints" }, r.Config.IncompatibleMods.Keys);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[\"fancyhud\"]")]
    [InlineData("\"fancyhud\"")]
    [InlineData("1")]
    public void Parse_IncompatibleMods_NonObject_WarnsAndUsesDefaults(string raw)
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, raw);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains(IncompatibleKey, warning);
        Assert.Same(UixCompatFeatures.DefaultIncompatibleMods, r.Config.IncompatibleMods);
        Assert.False(r.MissingCompatKeys);
    }

    [Fact]
    public void Parse_IncompatibleMods_Null_UsesDefaults()
    {
        // Same contract as HotbarIncompatibleMods: a non-object (null included) falls back to the defaults (with a warning).
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "null");
        Assert.False(r.MissingCompatKeys);
        Assert.Same(UixCompatFeatures.DefaultIncompatibleMods, r.Config.IncompatibleMods);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_IncompatibleModsMap_DoesNotTouchHotbarList()
    {
        UixVanillaUiConfigResult r = ParseWith(IncompatibleKey, "{\"ReplaceHotbar\": [\"x\"]}");
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, r.Config.HotbarIncompatibleMods);
    }

    // ---------- SanitizeOwner ----------

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" Some.Mod ", "Some.Mod")]
    [InlineData("a", "a")]
    public void SanitizeOwner_TrimsKeepsCase_NullWhenBlank(string? input, string? expected)
    {
        Assert.Equal(expected, UixVanillaUiConfigJson.SanitizeOwner(input));
    }
}
