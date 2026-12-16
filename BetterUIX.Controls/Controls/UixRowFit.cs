using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Pure width rules for a row of buttons or tabs whose labels are measured at the font ACTUALLY drawn (the player's UI font weight
/// included: a Bold / ExtraBold / Black choice makes every label wider; <c>UixButton.MeasureWidth</c> and Cairo measuring already go
/// through the weight remap). A design width is a MINIMUM, not a cap: each item grows to fit its content (<see cref="Grow"/>), and a
/// row that no longer fits its container is squeezed (<see cref="Fit"/>) first out of the items' spare room, and only as a last resort
/// below what their content needs (only then do labels end in the ellipsis, STYLE-GUIDE §6 TY-06). Unscaled GUI units; results are
/// whole units (R9) and never negative. Playground mirror: <c>rowGrow</c> / <c>rowFit</c> / <c>rowTotal</c> / <c>rowPlace</c> in
/// <c>playground/js/controls-consts.js</c>.
/// </summary>
public static class UixRowFit
{
    /// <summary>
    /// Per item max(<paramref name="preferred"/>, ceil(<paramref name="required"/>)): the design width, widened to the content when the
    /// content is wider. Non-finite or negative entries count as 0; a missing <paramref name="required"/> entry counts as 0.
    /// </summary>
    public static float[] Grow(IReadOnlyList<float> preferred, IReadOnlyList<float> required)
    {
        ArgumentNullException.ThrowIfNull(preferred);
        ArgumentNullException.ThrowIfNull(required);
        var widths = new float[preferred.Count];
        for (int i = 0; i < widths.Length; i++)
        {
            float need = i < required.Count ? MathF.Ceiling(Fin(required[i])) : 0f;
            widths[i] = Math.Max(Fin(preferred[i]), need);
        }
        return widths;
    }

    /// <summary>One item: max(<paramref name="preferred"/>, ceil(<paramref name="required"/>)), see <see cref="Grow"/>.</summary>
    public static float Grow(float preferred, float required) => Math.Max(Fin(preferred), MathF.Ceiling(Fin(required)));

    /// <summary>Total length of a row: the widths plus <paramref name="gap"/> between neighbours (non-finite / negative count as 0).</summary>
    public static float Total(IReadOnlyList<float> widths, float gap)
    {
        ArgumentNullException.ThrowIfNull(widths);
        float sum = 0f;
        for (int i = 0; i < widths.Count; i++)
        {
            sum += Fin(widths[i]);
        }
        return sum + Math.Max(0, widths.Count - 1) * Fin(gap);
    }

    /// <summary>
    /// Fits a row of <paramref name="widths"/> (usually <see cref="Grow"/>n) into <paramref name="available"/> with <paramref name="gap"/>
    /// between neighbours. Fits already: unchanged. Too wide: first every item wider than its <paramref name="required"/> content gives
    /// back its spare room, in proportion to it, until the row fits; if that is not enough, every item sits at its content width and the
    /// rest is taken from all items in proportion to their widths (the last resort, where labels ellipsize). The widths are floored to
    /// whole units so the row never exceeds <paramref name="available"/>. A non-finite or non-positive <paramref name="available"/> means
    /// no room at all (every width 0 when the gaps alone fill it); a missing <paramref name="required"/> entry counts as 0.
    /// </summary>
    public static float[] Fit(IReadOnlyList<float> widths, IReadOnlyList<float> required, float available, float gap)
    {
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(required);
        int n = widths.Count;
        var result = new float[n];
        for (int i = 0; i < n; i++)
        {
            result[i] = Fin(widths[i]);
        }
        float room = Fin(available) - Math.Max(0, n - 1) * Fin(gap);
        float sum = 0f;
        for (int i = 0; i < n; i++)
        {
            sum += result[i];
        }
        if (n == 0 || sum <= room)
        {
            return result;
        }
        if (!(room > 0f))
        {
            Array.Clear(result);
            return result;
        }

        float excess = sum - room;
        float slack = 0f;
        var spare = new float[n];
        for (int i = 0; i < n; i++)
        {
            float need = i < required.Count ? MathF.Ceiling(Fin(required[i])) : 0f;
            spare[i] = Math.Max(0f, result[i] - need);
            slack += spare[i];
        }
        if (slack >= excess)
        {
            // Step 1: the spare room above the content is enough.
            for (int i = 0; i < n; i++)
            {
                result[i] = MathF.Floor(result[i] - excess * spare[i] / slack);
            }
            return result;
        }

        // Step 2 (last resort): every item at its content width, then all shrunk in proportion.
        float atContent = 0f;
        for (int i = 0; i < n; i++)
        {
            result[i] -= spare[i];
            atContent += result[i];
        }
        float factor = atContent > 0f ? room / atContent : 0f;
        for (int i = 0; i < n; i++)
        {
            result[i] = Math.Max(0f, MathF.Floor(result[i] * factor));
        }
        return result;
    }

    /// <summary>
    /// A dialog's button row in one call: every item's design width <paramref name="preferred"/> grown to its measured
    /// <paramref name="required"/> width (<see cref="Grow(IReadOnlyList{float}, IReadOnlyList{float})"/>), fitted into
    /// <paramref name="width"/> with at least <paramref name="gap"/> between neighbours (<see cref="Fit"/>), then placed: the first
    /// <paramref name="leftCount"/> items packed from the left edge (<paramref name="x"/>), the last <paramref name="rightCount"/> packed
    /// against the right edge, the items between them centred in the row (floor((width - group) / 2), STYLE-GUIDE R9) and pushed
    /// inwards only as far as needed to keep <paramref name="gap"/> to the side groups. <paramref name="required"/> null (or a missing
    /// entry) = nothing measured: the design widths, exactly where a fixed-width layout puts them. Counts are clamped to the item count
    /// (left first). One rect per item, <paramref name="y"/> / <paramref name="height"/> as given.
    /// </summary>
    public static UixRect[] Row(IReadOnlyList<float> preferred, IReadOnlyList<float>? required, int leftCount, int rightCount, float x, float y,
        float width, float height, float gap)
    {
        ArgumentNullException.ThrowIfNull(preferred);
        IReadOnlyList<float> need = required ?? Array.Empty<float>();
        float[] w = Fit(Grow(preferred, need), need, width, gap);
        int n = w.Length;
        int left = Math.Clamp(leftCount, 0, n);
        int right = Math.Clamp(rightCount, 0, n - left);
        float g = Fin(gap);
        float x0 = float.IsFinite(x) ? x : 0f;
        float end = x0 + Fin(width);
        var xs = new float[n];

        float cursor = x0;
        for (int i = 0; i < left; i++)
        {
            xs[i] = cursor;
            cursor += w[i] + g;
        }
        float leftEnd = left > 0 ? cursor : x0;

        cursor = end;
        for (int i = n - 1; i >= n - right; i--)
        {
            cursor -= w[i];
            xs[i] = cursor;
            cursor -= g;
        }
        float rightStart = right > 0 ? cursor + g : end;

        int midFrom = left;
        int midTo = n - right;
        if (midTo > midFrom)
        {
            float group = 0f;
            for (int i = midFrom; i < midTo; i++)
            {
                group += w[i];
            }
            group += (midTo - midFrom - 1) * g;
            float mx = x0 + MathF.Floor((Fin(width) - group) * 0.5f);
            mx = Math.Min(mx, rightStart - (right > 0 ? g : 0f) - group);
            mx = Math.Max(mx, leftEnd);
            for (int i = midFrom; i < midTo; i++)
            {
                xs[i] = mx;
                mx += w[i] + g;
            }
        }

        float h = Fin(height);
        var rects = new UixRect[n];
        for (int i = 0; i < n; i++)
        {
            rects[i] = new UixRect(xs[i], y, w[i], h);
        }
        return rects;
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
