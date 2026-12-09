using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The pause (escape) menu section of the Interfaces view (SH-01; RestylePauseMenu): the restyled home screen and the open-to-internet
/// confirm, composed by the REAL builder (<see cref="UixPauseMenuBuilder.ComposeHome"/> / <see cref="UixPauseMenuBuilder.ComposeConfirm"/>:
/// <see cref="UixPauseMenuLayout"/>, <see cref="UixPauseConfirmLayout"/>, the <c>pause.*</c> classes of <see cref="UixPauseMenuStyles"/>,
/// ornate <c>button.ornate.adventure</c> buttons, vanilla rich text hosting lines and a vanilla switch) on stages that stand in for
/// the game window. Sample states like the playground's pause menu section (<c>js/views/ingame-pause.js</c>): vanilla's strings, button
/// row tops as <c>EscapeMenuHome</c> places them (grouped by <see cref="UixPauseMenuLayout.GroupBreaks"/>). Buttons, links and the
/// switch only report the click.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>A home stage (unscaled): room for the 388 wide panel plus the 24 margin on each side.</summary>
    private const double PauseStageWidth = 440;

    /// <summary>The confirm stage (unscaled): room for its 548 wide panel plus the margins.</summary>
    private const double PauseConfirmStageWidth = 600;

    /// <summary>
    /// Height of every stage (unscaled): the tallest sample panel (two hosting lines, five buttons in three groups) is 452, 486 when
    /// a hosting line wraps to two rows; with the 24 margins it still fits without shrinking a gap.
    /// </summary>
    private const double PauseStageHeight = 540;

    /// <summary>The stage's "screen" draws before the scrim (draw order -0.3).</summary>
    private const double PauseStageDrawOrder = -0.4;

    /// <summary>Vanilla's menu button row pitch (<c>ElementStdBounds.MenuButton</c>: 80 x row; playground <c>PAUSE_MOCK.menuButtonRow</c>).</summary>
    private const float PauseMenuRow = 80f;

    private static double ComposePauseMenuSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Pause menu (UixPauseMenuLayout / UixPauseConfirmLayout / UixPauseMenuStyles)", 0, y, width);
        y = t.Hint(composer, "The restyled escape menu (RestylePauseMenu) composed by the real builder: the scrim (pause.scrim) dims the screen, a translucent panel (pause.panel) centred in the window holds the heading (pause.heading), vanilla's hosting lines (pause.status, .ok, .warn; hover the info icon for vanilla's hover text) and the ornate buttons (button.ornate.adventure) in vanilla's order and groups.", 0, y, width);
        y = t.Hint(composer, "Open to LAN / Internet ask first in the same panel family (pause.body; the advertise switch is vanilla's, drawn by RestyleSwitches). Preview only: each stage stands in for the game window; buttons, the reveal-ip links and the switch report the click.", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        // Vanilla's internet hosting line before the ip is revealed; the private-IP warning appends "...?".
        string inetHosting = PauseL("singleplayer-hosting-inet", "Hosting internet game at (<a href=\"revealip\">click to reveal ip</a>){1}", "", "");
        string inetPrivate = PauseL("singleplayer-hosting-inet", "Hosting internet game at (<a href=\"revealip\">click to reveal ip</a>){1}", "", "...?");

        ComposePauseHome(composer, context, row, width, "Singleplayer, survival", "-preview-pause-sp",
            PauseL("game-ispaused", "Game is now Paused"), Array.Empty<PauseStatusInfo>(), new[]
            {
                PauseButton(context, 0, PauseL("pause-back2game", "Back to Game"), 1f, "Back to Game: closes the menu, the game resumes"),
                PauseButton(context, 1, PauseL("mainmenu-settings", "Settings"), 1.5f, "Settings: the settings window opens in this dialog"),
                PauseButton(context, 2, PauseL("pause-open2lan", "Open to LAN"), 2.35f, "Open to LAN: asks first (the confirm)"),
                PauseButton(context, 3, PauseL("pause-survivalguide", "Survival Guide"), 2.8f, "Survival Guide: opens the handbook at the starter guide"),
                PauseButton(context, 4, PauseL("pause-savequit", "Save & Leave world"), 3.8f, "Save & Leave world: saves and leaves to the main menu"),
            });

        ComposePauseHome(composer, context, row, width, "Opened to Internet, advertised", "-preview-pause-ok",
            PauseL("game-isrunning", "Game is still running"), new[]
            {
                PauseLanLine(context),
                new PauseStatusInfo(UixPauseMenuBuilder.InternetHostTextKey, inetHosting,PauseReveal(context, "internet"), UixPauseStatusTone.Ok, 0f)
                {
                    Tip = PauseL("Registration at the master server successfull and external connections are working!",
                        "Registration at the master server successful and external connections are working!"),
                },
            }, PauseRunningButtons(context, withModButton: false));

        ComposePauseHome(composer, context, row, width, "Private IP (warning) + another mod's button", "-preview-pause-warn",
            PauseL("game-isrunning", "Game is still running"), new[]
            {
                PauseLanLine(context),
                new PauseStatusInfo(UixPauseMenuBuilder.InternetHostTextKey, inetPrivate, PauseReveal(context, "internet"), UixPauseStatusTone.Warn, 0f)
                {
                    Tip = PauseL("opentolan-foundnatprivate", "The port forward was successful, but the router returned a private IP address."),
                },
            }, PauseRunningButtons(context, withModButton: true));

        ComposePauseConfirm(composer, context, row, width);
        return row.End();
    }

    /// <summary>One home stage: the stand-in screen, then the real composition at the stage's origin.</summary>
    private static void ComposePauseHome(GuiComposer composer, ShowcaseViewContext context, Flow row, double width, string caption, string suffix,
        string heading, PauseStatusInfo[] statuses, PauseButtonInfo[] buttons)
    {
        (double x, double y, float scale, float w, float h) = PauseStage(composer, context, row, width, caption, PauseStageWidth);
        UixPauseMenuBuilder.ComposeHome(context.Capi, composer, new PauseMenuOrigin(x, y, suffix, UixZ.Base), w, h, scale, heading, statuses, buttons);
    }

    /// <summary>The open-to-internet confirm (with the advertise switch, on like vanilla's default).</summary>
    private static void ComposePauseConfirm(GuiComposer composer, ShowcaseViewContext context, Flow row, double width)
    {
        (double x, double y, float scale, float w, float h) = PauseStage(composer, context, row, width, "Confirm: Open to Internet",
            PauseConfirmStageWidth);
        var origin = new PauseMenuOrigin(x, y, "-preview-pause-confirm", UixZ.Base);
        UixPauseMenuBuilder.ComposeConfirm(context.Capi, composer, origin, w, h, scale,
            PauseL("Please Confirm", "Please Confirm"),
            PauseL("confirm-opentointernet", "Do you want to allow other remote players to connect to your server?"),
            PauseL("Publicly advertise the server for everyone to join", "Publicly advertise the server for everyone to join"),
            on => context.ReportClick($"Pause menu: advertise switch {(on ? "on" : "off")} (preview only)"),
            PauseButton(context, 0, PauseL("Cancel", "Cancel"), 0f, "Cancel: back to the pause menu"),
            PauseButton(context, 1, PauseL("Confirm", "Confirm"), 0f, "Confirm: opens to the internet, the menu shows the internet hosting line"));
        composer.GetSwitch(origin.Key(UixPauseMenuBuilder.SwitchKey)).On = true;
    }

    /// <summary>Places a stage (caption + stand-in screen) and returns its origin and its size in render pixels at the GUI scale.</summary>
    private static (double X, double Y, float Scale, float W, float H) PauseStage(GuiComposer composer, ShowcaseViewContext context, Flow row,
        double width, string caption, double stageWidth)
    {
        double stageW = Math.Min(width, stageWidth);
        (double x, double y) = row.Place(caption, stageW, PauseStageHeight);
        composer.AddInteractiveElement(new ShowcaseBackdrop(context.Capi, ElementBounds.Fixed(x, y, stageW, PauseStageHeight), PauseStageDrawOrder,
            dimmed: false));
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return (x, y, scale, (float)(stageW * scale), (float)(PauseStageHeight * scale));
    }

    /// <summary>The buttons while the game keeps running (opened to the internet): no LAN / Internet button.</summary>
    private static PauseButtonInfo[] PauseRunningButtons(ShowcaseViewContext context, bool withModButton)
    {
        // EscapeMenuHome's row tops (x 80): Back 1, Settings 1.5, Survival Guide 2.5, another mod's button tight under it, Save & Leave.
        float guide = 2.5f;
        float leave = withModButton ? guide + 1.5f : guide + 1f;
        var buttons = new List<PauseButtonInfo>
        {
            PauseButton(context, 0, PauseL("pause-back2game", "Back to Game"), 1f, "Back to Game: closes the menu"),
            PauseButton(context, 1, PauseL("mainmenu-settings", "Settings"), 1.5f, "Settings: the settings window opens in this dialog"),
            PauseButton(context, 2, PauseL("pause-survivalguide", "Survival Guide"), guide, "Survival Guide: opens the handbook at the starter guide"),
            PauseButton(context, 3, PauseL("pause-savequit", "Save & Leave world"), leave, "Save & Leave world: saves and leaves to the main menu"),
        };
        if (withModButton)
        {
            buttons.Add(PauseButton(context, 4, "Mod Settings", guide + 0.5f,
                "Another mod's button: drawn in the same look at the place its own bounds give it; its click handler is unchanged"));
        }
        return buttons.ToArray();
    }

    /// <summary>A button as vanilla composes it: a composer-generated key (so it becomes an ornate button) at a row top of 80 x row.</summary>
    private static PauseButtonInfo PauseButton(ShowcaseViewContext context, int index, string text, float row, string report)
        => new($"element-{index}", text, () =>
        {
            context.ReportClick($"Pause menu: {report} (preview only)");
            return true;
        }, true, row * PauseMenuRow);

    /// <summary>Vanilla's LAN hosting line (rich text <c>hosttext</c>) with its hover text.</summary>
    private static PauseStatusInfo PauseLanLine(ShowcaseViewContext context)
        => new(UixPauseMenuBuilder.HostTextKey, PauseL("singleplayer-hosting-local", "Hosting local game (<a href=\"revealip\">click to reveal ip</a>)"),
            PauseReveal(context, "local"), UixPauseStatusTone.Neutral, 0f)
        {
            Tip = PauseL("game-spidergame", "If your computer has multiple network cards or VPN software installed, this IP address may be incorrect."),
        };

    private static Action<LinkTextComponent> PauseReveal(ShowcaseViewContext context, string which)
        => _ => context.ReportClick($"Pause menu: reveal {which} ip (vanilla sets the rich text's new text; preview only)");

    /// <summary>The game's translation of <paramref name="key"/> formatted with <paramref name="args"/>, else the fallback.</summary>
    private static string PauseL(string key, string fallback, params object[] args)
        => Lang.HasTranslation(key) ? Lang.Get(key, args) : args.Length > 0 ? string.Format(fallback, args) : fallback;
}
