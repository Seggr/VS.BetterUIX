using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Restyle of the tutorial HUD (<see cref="HudTutorial"/>, survival; TODO-0139), behind <see cref="UixVanillaUiConfig.RestyleTutorialHud"/>:
/// a replacing PREFIX on <see cref="HudTutorial.loadHud"/> builds vanilla's composer (same key <c>tutorialhud</c>, light game overlay,
/// half padding, 300 x 200 rich text, RightMiddle 225 above the middle) <see cref="UixTutorialHudLayout.RightInset"/> off the right
/// screen edge, and the step text of <c>ModSystemTutorial.GetPageText(skipOld: true)</c> with the theme step classes
/// (<see cref="UixTutorialHudStyles"/>): newest step first, finished steps smaller (vanilla's 15 vs 18) in <c>tutorial.step.done</c> with
/// a <c>tutorial.check</c> checkmark and their links not clickable, the others in <c>tutorial.step</c>. Each step's own text
/// (<see cref="TutorialStepBase.GetText"/>: VTML, item stacks, hotkeys, links) is untouched; only the base font it is built from is
/// themed. The overlay panel itself stays the tier B game overlay restyle. Exact type only (mods' subclasses keep vanilla); a
/// theme change or a style registry change (<see cref="UixStyleRegistry.Generation"/>, e.g. a reloaded style document: compared once per
/// frame by an invisible element of the HUD's composer) reloads the open HUD (fonts and colours are baked into the rich text); any
/// failure logs once and leaves vanilla's loadHud.
/// </summary>
internal static class TutorialHudPatch
{
    public const string Name = "tutorial HUD restyle";

    /// <summary>Composer key of the invisible <see cref="StyleWatcher"/>.</summary>
    private const string WatcherKey = "betteruix-tutorial-watcher";

