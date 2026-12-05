using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// Section headers, field labels and hints for the Selection / Navigation views (all Uix labels, so they
/// draw over cards), with measured heights: text that wraps at the given width takes as many lines as it needs, so the
/// next element never overlaps it. Each helper returns the y below what it added.
/// </summary>
internal sealed class ShowcaseText
{
    private readonly UixTheme theme;

    public const double HeaderGap = 6;
    public const double LabelGap = 6;
    public const double HintGap = 6;

    public ShowcaseText(UixTheme theme)
    {
        this.theme = theme ?? throw new ArgumentNullException(nameof(theme));
        HeaderLine = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Bold, theme));
        LabelLine = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Medium, theme));
        HintLine = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
    }

    public double HeaderLine { get; }

    public double LabelLine { get; }

    public double HintLine { get; }

    /// <summary>Section header (small, bold).</summary>
    public double Header(GuiComposer composer, string text, double x, double y, double w, string? key = null)
    {
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, HeaderLine), UixTextSize.Sm, UixFontWeight.Bold, key: key);
        return y + HeaderLine + HeaderGap;
    }

    /// <summary>Field label (small, medium weight), wrapped at <paramref name="w"/>.</summary>
    public double Label(GuiComposer composer, string text, double x, double y, double w, bool enabled = true, string? key = null)
    {
        double h = MeasureLabel(text, w);
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, h), UixTextSize.Sm, UixFontWeight.Medium, enabled: enabled, key: key);
        return y + h + LabelGap;
    }

    /// <summary>Muted hint text, wrapped at <paramref name="w"/> (as many lines as it needs).</summary>
    public double Hint(GuiComposer composer, string text, double x, double y, double w, string? key = null)
    {
        double h = MeasureHint(text, w);
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, h), UixTextSize.Sm, tone: UixLabelTone.Muted, key: key);
        return y + h;
    }

    /// <summary>Unscaled height of a <see cref="Label"/> of <paramref name="text"/> wrapped at <paramref name="w"/> (at least one line).</summary>
    public double MeasureLabel(string text, double w) => Measure(text, UixFontWeight.Medium, w, LabelLine);

    /// <summary>Unscaled height of a <see cref="Hint"/> of <paramref name="text"/> wrapped at <paramref name="w"/> (at least one line).</summary>
    public double MeasureHint(string text, double w) => Measure(text, null, w, HintLine);

    private double Measure(string text, UixFontWeight? weight, double w, double line)
        => Math.Max(line, Math.Ceiling(UixLabel.Measure(text, UixTextSize.Sm, weight, w, theme).Height));
}
