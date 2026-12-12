using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The animated main menu background group (FEAT-0071): <see cref="UixVanillaUiConfigJson.MainMenuBackgroundKeys"/>
/// (AnimatedMainMenuBackground, MainMenuBackgroundMotion, MainMenuBackgroundParticles) plus the
/// <see cref="UixVanillaUiConfigJson.MainMenuBackgroundFileKey"/> string, written after HotbarIncompatibleMods, with their own
/// <see cref="UixVanillaUiConfigResult.MissingMainMenuBackgroundKeys"/> rewrite flag.
/// </summary>
public class UixVanillaUiConfigMainMenuBackgroundKeysTests
{
    private const string Animated = UixVanillaUiConfigJson.AnimatedMainMenuBackgroundKey;
    private const string Motion = UixVanillaUiConfigJson.MainMenuBackgroundMotionKey;
    private const string Particles = UixVanillaUiConfigJson.MainMenuBackgroundParticlesKey;
    private const string File = UixVanillaUiConfigJson.MainMenuBackgroundFileKey;

    /// <summary>
    /// A complete document: every other group true, the background group at its defaults (true / false / false / ""), with
    /// <paramref name="overrides"/> replacing raw JSON values (a null value omits the key).
    /// </summary>
    private static string CompleteJson(params (string Key, string? Raw)[] overrides)
    {
        var background = new Dictionary<string, string?>
        {
            [Animated] = "true",
            [Motion] = "false",
            [Particles] = "false",
            [File] = "\"\"",
        };
        foreach ((string key, string? raw) in overrides)
        {
            background[key] = raw;
        }
        var entries = UixVanillaUiConfigJson.Keys
            .Concat(UixVanillaUiConfigJson.RestyleKeys)
            .Concat(UixVanillaUiConfigJson.HudKeys)
            .Concat(UixVanillaUiConfigJson.ModApiKeys)
            .Select(k => $"\"{k}\": true")
            .ToList();
        entries.AddRange(background.Where(kv => kv.Value is not null).Select(kv => $"\"{kv.Key}\": {kv.Value}"));
        return "{\n  " + string.Join(",\n  ", entries) + "\n}";
    }

