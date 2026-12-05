using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Row geometry of vanilla's <c>GuiElementFlatList</c> (VSSurvivalMod, the handbook list), reproduced exactly so a themed
/// subclass draws its rows where vanilla's click and hover tests expect them. Vanilla places visible row <c>n</c> at
/// <c>y = 5 + listAbsY + insideAbsY + n * scaled(cellHeight + cellSpacing)</c> (the unscaled 5 is vanilla's own constant), hit-tests
/// <c>[y - scaled(yPad), y + scaled(cellHeight) - scaled(yPad)]</c> across the list's inner width and only draws rows whose
/// running offset lies within 50 px of the list. All values are render pixels unless noted.
/// </summary>
public static class UixFlatListLayout
{
    /// <summary>Vanilla's unscaled constant added to every row's y (<c>5.0 + Bounds.absY + offset</c>).</summary>
    public const float RowTopOffset = 5f;

    /// <summary>Rows whose running offset is more than this many pixels above / below the list are not drawn (vanilla 50).</summary>
    public const float CullMargin = 50f;

    /// <summary>Vanilla <c>unscaledCellHeight</c> default.</summary>
    public const float CellHeight = 40f;

    /// <summary>Vanilla <c>unscaledCellSpacing</c> default.</summary>
    public const float CellSpacing = 5f;

    /// <summary>Vanilla <c>unscalledYPad</c> default (the hover / hit band starts this far above the row y).</summary>
    public const float YPad = 8f;

    /// <summary>The y vanilla passes to <c>RenderListEntryTo</c> for a row at running offset <paramref name="offset"/>.</summary>
    public static float RowY(double listAbsY, double offset) => (float)(RowTopOffset + listAbsY + offset);

    /// <summary>The running offset step between two visible rows: <c>scaled(cellHeight + cellSpacing)</c>.</summary>
    public static double RowStep(float cellHeight, float cellSpacing, float guiScale) => (cellHeight + cellSpacing) * Sanitize(guiScale);

    /// <summary>The hover / hit band of a row (vanilla's mouse test): x .. x + width, rowY - yPad .. rowY - yPad + cellHeight.</summary>
    public static UixRect RowBand(double x, float rowY, double innerWidth, float cellHeight, float yPad, float guiScale)
    {
        float s = Sanitize(guiScale);
        return new UixRect((float)x, rowY - yPad * s, (float)Math.Max(0.0, innerWidth), Math.Max(0f, cellHeight) * s);
    }

    /// <summary>
    /// Whether the mouse is over a row band, with vanilla's exact comparisons (<c>x &gt; left</c>, <c>x &lt;= right</c>,
    /// <c>y &gt;= top</c>, <c>y &lt;= bottom</c>).
    /// </summary>
    public static bool IsOverRow(int mouseX, int mouseY, UixRect band)
        => mouseX > band.X && mouseX <= band.X + band.Width && mouseY >= band.Y && mouseY <= band.Y + band.Height;

    /// <summary>Whether vanilla draws a row at running offset <paramref name="offset"/> of a list <paramref name="outerHeight"/> high.</summary>
    public static bool IsDrawn(double offset, double outerHeight) => offset > -CullMargin && offset < outerHeight + CullMargin;

    /// <summary>
    /// The highlight drawn behind a hovered row: the band inset by <paramref name="insetX"/> left / right (unscaled), clamped to a
    /// non-negative width.
    /// </summary>
    public static UixRect Highlight(UixRect band, float insetX, float guiScale)
    {
        float d = Math.Max(0f, float.IsFinite(insetX) ? insetX : 0f) * Sanitize(guiScale);
        float w = Math.Max(0f, band.Width - 2f * d);
        return new UixRect(band.X + Math.Min(d, band.Width * 0.5f), band.Y, w, band.Height);
    }

    private static float Sanitize(float guiScale) => float.IsFinite(guiScale) && guiScale > 0f ? guiScale : 1f;
}

/// <summary>Theme colours of the themed flat list rows (playground <c>.uix-flatlist__row</c>).</summary>
public static class UixFlatListStyles
{
    /// <summary>Hovered row fill: the raised surface at 75 % (CSS <c>color-mix(surface-raised 75%, transparent)</c>).</summary>
    public const float HoverFillAlpha = 0.75f;

    /// <summary>Hovered row border: the border colour at 60 %, 1 px.</summary>
    public const float HoverBorderAlpha = 0.6f;

    /// <summary>Left / right inset of the row highlight inside the list (unscaled).</summary>
    public const float HighlightInsetX = 2f;

    public static UixColor HoverFill(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.SurfaceRaised.MultiplyAlpha(HoverFillAlpha);
    }

    public static UixColor HoverBorder(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Border.MultiplyAlpha(HoverBorderAlpha);
    }
}
