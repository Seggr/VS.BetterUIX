using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A settings-screen list (playground <c>.uix-config</c>), the modern replacement for the vanilla
/// <c>GuiElementConfigList</c>: small uppercase section headers and rows with a label (button face) and a
/// muted wrapping description on the left, and a control column on the right. Rows are separated by
/// hairlines and get a faint raised wash on hover (motion-fast).
/// <para>
/// The row controls are ordinary Uix elements added after the list: measure the layout with
/// <see cref="Measure"/> and place each control with <see cref="UixConfigListLayout.Place"/> (right-aligned
/// and vertically centred in the control column). Not focusable itself; the controls are.
/// </para>
/// </summary>
public class UixConfigList : UixElement
{
    private readonly UixConfigEntry[] entries;
    private readonly UixTextTexture[] labels;
    private readonly UixTextTexture[] descriptions;
    private readonly AnimatedValue<float>[] hover;
    private UixConfigListLayout? layout;

    public UixConfigList(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixConfigEntry> entries)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(entries);
        this.entries = entries.ToArray();
        labels = this.entries.Select(_ => new UixTextTexture(capi)).ToArray();
        descriptions = this.entries.Select(_ => new UixTextTexture(capi)).ToArray();
        hover = this.entries.Select(_ => AnimatedValue.Float(0f)).ToArray();
    }

    public IReadOnlyList<UixConfigEntry> Entries => entries;

    /// <summary>The layout computed at compose time (null before).</summary>
    public UixConfigListLayout? Layout => layout;

    protected override bool TracksHover => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    private static CairoFont DescriptionFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    private static CairoFont SectionFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight); // section headings: sm (TY-03; was xs)

    private static int WrapPx(float unscaledWidth) => Math.Max(1, (int)Math.Floor(GuiElement.scaled(unscaledWidth)));

    /// <summary>
    /// Lays out <paramref name="entries"/> in a list of <paramref name="width"/> (unscaled): text heights are
    /// measured (descriptions wrap in the label column). Use the result to size the list and place the row
    /// controls (positions relative to the list's top-left). Main thread (Cairo).
    /// </summary>
    public static UixConfigListLayout Measure(IReadOnlyList<UixConfigEntry> entries, float width, UixTheme? theme = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        theme ??= CurrentTheme;
        UixConfigListLayout columns = CreateLayout(entries, width, theme, entries.Select(_ => 0f).ToArray());
        float scale = GuiScale;
        CairoFont label = LabelFont(theme);
        CairoFont description = DescriptionFont(theme);
        CairoFont section = SectionFont(theme);
        var heights = new float[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            UixConfigEntry e = entries[i];
            if (e.IsSection)
            {
                heights[i] = UixTextTexture.Measure("AG", section).Height / scale;
                continue;
            }
            float text = UixTextTexture.Measure(string.IsNullOrEmpty(e.Label) ? "Ag" : e.Label, label, WrapPx(columns.LabelWidth)).Height / scale;
            if (!string.IsNullOrEmpty(e.Description))
            {
                text += UixTextTexture.Measure(e.Description, description, WrapPx(columns.LabelWidth)).Height / scale;
            }
            heights[i] = MathF.Ceiling(Math.Max(text, e.ControlHeight));
        }
        return CreateLayout(entries, width, theme, heights);
    }

    private static UixConfigListLayout CreateLayout(IReadOnlyList<UixConfigEntry> entries, float width, UixTheme theme, float[] heights)
        => UixConfigListLayout.Create(
            width,
            entries.Select(e => e.IsSection).ToArray(),
            heights,
            UixDataMetrics.Border,
            UixDataMetrics.RowPaddingX(theme),
            UixDataMetrics.RowPaddingY(theme),
            UixDataMetrics.SectionPadding(theme),
            UixDataMetrics.RowGap(theme),
            UixDataMetrics.LabelColumnMin,
            UixDataMetrics.ControlColumnMin,
            UixDataMetrics.ControlColumnMax);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Measure(entries, (float)Bounds.fixedWidth).Height;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        layout = Measure(entries, (float)Bounds.fixedWidth, theme);
        CairoFont label = LabelFont(theme);
        CairoFont description = DescriptionFont(theme);
        CairoFont section = SectionFont(theme);
        int wrap = WrapPx(layout.LabelWidth);
        for (int i = 0; i < entries.Length; i++)
        {
            UixConfigEntry e = entries[i];
            if (e.IsSection)
            {
                // CSS text-transform: uppercase (the 0.08em letter spacing is not reproduced).
                labels[i].Generate(UixLetterCase.Upper(e.Label, UixLang.Language), section);
                continue;
            }
            labels[i].Generate(e.Label, label, wrap);
            if (!string.IsNullOrEmpty(e.Description))
            {
                descriptions[i].Generate(e.Description, description, wrap);
            }
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float opacity = visual.Opacity;
        DrawShape(runtime, UixDataStyles.Well(theme) with { Opacity = opacity });
        if (layout is null)
        {
            return;
        }
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        int hovered = -1;
        if (Interaction.IsHovered)
        {
            hovered = layout.IndexAt((api.Input.MouseY - rect.Y) / scale);
        }
        float border = UixDataMetrics.Border * scale;
        float padX = UixDataMetrics.RowPaddingX(theme) * scale;
        float labelX = rect.X + layout.LabelX * scale;
        int last = entries.Length - 1;
        for (int i = 0; i < entries.Length; i++)
        {
            UixConfigEntry e = entries[i];
            float top = rect.Y + layout.Top(i) * scale;
            float height = layout.RowHeight(i) * scale;
            if (e.IsSection)
            {
                labels[i].Render(rect.X + border + padX, top + UixDataMetrics.SectionPadding(theme).Top * scale,
                    c.TextMuted.MultiplyAlpha(opacity), ZDepth);
                continue;
            }

            hover[i].AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            hover[i].Update(deltaTime);
            var row = new UixRect(rect.X + border, top, rect.Width - 2f * border, height);
            float h = hover[i].Value;
            if (h > 0.001f)
            {
                // The last row follows the well's bottom corners.
                float r = Math.Max(0f, theme.Radii.Md - UixDataMetrics.Border) * scale;
                var radii = i == last ? new UixCornerRadii(0f, 0f, r, r) : UixCornerRadii.All(0f);
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = UixPixel.Snap(row),
                    Radii = radii,
                    FillFrom = UixDataStyles.ConfigRowHover(c).MultiplyAlpha(h),
                    FillTo = UixDataStyles.ConfigRowHover(c).MultiplyAlpha(h),
                    Opacity = opacity,
                }, ZDepth);
            }
            // border-top on every row.
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(row.X, top, row.Width, UixPixel.Line(1f, scale)),
                UixDataStyles.ConfigDivider(c), 0f) with { Opacity = opacity }, ZDepth);

            float block = labels[i].Height + descriptions[i].Height;
            float y = row.CenterY - block * 0.5f;
            labels[i].Render(labelX, y, c.Text.MultiplyAlpha(opacity), ZDepth);
            descriptions[i].Render(labelX, y + labels[i].Height, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in labels.Concat(descriptions))
        {
            t.Dispose();
        }
    }
}
