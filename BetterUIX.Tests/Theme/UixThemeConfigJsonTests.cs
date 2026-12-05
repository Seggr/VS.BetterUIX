using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixThemeConfigJsonTests
{
    /// <summary>The mod's default preset (BetterUIX ThemeConfig.DefaultPreset).</summary>
    private const string DefaultPresetId = UixThemePresets.AshBloodId;

    private static UixThemePreset Ember => UixThemePresets.EmberAsh;
    private static UixThemePreset DefaultPreset => UixThemePresets.Get(DefaultPresetId);
    private static UixThemePreset Dflt => UixThemePresets.Default;

    private static string S(UixTheme theme) => UixThemeJson.Serialize(theme);

    // ---------- Parse: preset selection ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "preset": null }""")]
    public void Parse_NoPreset_UsesDefaultPresetWithoutWarning(string? json)
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(S(DefaultPreset.Theme), S(sel.Theme));
    }

    [Fact]
    public void Parse_NoPreset_TokensOverrideDefaultPreset()
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse("""{ "colors": { "primary": "#ff0000" } }""", DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(DefaultPreset.Theme.Colors with { Primary = UixColor.FromHex("#ff0000") }, sel.Theme.Colors);
    }

    [Fact]
    public void Parse_DefaultPresetWithOverrides()
    {
        const string json = """
            {
              "preset": "default",
              "colors": { "danger": "#aa0000" },
              "radii": { "md": 2 }
            }
            """;
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);

        Assert.Same(Dflt, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(UixDefaultTheme.Dark.Colors with { Danger = UixColor.FromHex("#aa0000") }, sel.Theme.Colors);
        Assert.Equal(UixDefaultTheme.Dark.Radii with { Md = 2f }, sel.Theme.Radii);
        Assert.Equal(UixDefaultTheme.Dark.Typography, sel.Theme.Typography);
    }

    [Theory]
    [InlineData("""{ "preset": "DEFAULT" }""")]
    [InlineData("""{ "Preset": " default " }""")]
    [InlineData("""{ "PRESET": "Default" }""")]
    public void Parse_PresetKeyAndValue_AreCaseInsensitiveAndTrimmed(string json)
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);
        Assert.Same(Dflt, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(S(UixDefaultTheme.Dark), S(sel.Theme));
    }

    [Fact]
    public void Parse_UnknownPreset_FallsBackWithWarning_AndKeepsOverrides()
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse("""{ "preset": "neon", "radii": { "lg": 1 } }""", DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.NotNull(sel.Warning);
        Assert.Contains("neon", sel.Warning);
        Assert.Contains("ember-ash", sel.Warning);
        Assert.Equal(DefaultPreset.Theme.Radii with { Lg = 1f }, sel.Theme.Radii);
    }

    [Theory]
    [InlineData("""{ "preset": 1 }""")]
    [InlineData("""{ "preset": true }""")]
    [InlineData("""{ "preset": ["default"] }""")]
    [InlineData("""{ "preset": { "id": "default" } }""")]
    public void Parse_NonStringPreset_FallsBackWithWarning(string json)
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.NotNull(sel.Warning);
        Assert.Contains("preset", sel.Warning);
        Assert.Equal(S(DefaultPreset.Theme), S(sel.Theme));
    }

    [Fact]
    public void Parse_FallbackFollowsDefaultPresetArgument()
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse("""{ "preset": "neon" }""", UixThemePresets.DefaultId);
        Assert.Same(Dflt, sel.Preset);
        Assert.NotNull(sel.Warning);
    }

    [Fact]
    public void Parse_UnknownDefaultPresetId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => UixThemeConfigJson.Parse("{}", "neon"));
    }

    [Fact]
    public void Parse_PresetOverride_ReplacesFilePreset_KeepsFileOverrides()
    {
        const string json = """{ "preset": "default", "colors": { "primary": "#ff0000" } }""";
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId, presetOverride: "ember-ash");

        Assert.Same(Ember, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(Ember.Theme.Colors with { Primary = UixColor.FromHex("#ff0000") }, sel.Theme.Colors);
        Assert.Equal(Ember.Theme.Radii, sel.Theme.Radii);
    }

    [Fact]
    public void Parse_PresetOverride_WithFileWithoutPreset()
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse("""{ "radii": { "sm": 1 } }""", DefaultPresetId, presetOverride: "default");

        Assert.Same(Dflt, sel.Preset);
        Assert.Equal(UixDefaultTheme.Dark.Radii with { Sm = 1f }, sel.Theme.Radii);
    }

    [Fact]
    public void Parse_UnknownPresetOverride_FallsBackWithWarning()
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse("""{ "preset": "default" }""", DefaultPresetId, presetOverride: "neon");

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.NotNull(sel.Warning);
        Assert.Contains("neon", sel.Warning);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{ "colors": { "primary": "nope" } }""")]
    public void Parse_InvalidDocument_ThrowsJsonException(string json)
    {
        Assert.ThrowsAny<JsonException>(() => UixThemeConfigJson.Parse(json, DefaultPresetId));
    }

    // ---------- TryParse ----------

    [Fact]
    public void TryParse_Valid_ReturnsTrue()
    {
        Assert.True(UixThemeConfigJson.TryParse("""{ "preset": "default" }""", DefaultPresetId, out UixThemeSelection sel, out string? error));
        Assert.Null(error);
        Assert.Same(Dflt, sel.Preset);
    }

    [Fact]
    public void TryParse_UnknownPreset_IsSuccessWithWarning()
    {
        Assert.True(UixThemeConfigJson.TryParse("""{ "preset": "neon" }""", DefaultPresetId, out UixThemeSelection sel, out string? error));
        Assert.Null(error);
        Assert.Same(DefaultPreset, sel.Preset);
        Assert.NotNull(sel.Warning);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "preset": "default", "colors": { "primary": "nope" } }""")]
    [InlineData("""{ "preset": "default", "radii": { "md": "big" } }""")]
    public void TryParse_Failure_ReturnsFallbackSelectionAndError(string json)
    {
        Assert.False(UixThemeConfigJson.TryParse(json, DefaultPresetId, out UixThemeSelection sel, out string? error));

        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.Same(DefaultPreset, sel.Preset);
        Assert.Same(DefaultPreset.Theme, sel.Theme);
        Assert.Null(sel.Warning);
    }

    /// <summary>TryParse is the host's no-throw entry point: no user-written text may escape it as an exception.</summary>
    [Theory]
    [InlineData("""{ "colors": "red" }""")]
    [InlineData("""{ "colors": { "primary": "#ff0000", "primary": "#00ff00" } }""")]
    [InlineData("""{ "colors": { "primary": "#ff0000", "Primary": "#00ff00" } }""")]
    [InlineData("""{ "preset": "default", "PRESET": "ember-ash" }""")]
    [InlineData("""{ "elevation": { "levels": "none" } }""")]
    [InlineData("""{ "elevation": { "levels": [1, 2] } }""")]
    [InlineData("""{ "typography": { "body-weight": "heavy" } }""")]
    [InlineData("""{ "spacing": { "base": 1e999 } }""")]
    public void TryParse_OddInput_NeverThrows(string json)
    {
        Exception? thrown = Record.Exception(() =>
            UixThemeConfigJson.TryParse(json, DefaultPresetId, out UixThemeSelection _, out string? _));
        Assert.Null(thrown);
    }

    // ---------- Duplicate keys: last wins, case-insensitive ----------

    [Theory]
    [InlineData("""{ "colors": { "primary": "#f00", "primary": "#0f0" } }""")]
    [InlineData("""{ "colors": { "primary": "#f00", "Primary": "#0f0" } }""")]
    public void Parse_DuplicateLeafKey_LastWins(string json)
    {
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(UixColor.FromHex("#00ff00"), sel.Theme.Colors.Primary);
        Assert.Equal("#00ff00", sel.Theme.Colors.Primary.ToHex());
        Assert.Equal(DefaultPreset.Theme.Colors with { Primary = UixColor.FromHex("#0f0") }, sel.Theme.Colors);
    }

    [Theory]
    [InlineData("""{ "preset": "default", "PRESET": "ember-ash" }""", UixThemePresets.DefaultId, UixThemePresets.EmberAshId)]
    [InlineData("""{ "preset": "ember-ash", "Preset": "default" }""", UixThemePresets.EmberAshId, UixThemePresets.DefaultId)]
    public void Parse_DuplicatePresetKey_LastWins(string json, string fallbackId, string expectedId)
    {
        // The fallback is the *other* preset, so the expected selection can only come from the last key.
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, fallbackId);

        Assert.Equal(expectedId, sel.Preset.Id);
        Assert.Null(sel.Warning);
        Assert.Equal(S(sel.Preset.Theme), S(sel.Theme));
    }

    [Fact]
    public void TryParse_DuplicatePresetKey_LastWins()
    {
        bool ok = UixThemeConfigJson.TryParse("""{ "preset": "default", "PRESET": "ember-ash" }""",
            UixThemePresets.DefaultId, out UixThemeSelection sel, out string? error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Same(Ember, sel.Preset);
    }

    [Fact]
    public void Parse_DuplicateGroupObject_LaterObjectReplacesEarlierWhole()
    {
        const string json = """{ "colors": { "primary": "#f00" }, "Colors": { "surface": "#111" } }""";
        UixThemeSelection sel = UixThemeConfigJson.Parse(json, DefaultPresetId);

        Assert.Same(DefaultPreset, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(DefaultPreset.Theme.Colors.Primary, sel.Theme.Colors.Primary);
        Assert.Equal(UixColor.FromHex("#111111"), sel.Theme.Colors.Surface);
        Assert.Equal(DefaultPreset.Theme.Colors with { Surface = UixColor.FromHex("#111") }, sel.Theme.Colors);
    }

    [Fact]
    public void TryParse_Failure_WithPresetOverride_StillFallsBackToDefaultPreset()
    {
        Assert.False(UixThemeConfigJson.TryParse("{", DefaultPresetId, out UixThemeSelection sel, out string? error, presetOverride: "default"));
        Assert.NotNull(error);
        Assert.Same(DefaultPreset, sel.Preset);
    }

    // ---------- NewFileText ----------

    [Theory]
    [InlineData(UixThemePresets.DefaultId)]
    [InlineData(UixThemePresets.EmberAshId)]
    public void NewFileText_ParsesBackToSamePreset(string presetId)
    {
        string text = UixThemeConfigJson.NewFileText(presetId);
        // Parse with the *other* preset as default, so the file's preset is what decides.
        string otherDefault = presetId == UixThemePresets.DefaultId ? UixThemePresets.EmberAshId : UixThemePresets.DefaultId;

        UixThemeSelection sel = UixThemeConfigJson.Parse(text, otherDefault);

        UixThemePreset expected = UixThemePresets.Get(presetId);
        Assert.Same(expected, sel.Preset);
        Assert.Null(sel.Warning);
        Assert.Equal(S(expected.Theme), S(sel.Theme));
        Assert.Contains($"\"preset\": \"{presetId}\"", text);
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(text));
    }

    [Fact]
    public void NewFileText_ListsEveryPresetId_AndUsesCanonicalId()
    {
        string text = UixThemeConfigJson.NewFileText(" EMBER-ASH ");
        foreach (string id in UixThemePresets.Ids)
        {
            Assert.Contains($"\"{id}\"", text);
        }
        Assert.Contains("\"preset\": \"ember-ash\"", text);
    }

    [Fact]
    public void NewFileText_UnknownPreset_Throws()
    {
        Assert.Throws<ArgumentException>(() => UixThemeConfigJson.NewFileText("neon"));
    }

    // ---------- IsUntouchedLegacyDefault ----------

    private static JsonObject DarkDump() => JsonNode.Parse(UixThemeJson.Serialize(UixDefaultTheme.Dark))!.AsObject();

    [Fact]
    public void IsUntouchedLegacyDefault_TrueForSerializedDark()
    {
        Assert.True(UixThemeConfigJson.IsUntouchedLegacyDefault(UixThemeJson.Serialize(UixDefaultTheme.Dark)));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_TrueForCrlfDump()
    {
        string crlf = UixThemeJson.Serialize(UixDefaultTheme.Dark).Replace("\r\n", "\n").Replace("\n", "\r\n");
        Assert.True(UixThemeConfigJson.IsUntouchedLegacyDefault(crlf));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_TrueForDumpMissingLeafKeys()
    {
        JsonObject dump = DarkDump();
        dump["colors"]!.AsObject().Remove("shadow");
        dump["colors"]!.AsObject().Remove("overlay");
        dump["typography"]!.AsObject().Remove("medium-font-family");
        dump["typography"]!.AsObject().Remove("decorative-font-family");
        dump["motion"]!.AsObject().Remove("enabled");
        dump.Remove("apply-to-gui-style");

        Assert.True(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_FalseForEditedValue()
    {
        JsonObject dump = DarkDump();
        dump["colors"]!["primary"] = "#ff0000";
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_FalseForEditedNumber()
    {
        JsonObject dump = DarkDump();
        dump["radii"]!["md"] = 7;
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_FalseForEditedElevationLevels()
    {
        JsonObject dump = DarkDump();
        dump["elevation"]!["levels"]!.AsArray().RemoveAt(4);
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Fact]
    public void IsUntouchedLegacyDefault_FalseForUnknownExtraKey()
    {
        JsonObject dump = DarkDump();
        dump["colors"]!["sparkle"] = "#ffffff";
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("ember-ash")]
    public void IsUntouchedLegacyDefault_FalseForFileWithPreset(string preset)
    {
        JsonObject dump = DarkDump();
        dump["preset"] = preset;
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Theory]
    [InlineData("colors")]
    [InlineData("spacing")]
    [InlineData("radii")]
    [InlineData("elevation")]
    [InlineData("typography")]
    [InlineData("motion")]
    public void IsUntouchedLegacyDefault_FalseForMissingGroup(string group)
    {
        JsonObject dump = DarkDump();
        Assert.True(dump.Remove(group));
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(dump.ToJsonString()));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{ \"colors\": ")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("42")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    public void IsUntouchedLegacyDefault_FalseForMalformedEmptyOrNonObject(string? json)
    {
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(json));
    }

    /// <summary>The host calls this on every user file before TryParse, outside any ArgumentException handler.</summary>
    [Theory]
    [InlineData("""{ "colors": { "primary": "#6366f1", "primary": "#6366f1" } }""")]
    [InlineData("""{ "preset": "default", "Preset": "default" }""")]
    [InlineData("""{ "colors": {}, "Colors": {} }""")]
    public void IsUntouchedLegacyDefault_DuplicateKeys_ReturnsFalseWithoutThrowing(string json)
    {
        bool result = true;
        Exception? thrown = Record.Exception(() => result = UixThemeConfigJson.IsUntouchedLegacyDefault(json));
        Assert.Null(thrown);
        Assert.False(result);
    }

    [Fact]
    public void IsUntouchedLegacyDefault_FalseForEmberAshDump()
    {
        Assert.False(UixThemeConfigJson.IsUntouchedLegacyDefault(UixThemePresets.EmberAsh.Json));
    }

    // ---------- WithPreset ----------

    private const string AshBloodId = UixThemePresets.AshBloodId;

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void WithPreset_BlankText_ReturnsNewFileText(string? json)
    {
        Assert.Equal(UixThemeConfigJson.NewFileText(AshBloodId), UixThemeConfigJson.WithPreset(json, AshBloodId));
    }

    [Fact]
    public void WithPreset_CommentedFile_ReplacesOnlyPresetValueAndKeepsComments()
    {
        const string input = "{\n  // pick a look\n  /* block comment */\n  \"preset\": \"ember-ash\", // trailing\n  \"radii\": { \"md\": 6 }\n}\n";
        const string expected = "{\n  // pick a look\n  /* block comment */\n  \"preset\": \"ash-blood\", // trailing\n  \"radii\": { \"md\": 6 }\n}\n";
        Assert.Equal(expected, UixThemeConfigJson.WithPreset(input, AshBloodId));
    }

    [Fact]
    public void WithPreset_SamePresetAlreadySet_ReturnsInputUnchanged()
    {
        const string input = "{\n  // keep me\n  \"preset\": \"ash-blood\",\n  \"colors\": { \"primary\": \"#ff0000\" }\n}\n";
        Assert.Equal(input, UixThemeConfigJson.WithPreset(input, AshBloodId));
    }

    [Fact]
    public void WithPreset_NullValueWithUppercaseKey_IsReplaced()
    {
        Assert.Equal("""{ "PRESET": "ash-blood", "colors": {} }""",
            UixThemeConfigJson.WithPreset("""{ "PRESET": null, "colors": {} }""", AshBloodId));
    }

    [Fact]
    public void WithPreset_DuplicatePresetKeys_AllReplaced()
    {
        Assert.Equal("""{ "preset": "ash-blood", "Preset": "ash-blood" }""",
            UixThemeConfigJson.WithPreset("""{ "preset": "default", "Preset": "ember-ash" }""", AshBloodId));
    }

    [Fact]
    public void WithPreset_EmptyObject_InsertsPreset()
    {
        Assert.Equal("{\n  \"preset\": \"ash-blood\"\n}", UixThemeConfigJson.WithPreset("{}", AshBloodId));
    }

    [Fact]
    public void WithPreset_ObjectWithMembers_InsertsPresetAsFirstMember()
    {
        Assert.Equal("{\n  \"preset\": \"ash-blood\", \"radii\": { \"md\": 6 } }",
            UixThemeConfigJson.WithPreset("""{ "radii": { "md": 6 } }""", AshBloodId));
    }

    [Fact]
    public void WithPreset_CrlfInput_InsertsCrlfNewline()
    {
        const string input = "{\r\n  \"radii\": { \"md\": 6 }\r\n}\r\n";
        const string expected = "{\r\n  \"preset\": \"ash-blood\",\r\n  \"radii\": { \"md\": 6 }\r\n}\r\n";
        Assert.Equal(expected, UixThemeConfigJson.WithPreset(input, AshBloodId));
    }

    [Fact]
    public void WithPreset_CommentedOutAndNestedPreset_AreUntouched()
    {
        const string input = "{\n  // \"preset\": \"x\",\n  \"colors\": {\"preset\": \"x\"}\n}";
        const string expected = "{\n  \"preset\": \"ash-blood\",\n  // \"preset\": \"x\",\n  \"colors\": {\"preset\": \"x\"}\n}";
        Assert.Equal(expected, UixThemeConfigJson.WithPreset(input, AshBloodId));
    }

    [Theory]
    [InlineData("[1]")]
    [InlineData("{")]
    [InlineData("{} {}")]
    [InlineData("{\"a\": \"x")]
    [InlineData("{ /* x ")]
    [InlineData("{ a: 1 }")]
    [InlineData("garbage")]
    public void WithPreset_UneditableText_ReturnsNull(string json)
    {
        Assert.Null(UixThemeConfigJson.WithPreset(json, AshBloodId));
    }

    [Fact]
    public void WithPreset_UnknownPreset_Throws()
    {
        Assert.Throws<ArgumentException>(() => UixThemeConfigJson.WithPreset("{}", "neon"));
    }
}
