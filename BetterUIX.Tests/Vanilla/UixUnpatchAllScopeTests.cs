using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixUnpatchAllScope"/>: the decision behind the Overhaul lib legacy compat 1.2.18 <c>UnpatchAll(null)</c> workaround (names,
/// the session gate <see cref="UixUnpatchAllScope.IsOn"/>, the per-call <see cref="UixUnpatchAllScope.Decide"/>: only a null id on an
/// instance whose own id is exactly <c>OverhaulLib:Transpilers</c> with the gate on is scoped) and its <see cref="UixWorkaround"/> descriptor
/// with the Notification / Error text it produces.
/// </summary>
public class UixUnpatchAllScopeTests
{
    private const string Theirs = "OverhaulLib:Transpilers";

    // ---------- Names ----------

    [Fact]
    public void ModId_IsOverhaulLibLegacyCompat_SameAsTheTabCompat()
    {
        Assert.Equal("overhaulliblegacycompat", UixUnpatchAllScope.ModId);
        Assert.Equal(UixCombatOverhaulCompat.ModId, UixUnpatchAllScope.ModId);
    }

    [Fact]
    public void TheirHarmonyId_IsTheirTranspilerId()
    {
        Assert.Equal(Theirs, UixUnpatchAllScope.TheirHarmonyId);
    }

    // ---------- IsOn ----------

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void IsOn_TruthTable(bool switchOn, bool modLoaded, bool expected)
    {
        Assert.Equal(expected, UixUnpatchAllScope.IsOn(switchOn, modLoaded));
    }

    // ---------- Decide ----------

    [Fact]
    public void Decide_NullId_TheirInstance_GateOn_ScopesToTheirId()
    {
        Assert.Equal(Theirs, UixUnpatchAllScope.Decide(null, Theirs, gateOn: true));
    }

    [Fact]
    public void Decide_ReturnsTheConstant()
    {
        Assert.Same(UixUnpatchAllScope.TheirHarmonyId, UixUnpatchAllScope.Decide(null, new string(Theirs.ToCharArray()), gateOn: true));
    }

    [Theory]
    [InlineData(null, Theirs)]
    [InlineData(Theirs, Theirs)]
    [InlineData("", Theirs)]
    [InlineData(null, "betteruix.vanilla")]
    [InlineData(null, null)]
    public void Decide_GateOff_AlwaysNull(string? harmonyId, string? instanceId)
    {
        Assert.Null(UixUnpatchAllScope.Decide(harmonyId, instanceId, gateOn: false));
    }

    [Theory]
    [InlineData(Theirs)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("betteruix.vanilla")]
    [InlineData("overhaullib:transpilers")]
    public void Decide_ExplicitId_IsNeverChanged(string harmonyId)
    {
        // Any explicit id, also an empty one (matches no owner), runs as the caller wrote it.
        Assert.Null(UixUnpatchAllScope.Decide(harmonyId, Theirs, gateOn: true));
    }

    [Theory]
    [InlineData("betteruix.vanilla")]
    [InlineData("OverhaulLib")]
    [InlineData("OverhaulLib:Transpilers2")]
    [InlineData("OverhaulLib:Transpilers ")]
    [InlineData(" OverhaulLib:Transpilers")]
    [InlineData("OverhaulLib:Patches")]
    [InlineData("combatoverhaul")]
    [InlineData("")]
    public void Decide_OtherInstance_NullId_IsNotChanged(string instanceId)
    {
        Assert.Null(UixUnpatchAllScope.Decide(null, instanceId, gateOn: true));
    }

    [Theory]
    [InlineData("overhaullib:transpilers")]
    [InlineData("OVERHAULLIB:TRANSPILERS")]
    [InlineData("OverhaulLib:transpilers")]
    public void Decide_InstanceIdIsOrdinal_CaseDifferent_IsNotChanged(string instanceId)
    {
        Assert.Null(UixUnpatchAllScope.Decide(null, instanceId, gateOn: true));
    }

    [Fact]
    public void Decide_NullInstanceId_IsNotChanged()
    {
        Assert.Null(UixUnpatchAllScope.Decide(null, null, gateOn: true));
    }

