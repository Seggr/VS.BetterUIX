using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX survival / guest "Inventory and Crafting" window in place of vanilla's private
/// <c>GuiDialogInventory.ComposeSurvivalInvDialog</c> (called by <see cref="CoreWindowPatch"/>): same composer key
/// (<c>"inventory-backpack"</c>), stored in vanilla's private <c>survivalInvDialog</c> field with <c>prevRows</c> set as
/// vanilla does (its <c>ComposeGui</c> then installs it as <c>Composers["maininventory"]</c>). Vanilla keys and types kept:
/// <c>"slotgrid"</c> (<see cref="UixItemSlotGridExcl"/>, a <see cref="GuiElementItemSlotGridExcl"/>), <c>"craftinggrid"</c> /
/// <c>"outputslot"</c> (<see cref="UixItemSlotGrid"/>), <c>"scrollbar"</c> (<see cref="UixScrollbar"/>, bound to our own scroll
/// callback, which also works in guest mode unlike vanilla's). Added: a static themed arrow from the crafting grid down to
/// the output slot (<c>"betteruix-craftingarrow"</c>, a <see cref="UixMachineSymbols"/>). Geometry:
/// <see cref="UixInventoryDialogLayout"/>.
/// </summary>
internal static class UixInventoryWindow
{
    public const string ComposerKey = "inventory-backpack";
    public const string MainInventoryKey = "maininventory";
    public const string SlotGridKey = "slotgrid";
    public const string ScrollbarKey = "scrollbar";
    public const string CraftingGridKey = "craftinggrid";
    public const string OutputSlotKey = "outputslot";
    public const string InsetKey = "betteruix-inset";
    public const string CraftingArrowKey = "betteruix-craftingarrow";

    private const string ComposeMethodName = "ComposeSurvivalInvDialog";

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(typeof(GuiDialogInventory), ComposeMethodName, Type.EmptyTypes);

    private static readonly FieldInfo? BackpackField = AccessTools.Field(typeof(GuiDialogInventory), "backpackInv");
    private static readonly FieldInfo? CraftingField = AccessTools.Field(typeof(GuiDialogInventory), "craftingInv");
    private static readonly FieldInfo? ComposerField = AccessTools.Field(typeof(GuiDialogInventory), "survivalInvDialog");
    private static readonly FieldInfo? PrevRowsField = AccessTools.Field(typeof(GuiDialogInventory), "prevRows");
    private static readonly MethodInfo? SendMethod = AccessTools.Method(typeof(GuiDialogInventory), "SendInvPacket", new[] { typeof(object) });

    /// <summary>The first private vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
        => BackpackField is null ? "GuiDialogInventory.backpackInv"
            : CraftingField is null ? "GuiDialogInventory.craftingInv"
            : ComposerField is null ? "GuiDialogInventory.survivalInvDialog"
            : PrevRowsField is null ? "GuiDialogInventory.prevRows"
            : SendMethod is null ? "GuiDialogInventory.SendInvPacket" : null;

    /// <summary>Builds the window (replaces vanilla's compose; vanilla assigns it to <c>Composers["maininventory"]</c> afterwards).</summary>
    public static void Compose(GuiDialogInventory dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        IInventory backpack = BackpackField!.GetValue(dialog) as IInventory ?? throw new InvalidOperationException("The backpack inventory is null.");
        IInventory crafting = CraftingField!.GetValue(dialog) as IInventory ?? throw new InvalidOperationException("The crafting inventory is null.");
        Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!);

        // Vanilla's recompose trigger (BackpackInv_SlotModified compares ceil(count / 6) with prevRows).
        PrevRowsField!.SetValue(dialog, UixInventoryDialogLayout.VanillaRows(backpack.Count));

        int[] excluded = UixInventoryDialogLayout.BagSlots();
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(UixInventoryDialogLayout.VisibleSlotCount(backpack.Count, excluded));
        // The previous composer (ours or vanilla's) is disposed by CreateCompo below: read its scroll position first.
        float scroll = SlotGridWindow.ScrollOf(ComposerField!.GetValue(dialog) as GuiComposer, ScrollbarKey);

