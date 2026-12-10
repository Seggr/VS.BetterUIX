using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the NPC dialogue (batch 6c, tier C, <see cref="UixVanillaUiConfig.ReplaceNpcDialogue"/>):
/// <list type="bullet">
/// <item>REPLACING prefix on <c>GuiDialogueDialog.Compose</c> (called by <c>InitAndOpen</c>): <see cref="UixNpcDialogue.Compose"/>
/// builds the themed window (portrait column, transcript, answer buttons); any exception logs once and runs vanilla's Compose.</item>
/// <item>prefix on <c>EmitDialogue</c>: the clickable whole-line links of the emitted block (the player's answers,
/// <see cref="UixDialogueAnswers.Split"/>) are taken out of the components vanilla appends and become numbered answer buttons;
/// answers still shown when more text arrives go back into the transcript disabled (what vanilla shows); VTML colours of the
/// new text are mapped to the theme. Everything else (NPC lines, quest mods' components, inline links) stays in the rich text.</item>
/// <item>prefix / postfix on <c>ClearDialogue</c>: our answer components are disposed with the transcript; after an answer was
/// chosen the new transcript starts with it as a muted quote.</item>
/// <item>prefix on <c>OnKeyDown</c>: number keys 1 - 8 trigger our answers (vanilla counted the links in the rich text).</item>
/// </list>
/// Answers trigger the vanilla link (<see cref="LinkTextComponent.Trigger"/>: vanilla sends the answer packet, clears and jumps).
/// A changed answer set and a theme change recompose the window on the next tick, carrying the transcript components (detached
/// from the old element so its disposal keeps them). Exact type only; yield mode (<see cref="UixCompatFeatures.ReplaceNpcDialogue"/>, re-evaluated
/// per compose) keeps it vanilla when another mod patches <c>Compose</c> or puts a prefix / transpiler on <c>EmitDialogue</c> / <c>ClearDialogue</c>
/// / <c>OnKeyDown</c> (postfixes there coexist). The skipping prefixes run last and do nothing when another prefix already skipped the
/// original. A failed recompose falls back to vanilla's Compose with the transcript and the answers (as clickable links) restored.
/// </summary>
internal static class NpcDialoguePatch
{
    public const string Name = "npc dialogue";

    private const string ComposeFailureKey = "compose";
    private const string Feature = UixCompatFeatures.ReplaceNpcDialogue;

    private static readonly VanillaDialogPatchKit<NpcDialogueState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-npcdialogue-theme", RecomposeOpenDialogs);

    /// <summary>One answer taken out of the transcript: the link and the line breaks that left with it.</summary>
    private sealed class DialogueAnswer
    {
        public LinkTextComponent Link = null!;
        public RichTextComponentBase? Lead;
        public RichTextComponentBase? Spacer;
        public string Label = "";
        public bool Used;

        public IEnumerable<RichTextComponentBase> Components()
        {
            if (Lead is not null)
            {
                yield return Lead;
            }
            yield return Link;
            if (Spacer is not null)
            {
                yield return Spacer;
            }
        }
    }

    private sealed class NpcDialogueState : VanillaDialogState
    {
        public readonly List<DialogueAnswer> Answers = new();

        /// <summary>Bumped whenever <see cref="Answers"/> changes: buttons of an older composer ignore clicks.</summary>
        public int Generation;

        /// <summary>Our composer is installed (the other patches act only then).</summary>
        public bool Composed;

        /// <summary>The label of the answer being triggered (quoted after vanilla clears the transcript).</summary>
        public string? PendingQuote;

