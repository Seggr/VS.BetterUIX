using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Compat bridges in yield mode (Harmony-free): <see cref="UixHonouredHook"/>, <see cref="UixCompatClassifier.IsHonoured"/> and the
/// <c>honoured</c> argument of <see cref="UixCompatClassifier.Decide"/> (an honoured hook is skipped like an ignored owner, every other
/// patch of the same owner still counts), with HydrateOrDiedrate's transpiler on the stats window as the real case.
/// </summary>
public class UixCompatHonouredHooksTests
{
    private const string Hod = UixHydrateOrDiedrateStats.ModId;
    private const string StatsTarget = UixHydrateOrDiedrateStats.Target;

    private static UixForeignPatch P(string owner, UixPatchKind kind, string target = StatsTarget, UixTargetRole role = UixTargetRole.Compose)
        => new(owner, kind, role, target);

    private static readonly UixForeignPatch HodTranspiler = P(Hod, UixPatchKind.Transpiler);

    private static readonly UixHonouredHook[] HodHooks = { new(Hod, UixPatchKind.Transpiler, StatsTarget) };

    // ---------- UixHonouredHook ----------

    [Fact]
    public void HonouredHook_RecordEqualityAndMembers()
    {
        var a = new UixHonouredHook("m", UixPatchKind.Transpiler, "A.B");
        Assert.Equal("m", a.Owner);
        Assert.Equal(UixPatchKind.Transpiler, a.Kind);
        Assert.Equal("A.B", a.Target);
        Assert.Equal(a, new UixHonouredHook("m", UixPatchKind.Transpiler, "A.B"));
        Assert.NotEqual(a, a with { Kind = UixPatchKind.Prefix });
        Assert.NotEqual(a, a with { Target = "A.C" });
        Assert.NotEqual(a, a with { Owner = "n" });
    }

    // ---------- IsHonoured ----------

    [Fact]
    public void IsHonoured_ExactMatch_True()
    {
        Assert.True(UixCompatClassifier.IsHonoured(HodTranspiler, HodHooks));
    }

    [Theory]
    [InlineData("HydrateOrDiedrate", "CharacterExtraDialogs.ComposeStatsGui")]
    [InlineData("  hydrateordiedrate\t", "  characterextradialogs.composestatsgui ")]
    [InlineData("HYDRATEORDIEDRATE", "CHARACTEREXTRADIALOGS.COMPOSESTATSGUI")]
    public void IsHonoured_OwnerAndTarget_TrimmedCaseInsensitive(string patchOwner, string patchTarget)
    {
        Assert.True(UixCompatClassifier.IsHonoured(P(patchOwner, UixPatchKind.Transpiler, patchTarget), HodHooks));
    }

    [Fact]
    public void IsHonoured_HookSideIsTrimmedCaseInsensitiveToo()
    {
        var hooks = new[] { new UixHonouredHook("  HydrateOrDiedrate ", UixPatchKind.Transpiler, " CHARACTEREXTRADIALOGS.ComposeStatsGui\t") };
        Assert.True(UixCompatClassifier.IsHonoured(HodTranspiler, hooks));
    }

    [Theory]
    [InlineData(UixPatchKind.Prefix)]
    [InlineData(UixPatchKind.Postfix)]
    [InlineData(UixPatchKind.Finalizer)]
    [InlineData(UixPatchKind.EventHandler)]
    public void IsHonoured_DifferentKind_False(UixPatchKind kind)
    {
        Assert.False(UixCompatClassifier.IsHonoured(P(Hod, kind), HodHooks));
    }

    [Theory]
    [InlineData("CharacterExtraDialogs.UpdateStats")]
    [InlineData("CharacterExtraDialogs.ComposeStatsGu")]
    [InlineData("GuiDialogCharacter.ComposeGuis")]
    [InlineData("")]
    public void IsHonoured_DifferentTarget_False(string target)
    {
        Assert.False(UixCompatClassifier.IsHonoured(P(Hod, UixPatchKind.Transpiler, target), HodHooks));
    }

