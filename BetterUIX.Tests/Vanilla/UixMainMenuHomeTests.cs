using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main menu continuity (user decision 2026-12-08): the way home (<see cref="UixMainMenuHome.Route"/>) and the full-rebuild key it
/// compares (<see cref="UixMainMenuReinitKey"/>).
/// </summary>
public class UixMainMenuHomeRouteTests
{
    private static UixMainMenuReinitKey Key(string language = "en")
        => UixMainMenuReinitKey.Create(language, "sans-serif", "Lora", new[] { "a" }, new[] { "Mods" }, "p1");

    [Fact]
    public void AllConditionsMet_EqualCopy_Switch()
    {
        UixMainMenuReinitKey built = Key();
        UixMainMenuReinitKey current = Key();
        Assert.NotSame(built, current);
        Assert.Equal(UixMainMenuHomeRoute.Switch, UixMainMenuHome.Route(true, true, built, current));
    }

    [Fact]
    public void QuickReturnOff_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(false, true, Key(), Key()));

    [Fact]
    public void HomeNotAvailable_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(true, false, Key(), Key()));

    [Fact]
    public void BuiltWithUnknown_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(true, true, null, Key()));

    [Fact]
    public void CurrentUnknown_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(true, true, Key(), null));

    [Fact]
    public void BothUnknown_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(true, true, null, null));

    [Fact]
    public void LanguageChanged_Rebuild()
        => Assert.Equal(UixMainMenuHomeRoute.Rebuild, UixMainMenuHome.Route(true, true, Key(), Key("de")));

    public static IEnumerable<object[]> ChangedKeys() => new[]
    {
        new object[] { "default font", UixMainMenuReinitKey.Create("en", "serif", "Lora", new[] { "a" }, new[] { "Mods" }, "p1") },
        new object[] { "decorative font", UixMainMenuReinitKey.Create("en", "sans-serif", "Other", new[] { "a" }, new[] { "Mods" }, "p1") },
        new object[] { "disabled mods", UixMainMenuReinitKey.Create("en", "sans-serif", "Lora", new[] { "a", "b" }, new[] { "Mods" }, "p1") },
        new object[] { "mod paths", UixMainMenuReinitKey.Create("en", "sans-serif", "Lora", new[] { "a" }, new[] { "Mods", "Extra" }, "p1") },
        new object[] { "profile", UixMainMenuReinitKey.Create("en", "sans-serif", "Lora", new[] { "a" }, new[] { "Mods" }, "p2") },
    };

    [Theory]
    [MemberData(nameof(ChangedKeys))]
    public void AnyFieldChanged_Rebuild(string what, UixMainMenuReinitKey current)
    {
        Assert.NotEqual(Key(), current);
        Assert.True(UixMainMenuHome.Route(true, true, Key(), current) == UixMainMenuHomeRoute.Rebuild, what);
    }

    [Fact]
    public void DisabledModsReordered_StillSwitch()
    {
        UixMainMenuReinitKey built = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "b", "a" }, new[] { "Mods" }, "p1");
        UixMainMenuReinitKey current = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "a", "b", "a" }, new[] { "Mods" }, "p1");
        Assert.Equal(UixMainMenuHomeRoute.Switch, UixMainMenuHome.Route(true, true, built, current));
    }
}

public class UixMainMenuReinitKeyTests
{
    [Fact]
    public void ListSeparator_IsNewline() => Assert.Equal('\n', UixMainMenuReinitKey.ListSeparator);

    [Fact]
    public void Create_AllNull_EveryFieldEmpty()
    {
        UixMainMenuReinitKey k = UixMainMenuReinitKey.Create(null, null, null, null, null, null);
        Assert.Equal("", k.Language);
        Assert.Equal("", k.DefaultFont);
        Assert.Equal("", k.DecorativeFont);
        Assert.Equal("", k.DisabledMods);
        Assert.Equal("", k.ModPaths);
        Assert.Equal("", k.ActiveProfile);
        Assert.Equal(new UixMainMenuReinitKey("", "", "", "", "", ""), k);
    }

