using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Title bar text fitting, checked in the mod's source (the test project does not load the mod assembly): the themed title and the
/// status line ellipsize with the width the bake uses (<c>UixTextTexture.Measure(...).Width</c>, texture width incl. slack) rather than
/// the glyph advance, and <c>TitleBarStatusText.Render</c> never draws a texture wider than its slot (into the Movable label;
/// <c>StatusX</c> only clamps the left edge).
/// </summary>
public class TitleBarStatusTextSourceTests
{
    private static string Source(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    /// <summary>The source with <c>//</c> line comments removed (doc comments mention the old measure).</summary>
    private static string Code(params string[] parts) => Regex.Replace(Source(parts), @"//[^\n]*", "");

    /// <summary>The body of method <paramref name="name"/> (from its signature to the closing brace at the method's indent).</summary>
    private static string MethodBody(string source, string name)
    {
        Match m = Regex.Match(source, @"(?ms)^(?<indent>[ ]+)public\s+void\s+" + name + @"\([^)]*\)\s*\n\k<indent>\{(?<body>.*?)^\k<indent>\}");
        Assert.True(m.Success, $"method {name} not found.");
        return m.Groups["body"].Value;
    }

    [Theory]
    [InlineData("TitleBarStatusText.cs", 1)]
    [InlineData("UixThemedDialogTitleBar.cs", 1)]
    public void Ellipsize_MeasuresWithTheTextureWidth(string file, int expectedCalls)
    {
        string code = Code("BetterUIX", "Vanilla", file);
        MatchCollection calls = Regex.Matches(code, @"UixTitleBarMovableLayout\.Ellipsize\((?<args>[^;]*)\)\s*[;,)]");
        Assert.Equal(expectedCalls, calls.Count);
        Assert.All(calls, c =>
        {
            string args = c.Groups["args"].Value;
            Assert.Matches(@"=>\s*UixTextTexture\.Measure\(\s*\w+\s*,\s*\w+\s*\)\.Width", args);
            Assert.DoesNotContain("GetTextExtents", args);
            Assert.DoesNotContain("XAdvance", args);
        });
    }

    [Fact]
    public void StatusRender_SkipsATextureWiderThanTheSlot_BeforeDrawing()
    {
        string body = MethodBody(Code("BetterUIX", "Vanilla", "TitleBarStatusText.cs"), "Render");
        Match guard = Regex.Match(body, @"if\s*\((?<cond>[^\n]*texture\.Width\s*>\s*slot\.Width[^\n]*)\)\s*\n\s*\{\s*\n\s*return\s*;");
        Assert.True(guard.Success, "Render has no 'if (... texture.Width > slot.Width ...) { return; }' guard.");
        Assert.Contains("texture.IsEmpty", guard.Groups["cond"].Value);
        Assert.Contains("||", guard.Groups["cond"].Value);

        int draw = body.IndexOf("texture.Render(", System.StringComparison.Ordinal);
        Assert.True(draw > 0, "Render does not draw the texture.");
        Assert.True(guard.Index < draw, "The width guard must come before the texture is drawn.");
        // The guard runs after the (lazy) regeneration, so it sees the current texture width.
        int generate = body.IndexOf("texture.Generate(", System.StringComparison.Ordinal);
        Assert.True(generate >= 0 && generate < guard.Index, "The width guard must follow the texture regeneration.");
    }
}
