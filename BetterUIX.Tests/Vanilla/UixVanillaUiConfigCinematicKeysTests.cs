using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The cinematic mode settings of the vanilla-UI config (<see cref="UixVanillaUiConfigJson.CinematicKeys"/>: the
/// <c>CinematicHudFade</c>, <c>CinematicChatFade</c>, <c>CinematicTitleCards</c>, <c>CinematicWelcomeText</c>,
/// <c>CinematicFadeTransitions</c> and <c>CinematicLetterbox</c> switches, then the idle seconds and the two critical fractions), written
/// after the
/// mod-workaround keys and before the vanilla fix keys (<see cref="UixVanillaUiConfigJson.VanillaFixKeys"/>) and <c>HotbarIncompatibleMods</c>, with their own <see cref="UixVanillaUiConfigResult.MissingCinematicKeys"/>
/// rewrite flag, plus <see cref="UixVanillaUiConfig.CinematicHudSettings"/> and the retired <c>CinematicHudStabilityCritical</c> key
/// (<see cref="UixVanillaUiConfigJson.RetiredKeys"/>, <see cref="UixVanillaUiConfigResult.HasRetiredKeys"/>).
/// </summary>
public class UixVanillaUiConfigCinematicKeysTests
{
    private const string FadeKey = "CinematicHudFade";
    private const string ChatKey = "CinematicChatFade";
    private const string TitleCardsKey = "CinematicTitleCards";
    private const string WelcomeKey = "CinematicWelcomeText";
    private const string TransitionsKey = "CinematicFadeTransitions";
    private const string LetterboxKey = "CinematicLetterbox";
    private const string IdleKey = "CinematicHudIdleSeconds";
    private const string HealthKey = "CinematicHudHealthCritical";
    private const string SatietyKey = "CinematicHudSatietyCritical";
    private const string RetiredStabilityKey = "CinematicHudStabilityCritical";

    private static readonly string[] AllKeys =
    {
        FadeKey, ChatKey, TitleCardsKey, WelcomeKey, TransitionsKey, LetterboxKey, IdleKey, HealthKey, SatietyKey,
    };

    private static readonly string[] SwitchKeys = { FadeKey, ChatKey, TitleCardsKey, WelcomeKey, TransitionsKey, LetterboxKey };

    /// <summary>A complete document (the serialized defaults) with <paramref name="overrides"/> replacing raw JSON values (null removes the key).</summary>
    private static string CompleteJson(params (string Key, string? Raw)[] overrides)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        foreach ((string key, string? raw) in overrides)
        {
            Assert.True(root.ContainsKey(key), key);
            if (raw is null)
            {
                root.Remove(key);
            }
            else
            {
                root[key] = JsonNode.Parse(raw);
            }
        }
        return root.ToJsonString();
    }

    /// <summary>A complete document with an extra (not serialized) key <paramref name="key"/> = <paramref name="raw"/> added.</summary>
    private static string CompleteJsonWithExtra(string key, string raw)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        Assert.False(root.ContainsKey(key), key);
        root[key] = JsonNode.Parse(raw);
        return root.ToJsonString();
    }

    private static void AssertOnlyCinematicFlag(UixVanillaUiConfigResult r, bool expected)
    {
        Assert.Equal(expected, r.MissingCinematicKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingModWorkaroundKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.MissingCompatKeys);
        Assert.False(r.MissingFontKeys);
        Assert.False(r.HasRetiredKeys);
    }

    private static float ValueOf(UixVanillaUiConfig c, string key) => key switch
    {
        IdleKey => c.CinematicHudIdleSeconds,
        HealthKey => c.CinematicHudHealthCritical,
        SatietyKey => c.CinematicHudSatietyCritical,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static bool SwitchOf(UixVanillaUiConfig c, string key) => key switch
    {
        FadeKey => c.CinematicHudFade,
        ChatKey => c.CinematicChatFade,
        TitleCardsKey => c.CinematicTitleCards,
        WelcomeKey => c.CinematicWelcomeText,
        TransitionsKey => c.CinematicFadeTransitions,
        LetterboxKey => c.CinematicLetterbox,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static float DefaultOf(string key) => ValueOf(UixVanillaUiConfig.Default, key);

    // ---------- Defaults and keys ----------

    [Fact]
    public void Defaults()
    {
        foreach (UixVanillaUiConfig c in new[] { UixVanillaUiConfig.Default, new UixVanillaUiConfig() })
        {
            Assert.True(c.CinematicHudFade);
            Assert.True(c.CinematicChatFade);
            Assert.True(c.CinematicTitleCards);
            Assert.True(c.CinematicWelcomeText);
            Assert.True(c.CinematicFadeTransitions);
            Assert.True(c.CinematicLetterbox);
            Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds, c.CinematicHudIdleSeconds);
            Assert.Equal(UixCinematicHudSettings.DefaultHealthCriticalFraction, c.CinematicHudHealthCritical);
            Assert.Equal(UixCinematicHudSettings.DefaultSatietyCriticalFraction, c.CinematicHudSatietyCritical);
        }
        Assert.Equal(4f, UixVanillaUiConfig.Default.CinematicHudIdleSeconds);
        Assert.Equal(0.30f, UixVanillaUiConfig.Default.CinematicHudHealthCritical);
        Assert.Equal(0.20f, UixVanillaUiConfig.Default.CinematicHudSatietyCritical);
    }

    [Fact]
    public void Keys_NamesOrderAndGroup()
    {
        Assert.Equal(FadeKey, UixVanillaUiConfigJson.CinematicHudFadeKey);
        Assert.Equal(ChatKey, UixVanillaUiConfigJson.CinematicChatFadeKey);
        Assert.Equal(TitleCardsKey, UixVanillaUiConfigJson.CinematicTitleCardsKey);
        Assert.Equal(WelcomeKey, UixVanillaUiConfigJson.CinematicWelcomeTextKey);
        Assert.Equal(TransitionsKey, UixVanillaUiConfigJson.CinematicFadeTransitionsKey);
        Assert.Equal(LetterboxKey, UixVanillaUiConfigJson.CinematicLetterboxKey);
        Assert.Equal(IdleKey, UixVanillaUiConfigJson.CinematicHudIdleSecondsKey);
        Assert.Equal(HealthKey, UixVanillaUiConfigJson.CinematicHudHealthCriticalKey);
        Assert.Equal(SatietyKey, UixVanillaUiConfigJson.CinematicHudSatietyCriticalKey);
        Assert.Equal(9, UixVanillaUiConfigJson.CinematicKeys.Count);
        Assert.Equal(AllKeys, UixVanillaUiConfigJson.CinematicKeys);
        Assert.DoesNotContain(RetiredStabilityKey, UixVanillaUiConfigJson.CinematicKeys, StringComparer.OrdinalIgnoreCase);
        foreach (string key in AllKeys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModWorkaroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RetiredKeys, StringComparer.OrdinalIgnoreCase);
            Assert.False(UixVanillaUiConfigJson.IsRetiredKey(key), key);
        }
    }

    [Fact]
    public void IsKnownKey_CaseInsensitive_NearMissFalse()
    {
        foreach (string key in AllKeys)
        {
            Assert.True(UixVanillaUiConfigJson.IsKnownKey(key), key);
            Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()), key);
            Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()), key);
            Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"), key);
            Assert.False(UixVanillaUiConfigJson.IsKnownKey(" " + key), key);
        }
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicHud"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicChat"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicTitleCard"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicWelcome"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicFadeTransition"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey("CinematicLetterboxes"));
    }

    [Fact]
    public void EqualityAndHash_IncludeEveryCinematicValue()
    {
        UixVanillaUiConfig[] variants =
        {
            UixVanillaUiConfig.Default with { CinematicHudFade = false },
            UixVanillaUiConfig.Default with { CinematicHudIdleSeconds = 9f },
            UixVanillaUiConfig.Default with { CinematicHudHealthCritical = 0.5f },
            UixVanillaUiConfig.Default with { CinematicHudSatietyCritical = 0.5f },
            UixVanillaUiConfig.Default with { CinematicChatFade = false },
            UixVanillaUiConfig.Default with { CinematicTitleCards = false },
            UixVanillaUiConfig.Default with { CinematicWelcomeText = false },
            UixVanillaUiConfig.Default with { CinematicFadeTransitions = false },
            UixVanillaUiConfig.Default with { CinematicLetterbox = false },
        };
        foreach (UixVanillaUiConfig v in variants)
        {
            Assert.NotEqual(UixVanillaUiConfig.Default, v);
            Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), v.GetHashCode());
            UixVanillaUiConfig copy = v with { };
            Assert.Equal(v, copy);
            Assert.Equal(v.GetHashCode(), copy.GetHashCode());
        }
        Assert.Equal(UixVanillaUiConfig.Default, variants[1] with { CinematicHudIdleSeconds = 4f });
        Assert.Equal(UixVanillaUiConfig.Default, variants[4] with { CinematicChatFade = true });
        Assert.NotEqual(variants[0], variants[4]); // the two switches are distinct values
        Assert.Equal(UixVanillaUiConfig.Default, variants[5] with { CinematicTitleCards = true });
        Assert.Equal(UixVanillaUiConfig.Default, variants[6] with { CinematicWelcomeText = true });
        Assert.NotEqual(variants[5], variants[6]);
        Assert.NotEqual(variants[5].GetHashCode(), variants[6].GetHashCode());
        Assert.NotEqual(variants[4], variants[5]);
        Assert.Equal(UixVanillaUiConfig.Default, variants[7] with { CinematicFadeTransitions = true });
        Assert.Equal(UixVanillaUiConfig.Default, variants[8] with { CinematicLetterbox = true });
        Assert.NotEqual(variants[7], variants[8]);
        Assert.NotEqual(variants[7].GetHashCode(), variants[8].GetHashCode());
        Assert.NotEqual(variants[6], variants[7]);
    }

    // ---------- Round trip and order ----------

    public static IEnumerable<object[]> RoundTripConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default },
        new object[] { new UixVanillaUiConfig { CinematicHudFade = false } },
        new object[] { new UixVanillaUiConfig { CinematicChatFade = false } },
        new object[] { new UixVanillaUiConfig { CinematicTitleCards = false } },
        new object[] { new UixVanillaUiConfig { CinematicWelcomeText = false } },
        new object[] { new UixVanillaUiConfig { CinematicTitleCards = false, CinematicWelcomeText = false } },
        new object[] { new UixVanillaUiConfig { CinematicFadeTransitions = false } },
        new object[] { new UixVanillaUiConfig { CinematicLetterbox = false } },
        new object[] { new UixVanillaUiConfig { CinematicFadeTransitions = false, CinematicLetterbox = false } },
        new object[]
        {
            new UixVanillaUiConfig
            {
                CinematicHudFade = false, CinematicChatFade = false, CinematicTitleCards = false, CinematicWelcomeText = false,
                CinematicFadeTransitions = false, CinematicLetterbox = false,
                CinematicHudIdleSeconds = 12.5f, CinematicHudHealthCritical = 0.45f,
                CinematicHudSatietyCritical = 0.1f,
            },
        },
        new object[]
        {
            // The boundaries are accepted as is.
            new UixVanillaUiConfig
            {
                CinematicHudIdleSeconds = UixCinematicHudSettings.MinIdleDelaySeconds, CinematicHudHealthCritical = 0f,
                CinematicHudSatietyCritical = 1f,
            },
        },
        new object[] { new UixVanillaUiConfig { CinematicHudIdleSeconds = UixCinematicHudSettings.MaxIdleDelaySeconds, ReplaceCharacterDialog = false } },
    };

    [Theory]
    [MemberData(nameof(RoundTripConfigs))]
    public void Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.Equal(config.CinematicHudFade, r.Config.CinematicHudFade);
        Assert.Equal(config.CinematicChatFade, r.Config.CinematicChatFade);
        Assert.Equal(config.CinematicTitleCards, r.Config.CinematicTitleCards);
        Assert.Equal(config.CinematicWelcomeText, r.Config.CinematicWelcomeText);
        Assert.Equal(config.CinematicFadeTransitions, r.Config.CinematicFadeTransitions);
        Assert.Equal(config.CinematicLetterbox, r.Config.CinematicLetterbox);
        Assert.Equal(config.CinematicHudIdleSeconds, r.Config.CinematicHudIdleSeconds);
        Assert.Equal(config.CinematicHudHealthCritical, r.Config.CinematicHudHealthCritical);
        Assert.Equal(config.CinematicHudSatietyCritical, r.Config.CinematicHudSatietyCritical);
        AssertOnlyCinematicFlag(r, false);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Serialize_AfterModWorkaroundKeys_InOrder_BeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        string[] lines = text.Split('\n').Select(l => l.Trim()).ToArray();
        string lastWorkaround = UixVanillaUiConfigJson.ModWorkaroundKeys[UixVanillaUiConfigJson.ModWorkaroundKeys.Count - 1];
        int at = Array.FindIndex(lines, l => l.StartsWith($"\"{lastWorkaround}\"", StringComparison.Ordinal));
        Assert.True(at >= 0, text);
        for (int i = 0; i < AllKeys.Length; i++)
        {
            Assert.StartsWith($"\"{AllKeys[i]}\"", lines[at + 1 + i]);
            Assert.Equal(1, lines.Count(l => l.StartsWith($"\"{AllKeys[i]}\"", StringComparison.Ordinal)));
        }
        // The vanilla fix switches (VanillaFixKeys) follow the cinematic block, then HotbarIncompatibleMods.
        int after = at + 1 + AllKeys.Length;
        for (int i = 0; i < UixVanillaUiConfigJson.VanillaFixKeys.Count; i++)
        {
            Assert.StartsWith($"\"{UixVanillaUiConfigJson.VanillaFixKeys[i]}\"", lines[after + i]);
        }
        // Then the chat copy keys (ChatKeys), then HotbarIncompatibleMods.
        int chat = after + UixVanillaUiConfigJson.VanillaFixKeys.Count;
        for (int i = 0; i < UixVanillaUiConfigJson.ChatKeys.Count; i++)
        {
            Assert.StartsWith($"\"{UixVanillaUiConfigJson.ChatKeys[i]}\"", lines[chat + i]);
        }
        Assert.StartsWith($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"",
            lines[chat + UixVanillaUiConfigJson.ChatKeys.Count]);
    }

    [Fact]
    public void Serialize_WritesNumbersAsJsonNumbers_SwitchesAsBools()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(
            new UixVanillaUiConfig
            {
                CinematicHudIdleSeconds = 7.5f, CinematicChatFade = false, CinematicWelcomeText = false, CinematicLetterbox = false,
            }))!.AsObject();
        Assert.Equal(7.5, root[IdleKey]!.GetValue<double>(), 5);
        Assert.Equal(0.30, root[HealthKey]!.GetValue<double>(), 5);
        Assert.Equal(0.20, root[SatietyKey]!.GetValue<double>(), 5);
        Assert.True(root[FadeKey]!.GetValue<bool>());
        Assert.False(root[ChatKey]!.GetValue<bool>());
        Assert.True(root[TitleCardsKey]!.GetValue<bool>());
        Assert.False(root[WelcomeKey]!.GetValue<bool>());
        Assert.True(root[TransitionsKey]!.GetValue<bool>());
        Assert.False(root[LetterboxKey]!.GetValue<bool>());
    }

    [Fact]
    public void Serialize_SanitizesUnusableValues()
    {
        var bad = new UixVanillaUiConfig
        {
            CinematicHudIdleSeconds = float.NaN, CinematicHudHealthCritical = 2f, CinematicHudSatietyCritical = -1f,
        };
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(bad));
        Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds, r.Config.CinematicHudIdleSeconds);
        Assert.Equal(1f, r.Config.CinematicHudHealthCritical);
        Assert.Equal(0f, r.Config.CinematicHudSatietyCritical);
        Assert.Empty(r.Warnings);
        Assert.False(r.MissingCinematicKeys);
    }

    // ---------- Missing keys ----------

    [Fact]
    public void Parse_Complete_NoFlags()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson());
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyCinematicFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData(FadeKey)]
    [InlineData(ChatKey)]
    [InlineData(TitleCardsKey)]
    [InlineData(WelcomeKey)]
    [InlineData(TransitionsKey)]
    [InlineData(LetterboxKey)]
    [InlineData(IdleKey)]
    [InlineData(HealthKey)]
    [InlineData(SatietyKey)]
    public void Parse_OneKeyMissing_SetsOnlyMissingCinematicKeys_Default(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyCinematicFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_ChatFadeMissing_KeepsTheOthers_DefaultsOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((FadeKey, "false"), (ChatKey, null), (IdleKey, "9")));
        Assert.True(r.Config.CinematicChatFade);
        Assert.False(r.Config.CinematicHudFade);
        Assert.Equal(9f, r.Config.CinematicHudIdleSeconds);
        AssertOnlyCinematicFlag(r, true);
    }

    [Fact]
    public void Parse_TitleCardKeysMissing_KeepTheOthers_DefaultOn()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (FadeKey, "false"), (ChatKey, "false"), (TitleCardsKey, null), (WelcomeKey, null), (IdleKey, "9")));
        Assert.True(r.Config.CinematicTitleCards);
        Assert.True(r.Config.CinematicWelcomeText);
        Assert.False(r.Config.CinematicHudFade);
        Assert.False(r.Config.CinematicChatFade);
        Assert.Equal(9f, r.Config.CinematicHudIdleSeconds);
        AssertOnlyCinematicFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_FileFromBeforeTitleCards_SetsMissingCinematicKeys_RewriteAddsThem()
    {
        // A file written by the previous cinematic build: every key but the two title-card switches.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((TitleCardsKey, null), (WelcomeKey, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyCinematicFlag(r, true);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{TitleCardsKey}\"", rewritten);
        Assert.Contains($"\"{WelcomeKey}\"", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        AssertOnlyCinematicFlag(again, false);
    }

    [Fact]
    public void Parse_FileFromBeforeTransitions_SetsMissingCinematicKeys_RewriteAddsThem()
    {
        // A file written by the previous cinematic build: every key but the fade-transition and letterbox switches.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (TitleCardsKey, "false"), (TransitionsKey, null), (LetterboxKey, null)));
        Assert.True(r.Config.CinematicFadeTransitions);
        Assert.True(r.Config.CinematicLetterbox);
        Assert.False(r.Config.CinematicTitleCards);
        AssertOnlyCinematicFlag(r, true);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{TransitionsKey}\"", rewritten);
        Assert.Contains($"\"{LetterboxKey}\"", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        AssertOnlyCinematicFlag(again, false);
    }

    [Fact]
    public void Parse_MissingKeyKeepsTheOthers()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (FadeKey, "false"), (ChatKey, "false"), (TitleCardsKey, "false"), (WelcomeKey, "false"), (TransitionsKey, "false"),
            (LetterboxKey, "false"), (IdleKey, null), (HealthKey, "0.5"), (SatietyKey, "0.4")));
        Assert.False(r.Config.CinematicHudFade);
        Assert.False(r.Config.CinematicChatFade);
        Assert.False(r.Config.CinematicTitleCards);
        Assert.False(r.Config.CinematicWelcomeText);
        Assert.False(r.Config.CinematicFadeTransitions);
        Assert.False(r.Config.CinematicLetterbox);
        Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds, r.Config.CinematicHudIdleSeconds);
        Assert.Equal(0.5f, r.Config.CinematicHudHealthCritical);
        Assert.Equal(0.4f, r.Config.CinematicHudSatietyCritical);
        AssertOnlyCinematicFlag(r, true);
    }

    [Fact]
    public void Parse_EmptyObject_SetsMissingCinematicKeys()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingCinematicKeys);
        Assert.False(r.HasRetiredKeys);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void Parse_BlankOrMalformed_FlagNotSet(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingCinematicKeys);
        Assert.False(r.HasRetiredKeys);
    }

    [Fact]
    public void Parse_OtherGroupMissing_DoesNotSetMissingCinematic()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((UixVanillaUiConfigJson.AllowModToastsKey, null)));
        Assert.True(r.MissingModApiKeys);
        Assert.False(r.MissingCinematicKeys);
    }

    [Fact]
    public void Parse_AllCinematicKeysOnly_CaseInsensitive_GroupNotMissing()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "cinematichudfade": false, "CINEMATICCHATFADE": false, "cinematictitlecards": false, "CINEMATICWELCOMETEXT": false, "cinematicfadetransitions": false, "CINEMATICLETTERBOX": false, "CINEMATICHUDIDLESECONDS": 6, "cinematicHudHealthCritical": 0.4, "CinematicHudSatietyCritical": 0.15 }""");
        Assert.Equal(new UixVanillaUiConfig
        {
            CinematicHudFade = false, CinematicChatFade = false, CinematicTitleCards = false, CinematicWelcomeText = false,
            CinematicFadeTransitions = false, CinematicLetterbox = false,
            CinematicHudIdleSeconds = 6f, CinematicHudHealthCritical = 0.4f,
            CinematicHudSatietyCritical = 0.15f,
        }, r.Config);
        Assert.False(r.MissingCinematicKeys);
        Assert.False(r.HasRetiredKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_FileMissingKeys_AddsThemAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson((IdleKey, null), (ChatKey, null), (HealthKey, "0.5")));
        Assert.True(partial.MissingCinematicKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(partial.Config);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(partial.Config, again.Config);
        Assert.Equal(0.5f, again.Config.CinematicHudHealthCritical);
        Assert.True(again.Config.CinematicChatFade);
        Assert.False(again.MissingCinematicKeys);
    }

    // ---------- Retired key ----------

    [Fact]
    public void RetiredKeys_ListAndConstant()
    {
        Assert.Equal(RetiredStabilityKey, UixVanillaUiConfigJson.RetiredCinematicHudStabilityCriticalKey);
        Assert.Equal(new[] { RetiredStabilityKey }, UixVanillaUiConfigJson.RetiredKeys);
    }

    [Theory]
    [InlineData("CinematicHudStabilityCritical")]
    [InlineData("cinematichudstabilitycritical")]
    [InlineData("CINEMATICHUDSTABILITYCRITICAL")]
    [InlineData("cinematicHudStabilityCRITICAL")]
    public void RetiredKey_IsRetired_NotKnown_AnyCase(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsRetiredKey(key), key);
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key), key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" CinematicHudStabilityCritical")]
    [InlineData("CinematicHudStabilityCriticals")]
    [InlineData("CinematicHudStability")]
    [InlineData("CinematicHudFade")]
    public void IsRetiredKey_NullBlankNearMissOrKnown_False(string? key)
    {
        Assert.False(UixVanillaUiConfigJson.IsRetiredKey(key));
    }

    [Theory]
    [InlineData("CinematicHudStabilityCritical", "0.25")]
    [InlineData("cinematichudstabilitycritical", "0.5")]
    [InlineData("CINEMATICHUDSTABILITYCRITICAL", "\"abc\"")]
    [InlineData("CinematicHudStabilityCritical", "null")]
    public void Parse_RetiredKey_NoWarning_SetsHasRetiredKeys_Ignored(string key, string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJsonWithExtra(key, raw));
        Assert.True(r.HasRetiredKeys);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingCinematicKeys);
        Assert.False(r.NeedsRewrite);
    }

    [Fact]
    public void Parse_RetiredKey_InOldCinematicFile_StillReadsTheRest()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "CinematicHudFade": false, "CinematicHudIdleSeconds": 6, "CinematicHudStabilityCritical": 0.4 }""");
        Assert.True(r.HasRetiredKeys);
        Assert.False(r.Config.CinematicHudFade);
        Assert.Equal(6f, r.Config.CinematicHudIdleSeconds);
        Assert.True(r.MissingCinematicKeys); // the chat switch and the critical fractions are missing
        Assert.DoesNotContain(r.Warnings, w => w.Contains(RetiredStabilityKey, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RetiredKey_NotWrittenOnSerialize_RewriteDropsIt()
    {
        Assert.DoesNotContain(RetiredStabilityKey, UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default),
            StringComparison.OrdinalIgnoreCase);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJsonWithExtra(RetiredStabilityKey, "0.25"));
        Assert.True(r.HasRetiredKeys);
        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.DoesNotContain(RetiredStabilityKey, rewritten, StringComparison.OrdinalIgnoreCase);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.False(again.HasRetiredKeys);
        Assert.Equal(r.Config, again.Config);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void UnknownKey_StillWarns_NotRetired()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJsonWithExtra("CinematicHudStabilityCriticalX", "0.25"));
        Assert.False(r.HasRetiredKeys);
        Assert.Contains("CinematicHudStabilityCriticalX", Assert.Single(r.Warnings));
    }

    // ---------- Values ----------

    [Theory]
    [InlineData(IdleKey, "0.1", 0.5f)]
    [InlineData(IdleKey, "0", 0.5f)]
    [InlineData(IdleKey, "-3", 0.5f)]
    [InlineData(IdleKey, "601", 600f)]
    [InlineData(IdleKey, "1e9", 600f)]
    [InlineData(HealthKey, "-0.5", 0f)]
    [InlineData(HealthKey, "1.01", 1f)]
    [InlineData(SatietyKey, "2", 1f)]
    [InlineData(SatietyKey, "-1", 0f)]
    [InlineData(SatietyKey, "-0.0001", 0f)]
    public void Parse_OutOfRange_ClampedWithWarning(string key, string raw, float expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(expected, ValueOf(r.Config, key));
        Assert.Contains(key, Assert.Single(r.Warnings));
        Assert.Empty(r.Errors);
        AssertOnlyCinematicFlag(r, false);
    }

    [Theory]
    [InlineData(IdleKey, "0.5", 0.5f)]
    [InlineData(IdleKey, "600", 600f)]
    [InlineData(IdleKey, "1e1", 10f)]
    [InlineData(HealthKey, "0", 0f)]
    [InlineData(HealthKey, "1", 1f)]
    [InlineData(SatietyKey, "0.05", 0.05f)]
    [InlineData(SatietyKey, "0.999", 0.999f)]
    public void Parse_InRangeNumber_NoWarning(string key, string raw, float expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(expected, ValueOf(r.Config, key));
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
        AssertOnlyCinematicFlag(r, false);
    }

    [Theory]
    [InlineData(IdleKey, "\"abc\"")]
    [InlineData(IdleKey, "true")]
    [InlineData(IdleKey, "null")]
    [InlineData(IdleKey, "{}")]
    [InlineData(IdleKey, "[]")]
    [InlineData(IdleKey, "\"\"")]
    [InlineData(HealthKey, "\"low\"")]
    [InlineData(SatietyKey, "false")]
    [InlineData(SatietyKey, "[0.5]")]
    public void Parse_NonNumeric_DefaultWithWarning(string key, string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(DefaultOf(key), ValueOf(r.Config, key));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.Contains(key, Assert.Single(r.Warnings));
        Assert.Empty(r.Errors);
        AssertOnlyCinematicFlag(r, false); // present but invalid is not missing
    }

    [Theory]
    [InlineData(SatietyKey, "\"NaN\"")]
    [InlineData(HealthKey, "\"Infinity\"")]
    [InlineData(IdleKey, "\"-Infinity\"")]
    public void Parse_QuotedNonFinite_DefaultWithWarning(string key, string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(DefaultOf(key), ValueOf(r.Config, key));
        Assert.NotEmpty(r.Warnings);
        Assert.All(r.Warnings, w => Assert.Contains(key, w));
        Assert.Empty(r.Errors);
        AssertOnlyCinematicFlag(r, false);
    }

    [Theory]
    [InlineData(IdleKey, "\"7.5\"", 7.5f)]
    [InlineData(IdleKey, "\" 10 \"", 10f)]
    [InlineData(HealthKey, "\"0.4\"", 0.4f)]
    [InlineData(SatietyKey, "\"0.1\"", 0.1f)]
    [InlineData(SatietyKey, "\"5e-1\"", 0.5f)]
    public void Parse_QuotedNumber_AcceptedWithWarning(string key, string raw, float expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(expected, ValueOf(r.Config, key));
        Assert.Contains(key, Assert.Single(r.Warnings));
        Assert.Empty(r.Errors);
        AssertOnlyCinematicFlag(r, false);
    }

    [Fact]
    public void Parse_QuotedNumber_UsesInvariantCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((HealthKey, "\"0.4\"")));
            Assert.Equal(0.4f, r.Config.CinematicHudHealthCritical);
            UixVanillaUiConfigResult comma = UixVanillaUiConfigJson.Parse(CompleteJson((HealthKey, "\"0,4\"")));
            Assert.NotEqual(0.4f, comma.Config.CinematicHudHealthCritical);
            Assert.Single(comma.Warnings);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Parse_QuotedOutOfRange_ClampedWithBothWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((IdleKey, "\"9999\"")));
        Assert.Equal(UixCinematicHudSettings.MaxIdleDelaySeconds, r.Config.CinematicHudIdleSeconds);
        Assert.Equal(2, r.Warnings.Count);
        Assert.All(r.Warnings, w => Assert.Contains(IdleKey, w));
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_SeveralBadValues_OneWarningEach()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (IdleKey, "\"x\""), (HealthKey, "5"), (SatietyKey, "\"0.3\"")));
        Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds, r.Config.CinematicHudIdleSeconds);
        Assert.Equal(1f, r.Config.CinematicHudHealthCritical);
        Assert.Equal(0.3f, r.Config.CinematicHudSatietyCritical);
        Assert.Equal(3, r.Warnings.Count);
        Assert.Contains(r.Warnings, w => w.Contains(IdleKey, StringComparison.Ordinal));
        Assert.Contains(r.Warnings, w => w.Contains(HealthKey, StringComparison.Ordinal));
        Assert.Contains(r.Warnings, w => w.Contains(SatietyKey, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(FadeKey, "true", true)]
    [InlineData(FadeKey, "false", false)]
    [InlineData(ChatKey, "true", true)]
    [InlineData(ChatKey, "false", false)]
    [InlineData(TitleCardsKey, "true", true)]
    [InlineData(TitleCardsKey, "false", false)]
    [InlineData(WelcomeKey, "true", true)]
    [InlineData(WelcomeKey, "false", false)]
    [InlineData(TransitionsKey, "true", true)]
    [InlineData(TransitionsKey, "false", false)]
    [InlineData(LetterboxKey, "true", true)]
    [InlineData(LetterboxKey, "false", false)]
    public void Parse_Switch(string key, string raw, bool expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.Equal(expected, SwitchOf(r.Config, key));
        AssertOnlyCinematicFlag(r, false);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_Switches_Independent()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ChatKey, "false")));
        Assert.False(r.Config.CinematicChatFade);
        Assert.True(r.Config.CinematicHudFade);
        r = UixVanillaUiConfigJson.Parse(CompleteJson((FadeKey, "false")));
        Assert.True(r.Config.CinematicChatFade);
        Assert.False(r.Config.CinematicHudFade);
    }

    [Theory]
    [InlineData(TitleCardsKey)]
    [InlineData(WelcomeKey)]
    [InlineData(TransitionsKey)]
    [InlineData(LetterboxKey)]
    public void Parse_TitleCardSwitches_IndependentOfEveryOtherSwitch(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, "false")));
        foreach (string other in SwitchKeys)
        {
            Assert.Equal(other != key, SwitchOf(r.Config, other));
        }
        Assert.Equal(UixVanillaUiConfig.Default.CinematicHudSettings(), r.Config.CinematicHudSettings());
    }

    [Theory]
    [InlineData(FadeKey, "0")]
    [InlineData(FadeKey, "null")]
    [InlineData(FadeKey, "\"nope\"")]
    [InlineData(FadeKey, "{}")]
    [InlineData(ChatKey, "0")]
    [InlineData(ChatKey, "null")]
    [InlineData(ChatKey, "\"nope\"")]
    [InlineData(ChatKey, "[]")]
    [InlineData(TitleCardsKey, "1")]
    [InlineData(TitleCardsKey, "null")]
    [InlineData(TitleCardsKey, "\"yes\"")]
    [InlineData(WelcomeKey, "0")]
    [InlineData(WelcomeKey, "{}")]
    [InlineData(WelcomeKey, "\"nope\"")]
    [InlineData(TransitionsKey, "0")]
    [InlineData(TransitionsKey, "null")]
    [InlineData(TransitionsKey, "\"yes\"")]
    [InlineData(LetterboxKey, "1")]
    [InlineData(LetterboxKey, "[]")]
    [InlineData(LetterboxKey, "\"nope\"")]
    public void Parse_Switch_Invalid_ErrorAndDefaultsOn(string key, string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
        Assert.True(SwitchOf(r.Config, key));
        Assert.False(r.MissingCinematicKeys);
        Assert.Contains(key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData(FadeKey)]
    [InlineData(ChatKey)]
    [InlineData(TitleCardsKey)]
    [InlineData(WelcomeKey)]
    [InlineData(TransitionsKey)]
    [InlineData(LetterboxKey)]
    public void Parse_Switch_QuotedBool_Warning(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, "\"false\"")));
        Assert.False(SwitchOf(r.Config, key));
        Assert.Contains(key, Assert.Single(r.Warnings));
        Assert.Empty(r.Errors);
    }

    // ---------- CinematicHudSettings() ----------

    [Fact]
    public void CinematicHudSettings_Default_EqualsSettingsDefault()
    {
        Assert.Equal(UixCinematicHudSettings.Default, UixVanillaUiConfig.Default.CinematicHudSettings());
        Assert.Equal(UixCinematicHudSettings.Default, (UixVanillaUiConfig.Default with { CinematicChatFade = false }).CinematicHudSettings());
        Assert.Equal(UixCinematicHudSettings.Default,
            (UixVanillaUiConfig.Default with { CinematicTitleCards = false, CinematicWelcomeText = false }).CinematicHudSettings());
        Assert.Equal(UixCinematicHudSettings.Default,
            (UixVanillaUiConfig.Default with { CinematicFadeTransitions = false, CinematicLetterbox = false }).CinematicHudSettings());
    }

    [Fact]
    public void CinematicHudSettings_MapsTheConfigValues_KeepsTheRest()
    {
        var config = new UixVanillaUiConfig
        {
            CinematicHudIdleSeconds = 9f, CinematicHudHealthCritical = 0.4f, CinematicHudSatietyCritical = 0.15f,
        };
        UixCinematicHudSettings s = config.CinematicHudSettings();
        Assert.Equal(9f, s.IdleDelaySeconds);
        Assert.Equal(0.4f, s.HealthCriticalFraction);
        Assert.Equal(0.15f, s.SatietyCriticalFraction);
        Assert.Equal(UixCinematicHudSettings.DefaultFadeInSeconds, s.FadeInSeconds);
        Assert.Equal(UixCinematicHudSettings.DefaultFadeOutSeconds, s.FadeOutSeconds);
        Assert.Equal(UixCinematicHudSettings.DefaultHealthEpsilonFraction, s.HealthEpsilonFraction);
        Assert.Equal(UixCinematicHudSettings.DefaultSatietyEpsilonFraction, s.SatietyEpsilonFraction);
        Assert.Equal(UixCinematicHudSettings.DefaultOxygenEpsilonFraction, s.OxygenEpsilonFraction);
    }

    [Fact]
    public void CinematicHudSettings_IsSanitized()
    {
        var config = new UixVanillaUiConfig
        {
            CinematicHudIdleSeconds = 0.01f, CinematicHudHealthCritical = float.NaN, CinematicHudSatietyCritical = 3f,
        };
        UixCinematicHudSettings s = config.CinematicHudSettings();
        Assert.Equal(UixCinematicHudSettings.MinIdleDelaySeconds, s.IdleDelaySeconds);
        Assert.Equal(UixCinematicHudSettings.DefaultHealthCriticalFraction, s.HealthCriticalFraction);
        Assert.Equal(1f, s.SatietyCriticalFraction);
        Assert.Equal(UixCinematicHudSettings.MaxIdleDelaySeconds,
            (config with { CinematicHudIdleSeconds = 1e6f }).CinematicHudSettings().IdleDelaySeconds);
        Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds,
            (config with { CinematicHudIdleSeconds = float.PositiveInfinity }).CinematicHudSettings().IdleDelaySeconds);
    }

    [Fact]
    public void CinematicHudSettings_FromParsedFile()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((IdleKey, "20"), (SatietyKey, "\"0.5\"")));
        UixCinematicHudSettings s = r.Config.CinematicHudSettings();
        Assert.Equal(20f, s.IdleDelaySeconds);
        Assert.Equal(0.5f, s.SatietyCriticalFraction);
        Assert.Equal(UixCinematicHudSettings.DefaultHealthCriticalFraction, s.HealthCriticalFraction);
    }
}
