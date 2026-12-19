using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// VTML to plain text (<see cref="UixVtml.ToPlainText"/>, the reverse of <see cref="UixVtml.Escape"/>, used by chat copy and the main-menu
/// confirm): <c>&lt;br&gt;</c> variants become line breaks, other tags are dropped (inner text kept), entities are decoded in one pass,
/// an unclosed <c>&lt;</c> stays as text with the rest, <c>&lt;hk&gt;</c> maps through the optional resolver. Plus
/// <see cref="UixMainMenuConfirm.PlainText"/> delegating to it without a resolver.
/// </summary>
public class UixVtmlPlainTextTests
{
    // ---------- Null / empty / plain ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NullOrEmpty_ReturnsEmpty(string? vtml)
    {
        Assert.Equal("", UixVtml.ToPlainText(vtml));
        Assert.Equal("", UixVtml.ToPlainText(vtml, _ => "X"));
    }

    [Theory]
    [InlineData("hello world")]
    [InlineData("  spaced  out  ")]
    [InlineData("line one\nline two\r\nline three")]
    [InlineData("100% \"quoted\" 'single'")]
    public void PlainText_KeptVerbatim_WhitespaceAndLineBreaksKept(string text)
        => Assert.Equal(text, UixVtml.ToPlainText(text));

    // ---------- <br> ----------

    [Theory]
    [InlineData("a<br>b")]
    [InlineData("a<BR>b")]
    [InlineData("a<Br>b")]
    [InlineData("a<br/>b")]
    [InlineData("a<br />b")]
    [InlineData("a<BR />b")]
    [InlineData("a< br >b")]
    [InlineData("a<br/ >b")]
    public void Br_AnyCaseWithOrWithoutSlash_BecomesLineBreak(string vtml)
        => Assert.Equal("a\nb", UixVtml.ToPlainText(vtml));

    [Fact]
    public void Br_Repeated_EachALineBreak()
        => Assert.Equal("a\n\nb\n", UixVtml.ToPlainText("a<br><br/>b<br>"));

    [Theory]
    [InlineData("a<brx>b", "ab")]
    [InlineData("a<b>b", "ab")]
    [InlineData("a</br>b", "ab")]
    public void NotBr_Dropped(string vtml, string expected)
        => Assert.Equal(expected, UixVtml.ToPlainText(vtml));

    // ---------- Other tags ----------

    [Theory]
    [InlineData("<font color=\"#ff0000\">red</font>", "red")]
    [InlineData("<strong>bold</strong> text", "bold text")]
    [InlineData("<a href=\"https://example.org\">link</a>", "link")]
    [InlineData("<i>a</i><b>b</b>", "ab")]
    [InlineData("<itemstack code=\"game:stick\"/>x", "x")]
    [InlineData("<>empty", "empty")]
    public void OtherTags_Dropped_InnerTextKept(string vtml, string expected)
        => Assert.Equal(expected, UixVtml.ToPlainText(vtml));

    // ---------- Entities ----------

    [Theory]
    [InlineData("&lt;", "<")]
    [InlineData("&gt;", ">")]
    [InlineData("&quot;", "\"")]
    [InlineData("&apos;", "'")]
    [InlineData("&nbsp;", " ")]
    [InlineData("&amp;", "&")]
    [InlineData("a &lt;b&gt; &amp; c", "a <b> & c")]
    public void Entities_Decoded(string vtml, string expected)
        => Assert.Equal(expected, UixVtml.ToPlainText(vtml));

    [Theory]
    [InlineData("&amp;lt;", "&lt;")]
    [InlineData("&amp;amp;", "&amp;")]
    [InlineData("&amp;gt;&amp;quot;", "&gt;&quot;")]
    public void Entities_DecodedInOnePass_NotTwice(string vtml, string expected)
        => Assert.Equal(expected, UixVtml.ToPlainText(vtml));

    [Theory]
    [InlineData("a & b")]
    [InlineData("&copy; 2026")]
    [InlineData("&LT;")]
    [InlineData("&lt")]
    [InlineData("&")]
    public void UnknownOrIncompleteEntity_KeptAsText(string vtml)
        => Assert.Equal(vtml, UixVtml.ToPlainText(vtml));

