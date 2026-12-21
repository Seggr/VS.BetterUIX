using System;
using System.Collections.Generic;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Italic text in a script the italic face does not have. Cairo's toy API never borrows a character from another font: Arial's italic and
/// bold italic cuts have no Arabic, so italic Arabic comes out as boxes although the upright cut has it. The mod names every face a font
/// selects (<see cref="Selected"/>) and wraps Cairo's text calls: a string with a character only the upright cut has is drawn and measured
/// in the upright cut (<see cref="Use"/>, <see cref="Restore"/>), every other string keeps its italics. Found out from pixels per face and
/// character (<see cref="UixGlyphCheck.NeedsUpright"/>), never from a font's or language's name. Any thread that draws text; never throws.
/// </summary>
public static class UixUprightText
{
    /// <summary>Kept slanted faces; a game session uses one or two.</summary>
    private const int MaxFaces = 16;

    /// <summary>Text up to here (Latin-1) is never asked about: every text font has it, and it is nearly all text.</summary>
    private const char LastCommon = '\u00FF';

    private static readonly object Gate = new();
    private static readonly Dictionary<(string Family, FontSlant Slant, FontWeight Weight), SlantedFace> Faces = new();

    // What was last selected on this thread's two contexts, the game's measuring one and the one being drawn on: asking Cairo for the face
    // costs a sixth of a text call. Null: upright.
    [ThreadStatic]
    private static Context? measuring, drawing;

    [ThreadStatic]
    private static SlantedFace? measuringFace, drawingFace;

    /// <summary>
    /// Notes the face just selected on <paramref name="ctx"/>. Cairo does not tell a face's family or slant, so the selecting side has to.
    /// </summary>
    public static void Selected(Context ctx, string family, FontSlant slant, FontWeight weight)
    {
        SlantedFace? face = null;
        try
        {
            face = slant == FontSlant.Normal ? null : Slanted(ctx, (family, slant, weight));
        }
        catch (Exception)
        {
            // Unknown face: its text stays as it is.
        }
        if (ReferenceEquals(ctx, CairoFont.FontMeasuringContext))
        {
            measuring = ctx;
            measuringFace = face;
        }
        else
        {
            drawing = ctx;
            drawingFace = face;
        }
    }

    /// <summary>
    /// Selects the upright cut on <paramref name="ctx"/> when its slanted face cannot draw <paramref name="text"/> and the upright one can.
    /// Returns the slanted face for <see cref="Restore"/> after the text call, or null when nothing changed.
    /// </summary>
    public static FontFace? Use(Context ctx, string? text)
    {
        SlantedFace? slanted = ReferenceEquals(ctx, drawing) ? drawingFace : ReferenceEquals(ctx, measuring) ? measuringFace : null;
        if (slanted is null || !text.AsSpan().ContainsAnyExceptInRange('\0', LastCommon) || UixFaceGlyphs.IsProbing)
        {
            return null;
        }
        FontFace? current = null;
        try
        {
            lock (Gate)
            {
                if (!slanted.IsDisposed && slanted.NeedsUpright(text!))
                {
                    // Something may have selected another face since (a restored context): then it is left alone.
                    current = ctx.GetContextFontFace();
                    if (current.Handle == slanted.Handle)
                    {
                        ctx.SetContextFontFace(slanted.Upright);
                        return current;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Text drawing never breaks: worst case the text stays slanted.
        }
        current?.Dispose();
        return null;
    }

    private static SlantedFace Slanted(Context ctx, (string Family, FontSlant Slant, FontWeight Weight) key)
    {
        lock (Gate)
        {
            if (!Faces.TryGetValue(key, out SlantedFace? face))
            {
                if (Faces.Count >= MaxFaces)
                {
                    foreach (SlantedFace old in Faces.Values)
                    {
                        old.Dispose();
                    }
                    Faces.Clear();
                }
                // Cairo keeps one face per family, slant and weight while someone holds it: holding it keeps its address.
                face = new SlantedFace(ctx.GetContextFontFace(), key.Family, key.Weight);
                Faces.Add(key, face);
            }
            return face;
        }
    }

    /// <summary>Puts the face back that <see cref="Use"/> returned (nothing for null).</summary>
    public static void Restore(Context ctx, FontFace? slanted)
    {
        if (slanted is null)
        {
            return;
        }
        try
        {
            ctx.SetContextFontFace(slanted);
            slanted.Dispose();
        }
        catch (Exception)
        {
            // The next SetupContext selects a face again.
        }
    }

    /// <summary>A slanted face with its upright cut; both held. Used under <see cref="Gate"/>.</summary>
    private sealed class SlantedFace : IDisposable
    {
        private readonly string family;
        private readonly FontWeight weight;
        private readonly UixFaceGlyphs slanted;
        private readonly Dictionary<char, bool> onlyUpright = new();
        private UixFaceGlyphs? upright;

        public SlantedFace(FontFace face, string family, FontWeight weight)
        {
            slanted = new UixFaceGlyphs(face);
            this.family = family;
            this.weight = weight;
        }

        public nint Handle => slanted.Face.Handle;

        public bool IsDisposed { get; private set; }

        public FontFace Upright => UprightGlyphs().Face;

        public bool NeedsUpright(string text)
        {
            foreach (char c in text)
            {
                if (c <= LastCommon)
                {
                    continue;
                }
                if (!onlyUpright.TryGetValue(c, out bool needed))
                {
                    needed = UixGlyphCheck.NeedsUpright(c.ToString(), slanted.Has, u => UprightGlyphs().Has(u));
                    onlyUpright.Add(c, needed);
                }
                if (needed)
                {
                    return true;
                }
            }
            return false;
        }

        private UixFaceGlyphs UprightGlyphs()
        {
            if (upright is null)
            {
                using var surface = new ImageSurface(Format.Argb32, 1, 1);
                using var ctx = new Context(surface);
                ctx.SelectFontFace(family, FontSlant.Normal, weight);
                upright = new UixFaceGlyphs(ctx.GetContextFontFace());
            }
            return upright;
        }

        public void Dispose()
        {
            IsDisposed = true;
            slanted.Face.Dispose();
            upright?.Face.Dispose();
        }
    }
}
