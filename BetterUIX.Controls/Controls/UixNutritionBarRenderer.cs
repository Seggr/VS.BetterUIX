using System;
using System.Collections.Generic;
using System.Text;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Draws the HUD nutrition bar (<see cref="UixNutritionBarLayout"/> geometry, <see cref="UixNutritionBarStyles"/> classes) under a
/// satiety bar at render time with SDF shapes: the <c>nutrition.track</c> strip, then one <c>nutrition.*</c> segment per food
/// category; with <see cref="DrawTooltip"/> the five percentages in a <c>nutrition.tooltip</c> bubble while the free mouse cursor
/// hovers the strip. One instance per bar: it caches the segment rects (recomputed only when the bar, the levels or the direction
/// change) and the tooltip texture (rebuilt only when the levels, labels or theme change), so a frame allocates nothing. Shared by
/// the mod's HUD patch and the showcase.
/// </summary>
public sealed class UixNutritionBarRenderer : IDisposable
{
    private readonly UixRect[] segments = new UixRect[UixNutritionBarLayout.CategoryCount];
    private bool valid;
    private UixRect lastStrip;
    private UixNutritionLevels lastLevels;
    private bool lastRightToLeft;
    private UixTextTexture? tooltip;
    private UixNutritionLevels tooltipLevels;
    private IReadOnlyList<string>? tooltipLabels;
    private UixTheme? tooltipTheme;
    private float tooltipScale;

    /// <summary>The segment rects of the last <see cref="Draw"/> (index = <see cref="UixNutritionCategory"/>).</summary>
    public ReadOnlySpan<UixRect> Segments => segments;

    /// <summary>
    /// Draws the strip under <paramref name="satietyBar"/> (render pixels) for <paramref name="levels"/>; returns the strip rect.
    /// </summary>
    public UixRect Draw(UixRuntime runtime, UixRect satietyBar, in UixNutritionLevels levels, bool rightToLeft, float z = 50f)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixRect strip = UixNutritionBarLayout.Strip(satietyBar, scale);
        if (!valid || strip != lastStrip || rightToLeft != lastRightToLeft || !levels.Equals(lastLevels))
        {
            UixNutritionBarLayout.Compute(strip, levels, rightToLeft, segments);
            lastStrip = strip;
            lastLevels = levels;
            lastRightToLeft = rightToLeft;
            valid = true;
        }

        UixTheme theme = runtime.Theme;
        SdfShapeRenderer shapes = runtime.Shapes;
        // Registry lookups are cached per theme and allocation-free; resolving every frame picks up style documents at once.
        shapes.Draw(UixStyleRegistry.Resolve(UixNutritionBarStyles.TrackClass, theme).Normal.ToShapeStyle(strip, theme, scale), z);
        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i].Width > 0f)
            {
                UixVisual visual = UixStyleRegistry.Resolve(UixNutritionBarStyles.ClassName((UixNutritionCategory)i), theme).Normal;
                shapes.Draw(visual.ToShapeStyle(segments[i], theme, scale), z);
            }
        }
        return strip;
    }

    /// <summary>
    /// When the mouse is free (not grabbed) and over <paramref name="strip"/>'s hover area
    /// (<see cref="UixNutritionBarLayout.HoverRect"/>), draws the tooltip listing <paramref name="labels"/> (one per category, in
    /// order) with their percentages of <paramref name="levels"/> next to the mouse. Returns whether it was drawn.
    /// </summary>
    public bool DrawTooltip(ICoreClientAPI capi, UixRuntime runtime, UixRect strip, in UixNutritionLevels levels, IReadOnlyList<string> labels,
        float z = 2000f)
    {
        ArgumentNullException.ThrowIfNull(capi);
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(labels);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixRect hover = UixNutritionBarLayout.HoverRect(strip, scale);
        int mx = capi.Input.MouseX;
        int my = capi.Input.MouseY;
        if (capi.Input.MouseGrabbed || mx < hover.X || mx >= hover.Right || my < hover.Y || my >= hover.Bottom)
        {
            return false;
        }

        UixTheme theme = runtime.Theme;
        tooltip ??= new UixTextTexture(capi);
        // Keyed on the GUI scale too: the text texture is rasterised at the current scale.
        if (tooltip.IsEmpty || !levels.Equals(tooltipLevels) || !ReferenceEquals(labels, tooltipLabels) || !ReferenceEquals(theme, tooltipTheme)
            || tooltipScale != scale)
        {
            tooltip.Generate(TooltipText(levels, labels), UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
            tooltipLevels = levels;
            tooltipLabels = labels;
            tooltipTheme = theme;
            tooltipScale = scale;
        }
        UixVisual bubbleVisual = UixStyleRegistry.Resolve(UixNutritionBarStyles.TooltipClass, theme).Normal;
        UixRect bubble = UixNutritionBarLayout.TooltipRect(mx, my, tooltip.Width, tooltip.Height, scale, capi.Render.FrameWidth, capi.Render.FrameHeight);
        runtime.Shapes.Draw(bubbleVisual.ToShapeStyle(bubble, theme, scale), z);
        float pad = UixNutritionBarLayout.TooltipPadding * scale;
        tooltip.Render(bubble.X + pad, bubble.Y + pad, bubbleVisual.TextColor, z + 1f);
        return true;
    }

    /// <summary>"Label: N%" per category, one per line (labels beyond the five categories are ignored).</summary>
    public static string TooltipText(in UixNutritionLevels levels, IReadOnlyList<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        var text = new StringBuilder();
        int count = Math.Min(labels.Count, UixNutritionBarLayout.CategoryCount);
        for (int i = 0; i < count; i++)
        {
            if (i > 0)
            {
                text.Append('\n');
            }
            text.Append(labels[i]).Append(": ")
                .Append(UixNutritionBarLayout.Percent(levels.Get((UixNutritionCategory)i), levels.Max)).Append('%');
        }
        return text.ToString();
    }

    public void Dispose()
    {
        tooltip?.Dispose();
        tooltip = null;
    }
}
