using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Other mods' settings in vanilla's settings window (Harmony-free part, <see cref="UixForeignSettingsTabs"/>): which owners add header
/// tabs or page rows (<see cref="UixForeignSettingsTabs.Sources"/>), which hooks on <c>OpenSettingsMenu</c> still force BetterUIX's
/// replacement to yield (<see cref="UixForeignSettingsTabs.ForcesYield"/>) and which are honoured
/// (<see cref="UixForeignSettingsTabs.HonouredOpenHooks"/>), with BetterMods 1.2.10 (Harmony id <c>bettermods</c>, VS 1.22.7) as the real
/// case: a postfix on <c>ComposerHeader</c> and on <c>updateButtonBounds</c> plus a void prefix on <c>OpenSettingsMenu</c>.
/// </summary>
public class UixForeignSettingsTabsTests
{
    private const string BetterMods = "bettermods";
    private const string OpenTarget = "GuiCompositeSettings.OpenSettingsMenu";

    private static UixSettingsHook H(string? owner, string method, UixPatchKind kind, bool returnsVoid = false)
        => new(owner, method, kind, returnsVoid);

    /// <summary>BetterMods 1.2.10's patches on <c>GuiCompositeSettings</c> (src/Patches/GuiCompositeSettingsPatches.cs).</summary>
    private static readonly UixSettingsHook[] BetterModsFootprint =
    {
        H(BetterMods, "updateButtonBounds", UixPatchKind.Postfix),
        H(BetterMods, "ComposerHeader", UixPatchKind.Postfix),
        H(BetterMods, "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
    };

    public static IEnumerable<object[]> AllBuilders() => new[]
    {
        new object[] { "OnGraphicsOptions", "graphics", "setting-graphics-header" },
        new object[] { "OnMouseOptions", "mouse", "setting-mouse-header" },
        new object[] { "OnControlOptions", "controls", "setting-controls-header" },
        new object[] { "OnAccessibilityOptions", "accessibility", "setting-accessibility-header" },
        new object[] { "OnSoundOptions", "sounds", "setting-sound-header" },
        new object[] { "OnInterfaceOptions", "interface", "setting-interface-header" },
        new object[] { "OnDeveloperOptions", "developer", "setting-dev-header" },
    };

    // ---------- Constants and tables ----------

    [Fact]
    public void Constants_AreVanillaMethodNames()
    {
        Assert.Equal("OpenSettingsMenu", UixForeignSettingsTabs.OpenMethod);
        Assert.Equal("ComposerHeader", UixForeignSettingsTabs.HeaderMethod);
        Assert.Equal("updateButtonBounds", UixForeignSettingsTabs.ButtonBoundsMethod);
        Assert.Equal(new[] { "ComposerHeader", "updateButtonBounds" }, UixForeignSettingsTabs.HeaderMethods);
    }

    [Fact]
    public void PageBuilders_AreTheSevenVanillaBuilders_InTabOrder()
    {
        Assert.Equal(
            AllBuilders().Select(r => new UixSettingsPageBuilder((string)r[0], (string)r[1], (string)r[2])),
            UixForeignSettingsTabs.PageBuilders);
        Assert.Equal(7, UixForeignSettingsTabs.PageBuilders.Select(b => b.Method).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(7, UixForeignSettingsTabs.PageBuilders.Select(b => b.Page).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void PageBuilders_NeverOverlapHeaderOrOpenMethods()
    {
        foreach (UixSettingsPageBuilder b in UixForeignSettingsTabs.PageBuilders)
        {
            Assert.False(UixForeignSettingsTabs.IsHeaderMethod(b.Method));
            Assert.NotEqual(UixForeignSettingsTabs.OpenMethod, b.Method);
        }
    }

    // ---------- PageOf / HeaderLangKeyOf ----------

    [Theory]
    [MemberData(nameof(AllBuilders))]
    public void PageOf_EveryBuilder_MapsToItsPage(string method, string page, string langKey)
    {
        Assert.Equal(page, UixForeignSettingsTabs.PageOf(method));
        Assert.Equal(langKey, UixForeignSettingsTabs.HeaderLangKeyOf(page));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("OpenSettingsMenu")]
    [InlineData("ComposerHeader")]
    [InlineData("updateButtonBounds")]
    [InlineData("ongraphicsoptions")]
    [InlineData("ONCONTROLOPTIONS")]
    [InlineData(" OnGraphicsOptions")]
    [InlineData("OnGraphicsOptions ")]
    [InlineData("OnKeyboardOptions")]
    [InlineData("OnControlOption")]
    [InlineData("GuiCompositeSettings.OnGraphicsOptions")]
    public void PageOf_UnknownOrNotExact_IsNull(string? method)
    {
        Assert.Null(UixForeignSettingsTabs.PageOf(method));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Graphics")]
    [InlineData("sound")]
    [InlineData("dev")]
    [InlineData(" graphics")]
    [InlineData("OnGraphicsOptions")]
    [InlineData("modsettings")]
    public void HeaderLangKeyOf_UnknownOrNotExact_IsNull(string? page)
    {
        Assert.Null(UixForeignSettingsTabs.HeaderLangKeyOf(page));
    }

    // ---------- IsHeaderMethod ----------

    [Theory]
    [InlineData("ComposerHeader")]
    [InlineData("updateButtonBounds")]
    public void IsHeaderMethod_HeaderBuilders_AreTrue(string method)
    {
        Assert.True(UixForeignSettingsTabs.IsHeaderMethod(method));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("composerheader")]
    [InlineData("UpdateButtonBounds")]
    [InlineData(" ComposerHeader")]
    [InlineData("OpenSettingsMenu")]
    [InlineData("OnGraphicsOptions")]
    public void IsHeaderMethod_Others_AreFalse(string? method)
    {
        Assert.False(UixForeignSettingsTabs.IsHeaderMethod(method));
    }

    // ---------- IsOwnOwner ----------

    [Theory]
    [InlineData("betteruix.vanilla")]
    [InlineData("BetterUIX.Vanilla")]
    [InlineData("  betteruix.vanilla\t")]
    [InlineData("betteruix.settings")]
    [InlineData("BetterUix.Some.Deeper")]
    [InlineData("betteruix.")]
    public void IsOwnOwner_BetterUixIds_AreTrue(string owner)
    {
        Assert.True(UixForeignSettingsTabs.IsOwnOwner(owner));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData("bettermods")]
    [InlineData("BetterMods")]
    [InlineData("bettermods.extra")]
    [InlineData("betteruix")]
    [InlineData("betteruixfoo")]
    [InlineData("betteruix-vanilla")]
    [InlineData("x.betteruix.vanilla")]
    [InlineData("komet")]
    public void IsOwnOwner_ForeignOrBlank_AreFalse(string? owner)
    {
        Assert.False(UixForeignSettingsTabs.IsOwnOwner(owner));
    }

    // ---------- Sources ----------

    [Fact]
    public void Sources_BetterModsFootprint_OneSourceAddingTabs_NoRows()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(BetterModsFootprint));

        Assert.Equal(BetterMods, source.Owner);
        Assert.True(source.AddsTabs);
        Assert.Empty(source.Pages);
        Assert.False(source.AddsRows);
    }

    [Fact]
    public void Sources_BetterModsFootprint_NotDedicated_EvenWithKometDedicated()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(BetterModsFootprint, new[] { "komet" }));

        Assert.Equal(BetterMods, source.Owner);
    }

    // BetterMods' tabs as native pages (SettingsNativeModTabs, API bridged): the window passes "bettermods" as a dedicated-page mod, so
    // it leaves the "Mod settings" hand-off list while other mods stay on it.

    [Theory]
    [InlineData("bettermods")]
    [InlineData("BetterMods")]
    [InlineData(" bettermods ")]
    public void Sources_BetterModsApiBridged_LeavesTheHandOffList(string dedicated)
    {
        Assert.Empty(UixForeignSettingsTabs.Sources(BetterModsFootprint, new[] { dedicated }));
    }

    [Fact]
    public void Sources_BetterModsApiBridged_OtherModsStayListed()
    {
        UixSettingsHook[] hooks = BetterModsFootprint
            .Append(H("bettermods.extra", "OnSoundOptions", UixPatchKind.Postfix))
            .Append(H("othermod", "ComposerHeader", UixPatchKind.Postfix))
            .Append(H("bettermodsplus", "OnInterfaceOptions", UixPatchKind.Postfix))
            .ToArray();

        IReadOnlyList<UixForeignSettingsSource> sources = UixForeignSettingsTabs.Sources(hooks, new[] { "komet", BetterMods });

        Assert.Equal(new[] { "bettermodsplus", "othermod" }, sources.Select(s => s.Owner));
    }

    [Fact]
    public void HonouredOpenHooks_BetterModsApiBridged_VoidPrefixStillHonoured()
    {
        // Bridged is decided without the dedicated-page list: BetterMods as native pages still adds its header tabs, so its void
        // OpenSettingsMenu prefix does not make the in-game window yield.
        Assert.Empty(UixForeignSettingsTabs.Sources(BetterModsFootprint, new[] { BetterMods }));
        UixHonouredHook hook = Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(BetterModsFootprint, OpenTarget));
        Assert.Equal(BetterMods, hook.Owner);
    }

