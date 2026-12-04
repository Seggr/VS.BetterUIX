using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// Section headers, field labels and hints for the Selection / Navigation views (all Uix labels, so they
/// draw over cards), with measured line heights. Each helper returns the y below what it added.
/// </summary>
internal sealed class ShowcaseText
{
    public const double HeaderGap = 6;
    public const double LabelGap = 6;
    public const double HintGap = 6;

    public ShowcaseText(UixTheme theme)
    {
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

    /// <summary>Field label (small, medium weight).</summary>
    public double Label(GuiComposer composer, string text, double x, double y, double w, bool enabled = true, string? key = null)
    {
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, LabelLine), UixTextSize.Sm, UixFontWeight.Medium, enabled: enabled, key: key);
        return y + LabelLine + LabelGap;
    }

    /// <summary>One line of muted hint text (keep it short enough for <paramref name="w"/>).</summary>
    public double Hint(GuiComposer composer, string text, double x, double y, double w, string? key = null)
    {
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, HintLine), UixTextSize.Sm, tone: UixLabelTone.Muted, key: key);
        return y + HintLine;
    }
}
