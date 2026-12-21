using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Rich text (VTML) in a right-to-left language. Vanilla lays the components (text, links, icons, items) of a line out from left to right and
/// each draws its own part, so the parts need an order of their own: after the layout, every line of a paragraph with Arabic in it is put
/// into visual order as one text (<see cref="UixTextLineOrder.Arrange"/>). A component's bounds move with its text, so links, icons and item
/// tooltips react where they are drawn. More than one line: lined up on the right of the widest one, which keeps the block's size
/// (<c>MaxLineWidth</c> sizes tooltips and HUD boxes).
/// </summary>
public static class UixArabicRichText
{
    private static readonly Action<RichTextComponentBase, LineRectangled[]>? SetBounds = BoundsSetter();

    /// <summary>
    /// Orders the lines <paramref name="element"/> was just laid out in (call after <c>CalcHeightAndPositions</c>, which starts from fresh
    /// lines every time). <paramref name="flowPath"/>: the element's space beside floating components. Nothing in other languages; never throws.
    /// </summary>
    public static void Order(GuiElementRichtext element, TextFlowPath[]? flowPath)
    {
        if (element?.Components is not { Length: > 0 } components || !UixArabicDrawing.IsRtlLanguage
            || !components.Any(c => c is RichTextComponent text && UixArabicText.Contains(text.DisplayText)))
        {
            return;
        }
        try
        {
            List<List<Line>> paragraphs = Paragraphs(components);
            double widest = 0;
            int visible = 0;
            foreach (Line line in paragraphs.SelectMany(p => p))
            {
                widest = Math.Max(widest, line.Right);
                visible += line.Right > line.Left ? 1 : 0;
            }
            foreach (List<Line> paragraph in paragraphs)
            {
                if (paragraph.Any(l => l.Parts.Any(p => UixArabicText.Contains(p.Text)))
                    && !paragraph.Any(l => l.Parts.Any(p => UixArabicText.IsShaped(p.Text))))
                {
                    foreach (Line line in paragraph)
                    {
                        OrderLine(line, visible > 1 ? widest : null, flowPath);
                    }
                }
            }
            Apply(paragraphs);
        }
        catch (Exception)
        {
            // The components keep vanilla's places (or the ones set so far); each still draws its own text joined.
        }
    }

    /// <summary>One component's part of a line. <see cref="Text"/> is null for a component that is not plain text (icon, item, key cap).</summary>
    private sealed record Part(RichTextComponentBase Component, int Index, LineRectangled Bounds, string? Text, double Width)
    {
        public List<UixPlacedRun>? Runs { get; set; }
    }

    private sealed class Line
    {
        public List<Part> Parts { get; } = new();
        public double Left => Parts.Count == 0 ? 0 : Parts[0].Bounds.X;
        public double Right => Parts.Count == 0 ? 0 : Parts[^1].Bounds.X + Parts[^1].Width;
    }

