using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

// BetterMods' windows of the second restyle (approved renders: docs/concepts/bettermods-windows): the license, install queue, log and
// progress windows and the notifications of the main menu, the config editor's row controls and the in-game dialogs' buttons. Paint
// only: the numbers describe where BetterMods puts things. Playground mirror: BM_WINDOW, BM_QUEUE, BM_TOAST and BM_SLIDER in
// js/mainmenu-bettermods-consts.js. The four questions without a popup id are in UixBetterModsQuestions.cs.

/// <summary><c>BM_WINDOW</c>: the header BetterUIX paints on the license, queue and log windows (unscaled).</summary>
public static class UixBetterModsWindowLayout
{
    /// <summary>Height of the license window's title row (<c>GuiScreenLicensePrompt.TitleHeight</c>).</summary>
    public const double LicenseTitleHeight = 40;

    /// <summary>Height of the queue, log and progress windows' title row.</summary>
    public const double TitleHeight = 34;

    /// <summary>Edge of the header's close X.</summary>
    public const double CloseSize = 24;

    /// <summary>Top of the close X in the title row.</summary>
    public const double CloseTop = 5;

    /// <summary>Least space between the end of a (cut) title and the close X.</summary>
    public const double CloseGap = 8;

    /// <summary>x of the close X in a window of <paramref name="contentWidth"/>: flush right.</summary>
    public static double CloseX(double contentWidth) => Math.Max(0, contentWidth - CloseSize);

    /// <summary>
    /// Width a title may use: the whole row, minus the icon and its gap (<paramref name="icon"/>) and the close X and its gap
    /// (<paramref name="close"/>).
    /// </summary>
    public static double TitleTextWidth(double contentWidth, bool icon, bool close)
        => Math.Max(0, contentWidth - (icon ? UixBetterModsPopupLayout.TitleIconSize + UixBetterModsPopupLayout.TitleIconGap : 0)
            - (close ? CloseSize + CloseGap : 0));

    /// <summary>Offset that centres a line of <paramref name="lineHeight"/> in a row of <paramref name="rowHeight"/> (never negative).</summary>
    public static double CentreOffset(double rowHeight, double lineHeight) => Math.Max(0, (rowHeight - lineHeight) / 2);
}

/// <summary><c>BM_QUEUE</c>: the geometry of BetterMods' queue card (<c>GuiElementQueueCard</c>), unscaled.</summary>
public static class UixBetterModsQueueCardLayout
{
    public const double Height = 68;
    public const double Pad = 5;
    public const double Logo = 58;
    public const double TextGap = 8;
    public const double TitleTop = 5;
    public const double SublineTop = 27;
    public const double StatusTop = 45;
    public const double Box = 25;
    public const double BoxRightPad = 12;
    public const double BoxGap = 10;

    /// <summary>Opacity of a card that is not ticked (everything but its checkbox).</summary>
    public const double DimAlpha = 0.45;

    /// <summary>Least width of the text column.</summary>
    public const double MinTextWidth = 20;

    /// <summary>Text alpha of the status line.</summary>
    public const float StatusAlpha = 0.8f;

    /// <summary>Left edge of the text column.</summary>
    public const double TextLeft = Pad + Logo + TextGap;

    /// <summary>Left edge of the checkbox in a card of <paramref name="width"/>.</summary>
    public static double BoxLeft(double width) => width - BoxRightPad - Box;

    /// <summary>Width of the text column in a card of <paramref name="width"/>, with or without a checkbox.</summary>
    public static double TextWidth(double width, bool checkbox)
        => Math.Max(MinTextWidth, (checkbox ? BoxLeft(width) - BoxGap : width - Pad) - TextLeft);
}

/// <summary><c>BM_TOAST</c>: the geometry of BetterMods' notifications (<c>BetterModsToast</c>), unscaled.</summary>
public static class UixBetterModsToastLayout
{
    public const double Width = 380;
    public const double Pad = 10;
    public const double Accent = 5;
    public const double Close = 14;

    /// <summary>Distance of the close mark from half the padding.</summary>
    public const double CloseInset = 2;
    public const double DetailGap = 3;
    public const double MinTextWidth = 60;

    /// <summary>Left / top inset of the accent bar in device px (BetterMods does not scale it).</summary>
    public const double AccentInsetPx = 3;

