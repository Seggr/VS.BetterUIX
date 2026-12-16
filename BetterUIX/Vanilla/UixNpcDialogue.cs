using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>Where shared NPC dialogue content is placed (dialog: origin 0, vanilla keys; showcase: offset, key suffix, no clip).</summary>
internal readonly record struct NpcDialogueOrigin(double X, double Y, string Suffix, bool Clip)
{
    public static NpcDialogueOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;
}

/// <summary>One answer button: its label, whether it was given before (muted) and its click handler.</summary>
internal readonly record struct NpcAnswerButton(string Label, bool Used, ActionConsumable OnClick);

/// <summary>What the shared NPC dialogue builder shows.</summary>
/// <param name="Entity">The entity drawn in the portrait well (null = empty well).</param>
/// <param name="Focused">Whether the dialog is focused (the model is lifted above other dialogs then, as vanilla).</param>
/// <param name="Name">The NPC name ("" = no line).</param>
/// <param name="Profession">The profession line ("" = no line).</param>
/// <param name="Transcript">The rich text components (carried across recomposes; vanilla appends to them).</param>
/// <param name="Answers">The answer buttons, in order.</param>
/// <param name="OnScroll">Transcript scrollbar callback (vanilla's private OnNewScrollbarValue in the dialog).</param>
/// <param name="OnGoodbye">Goodbye.</param>
internal sealed record NpcDialogueContent(Func<Entity?> Entity, Func<bool> Focused, string Name, string Profession, RichTextComponentBase[] Transcript,
    IReadOnlyList<NpcAnswerButton> Answers, Action<float> OnScroll, ActionConsumable OnGoodbye);

/// <summary>
/// Composes the BetterUIX NPC dialogue (batch 6c, <see cref="UixNpcDialogueLayout"/>) for <see cref="NpcDialoguePatch"/>: composer
/// <c>dialogue-&lt;entityId&gt;</c> (vanilla's name: saved positions), RightMiddle like vanilla, compact shell with the title vanilla shows.
/// The transcript is vanilla's <see cref="GuiElementRichtext"/> under key <c>dialogueText</c> (also written to vanilla's private
/// <c>textElem</c>, inside the clip written to <c>clipBounds</c>) and scrolls through vanilla's own <c>OnNewScrollbarValue</c> with a
/// <see cref="UixScrollbar"/> under key <c>scrollbar</c>; vanilla's <c>EmitDialogue</c> / <c>ClearDialogue</c> / <c>updateScrollbarBounds</c>
/// keep working on them unchanged. The player's answers are <see cref="UixAnswerButton"/>s (the patch extracts them from the emitted
/// components). The content builder is shared with the showcase. Exceptions propagate to the patch.
/// </summary>
internal static class UixNpcDialogue
{
    // Vanilla keys (read back by vanilla).
    public const string TextKey = "dialogueText";
    public const string ScrollbarKey = "scrollbar";

    // Our keys.
    public const string PortraitWellKey = "betteruix-portrait";
    public const string PortraitKey = "betteruix-portrait-entity";
    public const string NameKey = "betteruix-npcname";
    public const string ProfessionKey = "betteruix-profession";
    public const string TranscriptWellKey = "betteruix-transcript";
    public const string AnswerKeyPrefix = "betteruix-answer-";
    public const string GoodbyeKey = "betteruix-goodbye";

