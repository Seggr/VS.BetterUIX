using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Cinematic mode, first piece: the contextual HUD fade (<see cref="UixVanillaUiConfig.CinematicHudFade"/>). The pure state machine is
/// <see cref="UixCinematicHudFade"/>; this side samples the game, advances it every frame and applies the alpha and the slide per HUD group:
/// <list type="bullet">
/// <item><see cref="UixHudFadeElement.Vitals"/> = vanilla <see cref="HudStatbar"/> (health / satiety / oxygen bars, the BetterUIX
/// nutrition strip drawn with them) and every other HUD holding an extra status bar in the hotbar band (<see cref="HudExtraStatbars"/>,
/// TODO-0469: e.g. HydrateOrDiedrate's thirst bar; PREFIX + FINALIZER on <c>HudElement.OnRenderGUI</c>, which those HUDs render through),
/// whose values wake the vitals like satiety (<see cref="UixExtraStatbars"/>), and every other HUD drawing an element over the vitals bars
/// (<see cref="UixVitalsOverlays"/>: e.g. HydrateOrDiedrate's nutrition-deficit ticks over the satiety bar; with
/// <see cref="UixVanillaUiConfig.RestyleHydrateOrDiedrateDeficitBar"/> that bar is drawn instead as a strip inside the satiety bar's render,
/// <see cref="HydrateOrDiedrateDeficitStrip"/>, so it takes the vitals' partial alpha and slide like the restyled bars);</item>
/// <item><see cref="UixHudFadeElement.Hotbar"/> = vanilla <see cref="HudHotbar"/> (slots, held-item help). The temporal gear never fades
/// (it always shows the stability, so stability neither wakes nor holds the hotbar).</item>
/// </list>
/// Patches (no replacing prefix, so no vanilla callee is bypassed):
/// <list type="bullet">
/// <item>PREFIX + FINALIZER on <c>HudStatbar.OnRenderGUI</c> and <c>HudHotbar.OnRenderGUI</c>: while the group's alpha is below 1 they set
/// <see cref="RenderAlpha"/> (read by the BetterUIX hotbar, <see cref="UixHotbarHud"/>) and the shape renderer's
/// <see cref="SdfShapeRenderer.AmbientOpacity"/> (every SDF shape drawn inside: the restyled stat bars, the nutrition strip, the hotbar
/// panel and slots); at alpha 0 they also disable the dialog's enabled composers for the duration of the call only, so nothing of the
/// group draws (vanilla's own drawing included) and they are re-enabled before any input or layout code runs. For the vitals the prefix
/// also pushes a model-view translate down by the hotbar's slide (<see cref="HotbarSlidePixels"/>), so the bars close the gap and sit where
/// the hotbar was. The finalizer restores everything even when the render throws.</item>
/// <item>The hotbar's slide: <see cref="HotbarPatch.RenderComposers"/> (the transpiled <c>base.OnRenderGUI</c> call of
/// <c>HudHotbar.OnRenderGUI</c>, BetterUIX and vanilla hotbar alike) translates the composers down by <see cref="HotbarComposerSlide"/>, so
/// the tool-mode icon and the offhand skill item (drawn after the composers) do not move. Without that hook (hotbar replacement off in the
/// config, or its transpiler did not match) nothing slides; the groups only fade.</item>
/// <item>PREFIX + FINALIZER on the private <c>HudHotbar.renderGear</c>: while the hotbar is slid it lowers vanilla's private
/// <c>dialogBounds.absInnerHeight</c> by the slide for that call only. <c>renderGear</c> derives both the gear position and its shader's
/// shade / stability lines (<c>shadeYPos</c>, <c>hotbarYPos</c>, screen coordinates) from that height, so the gear moves down by the same
/// offset, opaque and correctly shaded (a model-view translate would move the gear but not those lines).</item>
/// </list>
/// The slide is a model-view translate inside the render scope, not a bounds change: no composer is recomposed, input hit areas and the
/// HUD placement probe (<see cref="HudPlacementProbe"/>) keep reading the unmoved bounds. Hidden or moved groups never take clicks: the
/// cursor being free holds every group visible (<see cref="UixHudFadeHold.Cursor"/>), so the HUD is only faded or slid while the mouse is
/// grabbed, with two exceptions where the cursor is free but no GUI wants clicks: before the mouse was grabbed for the first time this
/// session (the world is still loading), and during the world-entry intro, where only a real dialog (<see cref="UixHudFadeHold.Dialog"/>,
/// <see cref="CinematicTransitionPatch.RealDialogOpen"/>: e.g. the inventory, whose hotbar slots must stay visible) and critical vitals hold
/// the HUD (<see cref="UixCinematicHudFade.IntroHolds"/>).
/// <para>
/// World entry: both groups start hidden (alpha 0, fully slid; <see cref="UixCinematicHudFade.StartHidden"/>) and the first sample wakes
/// nothing. They stay hidden through the world-entry intro (<see cref="CinematicTransitionPatch.IsIntroActive"/> ->
/// <see cref="UixCinematicHudFade.Intro"/>: fade from black, welcome card, letterbox); triggers during it wake nothing afterwards. After it the
/// normal triggers and holds bring them back. Without an intro (fades and title cards off) they simply start hidden.
/// </para>
/// Parts vanilla draws with baked textures and no colour cannot take a partial alpha: vanilla stat bars (with
/// <see cref="UixVanillaUiConfig.RestyleStatbars"/> off), the vanilla hotbar (<see cref="UixVanillaUiConfig.ReplaceHotbar"/> yielded),
/// held-item help text, item stack numbers below alpha 0.5. They stay fully drawn while fading and vanish at alpha 0.
/// <para>
/// Triggers are sampled every <see cref="UixCinematicHudSettings.SampleIntervalSeconds"/> from an <see cref="IRenderer"/> at
/// <see cref="EnumRenderStage.Before"/> (main thread); the fade and the slide advance every frame there. The peek hotkey
/// <see cref="PeekHotkeyCode"/> (default <see cref="DefaultPeekKey"/>, rebindable in the controls settings) holds both groups while held
/// and wakes them when pressed. Any exception in the sampling logs once and turns the fade off (fully shown, not slid) for the session.
/// </para>
/// </summary>
internal static class CinematicHudFadePatch
{
    public const string Name = "cinematic HUD fade";

