using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;
using Vintagestory.ServerMods;

namespace BetterUIX.Vanilla;

/// <summary>The creative / admin tool dialogs converted by <see cref="CreativeToolDialogPatch"/> (batch 7b, <c>ReplaceCreativeToolDialogs</c>).</summary>
internal enum CreativeToolKind
{
    /// <summary><see cref="GuiDialogBlockEntityCommand"/> (composer <c>commandeditordialog</c>, constructor-composed).</summary>
    Command,

    /// <summary><see cref="GuiDialogBlockEntityConditional"/> (composer <c>commandeditordialog</c>, constructor-composed).</summary>
    Conditional,

    /// <summary><see cref="GuiDialogBlockEntityTicker"/> (composer <c>commandeditordialog</c>, constructor-composed).</summary>
    Ticker,

    /// <summary><see cref="GuiDialogItemLootRandomizer"/> (composer <c>itemlootrandomizer</c>, private <c>createDialog</c>).</summary>
    LootRandomizer,

    /// <summary><see cref="GuiDialogItemStackRandomizer"/> (composer <c>itemstackrandomizer</c>, constructor-composed).</summary>
    StackRandomizer,

    /// <summary><see cref="GuiDialogTiledDungeon"/> (composer <c>tiledungeon</c>, constructor-composed).</summary>
    TiledDungeon,

    /// <summary>VintagestoryLib's internal <c>GuiDialogMacroEditor</c> (composer <c>texteditordialog</c>, private <c>ComposeDialog</c>).</summary>
    MacroEditor,

    /// <summary>VSCreativeMod's <c>WorldEditScrollToolMode</c> (composer <c>toolmodeselect</c>, private <c>ComposeDialog</c>).</summary>
    ScrollToolMode,

    /// <summary>VSCreativeMod's <c>GuiDialogConfirmAcceptFile</c> (composer <c>confirmdialog-N</c>, private <c>Compose</c>).</summary>
    ConfirmAcceptFile,
}

/// <summary>Where shared tool dialog content is placed (dialog: origin 0, vanilla keys, clipped text areas; showcase: offset, key suffix, no clip).</summary>
internal readonly record struct ToolDialogOrigin(double X, double Y, string Suffix, bool Clip)
{
    public static ToolDialogOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;
}

/// <summary>Holds back handlers bound to vanilla's private methods until our composer is installed (vanilla reads <c>SingleComposer</c>).</summary>
internal sealed class ToolDialogGate
{
    public bool Live;

    public Action<string> Text(Action<string>? handler) => t =>
    {
        if (Live)
        {
            handler?.Invoke(t);
        }
    };
}

/// <summary>The command / conditional editor's values and handlers (shared by the dialog and the showcase).</summary>
internal sealed record CommandEditorContent(bool Conditional, string Commands, bool SwitchOn, string Result, Action<string>? OnCommandsChanged,
    ActionConsumable? OnCopy, ActionConsumable? OnCancel, ActionConsumable? OnSave);

/// <summary>The elements of a composed command / conditional editor that are driven after composing.</summary>
internal sealed record CommandEditorParts(UixTextArea Field, UixTextAreaEditor Editor, GuiElementDynamicText? Result, UixPanel? Status, UixIconView? StatusIcon);

/// <summary>The macro editor's values and handlers (shared by the dialog and the showcase).</summary>
internal sealed record MacroEditorContent(List<SkillItem> Items, int SelectedIndex, string Name, string Hotkey, string Commands, Action<int> OnSlotClick,
    ActionConsumable? OnDelete, ActionConsumable? OnSave);

/// <summary>
/// Composes the BetterUIX versions of the creative / admin tool dialogs (batch 7b, <see cref="UixCreativeToolDialogLayout"/>) under the
/// composer names vanilla used. Every key vanilla (or a block entity reading <c>Attributes</c> after close) looks up keeps a compatible
/// element: <c>commands</c> = <see cref="UixTextAreaEditor"/> (a <see cref="GuiElementTextArea"/>, scrolled in a clip by <c>scrollbar</c> =
/// <see cref="UixScrollbar"/>), switches = vanilla <see cref="GuiElementSwitch"/> (tier B restyle), number inputs = <see cref="UixNumberEditor"/>,
/// text inputs = <see cref="UixTextEditor"/>, <c>result</c> / <c>totalchance</c> / <c>hotkey</c> / <c>name</c> = <see cref="GuiElementDynamicText"/>,
/// slot / skill grids = <see cref="UixItemSlotGrid"/> / <see cref="UixSkillItemGrid"/>. Buttons and handlers call the dialogs' own private
/// methods. Values come from the composer being replaced (vanilla's, or ours on a theme change), so unsaved edits survive. Exceptions
/// propagate to <see cref="CreativeToolDialogPatch"/> (it restores vanilla's composer).
/// </summary>
internal static class UixCreativeToolDialogs
{
    // Vanilla keys.
    public const string CommandsKey = "commands";
    public const string ScrollbarKey = "scrollbar";
    public const string SilentSwitchKey = "silentSwitch";
    public const string LatchingSwitchKey = "latchingSwitch";
    public const string ResultKey = "result";
    public const string IntervalKey = "automs";
    public const string ActiveSwitchKey = "onSwitch";
    public const string SlotsKey = "slots";
    public const string ChanceKeyPrefix = "chance";
    public const string TotalChanceKey = "totalchance";
    public const string StackChanceKey = "chance";
    public const string TileNameKey = "name";
    public const string TileTargetKey = "target";
    public const string MacroGridKey = "skillitemgrid";
    public const string MacroNameKey = "macroname";
    public const string HotkeyKey = "hotkey";
    public const string ScrollToolGridKey = "skillitemgrid-1";
    public const string ScrollToolNameKey = "name";

    // Our keys.
    public const string HeadingKey = "betteruix-heading";
    public const string FieldKey = "betteruix-commands-field";
    public const string StatusHeadingKey = "betteruix-status-heading";
    public const string StatusKey = "betteruix-status";
    public const string StatusIconKey = "betteruix-status-icon";
    public const string SwitchLabelKey = "betteruix-switch-label";
    public const string InfoKey = "betteruix-info";
    public const string InfoTooltipKey = "betteruix-info-tooltip";
    public const string CopyKey = "betteruix-copy";
    public const string CancelKey = "betteruix-cancel";
    public const string SaveKey = "betteruix-save";
    public const string CloseKey = "betteruix-close";
    public const string LabelKey = "betteruix-label";
    public const string WellKey = "betteruix-well";
    public const string NameLabelKey = "betteruix-name-label";
    public const string TargetLabelKey = "betteruix-target-label";
    public const string NameChromeKey = "betteruix-name";
    public const string TargetChromeKey = "betteruix-target";
    public const string HelpKey = "betteruix-help";
    public const string MacroNameChromeKey = "betteruix-macroname";
    public const string HotkeyLabelKey = "betteruix-hotkey-label";
    public const string HotkeyWellKey = "betteruix-hotkey-well";
    public const string CommandsLabelKey = "betteruix-commands-label";
    public const string DeleteKey = "betteruix-delete";
    public const string TextKey = "betteruix-text";
    public const string IgnoreKey = "betteruix-ignore";
    public const string AcceptNextKey = "betteruix-accept-next";
    public const string AcceptKey = "betteruix-accept";