    [Theory]
    [InlineData("a < b and c")]
    [InlineData("x<y")]
    [InlineData("<")]
    public void Escape_ThenToPlainText_RoundTrips(string text)
        => Assert.Equal(text, UixVtml.ToPlainText(UixVtml.Escape(text)));

    // ---------- Unclosed '<' ----------

    [Theory]
    [InlineData("x<y", "x<y")]
    [InlineData("<", "<")]
    [InlineData("a<br>b<c d", "a\nb<c d")]
    [InlineData("<b>bold</b> 3 <4", "bold 3 <4")]
    public void UnclosedLessThan_KeptWithTheRest(string vtml, string expected)
        => Assert.Equal(expected, UixVtml.ToPlainText(vtml));

    [Fact]
    public void UnclosedLessThan_RestKeptVerbatim_EntitiesAfterItNotDecoded()
        // Everything from the unclosed '<' on is appended as is (documented: "stays as text with everything after it").
        => Assert.Equal("&<x &amp; <br", UixVtml.ToPlainText("&amp;<x &amp; <br"));

    // ---------- <hk> ----------

    [Fact]
    public void Hotkey_WithResolver_ReplacedByResolvedName()
    {
        string result = UixVtml.ToPlainText("Press <hk>inventorydialog</hk> to open",
            code => code == "inventorydialog" ? "E" : null);
        Assert.Equal("Press E to open", result);
    }

    [Fact]
    public void Hotkey_ResolverGetsTrimmedCode()
    {
        var seen = new List<string>();
        string result = UixVtml.ToPlainText("<hk>  chat \t</hk>", code =>
        {
            seen.Add(code);
            return "T";
        });
        Assert.Equal("T", result);
        Assert.Equal(new[] { "chat" }, seen);
    }

    [Fact]
    public void Hotkey_ResolverReturnsNull_TrimmedCodeKept()
        => Assert.Equal("[ chat ]", UixVtml.ToPlainText("[ <hk> chat </hk> ]", _ => null));

    [Fact]
    public void Hotkey_WithoutResolver_InnerTextKeptLikeAnyTag()
        => Assert.Equal("Press  chat  now", UixVtml.ToPlainText("Press <hk> chat </hk> now"));

    [Theory]
    [InlineData("<HK>chat</HK>")]
    [InlineData("<Hk>chat</hK>")]
    [InlineData("<hk>chat</HK>")]
    [InlineData("< hk >chat</hk>")]
    public void Hotkey_CaseInsensitive(string vtml)
        => Assert.Equal("T", UixVtml.ToPlainText(vtml, code => code == "chat" ? "T" : null));

    [Fact]
    public void Hotkey_Unclosed_WithResolver_TagDroppedTextKept_ResolverNotCalled()
    {
        int calls = 0;
        string result = UixVtml.ToPlainText("Press <hk>chat now", _ =>
        {
            calls++;
            return "T";
        });
        Assert.Equal("Press chat now", result);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Hotkey_Several_EachResolved()
    {
        string result = UixVtml.ToPlainText("<hk>a</hk>+<hk>b</hk><br><hk>c</hk>",
            code => code switch { "a" => "Ctrl", "b" => "X", _ => null });
        Assert.Equal("Ctrl+X\nc", result);
    }

    [Fact]
    public void NoHotkeyTag_ResolverNeverCalled()
    {
        int calls = 0;
        string result = UixVtml.ToPlainText("<b>a</b> &amp; <br>", _ =>
        {
            calls++;
            return "T";
        });
        Assert.Equal("a & \n", result);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Hotkey_ResolvedNameNotDecoded()
        => Assert.Equal("&lt;", UixVtml.ToPlainText("<hk>x</hk>", _ => "&lt;"));

    // ---------- UixMainMenuConfirm.PlainText delegates ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Delete <strong>World</strong>?<br/>This cannot be undone &amp; is final.")]
    [InlineData("&amp;lt; x<y")]
    [InlineData("Press <hk>chat</hk>")]
    public void MainMenuConfirmPlainText_EqualsToPlainTextWithoutResolver(string? vtml)
        => Assert.Equal(UixVtml.ToPlainText(vtml), UixMainMenuConfirm.PlainText(vtml));

    [Fact]
    public void MainMenuConfirmPlainText_HotkeyInnerTextKept()
        => Assert.Equal("Press chat", UixMainMenuConfirm.PlainText("Press <hk>chat</hk>"));
}