    /// <summary>Hotkey code of the peek key (hold: show the faded HUD).</summary>
    public const string PeekHotkeyCode = "betteruix-cinematic-peek";

    /// <summary>Default peek key: Z (free in vanilla 1.22.7, Survival and Essentials; near WASD so it can be held while moving).</summary>
    public const GlKeys DefaultPeekKey = GlKeys.Z;

    private const string RendererName = "betteruix-cinematic-hud";
    private const string GearMethodName = "renderGear";

    /// <summary>The own hotbar inventory's class name (vanilla <c>HudHotbar.ComposeGuis</c>).</summary>
    private const string HotbarInventoryName = "hotbar";

    /// <summary>Composers disabled for one hidden render call (restored by the finalizer; render thread only).</summary>
    private static readonly List<GuiComposer> Disabled = new();

    /// <summary>Change references of the extra HUD status bars (TODO-0469, <see cref="ObserveExtraBars"/>).</summary>
    private static readonly ConditionalWeakTable<GuiElementStatbar, StrongBox<ExtraRef>> ExtraRefs = new();

    /// <summary>Vanilla's private <c>HudHotbar.dialogBounds</c> (the gear derives its position and shading lines from its height).</summary>
    private static readonly AccessTools.FieldRef<HudHotbar, ElementBounds>? DialogBoundsRef =
        AccessTools.DeclaredField(typeof(HudHotbar), "dialogBounds") is { } field && field.FieldType == typeof(ElementBounds)
            ? AccessTools.FieldRefAccess<HudHotbar, ElementBounds>(field)
            : null;

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static UixCinematicHudFade? fade;
    private static UixCinematicHudSettings baseSettings = UixCinematicHudSettings.Default;
    private static bool? motionApplied;
    private static Ticker? ticker;
    private static float sampleTimer;
    private static float renderAlpha = 1f;
    private static float slidePixels;
    private static bool slideHooked;
    private static bool failed;
    private static bool hotkeyRegistered;
    private static IInventory? listenedHotbar;
    private static int hotbarVersion;
    private static bool mouseGrabbedOnce;

