using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Geometry of the BetterUIX NPC dialogue window (vanilla <c>GuiDialogueDialog</c>, batch 6c); dialog-relative, unscaled. Left: the
/// portrait column (live NPC model well, name, profession, Goodbye at the bottom). Right: the transcript well (vanilla rich text
/// <c>dialogueText</c>, scrolled by <c>scrollbar</c>) and below it the numbered answer buttons.
/// </summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Portrait">The model well (the NPC is rendered inside, scissored).</param>
/// <param name="Name">The NPC name line (empty when there is no name).</param>
/// <param name="Profession">The profession line (empty when there is none).</param>
/// <param name="Transcript">The transcript well (panel).</param>
/// <param name="Text">The rich text inside the transcript well (its clip; the text scrolls inside).</param>
/// <param name="Scrollbar">The transcript scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Answers">One rect per answer button, top to bottom.</param>
/// <param name="Goodbye">The Goodbye button (bottom of the portrait column).</param>
public readonly record struct UixNpcDialogueGeometry(
    float Width,
    float Height,
    UixRect Portrait,
    UixRect Name,
    UixRect Profession,
    UixRect Transcript,
    UixRect Text,
    UixRect Scrollbar,
    IReadOnlyList<UixRect> Answers,
    UixRect Goodbye);

/// <summary>
/// Where <c>IRenderAPI.RenderEntityToGui</c> must draw an entity so that its upper body fills a portrait box (same units as the box,
/// normally render pixels): <paramref name="PosX"/> / <paramref name="PosY"/> are the renderer's origin arguments, <paramref name="Size"/>
/// its size argument (the model is drawn centred at PosX + Size, feet at PosY + 2 Size).
/// </summary>
public readonly record struct UixEntityPortrait(float PosX, float PosY, float Size);

