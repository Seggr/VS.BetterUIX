using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The HUD section of the Interfaces view (batch 2): REAL vanilla HUD elements drawn through the tier-B restyles
/// (<c>AddStatbar</c> / <c>AddInvStatbar</c>, <c>AddGameOverlay</c>, <c>HotkeyComponent.DrawHotkey</c>,
/// <c>DrawWorldInteractionUtil.drawHelp</c>, <c>GuiElementItemstackInfo</c>), a <see cref="UixStatbar"/> for converted windows, and
/// buttons that raise the real in-game error / discovery HUDs. Mirrors the playground's HUD section.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>Demo sizes (unscaled; the HUD bars are 348.5 x 10 in game).</summary>
    private const double HudBarWidth = 300;
    private const double HudBarHeight = 10;
    private const double HudOverlayWidth = 200;
    private const double HudOverlayHeight = 58;
    private const double HudLightWidth = 220;
    private const double HudLightHeight = 90;
    private const double HudHelpWidth = 300;
    private const double HudHelpHeight = 36;
    private const double HudTooltipReserve = 200;
    private const double NutritionReserve = 8;
    private const double HudBlockInfoWidth = 280;
    private const double HudBlockInfoHeight = 86; // two detail lines at the theme sm size (15, 1.35 line height) fit

    /// <summary>Vanilla HudBosshealthBars geometry: the name box (200 x 20 at 0, 0) and the bar (0, 18, width x 14).</summary>
    private const double BossLabelHeight = 20;
    private const double BossBarTop = 18;
    private const double BossBarHeight = 14;

    /// <summary>Sample nutrition levels for the showcase strip (out of a maxsaturation of 1500; same as the playground).</summary>
    private static readonly UixNutritionLevels ShowcaseNutrition = new(900f, 420f, 1250f, 260f, 0f, 1500f);

    /// <summary>
    /// Sample HydrateOrDiedrate deficit for the split satiety demo (TODO-0471; same as the playground): 420 of a maxsaturation of 1500, filled
    /// right to left; the flash flag toggles every 2.5 s like the mod's while the deficit is severe, so the strip pulses every 5 s.
    /// </summary>
    private static HydrateOrDiedrateDeficitStrip.Sample ShowcaseDeficitSample()
        => new(420f, 0f, 1500f, RightToLeft: true, ShouldFlash: Environment.TickCount64 / 2500 % 2 == 0, ShowValueOnHover: false, null,
            Environment.TickCount64);

    /// <summary>A mod's own bar colour (kept as given by the restyle).</summary>
    private static readonly double[] ModBarColor = { 0.25, 0.55, 0.85, 1.0 };

    /// <summary>HydrateOrDiedrate 2.5.12's thirst bar colour (<c>HudElementThirstBar</c>: teal at alpha 0.5), for the extra HUD bar demo.</summary>
    private static readonly double[] ExtraBarColor = { 0.0, 0.4, 0.5, 0.5 };

    /// <summary>The demo's extra HUD bar class (TODO-0469), the one HydrateOrDiedrate's thirst bar gets in game.</summary>
    private static readonly string ExtraBarClass = UixExtraStatbarStyles.ClassName("hydrateordiedrate", "thirststatsbar");

    /// <summary>Sample tutorial steps (plain VTML with a hotkey; the real ones are the tutorial-firststeps-* lang entries).</summary>
    private const string TutorialCurrentStepVtml =
        "Nice! Now find 3 sticks, found on the ground in forests or when breaking leaves with branches inside. Press <hk>inventorydialog</hk> to see what you carry.";

    private const string TutorialDoneStepVtml = "Find 3 knappable stones found loosely on the ground and collect them.";

    private static void ComposeHudSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        ICoreClientAPI capi = context.Capi;
        y = t.Header(composer, "HUD (batch 2: global restyle + HUD replacements)", 0, y, width);
        y = t.Hint(composer, "REAL vanilla HUD elements drawn through RestyleStatbars / RestyleGameOverlays / RestyleKeyHints / RestyleItemTooltips / RestyleTutorialHud (tutorial step text, 10 px off the right edge in game); UixStatbar is the themed bar for converted windows. Health flashes every 4 s after a hit (previous-value ghost), oxygen shows a future value, satiety fills right to left, the blue bar keeps a mod's own colour (in a dialog), the teal bar is an extra HUD status bar such as HydrateOrDiedrate's thirst bar (its own style class hud.statbar.{mod}.{key}, default: its colour made opaque; it fades with the vitals in cinematic mode). The split satiety bar is the HUD's with HydrateOrDiedrate (RestyleHydrateOrDiedrateDeficitBar), still one bar (one track, no divider, the satiety ticks through both parts): that mod's nutrition-deficit strip in the top third of the fill (its own class, default: its orange made opaque; it pulses while the deficit is severe), satiety in the bottom two thirds, the nutrition bar (ShowNutritionBar) under it as in game. Hover a bar for its value (the top third: the deficit).", 0, y, width);
        y = t.Hint(composer, "The boss bar shows HudBosshealthBars' name label in the RestyleBossBarLabel font (style class bossbar.label: theme medium face, outline) above a real boss stat bar.", 0, y, width);
        y = t.Hint(composer, "The buttons raise the real in-game error (ReplaceIngameError: danger toast, hides after 5 s), discovery banner (ReplaceIngameDiscovery) and cinematic title cards (CinematicTitleCards: titlecard.* classes; a sample card, then a storm card queued behind it) at their in-game place, and the cinematic overlay's fade through black (CinematicFadeTransitions, class cinematic.fade) and letterbox bars (CinematicLetterbox, class cinematic.letterbox; they also hide the HUD while up).", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);

        // Stat bars: real vanilla elements (restyled in place) + one UixStatbar.
        var bars = new List<(string Key, float Value, float Max, float Interval)>();
        (double x, double by) = row.Place("AddStatbar health", HudBarWidth, HudBarHeight);
        ElementBounds healthBounds = ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight);
        composer.AddStatbar(healthBounds, GuiStyle.HealthBarColor, "hud-health");
        bars.Add(("hud-health", 2.5f, 15f, 1f));
        (x, by) = row.Place("AddStatbar oxygen (hideable)", HudBarWidth, HudBarHeight);
        composer.AddStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), GuiStyle.OxygenBarColor, true, "hud-oxygen");
        bars.Add(("hud-oxygen", 9000f, 40000f, 1000f));
        (x, by) = row.Place("AddInvStatbar satiety", HudBarWidth, HudBarHeight);
        composer.AddInvStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), GuiStyle.FoodBarColor, "hud-satiety");
        bars.Add(("hud-satiety", 1120f, 1500f, 100f));
        // ShowNutritionBar: a satiety bar with the stacked food-category strip flush under it (hover the strip for percentages).
        (x, by) = row.Place("Nutrition bar (ShowNutritionBar; hover the strip)", HudBarWidth, HudBarHeight + NutritionReserve);
        composer.AddInvStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), GuiStyle.FoodBarColor, "hud-nutrition-satiety");
        bars.Add(("hud-nutrition-satiety", 1120f, 1500f, 100f));
        composer.AddInteractiveElement(new ShowcaseNutritionStrip(capi, composer, "hud-nutrition-satiety", ShowcaseNutrition));
        // TODO-0471 (RestyleHydrateOrDiedrateDeficitBar): the satiety bar split like the HUD's with HydrateOrDiedrate, one bar with its
        // nutrition-deficit strip (class hud.statbar.hydrateordiedrate.nutritiondeficitstatbar) in the top third of the fill; it pulses like a
        // severe deficit (flag 2.5 s on / off). With the nutrition bar under it, as in game with both on (the split never moves it).
        (x, by) = row.Place("HydrateOrDiedrate deficit strip (class " + UixHydrateOrDiedrateDeficitStyles.ClassName + ") + nutrition bar",
            HudBarWidth, HudBarHeight + NutritionReserve);
        composer.AddInvStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), GuiStyle.FoodBarColor, "hud-hod-satiety");
        if (composer.GetStatbar("hud-hod-satiety") is { } hodSatiety)
        {
            HydrateOrDiedrateDeficitStrip.Adopt(hodSatiety, ShowcaseDeficitSample);
        }
        bars.Add(("hud-hod-satiety", 1120f, 1500f, 100f));
        composer.AddInteractiveElement(new ShowcaseNutritionStrip(capi, composer, "hud-hod-satiety", ShowcaseNutrition));
        (x, by) = row.Place("AddStatbar mod colour", HudBarWidth, HudBarHeight);
        composer.AddStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), ModBarColor, "hud-mod");
        bars.Add(("hud-mod", 37f, 50f, 5f));
        // TODO-0469: an extra HUD status bar (another mod's vitals-like bar) fills through its own class, default = its colour made opaque.
        (x, by) = row.Place("Extra HUD bar (class " + ExtraBarClass + ")", HudBarWidth, HudBarHeight);
        composer.AddInvStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), ExtraBarColor, "hud-extra");
        if (composer.GetStatbar("hud-extra") is { } extraBar)
        {
            HudExtraStatbars.Adopt(extraBar, ExtraBarClass);
        }
        bars.Add(("hud-extra", 1120f, 1500f, 100f));
        (x, by) = row.Place("UixStatbar (converted)", HudBarWidth, HudBarHeight);
        composer.AddUixStatbar(ElementBounds.Fixed(x, by, HudBarWidth, HudBarHeight), GuiStyle.FoodBarColor, key: "hud-uix");
        bars.Add(("hud-uix", 600f, 1500f, 100f));

        // Boss bar: vanilla HudBosshealthBars' real elements and geometry (name static text above a HealthBarColor stat bar, line
        // interval 1), the name in the RestyleBossBarLabel font (bossbar.label) and the bar through RestyleStatbars.
        (x, by) = row.Place("Boss bar label (RestyleBossBarLabel)", HudBarWidth, BossBarTop + BossBarHeight);
        string bossName = L("game:erel-boss-name-present", "Erel");
        CairoFont bossFont = BossBarLabelPatch.CreateFont(context.Theme, UixPixel.SafeScale(RuntimeEnv.GUIScale));
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudBarWidth, BossLabelHeight), 0,
            b => new GuiElementStaticText(capi, bossName, EnumTextOrientation.Left, b, bossFont)));
        composer.AddStatbar(ElementBounds.Fixed(x, by + BossBarTop, HudBarWidth, BossBarHeight), GuiStyle.HealthBarColor, "hud-boss");
        bars.Add(("hud-boss", 186f, 300f, 1f));

        // Game overlays (static: hosted so they scroll with the view).
        (x, by) = row.Place("AddGameOverlay (coordinates)", HudOverlayWidth, HudOverlayHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudOverlayWidth, HudOverlayHeight), 0,
            b => new GuiElementGameOverlay(capi, b, GuiStyle.DialogDefaultBgColor)));
        (x, by) = row.Place("AddGameOverlay light (chat, tutorial)", HudLightWidth, HudLightHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudLightWidth, HudLightHeight), 0,
            b => new GuiElementGameOverlay(capi, b, GuiStyle.DialogLightBgColor)));
        // Block / entity info HUD text (RestyleBlockInfoHud): vanilla's layout with the fonts the HUD patch hands vanilla.
        (x, by) = row.Place("Block info HUD text (RestyleBlockInfoHud; Ctrl+B in game)", HudBlockInfoWidth, HudBlockInfoHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudBlockInfoWidth, HudBlockInfoHeight), 0,
            b => BlockInfoPreview(capi, b)));

        // Tutorial HUD (RestyleTutorialHud): vanilla's light overlay + 300 x 200 rich text, the steps built by the restyle's own step
        // builder (tutorial.step / tutorial.step.done / tutorial.check) from sample VTML: the current step first, then a finished one.
        double pad = GuiStyle.ElementToDialogPadding / 2.0;
        double tutorialWidth = UixTutorialHudLayout.TextWidth + 2 * pad;
        double tutorialHeight = UixTutorialHudLayout.TextHeight + 2 * pad;
        (x, by) = row.Place("Tutorial HUD (RestyleTutorialHud, sample steps)", tutorialWidth, tutorialHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, tutorialWidth, tutorialHeight), 0,
            b => new GuiElementGameOverlay(capi, b, GuiStyle.DialogLightBgColor)));
        var tutorialSteps = new List<RichTextComponentBase>();
        TutorialHudPatch.AddStep(tutorialSteps, capi, context.Theme, false, font => VtmlUtil.Richtextify(capi, TutorialCurrentStepVtml, font));
        TutorialHudPatch.AddStep(tutorialSteps, capi, context.Theme, true, font => VtmlUtil.Richtextify(capi, TutorialDoneStepVtml, font));
        composer.AddRichtext(tutorialSteps.ToArray(),
            ElementBounds.Fixed(x + pad, by + pad, UixTutorialHudLayout.TextWidth, UixTutorialHudLayout.TextHeight), "hud-tutorial");

        // Key hints: the real static HotkeyComponent.DrawHotkey and DrawWorldInteractionUtil.drawHelp.
        (x, by) = row.Place("HotkeyComponent.DrawHotkey", HudHelpWidth, HudHelpHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudHelpWidth, HudHelpHeight), 0,
            b => new GuiElementCustomDraw(capi, b, (ctx, _, bounds) => DrawHotkeyChips(capi, ctx, bounds))));
        (x, by) = row.Place("drawHelp: Shift + right mouse", HudHelpWidth, HudHelpHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudHelpWidth, HudHelpHeight), 0,
            b => new GuiElementCustomDraw(capi, b, (ctx, surface, bounds) => DrawHelpLine(capi, ctx, surface, bounds,
                new WorldInteraction { ActionLangCode = "blockhelp-firepit-refuel", HotKeyCode = "shift", MouseButton = EnumMouseButton.Right }))));
        (x, by) = row.Place("drawHelp: item well + right mouse", HudHelpWidth, HudHelpHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, by, HudHelpWidth, HudHelpHeight), 0,
            b => new GuiElementCustomDraw(capi, b, (ctx, surface, bounds) => DrawHelpLine(capi, ctx, surface, bounds,
                new WorldInteraction { ActionLangCode = "blockhelp-firepit-ignite", MouseButton = EnumMouseButton.Right, RequireFreeHand = true }))));

        // Item tooltip: the real GuiElementItemstackInfo (vanilla bounds: BoxWidth wide, padding 10).
        ItemSlot? tooltipSlot = null;
        double tooltipWidth = GuiElementItemstackInfo.BoxWidth + 20;
        (x, by) = row.Place("GuiElementItemstackInfo (item tooltip)", tooltipWidth, HudTooltipReserve);
        if (InventoryView.Stack(capi, new InventoryView.SampleItem(0, "game:pickaxe-copper", false, 1, 0.75f)) is { } stack)
        {
            var inventory = new DummyInventory(capi, 1);
            inventory[0].Itemstack = stack;
            tooltipSlot = inventory[0];
            composer.AddInteractiveElement(new GuiElementItemstackInfo(capi,
                ElementBounds.Fixed(x, by, GuiElementItemstackInfo.BoxWidth, 0).WithFixedPadding(10),
                slot => slot.GetStackDescription(capi.World, false)), "hud-tooltip");
        }
        else
        {
            t.Hint(composer, "(game:pickaxe-copper is not available)", x, by, tooltipWidth);
        }

        // The real error / discovery HUDs.
        (x, by) = row.Place("HUD replacements", 200, 202);
        composer.AddUixButton("Trigger in-game error", () =>
        {
            capi.TriggerIngameError(context, "showcase", L("ingameerror-noprivilege-buildbreak-tobias", "I cannot build or destroy here. It belongs to Tobias."));
            context.ReportClick("In-game error raised");
            return true;
        }, ElementBounds.Fixed(x, by, 200, 34), UixButtonVariant.Secondary);
        composer.AddUixButton("Trigger discovery", () =>
        {
            string text = Lang.HasTranslation("ingamediscovery-lore-blindbatrickhart")
                ? Lang.Get("ingamediscovery-lore-blindbatrickhart", 2, 6)
                : "Discovered lore 'Blind Bat Rickhart', Part 2 / 6";
            capi.TriggerIngameDiscovery(context, "showcase", text);
            context.ReportClick("Discovery raised");
            return true;
        }, ElementBounds.Fixed(x, by + 42, 200, 34), UixButtonVariant.Secondary);
        // The real cinematic title card overlay (CinematicTitleCards): a sample card, then a storm card behind it (they queue).
        composer.AddUixButton("Trigger title cards", () =>
        {
            bool shown = CinematicTitleCardPatch.Show(new UixTitleCard(
                L("betteruix:titlecard-showcase-title", "The Resonance Archives"),
                L("betteruix:titlecard-showcase-subtitle", "a library of lost voices")));
            CinematicTitleCardPatch.Show(new UixTitleCard(
                L("game:A heavy temporal storm is approaching", "A heavy temporal storm is approaching"), null, UixTitleCardKind.Storm));
            context.ReportClick(shown || CinematicTitleCardPatch.IsActive ? "Title cards queued" : "Title cards are off (CinematicTitleCards)");
            return true;
        }, ElementBounds.Fixed(x, by + 84, 200, 34), UixButtonVariant.Secondary);
        // The real cinematic overlay (CinematicFadeTransitions / CinematicLetterbox): a fade through black and a few seconds of letterbox.
        composer.AddUixButton("Trigger fade", () =>
        {
            context.ReportClick(CinematicTransitionPatch.ShowcaseFade() ? "Fade through black" : "Fades are off (CinematicFadeTransitions)");
            return true;
        }, ElementBounds.Fixed(x, by + 126, 200, 34), UixButtonVariant.Secondary);
        composer.AddUixButton("Trigger letterbox", () =>
        {
            context.ReportClick(CinematicTransitionPatch.ShowcaseLetterbox() ? "Letterbox shown" : "Letterbox is off (CinematicLetterbox)");
            return true;
        }, ElementBounds.Fixed(x, by + 168, 200, 34), UixButtonVariant.Secondary);

        // Values (needs calculated bounds) and the periodic flash: after the bars, at the health bar's place so it renders with it.
        composer.AddInteractiveElement(new ShowcaseHudFeeder(capi, composer, healthBounds.FlatCopy(), bars, tooltipSlot));
        row.End();
    }

    private static void DrawHotkeyChips(ICoreClientAPI capi, Context ctx, ElementBounds bounds)
    {
        CairoFont font = CairoFont.WhiteSmallText();
        font.SetupContext(ctx);
        double textHeight = font.GetFontExtents().Height;
        double plus = font.GetTextExtents("+").Width;
        int lineHeight = (int)textHeight;
        double x = bounds.drawX;
        double y = bounds.drawY + 4;
        // Vanilla's own call pattern (HotkeyComponent.GenHotkeyTexture: spacing 3, padding 4).
        foreach (string key in new[] { "Ctrl", "Shift", "E" })
        {
            x = HotkeyComponent.DrawHotkey(capi, key, x, y, ctx, font, lineHeight, textHeight, plus, 3.0, 4.0, font.Color);
        }
    }

    /// <summary>
    /// The block info HUD as vanilla composes it (<c>HudElementBlockAndEntityInfo.ComposeBlockInfoHud</c>: game overlay padded 5, title
    /// 24 high, detail 10 below) with the fonts <see cref="BlockInfoHudPatch"/> gives vanilla (themed while RestyleBlockInfoHud is on).
    /// The in-game detail is rich text (VTML, links, icons); the static preview draws it as plain text in the same base font.
    /// </summary>
    private static GuiElement BlockInfoPreview(ICoreClientAPI capi, ElementBounds bounds)
    {
        const double pad = 5;
        var overlay = new GuiElementGameOverlay(capi, bounds, GuiStyle.DialogDefaultBgColor);
        ElementBounds titleBounds = ElementBounds.Fixed(pad, pad, HudBlockInfoWidth - 2 * pad, 24);
        ElementBounds detailBounds = titleBounds.BelowCopy(0, 10).WithFixedHeight(HudBlockInfoHeight - 2 * pad - 34);
        bounds.WithChildren(titleBounds, detailBounds);
        var title = new GuiElementStaticText(capi, L("block-rock-granite", "Granite"), EnumTextOrientation.Left, titleBounds,
            BlockInfoHudPatch.CreateTitleFont());
        var detail = new GuiElementStaticText(capi, "Requires tool tier 2 (Copper) to break\nTemperature: 20°C", EnumTextOrientation.Left,
            detailBounds, BlockInfoHudPatch.CreateDetailFont());
        return new GuiElementCustomDraw(capi, bounds, (ctx, surface, _) =>
        {
            overlay.ComposeElements(ctx, surface);
            title.ComposeElements(ctx, surface);
            detail.ComposeElements(ctx, surface);
        });
    }

    /// <summary>Calls the real (internal) DrawWorldInteractionUtil.drawHelp for one line; logs and draws nothing when unavailable.</summary>
    private static void DrawHelpLine(ICoreClientAPI capi, Context ctx, ImageSurface surface, ElementBounds bounds, WorldInteraction wi)
    {
        try
        {
            Type? type = AccessTools.TypeByName("Vintagestory.Client.NoObf.DrawWorldInteractionUtil");
            ConstructorInfo? ctor = type is null ? null
                : AccessTools.Constructor(type, new[] { typeof(ICoreClientAPI), typeof(GuiDialog.DlgComposers), typeof(string) });
            MethodInfo? draw = type is null ? null : AccessTools.Method(type, "drawHelp");
            if (ctor is null || draw is null)
            {
                return;
            }
            object util = ctor.Invoke(new object?[] { capi, null, "-showcase" });
            double lineHeight = GuiElement.scaled(30.0);
            draw.Invoke(util, new object?[] { ctx, surface, bounds, null, lineHeight, wi });
        }
        catch (Exception ex)
        {
            capi.Logger.Warning("[BetterUIX] Showcase interaction help preview failed: {0}", ex.Message);
        }
    }
}