    /// <summary>Corner radius of the accent bar.</summary>
    public const float AccentRadius = 2;

    /// <summary>Left edge of the text.</summary>
    public const double TextLeft = Accent + Pad;

    /// <summary>
    /// Width of the text block in px, for a toast of <paramref name="widthPx"/> at <paramref name="scale"/>, exactly as BetterMods wraps
    /// it (the texture keeps BetterMods' height, so the lines must break in the same places).
    /// </summary>
    public static double TextWidth(double widthPx, double scale, bool closable)
        => Math.Max(MinTextWidth * scale, widthPx - (TextLeft + Pad) * scale - (closable ? (Close + Pad / 2) * scale : 0));

    /// <summary>The close mark's box in px (BetterMods' <c>CloseBox</c>).</summary>
    public static UixRect CloseBox(double widthPx, double scale)
    {
        double size = Close * scale;
        double inset = (Pad / 2 + CloseInset) * scale;
        return new UixRect((float)(widthPx - inset - size), (float)inset, (float)size, (float)size);
    }
}

/// <summary>One frame of the tall slider, in px from the slider's top left corner.</summary>
public readonly record struct UixTallSliderGeometry(UixRect Track, UixRect Fill, UixRect Thumb);

/// <summary>
/// <c>BM_SLIDER</c>: the tall slider of BetterMods' config editor rows - a bar as high as vanilla's well, so the value fits on it. The
/// horizontal positions are vanilla's (<c>GuiElementSlider</c>), so a click still lands on the value it shows.
/// </summary>
public static class UixTallSliderLayout
{
    /// <summary>Vanilla's padding around the bar (unscaled).</summary>
    public const double Padding = 4;

    /// <summary>Vanilla's handle width (unscaled): half of it is missing from the value range.</summary>
    public const double HandleWidth = 15;

    /// <summary>Diameter of the thumb (unscaled).</summary>
    public const double Thumb = 22;

    /// <summary>Where the value starts when it is on the bar (unscaled, from the slider's left edge).</summary>
    public const double ValueStart = 9;

    /// <summary>Width added to the value's box, so that it leaves the bar before the thumb touches it (unscaled).</summary>
    public const double ValueClearance = 8;

    /// <summary>Vanilla's padding around the value text (unscaled).</summary>
    public const double ValuePadding = 7;

    /// <summary>Vanilla puts the value on the bar when the handle is this many px past its box.</summary>
    public const double ValueRoomPx = 10;

    /// <summary>
    /// Bar, fill and thumb of a slider of <paramref name="width"/> x <paramref name="height"/> px; <paramref name="scale"/> = px per
    /// unscaled length.
    /// </summary>
    public static UixTallSliderGeometry Compute(double width, double height, double value, double min, double max, double scale)
    {
        double pad = Padding * scale;
        double at = HandlePosition(width, value, min, max, scale);
        double bar = Math.Max(0, height - 2 * pad);
        double thumb = Thumb * scale;
        return new UixTallSliderGeometry(
            Rect(pad, pad, Math.Max(0, width - 2 * pad), bar),
            Rect(pad, pad, at, bar),
            Rect(pad + at - thumb / 2, (height - thumb) / 2, thumb, thumb));
    }

    /// <summary>Vanilla's handle position in px (0 at the least value); an empty range counts as the least value.</summary>
    public static double HandlePosition(double width, double value, double min, double max, double scale)
    {
        double range = Math.Max(0, width - 2 * Padding * scale - HandleWidth * scale / 2);
        return max > min ? range * Math.Clamp((value - min) / (max - min), 0, 1) : 0;
    }

    /// <summary>Whether vanilla draws the value on the bar (else right of the handle).</summary>
    public static bool ValueOnBar(double handlePositionPx, double boxWidthPx) => handlePositionPx - ValueRoomPx >= boxWidthPx;

    /// <summary>
    /// How far the value is moved in its widened box (unscaled; vanilla centres it there): to <see cref="ValueStart"/> on the bar, to
    /// vanilla's own place right of the handle.
    /// </summary>
    public static double ValueShift(bool onBar) => (onBar ? ValueStart - ValuePadding : 0) - ValueClearance / 2;