    [Fact]
    public void Create_KeepsScalarFields()
    {
        UixMainMenuReinitKey k = UixMainMenuReinitKey.Create("en", "sans-serif", "Lora", new[] { "a" }, new[] { "Mods" }, "p1");
        Assert.Equal(new UixMainMenuReinitKey("en", "sans-serif", "Lora", "a", "Mods", "p1"), k);
    }

    [Fact]
    public void Create_DisabledMods_BlankDropped_Distinct_SortedOrdinal()
    {
        UixMainMenuReinitKey k = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "b", "a", "a", " ", null }, null, null);
        Assert.Equal("a\nb", k.DisabledMods);
    }

    [Fact]
    public void Create_DisabledMods_OrderAndDuplicatesInsensitive()
    {
        UixMainMenuReinitKey x = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "b", "a", "a", " ", null }, null, null);
        UixMainMenuReinitKey y = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "a", "b" }, null, null);
        Assert.Equal(x, y);
        Assert.Equal(x.GetHashCode(), y.GetHashCode());
    }

    [Fact]
    public void Create_DisabledMods_ComparedOrdinal()
    {
        // Ordinal sort: upper case before lower case; "A" and "a" are distinct ids.
        UixMainMenuReinitKey k = UixMainMenuReinitKey.Create("en", "f", "d", new[] { "b", "a", "B" }, null, null);
        Assert.Equal("B\na\nb", k.DisabledMods);
        Assert.NotEqual(UixMainMenuReinitKey.Create("en", "f", "d", new[] { "A" }, null, null),
            UixMainMenuReinitKey.Create("en", "f", "d", new[] { "a" }, null, null));
    }

    [Fact]
    public void Create_ModPaths_OrderSensitive()
    {
        UixMainMenuReinitKey x = UixMainMenuReinitKey.Create("en", "f", "d", null, new[] { "Mods", "Extra" }, null);
        UixMainMenuReinitKey y = UixMainMenuReinitKey.Create("en", "f", "d", null, new[] { "Extra", "Mods" }, null);
        Assert.Equal("Mods\nExtra", x.ModPaths);
        Assert.Equal("Extra\nMods", y.ModPaths);
        Assert.NotEqual(x, y);
    }

    [Fact]
    public void Create_ModPaths_BlankEntriesDropped_OrderKept()
    {
        UixMainMenuReinitKey k = UixMainMenuReinitKey.Create("en", "f", "d", null, new[] { "Mods", "", "  ", null, "Extra" }, null);
        Assert.Equal("Mods\nExtra", k.ModPaths);
        Assert.Equal(UixMainMenuReinitKey.Create("en", "f", "d", null, new[] { "Mods", "Extra" }, null), k);
    }

    [Fact]
    public void Create_ProfileNull_EqualsEmpty()
    {
        UixMainMenuReinitKey x = UixMainMenuReinitKey.Create("en", "f", "d", null, null, null);
        UixMainMenuReinitKey y = UixMainMenuReinitKey.Create("en", "f", "d", null, null, "");
        Assert.Equal(x, y);
        Assert.Equal(x.GetHashCode(), y.GetHashCode());
    }

    [Fact]
    public void Create_EmptyListsEqualNullLists()
        => Assert.Equal(UixMainMenuReinitKey.Create("en", "f", "d", null, null, "p"),
            UixMainMenuReinitKey.Create("en", "f", "d", Array.Empty<string?>(), Array.Empty<string?>(), "p"));
}

/// <summary>The home layer behind the other menu screens (<see cref="UixMainMenuHome.ShowsLayerBehind"/>, <see cref="UixMainMenuHome.LayerOrder"/>).</summary>
public class UixMainMenuHomeLayerTests
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, true, false)]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, false)]
    public void ShowsLayerBehind_OnlyLiveSidebar_MenuScreen_NotHome(bool sidebarLive, bool screenShowsMenu, bool isHomeScreen, bool expected)
        => Assert.Equal(expected, UixMainMenuHome.ShowsLayerBehind(sidebarLive, screenShowsMenu, isHomeScreen));

    [Fact]
    public void LayerOrder_LogoCreditsScrim()
    {
        Assert.Equal(new[] { "logo", "credits", "mainmenu.home.scrim" }, UixMainMenuHome.LayerOrder);
        Assert.Equal(UixMainMenuStyles.HomeScrimClass, UixMainMenuHome.LayerOrder[^1]);
        Assert.Same(UixMainMenuHome.LayerOrder, UixMainMenuHome.LayerOrder);
    }
}

