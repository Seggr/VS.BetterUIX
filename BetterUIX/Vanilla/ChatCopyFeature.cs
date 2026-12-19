using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Copying text out of the BetterUIX chat (<see cref="UixVanillaUiConfig.ChatCopy"/>; pure logic in <see cref="UixChatCopy"/> /
/// <see cref="UixChatLog"/>). No Harmony: two pieces wired from the host and from <see cref="UixChatDialog.Compose"/>.
/// <list type="bullet">
/// <item>Own log: from the host start (mod load, before any world line arrives) every chat line the client shows is appended to a
/// per-group <see cref="UixChatLog"/> through the public client event <c>capi.Event.ChatMessage</c> (raised for every server-to-client
/// line, the same stream vanilla's <c>HudDialogChat.OnNewServerToClientChatLine</c> files into its 30-line history; client-only lines
/// arrive there too through <c>ShowChatMessage</c>). Group routing mirrors vanilla (current / all groups). Session only.</item>
/// <item>Menu: an invisible <see cref="UixContextMenuArea"/> (<see cref="UixContextMenuArea.Overlay"/>) over the history area of the
/// <c>chat</c> composer, added FIRST so it sees presses before the input / tabs (its popup may overlap them) and keeps the input at tab
/// index 0 (it is not focusable). Right-click maps the point to a message of vanilla's current-group history by laying the messages out
/// again at the history's width and font (<see cref="MessageTops"/>); "Copy message" copies that one, "Copy all (this tab)" the own log.</item>
/// </list>
/// </summary>
internal static class ChatCopyFeature
{
    private const string LogPrefix = "[BetterUIX] Chat copy: ";

    private static readonly FieldInfo? VanillaHistoryMaxField =
        typeof(HudDialogChat).GetField("historyMax", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

    private static ICoreClientAPI? api;
    private static ChatLineDelegate? handler;
    private static UixChatLog? log;
    private static bool warnedLog;
    private static bool warnedMenu;
    private static int toastId = -1;

    /// <summary>Whether the feature runs (started by the host with <see cref="UixVanillaUiConfig.ChatCopy"/> on).</summary>
    public static bool Active => log is not null;

    /// <summary>Starts the own log (host start, BetterUIX chat patched, <see cref="UixVanillaUiConfig.ChatCopy"/> on).</summary>
    public static void Start(ICoreClientAPI capi, UixVanillaUiConfig config)
    {
        ArgumentNullException.ThrowIfNull(capi);
        ArgumentNullException.ThrowIfNull(config);
        Reset();
        if (!config.ChatCopy)
        {
            return;
        }
        api = capi;
        log = new UixChatLog(config.ChatCopyHistoryMax);
        if (UixSafeApi.World(capi) is ClientMain game)
        {
            // Only when a world exists (null on the main menu, never throws); normally empty at mod load. Not seeded lazily later: vanilla
            // may already have filed the line that triggers it, so a late seed could log that line twice.
            foreach (KeyValuePair<int, LimitedList<string>> pair in game.ChatHistoryByPlayerGroup)
            {
                log.Seed(pair.Key, pair.Value);
            }
        }
        handler = OnChatMessage;
        capi.Event.ChatMessage += handler;
    }

    /// <summary>Unsubscribes and forgets the log (host disposal).</summary>
    public static void Reset()
    {
        if (api is not null && handler is not null)
        {
            try
            {
                api.Event.ChatMessage -= handler;
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        api = null;
        handler = null;
        log = null;
        warnedLog = false;
        warnedMenu = false;
        toastId = -1;
    }

    private static void OnChatMessage(int groupId, string message, EnumChatType chatType, string data)
    {
        if (log is not { } own || UixSafeApi.World(api) is not ClientMain game)
        {
            return;
        }
        try
        {
            foreach (int target in UixChatCopy.TargetGroups(groupId, game.currentGroupid, game.ChatHistoryByPlayerGroup.Keys))
            {
                own.Add(target, message);
            }
        }
        catch (Exception ex)
        {
            if (!warnedLog)
            {
                warnedLog = true;
                VanillaUiHost.Current?.Logger.Warning(LogPrefix + "logging a chat line failed ({0}); \"Copy all\" may miss lines.", ex.Message);
            }
        }
    }

    // ---------- menu ----------

    /// <summary>
    /// Adds the invisible context menu over the history (<paramref name="history"/>, dialog-relative) to the <c>chat</c> composer. Call
    /// before any other element of that composer. Nothing when the feature is off.
    /// </summary>
    public static void AddMenu(GuiComposer composer, HudDialogChat dialog, ClientMain game, ICoreClientAPI capi, ElementBounds history)
    {
        if (!Active)
        {
            return;
        }
        var state = new MenuState(dialog, game, capi);
        var area = new UixContextMenuArea(capi, "", state.Items(false, false), state.OnActivated, history) { Overlay = true };
        state.Area = area;
        area.BeforeOpen = state.BeforeOpen;
        area.KeepOpenWhile = state.KeepOpen;
        composer.AddInteractiveElement(area, "betteruix-chatcopy");
        composer.AddInteractiveElement(area.Layer, "betteruix-chatcopy-popup");
    }

    /// <summary>One chat composer's menu: what the last right-click found.</summary>
    private sealed class MenuState
    {
        private readonly HudDialogChat dialog;
        private readonly ClientMain game;
        private readonly ICoreClientAPI capi;
        private int groupId = int.MinValue;
        private string? message;
        private RichTextComponentBase[]? layoutKey;
        private float layoutScale;
        private double[] layoutHeights = Array.Empty<double>();

        public MenuState(HudDialogChat dialog, ClientMain game, ICoreClientAPI capi)
        {
            this.dialog = dialog;
            this.game = game;
            this.capi = capi;
        }

        public UixContextMenuArea? Area { get; set; }

        public IReadOnlyList<UixMenuItem> Items(bool canCopyMessage, bool canCopyAll) => new[]
        {
            UixMenuItem.Action(Lang.Get("betteruix:chat-copy-message"), UixIcon.Copy, enabled: canCopyMessage),
            UixMenuItem.Action(Lang.Get("betteruix:chat-copy-all"), enabled: canCopyAll),
        };

        public bool KeepOpen() => dialog.IsOpened() && game.currentGroupid == groupId && !capi.Input.MouseGrabbed;

        public bool BeforeOpen(int x, int y)
        {
            try
            {
                message = null;
                groupId = game.currentGroupid;
                if (!dialog.IsOpened() || Area is not { } area)
                {
                    return false;
                }
                IReadOnlyList<string> shown = VanillaLines(groupId);
                int index = MessageIndexAt(shown, area.Bounds, x, y);
                message = index >= 0 ? shown[index] : null;
                bool canCopyAll = AllLines(groupId, shown).Count > 0;
                if (message is null && !canCopyAll)
                {
                    return false;
                }
                area.SetItems(Items(message is not null, canCopyAll));
                return true;
            }
            catch (Exception ex)
            {
                WarnMenu(ex);
                return false;
            }
        }

        public void OnActivated(UixMenuActivation activation)
        {
            try
            {
                System.Func<string, string?> hotkey = HotkeyName;
                if (activation.Index == 0)
                {
                    if (message is null)
                    {
                        return;
                    }
                    capi.Forms.SetClipboardText(UixChatCopy.PlainLine(message, hotkey, Environment.NewLine));
                    Confirm(Lang.Get("betteruix:chat-copy-done-message"));
                    return;
                }
                IReadOnlyList<string> lines = AllLines(groupId, VanillaLines(groupId));
                if (lines.Count == 0)
                {
                    return;
                }
                capi.Forms.SetClipboardText(UixChatCopy.PlainText(lines, hotkey, Environment.NewLine));
                Confirm(Lang.Get("betteruix:chat-copy-done-all", lines.Count));
            }
            catch (Exception ex)
            {
                WarnMenu(ex);
            }
        }

        private IReadOnlyList<string> VanillaLines(int group)
            => game.ChatHistoryByPlayerGroup.TryGetValue(group, out LimitedList<string>? lines) ? lines.ToArray() : Array.Empty<string>();

        /// <summary>The own log of <paramref name="group"/> reconciled with vanilla's lines (<see cref="UixChatCopy.KeepCount"/>); vanilla's when shorter.</summary>
        private static IReadOnlyList<string> AllLines(int group, IReadOnlyList<string> vanilla)
        {
            if (log is not { } own)
            {
                return vanilla;
            }
            own.KeepNewest(group, UixChatCopy.KeepCount(own.Count(group), vanilla.Count, VanillaHistoryMax()));
            IReadOnlyList<string> lines = own.Lines(group);
            return lines.Count >= vanilla.Count ? lines : vanilla;
        }

        /// <summary>The message of <paramref name="shown"/> under (x, y), or -1 (nothing laid out, outside the history, below the last line).</summary>
        private int MessageIndexAt(IReadOnlyList<string> shown, ElementBounds viewport, int x, int y)
        {
            if (shown.Count == 0 || dialog.Composers[UixChatDialog.GroupKeyPrefix + groupId]?.GetElement(UixChatDialog.HistoryKey)
                    is not GuiElementRichtext text || text.Components is not { Length: > 0 } components)
            {
                // Vanilla shows nothing yet (a player group packet recomposed the chat without UpdateText).
                return -1;
            }
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            if (!ReferenceEquals(components, layoutKey) || scale != layoutScale || layoutHeights.Length != shown.Count)
            {
                layoutHeights = MessageHeights(capi, text, shown);
                layoutKey = components;
                layoutScale = scale;
            }
            return UixChatCopy.MessageIndexAt(layoutHeights, viewport.absY - text.Bounds.absY, y - viewport.absY, viewport.OuterHeight);
        }

        private void Confirm(string title)
        {
            if (toastId >= 0 && UixToasts.Update(toastId, UixFeedbackTone.Success, title, null, ToastSeconds, UixIcon.Copy))
            {
                return;
            }
            toastId = UixToasts.Show(capi, UixFeedbackTone.Success, title, null, ToastSeconds, UixIcon.Copy, null);
        }

        private string? HotkeyName(string code)
            => capi.Input.HotKeys.TryGetValue(code.ToLowerInvariant(), out HotKey? hotkey) ? hotkey.CurrentMapping?.ToString() : null;
    }

    private const float ToastSeconds = 2f;

    /// <summary>
    /// The laid-out height (render px) of each message as vanilla's <c>UpdateText</c> shows them (all joined with CR LF in one rich text).
    /// The messages are richtextified one by one at the history font and joined with a CR LF text component, then flowed once at the history
    /// element's width (<see cref="GuiElementRichtext.CalcHeightAndPositions"/>); a message starts where its separator's last line starts.
    /// Differences to vanilla's single parse (an unclosed tag in one message spilling into the next, text tokens merging across the
    /// separator) are absorbed by stretching the result to vanilla's measured height.
    /// </summary>
    private static double[] MessageHeights(ICoreClientAPI capi, GuiElementRichtext real, IReadOnlyList<string> lines)
    {
        CairoFont font = UixChatDialog.HistoryFont();
        var components = new List<RichTextComponentBase>();
        var separators = new RichTextComponent[Math.Max(0, lines.Count - 1)];
        for (int k = 0; k < lines.Count; k++)
        {
            if (k > 0)
            {
                var separator = new RichTextComponent(capi, "\r\n", font);
                separators[k - 1] = separator;
                components.Add(separator);
            }
            components.AddRange(VtmlUtil.Richtextify(capi, lines[k] ?? "", font));
        }
        var scratch = new GuiElementRichtext(capi, components.ToArray(), real.Bounds.CopyOnlySize());
        try
        {
            scratch.CalcHeightAndPositions();
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            var tops = new double[lines.Count];
            for (int k = 1; k < lines.Count; k++)
            {
                LineRectangled[]? bounds = separators[k - 1].BoundsPerLine;
                tops[k] = bounds is { Length: > 0 } ? bounds[^1].Y : tops[k - 1];
            }
            double total = scratch.Bounds.fixedHeight * scale;
            double measured = real.Bounds.fixedHeight * scale;
            if (total > 0.0 && measured > 0.0 && Math.Abs(measured - total) > 1.0)
            {
                double stretch = measured / total;
                for (int k = 0; k < tops.Length; k++)
                {
                    tops[k] *= stretch;
                }
                total = measured;
            }
            return UixChatCopy.HeightsFromTops(tops, total);
        }
        finally
        {
            scratch.Dispose();
        }
    }

    /// <summary>Vanilla's per-group history length (<c>HudDialogChat.historyMax</c>), <see cref="UixChatCopy.VanillaHistoryMax"/> when unreadable.</summary>
    private static int VanillaHistoryMax()
    {
        try
        {
            return VanillaHistoryMaxField?.GetValue(null) is int max && max > 0 ? max : UixChatCopy.VanillaHistoryMax;
        }
        catch (Exception)
        {
            return UixChatCopy.VanillaHistoryMax;
        }
    }

    private static void WarnMenu(Exception ex)
    {
        if (!warnedMenu)
        {
            warnedMenu = true;
            VanillaUiHost.Current?.Logger.Warning(LogPrefix + "the chat copy menu failed ({0}).", ex.Message);
        }
    }
}
