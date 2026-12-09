using System;
using System.Collections.Generic;
using System.Text;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Size-dependent ornate button metrics in unscaled pixels: bar height, minimum (auto) width, horizontal label
/// padding, label font size, and the frame geometry (outer rim width, corner cut, inset of the thin line, its
/// width, and the gem diamond's edge-to-edge size).
/// </summary>
public readonly record struct UixOrnateButtonMetrics(
    float Height,
    float MinWidth,
    float PaddingX,
    float FontSize,
    float Rim,
    float Cut,
    float LineInset,
    float LineWidth,
    float GemSize);

/// <summary>
/// Pure style resolution for <see cref="UixOrnateButton"/>: fixed-palette fantasy menu bars (not theme-derived).
/// The animatable part (panel gradient, ink, elevation, offset, opacity) is a <see cref="UixStateStyles"/>
/// registered as <c>button.ornate.{palette}</c>; the static decoration is a <see cref="UixOrnament"/>.
/// </summary>
public static class UixOrnateButtonStyles
{
    public const string ClassPrefix = "button.ornate.";

    /// <summary>Hover brightens the panel like CSS <c>filter: brightness(1.14)</c>.</summary>
    public const float HoverBrightness = 1.14f;

    /// <summary>Active darkens the panel like CSS <c>filter: brightness(0.82)</c>.</summary>
    public const float ActiveBrightness = 0.82f;

    /// <summary>Bar height of the Sm ornate button (<see cref="Metrics"/>; approved art, STYLE-GUIDE 7.1 allow-list).</summary>
    public const float SmHeight = 33f;

    /// <summary>
    /// Bar height of the Md ornate button (<see cref="Metrics"/>): the shared main-menu / loading / pause button height (STYLE-GUIDE 9.4:
    /// reference the metric, never the literal).
    /// </summary>
    public const float MdHeight = 44f;

    /// <summary>Bar height of the Lg ornate button (<see cref="Metrics"/>; approved art, STYLE-GUIDE 7.1 allow-list).</summary>
    public const float LgHeight = 55f;

    public static string ClassName(UixOrnatePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return ClassPrefix + palette.Name.ToLowerInvariant();
    }

    /// <summary>
    /// Menu-bar metrics (about 5.5:1 at the minimum width). Heights are 33 / 44 / 55px (about 8% less vertical
    /// padding than the original 36 / 48 / 60; the rest of the geometry is unchanged, so relative to the bar height:
    /// cut ~22%, gem diagonal ~23%, label ~38%). The frame is slimmer than the mock-up: rim ~5% (2 / 2.25 / 2.75px,
    /// so the 45% bevel step stays about 1px at GUI scale 1) and line inset ~10% (the rim-to-line gap is half the
    /// mock-up's: 1.25 / 2 / 2.5px).
    /// </summary>
    public static UixOrnateButtonMetrics Metrics(UixButtonSize size) => size switch
    {
        UixButtonSize.Sm => new UixOrnateButtonMetrics(SmHeight, 180, 24, 13, 2f, 7f, 3.25f, 1f, 8f),
        UixButtonSize.Md => new UixOrnateButtonMetrics(MdHeight, 240, 30, 17, 2.25f, 10f, 4.25f, 1.25f, 10f),
        UixButtonSize.Lg => new UixOrnateButtonMetrics(LgHeight, 300, 36, 21, 2.75f, 12f, 5.25f, 1.5f, 12f),
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };

    /// <summary>
    /// Top (render pixels, rounded) at which to draw the label texture so its capitals are optically centred: the
    /// midpoint between the baseline and the top of a full-size capital sits at the body's vertical centre (the
    /// frame, rim and gems are symmetric, so this is also the panel's centre). Labels are all capitals (no
    /// descenders), so centring the texture's line box would leave them visibly low.
    /// <paramref name="baseline"/> and <paramref name="capHeight"/> are in texture pixels
    /// (<see cref="UixTextTexture.Baseline"/>, <see cref="UixTextTexture.CapHeight"/>). The emboss passes keep their
    /// offsets relative to this top.
    /// Rounds half up (<c>Floor(x + 0.5)</c>), not <see cref="MathF.Round(float)"/>: banker's rounding sends exact
    /// halves to the even neighbour, and halves are the norm here (odd body heights Sm 33 / Lg 55 with integer
    /// baseline and cap height), so a 1px body move (hover lift, press, scroll) would shift the label 0 or 2px and
    /// make it jitter against the frame. Round-half-up is translation-consistent: moving the body by n whole pixels
    /// moves the label by exactly n.
    /// </summary>
    public static float LabelTop(float bodyY, float bodyHeight, float baseline, float capHeight)
        => RoundHalfUp(bodyY + 0.5f * (bodyHeight + capHeight) - baseline);

