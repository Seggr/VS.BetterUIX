using System.IO;
using System.Text.Json;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// Plain text to VTML (<see cref="UixVtml"/>): only <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c> are escaped, existing entities are
/// escaped again (input is plain text, not markup), newlines are kept; <see cref="UixVtml.EscapeLines"/> escapes per line and joins
/// with <c>\n</c>. Plus the compat report title in en.json, which goes to chat unescaped, carries no markup characters.
/// </summary>
public class UixVtmlTests
{
    // ---------- Escape ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Escape_NullOrEmpty_ReturnsEmpty(string? text)
        => Assert.Equal("", UixVtml.Escape(text));

    [Fact]
    public void Escape_NoSpecialChars_ReturnsSameInstance()
    {
        string text = "betteruix: applied / yielded \"x\" 'y' 100%";
        Assert.Same(text, UixVtml.Escape(text));
    }

    [Fact]
    public void Escape_AllThreeChars_Escaped()
        => Assert.Equal("a&lt;b&gt;&amp;c", UixVtml.Escape("a<b>&c"));

    [Fact]
    public void Escape_ExistingEntity_DoubleEscaped()
    {
        Assert.Equal("&amp;lt;", UixVtml.Escape("&lt;"));
        Assert.Equal("&amp;amp;", UixVtml.Escape("&amp;"));
    }

    [Fact]
    public void Escape_KeepsNewlines()
        => Assert.Equal("a&lt;1\nb&gt;2\r\nc", UixVtml.Escape("a<1\nb>2\r\nc"));

    [Fact]
    public void Escape_GenericTypeName_Escaped()
        => Assert.Equal("List&lt;Foo&gt;.Bar", UixVtml.Escape("List<Foo>.Bar"));

    // ---------- EscapeLines ----------

    [Fact]
    public void EscapeLines_Empty_ReturnsEmpty()
        => Assert.Equal("", UixVtml.EscapeLines(new string?[0]));

    [Fact]
    public void EscapeLines_Single_NoSeparator()
        => Assert.Equal("a&amp;b", UixVtml.EscapeLines(new[] { "a&b" }));

    [Fact]
    public void EscapeLines_EscapesEachLine_JoinsWithNewline()
        => Assert.Equal("x&lt;1&gt;\nplain\n&amp;", UixVtml.EscapeLines(new[] { "x<1>", "plain", "&" }));

    [Fact]
    public void EscapeLines_NullEntries_BecomeEmptyLines()
        => Assert.Equal("a\n\nb\n", UixVtml.EscapeLines(new[] { "a", null, "b", null }));

    [Fact]
    public void EscapeLines_AllNull_GivesSeparatorsOnly()
        => Assert.Equal("\n", UixVtml.EscapeLines(new string?[] { null, null }));

    // ---------- en.json ----------

    [Fact]
    public void EnJson_CompatTitle_HasNoMarkupChars()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "en.json");
        Assert.True(File.Exists(path), $"Missing en.json at '{path}'.");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        Assert.True(doc.RootElement.TryGetProperty("command-uixcompat-title", out JsonElement value),
            "en.json has no command-uixcompat-title.");
        string title = value.GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(title));
        Assert.DoesNotContain('<', title);
        Assert.DoesNotContain('>', title);
    }
}
