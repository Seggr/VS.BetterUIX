using System;
using System.Linq;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The <c>CapMainMenuGcCatchUp</c> vanilla fix switch (<see cref="UixVanillaUiConfig.CapMainMenuGcCatchUp"/>, default true): second of
/// <see cref="UixVanillaUiConfigJson.VanillaFixKeys"/>, written after <c>CoalesceCraftingGridMatching</c> and before
/// <c>HotbarIncompatibleMods</c>; a missing key sets only <see cref="UixVanillaUiConfigResult.MissingVanillaFixKeys"/> and, unlike the
/// crafting grid switch, adds no <c>IncompatibleMods</c> entry.
/// </summary>
public class UixVanillaUiConfigCapMainMenuGcCatchUpKeyTests
{
    private const string Key = "CapMainMenuGcCatchUp";

    private static string DefaultJsonWith(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        edit(root);
        return root.ToJsonString();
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

    [Fact]
    public void Default_IsTrue()
    {
        Assert.True(UixVanillaUiConfig.Default.CapMainMenuGcCatchUp);
        Assert.True(new UixVanillaUiConfig().CapMainMenuGcCatchUp);
    }

    [Fact]
    public void Key_NameAndGroup_AfterCoalesce()
    {
        Assert.Equal(Key, UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey);
        Assert.Equal(new[] { UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey, Key }, UixVanillaUiConfigJson.VanillaFixKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModWorkaroundKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RetiredKeys, StringComparer.OrdinalIgnoreCase);
        Assert.False(UixVanillaUiConfigJson.IsRetiredKey(Key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(Key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(Key.ToLowerInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(Key + "s"));
        Assert.Equal(typeof(bool), typeof(UixVanillaUiConfig).GetProperty(Key)?.PropertyType);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheSwitch()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { CapMainMenuGcCatchUp = false };

        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, off with { });
        Assert.Equal(off.GetHashCode(), (off with { }).GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { CapMainMenuGcCatchUp = true });
        // Independent of the other vanilla fix switch.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { CoalesceCraftingGridMatching = false });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Serialize_RoundTrips_WritesJsonBool(bool value)
    {
        var config = new UixVanillaUiConfig { CapMainMenuGcCatchUp = value };
        string text = UixVanillaUiConfigJson.Serialize(config);

        Assert.Equal(value, JsonNode.Parse(text)![Key]!.GetValue<bool>());
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.CapMainMenuGcCatchUp);
        Assert.Equal(config, r.Config);
        AssertOnlyVanillaFixFlag(r, false);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Serialize_AfterCoalesce_BeforeHotbarIncompatibleMods()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        using var doc = System.Text.Json.JsonDocument.Parse(text);
        string[] topLevel = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(1, topLevel.Count(k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase)));
        int at = Array.IndexOf(topLevel, Key);
        Assert.Equal(UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey, topLevel[at - 1]);
        // The chat copy keys (ChatKeys) follow the vanilla fix switches, then HotbarIncompatibleMods.
        Assert.Equal(UixVanillaUiConfigJson.ChatCopyKey, topLevel[at + 1]);
        Assert.Equal(UixVanillaUiConfigJson.ChatCopyHistoryMaxKey, topLevel[at + 2]);
        Assert.Equal(UixVanillaUiConfigJson.HotbarIncompatibleModsKey, topLevel[at + 3]);
    }

    [Fact]
    public void Parse_MissingKey_SetsOnlyMissingVanillaFixKeys_DefaultTrue_NoIncompatibleModsMigration()
    {
        string json = DefaultJsonWith(root => Assert.True(root.Remove(Key), Key));

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.True(r.Config.CapMainMenuGcCatchUp);
        AssertOnlyVanillaFixFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
        // Only a missing CoalesceCraftingGridMatching migrates IncompatibleMods: the parsed config equals the defaults.
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Fact]
    public void Parse_MissingKey_WithFalseOthers_KeepsThem()
    {
        string json = DefaultJsonWith(root =>
        {
            Assert.True(root.Remove(Key));
            root[UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey] = false;
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.True(r.Config.CapMainMenuGcCatchUp);
        Assert.False(r.Config.CoalesceCraftingGridMatching);
        Assert.True(r.MissingVanillaFixKeys);
    }

    [Fact]
    public void Parse_False_Read()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[Key] = false));

        Assert.False(r.Config.CapMainMenuGcCatchUp);
        AssertOnlyVanillaFixFlag(r, false);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_KeyCaseInsensitive()
    {
        string json = DefaultJsonWith(root =>
        {
            Assert.True(root.Remove(Key));
            root[Key.ToLowerInvariant()] = false;
        });

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.False(r.Config.CapMainMenuGcCatchUp);
        Assert.False(r.MissingVanillaFixKeys);
    }

    [Theory]
    [InlineData("\"off\"", "off")]
    [InlineData("1", null)]
    [InlineData("null", null)]
    [InlineData("[]", null)]
    public void Parse_NonBoolValue_SwitchValueError_DefaultKept(string raw, string? stringValue)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[Key] = JsonNode.Parse(raw)));

        Assert.True(r.Config.CapMainMenuGcCatchUp);
        Assert.Equal(UixCompatHints.SwitchValueError(Key, stringValue, raw, true), Assert.Single(r.Errors));
        AssertOnlyVanillaFixFlag(r, false);
    }
}