        UixDialogPlacement place = UixInventoryDialogLayout.Placement(capi.Settings.Bool["immersiveMouseMode"]);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey, UixMachineDialogs.Placement(place.Area, place.OffsetX, place.OffsetY),
            g.Width, g.Height, Lang.Get("Inventory and Crafting"), () => dialog.TryClose(), log);
        composer.AddUixPanel(UixMachineDialogs.Bounds(g.Inset), key: InsetKey);
        composer.AddUixScrollbar(value => ApplyScroll(composer, g, value), UixMachineDialogs.Bounds(g.Scrollbar), ScrollbarKey)
            .BeginClip(UixMachineDialogs.Bounds(g.Clip))
            .AddUixItemSlotGridExcl(backpack, send, UixInventoryDialogLayout.Columns, excluded, ElementBounds.Fixed(0, 0, g.Grid.Width, g.Grid.Height),
                SlotGridKey)
            .EndClip()
            .AddUixItemSlotGrid(crafting, send, UixInventoryDialogLayout.CraftingColumns, UixInventoryDialogLayout.CraftingSlots(),
                UixMachineDialogs.Bounds(g.CraftingGrid), CraftingGridKey)
            .AddUixItemSlotGrid(crafting, send, 1, new[] { UixInventoryDialogLayout.OutputSlotId }, UixMachineDialogs.Bounds(g.OutputSlot), OutputSlotKey);
        composer.AddInteractiveElement(UixMachineSymbols.Create(capi, UixMachineDialogs.Bounds(g.CraftingArrow), new[]
        {
            new UixMachineGauge(UixMachineGaugeKind.CraftingArrow, g.CraftingArrow with { X = 0f, Y = 0f }, static () => 0f),
        }, log), CraftingArrowKey);
        composer.Compose();
        ComposerField.SetValue(dialog, composer);

        InitScroll(composer, g, scroll);
        // A bag swap that changes the visible slot count without changing vanilla's row trigger: recompose when our rows change.
        composer.GetUixItemSlotGridExcl(SlotGridKey).AvailableCountChanged = count =>
        {
            if (UixInventoryDialogLayout.Compute(count).Rows != g.Rows)
            {
                capi.Event.EnqueueMainThreadTask(() => RecomposeIfCurrent(dialog, composer), "betteruix-inventory-rows");
            }
        };
    }

    /// <summary>Recomposes the survival window while it shows (theme change): same path as vanilla's bag-count recompose.</summary>
    public static void Recompose(GuiDialogInventory dialog)
    {
        if (ComposerField?.GetValue(dialog) is GuiComposer current)
        {
            RecomposeIfCurrent(dialog, current);
        }
    }

    /// <summary>
    /// Rebuilds the survival window when <paramref name="expected"/> is still the dialog's survival composer, and
    /// re-installs it as <c>Composers["maininventory"]</c> when the old one was installed there (vanilla's
    /// <c>BackpackInv_SlotModified</c> does the same). Runs the vanilla compose method, i.e. our prefix (or vanilla after a
    /// failure).
    /// </summary>
    private static void RecomposeIfCurrent(GuiDialogInventory dialog, GuiComposer expected)
    {
        if (TargetMethod is null || !ReferenceEquals(ComposerField?.GetValue(dialog), expected))
        {
            return;
        }
        bool shown = ReferenceEquals(dialog.Composers[MainInventoryKey], expected);
        TargetMethod.Invoke(dialog, null);
        if (shown && ComposerField!.GetValue(dialog) is GuiComposer rebuilt)
        {
            dialog.Composers[MainInventoryKey] = rebuilt;
        }
    }

    /// <summary>Scrolls the backpack grid inside its clip (all rows reachable, the last one ends inside the clip).</summary>
    private static void ApplyScroll(GuiComposer composer, UixInventoryDialogGeometry g, float value)
    {
        if (composer.GetElement(SlotGridKey) is not GuiElementItemSlotGridBase grid)
        {
            return;
        }
        grid.Bounds.fixedY = -ScrollLayout(g).ClampScroll(value);
        grid.Bounds.CalcWorldBounds();
    }

    private static UixSlotGridLayout ScrollLayout(UixInventoryDialogGeometry g)
        => new(g.SlotCount, UixInventoryDialogLayout.Columns, g.VisibleRows);

    /// <summary>Sets the scrollbar's heights (a full, inert track when everything fits) and restores the scroll position.</summary>
    private static void InitScroll(GuiComposer composer, UixInventoryDialogGeometry g, float scroll)
    {
        if (composer.GetElement(ScrollbarKey) is not GuiElementScrollbar scrollbar)
        {
            return;
        }
        float visible = (float)(g.VisibleRows * UixSlotGridLayout.Pitch);
        if (!g.IsScrollable)
        {
            scrollbar.SetHeights(visible, visible);
            return;
        }
        UixSlotGridLayout layout = ScrollLayout(g);
        scrollbar.SetHeights((float)layout.VisibleHeight, (float)(layout.ContentHeight + UixSlotGridLayout.SlotPadding));
        float clamped = (float)layout.ClampScroll(scroll);
        if (clamped > 0f)
        {
            scrollbar.CurrentYPosition = clamped;
            scrollbar.TriggerChanged();
        }
    }
}
