using System;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixLogLineTests
{
    private sealed class ThrowingToString
    {
        public override string ToString() => throw new InvalidOperationException("boom");
    }

    [Fact]
    public void Prefix_IsTheModinfoName()
    {
        Assert.Equal("[BetterUIX] ", UixLogLine.Prefix);
    }

    [Fact]
    public void Render_NoArgs_AddsOnePrefix()
    {
        Assert.Equal("[BetterUIX] x", UixLogLine.Render("x"));
    }

    [Fact]
    public void Render_NoArgs_KeepsStrayBracesLiterally()
    {
        Assert.Equal("[BetterUIX] a {b} }", UixLogLine.Render("a {b} }"));
    }

    [Fact]
    public void Render_WithArgs_Formats()
    {
        Assert.Equal("[BetterUIX] a 1", UixLogLine.Render("a {0}", 1));
    }

    [Fact]
    public void Render_MalformedFormat_DoesNotThrowAndListsArgs()
    {
        string line = UixLogLine.Render("a {", 1);
        Assert.Equal("[BetterUIX] a { (args: 1)", line);
    }

    [Fact]
    public void Render_ArgWhoseToStringThrows_DoesNotThrow()
    {
        string line = UixLogLine.Render("a {0}", new ThrowingToString());
        Assert.StartsWith("[BetterUIX] a {0} (args: ", line, StringComparison.Ordinal);
        Assert.Contains("ThrowingToString.ToString() threw InvalidOperationException", line, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_AlreadyPrefixed_IsNotPrefixedTwice()
    {
        Assert.Equal("[BetterUIX] x", UixLogLine.Render("[BetterUIX] x"));
        Assert.Equal("[BetterUIX] a 1", UixLogLine.Render("[BetterUIX] a {0}", 1));
    }

    [Fact]
    public void Render_NullFormat_IsPrefixOnly()
    {
        Assert.Equal("[BetterUIX] ", UixLogLine.Render(null));
    }

    [Fact]
    public void Render_NullArgsArray_BehavesLikeNoArgs()
    {
        Assert.Equal("[BetterUIX] a {0} }", UixLogLine.Render("a {0} }", (object?[]?)null));
        Assert.Equal(UixLogLine.Render("a {b}"), UixLogLine.Render("a {b}", (object?[]?)null));
    }
}
