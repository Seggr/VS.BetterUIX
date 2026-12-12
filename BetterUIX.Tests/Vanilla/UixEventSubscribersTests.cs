using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Handlers of a vanilla event by origin (Harmony-free part of the Gourmand 1.9.7 <c>ComposeExtraGuis</c> crash fix):
/// <see cref="UixEventSubscribers.Classify"/> (vanilla / own / foreign by assembly name), <see cref="UixEventSubscribers.Foreign"/>
/// and <see cref="UixEventSubscribers.ForeignHandlers"/> (yield-policy entries), <see cref="UixEventSubscriber.DisplayOwner"/> and
/// the Notification / Warning texts (<see cref="UixEventSubscribers.YieldMessage"/>, <see cref="UixEventSubscribers.FailureMessage"/>).
/// </summary>
public class UixEventSubscribersTests
{
    private const string ExtraGuis = "GuiDialogCharacter.ComposeExtraGuis";

    private static UixEventSubscriber S(string? assembly, string? owner = null, string handler = "N.T.M", UixSubscriberOrigin? origin = null)
        => new(assembly, owner, handler, origin);

    private static readonly Guid Mvid = new("0123456789abcdef0123456789abcdef");
    private static readonly string OwnId = UixEventSubscribers.Identity("BetterUIX, Version=1.0.3.0, Culture=neutral, PublicKeyToken=null", Mvid);

    // ---------- Classify ----------

    [Theory]
    [InlineData("VintagestoryAPI")]
    [InlineData("VintagestoryLib")]
    [InlineData("VSEssentials")]
    [InlineData("VSSurvivalMod")]
    [InlineData("VSCreativeMod")]
    public void Classify_VanillaAssemblies_AreVanilla(string name)
    {
        Assert.Equal(UixSubscriberOrigin.Vanilla, UixEventSubscribers.Classify(name));
    }

    [Theory]
    [InlineData("vintagestoryapi")]
    [InlineData("VINTAGESTORYLIB")]
    [InlineData("  VSEssentials  ")]
    [InlineData("\tvssurvivalmod\n")]
    [InlineData(" VsCreativeMod")]
    public void Classify_VanillaAssemblies_CaseInsensitive_Trimmed(string name)
    {
        Assert.Equal(UixSubscriberOrigin.Vanilla, UixEventSubscribers.Classify(name));
    }

