using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// The BetterUIX container dialog (chests, crates, labelled chests). It IS a <see cref="GuiDialogBlockEntityInventory"/>
/// so mods that look for that type, use <c>SingleComposer.Bounds</c> or the <c>"slotgrid"</c> / <c>"scrollbar"</c>
/// element keys keep working; the base class also keeps doing the screen-slot bookkeeping ("smallblockgui"), the
/// floaty / immersive placement, the open / close packets and sounds.
/// <para>
/// The base constructor composes the vanilla dialog; this one then rebuilds the composer under the same key (which
/// disposes the vanilla one) with vanilla's alignment / offsets and the compact BetterUIX frame: a themed surface card, a
/// <see cref="UixThemedDialogTitleBar"/> (vanilla title-bar behaviour: close, Fixed / Movable via the inline switch, drag
/// when movable, position saved per composer key like vanilla), an inset well and a <see cref="UixItemSlotGrid"/>, plus a
/// <see cref="UixScrollbar"/> when not all rows are visible. The window is resizable (<see cref="SlotGridResizer"/>, edges and
/// corner grip, snapping to whole slots; the size is remembered per composer key). Recomposes while open when the
/// BetterUIX theme changes or the size changes.
/// </para>
/// </summary>
public sealed class UixBlockEntityInventoryDialog : GuiDialogBlockEntityInventory
{
    public const string SlotGridKey = "slotgrid";
    public const string ScrollbarKey = "scrollbar";
    private const string SurfaceKey = "betteruix-surface";
    private const string TitleBarKey = "betteruix-titlebar";

    private static readonly FieldInfo? InteractiveElementsField = AccessTools.Field(typeof(GuiComposer), "interactiveElements");
    private static readonly FieldInfo? ParentBoundsBeforeField = AccessTools.Field(typeof(GuiElementDialogTitleBar), "parentBoundsBefore");

    private readonly string dialogTitle;
    private readonly int columns;
    private SlotGridResizer? resizer;
    private UixSlotGridDialogGeometry geometry;
    private bool themeSubscribed;

    /// <summary>
    /// Vanilla's dialog bounds before its title bar applied a saved (movable) position: every compose starts from a copy,
    /// so the new title bar restores the saved position itself and "Fixed" returns to vanilla's auto position.
    /// </summary>
    private ElementBounds? vanillaBounds;

    public UixBlockEntityInventoryDialog(string dialogTitle, InventoryBase inventory, BlockPos blockEntityPos, int cols, ICoreClientAPI capi)
        : base(dialogTitle, inventory, blockEntityPos, cols, capi)
    {
        this.dialogTitle = dialogTitle ?? "";
        columns = cols;
        if (IsDuplicate || SingleComposer is null)
        {
            return;
        }
        Compose(0f);
    }

    /// <summary>
    /// Rebuilds the composer under the same key (the key of vanilla's saved dialog position). Alignment and offsets come
    /// from vanilla's composer before any saved position was applied (<see cref="vanillaBounds"/>), so a fixed dialog sits
    /// where vanilla would put it and a movable one is restored by the title bar like vanilla; the size comes from the
    /// current grid size (<see cref="SlotGridResizer"/>, default: vanilla's columns, up to 7 visible rows).
    /// </summary>
    private void Compose(float scroll)
    {
        GuiComposer previous = SingleComposer;
        string composerKey = string.IsNullOrEmpty(previous.DialogName)
            ? "blockentityinventory" + BlockEntityPosition?.ToString() + packetIdOffset
            : previous.DialogName;
        vanillaBounds ??= PristineBounds(previous);
        resizer ??= new SlotGridResizer(capi, composerKey, Inventory.Count,
            UixSlotGridDialogLayout.DefaultSize(Inventory.Count, columns), _ =>
            {
                if (IsOpened())
                {
                    Recompose(keepCorner: true);
                }
            });
        geometry = resizer.Geometry;
        UixSlotGridDialogGeometry g = geometry;

        GuiComposer composer = UixMachineDialogs.CreateShellComposer(capi, composerKey, vanillaBounds, g.Width, g.Height);
        composer.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 4f, key: SurfaceKey);
        // The grip goes before the title bar and the grid: presses on the edges / corner reach it first.
        SlotGridWindow.AddGrip(composer, capi, resizer, g);
        // Vanilla's title bar behaviour (close icon, Fixed / Movable, drag, saved position) drawn themed, compact height.
        var titleBar = new UixThemedDialogTitleBar(capi, dialogTitle, composer, CloseIconPressed, null, UixMachineDialogs.TitleBarBounds(),
            LogTitleBarFailure);
        composer.AddInteractiveElement(titleBar, TitleBarKey);
        SlotGridWindow.AddGrid(composer, Inventory, DoSendPacketWithOffset, g, SlotGridKey, ScrollbarKey, OnScrollbarValue);