    [Theory]
    [InlineData("other.mod")]
    [InlineData("hydrateordiedrate.extra")]
    [InlineData("hydrate")]
    public void IsHonoured_DifferentOwner_False(string owner)
    {
        Assert.False(UixCompatClassifier.IsHonoured(P(owner, UixPatchKind.Transpiler), HodHooks));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsHonoured_BlankPatchOwner_NeverMatches(string? owner)
    {
        // Even against a hook with the same blank owner.
        var hooks = new[] { new UixHonouredHook(owner!, UixPatchKind.Transpiler, StatsTarget), HodHooks[0] };
        Assert.False(UixCompatClassifier.IsHonoured(P(owner!, UixPatchKind.Transpiler), hooks));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void IsHonoured_BlankHookOwner_IsIgnored(string? hookOwner)
    {
        var hooks = new[] { new UixHonouredHook(hookOwner!, UixPatchKind.Transpiler, StatsTarget) };
        Assert.False(UixCompatClassifier.IsHonoured(HodTranspiler, hooks));
    }

    [Fact]
    public void IsHonoured_NullOrEmptyHonoured_False()
    {
        Assert.False(UixCompatClassifier.IsHonoured(HodTranspiler, null));
        Assert.False(UixCompatClassifier.IsHonoured(HodTranspiler, Array.Empty<UixHonouredHook>()));
    }

    [Fact]
    public void IsHonoured_NullTargets_MatchEachOther_OnlyWhenBothBlank()
    {
        var nullTargetHook = new[] { new UixHonouredHook(Hod, UixPatchKind.Transpiler, null!) };
        Assert.True(UixCompatClassifier.IsHonoured(P(Hod, UixPatchKind.Transpiler, null!), nullTargetHook));
        Assert.True(UixCompatClassifier.IsHonoured(P(Hod, UixPatchKind.Transpiler, "  "), nullTargetHook));
        Assert.False(UixCompatClassifier.IsHonoured(HodTranspiler, nullTargetHook));
        Assert.False(UixCompatClassifier.IsHonoured(P(Hod, UixPatchKind.Transpiler, null!), HodHooks));
    }

    [Fact]
    public void IsHonoured_AnyHookInTheListMatches()
    {
        var hooks = new[]
        {
            new UixHonouredHook("a", UixPatchKind.Prefix, "X.Y"),
            new UixHonouredHook("b", UixPatchKind.Transpiler, "X.Y"),
            HodHooks[0],
        };
        Assert.True(UixCompatClassifier.IsHonoured(HodTranspiler, hooks));
        Assert.True(UixCompatClassifier.IsHonoured(P("a", UixPatchKind.Prefix, "x.y"), hooks));
        Assert.False(UixCompatClassifier.IsHonoured(P("a", UixPatchKind.Transpiler, "X.Y"), hooks));
    }

    // ---------- Decide with honoured hooks ----------

    [Fact]
    public void Decide_WithoutHonoured_HodTranspilerYields()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler });
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);
        Assert.Equal("transpiler on CharacterExtraDialogs.ComposeStatsGui", d.Reason);
    }

    [Fact]
    public void Decide_HonouredHodTranspiler_Applies()
    {
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler }, honoured: HodHooks));
        Assert.Same(UixCompatDecision.Applied,
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("  HydrateOrDiedrate ", UixPatchKind.Transpiler) }, null, null, HodHooks));
    }

    [Fact]
    public void Decide_HonouredFromHonouredHooksHelper_Applies()
    {
        IReadOnlyList<UixHonouredHook> hooks = UixHydrateOrDiedrateStats.HonouredHooks(new[] { (Hod, (string?)UixHydrateOrDiedrateStats.PatchTypeName) });
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler }, honoured: hooks));
    }

    [Fact]
    public void Decide_HonouredOwner_PrefixOnSameTarget_StillYields()
    {
        UixForeignPatch[] patches = { HodTranspiler, P(Hod, UixPatchKind.Prefix) };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: HodHooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);
        Assert.Equal("prefix on CharacterExtraDialogs.ComposeStatsGui", d.Reason);
    }

    [Fact]
    public void Decide_HonouredOwner_PostfixOnComposeTarget_StillYields_OnRenderCoexists()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto,
            new[] { HodTranspiler, P(Hod, UixPatchKind.Postfix) }, honoured: HodHooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);

        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto,
            new[] { HodTranspiler, P(Hod, UixPatchKind.Postfix, "CharacterExtraDialogs.UpdateStats", UixTargetRole.Other) }, honoured: HodHooks));
    }

    [Fact]
    public void Decide_HonouredOwner_TranspilerOnOtherTarget_StillYields()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto,
            new[] { HodTranspiler, P(Hod, UixPatchKind.Transpiler, "GuiDialogCharacter.ComposeGuis") }, honoured: HodHooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);
        Assert.Equal("transpiler on GuiDialogCharacter.ComposeGuis", d.Reason);
    }

    [Fact]
    public void Decide_OtherOwnersTranspilerOnSameTarget_StillYields()
    {
        UixForeignPatch[] patches = { HodTranspiler, P("other.mod", UixPatchKind.Transpiler) };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: HodHooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("other.mod", d.Owner);
        Assert.Equal("transpiler on CharacterExtraDialogs.ComposeStatsGui", d.Reason);

        // Input order does not matter for who is honoured.
        Assert.Equal("other.mod", UixCompatClassifier.Decide(UixCompatMode.Auto, Enumerable.Reverse(patches), honoured: HodHooks).Owner);
    }

    [Fact]
    public void Decide_HonouredHookWithDifferentTarget_DoesNotMatch()
    {
        var hooks = new[] { new UixHonouredHook(Hod, UixPatchKind.Transpiler, "CharacterExtraDialogs.UpdateStats") };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler }, honoured: hooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);
    }

    [Theory]
    [InlineData(UixPatchKind.Prefix)]
    [InlineData(UixPatchKind.Postfix)]
    [InlineData(UixPatchKind.EventHandler)]
    public void Decide_HonouredHookWithDifferentKind_DoesNotMatch(UixPatchKind hookKind)
    {
        var hooks = new[] { new UixHonouredHook(Hod, hookKind, StatsTarget) };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler }, honoured: hooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal(Hod, d.Owner);
        Assert.Equal("transpiler on CharacterExtraDialogs.ComposeStatsGui", d.Reason);
    }

    [Fact]
    public void Decide_HonouredPrefixHook_SkipsThatPrefix()
    {
        var hooks = new[] { new UixHonouredHook("other.mod", UixPatchKind.Prefix, "A.B") };
        Assert.Same(UixCompatDecision.Applied,
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { P("other.mod", UixPatchKind.Prefix, "A.B") }, honoured: hooks));
    }

    [Fact]
    public void Decide_Force_WithHonoured_StillApplies()
    {
        UixForeignPatch[] patches = { HodTranspiler, P(Hod, UixPatchKind.Prefix), P("other.mod", UixPatchKind.Transpiler) };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Force, patches, null, new[] { "fancyhud" }, HodHooks));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Force, new[] { HodTranspiler }, honoured: HodHooks));
    }

    [Fact]
    public void Decide_Off_WithHonoured_StillDisabled()
    {
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, new[] { HodTranspiler }, honoured: HodHooks));
        Assert.Same(UixCompatDecision.Disabled, UixCompatClassifier.Decide(UixCompatMode.Off, null, honoured: HodHooks));
    }

    [Fact]
    public void Decide_IncompatibleModHit_StillYields_DespiteHonoured()
    {
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { HodTranspiler }, null, new[] { "fancyhud" }, HodHooks);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("fancyhud", d.Owner);
    }

    [Fact]
    public void Decide_NullOrEmptyHonoured_SameAsWithout()
    {
        UixForeignPatch[] patches = { HodTranspiler };
        UixCompatDecision without = UixCompatClassifier.Decide(UixCompatMode.Auto, patches);
        Assert.Equal(without, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: null));
        Assert.Equal(without, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: Array.Empty<UixHonouredHook>()));
    }

    [Fact]
    public void Decide_HonouredAndIgnoredOwners_Combine()
    {
        UixForeignPatch[] patches = { HodTranspiler, P("ignored.mod", UixPatchKind.Prefix), P("render.mod", UixPatchKind.Postfix, role: UixTargetRole.Render) };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, new[] { "ignored.mod" }, null, HodHooks));
    }

    [Fact]
    public void Decide_HonouredIsEnumeratedOnce()
    {
        int enumerations = 0;
        IEnumerable<UixHonouredHook> Counting()
        {
            enumerations++;
            yield return HodHooks[0];
        }
        UixForeignPatch[] patches = { HodTranspiler, P(Hod, UixPatchKind.Transpiler, "  " + StatsTarget), P("x", UixPatchKind.Finalizer) };
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches, honoured: Counting()));
        Assert.Equal(1, enumerations);
    }
}