    /// <summary>
    /// Rounds to the nearest whole pixel with halves going up (<c>Floor(x + 0.5)</c>). Unlike
    /// <see cref="MathF.Round(float)"/> (banker's rounding) this commutes with whole-pixel translation, so a position
    /// derived from a moving body keeps a fixed offset to it. Kept for API compatibility; forwards to the one rounding
    /// function <see cref="UixPixel.RoundHalfUp(float)"/> (STYLE-GUIDE R1), which new code calls directly.
    /// </summary>
    public static float RoundHalfUp(float value) => UixPixel.RoundHalfUp(value);

    /// <summary>Auto width: the label plus padding on both sides, never narrower than the size's minimum width.</summary>
    public static float AutoWidth(float textWidth, UixOrnateButtonMetrics metrics)
        => Math.Max(metrics.MinWidth, MathF.Ceiling(textWidth + 2f * metrics.PaddingX));

    /// <summary>
    /// Small-caps size of the label's following letters as a fraction of <see cref="UixOrnateButtonMetrics.FontSize"/>
    /// (playground: <c>ORNATE_SMALL_CAPS_SCALE</c>). Tuned so the small capitals sit at about the x-height of
    /// the bold label face, like a true small-caps cut.
    /// </summary>
    public const float SmallCapsScale = 0.70f;

    /// <summary>
    /// The label's characters as shown, all uppercase (small caps are capitals too). This is the plain-text form of
    /// <see cref="SmallCapsRuns"/> (their concatenation), e.g. for accessibility or logging; the drawn label's size
    /// pattern comes from <see cref="SmallCapsRuns"/>.
    /// </summary>
    public static string LabelText(string? text) => (text ?? "").ToUpperInvariant();

    /// <summary>
    /// Splits a label into small-caps runs, all uppercased (invariant culture). In each whitespace-separated word the
    /// first letter is a full-size capital and every following letter is a small capital (drawn at
    /// <see cref="SmallCapsScale"/>); non-letters (whitespace, digits, punctuation) are full size. Adjacent characters
    /// of the same size are merged into one run, so the runs alternate: "Map of the world" gives
    /// <c>M</c> / <c>AP</c> (small) / <c>" O"</c> / <c>F</c> (small) / <c>" T"</c> / <c>HE</c> (small) /
    /// <c>" W"</c> / <c>ORLD</c> (small). Null or empty gives no runs. The concatenated run text equals
    /// <see cref="LabelText"/>.
    /// </summary>
    public static IReadOnlyList<(string Text, bool Small)> SmallCapsRuns(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<(string, bool)>();
        }
        var runs = new List<(string Text, bool Small)>();
        var current = new StringBuilder();
        bool currentSmall = false;
        bool seenLetterInWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            bool small = false;
            if (char.IsWhiteSpace(c))
            {
                seenLetterInWord = false;
            }
            else if (char.IsLetter(c))
            {
                small = seenLetterInWord;
                seenLetterInWord = true;
            }
            if (current.Length > 0 && small != currentSmall)
            {
                runs.Add((current.ToString(), currentSmall));
                current.Clear();
            }
            currentSmall = small;
            current.Append(char.ToUpperInvariant(c));
        }
        runs.Add((current.ToString(), currentSmall));
        return runs;
    }

    /// <summary>
    /// Per-state visuals: panel gradient top to bottom (Panel to PanelDark), ink text. Hover brightens the panel and
    /// lifts 1px; Active darkens it and presses 1px down; Disabled is 50% opacity. Radius stays 0 (the corners are
    /// chamfered by the ornament).
    /// </summary>
    public static UixStateStyles For(UixOrnatePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        UixVisual normal = new UixVisual
        {
            TextColor = palette.Ink,
            Elevation = 2f,
        }.WithGradient(palette.Panel, palette.PanelDark);

        UixVisual hover = normal.WithGradient(
            Brightness(palette.Panel, HoverBrightness), Brightness(palette.PanelDark, HoverBrightness))
            with { Elevation = 3f, OffsetY = -1f };
        UixVisual active = normal.WithGradient(
            Brightness(palette.Panel, ActiveBrightness), Brightness(palette.PanelDark, ActiveBrightness))
            with { Elevation = 1f, OffsetY = 1f };
        UixVisual disabled = normal with { Elevation = 0f, Opacity = 0.5f };
        return new UixStateStyles(normal, hover, active, disabled);
    }

    /// <summary>CSS <c>brightness()</c>: multiplies the colour channels (clamped), alpha unchanged.</summary>
    public static UixColor Brightness(UixColor color, float factor)
        => new(
            Math.Clamp(color.R * factor, 0f, 1f),
            Math.Clamp(color.G * factor, 0f, 1f),
            Math.Clamp(color.B * factor, 0f, 1f),
            color.A);
}