    /// <summary>The conditional block's latching help (vanilla's hover text, typo included).</summary>
    public const string LatchingHelp =
        "If latching is enabled, a repeatedly ticked Conditional Block only activates neibouring Command Block once, each time the condition changes";

    /// <summary>The tile constraint explanation (vanilla hardcodes the English text).</summary>
    public static string TileHelp => UixSettingsPages.L("creativetool-tile-help",
        "Empty target means it only accepts connections but does not actively connect to anything. The opposite happens when name field is empty.");

    /// <summary>The scroll tool mode heading (vanilla hardcodes the English text).</summary>
    public static string ScrollToolHeading => UixSettingsPages.L("creativetool-scroll-title", "WorldEdit Scroll tool mode");

    /// <summary>Vanilla's hotkey text colour while not in conflict (<c>GuiDialogMacroEditor.OnMouseDown</c> / <c>OnKeyUp</c>).</summary>
    private static readonly double[] VanillaHotkeyColor = { 1.0, 1.0, 1.0, 0.9 };

    public const string MacroEditorTypeName = "Vintagestory.Client.NoObf.GuiDialogMacroEditor";
    public const string ScrollToolModeTypeName = "VSCreativeMod.WorldEditScrollToolMode";
    public const string ConfirmAcceptFileTypeName = "Vintagestory.ServerMods.WorldEdit.GuiDialogConfirmAcceptFile";

    // ---------- vanilla members ----------

    public static readonly Type? MacroEditorType = AccessTools.TypeByName(MacroEditorTypeName);
    public static readonly Type? ScrollToolModeType = AccessTools.TypeByName(ScrollToolModeTypeName);
    public static readonly Type? ConfirmAcceptFileType = AccessTools.TypeByName(ConfirmAcceptFileTypeName);

    private static readonly MethodInfo? CommandCopy = Method(typeof(GuiDialogBlockEntityCommand), "OnCopy");
    private static readonly MethodInfo? CommandCancel = Method(typeof(GuiDialogBlockEntityCommand), "OnCancel");
    private static readonly MethodInfo? CommandSave = Method(typeof(GuiDialogBlockEntityCommand), "OnSave");
    private static readonly MethodInfo? CommandChanged = Method(typeof(GuiDialogBlockEntityCommand), "OnCommandCodeChanged", typeof(string));

    private static readonly MethodInfo? ConditionalCopy = Method(typeof(GuiDialogBlockEntityConditional), "OnCopy");
    private static readonly MethodInfo? ConditionalCancel = Method(typeof(GuiDialogBlockEntityConditional), "OnCancel");
    private static readonly MethodInfo? ConditionalSave = Method(typeof(GuiDialogBlockEntityConditional), "OnSave");
    private static readonly MethodInfo? ConditionalChanged = Method(typeof(GuiDialogBlockEntityConditional), "OnCommandCodeChanged", typeof(string));

    private static readonly MethodInfo? TickerCancel = Method(typeof(GuiDialogBlockEntityTicker), "OnCancel");
    private static readonly MethodInfo? TickerSave = Method(typeof(GuiDialogBlockEntityTicker), "OnSave");

    private static readonly FieldInfo? LootInvField = AccessTools.Field(typeof(GuiDialogItemLootRandomizer), "inv");
    private static readonly MethodInfo? LootClose = Method(typeof(GuiDialogItemLootRandomizer), "OnCloseClicked");
    private static readonly MethodInfo? LootSave = Method(typeof(GuiDialogItemLootRandomizer), "OnSaveClicked");
    private static readonly MethodInfo? LootTextChanged = Method(typeof(GuiDialogItemLootRandomizer), "OnTextChanced", typeof(int));
    private static readonly MethodInfo? LootCanClick = Method(typeof(GuiDialogItemLootRandomizer), "OnCanClickSlot", typeof(int));
    private static readonly MethodInfo? LootSend = Method(typeof(GuiDialogItemLootRandomizer), "SendInvPacket", typeof(object));

    private static readonly MethodInfo? StackClose = Method(typeof(GuiDialogItemStackRandomizer), "OnCloseClicked");
    private static readonly MethodInfo? StackSave = Method(typeof(GuiDialogItemStackRandomizer), "OnSaveClicked");

    private static readonly MethodInfo? TileClose = Method(typeof(GuiDialogTiledDungeon), "OnCloseClicked");
    private static readonly MethodInfo? TileSave = Method(typeof(GuiDialogTiledDungeon), "OnSaveClicked");

    private static readonly FieldInfo? MacroItemsField = MacroEditorType is null ? null : AccessTools.Field(MacroEditorType, "skillItems");
    private static readonly FieldInfo? MacroIndexField = MacroEditorType is null ? null : AccessTools.Field(MacroEditorType, "selectedIndex");
    private static readonly MethodInfo? MacroSlotClick = MacroEditorType is null ? null : Method(MacroEditorType, "OnSlotClick", typeof(int));
    private static readonly MethodInfo? MacroDelete = MacroEditorType is null ? null : Method(MacroEditorType, "OnClearMacro");
    private static readonly MethodInfo? MacroSave = MacroEditorType is null ? null : Method(MacroEditorType, "OnSaveMacro");

    private static readonly FieldInfo? ScrollToolItemsField = ScrollToolModeType is null ? null : AccessTools.Field(ScrollToolModeType, "_multilineItems");
    private static readonly MethodInfo? ScrollToolClick = ScrollToolModeType is null ? null : Method(ScrollToolModeType, "OnSlotClick", typeof(int));
    private static readonly MethodInfo? ScrollToolOver = ScrollToolModeType is null ? null : Method(ScrollToolModeType, "OnSlotOver", typeof(int));

    private static readonly FieldInfo? AcceptTextField = ConfirmAcceptFileType is null ? null : AccessTools.Field(ConfirmAcceptFileType, "text");
    private static readonly FieldInfo? AcceptCallbackField = ConfirmAcceptFileType is null ? null : AccessTools.Field(ConfirmAcceptFileType, "DidPressButton");

    private static MethodInfo? Method(Type type, string name, params Type[] parameters) => AccessTools.DeclaredMethod(type, name, parameters);

