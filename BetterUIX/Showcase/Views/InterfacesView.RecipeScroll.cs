using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Sample = BetterUIX.Showcase.Views.InventoryView.SampleItem;

namespace BetterUIX.Showcase.Views;

public sealed partial class InterfacesView
{
    /// <summary>
    /// A clay-forming sized recipe list: 8 rows of 7, more than <see cref="UixSelectorDialogLayout.RecipeMaxVisibleRows"/>, so the selector
    /// scrolls (playground <c>RECIPE_SCROLL_SAMPLE</c> in <c>views/interfaces.js</c>).
    /// </summary>
    private const int RecipeScrollSample = 52;

    private const string RecipeScrollSuffix = "-preview-recipescroll";

    /// <summary>
    /// The scrolling recipe selector (TODO-0419), display-only, from the pieces <see cref="UixSelectorDialogs.ComposeRecipeSelector"/>
    /// uses for more than <see cref="UixSelectorDialogLayout.RecipeMaxVisibleRows"/> rows: <see cref="UixRecipeSelectorLayout"/>, a
    /// <see cref="UixSkillItemGrid"/> at the clip's origin inside <c>BeginClip(Clip)</c> that the <see cref="UixScrollbar"/> moves up by the
    /// clamped value, the scrollbar's range (visible = the clip, total = clip + <see cref="UixRecipeSelectorLayout.MaxScroll"/>) and vanilla's
    /// recipe items (<c>GuiDialogBlockEntityRecipeSelector</c>: the output stack drawn by a render handler). The wheel anywhere over the window
    /// scrolls the recipes (the content area's scroll view hands it over: <see cref="UixScrollView.HandOffWheel"/>); hovering a recipe shows
    /// its name like vanilla's <c>OnSlotOver</c>, a click only reports.
    /// </summary>
    private static void ComposeScrollingRecipeSelector(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(RecipeScrollSample);
        string[] names = Enumerable.Range(0, RecipeScrollSample).Select(i => Recipes[i % Recipes.Length].Name).ToArray();
        List<SkillItem> items = Enumerable.Range(0, RecipeScrollSample).Select(i => RecipeItem(capi, Recipes[i % Recipes.Length])).ToList();

        (double x, double y) = row.Place($"Recipe selector, {RecipeScrollSample} recipes ({UixSelectorDialogLayout.RecipeMaxVisibleRows} rows shown, scrolls)",
            l.Width, l.Height);
        var window = new ShowcaseWindowPreview(capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("Select Recipe", "Select Recipe"), l.Width, l.Height,
            new PreviewPart[] { new InsetPart(l.Inset) }, context.ReportClick);
        composer.AddInteractiveElement(window);

        string nameKey = "name" + RecipeScrollSuffix;
        string shownName = names[0];
        UixSkillItemGrid? grid = null;
        var scrollbar = new UixScrollbar(capi, value =>
        {
            // ApplyRecipeScroll: the grid moves up by the clamped value inside its clip.
            if (grid is not null)
            {
                grid.Bounds.fixedY = -l.ClampScroll(value);
                grid.Bounds.CalcWorldBounds();
            }
        }, At(x, y, l.Scrollbar));
        composer.AddInteractiveElement(scrollbar, "scrollbar" + RecipeScrollSuffix);
        grid = new UixSkillItemGrid(capi, items, l.Columns, l.Rows, i => context.ReportClick($"Recipe selector: {names[i]} (preview only)"),
            ElementBounds.Fixed(0, 0, l.Grid.Width, l.Grid.Height))
        {
            OnSlotOver = i =>
            {
                if (i < 0 || i >= names.Length || names[i] == shownName)
                {
                    return;
                }
                shownName = names[i];
                composer.GetDynamicText(nameKey)?.SetNewText(shownName);
            },
        };
        composer.BeginClip(At(x, y, l.Clip));
        composer.AddInteractiveElement(grid, "skillitemgrid" + RecipeScrollSuffix);
        composer.EndClip();

        composer.AddDynamicText(shownName, UixSelectorDialogs.NameFont(context.Theme), At(x, y, l.Name), nameKey);
        // The same texts as the 9-recipe demo and the playground's RECIPE_SCROLL_SAMPLE demo (the RECIPES samples repeated).
        composer.AddUixLabel("Knap a flint stone into the outlined shape.", At(x, y, l.Description, 0), UixTextSize.Sm, tone: UixLabelTone.Muted);
        composer.AddUixLabel("Requires 1 x Flint", At(x, y, l.Ingredient, 0), UixTextSize.Sm);

        // The content area's scroll view gets the wheel first: over this window it goes to the recipe scrollbar.
        composer.GetUixScrollView(UixShowcaseDialog.ScrollKey).HandOffWheel(window.Bounds, scrollbar);
        bool ranged = false;
        composer.OnComposed += () =>
        {
            if (ranged)
            {
                return;
            }
            ranged = true;
            // InitRecipeScroll: visible = the clip, total = every row without the last trailing padding.
            scrollbar.SetHeights(l.Clip.Height, l.Clip.Height + l.MaxScroll);
        };
    }

    /// <summary>A recipe entry as vanilla's recipe selector builds it: the output stack drawn by a render handler in the cell.</summary>
    private static SkillItem RecipeItem(ICoreClientAPI capi, (string Name, string Code) recipe)
    {
        var item = new SkillItem { Code = new AssetLocation(recipe.Code), Name = recipe.Name };
        if (InventoryView.Stack(capi, new Sample(0, recipe.Code, false, 1)) is { } stack)
        {
            var slot = new DummySlot(stack);
            // GuiDialogBlockEntityRecipeSelector: centred in the slot (size - 5), the passive slot's item size.
            item.RenderHandler = (_, _, posX, posY) =>
            {
                double size = GuiElement.scaled(GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding - 5.0);
                capi.Render.RenderItemstackToGui(slot, posX + size / 2.0, posY + size / 2.0, 100.0,
                    (float)GuiElement.scaled(GuiElementPassiveItemSlot.unscaledItemSize), -1, true, false, true);
            };
        }
        return item;
    }
}
