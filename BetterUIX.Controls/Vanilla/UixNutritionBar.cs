using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Pure geometry and paint of the HUD nutrition bar (config ShowNutritionBar): a thin stacked bar flush with the bottom edge of
// the satiety (hunger) stat bar, one segment per food category. Harmony-free; the mod's NutritionBarPatch draws with these and
// the playground mirrors the constants (playground/js/interfaces.js, NUTRITION_BAR / NUTRITION_BAR_STYLE).

/// <summary>The five vanilla food categories, in the fixed order the nutrition bar lays them out.</summary>
public enum UixNutritionCategory
{
    /// <summary>Hunger tree <c>fruitLevel</c> (lang <c>playerinfo-nutrition-Freeza</c>).</summary>
    Fruit,

    /// <summary>Hunger tree <c>vegetableLevel</c> (lang <c>playerinfo-nutrition-Vegita</c>).</summary>
    Vegetable,

    /// <summary>Hunger tree <c>grainLevel</c> (lang <c>playerinfo-nutrition-Krillin</c>).</summary>
    Grain,

    /// <summary>Hunger tree <c>proteinLevel</c> (lang <c>playerinfo-nutrition-Cell</c>).</summary>
    Protein,

    /// <summary>Hunger tree <c>dairyLevel</c> (lang <c>playerinfo-nutrition-Dairy</c>).</summary>
    Dairy,
}

/// <summary>
/// The five nutrition levels of the player's <c>hunger</c> watched-attribute tree and their common maximum (vanilla caps every
/// category at <c>maxsaturation</c>: <c>EntityBehaviorHunger</c>, and the character stats bars use 0..maxsaturation).
/// </summary>
public readonly record struct UixNutritionLevels(float Fruit, float Vegetable, float Grain, float Protein, float Dairy, float Max)
{
    /// <summary>The level of <paramref name="category"/> (0 for an unknown value).</summary>
    public float Get(UixNutritionCategory category) => category switch
    {
        UixNutritionCategory.Fruit => Fruit,
        UixNutritionCategory.Vegetable => Vegetable,
        UixNutritionCategory.Grain => Grain,
        UixNutritionCategory.Protein => Protein,
        UixNutritionCategory.Dairy => Dairy,
        _ => 0f,
    };
}

/// <summary>
/// Geometry of the HUD nutrition bar: a strip <see cref="Thickness"/> units tall (scaled) directly under the satiety bar
/// (<see cref="Strip"/>: flush with its bottom edge, same x and width; bottom because the space above the satiety bar is where
/// mods stack their own bars, e.g. thirst / fatigue, while below it there is a free gap down to the hotbar) and a true stacked
/// bar inside it (<see cref="Compute"/>): segments in the fixed order of <see cref="UixNutritionCategory"/>, each
/// <c>fraction / CategoryCount</c> of the width, laid end to end from the anchor edge, so a full bar means all five categories
/// are full. All methods are allocation-free (safe per frame).
/// </summary>
public static class UixNutritionBarLayout
{
    /// <summary>Number of food categories (segments).</summary>
    public const int CategoryCount = 5;

    /// <summary>Unscaled strip height.</summary>
    public const float Thickness = 3f;

    /// <summary>Smallest strip height in render pixels (keeps it visible at tiny GUI scales).</summary>
    public const float MinThickness = 2f;

    /// <summary>Unscaled gap between the satiety bar's bottom edge and the strip (0 = flush).</summary>
    public const float Gap = 0f;

    /// <summary>Unscaled extra height below the strip that still counts as hovering it (the strip alone is a thin target).</summary>
    public const float HoverExtra = 4f;

    /// <summary>Unscaled horizontal distance of the tooltip from the mouse (vanilla's stat bar value chip uses 16).</summary>
    public const float TooltipMouseOffset = 16f;

    /// <summary>Unscaled gap between the tooltip's bottom and the mouse.</summary>
    public const float TooltipGap = 8f;

    /// <summary>Unscaled padding inside the tooltip bubble.</summary>
    public const float TooltipPadding = 6f;

    /// <summary>
    /// The fill fraction of one category: <paramref name="level"/> / <paramref name="max"/> clamped to 0..1; a max &lt;= 0 or a
    /// non-finite input gives 0.
    /// </summary>
    public static float Fraction(float level, float max)
    {
        if (!float.IsFinite(level) || !float.IsFinite(max) || max <= 0f)
        {
            return 0f;
        }
        return Math.Clamp(level / max, 0f, 1f);
    }