    private static readonly FieldInfo? NpcField = AccessTools.Field(typeof(GuiDialogueDialog), "npcEntity");
    private static readonly FieldInfo? TextElemField = AccessTools.Field(typeof(GuiDialogueDialog), "textElem");
    private static readonly FieldInfo? ClipBoundsField = AccessTools.Field(typeof(GuiDialogueDialog), "clipBounds");
    private static readonly MethodInfo? ScrollMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "OnNewScrollbarValue", new[] { typeof(float) });
    private static readonly MethodInfo? ByeMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "OnByeClicked", Type.EmptyTypes);
    private static readonly MethodInfo? UpdateScrollMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "updateScrollbarBounds", Type.EmptyTypes);

    /// <summary>Patched: the composer build (REPLACING prefix).</summary>
    public static readonly MethodInfo? ComposeMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "Compose", Type.EmptyTypes);

    /// <summary>Patched: answers are taken out of the emitted components (prefix).</summary>
    public static readonly MethodInfo? EmitMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "EmitDialogue", new[] { typeof(RichTextComponentBase[]) });

    /// <summary>Patched: our answers are disposed with the transcript (prefix), the chosen answer is quoted (postfix).</summary>
    public static readonly MethodInfo? ClearMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "ClearDialogue", Type.EmptyTypes);

    /// <summary>Patched: number keys pick our answers (prefix).</summary>
    public static readonly MethodInfo? KeyDownMethod = AccessTools.DeclaredMethod(typeof(GuiDialogueDialog), "OnKeyDown", new[] { typeof(KeyEvent) });

    /// <summary>The first vanilla member that was not found (another game version), or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("GuiDialogueDialog.npcEntity", NpcField), ("GuiDialogueDialog.textElem", TextElemField), ("GuiDialogueDialog.clipBounds", ClipBoundsField),
            ("GuiDialogueDialog.OnNewScrollbarValue", ScrollMethod), ("GuiDialogueDialog.OnByeClicked", ByeMethod),
            ("GuiDialogueDialog.updateScrollbarBounds", UpdateScrollMethod), ("GuiDialogueDialog.Compose", ComposeMethod),
            ("GuiDialogueDialog.EmitDialogue", EmitMethod), ("GuiDialogueDialog.ClearDialogue", ClearMethod), ("GuiDialogueDialog.OnKeyDown", KeyDownMethod),
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    /// <summary>Vanilla's transcript element (null before the first compose).</summary>
    public static GuiElementRichtext? TextElement(GuiDialogueDialog dialog) => TextElemField!.GetValue(dialog) as GuiElementRichtext;

    /// <summary>Vanilla's <c>updateScrollbarBounds</c>: scrollbar heights from the text, scrolled to the bottom.</summary>
    public static void UpdateScrollbar(GuiDialogueDialog dialog) => UpdateScrollMethod!.Invoke(dialog, null);

    /// <summary>
    /// Builds and installs the composer. <paramref name="transcript"/> are the components to show (carried from the previous composer:
    /// the caller detached them, so disposing that composer did not dispose them); <paramref name="answers"/> the answer buttons.
    /// </summary>
    public static void Compose(GuiDialogueDialog dialog, ICoreClientAPI capi, RichTextComponentBase[] transcript, IReadOnlyList<NpcAnswerButton> answers,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var npc = (EntityAgent)(NpcField!.GetValue(dialog) ?? throw new InvalidOperationException("The dialogue has no NPC."));
        string name = npc.GetBehavior<EntityBehaviorNameTag>()?.DisplayName ?? "";
        string title = Lang.GetMatching("tradingwindow-" + npc.Code.Path, name);
        string profession = Profession(npc, name, title);
        UixNpcDialogueGeometry g = Geometry(theme, answers, name, profession);

        dialog.ClearComposers();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, "dialogue-" + npc.EntityId,
            UixMachineDialogs.Placement(EnumDialogArea.RightMiddle, -GuiStyle.DialogToScreenPadding, 0), g.Width, g.Height, title, () => dialog.TryClose(), log);
        var content = new NpcDialogueContent(() => npc, () => dialog.Focused, name, profession, transcript, answers,
            UixMachineDialogs.Bind<Action<float>>(dialog, ScrollMethod!), UixMachineDialogs.Bind<ActionConsumable>(dialog, ByeMethod!));
        (GuiElementRichtext text, ElementBounds clip) = AddContent(composer, capi, g, NpcDialogueOrigin.Dialog, content, log);
        composer.Compose();
        dialog.SingleComposer = composer;
        TextElemField!.SetValue(dialog, text);
        ClipBoundsField!.SetValue(dialog, clip);
        UpdateScrollbar(dialog);
    }

    /// <summary>
    /// The window geometry for the theme and these answers / lines. The portrait column's design width is a minimum: grown to the
    /// Goodbye label measured at the drawn font (UI font weight included, so a long translation at a heavy weight is not cut); a weight
    /// or theme change recomposes the open dialogue, which measures again.
    /// </summary>
    public static UixNpcDialogueGeometry Geometry(UixTheme theme, IReadOnlyList<NpcAnswerButton> answers, string name, string profession)
        => UixNpcDialogueLayout.Compute(answers.Select(a => UixAnswerButton.MeasureTextHeight(a.Label, theme)).ToArray(),
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height,
            name.Length > 0 ? (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Base, UixFontWeight.Medium, theme)) : 0f,
            profession.Length > 0 ? (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Xs, null, theme)) : 0f,
            UixTextDialogs.MeasureButton(Lang.Get("Goodbye!"), theme));

    /// <summary>
    /// The dialogue content: portrait well (live model), name / profession, the transcript well with the rich text (key
    /// <c>dialogueText</c>, clipped when <see cref="NpcDialogueOrigin.Clip"/>), its scrollbar (<c>scrollbar</c>), the answer buttons and
    /// Goodbye. Returns the rich text and its clip bounds (vanilla's <c>clipBounds</c>: the scrollbar's visible height).
    /// </summary>
    internal static (GuiElementRichtext Text, ElementBounds Clip) AddContent(GuiComposer composer, ICoreClientAPI capi, UixNpcDialogueGeometry g,
        NpcDialogueOrigin o, NpcDialogueContent content, Action<Exception> log)
    {
        composer.AddUixPanel(o.Bounds(g.Portrait), key: o.Key(PortraitWellKey));
        composer.AddInteractiveElement(new UixEntityPortraitElement(capi, o.Bounds(g.Portrait), content.Entity, content.Focused, log), o.Key(PortraitKey));
        if (content.Name.Length > 0)
        {
            composer.AddUixLabel(content.Name, o.Bounds(g.Name), UixTextSize.Base, UixFontWeight.Medium, key: o.Key(NameKey));
        }
        if (content.Profession.Length > 0)
        {
            composer.AddUixLabel(content.Profession, o.Bounds(g.Profession), UixTextSize.Xs, tone: UixLabelTone.Muted, key: o.Key(ProfessionKey));
        }

        composer.AddUixPanel(o.Bounds(g.Transcript), key: o.Key(TranscriptWellKey));
        ElementBounds textBounds = o.Bounds(g.Text);
        ElementBounds clip = textBounds;
        var text = new GuiElementRichtext(capi, content.Transcript, textBounds);
        if (o.Clip)
        {
            // As vanilla: the clip takes the text's place and size, the text sits at (0, 0) in it and scrolls by its fixedY.
            clip = textBounds.ForkBoundingParent();
            composer.BeginClip(clip);
            composer.AddInteractiveElement(text, o.Key(TextKey));
            composer.EndClip();
        }
        else
        {
            composer.AddInteractiveElement(text, o.Key(TextKey));
        }
        composer.AddUixScrollbar(content.OnScroll, o.Bounds(g.Scrollbar), o.Key(ScrollbarKey));

        for (int i = 0; i < content.Answers.Count && i < g.Answers.Count; i++)
        {
            NpcAnswerButton answer = content.Answers[i];
            composer.AddUixAnswerButton(UixNpcDialogueLayout.KeyCapText(i), answer.Label, answer.OnClick, o.Bounds(g.Answers[i]), answer.Used,
                o.Key(AnswerKeyPrefix + i));
        }
        composer.AddUixButton(Lang.Get("Goodbye!"), content.OnGoodbye, o.Bounds(g.Goodbye), UixButtonVariant.Outline, key: o.Key(GoodbyeKey));
        return (text, clip);
    }

    /// <summary>
    /// The profession line: the entity type's creature name (<c>item-creature-&lt;code&gt;</c>, e.g. "Blacksmith") when it exists and
    /// says something the name / title do not; else "".
    /// </summary>
    public static string Profession(Entity npc, string name, string title)
    {
        string? creature = Lang.GetMatchingIfExists(npc.Code.Domain + ":item-creature-" + npc.Code.Path);
        if (string.IsNullOrWhiteSpace(creature) || creature == name || creature == title)
        {
            return "";
        }
        return creature;
    }

    /// <summary>The muted quote of the answer the player just gave (first line of the next transcript).</summary>
    public static RichTextComponentBase[] Quote(ICoreClientAPI capi, string label, UixTheme theme)
    {
        CairoFont font = CairoFont.WhiteSmallText().WithLineHeightMultiplier(1.2).WithSlant(FontSlant.Italic);
        font.Color = theme.Colors.TextMuted.ToDoubles();
        return new RichTextComponentBase[] { new RichTextComponent(capi, "» " + label + "\r\n", font) };
    }

    /// <summary>Maps vanilla's VTML colours of plain text components to the theme (<see cref="UixVtmlColors"/>), in place.</summary>
    public static void RecolourComponents(RichTextComponentBase[] components, UixTheme theme)
    {
        foreach (RichTextComponentBase component in components)
        {
            if (component is RichTextComponent { Font: { } font } text && component is not LinkTextComponent
                && UixVtmlColors.Map(font.Color, theme) is { } mapped)
            {
                text.Font = font.Clone().WithColor(mapped);
            }
        }
    }

    /// <summary>What a component is for <see cref="UixDialogueAnswers.Split"/>.</summary>
    public static UixDialoguePiece Classify(RichTextComponentBase component) => component switch
    {
        LinkTextComponent { Clickable: true } => UixDialoguePiece.ClickableLink,
        LinkTextComponent => UixDialoguePiece.Link,
        RichTextComponent { DisplayText: "\r\n" or "\n" } => UixDialoguePiece.LineBreak,
        _ => UixDialoguePiece.Other,
    };

    /// <summary>Whether vanilla coloured the answer link as already given (<c>GuiStyle.ColorParchment</c>; new ones are ColorTime1).</summary>
    public static bool IsUsed(LinkTextComponent link)
    {
        double[]? color = link.Font?.Color;
        double[]? used = GuiStyle.ColorParchment;
        if (color is null || used is null || color.Length < 3 || used.Length < 3)
        {
            return false;
        }
        for (int i = 0; i < 3; i++)
        {
            if (Math.Abs(color[i] - used[i]) > 0.01)
            {
                return false;
            }
        }
        return true;
    }
}
