using System;
using System.IO;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Built-in ornate palettes and their sync with <c>playground/ornate-palettes.json</c>
/// (which must equal <see cref="UixOrnatePaletteJson.Serialize()"/>).
/// </summary>
public class UixOrnatePaletteTests
{
    private const string PaletteFileRelativePath = "playground/ornate-palettes.json";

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

    private static string ReadPaletteFile()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "ornate-palettes.json");
        Assert.True(File.Exists(path), $"Missing {PaletteFileRelativePath} at '{path}'.");
        return Normalize(File.ReadAllText(path));
    }

    [Fact]
    public void PlaygroundPaletteFile_MatchesSerializedBuiltIns()
    {
        string expected = Normalize(UixOrnatePaletteJson.Serialize());
        string actual = ReadPaletteFile();

        Assert.True(
            expected == actual,
            $"{PaletteFileRelativePath} is out of date with UixOrnatePalette.All; " +
            "regenerate it from UixOrnatePaletteJson.Serialize().\n" +
            $"--- expected ---\n{expected}\n--- actual ---\n{actual}");
    }

    [Fact]
    public void PlaygroundPaletteFile_RoundTripsThroughSerializer()
    {
        string fileText = ReadPaletteFile();
        string roundTripped = Normalize(UixOrnatePaletteJson.Serialize(UixOrnatePaletteJson.Deserialize(fileText)));
        Assert.Equal(fileText, roundTripped);
    }

    [Fact]
    public void Deserialize_SerializedBuiltIns_EqualsAll()
    {
        var parsed = UixOrnatePaletteJson.Deserialize(UixOrnatePaletteJson.Serialize());
        Assert.Equal(UixOrnatePalette.All, parsed);
    }

    [Fact]
    public void Serialize_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixOrnatePaletteJson.Serialize(null!));
    }

    [Fact]
    public void All_FivePalettesInDisplayOrder()
    {
        Assert.Equal(
            new[] { "adventure", "quests", "inventory", "map", "spells" },
            UixOrnatePalette.All.Select(p => p.Name));
    }

    [Fact]
    public void All_NamesUniqueAndLowercase()
    {
        var names = UixOrnatePalette.All.Select(p => p.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(names, n =>
        {
            Assert.False(string.IsNullOrWhiteSpace(n));
            Assert.Equal(n.ToLowerInvariant(), n);
        });
    }

    [Fact]
    public void Find_ReturnsEachBuiltInCaseInsensitively()
    {
        foreach (UixOrnatePalette p in UixOrnatePalette.All)
        {
            Assert.Same(p, UixOrnatePalette.Find(p.Name));
            Assert.Same(p, UixOrnatePalette.Find(p.Name.ToUpperInvariant()));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-such-palette")]
    public void Find_UnknownOrNullReturnsNull(string? name)
    {
        Assert.Null(UixOrnatePalette.Find(name));
    }
}