        public bool RecomposeQueued;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        string? missing = UixNpcDialogue.MissingMember();
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", Name, missing);
            return null;
        }
        MethodBase[] targets = { UixNpcDialogue.ComposeMethod!, UixNpcDialogue.EmitMethod!, UixNpcDialogue.ClearMethod!, UixNpcDialogue.KeyDownMethod! };
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Compose, UixNpcDialogue.ComposeMethod);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Other, UixNpcDialogue.EmitMethod, UixNpcDialogue.ClearMethod, UixNpcDialogue.KeyDownMethod);
        try
        {
            harmony.Patch(UixNpcDialogue.ComposeMethod!, prefix: VanillaCompat.LastPrefix(typeof(NpcDialoguePatch), nameof(ComposePrefix)));
            harmony.Patch(UixNpcDialogue.EmitMethod!, prefix: VanillaCompat.LastPrefix(typeof(NpcDialoguePatch), nameof(EmitPrefix)));
            harmony.Patch(UixNpcDialogue.ClearMethod!, prefix: VanillaCompat.LastPrefix(typeof(NpcDialoguePatch), nameof(ClearPrefix)),
                postfix: new HarmonyMethod(typeof(NpcDialoguePatch), nameof(ClearPostfix)));
            harmony.Patch(UixNpcDialogue.KeyDownMethod!, prefix: VanillaCompat.LastPrefix(typeof(NpcDialoguePatch), nameof(KeyDownPrefix)));
            return targets;
        }
        catch
        {
            // Only this class's own patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, targets, typeof(NpcDialoguePatch));
            throw;
        }
    }

    // ---------- gating ----------

    private static bool Enabled(GuiDialog dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceNpcDialogue: true } && VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogueDialog));

    /// <summary>The state of a converted dialog whose composer is ours, or null (vanilla).</summary>
    private static NpcDialogueState? Live(GuiDialog dialog)
        => Enabled(dialog) && Kit.TryGetLive(dialog, out NpcDialogueState? state) && state.Composed ? state : null;

    // ---------- compose ----------

    /// <summary>Replaces <c>GuiDialogueDialog.Compose</c>; returns true (run vanilla) on any problem (runs last; nothing when skipped).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiDialogueDialog __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (!Enabled(__instance) || VanillaUiHost.ShouldYieldOnOpen(Feature) || Kit.StateFor(__instance, true) is not { } state
                || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            // Vanilla's Compose starts empty (only InitAndOpen calls it); keep what a previous compose showed, if anything.
            RichTextComponentBase[] transcript = Detach(__instance);
            bool composed = UixComposeFallback.TryCompose(
                () => UixNpcDialogue.Compose(__instance, capi, transcript, Buttons(__instance, state), LogElementFailure),
                ex => Kit.Fail(state, ComposeFailureKey, Name, ex));
            state.Composed = composed;
            if (composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !composed;
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", Name, ex.Message);
            return true;
        }
    }

    /// <summary>Takes the transcript components off vanilla's text element (its disposal must not dispose them).</summary>
    private static RichTextComponentBase[] Detach(GuiDialogueDialog dialog)
    {
        if (UixNpcDialogue.TextElement(dialog) is not { } text)
        {
            return Array.Empty<RichTextComponentBase>();
        }
        RichTextComponentBase[] components = text.Components ?? Array.Empty<RichTextComponentBase>();
        text.Components = Array.Empty<RichTextComponentBase>();
        return components;
    }

    /// <summary>Rebuilds an open converted dialog (answers changed, theme changed), carrying the transcript.</summary>
    private static void Recompose(GuiDialogueDialog dialog, NpcDialogueState state)
    {
        ICoreClientAPI? capi = VanillaUiHost.Current?.Api;
        if (capi is null)
        {
            return;
        }
        RichTextComponentBase[] transcript = Detach(dialog);
        if (UixComposeFallback.TryCompose(() => UixNpcDialogue.Compose(dialog, capi, transcript, Buttons(dialog, state), LogElementFailure),
                ex => Kit.Fail(state, ComposeFailureKey, Name, ex)))
        {
            return;
        }
        // Vanilla from now on: its Compose (our prefix lets it run), then the transcript and the answers as vanilla's links.
        state.Composed = false;
        try
        {
            dialog.Compose();
            RichTextComponentBase[] restored = transcript.Concat(state.Answers.SelectMany(a => a.Components())).ToArray();
            state.Answers.Clear();
            state.Generation++;
            if (UixNpcDialogue.TextElement(dialog) is { } text)
            {
                text.SetNewText(restored);
                UixNpcDialogue.UpdateScrollbar(dialog);
            }
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] Restoring the vanilla {0} failed too: {1}", Name, ex);
        }
    }

    /// <summary>Recomposes on the next tick (once, however often the answers change in this tick).</summary>
    private static void QueueRecompose(GuiDialogueDialog dialog, NpcDialogueState state)
    {
        if (state.RecomposeQueued || VanillaUiHost.Current?.Api is not { } capi)
        {
            return;
        }
        state.RecomposeQueued = true;
        capi.Event.EnqueueMainThreadTask(() =>
        {
            state.RecomposeQueued = false;
            if (Live(dialog) is not null && dialog.IsOpened())
            {
                Recompose(dialog, state);
            }
        }, "betteruix-npcdialogue-answers");
    }

    private static IReadOnlyList<NpcAnswerButton> Buttons(GuiDialogueDialog dialog, NpcDialogueState state)
    {
        int generation = state.Generation;
        var buttons = new NpcAnswerButton[state.Answers.Count];
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i] = new NpcAnswerButton(state.Answers[i].Label, state.Answers[i].Used, () =>
            {
                if (state.Generation == generation)
                {
                    TriggerAnswer(dialog, state, index);
                }
                return true;
            });
        }
        return buttons;
    }

    /// <summary>Gives answer <paramref name="index"/>: vanilla's link callback (packet, clear, jump), quoting it in the next transcript.</summary>
    private static bool TriggerAnswer(GuiDialogueDialog dialog, NpcDialogueState state, int index)
    {
        if (index < 0 || index >= state.Answers.Count)
        {
            return false;
        }
        DialogueAnswer answer = state.Answers[index];
        state.PendingQuote = answer.Label;
        try
        {
            answer.Link.Trigger();
        }
        finally
        {
            // Not cleared (a link that is not a dialogue answer, or an invalid one): no quote later.
            state.PendingQuote = null;
        }
        return true;
    }

    // ---------- vanilla hooks ----------

    /// <summary>
    /// Takes the answers out of an emitted block (see the class summary). Never throws into vanilla. Runs last: nothing when another prefix
    /// skipped vanilla's EmitDialogue (the block is not shown).
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static void EmitPrefix(GuiDialogueDialog __instance, ref RichTextComponentBase[] cmps, bool __runOriginal)
    {
        if (!__runOriginal || cmps is null || Live(__instance) is not { } state)
        {
            return;
        }
        try
        {
            RichTextComponentBase[] emitted = cmps;
            UixTheme? theme = UixRuntime.Current?.Theme;
            if (theme is not null)
            {
                UixNpcDialogue.RecolourComponents(emitted, theme);
            }
            UixDialogueAnswerSplit split = UixDialogueAnswers.Split(emitted.Select(UixNpcDialogue.Classify).ToArray());
            var removed = new HashSet<int>(split.Removed);
            var answerIndices = new HashSet<int>(split.Answers);
            var spacers = new HashSet<int>(split.Answers.Select(a => a + 1).Where(removed.Contains));
            RichTextComponentBase? lead = split.Removed.Where(i => !answerIndices.Contains(i) && !spacers.Contains(i)).Select(i => emitted[i]).FirstOrDefault();

            var fresh = new List<DialogueAnswer>();
            foreach (int i in split.Answers)
            {
                var link = (LinkTextComponent)emitted[i];
                fresh.Add(new DialogueAnswer
                {
                    Link = link,
                    Lead = fresh.Count == 0 ? lead : null,
                    Spacer = spacers.Contains(i + 1) ? emitted[i + 1] : null,
                    Label = UixDialogueAnswers.Label(link.DisplayText),
                    Used = UixNpcDialogue.IsUsed(link),
                });
            }

            // Answers still pending when more text arrives: back into the transcript, disabled, before the new block (vanilla's view).
            var block = new List<RichTextComponentBase>();
            foreach (DialogueAnswer stale in state.Answers)
            {
                stale.Link.Clickable = false;
                block.AddRange(stale.Components());
            }
            for (int i = 0; i < emitted.Length; i++)
            {
                if (!removed.Contains(i))
                {
                    block.Add(emitted[i]);
                }
            }

            bool changed = state.Answers.Count > 0 || fresh.Count > 0;
            state.Answers.Clear();
            state.Answers.AddRange(fresh);
            cmps = block.ToArray();
            if (changed)
            {
                state.Generation++;
                QueueRecompose(__instance, state);
            }
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(Name + " answers", ex);
        }
    }

    /// <summary>Disposes our answers with the transcript vanilla is about to clear (runs last: nothing when another prefix skipped the clear).</summary>
    [HarmonyPriority(Priority.Last)]
    public static void ClearPrefix(GuiDialogueDialog __instance, bool __runOriginal)
    {
        if (!__runOriginal || Live(__instance) is not { } state || state.Answers.Count == 0)
        {
            return;
        }
        try
        {
            foreach (RichTextComponentBase component in state.Answers.SelectMany(a => a.Components()))
            {
                component.Dispose();
            }
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(Name + " answers", ex);
        }
        state.Answers.Clear();
        state.Generation++;
        QueueRecompose(__instance, state);
    }

    /// <summary>After an answer was chosen: the cleared transcript starts with it, quoted.</summary>
    public static void ClearPostfix(GuiDialogueDialog __instance)
    {
        if (Live(__instance) is not { } state || state.PendingQuote is not { } quote)
        {
            return;
        }
        state.PendingQuote = null;
        try
        {
            if (UixNpcDialogue.TextElement(__instance) is { } text && UixRuntime.Current?.Theme is { } theme && VanillaUiHost.Current?.Api is { } capi)
            {
                text.SetNewText(UixNpcDialogue.Quote(capi, quote, theme));
            }
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(Name + " quote", ex);
        }
    }

    /// <summary>Number keys 1 - 8 give our answers; other keys (and numbers without an answer) go to vanilla.</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool KeyDownPrefix(GuiDialogueDialog __instance, KeyEvent args, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (args is null || Live(__instance) is not { } state)
        {
            return true;
        }
        int index = UixNpcDialogueLayout.AnswerIndexOfKey(args.KeyCode);
        if (index < 0 || index >= state.Answers.Count)
        {
            return true;
        }
        try
        {
            TriggerAnswer(__instance, state, index);
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(Name + " answers", ex);
        }
        args.Handled = true;
        return false;
    }

    // ---------- theme ----------

    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiDialogueDialog dialogue || Live(dialogue) is not { } state)
            {
                continue;
            }
            try
            {
                Recompose(dialogue, state);
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the {0} after a theme change failed: {1}", Name, ex.Message);
            }
        }
    }

    private static void LogElementFailure(Exception ex) => VanillaDialogPatchKit.LogElementFailure(Name, ex);

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