    private static void AssertOnlyBackgroundFlag(UixVanillaUiConfigResult r, bool expected)
    {
        Assert.Equal(expected, r.MissingMainMenuBackgroundKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
    }

    // ---------- Defaults and keys ----------

    [Fact]
    public void Defaults()
    {
        foreach (UixVanillaUiConfig c in new[] { UixVanillaUiConfig.Default, new UixVanillaUiConfig() })
        {
            Assert.True(c.AnimatedMainMenuBackground);
            Assert.False(c.MainMenuBackgroundMotion);
            Assert.False(c.MainMenuBackgroundParticles);
            Assert.Equal("", c.MainMenuBackgroundFile);
        }
    }

    [Fact]
    public void Keys_NamesAndGroup()
    {
        Assert.Equal("AnimatedMainMenuBackground", Animated);
        Assert.Equal("MainMenuBackgroundMotion", Motion);
        Assert.Equal("MainMenuBackgroundParticles", Particles);
        Assert.Equal("MainMenuBackgroundFile", File);
        Assert.Equal(new[] { Animated, Motion, Particles }, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        Assert.DoesNotContain(File, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
        foreach (string key in new[] { Animated, Motion, Particles, File })
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
        }
    }

    [Theory]
    [InlineData("AnimatedMainMenuBackground")]
    [InlineData("animatedmainmenubackground")]
    [InlineData("MainMenuBackgroundMotion")]
    [InlineData("MAINMENUBACKGROUNDMOTION")]
    [InlineData("MainMenuBackgroundParticles")]
    [InlineData("mainmenubackgroundparticles")]
    [InlineData("MainMenuBackgroundFile")]
    [InlineData("mainmenubackgroundfile")]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("AnimatedMainMenuBackgrounds")]
    [InlineData("MainMenuBackground")]
    [InlineData("MainMenuBackgroundFiles")]
    [InlineData(" MainMenuBackgroundFile")]
    [InlineData("MainMenuBackgroundParticle")]
    public void IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    // ---------- Equality ----------

    public static IEnumerable<object[]> ChangedConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default with { AnimatedMainMenuBackground = false } },
        new object[] { UixVanillaUiConfig.Default with { MainMenuBackgroundMotion = true } },
        new object[] { UixVanillaUiConfig.Default with { MainMenuBackgroundParticles = true } },
        new object[] { UixVanillaUiConfig.Default with { MainMenuBackgroundFile = "forest.webp" } },
    };

    [Theory]
    [MemberData(nameof(ChangedConfigs))]
    public void EqualityAndHash_IncludeBackgroundFields(UixVanillaUiConfig changed)
    {
        Assert.NotEqual(UixVanillaUiConfig.Default, changed);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), changed.GetHashCode());
        UixVanillaUiConfig copy = changed with { };
        Assert.Equal(changed, copy);
        Assert.Equal(changed.GetHashCode(), copy.GetHashCode());
    }

    [Fact]
    public void Equality_FileName_Ordinal()
    {
        var lower = new UixVanillaUiConfig { MainMenuBackgroundFile = "forest.webp" };
        var upper = new UixVanillaUiConfig { MainMenuBackgroundFile = "Forest.webp" };
        var same = new UixVanillaUiConfig { MainMenuBackgroundFile = "forest.webp" };
        Assert.NotEqual(lower, upper);
        Assert.Equal(lower, same);
        Assert.Equal(lower.GetHashCode(), same.GetHashCode());
    }

    // ---------- Parse ----------

    [Fact]
    public void Parse_Complete_NoFlagsNoWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson());
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyBackgroundFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_Complete_NonDefaultValues()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (Animated, "false"), (Motion, "true"), (Particles, "true"), (File, "\"forest.gif\"")));
        Assert.Equal(UixVanillaUiConfig.Default with
        {
            AnimatedMainMenuBackground = false,
            MainMenuBackgroundMotion = true,
            MainMenuBackgroundParticles = true,
            MainMenuBackgroundFile = "forest.gif",
        }, r.Config);
        AssertOnlyBackgroundFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("AnimatedMainMenuBackground")]
    [InlineData("MainMenuBackgroundMotion")]
    [InlineData("MainMenuBackgroundParticles")]
    [InlineData("MainMenuBackgroundFile")]
    public void Parse_AnyOneMissing_SetsBackgroundFlagOnly_KeepsDefault(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyBackgroundFlag(r, true);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_AllFourMissing_SetsBackgroundFlagOnly()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (Animated, null), (Motion, null), (Particles, null), (File, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyBackgroundFlag(r, true);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_OtherGroupMissing_DoesNotSetBackgroundFlag()
    {
        string json = CompleteJson((Motion, "true")).Replace($"\"{UixVanillaUiConfigJson.AllowModToastsKey}\": true,", "");
        Assert.DoesNotContain(UixVanillaUiConfigJson.AllowModToastsKey, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.MissingModApiKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.True(r.Config.MainMenuBackgroundMotion);
    }

    [Fact]
    public void Parse_EmptyObject_SetsBackgroundFlag_Defaults()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.MissingMainMenuBackgroundKeys);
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
        Assert.False(r.MissingMainMenuBackgroundKeys);
    }

    [Fact]
    public void Parse_OnlyBackgroundKeys_CaseInsensitive()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(
            """{ "animatedmainmenubackground": false, "MAINMENUBACKGROUNDMOTION": true, "mainMenuBackgroundParticles": true, "mainmenubackgroundfile": "a.webp" }""");
        Assert.Equal(new UixVanillaUiConfig
        {
            AnimatedMainMenuBackground = false,
            MainMenuBackgroundMotion = true,
            MainMenuBackgroundParticles = true,
            MainMenuBackgroundFile = "a.webp",
        }, r.Config);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("AnimatedMainMenuBackground", true)]
    [InlineData("MainMenuBackgroundMotion", false)]
    [InlineData("MainMenuBackgroundParticles", false)]
    public void Parse_InvalidSwitch_ErrorAndUsesDefault_NotMissing(string key, bool defaultValue)
    {
        foreach (string raw in new[] { "0", "null", "\"nope\"", "{}" })
        {
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, raw)));
            Assert.Equal(UixVanillaUiConfig.Default, r.Config);
            Assert.Equal(defaultValue, key == Animated ? r.Config.AnimatedMainMenuBackground
                : key == Motion ? r.Config.MainMenuBackgroundMotion : r.Config.MainMenuBackgroundParticles);
            AssertOnlyBackgroundFlag(r, false);
            Assert.Contains(key, Assert.Single(r.Errors));
            Assert.Empty(r.Warnings);
        }
    }

    [Theory]
    [InlineData("\"forest.webp\"", "forest.webp")]
    [InlineData("\"forest.gif\"", "forest.gif")]
    [InlineData("\"  forest.gif \"", "forest.gif")]   // trimmed
    [InlineData("\"\"", "")]
    [InlineData("\"   \"", "")]                       // blank reads as empty, no warning
    [InlineData("null", "")]                          // null reads as empty, no warning
    public void Parse_File_Valid(string raw, string expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((File, raw)));
        Assert.Equal(expected, r.Config.MainMenuBackgroundFile);
        AssertOnlyBackgroundFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"../escape.gif\"")]
    [InlineData("\"..\"")]
    [InlineData("\"sub/forest.gif\"")]
    [InlineData("\"sub\\\\forest.gif\"")]
    [InlineData("\"C:\\\\art\\\\forest.gif\"")]
    [InlineData("\"/etc/forest.gif\"")]
    [InlineData("\"forest*.gif\"")]
    public void Parse_File_PathLike_WarnsAndReadsEmpty(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((File, raw)));
        Assert.Equal("", r.Config.MainMenuBackgroundFile);
        AssertOnlyBackgroundFlag(r, false);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains(File, warning);
        Assert.Contains(UixMainMenuBackground.OverrideFolderName, warning);
    }

    [Theory]
    [InlineData("5")]
    [InlineData("true")]
    [InlineData("[\"a.gif\"]")]
    [InlineData("{}")]
    public void Parse_File_NotAString_WarnsAndReadsEmpty(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((File, raw)));
        Assert.Equal("", r.Config.MainMenuBackgroundFile);
        AssertOnlyBackgroundFlag(r, false);
        Assert.Contains(File, Assert.Single(r.Warnings));
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_AfterHotbarIncompatibleMods_InOrder()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int previous = text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal);
        Assert.True(previous >= 0, text);
        foreach (string key in new[] { Animated, Motion, Particles, File })
        {
            int at = text.IndexOf($"\"{key}\"", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} out of order in:\n{text}");
            previous = at;
        }
        Assert.Contains($"\"{Animated}\": true", text);
        Assert.Contains($"\"{Motion}\": false", text);
        Assert.Contains($"\"{Particles}\": false", text);
        Assert.Contains($"\"{File}\": \"\"", text);
    }

    [Theory]
    [InlineData("../escape.gif")]
    [InlineData("C:\\art\\x.gif")]
    [InlineData("sub/x.webp")]
    public void Serialize_PathLikeFile_WrittenEmpty(string file)
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { MainMenuBackgroundFile = file });
        Assert.Contains($"\"{File}\": \"\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_FileTrimmed()
    {
        string text = UixVanillaUiConfigJson.Serialize(new UixVanillaUiConfig { MainMenuBackgroundFile = "  a.gif " });
        Assert.Contains($"\"{File}\": \"a.gif\"", text);
    }

    public static IEnumerable<object[]> RoundTripConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default },
        new object[] { new UixVanillaUiConfig { AnimatedMainMenuBackground = false } },
        new object[] { new UixVanillaUiConfig { MainMenuBackgroundMotion = true, MainMenuBackgroundParticles = true } },
        new object[] { new UixVanillaUiConfig { MainMenuBackgroundFile = "forest.webp" } },
        new object[]
        {
            new UixVanillaUiConfig
            {
                AnimatedMainMenuBackground = false,
                MainMenuBackgroundMotion = true,
                MainMenuBackgroundParticles = true,
                MainMenuBackgroundFile = "Night Sky.gif",
                AllowModToasts = false,
                ReplaceHotbar = false,
            },
        },
    };

    [Theory]
    [MemberData(nameof(RoundTripConfigs))]
    public void Serialize_RoundTrips(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_FileMissingKeys_AddsThemAndClearsFlag()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(CompleteJson((Motion, "true"), (Particles, null), (File, null)));
        Assert.True(partial.MissingMainMenuBackgroundKeys);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(partial.Config));
        Assert.Equal(partial.Config, again.Config);
        Assert.True(again.Config.MainMenuBackgroundMotion);
        Assert.False(again.MissingMainMenuBackgroundKeys);
        Assert.Empty(again.Warnings);
    }
}