/// <summary>The quick switch's own dispose of the screen it leaves (<see cref="UixMainMenuHome.MustDisposeLeaving"/>).</summary>
public class UixMainMenuHomeDisposeTests
{
    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, false)]
    public void MustDisposeLeaving_OnlyUncachedNonHome_WhenIncomingDoesNotDispose(bool leavingIsHome, bool leavingCached,
        bool incomingDisposesPrevious, bool expected)
        => Assert.Equal(expected, UixMainMenuHome.MustDisposeLeaving(leavingIsHome, leavingCached, incomingDisposesPrevious));
}

/// <summary>What the main menu was last built with (<see cref="UixMainMenuBuildTracker"/>).</summary>
public class UixMainMenuBuildTrackerTests
{
    private static UixMainMenuReinitKey Key(string language = "en")
        => UixMainMenuReinitKey.Create(language, "sans-serif", "Lora", new[] { "a" }, new[] { "Mods" }, "p1");

    [Fact]
    public void New_BuiltWithNull_Rebuild()
    {
        var tracker = new UixMainMenuBuildTracker();
        Assert.Null(tracker.BuiltWith);
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, Key()));
    }

    [Fact]
    public void AfterRecord_EqualCopy_Switch()
    {
        var tracker = new UixMainMenuBuildTracker();
        UixMainMenuReinitKey k = Key();
        tracker.Record(k);
        Assert.Same(k, tracker.BuiltWith);
        UixMainMenuReinitKey copy = Key();
        Assert.NotSame(k, copy);
        Assert.Equal(UixMainMenuHomeRoute.Switch, tracker.Route(true, true, copy));
    }

    [Fact]
    public void AfterRecord_DifferentKey_Rebuild()
    {
        var tracker = new UixMainMenuBuildTracker();
        tracker.Record(Key());
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, Key("de")));
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, null));
    }

    [Fact]
    public void Invalidate_ForgetsTheKey_Rebuild()
    {
        var tracker = new UixMainMenuBuildTracker();
        tracker.Record(Key());
        tracker.Invalidate();
        Assert.Null(tracker.BuiltWith);
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, Key()));
    }

    [Fact]
    public void RecordAfterInvalidate_SwitchForTheNewKey()
    {
        var tracker = new UixMainMenuBuildTracker();
        tracker.Record(Key());
        tracker.Invalidate();
        UixMainMenuReinitKey k2 = Key("de");
        tracker.Record(k2);
        Assert.Equal(k2, tracker.BuiltWith);
        Assert.Equal(UixMainMenuHomeRoute.Switch, tracker.Route(true, true, Key("de")));
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, Key()));
    }

    [Fact]
    public void RecordNull_BehavesLikeInvalidate()
    {
        var tracker = new UixMainMenuBuildTracker();
        tracker.Record(Key());
        tracker.Record(null);
        Assert.Null(tracker.BuiltWith);
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, true, Key()));
    }

    [Fact]
    public void AfterRecord_QuickOffOrHomeUnavailable_Rebuild()
    {
        var tracker = new UixMainMenuBuildTracker();
        UixMainMenuReinitKey k = Key();
        tracker.Record(k);
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(false, true, k));
        Assert.Equal(UixMainMenuHomeRoute.Rebuild, tracker.Route(true, false, k));
        // The recorded key is untouched by a refused switch.
        Assert.Same(k, tracker.BuiltWith);
        Assert.Equal(UixMainMenuHomeRoute.Switch, tracker.Route(true, true, k));
    }

    [Fact]
    public void Route_MatchesStaticRouteAgainstBuiltWith()
    {
        var tracker = new UixMainMenuBuildTracker();
        tracker.Record(Key());
        foreach (bool quick in new[] { true, false })
        {
            foreach (bool home in new[] { true, false })
            {
                foreach (UixMainMenuReinitKey? current in new[] { Key(), Key("de"), null })
                {
                    Assert.Equal(UixMainMenuHome.Route(quick, home, tracker.BuiltWith, current), tracker.Route(quick, home, current));
                }
            }
        }
    }
}

