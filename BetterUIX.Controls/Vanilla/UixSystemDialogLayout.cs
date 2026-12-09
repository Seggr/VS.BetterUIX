using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Geometry of the BetterUIX first launch info (vanilla <c>GuiDialogFirstlaunchInfo</c>, no title bar); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Text">The intro rich text (VTML).</param>
/// <param name="Never">"Close &amp; never show again." (left).</param>
/// <param name="Close">Close (right).</param>
public readonly record struct UixFirstLaunchGeometry(float Width, float Height, UixRect Text, UixRect Never, UixRect Close);

/// <summary>Geometry of the BetterUIX story generation failed dialog (vanilla <c>GuiDialogStoryGenFailed</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Well">The text well (panel).</param>
/// <param name="Text">The rich text clip inside the well (vanilla key <c>storygenfailed</c> scrolls inside).</param>
/// <param name="Scrollbar">The scrollbar (vanilla key <c>scrollbar</c>).</param>
public readonly record struct UixStoryGenFailedGeometry(float Width, float Height, UixRect Well, UixRect Text, UixRect Scrollbar);

/// <summary>Geometry of the BetterUIX confirm remapping dialog (vanilla <c>GuiDialogConfirmRemapping</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Text">The question (rich text).</param>
/// <param name="Switch">The backup switch (vanilla <c>GuiElementSwitch</c>, key <c>switch</c>).</param>
/// <param name="SwitchLabel">The switch label.</param>
/// <param name="Remind">"Remind me later" (left).</param>
/// <param name="Ignore">"No, Ignore" (right, before Apply).</param>
/// <param name="Apply">"Ok, Apply now" (right).</param>
public readonly record struct UixConfirmRemappingGeometry(float Width, float Height, UixRect Text, UixRect Switch, UixRect SwitchLabel, UixRect Remind,
    UixRect Ignore, UixRect Apply);

/// <summary>Geometry of the BetterUIX log viewer (vanilla <c>GuiDialogLogViewer</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Heading">The heading line.</param>
/// <param name="Well">The log well (panel).</param>
/// <param name="Text">The log text clip inside the well (vanilla key <c>text</c> scrolls inside).</param>
/// <param name="Scrollbar">The scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Close">Close (right).</param>
public readonly record struct UixLogViewerGeometry(float Width, float Height, UixRect Heading, UixRect Well, UixRect Text, UixRect Scrollbar, UixRect Close);

/// <summary>Geometry of the BetterUIX "host not responding" HUD (vanilla <c>HudDisconnected</c>, no title bar); dialog-relative, unscaled.</summary>
/// <param name="Width">Panel width (vanilla 380).</param>
/// <param name="Height">Panel height.</param>
/// <param name="Text">The message.</param>
/// <param name="Signal">The connection quality glyph box.</param>
/// <param name="Counter">The seconds counter (vanilla key <c>countertext</c>).</param>
public readonly record struct UixDisconnectedGeometry(float Width, float Height, UixRect Text, UixRect Signal, UixRect Counter);

