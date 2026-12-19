using System;
using System.Linq;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The chat copy settings of the vanilla-UI config (<see cref="UixVanillaUiConfigJson.ChatKeys"/>): the switch <c>ChatCopy</c> (default
/// true) and the whole number <c>ChatCopyHistoryMax</c> (default 500, clamped to [30, 5000] and fractions rounded with a warning, a quoted
/// number read with a warning, a non-number keeps the default with a warning), written after the vanilla fix switches and before
/// <c>HotbarIncompatibleMods</c>; a missing one sets only <see cref="UixVanillaUiConfigResult.MissingChatKeys"/>.
/// </summary>
public class UixVanillaUiConfigChatKeysTests
{
    private const string CopyKey = "ChatCopy";
    private const string MaxKey = "ChatCopyHistoryMax";

    private static string DefaultJsonWith(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        edit(root);
        return root.ToJsonString();
    }

    private static UixVanillaUiConfigResult ParseWithMax(string raw)
        => UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[MaxKey] = JsonNode.Parse(raw)));

    private static void AssertOnlyChatFlag(UixVanillaUiConfigResult r, bool expected)
    {
        Assert.Equal(expected, r.MissingChatKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.MissingCompatKeys);
        Assert.False(r.MissingFontKeys);
        Assert.False(r.MissingCinematicKeys);
        Assert.False(r.MissingVanillaFixKeys);
        Assert.False(r.HasRetiredKeys);
    }

    // ---------- Defaults and keys ----------

    [Fact]
    public void Defaults()
    {
        Assert.True(UixVanillaUiConfig.Default.ChatCopy);
        Assert.True(new UixVanillaUiConfig().ChatCopy);
        Assert.Equal(500, UixVanillaUiConfig.Default.ChatCopyHistoryMax);
        Assert.Equal(UixChatCopy.DefaultHistoryMax, new UixVanillaUiConfig().ChatCopyHistoryMax);
    }

    [Fact]
    public void Keys_NameAndGroup()
    {
        Assert.Equal(CopyKey, UixVanillaUiConfigJson.ChatCopyKey);
        Assert.Equal(MaxKey, UixVanillaUiConfigJson.ChatCopyHistoryMaxKey);
        Assert.Equal(new[] { CopyKey, MaxKey }, UixVanillaUiConfigJson.ChatKeys);
        foreach (string key in UixVanillaUiConfigJson.ChatKeys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModWorkaroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.CinematicKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.VanillaFixKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RetiredKeys, StringComparer.OrdinalIgnoreCase);
            Assert.False(UixVanillaUiConfigJson.IsRetiredKey(key), key);
        }
        Assert.Equal(typeof(bool), typeof(UixVanillaUiConfig).GetProperty(CopyKey)?.PropertyType);
        Assert.Equal(typeof(int), typeof(UixVanillaUiConfig).GetProperty(MaxKey)?.PropertyType);
    }

    [Theory]
    [InlineData("ChatCopy")]
    [InlineData("chatcopy")]
    [InlineData("CHATCOPY")]
    [InlineData("ChatCopyHistoryMax")]
    [InlineData("chatcopyhistorymax")]
    [InlineData("CHATCOPYHISTORYMAX")]
    public void IsKnownKey_BothKeys_CaseInsensitive(string key)
        => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key), key);

    [Theory]
    [InlineData("ChatCopies")]
    [InlineData(" ChatCopy")]
    [InlineData("ChatCopyHistory")]
    [InlineData("ChatCopyHistoryMaximum")]
    [InlineData("ChatHistoryMax")]
    public void IsKnownKey_NearMiss_False(string key)
        => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key), key);

    [Fact]
    public void EqualityAndHash_IncludeBothKeys()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ChatCopy = false };
        UixVanillaUiConfig longer = UixVanillaUiConfig.Default with { ChatCopyHistoryMax = 2000 };

        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.NotEqual(UixVanillaUiConfig.Default, longer);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), longer.GetHashCode());
        Assert.Equal(longer, longer with { });
        Assert.Equal(longer.GetHashCode(), (longer with { }).GetHashCode());
        Assert.Equal(UixVanillaUiConfig.Default, off with { ChatCopy = true });
        Assert.Equal(UixVanillaUiConfig.Default, longer with { ChatCopyHistoryMax = 500 });
    }

    // ---------- Serialize ----------

    [Theory]
    [InlineData(true, 500)]
    [InlineData(false, 30)]
    [InlineData(true, 5000)]
    [InlineData(false, 1234)]
    public void Serialize_RoundTrips(bool copy, int max)
    {
        var config = new UixVanillaUiConfig { ChatCopy = copy, ChatCopyHistoryMax = max };

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));

        Assert.Equal(copy, r.Config.ChatCopy);
        Assert.Equal(max, r.Config.ChatCopyHistoryMax);
        Assert.Equal(config, r.Config);
        AssertOnlyChatFlag(r, false);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Serialize_WritesJsonBoolAndJsonInteger()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(
            new UixVanillaUiConfig { ChatCopy = false, ChatCopyHistoryMax = 777 }))!.AsObject();
        Assert.False(root[CopyKey]!.GetValue<bool>());
        Assert.Equal(System.Text.Json.JsonValueKind.Number, root[MaxKey]!.GetValueKind());
        Assert.Equal("777", root[MaxKey]!.ToJsonString());

        root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        Assert.True(root[CopyKey]!.GetValue<bool>());
        Assert.Equal(500, root[MaxKey]!.GetValue<int>());
    }

    [Theory]
    [InlineData(int.MinValue, 30)]
    [InlineData(0, 30)]
    [InlineData(29, 30)]
    [InlineData(5001, 5000)]
    [InlineData(int.MaxValue, 5000)]
    public void Serialize_OutOfRangeValue_WrittenClamped(int max, int written)
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { ChatCopyHistoryMax = max });
        JsonObject root = JsonNode.Parse(text)!.AsObject();
        Assert.Equal(written, root[MaxKey]!.GetValue<int>());

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(written, r.Config.ChatCopyHistoryMax);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_AfterVanillaFixKeys_BeforeHotbarIncompatibleMods()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        string lastFix = UixVanillaUiConfigJson.VanillaFixKeys[UixVanillaUiConfigJson.VanillaFixKeys.Count - 1];
        int at = Array.FindIndex(lines, l => l.StartsWith($"\"{lastFix}\"", StringComparison.Ordinal));
        Assert.True(at >= 0, text);

        Assert.StartsWith($"\"{CopyKey}\"", lines[at + 1]);
        Assert.StartsWith($"\"{MaxKey}\"", lines[at + 2]);
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", lines[at + 3]);

        using var doc = System.Text.Json.JsonDocument.Parse(text);
        string[] topLevel = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(1, topLevel.Count(k => k == CopyKey));
        Assert.Equal(1, topLevel.Count(k => k == MaxKey));
        int copy = Array.IndexOf(topLevel, CopyKey);
        Assert.Equal(UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey, topLevel[copy - 1]);
        Assert.Equal(MaxKey, topLevel[copy + 1]);
        Assert.Equal(UixVanillaUiConfigJson.HotbarIncompatibleModsKey, topLevel[copy + 2]);
    }

    // ---------- Parse: missing keys ----------

    [Fact]
    public void Parse_Defaults_NoChatFlag()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default));
        AssertOnlyChatFlag(r, false);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Theory]
    [InlineData(CopyKey)]
    [InlineData(MaxKey)]
    public void Parse_OneKeyMissing_SetsOnlyMissingChatKeys_DefaultKept(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => Assert.True(root.Remove(key), key)));

        Assert.True(r.Config.ChatCopy);
        Assert.Equal(500, r.Config.ChatCopyHistoryMax);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyChatFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_BothKeysMissing_SetsOnlyMissingChatKeys()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root =>
        {
            Assert.True(root.Remove(CopyKey));
            Assert.True(root.Remove(MaxKey));
        }));

        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyChatFlag(r, true);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingChatKey_DoesNotHideAMissingReplacementKey()
    {
        // ReadChat saves and restores the shared "missing" flag: a missing core key still requests NeedsRewrite.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root =>
        {
            Assert.True(root.Remove(UixVanillaUiConfigJson.Keys[0]));
            Assert.True(root.Remove(CopyKey));
        }));

        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingChatKeys);
    }

    [Fact]
    public void Parse_KeysCaseInsensitive_NotMissing()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root =>
        {
            Assert.True(root.Remove(CopyKey));
            Assert.True(root.Remove(MaxKey));
            root["chatcopy"] = false;
            root["CHATCOPYHISTORYMAX"] = 64;
        }));

        Assert.False(r.Config.ChatCopy);
        Assert.Equal(64, r.Config.ChatCopyHistoryMax);
        AssertOnlyChatFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    // ---------- Parse: ChatCopy switch ----------

    [Theory]
    [InlineData("\"on\"", "on")]
    [InlineData("1", null)]
    [InlineData("null", null)]
    [InlineData("[]", null)]
    public void Parse_ChatCopyNonBool_SwitchValueError_DefaultKept(string raw, string? stringValue)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[CopyKey] = JsonNode.Parse(raw)));

        Assert.True(r.Config.ChatCopy);
        string error = Assert.Single(r.Errors);
        Assert.Equal(UixCompatHints.SwitchValueError(CopyKey, stringValue, raw, true), error);
        AssertOnlyChatFlag(r, false);
    }

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\"true\"", true)]
    public void Parse_ChatCopyQuotedBool_LenientWithWarning(string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(DefaultJsonWith(root => root[CopyKey] = JsonNode.Parse(raw)));

        Assert.Equal(expected, r.Config.ChatCopy);
        Assert.Contains(r.Warnings, w => w.Contains($"\"{CopyKey}\"", StringComparison.Ordinal));
        Assert.Empty(r.Errors);
    }

    // ---------- Parse: ChatCopyHistoryMax ----------

    [Theory]
    [InlineData("30", 30)]
    [InlineData("31", 31)]
    [InlineData("1000", 1000)]
    [InlineData("5000", 5000)]
    [InlineData("1e3", 1000)]
    [InlineData("250.0", 250)]
    public void Parse_HistoryMax_WholeNumberInRange_NoWarning(string raw, int expected)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(expected, r.Config.ChatCopyHistoryMax);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
        AssertOnlyChatFlag(r, false);
    }

    [Theory]
    [InlineData("29", 30)]
    [InlineData("0", 30)]
    [InlineData("-100", 30)]
    [InlineData("5001", 5000)]
    [InlineData("1000000", 5000)]
    public void Parse_HistoryMax_OutOfRange_ClampedWithWarning(string raw, int expected)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(expected, r.Config.ChatCopyHistoryMax);
        string warning = Assert.Single(r.Warnings);
        Assert.Equal($"\"{MaxKey}\" must be between 30 and 5000; using {expected}.", warning);
        Assert.Empty(r.Errors);
        AssertOnlyChatFlag(r, false);
    }

    [Theory]
    [InlineData("100.4", 100)]
    [InlineData("100.5", 101)] // midpoint away from zero
    [InlineData("100.6", 101)]
    [InlineData("4999.6", 5000)]
    [InlineData("30.2", 30)]
    public void Parse_HistoryMax_Fraction_RoundedWithWarning(string raw, int expected)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(expected, r.Config.ChatCopyHistoryMax);
        string warning = Assert.Single(r.Warnings);
        Assert.Equal($"\"{MaxKey}\" must be a whole number; using {expected}.", warning);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_HistoryMax_FractionBelowMin_OnlyTheRangeWarning()
    {
        UixVanillaUiConfigResult r = ParseWithMax("12.7");

        Assert.Equal(30, r.Config.ChatCopyHistoryMax);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("must be between 30 and 5000", warning);
    }

    [Theory]
    [InlineData("\"200\"", 200)]
    [InlineData("\" 250 \"", 250)]
    public void Parse_HistoryMax_QuotedNumber_ReadWithWarning(string raw, int expected)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(expected, r.Config.ChatCopyHistoryMax);
        string warning = Assert.Single(r.Warnings);
        Assert.Equal($"\"{MaxKey}\" should be a number without quotes; read it as {expected}.", warning);
        Assert.Empty(r.Errors);
        AssertOnlyChatFlag(r, false);
    }

    [Fact]
    public void Parse_HistoryMax_QuotedOutOfRange_TwoWarnings_Clamped()
    {
        UixVanillaUiConfigResult r = ParseWithMax("\"10\"");

        Assert.Equal(30, r.Config.ChatCopyHistoryMax);
        Assert.Equal(2, r.Warnings.Count);
        Assert.Contains(r.Warnings, w => w.Contains("without quotes", StringComparison.Ordinal));
        Assert.Contains(r.Warnings, w => w.Contains("must be between 30 and 5000", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"many\"")]
    [InlineData("\"\"")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Parse_HistoryMax_NotANumber_DefaultKeptWithWarning(string raw)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(500, r.Config.ChatCopyHistoryMax);
        string warning = Assert.Single(r.Warnings);
        Assert.Equal($"\"{MaxKey}\" must be a number; using 500.", warning);
        Assert.Empty(r.Errors);
        AssertOnlyChatFlag(r, false);
    }

    [Theory]
    [InlineData("\"NaN\"")]
    [InlineData("\"Infinity\"")]
    public void Parse_HistoryMax_QuotedNonFinite_DefaultKeptWithWarning(string raw)
    {
        UixVanillaUiConfigResult r = ParseWithMax(raw);

        Assert.Equal(500, r.Config.ChatCopyHistoryMax);
        Assert.Contains(r.Warnings, w => w.Contains("must be a finite number; using 500.", StringComparison.Ordinal));
        Assert.Empty(r.Errors);
    }
}
