using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Vanilla;

/// <summary>What <see cref="UixGourmandSummaryPadding.TryCorrect"/> decided.</summary>
public enum UixGourmandPaddingOutcome
{
    /// <summary>Nothing to change: GUI scale 1 (the bug has no effect), a single row, or every row already correct.</summary>
    Unchanged,

    /// <summary>Bad input (null, empty, mismatched counts, non-finite or negative values): left alone.</summary>
    UnexpectedShape,

    /// <summary>
    /// A row's padding is SMALLER than Gourmand 1.9.7's buggy formula gives (most likely a Gourmand that already divides by the GUI
    /// scale): left alone, so a fixed Gourmand is never corrected twice.
    /// </summary>
    PaddingBelowBuggyFormula,

    /// <summary>
    /// A row's padding is larger than the buggy formula gives by something that is not a whole number of spaces (the constructor's
    /// trailing-space padding): Gourmand's layout changed; left alone.
    /// </summary>
    UnexplainedPadding,

    /// <summary>The corrected paddings were computed.</summary>
    Corrected,
}

/// <summary>
/// Pure arithmetic of the Gourmand summary alignment workaround (the mod side is <c>BetterUIX.Vanilla.GourmandSummaryAlignmentPatch</c>).
/// <para>
/// Found in Gourmand 1.9.7: <c>GourmandTab.AddGourmandSummary</c> lays out a two-column table (description, value). It measures each
/// description with <c>CairoFont.GetTextExtents(description).Width</c> (DEVICE pixels, already multiplied by the GUI scale), builds
/// the description component (whose constructor turns trailing spaces into <c>t = spaces x spaceWidth</c> of unscaled PaddingRight) and
/// then does <c>PaddingRight += widest - width + 10</c>. PaddingRight is UNSCALED (<c>CalcBounds</c> applies
/// <c>GuiElement.scaled</c>), so at GUI scale <c>g</c> every value is off by <c>(g - 1) x (widest - width)</c> device pixels. The
/// correct padding is <c>t + (widest - width) / g + 10</c>, so <c>corrected = padding - (widest - width) x (1 - 1 / g)</c>, which keeps
/// each row's own <c>t</c> and the unscaled 10.
/// </para>
/// <para>
/// Shape check, per row: under the buggy formula <c>t = padding - (widest - width) - </c><see cref="DescToValueSpace"/> must be a
/// whole number of spaces (0 for a description without trailing spaces), within <see cref="PaddingTolerance"/>. A negative <c>t</c>
/// (<see cref="UixGourmandPaddingOutcome.PaddingBelowBuggyFormula"/>) or a fractional one
/// (<see cref="UixGourmandPaddingOutcome.UnexplainedPadding"/>) means the table is not the 1.9.7 layout and nothing is changed.
/// </para>
/// </summary>
public static class UixGourmandSummaryPadding
{
    /// <summary>Gourmand 1.9.7's <c>descToValueSpace</c>: the unscaled gap it adds between the two columns.</summary>
    public const double DescToValueSpace = 10;

    /// <summary>GUI scales within this of 1 count as 1 (the bug has no effect; nothing is changed).</summary>
    public const double ScaleEpsilon = 1e-4;

    /// <summary>
    /// How far (unscaled px) a row's derived trailing-space padding may be from a whole number of spaces. Tight: the widths are
    /// re-measured with the same font and text Gourmand measured, so the buggy layout reproduces to rounding error.
    /// </summary>
    public const double PaddingTolerance = 0.01;

    /// <summary>Paddings that change by less than this are left as they are.</summary>
    public const double ChangeEpsilon = 1e-6;

    /// <summary>Whether <paramref name="guiScale"/> is a usable scale other than 1 (the only case the bug shows).</summary>
    public static bool ScaleNeedsCorrection(double guiScale)
        => double.IsFinite(guiScale) && guiScale > 0 && Math.Abs(guiScale - 1) > ScaleEpsilon;

    /// <summary>
    /// The unscaled width of one space as <c>RichTextComponent</c>'s constructor computes it (vanilla 1.22.7:
    /// <c>(Width("a b") - Width("ab")) / GUIScale</c>), from the two measured device-pixel widths. 0 for unusable input.
    /// </summary>
    public static double SpaceWidth(double withSpacePx, double withoutSpacePx, double guiScale)
    {
        if (!double.IsFinite(withSpacePx) || !double.IsFinite(withoutSpacePx) || !double.IsFinite(guiScale) || guiScale <= 0)
        {
            return 0;
        }
        return Math.Max(0, (withSpacePx - withoutSpacePx) / guiScale);
    }

