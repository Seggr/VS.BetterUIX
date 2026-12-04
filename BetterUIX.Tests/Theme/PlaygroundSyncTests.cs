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
}
