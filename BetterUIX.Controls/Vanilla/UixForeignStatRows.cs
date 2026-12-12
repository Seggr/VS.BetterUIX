using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>One row another mod adds to the stats drawer, to be laid out on the drawer's own columns (<see cref="UixForeignStatRowLayout"/>).</summary>
/// <param name="Kind">The row kind: <see cref="UixStatsDrawerRowKind.Value"/> (label + value text), <see cref="UixStatsDrawerRowKind.Bar"/>,
/// <see cref="UixStatsDrawerRowKind.Note"/> (one full-width element, e.g. a rich text) or <see cref="UixStatsDrawerRowKind.Header"/>.</param>
/// <param name="Height">The row height; 0, negative or non-finite = the kind's default (<see cref="UixCharacterStatsDrawerLayout.HeaderHeight"/>
/// for headings, else <see cref="UixCharacterStatsDrawerLayout.RowHeight"/>).</param>
public readonly record struct UixForeignStatRow(UixStatsDrawerRowKind Kind, float Height = 0f);

/// <summary>
/// Pure layout for rows another mod adds to the character stats drawer through vanilla's contract, placed for vanilla's two fixed
/// columns (labels at x 0, values at x 165, 120 wide): appended below a given content y on the drawer's own columns, exactly like
/// <see cref="UixCharacterStatsDrawerLayout.Compute"/> lays out its rows (label column <see cref="UixCharacterStatsDrawerLayout.ValueLabelWidth"/>
/// or <see cref="UixCharacterStatsDrawerLayout.BarLabelWidth"/>, <see cref="UixCharacterStatsDrawerLayout.ColumnGap"/>, the value column
/// filling the rest of the content width, rows stacked at their heights without gaps; a heading gets
/// <see cref="UixCharacterStatsDrawerLayout.SectionGap"/> above it). Content coordinates, unscaled.
/// </summary>
public static class UixForeignStatRowLayout
{
    /// <summary>
    /// Lays out <paramref name="rows"/> (null = none) from content y <paramref name="top"/> down, in a content
    /// <paramref name="contentWidth"/> wide (negative / non-finite values → 0). Value rows: label (0, y, ValueLabelWidth, h), value
    /// (ValueLabelWidth + ColumnGap, y, rest, h); bar rows like the drawer's nutrition bars (bar vertically centred,
    /// <see cref="UixCharacterStatsDrawerLayout.BarHeight"/> high); notes and headings: the whole row as the label, no value. A heading
    /// gets <see cref="UixCharacterStatsDrawerLayout.SectionGap"/> above it when it is not at content y 0.
    /// </summary>
    public static IReadOnlyList<UixStatsDrawerRow> Append(float top, float contentWidth, IReadOnlyList<UixForeignStatRow>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return Array.Empty<UixStatsDrawerRow>();
        }
        float width = Finite(contentWidth);
        float y = Finite(top);
        var laid = new UixStatsDrawerRow[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            UixForeignStatRow spec = rows[i];
            UixStatsDrawerRowKind kind = spec.Kind;
            if (kind == UixStatsDrawerRowKind.Header && y > 0f)
            {
                y += UixCharacterStatsDrawerLayout.SectionGap;
            }
            float h = HeightOf(spec);
            var row = new UixRect(0f, y, width, h);
            laid[i] = kind switch
            {
                UixStatsDrawerRowKind.Bar => Columns(kind, row, UixCharacterStatsDrawerLayout.BarLabelWidth,
                    y + (h - UixCharacterStatsDrawerLayout.BarHeight) / 2f, UixCharacterStatsDrawerLayout.BarHeight),
                UixStatsDrawerRowKind.Value => Columns(kind, row, UixCharacterStatsDrawerLayout.ValueLabelWidth, y, h),
                _ => new UixStatsDrawerRow(kind, row, row, default),
            };
            y += h;
        }
        return laid;
    }

    /// <summary>Total height of <paramref name="rows"/> appended below content y <paramref name="top"/> (headings' section gaps included).</summary>
    public static float Height(float top, IReadOnlyList<UixForeignStatRow>? rows)
    {
        IReadOnlyList<UixStatsDrawerRow> laid = Append(top, 0f, rows);
        return laid.Count == 0 ? 0f : laid[^1].Row.Bottom - Finite(top);
    }

    /// <summary>The height a row takes: its own when positive and finite, else the kind's default.</summary>
    public static float HeightOf(UixForeignStatRow row)
    {
        if (float.IsFinite(row.Height) && row.Height > 0f)
        {
            return row.Height;
        }
        return row.Kind == UixStatsDrawerRowKind.Header ? UixCharacterStatsDrawerLayout.HeaderHeight : UixCharacterStatsDrawerLayout.RowHeight;
    }

    private static UixStatsDrawerRow Columns(UixStatsDrawerRowKind kind, UixRect row, float labelWidth, float valueY, float valueHeight)
    {
        float valueX = labelWidth + UixCharacterStatsDrawerLayout.ColumnGap;
        return new UixStatsDrawerRow(kind, row, row with { Width = labelWidth },
            new UixRect(valueX, valueY, Math.Max(0f, row.Width - valueX), valueHeight));
    }

    private static float Finite(float value) => float.IsFinite(value) ? Math.Max(0f, value) : 0f;
}