/// <summary>
/// The static (non-animated) decoration of an ornate button for one palette, size and GUI scale: frame, bevel, inset
/// line and gem colours plus their geometry in render pixels. Immutable; build once and reuse every frame.
/// <see cref="BuildLayers"/> turns the animated body (from <see cref="UixVisual.ToShapeStyle"/>) into the draw calls.
/// </summary>
public sealed record UixOrnament
{
    /// <summary>Number of shapes <see cref="BuildLayers"/> writes, in draw order.</summary>
    public const int LayerCount = 8;

    /// <summary>Layer indices (draw order).</summary>
    public const int RimLayer = 0, BevelLayer = 1, PanelLayer = 2, LineLayer = 3,
        TopGemLayer = 4, TopGemCoreLayer = 5, BottomGemLayer = 6, BottomGemCoreLayer = 7;

    /// <summary>Inner bevel ring inset as a fraction of the rim (playground: 45%).</summary>
    public const float BevelFraction = 0.45f;

    /// <summary>Gem centre diamond size as a fraction of the gem (playground: 44%).</summary>
    public const float GemCoreFraction = 0.44f;

    /// <summary>Opacity of the thin inset line (playground: .85).</summary>
    public const float LineOpacity = 0.85f;

    /// <summary>Dark hairline just inside the panel edge (playground: inset 0 0 0 1px rgba(0,0,0,.55)).</summary>
    public static readonly UixColor PanelEdgeColor = new(0f, 0f, 0f, 0.55f);

    public required UixOrnatePalette Palette { get; init; }

    /// <summary>GUI scale the render-pixel lengths were computed for.</summary>
    public required float GuiScale { get; init; }

    // Render pixels.
    public required float Rim { get; init; }
    public required float Cut { get; init; }
    public required float BevelInset { get; init; }
    public required float LineInset { get; init; }
    public required float LineWidth { get; init; }
    public required float PanelEdgeWidth { get; init; }
    public required float GemSize { get; init; }
    public required float GemCoreSize { get; init; }
    public required float GemBorderWidth { get; init; }

    /// <summary>Label emboss: the <see cref="UixOrnatePalette.InkShadow"/> pass is drawn this far below the label.</summary>
    public required float EmbossShadowOffset { get; init; }

    /// <summary>Label emboss: the <see cref="UixOrnatePalette.InkHighlight"/> pass is drawn this far above the label.</summary>
    public required float EmbossHighlightOffset { get; init; }

    public static UixOrnament Create(UixOrnatePalette palette, UixOrnateButtonMetrics metrics, float guiScale)
    {
        ArgumentNullException.ThrowIfNull(palette);
        float s = UixPixel.SafeScale(guiScale);
        // Every frame length is whole device px at every scale (STYLE-GUIDE R3 / R11, App. A D2): the fractional design
        // metrics (rim 2.25, line inset 4.25, line width 1.25 ...) are rounded per scale here, at draw-time geometry, so
        // the rim, bevel, panel, line and gems land on whole pixels of the (snapped) body. Widths use UixPixel.Line
        // (never below 1 px), insets and sizes RoundHalfUp. Mirrored in playground/css/controls.css (.uix-btn--ornate --orn-*-r).
        float rim = UixPixel.Line(metrics.Rim, s);
        float gem = UixPixel.RoundHalfUp(metrics.GemSize * s);
        return new UixOrnament
        {
            Palette = palette,
            GuiScale = s,
            Rim = rim,
            Cut = UixPixel.RoundHalfUp(metrics.Cut * s),
            // The 45% bevel step stays at least 1 px (1 px up to rim 3, 2 px from rim 4).
            BevelInset = UixPixel.Line(rim * BevelFraction, 1f),
            LineInset = UixPixel.RoundHalfUp(metrics.LineInset * s),
            LineWidth = UixPixel.Line(metrics.LineWidth, s),
            PanelEdgeWidth = UixPixel.Line(1f, s),
            GemSize = gem,
            // Same parity as the gem, so the core diamond centres on whole pixels inside it.
            GemCoreSize = gem - 2f * UixPixel.RoundHalfUp(gem * (1f - GemCoreFraction) * 0.5f),
            GemBorderWidth = UixPixel.Line(1f, s),
            EmbossShadowOffset = Math.Max(1f, UixPixel.RoundHalfUp(1.5f * s)),
            EmbossHighlightOffset = Math.Max(1f, UixPixel.RoundHalfUp(s)),
        };
    }

