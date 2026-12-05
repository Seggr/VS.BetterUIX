using System;
using System.IO;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Keeps <c>playground/theme.default.json</c> in sync with <see cref="UixDefaultTheme.Dark"/>
/// as serialised by <see cref="UixThemeJson"/> (TODO-0014).
/// </summary>
public class PlaygroundSyncTests
{
    private const string PlaygroundThemeRelativePath = "playground/theme.default.json";

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException(
            $"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n");

    private static string ReadPlaygroundTheme()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "theme.default.json");
        Assert.True(File.Exists(path), $"Missing {PlaygroundThemeRelativePath} at '{path}'.");
        return Normalize(File.ReadAllText(path));
    }

    [Fact]
    public void PlaygroundDefaultTheme_MatchesSerializedDarkTheme()
    {
        string expected = Normalize(UixThemeJson.Serialize(UixDefaultTheme.Dark));
        string actual = ReadPlaygroundTheme();

        Assert.True(
            expected == actual,
            $"{PlaygroundThemeRelativePath} is out of date with UixDefaultTheme.Dark; " +
            $"regenerate playground/theme.default.json from UixThemeJson.Serialize(UixDefaultTheme.Dark).\n" +
            $"--- expected ---\n{expected}\n--- actual ---\n{actual}");
    }

    [Fact]
    public void PlaygroundDefaultTheme_RoundTripsThroughSerializer()
    {
        // Compare serialised text rather than records: UixTheme record equality compares
        // Elevation.Levels (a list) by reference.
        string fileText = ReadPlaygroundTheme();
        string roundTripped = Normalize(UixThemeJson.Serialize(UixThemeJson.Deserialize(fileText)));

        Assert.Equal(fileText, roundTripped);
    }

    private static string ReadPlaygroundFile(params string[] relative)
    {
        string path = Path.Combine(FindRepoRoot(), Path.Combine(relative));
        Assert.True(File.Exists(path), $"Missing playground file at '{path}'.");
        return Normalize(File.ReadAllText(path));
    }

    [Fact]
    public void EmberAshPreset_EmbeddedJson_EqualsPlaygroundFile()
    {
        string file = ReadPlaygroundFile("playground", "themes", "ember-ash.json");
        Assert.Equal(file, Normalize(UixThemePresets.EmberAsh.Json));
    }

    [Fact]
    public void EmberAshPreset_SerializedTheme_EqualsPlaygroundFile()
    {
        // The parsed preset must re-serialise to the exact playground bytes, i.e. the file uses the
        // serializer's canonical format and every token survives the round trip.
        string file = ReadPlaygroundFile("playground", "themes", "ember-ash.json");
        Assert.Equal(file, Normalize(UixThemeJson.Serialize(UixThemePresets.EmberAsh.Theme)));
    }

    [Fact]
    public void AshBloodPreset_EmbeddedJson_EqualsPlaygroundFile()
    {
        string file = ReadPlaygroundFile("playground", "themes", "ash-blood.json");
        Assert.Equal(file, Normalize(UixThemePresets.AshBlood.Json));
    }

    [Fact]
    public void AshBloodPreset_SerializedTheme_EqualsPlaygroundFile()
    {
        string file = ReadPlaygroundFile("playground", "themes", "ash-blood.json");
        Assert.Equal(file, Normalize(UixThemeJson.Serialize(UixThemePresets.AshBlood.Theme)));
    }

    [Fact]
    public void PlaygroundPresetsJs_ListsAshBlood()
    {
        string js = ReadPlaygroundFile("playground", "js", "presets.js");
        Assert.Contains("{ id: 'ash-blood', label: 'Ash & Blood', file: 'themes/ash-blood.json' }", js);
    }

    [Fact]
    public void DefaultPreset_JsonAndSerializedTheme_EqualPlaygroundDefaultFile()
    {
        string file = ReadPlaygroundTheme();
        Assert.Equal(file, Normalize(UixThemePresets.Default.Json));
        Assert.Equal(file, Normalize(UixThemeJson.Serialize(UixThemePresets.Default.Theme)));
    }
}
