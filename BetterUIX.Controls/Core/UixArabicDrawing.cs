using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Arabic text on Cairo (<see cref="UixArabicText"/> holds the rules): which font has which joined letters, what a string drawn on a context
/// becomes, where wrapped lines go and where the caret is. The mod patches Cairo's text calls and passes every string through
/// <see cref="OnDraw"/>, so callers draw and measure logical text as always. Without the patch (<see cref="IsActive"/> false) everything here
/// leaves text alone. Main thread or any thread that draws text; never throws.
/// </summary>
public static class UixArabicDrawing
{
    /// <summary>Kept faces; a game session uses a handful.</summary>
    private const int MaxFaces = 32;

    private static readonly object Gate = new();
    private static readonly Dictionary<nint, FaceGlyphs> Faces = new();

    /// <summary>Strings already in visual order that still hold plain Arabic characters (marks, digits, letters without joined forms).</summary>
    private static readonly ConditionalWeakTable<string, object> Ordered = new();
    private static readonly object OrderedMarker = new();
    private static volatile bool active;

    [ThreadStatic]
    private static int asDrawn;

    [ThreadStatic]
    private static int editing;

    /// <summary>Whether Cairo's text calls go through <see cref="OnDraw"/> (set by the patch: <c>ArabicText</c> in betteruix-vanilla.json).</summary>
    public static bool IsActive
    {
        get => active;
        set => active = value;
    }

    /// <summary>Whether text fields put caret and selection where <see cref="CaretX"/> and <see cref="SelectionSpans"/> say (set by the patch).</summary>
    public static bool OrdersTextFields { get; set; }

    /// <summary>
    /// Whether the loaded language is written from right to left (never the configured language: GUI text follows <c>Lang.CurrentLocale</c>).
    /// Then lines with Arabic are right-to-left paragraphs; in other languages the first strong character of a string decides.
    /// </summary>
    public static bool IsRtlLanguage => active && IsRtlLocale(Lang.CurrentLocale);