/// <summary>
/// The two main menu continuity switches of <c>betteruix-vanilla.json</c> (<c>QuickReturnHome</c>, <c>ShowHomeLayerBehindScreens</c>;
/// user decision 2026-12-08): default on, appended after ReplaceMainMenuWorldEdit (the main-menu run 2 keys follow them), plain
/// replacement keys (a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigMainMenuContinuityKeysTests
{
    public static IEnumerable<object[]> KeyNames() => new[]
    {
        new object[] { "QuickReturnHome" },
        new object[] { "ShowHomeLayerBehindScreens" },
    };

    private static bool Get(UixVanillaUiConfig c, string key) => key switch
    {
        "QuickReturnHome" => c.QuickReturnHome,
        "ShowHomeLayerBehindScreens" => c.ShowHomeLayerBehindScreens,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static UixVanillaUiConfig With(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "QuickReturnHome" => c with { QuickReturnHome = value },
        "ShowHomeLayerBehindScreens" => c with { ShowHomeLayerBehindScreens = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    [Fact]
    public void KeyConstants_EqualPropertyNames()
    {
        Assert.Equal("QuickReturnHome", UixVanillaUiConfigJson.QuickReturnHomeKey);
        Assert.Equal(nameof(UixVanillaUiConfig.QuickReturnHome), UixVanillaUiConfigJson.QuickReturnHomeKey);
        Assert.Equal("ShowHomeLayerBehindScreens", UixVanillaUiConfigJson.ShowHomeLayerBehindScreensKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ShowHomeLayerBehindScreens), UixVanillaUiConfigJson.ShowHomeLayerBehindScreensKey);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Default_On(string key)
    {
        Assert.True(Get(UixVanillaUiConfig.Default, key));
        Assert.True(Get(new UixVanillaUiConfig(), key));
    }

    [Fact]
    public void Keys_AppendedLast_InOrder_AfterReplaceMainMenuWorldEdit()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // The main-menu run 2 keys (ReplaceMainMenuConfirm, ...) are appended after them. Merge-stable: neighbours, not distances
        // from the end.
        Assert.Equal(58, keys.Count);
        Assert.Equal(new[] { "ReplaceMainMenuWorldEdit", "QuickReturnHome", "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm" },
            keys.SkipWhile(k => k != "ReplaceMainMenuWorldEdit").Take(4));
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Keys_Once_NotInOtherGroups(string key)
    {
        Assert.Single(UixVanillaUiConfigJson.Keys, k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("QuickReturnHome")]
    [InlineData("quickreturnhome")]
    [InlineData("QUICKRETURNHOME")]
    [InlineData("ShowHomeLayerBehindScreens")]
    [InlineData("showhomelayerbehindscreens")]
    [InlineData("SHOWHOMELAYERBEHINDSCREENS")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("QuickReturn")]
    [InlineData("QuickReturnHomes")]
    [InlineData("ShowHomeLayer")]
    [InlineData("ShowHomeLayerBehindScreen")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    public static IEnumerable<object[]> KeyNamesAndValues()
        => KeyNames().SelectMany(k => new[] { new object[] { k[0], true }, new object[] { k[0], false } });

    [Theory]
    [MemberData(nameof(KeyNamesAndValues))]
    public void SerializeParse_RoundTrips(string key, bool value)
    {
        UixVanillaUiConfig config = With(UixVanillaUiConfig.Default, key, value);
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, Get(r.Config, key));
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterReplaceMainMenuWorldEdit_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int edit = text.IndexOf("\"ReplaceMainMenuWorldEdit\"", StringComparison.Ordinal);
        int quick = text.IndexOf("\"QuickReturnHome\"", StringComparison.Ordinal);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(edit >= 0 && quick > edit && layer > quick && scrollbars > layer, text);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt(string key)
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(Get(r.Config, key));
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_Off_OnlyThatSwitch(string key)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{key}}": false }""");
        Assert.Equal(With(new UixVanillaUiConfig(), key, false), r.Config);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNamesAndValues))]
    public void Parse_QuotedBool_AcceptedWithOneWarning_NoRewrite(string key, bool value)
    {
        string literal = value ? "true" : "false";
        string text = UixVanillaUiConfigJson.Serialize(With(UixVanillaUiConfig.Default, key, !value))
            .Replace($"\"{key}\": {(!value ? "true" : "false")}", $"\"{key}\": \"{literal}\"");
        Assert.Contains($"\"{key}\": \"{literal}\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, Get(r.Config, key));
        Assert.Equal(With(UixVanillaUiConfig.Default, key, value), r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(key, Assert.Single(r.Warnings));
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void Parse_InvalidValue_DefaultOnWithOneError_NoRewrite(string key)
    {
        string text = UixVanillaUiConfigJson.Serialize(With(UixVanillaUiConfig.Default, key, false))
            .Replace($"\"{key}\": false", $"\"{key}\": \"home\"");
        Assert.Contains($"\"{key}\": \"home\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(Get(r.Config, key));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(KeyNames))]
    public void EqualityAndHash_IncludeTheKey(string key)
    {
        UixVanillaUiConfig off = With(UixVanillaUiConfig.Default, key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, With(new UixVanillaUiConfig(), key, false));
        Assert.Equal(off.GetHashCode(), With(new UixVanillaUiConfig(), key, false).GetHashCode());
        // Independent of the main menu gate.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
    }

    [Fact]
    public void TheTwoKeys_AreIndependent()
    {
        UixVanillaUiConfig quickOff = UixVanillaUiConfig.Default with { QuickReturnHome = false };
        UixVanillaUiConfig layerOff = UixVanillaUiConfig.Default with { ShowHomeLayerBehindScreens = false };
        Assert.NotEqual(quickOff, layerOff);
        Assert.True(quickOff.ShowHomeLayerBehindScreens);
        Assert.True(layerOff.QuickReturnHome);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(quickOff));
        Assert.False(r.Config.QuickReturnHome);
        Assert.True(r.Config.ShowHomeLayerBehindScreens);
        r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(layerOff));
        Assert.True(r.Config.QuickReturnHome);
        Assert.False(r.Config.ShowHomeLayerBehindScreens);
    }
}

/// <summary>The playground mirrors of main menu continuity (switches, scrim alpha, the home scrim in the main-menu mock).</summary>
public class MainMenuHomePlaygroundTests
{
    private static string Read(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    [Fact]
    public void VanillaUiSwitches_ListsTheContinuityKeysLast_DefaultTrue()
    {
        Match m = Regex.Match(Read("playground", "js", "inventory.js"), @"export\s+const\s+VANILLA_UI_SWITCHES\s*=\s*\{(?<body>[^{}]*)\}");
        Assert.True(m.Success, "VANILLA_UI_SWITCHES not found in playground/js/inventory.js.");
        string[] keys = Regex.Matches(m.Groups["body"].Value, @"(?m)^\s*(?<k>[A-Za-z]\w*)\s*:\s*(?<v>true|false)")
            .Select(x => x.Groups["k"].Value + "=" + x.Groups["v"].Value).ToArray();
        // Merge-stable: replaceMainMenuConfirm (run 2 m1) and later switches follow the continuity keys.
        Assert.Equal(
            new[] { "replaceMainMenuWorldEdit=true", "quickReturnHome=true", "showHomeLayerBehindScreens=true", "replaceMainMenuConfirm=true" },
            keys.SkipWhile(k => k != "replaceMainMenuWorldEdit=true").Take(4));
    }

    [Fact]
    public void MainMenuScreenColors_HomeScrim_IsOverlayAtHomeScrimAlpha()
    {
        string body = MainMenuPlaygroundJsSyncTests.ModuleFunctionBody("interfaces.js", "mainMenuScreenColors");
        MainMenuPlaygroundJsSyncTests.AssertModuleContains("interfaces.js", "mainMenuScreenColors", body,
            "homeScrim: C.toHex(C.multiplyAlpha(tok(theme, 'overlay'), S.homeScrimAlpha))");
    }

    [Fact]
    public void MainMenuMock_NonHomeBranch_DrawsTheHomeScrim()
    {
        string view = Read("playground", "js", "views", "interfaces.js");
        Match fn = Regex.Match(view, @"(?ms)^function\s+mainMenuMock\s*\([^)]*\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, "playground/js/views/interfaces.js: function mainMenuMock(...) not found.");
        string body = fn.Groups["body"].Value;

        const string Scrim = "data-uix-style=\"mainmenu.home.scrim\"";
        int scrim = body.IndexOf(Scrim, StringComparison.Ordinal);
        Assert.True(scrim >= 0, $"mainMenuMock no longer contains {Scrim}.");
        Assert.Equal(scrim, body.LastIndexOf(Scrim, StringComparison.Ordinal));

        // The scrim sits in the non-home branch: after the home branch's greeting and before the other screen's window.
        int homeRight = body.IndexOf("right = greeting;", StringComparison.Ordinal);
        int otherRight = body.IndexOf("right = mainMenuRightScreen(", StringComparison.Ordinal);
        Assert.True(homeRight >= 0 && otherRight >= 0, "mainMenuMock: could not find the home / other-screen 'right = ...' assignments.");
        Assert.True(homeRight < scrim && scrim < otherRight,
            $"mainMenuMock: the home scrim must be drawn in the non-home branch (home right @{homeRight}, scrim @{scrim}, other right @{otherRight}).");

        // Its fill is the synced colour, and it is drawn last in the home layer (credits, logo over them, scrim; user decision 2026-12-18).
        Assert.Contains("background:${screenColors.homeScrim}", body);
        Assert.Matches(@"logo\s*=\s*mainMenuCredits\([^;]*\)\s*\+\s*layerLogo\s*\+\s*scrim\s*;", body);
    }

    [Fact]
    public void MainMenuMock_HomeBranch_DrawsTheCreditsBeforeTheLogo()
    {
        // C# MainMenuHomePatch.DrawLayer (user decision 2026-12-18): the credits first, the title logo over them; the greeting stays
        // the only thing in 'right' on the home screen.
        string view = Read("playground", "js", "views", "interfaces.js");
        Match fn = Regex.Match(view, @"(?ms)^function\s+mainMenuMock\s*\([^)]*\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, "playground/js/views/interfaces.js: function mainMenuMock(...) not found.");
        string body = fn.Groups["body"].Value;

        int img = body.IndexOf("<img class=\"uix-mainmenu__logo\"", StringComparison.Ordinal);
        Match compose = Regex.Match(body, @"logo\s*=\s*mainMenuCredits\([^;]*\)\s*\+\s*logo\s*;");
        int homeRight = body.IndexOf("right = greeting;", StringComparison.Ordinal);
        int elseBranch = body.IndexOf("right = mainMenuRightScreen(", StringComparison.Ordinal);
        Assert.True(img >= 0, "mainMenuMock: the home logo <img class=\"uix-mainmenu__logo\"> was not found.");
        Assert.True(compose.Success, "mainMenuMock home branch: expected 'logo = mainMenuCredits(...) + logo;' (credits before the logo <img>).");
        Assert.True(homeRight >= 0 && elseBranch >= 0, "mainMenuMock: could not find the home / other-screen 'right = ...' assignments.");
        // The <img> is built first, then prefixed by the credits (so the credits come first in the markup), all in the home branch.
        Assert.True(img < compose.Index && compose.Index < homeRight && homeRight < elseBranch,
            $"mainMenuMock: order must be logo <img> @{img} < 'logo = mainMenuCredits(...) + logo' @{compose.Index} < 'right = greeting;' @{homeRight} < non-home @{elseBranch}.");
        Assert.DoesNotContain("right = greeting + ", body);

        // The logo lies over the credits but takes no pointer events, so the credits stay hoverable under it.
        string css = Read("playground", "css", "controls.css");
        Match rule = Regex.Match(css, @"\.uix-mainmenu__logo\s*\{(?<decl>[^}]*)\}");
        Assert.True(rule.Success, "playground/css/controls.css: .uix-mainmenu__logo rule not found.");
        Assert.Matches(@"pointer-events\s*:\s*none", rule.Groups["decl"].Value);
    }
}

/// <summary>
/// Credits behind the title logo (user decision 2026-12-18), checked in the mod's source (the test project does not load the mod
/// assembly): both credits renderers draw at <c>MainMenuLogoRenderer.CreditsZ</c>, which lies between vanilla's hidden title logo
/// (z 20) and the logo's <c>HomeZ</c>, and <c>MainMenuHomePatch.DrawLayer</c> draws the credits before the logo.
/// </summary>
public class MainMenuCreditsDepthSourceTests
{
    private const float VanillaHiddenLogoZ = 20f;

    private static string Source(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string MainMenu(string file) => Source("BetterUIX", "Vanilla", "MainMenu", file);

    /// <summary>The body of top-level class <paramref name="name"/> (from its declaration to the closing brace at column 0).</summary>
    private static string ClassBody(string source, string name)
    {
        Match m = Regex.Match(source, @"(?ms)^internal\s+sealed\s+class\s+" + name + @"\b[^\n]*\n\{(?<body>.*?)^\}");
        Assert.True(m.Success, $"class {name} not found.");
        return m.Groups["body"].Value;
    }

    private static float FloatConst(string source, string name)
    {
        Match m = Regex.Match(source, @"public\s+const\s+float\s+" + name + @"\s*=\s*(?<v>[0-9]+(?:\.[0-9]+)?)f\s*;");
        Assert.True(m.Success, $"public const float {name} = <n>f; not found.");
        return float.Parse(m.Groups["v"].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("MainMenuCreditsRenderer")]
    [InlineData("MainMenuMovieCreditsRenderer")]
    public void CreditsRenderer_DrawsAtCreditsZ(string renderer)
    {
        string body = ClassBody(MainMenu("MainMenuCredits.cs"), renderer);
        Assert.Matches(@"private\s+const\s+float\s+Z\s*=\s*MainMenuLogoRenderer\.CreditsZ\s*;", body);
        Assert.DoesNotMatch(@"const\s+float\s+Z\s*=\s*[0-9]", body);
        // Every texture draw uses that depth.
        MatchCollection draws = Regex.Matches(body, @"Render2DTexture\w*\((?<args>[^;]*)\);");
        Assert.NotEmpty(draws);
        Assert.All(draws, d => Assert.Matches(@",\s*Z\s*,\s*tint\s*$", d.Groups["args"].Value));
    }

    [Fact]
    public void CreditsZ_LiesBetweenVanillaHiddenLogoAndHomeZ()
    {
        string source = MainMenu("MainMenuOrnateButton.cs");
        float home = FloatConst(source, "HomeZ");
        float credits = FloatConst(source, "CreditsZ");
        Assert.True(credits < home, $"CreditsZ ({credits}) must be behind the logo's HomeZ ({home}).");
        Assert.True(credits > VanillaHiddenLogoZ, $"CreditsZ ({credits}) must be in front of vanilla's hidden title logo (z {VanillaHiddenLogoZ}).");
        Assert.True(home < 50f, $"HomeZ ({home}) must stay behind the rest of the menu (z 50 and up).");
    }

    [Fact]
    public void DrawLayer_DrawsTheCreditsBeforeTheLogo()
    {
        string source = MainMenu("MainMenuScreen.cs");
        Match m = Regex.Match(source, @"private\s+static\s+void\s+DrawLayer\([^)]*\)\s*\n(?<body>    \{.*?\n    \})", RegexOptions.Singleline);
        Assert.True(m.Success, "MainMenuScreen.cs: private static void DrawLayer(...) not found.");
        string body = m.Groups["body"].Value;

        int movie = body.IndexOf("new MainMenuMovieCreditsRenderer(", StringComparison.Ordinal);
        int plain = body.IndexOf("new MainMenuCreditsRenderer(", StringComparison.Ordinal);
        int logo = body.IndexOf("new MainMenuLogoRenderer(", StringComparison.Ordinal);
        Assert.True(movie >= 0 && plain >= 0 && logo >= 0, $"DrawLayer: expected movie credits, credits and logo renderers (@{movie}, @{plain}, @{logo}).");
        Assert.True(movie < logo && plain < logo, $"DrawLayer: both credits draws (@{movie}, @{plain}) must precede the logo draw (@{logo}).");
        Assert.Matches(@"\.Render\(layout\.Logo,\s*MainMenuLogoRenderer\.HomeZ\)", body.Substring(logo));
    }
}

/// <summary>
/// Vanilla's green title logo is blanked from the CURRENT screen (<see cref="UixMainMenuHome.HidesVanillaLogo"/>), not from vanilla's
/// one-frame-stale <c>mainMenuVisible</c>: after leaving a world the home screen's first frame got false and showed vanilla's logo.
/// </summary>
public class UixMainMenuHomeVanillaLogoTests
{
    [Fact]
    public void ScreenShowsMenu_VanillaFlagStaleFalse_Hides()
        => Assert.True(UixMainMenuHome.HidesVanillaLogo(true, false, false)); // the bug case: home screen's first frame after a world

    [Fact]
    public void ScreenWithoutMenu_VanillaFlagStaleTrue_Shows()
        => Assert.False(UixMainMenuHome.HidesVanillaLogo(false, true, false));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ScreenUnknown_VanillaFlagDecides(bool vanillaMenuVisible, bool expected)
        => Assert.Equal(expected, UixMainMenuHome.HidesVanillaLogo(null, vanillaMenuVisible, false));

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(null, true)]
    [InlineData(null, false)]
    public void RestyledLoadingScreen_AlwaysHides(bool? screenShowsMenu, bool vanillaMenuVisible)
        => Assert.True(UixMainMenuHome.HidesVanillaLogo(screenShowsMenu, vanillaMenuVisible, true));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ScreenKnown_Agreeing_SameAsVanilla(bool shows, bool expected)
        => Assert.Equal(expected, UixMainMenuHome.HidesVanillaLogo(shows, shows, false));
}

/// <summary>
/// <c>MainMenuLeftPatch.RenderPrefix</c> (mod source; the test project does not load the mod) decides the logo blanking through
/// <see cref="UixMainMenuHome.HidesVanillaLogo"/> with the current screen's <c>ShowMainMenu</c>, vanilla's <c>__2</c> only as the fallback.
/// </summary>
public class MainMenuLeftLogoSourceTests
{
    private static string PrefixBody()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla", "MainMenu", "MainMenuLeftPatch.cs");
        Assert.True(File.Exists(path), path);
        string source = Regex.Replace(File.ReadAllText(path).Replace("\r\n", "\n"), @"//[^\n]*", "");
        Match m = Regex.Match(source,
            @"(?ms)^(?<indent>[ ]+)private\s+static\s+void\s+RenderPrefix\([^)]*\)\s*\n\k<indent>\{(?<body>.*?)^\k<indent>\}");
        Assert.True(m.Success, "RenderPrefix not found.");
        return m.Groups["body"].Value;
    }

    [Fact]
    public void RenderPrefix_UsesHidesVanillaLogo_WithCurrentScreen_AndVanillaFlagAsFallback()
    {
        string body = PrefixBody();
        Match call = Regex.Match(body,
            @"UixMainMenuHome\.HidesVanillaLogo\(\s*MainMenuHomeReturn\.CurrentScreen\(\s*(?<m>\w+)\s*\)\?\.ShowMainMenu\s*,\s*__2\s*,\s*"
            + @"LoadingScreens\.LoadingScreensFeature\.HidesVanillaLogo\(\s*\k<m>\s*\)\s*\)");
        Assert.True(call.Success, "RenderPrefix does not call UixMainMenuHome.HidesVanillaLogo(CurrentScreen(manager)?.ShowMainMenu, __2, ...).");
        Assert.Single(Regex.Matches(body, @"UixMainMenuHome\.HidesVanillaLogo\("));

        // The stale flag is no longer tested on its own (the old "!__2 && !..." short-circuit).
        Assert.DoesNotMatch(@"!\s*__2\b", body);
        // Early return when there is no logo field, before the screen is read.
        int logoGuard = body.IndexOf("logoTextureRef is null", StringComparison.Ordinal);
        Assert.True(logoGuard >= 0 && logoGuard < call.Index, "the logoTextureRef null guard should come before the decision.");
        // Blanks only when the decision says so: the call is negated in an 'if' that returns.
        Assert.Matches(@"if\s*\(\s*!\s*UixMainMenuHome\.HidesVanillaLogo\(", body);
    }
}