/// <summary>
/// Feeds the showcase's real HUD elements once their bounds are calculated (values, line intervals, previous / future values,
/// the tooltip's slot) and re-arms the health bar's flash and previous-value ghost every few seconds. Invisible; placed at the
/// health bar so it renders (and ticks) whenever the bars are on screen.
/// </summary>
internal sealed class ShowcaseHudFeeder : UixElement
{
    private const long RearmMs = 4000;
    private const float HealthPrevious = 8f;
    private const float OxygenFuture = 14000f;

    private readonly IReadOnlyList<(string Key, float Value, float Max, float Interval)> bars;
    private readonly ItemSlot? tooltipSlot;
    private readonly GuiComposer composer;
    private long lastArm;

    public ShowcaseHudFeeder(ICoreClientAPI capi, GuiComposer composer, ElementBounds bounds, IReadOnlyList<(string, float, float, float)> bars,
        ItemSlot? tooltipSlot)
        : base(capi, bounds, UixFeedbackStyles.PanelClass)
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        this.bars = bars ?? throw new ArgumentNullException(nameof(bars));
        this.tooltipSlot = tooltipSlot;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        foreach ((string key, float value, float max, float interval) in bars)
        {
            if (composer.GetElement(key) is GuiElementStatbar bar)
            {
                bar.Bounds.CalcWorldBounds();
                bar.SetLineInterval(interval);
                bar.SetValues(value, 0f, max);
            }
        }
        if (composer.GetElement("hud-oxygen") is GuiElementStatbar oxygen)
        {
            oxygen.SetFutureValues(OxygenFuture, 1f);
        }
        if (tooltipSlot is not null && composer.GetElement("hud-tooltip") is GuiElementItemstackInfo info)
        {
            info.Bounds.CalcWorldBounds();
            info.SetSourceSlot(tooltipSlot, forceRecompose: true);
        }
        Arm();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (api.World.ElapsedMilliseconds - lastArm >= RearmMs)
        {
            Arm();
        }
    }

    /// <summary>A hit on the health bar: previous value shown (and later shrinking) plus the low-value flash.</summary>
    private void Arm()
    {
        lastArm = api.World.ElapsedMilliseconds;
        if (composer.GetElement("hud-health") is not GuiElementStatbar health)
        {
            return;
        }
        long now = api.World.ElapsedMilliseconds;
        health.SetPrevValue(HealthPrevious, now, () => api.World.ElapsedMilliseconds);
        health.SetValues(2.5f, 0f, 15f);
        health.ShouldFlash = true;
        health.FlashTime = 0f;
    }
}

