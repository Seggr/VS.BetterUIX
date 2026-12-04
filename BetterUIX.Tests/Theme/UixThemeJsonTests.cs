using System.Linq;
using System.Text.Json;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixThemeJsonTests
{
    private static readonly UixTheme D = UixDefaultTheme.Dark;

    private static void AssertSameTokens(UixTheme expected, UixTheme actual)
    {
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.ApplyToGuiStyle, actual.ApplyToGuiStyle);
        Assert.Equal(expected.Colors, actual.Colors);
        Assert.Equal(expected.Spacing, actual.Spacing);
        Assert.Equal(expected.Radii, actual.Radii);
        Assert.Equal(expected.Typography, actual.Typography);
        Assert.Equal(expected.Motion, actual.Motion);
        // Levels is a list (reference equality in the record), so compare element-wise.
        Assert.Equal(expected.Elevation.Levels.ToArray(), actual.Elevation.Levels.ToArray());
    }

    [Fact]
    public void DefaultTheme_RoundTrips()
    {
        string json = UixThemeJson.Serialize(D);
        UixTheme back = UixThemeJson.Deserialize(json);

        AssertSameTokens(D, back);
        Assert.Equal(json, UixThemeJson.Serialize(back));
    }

    [Fact]
    public void Serialize_UsesKebabCaseHexColoursAndEnumStrings()
    {
        string json = UixThemeJson.Serialize(D);
        Assert.Contains("\"surface-raised\": \"#27272a\"", json);
        Assert.Contains("\"surface\": \"#18181bf2\"", json);
        Assert.Contains("\"apply-to-gui-style\": true", json);
        Assert.Contains("\"button-weight\": \"medium\"", json);
        Assert.Contains("\"heading-weight\": \"bold\"", json);
    }

    [Fact]
    public void PartialOverride_KeepsRemainingDefaults()
    {
        const string json = """
            {
              "colors": { "primary": "#ff0000" },
              "radii": { "lg": 12 }
            }
            """;
        UixTheme t = UixThemeJson.Deserialize(json);

        Assert.Equal(UixColor.FromHex("#ff0000"), t.Colors.Primary);
        Assert.Equal(D.Colors with { Primary = UixColor.FromHex("#ff0000") }, t.Colors);
        Assert.Equal(12f, t.Radii.Lg);
        Assert.Equal(D.Radii with { Lg = 12f }, t.Radii);
        Assert.Equal(D.Name, t.Name);
        Assert.Equal(D.Spacing, t.Spacing);
        Assert.Equal(D.Typography, t.Typography);
        Assert.Equal(D.Motion, t.Motion);
        Assert.Equal(D.Elevation.Levels.ToArray(), t.Elevation.Levels.ToArray());
    }

    [Fact]
    public void TwoXlKey_MapsToXxl()
    {
        UixTheme t = UixThemeJson.Deserialize("""{ "typography": { "sizes": { "2xl": 40 } } }""");
        Assert.Equal(40f, t.Typography.Sizes.Xxl);
        Assert.Equal(D.Typography.Sizes.Xl, t.Typography.Sizes.Xl);

        string json = UixThemeJson.Serialize(D);
        Assert.Contains("\"2xl\": 30", json);
        Assert.DoesNotContain("\"xxl\"", json);
    }

    [Fact]
    public void EnumStrings_AreParsed()
    {
        UixTheme t = UixThemeJson.Deserialize("""
            { "typography": { "body-weight": "medium", "heading-weight": "normal", "button-weight": "bold" } }
            """);
        Assert.Equal(UixFontWeight.Medium, t.Typography.BodyWeight);
        Assert.Equal(UixFontWeight.Normal, t.Typography.HeadingWeight);
        Assert.Equal(UixFontWeight.Bold, t.Typography.ButtonWeight);
    }

    [Theory]
    [InlineData("""{ "colors": { "primary": "#zzzzzz" } }""")]
    [InlineData("""{ "colors": { "primary": "#12345" } }""")]
    [InlineData("""{ "colors": { "primary": 123 } }""")]
    [InlineData("""{ "colors": { "primary": null } }""")]
    public void InvalidColour_TryDeserializeReturnsFalse(string json)
    {
        Assert.False(UixThemeJson.TryDeserialize(json, out UixTheme theme, out string? error));
        Assert.Same(D, theme);
        Assert.False(string.IsNullOrEmpty(error));
        Assert.Throws<JsonException>(() => UixThemeJson.Deserialize(json));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "typography": { "body-weight": "heavy" } }""")]
    public void MalformedJson_TryDeserializeReturnsFalse(string json)
    {
        Assert.False(UixThemeJson.TryDeserialize(json, out UixTheme theme, out string? error));
        Assert.Same(D, theme);
        Assert.NotNull(error);
    }

    [Fact]
    public void TryDeserialize_ValidReturnsTrue()
    {
        Assert.True(UixThemeJson.TryDeserialize("""{ "name": "x" }""", out UixTheme theme, out string? error));
        Assert.Null(error);
        Assert.Equal("x", theme.Name);
    }

    [Fact]
    public void NullGroups_AreReplacedByDefaults()
    {
        const string json = """
            {
              "name": null,
              "colors": null,
              "spacing": null,
              "radii": null,
              "elevation": null,
              "typography": null,
              "motion": null
            }
            """;
        AssertSameTokens(D, UixThemeJson.Deserialize(json));
    }

    [Fact]
    public void NullNestedValues_AreReplacedByDefaults()
    {
        const string json = """
            {
              "elevation": { "levels": null },
              "typography": { "font-family": " ", "medium-font-family": null, "decorative-font-family": "", "sizes": null },
              "motion": { "easing-standard": "", "easing-emphasized": null }
            }
            """;
        UixTheme t = UixThemeJson.Deserialize(json);
        Assert.Equal(D.Elevation.Levels.ToArray(), t.Elevation.Levels.ToArray());
        Assert.Equal(D.Typography, t.Typography);
        Assert.Equal(D.Motion, t.Motion);
    }

    [Fact]
    public void CommentsAndTrailingCommas_AreAccepted()
    {
        const string json = """
            {
              // line comment
              "name": "custom", /* block comment */
              "colors": { "primary": "#123456", },
              "spacing": { "base": 5, },
            }
            """;
        Assert.True(UixThemeJson.TryDeserialize(json, out UixTheme t, out string? error), error);
        Assert.Equal("custom", t.Name);
        Assert.Equal(UixColor.FromHex("#123456"), t.Colors.Primary);
        Assert.Equal(5f, t.Spacing.Base);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyDocument_YieldsDefaultTheme(string json)
    {
        Assert.Same(D, UixThemeJson.Deserialize(json));
    }

    [Fact]
    public void JsonNull_YieldsDefaultTokens()
    {
        AssertSameTokens(D, UixThemeJson.Deserialize("null"));
    }

    [Fact]
    public void ShortHexAndElevationLevels_AreParsed()
    {
        UixTheme t = UixThemeJson.Deserialize("""
            {
              "colors": { "overlay": "#0008" },
              "elevation": { "levels": [ { "blur": 1, "offset-y": 2, "alpha": 0.5 } ] }
            }
            """);
        Assert.Equal(UixColor.FromHex("#00000088"), t.Colors.Overlay);
        UixShadowToken only = Assert.Single(t.Elevation.Levels);
        Assert.Equal(new UixShadowToken(1f, 2f, 0.5f), only);
    }

    [Fact]
    public void ElevationLevels_NullEntriesAreDroppedInOrder()
    {
        UixTheme t = UixThemeJson.Deserialize("""
            {
              "elevation": { "levels": [ null, { "blur": 1, "offset-y": 2, "alpha": 0.5 }, null, { "blur": 4, "offset-y": 6, "alpha": 0.25 }, null ] }
            }
            """);

        Assert.Equal(
            new[] { new UixShadowToken(1f, 2f, 0.5f), new UixShadowToken(4f, 6f, 0.25f) },
            t.Elevation.Levels.ToArray());
        Assert.All(t.Elevation.Levels, level => Assert.NotNull(level));

        // Before normalisation a null entry made Sample throw on every frame; every level must now sample.
        foreach (float level in new[] { -1f, 0f, 0.5f, 1f, 2f, UixElevation.MaxLevel })
        {
            System.Exception? ex = Record.Exception(() => t.Elevation.Sample(level));
            Assert.Null(ex);
        }
        Assert.Equal(new UixShadowToken(2.5f, 4f, 0.375f), t.Elevation.Sample(0.5f));
    }

    [Fact]
    public void ElevationLevels_OnlyNullEntries_YieldsEmptyListAndSampleReturnsEmptyShadow()
    {
        UixTheme t = UixThemeJson.Deserialize("""{ "elevation": { "levels": [ null, null ] } }""");

        Assert.Empty(t.Elevation.Levels);
        Assert.Equal(new UixShadowToken(), t.Elevation.Sample(2f));
    }

    [Fact]
    public void ElevationLevels_Null_YieldsDefaultLevelsInstance()
    {
        UixTheme t = UixThemeJson.Deserialize("""{ "elevation": { "levels": null } }""");

        // NormalizeLevels returns the defaults list itself for a null list.
        Assert.Same(D.Elevation.Levels, t.Elevation.Levels);
    }

    [Fact]
    public void ElevationLevels_WithoutNulls_AreKeptUnchanged()
    {
        UixTheme t = UixThemeJson.Deserialize("""
            {
              "elevation": { "levels": [ { "blur": 1, "offset-y": 2, "alpha": 0.5 }, { "blur": 4, "offset-y": 6, "alpha": 0.25 } ] }
            }
            """);

        Assert.Equal(
            new[] { new UixShadowToken(1f, 2f, 0.5f), new UixShadowToken(4f, 6f, 0.25f) },
            t.Elevation.Levels.ToArray());
    }

    [Fact]
    public void ElevationLevels_WithoutNulls_KeepSameListInstance()
    {
        // NormalizeLevels returns the incoming list itself (no copy) when nothing was dropped.
        // Deserializing JSON null normalises the default theme, so its levels list must pass through untouched.
        UixTheme t = UixThemeJson.Deserialize("null");

        Assert.Same(D.Elevation.Levels, t.Elevation.Levels);
    }

    [Fact]
    public void Serialize_NullThrows()
    {
        Assert.Throws<System.ArgumentNullException>(() => UixThemeJson.Serialize(null!));
    }
}
