using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Typography &amp; Tokens view, drawn from the active theme: colour roles with WCAG
/// contrast badges (translucent tokens flattened onto the background), the spacing scale, radii, elevation
/// levels 0-4 plus a fractional-level slider, the font sizes, weights and text roles, motion (dots travelling
/// with each duration x easing, and plots of the named easing curves) and a sortable table of every token.
/// </summary>
public sealed class TokensView : IShowcaseView
{
    private const double SectionGap = 24;
    private const double Gap = 12;
    private const double PanelPad = 10;

    private static readonly float[] SpaceSteps = { 0.5f, 1, 1.5f, 2, 2.5f, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16, 20, 24 };

    private static readonly string[] NamedEasings =
    {
        "linear", "ease", "ease-in", "ease-out", "ease-in-out", "ease-in-quad", "ease-out-quad", "ease-in-out-quad",
        "ease-in-cubic", "ease-out-cubic", "ease-in-out-cubic", "ease-out-back",
    };

    private static readonly Dictionary<string, string> Pairs = new()
    {
        ["on-primary"] = "primary",
        ["on-secondary"] = "secondary",
        ["on-danger"] = "danger",
    };

    public string Id => "typography";

    public string Title => "Typography & Tokens";

    public UixIcon Icon => UixIcon.Palette;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double y = t.Hint(composer, "Every token of the active theme; contrast per UixColor.ContrastRatio.", 0, 0, width)
            + Gap;
        y = ComposePreset(composer, context, t, y, width) + SectionGap;
        y = ComposeColours(composer, context, t, y, width) + SectionGap;
        y = ComposeSpacing(composer, context, t, y, width) + SectionGap;
        y = ComposeRadii(composer, context, t, y, width) + SectionGap;
        y = ComposeElevation(composer, context, t, y, width) + SectionGap;
        y = ComposeFontSizes(composer, context, t, y, width) + SectionGap;
        y = ComposeWeights(composer, context, t, y, width) + SectionGap;
        y = ComposeMotion(composer, context, t, y, width) + SectionGap;
        ComposeTokenTable(composer, context, t, y, width);
    }

    private static double LabelWidth(string text, UixTextSize size, UixFontWeight? weight, UixTheme theme)
        => Math.Ceiling(UixLabel.Measure(text, size, weight, 0, theme).Width);

    private static double LineOf(UixTextSize size, UixFontWeight? weight, UixTheme theme)
        => Math.Ceiling(UixLabel.LineHeight(size, weight, theme));

    private static string Px(float v) => v.ToString("0.##", CultureInfo.InvariantCulture) + "px";

    private static UixBadgeVariant RatingVariant(float ratio) => UixContrast.Rate(ratio) switch
    {
        UixContrastRating.Fail => UixBadgeVariant.Danger,
        UixContrastRating.AaLarge => UixBadgeVariant.Warning,
        _ => UixBadgeVariant.Success,
    };

    /// <summary>
    /// The active theme preset, plus a segmented switch that re-applies the theme live for this session (the
    /// config file's token overrides stay applied on top of whichever preset is chosen).
    /// </summary>
    private static double ComposePreset(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixThemePreset active = context.Preset;
        y = t.Header(composer, $"Theme preset: {active.Label}", 0, y, width);
        y = t.Hint(composer, $"preset \"{active.Id}\" · theme name \"{context.Theme.Name}\". Switching here lasts for this session; "
            + "pick it in Settings > Interface > Theme (or .uixtheme <id>) to keep it.", 0, y, width) + ShowcaseText.HintGap;
        IReadOnlyList<UixThemePreset> presets = UixThemePresets.All;
        string[] labels = presets.Select(p => p.Label).ToArray();
        int selected = Math.Max(0, presets.ToList().FindIndex(p => ReferenceEquals(p, active)));
        composer.AddUixSegmented(labels, selected, i =>
        {
            context.ReportClick($"Theme preset: {presets[i].Label}");
            context.SwitchPreset(presets[i].Id);
        }, ElementBounds.Fixed(0, y, 0, 0));
        return y + UixNavigationStyles.SegmentHeight(context.Theme) + 2f * UixNavigationStyles.TrackInset;
    }

    private static double ComposeColours(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        UixColorTokens c = theme.Colors;
        y = t.Header(composer, "Colours", 0, y, width);
        IReadOnlyList<UixColorSwatch> roles = UixColorSwatches.AllRoles(theme);
        int columns = Math.Max(1, (int)Math.Floor((width + Gap) / (200 + Gap)));
        double colW = (width - Gap * (columns - 1)) / columns;
        double inner = colW - 2 * PanelPad;
        double nameLine = LineOf(UixTextSize.Sm, UixFontWeight.Bold, theme);
        double codeLine = LineOf(UixTextSize.Xs, null, theme);
        double badgeRow = UixFeedbackStyles.BadgeHeight + 4;
        UixColor background = c.Background.WithAlpha(1f);
        UixColor surfaceFlat = UixColorMath.Flatten(c.Surface, background);
        var swatchByName = roles.ToDictionary(r => r.Name, r => r.Color);

        for (int row = 0; row * columns < roles.Count; row++)
        {
            double rowHeight = 0;
            for (int col = 0; col < columns && row * columns + col < roles.Count; col++)
            {
                bool pair = Pairs.ContainsKey(roles[row * columns + col].Name);
                rowHeight = Math.Max(rowHeight, PanelHeight(pair));
            }
            for (int col = 0; col < columns && row * columns + col < roles.Count; col++)
            {
                UixColorSwatch role = roles[row * columns + col];
                double x = col * (colW + Gap);
                composer.AddUixPanel(ElementBounds.Fixed(x, y, colW, rowHeight));
                double py = y + PanelPad;
                double px = x + PanelPad;
                composer.AddUixSwatch(ElementBounds.Fixed(px, py, inner, 56), role.Color, theme.Radii.Md, c.Border, 1f);
                py += 56 + 6;
                composer.AddUixLabel(role.Name, ElementBounds.Fixed(px, py, inner * 0.6, nameLine), UixTextSize.Sm, UixFontWeight.Bold);
                string hex = role.Color.ToHex();
                double hexW = LabelWidth(hex, UixTextSize.Sm, null, theme);
                composer.AddUixLabel(hex, ElementBounds.Fixed(px + inner - hexW, py, hexW, nameLine), UixTextSize.Sm, tone: UixLabelTone.Muted);
                py += nameLine + 2;
                composer.AddUixLabel($"color.{role.Name}", ElementBounds.Fixed(px, py, inner, codeLine), UixTextSize.Xs, tone: UixLabelTone.Muted);
                py += codeLine + 6;

                var ratios = new List<(string Label, float Ratio)>
                {
                    ("vs bg", UixContrast.Against(role.Color, background)),
                    ("vs surface", UixContrast.Against(role.Color, surfaceFlat)),
                };
                if (Pairs.TryGetValue(role.Name, out string? other))
                {
                    ratios.Add(($"vs {other}", UixColor.ContrastRatio(
                        UixColorMath.Flatten(role.Color, background), UixColorMath.Flatten(swatchByName[other], background))));
                }
                foreach ((string label, float ratio) in ratios)
                {
                    double lw = 76;
                    composer.AddUixLabel(label, ElementBounds.Fixed(px, py + (UixFeedbackStyles.BadgeHeight - codeLine) / 2, lw, codeLine),
                        UixTextSize.Xs, tone: UixLabelTone.Muted);
                    composer.AddUixBadge(UixContrast.Describe(ratio), ElementBounds.Fixed(px + lw, py, 0, 0), RatingVariant(ratio));
                    py += badgeRow;
                }
            }
            y += rowHeight + Gap;
        }
        return y - Gap;

        double PanelHeight(bool pair)
            => PanelPad + 56 + 6 + nameLine + 2 + codeLine + 6 + (pair ? 3 : 2) * badgeRow - 4 + PanelPad;
    }

    private static double ComposeSpacing(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        float baseUnit = theme.Spacing.Base;
        y = t.Header(composer, "Spacing scale", 0, y, width);
        y = t.Hint(composer, $"Step n = n × spacing.base ({Px(baseUnit)}).", 0, y, width) + ShowcaseText.HintGap;
        double line = t.HintLine;
        foreach (float n in SpaceSteps)
        {
            string name = n.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', '-');
            composer.AddUixLabel($"space-{name}", ElementBounds.Fixed(0, y, 110, line), UixTextSize.Sm, tone: UixLabelTone.Muted);
            composer.AddUixLabel(Px(theme.Spacing.Get(n)), ElementBounds.Fixed(116, y, 56, line), UixTextSize.Sm, tone: UixLabelTone.Muted);
            composer.AddUixSwatch(ElementBounds.Fixed(180, y + (line - 12) / 2, Math.Min(theme.Spacing.Get(n), width - 180), 12),
                theme.Colors.Primary, 2f);
            y += line + 4;
        }
        return y - 4;
    }

    private static double ComposeRadii(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        UixColorTokens c = theme.Colors;
        y = t.Header(composer, "Radii", 0, y, width);
        double x = 0;
        double line = t.HintLine;
        foreach (UixRadius r in Enum.GetValues<UixRadius>())
        {
            string key = r.ToString().ToLowerInvariant();
            float px = theme.Radii.Get(r);
            composer.AddUixSwatch(ElementBounds.Fixed(x, y, 88, 64), c.SurfaceRaised, px, c.Border, 1f);
            string code = $"radius-{key}";
            string value = r == UixRadius.Full ? $"{Px(px)} (pill)" : Px(px);
            composer.AddUixLabel(code, ElementBounds.Fixed(x + (88 - LabelWidth(code, UixTextSize.Sm, null, theme)) / 2, y + 70, 0, line), UixTextSize.Sm);
            composer.AddUixLabel(value, ElementBounds.Fixed(x + (88 - LabelWidth(value, UixTextSize.Sm, null, theme)) / 2, y + 70 + line, 0, line),
                UixTextSize.Sm, tone: UixLabelTone.Muted);
            x += 88 + 24;
        }
        return y + 70 + 2 * line;
    }

    private static double ComposeElevation(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        UixColorTokens c = theme.Colors;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Elevation", 0, y, width);
        y = t.Hint(composer, "Drop shadow: offset-y, blur and alpha of the shadow colour per level.", 0, y, width) + Gap;
        IReadOnlyList<UixShadowToken> levels = theme.Elevation.Levels;
        int count = Math.Max(1, levels.Count);
        double boxW = (width - Gap * 2 * (count - 1)) / count;
        double big = LineOf(UixTextSize.Lg, UixFontWeight.Bold, theme);
        for (int i = 0; i < levels.Count; i++)
        {
            double x = i * (boxW + 2 * Gap);
            composer.AddUixSwatch(ElementBounds.Fixed(x, y, boxW, 72), c.SurfaceRaised, theme.Radii.Lg, elevation: i);
            string n = i.ToString(CultureInfo.InvariantCulture);
            composer.AddUixLabel(n, ElementBounds.Fixed(x + (boxW - LabelWidth(n, UixTextSize.Lg, UixFontWeight.Bold, theme)) / 2, y + (72 - big) / 2, 0, big),
                UixTextSize.Lg, UixFontWeight.Bold);
            UixShadowToken s = levels[i];
            composer.AddUixLabel($"blur {s.Blur:0.##} · y {s.OffsetY:0.##} · α {s.Alpha:0.##}", ElementBounds.Fixed(x, y + 72 + 10, boxW, 0),
                UixTextSize.Xs, tone: UixLabelTone.Muted);
        }
        y += 72 + 10 + 2 * LineOf(UixTextSize.Xs, null, theme) + Gap;

        // Fractional level, as used while an element animates between two levels.
        double line = t.LabelLine;
        double panelH = PanelPad + line + 8 + UixFormMetrics.SliderHeight + Gap + 72 + PanelPad + 8;
        composer.AddUixPanel(ElementBounds.Fixed(0, y, width, panelH));
        double py = y + PanelPad;
        t.Label(composer, "Fractional level (UixElevation.Sample, used while animating)", PanelPad, py, width - 2 * PanelPad);
        py += line + 8;
        const float start = 1.5f;
        composer.AddUixSlider(0, Math.Max(1, levels.Count - 1), start, v =>
        {
            composer.GetUixSwatch("tok-elev-demo").Elevation = v;
            composer.GetUixLabel("tok-elev-text").Text = SampleText(theme, v);
            report($"Elevation level: {v:0.00}");
        }, ElementBounds.Fixed(PanelPad, py, Math.Min(360, width - 2 * PanelPad), 0), step: 0.05f, format: "{v}", valueLabelWidth: 44);
        py += UixFormMetrics.SliderHeight + Gap;
        composer.AddUixSwatch(ElementBounds.Fixed(PanelPad, py, 140, 72), c.SurfaceRaised, theme.Radii.Lg, elevation: start, key: "tok-elev-demo");
        composer.AddUixLabel(SampleText(theme, start), ElementBounds.Fixed(PanelPad + 140 + 24, py + 20, width - 2 * PanelPad - 164, 0),
            UixTextSize.Sm, tone: UixLabelTone.Muted, key: "tok-elev-text");
        return y + panelH;
    }

    private static string SampleText(UixTheme theme, float level)
    {
        UixShadowToken s = theme.Elevation.Sample(level);
        return string.Format(CultureInfo.InvariantCulture, "Sample({0:0.##}) = blur {1:0.##}, y {2:0.##}, α {3:0.###}", level, s.Blur, s.OffsetY, s.Alpha);
    }

    private static double ComposeFontSizes(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        y = t.Header(composer, "Font sizes", 0, y, width);
        double small = t.HintLine;
        foreach (UixTextSize size in Enum.GetValues<UixTextSize>().Reverse())
        {
            string key = size == UixTextSize.Xxl ? "2xl" : size.ToString().ToLowerInvariant();
            double line = LineOf(size, null, theme);
            double ly = y + (line - small) / 2;
            composer.AddUixLabel($"text-{key}", ElementBounds.Fixed(0, ly, 110, small), UixTextSize.Sm, tone: UixLabelTone.Muted);
            composer.AddUixLabel(Px(theme.Typography.Sizes.Get(size)), ElementBounds.Fixed(116, ly, 48, small), UixTextSize.Sm, tone: UixLabelTone.Muted);
            composer.AddUixLabel("The wolves howl beneath a copper moon", ElementBounds.Fixed(172, y, 0, line), size);
            y += line + 2;
        }
        return y - 2;
    }

    private static double ComposeWeights(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        UixTypography ty = theme.Typography;
        y = t.Header(composer, "Weights & roles", 0, y, width);
        y = t.Hint(composer, "Alegreya Sans from the mod assets; medium is a separate family for Cairo.", 0, y, width) + ShowcaseText.HintGap;
        double colW = (width - 2 * Gap) / 3;
        double xl = LineOf(UixTextSize.Xl, UixFontWeight.Bold, theme);
        double note = LineOf(UixTextSize.Xs, null, theme);
        double panelH = PanelPad + xl + 4 + 2 * note + PanelPad;
        var weights = new (string Name, UixFontWeight Weight)[] { ("Normal", UixFontWeight.Normal), ("Medium", UixFontWeight.Medium), ("Bold", UixFontWeight.Bold) };
        for (int i = 0; i < weights.Length; i++)
        {
            double x = i * (colW + Gap);
            (string name, UixFontWeight weight) = weights[i];
            UixFontFace face = ty.ResolveFace(weight);
            composer.AddUixPanel(ElementBounds.Fixed(x, y, colW, panelH));
            composer.AddUixLabel($"{name} Aa Gg 0123", ElementBounds.Fixed(x + PanelPad, y + PanelPad, 0, xl), UixTextSize.Xl, weight);
            composer.AddUixLabel($"Cairo face: “{face.Family}”{(face.Bold ? " + bold" : "")}",
                ElementBounds.Fixed(x + PanelPad, y + PanelPad + xl + 4, colW - 2 * PanelPad, 0), UixTextSize.Xs, tone: UixLabelTone.Muted);
        }
        y += panelH + Gap;

        double roleH = PanelPad + note + 4 + LineOf(UixTextSize.Xxl, ty.HeadingWeight, theme) + PanelPad;
        var roles = new (string Note, string Sample, UixTextSize Size, UixFontWeight Weight)[]
        {
            ($"Heading role ({ty.HeadingWeight.ToString().ToLowerInvariant()})", "Temporal Gear", UixTextSize.Xxl, ty.HeadingWeight),
            ($"Button role ({ty.ButtonWeight.ToString().ToLowerInvariant()})", "Craft · Smelt · Trade", UixTextSize.Base, ty.ButtonWeight),
            ($"Decorative: {ty.DecorativeFontFamily} (GuiStyle only)", "Vintage Story", UixTextSize.Xl, ty.BodyWeight),
        };
        for (int i = 0; i < roles.Length; i++)
        {
            double x = i * (colW + Gap);
            (string noteText, string sample, UixTextSize size, UixFontWeight weight) = roles[i];
            composer.AddUixPanel(ElementBounds.Fixed(x, y, colW, roleH));
            composer.AddUixLabel(noteText, ElementBounds.Fixed(x + PanelPad, y + PanelPad, colW - 2 * PanelPad, note), UixTextSize.Xs, tone: UixLabelTone.Muted);
            composer.AddUixLabel(sample, ElementBounds.Fixed(x + PanelPad, y + PanelPad + note + 4, 0, 0), size, weight);
        }
        y += roleH + Gap;

        string body = $"Body text at text-base with line-height {ty.LineHeight.ToString("0.##", CultureInfo.InvariantCulture)}: the rust-coloured hills roll "
            + "toward a horizon of pine, and somewhere beyond them the translocator hums. Long paragraphs wrap at roughly 68 characters "
            + "for comfortable reading inside dialogs.";
        double bodyW = Math.Min(width, 560);
        double bodyH = Math.Ceiling(UixLabel.Measure(body, UixTextSize.Base, null, bodyW, theme).Height);
        composer.AddUixLabel(body, ElementBounds.Fixed(0, y, bodyW, bodyH));
        return y + bodyH;
    }

    private static double ComposeMotion(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        UixMotion m = theme.Motion;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Motion", 0, y, width);
        y = t.Hint(composer, "State changes: motion-normal (motion-fast into Active) with easing-standard.", 0, y, width) + Gap;

        var alerts = new List<(UixFeedbackTone Tone, string Title, string Body)>();
        if (!m.Enabled)
        {
            alerts.Add((UixFeedbackTone.Warning, "motion.enabled = false", "All durations resolve to 0 (UixMotion.Seconds), so these demos snap."));
        }
        if (!UixEasing.TryResolve(m.EasingStandard, out _))
        {
            alerts.Add((UixFeedbackTone.Danger, "Invalid easing-standard", $"“{m.EasingStandard}” is not understood by UixEasing; the game falls back to ease-out."));
        }
        if (!UixEasing.TryResolve(m.EasingEmphasized, out _))
        {
            alerts.Add((UixFeedbackTone.Danger, "Invalid easing-emphasized", $"“{m.EasingEmphasized}” falls back to ease-out."));
        }
        foreach ((UixFeedbackTone tone, string title, string body) in alerts)
        {
            double h = UixAlert.MeasureHeight(width, title, body, theme: theme);
            composer.AddUixAlert(ElementBounds.Fixed(0, y, width, h), tone, title, body);
            y += h + 8;
        }

        var tracks = new List<ShowcaseMotionTrack>();
        double buttonH = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
        composer.AddUixButton("Play all", () =>
        {
            foreach (ShowcaseMotionTrack track in tracks)
            {
                track.Toggle();
            }
            report("Motion: play all");
            return true;
        }, ElementBounds.Fixed(0, y, 0, 0), UixButtonVariant.Primary, UixButtonSize.Sm, icon: UixIcon.Refresh);
        double playW = UixButton.MeasureWidth("Play all", UixIcon.Refresh, UixButtonSize.Sm, theme);
        t.Hint(composer, "Each track moves its dot with the duration × easing shown.", playW + Gap, y + (buttonH - t.HintLine) / 2, width - playW - Gap);
        y += buttonH + Gap;

        const double labelW = 120;
        double trackW = (width - labelW - 2 * Gap) / 2;
        double head = t.LabelLine;
        composer.AddUixLabel($"easing-standard · {m.EasingStandard}", ElementBounds.Fixed(labelW + Gap, y, trackW, head), UixTextSize.Sm, UixFontWeight.Medium);
        composer.AddUixLabel($"easing-emphasized · {m.EasingEmphasized}", ElementBounds.Fixed(labelW + 2 * Gap + trackW, y, trackW, head), UixTextSize.Sm, UixFontWeight.Medium);
        y += head + 6;
        var durations = new (string Name, UixDuration Duration, float Ms)[]
        {
            ("fast", UixDuration.Fast, m.FastMs), ("normal", UixDuration.Normal, m.NormalMs), ("slow", UixDuration.Slow, m.SlowMs),
        };
        foreach ((string name, UixDuration duration, float ms) in durations)
        {
            composer.AddUixLabel($"{name} · {ms.ToString("0", CultureInfo.InvariantCulture)}ms", ElementBounds.Fixed(0, y + (28 - t.HintLine) / 2, labelW, t.HintLine),
                UixTextSize.Sm, tone: UixLabelTone.Muted);
            for (int e = 0; e < 2; e++)
            {
                var track = new ShowcaseMotionTrack(context.Capi, ElementBounds.Fixed(labelW + Gap + e * (trackW + Gap), y, trackW, 28), duration, e == 1);
                tracks.Add(track);
                composer.AddInteractiveElement(track);
            }
            y += 28 + 8;
        }
        y += Gap;

        y = t.Label(composer, "Named curves (UixEasing)", 0, y, width);
        int columns = Math.Max(1, (int)Math.Floor((width + Gap) / (150 + Gap)));
        double colW = (width - Gap * (columns - 1)) / columns;
        double nameLine = LineOf(UixTextSize.Sm, UixFontWeight.Bold, theme);
        double panelH = PanelPad + 80 + 4 + Math.Max(nameLine, UixFeedbackStyles.BadgeHeight) + PanelPad;
        var curves = NamedEasings
            .Select(n => (Name: n, Fn: UixEasing.Resolve(n), Color: n == m.EasingStandard.Trim().ToLowerInvariant()
                ? (Func<UixColorTokens, UixColor>)(c => c.Success) : c => c.Primary, Standard: n == m.EasingStandard.Trim().ToLowerInvariant()))
            .Append((Name: "easing-emphasized", Fn: UixEasing.Resolve(m.EasingEmphasized), Color: c => c.Warning, Standard: false))
            .ToArray();
        for (int i = 0; i < curves.Length; i++)
        {
            double x = i % columns * (colW + Gap);
            double py = y + i / columns * (panelH + Gap);
            composer.AddUixPanel(ElementBounds.Fixed(x, py, colW, panelH));
            composer.AddInteractiveElement(new ShowcaseEasingCurve(context.Capi,
                ElementBounds.Fixed(x + PanelPad, py + PanelPad, colW - 2 * PanelPad, 80), curves[i].Fn, curves[i].Color));
            double ny = py + PanelPad + 84;
            composer.AddUixLabel(curves[i].Name, ElementBounds.Fixed(x + PanelPad, ny, 0, nameLine), UixTextSize.Sm, UixFontWeight.Bold);
            if (curves[i].Standard)
            {
                double nw = LabelWidth(curves[i].Name, UixTextSize.Sm, UixFontWeight.Bold, theme);
                composer.AddUixBadge("standard", ElementBounds.Fixed(x + PanelPad + nw + 6, ny, 0, 0), UixBadgeVariant.Success);
            }
        }
        int rows = (curves.Length + columns - 1) / columns;
        return y + rows * panelH + (rows - 1) * Gap;
    }

    private static void ComposeTokenTable(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "All tokens", 0, y, width);
        y = t.Hint(composer, "Theme JSON keys and values; click a header to sort, a row to report it.", 0, y, width)
            + ShowcaseText.HintGap;
        var rows = new List<IReadOnlyList<UixTableCell>>();
        void Add(string key, string value) => rows.Add(new[] { UixTableCell.Of(key), UixTableCell.Of(value) });

        foreach (UixColorSwatch role in UixColorSwatches.AllRoles(theme))
        {
            Add($"colors.{role.Name}", role.Color.ToHex());
        }
        Add("spacing.base", Px(theme.Spacing.Base));
        foreach (UixRadius r in Enum.GetValues<UixRadius>().Where(r => r != UixRadius.None))
        {
            Add($"radii.{r.ToString().ToLowerInvariant()}", Px(theme.Radii.Get(r)));
        }
        for (int i = 0; i < theme.Elevation.Levels.Count; i++)
        {
            UixShadowToken s = theme.Elevation.Levels[i];
            Add($"elevation.levels[{i}]", string.Format(CultureInfo.InvariantCulture, "blur {0:0.##} · offset-y {1:0.##} · alpha {2:0.##}", s.Blur, s.OffsetY, s.Alpha));
        }
        UixTypography ty = theme.Typography;
        Add("typography.font-family", ty.FontFamily);
        Add("typography.medium-font-family", ty.MediumFontFamily);
        Add("typography.decorative-font-family", ty.DecorativeFontFamily);
        foreach (UixTextSize size in Enum.GetValues<UixTextSize>())
        {
            string key = size == UixTextSize.Xxl ? "2xl" : size.ToString().ToLowerInvariant();
            Add($"typography.sizes.{key}", Px(ty.Sizes.Get(size)));
        }
        Add("typography.body-weight", ty.BodyWeight.ToString().ToLowerInvariant());
        Add("typography.heading-weight", ty.HeadingWeight.ToString().ToLowerInvariant());
        Add("typography.button-weight", ty.ButtonWeight.ToString().ToLowerInvariant());
        Add("typography.line-height", ty.LineHeight.ToString("0.##", CultureInfo.InvariantCulture));
        UixMotion m = theme.Motion;
        Add("motion.fast-ms", m.FastMs.ToString("0", CultureInfo.InvariantCulture));
        Add("motion.normal-ms", m.NormalMs.ToString("0", CultureInfo.InvariantCulture));
        Add("motion.slow-ms", m.SlowMs.ToString("0", CultureInfo.InvariantCulture));
        Add("motion.easing-standard", m.EasingStandard);
        Add("motion.easing-emphasized", m.EasingEmphasized);
        Add("motion.enabled", m.Enabled ? "true" : "false");

        var columns = new[] { new UixTableColumn("Token", Flex: 1f, MinWidth: 200f), new UixTableColumn("Value", Flex: 1.2f) };
        composer.AddUixTable(ElementBounds.Fixed(0, y, width, 0), columns, rows,
            onSorted: (col, dir) => report(col < 0 ? "Tokens: unsorted" : $"Tokens sorted by {columns[col].Header} ({dir.ToString().ToLowerInvariant()})"),
            onRowSelected: r => report($"Token: {rows[r][0].Text} = {rows[r][1].Text}"));
    }
}
