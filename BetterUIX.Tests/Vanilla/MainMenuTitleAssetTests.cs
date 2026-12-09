using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The home screen title image (<c>MainMenuLogo.RelativePath</c> in the mod, internal and not referenced by the tests):
/// <c>BetterUIX/assets/betteruix/textures/gui/mainmenu/title.png</c> ships on the same 2322 x 1187 canvas as the earlier
/// <c>logo.png</c>, so the home layout (which takes the image aspect, falling back to <c>MainMenuLogo.FallbackAspect</c>) is
/// unchanged. The playground shows a byte-identical copy (<c>playground/assets/mainmenu-title.png</c>, <c>MM_LOGO_SRC</c>).
/// </summary>
public class MainMenuTitleAssetTests
{
    private const string TitleRelativePath = "assets/betteruix/textures/gui/mainmenu/title.png";
    private const string PlaygroundCopy = "playground/assets/mainmenu-title.png";
    private const int CanvasWidth = 2322;
    private const int CanvasHeight = 1187;

    private static string RepoPath(string relative) =>
        Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), relative.Replace('/', Path.DirectorySeparatorChar));

    private static string ModAssetPath => RepoPath("BetterUIX/" + TitleRelativePath);

    private static (int Width, int Height) PngSize(byte[] bytes)
    {
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        Assert.True(bytes.Length >= 24, "PNG shorter than its IHDR header.");
        Assert.True(bytes.Take(8).SequenceEqual(signature), "Not a PNG (bad signature).");
        Assert.Equal("IHDR", System.Text.Encoding.ASCII.GetString(bytes, 12, 4));
        int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        return (width, height);
    }

    [Fact]
    public void ModLogoSource_LoadsTitlePng()
    {
        string source = File.ReadAllText(RepoPath("BetterUIX/Vanilla/MainMenu/MainMenuLogo.cs"));
        Match path = Regex.Match(source, @"const\s+string\s+RelativePath\s*=\s*""(?<p>[^""]*)""");
        Assert.True(path.Success, "MainMenuLogo.RelativePath const not found.");
        Assert.Equal(TitleRelativePath, path.Groups["p"].Value);
        Assert.Matches(@"const\s+float\s+FallbackAspect\s*=\s*2322f\s*/\s*1187f\s*;", source);
    }

    [Fact]
    public void TitleAsset_Exists()
    {
        Assert.True(File.Exists(ModAssetPath), $"Missing title image at '{ModAssetPath}'.");
    }

    [Fact]
    public void TitleAsset_HeaderIs2322x1187_MatchingFallbackAspect()
    {
        (int width, int height) = PngSize(File.ReadAllBytes(ModAssetPath));
        Assert.Equal(CanvasWidth, width);
        Assert.Equal(CanvasHeight, height);
        Assert.Equal(2322f / 1187f, (float)width / height);
    }

    [Fact]
    public void PlaygroundCopy_IsByteIdentical()
    {
        string copy = RepoPath(PlaygroundCopy);
        Assert.True(File.Exists(copy), $"Missing playground copy at '{copy}'.");
        Assert.True(File.ReadAllBytes(ModAssetPath).SequenceEqual(File.ReadAllBytes(copy)),
            $"{PlaygroundCopy} differs from BetterUIX/{TitleRelativePath}.");
    }

    [Fact]
    public void PlaygroundView_ReferencesTitleCopy()
    {
        string js = File.ReadAllText(RepoPath("playground/js/views/interfaces.js"));
        Assert.Matches(@"const\s+MM_LOGO_SRC\s*=\s*'assets/mainmenu-title\.png'\s*;", js);
        Assert.Matches(@"const\s+MM_LOGO_ASPECT\s*=\s*2322\s*/\s*1187\s*;", js);
    }
}
