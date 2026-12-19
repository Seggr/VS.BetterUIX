using System;
using System.Collections.Generic;
using System.Text;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Extra HUD status bars (TODO-0469): every GuiElementStatbar another HUD (a mod's, or a vanilla one other than HudStatbar) shows in the
// hotbar band of the lower screen half (UixHudPlacement.IsStatusBarCandidate) is treated like the built-in vitals bars. Pure and
// Harmony-free; the mod finds the bars at runtime (BetterUIX/Vanilla/HudExtraStatbars.cs).

/// <summary>
/// The fill colour of an extra HUD status bar (TODO-0469; first case: HydrateOrDiedrate's thirst bar). The built-in vitals map their
/// GuiStyle colours to theme tokens (<see cref="UixStatbarStyles.BarColor"/>); a bar with its own caller colour gets a style class of its
/// own, <see cref="ClassPrefix"/> + owner mod id + "." + element key (<see cref="ClassName"/>, e.g.
/// <c>hud.statbar.hydrateordiedrate.thirststatsbar</c>), registered on first sight with <see cref="Defaults"/>: the bar's own colour made
/// opaque like the built-in fills (<see cref="DefaultColor"/>). A style document (<c>ModConfig/betteruix-styles</c>, playground Style
/// exporter) naming that class overrides it; the drawn bar colour is the class's Normal <c>FillFrom</c> (<see cref="BarColor"/>), from which
/// the stat bar paint derives its gradient, ghost, flash ring and glow exactly like for the built-in bars. Playground mirror:
/// <c>HUD_EXTRA_STATBAR_CLASS_PREFIX</c> in <c>playground/js/interfaces.js</c>.
/// </summary>
public static class UixExtraStatbarStyles
{
    /// <summary>Prefix of every extra HUD status bar class.</summary>
    public const string ClassPrefix = "hud.statbar.";

    /// <summary>Owner segment used when the owning mod is unknown.</summary>
    public const string UnknownOwner = "mod";

    /// <summary>Key segment used when the bar has no usable element key.</summary>
    public const string UnknownKey = "bar";

    /// <summary>
    /// The class of the bar with element key <paramref name="key"/> in a HUD of mod <paramref name="owner"/>: <see cref="ClassPrefix"/> +
    /// owner + "." + key, each segment lower-cased, every character outside a-z, 0-9, '_' and '-' replaced by '-', runs of '-' collapsed and
    /// trimmed; an empty segment becomes <see cref="UnknownOwner"/> / <see cref="UnknownKey"/>.
    /// </summary>
    public static string ClassName(string? owner, string? key)
        => ClassPrefix + Segment(owner, UnknownOwner) + "." + Segment(key, UnknownKey);

    /// <summary>
    /// The default fill: <paramref name="own"/> (the bar's caller colour) at alpha 1, like the opaque built-in fills; the theme primary when
    /// the bar has no colour or a fully transparent one.
    /// </summary>
    public static UixColor DefaultColor(UixTheme theme, UixColor? own)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return own is { } c && c.A > 0f && float.IsFinite(c.R) && float.IsFinite(c.G) && float.IsFinite(c.B)
            ? c.WithAlpha(1f)
            : theme.Colors.Primary.WithAlpha(1f);
    }

    /// <summary>The built-in class default for a bar with colour <paramref name="own"/>: every state the flat <see cref="DefaultColor"/> fill.</summary>
    public static UixStateStyles Defaults(UixTheme theme, UixColor? own)
        => UixStateStyles.Uniform(new UixVisual().WithFill(DefaultColor(theme, own)));

    /// <summary>The bar colour a resolved class gives: its Normal <c>FillFrom</c>.</summary>
    public static UixColor BarColor(UixStateStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        return styles.Normal.FillFrom;
    }

    private static string Segment(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }
        var sb = new StringBuilder(raw.Length);
        bool dash = false;
        foreach (char ch in raw.Trim().ToLowerInvariant())
        {
            bool keep = ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '_';
            if (keep)
            {
                sb.Append(ch);
                dash = false;
            }
            else if (!dash && sb.Length > 0)
            {
                sb.Append('-');
                dash = true;
            }
        }
        string s = sb.ToString().TrimEnd('-');
        return s.Length == 0 ? fallback : s;
    }
}

/// <summary>
/// How extra HUD status bars (TODO-0469) take part in the cinematic HUD fade (<see cref="UixVanillaUiConfig.CinematicHudFade"/>): their HUDs
/// fade and slide with <see cref="UixHudFadeElement.Vitals"/>, and their values wake the vitals like satiety does (crossing one of the
/// bar's own segment lines, or a jump beyond the satiety epsilon). A bar its owner sets flashing (<c>ShouldFlash</c>, the stat bar's own
/// low-value warning) wakes the vitals too; there is no fixed critical fraction, because a mod bar may be low by design (experience,
/// progress).
/// </summary>
public static class UixExtraStatbars
{
    /// <summary>
    /// The bar's fill fraction (value - min) / (max - min), clamped to 0..1; null when the range is empty or a value is not finite (no
    /// bar to read, like <see cref="UixHudFadeRules.Fraction"/>).
    /// </summary>
    public static float? Fraction(float value, float min, float max)
    {
        if (!float.IsFinite(value) || !float.IsFinite(min) || !float.IsFinite(max) || !(max > min))
        {
            return null;
        }
        return Math.Clamp((value - min) / (max - min), 0f, 1f);
    }

