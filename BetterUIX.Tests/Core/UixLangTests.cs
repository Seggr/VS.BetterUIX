using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// The pure lookup overload of <see cref="UixLang.Template(string, string, Func{string, bool}, Func{string, string?})"/>: the
/// unformatted template when the key exists (placeholders intact), the fallback otherwise, when the key is null/empty, or when the
/// lookup throws or returns null; null delegates are rejected.
/// </summary>
public class UixLangTests
{
    private const string Key = "betteruix:settings-noresults";
    private const string Fallback = "No settings match \"{0}\".";

    private static Func<string, bool> Has(params string[] keys)
    {
        var set = new HashSet<string>(keys, StringComparer.Ordinal);
        return set.Contains;
    }

    [Fact]
    public void KeyPresent_ReturnsUnformattedTemplate_WithPlaceholderIntact()
    {
        const string template = "Keine Einstellung passt zu \"{0}\".";
        string result = UixLang.Template(Key, Fallback, Has(Key), k => k == Key ? template : null);

        Assert.Equal(template, result);
        Assert.Contains("{0}", result);
    }

    [Fact]
    public void KeyPresent_LookupReceivesTheKey()
    {
        string? askedHas = null;
        string? askedGet = null;
        UixLang.Template(Key, Fallback, k => { askedHas = k; return true; }, k => { askedGet = k; return "x"; });

        Assert.Equal(Key, askedHas);
        Assert.Equal(Key, askedGet);
    }

    [Fact]
    public void KeyMissing_ReturnsFallback_WithoutCallingGetUnformatted()
    {
        bool getCalled = false;
        string result = UixLang.Template(Key, Fallback, Has("betteruix:other"), _ => { getCalled = true; return "wrong"; });

        Assert.Equal(Fallback, result);
        Assert.False(getCalled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NullOrEmptyKey_ReturnsFallback_WithoutLookup(string? key)
    {
        bool lookedUp = false;
        string result = UixLang.Template(key!, Fallback, _ => { lookedUp = true; return true; }, _ => { lookedUp = true; return "wrong"; });

        Assert.Equal(Fallback, result);
        Assert.False(lookedUp);
    }

    [Fact]
    public void HasTranslationThrows_ReturnsFallback()
        => Assert.Equal(Fallback, UixLang.Template(Key, Fallback, _ => throw new InvalidOperationException("no lang"), _ => "wrong"));

    [Fact]
    public void GetUnformattedThrows_ReturnsFallback()
        => Assert.Equal(Fallback, UixLang.Template(Key, Fallback, _ => true, _ => throw new FormatException("bad template")));

    [Fact]
    public void GetUnformattedReturnsNull_ReturnsFallback()
        => Assert.Equal(Fallback, UixLang.Template(Key, Fallback, _ => true, _ => null));

    [Fact]
    public void NullHasTranslation_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixLang.Template(Key, Fallback, null!, _ => "x"));

    [Fact]
    public void NullGetUnformatted_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixLang.Template(Key, Fallback, _ => true, null!));

    [Fact]
    public void NullDelegates_ThrowEvenForEmptyKey()
    {
        Assert.Throws<ArgumentNullException>(() => UixLang.Template("", Fallback, null!, _ => "x"));
        Assert.Throws<ArgumentNullException>(() => UixLang.Template("", Fallback, _ => true, null!));
    }
}