/// <summary>Layout constants and formulas of the NPC dialogue (mirrored in the playground's <c>NPC_DIALOGUE</c> block).</summary>
public static class UixNpcDialogueLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;

    /// <summary>Portrait column width: the design width, the minimum of a column widened for its Goodbye button (<see cref="PortraitColumnWidth"/>).</summary>
    public const float PortraitWidth = 160f;

    /// <summary>The portrait column never gets wider than this for its Goodbye button (a longer label is ellipsized, the last resort).</summary>
    public const float PortraitMaxWidth = 220f;

    /// <summary>Model well height.</summary>
    public const float PortraitHeight = 200f;

    /// <summary>Gap between the portrait column and the transcript.</summary>
    public const float ColumnGap = 12f;

    /// <summary>Transcript well width (vanilla rich text: 600).</summary>
    public const float TranscriptWidth = 600f;

    /// <summary>Gap between the transcript well and its scrollbar.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Transcript scrollbar width.</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Rich text inset inside the transcript well, horizontal.</summary>
    public const float TextPaddingX = 10f;

    /// <summary>Rich text inset inside the transcript well, vertical.</summary>
    public const float TextPaddingY = 8f;

    /// <summary>Gap between the model well and the name line.</summary>
    public const float NameGap = 8f;

    /// <summary>Gap between the name and the profession line.</summary>
    public const float ProfessionGap = 2f;

    /// <summary>Gap between the transcript well and the first answer.</summary>
    public const float AnswersGap = 10f;

    /// <summary>Gap between two answers.</summary>
    public const float AnswerGap = 4f;

    /// <summary>Answer minimum height = control height minus this.</summary>
    public const float AnswerHeightReduction = 4f;

    /// <summary>Answer button inner padding, horizontal.</summary>
    public const float AnswerPaddingX = 8f;

    /// <summary>Answer button inner padding, vertical.</summary>
    public const float AnswerPaddingY = 5f;

    /// <summary>Key cap (answer number) width.</summary>
    public const float KeyCapWidth = 24f;

    /// <summary>Key cap height (= the answer's first line box).</summary>
    public const float KeyCapHeight = 22f;

    /// <summary>Gap between the key cap and the answer text.</summary>
    public const float KeyCapGap = 8f;

    /// <summary>Body height (content below the title bar) kept constant while the answers change: the transcript gives way.</summary>
    public const float BodyHeight = 536f;

    /// <summary>The transcript never gets lower than this; more answers grow the window instead.</summary>
    public const float MinTranscriptHeight = 120f;

    /// <summary>Answers reachable by the number keys 1 - 8 (vanilla <c>OnKeyDown</c>: key codes 110 - 117).</summary>
    public const int MaxNumberedAnswers = 8;

    /// <summary>Fraction of the entity height (from the top of the head down) shown in the portrait well.</summary>
    public const float PortraitVisibleFraction = 0.6f;

    /// <summary>Free space above the head, as a fraction of the well height.</summary>
    public const float PortraitTopMargin = 0.06f;

    /// <summary>Entity height (blocks) assumed when the entity reports none.</summary>
    public const float DefaultEntityHeight = 1.85f;

    /// <summary>Width of the answer column (transcript well + scrollbar).</summary>
    public static float AnswerWidth => TranscriptWidth + ScrollbarGap + ScrollbarWidth;

    /// <summary>Wrap width of an answer's text (answer width minus padding, key cap and its gap).</summary>
    public static float AnswerTextWidth => AnswerWidth - 2f * AnswerPaddingX - KeyCapWidth - KeyCapGap;

    /// <summary>Height of one answer button: at least control height - 4, else the wrapped text (at least one key cap) plus padding.</summary>
    public static float AnswerHeight(float textHeight, float controlHeight)
        => Math.Max(Size(controlHeight) - AnswerHeightReduction, 2f * AnswerPaddingY + Math.Max(KeyCapHeight, Size(textHeight)));

    /// <summary>
    /// The window for <paramref name="answerTextHeights"/> (one wrapped text height per answer, measured at <see cref="AnswerTextWidth"/>),
    /// the control height and the name / profession line heights (0 = no line). The body keeps <see cref="BodyHeight"/> while the
    /// transcript stays at least <see cref="MinTranscriptHeight"/>; the portrait column also always fits. <paramref name="goodbyeRequired"/>
    /// is the Goodbye button measured at the drawn font (0 = not measured): the column is <see cref="PortraitColumnWidth"/> wide (model
    /// well, name, profession and Goodbye alike) and the window grows with it.
    /// </summary>
    public static UixNpcDialogueGeometry Compute(IReadOnlyList<float> answerTextHeights, float controlHeight, float nameHeight, float professionHeight,
        float goodbyeRequired = 0f)
    {
        ArgumentNullException.ThrowIfNull(answerTextHeights);
        float ch = Size(controlHeight);
        float nh = Size(nameHeight);
        float ph = Size(professionHeight);
        float cw = PortraitColumnWidth(goodbyeRequired);

        var portrait = new UixRect(P, Top, cw, PortraitHeight);
        var name = nh > 0f ? new UixRect(P, portrait.Bottom + NameGap, cw, nh) : new UixRect(P, portrait.Bottom, 0f, 0f);
        float profTop = nh > 0f ? name.Bottom + ProfessionGap : portrait.Bottom + NameGap;
        var profession = ph > 0f ? new UixRect(P, profTop, cw, ph) : new UixRect(P, profTop, 0f, 0f);
        float columnNeeds = Math.Max(name.Bottom, profession.Bottom) - Top + AnswersGap + ch;

        var heights = new float[answerTextHeights.Count];
        float answersTotal = 0f;
        for (int i = 0; i < heights.Length; i++)
        {
            heights[i] = AnswerHeight(answerTextHeights[i], ch);
            answersTotal += heights[i] + (i > 0 ? AnswerGap : 0f);
        }
        float answersBlock = heights.Length > 0 ? AnswersGap + answersTotal : 0f;
        float body = Math.Max(BodyHeight, Math.Max(MinTranscriptHeight + answersBlock, columnNeeds));
        float transcriptHeight = body - answersBlock;

        float x = P + cw + ColumnGap;
        var transcript = new UixRect(x, Top, TranscriptWidth, transcriptHeight);
        var text = new UixRect(x + TextPaddingX, Top + TextPaddingY, TranscriptWidth - 2f * TextPaddingX, Math.Max(0f, transcriptHeight - 2f * TextPaddingY));
        var scrollbar = new UixRect(transcript.Right + ScrollbarGap, Top, ScrollbarWidth, transcriptHeight);

        var answers = new UixRect[heights.Length];
        float y = transcript.Bottom + AnswersGap;
        for (int i = 0; i < heights.Length; i++)
        {
            answers[i] = new UixRect(x, y, AnswerWidth, heights[i]);
            y += heights[i] + AnswerGap;
        }

        var goodbye = new UixRect(P, Top + body - ch, cw, ch);
        return new UixNpcDialogueGeometry(x + AnswerWidth + P, Top + body + P, portrait, name, profession, transcript, text, scrollbar, answers, goodbye);
    }

    /// <summary>
    /// The portrait column width for a Goodbye button measured at <paramref name="goodbyeRequired"/> (0 / invalid = not measured):
    /// <see cref="PortraitWidth"/> grown to it (<see cref="UixRowFit.Grow(float, float)"/>, the design width is a minimum), at most
    /// <see cref="PortraitMaxWidth"/>.
    /// </summary>
    public static float PortraitColumnWidth(float goodbyeRequired) => Math.Min(UixRowFit.Grow(PortraitWidth, goodbyeRequired), PortraitMaxWidth);

    /// <summary>
    /// The key cap and the text box of an answer button (<paramref name="answer"/> = the button rect, same units): the cap at the top
    /// left inside the padding, the text right of it, its first line centred on the cap (<paramref name="lineHeight"/> = one text line).
    /// </summary>
    public static (UixRect KeyCap, UixRect Text) AnswerParts(UixRect answer, float lineHeight)
    {
        float lh = Size(lineHeight);
        var cap = new UixRect(answer.X + AnswerPaddingX, answer.Y + AnswerPaddingY, KeyCapWidth, KeyCapHeight);
        float textX = cap.Right + KeyCapGap;
        float textY = cap.Y + UixPixel.CenterUnscaled(KeyCapHeight, lh);
        return (cap, new UixRect(textX, textY, Math.Max(0f, answer.Right - AnswerPaddingX - textX), Math.Max(0f, answer.Bottom - AnswerPaddingY - textY)));
    }

    /// <summary>
    /// Where to render an entity <paramref name="entityHeight"/> blocks tall (non-finite or &lt;= 0: <see cref="DefaultEntityHeight"/>)
    /// so that its top <see cref="PortraitVisibleFraction"/> fills <paramref name="box"/> below a <see cref="PortraitTopMargin"/>,
    /// centred horizontally (the rest is cut by the box scissor). An empty box gives size 0.
    /// </summary>
    public static UixEntityPortrait Portrait(UixRect box, float entityHeight)
    {
        float h = float.IsFinite(entityHeight) && entityHeight > 0f ? entityHeight : DefaultEntityHeight;
        float boxHeight = Size(box.Height);
        if (boxHeight <= 0f || Size(box.Width) <= 0f)
        {
            return new UixEntityPortrait(box.CenterX, box.Y, 0f);
        }
        float margin = boxHeight * PortraitTopMargin;
        float size = (boxHeight - margin) / (h * PortraitVisibleFraction);
        float feet = box.Y + margin + h * size;
        return new UixEntityPortrait(box.CenterX - size, feet - 2f * size, size);
    }

    /// <summary>The answer number shown on the key cap (1-based); answers past <see cref="MaxNumberedAnswers"/> have no key: "".</summary>
    public static string KeyCapText(int index) => index >= 0 && index < MaxNumberedAnswers ? (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : "";

    /// <summary>
    /// The answer index of a vanilla number key code (110 = key 1 .. 117 = key 8, as vanilla <c>GuiDialogueDialog.OnKeyDown</c>), or -1.
    /// </summary>
    public static int AnswerIndexOfKey(int keyCode) => keyCode >= 110 && keyCode < 110 + MaxNumberedAnswers ? keyCode - 110 : -1;

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}