    [Theory]
    [InlineData("BetterUIX")]
    [InlineData("BetterUIX.Controls")]
    [InlineData("betteruix")]
    [InlineData("BETTERUIX.CONTROLS")]
    [InlineData("  BetterUIX ")]
    [InlineData("\tBetterUIX.Controls\r\n")]
    public void Classify_ByNameOnly_OwnNames_AreForeign_NeverOwn(string name)
    {
        // A name alone never makes a handler own (another mod may embed or fork an assembly of that name).
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(name));
    }

    [Fact]
    public void Classify_ByNameOnly_NeverReturnsOwn()
    {
        foreach (string? name in UixEventSubscribers.OwnAssemblies.Concat(UixEventSubscribers.VanillaAssemblies).Append(null).Append("x"))
        {
            Assert.NotEqual(UixSubscriberOrigin.Own, UixEventSubscribers.Classify(name));
        }
    }

    // ---------- Identity ----------

    [Fact]
    public void Identity_IsTrimmedFullName_Hash_MvidInNFormat()
    {
        Assert.Equal("BetterUIX, Version=1.0.3.0#0123456789abcdef0123456789abcdef",
            UixEventSubscribers.Identity("  BetterUIX, Version=1.0.3.0\t", Mvid));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Identity_BlankFullName_IsEmptyBeforeTheHash(string? fullName)
    {
        Assert.Equal("#0123456789abcdef0123456789abcdef", UixEventSubscribers.Identity(fullName, Mvid));
    }

    [Fact]
    public void Identity_EmptyMvid_IsThirtyTwoZeros_DifferentMvidsDiffer()
    {
        Assert.Equal("A#" + new string('0', 32), UixEventSubscribers.Identity("A", Guid.Empty));
        Assert.NotEqual(UixEventSubscribers.Identity("A", Guid.NewGuid()), UixEventSubscribers.Identity("A", Guid.NewGuid()));
    }

    [Fact]
    public void Identity_OfARealAssembly_MatchesFullNameAndManifestMvid()
    {
        var asm = typeof(UixEventSubscribers).Assembly;
        Assert.Equal(asm.FullName + "#" + asm.ManifestModule.ModuleVersionId.ToString("N"),
            UixEventSubscribers.Identity(asm.FullName, asm.ManifestModule.ModuleVersionId));
    }

    // ---------- Classify(name, identity, ownIdentities) ----------

    [Theory]
    [InlineData("BetterUIX")]
    [InlineData("BetterUIX.Controls")]
    [InlineData("betteruix")]
    [InlineData("  BETTERUIX.controls ")]
    public void ClassifyIdentity_MatchingIdentity_OwnName_IsOwn(string name)
    {
        Assert.Equal(UixSubscriberOrigin.Own, UixEventSubscribers.Classify(name, OwnId, new[] { "other#1", OwnId }));
    }

    [Theory]
    [InlineData("Gourmand", UixSubscriberOrigin.Foreign)]
    [InlineData("BetterUIX.Tests", UixSubscriberOrigin.Foreign)]
    [InlineData("VSSurvivalMod", UixSubscriberOrigin.Vanilla)]
    [InlineData("VintagestoryAPI", UixSubscriberOrigin.Vanilla)]
    public void ClassifyIdentity_MatchingIdentity_OtherName_GoesByName(string name, UixSubscriberOrigin expected)
    {
        Assert.Equal(expected, UixEventSubscribers.Classify(name, OwnId, new[] { OwnId }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ClassifyIdentity_MatchingIdentity_BlankName_IsForeign(string? name)
    {
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(name, OwnId, new[] { OwnId }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("BetterUIX, Version=1.0.3.0, Culture=neutral, PublicKeyToken=null#fedcba9876543210fedcba9876543210")]
    [InlineData("BetterUIX, Version=1.0.3.0, Culture=neutral, PublicKeyToken=null")]
    public void ClassifyIdentity_OwnName_WrongOrBlankIdentity_IsForeign(string? identity)
    {
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", identity, new[] { OwnId }));
    }

    [Fact]
    public void ClassifyIdentity_IdentityMatch_IsOrdinal_CaseAndBlanksMatter()
    {
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", OwnId.ToUpperInvariant(), new[] { OwnId }));
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", " " + OwnId, new[] { OwnId }));
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", OwnId, new[] { OwnId + " " }));
    }

    [Fact]
    public void ClassifyIdentity_NullOrEmptyOwnIdentities_IsForeignForOwnNames()
    {
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", OwnId, null));
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", OwnId, Array.Empty<string>()));
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify("BetterUIX", OwnId, new string[] { null!, "", " " }));
    }

    [Theory]
    [InlineData("VintagestoryAPI")]
    [InlineData("VintagestoryLib")]
    [InlineData("VSEssentials")]
    [InlineData("VSSurvivalMod")]
    [InlineData("VSCreativeMod")]
    public void ClassifyIdentity_VanillaName_StaysVanilla_WhateverTheIdentity(string name)
    {
        Assert.Equal(UixSubscriberOrigin.Vanilla, UixEventSubscribers.Classify(name, OwnId, new[] { OwnId }));
        Assert.Equal(UixSubscriberOrigin.Vanilla, UixEventSubscribers.Classify(name, null, null));
        Assert.Equal(UixSubscriberOrigin.Vanilla, UixEventSubscribers.Classify(name, "x#1", Array.Empty<string>()));
    }

    // ---------- Combine ----------

    [Theory]
    [InlineData(UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Vanilla)]
    [InlineData(UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Own, UixSubscriberOrigin.Own)]
    [InlineData(UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Foreign)]
    [InlineData(UixSubscriberOrigin.Own, UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Own)]
    [InlineData(UixSubscriberOrigin.Own, UixSubscriberOrigin.Own, UixSubscriberOrigin.Own)]
    [InlineData(UixSubscriberOrigin.Own, UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Foreign)]
    [InlineData(UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Vanilla, UixSubscriberOrigin.Foreign)]
    [InlineData(UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Own, UixSubscriberOrigin.Foreign)]
    [InlineData(UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Foreign, UixSubscriberOrigin.Foreign)]
    public void Combine_AllNineCombinations(UixSubscriberOrigin method, UixSubscriberOrigin target, UixSubscriberOrigin expected)
    {
        Assert.Equal(expected, UixEventSubscribers.Combine(method, target));
    }

    // ---------- EffectiveOrigin ----------

    [Theory]
    [InlineData(UixSubscriberOrigin.Vanilla)]
    [InlineData(UixSubscriberOrigin.Own)]
    [InlineData(UixSubscriberOrigin.Foreign)]
    public void EffectiveOrigin_OriginSet_WinsOverTheName(UixSubscriberOrigin origin)
    {
        Assert.Equal(origin, S("Gourmand", origin: origin).EffectiveOrigin);
        Assert.Equal(origin, S("VSSurvivalMod", origin: origin).EffectiveOrigin);
        Assert.Equal(origin, S(null, origin: origin).EffectiveOrigin);
    }

    [Theory]
    [InlineData("VSSurvivalMod", UixSubscriberOrigin.Vanilla)]
    [InlineData(" vintagestorylib ", UixSubscriberOrigin.Vanilla)]
    [InlineData("BetterUIX", UixSubscriberOrigin.Foreign)]
    [InlineData("Gourmand", UixSubscriberOrigin.Foreign)]
    [InlineData(null, UixSubscriberOrigin.Foreign)]
    public void EffectiveOrigin_OriginNull_IsClassifyByName(string? assembly, UixSubscriberOrigin expected)
    {
        UixEventSubscriber s = S(assembly);
        Assert.Null(s.Origin);
        Assert.Equal(expected, s.EffectiveOrigin);
    }

    [Fact]
    public void Origin_IsOptionalFourthPositional_PartOfRecordEquality()
    {
        Assert.Equal(new UixEventSubscriber("A", "a", "H"), new UixEventSubscriber("A", "a", "H", null));
        Assert.NotEqual(new UixEventSubscriber("A", "a", "H"), new UixEventSubscriber("A", "a", "H", UixSubscriberOrigin.Foreign));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData("Gourmand")]
    [InlineData("BetterMods")]
    [InlineData("BetterUIX.Tests")]
    [InlineData("BetterUIXExtra")]
    [InlineData("VintagestoryAPI2")]
    [InlineData("VSSurvival")]
    [InlineData("Vintagestory")]
    [InlineData("0Harmony")]
    public void Classify_BlankOrUnknown_IsForeign(string? name)
    {
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(name));
    }

    [Fact]
    public void AssemblyLists_Contents()
    {
        Assert.Equal(new[] { "VintagestoryAPI", "VintagestoryLib", "VSEssentials", "VSSurvivalMod", "VSCreativeMod" },
            UixEventSubscribers.VanillaAssemblies);
        Assert.Equal(new[] { "BetterUIX", "BetterUIX.Controls" }, UixEventSubscribers.OwnAssemblies);
    }

    [Fact]
    public void AssemblyLists_AreReadOnly()
    {
        Assert.Throws<NotSupportedException>(() => ((IList<string>)UixEventSubscribers.VanillaAssemblies).Add("Gourmand"));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)UixEventSubscribers.OwnAssemblies).Add("Gourmand"));
    }

    [Fact]
    public void Classify_RealAssemblies_TestIsForeign_ControlsOwnOnlyWithItsIdentity()
    {
        // The real assembly names the mod reads from a handler's method (Module.Assembly.GetName().Name).
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(typeof(UixEventSubscribersTests).Assembly.GetName().Name));
        var controls = typeof(UixEventSubscribers).Assembly;
        string controlsId = UixEventSubscribers.Identity(controls.FullName, controls.ManifestModule.ModuleVersionId);
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(controls.GetName().Name));
        Assert.Equal(UixSubscriberOrigin.Own, UixEventSubscribers.Classify(controls.GetName().Name, controlsId, new[] { controlsId }));
        var tests = typeof(UixEventSubscribersTests).Assembly;
        string testsId = UixEventSubscribers.Identity(tests.FullName, tests.ManifestModule.ModuleVersionId);
        Assert.Equal(UixSubscriberOrigin.Foreign, UixEventSubscribers.Classify(controls.GetName().Name, testsId, new[] { controlsId }));
        Assert.Equal(UixSubscriberOrigin.Vanilla,
            UixEventSubscribers.Classify(typeof(Vintagestory.API.Client.GuiDialog).Assembly.GetName().Name));
    }

    // ---------- DisplayOwner ----------

    [Fact]
    public void DisplayOwner_PrefersModId_Trimmed()
    {
        Assert.Equal("gourmand", S("Gourmand", "  gourmand ").DisplayOwner);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DisplayOwner_BlankModId_FallsBackToAssembly_Trimmed(string? owner)
    {
        Assert.Equal("Gourmand", S(" Gourmand\t", owner).DisplayOwner);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("  ", "\t")]
    [InlineData(null, " ")]
    public void DisplayOwner_NoModIdNoAssembly_IsUnknownOwner(string? assembly, string? owner)
    {
        Assert.Equal(UixBypassedHooks.UnknownOwner, S(assembly, owner).DisplayOwner);
        Assert.Equal("(unknown owner)", S(assembly, owner).DisplayOwner);
    }

    // ---------- Foreign ----------

    [Fact]
    public void Foreign_KeepsInputOrder_SkipsNullsVanillaAndOwn()
    {
        UixEventSubscriber a = S("ModA", "a"), b = S(null, null, "dyn"), c = S("ModC", "c");
        UixEventSubscriber?[] input =
        {
            null, S("VSSurvivalMod", "survival"), c, S("BetterUIX", "betteruix", origin: UixSubscriberOrigin.Own), null, a,
            S("VintagestoryLib"), b, S("BetterUIX.Controls", origin: UixSubscriberOrigin.Own),
        };
        Assert.Equal(new[] { c, a, b }, UixEventSubscribers.Foreign(input));
    }

    [Fact]
    public void Foreign_UsesEffectiveOrigin()
    {
        UixEventSubscriber ownNameNoOrigin = S("BetterUIX", "betteruix");
        UixEventSubscriber vanillaNameForeignTarget = S("VSSurvivalMod", "survival", origin: UixSubscriberOrigin.Foreign);
        UixEventSubscriber foreignNameMarkedVanilla = S("Gourmand", "gourmand", origin: UixSubscriberOrigin.Vanilla);
        UixEventSubscriber foreignNameMarkedOwn = S("Gourmand", "gourmand", origin: UixSubscriberOrigin.Own);
        Assert.Equal(new[] { ownNameNoOrigin, vanillaNameForeignTarget },
            UixEventSubscribers.Foreign(new[] { ownNameNoOrigin, vanillaNameForeignTarget, foreignNameMarkedVanilla, foreignNameMarkedOwn }));
    }

    [Fact]
    public void Foreign_NullOrEmpty_IsEmpty()
    {
        Assert.Empty(UixEventSubscribers.Foreign(null));
        Assert.Empty(UixEventSubscribers.Foreign(Array.Empty<UixEventSubscriber?>()));
        Assert.Empty(UixEventSubscribers.Foreign(new UixEventSubscriber?[] { null, null }));
    }

    [Fact]
    public void Foreign_DuplicatesAreKept()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand");
        Assert.Equal(2, UixEventSubscribers.Foreign(new[] { g, g }).Count);
    }

    [Theory]
    [InlineData("gourmand")]
    [InlineData("GOURMAND")]
    [InlineData("  Gourmand\t")]
    public void Foreign_IgnoreList_CaseInsensitive_Trimmed(string ignore)
    {
        UixEventSubscriber g = S("Gourmand", "gourmand"), other = S("Other", "other");
        Assert.Equal(new[] { other }, UixEventSubscribers.Foreign(new[] { g, other }, new[] { ignore }));
    }

    [Fact]
    public void Foreign_IgnoreList_MatchesDisplayOwner_AssemblyAndUnknownFallbacks()
    {
        UixEventSubscriber byAssembly = S("SomeMod"), unknown = S(null), byId = S("SomeMod", "some.id");
        Assert.Equal(new[] { byId }, UixEventSubscribers.Foreign(new[] { byAssembly, byId }, new[] { "somemod" }));
        Assert.Empty(UixEventSubscribers.Foreign(new[] { unknown }, new[] { UixBypassedHooks.UnknownOwner }));
        // The assembly name does not ignore a subscriber that has a mod id (the id is what is reported).
        Assert.Equal(new[] { byId }, UixEventSubscribers.Foreign(new[] { byId }, new[] { "SomeMod" }));
    }

    [Fact]
    public void Foreign_BlankIgnoreEntries_AreHarmless()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand"), unknown = S(null);
        Assert.Equal(new[] { g, unknown }, UixEventSubscribers.Foreign(new[] { g, unknown }, new[] { "", "  ", null!, "\t" }));
        Assert.Equal(new[] { g }, UixEventSubscribers.Foreign(new[] { g }, null));
    }

    // ---------- ForeignHandlers ----------

    [Fact]
    public void ForeignHandlers_AreEventHandlerComposeEntries_NamedByDisplayOwner_InInputOrder()
    {
        UixEventSubscriber?[] input =
        {
            S("VSSurvivalMod", "survival"), S("Gourmand", "gourmand", "Gourmand.Gui.PlayerStatsDialog.Compose"), null,
            S("NoIdMod", null), S("BetterUIX", "betteruix", origin: UixSubscriberOrigin.Own), S(null, null),
        };
        IReadOnlyList<UixForeignPatch> entries = UixEventSubscribers.ForeignHandlers(input, ExtraGuis);
        Assert.Equal(new[]
        {
            new UixForeignPatch("gourmand", UixPatchKind.EventHandler, UixTargetRole.Compose, ExtraGuis),
            new UixForeignPatch("NoIdMod", UixPatchKind.EventHandler, UixTargetRole.Compose, ExtraGuis),
            new UixForeignPatch(UixBypassedHooks.UnknownOwner, UixPatchKind.EventHandler, UixTargetRole.Compose, ExtraGuis),
        }, entries);
    }

    [Fact]
    public void ForeignHandlers_NullOrOnlyVanilla_IsEmpty()
    {
        Assert.Empty(UixEventSubscribers.ForeignHandlers(null, ExtraGuis));
        Assert.Empty(UixEventSubscribers.ForeignHandlers(new[] { S("VSEssentials"), S("BetterUIX", origin: UixSubscriberOrigin.Own) }, ExtraGuis));
    }

    // ---------- YieldMessage ----------

    [Fact]
    public void YieldMessage_WithoutForceHint()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand", "Gourmand.Gui.PlayerStatsDialog.Compose");
        Assert.Equal("[BetterUIX] 'gourmand' handles GuiDialogCharacter.ComposeExtraGuis (Gourmand.Gui.PlayerStatsDialog.Compose) and "
            + "expects the vanilla window there; BetterUIX's stats drawer keeps the vanilla window while it is subscribed.",
            UixEventSubscribers.YieldMessage("BetterUIX's stats drawer", ExtraGuis, g));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void YieldMessage_BlankForceHint_IsOmitted(string? force)
    {
        UixEventSubscriber g = S("Gourmand", "gourmand", "H");
        Assert.Equal(UixEventSubscribers.YieldMessage("F", ExtraGuis, g), UixEventSubscribers.YieldMessage("F", ExtraGuis, g, force));
        Assert.EndsWith("F keeps the vanilla window while it is subscribed.", UixEventSubscribers.YieldMessage("F", ExtraGuis, g, force));
    }

    [Fact]
    public void YieldMessage_WithForceHint_TrimmedAndOneTrailingDot()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand", "H");
        string text = UixEventSubscribers.YieldMessage("  the drawer.  ", ExtraGuis, g, "  Set X to Force to use the drawer anyway... ");
        Assert.Equal("[BetterUIX] 'gourmand' handles GuiDialogCharacter.ComposeExtraGuis (H) and expects the vanilla window there; "
            + "the drawer keeps the vanilla window while it is subscribed. Set X to Force to use the drawer anyway.", text);
    }

    [Fact]
    public void YieldMessage_UsesDisplayOwnerFallbacks()
    {
        Assert.StartsWith("[BetterUIX] 'NoIdMod' handles", UixEventSubscribers.YieldMessage("F", ExtraGuis, S("NoIdMod")));
        Assert.StartsWith("[BetterUIX] '(unknown owner)' handles", UixEventSubscribers.YieldMessage("F", ExtraGuis, S(null)));
    }

    [Fact]
    public void YieldMessage_NullFeature_IsTolerated()
    {
        Assert.Contains("there;  keeps the vanilla window", UixEventSubscribers.YieldMessage(null!, ExtraGuis, S("M", "m")));
    }

    [Fact]
    public void YieldMessage_NullSubscriber_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixEventSubscribers.YieldMessage("F", ExtraGuis, null!));
    }

    // ---------- FailureMessage ----------

    [Fact]
    public void FailureMessage_WithoutFallback()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand", "Gourmand.Gui.PlayerStatsDialog.Compose");
        Assert.Equal("[BetterUIX] The GuiDialogCharacter.ComposeExtraGuis handler of 'gourmand' (Gourmand.Gui.PlayerStatsDialog.Compose) "
            + "threw; BetterUIX caught it so the game keeps running: System.NullReferenceException: boom",
            UixEventSubscribers.FailureMessage(ExtraGuis, g, "  System.NullReferenceException: boom \n", fallingBack: false));
    }

    [Fact]
    public void FailureMessage_WithFallback_AppendsThePrecautionSentence()
    {
        UixEventSubscriber g = S("Gourmand", "gourmand", "H");
        string text = UixEventSubscribers.FailureMessage(ExtraGuis, g, "err", fallingBack: true);
        Assert.Equal("[BetterUIX] The GuiDialogCharacter.ComposeExtraGuis handler of 'gourmand' (H) threw; BetterUIX caught it so the "
            + "game keeps running: err As a precaution, the character window's stats panel is switched to the vanilla window for this "
            + "session (the window is recomposed once).", text);
        Assert.DoesNotContain("precaution", UixEventSubscribers.FailureMessage(ExtraGuis, g, "err", fallingBack: false));
        Assert.DoesNotContain("recomposed", UixEventSubscribers.FailureMessage(ExtraGuis, g, "err", fallingBack: false));
    }

    [Fact]
    public void FailureMessage_NullError_IsEmpty_UnknownOwner()
    {
        Assert.Equal("[BetterUIX] The E handler of '(unknown owner)' (H) threw; BetterUIX caught it so the game keeps running: ",
            UixEventSubscribers.FailureMessage("E", S(null, null, "H"), null!, fallingBack: false));
    }

    [Fact]
    public void FailureMessage_NullSubscriber_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixEventSubscribers.FailureMessage(ExtraGuis, null!, "err", false));
    }
}
