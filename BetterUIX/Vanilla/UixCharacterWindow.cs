using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX character window in place of vanilla's <c>GuiDialogCharacter.ComposeGuis</c> (called by
/// <see cref="CoreWindowPatch"/>): composer <c>"playercharacter"</c> (same key: saved position, and the environment / stats
/// panels of <c>CharacterExtraDialogs</c> place themselves from its bounds), the compact themed frame, a
/// <see cref="UixTabs"/> list built from the dialog's <c>Tabs</c> (a click runs vanilla's <c>OnTabClicked(DataInt)</c>, so
/// <c>TabClicked</c> listeners and <c>curTab</c> behave as in vanilla) and the current tab's content:
/// <list type="bullet">
/// <item>the dialog's own <c>ComposeCharacterTab</c> handler → the themed character tab (gear / armour slot grids under the
/// vanilla keys, <see cref="UixItemSlotGrid"/>s; the entity preview well becomes vanilla's protected <c>insetSlotBounds</c>,
/// so vanilla keeps drawing and rotating the player model there);</item>
/// <item>any other handler (mod tabs, e.g. the traits tab) → called with our composer inside a child area laid out like
/// vanilla's padded area (content at y 25), its legacy elements restyled by tiers A / B.</item>
/// </list>
/// Then vanilla's <c>ComposeExtraGuis</c> event is raised and <c>mainTabInnerSize</c> stored (<see cref="AfterCompose"/>); the
/// stats panel becomes the collapsible drawer of <see cref="UixCharacterStatsDrawer"/> (collapsed: its open tab is added here) and,
/// with <see cref="UixVanillaUiConfig.MergeEnvironmentPanel"/>, the environment panel becomes a strip under the content
/// (<see cref="UixCharacterEnvironment"/>; the window grows by it). Geometry: <see cref="UixCharacterDialogLayout"/> and
/// <see cref="UixCharacterEnvironmentLayout"/>.
/// </summary>
internal static class UixCharacterWindow
{
    public const string ComposerKey = "playercharacter";
    public const string TabsKey = "betteruix-tabs";
    public const string PreviewKey = "betteruix-preview";
    public const string LeftSlotsKey = "leftSlots";
    public const string RightSlotsKey = "rightSlots";
    public const string ArmorHeadKey = "armorSlotsHead";
    public const string ArmorBodyKey = "armorSlotsBody";
    public const string ArmorLegsKey = "armorSlotsLegs";

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "ComposeGuis", Type.EmptyTypes);

    public static readonly MethodInfo? CharacterTabMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "ComposeCharacterTab", new[] { typeof(GuiComposer) });

    private static readonly MethodInfo? RegisterArmorIconsMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialogCharacter), "RegisterArmorIcons", Type.EmptyTypes);
    private static readonly MethodInfo? SendMethod = AccessTools.Method(typeof(GuiDialogCharacter), "SendInvPacket", new[] { typeof(object) });
    private static readonly MethodInfo? TabClickedMethod = AccessTools.Method(typeof(GuiDialogCharacter), "OnTabClicked", new[] { typeof(int) });
    private static readonly FieldInfo? InventoryField = AccessTools.Field(typeof(GuiDialogCharacter), "characterInv");
    private static readonly FieldInfo? InsetField = AccessTools.Field(typeof(GuiDialogCharacter), "insetSlotBounds");
    private static readonly FieldInfo? CurTabField = AccessTools.Field(typeof(GuiDialogCharacter), "curTab");
    private static readonly FieldInfo? ShowArmorField = AccessTools.Field(typeof(GuiDialogCharacter), "showArmorSlots");
    private static readonly FieldInfo? MainTabSizeField = AccessTools.Field(typeof(GuiDialogCharacter), "mainTabInnerSize");
    // Field-like event: the compiler-generated backing field has the event's name.
    private static readonly FieldInfo? ExtraGuisField = AccessTools.Field(typeof(GuiDialogCharacter), "ComposeExtraGuis");

    /// <summary>The first vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
        => CharacterTabMethod is null ? "GuiDialogCharacter.ComposeCharacterTab"
            : RegisterArmorIconsMethod is null ? "GuiDialogCharacter.RegisterArmorIcons"
            : SendMethod is null ? "GuiDialogCharacter.SendInvPacket"
            : TabClickedMethod is null ? "GuiDialogCharacter.OnTabClicked"
            : InventoryField is null ? "GuiDialogCharacter.characterInv"
            : InsetField is null ? "GuiDialogCharacter.insetSlotBounds"
            : CurTabField is null ? "GuiDialogCharacter.curTab"
            : ShowArmorField is null ? "GuiDialogCharacter.showArmorSlots"
            : MainTabSizeField is null ? "GuiDialogCharacter.mainTabInnerSize"
            : ExtraGuisField is null || !typeof(Delegate).IsAssignableFrom(ExtraGuisField.FieldType) ? "GuiDialogCharacter.ComposeExtraGuis (backing field)"
            : null;

    /// <summary>Builds and installs the window composer (vanilla's ComposeGuis up to and including <c>Compose()</c>).</summary>
    public static void Compose(GuiDialogCharacter dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        IInventory inventory = capi.World.Player.InventoryManager.GetOwnInventory("character");
        InventoryField!.SetValue(dialog, inventory);
        List<GuiTab> tabs = dialog.Tabs ?? throw new InvalidOperationException("The character dialog has no tabs.");
        List<Action<GuiComposer>> handlers = dialog.RenderTabHandlers ?? throw new InvalidOperationException("The character dialog has no tab handlers.");
        int curTab = (int)(CurTabField!.GetValue(dialog) ?? 0);
        int handlerIndex = UixCharacterDialogLayout.HandlerIndex(curTab, handlers.Count);
        if (handlerIndex < 0)
        {
            throw new InvalidOperationException("The character dialog has no tab handlers.");
        }
        if (handlerIndex != curTab)
        {
            CurTabField.SetValue(dialog, handlerIndex);
            curTab = handlerIndex;
        }

        _ = UixMachineDialogs.Theme(); // throws without a runtime (→ vanilla fallback)
        bool showArmor = (bool)(ShowArmorField!.GetValue(dialog) ?? true);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, showArmor);
        // Merged environment panel: the window grows by the strip under its content (vanilla's Environment window is skipped).
        UixCharacterEnvironment? environment = CharacterEnvironmentPatch.BeginStrip(dialog, capi);
        UixCharacterEnvironmentGeometry? envGeometry = environment?.Layout(g);
        float height = envGeometry?.WindowHeight ?? g.Height;

        dialog.ClearComposers();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey,
            UixMachineDialogs.Placement(EnumDialogArea.LeftMiddle, GuiStyle.DialogToScreenPadding, 0), g.Width, height, Title(capi),
            dialog.OnTitleBarClose, log);

        int[] dataInts = tabs.Select(t => t.DataInt).ToArray();
        int selected = Math.Max(0, UixCharacterDialogLayout.TabIndexForData(dataInts, curTab));
        var items = tabs.Select(t => new UixTabItem(t.Name ?? "")).ToArray();
        composer.AddUixTabs(items, selected, index => QueueTab(dialog, capi, dataInts, index), UixMachineDialogs.Bounds(g.Tabs),
            UixTabsVariant.Underline, key: TabsKey, tabHeight: UixCharacterDialogLayout.TabHeight);

        Action<GuiComposer> handler = handlers[handlerIndex];
        if (IsOwnCharacterTab(dialog, handler))
        {
            ComposeCharacterTab(dialog, capi, composer, inventory, g);
        }
        else
        {
            composer.BeginChildElements(UixMachineDialogs.Bounds(g.ModTabArea));
            handler(composer);
            composer.EndChildElements();
        }
        if (environment is not null)
        {
            try
            {
                environment.Add(composer, capi, envGeometry!);
            }
            catch (Exception ex)
            {
                // The rest of the window stays; vanilla's Environment window returns from the next compose on.
                CharacterEnvironmentPatch.Fail(ex);
            }
        }
        if (CharacterStatsDrawerPatch.ShowsCollapsedToggle(dialog, capi))
        {
            // Collapsed stats drawer: its open tab sits on the window's right edge (expanded, the drawer carries it).
            UixCharacterStatsDrawer.AddCollapsedToggle(composer, dialog, capi, g.Width, height);
        }
        dialog.Composers[ComposerKey] = composer.Compose();

        if (curTab == 0 && MainTabSizeField!.GetValue(dialog) is Size2d size)
        {
            // Vanilla: the unscaled inner size of the padded area tab handlers draw into (reused by the other tabs).
            size.Width = g.ModTabArea.Width;
            size.Height = g.ModTabArea.Height;
        }
    }

    /// <summary>Whether the dialog's current window composer was built by <see cref="Compose"/> (not vanilla's fallback).</summary>
    public static bool IsComposedByBetterUix(GuiDialogCharacter dialog)
        => dialog.Composers[ComposerKey]?.GetElement(TabsKey) is UixTabs;

    /// <summary>
    /// Raises vanilla's <c>ComposeExtraGuis</c> (environment / stats panels place themselves next to our composer), then drops
    /// the merged environment panel's placeholder composer (<see cref="CharacterEnvironmentPatch.RemovePlaceholder"/>).
    /// </summary>
    public static void AfterCompose(GuiDialogCharacter dialog)
    {
        try
        {
            (ExtraGuisField?.GetValue(dialog) as Action)?.Invoke();
        }
        finally
        {
            CharacterEnvironmentPatch.RemovePlaceholder(dialog);
        }
    }

    /// <summary>Recomposes the open window (theme change): vanilla's ComposeGuis, i.e. our prefix, plus the extra panels.</summary>
    public static void Recompose(GuiDialogCharacter dialog)
    {
        if (dialog.IsOpened())
        {
            TargetMethod?.Invoke(dialog, null);
        }
    }

    /// <summary>The themed character tab: armour column, gear columns and the entity preview well (vanilla keys and slot ids).</summary>
    private static void ComposeCharacterTab(GuiDialogCharacter dialog, ICoreClientAPI capi, GuiComposer composer, IInventory inventory,
        UixCharacterDialogGeometry g)
    {
        if (!capi.Gui.Icons.CustomIcons.ContainsKey("armorhead"))
        {
            RegisterArmorIconsMethod!.Invoke(dialog, null);
        }
        Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!);
        if (g.ShowArmorSlots)
        {
            int[] armor = UixCharacterDialogLayout.ArmorSlotIds();
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[0] }, UixMachineDialogs.Bounds(g.ArmorHead), ArmorHeadKey);
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[1] }, UixMachineDialogs.Bounds(g.ArmorBody), ArmorBodyKey);
            composer.AddUixItemSlotGrid(inventory, send, 1, new[] { armor[2] }, UixMachineDialogs.Bounds(g.ArmorLegs), ArmorLegsKey);
        }
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCharacterDialogLayout.LeftSlotIds(), UixMachineDialogs.Bounds(g.LeftSlots), LeftSlotsKey);
        // Vanilla renders and rotates the player model relative to insetSlotBounds: point it at our well.
        ElementBounds preview = UixMachineDialogs.Bounds(g.Inset);
        composer.AddUixPanel(preview, key: PreviewKey);
        InsetField!.SetValue(dialog, preview);
        composer.AddUixItemSlotGrid(inventory, send, 1, UixCharacterDialogLayout.RightSlotIds(), UixMachineDialogs.Bounds(g.RightSlots), RightSlotsKey);
    }

    /// <summary>Whether <paramref name="handler"/> is this dialog's own <c>ComposeCharacterTab</c> (not a mod's replacement).</summary>
    private static bool IsOwnCharacterTab(GuiDialogCharacter dialog, Action<GuiComposer> handler)
        => CharacterTabMethod is not null && ReferenceEquals(handler.Target, dialog)
            && handler.Method.MethodHandle == CharacterTabMethod.MethodHandle;

    /// <summary>
    /// A tab click: vanilla's <c>OnTabClicked(tab.DataInt)</c> (TabClicked event, curTab, ComposeGuis), queued to the next
    /// main-thread tick because it replaces the composer whose tab list is handling the click.
    /// </summary>
    private static void QueueTab(GuiDialogCharacter dialog, ICoreClientAPI capi, IReadOnlyList<int> dataInts, int index)
    {
        if (index < 0 || index >= dataInts.Count)
        {
            return;
        }
        int data = dataInts[index];
        capi.Event.EnqueueMainThreadTask(() =>
        {
            if (dialog.IsOpened())
            {
                TabClickedMethod!.Invoke(dialog, new object[] { data });
            }
        }, "betteruix-character-tab");
    }

    /// <summary>Vanilla's title: "name - class" when the class has a translation, else the player name.</summary>
    private static string Title(ICoreClientAPI capi)
    {
        IClientPlayer player = capi.World.Player;
        string characterClass = player.Entity.WatchedAttributes.GetString("characterClass");
        return Lang.HasTranslation("characterclass-" + characterClass)
            ? Lang.Get("characterdialog-title-nameandclass", player.PlayerName, Lang.Get("characterclass-" + characterClass))
            : player.PlayerName;
    }
}
