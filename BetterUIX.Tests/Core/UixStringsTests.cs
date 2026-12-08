using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using BetterUIX.Controls.Core;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// The controls library's lang keys (<see cref="UixStrings"/>): fallback without a loaded Lang, and en.json parity: every
/// <c>*Key</c> const has a <c>*Default</c>, the key sits in the <c>controls--block</c> (before the end sentinel) and its English
/// value equals the default.
/// </summary>
public class UixStringsTests
{
    private const string BlockMarker = "controls--block";
    private const string EndSentinel = "mainmenu-round2--end";

    [Fact]
    public void Text_NoLangLoaded_ReturnsFallback()
        => Assert.Equal("Close", UixStrings.Text(UixStrings.ModalCloseKey, "Close"));

    [Fact]
    public void FullKey_PrefixesDomain()
    {
        Assert.Equal("betteruix:x", UixStrings.FullKey("x"));
        Assert.Equal("betteruix", UixStrings.Domain);
    }

    /// <summary>(Key const name, key, default) for every public <c>*Key</c> const string.</summary>
    private static List<(string Name, string Key, string Default)> Pairs()
    {
        Dictionary<string, string> consts = typeof(UixStrings).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        var pairs = new List<(string, string, string)>();
        foreach ((string name, string key) in consts.Where(c => c.Key.EndsWith("Key", StringComparison.Ordinal)))
        {
            string defaultName = name[..^"Key".Length] + "Default";
            Assert.True(consts.TryGetValue(defaultName, out string? value), $"UixStrings.{name} has no {defaultName}.");
            pairs.Add((name, key, value!));
        }
        Assert.True(pairs.Count > 0, "UixStrings has no *Key consts.");
        return pairs;
    }

    private static List<KeyValuePair<string, string>> LangEntries()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "en.json");
        Assert.True(File.Exists(path), $"Missing en.json at '{path}'.");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.EnumerateObject().Select(p => new KeyValuePair<string, string>(p.Name, p.Value.GetString()!)).ToList();
    }

    [Fact]
    public void EveryKey_HasDefault_AndEveryDefault_HasKey()
    {
        string[] keys = typeof(UixStrings).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => f.Name).ToArray();
        foreach (string d in keys.Where(n => n.EndsWith("Default", StringComparison.Ordinal)))
        {
            string keyName = d[..^"Default".Length] + "Key";
            Assert.True(keys.Contains(keyName), $"UixStrings.{d} has no {keyName}.");
        }
        Assert.Equal(8, Pairs().Count);
    }

    [Fact]
    public void EnJson_HasEveryKey_InControlsBlock_WithDefaultValue()
    {
        List<KeyValuePair<string, string>> entries = LangEntries();
        List<string> order = entries.Select(e => e.Key).ToList();
        int block = order.IndexOf(BlockMarker);
        int end = order.IndexOf(EndSentinel);
        Assert.True(block >= 0 && block < end, $"{BlockMarker} at {block}, {EndSentinel} at {end}");
        Assert.Equal(EndSentinel, order[^1]);

        foreach ((string name, string key, string expected) in Pairs())
        {
            Assert.StartsWith("controls-", key);
            int i = order.IndexOf(key);
            Assert.True(i > block && i < end, $"en.json: {key} (UixStrings.{name}) at {i}, outside the controls block ({block}..{end}).");
            Assert.True(entries[i].Value == expected,
                $"en.json: {key} = '{entries[i].Value}' but UixStrings.{name[..^3]}Default = '{expected}'.");
        }
    }

    [Fact]
    public void EnJson_ControlsKeys_AllComeFromUixStrings()
    {
        HashSet<string> known = Pairs().Select(p => p.Key).ToHashSet(StringComparer.Ordinal);
        string[] extra = LangEntries().Select(e => e.Key)
            .Where(k => k.StartsWith("controls-", StringComparison.Ordinal) && k != BlockMarker && !known.Contains(k)).ToArray();
        Assert.True(extra.Length == 0, $"en.json controls-* keys without a UixStrings const: [{string.Join(", ", extra)}]");
    }
}
