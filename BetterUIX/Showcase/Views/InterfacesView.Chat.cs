using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The batch 6e section of the Interfaces view: the chat (<see cref="UixChatLayout"/>) composed by the REAL builder of
/// <see cref="UixChatDialog"/> (themed tabs with the unread dot = <see cref="UixChatTabs"/>, the themed input with the target group chip =
/// <see cref="UixChatInput"/>, vanilla compact scrollbar and backdrop restyled by tier B) with a sample history in vanilla rich text. A smaller
/// history than the game's default 700 x 200 (<c>.chatsize</c>) so it fits the view. The second preview shows the unfocused fade (vanilla
/// fades the chat composer to 50 %; here only the tabs and the input follow it, the backdrop fades with the composer in game). Mirrors the
/// playground's chat section.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>History size of the previews (the game uses ChatWindowWidth x ChatWindowHeight, default 700 x 200).</summary>
    private const float ChatPreviewWidth = 460f;

    private const float ChatPreviewHeight = 120f;

    private static readonly string[] ChatSampleLines =
    {
        "<font color=\"#CCe0cfbb\">Lisbeth joined. Say hi :)</font>",
        "<strong>Thorvald:</strong> welcome back! the bridge over to the copper mine is finally done",
        "<strong>Lisbeth:</strong> nice. anyone got spare flax fibers? I need 12 for a sail",
        "<strong>Thorvald:</strong> chest left of the loom, take what you need",
        "<font color=\"#CCe0cfbb\">A light temporal storm is approaching</font>",
        "<strong>Mareike:</strong> everyone get inside, I am closing the gate",
    };

    private static double ComposeChatSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Chat (UixChatLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 6e: the chat keeps vanilla's composers, element keys and types (input, compact scrollbar, tabs, per-group history) so vanilla key handling, chat events, links and mods keep working. Group tabs are chat.tab / chat.tab.active with an unread dot (chat.unread, vanilla's alarm flag); the input chrome is chat.input (focused = active state) with the target group chip chat.input.group. Unfocused, the tabs and the input fade with the chat composer like vanilla's backdrop.", 0, y, width);
        y = t.Hint(composer, "Preview only: sample history, tab clicks report and clear the dot; type into the input.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeChatPreview(composer, context, row, "Chat: focused", 1f, "-preview-chat");
        ComposeChatPreview(composer, context, row, "Chat: unfocused (tabs + input at 50 %)", 0.5f, "-preview-chat-faded");
        return row.End();
    }

    private static void ComposeChatPreview(GuiComposer composer, ShowcaseViewContext context, Flow row, string caption, float alpha, string suffix)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        UixChatGeometry g = UixChatLayout.Compute(ChatPreviewWidth, ChatPreviewHeight);
        (double x, double y) = row.Place($"{caption} ({g.Width} x {g.Height})", g.Width, g.Height);
        string[] names = { L("chattab-general", "General"), L("chattab-damagelog", "Damage log"), L("chattab-infolog", "Info log"), "Homestead" };
        var tabs = new GuiTab[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            tabs[i] = new GuiTab { DataInt = i, Name = names[i] };
        }
        UixChatTabs? tabsElement = null;
        var content = new ChatContent(tabs,
            groupId =>
            {
                if (tabsElement?.TabHasAlarm is { } alarms && groupId >= 0 && groupId < alarms.Length)
                {
                    alarms[groupId] = false;
                }
                context.ReportClick($"Chat: tab {names[Math.Clamp(groupId, 0, names.Length - 1)]} (preview only)");
            },
            _ => { },
            _ => { },
            () => tabsElement is { } el && el.activeElement >= 0 && el.activeElement < names.Length ? names[el.activeElement] : names[0]);
        (UixChatInput input, UixChatTabs created) = UixChatDialog.AddChatContent(composer, capi, theme, g, r => At(x, y, r), content, suffix);
        tabsElement = created;
        if (alpha < 1f)
        {
            input.AlphaSource = () => alpha;
            created.AlphaSource = () => alpha;
        }
        composer.BeginClip(At(x, y, g.History))
            .AddRichtext(string.Join("<br>", ChatSampleLines), UixChatDialog.HistoryFont(), At(x, y, g.History), null, UixChatDialog.HistoryKey + suffix)
            .EndClip();
        bool done = false;
        composer.OnComposed += () =>
        {
            if (done)
            {
                return;
            }
            done = true;
            UixChatDialog.AfterCompose(composer, created, UixChatDialog.ScrollbarKey + suffix, g, theme, unfocus: false);
            created.TabHasAlarm[1] = true;
        };
    }
}