    /// <summary>
    /// The corrected unscaled <c>PaddingRight</c> of one description: <paramref name="padding"/> (Gourmand's value) minus
    /// <c>(widestPx - widthPx) x (1 - 1 / guiScale)</c>, never below 0. Returns <paramref name="padding"/> unchanged when the scale
    /// needs no correction (<see cref="ScaleNeedsCorrection"/>) or an input is not finite.
    /// </summary>
    /// <param name="padding">The description's PaddingRight as Gourmand set it (unscaled).</param>
    /// <param name="widestPx">The widest description of the table, from GetTextExtents (device px).</param>
    /// <param name="widthPx">This description's width, from GetTextExtents (device px).</param>
    /// <param name="guiScale">The GUI scale (read through <c>UixPixel.SafeScale</c>).</param>
    public static double CorrectedPaddingRight(double padding, double widestPx, double widthPx, double guiScale)
    {
        if (!ScaleNeedsCorrection(guiScale) || !double.IsFinite(padding) || !double.IsFinite(widestPx) || !double.IsFinite(widthPx))
        {
            return padding;
        }
        return Math.Max(0, padding - (widestPx - widthPx) * (1 - 1 / guiScale));
    }

    /// <summary>
    /// The trailing-space padding of a row under Gourmand 1.9.7's buggy formula: <c>padding - (widestPx - widthPx) - </c>
    /// <see cref="DescToValueSpace"/> (unscaled).
    /// </summary>
    public static double TrailingSpacePadding(double padding, double widestPx, double widthPx)
        => padding - (widestPx - widthPx) - DescToValueSpace;

    /// <summary>
    /// Corrects a whole summary table. <paramref name="paddings"/>[i] is the PaddingRight Gourmand gave description i,
    /// <paramref name="widthsPx"/>[i] its measured width (device px, same font and text as Gourmand measured); the widest is their
    /// maximum. <paramref name="spaceWidth"/> is the unscaled space width (<see cref="SpaceWidth"/>; 0 when unknown: then only rows
    /// without trailing spaces pass the shape check). <see cref="UixGourmandPaddingOutcome.Corrected"/> sets
    /// <paramref name="corrected"/> to the new paddings (same order); otherwise it is null. See <see cref="UixGourmandPaddingOutcome"/>
    /// for the other results; at GUI scale 1 the result is <see cref="UixGourmandPaddingOutcome.Unchanged"/> before any shape check.
    /// </summary>
    public static UixGourmandPaddingOutcome TryCorrect(IReadOnlyList<double>? paddings, IReadOnlyList<double>? widthsPx, double guiScale,
        double spaceWidth, out double[]? corrected)
    {
        corrected = null;
        if (paddings is null || widthsPx is null || paddings.Count == 0 || paddings.Count != widthsPx.Count)
        {
            return UixGourmandPaddingOutcome.UnexpectedShape;
        }
        double widest = 0;
        for (int i = 0; i < paddings.Count; i++)
        {
            double p = paddings[i];
            double w = widthsPx[i];
            if (!double.IsFinite(p) || !double.IsFinite(w) || p < 0 || w < 0)
            {
                return UixGourmandPaddingOutcome.UnexpectedShape;
            }
            widest = Math.Max(widest, w);
        }
        if (!ScaleNeedsCorrection(guiScale))
        {
            return UixGourmandPaddingOutcome.Unchanged;
        }
        double space = double.IsFinite(spaceWidth) && spaceWidth > PaddingTolerance ? spaceWidth : 0;
        for (int i = 0; i < paddings.Count; i++)
        {
            double t = TrailingSpacePadding(paddings[i], widest, widthsPx[i]);
            if (t < -PaddingTolerance)
            {
                return UixGourmandPaddingOutcome.PaddingBelowBuggyFormula;
            }
            double whole = space > 0 ? Math.Round(t / space) * space : 0;
            if (Math.Abs(t - whole) > PaddingTolerance)
            {
                return UixGourmandPaddingOutcome.UnexplainedPadding;
            }
        }
        var result = new double[paddings.Count];
        bool changed = false;
        for (int i = 0; i < paddings.Count; i++)
        {
            result[i] = CorrectedPaddingRight(paddings[i], widest, widthsPx[i], guiScale);
            changed |= Math.Abs(result[i] - paddings[i]) > ChangeEpsilon;
        }
        if (!changed)
        {
            return UixGourmandPaddingOutcome.Unchanged;
        }
        corrected = result;
        return UixGourmandPaddingOutcome.Corrected;
    }
}