    /// <summary>The category's fill as a whole percentage (rounded half away from zero, 0..100).</summary>
    public static int Percent(float level, float max) => (int)MathF.Round(Fraction(level, max) * 100f, MidpointRounding.AwayFromZero);

    /// <summary>
    /// The strip under <paramref name="satietyBar"/> (render pixels): same x and width, top at the bar's bottom plus
    /// <see cref="Gap"/> x scale, height <c>max(MinThickness, round(Thickness x scale))</c>. An invalid scale counts as 1; a
    /// negative / non-finite bar width counts as 0.
    /// </summary>
    public static UixRect Strip(UixRect satietyBar, float guiScale)
    {
        float scale = Scale(guiScale);
        float width = float.IsFinite(satietyBar.Width) ? Math.Max(0f, satietyBar.Width) : 0f;
        float height = Math.Max(MinThickness, MathF.Round(Thickness * scale));
        return new UixRect(satietyBar.X, satietyBar.Bottom + Gap * scale, width, height);
    }

    /// <summary>The hover area of <paramref name="strip"/>: the strip extended <see cref="HoverExtra"/> x scale downward.</summary>
    public static UixRect HoverRect(UixRect strip, float guiScale)
        => strip with { Height = strip.Height + HoverExtra * Scale(guiScale) };

    /// <summary>
    /// Lays the five category segments of <paramref name="levels"/> end to end inside <paramref name="strip"/> into
    /// <paramref name="segments"/> (index = <see cref="UixNutritionCategory"/>; at least <see cref="CategoryCount"/> long):
    /// the boundaries are the cumulative fractions / <see cref="CategoryCount"/> of the width, each rounded to a whole pixel, so
    /// neighbouring segments share an edge (no seams, no overlap). Left to right from the strip's left edge, or, with
    /// <paramref name="rightToLeft"/> (vanilla's satiety bar fills from the right), mirrored from the right edge with Fruit
    /// rightmost. An empty category gets a zero-width rect at its boundary. Returns the total filled width.
    /// </summary>
    public static float Compute(UixRect strip, in UixNutritionLevels levels, bool rightToLeft, Span<UixRect> segments)
    {
        if (segments.Length < CategoryCount)
        {
            throw new ArgumentException($"Needs room for {CategoryCount} segments.", nameof(segments));
        }
        float width = float.IsFinite(strip.Width) ? Math.Max(0f, strip.Width) : 0f;
        float sum = 0f;
        float start = 0f;
        for (int i = 0; i < CategoryCount; i++)
        {
            sum += Fraction(levels.Get((UixNutritionCategory)i), levels.Max);
            float end = MathF.Round(width * sum / CategoryCount);
            float x = rightToLeft ? strip.Right - end : strip.X + start;
            segments[i] = new UixRect(x, strip.Y, end - start, strip.Height);
            start = end;
        }
        return start;
    }

    /// <summary>
    /// The tooltip bubble for text <paramref name="textWidth"/> x <paramref name="textHeight"/> (render pixels) at the mouse:
    /// <see cref="TooltipMouseOffset"/> right of it, its bottom <see cref="TooltipGap"/> above it, padded by
    /// <see cref="TooltipPadding"/> (all x scale), then kept inside the screen (x / y never below 0).
    /// </summary>
    public static UixRect TooltipRect(float mouseX, float mouseY, float textWidth, float textHeight, float guiScale, float screenWidth, float screenHeight)
    {
        float scale = Scale(guiScale);
        float pad = TooltipPadding * scale;
        float w = Math.Max(0f, Finite(textWidth)) + 2f * pad;
        float h = Math.Max(0f, Finite(textHeight)) + 2f * pad;
        float x = Finite(mouseX) + TooltipMouseOffset * scale;
        float y = Finite(mouseY) - TooltipGap * scale - h;
        x = Math.Clamp(x, 0f, Math.Max(0f, Finite(screenWidth) - w));
        y = Math.Clamp(y, 0f, Math.Max(0f, Finite(screenHeight) - h));
        return new UixRect(x, y, w, h);
    }

    private static float Scale(float guiScale) => float.IsFinite(guiScale) && guiScale > 0f ? guiScale : 1f;

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}