    /// <summary>Whether a language code is one written in the Arabic script (<c>ar</c> is the game's; mods add others).</summary>
    public static bool IsRtlLocale(string? locale)
    {
        ReadOnlySpan<char> code = locale.AsSpan().Trim();
        int region = code.IndexOfAny('-', '_');
        if (region >= 0)
        {
            code = code[..region];
        }
        return code.Equals("ar", StringComparison.OrdinalIgnoreCase) || code.Equals("fa", StringComparison.OrdinalIgnoreCase)
            || code.Equals("ur", StringComparison.OrdinalIgnoreCase) || code.Equals("ckb", StringComparison.OrdinalIgnoreCase)
            || code.Equals("ps", StringComparison.OrdinalIgnoreCase) || code.Equals("ug", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// What Cairo has to draw or measure for <paramref name="text"/> on <paramref name="ctx"/> (its current font face decides which joined
    /// letters can be used). The same instance without Arabic, for text that is already ordered, and when anything fails.
    /// </summary>
    public static string OnDraw(Context ctx, string text)
    {
        if (!UixArabicText.Contains(text) || !active || asDrawn > 0)
        {
            return text;
        }
        try
        {
            if (Ordered.TryGetValue(text, out _) || UixArabicText.IsShaped(text))
            {
                return text;
            }
            Func<char, bool> glyphs = GlyphsOf(ctx);
            bool rtl = IsRtlLanguage;
            return rtl && editing > 0 && OrdersTextFields
                ? UixArabicText.Map(text, rtl: true, glyphs).Text
                : UixArabicText.ToVisual(text, rtl ? true : null, glyphs);
        }
        catch (Exception)
        {
            // Text drawing never breaks: worst case the letters stay unjoined.
            return text;
        }
    }

    /// <summary>
    /// While <paramref name="on"/> (until the matching call with false), strings drawn on this thread are a text field's own lines: spaces at the
    /// end go to the left end of an Arabic line, where the caret is, instead of staying on the right.
    /// </summary>
    public static void SetEditing(bool on) => editing = Math.Max(0, editing + (on ? 1 : -1));

    /// <summary>The caret's x for a caret before character <paramref name="position"/> of a text field's <paramref name="line"/>.</summary>
    public static double CaretX(CairoFont font, string line, int position)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(line);
        int at = Math.Clamp(position, 0, line.Length);
        return EditedLine(font, line) is { } visual
            ? visual.CaretX(at, s => Measure(font, s).XAdvance)
            : font.GetTextExtents(line.Substring(0, at)).XAdvance;
    }

    /// <summary>The caret position a click at <paramref name="x"/> means, or null for a line that needs no ordering (vanilla's answer stands).</summary>
    public static int? CaretAt(CairoFont font, string line, double x)
    {
        ArgumentNullException.ThrowIfNull(font);
        return EditedLine(font, line)?.PositionAt(x, s => Measure(font, s).XAdvance);
    }

    /// <summary>Where the characters from <paramref name="start"/> to before <paramref name="end"/> are, or null like <see cref="CaretAt"/>.</summary>
    public static IReadOnlyList<(double Left, double Right)>? SelectionSpans(CairoFont font, string line, int start, int end)
    {
        ArgumentNullException.ThrowIfNull(font);
        return EditedLine(font, line)?.Spans(start, end, s => Measure(font, s).XAdvance);
    }

    /// <summary>Whether moving to the next character of a text field's line goes to the left: a line with Arabic in a right-to-left language.</summary>
    public static bool ReadsRightToLeft(string? line)
        => OrdersTextFields && UixArabicText.Contains(line) && !UixArabicText.IsShaped(line) && IsRtlLanguage;

    /// <summary>
    /// In a right-to-left language: orders the lines <c>TextDrawUtil.Lineize</c> made from <paramref name="text"/> as right-to-left paragraphs
    /// (each paragraph with Arabic in it, its Latin lines too) and, with <paramref name="align"/> and more than one line, lines them up on the
    /// right of the widest one. The block of text keeps its place and size, so a layout made for left-to-right text still fits. Changes the
    /// given lines: only for lines made for one drawing. Nothing in other languages.
    /// </summary>
    public static void OrderLines(CairoFont font, string? text, TextLine[]? lines, bool align)
    {
        if (!IsRtlLanguage || lines is null || font is null || !UixArabicText.Contains(text) || UixArabicText.IsShaped(text))
        {
            return;
        }
        try
        {
            var texts = new string[lines.Length];
            double widest = 0;
            int visible = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                texts[i] = lines[i].Text ?? "";
                if (!string.IsNullOrWhiteSpace(texts[i]))
                {
                    visible++;
                    widest = Math.Max(widest, lines[i].Bounds.X + lines[i].Bounds.Width);
                }
            }
            bool[] ends = UixTextLineOrder.EndsWithBreak(text!, texts);
            Func<char, bool> glyphs = GlyphsOf(font);
            int first = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (!ends[i] && i < lines.Length - 1)
                {
                    continue;
                }
                if (Array.Exists(texts[first..(i + 1)], UixArabicText.Contains))
                {
                    for (int l = first; l <= i; l++)
                    {
                        OrderLine(font, lines[l], texts[l], glyphs, align && visible > 1 ? widest : null);
                    }
                }
                first = i + 1;
            }
        }
        catch (Exception)
        {
            // Lines not ordered here are ordered one by one when they are drawn.
        }
    }

    /// <summary>Marks <paramref name="text"/> as ordered: <see cref="OnDraw"/> leaves this instance alone.</summary>
    internal static string MarkOrdered(string text)
    {
        if (UixArabicText.Contains(text))
        {
            Ordered.AddOrUpdate(text, OrderedMarker);
        }
        return text;
    }

    /// <summary>Measures a string that is already in visual order.</summary>
    internal static TextExtents Measure(CairoFont font, string visual)
    {
        asDrawn++;
        try
        {
            return font.GetTextExtents(visual);
        }
        finally
        {
            asDrawn--;
        }
    }

    /// <summary>Which characters <paramref name="font"/> can draw.</summary>
    internal static Func<char, bool> GlyphsOf(CairoFont font)
    {
        font.SetupContext(CairoFont.FontMeasuringContext);
        return GlyphsOf(CairoFont.FontMeasuringContext);
    }

    private static void OrderLine(CairoFont font, TextLine line, string text, Func<char, bool> glyphs, double? rightEdge)
    {
        string shown = text.TrimEnd(' ');
        string ink = shown.TrimStart(' ');
        if (ink.Length == 0)
        {
            return;
        }
        line.Text = MarkOrdered(UixArabicText.Map(ink, rtl: true, glyphs).Text);
        double indent = shown.Length == ink.Length ? 0 : font.GetTextExtents(text[..(shown.Length - ink.Length)]).XAdvance;
        TextExtents extents = Measure(font, line.Text);
        double x = line.Bounds.X;
        line.Bounds.X = rightEdge is { } edge ? Math.Max(x, edge - indent - extents.XBearing - extents.Width) : x;
        line.Bounds.Width = extents.Width;
    }

    private static UixVisualLine? EditedLine(CairoFont font, string? line)
    {
        if (!ReadsRightToLeft(line))
        {
            return null;
        }
        try
        {
            return UixArabicText.Map(line!.TrimEnd('\r', '\n'), rtl: true, GlyphsOf(font));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Func<char, bool> GlyphsOf(Context ctx)
    {
        FontFace face = ctx.GetContextFontFace();
        lock (Gate)
        {
            // Cairo keeps one face per family, slant and weight while someone holds it: holding it makes its address a key.
            if (Faces.TryGetValue(face.Handle, out FaceGlyphs? known))
            {
                face.Dispose();
                return known.Has;
            }
            if (Faces.Count >= MaxFaces)
            {
                foreach (FaceGlyphs old in Faces.Values)
                {
                    old.Face.Dispose();
                }
                Faces.Clear();
            }
            var glyphs = new FaceGlyphs(face);
            Faces.Add(face.Handle, glyphs);
            return glyphs.Has;
        }
    }

    /// <summary>
    /// Which characters a face can draw, found out from pixels (<see cref="UixGlyphCheck"/>: Cairo reports no missing characters) and
    /// remembered per character.
    /// </summary>
    private sealed class FaceGlyphs
    {
        private const int Size = 48;
        private readonly Dictionary<char, bool> known = new();
        private byte[][]? missing;

        public FaceGlyphs(FontFace face)
        {
            Face = face;
        }

        public FontFace Face { get; }

        public bool Has(char c)
        {
            lock (Gate)
            {
                if (!known.TryGetValue(c, out bool has))
                {
                    try
                    {
                        // An unassigned character and a private-use one: what the font shows for a character it does not have.
                        missing ??= new[] { Draw("\u0378"), Draw("\uE83A") };
                        has = UixGlyphCheck.AllDrawn(new[] { Draw(c.ToString()) }, missing);
                    }
                    catch (Exception)
                    {
                        has = false;
                    }
                    known.Add(c, has);
                }
                return has;
            }
        }

        private byte[] Draw(string text)
        {
            using var surface = new ImageSurface(Format.Argb32, Size, Size);
            using (var ctx = new Context(surface))
            {
                ctx.SetContextFontFace(Face);
                ctx.SetFontSize(26.0);
                ctx.MoveTo(8.0, 32.0);
                ctx.ShowText(text);
            }
            surface.Flush();
            var pixels = new byte[surface.Stride * Size];
            Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
            return pixels;
        }
    }
}