    /// <summary>Whether a value <paramref name="textWidthPx"/> wide goes on the bar: <see cref="ValueOnBar"/> with vanilla's widened box.</summary>
    public static bool TextOnBar(double handlePositionPx, double textWidthPx, double scale)
        => ValueOnBar(handlePositionPx, textWidthPx + ValueClearance * scale);

    /// <summary>Where the value starts, in px from the slider's left edge: on the bar, or vanilla's place right of the handle.</summary>
    public static double TextX(double handlePositionPx, bool onBar, double scale)
        => onBar ? ValueStart * scale : (Padding + HandleWidth / 2 + ValuePadding) * scale + handlePositionPx + ValueRoomPx;

    private static UixRect Rect(double x, double y, double w, double h) => new((float)x, (float)y, (float)w, (float)h);
}

/// <summary>What an element of BetterMods' config editor list is, for <see cref="UixBetterModsEditorRows"/>.</summary>
public enum UixBetterModsRowElement
{
    /// <summary>Anything else (labels, notes, Reset).</summary>
    Other,

    /// <summary>A text or number field.</summary>
    Field,

    /// <summary>A switch, slider or drop-down.</summary>
    Control,

    /// <summary>A text in the game's error colour.</summary>
    Error,
}

/// <summary>Reading BetterMods' config editor list, whose elements have no keys. Pure.</summary>
public static class UixBetterModsEditorRows
{
    /// <summary>
    /// Indexes of the fields an error text belongs to: the last field before the error, unless another control came in between
    /// (<c>ConfigEditor.FillRows</c> adds a row's label, control, Reset, notes and then its error).
    /// </summary>
    public static IReadOnlyList<int> InvalidFields(IReadOnlyList<UixBetterModsRowElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        var invalid = new List<int>();
        int field = -1;
        for (int i = 0; i < elements.Count; i++)
        {
            switch (elements[i])
            {
                case UixBetterModsRowElement.Field:
                    field = i;
                    break;
                case UixBetterModsRowElement.Control:
                    field = -1;
                    break;
                case UixBetterModsRowElement.Error when field >= 0:
                    invalid.Add(field);
                    field = -1;
                    break;
            }
        }
        return invalid;
    }
}

/// <summary>Where BetterMods placed a text button: its side, its row, and its offset from that side (negative = pushed in from the right).</summary>
public readonly record struct UixBetterModsButtonPlace(string Key, bool Right, double Y, double Offset);

/// <summary>Telling BetterMods' unkeyed buttons apart by where they are. Pure.</summary>
public static class UixBetterModsButtons
{
    private const double SameRow = 0.5;

    /// <summary>
    /// Whether the license window looks as expected: the button <paramref name="acceptKey"/> on the right of the last button row, and a
    /// button (Decline) on the left of the same row.
    /// </summary>
    public static bool IsLicense(IReadOnlyList<UixBetterModsButtonPlace> buttons, string acceptKey)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        double accept = double.NaN;
        foreach (UixBetterModsButtonPlace b in buttons)
        {
            if (b.Key == acceptKey && b.Right)
            {
                accept = b.Y;
            }
        }
        bool decline = false;
        foreach (UixBetterModsButtonPlace b in buttons)
        {
            if (!(b.Y <= accept + SameRow))
            {
                return false; // no Accept on the right, or a button below it
            }
            decline |= !b.Right && b.Y >= accept - SameRow;
        }
        return decline;
    }

    /// <summary>
    /// The key of "Open" in the "Open mod page" dialog: three buttons in one row, one of them left (Cancel) and two right, of which Open
    /// is the one flush right (the other is pushed in). Null when it does not look like that.
    /// </summary>
    public static string? OpenPage(IReadOnlyList<UixBetterModsButtonPlace> buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        if (buttons.Count != 3)
        {
            return null;
        }
        string? open = null;
        int left = 0;
        int pushed = 0;
        foreach (UixBetterModsButtonPlace b in buttons)
        {
            if (Math.Abs(b.Y - buttons[0].Y) > SameRow)
            {
                return null;
            }
            if (!b.Right)
            {
                left++;
            }
            else if (b.Offset < 0)
            {
                pushed++;
            }
            else
            {
                open = b.Key;
            }
        }
        return left == 1 && pushed == 1 ? open : null;
    }
}