/// <summary>
/// What BetterUIX knows about HydrateOrDiedrate's stats rows (mod id <see cref="ModId"/>, checked against <see cref="CheckedVersion"/>),
/// in one place, for the stats drawer's compat bridge (config <c>BridgeHydrateOrDiedrateStats</c>). HydrateOrDiedrate puts a transpiler on
/// vanilla <c>CharacterExtraDialogs.ComposeStatsGui</c> (<see cref="Target"/>; patch class <see cref="PatchTypeName"/>) that calls its
/// private static <see cref="RowBuilderName"/>(<c>CharacterExtraDialogs</c>, <c>ICoreClientAPI</c>, <c>GuiDialog.DlgComposers</c>) just
/// before the composer's <c>Compose(bool)</c>. The builder adds five label (static text) / value (dynamic text) pairs placed for vanilla's
/// 0 / 165 columns below the <c>"rangedweaponchargespeed"</c> value (<see cref="Rows"/>) and one rich text (<see cref="CoolingBonusesKey"/>,
/// 160 x 26), caches them in a static field it refreshes on every full run (its <c>UpdateStats</c> postfix updates them), and returns early
/// when thirst is off, there is no <c>"playerstats"</c> composer, or <see cref="ThirstValueKey"/> already exists on it.
/// Pure (Harmony-free); the mod side resolves the members by name.
/// </summary>
public static class UixHydrateOrDiedrateStats
{
    /// <summary>HydrateOrDiedrate's modinfo id; VS's automatic patching also uses it as the Harmony owner id.</summary>
    public const string ModId = "hydrateordiedrate";

    /// <summary>The HydrateOrDiedrate version this bridge was written and checked against.</summary>
    public const string CheckedVersion = "2.5.11";

    /// <summary>Full name of HydrateOrDiedrate's patch class (declares the transpiler, the row builder and the UpdateStats postfix).</summary>
    public const string PatchTypeName = "HydrateOrDiedrate.patches.CharacterExtraDialogsPatch";

    /// <summary>The private static row builder the transpiler calls.</summary>
    public const string RowBuilderName = "ExtraUI";

    /// <summary>The compat report name of the transpiled method (<c>Type.Method</c>, like <see cref="UixForeignPatch.Target"/>).</summary>
    public const string Target = "CharacterExtraDialogs.ComposeStatsGui";

    /// <summary>The thirst value key: the builder does nothing when the composer already has it.</summary>
    public const string ThirstValueKey = "hydrateordiedrate_thirst";

    /// <summary>The cooling bonuses rich text (one or two short lines in a small font, empty when there are none).</summary>
    public const string CoolingBonusesKey = "hydrateordiedrate_coolingBonuses";

    /// <summary>Height HydrateOrDiedrate gives the cooling bonuses rich text (room for its two lines).</summary>
    public const float CoolingBonusesHeight = 26f;

    /// <summary>The label / value key pairs, in HydrateOrDiedrate's order (hydration, thirst rate, nutrition deficit, hydration delay, cooling).</summary>
    public static IReadOnlyList<(string LabelKey, string ValueKey)> Rows { get; } = Array.AsReadOnly(new[]
    {
        ("hydrateordiedrate_thirstStaticText", ThirstValueKey),
        ("hydrateordiedrate_thirstRateStaticText", "hydrateordiedrate_thirstrate"),
        ("nutritionDeficitStaticText", "nutritionDeficit"),
        ("hydrateordiedrate_delayStaticText", "hydrateordiedrate_delay"),
        ("coolingStaticText", "cooling"),
    });

    /// <summary>
    /// The drawer rows for <see cref="Rows"/> then the cooling bonuses: one <see cref="UixStatsDrawerRowKind.Value"/> row per pair (default
    /// height) and one <see cref="UixStatsDrawerRowKind.Note"/> row <see cref="CoolingBonusesHeight"/> high, in that order.
    /// </summary>
    public static IReadOnlyList<UixForeignStatRow> LayoutRows { get; } = Array.AsReadOnly(
        Rows.Select(_ => new UixForeignStatRow(UixStatsDrawerRowKind.Value))
            .Append(new UixForeignStatRow(UixStatsDrawerRowKind.Note, CoolingBonusesHeight))
            .ToArray());

    /// <summary>
    /// The hooks the stats drawer honours for HydrateOrDiedrate, from every transpiler-kind patch on <see cref="Target"/> as
    /// (Harmony owner, full name of the patch method's declaring type): each owner that has a transpiler from <see cref="PatchTypeName"/>
    /// and no transpiler-kind patch from any other type there gets one <see cref="UixHonouredHook"/> (owner, Transpiler, <see cref="Target"/>).
    /// An owner with an additional, unknown transpiler is not honoured (BetterUIX reproduces only the known one, so the feature yields
    /// as before). Blank owners are skipped; the type name compares ordinal; null input = none.
    /// </summary>
    public static IReadOnlyList<UixHonouredHook> HonouredHooks(IEnumerable<(string Owner, string? PatchType)>? transpilers)
    {
        if (transpilers is null)
        {
            return Array.Empty<UixHonouredHook>();
        }
        var known = new List<string>();
        var other = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string owner, string? patchType) in transpilers)
        {
            if (string.IsNullOrWhiteSpace(owner))
            {
                continue;
            }
            string id = owner.Trim();
            if (string.Equals(patchType, PatchTypeName, StringComparison.Ordinal))
            {
                if (!known.Contains(id, StringComparer.OrdinalIgnoreCase))
                {
                    known.Add(id);
                }
            }
            else
            {
                other.Add(id);
            }
        }
        return known.Where(id => !other.Contains(id)).Select(id => new UixHonouredHook(id, UixPatchKind.Transpiler, Target)).ToArray();
    }
}