    /// <summary>
    /// The alpha of the HUD group being rendered right now (inside <c>HudStatbar</c> / <c>HudHotbar.OnRenderGUI</c>), else 1. Render
    /// thread only.
    /// </summary>
    public static float RenderAlpha => renderAlpha;

    /// <summary>
    /// How far the hotbar group is slid down now, in render pixels ((1 - eased hotbar alpha) times
    /// <see cref="UixCinematicHudSettings.HotbarSlideDistance"/> of the theme's bottom padding (spacing step
    /// <see cref="UixCinematicHudSettings.HotbarSlideBottomPaddingStep"/>; 57 units at base 4) times the GUI scale, rounded to whole
    /// pixels, so the gear's cut line ends that padding above the screen bottom); 0 when the fade is off, failed,
    /// or the hotbar's slide hook (<see cref="HotbarComposerSlide"/>) has not run (nothing slides then, so the vitals and the gear stay put).
    /// </summary>
    public static float HotbarSlidePixels => slideHooked && fade is not null && !failed ? slidePixels : 0f;

    /// <summary>
    /// Called by <see cref="HotbarPatch.RenderComposers"/> every frame it renders the hotbar's composers: marks the slide hook as live and
    /// returns <see cref="HotbarSlidePixels"/> for its model-view translate.
    /// </summary>
    public static float HotbarComposerSlide()
    {
        slideHooked = true;
        return HotbarSlidePixels;
    }

    /// <summary>What a render prefix changed, for its finalizer.</summary>
    public struct RenderScope
    {
        public bool Active;
        public float PreviousAlpha;
        public float PreviousAmbient;
        public SdfShapeRenderer? Shapes;
        public int DisabledFrom;
        public IRenderAPI? Translated;
    }

    /// <summary>What the gear prefix changed, for its finalizer.</summary>
    public struct GearScope
    {
        public ElementBounds? Bounds;
        public double PreviousInnerHeight;
    }

