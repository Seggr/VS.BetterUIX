using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>What a JSON dialog element occupies (<see cref="UixJsonDialogLayout.Compute"/>).</summary>
public enum UixJsonElementKind
{
    /// <summary>A control in the element's rectangle (input, number input, dropdown, slider, icon button, text).</summary>
    Control,

    /// <summary>A text button: vanilla pads it 8 px left and right outside the element width.</summary>
    TextButton,

    /// <summary>A switch: a square of <see cref="UixJsonDialogLayout.SwitchSize"/> x the size multiplier.</summary>
    Switch,

    /// <summary>A column of toggle buttons (select in buttons mode with icons): <see cref="UixJsonElementSpec.ToggleCount"/> rows.</summary>
    ToggleGroup,

    /// <summary>Nothing besides the label (select in buttons mode without icons: vanilla adds no control).</summary>
    None,
}

/// <summary>
/// One JSON dialog element's input to <see cref="UixJsonDialogLayout.Compute"/>, in the JSON's units (before the size multiplier):
/// <see cref="Width"/> / <see cref="Height"/> / <see cref="PaddingLeft"/> as in the dialog asset, <see cref="LabelWidth"/> the measured label
/// (<see cref="UixJsonDialogLayout.LabelWidth"/>; 0 = no label).
/// </summary>
public readonly record struct UixJsonElementSpec(float Width, float Height, float PaddingLeft, float LabelWidth, UixJsonElementKind Kind = UixJsonElementKind.Control,
    int ToggleCount = 0);

/// <summary>One JSON dialog row (vanilla <c>DialogRow</c>: top / bottom padding and its elements).</summary>
public sealed record UixJsonRowSpec(float TopPadding, float BottomPadding, IReadOnlyList<UixJsonElementSpec> Elements);

/// <summary>
/// One element's geometry in card coordinates (unscaled, size multiplier applied, the card padding included):
/// <see cref="Key"/> is vanilla's element number (<c>"&lt;type&gt;-&lt;n&gt;"</c>, counting every element of every row from 1),
/// <see cref="Label"/> the vertically centred label line (empty without a label), <see cref="LabelHover"/> its hover area (the label width x the
/// row height), <see cref="Control"/> the control and <see cref="Toggles"/> the toggle buttons of a toggle group (vanilla's bounds, quirks included).
/// </summary>
public sealed record UixJsonElementGeometry(int Row, int Column, int Key, UixRect Label, UixRect LabelHover, UixRect Control, IReadOnlyList<UixRect> Toggles);

/// <summary>The laid-out JSON dialog: the elements and the card (themed background) size; the dialog adds <see cref="UixJsonDialogLayout.DialogMargin"/> around it.</summary>
public sealed record UixJsonDialogGeometry(IReadOnlyList<UixJsonElementGeometry> Elements, float CardWidth, float CardHeight, float Padding);

/// <summary>
/// The pure layout of the generic JSON dialog renderer (batch 7c, <c>GuiJsonDialog.ComposeDialog</c>): vanilla's element positions, sizes and
/// footprint exactly (so WorldEdit's four panels placed side by side never overlap), with the label measured in the theme font. Vanilla:
/// elements advance by their width + <see cref="ElementGap"/> (+ their left padding), a label takes its measured width + <see cref="LabelGap"/>
/// out of the element width, rows stack at their tallest element + the row paddings, everything is multiplied by the dialog's size multiplier and
/// the background fits the elements plus the dialog padding. Differences: labels are centred on the row (vanilla offsets them by a mixed-scale
/// formula that can push the background a few pixels lower), so the footprint is vanilla's or smaller.
/// </summary>
public static class UixJsonDialogLayout
{
    /// <summary>Horizontal gap after every element (vanilla 20).</summary>
    public const float ElementGap = 20f;

    /// <summary>Gap between a label and its control (vanilla 8).</summary>
    public const float LabelGap = 8f;

    /// <summary>Added to the measured label width (vanilla 1).</summary>
    public const float LabelExtra = 1f;

    /// <summary>Text buttons are padded this much left and right outside the element width (vanilla <c>WithFixedPadding(8, 0)</c>).</summary>
    public const float ButtonPaddingX = 8f;

    /// <summary>Switch edge (x the size multiplier; vanilla <c>AddSwitch(..., 30 x m, 5 x m)</c>).</summary>
    public const float SwitchSize = 30f;

    /// <summary>Switch padding (x the size multiplier).</summary>
    public const float SwitchPadding = 5f;