/// <summary>
/// The showcase's nutrition strip: draws <see cref="UixNutritionBarRenderer"/> under the satiety bar <c>barKey</c> with fixed
/// sample levels (the HUD patch reads the player's hunger tree instead) and its hover tooltip. Rendered after the bar.
/// </summary>
internal sealed class ShowcaseNutritionStrip : UixPassiveElement
{
    private static readonly string[] LangKeys =
    {
        "playerinfo-nutrition-Freeza", "playerinfo-nutrition-Vegita", "playerinfo-nutrition-Krillin", "playerinfo-nutrition-Cell",
        "playerinfo-nutrition-Dairy",
    };

    private readonly GuiComposer composer;
    private readonly string barKey;
    private readonly UixNutritionLevels levels;
    private readonly UixNutritionBarRenderer renderer = new();
    private string[]? labels;

    public ShowcaseNutritionStrip(ICoreClientAPI capi, GuiComposer composer, string barKey, UixNutritionLevels levels)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        this.barKey = barKey;
        this.levels = levels;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (UixRuntime.Current is not { } runtime || composer.GetElement(barKey) is not GuiElementStatbar bar)
        {
            return;
        }
        ElementBounds b = bar.Bounds;
        var rect = new BetterUIX.Controls.Rendering.UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
        var strip = renderer.Draw(runtime, rect, levels, rightToLeft: true);
        labels ??= Array.ConvertAll(LangKeys, key => Lang.Get(key));
        renderer.DrawTooltip(api, runtime, strip, levels, labels);
    }

    public override void Dispose()
    {
        base.Dispose();
        renderer.Dispose();
    }
}
