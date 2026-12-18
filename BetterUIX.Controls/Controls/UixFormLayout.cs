using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// GL- and Cairo-free layout of a labelled toggle (checkbox, radio, switch), in unscaled pixels. The
/// control sits at the left, vertically centred on the label's first line (CSS
/// <c>margin-top: (1lh - size) / 2</c>); the label and the optional description stack to its right.
/// </summary>
public static class UixToggleLayout
{
    /// <summary>Top of the control part: centred on the first text line, never above the row top.</summary>
    public static float ControlTop(float controlHeight, float firstLineHeight)
        => Math.Max(0f, (firstLineHeight - controlHeight) * 0.5f);

    /// <summary>Left edge of the label text: after the control and the gap (just the control width without text).</summary>
    public static float TextLeft(float controlWidth, float gap, bool hasText)
        => hasText ? controlWidth + gap : controlWidth;

    /// <summary>Height of the text block: label plus description directly beneath it.</summary>
    public static float TextHeight(float labelHeight, float descriptionHeight)
        => Math.Max(0f, labelHeight) + Math.Max(0f, descriptionHeight);

    /// <summary>Row height: the taller of the (centred) control and the text block.</summary>
    public static float RowHeight(float controlHeight, float firstLineHeight, float labelHeight, float descriptionHeight)
    {
        float control = labelHeight > 0f
            ? ControlTop(controlHeight, firstLineHeight) + controlHeight
            : controlHeight;
        return MathF.Ceiling(Math.Max(control, TextHeight(labelHeight, descriptionHeight)));
    }

    /// <summary>Content-driven width: control, gap and the wider of label / description.</summary>
    public static float AutoWidth(float controlWidth, float gap, float textWidth)
        => textWidth > 0f ? MathF.Ceiling(controlWidth + gap + textWidth) : controlWidth;

    /// <summary>Switch thumb left offset inside the track for an on-progress 0..1 (overshoot allowed).</summary>
    public static float SwitchThumbX(float progress)
        => UixFormMetrics.SwitchThumbInset + UixFormMetrics.SwitchTravel * progress;
}

/// <summary>Insets of an inner element from its field's edges, unscaled pixels.</summary>
public readonly record struct UixInsets(float Left, float Top, float Right, float Bottom)
{
    public static UixInsets Horizontal(float left, float right) => new(left, 0f, right, 0f);
}

/// <summary>
/// GL- and Cairo-free layout of the text-entry controls (text input, search, number, text area), in
/// unscaled pixels. The Uix chrome draws the whole field; a vanilla editor
/// (<c>GuiElementTextInput</c> / <c>GuiElementTextArea</c>) handles caret and keyboard inside an inner
/// rectangle. Vanilla editors draw their text <see cref="EditorTextInsetPx"/> RENDER pixels in from their
/// own left edge and ignore bounds padding for the caret, so the editor bounds are inset instead of
/// padded. Methods take that inset in unscaled pixels (<see cref="TextInset"/>).
/// </summary>
public static class UixInputLayout
{
    /// <summary>Vanilla editors draw text this many RENDER pixels right of their left edge (not GUI-scaled).</summary>
    public const float EditorTextInsetPx = 3f;

    /// <summary>The vanilla text inset in unscaled pixels at <paramref name="guiScale"/>.</summary>
    public static float TextInset(float guiScale) => EditorTextInsetPx / UixPixel.SafeScale(guiScale);

    /// <summary>Extra width kept right of the text in a centred number editor, room for the caret.</summary>
    public const float CaretSlack = 6f;

    /// <summary>Editor insets of a plain text input: text starts at the field padding.</summary>
    public static UixInsets TextInput(float paddingX, float textInset)
        => UixInsets.Horizontal(Math.Max(0f, paddingX - textInset), paddingX);