/// <summary>
/// Layout constants and formulas of the minor system dialogs (batch 6c, <c>ReplaceSystemDialogs</c>; mirrored in the playground's
/// <c>SYSTEM_DIALOGS</c> block). Every dialog sits on the compact shell (<see cref="UixDialogShellLayout"/>).
/// </summary>
public static class UixSystemDialogLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Ip = UixDialogShellLayout.InsetPadding;

    /// <summary>First launch intro text width (vanilla 400).</summary>
    public const float FirstLaunchTextWidth = 400f;

    /// <summary>Story generation failed text box (vanilla 600 x 500).</summary>
    public const float StoryTextWidth = 600f;

    /// <summary>Story generation failed text box height.</summary>
    public const float StoryTextHeight = 500f;

    /// <summary>Confirm remapping text width (vanilla 500).</summary>
    public const float RemapTextWidth = 500f;

    /// <summary>Vanilla switch size (<c>AddSwitch(..., 25)</c>).</summary>
    public const float SwitchSize = 25f;

    /// <summary>Gap between the switch and its label.</summary>
    public const float SwitchLabelGap = UixGapRoles.SwitchLabel; // 8 (D18, was 10)

    /// <summary>Log viewer text box (vanilla 900 x 300).</summary>
    public const float LogTextWidth = 900f;

    /// <summary>Log viewer text box height.</summary>
    public const float LogTextHeight = 300f;

    /// <summary>Gap between a heading line and the well under it.</summary>
    public const float HeadingGap = 6f;

    /// <summary>Gap between stacked sections (text, switch row).</summary>
    public const float SectionGap = UixGapRoles.CompactSection;

    /// <summary>Gap above a footer button row.</summary>
    public const float FooterGap = UixGapRoles.StandardFooter; // compact role is 10 (D18): open point, kept at 16

    /// <summary>Gap between two footer buttons.</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Minimum footer button width.</summary>
    public const float MinButtonWidth = 100f;

    /// <summary>Extra horizontal inset of a text inside its well (beyond the shell inset padding).</summary>
    public const float TextInsetX = 4f;

    /// <summary>Well scrollbar gap.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Well scrollbar width.</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Disconnected panel width (vanilla 380).</summary>
    public const float DisconnectedWidth = 380f;

    /// <summary>Right column of the disconnected panel (glyph and counter).</summary>
    public const float SignalColumnWidth = 40f;

    /// <summary>Connection glyph edge (vanilla 25).</summary>
    public const float SignalSize = 25f;

    /// <summary>Gap between the glyph and the counter.</summary>
    public const float SignalCounterGap = 4f;

    /// <summary>Bars of the connection glyph.</summary>
    public const int SignalBarCount = 4;

    /// <summary>Lit bars (danger tone) while the host does not respond.</summary>
    public const int SignalLitBars = 1;

    /// <summary>Glyph design grid (the bar numbers below are in this grid, scaled to the glyph box).</summary>
    public const float SignalGrid = 25f;

    /// <summary>Bar width in the design grid.</summary>
    public const float SignalBarWidth = 4f;

    /// <summary>Bar pitch in the design grid.</summary>
    public const float SignalBarStep = 6f;

    /// <summary>Shortest bar height in the design grid.</summary>
    public const float SignalBarBase = 6f;

    /// <summary>Height added per bar in the design grid.</summary>
    public const float SignalBarRise = 5f;

    /// <summary>A footer button width: the measured auto width, at least <see cref="MinButtonWidth"/>, whole pixels.</summary>
    public static float ButtonWidth(double measured) => Math.Max(MinButtonWidth, double.IsFinite(measured) ? (float)Math.Ceiling(measured) : 0f);

    /// <summary>First launch info: the intro text (<paramref name="textHeight"/> at 400 wide) and the button row under it (no title bar).</summary>
    public static UixFirstLaunchGeometry FirstLaunch(float textHeight, float controlHeight, float neverWidth, float closeWidth)
    {
        float ch = Size(controlHeight);
        float nw = Size(neverWidth);
        float cw = Size(closeWidth);
        float content = Math.Max(FirstLaunchTextWidth, nw + ButtonGap + cw);
        var text = new UixRect(P, P, content, Size(textHeight));
        float y = text.Bottom + SectionGap;
        return new UixFirstLaunchGeometry(content + 2f * P, y + ch + P, text, new UixRect(P, y, nw, ch), new UixRect(P + content - cw, y, cw, ch));
    }

    /// <summary>Story generation failed: the scrolling text well (600 x 500 text) and its scrollbar; vanilla has no buttons.</summary>
    public static UixStoryGenFailedGeometry StoryGenFailed()
    {
        var well = new UixRect(P, Top, StoryTextWidth + 2f * Ip, StoryTextHeight + 2f * Ip);
        var text = new UixRect(well.X + Ip + TextInsetX, well.Y + Ip, StoryTextWidth - 2f * TextInsetX, StoryTextHeight);
        var scrollbar = new UixRect(well.Right + ScrollbarGap, Top, ScrollbarWidth, well.Height);
        return new UixStoryGenFailedGeometry(scrollbar.Right + P, well.Bottom + P, well, text, scrollbar);
    }

    /// <summary>
    /// Confirm remapping: the question (<paramref name="textHeight"/> at 500 wide), the backup switch row (label
    /// <paramref name="labelHeight"/> wraps right of the switch) and Remind me later | No, Ignore + Ok, Apply now.
    /// </summary>
    public static UixConfirmRemappingGeometry ConfirmRemapping(float textHeight, float labelHeight, float controlHeight, float remindWidth,
        float ignoreWidth, float applyWidth)
    {
        float ch = Size(controlHeight);
        float rw = Size(remindWidth);
        float iw = Size(ignoreWidth);
        float aw = Size(applyWidth);
        float content = Math.Max(RemapTextWidth, rw + ButtonGap + iw + ButtonGap + aw);
        var text = new UixRect(P, Top, content, Size(textHeight));
        float rowY = text.Bottom + SectionGap;
        float lh = Size(labelHeight);
        float row = Math.Max(SwitchSize, lh);
        var sw = new UixRect(P, rowY + UixPixel.CenterUnscaled(row, SwitchSize), SwitchSize, SwitchSize);
        float labelX = sw.Right + SwitchLabelGap;
        var label = new UixRect(labelX, rowY + UixPixel.CenterUnscaled(row, lh), P + content - labelX, lh);
        float y = rowY + row + FooterGap;
        var apply = new UixRect(P + content - aw, y, aw, ch);
        var ignore = new UixRect(apply.X - ButtonGap - iw, y, iw, ch);
        return new UixConfirmRemappingGeometry(content + 2f * P, y + ch + P, text, sw, label, new UixRect(P, y, rw, ch), ignore, apply);
    }

    /// <summary>Log viewer: heading, the 900 x 300 log well with its scrollbar, Close at the right.</summary>
    public static UixLogViewerGeometry LogViewer(float headingHeight, float controlHeight, float closeWidth)
        => LogViewer(headingHeight, controlHeight, closeWidth, LogTextWidth);

    /// <summary>
    /// The log viewer at most <paramref name="maxWidth"/> wide (the showcase preview, TODO-0177): the log well narrows (never below a
    /// third of <see cref="LogTextWidth"/>, never wider than it); everything else as <see cref="LogViewer(float, float, float)"/>.
    /// NaN / infinity = the full width.
    /// </summary>
    public static UixLogViewerGeometry LogViewerFitted(float headingHeight, float controlHeight, float closeWidth, float maxWidth)
    {
        float chrome = 2f * P + 2f * Ip + ScrollbarGap + ScrollbarWidth;
        float textWidth = float.IsFinite(maxWidth) ? Math.Clamp(maxWidth - chrome, LogTextWidth / 3f, LogTextWidth) : LogTextWidth;
        return LogViewer(headingHeight, controlHeight, closeWidth, textWidth);
    }

    private static UixLogViewerGeometry LogViewer(float headingHeight, float controlHeight, float closeWidth, float textWidth)
    {
        float ch = Size(controlHeight);
        float cw = Size(closeWidth);
        float hh = Size(headingHeight);
        var heading = new UixRect(P, Top, textWidth + 2f * Ip, hh);
        var well = new UixRect(P, heading.Bottom + HeadingGap, textWidth + 2f * Ip, LogTextHeight);
        var text = new UixRect(well.X + Ip + TextInsetX, well.Y + Ip, textWidth - 2f * TextInsetX, LogTextHeight - 2f * Ip);
        var scrollbar = new UixRect(well.Right + ScrollbarGap, well.Y, ScrollbarWidth, well.Height);
        float y = well.Bottom + FooterGap;
        var close = new UixRect(scrollbar.Right - cw, y, cw, ch);
        return new UixLogViewerGeometry(scrollbar.Right + P, y + ch + P, heading, well, text, scrollbar, close);
    }

    /// <summary>
    /// "Host not responding": the message (<paramref name="textHeight"/> wrapped at <see cref="DisconnectedTextWidth"/>) left, the glyph
    /// and the counter line (<paramref name="lineHeight"/>) in the right column (no title bar).
    /// </summary>
    public static UixDisconnectedGeometry Disconnected(float textHeight, float lineHeight)
    {
        float th = Size(textHeight);
        float lh = Size(lineHeight);
        float column = DisconnectedWidth - P - SignalColumnWidth;
        var text = new UixRect(P, P, DisconnectedTextWidth, th);
        var signal = new UixRect(column + UixPixel.CenterUnscaled(SignalColumnWidth, SignalSize), P, SignalSize, SignalSize);
        var counter = new UixRect(column, signal.Bottom + SignalCounterGap, SignalColumnWidth, lh);
        float height = Math.Max(text.Bottom, counter.Bottom) + P;
        return new UixDisconnectedGeometry(DisconnectedWidth, height, text, signal, counter);
    }

    /// <summary>Wrap width of the disconnected message (panel minus padding, the right column and a gap).</summary>
    public static float DisconnectedTextWidth => DisconnectedWidth - 2f * P - SignalColumnWidth - SectionGap;

    /// <summary>The connection glyph's bars inside <paramref name="box"/> (same units), left to right, rising, bottoms aligned.</summary>
    public static UixRect[] SignalBars(UixRect box)
    {
        float s = Size(box.Width) / SignalGrid;
        var bars = new UixRect[SignalBarCount];
        for (int i = 0; i < SignalBarCount; i++)
        {
            float h = SignalBarBase + i * SignalBarRise;
            bars[i] = new UixRect(box.X + (1f + i * SignalBarStep) * s, box.Y + (SignalGrid - 1f - h) * s, SignalBarWidth * s, h * s);
        }
        return bars;
    }

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
