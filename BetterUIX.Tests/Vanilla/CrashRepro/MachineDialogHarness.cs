using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect A harness: real vanilla dialog objects (VSSurvivalMod quern / firepit, VintagestoryLib tool mode) on the fake client,
/// the real VintagestoryLib <c>GuiComposerManager</c> (CreateCompo with an existing key disposes the old composer), and the
/// SHIPPED BetterUIX postfixes (<c>MachineDialogPatch.QuernPostfix</c> / <c>FirepitPrefix</c>+<c>FirepitPostfix</c>,
/// <c>SelectorDialogPatch.ToolModePostfix</c>) invoked where Harmony would run them.
/// <para>
/// Vanilla's own compose methods cannot run here verbatim: <c>AddShadedDialogBG</c> needs the dirt texture asset and
/// <c>AddDialogTitleBar</c> needs the loaded Lang tables. So each "vanilla rebuild" is the vanilla method's composer life cycle
/// copied step by step (ClearComposers where vanilla calls it, CreateCompo under the SAME key with vanilla's dialog bounds, the
/// vanilla elements minus background and title bar - the real slot grids, custom draws with vanilla's own draw methods, dynamic
/// texts, skill grids - then Compose and assign SingleComposer). The disposal sequence BetterUIX's composer goes through is
/// therefore exactly vanilla's.
/// </para>
/// </summary>
internal sealed class MachineDialogHarness : IDisposable
{
    private readonly ModSession session;

    public MachineDialogHarness(float guiScale = 1f)
    {
        CrashReproHost.EnsureNativeCairo();
        Game = new FakeGame(realComposerManager: true);
        session = new ModSession(Game, guiScale);
    }

    public FakeGame Game { get; }

    public ICoreClientAPI Api => Game.Api;

    public static Type ModType(string name) => CrashReproHost.ModType(name);

    // ---------------------------------------------------------------- dialogs

