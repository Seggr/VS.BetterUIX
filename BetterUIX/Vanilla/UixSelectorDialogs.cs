using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Controls.Rendering;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.GameContent;
using GuiDialogToolMode = Vintagestory.Client.NoObf.GuiDialogToolMode;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX versions of the vanilla selector dialogs (<see cref="GuiDialogToolMode"/>, F key;
/// <see cref="GuiDialogBlockEntityRecipeSelector"/>, knapping / clay forming / smithing recipe picker) into the dialog's
/// <c>SingleComposer</c> under the composer key vanilla used. Every vanilla element key is kept with a compatible element:
/// <c>"skillitemgrid-N"</c> / <c>"skillitemgrid"</c> = <see cref="UixSkillItemGrid"/> (a <see cref="GuiElementSkillItemGrid"/>),
/// <c>"name"</c> / <c>"desc"</c> / <c>"ingredient"</c> = <see cref="GuiElementDynamicText"/> with themed fonts, so the
/// dialogs' own private click / hover handlers (bound as delegates) keep driving them: tool mode selection (packet, keep-open
/// recompose, close), recipe selection (callback, close; cancel on close). Like vanilla, the tool mode dialog has no title bar
/// and the recipe selector has one (<see cref="UixThemedDialogTitleBar"/>, close = <c>TryClose</c>). Geometry:
/// <see cref="UixSelectorDialogLayout"/>. Called by <see cref="SelectorDialogPatch"/>; exceptions propagate to it.
/// </summary>
internal static class UixSelectorDialogs
{
    public const string InsetKey = "betteruix-inset";

    /// <summary>The recipe selector's scrollbar (only with more than <see cref="UixSelectorDialogLayout.RecipeMaxVisibleRows"/> rows).</summary>
    public const string ScrollbarKey = "betteruix-scrollbar";

    // Vanilla element keys.
    public const string ToolModeGridKeyPrefix = "skillitemgrid-";
    public const string RecipeGridKey = "skillitemgrid";
    public const string NameKey = "name";
    public const string DescriptionKey = "desc";
    public const string IngredientKey = "ingredient";

    private static readonly FieldInfo? ToolModeLinesField = AccessTools.Field(typeof(GuiDialogToolMode), "multilineItems");
    private static readonly MethodInfo? ToolModeClickMethod = AccessTools.Method(typeof(GuiDialogToolMode), "OnSlotClick", new[] { typeof(int) });
    private static readonly MethodInfo? ToolModeOverMethod =
        AccessTools.Method(typeof(GuiDialogToolMode), "OnSlotOver", new[] { typeof(int), typeof(int) });

    private static readonly FieldInfo? RecipeItemsField = AccessTools.Field(typeof(GuiDialogBlockEntityRecipeSelector), "skillItems");
    private static readonly MethodInfo? RecipeClickMethod =
        AccessTools.Method(typeof(GuiDialogBlockEntityRecipeSelector), "OnSlotClick", new[] { typeof(int) });
    private static readonly MethodInfo? RecipeOverMethod =
        AccessTools.Method(typeof(GuiDialogBlockEntityRecipeSelector), "OnSlotOver", new[] { typeof(int) });

    /// <summary>The first private vanilla member a dialog kind needs that was not found, or null when all exist.</summary>
    public static string? MissingMember(SelectorDialogKind kind) => kind switch
    {
        SelectorDialogKind.ToolMode => ToolModeLinesField is null ? "GuiDialogToolMode.multilineItems"
            : ToolModeClickMethod is null ? "GuiDialogToolMode.OnSlotClick(int)"
            : ToolModeOverMethod is null ? "GuiDialogToolMode.OnSlotOver(int, int)" : null,
        SelectorDialogKind.RecipeSelector => RecipeItemsField is null ? "GuiDialogBlockEntityRecipeSelector.skillItems"
            : RecipeClickMethod is null ? "GuiDialogBlockEntityRecipeSelector.OnSlotClick(int)"
            : RecipeOverMethod is null ? "GuiDialogBlockEntityRecipeSelector.OnSlotOver(int)" : null,
        _ => "unknown dialog kind",
    };

    /// <summary>
    /// Tool modes: one <see cref="UixSkillItemGrid"/> per line of vanilla's <c>multilineItems</c> (keys
    /// <c>"skillitemgrid-N"</c>; a click reports the mode's overall index, a hover its line and index, both to vanilla's
    /// handlers), then the hovered mode's <c>"name"</c>. No title bar (vanilla has none).
    /// </summary>
    public static void ComposeToolMode(GuiDialogToolMode dialog, ICoreClientAPI capi, ElementBounds vanillaBounds, Action<Exception> log)
    {
        var lines = ToolModeLinesField!.GetValue(dialog) as List<List<SkillItem>>
            ?? throw new InvalidOperationException("The tool mode dialog has no tool modes.");
        Action<int> click = UixMachineDialogs.Bind<Action<int>>(dialog, ToolModeClickMethod!);
        Action<int, int> over = UixMachineDialogs.Bind<Action<int, int>>(dialog, ToolModeOverMethod!);
        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont nameFont = NameFont(theme);
        string name = UixMachineDialogs.TextOf(dialog.SingleComposer, NameKey);

        var counts = new int[lines.Count];
        float maxNameWidth = 0f;
        for (int k = 0; k < lines.Count; k++)
        {
            List<SkillItem>? line = lines[k];
            counts[k] = line?.Count ?? 0;
            if (line is null)
            {
                continue;
            }
            foreach (SkillItem? item in line)
            {
                if (!string.IsNullOrEmpty(item?.Name))
                {
                    maxNameWidth = Math.Max(maxNameWidth, (float)(nameFont.GetTextExtents(item.Name).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale)));
                }
            }
        }
        UixToolModeLayout layout = UixSelectorDialogLayout.ToolMode(counts, maxNameWidth);

        GuiComposer composer = UixMachineDialogs.BeginShell(dialog, capi, vanillaBounds, layout.Width, layout.Height, "", log,
            withTitleBar: false);
        int firstIndex = 0;
        for (int k = 0; k < lines.Count; k++)
        {
            int lineIndex = k;
            int first = firstIndex;
            List<SkillItem> items = lines[k] ?? new List<SkillItem>();
            var grid = new UixSkillItemGrid(capi, items, items.Count, 1, n => click(first + n),
                UixMachineDialogs.Bounds(layout.Line(k, items.Count)))
            {
                OnSlotOver = n => over(lineIndex, n),
            };
            composer.AddInteractiveElement(grid, ToolModeGridKeyPrefix + k);
            firstIndex += items.Count;
        }
        composer.AddInteractiveElement(new UixCenteredDynamicText(capi, name, nameFont, UixMachineDialogs.Bounds(layout.Name)), NameKey);
        dialog.SingleComposer = composer.Compose();
    }

    /// <summary>
    /// Recipe selector: themed title bar ("Select Recipe", like vanilla), the recipe grid (<c>"skillitemgrid"</c>, vanilla's
    /// <c>skillItems</c> list, so later <c>SetIngredientCounts</c> calls are seen) in an inset well, then the hovered
    /// recipe's <c>"name"</c>, <c>"desc"</c> and <c>"ingredient"</c> texts (carried over on a theme recompose). At most
    /// <see cref="UixSelectorDialogLayout.RecipeMaxVisibleRows"/> rows show; with more, the grid scrolls in a clip with a themed
    /// scrollbar (<see cref="ScrollbarKey"/>) and the mouse wheel; the scroll position survives a theme recompose.
    /// </summary>
    public static void ComposeRecipeSelector(GuiDialogBlockEntityRecipeSelector dialog, ICoreClientAPI capi, ElementBounds vanillaBounds,
        Action<Exception> log)
    {
        var items = RecipeItemsField!.GetValue(dialog) as List<SkillItem>
            ?? throw new InvalidOperationException("The recipe selector has no recipes.");
        Action<int> click = UixMachineDialogs.Bind<Action<int>>(dialog, RecipeClickMethod!);
        Action<int> over = UixMachineDialogs.Bind<Action<int>>(dialog, RecipeOverMethod!);
        UixTheme theme = UixMachineDialogs.Theme();
        GuiComposer? previous = dialog.SingleComposer;
        string name = UixMachineDialogs.TextOf(previous, NameKey);
        string description = UixMachineDialogs.TextOf(previous, DescriptionKey);
        string ingredient = UixMachineDialogs.TextOf(previous, IngredientKey);
        UixRecipeSelectorLayout layout = UixSelectorDialogLayout.RecipeSelector(items.Count);
        // A theme recompose keeps the scroll position.
        float scroll = previous?.GetElement(ScrollbarKey) is GuiElementScrollbar previousScrollbar ? previousScrollbar.CurrentYPosition : 0f;

        GuiComposer composer = UixMachineDialogs.BeginShell(dialog, capi, vanillaBounds, layout.Width, layout.Height,
            Lang.Get("Select Recipe"), log);
        composer.AddUixPanel(UixMachineDialogs.Bounds(layout.Inset), key: InsetKey);
        if (layout.IsScrollable)
        {
            // More than RecipeMaxVisibleRows rows: the whole grid scrolls inside the clip (scrollbar drag, mouse wheel anywhere over the
            // dialog: the composer offers unhandled wheel events to the scrollbar). Vanilla's click / hover maths follow the moved bounds.
            var scrolled = new UixSkillItemGrid(capi, items, layout.Columns, layout.Rows, click,
                ElementBounds.Fixed(0, 0, layout.Grid.Width, layout.Grid.Height))
            {
                OnSlotOver = over,
            };
            composer.AddUixScrollbar(value => ApplyRecipeScroll(composer, layout, value), UixMachineDialogs.Bounds(layout.Scrollbar), ScrollbarKey)
                .BeginClip(UixMachineDialogs.Bounds(layout.Clip));
            composer.AddInteractiveElement(scrolled, RecipeGridKey);
            composer.EndClip();
        }
        else
        {
            var grid = new UixSkillItemGrid(capi, items, layout.Columns, layout.Rows, click, UixMachineDialogs.Bounds(layout.Grid))
            {
                OnSlotOver = over,
            };
            composer.AddInteractiveElement(grid, RecipeGridKey);
        }
        composer.AddDynamicText(name, NameFont(theme), UixMachineDialogs.Bounds(layout.Name), NameKey);
        composer.AddDynamicText(description, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted),
            UixMachineDialogs.Bounds(layout.Description), DescriptionKey);
        composer.AddDynamicText(ingredient, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text),
            UixMachineDialogs.Bounds(layout.Ingredient), IngredientKey);
        dialog.SingleComposer = composer.Compose();
        InitRecipeScroll(composer, layout, scroll);
    }

    /// <summary>
    /// After composing a scrolling recipe selector: the scrollbar's range (visible = the clip, total = every row without the last
    /// trailing padding, so the value runs 0..<see cref="UixRecipeSelectorLayout.MaxScroll"/>) and the restored position.
    /// </summary>
    private static void InitRecipeScroll(GuiComposer composer, UixRecipeSelectorLayout layout, float scroll)
    {
        if (!layout.IsScrollable || composer.GetElement(ScrollbarKey) is not GuiElementScrollbar scrollbar)
        {
            return;
        }
        scrollbar.SetHeights(layout.Clip.Height, layout.Clip.Height + layout.MaxScroll);
        float clamped = layout.ClampScroll(scroll);
        if (clamped > 0f)
        {
            scrollbar.CurrentYPosition = clamped;
            scrollbar.TriggerChanged();
        }
    }

    /// <summary>Moves the recipe grid up by the scroll value (clamped) inside its clip.</summary>
    private static void ApplyRecipeScroll(GuiComposer composer, UixRecipeSelectorLayout layout, float value)
    {
        if (composer.GetElement(RecipeGridKey) is not GuiElement grid)
        {
            return;
        }
        grid.Bounds.fixedY = -layout.ClampScroll(value);
        grid.Bounds.CalcWorldBounds();
    }

    /// <summary>The hovered entry's name: theme Base size, medium weight, text colour.</summary>
    internal static CairoFont NameFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, UixFontWeight.Medium, theme.Colors.Text);
}