/// <summary>What a rich text component of an emitted dialogue block is, for <see cref="UixDialogueAnswers.Split"/>.</summary>
public enum UixDialoguePiece
{
    /// <summary>Any other component (text, item stacks, icons, quest mods' components).</summary>
    Other,

    /// <summary>A component that is just a line break (<c>"\r\n"</c>, what <c>DlgTalkComponent</c> puts around answers).</summary>
    LineBreak,

    /// <summary>A link that can no longer be clicked (vanilla disables older answers).</summary>
    Link,

    /// <summary>A clickable link.</summary>
    ClickableLink,
}

/// <summary>Which components of an emitted block become answer buttons and which leave the transcript with them.</summary>
/// <param name="Answers">Component indices of the answers, in order (button 1 = first).</param>
/// <param name="Removed">Component indices removed from the transcript (answers, their line breaks), ascending.</param>
public readonly record struct UixDialogueAnswerSplit(IReadOnlyList<int> Answers, IReadOnlyList<int> Removed);

/// <summary>
/// Pulls the player's answers out of an emitted dialogue block (pure): an answer is a clickable link on a line of its own (at the
/// start or after a line break, and at the end or before a line break), like the <c>"N. text"</c> links of <c>DlgTalkComponent</c>.
/// Inline links inside other text (VTML in NPC lines, quest mods) stay in the transcript.
/// </summary>
public static class UixDialogueAnswers
{
    private static readonly Regex NumberPrefix = new(@"^\s*\d+\.\s*", RegexOptions.CultureInvariant);

    /// <summary>
    /// Splits <paramref name="pieces"/>: every whole-line clickable link is an answer; it leaves the transcript with the line break
    /// after it. When the answers (with their breaks) run to the end of the block, the line break right before the first of that
    /// run leaves too (it only separated the answers from the text above).
    /// </summary>
    public static UixDialogueAnswerSplit Split(IReadOnlyList<UixDialoguePiece> pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        var answers = new List<int>();
        var removed = new SortedSet<int>();
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i] != UixDialoguePiece.ClickableLink)
            {
                continue;
            }
            bool startsLine = i == 0 || pieces[i - 1] == UixDialoguePiece.LineBreak;
            bool endsLine = i == pieces.Count - 1 || pieces[i + 1] == UixDialoguePiece.LineBreak;
            if (!startsLine || !endsLine)
            {
                continue;
            }
            answers.Add(i);
            removed.Add(i);
            if (i + 1 < pieces.Count)
            {
                removed.Add(i + 1);
            }
        }
        if (answers.Count > 0)
        {
            // The run of removed components that reaches the end of the block.
            int tail = pieces.Count;
            while (tail > 0 && removed.Contains(tail - 1))
            {
                tail--;
            }
            if (tail < pieces.Count && tail > 0 && pieces[tail - 1] == UixDialoguePiece.LineBreak)
            {
                removed.Add(tail - 1);
            }
        }
        return new UixDialogueAnswerSplit(answers, new List<int>(removed));
    }

    /// <summary>The button label of an answer link's text: vanilla's <c>"N. "</c> numbering removed (the key cap shows it), trimmed.</summary>
    public static string Label(string? linkText) => NumberPrefix.Replace(linkText ?? "", "").Trim();
}