        SingleComposer = composer.Compose();
        resizer.AfterCompose(SingleComposer, titleBar);
        SlotGridWindow.InitScroll(SingleComposer, g, ScrollbarKey, scroll);
        SingleComposer.UnfocusOwnElements();
    }

    /// <summary>Recomposes the open dialog (theme or size change), keeping the scroll position (clamped to the new range).</summary>
    private void Recompose(bool keepCorner)
    {
        if (SingleComposer is null)
        {
            return;
        }
        try
        {
            float scroll = SlotGridWindow.ScrollOf(SingleComposer, ScrollbarKey);
            if (keepCorner)
            {
                resizer?.CaptureCorner(SingleComposer);
            }
            Compose(scroll);
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX] Recomposing the container dialog failed; closing it: {0}", ex);
            TryClose();
        }
    }

    /// <summary>Scrolls the grid inside its clip (see <see cref="SlotGridWindow.ApplyScroll"/>).</summary>
    private void OnScrollbarValue(float value) => SlotGridWindow.ApplyScroll(SingleComposer, SlotGridKey, geometry, value);

    /// <summary>
    /// The bounds of vanilla's composer as they were before its title bar applied a saved position: vanilla's bar keeps
    /// that copy in its private <c>parentBoundsBefore</c> (set only when it moved the dialog). Falls back to the
    /// composer's current bounds.
    /// </summary>
    internal static ElementBounds PristineBounds(GuiComposer vanilla)
    {
        try
        {
            if (InteractiveElementsField?.GetValue(vanilla) is IDictionary<string, GuiElement> elements)
            {
                foreach (GuiElement element in elements.Values)
                {
                    if (element is GuiElementDialogTitleBar bar && ParentBoundsBeforeField?.GetValue(bar) is ElementBounds before)
                    {
                        return before.FlatCopy();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Could not read the container dialog's vanilla bounds: {0}", ex.Message);
        }
        return vanilla.Bounds.FlatCopy();
    }

    private void LogTitleBarFailure(Exception ex)
        => capi.Logger.Error("[BetterUIX] The container dialog's themed title bar failed; it draws like vanilla: {0}", ex);

    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        SubscribeTheme(true);
    }

    public override void OnGuiClosed()
    {
        SubscribeTheme(false);
        base.OnGuiClosed();
    }

    private void SubscribeTheme(bool subscribe)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || subscribe == themeSubscribed)
        {
            return;
        }
        if (subscribe)
        {
            runtime.ThemeChanged += OnThemeChanged;
        }
        else
        {
            runtime.ThemeChanged -= OnThemeChanged;
        }
        themeSubscribed = subscribe;
    }

    /// <summary>Rebuilds the open dialog for the new theme (fonts and metrics are baked at compose time), keeping the scroll.</summary>
    private void OnThemeChanged(UixTheme theme)
    {
        if (IsOpened())
        {
            Recompose(keepCorner: false);
        }
    }

    public override void Dispose()
    {
        SubscribeTheme(false);
        base.Dispose();
    }
}