    /// <summary>The first private vanilla member a kind needs that was not found (another game version), or null.</summary>
    public static string? MissingMember(CreativeToolKind kind)
    {
        if (AccessTools.Field(typeof(GuiComposer), "composerManager") is null)
        {
            return "GuiComposer.composerManager";
        }
        (string Name, MemberInfo? Member)[] members = kind switch
        {
            CreativeToolKind.Command => new (string, MemberInfo?)[]
            {
                ("GuiDialogBlockEntityCommand.OnCopy", CommandCopy), ("GuiDialogBlockEntityCommand.OnCancel", CommandCancel),
                ("GuiDialogBlockEntityCommand.OnSave", CommandSave), ("GuiDialogBlockEntityCommand.OnCommandCodeChanged", CommandChanged),
            },
            CreativeToolKind.Conditional => new (string, MemberInfo?)[]
            {
                ("GuiDialogBlockEntityConditional.OnCopy", ConditionalCopy), ("GuiDialogBlockEntityConditional.OnCancel", ConditionalCancel),
                ("GuiDialogBlockEntityConditional.OnSave", ConditionalSave), ("GuiDialogBlockEntityConditional.OnCommandCodeChanged", ConditionalChanged),
            },
            CreativeToolKind.Ticker => new (string, MemberInfo?)[]
            {
                ("GuiDialogBlockEntityTicker.OnCancel", TickerCancel), ("GuiDialogBlockEntityTicker.OnSave", TickerSave),
            },
            CreativeToolKind.LootRandomizer => new (string, MemberInfo?)[]
            {
                ("GuiDialogItemLootRandomizer.inv", LootInvField), ("GuiDialogItemLootRandomizer.OnCloseClicked", LootClose),
                ("GuiDialogItemLootRandomizer.OnSaveClicked", LootSave), ("GuiDialogItemLootRandomizer.OnTextChanced", LootTextChanged),
                ("GuiDialogItemLootRandomizer.OnCanClickSlot", LootCanClick), ("GuiDialogItemLootRandomizer.SendInvPacket", LootSend),
            },
            CreativeToolKind.StackRandomizer => new (string, MemberInfo?)[]
            {
                ("GuiDialogItemStackRandomizer.OnCloseClicked", StackClose), ("GuiDialogItemStackRandomizer.OnSaveClicked", StackSave),
            },
            CreativeToolKind.TiledDungeon => new (string, MemberInfo?)[]
            {
                ("GuiDialogTiledDungeon.OnCloseClicked", TileClose), ("GuiDialogTiledDungeon.OnSaveClicked", TileSave),
            },
            CreativeToolKind.MacroEditor => new (string, MemberInfo?)[]
            {
                ("GuiDialogMacroEditor", MacroEditorType), ("GuiDialogMacroEditor.skillItems", MacroItemsField),
                ("GuiDialogMacroEditor.selectedIndex", MacroIndexField), ("GuiDialogMacroEditor.OnSlotClick", MacroSlotClick),
                ("GuiDialogMacroEditor.OnClearMacro", MacroDelete), ("GuiDialogMacroEditor.OnSaveMacro", MacroSave),
            },
            CreativeToolKind.ScrollToolMode => new (string, MemberInfo?)[]
            {
                ("WorldEditScrollToolMode", ScrollToolModeType), ("WorldEditScrollToolMode._multilineItems", ScrollToolItemsField),
                ("WorldEditScrollToolMode.OnSlotClick", ScrollToolClick), ("WorldEditScrollToolMode.OnSlotOver", ScrollToolOver),
            },
            CreativeToolKind.ConfirmAcceptFile => new (string, MemberInfo?)[]
            {
                ("GuiDialogConfirmAcceptFile", ConfirmAcceptFileType), ("GuiDialogConfirmAcceptFile.text", AcceptTextField),
                ("GuiDialogConfirmAcceptFile.DidPressButton", AcceptCallbackField),
            },
            _ => new (string, MemberInfo?)[] { ("unknown dialog kind", null) },
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    /// <summary>The macro editor's selected slot (vanilla private <c>selectedIndex</c>).</summary>
    public static int MacroSelectedIndex(GuiDialog dialog) => MacroIndexField?.GetValue(dialog) is int i ? i : 0;

    // ---------- builds (create and compose; the patch installs) ----------

    /// <summary>
    /// Builds the composer of <paramref name="kind"/> under <paramref name="current"/>'s name at <paramref name="placement"/>, reading every
    /// value from <paramref name="current"/>. <paramref name="title"/>: the command / conditional title (constructor argument).
    /// </summary>
    public static GuiComposer Build(CreativeToolKind kind, GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, string? title,
        ToolDialogGate gate, Action<Exception> log) => kind switch
    {
        CreativeToolKind.Command => BuildCommand(dialog, capi, current, placement, title, false, gate, log),
        CreativeToolKind.Conditional => BuildCommand(dialog, capi, current, placement, title, true, gate, log),
        CreativeToolKind.Ticker => BuildTicker((GuiDialogBlockEntityTicker)dialog, capi, current, placement, log),
        CreativeToolKind.LootRandomizer => BuildLoot((GuiDialogItemLootRandomizer)dialog, capi, current, placement, gate, log),
        CreativeToolKind.StackRandomizer => BuildStack((GuiDialogItemStackRandomizer)dialog, capi, current, placement, log),
        CreativeToolKind.TiledDungeon => BuildTiledDungeon((GuiDialogTiledDungeon)dialog, capi, current, placement, log),
        CreativeToolKind.MacroEditor => BuildMacro(dialog, capi, current, placement, gate, log),
        CreativeToolKind.ScrollToolMode => BuildScrollToolMode(dialog, capi, current, placement, log),
        CreativeToolKind.ConfirmAcceptFile => BuildConfirmAcceptFile(dialog, capi, current, placement, log),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static GuiComposer BuildCommand(GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, string? title, bool conditional,
        ToolDialogGate gate, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        string switchKey = conditional ? LatchingSwitchKey : SilentSwitchKey;
        var content = new CommandEditorContent(conditional,
            current.GetTextArea(CommandsKey)?.GetText() ?? "",
            current.GetSwitch(switchKey)?.On ?? false,
            UixMachineDialogs.TextOf(current, ResultKey),
            gate.Text(UixMachineDialogs.Bind<Action<string>>(dialog, conditional ? ConditionalChanged! : CommandChanged!)),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, conditional ? ConditionalCopy! : CommandCopy!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, conditional ? ConditionalCancel! : CommandCancel!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, conditional ? ConditionalSave! : CommandSave!));
        UixCommandEditorGeometry g = CommandEditorGeometry(conditional, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height,
            title ?? (dialog as GuiDialogGeneric)?.DialogTitle ?? "", () => dialog.TryClose(), log);
        CommandEditorParts parts = AddCommandEditorContent(composer, capi, g, ToolDialogOrigin.Dialog, content, theme);
        // After vanilla's handler (the conditional writes "Ok" / the parser error into result): status look and scroll range follow.
        parts.Field.OnTextChanged = text =>
        {
            if (!gate.Live)
            {
                return;
            }
            content.OnCommandsChanged?.Invoke(text);
            if (UixRuntime.Current?.Theme is { } live)
            {
                ApplyStatus(parts, live);
            }
            UpdateTextAreaScroll(composer.GetScrollbar(ScrollbarKey), parts.Editor, g.Editor.Height);
        };
        composer.Compose();
        AfterCommandCompose(composer, ToolDialogOrigin.Dialog, parts, content, g, theme);
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixCommandEditorGeometry CommandEditorGeometry(bool conditional, UixTheme theme)
        => UixCreativeToolDialogLayout.CommandEditor(conditional, LabelHeight(theme), ControlHeight(theme), UixTextArea.EditorInsets(theme),
            LabelWidth(conditional ? Lang.Get("Latching") : Lang.Get("Execute silently"), theme),
            UixCreativeToolDialogLayout.ButtonWidth(UixButton.MeasureWidth(Lang.Get("Copy to clipboard"), UixIcon.Copy, UixButtonSize.Md, theme)),
            ButtonWidth(Lang.Get("general-cancel"), theme), ButtonWidth(Lang.Get("general-save"), theme));

    /// <summary>The switch state (as vanilla after its compose), scrollbar heights and the status look (the editor holds its text now).</summary>
    public static void AfterCommandCompose(GuiComposer composer, ToolDialogOrigin o, CommandEditorParts parts, CommandEditorContent content,
        UixCommandEditorGeometry g, UixTheme theme)
    {
        composer.GetSwitch(o.Key(content.Conditional ? LatchingSwitchKey : SilentSwitchKey)).On = content.SwitchOn;
        UpdateTextAreaScroll(composer.GetScrollbar(o.Key(ScrollbarKey)), parts.Editor, g.Editor.Height);
        ApplyStatus(parts, theme);
    }

    private static GuiComposer BuildTicker(GuiDialogBlockEntityTicker dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixTickerGeometry g = TickerGeometry(theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, TickerTitle, () => dialog.TryClose(), log);
        AddTickerContent(composer, g, ToolDialogOrigin.Dialog, current.GetNumberInput(IntervalKey)?.GetText() ?? "", current.GetSwitch(ActiveSwitchKey)?.On ?? false,
            UixMachineDialogs.Bind<ActionConsumable>(dialog, TickerCancel!), UixMachineDialogs.Bind<ActionConsumable>(dialog, TickerSave!));
        composer.Compose();
        composer.GetSwitch(ActiveSwitchKey).On = current.GetSwitch(ActiveSwitchKey)?.On ?? false;
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixTickerGeometry TickerGeometry(UixTheme theme)
        => UixCreativeToolDialogLayout.Ticker(LabelHeight(theme), ControlHeight(theme), LabelWidth(TickerIntervalLabel, theme), LabelWidth(TickerActiveLabel, theme),
            ButtonWidth(Lang.Get("general-cancel"), theme), ButtonWidth(Lang.Get("general-save"), theme));

    private static string TickerTitle => UixSettingsPages.L("creativetool-ticker-title", "Ticker Block");

    private static string TickerIntervalLabel => UixSettingsPages.L("creativetool-ticker-interval", "Timer (ms)");

    private static string TickerActiveLabel => UixSettingsPages.L("creativetool-ticker-active", "Active");

    private static GuiComposer BuildLoot(GuiDialogItemLootRandomizer dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, ToolDialogGate gate,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var inv = (InventoryBase)(LootInvField!.GetValue(dialog) ?? throw new InvalidOperationException("The loot randomizer has no inventory."));
        Action<int> changed = UixMachineDialogs.Bind<Action<int>>(dialog, LootTextChanged!);
        var chances = new string[UixCreativeToolDialogLayout.LootSlotCount];
        for (int i = 0; i < chances.Length; i++)
        {
            chances[i] = current.GetNumberInput(ChanceKeyPrefix + (i + 1))?.GetText() ?? "";
        }
        UixLootRandomizerGeometry g = LootGeometry(theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle ?? "",
            () => dialog.TryClose(), log);
        AddLootContent(composer, g, ToolDialogOrigin.Dialog, inv, UixMachineDialogs.Bind<Action<object>>(dialog, LootSend!), chances,
            i => gate.Text(_ => changed(i)), UixMachineDialogs.TextOf(current, TotalChanceKey), UixMachineDialogs.Bind<ActionConsumable>(dialog, LootClose!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, LootSave!), theme);
        composer.Compose();
        composer.GetSlotGrid(SlotsKey).CanClickSlot = UixMachineDialogs.Bind<CanClickSlotDelegate>(dialog, LootCanClick!);
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixLootRandomizerGeometry LootGeometry(UixTheme theme)
        => UixCreativeToolDialogLayout.LootRandomizer(ControlHeight(theme), ButtonWidth(Lang.Get("general-close"), theme), ButtonWidth(Lang.Get("general-save"), theme));

    private static GuiComposer BuildStack(GuiDialogItemStackRandomizer dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixStackRandomizerGeometry g = StackGeometry(theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle ?? "",
            () => dialog.TryClose(), log);
        AddStackContent(composer, g, ToolDialogOrigin.Dialog, current.GetNumberInput(StackChanceKey)?.GetText() ?? "",
            UixMachineDialogs.Bind<ActionConsumable>(dialog, StackClose!), UixMachineDialogs.Bind<ActionConsumable>(dialog, StackSave!));
        composer.Compose();
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixStackRandomizerGeometry StackGeometry(UixTheme theme)
        => UixCreativeToolDialogLayout.StackRandomizer(LabelHeight(theme), ControlHeight(theme), LabelWidth(StackLabel, theme), ButtonWidth(Lang.Get("general-close"), theme),
            ButtonWidth(Lang.Get("general-save"), theme));

    private static string StackLabel => UixSettingsPages.L("creativetool-loot-chance", "Chance for any loot to appear:");

    private static GuiComposer BuildTiledDungeon(GuiDialogTiledDungeon dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        GuiElementTextInput? name = current.GetTextInput(TileNameKey);
        GuiElementTextInput? target = current.GetTextInput(TileTargetKey);
        UixTiledDungeonGeometry g = TiledDungeonGeometry(theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle ?? "",
            () => dialog.TryClose(), log);
        AddTiledDungeonContent(composer, capi, g, ToolDialogOrigin.Dialog, name?.GetText() ?? "", name?.Enabled ?? true, target?.GetText() ?? "",
            target?.Enabled ?? true, UixMachineDialogs.Bind<ActionConsumable>(dialog, TileClose!), UixMachineDialogs.Bind<ActionConsumable>(dialog, TileSave!));
        composer.Compose();
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixTiledDungeonGeometry TiledDungeonGeometry(UixTheme theme)
        => UixCreativeToolDialogLayout.TiledDungeon(LabelHeight(theme), ControlHeight(theme),
            (float)Math.Ceiling(UixLabel.Measure(TileHelp, UixTextSize.Sm, null, UixCreativeToolDialogLayout.TileContentWidth, theme).Height),
            ButtonWidth(Lang.Get("general-close"), theme), ButtonWidth(Lang.Get("general-save"), theme));

    private static GuiComposer BuildMacro(GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, ToolDialogGate gate,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var items = MacroItemsField!.GetValue(dialog) as List<SkillItem> ?? throw new InvalidOperationException("The macro editor has no macro list.");
        Action<int> slotClick = UixMachineDialogs.Bind<Action<int>>(dialog, MacroSlotClick!);
        UixMacroEditorGeometry g = MacroGeometry(theme);
        GuiElementDynamicText? vanillaHotkey = current.GetElement(HotkeyKey) as GuiElementDynamicText;
        bool nameError = current.GetTextInput(MacroNameKey) is { } vanillaName
            && (UixCreativeToolDialogLayout.SameColor(vanillaName.Font.Color, GuiStyle.ErrorTextColor)
                || (current.GetElement(MacroNameChromeKey) as UixTextFieldBase)?.Invalid == true);
        var content = new MacroEditorContent(items, MacroSelectedIndex(dialog),
            current.GetTextInput(MacroNameKey)?.GetText() ?? "",
            vanillaHotkey?.Text ?? "",
            current.GetTextArea(CommandsKey)?.GetText() ?? "",
            index =>
            {
                if (gate.Live)
                {
                    slotClick(index);
                    // Vanilla sets the total height in scaled pixels: redo it in unscaled units.
                    if (dialog.SingleComposer?.GetTextArea(CommandsKey) is UixTextAreaEditor editor)
                    {
                        UpdateTextAreaScroll(dialog.SingleComposer.GetScrollbar(ScrollbarKey), editor, g.Editor.Height);
                    }
                }
            },
            UixMachineDialogs.Bind<ActionConsumable>(dialog, MacroDelete!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, MacroSave!));
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Macro Editor"),
            () => dialog.TryClose(), log);
        (UixTextInput name, UixTextArea area, GuiElementDynamicText hotkey) = AddMacroEditorContent(composer, capi, g, ToolDialogOrigin.Dialog, content, theme);
        area.OnTextChanged = _ =>
        {
            if (gate.Live)
            {
                UpdateTextAreaScroll(composer.GetScrollbar(ScrollbarKey), area.TextAreaEditor, g.Editor.Height);
            }
        };
        composer.Compose();
        name.Invalid = nameError;
        if (vanillaHotkey is not null)
        {
            hotkey.Font.Color = HotkeyColor(vanillaHotkey.Font.Color, theme);
            hotkey.RecomposeText();
        }
        composer.GetSkillItemGrid(MacroGridKey).selectedIndex = content.SelectedIndex;
        UpdateTextAreaScroll(composer.GetScrollbar(ScrollbarKey), area.TextAreaEditor, g.Editor.Height);
        composer.UnfocusOwnElements();
        return composer;
    }

    public static UixMacroEditorGeometry MacroGeometry(UixTheme theme)
        => UixCreativeToolDialogLayout.MacroEditor(LabelHeight(theme), ControlHeight(theme), HotkeyLineHeight(theme), UixTextArea.EditorInsets(theme),
            ButtonWidth(Lang.Get("Delete"), theme), ButtonWidth(Lang.Get("general-save"), theme));

    private static GuiComposer BuildScrollToolMode(GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var items = ScrollToolItemsField!.GetValue(dialog) as List<SkillItem> ?? new List<SkillItem>();
        UixScrollToolModeGeometry g = ScrollToolGeometry(items, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, null, () => dialog.TryClose(), log);
        AddScrollToolContent(composer, capi, g, ToolDialogOrigin.Dialog, items, UixMachineDialogs.Bind<Action<int>>(dialog, ScrollToolClick!),
            UixMachineDialogs.Bind<Action<int>>(dialog, ScrollToolOver!), UixMachineDialogs.TextOf(current, ScrollToolNameKey), theme);
        return composer.Compose();
    }

    public static UixScrollToolModeGeometry ScrollToolGeometry(IReadOnlyList<SkillItem> items, UixTheme theme)
    {
        CairoFont nameFont = HeadingFont(theme);
        float maxName = 0f;
        foreach (SkillItem? item in items)
        {
            if (!string.IsNullOrEmpty(item?.Name))
            {
                maxName = Math.Max(maxName, (float)Math.Ceiling(nameFont.GetTextExtents(item.Name).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale)) + 1f);
            }
        }
        float headingWidth = (float)Math.Ceiling(nameFont.GetTextExtents(ScrollToolHeading).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale)) + 1f;
        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Base, UixFontWeight.Medium, theme));
        return UixCreativeToolDialogLayout.ScrollToolMode(items.Count, headingWidth, line, maxName, line);
    }

    private static GuiComposer BuildConfirmAcceptFile(GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        string text = AcceptTextField!.GetValue(dialog) as string ?? "";
        var callback = AcceptCallbackField!.GetValue(dialog) as Action<string>;
        ActionConsumable Press(string what) => () =>
        {
            callback?.Invoke(what);
            dialog.TryClose();
            return true;
        };
        UixConfirmAcceptFileGeometry g = ConfirmAcceptFileGeometry(text, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Please Confirm"),
            () => dialog.TryClose(), log);
        AddConfirmAcceptFileContent(composer, g, ToolDialogOrigin.Dialog, text, Press("ignore"), Press("accept10"), Press("accept"));
        return composer.Compose();
    }

    public static UixConfirmAcceptFileGeometry ConfirmAcceptFileGeometry(string text, UixTheme theme)
        => UixCreativeToolDialogLayout.ConfirmAcceptFile(
            (float)Math.Ceiling(UixLabel.Measure(text, UixTextSize.Sm, null, UixCreativeToolDialogLayout.AcceptTextWidth, theme).Height),
            ControlHeight(theme), ButtonWidth(Lang.Get("Ignore all files"), theme), ButtonWidth(Lang.Get("Accept next 10 files"), theme),
            ButtonWidth(Lang.Get("Accept file"), theme));

    // ---------- shared content (dialogs and showcase) ----------

    /// <summary>
    /// Command / conditional editor: heading, the commands text area (editor key <c>commands</c>, scrolled in a clip by <c>scrollbar</c>), the
    /// conditional's status well with the vanilla <c>result</c> text, the vanilla switch with its label (conditional: the latching info icon
    /// with vanilla's help as tooltip), Copy to clipboard, Cancel | Save.
    /// </summary>
    internal static CommandEditorParts AddCommandEditorContent(GuiComposer composer, ICoreClientAPI capi, UixCommandEditorGeometry g, ToolDialogOrigin o,
        CommandEditorContent content, UixTheme theme)
    {
        bool conditional = content.Conditional;
        composer.AddUixLabel(conditional ? Lang.Get("Condition (e.g. e[type=gazelle,range=10])") : Lang.Get("macrocommands"), o.Bounds(g.Heading), UixTextSize.Sm,
            key: o.Key(HeadingKey));
        (UixTextArea field, UixTextAreaEditor editor) = AddScrolledTextArea(composer, capi, g.Field, g.Editor, g.Scrollbar, o, content.Commands,
            content.OnCommandsChanged, theme);

        GuiElementDynamicText? result = null;
        UixPanel? status = null;
        UixIconView? icon = null;
        if (conditional)
        {
            composer.AddUixLabel(Lang.Get("Condition syntax status"), o.Bounds(g.StatusHeading), UixTextSize.Sm, key: o.Key(StatusHeadingKey));
            status = new UixPanel(capi, o.Bounds(g.Status));
            composer.AddInteractiveElement(status, o.Key(StatusKey));
            icon = new UixIconView(capi, UixIcon.CheckCircle, o.Bounds(g.StatusIcon), UixCreativeToolDialogLayout.StatusIconSize,
                styleClass: UixToolDialogStyles.StatusOkClass);
            composer.AddInteractiveElement(icon, o.Key(StatusIconKey));
            result = new GuiElementDynamicText(capi, content.Result, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text),
                o.Bounds(g.StatusText));
            composer.AddInteractiveElement(result, o.Key(ResultKey));
        }

        composer.AddSwitch(null!, o.Bounds(g.Switch), o.Key(conditional ? LatchingSwitchKey : SilentSwitchKey), UixCreativeToolDialogLayout.SwitchSize);
        composer.GetSwitch(o.Key(conditional ? LatchingSwitchKey : SilentSwitchKey)).On = content.SwitchOn;
        composer.AddUixLabel(conditional ? Lang.Get("Latching") : Lang.Get("Execute silently"), o.Bounds(g.SwitchLabel), UixTextSize.Sm,
            key: o.Key(SwitchLabelKey));
        if (conditional)
        {
            composer.AddInteractiveElement(new UixInfoIcon(capi, o.Bounds(g.Info)), o.Key(InfoKey));
            composer.AddUixTooltip(o.Key(InfoKey), Lang.Get(LatchingHelp), key: o.Key(InfoTooltipKey));
        }
        composer.AddUixButton(Lang.Get("Copy to clipboard"), content.OnCopy, o.Bounds(g.Copy), UixButtonVariant.Ghost, key: o.Key(CopyKey), icon: UixIcon.Copy);
        composer.AddUixButton(Lang.Get("general-cancel"), content.OnCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixButton(Lang.Get("general-save"), content.OnSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
        var parts = new CommandEditorParts(field, editor, result, status, icon);
        ApplyStatus(parts, theme, recompose: false);
        return parts;
    }

    /// <summary>The conditional status look from the <c>result</c> text: well class, icon (hidden when empty), text colour.</summary>
    public static void ApplyStatus(CommandEditorParts parts, UixTheme theme, bool recompose = true)
    {
        if (parts.Result is not { } result || parts.Status is not { } status || parts.StatusIcon is not { } icon)
        {
            return;
        }
        UixConditionStatus s = UixCreativeToolDialogLayout.StatusOf(result.Text);
        string cls = UixToolDialogStyles.StatusClass(s);
        if (!string.Equals(status.StyleClass, cls, StringComparison.Ordinal))
        {
            status.StyleClass = cls;
        }
        icon.Visible = s != UixConditionStatus.None;
        if (s != UixConditionStatus.None)
        {
            icon.StyleClass = cls;
            icon.Icon = s == UixConditionStatus.Ok ? UixIcon.CheckCircle : UixIcon.XCircle;
        }
        UixColor color = s == UixConditionStatus.None ? theme.Colors.Text : UixStyleRegistry.Resolve(cls, theme).Normal.TextColor;
        double[] wanted = color.ToDoubles();
        if (!UixCreativeToolDialogLayout.SameColor(result.Font.Color, wanted))
        {
            result.Font.Color = wanted;
            if (recompose)
            {
                result.RecomposeText();
            }
        }
    }

    /// <summary>Ticker: "Timer (ms)" + the interval (<c>automs</c>, <see cref="UixNumberEditor"/>), the vanilla switch <c>onSwitch</c> + "Active", Cancel | Save.</summary>
    internal static void AddTickerContent(GuiComposer composer, UixTickerGeometry g, ToolDialogOrigin o, string interval, bool active,
        ActionConsumable? onCancel, ActionConsumable? onSave)
    {
        composer.AddUixLabel(TickerIntervalLabel, o.Bounds(g.Label), UixTextSize.Sm, key: o.Key(LabelKey));
        composer.AddUixNumberEditor(o.Bounds(g.Input), null, o.Key(IntervalKey), interval);
        composer.AddSwitch(null!, o.Bounds(g.Switch), o.Key(ActiveSwitchKey), UixCreativeToolDialogLayout.SwitchSize);
        composer.GetSwitch(o.Key(ActiveSwitchKey)).On = active;
        composer.AddUixLabel(TickerActiveLabel, o.Bounds(g.SwitchLabel), UixTextSize.Sm, key: o.Key(SwitchLabelKey));
        composer.AddUixButton(Lang.Get("general-cancel"), onCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
    }

    /// <summary>
    /// Loot randomizer: the 10 slots (<c>slots</c>) in a well, the chance fields <c>chance1</c> .. <c>chance10</c> (<see cref="UixNumberEditor"/>,
    /// <paramref name="onChance"/> per index), Close | <c>totalchance</c> | Save.
    /// </summary>
    internal static void AddLootContent(GuiComposer composer, UixLootRandomizerGeometry g, ToolDialogOrigin o, IInventory inventory, Action<object> send,
        string[] chances, System.Func<int, Action<string>?> onChance, string total, ActionConsumable? onClose, ActionConsumable? onSave, UixTheme theme)
    {
        composer.AddUixPanel(o.Bounds(g.Well), key: o.Key(WellKey));
        composer.AddUixItemSlotGrid(inventory, send, UixCreativeToolDialogLayout.LootSlotCount, o.Bounds(g.Grid), o.Key(SlotsKey));
        for (int i = 0; i < g.Chances.Length; i++)
        {
            composer.AddUixNumberEditor(o.Bounds(g.Chances[i]), onChance(i), o.Key(ChanceKeyPrefix + (i + 1)), i < chances.Length ? chances[i] : "");
        }
        composer.AddUixButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(CloseKey));
        composer.AddDynamicText(total, CenteredFont(theme, theme.Colors.Text), o.Bounds(CenterLine(g.Total, theme)), o.Key(TotalChanceKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
    }

    /// <summary>Stack randomizer: the label + the chance field (<c>chance</c>, <see cref="UixNumberEditor"/>), Close | Save.</summary>
    internal static void AddStackContent(GuiComposer composer, UixStackRandomizerGeometry g, ToolDialogOrigin o, string chance, ActionConsumable? onClose,
        ActionConsumable? onSave)
    {
        composer.AddUixLabel(StackLabel, o.Bounds(g.Label), UixTextSize.Sm, key: o.Key(LabelKey));
        composer.AddUixNumberEditor(o.Bounds(g.Input), null, o.Key(StackChanceKey), chance);
        composer.AddUixButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(CloseKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
    }

    /// <summary>
    /// Tile constraint: Name / Target (editor keys <c>name</c> / <c>target</c>, <see cref="UixTextEditor"/>; disabled like vanilla when the
    /// block has no value), the muted explanation, Close | Save.
    /// </summary>
    internal static void AddTiledDungeonContent(GuiComposer composer, ICoreClientAPI capi, UixTiledDungeonGeometry g, ToolDialogOrigin o, string name,
        bool nameEnabled, string target, bool targetEnabled, ActionConsumable? onClose, ActionConsumable? onSave)
    {
        composer.AddUixLabel(Lang.Get("Name"), o.Bounds(g.NameLabel), UixTextSize.Sm, key: o.Key(NameLabelKey));
        AddInput(composer, capi, o.Bounds(g.Name), name, nameEnabled, o.Key(TileNameKey), o.Key(NameChromeKey));
        composer.AddUixLabel(UixSettingsPages.L("creativetool-tile-target", "Target"), o.Bounds(g.TargetLabel), UixTextSize.Sm, key: o.Key(TargetLabelKey));
        AddInput(composer, capi, o.Bounds(g.Target), target, targetEnabled, o.Key(TileTargetKey), o.Key(TargetChromeKey));
        composer.AddUixLabel(TileHelp, o.Bounds(g.Help), UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(HelpKey));
        composer.AddUixButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(CloseKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
    }

    /// <summary>
    /// Macro editor: the macro slots (<c>skillitemgrid</c>, vanilla's list) in a well, Name (editor key <c>macroname</c>) | Hotkey (vanilla
    /// dynamic text <c>hotkey</c> in a <c>hotkey.well</c>: vanilla's capture keeps working on it), the commands text area (<c>commands</c> +
    /// <c>scrollbar</c>), Delete | Save. Returns the name input, the text area and the hotkey text.
    /// </summary>
    internal static (UixTextInput Name, UixTextArea Commands, GuiElementDynamicText Hotkey) AddMacroEditorContent(GuiComposer composer, ICoreClientAPI capi,
        UixMacroEditorGeometry g, ToolDialogOrigin o, MacroEditorContent content, UixTheme theme)
    {
        composer.AddUixPanel(o.Bounds(g.GridWell), key: o.Key(WellKey));
        composer.AddUixSkillItemGrid(content.Items, UixCreativeToolDialogLayout.MacroColumns, UixCreativeToolDialogLayout.MacroRows, content.OnSlotClick,
            o.Bounds(g.Grid), o.Key(MacroGridKey));
        composer.AddUixLabel(Lang.Get("macroname"), o.Bounds(g.NameLabel), UixTextSize.Sm, key: o.Key(NameLabelKey));
        composer.AddUixLabel(Lang.Get("macrohotkey"), o.Bounds(g.HotkeyLabel), UixTextSize.Sm, key: o.Key(HotkeyLabelKey));
        UixTextInput name = AddInput(composer, capi, o.Bounds(g.Name), content.Name, true, o.Key(MacroNameKey), o.Key(MacroNameChromeKey));
        composer.AddInteractiveElement(new UixPanel(capi, o.Bounds(g.HotkeyWell)) { StyleClass = UixToolDialogStyles.HotkeyWellClass }, o.Key(HotkeyWellKey));
        var hotkey = new UixInsetDynamicText(capi, content.Hotkey, HotkeyFont(theme), o.Bounds(g.HotkeyWell), g.HotkeyText.X - g.HotkeyWell.X,
            g.HotkeyText.Y - g.HotkeyWell.Y);
        composer.AddInteractiveElement(hotkey, o.Key(HotkeyKey));
        composer.AddUixLabel(Lang.Get("macrocommands"), o.Bounds(g.CommandsLabel), UixTextSize.Sm, key: o.Key(CommandsLabelKey));
        (UixTextArea area, _) = AddScrolledTextArea(composer, capi, g.Field, g.Editor, g.Scrollbar, o, content.Commands, null, theme);
        composer.AddUixButton(Lang.Get("Delete"), content.OnDelete, o.Bounds(g.Delete), UixButtonVariant.Outline, key: o.Key(DeleteKey));
        composer.AddUixButton(Lang.Get("general-save"), content.OnSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
        return (name, area, hotkey);
    }

    /// <summary>
    /// Scroll tool mode (no title bar): the heading, the modes (<c>skillitemgrid-1</c>, vanilla's click / hover; centred when narrower than
    /// the content), the hovered name (<c>name</c>, centred under them: <see cref="UixCenteredDynamicText"/>).
    /// </summary>
    internal static void AddScrollToolContent(GuiComposer composer, ICoreClientAPI capi, UixScrollToolModeGeometry g, ToolDialogOrigin o, List<SkillItem> items,
        Action<int> onClick, Action<int>? onOver, string name, UixTheme theme)
    {
        composer.AddDynamicText(ScrollToolHeading, HeadingFont(theme), o.Bounds(g.Heading), o.Key(HeadingKey));
        var grid = new UixSkillItemGrid(capi, items, Math.Max(1, items.Count), 1, onClick, o.Bounds(g.Grid)) { OnSlotOver = onOver };
        composer.AddInteractiveElement(grid, o.Key(ScrollToolGridKey));
        composer.AddInteractiveElement(new UixCenteredDynamicText(capi, name,
            UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Base, theme.Colors.TextMuted), o.Bounds(g.Name)), o.Key(ScrollToolNameKey));
    }

    /// <summary>File confirmation: the question, Ignore all files | Accept next 10 files + Accept file.</summary>
    internal static void AddConfirmAcceptFileContent(GuiComposer composer, UixConfirmAcceptFileGeometry g, ToolDialogOrigin o, string text,
        ActionConsumable? onIgnore, ActionConsumable? onAcceptNext, ActionConsumable? onAccept)
    {
        composer.AddUixLabel(text, o.Bounds(g.Text), UixTextSize.Sm, key: o.Key(TextKey));
        composer.AddUixButton(Lang.Get("Ignore all files"), onIgnore, o.Bounds(g.Ignore), UixButtonVariant.Outline, key: o.Key(IgnoreKey));
        composer.AddUixButton(Lang.Get("Accept next 10 files"), onAcceptNext, o.Bounds(g.AcceptNext), UixButtonVariant.Secondary, key: o.Key(AcceptNextKey));
        composer.AddUixButton(Lang.Get("Accept file"), onAccept, o.Bounds(g.Accept), UixButtonVariant.Primary, key: o.Key(AcceptKey));
    }

    // ---------- helpers ----------

    /// <summary>
    /// A commands text area: the <see cref="UixTextArea"/> chrome over <paramref name="field"/> and its editor (vanilla key <c>commands</c>,
    /// auto height like vanilla) inside a clip at <paramref name="editorRect"/> that <c>scrollbar</c> scrolls (own handler: no 1 px offset,
    /// unscaled heights); the caret is kept visible. Showcase (no clip): the editor stays in place without auto height.
    /// </summary>
    private static (UixTextArea Field, UixTextAreaEditor Editor) AddScrolledTextArea(GuiComposer composer, ICoreClientAPI capi, UixRect field, UixRect editorRect,
        UixRect scrollbar, ToolDialogOrigin o, string text, Action<string>? onChanged, UixTheme theme)
    {
        var area = new UixTextArea(capi, o.Bounds(field), text, null, onChanged, editorFont: CommandsFont(theme));
        UixTextAreaEditor editor = area.TextAreaEditor;
        if (o.Clip)
        {
            editor.Bounds.fixedX = 0;
            editor.Bounds.fixedY = 0;
            editor.Autoheight = true;
            composer.BeginClip(o.Bounds(editorRect));
            composer.AddInteractiveElement(editor, o.Key(CommandsKey));
            composer.EndClip();
        }
        else
        {
            composer.AddInteractiveElement(editor, o.Key(CommandsKey));
        }
        composer.AddInteractiveElement(area, o.Key(FieldKey));
        composer.AddUixScrollbar(value =>
        {
            if (o.Clip)
            {
                editor.Bounds.fixedY = -value;
                editor.Bounds.CalcWorldBounds();
            }
        }, o.Bounds(scrollbar), o.Key(ScrollbarKey));
        editor.OnCursorMoved = (x, y) =>
        {
            if (composer.GetElement(o.Key(ScrollbarKey)) is GuiElementScrollbar bar)
            {
                double scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
                double line = editor.Font.GetFontExtents().Height / scale;
                bar.EnsureVisible(x / scale, y / scale);
                bar.EnsureVisible(x / scale, y / scale + line + 2.0);
            }
        };
        return (area, editor);
    }

    /// <summary>Sets the commands scrollbar to the editor's line count (unscaled), keeping the position (clamped by the scrollbar).</summary>
    public static void UpdateTextAreaScroll(GuiElementScrollbar? scrollbar, UixTextAreaEditor editor, float visibleHeight)
    {
        if (scrollbar is null)
        {
            return;
        }
        float line = (float)(editor.Font.GetFontExtents().Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));
        scrollbar.SetHeights(visibleHeight, UixCreativeToolDialogLayout.TextAreaContentHeight(editor.LineCount, line, visibleHeight));
    }

    private static UixTextInput AddInput(GuiComposer composer, ICoreClientAPI capi, ElementBounds bounds, string text, bool enabled, string editorKey,
        string chromeKey)
    {
        var input = new UixTextInput(capi, bounds, text, null, null, UixInputSize.Md, enabled);
        composer.AddInteractiveElement(input.Editor, editorKey);
        composer.AddInteractiveElement(input, chromeKey);
        return input;
    }

    /// <summary>
    /// The theme colour for a vanilla hotkey text colour: vanilla's error colour (<c>GuiStyle.ErrorTextColor</c>, a key combination already in
    /// use) = the form error text, anything else (vanilla's white) = the <c>hotkey.well</c> text colour.
    /// </summary>
    public static double[] HotkeyColor(double[]? vanilla, UixTheme theme)
        => UixCreativeToolDialogLayout.SameColor(vanilla, GuiStyle.ErrorTextColor)
            ? UixFormStyles.ErrorText(theme.Colors).ToDoubles()
            : UixStyleRegistry.Resolve(UixToolDialogStyles.HotkeyWellClass, theme).Normal.TextColor.ToDoubles();

    /// <summary>Whether <paramref name="color"/> is a colour vanilla's capture code writes (white 0.9 or the error colour).</summary>
    public static bool IsVanillaHotkeyColor(double[]? color)
        => UixCreativeToolDialogLayout.SameColor(color, VanillaHotkeyColor) || UixCreativeToolDialogLayout.SameColor(color, GuiStyle.ErrorTextColor);

    public static CairoFont CommandsFont(UixTheme theme)
    {
        CairoFont font = UixMachineDialogs.BodyFont(theme, UixFormMetrics.Input(UixInputSize.Md, theme).FontSize, theme.Colors.Text);
        font.LineHeightMultiplier = 1.0;
        return font;
    }

    private static CairoFont HotkeyFont(UixTheme theme)
        => UixMachineDialogs.BodyFont(theme, UixFormMetrics.Input(UixInputSize.Md, theme).FontSize, theme.Colors.Text);

    private static float HotkeyLineHeight(UixTheme theme)
        => (float)Math.Ceiling(HotkeyFont(theme).GetFontExtents().Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));

    private static CairoFont HeadingFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, UixFontWeight.Medium, theme.Colors.Text);

    private static CairoFont CenteredFont(UixTheme theme, UixColor color)
        => UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, color).WithOrientation(EnumTextOrientation.Center);

    /// <summary>A one-line text box vertically centred in <paramref name="row"/> (dynamic texts draw from their top).</summary>
    private static UixRect CenterLine(UixRect row, UixTheme theme)
    {
        float lh = LabelHeight(theme);
        return new UixRect(row.X, row.Y + UixPixel.RoundHalfUp((row.Height - lh) * 0.5f), row.Width, lh);
    }

    public static float LabelHeight(UixTheme theme) => (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));

    public static float LabelWidth(string text, UixTheme theme) => (float)Math.Ceiling(UixLabel.Measure(text, UixTextSize.Sm, null, 0, theme).Width) + 1f;

    public static float ControlHeight(UixTheme theme) => UixSystemDialogs.ControlHeight(theme);

    public static float ButtonWidth(string text, UixTheme theme)
        => UixCreativeToolDialogLayout.ButtonWidth(UixButton.MeasureWidth(text, null, UixButtonSize.Md, theme));
}

/// <summary>
/// A vanilla <see cref="GuiElementDynamicText"/> (vanilla code keeps reading it with <c>GetDynamicText</c> and writing its font colour) whose
/// bounds cover a whole well (the macro editor's hotkey capture starts on a press inside them) while the text is drawn
/// <paramref name="insetX"/> / <paramref name="insetY"/> (unscaled) into it.
/// </summary>
internal sealed class UixInsetDynamicText : GuiElementDynamicText
{
    private readonly double insetX;
    private readonly double insetY;

    public UixInsetDynamicText(ICoreClientAPI capi, string text, CairoFont font, ElementBounds bounds, double insetX, double insetY)
        : base(capi, text, font, bounds)
    {
        this.insetX = Math.Max(0, insetX);
        this.insetY = Math.Max(0, insetY);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        double ox = Bounds.renderOffsetX;
        double oy = Bounds.renderOffsetY;
        Bounds.renderOffsetX = ox + scaled(insetX);
        Bounds.renderOffsetY = oy + scaled(insetY);
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            Bounds.renderOffsetX = ox;
            Bounds.renderOffsetY = oy;
        }
    }
}

/// <summary>An info icon (<c>hint.info</c>: muted, the text colour on hover) that carries a help tooltip.</summary>
internal sealed class UixInfoIcon : UixIconView
{
    public UixInfoIcon(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, UixIcon.Info, bounds, UixCreativeToolDialogLayout.InfoIconSize, UixIconTone.Muted, UixToolDialogStyles.InfoClass)
    {
    }

    protected override bool TracksHover => true;
}
