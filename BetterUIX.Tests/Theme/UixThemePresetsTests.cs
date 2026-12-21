using System;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixThemePresetsTests
{
    [Theory]
    [InlineData("default", UixThemePresets.DefaultId)]
    [InlineData("DEFAULT", UixThemePresets.DefaultId)]
    [InlineData("  Default  ", UixThemePresets.DefaultId)]
    [InlineData("ember-ash", UixThemePresets.EmberAshId)]
    [InlineData("Ember-Ash", UixThemePresets.EmberAshId)]
    [InlineData("\tEMBER-ASH\n", UixThemePresets.EmberAshId)]
    [InlineData("ash-blood", UixThemePresets.AshBloodId)]
    [InlineData("Ash-Blood", UixThemePresets.AshBloodId)]
    [InlineData(" \tASH-BLOOD\n", UixThemePresets.AshBloodId)]
    public void TryGet_IsCaseInsensitiveAndTrimmed(string id, string expectedId)
    {
        Assert.True(UixThemePresets.TryGet(id, out UixThemePreset preset));
        Assert.Equal(expectedId, preset.Id);
    }

    [Theory]
    [InlineData("default", UixThemePresets.DefaultId)]
    [InlineData(" EMBER-ash ", UixThemePresets.EmberAshId)]
    [InlineData("ash-blood", UixThemePresets.AshBloodId)]
    [InlineData("  ASH-blood ", UixThemePresets.AshBloodId)]
    public void Get_IsCaseInsensitiveAndTrimmed(string id, string expectedId)
    {
        Assert.Equal(expectedId, UixThemePresets.Get(id).Id);
    }

    [Fact]
    public void TryGet_ReturnsTheSingletonInstances()
    {
        Assert.True(UixThemePresets.TryGet("ember-ash", out UixThemePreset ember));
        Assert.Same(UixThemePresets.EmberAsh, ember);
        Assert.True(UixThemePresets.TryGet("default", out UixThemePreset def));
        Assert.Same(UixThemePresets.Default, def);
        Assert.True(UixThemePresets.TryGet("ash-blood", out UixThemePreset ashBlood));
        Assert.Same(UixThemePresets.AshBlood, ashBlood);
        Assert.Same(UixThemePresets.AshBlood, UixThemePresets.Get("ash-blood"));
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("ember")]
    [InlineData("ember_ash")]
    [InlineData("ash_blood")]
    [InlineData("ash-blood-")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void TryGet_Unknown_ReturnsFalseAndDefault(string? id)
    {
        Assert.False(UixThemePresets.TryGet(id, out UixThemePreset preset));
        Assert.Same(UixThemePresets.Default, preset);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("")]
    [InlineData("ember")]
    public void Get_Unknown_ThrowsArgumentException(string id)
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() => UixThemePresets.Get(id));
        Assert.Equal("id", ex.ParamName);
        Assert.Contains("default", ex.Message);
        Assert.Contains("ember-ash", ex.Message);
        Assert.Contains("ash-blood", ex.Message);
    }

    [Fact]
    public void All_And_Ids_AreInDisplayOrder()
    {
        Assert.Equal(new[] { UixThemePresets.Default, UixThemePresets.EmberAsh, UixThemePresets.AshBlood }, UixThemePresets.All);
        Assert.Equal(new[] { "default", "ember-ash", "ash-blood" }, UixThemePresets.Ids.ToArray());
        Assert.Equal(UixThemePresets.All.Select(p => p.Id), UixThemePresets.Ids);
    }

    [Fact]
    public void Ids_AreUniqueCaseInsensitively()
    {
        Assert.Equal(UixThemePresets.Ids.Count(), UixThemePresets.Ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Default_IsTheDarkTheme()
    {
        Assert.Same(UixDefaultTheme.Dark, UixThemePresets.Default.Theme);
        Assert.Equal("Default (dark)", UixThemePresets.Default.Label);
        Assert.Equal("default", UixThemePresets.Default.ToString());
    }

    [Fact]
    public void EmberAsh_ParsesEmbeddedResource()
    {
        UixThemePreset ember = UixThemePresets.EmberAsh;
        Assert.Equal("Ember & Ash", ember.Label);
        Assert.False(string.IsNullOrWhiteSpace(ember.Json));
        Assert.Equal("ember-ash", ember.Theme.Name);
        Assert.Equal(UixColor.FromHex("#d9712a"), ember.Theme.Colors.Primary);
        Assert.Equal(UixColor.FromHex("#c8402f"), ember.Theme.Colors.Danger);
        Assert.Equal(5, ember.Theme.Elevation.Levels.Count);
        Assert.Same(ember.Theme, ember.Theme);
    }

    [Fact]
    public void AshBlood_ParsesEmbeddedResource()
    {
        UixThemePreset ash = UixThemePresets.AshBlood;
        Assert.Equal("ash-blood", UixThemePresets.AshBloodId);
        Assert.Equal("ash-blood", ash.Id);
        Assert.Equal("Ash & Blood", ash.Label);
        Assert.Equal("ash-blood", ash.ToString());
        Assert.False(string.IsNullOrWhiteSpace(ash.Json));
        Assert.Equal("ash-blood", ash.Theme.Name);
        Assert.Equal(5, ash.Theme.Elevation.Levels.Count);
        Assert.Same(ash.Theme, ash.Theme);
    }

    [Fact]
    public void AshBlood_EmbeddedResource_IsPresentInControlsAssembly()
    {
        using System.IO.Stream? stream = typeof(UixThemePresets).Assembly
            .GetManifestResourceStream("BetterUIX.Controls.Theme.Presets.ash-blood.json");
        Assert.NotNull(stream);
    }

    [Theory]
    [InlineData("background", "#151312")]
    [InlineData("surface", "#211C19F2")]
    [InlineData("surface-raised", "#2D2622")]
    [InlineData("primary", "#B07A43")]
    [InlineData("on-primary", "#140F0C")]
    [InlineData("secondary", "#3A312B")]
    [InlineData("on-secondary", "#E8DDCC")]
    [InlineData("danger", "#A94E47")]
    [InlineData("on-danger", "#FFF1EA")]
    [InlineData("success", "#7E8F57")]
    [InlineData("warning", "#C29A4A")]
    [InlineData("border", "#4E433A")]
    [InlineData("text", "#E8DDCC")]
    [InlineData("text-muted", "#AB9C89")]
    [InlineData("focus-ring", "#D0A15A")]
    [InlineData("overlay", "#090706B8")]
    [InlineData("shadow", "#070504")]
    public void AshBlood_Colors_MatchPalette(string token, string hex)
    {
        UixColorTokens c = UixThemePresets.AshBlood.Theme.Colors;
        UixColor actual = token switch
        {
            "background" => c.Background,
            "surface" => c.Surface,
            "surface-raised" => c.SurfaceRaised,
            "primary" => c.Primary,
            "on-primary" => c.OnPrimary,
            "secondary" => c.Secondary,
            "on-secondary" => c.OnSecondary,
            "danger" => c.Danger,
            "on-danger" => c.OnDanger,
            "success" => c.Success,
            "warning" => c.Warning,
            "border" => c.Border,
            "text" => c.Text,
            "text-muted" => c.TextMuted,
            "focus-ring" => c.FocusRing,
            "overlay" => c.Overlay,
            "shadow" => c.Shadow,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, null),
        };
        Assert.Equal(UixColor.FromHex(hex), actual);
        Assert.Equal(hex.ToLowerInvariant(), actual.ToHex());
    }

    [Fact]
    public void AshBlood_TranslucentTokens_KeepTheirAlpha()
    {
        UixColorTokens c = UixThemePresets.AshBlood.Theme.Colors;
        Assert.Equal(0xF2 / 255f, c.Surface.A, 5);
        Assert.Equal(0xB8 / 255f, c.Overlay.A, 5);
        Assert.Equal(1f, c.Background.A);
        Assert.Equal(1f, c.SurfaceRaised.A);
        Assert.Equal(1f, c.Shadow.A);
    }

    [Fact]
    public void EveryPreset_JsonRoundTripsToItsTheme()
    {
        foreach (UixThemePreset preset in UixThemePresets.All)
        {
            string fromJson = UixThemeJson.Serialize(UixThemeJson.Deserialize(preset.Json));
            string fromTheme = UixThemeJson.Serialize(preset.Theme);
            Assert.Equal(fromTheme, fromJson);
        }
    }

    // ---------- IndexOf / TryFind / Labels / ListLines ----------

    [Theory]
    [InlineData("default", 0)]
    [InlineData(" ASH-BLOOD ", 2)]
    [InlineData("ember-ash", 1)]
    [InlineData(null, -1)]
    [InlineData("", -1)]
    [InlineData("neon", -1)]
    public void IndexOf_ReturnsDisplayIndexOrMinusOne(string? id, int expected)
    {
        Assert.Equal(expected, UixThemePresets.IndexOf(id));
    }

    [Theory]
    [InlineData("Ash & Blood", UixThemePresets.AshBloodId)]
    [InlineData("ash & blood ", UixThemePresets.AshBloodId)]
    [InlineData("ember-ash", UixThemePresets.EmberAshId)]
    [InlineData("Default (dark)", UixThemePresets.DefaultId)]
    public void TryFind_MatchesIdOrLabel(string idOrLabel, string expectedId)
    {
        Assert.True(UixThemePresets.TryFind(idOrLabel, out UixThemePreset preset));
        Assert.Same(UixThemePresets.Get(expectedId), preset);
    }

    [Fact]
    public void TryFind_Unknown_ReturnsFalseAndDefault()
    {
        Assert.False(UixThemePresets.TryFind("nope", out UixThemePreset preset));
        Assert.Same(UixThemePresets.Default, preset);
    }

    [Fact]
    public void Labels_AreInDisplayOrder()
    {
        Assert.Equal(new[] { "Default (dark)", "Ember & Ash", "Ash & Blood" }, UixThemePresets.Labels);
    }

    [Fact]
    public void ListLines_MarksActivePreset()
    {
        Assert.Equal(
            new[] { "default - Default (dark)", "ember-ash - Ember & Ash", "ash-blood - Ash & Blood (active)" },
            UixThemePresets.ListLines("ash-blood"));
    }

    [Fact]
    public void ListLines_GivenLabelsAndActiveText()
    {
        Assert.Equal(
            new[] { "aktiv: default - DEFAULT (DARK)", "ember-ash - EMBER & ASH", "ash-blood - ASH & BLOOD" },
            UixThemePresets.ListLines("default", p => p.Label.ToUpperInvariant(), "aktiv: {0}"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("neon")]
    public void ListLines_NullOrUnknownActive_MarksNothing(string? activeId)
    {
        Assert.Equal(
            new[] { "default - Default (dark)", "ember-ash - Ember & Ash", "ash-blood - Ash & Blood" },
            UixThemePresets.ListLines(activeId));
    }
}
