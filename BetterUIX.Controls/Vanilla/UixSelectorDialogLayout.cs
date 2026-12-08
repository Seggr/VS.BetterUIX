using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Layout of the BetterUIX tool mode dialog (vanilla <c>GuiDialogToolMode</c>); dialog-relative, unscaled. One skill
/// item grid per line (<see cref="Line"/>), the hovered mode's name below them.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Columns">Cells of the longest line (at least 1, like vanilla).</param>
/// <param name="Lines">Number of lines (grids).</param>
/// <param name="Name">The hovered mode's name text (vanilla key <c>"name"</c>).</param>
public readonly record struct UixToolModeLayout(float Width, float Height, int Columns, int Lines, UixRect Name)
{
    /// <summary>
    /// The grid of line <paramref name="line"/> holding <paramref name="itemCount"/> modes: one pitch high, one pitch
    /// per item wide (vanilla grid bounds), lines <see cref="UixSelectorDialogLayout.ToolModeLinePitch"/> apart.
    /// Negative arguments count as 0.
    /// </summary>
    public UixRect Line(int line, int itemCount)
    {
        const float p = UixSelectorDialogLayout.ToolModePadding;
        int l = Math.Clamp(line, 0, UixSelectorDialogLayout.MaxCount);
        int n = Math.Clamp(itemCount, 0, UixSelectorDialogLayout.MaxCount);
        return new UixRect(p, p + l * UixSelectorDialogLayout.ToolModeLinePitch, n * UixSelectorDialogLayout.Pitch, UixSelectorDialogLayout.Pitch);
    }
}

/// <summary>
/// Layout of the BetterUIX recipe selector (vanilla <c>GuiDialogBlockEntityRecipeSelector</c>); dialog-relative,
/// unscaled. The recipe grid sits in an inset well below the title bar; the hovered recipe's name, description and
/// ingredient line follow below it.
/// </summary>
public readonly record struct UixRecipeSelectorLayout(
    float Width,
    float Height,
    int Columns,
    int Rows,
    UixRect Inset,
    UixRect Grid,
    UixRect Name,
    UixRect Description,
    UixRect Ingredient);

/// <summary>
/// Pure geometry of the BetterUIX selector dialogs (tool modes, recipe selector). Grid metrics follow vanilla (slot 48 +
/// padding 3 = <see cref="Pitch"/>), the frame is the compact BetterUIX one (<see cref="UixDialogShellLayout"/>); all
/// values are unscaled GUI units relative to the dialog's top-left corner.
/// </summary>
public static class UixSelectorDialogLayout
{
    /// <summary>Cell pitch (vanilla slot size 48 + padding 3).</summary>
    public const float Pitch = 51f;

    /// <summary>Counts above this are clamped (keeps the arithmetic from overflowing for absurd inputs).</summary>
    public const int MaxCount = 4096;

    /// <summary>Tool mode dialog padding (<see cref="UixDialogShellLayout.Padding"/>, = vanilla <c>ElementToDialogPadding / 2</c>; no title bar).</summary>
    public const float ToolModePadding = UixDialogShellLayout.Padding;

    /// <summary>Vertical gap between tool mode lines (vanilla <c>BelowCopy(0, 5)</c>).</summary>
    public const float ToolModeLineGap = 5f;

    /// <summary>Distance between the tops of two tool mode lines.</summary>
    public const float ToolModeLinePitch = Pitch + ToolModeLineGap;

    /// <summary>Gap between the last tool mode line and the name text.</summary>
    public const float ToolModeNameGap = 6f;

    /// <summary>Height of the tool mode name text (vanilla 25).</summary>
    public const float ToolModeNameHeight = 25f;

    /// <summary>Recipe selector padding (<see cref="UixDialogShellLayout.Padding"/>; vanilla <c>ElementToDialogPadding</c> is 20).</summary>
    public const float RecipePadding = UixDialogShellLayout.Padding;

    /// <summary>
    /// Recipe selector: the grid's inset starts this far below the padded top, just under the compact title bar
    /// (<see cref="UixDialogShellLayout.ContentTop"/> − <see cref="RecipePadding"/>; vanilla 30).
    /// </summary>
    public const float RecipeContentTop = UixDialogShellLayout.ContentTop - RecipePadding;

    /// <summary>Recipe selector: maximum columns (vanilla 7).</summary>
    public const int RecipeMaxColumns = 7;