    /// <summary>
    /// A vanilla dialog object without running its constructor body: GuiDialogGeneric's constructor (GuiDialog: Composers, capi;
    /// DialogTitle) runs on it, then GuiDialogBlockEntity's Inventory / BlockEntityPosition are set like its constructor does for
    /// a non-duplicate. (GuiDialogBlockEntity's constructor itself reads capi.World.Player.InventoryManager, and IClientPlayer has
    /// internal members DispatchProxy cannot fake.)
    /// </summary>
    private GuiDialogBlockEntity BlockEntityDialog(string typeName, string title, InventoryBase inventory, BlockPos pos)
    {
        Type type = CrashReproHost.GameType("VSSurvivalMod", typeName);
        var dialog = (GuiDialogBlockEntity)RuntimeHelpers.GetUninitializedObject(type);
        ConstructorInfo genericCtor = typeof(GuiDialogGeneric).GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, new[] { typeof(string), typeof(ICoreClientAPI) })!;
        CrashReproHost.Invoke(genericCtor, dialog, new object?[] { title, Api });
        CrashReproHost.SetField(dialog, "<Inventory>k__BackingField", inventory);
        CrashReproHost.SetField(dialog, "<BlockEntityPosition>k__BackingField", pos);
        Assert.Same(inventory, dialog.Inventory);
        return dialog;
    }

    /// <summary>A vanilla GuiDialogBlockEntityQuern (VSSurvivalMod).</summary>
    public GuiDialogBlockEntity Quern()
    {
        var inv = new InventoryGeneric(2, "quern-1/2/3", Api);
        return BlockEntityDialog("Vintagestory.GameContent.GuiDialogBlockEntityQuern", "Quern", inv, new BlockPos(1, 2, 3, 0));
    }

    /// <summary>A vanilla GuiDialogBlockEntityFirepit (VSSurvivalMod) with its synced attributes.</summary>
    public GuiDialogBlockEntity Firepit(bool haveCookingContainer, int cookingSlots = 4)
    {
        var inv = new InventoryGeneric(3 + cookingSlots, "stove-1/2/3", Api);
        GuiDialogBlockEntity dialog = BlockEntityDialog("Vintagestory.GameContent.GuiDialogBlockEntityFirepit", "Firepit", inv, new BlockPos(1, 2, 3, 0));
        var tree = new SyncedTreeAttribute();
        tree.SetInt("haveCookingContainer", haveCookingContainer ? 1 : 0);
        tree.SetInt("quantityCookingSlots", cookingSlots);
        tree.SetString("outputText", "");
        tree.SetFloat("fuelBurnTime", 0f);
        tree.SetFloat("maxFuelBurnTime", 1f);
        tree.SetFloat("oreCookingTime", 0f);
        tree.SetFloat("maxOreCookingTime", 1f);
        typeof(GuiDialogGeneric).GetProperty("Attributes")!.SetValue(dialog, tree);
        return dialog;
    }

    public GuiDialog ToolMode(params string[] modeNames)
    {
        Type type = CrashReproHost.GameType("VintagestoryLib", "Vintagestory.Client.NoObf.GuiDialogToolMode");
        var dialog = (GuiDialog)Activator.CreateInstance(type, Api)!;
        var line = modeNames.Select((n, i) => new SkillItem { Code = new AssetLocation("mode" + i), Name = n }).ToList();
        CrashReproHost.SetField(dialog, "multilineItems", new List<List<SkillItem>> { line });
        return dialog;
    }

    // ---------------------------------------------------------------- vanilla rebuild sequences + shipped postfixes

    /// <summary>
    /// GuiDialogBlockEntityQuern.SetupDialog (constructor, every slot change via EnqueueMainThreadTask): ClearComposers(), then
    /// CreateCompo("blockentitymillstone" + pos) ... Compose(); then the shipped QuernPostfix.
    /// </summary>
    public void QuernSetupDialog(GuiDialogBlockEntity dialog)
    {
        ElementBounds quernBounds = ElementBounds.Fixed(0, 0, 200, 90);
        ElementBounds inputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 30, 1, 1);
        ElementBounds outputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 153, 30, 1, 1);
        ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        bgBounds.BothSizing = ElementSizing.FitToChildren;
        bgBounds.WithChildren(quernBounds);
        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.RightMiddle)
            .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0);
        dialogBounds.WithChild(bgBounds); // what AddShadedDialogBG(bgBounds) does to the bounds tree

        dialog.ClearComposers();
        dialog.SingleComposer = Api.Gui.CreateCompo("blockentitymillstone" + dialog.BlockEntityPosition, dialogBounds)
            .BeginChildElements(bgBounds)
                .AddDynamicCustomDraw(quernBounds, VanillaDraw(dialog), "symbolDrawer")
                .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 1, new[] { 0 }, inputSlotBounds, "inputSlot")
                .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 1, new[] { 1 }, outputSlotBounds, "outputslot")
            .EndChildElements()
            .Compose();

        CrashReproHost.Static(ModType("BetterUIX.Vanilla.MachineDialogPatch"), "QuernPostfix", dialog);
    }

    /// <summary>
    /// GuiDialogBlockEntityFirepit.SetupDialog: the shipped FirepitPrefix, then vanilla - the FAST path (same
    /// haveCookingContainer, existing composer: updates "outputText" / redraws "symbolDrawer" in place) or the FULL path
    /// (CreateCompo("blockentitystove" + pos) with no ClearComposers ... Compose()) - then the shipped FirepitPostfix.
    /// </summary>
    public void FirepitSetupDialog(GuiDialogBlockEntity dialog)
    {
        Type patch = ModType("BetterUIX.Vanilla.MachineDialogPatch");
        object?[] prefixArgs = { dialog, null };
        CrashReproHost.Invoke(patch.GetMethod("FirepitPrefix")!, null, prefixArgs);
        GuiComposer? state = (GuiComposer?)prefixArgs[1];

        ITreeAttribute attributes = ((GuiDialogGeneric)dialog).Attributes;
        string newOutputText = attributes.GetString("outputText", "");
        bool newHave = attributes.GetInt("haveCookingContainer") > 0;
        bool have = (bool)CrashReproHost.GetField(dialog, "haveCookingContainer")!;

        if (have == newHave && dialog.SingleComposer != null)
        {
            // Vanilla fast path, verbatim (GuiDialogBlockEntityFirepit.cs ~53-78).
            GuiElementDynamicText outputTextElem = dialog.SingleComposer.GetDynamicText("outputText");
            outputTextElem.Font.WithFontSize(14);
            outputTextElem.SetNewText(newOutputText, true);
            dialog.SingleComposer.GetCustomDraw("symbolDrawer").Redraw();
            outputTextElem.Bounds.fixedOffsetY = 0;
            if (outputTextElem.QuantityTextLines > 2)
            {
                outputTextElem.Bounds.fixedOffsetY = -outputTextElem.Font.GetFontExtents().Height / Vintagestory.API.Config.RuntimeEnv.GUIScale * 0.65;
                outputTextElem.Font.WithFontSize(12);
                outputTextElem.RecomposeText();
            }
            outputTextElem.Bounds.CalcWorldBounds();
        }
        else
        {
            CrashReproHost.SetField(dialog, "haveCookingContainer", newHave);
            int qCookingSlots = attributes.GetInt("quantityCookingSlots");
            ElementBounds stoveBounds = ElementBounds.Fixed(0, 0, 210, 250);
            ElementBounds cookingSlotsSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 30 + 45, 4, qCookingSlots / 4);
            cookingSlotsSlotBounds.fixedHeight += 10;
            CrashReproHost.SetField(dialog, "cookingSlotsSlotBounds", cookingSlotsSlotBounds); // read by vanilla OnBgDraw
            double top = cookingSlotsSlotBounds.fixedHeight + cookingSlotsSlotBounds.fixedY;
            ElementBounds inputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, top, 1, 1);
            ElementBounds fuelSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 110 + top, 1, 1);
            ElementBounds outputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 153, top, 1, 1);
            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            bgBounds.WithChildren(stoveBounds);
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog
                .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0)
                .WithAlignment(EnumDialogArea.RightMiddle);
            dialogBounds.WithChild(bgBounds);
            int[] cookingSlotIds = Enumerable.Range(3, qCookingSlots).ToArray();

            dialog.SingleComposer = Api.Gui.CreateCompo("blockentitystove" + dialog.BlockEntityPosition, dialogBounds)
                .BeginChildElements(bgBounds)
                    .AddDynamicCustomDraw(stoveBounds, VanillaDraw(dialog), "symbolDrawer")
                    .AddDynamicText("", CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 30, 210, 45), "outputText")
                    .AddIf(newHave)
                        .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 4, cookingSlotIds, cookingSlotsSlotBounds, "ingredientSlots")
                    .EndIf()
                    .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 1, new[] { 0 }, fuelSlotBounds, "fuelslot")
                    .AddDynamicText("", CairoFont.WhiteDetailText(), fuelSlotBounds.RightCopy(17, 16).WithFixedSize(60, 30), "fueltemp")
                    .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 1, new[] { 1 }, inputSlotBounds, "oreslot")
                    .AddDynamicText("", CairoFont.WhiteDetailText(), inputSlotBounds.RightCopy(23, 16).WithFixedSize(60, 30), "oretemp")
                    .AddItemSlotGrid(dialog.Inventory, VanillaSend(dialog), 1, new[] { 2 }, outputSlotBounds, "outputslot")
                .EndChildElements()
                .Compose();
        }

        CrashReproHost.Invoke(patch.GetMethod("FirepitPostfix")!, null, new object?[] { dialog, state });
    }

    /// <summary>GuiDialogToolMode.ComposeDialog (every OnGuiOpened): ClearComposers(), CreateCompo("toolmodeselect") ... Compose(),
    /// then the shipped ToolModePostfix.</summary>
    public void ToolModeComposeDialog(GuiDialog dialog)
    {
        CrashReproHost.SetField(dialog, "prevSlotOver", -1);
        var lines = (List<List<SkillItem>>)CrashReproHost.GetField(dialog, "multilineItems")!;
        double slot = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;
        int columns = lines.Max(l => l.Count);
        double width = columns * slot;
        foreach (SkillItem item in lines.SelectMany(l => l))
        {
            width = Math.Max(width, CairoFont.WhiteSmallishText().GetTextExtents(item.Name).Width / Vintagestory.API.Config.RuntimeEnv.GUIScale + 1.0);
        }
        ElementBounds gridBounds = ElementBounds.Fixed(0.0, 0.0, width, lines.Count * slot);
        ElementBounds nameBounds = ElementBounds.Fixed(0.0, lines.Count * (slot + 2.0) + 5.0, width, 25.0);
        ElementBounds bgBounds = ElementStdBounds.DialogBackground().WithFixedPadding(GuiStyle.ElementToDialogPadding / 2.0);
        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog;
        dialogBounds.WithChild(bgBounds);

        dialog.ClearComposers();
        GuiComposer composer = Api.Gui.CreateCompo("toolmodeselect", dialogBounds).BeginChildElements(bgBounds);
        for (int k = 0; k < lines.Count; k++)
        {
            List<SkillItem> list = lines[k];
            composer.AddSkillItemGrid(list, list.Count, 1, _ => { }, gridBounds, "skillitemgrid-" + k);
            gridBounds = gridBounds.BelowCopy(0.0, 5.0);
        }
        dialog.SingleComposer = composer.AddDynamicText("", CairoFont.WhiteSmallishText(), nameBounds, "name").EndChildElements().Compose();

        CrashReproHost.Static(ModType("BetterUIX.Vanilla.SelectorDialogPatch"), "ToolModePostfix", dialog);
    }

    // ---------------------------------------------------------------- frames + assertions

    /// <summary>One GUI frame of every composer of the dialog (GuiDialog.OnRenderGUI: Render + PostRender per composer).</summary>
    public void RenderFrame(GuiDialog dialog, float dt = 0.016f)
    {
        foreach (GuiComposer composer in dialog.Composers.Values.ToList())
        {
            composer.Render(dt);
            composer.PostRender(dt);
        }
    }

    /// <summary>The composer the shipped patch built for this dialog (its <c>DialogState.Composer</c>), or null after a fallback.</summary>
    public GuiComposer? BetterUixComposer(string patchType, GuiDialog dialog)
    {
        object kit = CrashReproHost.Static(ModType(patchType), "Kit")!;
        object?[] args = { dialog, null };
        bool live = (bool)CrashReproHost.Invoke(kit.GetType().GetMethod("TryGetLive")!, kit, args)!;
        return live ? (GuiComposer?)CrashReproHost.GetField(args[1]!, "Composer") : null;
    }

    /// <summary>The shipped patch really replaced the composer: no fallback, no logged failure, SingleComposer = BetterUIX's.</summary>
    public void AssertBetterUixComposer(string patchType, GuiDialog dialog, string step)
    {
        Assert.True(Game.Ledger.Errors.Count == 0, $"{step}: BetterUIX logged a failure (fallback to vanilla): " + string.Join(" || ", Game.Ledger.Errors));
        GuiComposer? ours = BetterUixComposer(patchType, dialog);
        Assert.True(ours is not null, $"{step}: the dialog has no live BetterUIX state (fell back to vanilla)");
        Assert.Same(ours, dialog.SingleComposer);
        Assert.NotNull(ours!.GetElement("betteruix-surface"));
    }

    public void AssertNoTextureFindings(string step)
        => Assert.True(Game.Ledger.Findings.Count == 0, $"{step}: " + string.Join(" || ", Game.Ledger.Findings));

    private static DrawDelegateWithBounds VanillaDraw(GuiDialog dialog)
        => (DrawDelegateWithBounds)Delegate.CreateDelegate(typeof(DrawDelegateWithBounds), dialog,
            dialog.GetType().GetMethod("OnBgDraw", BindingFlags.Instance | BindingFlags.NonPublic)!);

    private static Action<object> VanillaSend(GuiDialog dialog)
        => (Action<object>)Delegate.CreateDelegate(typeof(Action<object>), dialog,
            dialog.GetType().GetMethod("SendInvPacket", BindingFlags.Instance | BindingFlags.NonPublic)!);

    public void Dispose() => session.Dispose();
}