/// <summary>
/// A vanilla <see cref="GuiElementDynamicText"/> (vanilla keeps reading and writing it with <c>GetDynamicText(key)</c>) whose one-line
/// caption is drawn centred in its bounds on a whole device pixel (STYLE-GUIDE §7.6, R6:
/// <see cref="UixSelectorDialogLayout.CaptionOffset"/>). The text is composed left-aligned, as vanilla does, and the texture is
/// drawn shifted by the offset (vanilla's centre orientation lands on half pixels). A caption as wide as the bounds, or one that
/// wraps, stays where vanilla puts it. The bounds are unchanged, so a click on the text area behaves as before.
/// </summary>
internal sealed class UixCenteredDynamicText : GuiElementDynamicText
{
    private string? measuredText;
    private float measuredWidth;

    public UixCenteredDynamicText(ICoreClientAPI capi, string text, CairoFont font, ElementBounds bounds)
        : base(capi, text, font, bounds)
    {
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        float offset = UixSelectorDialogLayout.CaptionOffset((float)Bounds.InnerWidth, TextWidth());
        if (offset <= 0f)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        double ox = Bounds.renderOffsetX;
        Bounds.renderOffsetX = ox + offset;
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            Bounds.renderOffsetX = ox;
        }
    }

    /// <summary>The current text's width in device px (vanilla's measure), re-measured only when the text changes.</summary>
    private float TextWidth()
    {
        string current = GetText() ?? "";
        if (!string.Equals(current, measuredText, StringComparison.Ordinal))
        {
            measuredText = current;
            measuredWidth = current.Length == 0 || Font is null ? 0f : (float)Font.GetTextExtents(current).Width;
        }
        return measuredWidth;
    }
}