    /// <summary>
    /// Editor insets of a search field: leading icon at the padding, the text after the icon and the
    /// icon gap; the trailing clear action (size + margin) is always reserved.
    /// </summary>
    public static UixInsets Search(
        float paddingX, float iconSize, float iconGap, float actionSize, float actionMargin, float textInset)
        => UixInsets.Horizontal(
            Math.Max(0f, paddingX + iconSize + iconGap - textInset),
            actionSize + actionMargin);

    /// <summary>
    /// Editor insets of a search field with <paramref name="trailingActions"/> square actions at its right end (the clear button and,
    /// with a trailing action icon (<c>UixSearchInput</c> action), that icon): leading icon as in
    /// <see cref="Search(float, float, float, float, float, float)"/>, and every action slot (<see cref="TrailingAction(float, float, float, float, int)"/>:
    /// size + margin each) reserved on the right, so the text never runs under an action. Fewer than one action counts as one (the clear
    /// button is always reserved).
    /// </summary>
    public static UixInsets Search(
        float paddingX, float iconSize, float iconGap, float actionSize, float actionMargin, float textInset, int trailingActions)
        => UixInsets.Horizontal(
            Math.Max(0f, paddingX + iconSize + iconGap - textInset),
            Math.Max(1, trailingActions) * (actionSize + actionMargin));

    /// <summary>Editor insets of a text area: padding on all sides (text starts at the horizontal padding).</summary>
    public static UixInsets TextArea(float paddingX, float paddingY, float textInset)
        => new(Math.Max(0f, paddingX - textInset), paddingY, paddingX, paddingY);

    /// <summary>
    /// A number editor centred in the middle area between the steppers: returns the editor's left offset
    /// and width (relative to the field) so text of <paramref name="textWidth"/> appears centred. The
    /// editor never leaves the middle area and is at least <paramref name="minWidth"/> wide.
    /// </summary>
    public static (float Left, float Width) CenteredEditor(
        float middleLeft, float middleWidth, float textWidth, float textInset, float minWidth = 8f)
    {
        float available = Math.Max(0f, middleWidth);
        float width = Math.Clamp(textWidth + textInset + CaretSlack, Math.Min(minWidth, available), available);
        float left = middleLeft + (available - Math.Max(0f, textWidth)) * 0.5f - textInset;
        left = Math.Clamp(left, middleLeft, middleLeft + available - width);
        return (left, width);
    }

    /// <summary>
    /// Right-aligned square action (e.g. the search clear button) inside a field of the given size:
    /// returns its left / top offset.
    /// </summary>
    public static (float Left, float Top) TrailingAction(float fieldWidth, float fieldHeight, float actionSize, float margin)
        => (fieldWidth - margin - actionSize, (fieldHeight - actionSize) * 0.5f);

    /// <summary>
    /// The <paramref name="slot"/>-th square action from the field's right end (slot 0 = <see cref="TrailingAction(float, float, float, float)"/>;
    /// each further slot one action size + margin to the left, like the playground's <c>.uix-input-group__action</c> buttons with their
    /// right margin): returns its left / top offset. A negative slot counts as 0.
    /// </summary>
    public static (float Left, float Top) TrailingAction(float fieldWidth, float fieldHeight, float actionSize, float margin, int slot)
        => (fieldWidth - (Math.Max(0, slot) + 1) * (margin + actionSize), (fieldHeight - actionSize) * 0.5f);

    /// <summary>Top of the helper / error line below a field of <paramref name="fieldHeight"/>.</summary>
    public static float HelperTop(float fieldHeight, float gap) => fieldHeight + gap;

    /// <summary>Space a helper / error line takes below the field: gap plus one line.</summary>
    public static float HelperBlockHeight(float gap, float lineHeight) => gap + Math.Max(0f, lineHeight);

    /// <summary>
    /// Maximum number of lines a text area editor of <paramref name="editorHeight"/> render pixels can
    /// show with <paramref name="lineHeight"/> render pixels per line (at least 1).
    /// </summary>
    public static int MaxVisibleLines(double editorHeight, double lineHeight)
        => lineHeight <= 0 ? 1 : Math.Max(1, (int)Math.Floor(editorHeight / lineHeight));
}
