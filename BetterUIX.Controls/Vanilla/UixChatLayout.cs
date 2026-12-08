using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Geometry of the BetterUIX chat (vanilla <c>HudDialogChat</c>, composer <c>chatdialog</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Chat width (vanilla: 6 + ChatWindowWidth + 10 + 6).</param>
/// <param name="Height">Chat height.</param>
/// <param name="Tabs">The group tabs strip (vanilla key <c>tabs</c>, above the panel).</param>
/// <param name="Panel">The translucent backdrop (vanilla <c>AddGameOverlay</c>, restyled by tier B).</param>
/// <param name="History">The chat history area (the per-group <c>chat-group-*</c> composers sit exactly here; ChatWindowWidth x ChatWindowHeight).</param>
/// <param name="Scrollbar">The compact scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Input">The chat input chrome (the editable text of vanilla key <c>chatinput</c> sits inside, see <see cref="UixChatLayout.InputText"/>).</param>
/// <param name="HistoryBottomOffset">
/// Distance from the screen bottom to the history's bottom edge (the LeftBottom alignment offset of the history composers, = BottomOffset + the
/// part of the chat below the history).
/// </param>
public readonly record struct UixChatGeometry(float Width, float Height, UixRect Tabs, UixRect Panel, UixRect History, UixRect Scrollbar, UixRect Input,
    float HistoryBottomOffset);

/// <summary>
/// Layout constants and formulas of the BetterUIX chat (batch 6e, <c>ReplaceChatDialog</c>; mirrored in the playground's <c>CHAT</c> block). The
/// history keeps vanilla's ChatWindowWidth / ChatWindowHeight settings (<c>.chatsize</c>); tabs and input get the themed heights. The tab strip
/// formulas mirror vanilla <c>GuiElementHorizontalTabs</c> exactly (hit testing and scrolling stay vanilla's), see <see cref="TabX"/>.
/// </summary>
public static class UixChatLayout
{
    /// <summary>Tab strip height (vanilla 23).</summary>
    public const float TabsHeight = 24f;

    /// <summary>Chat input height (vanilla 25).</summary>
    public const float InputHeight = 28f;

    /// <summary>Horizontal padding inside the panel (vanilla 6).</summary>
    public const float HorPadding = 6f;

    /// <summary>Vertical gap between tabs / history / input (vanilla 3).</summary>
    public const float VerPadding = 4f;

    /// <summary>Compact scrollbar width (vanilla 10).</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.CompactLane; // named compact lane (D24)

    /// <summary>Gap between the history and the scrollbar.</summary>
    public const float ScrollbarGap = 3f;

    /// <summary>Distance of the chat from the screen bottom (vanilla <c>bottomOffset</c> 100).</summary>
    public const float BottomOffset = 100f;

    /// <summary>Gap before / between the tabs (<c>GuiElementHorizontalTabs.unscaledTabSpacing</c>, vanilla 5).</summary>
    public const float TabSpacing = 4f;

    /// <summary>Text padding inside a tab (<c>unscaledTabPadding</c>, vanilla 4; wider so the unread dot fits in the right padding).</summary>
    public const float TabPadding = 9f;

    /// <summary>Unread dot diameter.</summary>
    public const float UnreadDotSize = 6f;

    /// <summary>Unread dot inset from the tab's top-right corner.</summary>
    public const float UnreadDotInset = 3f;

    /// <summary>Horizontal padding inside the input chrome (text start, chip end).</summary>
    public const float InputPaddingX = 6f;

    /// <summary>Gap between the editable text and the target group chip.</summary>
    public const float ChipGap = 6f;

    /// <summary>Text padding inside the target group chip.</summary>
    public const float ChipPaddingX = 6f;

    /// <summary>Target group chip height.</summary>
    public const float ChipHeight = 18f;

    /// <summary>Largest share of the input width the group chip lane may take.</summary>
    public const float ChipMaxFraction = 0.35f;

    private static float NonNegative(float v) => float.IsNaN(v) || v < 0f ? 0f : v;

    /// <summary>
    /// The chat geometry for the history size (vanilla <c>chatWindowInnerWidth</c> / <c>chatWindowInnerHeight</c>; NaN / negative -> 0):
    /// tabs on top, the panel below them holding the history with its scrollbar and the input at the bottom.
    /// </summary>
    public static UixChatGeometry Compute(float innerWidth, float innerHeight)
    {
        float w = NonNegative(innerWidth);
        float h = NonNegative(innerHeight);
        float width = HorPadding + w + ScrollbarGap + ScrollbarWidth + HorPadding;
        float historyTop = TabsHeight + VerPadding;
        float inputTop = historyTop + h + VerPadding;
        float height = inputTop + InputHeight + VerPadding;
        var history = new UixRect(HorPadding, historyTop, w, h);
        return new UixChatGeometry(
            width,
            height,
            new UixRect(0f, 0f, width, TabsHeight),
            new UixRect(0f, TabsHeight, width, height - TabsHeight),
            history,
            new UixRect(history.Right + ScrollbarGap, historyTop, ScrollbarWidth, h),
            new UixRect(HorPadding, inputTop, width - 2f * HorPadding, InputHeight),
            BottomOffset + (height - history.Bottom));
    }

    /// <summary>
    /// Width of the target group chip lane at the input's right end: the widest group name (<paramref name="maxLabelWidth"/>) plus the chip
    /// padding, at most <see cref="ChipMaxFraction"/> of <paramref name="inputWidth"/>; 0 without names (no chip).
    /// </summary>
    public static float ChipLane(float maxLabelWidth, float inputWidth)
    {
        float label = NonNegative(maxLabelWidth);
        if (label <= 0f)
        {
            return 0f;
        }
        return MathF.Min(label + 2f * ChipPaddingX, NonNegative(inputWidth) * ChipMaxFraction);
    }

    /// <summary>The editable text area (the <c>chatinput</c> element bounds) inside <paramref name="input"/>, left of the chip lane.</summary>
    public static UixRect InputText(UixRect input, float chipLane)
    {
        float lane = NonNegative(chipLane);
        float reserved = lane > 0f ? lane + ChipGap : 0f;
        float width = MathF.Max(0f, input.Width - 2f * InputPaddingX - reserved);
        return new UixRect(input.X + InputPaddingX, input.Y, width, input.Height);
    }

    /// <summary>
    /// The target group chip inside the input chrome (render pixels): right-aligned at the lane end, as wide as its label plus padding but at
    /// most the lane, vertically centred. Empty (width 0) without a label or a lane.
    /// </summary>
    public static UixRect Chip(UixRect chrome, float labelWidth, float chipLane, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float label = NonNegative(labelWidth);
        float lane = NonNegative(chipLane) * s;
        float height = MathF.Min(ChipHeight * s, chrome.Height);
        float y = chrome.Y + UixPixel.CenterUnscaled(chrome.Height, height);
        float right = chrome.Right - InputPaddingX * s;
        if (label <= 0f || lane <= 0f)
        {
            return new UixRect(right, y, 0f, height);
        }
        float width = MathF.Min(label + 2f * ChipPaddingX * s, lane);
        return new UixRect(right - width, y, width, height);
    }

    // ---------- tab strip (vanilla GuiElementHorizontalTabs formulas) ----------

    /// <summary>Total strip width: every tab plus one spacing before each (vanilla <c>totalWidth</c>).</summary>
    public static float TabsTotalWidth(IReadOnlyList<float> widths, float spacing)
    {
        ArgumentNullException.ThrowIfNull(widths);
        float total = 0f;
        for (int i = 0; i < widths.Count; i++)
        {
            total += spacing + widths[i];
        }
        return total;
    }

    /// <summary>Largest scroll offset (vanilla <c>maxScrollOffset</c>): max(0, total - inner width + spacing).</summary>
    public static float TabsMaxScroll(float totalWidth, float innerWidth, float spacing) => MathF.Max(0f, totalWidth - innerWidth + spacing);

    /// <summary>Vanilla <c>displayLeftArrow</c>: scrolled further than one spacing.</summary>
    public static bool ShowLeftArrow(float scroll, float spacing) => scroll > spacing;

    /// <summary>Vanilla <c>displayRightArrow</c>: more than one spacing left to scroll.</summary>
    public static bool ShowRightArrow(float scroll, float maxScroll, float spacing) => scroll < maxScroll - spacing;

    /// <summary>Vanilla arrow button width: (int)((inner height - 2) / 2) (the arrow texture width), never negative.</summary>
    public static float ArrowWidth(float innerHeight) => MathF.Max(0f, (int)((NonNegative(innerHeight) - 2f) / 2f));

    /// <summary>Left edge of tab <paramref name="index"/> relative to the strip: spacing + the tabs before it (each + spacing) - scroll.</summary>
    public static float TabX(IReadOnlyList<float> widths, int index, float spacing, float scroll)
    {
        ArgumentNullException.ThrowIfNull(widths);
        float x = spacing;
        int end = Math.Clamp(index, 0, widths.Count);
        for (int i = 0; i < end; i++)
        {
            x += widths[i] + spacing;
        }
        return x - scroll;
    }

    /// <summary>
    /// The tab under the strip-relative point (<paramref name="x"/>, <paramref name="y"/>), or -1: vanilla's hover rule (inside the tab and the
    /// strip, not over a visible scroll arrow). Clicks use vanilla's own hit test.
    /// </summary>
    public static int HitTab(IReadOnlyList<float> widths, float spacing, float scroll, float innerWidth, float innerHeight, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(widths);
        if (!(x > 0f && x < innerWidth && y > 0f && y < innerHeight))
        {
            return -1;
        }
        float arrow = ArrowWidth(innerHeight);
        float max = TabsMaxScroll(TabsTotalWidth(widths, spacing), innerWidth, spacing);
        if ((ShowLeftArrow(scroll, spacing) && x < arrow) || (ShowRightArrow(scroll, max, spacing) && x > innerWidth - arrow))
        {
            return -1;
        }
        float left = spacing;
        for (int i = 0; i < widths.Count; i++)
        {
            if (x > left - scroll && x < left + widths[i] - scroll)
            {
                return i;
            }
            left += widths[i] + spacing;
        }
        return -1;
    }

    /// <summary>The unread dot of a tab (render pixels): <see cref="UnreadDotSize"/> square, <see cref="UnreadDotInset"/> from the top-right.</summary>
    public static UixRect UnreadDot(UixRect tab, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float size = UnreadDotSize * s;
        return new UixRect(tab.Right - (UnreadDotInset * s) - size, tab.Y + UnreadDotInset * s, size, size);
    }
}
