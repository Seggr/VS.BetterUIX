using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Rows other mods add to the character stats drawer (<see cref="UixForeignStatRow"/>, <see cref="UixForeignStatRowLayout"/>, laid out on
/// the drawer's own columns exactly like <see cref="UixCharacterStatsDrawerLayout.Compute"/>) and the HydrateOrDiedrate bridge facts
/// (<see cref="UixHydrateOrDiedrateStats"/>: constants, row keys, layout rows, honoured hooks).
/// </summary>
public class UixForeignStatRowsTests
{
    private const float Eps = 1e-3f;

    private const UixStatsDrawerRowKind H = UixStatsDrawerRowKind.Header;
    private const UixStatsDrawerRowKind B = UixStatsDrawerRowKind.Bar;
    private const UixStatsDrawerRowKind V = UixStatsDrawerRowKind.Value;
    private const UixStatsDrawerRowKind N = UixStatsDrawerRowKind.Note;

    private const float ContentWidth = UixCharacterStatsDrawerLayout.Width - 2f * UixCharacterStatsDrawerLayout.Padding; // 240

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    private static void SameRow(UixStatsDrawerRow expected, UixStatsDrawerRow actual)
    {
        Assert.Equal(expected.Kind, actual.Kind);
        NearRect(expected.Row, actual.Row);
        NearRect(expected.Label, actual.Label);
        NearRect(expected.Value, actual.Value);
    }

    private static UixForeignStatRow[] Rows(params UixStatsDrawerRowKind[] kinds) => kinds.Select(k => new UixForeignStatRow(k)).ToArray();

    /// <summary>Vanilla's default stats: Nutrition heading + 5 bars, Physical heading + 8 values.</summary>
    private static readonly UixStatsDrawerRowKind[] DefaultRows =
        new[] { H }.Concat(Enumerable.Repeat(B, 5)).Concat(new[] { H }).Concat(Enumerable.Repeat(V, 8)).ToArray();

    // ---------- UixForeignStatRow / HeightOf ----------

    [Fact]
    public void ForeignStatRow_DefaultHeightIsZero_RecordEquality()
    {
        var row = new UixForeignStatRow(V);
        Assert.Equal(0f, row.Height);
        Assert.Equal(new UixForeignStatRow(V, 0f), row);
        Assert.NotEqual(new UixForeignStatRow(V, 20f), row);
        Assert.NotEqual(new UixForeignStatRow(N), row);
    }

    [Theory]
    [InlineData(UixStatsDrawerRowKind.Header, 22f)]
    [InlineData(UixStatsDrawerRowKind.Bar, 20f)]
    [InlineData(UixStatsDrawerRowKind.Value, 20f)]
    [InlineData(UixStatsDrawerRowKind.Note, 20f)]
    public void HeightOf_Default_ByKind(UixStatsDrawerRowKind kind, float expected)
    {
        Assert.Equal(expected, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(kind)));
        Assert.Equal(kind == H ? UixCharacterStatsDrawerLayout.HeaderHeight : UixCharacterStatsDrawerLayout.RowHeight,
            UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(kind)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-0.0001f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void HeightOf_NonPositiveOrNonFinite_FallsBackToDefault(float height)
    {
        Assert.Equal(22f, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(H, height)));
        Assert.Equal(20f, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(V, height)));
        Assert.Equal(20f, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(N, height)));
        Assert.Equal(20f, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(B, height)));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(26f)]
    [InlineData(100f)]
    [InlineData(float.MaxValue)]
    public void HeightOf_PositiveFinite_IsOwn(float height)
    {
        foreach (UixStatsDrawerRowKind kind in new[] { H, B, V, N })
        {
            Assert.Equal(height, UixForeignStatRowLayout.HeightOf(new UixForeignStatRow(kind, height)));
        }
    }

    // ---------- Append: empty input ----------

    [Fact]
    public void Append_NullOrEmpty_IsEmpty()
    {
        Assert.Empty(UixForeignStatRowLayout.Append(0f, ContentWidth, null));
        Assert.Empty(UixForeignStatRowLayout.Append(50f, ContentWidth, Array.Empty<UixForeignStatRow>()));
        Assert.Equal(0f, UixForeignStatRowLayout.Height(50f, null));
        Assert.Equal(0f, UixForeignStatRowLayout.Height(50f, Array.Empty<UixForeignStatRow>()));
    }

    // ---------- Append: value rows ----------

    [Fact]
    public void Append_ValueRows_ColumnsAndStacking()
    {
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(100f, ContentWidth, Rows(V, V, V));
        Assert.Equal(3, laid.Count);
        for (int i = 0; i < 3; i++)
        {
            float y = 100f + 20f * i;
            Assert.Equal(V, laid[i].Kind);
            NearRect(new UixRect(0f, y, 240f, 20f), laid[i].Row);
            NearRect(new UixRect(0f, y, 150f, 20f), laid[i].Label);
            NearRect(new UixRect(158f, y, 82f, 20f), laid[i].Value);
        }
    }

    [Fact]
    public void Append_ValueRow_CustomHeight_ValueTakesRowHeight()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(10f, 200f, new[] { new UixForeignStatRow(V, 30f) }));
        NearRect(new UixRect(0f, 10f, 200f, 30f), row.Row);
        NearRect(new UixRect(0f, 10f, 150f, 30f), row.Label);
        NearRect(new UixRect(158f, 10f, 42f, 30f), row.Value);
    }

    [Theory]
    [InlineData(158f)]
    [InlineData(150f)]
    [InlineData(10f)]
    [InlineData(0f)]
    public void Append_ValueRow_NarrowWidth_ValueWidthNeverNegative(float width)
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(0f, width, Rows(V)));
        Near(158f, row.Value.X);
        Near(0f, row.Value.Width);
        Near(width, row.Row.Width);
        Near(150f, row.Label.Width);
    }

    // ---------- Append: bar, note, header ----------

    [Fact]
    public void Append_BarRow_LabelColumn90_BarCentred8High()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(40f, ContentWidth, Rows(B)));
        Assert.Equal(B, row.Kind);
        NearRect(new UixRect(0f, 40f, 240f, 20f), row.Row);
        NearRect(new UixRect(0f, 40f, 90f, 20f), row.Label);
        NearRect(new UixRect(98f, 46f, 142f, 8f), row.Value);
    }

    [Fact]
    public void Append_BarRow_CustomHeight_StaysCentred()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(0f, ContentWidth, new[] { new UixForeignStatRow(B, 30f) }));
        NearRect(new UixRect(98f, 11f, 142f, 8f), row.Value);
        Near(row.Row.CenterY, row.Value.CenterY);
    }

    [Fact]
    public void Append_NoteRow_WholeRowIsLabel_NoValue()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(60f, ContentWidth, new[] { new UixForeignStatRow(N, 26f) }));
        Assert.Equal(N, row.Kind);
        NearRect(new UixRect(0f, 60f, 240f, 26f), row.Row);
        Assert.Equal(row.Row, row.Label);
        Assert.Equal(default(UixRect), row.Value);
    }

    [Fact]
    public void Append_HeaderAtTopZero_NoGap_WholeRowIsLabel()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(0f, ContentWidth, Rows(H)));
        Assert.Equal(H, row.Kind);
        NearRect(new UixRect(0f, 0f, 240f, 22f), row.Row);
        Assert.Equal(row.Row, row.Label);
        Assert.Equal(default(UixRect), row.Value);
    }

    [Fact]
    public void Append_HeaderBelowContent_GetsSectionGap()
    {
        UixStatsDrawerRow row = Assert.Single(UixForeignStatRowLayout.Append(80f, ContentWidth, Rows(H)));
        NearRect(new UixRect(0f, 90f, 240f, 22f), row.Row);
        Near(32f, UixForeignStatRowLayout.Height(80f, Rows(H)));
    }

    [Fact]
    public void Append_HeaderAfterAppendedRowsAtTopZero_GetsSectionGap()
    {
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(0f, ContentWidth, Rows(H, V, H, V));
        Near(0f, laid[0].Row.Y);
        Near(22f, laid[1].Row.Y);
        Near(52f, laid[2].Row.Y); // 22 + 20 + gap 10
        Near(74f, laid[3].Row.Y);
        Near(94f, UixForeignStatRowLayout.Height(0f, Rows(H, V, H, V)));
    }

    [Fact]
    public void Append_MixedKinds_StackWithoutGaps_ExceptBeforeHeaders()
    {
        UixForeignStatRow[] rows = { new(V), new(B, 24f), new(N, 26f), new(V, 18f) };
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(5f, ContentWidth, rows);
        Assert.Equal(new[] { V, B, N, V }, laid.Select(r => r.Kind));
        Near(5f, laid[0].Row.Y);
        for (int i = 1; i < laid.Count; i++)
        {
            Near(laid[i - 1].Row.Bottom, laid[i].Row.Y);
        }
        Near(20f + 24f + 26f + 18f, UixForeignStatRowLayout.Height(5f, rows));
    }

    // ---------- Append: sanitising ----------

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Append_NegativeOrNonFiniteTop_IsZero(float top)
    {
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(top, ContentWidth, Rows(H, V));
        Near(0f, laid[0].Row.Y); // a heading at 0: no gap
        Near(22f, laid[1].Row.Y);
        Near(42f, UixForeignStatRowLayout.Height(top, Rows(H, V)));
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Append_NegativeOrNonFiniteWidth_IsZero(float width)
    {
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(0f, width, Rows(V, B, N));
        foreach (UixStatsDrawerRow row in laid)
        {
            Near(0f, row.Row.Width);
            Assert.True(row.Value.Width >= 0f && float.IsFinite(row.Value.Width));
        }
    }

    [Fact]
    public void Height_IsIndependentOfWidth_AndMatchesLastBottom()
    {
        UixForeignStatRow[] rows = { new(V), new(N, 26f), new(H), new(B) };
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(30f, ContentWidth, rows);
        Near(laid[^1].Row.Bottom - 30f, UixForeignStatRowLayout.Height(30f, rows));
        Near(20f + 26f + 10f + 22f + 20f, UixForeignStatRowLayout.Height(30f, rows));
    }

    // ---------- Cross-check with UixCharacterStatsDrawerLayout.Compute ----------

    [Theory]
    [InlineData(600f)] // fits: full content width
    [InlineData(120f)] // scrolls: narrower rows
    public void Append_EqualsCompute_ForTheSameKinds(float windowHeight)
    {
        UixStatsDrawerRowKind[] kinds = DefaultRows.Concat(new[] { N, V, B, H, V }).ToArray();
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(windowHeight, kinds);
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(0f, g.Viewport.Width, Rows(kinds));
        Assert.Equal(g.Rows.Count, laid.Count);
        for (int i = 0; i < laid.Count; i++)
        {
            SameRow(g.Rows[i], laid[i]);
        }
        Near(g.ContentHeight, UixForeignStatRowLayout.Height(0f, Rows(kinds)));
    }

    [Theory]
    [InlineData(600f)]
    [InlineData(120f)]
    public void Append_ValueRowsBelowVanillaRows_EqualComputesTail(float windowHeight)
    {
        // HydrateOrDiedrate's five value rows appended below vanilla's default rows land where Compute would put five more value rows.
        UixStatsDrawerRowKind[] kinds = DefaultRows.Concat(Enumerable.Repeat(V, UixHydrateOrDiedrateStats.Rows.Count)).ToArray();
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(windowHeight, kinds);
        float top = UixCharacterStatsDrawerLayout.ContentHeight(DefaultRows);
        IReadOnlyList<UixForeignStatRow> valueRows = UixHydrateOrDiedrateStats.LayoutRows.Where(r => r.Kind == V).ToArray();
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(top, g.Viewport.Width, valueRows);
        Assert.Equal(5, laid.Count);
        for (int i = 0; i < laid.Count; i++)
        {
            SameRow(g.Rows[DefaultRows.Length + i], laid[i]);
        }
    }

    [Fact]
    public void Append_HodLayoutRows_BelowVanilla_ValuesThenNote()
    {
        float top = UixCharacterStatsDrawerLayout.ContentHeight(DefaultRows);
        IReadOnlyList<UixStatsDrawerRow> laid = UixForeignStatRowLayout.Append(top, ContentWidth, UixHydrateOrDiedrateStats.LayoutRows);
        Assert.Equal(6, laid.Count);
        NearRect(new UixRect(0f, top + 100f, ContentWidth, 26f), laid[5].Row);
        Assert.Equal(laid[5].Row, laid[5].Label);
        Assert.Equal(default(UixRect), laid[5].Value);
        Near(126f, UixForeignStatRowLayout.Height(top, UixHydrateOrDiedrateStats.LayoutRows));
    }

    // ---------- UixHydrateOrDiedrateStats: constants and rows ----------

    [Fact]
    public void Hod_Constants()
    {
        Assert.Equal("hydrateordiedrate", UixHydrateOrDiedrateStats.ModId);
        Assert.Equal("2.5.11", UixHydrateOrDiedrateStats.CheckedVersion);
        Assert.Equal("HydrateOrDiedrate.patches.CharacterExtraDialogsPatch", UixHydrateOrDiedrateStats.PatchTypeName);
        Assert.Equal("ExtraUI", UixHydrateOrDiedrateStats.RowBuilderName);
        Assert.Equal("CharacterExtraDialogs.ComposeStatsGui", UixHydrateOrDiedrateStats.Target);
        Assert.Equal("hydrateordiedrate_thirst", UixHydrateOrDiedrateStats.ThirstValueKey);
        Assert.Equal("hydrateordiedrate_coolingBonuses", UixHydrateOrDiedrateStats.CoolingBonusesKey);
        Assert.Equal(26f, UixHydrateOrDiedrateStats.CoolingBonusesHeight);
    }

    [Fact]
    public void Hod_Rows_KeysInHodOrder()
    {
        (string, string)[] expected =
        {
            ("hydrateordiedrate_thirstStaticText", "hydrateordiedrate_thirst"),
            ("hydrateordiedrate_thirstRateStaticText", "hydrateordiedrate_thirstrate"),
            ("nutritionDeficitStaticText", "nutritionDeficit"),
            ("hydrateordiedrate_delayStaticText", "hydrateordiedrate_delay"),
            ("coolingStaticText", "cooling"),
        };
        Assert.Equal(expected, UixHydrateOrDiedrateStats.Rows.Select(r => (r.LabelKey, r.ValueKey)));
        Assert.Equal(UixHydrateOrDiedrateStats.ThirstValueKey, UixHydrateOrDiedrateStats.Rows[0].ValueKey);
    }

    [Fact]
    public void Hod_Rows_KeysUniqueAndDistinctFromCoolingBonuses()
    {
        string[] all = UixHydrateOrDiedrateStats.Rows.SelectMany(r => new[] { r.LabelKey, r.ValueKey })
            .Append(UixHydrateOrDiedrateStats.CoolingBonusesKey).ToArray();
        Assert.Equal(all.Length, all.Distinct(StringComparer.Ordinal).Count());
        Assert.All(all, k => Assert.False(string.IsNullOrWhiteSpace(k)));
    }

    [Fact]
    public void Hod_LayoutRows_FiveValueRowsThenNote26()
    {
        UixForeignStatRow[] expected =
        {
            new(V), new(V), new(V), new(V), new(V), new(N, 26f),
        };
        Assert.Equal(expected, UixHydrateOrDiedrateStats.LayoutRows);
        Assert.Equal(UixHydrateOrDiedrateStats.Rows.Count + 1, UixHydrateOrDiedrateStats.LayoutRows.Count);
        Assert.Equal(UixHydrateOrDiedrateStats.CoolingBonusesHeight, UixHydrateOrDiedrateStats.LayoutRows[^1].Height);
    }

    [Fact]
    public void Hod_RowsAndLayoutRows_AreReadOnly_AndStable()
    {
        Assert.Throws<NotSupportedException>(() => ((IList<(string, string)>)UixHydrateOrDiedrateStats.Rows)[0] = ("x", "y"));
        Assert.Throws<NotSupportedException>(() => ((IList<UixForeignStatRow>)UixHydrateOrDiedrateStats.LayoutRows)[0] = new UixForeignStatRow(H));
        Assert.Same(UixHydrateOrDiedrateStats.Rows, UixHydrateOrDiedrateStats.Rows);
        Assert.Same(UixHydrateOrDiedrateStats.LayoutRows, UixHydrateOrDiedrateStats.LayoutRows);
    }

    // ---------- UixHydrateOrDiedrateStats.HonouredHooks ----------

    private const string Hod = UixHydrateOrDiedrateStats.ModId;
    private const string Known = UixHydrateOrDiedrateStats.PatchTypeName;

    private static UixHonouredHook HookFor(string owner) => new(owner, UixPatchKind.Transpiler, UixHydrateOrDiedrateStats.Target);

    private static IReadOnlyList<UixHonouredHook> Hooks(params (string Owner, string? PatchType)[] transpilers)
        => UixHydrateOrDiedrateStats.HonouredHooks(transpilers);

    [Fact]
    public void HonouredHooks_NullOrEmpty_None()
    {
        Assert.Empty(UixHydrateOrDiedrateStats.HonouredHooks(null));
        Assert.Empty(Hooks());
    }

    [Fact]
    public void HonouredHooks_KnownTranspiler_OneHook()
    {
        Assert.Equal(new[] { HookFor(Hod) }, Hooks((Hod, Known)));
    }

    [Fact]
    public void HonouredHooks_KnownTranspilerTwice_OneHook()
    {
        Assert.Equal(new[] { HookFor(Hod) }, Hooks((Hod, Known), (Hod, Known)));
    }

    [Fact]
    public void HonouredHooks_OwnerIsTrimmed()
    {
        Assert.Equal(new[] { HookFor(Hod) }, Hooks(("  hydrateordiedrate\t", Known)));
    }

    [Fact]
    public void HonouredHooks_MixedCaseOwners_DedupedCaseInsensitive_FirstSpellingKept()
    {
        Assert.Equal(new[] { HookFor("HydrateOrDiedrate") }, Hooks(("HydrateOrDiedrate", Known), ("hydrateordiedrate", Known), (" HYDRATEORDIEDRATE ", Known)));
    }

    [Theory]
    [InlineData("Some.Other.Mod.Patches.ThirstPatch")]
    [InlineData(null)]
    [InlineData("")]
    public void HonouredHooks_OwnerWithExtraTranspilerFromAnotherType_None(string? otherType)
    {
        Assert.Empty(Hooks((Hod, Known), (Hod, otherType)));
        Assert.Empty(Hooks((Hod, otherType), (Hod, Known))); // order does not matter
    }

    [Fact]
    public void HonouredHooks_ExtraTranspiler_OwnerMatchedCaseInsensitive()
    {
        Assert.Empty(Hooks(("HydrateOrDiedrate", Known), ("  hydrateordiedrate ", "HydrateOrDiedrate.patches.OtherPatch")));
    }

    [Theory]
    [InlineData("hydrateordiedrate.patches.characterextradialogspatch")]
    [InlineData(" HydrateOrDiedrate.patches.CharacterExtraDialogsPatch")]
    [InlineData("HydrateOrDiedrate.patches.CharacterExtraDialogsPatch ")]
    [InlineData("HydrateOrDiedrate.Patches.CharacterExtraDialogsPatch")]
    public void HonouredHooks_TypeName_ComparesOrdinal(string nearMiss)
    {
        Assert.Empty(Hooks((Hod, nearMiss)));
        Assert.Empty(Hooks((Hod, Known), (Hod, nearMiss))); // the near miss is an unknown transpiler
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void HonouredHooks_BlankOwner_Skipped(string? owner)
    {
        Assert.Empty(Hooks((owner!, Known)));
        // A blank owner's other transpiler does not block a real owner.
        Assert.Equal(new[] { HookFor(Hod) }, Hooks((owner!, "Unknown.Type"), (Hod, Known)));
    }

    [Fact]
    public void HonouredHooks_SeveralOwners_EachDecidedAlone_InInputOrder()
    {
        IReadOnlyList<UixHonouredHook> hooks = Hooks(
            ("b.fork", Known),
            (Hod, Known),
            ("c.fork", Known),
            ("c.fork", "C.Fork.Extra"),
            ("unrelated", "Unrelated.Patch"));
        Assert.Equal(new[] { HookFor("b.fork"), HookFor(Hod) }, hooks);
    }

    [Fact]
    public void HonouredHooks_OnlyUnknownTranspilers_None()
    {
        Assert.Empty(Hooks(("other.mod", "Other.Patch"), (Hod, "HydrateOrDiedrate.patches.OtherPatch")));
    }

    [Fact]
    public void HonouredHooks_ResultHonoursTheRealPatch_InDecide()
    {
        IReadOnlyList<UixHonouredHook> hooks = Hooks((Hod, Known));
        var patch = new UixForeignPatch(Hod, UixPatchKind.Transpiler, UixTargetRole.Compose, UixHydrateOrDiedrateStats.Target);
        Assert.True(UixCompatClassifier.IsHonoured(patch, hooks));
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { patch }, honoured: hooks));
        Assert.Equal(UixCompatOutcome.Yielded,
            UixCompatClassifier.Decide(UixCompatMode.Auto, new[] { patch }, honoured: Hooks((Hod, Known), (Hod, "X.Y"))).Outcome);
    }
}