    /// <summary>
    /// Whether an extra bar changed enough to wake the vitals since its reference sample: its raw value crossed one of its segment lines
    /// (<paramref name="lineInterval"/>, <see cref="UixHudFadeRules.CrossedLine"/>; ignored when not positive) or its fraction moved more
    /// than <paramref name="epsilon"/> (<see cref="UixHudFadeRules.ChangedBeyond"/>). The caller moves its references only when this fires,
    /// so a slow drain accumulates until it reaches the next line (the satiety rule).
    /// </summary>
    public static bool ShouldWake(float? referenceValue, float? value, float? referenceFraction, float? fraction, float lineInterval, float epsilon)
        => UixHudFadeRules.CrossedLine(referenceValue, value, lineInterval) || UixHudFadeRules.ChangedBeyond(referenceFraction, fraction, epsilon);
}

/// <summary>
/// Elements another HUD draws over the vitals bars (TODO-0469 follow-up; first case: HydrateOrDiedrate 2.5.12's nutrition-deficit overlay,
/// <c>HudElementNutritionDeficitBar</c> / <c>GuiElementCustomStatbar</c>, a baked texture with 0.5-black segment ticks laid over the
/// satiety bar, which stayed visible as a row of ticks while the vitals were faded). Such an element is not a stat bar, so it is found by
/// geometry, never by mod or type: an element of a HUD other than the vitals and hotbar HUDs is a vitals overlay when at least
/// <see cref="MinCoveredFraction"/> of its area lies on the vitals bars (vanilla health / satiety / oxygen and the extra HUD status bars,
/// <see cref="UixExtraStatbarStyles"/>), each grown by <see cref="ToleranceUnits"/> x GUI scale. The HUD holding one fades and slides with
/// the vitals group like an extra bar's HUD (<see cref="UixExtraStatbars"/>).
/// </summary>
public static class UixVitalsOverlays
{
    /// <summary>How far (GUI units, times the GUI scale) a vitals bar is grown when testing overlap: covers ticks, strokes and blur a few
    /// pixels beyond the bar and owners that align one unit off (HoD's overlay sits 1 unit left of the satiety bar).</summary>
    public const float ToleranceUnits = 4f;

    /// <summary>The share of an element's area that must lie on the (grown) vitals bars for it to count as their overlay.</summary>
    public const float MinCoveredFraction = 0.5f;

    /// <summary>
    /// Whether <paramref name="element"/> (render pixels) is drawn over the vitals bars <paramref name="bars"/> (render pixels):
    /// <see cref="CoveredFraction"/> with the bars grown by <see cref="ToleranceUnits"/> x <paramref name="scale"/> is at least
    /// <see cref="MinCoveredFraction"/>. False for an empty or non-finite element or when there are no bars.
    /// </summary>
    public static bool IsOverlay(UixRect element, IReadOnlyList<UixRect> bars, float scale)
        => CoveredFraction(element, bars, ToleranceUnits * UixPixel.SafeScale(scale)) >= MinCoveredFraction;

    /// <summary>
    /// The share (0..1) of <paramref name="element"/>'s area covered by the union of <paramref name="bars"/>, each grown by
    /// <paramref name="tolerance"/> pixels (negative or non-finite: 0). Overlapping bars count once (exact union). 0 for an empty or
    /// non-finite element; empty or non-finite bars are ignored.
    /// </summary>
    public static float CoveredFraction(UixRect element, IReadOnlyList<UixRect> bars, float tolerance)
    {
        ArgumentNullException.ThrowIfNull(bars);
        if (!IsUsable(element))
        {
            return 0f;
        }
        float grow = float.IsFinite(tolerance) && tolerance > 0f ? tolerance : 0f;
        var parts = new List<UixRect>(bars.Count);
        foreach (UixRect bar in bars)
        {
            if (!IsUsable(bar))
            {
                continue;
            }
            UixRect clipped = element.Intersect(bar.Inflate(grow));
            if (clipped.Width > 0f && clipped.Height > 0f)
            {
                parts.Add(clipped);
            }
        }
        if (parts.Count == 0)
        {
            return 0f;
        }
        double area = (double)element.Width * element.Height;
        return (float)Math.Clamp(UnionArea(parts) / area, 0d, 1d);
    }

    private static bool IsUsable(UixRect r)
        => float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height) && r.Width > 0f && r.Height > 0f;

    /// <summary>Exact union area of a few rectangles (coordinate compression; the bar lists are tiny).</summary>
    private static double UnionArea(List<UixRect> rects)
    {
        var xs = new List<float>(rects.Count * 2);
        var ys = new List<float>(rects.Count * 2);
        foreach (UixRect r in rects)
        {
            xs.Add(r.X);
            xs.Add(r.Right);
            ys.Add(r.Y);
            ys.Add(r.Bottom);
        }
        xs.Sort();
        ys.Sort();
        double total = 0d;
        for (int i = 0; i + 1 < xs.Count; i++)
        {
            float x0 = xs[i];
            float x1 = xs[i + 1];
            if (!(x1 > x0))
            {
                continue;
            }
            for (int j = 0; j + 1 < ys.Count; j++)
            {
                float y0 = ys[j];
                float y1 = ys[j + 1];
                if (!(y1 > y0))
                {
                    continue;
                }
                foreach (UixRect r in rects)
                {
                    if (r.X <= x0 && r.Right >= x1 && r.Y <= y0 && r.Bottom >= y1)
                    {
                        total += (double)(x1 - x0) * (y1 - y0);
                        break;
                    }
                }
            }
        }
        return total;
    }
}