    /// <summary>
    /// Patches both HUD renders (and the gear when found, for the slide), starts the per-frame ticker and registers the peek hotkey. Returns
    /// the patched methods, or null (logged) when a HUD render method is missing.
    /// </summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger log, ICoreClientAPI api, UixCinematicHudSettings settings)
    {
        MethodInfo? statbarRender = AccessTools.DeclaredMethod(typeof(HudStatbar), nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
        MethodInfo? hotbarRender = AccessTools.DeclaredMethod(typeof(HudHotbar), nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
        MethodInfo? gear = AccessTools.DeclaredMethod(typeof(HudHotbar), GearMethodName, new[] { typeof(float) });
        MethodInfo? hudRender = AccessTools.DeclaredMethod(typeof(HudElement), nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
        if (statbarRender is null || hotbarRender is null)
        {
            log.Warning("[BetterUIX] {0}: HudStatbar.OnRenderGUI or HudHotbar.OnRenderGUI was not found; the HUD does not fade.", Name);
            return null;
        }
        var render = new HarmonyMethod(typeof(CinematicHudFadePatch), nameof(RenderPrefix));
        var renderEnd = new HarmonyMethod(typeof(CinematicHudFadePatch), nameof(RenderFinalizer));
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(statbarRender, prefix: render, finalizer: renderEnd);
            patched.Add(statbarRender);
            harmony.Patch(hotbarRender, prefix: render, finalizer: renderEnd);
            patched.Add(hotbarRender);
            if (gear is not null && DialogBoundsRef is not null)
            {
                harmony.Patch(gear, prefix: new HarmonyMethod(typeof(CinematicHudFadePatch), nameof(GearPrefix)),
                    finalizer: new HarmonyMethod(typeof(CinematicHudFadePatch), nameof(GearFinalizer)));
                patched.Add(gear);
            }
            else
            {
                log.Warning("[BetterUIX] {0}: HudHotbar.{1} or HudHotbar.dialogBounds was not found; the temporal gear stays in place while "
                    + "the hotbar slides down.", Name, GearMethodName);
            }
            // TODO-0469: other HUDs' status bars (HudExtraStatbars) fade and slide with the vitals. Their HUDs render their composers through
            // HudElement.OnRenderGUI (a mod's override calls base); the prefix acts only for those HUDs (never HudStatbar / HudHotbar).
            if (hudRender is not null)
            {
                harmony.Patch(hudRender, prefix: new HarmonyMethod(typeof(CinematicHudFadePatch), nameof(ExtraRenderPrefix)), finalizer: renderEnd);
                patched.Add(hudRender);
            }
            else
            {
                log.Warning("[BetterUIX] {0}: HudElement.OnRenderGUI was not found; other mods' HUD stat bars do not fade with the vitals.", Name);
            }
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(CinematicHudFadePatch));
            throw;
        }

        capi = api;
        logger = log;
        baseSettings = settings ?? UixCinematicHudSettings.Default;
        // World entry: both groups start hidden (fully faded and slid) and the first sample wakes nothing.
        fade = new UixCinematicHudFade(baseSettings, startHidden: true);
        motionApplied = null;
        failed = false;
        mouseGrabbedOnce = false;
        slidePixels = 0f;
        slideHooked = false;
        sampleTimer = UixCinematicHudSettings.SampleIntervalSeconds;
        ticker = new Ticker();
        api.Event.RegisterRenderer(ticker, EnumRenderStage.Before, RendererName);
        RegisterHotkey(api);
        return patched;
    }

    /// <summary>The peek hotkey: registered once per session (hotkeys cannot be removed); a press wakes both groups.</summary>
    private static void RegisterHotkey(ICoreClientAPI api)
    {
        if (hotkeyRegistered && api.Input.GetHotKeyByCode(PeekHotkeyCode) is not null)
        {
            return;
        }
        if (api.Input.GetHotKeyByCode(PeekHotkeyCode) is null)
        {
            api.Input.RegisterHotKey(PeekHotkeyCode, Lang.Get("betteruix:hotkey-cinematic-peek"), DefaultPeekKey, HotkeyType.GUIOrOtherControls);
        }
        // Not consumed (false): another mod's hotkey on the same key still fires.
        api.Input.SetHotKeyHandler(PeekHotkeyCode, _ =>
        {
            fade?.WakeAll();
            return false;
        });
        hotkeyRegistered = true;
    }

    /// <summary>The group a HUD dialog belongs to (exact vanilla types only).</summary>
    private static UixHudFadeElement? ElementOf(GuiDialog dialog)
    {
        Type type = dialog.GetType();
        if (type == typeof(HudStatbar))
        {
            return UixHudFadeElement.Vitals;
        }
        if (type == typeof(HudHotbar))
        {
            return UixHudFadeElement.Hotbar;
        }
        return null;
    }

    public static void RenderPrefix(GuiDialog __instance, out RenderScope __state)
    {
        __state = default;
        if (fade is null || failed || ElementOf(__instance) is not { } element)
        {
            return;
        }
        Begin(__instance, element, ref __state);
    }

    /// <summary>
    /// <c>HudElement.OnRenderGUI</c> prefix (TODO-0469): a HUD holding extra status bars or drawing over the vitals bars
    /// (<see cref="HudExtraStatbars.IsVitalsHud"/>; never <see cref="HudStatbar"/> / <see cref="HudHotbar"/>, which have their own prefix)
    /// renders as part of the vitals group.
    /// </summary>
    public static void ExtraRenderPrefix(GuiDialog __instance, out RenderScope __state)
    {
        __state = default;
        if (fade is null || failed || !HudExtraStatbars.IsVitalsHud(__instance))
        {
            return;
        }
        Begin(__instance, UixHudFadeElement.Vitals, ref __state);
    }

    private static void Begin(GuiDialog dialog, UixHudFadeElement element, ref RenderScope state)
    {
        if (fade is null)
        {
            return;
        }
        float alpha = fade.AlphaOf(element);
        // The vitals follow the hotbar's slide (the hotbar itself slides in HotbarPatch.RenderComposers, the gear in GearPrefix).
        float slide = element == UixHudFadeElement.Vitals ? HotbarSlidePixels : 0f;
        if (alpha >= 1f && !(slide > 0f))
        {
            return;
        }
        state.Active = true;
        state.PreviousAlpha = renderAlpha;
        state.DisabledFrom = Disabled.Count;
        if (slide > 0f && capi?.Render is { } render)
        {
            render.GlPushMatrix();
            state.Translated = render;
            render.GlTranslate(0f, slide, 0f);
        }
        if (alpha >= 1f)
        {
            return;
        }
        renderAlpha = alpha;
        if (UixRuntime.Current?.Shapes is { } shapes)
        {
            state.Shapes = shapes;
            state.PreviousAmbient = shapes.AmbientOpacity;
            shapes.AmbientOpacity = shapes.AmbientOpacity * alpha;
        }
        if (alpha <= 0f)
        {
            foreach (KeyValuePair<string, GuiComposer> pair in dialog.Composers)
            {
                if (pair.Value is { Enabled: true } composer)
                {
                    composer.Enabled = false;
                    Disabled.Add(composer);
                }
            }
        }
    }

    public static void RenderFinalizer(RenderScope __state)
    {
        if (!__state.Active)
        {
            return;
        }
        for (int i = Disabled.Count - 1; i >= __state.DisabledFrom && i >= 0; i--)
        {
            Disabled[i].Enabled = true;
            Disabled.RemoveAt(i);
        }
        renderAlpha = __state.PreviousAlpha;
        if (__state.Shapes is { } shapes)
        {
            shapes.AmbientOpacity = __state.PreviousAmbient;
        }
        __state.Translated?.GlPopMatrix();
    }

    /// <summary>
    /// While the hotbar is slid: lowers <c>dialogBounds.absInnerHeight</c> by the slide for this <c>renderGear</c> call, which moves the gear
    /// and its shader's shade / stability lines down by the slide (vanilla: <c>shadeY = FrameHeight - dialogBounds.OuterHeight +
    /// scaled(15)</c>, gear y and <c>hotbarYPos</c> from it). The gear itself is never faded.
    /// </summary>
    public static void GearPrefix(HudHotbar __instance, out GearScope __state)
    {
        __state = default;
        float slide = HotbarSlidePixels;
        if (!(slide > 0f) || DialogBoundsRef is null || DialogBoundsRef(__instance) is not { } bounds)
        {
            return;
        }
        __state.Bounds = bounds;
        __state.PreviousInnerHeight = bounds.absInnerHeight;
        bounds.absInnerHeight -= slide;
    }

    public static void GearFinalizer(GearScope __state)
    {
        if (__state.Bounds is { } bounds)
        {
            bounds.absInnerHeight = __state.PreviousInnerHeight;
        }
    }

    /// <summary>Per frame (main thread): samples the triggers every sample interval and advances the fade.</summary>
    private static void Tick(float deltaSeconds)
    {
        if (fade is null || failed || capi is null)
        {
            return;
        }
        try
        {
            bool motion = UixRuntime.Current?.Theme.Motion.Enabled ?? true;
            if (motionApplied != motion)
            {
                motionApplied = motion;
                fade.Settings = baseSettings.WithMotion(motion);
            }
            sampleTimer += float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
            if (sampleTimer >= UixCinematicHudSettings.SampleIntervalSeconds)
            {
                sampleTimer = 0f;
                if (Sample(capi) is { } signals)
                {
                    fade.Observe(signals);
                    ObserveExtraBars(capi, fade);
                }
            }
            // FEAT-0077: the HUD stays hidden through the world-entry intro (only critical vitals and a real dialog hold it); set before
            // ForceHidden so the welcome letterbox lifting inside the intro wakes nothing.
            fade.Intro = CinematicTransitionPatch.IsIntroActive;
            // FEAT-0077: the letterbox hides the HUD while it is up (the holds still win); lifting it wakes the HUD.
            fade.ForceHidden = CinematicTransitionPatch.HudForceHidden;
            fade.Advance(deltaSeconds);
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            // Slide so the lowest slid element (the gear's cut line) keeps a spacing-step margin above the screen bottom (D21: follows
            // the theme's spacing.base).
            float padding = UixRuntime.Current?.Theme.Spacing.Get(UixCinematicHudSettings.HotbarSlideBottomPaddingStep)
                ?? UixCinematicHudSettings.HotbarSlideBottomPaddingUnits;
            slidePixels = UixPixel.RoundHalfUp(fade.HotbarSlide(UixCinematicHudSettings.HotbarSlideDistance(padding)) * scale);
        }
        catch (Exception ex)
        {
            failed = true;
            renderAlpha = 1f;
            slidePixels = 0f;
            (logger ?? capi.Logger).Error("[BetterUIX] The cinematic HUD fade failed and is off for this session (the HUD stays visible): {0}", ex);
        }
    }

    /// <summary>The current game state, or null while there is no own player yet.</summary>
    private static UixHudSignals? Sample(ICoreClientAPI api)
    {
        IClientPlayer? player = api.World?.Player;
        EntityPlayer? entity = player?.Entity;
        if (player?.InventoryManager is null || entity?.WatchedAttributes is null)
        {
            return null;
        }
        ITreeAttribute watched = entity.WatchedAttributes;
        ITreeAttribute? health = watched.GetTreeAttribute("health");
        ITreeAttribute? hunger = watched.GetTreeAttribute("hunger");
        ITreeAttribute? oxygen = watched.GetTreeAttribute("oxygen");
        var vitals = new UixHudVitals(
            health?.GetFloat("currenthealth") ?? 0f, health?.GetFloat("maxhealth") ?? 0f,
            hunger?.GetFloat("currentsaturation") ?? 0f, hunger?.GetFloat("maxsaturation") ?? 0f,
            oxygen?.GetFloat("currentoxygen") ?? 0f, oxygen?.GetFloat("maxoxygen") ?? 0f);

        EnsureHotbarListener(player);
        // The cursor is free while the world loads (vanilla grabs the mouse only once the blocks are loaded and the window has focus): that
        // must not hold the HUD at entry, so the free cursor counts only after the mouse was grabbed once this session.
        bool grabbed = api.Input.MouseGrabbed;
        mouseGrabbedOnce |= grabbed;
        return new UixHudSignals(vitals, player.InventoryManager.ActiveHotbarSlotNumber, hotbarVersion,
            CinematicTransitionPatch.RealDialogOpen(api, ignoreDeathScreen: false), PeekHeld(api), mouseGrabbedOnce && !grabbed);
    }

    /// <summary>
    /// TODO-0469: the extra HUD status bars (<see cref="HudExtraStatbars"/>, rescanned at most every 250 ms) wake the vitals like satiety:
    /// crossing one of the bar's segment lines or a jump beyond the satiety epsilon (<see cref="UixExtraStatbars.ShouldWake"/>; the
    /// references move only when it fires), and while the bar's owner sets it flashing (its own low-value warning). The first sample of a bar
    /// only records it.
    /// </summary>
    private static void ObserveExtraBars(ICoreClientAPI api, UixCinematicHudFade target)
    {
        HudExtraStatbars.Refresh(api);
        bool wake = false;
        foreach (HudExtraStatbars.Entry entry in HudExtraStatbars.Bars)
        {
            GuiElementStatbar bar = entry.Bar;
            (float value, float min, float max, float interval) = HudExtraStatbars.Read(bar);
            float? fraction = UixExtraStatbars.Fraction(value, min, max);
            // Raw units above the minimum, like vanilla's segment lines (drawn every interval from the bar's start).
            float? raw = fraction.HasValue ? Math.Clamp(value, min, max) - min : null;
            if (!ExtraRefs.TryGetValue(bar, out StrongBox<ExtraRef>? reference))
            {
                ExtraRefs.Add(bar, new StrongBox<ExtraRef>(new ExtraRef(raw, fraction)));
            }
            else if (UixExtraStatbars.ShouldWake(reference.Value.Value, raw, reference.Value.Fraction, fraction, interval,
                target.Settings.SatietyEpsilonFraction))
            {
                reference.Value = new ExtraRef(raw, fraction);
                wake = true;
            }
            wake |= bar.ShouldFlash;
        }
        if (wake)
        {
            target.Wake(UixHudFadeElement.Vitals);
        }
    }

    /// <summary>An extra bar's change reference (raw value above its minimum, fill fraction).</summary>
    private readonly record struct ExtraRef(float? Value, float? Fraction);

    /// <summary>Whether the peek hotkey's current mapping (key, optional second key, modifiers) is held.</summary>
    private static bool PeekHeld(ICoreClientAPI api)
    {
        KeyCombination? mapping = api.Input.GetHotKeyByCode(PeekHotkeyCode)?.CurrentMapping;
        bool[]? keys = api.Input.KeyboardKeyStateRaw;
        if (mapping is null || keys is null || !IsDown(keys, mapping.KeyCode))
        {
            return false;
        }
        if (mapping.SecondKeyCode is int second && second > 0 && !IsDown(keys, second))
        {
            return false;
        }
        bool ctrl = IsDown(keys, (int)GlKeys.ControlLeft) || IsDown(keys, (int)GlKeys.ControlRight);
        bool alt = IsDown(keys, (int)GlKeys.AltLeft) || IsDown(keys, (int)GlKeys.AltRight);
        bool shift = IsDown(keys, (int)GlKeys.ShiftLeft) || IsDown(keys, (int)GlKeys.ShiftRight);
        return (!mapping.Ctrl || ctrl) && (!mapping.Alt || alt) && (!mapping.Shift || shift);
    }

    private static bool IsDown(bool[] keys, int code) => code > 0 && code < keys.Length && keys[code];

    /// <summary>Counts hotbar slot modifications (contents, stack size, durability) of the own player's current hotbar inventory.</summary>
    private static void EnsureHotbarListener(IClientPlayer player)
    {
        IInventory? hotbar = player.InventoryManager.GetOwnInventory(HotbarInventoryName);
        if (ReferenceEquals(hotbar, listenedHotbar))
        {
            return;
        }
        if (listenedHotbar is not null)
        {
            listenedHotbar.SlotModified -= OnHotbarSlotModified;
        }
        listenedHotbar = hotbar;
        if (hotbar is not null)
        {
            hotbar.SlotModified += OnHotbarSlotModified;
        }
    }

    private static void OnHotbarSlotModified(int slotId) => hotbarVersion++;

    /// <summary>Stops the ticker and forgets the session state (host disposal). The hotkey stays registered (handler checks the state).</summary>
    public static void Reset()
    {
        if (ticker is not null && capi is not null)
        {
            try
            {
                capi.Event.UnregisterRenderer(ticker, EnumRenderStage.Before);
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        ticker = null;
        if (listenedHotbar is not null)
        {
            listenedHotbar.SlotModified -= OnHotbarSlotModified;
            listenedHotbar = null;
        }
        foreach (GuiComposer composer in Disabled)
        {
            composer.Enabled = true;
        }
        Disabled.Clear();
        ExtraRefs.Clear();
        fade = null;
        capi = null;
        logger = null;
        renderAlpha = 1f;
        slidePixels = 0f;
        slideHooked = false;
        failed = false;
        motionApplied = null;
        hotbarVersion = 0;
        mouseGrabbedOnce = false;
        hotkeyRegistered = false;
    }

    /// <summary>Per-frame driver (render stage Before).</summary>
    private sealed class Ticker : IRenderer
    {
        public double RenderOrder => 0;

        public int RenderRange => 0;

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage) => Tick(deltaTime);

        public void Dispose()
        {
        }
    }
}
