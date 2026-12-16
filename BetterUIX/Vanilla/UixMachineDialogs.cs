using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX versions of the vanilla machine / creature dialogs (<see cref="GuiDialogCreatureContents"/>,
/// <see cref="GuiDialogBlockEntityQuern"/>, <see cref="GuiDialogBarrel"/>, <see cref="GuiDialogBlockEntityFirepit"/>) into
/// the dialog's <c>SingleComposer</c>, under the composer key vanilla used (so saved positions and mods keyed on it keep
/// working). Every vanilla element key the dialogs (or mods) look up is kept, with an element of a compatible type:
/// slot grids (<see cref="UixItemSlotGrid"/> is a <see cref="GuiElementItemSlotGrid"/>), custom draws
/// (<see cref="UixMachineSymbols"/> / <see cref="UixLiquidMeter"/> are <see cref="GuiElementCustomDraw"/>s) and dynamic texts
/// (<see cref="GuiElementDynamicText"/> with themed fonts). Slot packets and the Seal button go through the dialogs' own
/// private methods. Geometry: <see cref="UixMachineDialogLayout"/>. Called by <see cref="MachineDialogPatch"/>; any
/// exception propagates to it (it falls back to vanilla).
/// </summary>
internal static class UixMachineDialogs
{
    public const string SurfaceKey = "betteruix-surface";
    public const string TitleBarKey = "betteruix-titlebar";
    public const string InsetKey = "betteruix-inset";
    public const string ScrollbarKey = "scrollbar";
    public const string ContentPanelKey = "betteruix-contentpanel";
    public const string SealButtonKey = "betteruix-seal";

    // Vanilla element keys (looked up by the vanilla dialogs, block entities and possibly other mods).
    public const string CreatureSlotsKey = "slots";
    public const string SymbolDrawerKey = "symbolDrawer";
    public const string InputSlotKey = "inputSlot";
    public const string OutputSlotKey = "outputslot";
    public const string LiquidBarKey = "liquidBar";
    public const string ContentTextKey = "contentText";
    public const string OutputTextKey = "outputText";
    public const string IngredientSlotsKey = "ingredientSlots";
    public const string FuelSlotKey = "fuelslot";
    public const string FuelTempKey = "fueltemp";
    public const string OreSlotKey = "oreslot";
    public const string OreTempKey = "oretemp";

    private static readonly FieldInfo? CreatureInvField = AccessTools.Field(typeof(GuiDialogCreatureContents), "inv");
    private static readonly FieldInfo? CreatureTitleField = AccessTools.Field(typeof(GuiDialogCreatureContents), "title");
    private static readonly MethodInfo? CreatureSendMethod =
        AccessTools.Method(typeof(GuiDialogCreatureContents), "DoSendPacket", new[] { typeof(object) });

    private static readonly FieldInfo? QuernGrindTimeField = AccessTools.Field(typeof(GuiDialogBlockEntityQuern), "inputGrindTime");
    private static readonly FieldInfo? QuernMaxGrindTimeField = AccessTools.Field(typeof(GuiDialogBlockEntityQuern), "maxGrindTime");
    private static readonly MethodInfo? QuernSendMethod =
        AccessTools.Method(typeof(GuiDialogBlockEntityQuern), "SendInvPacket", new[] { typeof(object) });

    private static readonly MethodInfo? BarrelSendMethod = AccessTools.Method(typeof(GuiDialogBarrel), "SendInvPacket", new[] { typeof(object) });
    private static readonly MethodInfo? BarrelSealMethod = AccessTools.Method(typeof(GuiDialogBarrel), "onSealClick", Type.EmptyTypes);
    private static readonly MethodInfo? BarrelContentsMethod = AccessTools.Method(typeof(GuiDialogBarrel), "getContentsText", Type.EmptyTypes);
    private static readonly MethodInfo? BarrelMeterMethod = AccessTools.Method(typeof(GuiDialogBarrel), "fullnessMeterDraw",
        new[] { typeof(Context), typeof(ImageSurface), typeof(ElementBounds) });

    private static readonly MethodInfo? FirepitSendMethod =
        AccessTools.Method(typeof(GuiDialogBlockEntityFirepit), "SendInvPacket", new[] { typeof(object) });

    /// <summary>
    /// The first private vanilla member a dialog kind needs that was not found (renamed in another game version), or
    /// null when all exist. The patch is not applied when one is missing.
    /// </summary>
    public static string? MissingMember(MachineDialogKind kind) => kind switch
    {
        MachineDialogKind.Creature => CreatureInvField is null ? "GuiDialogCreatureContents.inv"
            : CreatureTitleField is null ? "GuiDialogCreatureContents.title"
            : CreatureSendMethod is null ? "GuiDialogCreatureContents.DoSendPacket" : null,
        MachineDialogKind.Quern => QuernGrindTimeField is null ? "GuiDialogBlockEntityQuern.inputGrindTime"
            : QuernMaxGrindTimeField is null ? "GuiDialogBlockEntityQuern.maxGrindTime"
            : QuernSendMethod is null ? "GuiDialogBlockEntityQuern.SendInvPacket" : null,
        MachineDialogKind.Barrel => BarrelSendMethod is null ? "GuiDialogBarrel.SendInvPacket"
            : BarrelSealMethod is null ? "GuiDialogBarrel.onSealClick"
            : BarrelContentsMethod is null ? "GuiDialogBarrel.getContentsText"
            : BarrelMeterMethod is null ? "GuiDialogBarrel.fullnessMeterDraw" : null,
        MachineDialogKind.Firepit => FirepitSendMethod is null ? "GuiDialogBlockEntityFirepit.SendInvPacket" : null,
        _ => "unknown dialog kind",
    };

    /// <summary>The creature dialog's inventory (vanilla private <c>inv</c>).</summary>
    public static IInventory CreatureInventory(GuiDialogCreatureContents dialog)
        => (IInventory)(CreatureInvField!.GetValue(dialog) ?? throw new InvalidOperationException("The creature inventory is null."));

    /// <summary>
    /// Pack animal / saddlebag / carcass inventory: the <c>"slots"</c> grid in an inset well, resizable like the container
    /// dialog (<paramref name="resizer"/>: opens at 4 columns with all rows visible, like vanilla; a <c>"scrollbar"</c>
    /// appears when fewer rows are visible). <paramref name="scroll"/> is restored (clamped).
    /// </summary>
    public static void ComposeCreature(GuiDialogCreatureContents dialog, ICoreClientAPI capi, string code, ElementBounds vanillaBounds,
        SlotGridResizer resizer, float scroll, Action<Exception> log)
    {
        IInventory inv = CreatureInventory(dialog);
        string? title = CreatureTitleField!.GetValue(dialog) as string;
        Action<object> send = Bind<Action<object>>(dialog, CreatureSendMethod!);
        UixSlotGridDialogGeometry g = resizer.Geometry;

        string key = dialog.SingleComposer?.DialogName ?? throw new InvalidOperationException("The dialog has no composer to replace.");
        GuiComposer composer = CreateShellComposer(capi, key, vanillaBounds, g.Width, g.Height);
        composer.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 4f, key: SurfaceKey);
        SlotGridWindow.AddGrip(composer, capi, resizer, g);
        var titleBar = new UixThemedDialogTitleBar(capi, Lang.Get(title ?? code), composer, () => dialog.TryClose(), null, TitleBarBounds(), log);
        composer.AddInteractiveElement(titleBar, TitleBarKey);
        SlotGridWindow.AddGrid(composer, inv, send, g, CreatureSlotsKey, ScrollbarKey,
            value => SlotGridWindow.ApplyScroll(dialog.SingleComposer, CreatureSlotsKey, g, value));
        Finish(dialog, capi, composer, inv);
        resizer.AfterCompose(dialog.SingleComposer, titleBar);
        SlotGridWindow.InitScroll(dialog.SingleComposer, g, ScrollbarKey, scroll);
    }

    /// <summary>Quern: input slot, grinding progress arrow (<c>"symbolDrawer"</c>), output slot.</summary>
    public static void ComposeQuern(GuiDialogBlockEntityQuern dialog, ICoreClientAPI capi, ElementBounds vanillaBounds, Action<Exception> log)
    {
        InventoryBase inv = dialog.Inventory;
        Action<object> send = Bind<Action<object>>(dialog, QuernSendMethod!);
        UixQuernLayout layout = UixMachineDialogLayout.Quern();
        float GrindFraction() => UixMachineGauges.Fraction(
            (float)(QuernGrindTimeField!.GetValue(dialog) ?? 0f), (float)(QuernMaxGrindTimeField!.GetValue(dialog) ?? 0f));

        GuiComposer composer = BeginShell(dialog, capi, vanillaBounds, layout.Width, layout.Height, dialog.DialogTitle, log);
        composer.AddInteractiveElement(UixMachineSymbols.Create(capi, Bounds(layout.Progress), new[]
        {
            new UixMachineGauge(UixMachineGaugeKind.ProgressArrow, AtOrigin(layout.Progress), GrindFraction),
        }, log), SymbolDrawerKey);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 0 }, Bounds(layout.InputSlot), InputSlotKey);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 1 }, Bounds(layout.OutputSlot), OutputSlotKey);
        Finish(dialog, capi, composer, inv);
    }

    /// <summary>
    /// Barrel: input slot, Seal button (vanilla <c>onSealClick</c>), liquid meter (<c>"liquidBar"</c>, vanilla's own meter
    /// drawing in a themed well) and the contents text (<c>"contentText"</c>, vanilla <c>getContentsText</c>) in a panel.
    /// </summary>
    public static void ComposeBarrel(GuiDialogBarrel dialog, ICoreClientAPI capi, ElementBounds vanillaBounds, Action<Exception> log)
    {
        InventoryBase inv = dialog.Inventory;
        Action<object> send = Bind<Action<object>>(dialog, BarrelSendMethod!);
        ActionConsumable seal = Bind<ActionConsumable>(dialog, BarrelSealMethod!);
        Func<string> contents = Bind<Func<string>>(dialog, BarrelContentsMethod!);
        DrawDelegateWithBounds meterDraw = Bind<DrawDelegateWithBounds>(dialog, BarrelMeterMethod!);
        UixTheme theme = Theme();
        // Seal's design width is a minimum: grown to the label at the drawn font (UI font weight included, UixRowFit).
        UixBarrelLayout layout = UixMachineDialogLayout.Barrel((float)UixButton.MeasureWidth(Lang.Get("barrel-seal"), null, UixButtonSize.Sm, theme));

        GuiComposer composer = BeginShell(dialog, capi, vanillaBounds, layout.Width, layout.Height, dialog.DialogTitle, log);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 0 }, Bounds(layout.InputSlot), InputSlotKey);
        composer.AddUixButton(Lang.Get("barrel-seal"), seal, Bounds(layout.SealButton), UixButtonVariant.Secondary, UixButtonSize.Sm,
            key: SealButtonKey);
        composer.AddInteractiveElement(UixLiquidMeter.Create(capi, Bounds(layout.Meter), () => BarrelLevel(dialog, capi), meterDraw, log),
            LiquidBarKey);
        composer.AddUixPanel(Bounds(layout.ContentPanel), key: ContentPanelKey);
        composer.AddDynamicText(contents(), BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text), Bounds(layout.ContentText),
            ContentTextKey);
        Finish(dialog, capi, composer, inv);
    }

    /// <summary>
    /// Firepit: output text, optional cooking slots, ore / output / fuel slots, temperatures and the flame + cooking
    /// arrow symbols (<c>"symbolDrawer"</c>). Values come from the dialog's synced <c>Attributes</c> tree exactly as in
    /// vanilla; the temperature texts are carried over from the previous composer (vanilla fills them on the next
    /// attribute update).
    /// </summary>
    public static void ComposeFirepit(GuiDialogBlockEntityFirepit dialog, ICoreClientAPI capi, ElementBounds vanillaBounds,
        Action<Exception> log)
    {
        InventoryBase inv = dialog.Inventory;
        ITreeAttribute attributes = dialog.Attributes ?? throw new InvalidOperationException("The firepit dialog has no attributes.");
        Action<object> send = Bind<Action<object>>(dialog, FirepitSendMethod!);
        UixTheme theme = Theme();
        bool haveCookingContainer = attributes.GetInt("haveCookingContainer") > 0;
        int cookingSlots = attributes.GetInt("quantityCookingSlots");
        UixFirepitLayout layout = UixMachineDialogLayout.Firepit(cookingSlots, haveCookingContainer);
        string fuelTemp = TextOf(dialog.SingleComposer, FuelTempKey);
        string oreTemp = TextOf(dialog.SingleComposer, OreTempKey);

        float FuelFraction() => UixMachineGauges.Fraction(attributes.GetFloat("fuelBurnTime"), attributes.GetFloat("maxFuelBurnTime", 1f));
        float CookFraction() => UixMachineGauges.Fraction(attributes.GetFloat("oreCookingTime"), attributes.GetFloat("maxOreCookingTime", 1f));

        CairoFont tempFont = BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted);
        GuiComposer composer = BeginShell(dialog, capi, vanillaBounds, layout.Width, layout.Height, dialog.DialogTitle, log);
        composer.AddInteractiveElement(UixMachineSymbols.Create(capi, Bounds(layout.Symbols), new[]
        {
            new UixMachineGauge(UixMachineGaugeKind.Flame, Relative(layout.Flame, layout.Symbols), FuelFraction),
            new UixMachineGauge(UixMachineGaugeKind.ProgressArrow, Relative(layout.Progress, layout.Symbols), CookFraction),
        }, log), SymbolDrawerKey);
        composer.AddDynamicText("", BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text), Bounds(layout.OutputText), OutputTextKey);
        if (layout.HasCookingSlots)
        {
            int[] slots = new int[cookingSlots];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = 3 + i;
            }
            composer.AddUixItemSlotGrid(inv, send, layout.CookingColumns, slots, Bounds(layout.CookingSlots), IngredientSlotsKey);
        }
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 0 }, Bounds(layout.FuelSlot), FuelSlotKey);
        composer.AddDynamicText(fuelTemp, tempFont, Bounds(layout.FuelTemperature), FuelTempKey);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 1 }, Bounds(layout.OreSlot), OreSlotKey);
        composer.AddDynamicText(oreTemp, tempFont.Clone().WithOrientation(EnumTextOrientation.Center), Bounds(layout.OreTemperature), OreTempKey);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { 2 }, Bounds(layout.OutputSlot), OutputSlotKey);
        Finish(dialog, capi, composer, inv);
        StyleFirepitOutputText(dialog, theme);
    }

    /// <summary>
    /// Sets the firepit output text (<c>Attributes["outputText"]</c>) with the theme's font sizes, applying vanilla's
    /// "more than two lines: move up and shrink" rule (<see cref="UixMachineGauges"/>). Also run after vanilla's fast
    /// path (which forces vanilla's 14 / 12 px sizes onto the element).
    /// </summary>
    public static void StyleFirepitOutputText(GuiDialogBlockEntityFirepit dialog, UixTheme? theme = null)
    {
        theme ??= Theme();
        if (dialog.SingleComposer?.GetElement(OutputTextKey) is not GuiElementDynamicText text)
        {
            return;
        }
        string value = dialog.Attributes?.GetString("outputText", "") ?? "";
        text.Font.WithFontSize(theme.Typography.Sizes.Sm);
        text.Bounds.fixedOffsetY = 0.0;
        text.SetNewText(value, autoHeight: true, forceRedraw: true);
        int lines = text.QuantityTextLines;
        if (UixMachineGauges.FirepitOutputTextShrinks(lines))
        {
            // Vanilla's shrink for long output, kept at xs 13 (above the 12 hard floor; STYLE-GUIDE §6 exception), with the lift
            // computed from that final font height.
            text.Font.WithFontSize(theme.Typography.Sizes.Xs);
            text.Bounds.fixedOffsetY = UixMachineGauges.FirepitOutputTextOffsetY(lines, text.Font.GetFontExtents().Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));
            text.RecomposeText();
        }
        text.Bounds.CalcWorldBounds();
    }

    /// <summary>
    /// The barrel's liquid level 0..1, vanilla's <c>fullnessMeterDraw</c> formula: slot 1 stack / items per litre /
    /// capacity (the barrel's litres, at least the liquid's max stack size). 0 when empty.
    /// </summary>
    private static float BarrelLevel(GuiDialogBarrel dialog, ICoreClientAPI capi)
    {
        ItemSlot slot = dialog.Inventory[1];
        if (slot.Empty)
        {
            return 0f;
        }
        var barrel = capi.World.BlockAccessor.GetBlockEntity(dialog.BlockEntityPosition) as BlockEntityBarrel;
        WaterTightContainableProps? props = BlockLiquidContainerBase.GetContainableProps(slot.Itemstack);
        int capacity = UixMachineGauges.LiquidCapacity(barrel?.CapacityLitres ?? 50, props?.MaxStackSize);
        return UixMachineGauges.LiquidFraction(slot.StackSize, props?.ItemsPerLitre ?? 1f, capacity);
    }

    /// <summary>
    /// Creates the composer (same key as the dialog's current composer, which it disposes) with vanilla's alignment and
    /// offsets but the BetterUIX size, a themed surface card and (unless <paramref name="withTitleBar"/> is false) the
    /// compact themed title bar (close = <c>TryClose</c>, inline Fixed / Movable switch, saved position like vanilla). Also
    /// used by <see cref="UixSelectorDialogs"/>.
    /// </summary>
    internal static GuiComposer BeginShell(GuiDialog dialog, ICoreClientAPI capi, ElementBounds vanillaBounds, float width, float height,
        string title, Action<Exception> log, bool withTitleBar = true)
    {
        string key = dialog.SingleComposer?.DialogName ?? throw new InvalidOperationException("The dialog has no composer to replace.");
        return BeginShell(capi, key, vanillaBounds, width, height, withTitleBar ? title ?? "" : null, () => dialog.TryClose(), log);
    }

    /// <summary>
    /// The shell by composer name, for dialogs that keep several named composers instead of a <c>SingleComposer</c>
    /// (inventory, character window, death screen): creates the composer under <paramref name="composerKey"/> (disposing a
    /// previous one with that key, so saved positions keyed on it keep working) at <paramref name="placement"/>'s alignment
    /// and offsets with the BetterUIX size, adds the themed surface card and, when <paramref name="title"/> is not null, the
    /// compact themed title bar (close = <paramref name="onClose"/>, inline Fixed / Movable switch). The caller installs the
    /// composed composer in the dialog's <c>Composers</c>.
    /// </summary>
    internal static GuiComposer BeginShell(ICoreClientAPI capi, string composerKey, ElementBounds placement, float width, float height,
        string? title, Action onClose, Action<Exception> log)
    {
        GuiComposer composer = CreateShellComposer(capi, composerKey, placement, width, height);
        composer.AddUixCard(ElementBounds.Fixed(0, 0, width, height), elevation: 4f, key: SurfaceKey);
        if (title is not null)
        {
            composer.AddInteractiveElement(new UixThemedDialogTitleBar(capi, title, composer, onClose, null, TitleBarBounds(), log), TitleBarKey);
        }
        return composer;
    }

    /// <summary>Placement bounds (size set later by <see cref="CreateShellComposer"/>): an alignment plus a fixed offset.</summary>
    internal static ElementBounds Placement(EnumDialogArea area, double offsetX, double offsetY)
        => ElementBounds.Fixed(0, 0, 0, 0).WithAlignment(area).WithFixedAlignmentOffset(offsetX, offsetY);

    /// <summary>
    /// Creates a composer under <paramref name="key"/> (disposing a previous one with that key) with vanilla's alignment and
    /// offsets (<paramref name="vanillaBounds"/>) and a fixed <paramref name="width"/> x <paramref name="height"/>.
    /// </summary>
    internal static GuiComposer CreateShellComposer(ICoreClientAPI capi, string key, ElementBounds vanillaBounds, float width, float height)
    {
        ElementBounds dialogBounds = vanillaBounds.FlatCopy();
        dialogBounds.ParentBounds = null;
        dialogBounds.BothSizing = ElementSizing.Fixed;
        dialogBounds.fixedWidth = width;
        dialogBounds.fixedHeight = height;
        return capi.Gui.CreateCompo(key, dialogBounds);
    }

    /// <summary>Vanilla's title bar bounds (full width) at the compact <see cref="UixDialogShellLayout.TitleBarHeight"/>.</summary>
    internal static ElementBounds TitleBarBounds()
    {
        ElementBounds bounds = ElementStdBounds.TitleBar();
        bounds.fixedHeight = UixDialogShellLayout.TitleBarHeight;
        return bounds;
    }

    /// <summary>Composes, installs as <c>SingleComposer</c> and re-hovers a hovered slot of this inventory (tooltip continuity).</summary>
    internal static void Finish(GuiDialog dialog, ICoreClientAPI capi, GuiComposer composer, IInventory inventory)
    {
        dialog.SingleComposer = composer.Compose();
        ItemSlot? hovered = capi.World?.Player?.InventoryManager?.CurrentHoveredSlot;
        if (hovered is not null && ReferenceEquals(hovered.Inventory, inventory))
        {
            dialog.SingleComposer.OnMouseMove(new MouseEvent(capi.Input.MouseX, capi.Input.MouseY));
        }
    }

    internal static string TextOf(GuiComposer? composer, string key)
        => (composer?.GetElement(key) as GuiElementTextBase)?.Text ?? "";

    internal static T Bind<T>(object target, MethodInfo method) where T : Delegate
        => (T)Delegate.CreateDelegate(typeof(T), target, method);

    internal static UixTheme Theme()
        => UixRuntime.Current?.Theme ?? throw new InvalidOperationException("No BetterUIX runtime.");

    internal static CairoFont BodyFont(UixTheme theme, float size, UixColor color)
        => UixFonts.Create(theme.Typography, size, theme.Typography.BodyWeight, color);

    internal static ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(rect); // whole units (R9)

    private static UixRect AtOrigin(UixRect rect) => rect with { X = 0f, Y = 0f };

    private static UixRect Relative(UixRect rect, UixRect origin) => rect.Offset(-origin.X, -origin.Y);
}