/// <summary>
/// Named style classes of the HUD nutrition bar (overridable by a style document): <c>nutrition.fruit</c>,
/// <c>nutrition.vegetable</c>, <c>nutrition.grain</c>, <c>nutrition.protein</c>, <c>nutrition.dairy</c> (one segment each; the
/// fill colour is the segment colour), <c>nutrition.track</c> (the strip behind the segments) and <c>nutrition.tooltip</c> (the
/// hover bubble listing the five percentages; its text colour is the tooltip text). Vanilla draws every nutrition bar in the
/// single <c>GuiStyle.FoodBarColor</c>, so there is no vanilla palette to match; the defaults derive from the theme tokens:
/// fruit = danger mixed toward primary (berry), vegetable = success, grain = warning lightened (wheat), protein = danger mixed
/// toward warning and darkened (meat), dairy = focus ring lightened (milk), track = background at the stat bar track alpha.
/// Segments are square-cornered and borderless (the strip is only a few pixels tall).
/// </summary>
public static class UixNutritionBarStyles
{
    public const string FruitClass = "nutrition.fruit";
    public const string VegetableClass = "nutrition.vegetable";
    public const string GrainClass = "nutrition.grain";
    public const string ProteinClass = "nutrition.protein";
    public const string DairyClass = "nutrition.dairy";
    public const string TrackClass = "nutrition.track";
    public const string TooltipClass = "nutrition.tooltip";

    /// <summary>How far fruit's danger colour is mixed toward primary.</summary>
    public const float FruitPrimaryMix = 0.35f;

    /// <summary>How far grain's warning colour is lightened.</summary>
    public const float GrainLighten = 0.35f;

    /// <summary>How far protein's danger colour is mixed toward warning (then darkened by <see cref="ProteinDarken"/>).</summary>
    public const float ProteinWarningMix = 0.3f;

    /// <summary>How far protein's colour is darkened.</summary>
    public const float ProteinDarken = 0.25f;

    /// <summary>How far dairy's focus ring colour is lightened.</summary>
    public const float DairyLighten = 0.6f;

    /// <summary>Alpha multiplier of the theme background for the track (same as the stat bar track).</summary>
    public const float TrackAlpha = UixStatbarStyles.TrackAlpha;

    /// <summary>Elevation of the tooltip bubble.</summary>
    public const float TooltipElevation = 2f;

    /// <summary>The style class of <paramref name="category"/>'s segment.</summary>
    public static string ClassName(UixNutritionCategory category) => category switch
    {
        UixNutritionCategory.Fruit => FruitClass,
        UixNutritionCategory.Vegetable => VegetableClass,
        UixNutritionCategory.Grain => GrainClass,
        UixNutritionCategory.Protein => ProteinClass,
        UixNutritionCategory.Dairy => DairyClass,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    /// <summary>The default segment colour of <paramref name="category"/> (opaque).</summary>
    public static UixColor SegmentColor(UixTheme theme, UixNutritionCategory category)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor color = category switch
        {
            UixNutritionCategory.Fruit => c.Danger.Mix(c.Primary, FruitPrimaryMix),
            UixNutritionCategory.Vegetable => c.Success,
            UixNutritionCategory.Grain => c.Warning.Lighten(GrainLighten),
            UixNutritionCategory.Protein => c.Danger.Mix(c.Warning, ProteinWarningMix).Darken(ProteinDarken),
            UixNutritionCategory.Dairy => c.FocusRing.Lighten(DairyLighten),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
        };
        return color.WithAlpha(1f);
    }

    /// <summary>Default segment class: solid <see cref="SegmentColor"/>, no border, radius 0, same in every state.</summary>
    public static UixStateStyles Segment(UixTheme theme, UixNutritionCategory category)
    {
        UixColor color = SegmentColor(theme, category);
        return UixStateStyles.Uniform(new UixVisual { TextColor = color }.WithFill(color));
    }

    /// <summary>Default track class: the theme background at <see cref="TrackAlpha"/>, no border, radius 0.</summary>
    public static UixStateStyles Track(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor track = theme.Colors.Background.MultiplyAlpha(TrackAlpha);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.Text }.WithFill(track));
    }

    /// <summary>Default tooltip class: the raised popover surface (sm radius, <see cref="TooltipElevation"/>), text colour.</summary>
    public static UixStateStyles Tooltip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixSelectionStyles.RaisedSurface(theme, theme.Radii.Sm, TooltipElevation));
    }
}