    /// <summary>
    /// Writes the <see cref="LayerCount"/> shapes for one frame into <paramref name="layers"/>:
    /// outer rim (chamfered, 135deg FrameLight to FrameDark, carrying the body's drop shadow), inner bevel ring
    /// (reversed gradient), panel (the body's animated gradient, vignette and dark edge hairline), thin inset line
    /// (border only), and the top and bottom gems (frame-coloured diamond with a dark centre diamond) centred on the
    /// outer edge. <paramref name="body"/> is the visual's shape (already translated; its rect, gradient, shadow and
    /// opacity are used).
    /// </summary>
    public void BuildLayers(in UixShapeStyle body, Span<UixShapeStyle> layers)
    {
        if (layers.Length < LayerCount)
        {
            throw new ArgumentException($"Need room for {LayerCount} layers.", nameof(layers));
        }
        UixOrnatePalette p = Palette;
        UixRect r = body.Rect;
        float opacity = body.Opacity;
        UixCornerCuts cuts = UixCornerCuts.All(Cut);

        layers[RimLayer] = body with
        {
            Radii = default,
            Cuts = cuts,
            FillFrom = p.FrameLight,
            FillTo = p.FrameDark,
            GradientAngleDegrees = 135f,
            VignetteColor = UixColor.Transparent,
            BorderColor = UixColor.Transparent,
            BorderWidth = 0f,
        };
        layers[BevelLayer] = Inset(r, BevelInset, cuts, opacity) with
        {
            FillFrom = p.FrameDark,
            FillTo = p.FrameLight,
            GradientAngleDegrees = 135f,
        };
        layers[PanelLayer] = Inset(r, Rim, cuts, opacity) with
        {
            FillFrom = body.FillFrom,
            FillTo = body.FillTo,
            GradientAngleDegrees = body.GradientAngleDegrees,
            VignetteColor = p.Vignette,
            BorderColor = PanelEdgeColor,
            BorderWidth = PanelEdgeWidth,
        };
        layers[LineLayer] = Inset(r, LineInset, cuts, opacity) with
        {
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = p.Line.MultiplyAlpha(LineOpacity),
            BorderWidth = LineWidth,
        };
        layers[TopGemLayer] = Gem(r.CenterX, r.Y, opacity);
        layers[TopGemCoreLayer] = GemCore(r.CenterX, r.Y, opacity);
        layers[BottomGemLayer] = Gem(r.CenterX, r.Bottom, opacity);
        layers[BottomGemCoreLayer] = GemCore(r.CenterX, r.Bottom, opacity);
    }

    /// <summary>The chamfered outline inset by <paramref name="inset"/> render pixels (cuts follow the 45deg edges).</summary>
    private static UixShapeStyle Inset(UixRect rect, float inset, UixCornerCuts cuts, float opacity) => new()
    {
        Rect = rect.Inflate(-inset),
        Cuts = cuts.Offset(-inset),
        Opacity = opacity,
    };

    /// <summary>The gem diamond centred on (<paramref name="cx"/>, <paramref name="cy"/>), its box snapped (R6 centring).</summary>
    private UixShapeStyle Gem(float cx, float cy, float opacity) => new()
    {
        Rect = new UixRect(UixPixel.Center(cx, GemSize), UixPixel.Center(cy, GemSize), GemSize, GemSize),
        Cuts = UixCornerCuts.All(GemSize * 0.5f),
        FillFrom = Palette.FrameLight,
        FillTo = Palette.FrameDark,
        GradientAngleDegrees = 135f,
        BorderColor = Palette.FrameDark,
        BorderWidth = GemBorderWidth,
        Opacity = opacity,
    };

    /// <summary>The gem's centre diamond: the gem box inset by the whole-pixel margin <c>(GemSize - GemCoreSize) / 2</c>.</summary>
    private UixShapeStyle GemCore(float cx, float cy, float opacity) => new()
    {
        Rect = new UixRect(UixPixel.Center(cx, GemSize) + (GemSize - GemCoreSize) * 0.5f, UixPixel.Center(cy, GemSize) + (GemSize - GemCoreSize) * 0.5f,
            GemCoreSize, GemCoreSize),
        Cuts = UixCornerCuts.All(GemCoreSize * 0.5f),
        FillFrom = Palette.GemCore,
        FillTo = Palette.GemCoreDark,
        GradientAngleDegrees = 135f,
        Opacity = opacity,
    };
}
