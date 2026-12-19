using System;
using System.Collections.Generic;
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
using Vintagestory.API.Server;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>What the shared chat builder needs (in game: the vanilla dialog's handlers and state; showcase: sample data).</summary>
/// <param name="Tabs">The group tabs (vanilla: one per own player group, <c>DataInt</c> = group id).</param>
/// <param name="OnTabClicked">Vanilla's <c>OnTabClicked(int groupId)</c>.</param>
/// <param name="OnScroll">Vanilla's <c>OnNewScrollbarValue(float)</c>.</param>
/// <param name="OnTextChanged">Vanilla's <c>OnTextChanged(string)</c>.</param>
/// <param name="GroupLabel">The target group's name (read every frame by the input's chip).</param>
internal sealed record ChatContent(GuiTab[] Tabs, Action<int> OnTabClicked, Action<float> OnScroll, Action<string> OnTextChanged, System.Func<string?> GroupLabel);

/// <summary>
/// The BetterUIX chat (batch 6e, <see cref="UixVanillaUiConfig.ReplaceChatDialog"/>): replaces vanilla <c>HudDialogChat.ComposeChatGuis</c>
/// (see <see cref="ChatDialogPatch"/>). Composer dict keys (<c>chat</c>, <c>chat-group-&lt;groupId&gt;</c>), composer names (<c>chatdialog</c>,
/// <c>chat-group-&lt;uid&gt;</c>, <c>chat-group-damagelog</c>, <c>chat-group-infolog</c>), element keys and types stay vanilla's so vanilla's
/// OnKeyDown / OnRenderGUI / OnFinalizeFrame / packet handlers and mods keep working: <c>chatinput</c> = <see cref="UixChatInput"/>
/// (a GuiElementChatInput, added first: FocusElement(0)), <c>scrollbar</c> = vanilla GuiElementCompactScrollbar (tier B restyle),
/// <c>tabs</c> = <see cref="UixChatTabs"/> (a GuiElementHorizontalTabs), <c>chathistory</c> = vanilla rich text per group composer (theme
/// text colour through the GuiStyle bridge). Layout: <see cref="UixChatLayout"/> with vanilla's ChatWindowWidth / Height for the history.
/// </summary>
internal static class UixChatDialog
{
    public const string ChatKey = "chat";
    public const string GroupKeyPrefix = "chat-group-";
    public const string InputKey = "chatinput";
    public const string ScrollbarKey = "scrollbar";
    public const string TabsKey = "tabs";
    public const string HistoryKey = "chathistory";

    /// <summary>Vanilla's history font size (UpdateText re-applies it on every update).</summary>
    public const float HistoryFontSize = 17f;

    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static readonly MethodInfo? ComposeMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), "ComposeChatGuis", Type.EmptyTypes);
    public static readonly MethodInfo? UpdateTextMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), "UpdateText", Type.EmptyTypes);
    public static readonly MethodInfo? RenderMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), nameof(HudDialogChat.OnRenderGUI), new[] { typeof(float) });
    public static readonly MethodInfo? KeyDownMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), nameof(HudDialogChat.OnKeyDown), new[] { typeof(KeyEvent) });
    private static readonly MethodInfo? TabClickedMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), "OnTabClicked", new[] { typeof(int) });
    private static readonly MethodInfo? ScrollMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), "OnNewScrollbarValue", new[] { typeof(float) });
    private static readonly MethodInfo? TextChangedMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), "OnTextChanged", new[] { typeof(string) });
    private static readonly FieldInfo? InnerWidthField = typeof(HudDialogChat).GetField("chatWindowInnerWidth", Instance);
    private static readonly FieldInfo? InnerHeightField = typeof(HudDialogChat).GetField("chatWindowInnerHeight", Instance);
    private static readonly FieldInfo? TabsField = typeof(HudDialogChat).GetField("tabs", Instance);
    private static readonly FieldInfo? GameField = typeof(HudDialogChat).GetField("game", Instance);
    private static readonly FieldInfo? GroupsField = typeof(ClientMain).GetField("OwnPlayerGroupsById", Instance);

    /// <summary>The first member this conversion needs that this game version lacks, or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] needed =
        {
            ("HudDialogChat.ComposeChatGuis()", ComposeMethod), ("HudDialogChat.UpdateText()", UpdateTextMethod),
            ("HudDialogChat.OnRenderGUI(float)", RenderMethod), ("HudDialogChat.OnKeyDown(KeyEvent)", KeyDownMethod),
            ("HudDialogChat.OnTabClicked(int)", TabClickedMethod), ("HudDialogChat.OnNewScrollbarValue(float)", ScrollMethod),
            ("HudDialogChat.OnTextChanged(string)", TextChangedMethod), ("HudDialogChat.chatWindowInnerWidth", InnerWidthField),
            ("HudDialogChat.chatWindowInnerHeight", InnerHeightField), ("HudDialogChat.tabs", TabsField), ("HudDialogChat.game", GameField),
            ("ClientMain.OwnPlayerGroupsById", GroupsField),
        };
        foreach ((string name, MemberInfo? member) in needed)
        {
            if (member is null)
            {
                return name;
            }
        }
        if (InnerWidthField!.FieldType != typeof(int) || InnerHeightField!.FieldType != typeof(int) || TabsField!.FieldType != typeof(GuiTab[])
            || !typeof(ClientMain).IsAssignableFrom(GameField!.FieldType) || !typeof(Dictionary<int, PlayerGroup>).IsAssignableFrom(GroupsField!.FieldType))
        {
            return "the expected field types of HudDialogChat / ClientMain";
        }
        return null;
    }

    // ---------- fonts / geometry ----------

    /// <summary>Tab label font (white: tinted per state; also measures the tab widths).</summary>
    public static CairoFont TabFont(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);

    /// <summary>Target group chip font (white: tinted).</summary>
    public static CairoFont ChipFont(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight);

    /// <summary>Typed text font in the <c>chat.input</c> text colour.</summary>
    public static CairoFont InputFont(UixTheme theme)
    {
        UixColor color = UixStyleRegistry.Resolve(UixChatStyles.InputClass, theme).Normal.TextColor;
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight, color);
    }

    /// <summary>Vanilla's history font (<c>CairoFont.WhiteDetailText().WithFontSize(17)</c>: GuiStyle text colour = theme text via the bridge).</summary>
    public static CairoFont HistoryFont() => CairoFont.WhiteDetailText().WithFontSize(HistoryFontSize);

    /// <summary>The chip lane (unscaled) for these tabs: the widest name in the chip font.</summary>
    public static float ChipLane(GuiTab[] tabs, CairoFont chipFont, float inputWidth)
    {
        float max = 0f;
        foreach (GuiTab tab in tabs)
        {
            if (!string.IsNullOrEmpty(tab.Name))
            {
                max = MathF.Max(max, UixTextTexture.Measure(tab.Name, chipFont).Width);
            }
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return UixChatLayout.ChipLane(max / scale, inputWidth);
    }

    // ---------- shared builder (game + showcase) ----------

    /// <summary>
    /// Adds the <c>chat</c> composer's elements at <paramref name="place"/> (dialog-relative rect -> bounds), in vanilla's order: the backdrop
    /// (vanilla game overlay, static: it fades with the composer), <c>chatinput</c> (first tabbable), <c>scrollbar</c>, <c>tabs</c>. Returns the
    /// input and the tabs; call <see cref="AfterCompose"/> after <c>Compose()</c>.
    /// </summary>
    public static (UixChatInput Input, UixChatTabs Tabs) AddChatContent(GuiComposer composer, ICoreClientAPI capi, UixTheme theme, UixChatGeometry g,
        System.Func<UixRect, ElementBounds> place, ChatContent content, string keySuffix = "")
    {
        CairoFont chipFont = ChipFont(theme);
        float lane = ChipLane(content.Tabs, chipFont, g.Input.Width);
        UixRect text = UixChatLayout.InputText(g.Input, lane);
        var input = new UixChatInput(capi, place(text), content.OnTextChanged, InputFont(theme))
        {
            ChromeInsets = (text.X - g.Input.X, text.Y - g.Input.Y, g.Input.Right - text.Right, g.Input.Bottom - text.Bottom),
            ChipLane = lane,
            ChipFont = chipFont,
            GroupLabel = content.GroupLabel,
        };
        var tabs = new UixChatTabs(capi, content.Tabs, place(g.Tabs), content.OnTabClicked, TabFont(theme));
        composer.AddGameOverlay(place(g.Panel), GuiStyle.DialogLightBgColor)
            .AddInteractiveElement(input, InputKey + keySuffix)
            .AddCompactVerticalScrollbar(content.OnScroll, place(g.Scrollbar), ScrollbarKey + keySuffix)
            .AddInteractiveElement(tabs, TabsKey + keySuffix);
        System.Func<float> alpha = () => UixChatStyles.ComposerAlpha(composer.Color);
        input.AlphaSource = alpha;
        tabs.AlphaSource = alpha;
        return (input, tabs);
    }

    /// <summary>
    /// Vanilla's post-compose steps: alarm tabs on (notify font), scrollbar heights (the history height, as vanilla's visible = total); then the
    /// composer drops focus (<paramref name="unfocus"/>; not in the showcase, whose composer holds other elements). <c>SetHeights</c> fires the
    /// scrollbar's handler: in game that is vanilla's <c>OnNewScrollbarValue</c>, which reads the current group's history composer
    /// (<c>Composers["chat-group-&lt;id&gt;"].GetRichtext</c>), so call this only once those composers exist.
    /// </summary>
    public static void AfterCompose(GuiComposer composer, UixChatTabs tabs, string scrollbarKey, UixChatGeometry g, UixTheme theme, bool unfocus = true)
    {
        tabs.WithAlarmTabs(TabFont(theme));
        composer.GetCompactScrollbar(scrollbarKey)?.SetHeights(g.History.Height, g.History.Height);
        if (unfocus)
        {
            composer.UnfocusOwnElements();
        }
    }

    // ---------- in game ----------

    /// <summary>Replacement of <c>HudDialogChat.ComposeChatGuis</c>. Throws on any problem (the prefix then runs vanilla's).</summary>
    public static void Compose(HudDialogChat dialog, ICoreClientAPI capi)
    {
        UixTheme theme = UixRuntime.Current?.Theme ?? throw new InvalidOperationException("No BetterUIX runtime.");
        var game = (ClientMain)GameField!.GetValue(dialog)!;
        var groups = (Dictionary<int, PlayerGroup>)GroupsField!.GetValue(game)!;
        int innerWidth = (int)InnerWidthField!.GetValue(dialog)!;
        int innerHeight = (int)InnerHeightField!.GetValue(dialog)!;
        Dictionary<int, bool> alarms = CurrentAlarms(dialog);

        dialog.ClearComposers();
        UixChatGeometry g = UixChatLayout.Compute(innerWidth, innerHeight);
        var tabs = new GuiTab[groups.Count];
        int n = 0;
        foreach (KeyValuePair<int, PlayerGroup> item in groups)
        {
            tabs[n++] = new GuiTab { DataInt = item.Key, Name = item.Value.Name };
        }
        TabsField!.SetValue(dialog, tabs);

        var content = new ChatContent(tabs,
            (Action<int>)TabClickedMethod!.CreateDelegate(typeof(Action<int>), dialog),
            (Action<float>)ScrollMethod!.CreateDelegate(typeof(Action<float>), dialog),
            (Action<string>)TextChangedMethod!.CreateDelegate(typeof(Action<string>), dialog),
            () => GroupName(tabs, game.currentGroupid));
        ElementBounds dialogBounds = ElementBounds.Fixed(EnumDialogArea.LeftBottom, 0.0, 0.0, g.Width, g.Height)
            .WithFixedAlignmentOffset(GuiStyle.DialogToScreenPadding, -UixChatLayout.BottomOffset);
        GuiComposer composer = capi.Gui.CreateCompo("chatdialog", dialogBounds);
        // Chat copy (ChatCopy): an invisible right-click menu over the history, first so its popup sees presses before the input / tabs.
        ChatCopyFeature.AddMenu(composer, dialog, game, capi, UixFixedBounds.Of(g.History));
        (UixChatInput _, UixChatTabs tabsElement) = AddChatContent(composer, capi, theme, g, UixFixedBounds.Of, content);
        composer.Compose();
        dialog.Composers[ChatKey] = composer;

        // History composers exactly as vanilla (names, keys, the Uid-keyed loop that recreates "chat-group-0" for the built-in groups),
        // placed over the history area.
        AddHistory(dialog, capi, GroupKeyPrefix + GlobalConstants.GeneralChatGroup, GroupKeyPrefix + GlobalConstants.GeneralChatGroup, g);
        AddHistory(dialog, capi, GroupKeyPrefix + GlobalConstants.DamageLogChatGroup, "chat-group-damagelog", g);
        AddHistory(dialog, capi, GroupKeyPrefix + GlobalConstants.InfoLogChatGroup, "chat-group-infolog", g);
        AddHistory(dialog, capi, GroupKeyPrefix + GlobalConstants.ServerInfoChatGroup, GroupKeyPrefix + GlobalConstants.ServerInfoChatGroup, g);
        foreach (PlayerGroup group in groups.Values)
        {
            string key = GroupKeyPrefix + group.Uid;
            dialog.Composers[key]?.Dispose();
            AddHistory(dialog, capi, key, key, g);
        }

        // After the history composers: SetHeights triggers vanilla's OnNewScrollbarValue, which dereferences the current group's history composer
        // (ClearComposers removed the old ones: an NRE that failed every conversion back to vanilla's chat).
        AfterCompose(composer, tabsElement, ScrollbarKey, g, theme);

        // Trivially safe additions (vanilla loses both on recompose): keep the unread markers per group and highlight the current group's tab.
        RestoreAlarms(tabsElement, alarms);
        int active = Array.FindIndex(tabs, t => t.DataInt == game.currentGroupid);
        if (active >= 0)
        {
            tabsElement.activeElement = active;
        }
    }

    private static void AddHistory(HudDialogChat dialog, ICoreClientAPI capi, string key, string name, UixChatGeometry g)
    {
        ElementBounds bounds = ElementBounds.Fixed(EnumDialogArea.LeftBottom, g.History.X, 0.0, g.History.Width, g.History.Height)
            .WithFixedAlignmentOffset(GuiStyle.DialogToScreenPadding, -g.HistoryBottomOffset);
        ElementBounds clip = ElementBounds.Fixed(0.0, 0.0, g.History.Width, g.History.Height);
        ElementBounds text = ElementBounds.Fixed(0.0, 0.0, g.History.Width, g.History.Height);
        dialog.Composers[key] = capi.Gui.CreateCompo(name, bounds)
            .BeginClip(clip)
            .AddRichtext("", HistoryFont(), text, null, HistoryKey)
            .EndClip()
            .Compose();
    }

    private static string? GroupName(GuiTab[] tabs, int groupId)
    {
        foreach (GuiTab tab in tabs)
        {
            if (tab.DataInt == groupId)
            {
                return tab.Name;
            }
        }
        return null;
    }

    /// <summary>The unread markers of the current tabs by group id (vanilla's or ours; empty when there are none).</summary>
    private static Dictionary<int, bool> CurrentAlarms(HudDialogChat dialog)
    {
        var alarms = new Dictionary<int, bool>();
        try
        {
            if (dialog.Composers[ChatKey]?.GetElement(TabsKey) is GuiElementHorizontalTabs old && old.TabHasAlarm is { } flags)
            {
                for (int i = 0; i < old.tabs.Length && i < flags.Length; i++)
                {
                    if (flags[i])
                    {
                        alarms[old.tabs[i].DataInt] = true;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Only a nicety: the markers start cleared like vanilla.
        }
        return alarms;
    }

    private static void RestoreAlarms(UixChatTabs tabs, Dictionary<int, bool> alarms)
    {
        if (alarms.Count == 0 || tabs.TabHasAlarm is not { } flags)
        {
            return;
        }
        for (int i = 0; i < tabs.tabs.Length && i < flags.Length; i++)
        {
            flags[i] = alarms.ContainsKey(tabs.tabs[i].DataInt);
        }
    }

    /// <summary>Whether the dialog currently shows our composer (its <c>chatinput</c> is a <see cref="UixChatInput"/>).</summary>
    public static bool IsConverted(HudDialogChat dialog) => dialog.Composers[ChatKey]?.GetElement(InputKey) is UixChatInput;

    /// <summary>
    /// Recomposes the chat like <c>.debug recomposechat</c> (ComposeChatGuis then UpdateText, via reflection: our prefix decides), keeping the
    /// typed text when <paramref name="keepText"/> (theme change; never inside vanilla's key handling). UpdateText is skipped when the current
    /// group has no history list yet (vanilla's would throw).
    /// </summary>
    public static void Recompose(HudDialogChat dialog, bool keepText)
    {
        string? typed = keepText ? dialog.Composers[ChatKey]?.GetChatInput(InputKey)?.GetText() : null;
        ComposeMethod!.Invoke(dialog, null);
        var game = (ClientMain)GameField!.GetValue(dialog)!;
        if (game.ChatHistoryByPlayerGroup.ContainsKey(game.currentGroupid))
        {
            UpdateTextMethod!.Invoke(dialog, null);
        }
        if (!string.IsNullOrEmpty(typed) && dialog.Composers[ChatKey]?.GetChatInput(InputKey) is { } input)
        {
            input.SetValue(typed);
        }
    }
}
