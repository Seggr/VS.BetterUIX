using System;
using System.Linq;
using BetterUIX.Api;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>Lang-key-first text resolution (<see cref="UixApiText.Resolve"/>); the lang function is injected, no game needed.</summary>
public class UixApiTextTests
{
    /// <summary>Mimics Lang.Get: known keys format with the args, unknown keys return the key itself.</summary>
    private static string FakeLang(string key, object[] args) => key switch
    {
        "mymod:hello" => string.Format("Hello {0}", args),
        "mymod:plain" => "Plain",
        _ => key,
    };

    [Fact]
    public void NoKey_ReturnsRaw_NullAsEmpty()
    {
        Assert.Equal("raw", UixApiText.Resolve("raw", null, null, FakeLang));
        Assert.Equal("raw", UixApiText.Resolve("raw", "   ", null, FakeLang));
        Assert.Equal(string.Empty, UixApiText.Resolve(null, null, null, FakeLang));
    }

    [Fact]
    public void NoKey_LangNotCalled()
    {
        int calls = 0;
        UixApiText.Resolve("raw", "", null, (k, a) => { calls++; return k; });
        Assert.Equal(0, calls);
    }

    [Fact]
    public void KeyWithTranslation_WinsOverRaw()
    {
        Assert.Equal("Hello Steve", UixApiText.Resolve("raw", "mymod:hello", new object[] { "Steve" }, FakeLang));
        Assert.Equal("Plain", UixApiText.Resolve(null, "mymod:plain", null, FakeLang));
    }

    [Fact]
    public void Key_IsTrimmedBeforeLookup()
    {
        string? seen = null;
        UixApiText.Resolve(null, "  mymod:plain ", null, (k, a) => { seen = k; return "x"; });
        Assert.Equal("mymod:plain", seen);
    }

    [Fact]
    public void KeyWithoutTranslation_FallsBackToRaw_ThenKey()
    {
        Assert.Equal("Raw text", UixApiText.Resolve("Raw text", "mymod:missing", null, FakeLang));
        Assert.Equal("mymod:missing", UixApiText.Resolve(null, "mymod:missing", null, FakeLang));
        Assert.Equal("mymod:missing", UixApiText.Resolve("", " mymod:missing ", null, FakeLang));
    }

    [Fact]
    public void LangReturnsEmptyOrNull_FallsBack()
    {
        Assert.Equal("raw", UixApiText.Resolve("raw", "k", null, (k, a) => ""));
        Assert.Equal("raw", UixApiText.Resolve("raw", "k", null, (k, a) => null!));
    }

    [Fact]
    public void FormatException_FallsBackToRawOrKey()
    {
        // "Hello {0}" with no args throws FormatException in string.Format.
        Assert.Equal("raw", UixApiText.Resolve("raw", "mymod:hello", null, FakeLang));
        Assert.Equal("mymod:hello", UixApiText.Resolve(null, "mymod:hello", null, FakeLang));
    }

    [Fact]
    public void OtherExceptions_Propagate()
    {
        Assert.Throws<InvalidOperationException>(() =>
            UixApiText.Resolve("raw", "k", null, (k, a) => throw new InvalidOperationException()));
    }

    [Fact]
    public void NullArgs_PassedAsEmptyArray()
    {
        object[]? seen = null;
        UixApiText.Resolve(null, "k", null, (k, a) => { seen = a; return "x"; });
        Assert.NotNull(seen);
        Assert.Empty(seen!);
    }

    [Fact]
    public void Args_CappedAt16()
    {
        object[] many = Enumerable.Range(0, 20).Cast<object>().ToArray();
        object[]? seen = null;
        UixApiText.Resolve(null, "k", many, (k, a) => { seen = a; return "x"; });
        Assert.Equal(UixApiValidation.MaxLangArgs, seen!.Length);
        Assert.Equal(Enumerable.Range(0, 16).Cast<object>(), seen);
        Assert.Equal(20, many.Length); // caller's array untouched
    }

    [Fact]
    public void Args_AtCap_PassedAsIs()
    {
        object[] sixteen = Enumerable.Range(0, 16).Cast<object>().ToArray();
        object[]? seen = null;
        UixApiText.Resolve(null, "k", sixteen, (k, a) => { seen = a; return "x"; });
        Assert.Same(sixteen, seen);
    }

    [Fact]
    public void NullLang_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixApiText.Resolve("raw", null, null, null!));
    }
}