    private static List<List<Line>> Paragraphs(RichTextComponentBase[] components)
    {
        var paragraphs = new List<List<Line>> { new() { new Line() } };
        void Break(bool paragraphEnds)
        {
            if (paragraphEnds)
            {
                paragraphs.Add(new List<Line>());
            }
            paragraphs[^1].Add(new Line());
        }
        void Add(Part part) => paragraphs[^1][^1].Parts.Add(part);

        foreach (RichTextComponentBase component in components)
        {
            if (component?.BoundsPerLine is not { } bounds || component.Float is EnumFloat.Left or EnumFloat.Right)
            {
                continue;
            }
            if (component.Float == EnumFloat.None)
            {
                Break(paragraphEnds: true);
                continue;
            }
            if (component is RichTextComponent text and not HotkeyComponent && text.Lines is { } lines && lines.Length == bounds.Length)
            {
                string[] texts = Array.ConvertAll(lines, l => l.Text ?? "");
                bool[] ends = UixTextLineOrder.EndsWithBreak(text.DisplayText ?? "", texts);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (i > 0)
                    {
                        Break(ends[i - 1]);
                    }
                    // Vanilla adds the space after a component to its last line's width.
                    double padding = i == lines.Length - 1 ? GuiElement.scaled(component.PaddingRight) : 0;
                    Add(new Part(component, i, bounds[i], texts[i], Math.Max(0, bounds[i].Width - padding)));
                }
                continue;
            }
            for (int i = 0; i < bounds.Length; i++)
            {
                Line current = paragraphs[^1][^1];
                if (current.Parts.Count > 0 && bounds[i].X < current.Right - 1)
                {
                    Break(paragraphEnds: false);
                }
                Add(new Part(component, i, bounds[i], null, bounds[i].Width));
            }
        }
        return paragraphs;
    }

    private static void OrderLine(Line line, double? widest, TextFlowPath[]? flowPath)
    {
        if (line.Parts.Count == 0)
        {
            return;
        }
        CairoFont font = line.Parts.Select(p => (p.Component as RichTextComponent)?.Font).FirstOrDefault(f => f is not null)
            ?? CairoFont.WhiteSmallText();
        List<UixPlacedRun> runs = UixTextLineOrder.Arrange(
            line.Parts.ConvertAll(p => new UixLinePiece(p.Text, p.Bounds.X, p.Width)),
            rtl: true,
            (part, text) => UixArabicDrawing.Measure(((RichTextComponent)line.Parts[part].Component).Font, text).Width,
            UixArabicDrawing.GlyphsOf(font));
        double shift = widest is { } edge ? RightShift(line, runs, edge, flowPath) : 0;
        foreach (UixPlacedRun run in runs)
        {
            (line.Parts[run.Piece].Runs ??= new List<UixPlacedRun>()).Add(run with { X = run.X + shift });
        }
    }

    /// <summary>How far the line moves to end at the block's right side; 0 for centred or right-aligned text, which vanilla places itself.</summary>
    private static double RightShift(Line line, List<UixPlacedRun> runs, double widest, TextFlowPath[]? flowPath)
    {
        if (line.Parts.Any(p => p.Component is RichTextComponent { Font.Orientation: not EnumTextOrientation.Left }))
        {
            return 0;
        }
        double y = line.Parts.Min(p => p.Bounds.Y);
        TextFlowPath? beside = flowPath?.FirstOrDefault(f => f.Y1 <= y && f.Y2 >= y);
        double edge = beside is null ? widest : Math.Min(widest, beside.X2);
        double indent = Math.Max(0, line.Left - (beside?.X1 ?? 0));
        UixPlacedRun last = runs.MaxBy(r => r.X + r.Width);
        // Widths are ink widths: the ink of a text starts a little right of its place.
        double bearing = line.Parts[last.Piece] is { Text: not null, Component: RichTextComponent text }
            ? UixArabicDrawing.Measure(text.Font, last.Text).XBearing
            : 0;
        return Math.Max(0, edge - indent - last.X - bearing - last.Width);
    }

    private static void Apply(List<List<Line>> paragraphs)
    {
        IEnumerable<IGrouping<RichTextComponentBase, Part>> ordered = paragraphs.SelectMany(p => p).SelectMany(l => l.Parts)
            .GroupBy(p => p.Component).Where(g => g.Any(p => p.Runs is not null));
        foreach (IGrouping<RichTextComponentBase, Part> group in ordered)
        {
            if (group.Key is not RichTextComponent text || group.Any(p => p.Text is null))
            {
                foreach (Part part in group.Where(p => p.Runs is not null))
                {
                    part.Bounds.X = part.Runs![0].X;
                }
                continue;
            }
            var lines = new List<TextLine>();
            foreach (Part part in group)
            {
                TextLine line = text.Lines[part.Index];
                if (part.Runs is null)
                {
                    lines.Add(line);
                    continue;
                }
                if (part.Runs.Count > 1 && SetBounds is null)
                {
                    // Another game build: the part keeps one place, its text is ordered when drawn.
                    line.Bounds.X = part.Runs.Min(r => r.X);
                    lines.Add(line);
                    continue;
                }
                foreach (UixPlacedRun run in part.Runs)
                {
                    lines.Add(new TextLine
                    {
                        Text = UixArabicDrawing.MarkOrdered(run.Text),
                        Bounds = new LineRectangled(run.X, line.Bounds.Y, run.Width, line.Bounds.Height) { Ascent = line.Bounds.Ascent },
                        LeftSpace = line.LeftSpace,
                        RightSpace = line.RightSpace,
                        NextOffsetX = line.NextOffsetX,
                    });
                }
            }
            if (SetBounds is null)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    text.BoundsPerLine[i].X = lines[i].Bounds.X;
                    text.BoundsPerLine[i].Width = lines[i].Bounds.Width;
                    lines[i].Bounds = text.BoundsPerLine[i];
                }
                text.Lines = lines.ToArray();
                continue;
            }
            text.Lines = lines.ToArray();
            SetBounds(text, lines.ConvertAll(l => l.Bounds).ToArray());
        }
    }

    /// <summary><c>RichTextComponentBase.BoundsPerLine</c> has a protected setter.</summary>
    private static Action<RichTextComponentBase, LineRectangled[]>? BoundsSetter()
        => typeof(RichTextComponentBase).GetProperty(nameof(RichTextComponentBase.BoundsPerLine))?.GetSetMethod(nonPublic: true) is { } setter
            ? setter.CreateDelegate<Action<RichTextComponentBase, LineRectangled[]>>()
            : null;
}
