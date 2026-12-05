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
    public void TryGet_IsCaseInsensitiveAndTrimmed(string id, string expectedId)
    {
        Assert.True(UixThemePresets.TryGet(id, out UixThemePreset preset));
        Assert.Equal(expectedId, preset.Id);
    }

    [Theory]
    [InlineData("default", UixThemePresets.DefaultId)]
    [InlineData(" EMBER-ash ", UixThemePresets.EmberAshId)]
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
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("ember")]
    [InlineData("ember_ash")]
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
    }

    [Fact]
    public void All_And_Ids_AreInDisplayOrder()
    {
        Assert.Equal(new[] { UixThemePresets.Default, UixThemePresets.EmberAsh }, UixThemePresets.All);
        Assert.Equal(new[] { "default", "ember-ash" }, UixThemePresets.Ids.ToArray());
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
    public void EveryPreset_JsonRoundTripsToItsTheme()
    {
        foreach (UixThemePreset preset in UixThemePresets.All)
        {
            string fromJson = UixThemeJson.Serialize(UixThemeJson.Deserialize(preset.Json));
            string fromTheme = UixThemeJson.Serialize(preset.Theme);
            Assert.Equal(fromTheme, fromJson);
        }
    }
}