    [Fact]
    public void Sources_KometLike_GraphicsRows_IsPageSource()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("komet", "OnGraphicsOptions", UixPatchKind.Postfix),
        }));

        Assert.Equal("komet", source.Owner);
        Assert.False(source.AddsTabs);
        Assert.Equal(new[] { "graphics" }, source.Pages);
        Assert.True(source.AddsRows);
    }

    [Theory]
    [InlineData("komet")]
    [InlineData("KOMET")]
    [InlineData(" komet ")]
    public void Sources_DedicatedPageMod_IsExcluded(string dedicated)
    {
        var hooks = new[]
        {
            H("komet", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("komet.shaders", "OnGraphicsOptions", UixPatchKind.Transpiler),
            H("Komet", "ComposerHeader", UixPatchKind.Postfix),
        };

        Assert.Empty(UixForeignSettingsTabs.Sources(hooks, new[] { dedicated }));
    }

    [Fact]
    public void Sources_DedicatedMatch_IsIdOrSubIdOnly()
    {
        var hooks = new[]
        {
            H("kometextra", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("komet.shaders", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("other.komet", "OnSoundOptions", UixPatchKind.Postfix),
        };

        Assert.Equal(
            new[] { "kometextra", "other.komet" },
            UixForeignSettingsTabs.Sources(hooks, new[] { "komet" }).Select(s => s.Owner));
    }

    [Fact]
    public void Sources_BlankDedicatedEntries_AreIgnored()
    {
        var hooks = new[] { H("komet", "OnGraphicsOptions", UixPatchKind.Postfix) };

        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(hooks, new[] { "", " ", null! }));
        Assert.Equal("komet", source.Owner);
    }

    [Fact]
    public void Sources_OwnAndBlankOwners_AreExcluded()
    {
        var hooks = new[]
        {
            H("betteruix.vanilla", "ComposerHeader", UixPatchKind.Postfix),
            H("BetterUIX.Other", "OnGraphicsOptions", UixPatchKind.Prefix),
            H(null, "ComposerHeader", UixPatchKind.Postfix),
            H("", "OnMouseOptions", UixPatchKind.Postfix),
            H("   ", "updateButtonBounds", UixPatchKind.Postfix),
        };

        Assert.Empty(UixForeignSettingsTabs.Sources(hooks));
    }

    [Fact]
    public void Sources_OpenSettingsMenuAndOtherMethods_MakeNoSource()
    {
        var hooks = new[]
        {
            H("a", "OpenSettingsMenu", UixPatchKind.Prefix),
            H("b", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("c", "OpenSettingsMenu", UixPatchKind.Postfix),
            H("d", "OnKeyboardOptions", UixPatchKind.Postfix),
            H("e", "composerheader", UixPatchKind.Postfix),
            H("f", "", UixPatchKind.Postfix),
        };

        Assert.Empty(UixForeignSettingsTabs.Sources(hooks));
    }

    [Theory]
    [InlineData(UixPatchKind.Prefix)]
    [InlineData(UixPatchKind.Postfix)]
    [InlineData(UixPatchKind.Transpiler)]
    [InlineData(UixPatchKind.Finalizer)]
    [InlineData(UixPatchKind.EventHandler)]
    public void Sources_AnyPatchKind_Counts(UixPatchKind kind)
    {
        var sources = UixForeignSettingsTabs.Sources(new[]
        {
            H("tabs", "updateButtonBounds", kind),
            H("rows", "OnControlOptions", kind),
        });

        Assert.Equal(2, sources.Count);
        Assert.Equal("rows", sources[0].Owner);
        Assert.False(sources[0].AddsTabs);
        Assert.Equal(new[] { "controls" }, sources[0].Pages);
        Assert.Equal("tabs", sources[1].Owner);
        Assert.True(sources[1].AddsTabs);
        Assert.Empty(sources[1].Pages);
    }

    [Theory]
    [MemberData(nameof(AllBuilders))]
    public void Sources_EveryBuilder_MapsToItsPage(string method, string page, string langKey)
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[] { H("m", method, UixPatchKind.Postfix) }));

        Assert.Equal(new[] { page }, source.Pages);
        Assert.False(source.AddsTabs);
        Assert.Equal(langKey, UixForeignSettingsTabs.HeaderLangKeyOf(source.Pages[0]));
    }

    [Fact]
    public void Sources_HeaderAndPages_CombineIntoOneSource()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("m", "OnInterfaceOptions", UixPatchKind.Postfix),
            H("m", "ComposerHeader", UixPatchKind.Postfix),
        }));

        Assert.True(source.AddsTabs);
        Assert.True(source.AddsRows);
        Assert.Equal(new[] { "interface" }, source.Pages);
    }

    [Fact]
    public void Sources_PagesAfterHeader_KeepAddsTabs()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("m", "ComposerHeader", UixPatchKind.Postfix),
            H("m", "OnSoundOptions", UixPatchKind.Postfix),
            H("m", "OnMouseOptions", UixPatchKind.Postfix),
        }));

        Assert.True(source.AddsTabs);
        Assert.Equal(new[] { "mouse", "sounds" }, source.Pages);
    }

    [Fact]
    public void Sources_ManyHooksPerOwner_DeduplicatedPagesInVanillaOrder()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("m", "OnDeveloperOptions", UixPatchKind.Postfix),
            H("m", "OnGraphicsOptions", UixPatchKind.Prefix),
            H("m", "OnDeveloperOptions", UixPatchKind.Transpiler),
            H("m", "OnSoundOptions", UixPatchKind.Postfix),
            H("m", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("m", "ComposerHeader", UixPatchKind.Postfix),
            H("m", "ComposerHeader", UixPatchKind.Transpiler),
            H("m", "updateButtonBounds", UixPatchKind.Postfix),
        }));

        Assert.Equal("m", source.Owner);
        Assert.True(source.AddsTabs);
        Assert.Equal(new[] { "graphics", "sounds", "developer" }, source.Pages);
    }

    [Fact]
    public void Sources_AllSevenPages_InVanillaOrder_WhateverTheInputOrder()
    {
        var hooks = AllBuilders().Select(r => H("m", (string)r[0], UixPatchKind.Postfix)).Reverse().ToArray();

        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(hooks));
        Assert.Equal(AllBuilders().Select(r => (string)r[1]), source.Pages);
    }

    [Fact]
    public void Sources_OwnerCaseAndWhitespace_MergeIntoFirstSpelling()
    {
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("  BetterMods ", "ComposerHeader", UixPatchKind.Postfix),
            H("bettermods", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("BETTERMODS", "updateButtonBounds", UixPatchKind.Postfix),
        }));

        Assert.Equal("BetterMods", source.Owner);
        Assert.True(source.AddsTabs);
        Assert.Equal(new[] { "graphics" }, source.Pages);
    }

    [Fact]
    public void Sources_IgnoredHookBeforeCountedOne_DoesNotFixTheSpelling()
    {
        // An OpenSettingsMenu hook makes no source, so the first spelling is the first COUNTED hook's.
        UixForeignSettingsSource source = Assert.Single(UixForeignSettingsTabs.Sources(new[]
        {
            H("BETTERMODS", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("bettermods", "ComposerHeader", UixPatchKind.Postfix),
        }));

        Assert.Equal("bettermods", source.Owner);
    }

    [Fact]
    public void Sources_SortedCaseInsensitive_Deterministic()
    {
        var hooks = new[]
        {
            H("zeta", "ComposerHeader", UixPatchKind.Postfix),
            H("Alpha", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("beta", "updateButtonBounds", UixPatchKind.Postfix),
            H("Mid", "OnSoundOptions", UixPatchKind.Postfix),
            H("komet.shaders", "OnGraphicsOptions", UixPatchKind.Postfix),
        };
        string[] expected = { "Alpha", "beta", "komet.shaders", "Mid", "zeta" };

        Assert.Equal(expected, UixForeignSettingsTabs.Sources(hooks).Select(s => s.Owner));
        Assert.Equal(expected, UixForeignSettingsTabs.Sources(Enumerable.Reverse(hooks)).Select(s => s.Owner));
        Assert.Equal(expected, UixForeignSettingsTabs.Sources(hooks.OrderBy(h => h.Method, StringComparer.Ordinal)).Select(s => s.Owner));
    }

    [Fact]
    public void Sources_NullOrEmpty_AreEmpty()
    {
        Assert.Empty(UixForeignSettingsTabs.Sources(null));
        Assert.Empty(UixForeignSettingsTabs.Sources(null, null));
        Assert.Empty(UixForeignSettingsTabs.Sources(Array.Empty<UixSettingsHook>()));
        Assert.Empty(UixForeignSettingsTabs.Sources(Array.Empty<UixSettingsHook>(), Array.Empty<string>()));
        Assert.Empty(UixForeignSettingsTabs.Sources(null, new[] { "komet" }));
    }

    [Fact]
    public void Sources_DefaultHook_IsIgnored()
    {
        Assert.Empty(UixForeignSettingsTabs.Sources(new[] { default(UixSettingsHook) }));
    }

    // ---------- ForcesYield ----------

    [Theory]
    [InlineData(UixPatchKind.Prefix, false, true)] // bool prefix: may skip vanilla / open its own window
    [InlineData(UixPatchKind.Prefix, true, false)] // void prefix: cannot skip, runs anyway
    [InlineData(UixPatchKind.Transpiler, false, true)]
    [InlineData(UixPatchKind.Transpiler, true, true)] // ReturnsVoid ignored for non-prefixes
    [InlineData(UixPatchKind.Postfix, false, true)] // conservative: may work on vanilla's composer
    [InlineData(UixPatchKind.Postfix, true, true)]
    [InlineData(UixPatchKind.Finalizer, false, false)]
    [InlineData(UixPatchKind.Finalizer, true, false)]
    [InlineData(UixPatchKind.EventHandler, false, true)]
    [InlineData(UixPatchKind.EventHandler, true, true)]
    public void ForcesYield_Matrix(UixPatchKind kind, bool returnsVoid, bool expected)
    {
        Assert.Equal(expected, UixForeignSettingsTabs.ForcesYield(H("m", "OpenSettingsMenu", kind, returnsVoid)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("betteruix.vanilla")]
    public void ForcesYield_IgnoresOwnershipAndMethod(string? owner)
    {
        Assert.True(UixForeignSettingsTabs.ForcesYield(H(owner, "ComposerHeader", UixPatchKind.Prefix)));
        Assert.False(UixForeignSettingsTabs.ForcesYield(H(owner, "Anything", UixPatchKind.Prefix, returnsVoid: true)));
    }

    [Fact]
    public void ForcesYield_DefaultReturnsVoid_IsBoolPrefix()
    {
        Assert.True(UixForeignSettingsTabs.ForcesYield(new UixSettingsHook("m", "OpenSettingsMenu", UixPatchKind.Prefix)));
    }

    [Fact]
    public void ForcesYield_BetterModsFootprint_NoHookOnOpenForcesYield()
    {
        Assert.DoesNotContain(BetterModsFootprint.Where(h => h.Method == UixForeignSettingsTabs.OpenMethod), UixForeignSettingsTabs.ForcesYield);
    }

    // ---------- HonouredOpenHooks ----------

    [Fact]
    public void HonouredOpenHooks_BetterModsFootprint_HonoursItsVoidPrefix()
    {
        UixHonouredHook hook = Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(BetterModsFootprint, OpenTarget));

        Assert.Equal(new UixHonouredHook(BetterMods, UixPatchKind.Prefix, OpenTarget), hook);
    }

    [Fact]
    public void HonouredOpenHooks_BetterModsFootprint_LetsTheClassifierApply()
    {
        var patches = new[] { new UixForeignPatch(BetterMods, UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget) };

        UixCompatDecision without = UixCompatClassifier.Decide(UixCompatMode.Auto, patches);
        Assert.Equal(UixCompatOutcome.Yielded, without.Outcome);
        Assert.Equal(BetterMods, without.Owner);

        UixCompatDecision with = UixCompatClassifier.Decide(UixCompatMode.Auto, patches,
            honoured: UixForeignSettingsTabs.HonouredOpenHooks(BetterModsFootprint, OpenTarget));
        Assert.Same(UixCompatDecision.Applied, with);
    }

    [Fact]
    public void HonouredOpenHooks_VoidPrefixPlusTranspiler_ClassifierStillYieldsOnTheTranspiler()
    {
        var hooks = new[]
        {
            H("m", "ComposerHeader", UixPatchKind.Postfix),
            H("m", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("m", "OpenSettingsMenu", UixPatchKind.Transpiler),
        };
        var patches = new[]
        {
            new UixForeignPatch("m", UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget),
            new UixForeignPatch("m", UixPatchKind.Transpiler, UixTargetRole.Compose, OpenTarget),
        };

        IReadOnlyList<UixHonouredHook> honoured = UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget);
        Assert.Equal(new UixHonouredHook("m", UixPatchKind.Prefix, OpenTarget), Assert.Single(honoured));

        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: honoured);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("m", d.Owner);
    }

    [Fact]
    public void HonouredOpenHooks_BoolPrefix_IsNotHonoured()
    {
        var hooks = new[] { H("m", "ComposerHeader", UixPatchKind.Postfix), H("m", "OpenSettingsMenu", UixPatchKind.Prefix) };

        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_OwnerWithAnyBoolPrefix_GetsNone_EitherOrder()
    {
        var voidFirst = new[]
        {
            H("m", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("m", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("m", "OpenSettingsMenu", UixPatchKind.Prefix),
        };

        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(voidFirst, OpenTarget));
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(Enumerable.Reverse(voidFirst), OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_BoolPrefixUnderOtherSpelling_StillExcludesTheOwner()
    {
        var hooks = new[]
        {
            H("BetterMods", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("bettermods", "ComposerHeader", UixPatchKind.Postfix),
            H(" bettermods ", "OpenSettingsMenu", UixPatchKind.Prefix),
        };

        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_OneOwnersBoolPrefix_DoesNotAffectAnother()
    {
        var hooks = new[]
        {
            H("bad", "OnSoundOptions", UixPatchKind.Postfix),
            H("bad", "OpenSettingsMenu", UixPatchKind.Prefix),
            H(BetterMods, "updateButtonBounds", UixPatchKind.Postfix),
            H(BetterMods, "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
        };

        UixHonouredHook hook = Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget));
        Assert.Equal(BetterMods, hook.Owner);
    }

    [Theory]
    [InlineData(UixPatchKind.Postfix)]
    [InlineData(UixPatchKind.Transpiler)]
    [InlineData(UixPatchKind.Finalizer)]
    [InlineData(UixPatchKind.EventHandler)]
    public void HonouredOpenHooks_NonPrefixKinds_AreNeverHonoured(UixPatchKind kind)
    {
        UixSettingsHook header = H("m", "ComposerHeader", UixPatchKind.Postfix);
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(new[] { header, H("m", "OpenSettingsMenu", kind, returnsVoid: true) }, OpenTarget));
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(new[] { header, H("m", "OpenSettingsMenu", kind) }, OpenTarget));
    }

    [Theory]
    [InlineData("ComposerHeader")]
    [InlineData("updateButtonBounds")]
    [InlineData("OnGraphicsOptions")]
    [InlineData("opensettingsmenu")]
    [InlineData(" OpenSettingsMenu")]
    [InlineData("GuiCompositeSettings.OpenSettingsMenu")]
    [InlineData("")]
    public void HonouredOpenHooks_OtherMethods_AreNeverHonoured(string method)
    {
        var hooks = new[] { H("m", "OnMouseOptions", UixPatchKind.Postfix), H("m", method, UixPatchKind.Prefix, returnsVoid: true) };

        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_BoolPrefixOnOtherMethod_DoesNotExcludeTheOwner()
    {
        var hooks = new[]
        {
            H("m", "ComposerHeader", UixPatchKind.Prefix),
            H("m", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
        };

        Assert.Equal("m", Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget)).Owner);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("betteruix.vanilla")]
    [InlineData("BetterUIX.Other")]
    public void HonouredOpenHooks_OwnAndBlankOwners_AreLeftOut(string? owner)
    {
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(new[]
        {
            H(owner, "ComposerHeader", UixPatchKind.Postfix),
            H(owner, "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
        }, OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_OnePerOwner_FirstSpellingTrimmed_Sorted()
    {
        var hooks = new[]
        {
            H(" zeta ", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("BetterMods", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("bettermods", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("Alpha", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("zeta", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H("ZETA", "ComposerHeader", UixPatchKind.Postfix),
            H("BETTERMODS", "ComposerHeader", UixPatchKind.Postfix),
            H("ALPHA", "OnGraphicsOptions", UixPatchKind.Postfix),
        };
        string[] expected = { "Alpha", "BetterMods", "zeta" };

        IReadOnlyList<UixHonouredHook> honoured = UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget);
        Assert.Equal(expected, honoured.Select(h => h.Owner));
        Assert.All(honoured, h => Assert.Equal(UixPatchKind.Prefix, h.Kind));
        Assert.All(honoured, h => Assert.Equal(OpenTarget, h.Target));

        Assert.Equal(new[] { "Alpha", "bettermods", "zeta" },
            UixForeignSettingsTabs.HonouredOpenHooks(Enumerable.Reverse(hooks), OpenTarget).Select(h => h.Owner));
    }

    [Fact]
    public void HonouredOpenHooks_VoidPrefixOnly_NoTabsOrRows_IsNotHonoured_ClassifierStillYields()
    {
        // Nothing for the Mod settings page to bridge: its void prefix stays a yield reason.
        var hooks = new[] { H("m", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true) };
        var patches = new[] { new UixForeignPatch("m", UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget) };

        IReadOnlyList<UixHonouredHook> honoured = UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget);
        Assert.Empty(honoured);
        Assert.Empty(UixForeignSettingsTabs.Sources(hooks));

        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: honoured);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("m", d.Owner);
    }

    [Fact]
    public void HonouredOpenHooks_VoidPrefixOnlyMod_NextToBetterMods_OnlyBetterModsHonoured()
    {
        var hooks = BetterModsFootprint.Append(H("other", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true)).ToArray();
        var patches = new[]
        {
            new UixForeignPatch(BetterMods, UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget),
            new UixForeignPatch("other", UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget),
        };

        IReadOnlyList<UixHonouredHook> honoured = UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget);
        Assert.Equal(BetterMods, Assert.Single(honoured).Owner);

        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: honoured);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("other", d.Owner);
    }

    [Fact]
    public void HonouredOpenHooks_BridgingHookUnderOtherSpelling_StillCounts()
    {
        var hooks = new[]
        {
            H("BetterMods", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
            H(" bettermods ", "ComposerHeader", UixPatchKind.Postfix),
        };

        Assert.Equal("BetterMods", Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget)).Owner);
    }

    [Fact]
    public void HonouredOpenHooks_DedicatedPageMod_WithPageRows_IsHonoured()
    {
        // Komet has its own BetterUIX page (dedicated: Sources(hooks, ["komet"]) leaves it out), yet it is still bridged.
        var hooks = new[]
        {
            H("komet", "OnGraphicsOptions", UixPatchKind.Postfix),
            H("komet", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
        };
        var patches = new[] { new UixForeignPatch("komet", UixPatchKind.Prefix, UixTargetRole.Compose, OpenTarget) };
        Assert.Empty(UixForeignSettingsTabs.Sources(hooks, new[] { "komet" }));

        IReadOnlyList<UixHonouredHook> honoured = UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget);
        Assert.Equal(new UixHonouredHook("komet", UixPatchKind.Prefix, OpenTarget), Assert.Single(honoured));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: honoured));
    }

    [Fact]
    public void HonouredOpenHooks_DedicatedPageSubId_WithPageRows_IsHonoured()
    {
        var hooks = new[]
        {
            H("komet.shaders", "OnGraphicsOptions", UixPatchKind.Transpiler),
            H("komet.shaders", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true),
        };

        Assert.Equal("komet.shaders", Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(hooks, OpenTarget)).Owner);
    }

    [Fact]
    public void HonouredOpenHooks_NullOrEmpty_AreEmpty()
    {
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(null, OpenTarget));
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(Array.Empty<UixSettingsHook>(), OpenTarget));
        Assert.Empty(UixForeignSettingsTabs.HonouredOpenHooks(new[] { default(UixSettingsHook) }, OpenTarget));
    }

    [Fact]
    public void HonouredOpenHooks_NullTarget_BecomesEmptyString()
    {
        UixHonouredHook hook = Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(BetterModsFootprint, null!));

        Assert.Equal("", hook.Target);
    }

    [Fact]
    public void HonouredOpenHooks_TargetPassedThroughVerbatim()
    {
        UixHonouredHook hook = Assert.Single(UixForeignSettingsTabs.HonouredOpenHooks(BetterModsFootprint, " X.Y "));

        Assert.Equal(" X.Y ", hook.Target);
    }

    // ---------- ModIdCandidates ----------

    [Theory]
    [InlineData("bettermods", new[] { "bettermods" })]
    [InlineData("  bettermods\t", new[] { "bettermods" })]
    [InlineData("komet", new[] { "komet" })]
    [InlineData("komet.shaders", new[] { "komet.shaders", "komet" })]
    [InlineData(" komet.shaders ", new[] { "komet.shaders", "komet" })]
    [InlineData("a.b.c", new[] { "a.b.c", "a" })]
    [InlineData("komet.", new[] { "komet.", "komet" })]
    [InlineData(".hidden", new[] { ".hidden" })]
    [InlineData(".", new[] { "." })]
    [InlineData("Komet.Shaders", new[] { "Komet.Shaders", "Komet" })]
    public void ModIdCandidates_IdThenFirstSegment(string owner, string[] expected)
    {
        Assert.Equal(expected, UixForeignSettingsTabs.ModIdCandidates(owner));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void ModIdCandidates_Blank_IsEmpty(string? owner)
    {
        Assert.Empty(UixForeignSettingsTabs.ModIdCandidates(owner));
    }

    // ---------- Records ----------

    [Fact]
    public void Source_AddsRows_FollowsPages()
    {
        Assert.False(new UixForeignSettingsSource("m", true, Array.Empty<string>()).AddsRows);
        Assert.True(new UixForeignSettingsSource("m", false, new[] { "graphics" }).AddsRows);
    }

    [Fact]
    public void SettingsHook_ReturnsVoid_DefaultsFalse()
    {
        var hook = new UixSettingsHook("m", "OpenSettingsMenu", UixPatchKind.Prefix);

        Assert.False(hook.ReturnsVoid);
        Assert.Equal(hook with { ReturnsVoid = true }, H("m", "OpenSettingsMenu", UixPatchKind.Prefix, returnsVoid: true));
    }
}
