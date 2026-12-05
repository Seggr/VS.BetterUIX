using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the BetterUIX sign / label / block name text dialog (vanilla <c>GuiDialogTextInput</c> and
/// <c>GuiDialogBlockEntityTextInput</c>); dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Field">The text area field (chrome); centred when the button row is wider.</param>
/// <param name="Editor">The editor inside the field: exactly vanilla's text box (the in-world wrap width).</param>
/// <param name="HasInk">An ink row is shown (the held pigment).</param>
/// <param name="InkSwatch">The ink colour swatch (empty without ink).</param>
/// <param name="InkText">The ink name text (empty without ink).</param>
/// <param name="Cancel">Cancel button (left).</param>
/// <param name="FontSize">Font size select (centre).</param>
/// <param name="Save">Save button (right).</param>
public readonly record struct UixTextInputDialogGeometry(
    float Width,
    float Height,
    UixRect Field,
    UixRect Editor,
    bool HasInk,
    UixRect InkSwatch,
    UixRect InkText,
    UixRect Cancel,
    UixRect FontSize,
    UixRect Save);

/// <summary>Geometry of the BetterUIX sign post dialog (vanilla <c>GuiDialogSignPost</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Labels">The eight direction labels (N, NE, E ... NW), left of their inputs.</param>
/// <param name="Inputs">The eight direction inputs (vanilla keys <c>text0</c>..<c>text7</c>).</param>
/// <param name="Cancel">Cancel button (left).</param>
/// <param name="Save">Save button (right).</param>
public readonly record struct UixSignPostDialogGeometry(
    float Width,
    float Height,
    IReadOnlyList<UixRect> Labels,
    IReadOnlyList<UixRect> Inputs,
    UixRect Cancel,
    UixRect Save);

/// <summary>
/// Geometry of the BetterUIX book dialogs (vanilla <c>GuiDialogReadonlyBook</c> / <c>GuiDialogEditableBook</c>);
/// dialog-relative, unscaled. Rects that a variant does not have are empty.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Title">Editable: the book title input (vanilla key <c>title</c>).</param>
/// <param name="Page">Read: the page well (panel); editable: the text area field.</param>
/// <param name="Text">The page text box: read = the rich text (vanilla key <c>text</c>), editable = the editor inside the field.</param>
/// <param name="Previous">Previous page button (empty when the book has one page and is read only).</param>
/// <param name="PageNumber">Page number text between the arrows (vanilla key <c>pageNum</c>).</param>
/// <param name="Next">Next page button.</param>
/// <param name="Close">Read: Close; editable: Cancel (left).</param>
/// <param name="Sign">Editable: Sign (centre).</param>
/// <param name="Action">Read: Transcribe (right, when possible); editable: Save (right).</param>
public readonly record struct UixBookDialogGeometry(
    float Width,
    float Height,
    UixRect Title,
    UixRect Page,
    UixRect Text,
    UixRect Previous,
    UixRect PageNumber,
    UixRect Next,
    UixRect Close,
    UixRect Sign,
    UixRect Action);

/// <summary>Geometry of the BetterUIX journal entry list (vanilla composer <c>loreList</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="Panel">The inset well around the list.</param>
/// <param name="Viewport">The scroll viewport inside the well (its right <see cref="UixScrollView.Gutter"/> holds the scrollbar).</param>
/// <param name="ListWidth">Width of the entry list inside the viewport (vanilla 285).</param>
public readonly record struct UixJournalListGeometry(float Width, float Height, UixRect Panel, UixRect Viewport, float ListWidth);

/// <summary>Geometry of the BetterUIX journal reading window (vanilla composer <c>loreItem</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="OffsetX">Left offset of the window (LeftMiddle alignment), right of the entry list.</param>
/// <param name="Page">The page rich text (vanilla key <c>page</c>, 630 x 450: the pagination size).</param>
/// <param name="Previous">Previous Page button.</param>
/// <param name="PageNumber">Page number text (vanilla key <c>currentpage</c>).</param>
/// <param name="Next">Next Page button.</param>
public readonly record struct UixJournalReaderGeometry(float Width, float Height, float OffsetX, UixRect Page, UixRect Previous, UixRect PageNumber,
    UixRect Next);

/// <summary>Geometry of the BetterUIX confirm dialog (vanilla <c>GuiDialogConfirm</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Text">The question text (500 wide, like vanilla).</param>
/// <param name="Cancel">Cancel button (left).</param>
/// <param name="Confirm">Confirm button (right).</param>
public readonly record struct UixConfirmDialogGeometry(float Width, float Height, UixRect Text, UixRect Cancel, UixRect Confirm);

/// <summary>
/// Pure geometry of the BetterUIX text dialogs (batch 5): sign / label / block name text, sign post, books, journal and
/// the confirm dialog. Text boxes whose size decides vanilla's line breaking or pagination keep vanilla's size exactly
/// (sign <c>MaxWidth + 4</c>, book page 400, journal page 630 x 450, confirm text 500); everything around them uses the
/// compact BetterUIX frame (<see cref="UixDialogShellLayout"/>). Sizes that depend on the theme or GUI scale (control
/// heights, line heights, field insets) are parameters. All values are unscaled GUI units relative to the dialog's
/// top-left corner; NaN, infinite or negative sizes count as 0.
/// </summary>
public static class UixTextDialogLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;

    // ---------- text input (sign / label / block name) ----------

    /// <summary>Vanilla's editor is <c>MaxWidth + 4</c> wide ...</summary>
    public const float EditorExtraWidth = 4f;

    /// <summary>... and <c>MaxHeight - 2</c> high.</summary>
    public const float EditorHeightTrim = 2f;

    /// <summary>Cancel / Save button width.</summary>
    public const float TextInputButtonWidth = 90f;

    /// <summary>Font size select width.</summary>
    public const float FontSizeWidth = 80f;

    /// <summary>Minimum content width: room for Cancel, the font size select and Save with gaps.</summary>
    public const float TextInputMinContentWidth = 290f;

    /// <summary>Gap between the field (or ink row) and the button row.</summary>
    public const float ButtonsGap = 12f;

    /// <summary>Gap between the field and the ink row.</summary>
    public const float InkGap = 8f;

    /// <summary>Ink swatch edge.</summary>
    public const float InkSwatchSize = 12f;

    /// <summary>Gap between the ink swatch and its text.</summary>
    public const float InkSwatchGap = 6f;

    /// <summary>Vanilla's font size choices (a sign's own size is appended when missing, see <see cref="FontSizes"/>).</summary>
    public static IReadOnlyList<string> VanillaFontSizes { get; } = Array.AsReadOnly(new[] { "14", "18", "20", "24", "28", "32", "36", "40" });

    /// <summary>The font size choices for a sign font size: vanilla's list, plus <paramref name="current"/> appended when missing.</summary>
    public static IReadOnlyList<string> FontSizes(string? current)
    {
        if (string.IsNullOrEmpty(current))
        {
            return VanillaFontSizes;
        }
        foreach (string size in VanillaFontSizes)
        {
            if (size == current)
            {
                return VanillaFontSizes;
            }
        }
        var list = new List<string>(VanillaFontSizes) { current };
        return list.AsReadOnly();
    }

    /// <summary>
    /// The sign text dialog: the vanilla editor box (<paramref name="maxWidth"/> + 4 x <paramref name="maxHeight"/> - 2, at
    /// least 1 x 1) inside a field with <paramref name="fieldInsets"/>, an optional ink row (<paramref name="inkLineHeight"/>
    /// &gt; 0) and Cancel / font size / Save. The field is centred in the content width.
    /// </summary>
    public static UixTextInputDialogGeometry TextInput(int maxWidth, int maxHeight, UixInsets fieldInsets, float controlHeight, float inkLineHeight)
    {
        float h = Size(controlHeight);
        float editorWidth = Math.Max(1f, Math.Clamp(maxWidth, 0, MaxBox) + EditorExtraWidth);
        float editorHeight = Math.Max(1f, Math.Clamp(maxHeight, 0, MaxBox) - EditorHeightTrim);
        float left = Size(fieldInsets.Left);
        float top = Size(fieldInsets.Top);
        float fieldWidth = editorWidth + left + Size(fieldInsets.Right);
        float fieldHeight = editorHeight + top + Size(fieldInsets.Bottom);
        float contentWidth = Math.Max(fieldWidth, TextInputMinContentWidth);

        var field = new UixRect(P + MathF.Floor((contentWidth - fieldWidth) / 2f), Top, fieldWidth, fieldHeight);
        var editor = new UixRect(field.X + left, field.Y + top, editorWidth, editorHeight);
        float y = field.Bottom;
        float ink = Size(inkLineHeight);
        bool hasInk = ink > 0f;
        UixRect swatch = default;
        UixRect inkText = default;
        if (hasInk)
        {
            y += InkGap;
            swatch = new UixRect(P, y + MathF.Floor((ink - InkSwatchSize) / 2f), InkSwatchSize, InkSwatchSize);
            inkText = new UixRect(P + InkSwatchSize + InkSwatchGap, y, contentWidth - InkSwatchSize - InkSwatchGap, ink);
            y += ink;
        }
        y += ButtonsGap;
        var cancel = new UixRect(P, y, TextInputButtonWidth, h);
        var fontSize = new UixRect(P + MathF.Floor((contentWidth - FontSizeWidth) / 2f), y, FontSizeWidth, h);
        var save = new UixRect(P + contentWidth - TextInputButtonWidth, y, TextInputButtonWidth, h);
        return new UixTextInputDialogGeometry(contentWidth + 2f * P, y + h + P, field, editor, hasInk, swatch, inkText, cancel, fontSize, save);
    }

    /// <summary>
    /// The ink colour of a vanilla <c>ColorUtil.ToRgba(a, r, g, b)</c> value (<c>a &lt;&lt; 24 | r &lt;&lt; 16 | g &lt;&lt; 8 | b</c>), opaque.
    /// </summary>
    public static UixColor InkColor(int rgba) => UixColor.FromBytes((byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

    // ---------- sign post ----------

    /// <summary>Vanilla's direction lang keys in input order (<c>text0</c> = North ... <c>text7</c> = Northwest).</summary>
    public static IReadOnlyList<string> SignPostDirectionKeys { get; } =
        Array.AsReadOnly(new[] { "North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest" });

    /// <summary>Direction input width (vanilla 250).</summary>
    public const float SignPostInputWidth = 250f;

    /// <summary>Gap between a direction label and its input.</summary>
    public const float SignPostLabelGap = 10f;

    /// <summary>Gap between direction rows.</summary>
    public const float SignPostRowGap = 6f;

    /// <summary>Gap between the last row and the buttons.</summary>
    public const float SignPostButtonsGap = 16f;

    /// <summary>Cancel / Save width (vanilla 100).</summary>
    public const float SignPostButtonWidth = 100f;

    /// <summary>Widest direction label used (longer names are ellipsized by the label).</summary>
    public const float SignPostMaxLabelWidth = 160f;

    /// <summary>
    /// The sign post dialog: eight rows of label (<paramref name="labelWidth"/>, clamped to
    /// <see cref="SignPostMaxLabelWidth"/>) and input (<paramref name="inputHeight"/> high), then Cancel / Save.
    /// </summary>
    public static UixSignPostDialogGeometry SignPost(float labelWidth, float inputHeight, float buttonHeight)
    {
        float lw = Math.Min(Size(labelWidth), SignPostMaxLabelWidth);
        float ih = Size(inputHeight);
        float bh = Size(buttonHeight);
        int count = SignPostDirectionKeys.Count;
        var labels = new UixRect[count];
        var inputs = new UixRect[count];
        float y = Top;
        for (int i = 0; i < count; i++)
        {
            labels[i] = new UixRect(P, y, lw, ih);
            inputs[i] = new UixRect(P + lw + SignPostLabelGap, y, SignPostInputWidth, ih);
            y += ih + (i < count - 1 ? SignPostRowGap : 0f);
        }
        float contentWidth = lw + SignPostLabelGap + SignPostInputWidth;
        y += SignPostButtonsGap;
        var cancel = new UixRect(P, y, SignPostButtonWidth, bh);
        var save = new UixRect(P + contentWidth - SignPostButtonWidth, y, SignPostButtonWidth, bh);
        return new UixSignPostDialogGeometry(contentWidth + 2f * P, y + bh + P, labels, inputs, cancel, save);
    }

    // ---------- books ----------

    /// <summary>Page text width (vanilla <c>maxWidth</c> 400: the pagination wrap width).</summary>
    public const float BookPageWidth = 400f;

    /// <summary>Horizontal padding of the read-only page text inside its well.</summary>
    public const float BookPagePaddingX = 12f;

    /// <summary>Vertical padding of the read-only page text inside its well.</summary>
    public const float BookPagePaddingY = 8f;

    /// <summary>Gap between the title input and the text field (editable).</summary>
    public const float BookTitleGap = 6f;

    /// <summary>Gap between the page and the page navigation row.</summary>
    public const float BookNavGap = 10f;

    /// <summary>Previous / next page button width (icon buttons).</summary>
    public const float BookNavButtonWidth = 48f;

    /// <summary>Gap between a page button and the page number.</summary>
    public const float BookNavTextGap = 10f;

    /// <summary>Close / Cancel / Sign width.</summary>
    public const float BookButtonWidth = 90f;

    /// <summary>Transcribe / Save width.</summary>
    public const float BookWideButtonWidth = 130f;

    /// <summary>
    /// Vanilla's page text height: <paramref name="maxLines"/> lines (two more for a paged read-only book, as vanilla) of
    /// <paramref name="lineHeight"/>, plus 1.
    /// </summary>
    public static float BookTextHeight(float lineHeight, int maxLines, bool extraLines)
        => (Math.Clamp(maxLines, 0, MaxBox) + (extraLines ? 2 : 0)) * Size(lineHeight) + 1f;

    /// <summary>
    /// Reading a book: the page rich text (<see cref="BookPageWidth"/> x <see cref="BookTextHeight"/>) in a padded well,
    /// the page row (arrows only when <paramref name="paged"/>, the page number always, like vanilla), Close and, when
    /// <paramref name="transcribe"/>, Transcribe.
    /// </summary>
    public static UixBookDialogGeometry ReadonlyBook(float lineHeight, int maxLines, bool paged, bool transcribe, float buttonHeight)
    {
        float h = Size(buttonHeight);
        float textHeight = BookTextHeight(lineHeight, maxLines, paged);
        float contentWidth = BookPageWidth + 2f * BookPagePaddingX;
        var page = new UixRect(P, Top, contentWidth, textHeight + 2f * BookPagePaddingY);
        var text = new UixRect(page.X + BookPagePaddingX, page.Y + BookPagePaddingY, BookPageWidth, textHeight);
        float y = page.Bottom + BookNavGap;
        (UixRect previous, UixRect number, UixRect next) = PageRow(y, contentWidth, h, paged);
        y += h + ButtonsGap;
        var close = new UixRect(P, y, BookButtonWidth, h);
        UixRect action = transcribe ? new UixRect(P + contentWidth - BookWideButtonWidth, y, BookWideButtonWidth, h) : default;
        return new UixBookDialogGeometry(contentWidth + 2f * P, y + h + P, default, page, text, previous, number, next, close, default, action);
    }

    /// <summary>
    /// Writing a book: title input, the text field around a <see cref="BookPageWidth"/> x <see cref="BookTextHeight"/>
    /// editor (<paramref name="fieldInsets"/>), the page row and Cancel / Sign / Save.
    /// </summary>
    public static UixBookDialogGeometry EditableBook(float lineHeight, int maxLines, UixInsets fieldInsets, float inputHeight, float buttonHeight)
    {
        float h = Size(buttonHeight);
        float textHeight = BookTextHeight(lineHeight, maxLines, false);
        float left = Size(fieldInsets.Left);
        float top = Size(fieldInsets.Top);
        float contentWidth = BookPageWidth + left + Size(fieldInsets.Right);
        var title = new UixRect(P, Top, contentWidth, Size(inputHeight));
        var field = new UixRect(P, title.Bottom + BookTitleGap, contentWidth, textHeight + top + Size(fieldInsets.Bottom));
        var editor = new UixRect(field.X + left, field.Y + top, BookPageWidth, textHeight);
        float y = field.Bottom + BookNavGap;
        (UixRect previous, UixRect number, UixRect next) = PageRow(y, contentWidth, h, true);
        y += h + ButtonsGap;
        var cancel = new UixRect(P, y, BookButtonWidth, h);
        var sign = new UixRect(P + MathF.Floor((contentWidth - BookButtonWidth) / 2f), y, BookButtonWidth, h);
        var save = new UixRect(P + contentWidth - BookWideButtonWidth, y, BookWideButtonWidth, h);
        return new UixBookDialogGeometry(contentWidth + 2f * P, y + h + P, title, field, editor, previous, number, next, cancel, sign, save);
    }

    private static (UixRect Previous, UixRect Number, UixRect Next) PageRow(float y, float contentWidth, float h, bool arrows)
    {
        float inner = BookNavButtonWidth + BookNavTextGap;
        UixRect previous = arrows ? new UixRect(P, y, BookNavButtonWidth, h) : default;
        UixRect next = arrows ? new UixRect(P + contentWidth - BookNavButtonWidth, y, BookNavButtonWidth, h) : default;
        var number = new UixRect(P + inner, y, Math.Max(0f, contentWidth - 2f * inner), h);
        return (previous, number, next);
    }

    // ---------- journal ----------

    /// <summary>Entry list width (vanilla 285).</summary>
    public const float JournalListWidth = 285f;

    /// <summary>Entry list viewport height (vanilla 500).</summary>
    public const float JournalListHeight = 500f;

    /// <summary>The list window's offset from the screen's left edge (vanilla LeftMiddle + 5).</summary>
    public const float JournalListOffsetX = 5f;

    /// <summary>Gap between the list window and the reading window.</summary>
    public const float JournalWindowGap = 10f;

    /// <summary>Page width (vanilla 630; pagination uses 629).</summary>
    public const float JournalPageWidth = 630f;

    /// <summary>Page height (vanilla 450: the pagination height).</summary>
    public const float JournalPageHeight = 450f;

    /// <summary>Gap between the page and the navigation row.</summary>
    public const float JournalNavGap = 12f;

    /// <summary>Previous Page / Next Page width.</summary>
    public const float JournalNavButtonWidth = 130f;

    /// <summary>Gap between a page button and the page number.</summary>
    public const float JournalNavTextGap = 10f;

    /// <summary>The entry list window: a well (inset padding) around the scroll viewport (list + scrollbar gutter).</summary>
    public static UixJournalListGeometry JournalList()
    {
        const float inset = UixDialogShellLayout.InsetPadding;
        var viewport = new UixRect(P + inset, Top + inset, JournalListWidth + UixScrollView.Gutter, JournalListHeight);
        var panel = new UixRect(P, Top, viewport.Width + 2f * inset, viewport.Height + 2f * inset);
        return new UixJournalListGeometry(panel.Width + 2f * P, panel.Bottom + P, panel, viewport, JournalListWidth);
    }

    /// <summary>The reading window, placed right of a list window <paramref name="listWidth"/> wide.</summary>
    public static UixJournalReaderGeometry JournalReader(float buttonHeight, float listWidth)
    {
        float h = Size(buttonHeight);
        var page = new UixRect(P, Top, JournalPageWidth, JournalPageHeight);
        float y = page.Bottom + JournalNavGap;
        var previous = new UixRect(P, y, JournalNavButtonWidth, h);
        var next = new UixRect(P + JournalPageWidth - JournalNavButtonWidth, y, JournalNavButtonWidth, h);
        float inner = JournalNavButtonWidth + JournalNavTextGap;
        var number = new UixRect(P + inner, y, JournalPageWidth - 2f * inner, h);
        float offsetX = JournalListOffsetX + Size(listWidth) + JournalWindowGap;
        return new UixJournalReaderGeometry(JournalPageWidth + 2f * P, y + h + P, offsetX, page, previous, number, next);
    }

    // ---------- confirm ----------

    /// <summary>Question text width (vanilla 500).</summary>
    public const float ConfirmTextWidth = 500f;

    /// <summary>Gap between the text and the buttons.</summary>
    public const float ConfirmButtonsGap = 20f;

    /// <summary>Cancel / Confirm width.</summary>
    public const float ConfirmButtonWidth = 100f;

    /// <summary>The confirm dialog: the question text (<paramref name="textHeight"/>, measured at 500 wide) and Cancel / Confirm.</summary>
    public static UixConfirmDialogGeometry Confirm(float textHeight, float buttonHeight)
    {
        float h = Size(buttonHeight);
        var text = new UixRect(P, Top, ConfirmTextWidth, Size(textHeight));
        float y = text.Bottom + ConfirmButtonsGap;
        var cancel = new UixRect(P, y, ConfirmButtonWidth, h);
        var confirm = new UixRect(P + ConfirmTextWidth - ConfirmButtonWidth, y, ConfirmButtonWidth, h);
        return new UixConfirmDialogGeometry(ConfirmTextWidth + 2f * P, y + h + P, text, cancel, confirm);
    }

    /// <summary>Largest text box / line count used (keeps absurd inputs finite).</summary>
    public const int MaxBox = 4096;

    private static float Size(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}
