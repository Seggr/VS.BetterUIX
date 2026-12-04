using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A row of a <see cref="UixList"/>: title, optional muted subtitle, optional leading icon (drawn in an
/// avatar box) and an optional trailing meta text or badge.
/// </summary>
public sealed record UixListItem(string Title, string? Subtitle = null, UixIcon? Icon = null, string? Meta = null, bool Enabled = true)
{
    /// <summary>Trailing badge text (shown instead of <see cref="Meta"/> when set).</summary>
    public string? Badge { get; init; }

    public UixBadgeVariant BadgeVariant { get; init; } = UixBadgeVariant.Outline;
}

/// <summary>An entry of a <see cref="UixConfigList"/>: a section header or a setting row.</summary>
public sealed record UixConfigEntry(string Label, string? Description = null, float ControlHeight = 0f, bool IsSection = false)
{
    /// <summary>A small uppercase section header.</summary>
    public static UixConfigEntry Section(string title) => new(title, IsSection: true);

    /// <summary>A setting row whose trailing control is <paramref name="controlHeight"/> tall (unscaled).</summary>
    public static UixConfigEntry Row(string label, string? description, float controlHeight) => new(label, description, controlHeight);
}

/// <summary>Horizontal alignment of a table column.</summary>
public enum UixTableAlign
{
    Start,
    End,
}

/// <summary>
/// A <see cref="UixTable"/> column. <see cref="Width"/> &gt; 0 fixes the width; otherwise the column shares the
/// free width by <see cref="Flex"/>, never below <see cref="MinWidth"/> (unscaled).
/// </summary>
public sealed record UixTableColumn(string Header, float Width = 0f, float Flex = 1f, float MinWidth = 0f,
    UixTableAlign Align = UixTableAlign.Start, bool Sortable = true);

/// <summary>What a table cell shows.</summary>
public enum UixTableCellKind
{
    Text,
    Badge,
    Progress,
}

/// <summary>
/// A table cell: text, a badge or a thin progress bar. <see cref="SortValue"/> sorts numerically (cells
/// without one sort by text, after numbers).
/// </summary>
public sealed record UixTableCell(string Text, double? SortValue = null)
{
    public static readonly UixTableCell Empty = new("");

    public UixTableCellKind Kind { get; init; } = UixTableCellKind.Text;

    public UixBadgeVariant BadgeVariant { get; init; } = UixBadgeVariant.Outline;

    /// <summary>Progress cells: the value 0..100.</summary>
    public float Progress { get; init; }

    public UixFeedbackTone Tone { get; init; } = UixFeedbackTone.Info;

    public static UixTableCell Of(string text) => new(text ?? "");

    /// <summary>A number, shown as <paramref name="text"/> (default: the number) and sorted by value.</summary>
    public static UixTableCell Number(double value, string? text = null)
        => new(text ?? value.ToString(System.Globalization.CultureInfo.InvariantCulture), value);

    public static UixTableCell BadgeOf(string text, UixBadgeVariant variant = UixBadgeVariant.Outline)
        => new(text ?? "") { Kind = UixTableCellKind.Badge, BadgeVariant = variant };

    /// <summary>A progress bar of <paramref name="value"/> (0..100) in <paramref name="tone"/>, sorted by value.</summary>
    public static UixTableCell ProgressOf(float value, UixFeedbackTone tone)
        => new(value.ToString("0", System.Globalization.CultureInfo.InvariantCulture), value)
        {
            Kind = UixTableCellKind.Progress,
            Progress = Math.Clamp(value, 0f, 100f),
            Tone = tone,
        };
}

/// <summary>A named swatch of a colour picker.</summary>
public sealed record UixColorSwatch(string Name, UixColor Color);

/// <summary>Theme-derived swatch lists.</summary>
public static class UixColorSwatches
{
    /// <summary>The theme's colour roles except shadow and overlay (the playground picker's swatch row).</summary>
    public static IReadOnlyList<UixColorSwatch> FromTheme(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new[]
        {
            new UixColorSwatch("background", c.Background),
            new UixColorSwatch("surface", c.Surface),
            new UixColorSwatch("surface-raised", c.SurfaceRaised),
            new UixColorSwatch("primary", c.Primary),
            new UixColorSwatch("on-primary", c.OnPrimary),
            new UixColorSwatch("secondary", c.Secondary),
            new UixColorSwatch("on-secondary", c.OnSecondary),
            new UixColorSwatch("danger", c.Danger),
            new UixColorSwatch("on-danger", c.OnDanger),
            new UixColorSwatch("success", c.Success),
            new UixColorSwatch("warning", c.Warning),
            new UixColorSwatch("border", c.Border),
            new UixColorSwatch("text", c.Text),
            new UixColorSwatch("text-muted", c.TextMuted),
            new UixColorSwatch("focus-ring", c.FocusRing),
        };
    }

    /// <summary>Every colour role (the token view), in the playground's order.</summary>
    public static IReadOnlyList<UixColorSwatch> AllRoles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var list = new List<UixColorSwatch>(FromTheme(theme));
        list.Insert(list.FindIndex(s => s.Name == "focus-ring") + 1, new UixColorSwatch("overlay", theme.Colors.Overlay));
        list.Add(new UixColorSwatch("shadow", theme.Colors.Shadow));
        return list;
    }
}