    private static readonly ConditionalWeakTable<HudTutorial, StrongBox<string>> PageCodes = new();
    private static AccessTools.FieldRef<ModSystemTutorial, ITutorial>? currentTutorialRef;
    private static UixRuntime? subscribedRuntime;
    private static bool reloadQueued;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? load = AccessTools.DeclaredMethod(typeof(HudTutorial), nameof(HudTutorial.loadHud), new[] { typeof(string) });
        if (load is null)
        {
            logger.Warning("[BetterUIX] {0}: HudTutorial.loadHud was not found; keeping the vanilla tutorial HUD.", Name);
            return null;
        }
        // Vanilla's GetPageText prefers the running tutorial over the page code; without the field the page code lookup is used.
        currentTutorialRef = AccessTools.Field(typeof(ModSystemTutorial), "currentTutorialInst") is not null
            ? AccessTools.FieldRefAccess<ModSystemTutorial, ITutorial>("currentTutorialInst")
            : null;
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleTutorialHud, UixTargetRole.Compose, load);
        harmony.Patch(load, prefix: VanillaCompat.LastPrefix(typeof(TutorialHudPatch), nameof(LoadHudPrefix)));
        return load;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool LoadHudPrefix(HudTutorial __instance, string __0, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        // Yield mode re-evaluated once per load (a page change), like a dialog open.
        if (__instance.GetType() != typeof(HudTutorial) || VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.RestyleTutorialHud)
            || LegacyRestyle.Runtime(Name, c => c.RestyleTutorialHud) is not { } runtime
            || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            ICoreClientAPI capi = host.Api;
            if (FindTutorial(capi, __0) is not { } tutorial)
            {
                return true; // vanilla's own behaviour (and error) for an unknown page
            }
            RichTextComponentBase[] text = PageText(capi, runtime.Theme, tutorial.GetTutorialSteps(true));

            ElementBounds textBounds = ElementBounds.Fixed(0.0, 0.0, UixTutorialHudLayout.TextWidth, UixTutorialHudLayout.TextHeight);
            ElementBounds bgBounds = new ElementBounds().WithSizing(ElementSizing.FitToChildren).WithFixedPadding(GuiStyle.ElementToDialogPadding / 2.0);
            bgBounds.WithChildren(textBounds);
            ElementBounds dialogBounds = bgBounds.ForkBoundingParent().WithAlignment(EnumDialogArea.RightMiddle)
                .WithFixedPosition(UixTutorialHudLayout.OffsetX, UixTutorialHudLayout.OffsetY);

            __instance.SingleComposer?.Dispose();
            __instance.SingleComposer = capi.Gui.CreateCompo(UixTutorialHudLayout.ComposerKey, dialogBounds)
                .AddGameOverlay(bgBounds, GuiStyle.DialogLightBgColor)
                .AddRichtext(text, textBounds, UixTutorialHudLayout.RichTextKey)
                .AddInteractiveElement(new StyleWatcher(capi), WatcherKey)
                .Compose();
            PageCodes.AddOrUpdate(__instance, new StrongBox<string>(__0));
            EnsureThemeSubscription(runtime);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true; // vanilla rebuilds the composer (it disposes ours by key)
        }
    }

    /// <summary>The tutorial vanilla's <c>GetPageText</c> would read: the running one, else the one named by the page code.</summary>
    private static ITutorial? FindTutorial(ICoreClientAPI capi, string? pageCode)
    {
        ModSystemTutorial? system = capi.ModLoader.GetModSystem<ModSystemTutorial>();
        if (system is null)
        {
            return null;
        }
        if (currentTutorialRef is not null && currentTutorialRef(system) is { } current)
        {
            return current;
        }
        return UixTutorialHudLayout.TutorialKey(pageCode) is { } key && system.Tutorials.TryGetValue(key, out ITutorial? byCode) ? byCode : null;
    }

    /// <summary>
    /// The HUD page text of <paramref name="steps"/> (vanilla order: <c>GetTutorialSteps</c> reversed, so the newest step is first), each
    /// step followed by a line break, like <c>ModSystemTutorial.GetPageText</c> with themed step fonts.
    /// </summary>
    public static RichTextComponentBase[] PageText(ICoreClientAPI capi, UixTheme theme, IEnumerable<TutorialStepBase> steps)
    {
        var ordered = new List<TutorialStepBase>(steps);
        ordered.Reverse();
        var components = new List<RichTextComponentBase>();
        foreach (TutorialStepBase step in ordered)
        {
            AddStep(components, capi, theme, step.Complete, step.GetText);
        }
        return components.ToArray();
    }

    /// <summary>
    /// Appends one step: for a finished step the checkmark (<see cref="UixTutorialHudStyles.CheckClass"/>) and the step text with its
    /// links made not clickable, else the step text; then a line break. <paramref name="getText"/> builds the step's components from
    /// the themed base font (<see cref="StepFont"/>). Also used by the showcase demo with sample VTML.
    /// </summary>
    public static void AddStep(List<RichTextComponentBase> into, ICoreClientAPI capi, UixTheme theme, bool complete,
        System.Func<CairoFont, RichTextComponentBase[]> getText)
    {
        CairoFont font = StepFont(theme, complete);
        if (complete)
        {
            CairoFont checkFont = font.Clone();
            checkFont.Color = UixTutorialHudStyles.CheckColor(theme).ToDoubles();
            into.AddRange(VtmlUtil.Richtextify(capi, $"<icon path=\"{UixTutorialHudLayout.CheckIconPath}\"></icon>", checkFont));
        }
        RichTextComponentBase[] text = getText(font);
        if (complete)
        {
            foreach (LinkTextComponent link in text.OfType<LinkTextComponent>())
            {
                link.Clickable = false;
            }
        }
        into.AddRange(text);
        into.Add(new RichTextComponent(capi, "\n", font));
    }

    /// <summary>
    /// The base font of a step: the theme body face (<see cref="UixFonts"/>) at vanilla's size (<see cref="UixTutorialHudLayout.StepFontSize"/>)
    /// and line height (<see cref="UixTutorialHudLayout.LineHeightMultiplier"/>), coloured by the step class.
    /// </summary>
    public static CairoFont StepFont(UixTheme theme, bool complete)
        => UixFonts.Create(theme.Typography, UixTutorialHudLayout.StepFontSize(complete), theme.Typography.BodyWeight,
                UixTutorialHudStyles.StepColor(theme, complete))
            .WithLineHeightMultiplier(UixTutorialHudLayout.LineHeightMultiplier);

    // ---------- theme change: the step fonts are baked into the rich text, so reload the open HUD ----------

    private static void EnsureThemeSubscription(UixRuntime runtime)
    {
        if (ReferenceEquals(runtime, subscribedRuntime))
        {
            return;
        }
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
        }
        subscribedRuntime = runtime;
        runtime.ThemeChanged += OnThemeChanged;
    }

    /// <summary>Queued to the next main-thread tick, after the theme host wrote the new theme into GuiStyle (the overlay reads it).</summary>
    private static void OnThemeChanged(UixTheme theme) => QueueReload();

    /// <summary>Reloads every open restyled HUD on the next main-thread tick (never inside a render); once until it ran.</summary>
    private static void QueueReload()
    {
        if (reloadQueued || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        reloadQueued = true;
        host.Api.Event.EnqueueMainThreadTask(ReloadOpen, "betteruix-tutorial-hud-theme");
    }

    private static void ReloadOpen()
    {
        reloadQueued = false;
        if (VanillaUiHost.Current is not { } host)
        {
            return;
        }
        foreach (GuiDialog dialog in UixSafeApi.OpenedGuis(host.Api))
        {
            if (dialog is not HudTutorial hud || hud.GetType() != typeof(HudTutorial) || !PageCodes.TryGetValue(hud, out StrongBox<string>? page)
                || page.Value is null)
            {
                continue;
            }
            try
            {
                hud.loadHud(page.Value);
            }
            catch (Exception ex)
            {
                host.Logger.Warning("[BetterUIX] Reloading the tutorial HUD after a theme change failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Draws nothing and takes no input (zero size, not focusable): once per frame compares the style registry generation with the one
    /// the HUD text was built at and queues a reload when it changed (a cheap int compare; the reload builds a new composer with a new
    /// watcher, so it fires once per change).
    /// </summary>
    private sealed class StyleWatcher : GuiElement
    {
        private readonly int generation;

        public StyleWatcher(ICoreClientAPI capi)
            : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
        {
            generation = UixStyleRegistry.Generation;
        }

        public override bool Focusable => false;

        public override bool IsPositionInside(int posX, int posY) => false;

        public override void RenderInteractiveElements(float deltaTime)
        {
            if (UixStyleRegistry.Generation != generation)
            {
                QueueReload();
            }
        }
    }

    /// <summary>Clears the session state (host disposal).</summary>
    public static void Reset()
    {
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
            subscribedRuntime = null;
        }
        PageCodes.Clear();
        currentTutorialRef = null;
        reloadQueued = false;
    }
}
