using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The UI font settings of the vanilla-UI config: <see cref="UixVanillaUiConfig.UiFontWeight"/> (a weight name, default Regular),
/// <see cref="UixVanillaUiConfig.UiFontItalic"/> (default false), <see cref="UixVanillaUiConfig.LanguageFonts"/> and
/// <see cref="UixVanillaUiConfig.ArabicText"/> (default true) - <see cref="UixVanillaUiConfigJson.FontKeys"/>, written after
/// MainMenuBackgroundFile and before the compat keys, with their own <see cref="UixVanillaUiConfigResult.MissingFontKeys"/> rewrite flag -
/// plus <see cref="UixVanillaUiConfigJson.WithFontChoice"/>.
/// </summary>
public class UixVanillaUiConfigFontKeysTests
{
    private const string WeightKey = UixVanillaUiConfigJson.UiFontWeightKey;
    private const string ItalicKey = UixVanillaUiConfigJson.UiFontItalicKey;
    private const string LanguageKey = UixVanillaUiConfigJson.LanguageFontsKey;
    private const string ArabicKey = UixVanillaUiConfigJson.ArabicTextKey;

    /// <summary>
    /// A complete document (the serialized defaults) with <paramref name="overrides"/> replacing raw JSON values (a null value removes the key).
    /// </summary>
    private static string CompleteJson(params (string Key, string? Raw)[] overrides)
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        foreach ((string key, string? raw) in overrides)
        {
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

    private static void AssertOnlyFontFlag(UixVanillaUiConfigResult r, bool expected)
    {
        Assert.Equal(expected, r.MissingFontKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.False(r.MissingMainMenuBackgroundKeys);
        Assert.False(r.MissingCompatKeys);
    }

    // ---------- Defaults and keys ----------

    [Fact]
    public void Defaults()
    {
        foreach (UixVanillaUiConfig c in new[] { UixVanillaUiConfig.Default, new UixVanillaUiConfig() })
        {
            Assert.Equal(UixUiFontWeight.Regular, c.UiFontWeight);
            Assert.False(c.UiFontItalic);
            Assert.True(c.LanguageFonts);
            Assert.True(c.ArabicText);
        }
    }

    [Fact]
    public void Keys_NamesAndGroup()
    {
        Assert.Equal("UiFontWeight", WeightKey);
        Assert.Equal("UiFontItalic", ItalicKey);
        Assert.Equal("LanguageFonts", LanguageKey);
        Assert.Equal("ArabicText", ArabicKey);
        Assert.Equal(new[] { WeightKey, ItalicKey, LanguageKey, ArabicKey }, UixVanillaUiConfigJson.FontKeys);
        foreach (string key in UixVanillaUiConfigJson.FontKeys)
        {
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.Keys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.MainMenuBackgroundKeys);
            Assert.DoesNotContain(key, UixVanillaUiConfigJson.CompatKeys);
        }
    }

    [Theory]
    [InlineData("UiFontWeight")]
    [InlineData("uifontweight")]
    [InlineData("UIFONTWEIGHT")]
    [InlineData("UiFontItalic")]
    [InlineData("uifontitalic")]
    [InlineData("LanguageFonts")]
    [InlineData("languagefonts")]
    [InlineData("ArabicText")]
    [InlineData("arabictext")]
    public void IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("UiFont")]
    [InlineData("UiFontWeights")]
    [InlineData("FontWeight")]
    [InlineData(" UiFontWeight")]
    [InlineData("UiFontItalics")]
    [InlineData("UiFont_Italic")]
    [InlineData("LanguageFont")]
    [InlineData("UiLanguageFonts")]
    [InlineData("ArabicTexts")]
    [InlineData("Arabic")]
    public void IsKnownKey_NearMiss_False(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    // ---------- Equality ----------

    public static IEnumerable<object[]> ChangedConfigs() => new[]
    {
        new object[] { UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Light } },
        new object[] { UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Black } },
        new object[] { UixVanillaUiConfig.Default with { UiFontItalic = true } },
        new object[] { UixVanillaUiConfig.Default with { LanguageFonts = false } },
        new object[] { UixVanillaUiConfig.Default with { ArabicText = false } },
    };

    [Theory]
    [MemberData(nameof(ChangedConfigs))]
    public void EqualityAndHash_IncludeFontFields(UixVanillaUiConfig changed)
    {
        Assert.NotEqual(UixVanillaUiConfig.Default, changed);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), changed.GetHashCode());
        UixVanillaUiConfig copy = changed with { };
        Assert.Equal(changed, copy);
        Assert.Equal(changed.GetHashCode(), copy.GetHashCode());
    }

    // ---------- Parse ----------

    [Fact]
    public void Parse_Complete_NoFlagsNoWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson());
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyFontFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"Thin\"", UixUiFontWeight.Thin)]
    [InlineData("\"light\"", UixUiFontWeight.Light)]
    [InlineData("\"Regular\"", UixUiFontWeight.Regular)]
    [InlineData("\"MEDIUM\"", UixUiFontWeight.Medium)]
    [InlineData("\"Bold\"", UixUiFontWeight.Bold)]
    [InlineData("\" extra bold \"", UixUiFontWeight.ExtraBold)]
    [InlineData("\"Extra-Bold\"", UixUiFontWeight.ExtraBold)]
    [InlineData("\"black\"", UixUiFontWeight.Black)]
    public void Parse_Weight_ByName(string raw, UixUiFontWeight expected)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, raw)));
        Assert.Equal(expected, r.Config.UiFontWeight);
        AssertOnlyFontFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"Heavy\"")]
    [InlineData("\"\"")]
    [InlineData("\"400\"")]
    [InlineData("400")]
    [InlineData("2")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[\"Light\"]")]
    [InlineData("{}")]
    public void Parse_BadWeight_WarnsAndReadsRegular(string raw)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, raw), (ItalicKey, "true")));
        Assert.Equal(UixUiFontWeight.Regular, r.Config.UiFontWeight);
        Assert.True(r.Config.UiFontItalic);
        AssertOnlyFontFlag(r, false);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("\"UiFontWeight\"", warning, StringComparison.Ordinal);
        Assert.Contains("Regular", warning, StringComparison.Ordinal);
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            Assert.Contains("\"" + UixUiFontWeights.Name(weight) + "\"", warning, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Parse_Italic_True()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ItalicKey, "true")));
        Assert.True(r.Config.UiFontItalic);
        AssertOnlyFontFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_BadItalic_ErrorKeepsDefault()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ItalicKey, "\"maybe\"")));
        Assert.False(r.Config.UiFontItalic);
        AssertOnlyFontFlag(r, false);
        Assert.Equal("\"UiFontItalic\" must be true or false (got \"maybe\"); using the default (false).", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_LanguageFonts_TrueAndFalse()
    {
        foreach (bool on in new[] { false, true })
        {
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((LanguageKey, on ? "true" : "false")));
            Assert.Equal(UixVanillaUiConfig.Default with { LanguageFonts = on }, r.Config);
            AssertOnlyFontFlag(r, false);
            Assert.Empty(r.Warnings);
            Assert.Empty(r.Errors);
        }
    }

    [Fact]
    public void Parse_ArabicText_TrueAndFalse()
    {
        foreach (bool on in new[] { false, true })
        {
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ArabicKey, on ? "true" : "false")));
            Assert.Equal(UixVanillaUiConfig.Default with { ArabicText = on }, r.Config);
            AssertOnlyFontFlag(r, false);
            Assert.Empty(r.Warnings);
            Assert.Empty(r.Errors);
        }
    }

    [Theory]
    [InlineData("\"maybe\"")]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("[false]")]
    public void Parse_BadLanguageFonts_ErrorKeepsDefault(string raw)
    {
        // Like every switch: reported as an error (logged at error level), not in Warnings.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((LanguageKey, raw)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyFontFlag(r, false);
        string error = Assert.Single(r.Errors);
        Assert.Contains("\"LanguageFonts\" must be true or false", error, StringComparison.Ordinal);
        Assert.Contains("using the default (true)", error, StringComparison.Ordinal);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"maybe\"")]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("[false]")]
    public void Parse_BadArabicText_ErrorKeepsDefault(string raw)
    {
        // Like every switch: reported as an error (logged at error level), not in Warnings.
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ArabicKey, raw)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyFontFlag(r, false);
        string error = Assert.Single(r.Errors);
        Assert.Contains("\"ArabicText\" must be true or false", error, StringComparison.Ordinal);
        Assert.Contains("using the default (true)", error, StringComparison.Ordinal);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_QuotedLanguageFonts_ReadWithWarning()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((LanguageKey, "\"false\"")));
        Assert.False(r.Config.LanguageFonts);
        Assert.Contains("\"LanguageFonts\"", Assert.Single(r.Warnings), StringComparison.Ordinal);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Parse_QuotedArabicText_ReadWithWarning()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((ArabicKey, "\"false\"")));
        Assert.False(r.Config.ArabicText);
        Assert.Contains("\"ArabicText\"", Assert.Single(r.Warnings), StringComparison.Ordinal);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("UiFontWeight")]
    [InlineData("UiFontItalic")]
    [InlineData("LanguageFonts")]
    [InlineData("ArabicText")]
    public void Parse_AnyOneMissing_SetsFontFlagOnly_KeepsDefault(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((key, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyFontFlag(r, true);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_AllMissing_SetsFontFlagOnly()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, null), (ItalicKey, null), (LanguageKey, null), (ArabicKey, null)));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        AssertOnlyFontFlag(r, true);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingWeight_KeepsPresentItalic()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, null), (ItalicKey, "true")));
        Assert.Equal(UixVanillaUiConfig.Default with { UiFontItalic = true }, r.Config);
        AssertOnlyFontFlag(r, true);
    }

    [Fact]
    public void Parse_FileFromBeforeLanguageFonts_KeepsTheWeight()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, "\"Light\""), (ItalicKey, "true"), (LanguageKey, null)));
        Assert.Equal(UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Light, UiFontItalic = true }, r.Config);
        AssertOnlyFontFlag(r, true);
    }

    [Fact]
    public void Parse_FileFromBeforeArabicText_KeepsLanguageFonts()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson((LanguageKey, "false"), (ArabicKey, null)));
        Assert.Equal(UixVanillaUiConfig.Default with { LanguageFonts = false }, r.Config);
        AssertOnlyFontFlag(r, true);
    }

    [Fact]
    public void Parse_OtherGroupMissing_DoesNotSetFontFlag()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(CompleteJson(
            (UixVanillaUiConfigJson.MainMenuBackgroundFileKey, null), (UixVanillaUiConfigJson.CompatModesKey, null), (WeightKey, "\"Light\"")));
        Assert.Equal(UixUiFontWeight.Light, r.Config.UiFontWeight);
        Assert.False(r.MissingFontKeys);
        Assert.True(r.MissingMainMenuBackgroundKeys);
        Assert.True(r.MissingCompatKeys);
    }

    [Fact]
    public void Parse_KeysCaseInsensitive()
    {
        string complete = CompleteJson((WeightKey, null), (ItalicKey, null), (LanguageKey, null), (ArabicKey, null));
        Assert.StartsWith("{", complete, StringComparison.Ordinal);
        string json = "{\"uifontweight\":\"Thin\",\"UIFONTITALIC\":true,\"languagefonts\":false,\"arabicTEXT\":false," + complete.Substring(1);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixUiFontWeight.Thin, r.Config.UiFontWeight);
        Assert.True(r.Config.UiFontItalic);
        Assert.False(r.Config.LanguageFonts);
        Assert.False(r.Config.ArabicText);
        AssertOnlyFontFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_OldFileWithoutFontKeys_RoundTripsAfterRewrite()
    {
        UixVanillaUiConfigResult old = UixVanillaUiConfigJson.Parse(CompleteJson((WeightKey, null), (ItalicKey, null), (LanguageKey, null), (ArabicKey, null)));
        Assert.True(old.MissingFontKeys);
        UixVanillaUiConfigResult rewritten = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(old.Config));
        Assert.False(rewritten.MissingFontKeys);
        Assert.Equal(old.Config, rewritten.Config);
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_Default_WritesRegularFalseAndTrue()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        Assert.Equal("Regular", root[WeightKey]!.GetValue<string>());
        Assert.False(root[ItalicKey]!.GetValue<bool>());
        Assert.True(root[LanguageKey]!.GetValue<bool>());
        Assert.True(root[ArabicKey]!.GetValue<bool>());
    }

    [Fact]
    public void Serialize_FontKeys_AfterBackgroundFile_BeforeCompatKeys()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        List<string> names = root.Select(p => p.Key).ToList();
        int file = names.IndexOf(UixVanillaUiConfigJson.MainMenuBackgroundFileKey);
        Assert.True(file >= 0);
        Assert.Equal(UixVanillaUiConfigJson.FontKeys.Concat(UixVanillaUiConfigJson.CompatKeys), names.Skip(file + 1));
    }

    [Fact]
    public void Serialize_EveryKeyIsKnown_NoDuplicates()
    {
        JsonObject root = JsonNode.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default))!.AsObject();
        List<string> names = root.Select(p => p.Key).ToList();
        Assert.All(names, n => Assert.True(UixVanillaUiConfigJson.IsKnownKey(n), n));
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Serialize_UndefinedWeight_WritesRegular()
    {
        string json = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { UiFontWeight = (UixUiFontWeight)42 });
        JsonObject root = JsonNode.Parse(json)!.AsObject();
        Assert.Equal("Regular", root[WeightKey]!.GetValue<string>());
    }

    [Fact]
    public void RoundTrip_EveryWeight_BothSlants()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            foreach (bool italic in new[] { false, true })
            {
                UixVanillaUiConfig config = UixVanillaUiConfig.Default with { UiFontWeight = weight, UiFontItalic = italic };
                string json = UixVanillaUiConfigJson.Serialize(config);
                JsonObject root = JsonNode.Parse(json)!.AsObject();
                Assert.Equal(UixUiFontWeights.Name(weight), root[WeightKey]!.GetValue<string>());
                Assert.Equal(italic, root[ItalicKey]!.GetValue<bool>());
                UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
                Assert.Equal(config, r.Config);
                AssertOnlyFontFlag(r, false);
                Assert.Empty(r.Warnings);
            }
        }
    }

    [Fact]
    public void RoundTrip_LanguageFonts()
    {
        foreach (bool on in new[] { false, true })
        {
            UixVanillaUiConfig config = UixVanillaUiConfig.Default with { LanguageFonts = on };
            string json = UixVanillaUiConfigJson.Serialize(config);
            Assert.Equal(on, JsonNode.Parse(json)!.AsObject()[LanguageKey]!.GetValue<bool>());
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
            Assert.Equal(config, r.Config);
            AssertOnlyFontFlag(r, false);
            Assert.Empty(r.Warnings);
            Assert.Empty(r.Errors);
        }
    }

    [Fact]
    public void RoundTrip_ArabicText()
    {
        foreach (bool on in new[] { false, true })
        {
            UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ArabicText = on };
            string json = UixVanillaUiConfigJson.Serialize(config);
            Assert.Equal(on, JsonNode.Parse(json)!.AsObject()[ArabicKey]!.GetValue<bool>());
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
            Assert.Equal(config, r.Config);
            AssertOnlyFontFlag(r, false);
            Assert.Empty(r.Warnings);
            Assert.Empty(r.Errors);
        }
    }

    /// <summary>Every switch of the config at once: at its default, all the other way round, and each one alone.</summary>
    [Fact]
    public void RoundTrip_EverySwitch_Together()
    {
        PropertyInfo[] switches = typeof(UixVanillaUiConfig).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.PropertyType == typeof(bool) && p.CanWrite).ToArray();
        Assert.Contains(switches, p => p.Name == LanguageKey);
        Assert.Contains(switches, p => p.Name == ArabicKey);
        // Only these are off by default.
        Assert.Equal(new[] { "MainMenuBackgroundMotion", "MainMenuBackgroundParticles", ItalicKey },
            switches.Where(p => !(bool)p.GetValue(UixVanillaUiConfig.Default)!).Select(p => p.Name));

        Check();
        Check(switches);
        foreach (PropertyInfo one in switches)
        {
            Check(one);
        }

        static void Check(params PropertyInfo[] flipped)
        {
            UixVanillaUiConfig config = UixVanillaUiConfig.Default with { };
            foreach (PropertyInfo p in flipped)
            {
                p.SetValue(config, !(bool)p.GetValue(config)!);
            }
            UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
            Assert.Equal(config, r.Config);
            foreach (PropertyInfo p in flipped)
            {
                Assert.NotEqual(p.GetValue(UixVanillaUiConfig.Default), p.GetValue(r.Config));
            }
            AssertOnlyFontFlag(r, false);
            Assert.Empty(r.Warnings);
            Assert.Empty(r.Errors);
        }
    }

    // ---------- WithFontChoice ----------

    [Theory]
    [InlineData("{")]
    [InlineData("not json")]
    [InlineData("{\"UiFontWeight\": }")]
    public void WithFontChoice_InvalidJson_Null(string json)
    {
        Assert.Null(UixVanillaUiConfigJson.WithFontChoice(json, UixUiFontWeight.Light, true));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[{}]")]
    [InlineData("\"text\"")]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("null")]
    public void WithFontChoice_NonObjectRoot_Null(string json)
    {
        Assert.Null(UixVanillaUiConfigJson.WithFontChoice(json, UixUiFontWeight.Light, true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n ")]
    public void WithFontChoice_BlankFile_DefaultsWithChoice(string? json)
    {
        string? result = UixVanillaUiConfigJson.WithFontChoice(json, UixUiFontWeight.ExtraBold, true);
        Assert.NotNull(result);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(result);
        Assert.Equal(UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.ExtraBold, UiFontItalic = true }, r.Config);
        Assert.Equal(UixVanillaUiConfigJson.Serialize(r.Config), result);
        AssertOnlyFontFlag(r, false);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void WithFontChoice_KeepsOtherSettings_ReplacesFontChoice()
    {
        string firstSwitch = UixVanillaUiConfigJson.Keys[0];
        string json = CompleteJson((firstSwitch, "false"), (UixVanillaUiConfigJson.MainMenuBackgroundFileKey, "\"forest.webp\""),
            (WeightKey, "\"Black\""), (ItalicKey, "true"));
        UixVanillaUiConfig before = UixVanillaUiConfigJson.Parse(json).Config;

        string? result = UixVanillaUiConfigJson.WithFontChoice(json, UixUiFontWeight.Thin, false);

        Assert.NotNull(result);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(result);
        Assert.Equal(before with { UiFontWeight = UixUiFontWeight.Thin, UiFontItalic = false }, r.Config);
        JsonObject root = JsonNode.Parse(result!)!.AsObject();
        Assert.False(root[firstSwitch]!.GetValue<bool>());
        Assert.Equal("forest.webp", root[UixVanillaUiConfigJson.MainMenuBackgroundFileKey]!.GetValue<string>());
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void WithFontChoice_KeepsLanguageFonts()
    {
        foreach (bool on in new[] { false, true })
        {
            string? result = UixVanillaUiConfigJson.WithFontChoice(CompleteJson((LanguageKey, on ? "true" : "false")), UixUiFontWeight.Light, true);
            Assert.NotNull(result);
            Assert.Equal(UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Light, UiFontItalic = true, LanguageFonts = on },
                UixVanillaUiConfigJson.Parse(result).Config);
        }
    }

    [Fact]
    public void WithFontChoice_KeepsArabicText()
    {
        foreach (bool on in new[] { false, true })
        {
            string? result = UixVanillaUiConfigJson.WithFontChoice(CompleteJson((ArabicKey, on ? "true" : "false")), UixUiFontWeight.Light, true);
            Assert.NotNull(result);
            Assert.Equal(UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Light, UiFontItalic = true, ArabicText = on },
                UixVanillaUiConfigJson.Parse(result).Config);
        }
    }

    [Fact]
    public void WithFontChoice_OldFileWithoutFontKeys_AddsThem()
    {
        string json = CompleteJson((WeightKey, null), (ItalicKey, null));
        string? result = UixVanillaUiConfigJson.WithFontChoice(json, UixUiFontWeight.Medium, true);
        Assert.NotNull(result);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(result);
        Assert.Equal(UixUiFontWeight.Medium, r.Config.UiFontWeight);
        Assert.True(r.Config.UiFontItalic);
        AssertOnlyFontFlag(r, false);
    }

    [Fact]
    public void WithFontChoice_EmptyObject_DefaultsWithChoice()
    {
        string? result = UixVanillaUiConfigJson.WithFontChoice("{}", UixUiFontWeight.Light, false);
        Assert.NotNull(result);
        Assert.Equal(UixVanillaUiConfig.Default with { UiFontWeight = UixUiFontWeight.Light },
            UixVanillaUiConfigJson.Parse(result).Config);
    }

    [Fact]
    public void WithFontChoice_UndefinedWeight_WritesRegular()
    {
        string? result = UixVanillaUiConfigJson.WithFontChoice(CompleteJson((WeightKey, "\"Black\"")), (UixUiFontWeight)99, true);
        Assert.NotNull(result);
        UixVanillaUiConfig config = UixVanillaUiConfigJson.Parse(result).Config;
        Assert.Equal(UixUiFontWeight.Regular, config.UiFontWeight);
        Assert.True(config.UiFontItalic);
    }
}
