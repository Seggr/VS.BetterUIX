using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Yield-mode logic (Harmony-free): <see cref="UixCompatClassifier"/> (decide apply / yield / disabled from foreign patches, mode,
/// ignored owners and incompatible-mod hits), <see cref="UixCompatDecision"/> (report text), <see cref="UixCompatFeatures"/> (ids,
/// switch keys, default incompatible mods) and <see cref="UixStaticValueOwnership"/> (per-static ownership checks).
/// </summary>
public class UixCompatTests
{
    private static UixForeignPatch P(string owner, UixPatchKind kind, UixTargetRole role = UixTargetRole.Compose, string target = "T.M")
        => new(owner, kind, role, target);

    private static readonly UixForeignPatch ForeignPrefix = P("other.mod", UixPatchKind.Prefix);

    // ---------- Decide: modes ----------

    [Fact]
    public void Decide_Off_IsDisabled_EvenWithoutPatches()
    {
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, null));
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, Array.Empty<UixForeignPatch>()));
    }

    [Fact]
    public void Decide_Off_IsDisabled_WithConflictsAndIncompatibleHits()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Off, new[] { ForeignPrefix }, null, new[] { "fancyhud" });
        Assert.Equal(UixCompatOutcome.Disabled, d.Outcome);
    }

    [Fact]
    public void Decide_Force_AppliesDespiteConflictsAndIncompatibleHits()
    {
        UixForeignPatch[] patches =
        {
            P("a", UixPatchKind.Prefix), P("b", UixPatchKind.Transpiler), P("c", UixPatchKind.Postfix, UixTargetRole.Compose),
        };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Force, patches, null, new[] { "fancyhud" });
        Assert.Same(UixCompatDecision.Applied, d);
        Assert.False(d.KeepsVanilla);
    }

    // ---------- Decide: incompatible mods ----------

    [Fact]
    public void Decide_IncompatibleHit_YieldsToThatMod()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, new[] { "fancyhud" });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("fancyhud", d.Owner);
        Assert.Contains("fancyhud", d.Reason);
        Assert.Contains("IncompatibleMods", d.Reason);
        Assert.True(d.KeepsVanilla);
    }

    [Fact]
    public void Decide_IncompatibleHit_IsTrimmed_FirstNonBlankWins()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, new[] { "", "   ", null!, "  first ", "second" });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("first", d.Owner);
        Assert.Equal("mod 'first' is enabled (listed in IncompatibleMods)", d.Reason);
    }

    [Fact]
    public void Decide_OnlyBlankIncompatibleHits_AreIgnored()
    {
        Assert.Same(UixCompatDecision.Applied,
            UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, new[] { "", " ", "\t", null! }));
    }

    [Fact]
    public void Decide_IncompatibleHit_TakesPrecedenceOverPatchConflict()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { ForeignPrefix }, null, new[] { "modx" });
        Assert.Equal("modx", d.Owner);
    }

    // ---------- Decide: patch kinds and roles ----------

    [Theory]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Compose)]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Render)]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Other)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Compose)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Render)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Other)]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Compose)]
    public void Decide_ConflictingPatch_Yields(UixPatchKind kind, UixTargetRole role)
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("other.mod", kind, role) });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("other.mod", d.Owner);
    }

    [Theory]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Render)]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Other)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Compose)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Render)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Other)]
    public void Decide_CoexistingPatch_Applies(UixPatchKind kind, UixTargetRole role)
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("other.mod", kind, role) }));
    }

    [Theory]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Compose, true)]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Render, true)]
    [InlineData(UixPatchKind.Prefix, UixTargetRole.Other, true)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Compose, true)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Render, true)]
    [InlineData(UixPatchKind.Transpiler, UixTargetRole.Other, true)]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Compose, true)]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Render, false)]
    [InlineData(UixPatchKind.Postfix, UixTargetRole.Other, false)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Compose, false)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Render, false)]
    [InlineData(UixPatchKind.Finalizer, UixTargetRole.Other, false)]
    [InlineData(UixPatchKind.EventHandler, UixTargetRole.Compose, true)]
    [InlineData(UixPatchKind.EventHandler, UixTargetRole.Render, false)]
    [InlineData(UixPatchKind.EventHandler, UixTargetRole.Other, false)]
    public void Conflicts_Matrix(UixPatchKind kind, UixTargetRole role, bool expected)
    {
        Assert.Equal(expected, UixCompatClassifier.Conflicts(P("x", kind, role)));
        // Ownership is not considered by Conflicts.
        Assert.Equal(expected, UixCompatClassifier.Conflicts(P(UixCompatClassifier.OwnHarmonyId, kind, role)));
    }

    // ---------- Skipped targets (a callee the replacement never calls, e.g. DrawSlotBackgrounds under RestyleSlotGrids) ----------

    private const string SkippedCallee = "GuiElementItemSlotGridBase.DrawSlotBackgrounds";

    [Fact]
    public void TargetRole_ExistingNumericValues_AreUnchanged_SkippedAppended()
    {
        Assert.Equal(0, (int)UixTargetRole.Compose);
        Assert.Equal(1, (int)UixTargetRole.Render);
        Assert.Equal(2, (int)UixTargetRole.Other);
        Assert.Equal(3, (int)UixTargetRole.Skipped);
        Assert.Equal(4, Enum.GetValues<UixTargetRole>().Length);
    }

    [Theory]
    [InlineData(UixPatchKind.Prefix)]
    [InlineData(UixPatchKind.Postfix)]
    [InlineData(UixPatchKind.Transpiler)]
    [InlineData(UixPatchKind.Finalizer)]
    public void Conflicts_SkippedTarget_EveryHarmonyKindConflicts(UixPatchKind kind)
    {
        Assert.True(UixCompatClassifier.Conflicts(P("x", kind, UixTargetRole.Skipped, SkippedCallee)));
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("other.mod", kind, UixTargetRole.Skipped, SkippedCallee) });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("other.mod", d.Owner);
    }

    [Theory]
    [InlineData(UixPatchKind.Postfix, false)]
    [InlineData(UixPatchKind.Finalizer, false)]
    [InlineData(UixPatchKind.Prefix, true)]
    [InlineData(UixPatchKind.Transpiler, true)]
    public void Conflicts_RenderTarget_Unchanged_BySkippedRole(UixPatchKind kind, bool expected)
    {
        Assert.Equal(expected, UixCompatClassifier.Conflicts(P("x", kind, UixTargetRole.Render)));
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("other.mod", kind, UixTargetRole.Render) });
        Assert.Equal(expected ? UixCompatOutcome.Yielded : UixCompatOutcome.Applied, d.Outcome);
    }

    [Fact]
    public void Decide_PostfixOnSkippedTarget_Yields_ReasonSaysDoesNotCall()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto,
            new[] { P("slotmod", UixPatchKind.Postfix, UixTargetRole.Skipped, SkippedCallee) });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("slotmod", d.Owner);
        Assert.Contains("does not call", d.Reason);
        Assert.Contains(SkippedCallee, d.Reason);
        Assert.StartsWith("postfix on ", d.Reason);
    }

    [Fact]
    public void Decide_SkippedTarget_ForceApplies_OffDisabled_IgnoredOwnerApplies()
    {
        UixForeignPatch[] patches = { P("slotmod", UixPatchKind.Finalizer, UixTargetRole.Skipped, SkippedCallee) };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Force, patches));
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, patches));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, new[] { "SLOTMOD" }));
    }

    // ---------- ConflictingPatches ----------

    [Fact]
    public void ConflictingPatches_NullInput_IsEmpty()
    {
        Assert.Empty(UixCompatClassifier.ConflictingPatches(null));
        Assert.Empty(UixCompatClassifier.ConflictingPatches(null, new[] { "x" }, new[] { new UixHonouredHook("x", UixPatchKind.Prefix, "T.M") }));
        Assert.Empty(UixCompatClassifier.ConflictingPatches(Array.Empty<UixForeignPatch>()));
    }

    [Fact]
    public void ConflictingPatches_AllConflictsAcrossOwners_InInputOrder()
    {
        UixForeignPatch[] patches =
        {
            P("a.mod", UixPatchKind.Prefix, UixTargetRole.Render, "R.Render"),
            P("b.mod", UixPatchKind.Postfix, UixTargetRole.Skipped, SkippedCallee),
            P("a.mod", UixPatchKind.Transpiler, UixTargetRole.Other, "O.M"),
            P("c.mod", UixPatchKind.Finalizer, UixTargetRole.Skipped, SkippedCallee),
        };
        IReadOnlyList<UixForeignPatch> conflicts = UixCompatClassifier.ConflictingPatches(patches);
        Assert.Equal(patches, conflicts);
    }

    [Fact]
    public void ConflictingPatches_DropsOwnBlankIgnoredHonouredAndCoexisting()
    {
        UixHonouredHook honoured = new("bridged.mod", UixPatchKind.Prefix, "R.Render");
        UixForeignPatch[] patches =
        {
            P(UixCompatClassifier.OwnHarmonyId, UixPatchKind.Prefix, UixTargetRole.Skipped),
            P(" BetterUIX.Vanilla ", UixPatchKind.Transpiler),
            P("", UixPatchKind.Prefix),
            P("   ", UixPatchKind.Prefix),
            P(null!, UixPatchKind.Prefix),
            P("Ignored.Mod", UixPatchKind.Prefix),
            P("bridged.mod", UixPatchKind.Prefix, UixTargetRole.Render, "R.Render"),
            P("render.mod", UixPatchKind.Postfix, UixTargetRole.Render),
            P("other.mod", UixPatchKind.Postfix, UixTargetRole.Other),
            P("final.mod", UixPatchKind.Finalizer, UixTargetRole.Compose),
            P("handler.mod", UixPatchKind.EventHandler, UixTargetRole.Render),
            P("kept.mod", UixPatchKind.Prefix, UixTargetRole.Render, "R.Render"),
            P("bridged.mod", UixPatchKind.Postfix, UixTargetRole.Skipped, SkippedCallee), // honoured only as a prefix on R.Render
        };
        IReadOnlyList<UixForeignPatch> conflicts = UixCompatClassifier.ConflictingPatches(patches, new[] { "  ignored.mod " }, new[] { honoured });
        Assert.Equal(new[] { "kept.mod", "bridged.mod" }, conflicts.Select(c => c.Owner));
        Assert.Equal(UixPatchKind.Postfix, conflicts[1].Kind);
        Assert.Equal(UixTargetRole.Skipped, conflicts[1].Role);
    }

    [Theory]
    [InlineData("ignored.mod")]
    [InlineData("IGNORED.MOD")]
    [InlineData("  Ignored.Mod\t")]
    public void ConflictingPatches_IgnoredOwners_CaseInsensitive(string ignore)
    {
        UixForeignPatch[] patches = { P("ignored.mod", UixPatchKind.Prefix), P("kept.mod", UixPatchKind.Prefix) };
        Assert.Equal(new[] { "kept.mod" }, UixCompatClassifier.ConflictingPatches(patches, new[] { ignore, "", null! }).Select(c => c.Owner));
    }

    [Fact]
    public void ConflictingPatches_TrimsOwners_KeepsKindRoleTarget()
    {
        UixForeignPatch patch = P("  spaced.mod \t", UixPatchKind.Finalizer, UixTargetRole.Skipped, SkippedCallee);
        UixForeignPatch only = Assert.Single(UixCompatClassifier.ConflictingPatches(new[] { patch }));
        Assert.Equal(new UixForeignPatch("spaced.mod", UixPatchKind.Finalizer, UixTargetRole.Skipped, SkippedCallee), only);
    }

    [Fact]
    public void ConflictingPatches_FirstEntryOwner_MatchesDecideOwner()
    {
        UixForeignPatch[] patches =
        {
            P(UixCompatClassifier.OwnHarmonyId, UixPatchKind.Prefix),
            P("ignored.mod", UixPatchKind.Prefix),
            P("render.mod", UixPatchKind.Postfix, UixTargetRole.Render),
            P("  first.mod ", UixPatchKind.Postfix, UixTargetRole.Skipped, SkippedCallee),
            P("second.mod", UixPatchKind.Prefix),
        };
        string[] ignore = { "ignored.mod" };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, ignore);
        IReadOnlyList<UixForeignPatch> conflicts = UixCompatClassifier.ConflictingPatches(patches, ignore);
        Assert.Equal(2, conflicts.Count);
        Assert.Equal(d.Owner, conflicts[0].Owner);
        Assert.Equal("first.mod", d.Owner);

        UixCompatDecision reversed = UixCompatClassifier.Decide(UixCompatMode.Auto, Enumerable.Reverse(patches), ignore);
        Assert.Equal("second.mod", reversed.Owner);
        Assert.Equal(reversed.Owner, UixCompatClassifier.ConflictingPatches(Enumerable.Reverse(patches), ignore)[0].Owner);
    }

    [Fact]
    public void ConflictingPatches_NoConflict_IsEmpty_WhenDecideApplies()
    {
        UixForeignPatch[] patches = { P("render.mod", UixPatchKind.Postfix, UixTargetRole.Render), P("f", UixPatchKind.Finalizer) };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches));
        Assert.Empty(UixCompatClassifier.ConflictingPatches(patches));
    }

    [Fact]
    public void Decide_Reason_NamesKindAndTarget()
    {
        Assert.Equal("prefix on GuiDialogX.ComposeDialog",
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("m", UixPatchKind.Prefix, UixTargetRole.Other, "GuiDialogX.ComposeDialog") }).Reason);
        Assert.Equal("transpiler on A.B",
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("m", UixPatchKind.Transpiler, UixTargetRole.Render, "A.B") }).Reason);
        Assert.Equal("postfix on A.B (a method BetterUIX replaces)",
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("m", UixPatchKind.Postfix, UixTargetRole.Compose, "A.B") }).Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Decide_Reason_BlankTarget_SaysTheTarget(string? target)
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("m", UixPatchKind.Prefix, UixTargetRole.Other, target!) });
        Assert.Equal("prefix on the target", d.Reason);
    }

    // ---------- Decide: owners ----------

    [Fact]
    public void Decide_OwnHarmonyId_IsSkipped()
    {
        Assert.Equal("betteruix.vanilla", UixCompatClassifier.OwnHarmonyId);
        UixForeignPatch[] own =
        {
            P(UixCompatClassifier.OwnHarmonyId, UixPatchKind.Prefix), P("  betteruix.vanilla  ", UixPatchKind.Transpiler),
        };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, own));
    }

    [Theory]
    [InlineData("BetterUIX.Vanilla")]
    [InlineData("BETTERUIX.VANILLA")]
    [InlineData("  BetterUix.vanilla ")]
    public void Decide_OwnHarmonyId_IsSkipped_CaseInsensitive(string owner)
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P(owner, UixPatchKind.Prefix) }));
        // A later foreign conflict still names its owner.
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P(owner, UixPatchKind.Prefix), ForeignPrefix });
        Assert.Equal("other.mod", d.Owner);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Decide_BlankOwner_IsSkipped(string? owner)
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P(owner!, UixPatchKind.Prefix) }));
    }

    [Theory]
    [InlineData("other.mod", "other.mod")]
    [InlineData("OTHER.MOD", "other.mod")]
    [InlineData("  Other.Mod ", "other.mod")]
    [InlineData("other.mod", "  other.MOD\t")]
    public void Decide_IgnoredOwner_IsSkipped_TrimmedCaseInsensitive(string ignore, string patchOwner)
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P(patchOwner, UixPatchKind.Prefix) }, new[] { ignore });
        Assert.Same(UixCompatDecision.Applied, d);
    }

    [Fact]
    public void Decide_BlankIgnoreEntries_AreHarmless()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { ForeignPrefix }, new[] { "", "  ", null! });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("other.mod", d.Owner);
    }

    [Fact]
    public void Decide_YieldedOwner_IsTrimmed()
    {
        Assert.Equal("other.mod", UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("  other.mod ", UixPatchKind.Prefix) }).Owner);
    }

    [Fact]
    public void Decide_FirstConflictInInputOrder_NamesOwner()
    {
        UixForeignPatch[] patches =
        {
            P(UixCompatClassifier.OwnHarmonyId, UixPatchKind.Prefix),
            P("ignored.mod", UixPatchKind.Prefix),
            P("", UixPatchKind.Prefix),
            P("render.mod", UixPatchKind.Postfix, UixTargetRole.Render),
            P("final.mod", UixPatchKind.Finalizer),
            P("second.mod", UixPatchKind.Transpiler, UixTargetRole.Other),
            P("third.mod", UixPatchKind.Prefix),
        };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, new[] { "ignored.mod" });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("second.mod", d.Owner);

        UixCompatDecision reversed = UixCompatClassifier.Decide(UixCompatMode.Auto, Enumerable.Reverse(patches), new[] { "ignored.mod" });
        Assert.Equal("third.mod", reversed.Owner);
    }

    [Fact]
    public void Decide_NullOrEmptyPatches_Applies()
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, null));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, Array.Empty<UixForeignPatch>()));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, null, null, Array.Empty<string>()));
    }

    // ---------- Decide: event handlers (UixPatchKind.EventHandler, UixEventSubscribers) ----------

    private const string ExtraGuis = "GuiDialogCharacter.ComposeExtraGuis";

    private static UixForeignPatch Handler(string owner, UixTargetRole role = UixTargetRole.Compose, string target = ExtraGuis)
        => P(owner, UixPatchKind.EventHandler, role, target);

    [Fact]
    public void PatchKind_ExistingNumericValues_AreUnchanged_EventHandlerAppended()
    {
        Assert.Equal(0, (int)UixPatchKind.Prefix);
        Assert.Equal(1, (int)UixPatchKind.Postfix);
        Assert.Equal(2, (int)UixPatchKind.Transpiler);
        Assert.Equal(3, (int)UixPatchKind.Finalizer);
        Assert.Equal(4, (int)UixPatchKind.EventHandler);
        Assert.Equal(5, Enum.GetValues<UixPatchKind>().Length);
    }

    [Fact]
    public void Decide_EventHandler_OnComposeTarget_Yields_WithReason()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { Handler("gourmand") });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("gourmand", d.Owner);
        Assert.Equal($"event handler on {ExtraGuis} (expects the vanilla result BetterUIX replaces)", d.Reason);
        Assert.True(d.KeepsVanilla);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Decide_EventHandler_Reason_BlankTarget_SaysTheTarget(string? target)
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { Handler("gourmand", UixTargetRole.Compose, target!) });
        Assert.Equal("event handler on the target (expects the vanilla result BetterUIX replaces)", d.Reason);
    }

    [Theory]
    [InlineData(UixTargetRole.Render)]
    [InlineData(UixTargetRole.Other)]
    public void Decide_EventHandler_OnRenderOrOther_Applies(UixTargetRole role)
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { Handler("gourmand", role) }));
    }

    [Fact]
    public void Decide_EventHandler_Force_StillApplies_Off_IsDisabled()
    {
        UixForeignPatch[] handlers = { Handler("gourmand") };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Force, handlers));
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, handlers));
    }

    [Theory]
    [InlineData("gourmand")]
    [InlineData("GOURMAND")]
    [InlineData("  Gourmand ")]
    public void Decide_EventHandler_IgnoredOwner_IsSkipped(string ignore)
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { Handler("gourmand") }, new[] { ignore }));
        // A later foreign handler still yields and names its owner.
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { Handler("gourmand"), Handler("other.mod") }, new[] { ignore });
        Assert.Equal("other.mod", d.Owner);
    }

    [Fact]
    public void Decide_EventHandlerEntries_FromForeignHandlers_YieldToTheFirstForeignOwner()
    {
        UixEventSubscriber[] subscribers =
        {
            new("VSSurvivalMod", "survival", "Vintagestory.GameContent.CharacterExtraDialogs.Dlg_ComposeExtraGuis"),
            new("BetterUIX", "betteruix", "BetterUIX.Vanilla.X.Y", UixSubscriberOrigin.Own),
            new("Gourmand", "gourmand", "Gourmand.Gui.PlayerStatsDialog.Compose"),
        };
        IReadOnlyList<UixForeignPatch> entries = UixEventSubscribers.ForeignHandlers(subscribers, ExtraGuis);
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, entries);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("gourmand", d.Owner);
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, entries, new[] { "gourmand" }));
    }

    // ---------- TryParseMode ----------

    [Theory]
    [InlineData("auto", UixCompatMode.Auto)]
    [InlineData("Auto", UixCompatMode.Auto)]
    [InlineData("AUTO", UixCompatMode.Auto)]
    [InlineData("force", UixCompatMode.Force)]
    [InlineData("Force", UixCompatMode.Force)]
    [InlineData(" FoRcE ", UixCompatMode.Force)]
    [InlineData("off", UixCompatMode.Off)]
    [InlineData("OFF", UixCompatMode.Off)]
    [InlineData("\toff\n", UixCompatMode.Off)]
    public void TryParseMode_Valid(string text, UixCompatMode expected)
    {
        Assert.True(UixCompatClassifier.TryParseMode(text, out UixCompatMode mode));
        Assert.Equal(expected, mode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("on")]
    [InlineData("forced")]
    [InlineData("disabled")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("au to")]
    public void TryParseMode_Invalid_FalseAndAuto(string? text)
    {
        Assert.False(UixCompatClassifier.TryParseMode(text, out UixCompatMode mode));
        Assert.Equal(UixCompatMode.Auto, mode);
    }

    // ---------- UixCompatDecision ----------

    [Fact]
    public void Decision_Applied()
    {
        UixCompatDecision d = UixCompatDecision.Applied;
        Assert.Equal(UixCompatOutcome.Applied, d.Outcome);
        Assert.Null(d.Owner);
        Assert.Equal("", d.Reason);
        Assert.False(d.KeepsVanilla);
        Assert.Equal("applied", d.Describe());
        Assert.Equal("ReplaceHotbar: applied", d.Line("ReplaceHotbar"));
    }

    [Fact]
    public void Decision_Disabled()
    {
        UixCompatDecision d = UixCompatDecision.Disabled;
        Assert.Equal(UixCompatOutcome.Disabled, d.Outcome);
        Assert.True(d.KeepsVanilla);
        Assert.Equal("disabled", d.Describe());
        Assert.Equal("RestyleInsets: disabled", d.Line("RestyleInsets"));
    }

    [Fact]
    public void Decision_Yield_WithAndWithoutReason()
    {
        UixCompatDecision withReason = UixCompatDecision.Yield("fancyhud", "prefix on A.B");
        Assert.Equal(UixCompatOutcome.Yielded, withReason.Outcome);
        Assert.Equal("fancyhud", withReason.Owner);
        Assert.True(withReason.KeepsVanilla);
        Assert.Equal("yielded to fancyhud: prefix on A.B", withReason.Describe());
        Assert.Equal("RestyleBlockInfoHud: yielded to fancyhud: prefix on A.B", withReason.Line("RestyleBlockInfoHud"));

        Assert.Equal("yielded to fancyhud", UixCompatDecision.Yield("fancyhud", "").Describe());
        UixCompatDecision nullReason = UixCompatDecision.Yield("fancyhud", null!);
        Assert.Equal("", nullReason.Reason);
        Assert.Equal("yielded to fancyhud", nullReason.Describe());
    }

    [Fact]
    public void Decision_NoOp_WithAndWithoutReason()
    {
        UixCompatDecision withReason = UixCompatDecision.NoOp("target missing");
        Assert.Equal(UixCompatOutcome.NoOp, withReason.Outcome);
        Assert.Null(withReason.Owner);
        Assert.True(withReason.KeepsVanilla);
        Assert.Equal("no-op: target missing", withReason.Describe());
        Assert.Equal("ReplaceHotbar: no-op: target missing", withReason.Line("ReplaceHotbar"));

        Assert.Equal("no-op", UixCompatDecision.NoOp("").Describe());
        UixCompatDecision nullReason = UixCompatDecision.NoOp(null!);
        Assert.Equal("", nullReason.Reason);
        Assert.Equal("no-op", nullReason.Describe());
    }

    [Fact]
    public void Decision_RecordEquality()
    {
        Assert.Equal(UixCompatDecision.Yield("a", "r"), UixCompatDecision.Yield("a", "r"));
        Assert.NotEqual(UixCompatDecision.Yield("a", "r"), UixCompatDecision.Yield("b", "r"));
        Assert.Equal(UixCompatDecision.Applied, new UixCompatDecision(UixCompatOutcome.Applied, null, ""));
    }

    // ---------- UixCompatFeatures ----------

    [Fact]
    public void Features_All_UniqueCaseInsensitive_AndNonBlank()
    {
        IReadOnlyList<string> all = UixCompatFeatures.All;
        Assert.Equal(66, all.Count);
        Assert.All(all, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        Assert.Equal(all.Count, all.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(UixCompatFeatures.GuiStyleBridge, all);
        Assert.Equal(UixCompatFeatures.GuiStyleBridge, all[^1]);
    }

    [Fact]
    public void Features_RestyleSlotGrids_InAll_OwnSwitch_CaseInsensitive()
    {
        Assert.Equal("RestyleSlotGrids", UixCompatFeatures.RestyleSlotGrids);
        Assert.Equal(UixVanillaUiConfigJson.RestyleSlotGridsKey, UixCompatFeatures.RestyleSlotGrids);
        Assert.Equal(1, UixCompatFeatures.All.Count(id => id == UixCompatFeatures.RestyleSlotGrids));
        Assert.Equal(UixCompatFeatures.RestyleSlotGrids, UixCompatFeatures.Canonical("restyleslotgrids"));
        Assert.True(UixCompatFeatures.IsKnown("RESTYLESLOTGRIDS"));
        Assert.Equal(UixCompatFeatures.RestyleSlotGrids, UixCompatFeatures.ConfigKeyOf(UixCompatFeatures.RestyleSlotGrids));
        Assert.Contains(UixCompatFeatures.RestyleSlotGrids, UixVanillaUiConfigJson.RestyleKeys);
    }

    [Fact]
    public void Features_All_IsReadOnly()
    {
        Assert.Throws<NotSupportedException>(() => ((IList<string>)UixCompatFeatures.All)[0] = "x");
    }

    [Theory]
    [InlineData("ReplaceHotbar", "ReplaceHotbar")]
    [InlineData("replacehotbar", "ReplaceHotbar")]
    [InlineData("REPLACEQUERNDIALOG", "ReplaceQuernDialog")]
    [InlineData("  RestyleInteractionHelp ", "RestyleInteractionHelp")]
    [InlineData("guistylebridge", "GuiStyleBridge")]
    public void Features_Canonical_CaseInsensitive(string input, string expected)
    {
        Assert.Equal(expected, UixCompatFeatures.Canonical(input));
        Assert.True(UixCompatFeatures.IsKnown(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ReplaceHotbars")]
    [InlineData("ReplaceMachineDialogs")] // a switch key, not a feature id (its pieces are quern / barrel / firepit)
    [InlineData("Replace Hotbar")]
    public void Features_Canonical_UnknownOrBlank_IsNull(string? input)
    {
        Assert.Null(UixCompatFeatures.Canonical(input));
        Assert.False(UixCompatFeatures.IsKnown(input));
    }

    [Fact]
    public void Features_Canonical_EveryIdMapsToItself()
    {
        foreach (string id in UixCompatFeatures.All)
        {
            Assert.Equal(id, UixCompatFeatures.Canonical(id));
            Assert.Equal(id, UixCompatFeatures.Canonical(id.ToLowerInvariant()));
            Assert.Equal(id, UixCompatFeatures.Canonical(id.ToUpperInvariant()));
        }
    }

    [Fact]
    public void Features_CanonicalModeKey_EveryFeatureId_CaseInsensitive()
    {
        foreach (string id in UixCompatFeatures.All)
        {
            Assert.Equal(id, UixCompatFeatures.CanonicalModeKey(id));
            Assert.Equal(id, UixCompatFeatures.CanonicalModeKey(id.ToLowerInvariant()));
            Assert.Equal(id, UixCompatFeatures.CanonicalModeKey(" " + id.ToUpperInvariant() + " "));
        }
    }

    [Theory]
    [InlineData("ReplaceContainerDialog", "ReplaceContainerDialog")]
    [InlineData("replacecontainerdialog", "ReplaceContainerDialog")]
    [InlineData("ReplaceMachineDialogs", "ReplaceMachineDialogs")]
    [InlineData("replacemachinedialogs", "ReplaceMachineDialogs")]
    [InlineData("  REPLACEMACHINEDIALOGS\t", "ReplaceMachineDialogs")]
    [InlineData("RestyleKeyHints", "RestyleKeyHints")]
    [InlineData("restylekeyhints", "RestyleKeyHints")]
    public void Features_CanonicalModeKey_ParentSwitchKeys_DeclaredSpelling(string input, string expected)
    {
        Assert.Equal(expected, UixCompatFeatures.CanonicalModeKey(input));
    }

    [Fact]
    public void Features_CanonicalModeKey_ReplaceMachineDialogs_IsModeKeyOnly_NotAFeature()
    {
        Assert.Equal(UixVanillaUiConfigJson.ReplaceMachineDialogsKey, UixCompatFeatures.CanonicalModeKey("ReplaceMachineDialogs"));
        Assert.Null(UixCompatFeatures.Canonical("ReplaceMachineDialogs"));
        Assert.DoesNotContain("ReplaceMachineDialogs", UixCompatFeatures.All);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Bogus")]
    [InlineData("ReplaceMachineDialog")]
    [InlineData("RestyleSwitches")] // a switch key that is neither a feature nor a parent of one
    [InlineData("Replace MachineDialogs")]
    public void Features_CanonicalModeKey_UnknownOrBlank_IsNull(string? input)
    {
        Assert.Null(UixCompatFeatures.CanonicalModeKey(input));
    }

    [Theory]
    [InlineData(UixCompatFeatures.ReplaceCreatureContents, UixVanillaUiConfigJson.ReplaceContainerDialogKey)]
    [InlineData(UixCompatFeatures.ReplaceQuernDialog, UixVanillaUiConfigJson.ReplaceMachineDialogsKey)]
    [InlineData(UixCompatFeatures.ReplaceBarrelDialog, UixVanillaUiConfigJson.ReplaceMachineDialogsKey)]
    [InlineData(UixCompatFeatures.ReplaceFirepitDialog, UixVanillaUiConfigJson.ReplaceMachineDialogsKey)]
    [InlineData(UixCompatFeatures.RestyleInteractionHelp, UixVanillaUiConfigJson.RestyleKeyHintsKey)]
    [InlineData(UixCompatFeatures.ReplaceHotbar, UixVanillaUiConfigJson.ReplaceHotbarKey)]
    [InlineData(UixCompatFeatures.ReplaceContainerDialog, UixVanillaUiConfigJson.ReplaceContainerDialogKey)]
    [InlineData(UixCompatFeatures.RestyleKeyHints, UixVanillaUiConfigJson.RestyleKeyHintsKey)]
    [InlineData(UixCompatFeatures.RestyleBlockInfoHud, UixVanillaUiConfigJson.RestyleBlockInfoHudKey)]
    public void Features_ConfigKeyOf(string feature, string expectedKey)
    {
        Assert.Equal(expectedKey, UixCompatFeatures.ConfigKeyOf(feature));
    }

    [Fact]
    public void Features_ConfigKeyOf_GuiStyleBridge_IsNull()
    {
        Assert.Null(UixCompatFeatures.ConfigKeyOf(UixCompatFeatures.GuiStyleBridge));
    }

    /// <summary>The mixing bowl conversion (A Culinary Artillery) is a compat feature switched by its own config key, listed before the crafting batch.</summary>
    [Fact]
    public void Features_ReplaceMixingBowlDialog_ConfigKeyIsItsSwitch()
    {
        Assert.Equal("ReplaceMixingBowlDialog", UixCompatFeatures.ReplaceMixingBowlDialog);
        Assert.Equal(UixVanillaUiConfigJson.ReplaceMixingBowlDialogKey, UixCompatFeatures.ConfigKeyOf(UixCompatFeatures.ReplaceMixingBowlDialog));
        Assert.Contains(UixCompatFeatures.ReplaceMixingBowlDialog, UixCompatFeatures.All);
        Assert.True(UixCompatFeatures.IsKnown("replacemixingbowldialog"));
        int i = UixCompatFeatures.All.ToList().IndexOf(UixCompatFeatures.ReplaceMixingBowlDialog);
        Assert.Equal(UixCompatFeatures.ReplaceJsonDialogs, UixCompatFeatures.All[i - 1]);
        Assert.Equal(UixCompatFeatures.CoalesceCraftingGridMatching, UixCompatFeatures.All[i + 1]);
    }

    [Fact]
    public void Features_ConfigKeyOf_EveryKey_IsABoolSwitchOfTheConfig()
    {
        var switchKeys = UixVanillaUiConfigJson.Keys
            .Concat(UixVanillaUiConfigJson.RestyleKeys)
            .Concat(UixVanillaUiConfigJson.HudKeys)
            .Concat(UixVanillaUiConfigJson.ModApiKeys)
            .Concat(UixVanillaUiConfigJson.ModWorkaroundKeys) // ReplaceMixingBowlDialog: another mod's window
            .Concat(UixVanillaUiConfigJson.MainMenuBackgroundKeys)
            .Concat(UixVanillaUiConfigJson.VanillaFixKeys)
            .ToHashSet(StringComparer.Ordinal);
        foreach (string feature in UixCompatFeatures.All)
        {
            string? key = UixCompatFeatures.ConfigKeyOf(feature);
            if (key is null)
            {
                Assert.Equal(UixCompatFeatures.GuiStyleBridge, feature);
                continue;
            }
            Assert.True(switchKeys.Contains(key), $"{feature} -> {key} is not a switch key of UixVanillaUiConfigJson");
            Assert.True(UixVanillaUiConfigJson.IsKnownKey(key), $"{key} is not a known key");
            Assert.Equal(typeof(bool), typeof(UixVanillaUiConfig).GetProperty(key)?.PropertyType);
        }
    }

    // ---------- UixCompatFeatures: converted dialogs (per-window sub-features and own-switch ids) ----------

    /// <summary>Per-window sub-features of the converted dialogs and the parent switch each one hangs off.</summary>
    public static TheoryData<string, string> PerWindowSubFeatures => new()
    {
        { UixCompatFeatures.ReplaceAddWaypointDialog, UixVanillaUiConfigJson.ReplaceWaypointDialogsKey },
        { UixCompatFeatures.ReplaceEditWaypointDialog, UixVanillaUiConfigJson.ReplaceWaypointDialogsKey },
        { UixCompatFeatures.ReplaceToolModeDialog, UixVanillaUiConfigJson.ReplaceSelectorDialogsKey },
        { UixCompatFeatures.ReplaceRecipeSelectorDialog, UixVanillaUiConfigJson.ReplaceSelectorDialogsKey },
        { UixCompatFeatures.ReplaceTextInputDialog, UixVanillaUiConfigJson.ReplaceTextInputDialogsKey },
        { UixCompatFeatures.ReplaceSignPostDialog, UixVanillaUiConfigJson.ReplaceTextInputDialogsKey },
        { UixCompatFeatures.ReplaceReadonlyBookDialog, UixVanillaUiConfigJson.ReplaceBookDialogsKey },
        { UixCompatFeatures.ReplaceEditableBookDialog, UixVanillaUiConfigJson.ReplaceBookDialogsKey },
        { UixCompatFeatures.ReplaceFirstLaunchDialog, UixVanillaUiConfigJson.ReplaceSystemDialogsKey },
        { UixCompatFeatures.ReplaceStoryGenFailedDialog, UixVanillaUiConfigJson.ReplaceSystemDialogsKey },
        { UixCompatFeatures.ReplaceConfirmRemappingDialog, UixVanillaUiConfigJson.ReplaceSystemDialogsKey },
        { UixCompatFeatures.ReplaceLogViewerDialog, UixVanillaUiConfigJson.ReplaceSystemDialogsKey },
        { UixCompatFeatures.ReplaceDisconnectedHud, UixVanillaUiConfigJson.ReplaceSystemDialogsKey },
        { UixCompatFeatures.ReplaceTraderDialog, UixVanillaUiConfigJson.ReplaceTraderDialogsKey },
        { UixCompatFeatures.ReplaceAuctionPurchaseDialog, UixVanillaUiConfigJson.ReplaceTraderDialogsKey },
        { UixCompatFeatures.ReplaceCreateAuctionDialog, UixVanillaUiConfigJson.ReplaceTraderDialogsKey },
        { UixCompatFeatures.ReplaceCommandBlockDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceConditionalBlockDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceTickerBlockDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceLootRandomizerDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceStackRandomizerDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceTiledDungeonDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceMacroEditorDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceScrollToolModeDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceConfirmAcceptFileDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
        { UixCompatFeatures.ReplaceSpawnerDialog, UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey },
    };

    /// <summary>Converted-dialog ids that are their own switch.</summary>
    private static readonly string[] OwnSwitchConvertedIds =
    {
        UixCompatFeatures.ReplaceCharacterStatsPanel, UixCompatFeatures.MergeEnvironmentPanel, UixCompatFeatures.ReplaceJournalDialog,
        UixCompatFeatures.ReplaceConfirmDialog, UixCompatFeatures.ReplaceCharacterCreation, UixCompatFeatures.ReplaceChatDialog,
        UixCompatFeatures.ReplaceCreativeInventory, UixCompatFeatures.ReplaceJsonDialogs,
    };

    /// <summary>The parent switch keys of the converted dialogs' per-window sub-features.</summary>
    private static readonly string[] ConvertedParentKeys =
    {
        UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey, UixVanillaUiConfigJson.ReplaceTextInputDialogsKey,
        UixVanillaUiConfigJson.ReplaceBookDialogsKey, UixVanillaUiConfigJson.ReplaceTraderDialogsKey,
        UixVanillaUiConfigJson.ReplaceSystemDialogsKey, UixVanillaUiConfigJson.ReplaceSelectorDialogsKey,
        UixVanillaUiConfigJson.ReplaceWaypointDialogsKey,
    };

    public static TheoryData<string> ConvertedParentKeyData => new(ConvertedParentKeys);

    private static IEnumerable<string> NewConvertedIds
        => PerWindowSubFeatures.Select(row => (string)row[0]).Concat(OwnSwitchConvertedIds);

    [Fact]
    public void Features_ConvertedDialogIds_AreAll34_InAll_InDeclaredOrder_BeforeGuiStyleBridge()
    {
        string[] expected =
        {
            "ReplaceAddWaypointDialog", "ReplaceEditWaypointDialog", "ReplaceToolModeDialog", "ReplaceRecipeSelectorDialog",
            "ReplaceCharacterStatsPanel", "MergeEnvironmentPanel", "ReplaceTextInputDialog", "ReplaceSignPostDialog",
            "ReplaceReadonlyBookDialog", "ReplaceEditableBookDialog", "ReplaceJournalDialog", "ReplaceConfirmDialog",
            "ReplaceCharacterCreation", "ReplaceFirstLaunchDialog", "ReplaceStoryGenFailedDialog", "ReplaceConfirmRemappingDialog",
            "ReplaceLogViewerDialog", "ReplaceDisconnectedHud", "ReplaceTraderDialog", "ReplaceAuctionPurchaseDialog",
            "ReplaceCreateAuctionDialog", "ReplaceChatDialog", "ReplaceCreativeInventory", "ReplaceCommandBlockDialog",
            "ReplaceConditionalBlockDialog", "ReplaceTickerBlockDialog", "ReplaceLootRandomizerDialog", "ReplaceStackRandomizerDialog",
            "ReplaceTiledDungeonDialog", "ReplaceMacroEditorDialog", "ReplaceScrollToolModeDialog", "ReplaceConfirmAcceptFileDialog",
            "ReplaceSpawnerDialog", "ReplaceJsonDialogs",
        };
        Assert.Equal(34, expected.Length);
        IReadOnlyList<string> all = UixCompatFeatures.All;
        // The 29 earlier dialog / restyle / HUD placement ids, then the 34 converted-dialog ids in declaration order, then GuiStyleBridge.
        Assert.Equal(expected, all.Skip(29).Take(34));
        Assert.Equal(UixCompatFeatures.GuiStyleBridge, all[^1]);
        foreach (string id in expected)
        {
            Assert.Equal(id, UixCompatFeatures.Canonical(id));
            Assert.True(UixCompatFeatures.IsKnown(id.ToLowerInvariant()), id);
        }
        // The test data covers every new id exactly once.
        Assert.Equal(expected.OrderBy(s => s, StringComparer.Ordinal), NewConvertedIds.OrderBy(s => s, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(PerWindowSubFeatures))]
    public void Features_ConfigKeyOf_PerWindowSubFeature_MapsToParentSwitch(string feature, string parentKey)
    {
        Assert.Equal(parentKey, UixCompatFeatures.ConfigKeyOf(feature));
        Assert.NotEqual(feature, parentKey);
        Assert.Contains(feature, UixCompatFeatures.All);
    }

    [Fact]
    public void Features_ConfigKeyOf_OwnSwitchConvertedIds_MapToThemselves()
    {
        foreach (string id in OwnSwitchConvertedIds)
        {
            Assert.Equal(id, UixCompatFeatures.ConfigKeyOf(id));
            Assert.True(UixVanillaUiConfigJson.IsKnownKey(id), $"{id} is not a config key");
        }
    }

    [Theory]
    [MemberData(nameof(ConvertedParentKeyData))]
    public void Features_CanonicalModeKey_ConvertedParentKeys_AreModeKeysOnly(string parentKey)
    {
        Assert.Equal(parentKey, UixCompatFeatures.CanonicalModeKey(parentKey));
        Assert.Equal(parentKey, UixCompatFeatures.CanonicalModeKey(parentKey.ToLowerInvariant()));
        Assert.Equal(parentKey, UixCompatFeatures.CanonicalModeKey("  " + parentKey.ToUpperInvariant() + "\t"));
        Assert.Null(UixCompatFeatures.Canonical(parentKey));
        Assert.DoesNotContain(parentKey, UixCompatFeatures.All);
    }

    [Fact]
    public void Features_RestyleSwitches_HasNoFeature()
    {
        // Guards the "unknown mode key" case above: no feature id is RestyleSwitches and none hangs off it.
        Assert.DoesNotContain(UixVanillaUiConfigJson.RestyleSwitchesKey, UixCompatFeatures.All, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(UixCompatFeatures.All,
            id => string.Equals(UixCompatFeatures.ConfigKeyOf(id), UixVanillaUiConfigJson.RestyleSwitchesKey, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [MemberData(nameof(PerWindowSubFeatures))]
    public void CompatModeOf_PerWindowSubFeature_InheritsParentKeyMode(string feature, string parentKey)
    {
        foreach (UixCompatMode mode in new[] { UixCompatMode.Force, UixCompatMode.Off, UixCompatMode.Auto })
        {
            var config = new UixVanillaUiConfig
            {
                CompatModes = new Dictionary<string, UixCompatMode>(StringComparer.OrdinalIgnoreCase) { [parentKey] = mode },
            };
            Assert.Equal(mode, config.CompatModeOf(feature, enabled: true));
            Assert.Equal(UixCompatMode.Off, config.CompatModeOf(feature, enabled: false));
        }
    }

    [Theory]
    [MemberData(nameof(PerWindowSubFeatures))]
    public void CompatModeOf_PerWindowSubFeature_OwnEntryBeatsParent_SiblingsUnaffected(string feature, string parentKey)
    {
        var config = new UixVanillaUiConfig
        {
            CompatModes = new Dictionary<string, UixCompatMode>(StringComparer.OrdinalIgnoreCase)
            {
                [parentKey] = UixCompatMode.Off,
                [feature] = UixCompatMode.Force,
            },
        };
        Assert.Equal(UixCompatMode.Force, config.CompatModeOf(feature, enabled: true));
        foreach (string sibling in UixCompatFeatures.All.Where(id => id != feature && UixCompatFeatures.ConfigKeyOf(id) == parentKey))
        {
            Assert.Equal(UixCompatMode.Off, config.CompatModeOf(sibling, enabled: true));
        }
        // Features of other switches do not inherit it.
        Assert.Equal(UixCompatMode.Auto, config.CompatModeOf(UixCompatFeatures.ReplaceHotbar, enabled: true));
    }

    [Fact]
    public void Features_DefaultIncompatibleMods_Contents()
    {
        var expected = new Dictionary<string, string[]>
        {
            [UixCompatFeatures.RestyleBlockInfoHud] = new[] { "fancyhud" },
            [UixCompatFeatures.RestyleInteractionHelp] = new[] { "fancyhud" },
            [UixCompatFeatures.MoveBlockInfoHud] = new[] { "fancyhud", "hudui" },
            [UixCompatFeatures.MoveToolModeIcon] = new[] { "fancyhud", "hudui" },
            [UixCompatFeatures.MoveHeldItemName] = new[] { "fancyhud", "hudui" },
            [UixCompatFeatures.ReplaceHandbookDialog] = new[] { "betterhandbook" },
            [UixCompatFeatures.ReplaceNpcDialogue] = new[] { "betterdialogue" },
            [UixCompatFeatures.ReplaceInventoryDialog] = new[] { "playerinventorylib" },
            [UixCompatFeatures.ReplaceCharacterDialog] = new[] { "playerinventorylib" },
            [UixCompatFeatures.RestyleSlotTints] = new[] { "esconfiggui" },
            [UixCompatFeatures.RestyleItemTooltips] = new[] { "esconfiggui" },
            [UixCompatFeatures.RestyleDialogBackgrounds] = new[] { "esconfiggui" },
            [UixCompatFeatures.CoalesceCraftingGridMatching] = new[] { "itemsyncfixes" },
        };
        IReadOnlyDictionary<string, IReadOnlyList<string>> defaults = UixCompatFeatures.DefaultIncompatibleMods;
        Assert.Equal(expected.Count, defaults.Count);
        foreach ((string feature, string[] mods) in expected)
        {
            Assert.True(defaults.TryGetValue(feature, out IReadOnlyList<string>? actual), feature);
            Assert.Equal(mods, actual);
        }
        Assert.False(defaults.ContainsKey(UixCompatFeatures.ReplaceHotbar)); // the hotbar keeps its own list
    }

    /// <summary>
    /// The HUD placement features (MoveBlockInfoHud / MoveToolModeIcon / MoveHeldItemName) are their own config switches, sit right
    /// after RestyleBlockInfoHud in <see cref="UixCompatFeatures.All"/> and resolve case-insensitively.
    /// </summary>
    [Fact]
    public void Features_HudPlacementIds_OwnSwitches_AfterRestyleBlockInfoHudAndSlotGrids()
    {
        string[] ids = { "MoveBlockInfoHud", "MoveToolModeIcon", "MoveHeldItemName" };
        Assert.Equal(new[] { UixCompatFeatures.MoveBlockInfoHud, UixCompatFeatures.MoveToolModeIcon, UixCompatFeatures.MoveHeldItemName }, ids);
        IReadOnlyList<string> all = UixCompatFeatures.All;
        int at = all.ToList().IndexOf(UixCompatFeatures.RestyleBlockInfoHud);
        Assert.True(at >= 0);
        // RestyleSlotGrids closes the restyle block (right after RestyleBlockInfoHud); the HUD placement ids follow it.
        Assert.Equal(UixCompatFeatures.RestyleSlotGrids, all[at + 1]);
        Assert.Equal(ids, all.Skip(at + 2).Take(3));
        foreach (string id in ids)
        {
            Assert.Equal(id, UixCompatFeatures.ConfigKeyOf(id));
            Assert.Equal(id, UixCompatFeatures.Canonical(id.ToUpperInvariant()));
            Assert.Contains(id, UixVanillaUiConfigJson.HudKeys);
        }
    }

    [Fact]
    public void Features_DefaultIncompatibleMods_KeysKnown_CaseInsensitiveLookup_SanitisedIds()
    {
        IReadOnlyDictionary<string, IReadOnlyList<string>> defaults = UixCompatFeatures.DefaultIncompatibleMods;
        foreach ((string feature, IReadOnlyList<string> mods) in defaults)
        {
            Assert.Equal(feature, UixCompatFeatures.Canonical(feature));
            Assert.All(mods, id => Assert.Equal(id, UixVanillaUiConfigJson.SanitizeModId(id)));
        }
        Assert.True(defaults.ContainsKey("restyleblockinfohud"));
        Assert.True(defaults.ContainsKey("REPLACEHANDBOOKDIALOG"));
    }

    // ---------- UixStaticValueOwnership.SameValue ----------

    [Fact]
    public void SameValue_DoubleArrays_ByContent()
    {
        double[] a = { 0.1, 0.2, 0.3, 1 };
        Assert.True(UixStaticValueOwnership.SameValue(a, a));
        Assert.True(UixStaticValueOwnership.SameValue(a, new[] { 0.1, 0.2, 0.3, 1.0 }));
        Assert.False(UixStaticValueOwnership.SameValue(a, new[] { 0.1, 0.2, 0.3, 0.9 }));
        Assert.False(UixStaticValueOwnership.SameValue(a, new[] { 0.1, 0.2, 0.3 }));
        Assert.True(UixStaticValueOwnership.SameValue(Array.Empty<double>(), new double[0]));
    }

    [Fact]
    public void SameValue_OtherArrays_ByContent()
    {
        Assert.True(UixStaticValueOwnership.SameValue(new[] { 1, 2 }, new[] { 1, 2 }));
        Assert.False(UixStaticValueOwnership.SameValue(new[] { 1, 2 }, new[] { 2, 1 }));
        Assert.True(UixStaticValueOwnership.SameValue(new[] { "a", null }, new[] { "a", null }));
    }

    [Fact]
    public void SameValue_Null_EqualOnlyToNull()
    {
        Assert.True(UixStaticValueOwnership.SameValue(null, null));
        Assert.False(UixStaticValueOwnership.SameValue(null, new double[0]));
        Assert.False(UixStaticValueOwnership.SameValue(new double[0], null));
        Assert.False(UixStaticValueOwnership.SameValue(null, ""));
        Assert.False(UixStaticValueOwnership.SameValue("", null));
    }

    [Fact]
    public void SameValue_Strings_ByValue_CaseSensitive()
    {
        string built = new string(new[] { 'L', 'o', 'r', 'a' });
        Assert.True(UixStaticValueOwnership.SameValue("Lora", built));
        Assert.False(UixStaticValueOwnership.SameValue("Lora", "lora"));
    }

    [Fact]
    public void SameValue_Doubles_ByValue()
    {
        Assert.True(UixStaticValueOwnership.SameValue(4.0, 4.0));
        Assert.False(UixStaticValueOwnership.SameValue(4.0, 4.5));
        Assert.False(UixStaticValueOwnership.SameValue(4.0, new[] { 4.0 }));
        Assert.False(UixStaticValueOwnership.SameValue("4", 4.0));
    }

    // ---------- UixStaticValueOwnership.SameValueOrMutatedAlpha ----------

    [Fact]
    public void SameValueOrMutatedAlpha_EqualValues_Match()
    {
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 1.0 }, new[] { 0.1, 0.2, 0.3, 1.0 }, null));
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 1.0 }, new[] { 0.1, 0.2, 0.3, 1.0 }, 0.5));
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha("Lora", "Lora", 0.5));
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha(4.0, 4.0, null));
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha(null, null, 0.5));
    }

    [Fact]
    public void SameValueOrMutatedAlpha_SameRgbAlphaHalf_MatchesOnlyWithMutatedAlphaHalf()
    {
        double[] known = { 0.1, 0.2, 0.3, 1.0 };
        double[] mutated = { 0.1, 0.2, 0.3, 0.5 };
        Assert.True(UixStaticValueOwnership.SameValueOrMutatedAlpha(mutated, known, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(mutated, known, null));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(mutated, known, 0.3));
    }

    [Fact]
    public void SameValueOrMutatedAlpha_DifferentRgb_DoesNotMatch()
    {
        double[] known = { 0.1, 0.2, 0.3, 1.0 };
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.9, 0.2, 0.3, 0.5 }, known, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.9, 0.3, 0.5 }, known, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.9, 0.5 }, known, 0.5));
    }

    [Fact]
    public void SameValueOrMutatedAlpha_AlphaOtherThanMutated_DoesNotMatch()
    {
        double[] known = { 0.1, 0.2, 0.3, 1.0 };
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 0.3 }, known, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 0.0 }, known, 0.5));
    }

    [Fact]
    public void SameValueOrMutatedAlpha_NonLength4Arrays_DoNotMatch()
    {
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.5 }, new[] { 0.1, 0.2, 1.0 }, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 0.4, 0.5 }, new[] { 0.1, 0.2, 0.3, 0.4, 1.0 }, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 0.5 }, new[] { 0.1, 0.2, 0.3 }, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3 }, new[] { 0.1, 0.2, 0.3, 1.0 }, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(new[] { 0.1, 0.2, 0.3, 0.5 }, null, 0.5));
        Assert.False(UixStaticValueOwnership.SameValueOrMutatedAlpha(null, new[] { 0.1, 0.2, 0.3, 1.0 }, 0.5));
    }

    // ---------- UixStaticValueOwnership.Snapshot ----------

    [Fact]
    public void Snapshot_Array_EqualButDifferentInstance()
    {
        double[] original = { 0.1, 0.2, 0.3, 1.0 };
        object? copy = UixStaticValueOwnership.Snapshot(original);
        Assert.NotSame(original, copy);
        Assert.Equal(original, Assert.IsType<double[]>(copy));
        original[3] = 0.5; // later in-place writes do not reach the copy
        Assert.Equal(new[] { 0.1, 0.2, 0.3, 1.0 }, (double[])copy!);
    }

    [Fact]
    public void Snapshot_StringsAndDoubles_ReturnedAsIs()
    {
        string text = "Lora";
        Assert.Same(text, UixStaticValueOwnership.Snapshot(text));
        Assert.Equal(4.5, UixStaticValueOwnership.Snapshot(4.5));
        Assert.Null(UixStaticValueOwnership.Snapshot(null));
    }

    // ---------- UixStaticValueOwnership.IsOurs ----------

    [Fact]
    public void IsOurs_VanillaValue_IsOurs_WithOrWithoutWrite()
    {
        double[] vanilla = { 1, 1, 1, 1 };
        Assert.True(UixStaticValueOwnership.IsOurs(vanilla, vanilla, null, hasWritten: false));
        Assert.True(UixStaticValueOwnership.IsOurs(new double[] { 1, 1, 1, 1 }, vanilla, new double[] { 0, 0, 0, 1 }, hasWritten: true));
    }

    [Fact]
    public void IsOurs_LastWrittenValue_IsOurs_OnlyWhenWritten()
    {
        double[] vanilla = { 1, 1, 1, 1 };
        double[] written = { 0, 0, 0, 1 };
        Assert.True(UixStaticValueOwnership.IsOurs(written, vanilla, written, hasWritten: true));
        Assert.True(UixStaticValueOwnership.IsOurs(new double[] { 0, 0, 0, 1 }, vanilla, written, hasWritten: true));
        Assert.False(UixStaticValueOwnership.IsOurs(written, vanilla, written, hasWritten: false));
    }

    [Fact]
    public void IsOurs_ForeignValue_IsNotOurs()
    {
        Assert.False(UixStaticValueOwnership.IsOurs(new double[] { 0.5, 0, 0, 1 }, new double[] { 1, 1, 1, 1 },
            new double[] { 0, 0, 0, 1 }, hasWritten: true));
        Assert.False(UixStaticValueOwnership.IsOurs("Comic Sans", "Lora", "Alegreya Sans", hasWritten: true));
        Assert.False(UixStaticValueOwnership.IsOurs(9.0, 4.0, 6.0, hasWritten: true));
        Assert.True(UixStaticValueOwnership.IsOurs(6.0, 4.0, 6.0, hasWritten: true));
    }

    [Fact]
    public void IsOurs_NullWritten_WithHasWritten_MatchesNullCurrent()
    {
        Assert.True(UixStaticValueOwnership.IsOurs(null, "Lora", null, hasWritten: true));
        Assert.False(UixStaticValueOwnership.IsOurs(null, "Lora", null, hasWritten: false));
    }
}