    /// <summary>Gap between the toggle buttons of a column (vanilla 4).</summary>
    public const float ToggleGap = 4f;

    /// <summary>Transparent margin of the dialog around the card (vanilla <c>AutosizedMainDialog.WithFixedPadding(10)</c>).</summary>
    public const float DialogMargin = 10f;

    /// <summary>Card padding when the dialog asset does not set one (vanilla <c>JsonDialogSettings.Padding</c> default).</summary>
    public const float DefaultPadding = 10f;

    /// <summary>Vanilla's tooltip width limit of JSON dialog hover texts.</summary>
    public const float TooltipMaxWidth = 350f;

    /// <summary>The JSON dialog codes converted by default (case-insensitive): the teleporter manager.</summary>
    public static IReadOnlyList<string> AllowedCodes { get; } = new[] { "tpManager" };

    /// <summary>The JSON dialog code prefixes converted by default (case-insensitive): WorldEdit's tool bar, settings, controls and tool options.</summary>
    public static IReadOnlyList<string> AllowedPrefixes { get; } = new[] { "worldedit-" };

    /// <summary>
    /// Whether a JSON dialog with <paramref name="code"/> is converted: only the known vanilla dialogs (<see cref="AllowedCodes"/>,
    /// <see cref="AllowedPrefixes"/>). Other mods' JSON dialogs stay vanilla (tier A / B restyles still apply): their code may read the
    /// auto-numbered keys of unkeyed elements or depend on vanilla's fonts and sizes.
    /// </summary>
    public static bool IsAllowed(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return false;
        }
        foreach (string allowed in AllowedCodes)
        {
            if (string.Equals(code, allowed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string prefix in AllowedPrefixes)
        {
            if (code.Length > prefix.Length && code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Vanilla's label width in JSON units: the measured text (render pixels, font already x the multiplier) / (GUI scale x multiplier) +
    /// <see cref="LabelExtra"/>. Non-finite or non-positive scales count as 1; a negative or non-finite measurement as 0.
    /// </summary>
    public static float LabelWidth(double measuredPx, double guiScale, double sizeMultiplier)
    {
        double px = double.IsFinite(measuredPx) && measuredPx > 0 ? measuredPx : 0;
        double gs = UixPixel.SafeScale(guiScale);
        double m = double.IsFinite(sizeMultiplier) && sizeMultiplier > 0 ? sizeMultiplier : 1;
        return (float)(px / (gs * m)) + LabelExtra;
    }

    /// <summary>
    /// The rectangle a label's text is drawn in. The label is an interactive dynamic text (it must render after the card, which is drawn
    /// per frame over the composer's static texture), and a dynamic text clips to its bounds, so the line gets slack the layout does not
    /// reserve: <see cref="LabelGap"/> x the multiplier to the right (edge snapping must never wrap or cut the last glyph; the text is
    /// left-aligned, the gap is empty) and at least <paramref name="lineHeight"/> tall, centred on <paramref name="label"/> (rows lower
    /// than a line). An empty <paramref name="label"/> stays empty.
    /// </summary>
    public static UixRect LabelTextRect(UixRect label, float lineHeight, double sizeMultiplier)
    {
        if (label.Width <= 0f || label.Height <= 0f)
        {
            return label;
        }
        float m = (float)(double.IsFinite(sizeMultiplier) && sizeMultiplier > 0 ? sizeMultiplier : 1.0);
        float h = float.IsFinite(lineHeight) && lineHeight > label.Height ? lineHeight : label.Height;
        return new UixRect(label.X, label.Y + (label.Height - h) / 2f, label.Width + LabelGap * m, h);
    }

    /// <summary>
    /// Splits a dynamic select's value like vanilla: <c>"v1||v2\nn1||n2\ncurrent"</c> = values, names and the current value. Throws like
    /// vanilla on a value without the three lines (the dialog then falls back to vanilla, which throws the same way).
    /// </summary>
    public static (string[] Values, string[] Names, string Current) SplitDynamicSelect(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string[] parts = value.Split(new[] { "\n" }, StringSplitOptions.None);
        string[] values = parts[0].Split(new[] { "||" }, StringSplitOptions.None);
        string[] names = parts[1].Split(new[] { "||" }, StringSplitOptions.None);
        return (values, names, parts[2]);
    }

    /// <summary>
    /// Lays out <paramref name="rows"/> like vanilla's <c>ComposeDialog</c> / <c>ComposeElement</c> with <paramref name="sizeMultiplier"/>
    /// (non-finite or non-positive = 1) and card <paramref name="padding"/> (non-finite or negative = <see cref="DefaultPadding"/>);
    /// <paramref name="labelLineHeight"/> (unscaled, multiplier applied) centres the label lines. Coordinates are relative to the card's top-left.
    /// </summary>
    public static UixJsonDialogGeometry Compute(IReadOnlyList<UixJsonRowSpec>? rows, double sizeMultiplier, double padding, float labelLineHeight)
    {
        float m = (float)(double.IsFinite(sizeMultiplier) && sizeMultiplier > 0 ? sizeMultiplier : 1.0);
        float p = (float)(double.IsFinite(padding) && padding >= 0 ? padding : DefaultPadding);
        float lh = float.IsFinite(labelLineHeight) && labelLineHeight > 0 ? labelLineHeight : 0f;
        var elements = new List<UixJsonElementGeometry>();
        float maxX = p;
        float maxY = p;
        float y = 0f;
        int key = 1;
        IReadOnlyList<UixJsonRowSpec> list = rows ?? Array.Empty<UixJsonRowSpec>();
        for (int r = 0; r < list.Count; r++)
        {
            UixJsonRowSpec? row = list[r];
            if (row is null)
            {
                continue;
            }
            y += Finite(row.TopPadding);
            float rowHeight = 0f;
            float x = 0f;
            IReadOnlyList<UixJsonElementSpec> items = row.Elements ?? Array.Empty<UixJsonElementSpec>();
            for (int c = 0; c < items.Count; c++)
            {
                UixJsonElementSpec e = items[c];
                float w = Finite(e.Width);
                float h = Finite(e.Height);
                rowHeight = Math.Max(rowHeight, h);
                x += Finite(e.PaddingLeft);
                float labelW = Math.Max(0f, Finite(e.LabelWidth));
                float num = 0f;
                UixRect label = default;
                UixRect hover = default;
                float top = p + y * m;
                if (labelW > 0f)
                {
                    float line = lh > 0f ? Math.Min(lh, h * m) : h * m;
                    label = new UixRect(p + x * m, top + Math.Max(0f, (h * m - line) / 2f), labelW * m, line);
                    hover = new UixRect(p + x * m, top, labelW * m, h * m);
                    num = labelW + LabelGap;
                    Extend(hover, ref maxX, ref maxY);
                }
                float cxu = (x + num) * m;
                float cyu = y * m;
                float cwu = Math.Max(0f, (w - num) * m);
                float chu = h * m;
                UixRect control = e.Kind switch
                {
                    UixJsonElementKind.TextButton => new UixRect(p + cxu, p + cyu, cwu + 2f * ButtonPaddingX, chu),
                    UixJsonElementKind.Switch => new UixRect(p + cxu, p + cyu, SwitchSize * m, SwitchSize * m),
                    UixJsonElementKind.None => new UixRect(p + cxu, p + cyu, 0f, 0f),
                    _ => new UixRect(p + cxu, p + cyu, cwu, chu),
                };
                var toggles = new List<UixRect>();
                if (e.Kind == UixJsonElementKind.ToggleGroup && e.ToggleCount > 0)
                {
                    // Vanilla: (int)((Height - 4n) / n) per button incl. the gap; each bound is the (already scaled) control, height per - 4,
                    // offset i x (4 + per) unscaled, then scaled AGAIN by the multiplier (x, y, width and height).
                    int n = e.ToggleCount;
                    int per = ((int)h - 4 * n) / n;
                    for (int i = 0; i < n; i++)
                    {
                        var t = new UixRect(p + cxu * m, p + cyu * m + i * (ToggleGap + per), Math.Max(0f, cwu * m), Math.Max(0f, (per - 4f) * m));
                        toggles.Add(t);
                        Extend(t, ref maxX, ref maxY);
                    }
                }
                else if (e.Kind is not UixJsonElementKind.None and not UixJsonElementKind.ToggleGroup)
                {
                    Extend(control, ref maxX, ref maxY);
                }
                elements.Add(new UixJsonElementGeometry(r, c, key, label, hover, control, toggles));
                key++;
                x += w + ElementGap;
            }
            y += rowHeight + Finite(row.BottomPadding);
        }
        return new UixJsonDialogGeometry(elements, maxX + p, maxY + p, p);
    }

    private static void Extend(UixRect rect, ref float maxX, ref float maxY)
    {
        maxX = Math.Max(maxX, rect.Right);
        maxY = Math.Max(maxY, rect.Bottom);
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}