    /// <summary>Recipe selector: minimum content width (vanilla 300).</summary>
    public const float RecipeMinContentWidth = 300f;

    /// <summary>Recipe selector: padding of the inset well around the grid (<see cref="UixDialogShellLayout.InsetPadding"/>).</summary>
    public const float RecipeInsetPadding = UixDialogShellLayout.InsetPadding;

    /// <summary>Recipe selector: gap between the inset and the name text.</summary>
    public const float RecipeNameGap = 6f;

    /// <summary>Recipe selector: gap between the name, description and ingredient texts.</summary>
    public const float RecipeTextGap = 4f;

    /// <summary>Recipe selector: name text height.</summary>
    public const float RecipeNameHeight = 24f;

    /// <summary>Recipe selector: description text height (about three lines of small text).</summary>
    public const float RecipeDescriptionHeight = 48f;

    /// <summary>Recipe selector: ingredient text height.</summary>
    public const float RecipeIngredientHeight = 20f;

    /// <summary>
    /// The tool mode dialog for lines of <paramref name="lineItemCounts"/> modes (vanilla splits the modes at
    /// <c>SkillItem.Linebreak</c>). Content width = max(longest line × <see cref="Pitch"/>, widest name + 1) like vanilla
    /// (<paramref name="maxNameWidth"/> unscaled; negative / non-finite counts as 0). Null or empty → one empty line.
    /// </summary>
    public static UixToolModeLayout ToolMode(IReadOnlyList<int>? lineItemCounts, float maxNameWidth)
    {
        int lines = Math.Clamp(lineItemCounts?.Count ?? 0, 0, MaxCount);
        int columns = 1;
        for (int i = 0; i < lines; i++)
        {
            columns = Math.Max(columns, Math.Clamp(lineItemCounts![i], 0, MaxCount));
        }
        lines = Math.Max(1, lines);
        float nameWidth = float.IsFinite(maxNameWidth) ? Math.Max(0f, maxNameWidth) : 0f;
        float contentWidth = Math.Max(columns * Pitch, nameWidth + 1f);
        float linesHeight = lines * Pitch + (lines - 1) * ToolModeLineGap;
        var name = new UixRect(ToolModePadding, ToolModePadding + linesHeight + ToolModeNameGap, contentWidth, ToolModeNameHeight);
        return new UixToolModeLayout(contentWidth + 2 * ToolModePadding, name.Bottom + ToolModePadding, columns, lines, name);
    }

    /// <summary>
    /// The recipe selector for <paramref name="recipeCount"/> recipes: min(n, 7) columns, ceil(n / columns) rows
    /// (n = max(1, count), vanilla), the grid centred in an inset well spanning the content width
    /// (max(300, grid + inset padding)), then the name, description and ingredient texts.
    /// </summary>
    public static UixRecipeSelectorLayout RecipeSelector(int recipeCount)
    {
        int count = Math.Clamp(recipeCount, 1, MaxCount);
        int columns = Math.Min(count, RecipeMaxColumns);
        int rows = (count + columns - 1) / columns;
        float gridWidth = columns * Pitch;
        float gridHeight = rows * Pitch;
        float contentWidth = Math.Max(RecipeMinContentWidth, gridWidth + 2 * RecipeInsetPadding);
        var inset = new UixRect(RecipePadding, RecipePadding + RecipeContentTop, contentWidth, gridHeight + 2 * RecipeInsetPadding);
        // Centre the visible slots (the grid's last pitch includes a trailing padding).
        float visibleWidth = gridWidth - (Pitch - 48f);
        var grid = new UixRect(inset.X + UixPixel.CenterUnscaled(contentWidth, visibleWidth), inset.Y + RecipeInsetPadding, gridWidth, gridHeight);
        var name = new UixRect(RecipePadding, inset.Bottom + RecipeNameGap, contentWidth, RecipeNameHeight);
        var description = new UixRect(RecipePadding, name.Bottom + RecipeTextGap, contentWidth, RecipeDescriptionHeight);
        var ingredient = new UixRect(RecipePadding, description.Bottom + RecipeTextGap, contentWidth, RecipeIngredientHeight);
        return new UixRecipeSelectorLayout(contentWidth + 2 * RecipePadding, ingredient.Bottom + RecipePadding, columns, rows, inset, grid,
            name, description, ingredient);
    }
}
