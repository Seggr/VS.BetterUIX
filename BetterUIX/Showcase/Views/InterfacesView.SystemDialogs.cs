using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The batch 6c sections of the Interfaces view: the NPC dialogue (<see cref="UixNpcDialogueLayout"/>: portrait column with the
/// player's own model standing in for the NPC, transcript with a quoted answer, numbered <see cref="UixAnswerButton"/>s) and the minor
/// system dialogs (<see cref="UixSystemDialogLayout"/>: first launch info, story generation failed, confirm remapping, log viewer, "host
/// not responding"), composed by the REAL content builders of <see cref="UixNpcDialogue"/> / <see cref="UixSystemDialogs"/>. Sample
/// texts where the real ones are long; buttons only report. Mirrors the playground's sections.
/// </summary>
public sealed partial class InterfacesView
{
    private static readonly (string Label, bool Used)[] SampleAnswers =
    {
        ("What's your name?", true), ("What do you do?", true), ("Can you repair my gear?", false), ("What is this place?", false),
        ("What have you got to trade?", false), ("I'm looking for work. Do you need anything?", false),
    };

    private const string SampleNpcLine = "Mostly what I do is be busy. I'm a blacksmith, the only one around for a fair distance. "
        + "The orders I have are piling even higher as we talk. If you want something I've already made, have a look.";

    private const string SampleStoryVtml = "With this update, the game automatically attempted to add the new story chapters to your world. "
        + "Unfortunately, this process failed because at least one of the locations that should have been generated was blocked by a "
        + "player-built structure.<br><br>If you want to experience the full story you will need to manually designate a suitable location "
        + "for the missing ones to spawn.<br><br><strong>1. Preparation:</strong><br>Switch to Creative Mode using "
        + "<a href=\"chattype:///gamemode creative\">/gamemode creative</a>.<br><br>Missing story locations:<br>tobiascave,treasurehunter";

    private const string SampleLog = "4.12.2026 18:02:09 [Warning] Mod 'Primitive Survival' (3.7.4) declares a dependency on game version 1.21.0, but 1.22.7 is installed.\n"
        + "4.12.2026 18:02:11 [Warning] Failed resolving crafting recipe ingredient with code game:ingot-tinbronze in assets/game/recipes/grid/tool/saw.json\n"
        + "4.12.2026 18:02:11 [Warning] Block game:clayoven-brick defines an unknown behavior 'HorizontalOrientable2'. Will ignore.\n"
        + "4.12.2026 18:02:12 [Error] Exception thrown while trying to load mod BetterRuins (0.4.2): System.IO.FileNotFoundException\n"
        + "4.12.2026 18:02:12 [Warning] Texture asset game:textures/block/stone/rock/granite3.png not found (used by game:rock-granite)";

    private static double ComposeNpcDialogueSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "NPC dialogue (UixNpcDialogueLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 6c: a portrait column with the NPC rendered live (here: your own model), the transcript stays vanilla rich text (quest mods' components keep working), the player's answer links become numbered answer buttons (keys 1 - 8 still answer, answers given before are muted). After an answer the next transcript starts with it as a muted quote. The window keeps its height: the transcript gives way to the answers.", 0, y, width);
        y = t.Hint(composer, "Preview only: sample transcript and answers, clicks report.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeNpcDialogue(composer, context, row);
        return row.End();
    }

    private static void ComposeNpcDialogue(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        ICoreClientAPI capi = context.Capi;
        NpcAnswerButton[] answers = SampleAnswers
            .Select(a => new NpcAnswerButton(a.Label, a.Used, Report(context, $"NPC dialogue: answer \"{a.Label}\"")))
            .ToArray();
        const string name = "Agnieszka";
        string profession = L("item-creature-humanoid-trader-commodities", "Commodities trader");
        UixNpcDialogueGeometry g = UixNpcDialogue.Geometry(theme, answers, name, profession);
        (double x, double y) = row.Place($"NPC dialogue ({g.Width} x {g.Height}, {answers.Length} answers)", g.Width, g.Height);
        Frame(composer, context, x, y, name, g.Width, g.Height);

        CairoFont font = CairoFont.WhiteSmallText().WithLineHeightMultiplier(1.2);
        var transcript = new List<RichTextComponentBase>();
        transcript.AddRange(UixNpcDialogue.Quote(capi, "What do you do?", theme));
        transcript.AddRange(VtmlUtil.Richtextify(capi, SampleNpcLine + "\r\n", font));
        var content = new NpcDialogueContent(() => capi.World?.Player?.Entity, () => false, name, profession, transcript.ToArray(), answers,
            _ => { }, Report(context, "NPC dialogue: Goodbye!"));
        UixNpcDialogue.AddContent(composer, capi, g, new NpcDialogueOrigin(x, y, "-preview-npcdialogue", Clip: false), content,
            ex => capi.Logger.Warning("[BetterUIX] Showcase NPC portrait failed: {0}", ex.Message));
    }

    private static double ComposeSystemDialogsSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "System dialogs (UixSystemDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 6c: first launch info (no title bar, like vanilla), story generation failed (scrolling well), confirm remapping (the backup switch stays the vanilla element, restyled), the startup log viewer (900 wide like vanilla; narrowed here when the view is narrower) and the \"host not responding\" panel (top right in game, the counter in the danger tone, the glyph with one lit bar).", 0, y, width);
        y = t.Hint(composer, "Preview only: shortened sample texts where vanilla's are long, buttons report the click.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeFirstLaunch(composer, context, row);
        ComposeDisconnected(composer, context, row);
        ComposeConfirmRemapping(composer, context, row);
        ComposeStoryGenFailed(composer, context, row);
        ComposeLogViewer(composer, context, row, width);
        return row.End();
    }

    /// <summary>A window preview without a title bar (first launch info, the HUD panel).</summary>
    private static void FrameWithoutTitle(GuiComposer composer, ShowcaseViewContext context, double x, double y, float width, float height)
        => composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, width, height), null, width, height,
            Array.Empty<PreviewPart>(), context.ReportClick));

    private static void ComposeFirstLaunch(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        RichTextComponentBase[] text = UixSystemDialogs.FirstLaunchText(context.Capi, creative: false,
            link => context.ReportClick($"First launch: link {link.Href} (preview only)"), theme);
        UixFirstLaunchGeometry g = UixSystemDialogs.FirstLaunchGeometry(context.Capi, text, theme);
        (double x, double y) = row.Place($"First launch info ({g.Width} x {g.Height}, no title bar)", g.Width, g.Height);
        FrameWithoutTitle(composer, context, x, y, g.Width, g.Height);
        UixSystemDialogs.AddFirstLaunchContent(composer, g, new SystemDialogOrigin(x, y, "-preview-firstlaunch", Clip: false), text,
            Report(context, "First launch: Close & never show again"), Report(context, "First launch: Close"));
    }

    private static void ComposeDisconnected(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        string message = UixSystemDialogs.DisconnectedMessage(serverRunning: false);
        UixDisconnectedGeometry g = UixSystemDialogs.DisconnectedGeometry(message, theme);
        (double x, double y) = row.Place($"Host not responding ({g.Width} x {g.Height}, HUD)", g.Width, g.Height);
        FrameWithoutTitle(composer, context, x, y, g.Width, g.Height);
        UixSystemDialogs.AddDisconnectedContent(composer, g, new SystemDialogOrigin(x, y, "-preview-disconnected", Clip: false), message, theme, "12");
    }

    private static void ComposeConfirmRemapping(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        RichTextComponentBase[] text = UixSystemDialogs.RemapText(context.Capi, theme);
        UixConfirmRemappingGeometry g = UixSystemDialogs.ConfirmRemappingGeometry(context.Capi, text, theme);
        (double x, double y) = row.Place($"Confirm remapping ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Upgrade required", "Upgrade required"), g.Width, g.Height);
        UixSystemDialogs.AddConfirmRemappingContent(composer, g, new SystemDialogOrigin(x, y, "-preview-remap", Clip: false), text,
            on => context.ReportClick($"Confirm remapping: backup {(on ? "on" : "off")} (preview only)"),
            Report(context, "Confirm remapping: Remind me later"), Report(context, "Confirm remapping: No, Ignore"),
            Report(context, "Confirm remapping: Ok, Apply now"));
    }

    private static void ComposeStoryGenFailed(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixStoryGenFailedGeometry g = UixSystemDialogLayout.StoryGenFailed();
        (double x, double y) = row.Place($"Story generation failed ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Automatic Story Location Generation Failed", "Automatic Story Location Generation Failed"), g.Width, g.Height);
        UixSystemDialogs.AddStoryGenFailedContent(composer, context.Capi, g, new SystemDialogOrigin(x, y, "-preview-storygen", Clip: false),
            SampleStoryVtml, context.Theme);
    }

    /// <summary>The log viewer, its log well narrowed to the content width (vanilla's 946 would overflow the showcase: TODO-0177).</summary>
    private static void ComposeLogViewer(GuiComposer composer, ShowcaseViewContext context, Flow row, double width)
    {
        UixTheme theme = context.Theme;
        UixLogViewerGeometry g = UixSystemDialogs.LogViewerGeometry(theme, (float)width);
        float full = UixSystemDialogs.LogViewerGeometry(theme).Width;
        string size = g.Width < full ? $"{g.Width} x {g.Height}, narrowed to fit; in game {full} wide" : $"{g.Width} x {g.Height}";
        (double x, double y) = row.Place($"Log viewer ({size})", g.Width, g.Height);
        Frame(composer, context, x, y, "Log Viewer", g.Width, g.Height);
        UixSystemDialogs.AddLogViewerContent(composer, g, new SystemDialogOrigin(x, y, "-preview-logviewer", Clip: false), theme,
            Report(context, "Log viewer: Close"), SampleLog);
    }
}