    [Fact]
    public void Decide_TruthTable_OnlyOneCombinationScopes()
    {
        string?[] ids = { null, "", Theirs, "other" };
        string?[] instances = { null, "", Theirs, "overhaullib:transpilers", "other" };
        int scoped = 0;
        foreach (bool gate in new[] { true, false })
        {
            foreach (string? id in ids)
            {
                foreach (string? instance in instances)
                {
                    string? result = UixUnpatchAllScope.Decide(id, instance, gate);
                    bool expected = gate && id is null && instance == Theirs;
                    Assert.Equal(expected ? Theirs : null, result);
                    scoped += result is null ? 0 : 1;
                }
            }
        }
        Assert.Equal(1, scoped);
    }

    // ---------- Workaround descriptor ----------

    [Fact]
    public void Workaround_Fields()
    {
        UixWorkaround w = UixUnpatchAllScope.Workaround;
        Assert.Equal("olc-unpatchall-null", w.Id);
        Assert.Equal(UixUnpatchAllScope.ModId, w.OffendingModId);
        Assert.Equal("1.2.18", w.FoundInVersion);
        Assert.Equal(
            "CombatOverhaulSystem.Dispose calls new Harmony(\"OverhaulLib:Transpilers\").UnpatchAll(null), which removes every mod's Harmony "
            + "patches in the process, not only their own",
            w.TheirMistake);
        Assert.Equal("Scope that UnpatchAll call to their own Harmony id OverhaulLib:Transpilers so other mods' patches stay applied",
            w.OurWorkaround);
    }

    [Fact]
    public void Workaround_IsOneInstance()
    {
        Assert.Same(UixUnpatchAllScope.Workaround, UixUnpatchAllScope.Workaround);
    }

    [Fact]
    public void Workaround_Texts_NameTheCallAndTheId()
    {
        UixWorkaround w = UixUnpatchAllScope.Workaround;
        Assert.Contains("UnpatchAll(null)", w.TheirMistake);
        Assert.Contains(UixUnpatchAllScope.TheirHarmonyId, w.TheirMistake);
        Assert.Contains(UixUnpatchAllScope.TheirHarmonyId, w.OurWorkaround);
        Assert.False(string.IsNullOrWhiteSpace(w.Id));
        Assert.Equal(w.Id.Trim(), w.Id);
    }

    [Fact]
    public void Workaround_Id_DistinctFromTheOtherShippedWorkarounds()
    {
        // The rate limiter is keyed by id: sharing one would silence another workaround's log.
        Assert.NotEqual("gourmand-summary-padding-scale", UixUnpatchAllScope.Workaround.Id);
        Assert.NotEqual("komet-inplace-gui-texture-update", UixUnpatchAllScope.Workaround.Id);
    }

    [Fact]
    public void UsedMessage_Exact()
    {
        string msg = UixUnpatchAllScope.Workaround.UsedMessage("1.2.18", UixWorkaroundRateLimiter.DefaultWindow);
        Assert.Equal(
            "[BetterUIX] Compat workaround 'olc-unpatchall-null' used for overhaulliblegacycompat 1.2.18: Scope that UnpatchAll call to their "
            + "own Harmony id OverhaulLib:Transpilers so other mods' patches stay applied. (Logged at most once per 10 min per workaround.)",
            msg);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void UsedMessage_UnknownVersion(string? version)
    {
        string msg = UixUnpatchAllScope.Workaround.UsedMessage(version, UixWorkaroundRateLimiter.DefaultWindow);
        Assert.Contains("used for overhaulliblegacycompat (version unknown):", msg);
    }

    [Fact]
    public void MistakeMessage_Exact()
    {
        string msg = UixUnpatchAllScope.Workaround.MistakeMessage("1.2.19");
        Assert.Equal(
            "[BetterUIX] overhaulliblegacycompat 1.2.19 bug (found in overhaulliblegacycompat 1.2.18; BetterUIX works around it, workaround "
            + "'olc-unpatchall-null'): CombatOverhaulSystem.Dispose calls new Harmony(\"OverhaulLib:Transpilers\").UnpatchAll(null), which "
            + "removes every mod's Harmony patches in the process, not only their own.",
            msg);
        Assert.DoesNotContain("..", msg);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MistakeMessage_UnknownVersion(string? version)
    {
        string msg = UixUnpatchAllScope.Workaround.MistakeMessage(version);
        Assert.StartsWith("[BetterUIX] overhaulliblegacycompat (version unknown) bug (found in overhaulliblegacycompat 1.2.18;", msg);
    }
}
