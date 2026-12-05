using System;
using System.Linq;
using System.Text.Json;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary><see cref="UixThemeJson.DeserializeOver"/>: config tokens merged over a preset.</summary>
public class UixThemeJsonDeserializeOverTests
{
    private static UixTheme Ember => UixThemePresets.EmberAsh.Theme;

    private static string S(UixTheme theme) => UixThemeJson.Serialize(theme);

    [Fact]
    public void PartialObject_MergesKeyByKey_KeepsRestOfPreset()
    {
        const string json = """
            {
              "colors": { "primary": "#ff0000" },
              "radii": { "lg": 12 }
            }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json);

        Assert.Equal(Ember.Colors with { Primary = UixColor.FromHex("#ff0000") }, t.Colors);
        Assert.Equal(Ember.Radii with { Lg = 12f }, t.Radii);
        Assert.Equal(Ember.Spacing, t.Spacing);
        Assert.Equal(Ember.Typography, t.Typography);
        Assert.Equal(Ember.Motion, t.Motion);
        Assert.Equal(Ember.Name, t.Name);
        Assert.Equal(Ember.Elevation.Levels.ToArray(), t.Elevation.Levels.ToArray());
        // The base preset must not be mutated by the merge.
        Assert.Equal(UixColor.FromHex("#d9712a"), Ember.Colors.Primary);
    }

    [Fact]
    public void NestedPartial_TypographySizes_MergeKeyByKey()
    {
        UixTheme t = UixThemeJson.DeserializeOver(Ember, """{ "typography": { "sizes": { "base": 19 } } }""");

        Assert.Equal(Ember.Typography.Sizes with { Base = 19f }, t.Typography.Sizes);
        Assert.Equal(Ember.Typography.FontFamily, t.Typography.FontFamily);
        Assert.Equal(Ember.Typography.LineHeight, t.Typography.LineHeight);
    }

    [Fact]
    public void Keys_AreCaseInsensitive()
    {
        const string json = """
            {
              "Colors": { "Primary": "#00ff00", "ON-PRIMARY": "#000000" },
              "RADII": { "Md": 2 }
            }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json);

        Assert.Equal(Ember.Colors with
        {
            Primary = UixColor.FromHex("#00ff00"),
            OnPrimary = UixColor.FromHex("#000000"),
        }, t.Colors);
        Assert.Equal(Ember.Radii with { Md = 2f }, t.Radii);
    }

    [Fact]
    public void ExplicitNull_KeepsPresetValue()
    {
        const string json = """
            {
              "name": null,
              "colors": { "primary": null, "danger": "#123456" },
              "radii": null,
              "elevation": { "levels": null },
              "typography": { "font-family": null, "sizes": null },
              "motion": null
            }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json);

        Assert.Equal(Ember.Name, t.Name);
        Assert.Equal(Ember.Colors with { Danger = UixColor.FromHex("#123456") }, t.Colors);
        Assert.Equal(Ember.Radii, t.Radii);
        Assert.Equal(Ember.Elevation.Levels.ToArray(), t.Elevation.Levels.ToArray());
        Assert.Equal(Ember.Typography, t.Typography);
        Assert.Equal(Ember.Motion, t.Motion);
    }

    [Fact]
    public void Arrays_ReplaceWholeList()
    {
        const string json = """
            { "elevation": { "levels": [ { "blur": 1, "offset-y": 2, "alpha": 0.5 } ] } }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json);

        Assert.Equal(new[] { new UixShadowToken(1f, 2f, 0.5f) }, t.Elevation.Levels.ToArray());
        Assert.Equal(5, Ember.Elevation.Levels.Count);
    }

    [Fact]
    public void Arrays_EmptyList_ReplacesWithEmpty()
    {
        UixTheme t = UixThemeJson.DeserializeOver(Ember, """{ "elevation": { "levels": [] } }""");
        Assert.Empty(t.Elevation.Levels);
    }

    [Theory]
    [InlineData("preset")]
    [InlineData("PRESET")]
    public void IgnoredKeys_AreSkipped_CaseInsensitively(string key)
    {
        string json = $$"""{ "{{key}}": "default", "colors": { "primary": "#ff0000" } }""";
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json, "preset");

        Assert.Equal(Ember.Colors with { Primary = UixColor.FromHex("#ff0000") }, t.Colors);
        Assert.Equal(Ember.Name, t.Name);
    }

    [Fact]
    public void IgnoredKey_WithNonStringValue_IsStillSkipped()
    {
        UixTheme t = UixThemeJson.DeserializeOver(Ember, """{ "preset": { "x": 1 }, "radii": { "sm": 1 } }""", "preset");
        Assert.Equal(Ember.Radii with { Sm = 1f }, t.Radii);
    }

    [Fact]
    public void EmptyFontFamilies_FallBackToPreset_NotToDefaultTheme()
    {
        UixTheme custom = Ember with
        {
            Typography = Ember.Typography with { FontFamily = "Custom Sans", DecorativeFontFamily = "Custom Serif" },
        };
        const string json = """
            { "typography": { "font-family": "", "decorative-font-family": "   " }, "motion": { "easing-standard": "" } }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(custom, json);

        Assert.Equal("Custom Sans", t.Typography.FontFamily);
        Assert.Equal("Custom Serif", t.Typography.DecorativeFontFamily);
        Assert.Equal(custom.Motion.EasingStandard, t.Motion.EasingStandard);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("null")]
    [InlineData(" null ")]
    public void EmptyOrNullDocument_ReturnsBaseInstance(string? json)
    {
        Assert.Same(Ember, UixThemeJson.DeserializeOver(Ember, json));
    }

    [Fact]
    public void EmptyObject_YieldsEqualTokens()
    {
        Assert.Equal(S(Ember), S(UixThemeJson.DeserializeOver(Ember, "{}")));
    }

    [Fact]
    public void CommentsAndTrailingCommas_AreAccepted()
    {
        const string json = """
            {
              // config comment
              "colors": { "primary": "#ff0000", },
            }
            """;
        UixTheme t = UixThemeJson.DeserializeOver(Ember, json);
        Assert.Equal(UixColor.FromHex("#ff0000"), t.Colors.Primary);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[{}]")]
    [InlineData("42")]
    [InlineData("\"ember-ash\"")]
    [InlineData("true")]
    public void NonObjectDocument_ThrowsJsonException(string json)
    {
        Assert.ThrowsAny<JsonException>(() => UixThemeJson.DeserializeOver(Ember, json));
    }

    [Theory]
    [InlineData("""{ "colors": { "primary": "nope" } }""")]
    [InlineData("""{ "colors": { "primary": "#12" } }""")]
    [InlineData("""{ "colors": { "primary": 5 } }""")]
    [InlineData("""{ "colors": { "primary": [] } }""")]
    public void InvalidColour_ThrowsJsonException(string json)
    {
        Assert.ThrowsAny<JsonException>(() => UixThemeJson.DeserializeOver(Ember, json));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{ \"colors\": ")]
    [InlineData("not json")]
    public void MalformedJson_ThrowsJsonException(string json)
    {
        Assert.ThrowsAny<JsonException>(() => UixThemeJson.DeserializeOver(Ember, json));
    }

    [Fact]
    public void NullBase_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixThemeJson.DeserializeOver(null!, "{}"));
    }

    [Fact]
    public void OverDefaultTheme_MatchesDeserialize()
    {
        const string json = """{ "colors": { "primary": "#ff0000" }, "radii": { "lg": 12 } }""";
        Assert.Equal(S(UixThemeJson.Deserialize(json)), S(UixThemeJson.DeserializeOver(UixDefaultTheme.Dark, json)));
    }
}
