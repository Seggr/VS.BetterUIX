using System;
using BetterUIX.Controls.Controls;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The HUD groups cinematic mode fades independently: one per vanilla status HUD dialog (<see cref="Vitals"/>, <see cref="Hotbar"/>, both
/// driven by <see cref="UixCinematicHudFade"/>) and the chat (<see cref="Chat"/>, driven by <see cref="UixChatFade"/>).
/// </summary>
public enum UixHudFadeElement
{
    /// <summary>Vanilla <c>HudStatbar</c>: health, satiety and oxygen bars (and the BetterUIX nutrition strip drawn with them).</summary>
    Vitals = 0,

    /// <summary>
    /// Vanilla <c>HudHotbar</c>: the hotbar, offhand and backpack slots. They fade and slide down (<see cref="UixHudFadeRules.SlideOffset"/>);
    /// the temporal stability gear slides with them but never fades.
    /// </summary>
    Hotbar = 1,

    /// <summary>Vanilla <c>HudDialogChat</c> while it is open and unfocused (<see cref="UixChatFade"/>).</summary>
    Chat = 2,
}

/// <summary>What woke a track during one <see cref="UixCinematicHudFade.Observe"/> (reset its idle timer).</summary>
[Flags]
public enum UixHudFadeTrigger
{
    None = 0,

    /// <summary>
    /// The first observation after construction or <see cref="UixCinematicHudFade.Reset"/> (world join): it takes the change references and
    /// wakes both tracks, except with <see cref="UixCinematicHudFade.StartHidden"/> (the mod's setting), where the HUD stays hidden until a
    /// real trigger.
    /// </summary>
    FirstObservation = 1 << 0,

    /// <summary>Health fraction moved more than <see cref="UixCinematicHudSettings.HealthEpsilonFraction"/> (damage or heal). Wakes Vitals.</summary>
    Health = 1 << 1,

    /// <summary>
    /// Satiety crossed one of the satiety bar's segment lines (<see cref="UixCinematicHudSettings.SatietyLineInterval"/>, hunger drain or
    /// eating) or moved more than <see cref="UixCinematicHudSettings.SatietyEpsilonFraction"/>. Wakes Vitals.
    /// </summary>
    Satiety = 1 << 2,

    /// <summary>Oxygen fraction moved more than <see cref="UixCinematicHudSettings.OxygenEpsilonFraction"/> (under water). Wakes Vitals.</summary>
    Oxygen = 1 << 3,

    /// <summary>The active hotbar slot changed. Wakes Hotbar, and with it Vitals (<see cref="UixCinematicHudFade.WakeHotbar"/>).</summary>
    HotbarSlot = 1 << 5,

    /// <summary>
    /// The hotbar contents version changed (a slot was modified). Wakes Hotbar, and with it Vitals
    /// (<see cref="UixCinematicHudFade.WakeHotbar"/>).
    /// </summary>
    HotbarContents = 1 << 6,
}

/// <summary>Why a track is held visible (its idle timer does not run while any is set).</summary>
[Flags]
public enum UixHudFadeHold
{
    None = 0,

    /// <summary>A GUI dialog (not a HUD) is open, e.g. the player inventory.</summary>
    Dialog = 1 << 0,

    /// <summary>The peek key is held.</summary>
    Peek = 1 << 1,

    /// <summary>The mouse cursor is free (not grabbed), so HUD elements may be clicked.</summary>
    Cursor = 1 << 2,

    /// <summary>Health below <see cref="UixCinematicHudSettings.HealthCriticalFraction"/> (Vitals only).</summary>
    HealthCritical = 1 << 3,

    /// <summary>Satiety below <see cref="UixCinematicHudSettings.SatietyCriticalFraction"/> (Vitals only).</summary>
    SatietyCritical = 1 << 4,
}

/// <summary>
/// Tunables of the cinematic HUD fade. The idle delay and the critical thresholds come from <c>ModConfig/betteruix-vanilla.json</c>
/// (<see cref="UixVanillaUiConfig.CinematicHudSettings"/>); the fade durations are the user-specified functional durations (fast in,
/// slow out), gated by the theme's <c>motion.enabled</c> through <see cref="WithMotion"/> (STYLE-GUIDE 12). Use <see cref="Sanitized"/>
/// on anything read from a file.
/// </summary>
public sealed record UixCinematicHudSettings
{
    /// <summary>Seconds without a trigger before a track fades out.</summary>
    public const float DefaultIdleDelaySeconds = 4f;

    /// <summary>Smallest accepted idle delay (seconds).</summary>
    public const float MinIdleDelaySeconds = 0.5f;

    /// <summary>Largest accepted idle delay (seconds).</summary>
    public const float MaxIdleDelaySeconds = 600f;

    /// <summary>Fade-in duration (fast, 150 ms; user-specified functional duration, STYLE-GUIDE 12 deviation list).</summary>
    public const float DefaultFadeInSeconds = 0.15f;

    /// <summary>Fade-out duration (slow, 600 ms; user-specified functional duration, STYLE-GUIDE 12 deviation list).</summary>
    public const float DefaultFadeOutSeconds = 0.6f;

    /// <summary>Largest accepted fade duration (seconds).</summary>
    public const float MaxFadeSeconds = 10f;

    /// <summary>Health below this fraction of max keeps Vitals visible.</summary>
    public const float DefaultHealthCriticalFraction = 0.30f;

    /// <summary>Satiety below this fraction of max keeps Vitals visible.</summary>
    public const float DefaultSatietyCriticalFraction = 0.20f;

    /// <summary>Health change (fraction of max) that wakes Vitals.</summary>
    public const float DefaultHealthEpsilonFraction = 0.01f;

    /// <summary>
    /// Satiety change (fraction of max) that wakes Vitals even without crossing a segment line (<see cref="SatietyLineInterval"/>): a
    /// guard for large jumps only. Above one vanilla segment (100 / 1500 = 6.7 %), so with vanilla's max the hunger drain always reaches a
    /// line first and the two rules never interleave.
    /// </summary>
    public const float DefaultSatietyEpsilonFraction = 0.10f;

    /// <summary>Oxygen change (fraction of max) that wakes Vitals.</summary>
    public const float DefaultOxygenEpsilonFraction = 0.05f;

    /// <summary>
    /// Height of the temporal gear's cut line above the screen bottom, unscaled GUI units: vanilla <c>HudHotbar.renderGear</c> (1.22.7)
    /// puts its shade line at frame height - hotbar dialog height (<see cref="UixHudPlacement.VanillaHotbarHeight"/>, 80) +
    /// <see cref="UixHudPlacement.VanillaHotbarShadeOffset"/> (15), i.e. 65 above the bottom. The gear shader darkens everything below
    /// that line (to black within 15 render pixels; vanilla hides it behind the hotbar), so the line is the gear's visible bottom. The
    /// disc itself reaches further down, but its part below the line is always dark; keeping the line on screen instead of the whole disc
    /// keeps the gear looking like vanilla's (it sinks into darkness rather than showing a black lower half).
    /// </summary>
    public const float GearCutLineAboveBottomUnits = UixHudPlacement.VanillaHotbarHeight - UixHudPlacement.VanillaHotbarShadeOffset;

    /// <summary>
    /// Bottom of the lowest vitals bar (health, and satiety on the same row; oxygen sits 20 higher) above the screen bottom, unscaled GUI
    /// units: vanilla <c>HudStatbar.ComposeGuis</c> (1.22.7) puts an 850 x 100 box CenterBottom (+5 down) inside its 850 x 120 composer,
    /// itself CenterBottom (+5 down) on the screen, so the box top is 90 above the bottom; the bars are 10 tall at +5 from the box top, so
    /// their bottom is 75 above the screen bottom. The BetterUIX nutrition strip adds 3 below the satiety bar (72). The restyled bars
    /// (<see cref="UixVanillaUiConfig.RestyleStatbars"/>) draw inside the same bounds.
    /// </summary>
    public const float VitalsBottomAboveBottomUnits = 75f;

    /// <summary>
    /// Spacing step of the margin kept between the lowest slid element and the screen bottom (step 2 = sm, STYLE-GUIDE 3.3): the caller
    /// resolves it with the theme's <c>spacing.base</c> (<c>theme.Spacing.Get(step)</c>) and passes it to <see cref="HotbarSlideDistance"/>.
    /// </summary>
    public const float HotbarSlideBottomPaddingStep = 2f;

    /// <summary><see cref="HotbarSlideBottomPaddingStep"/> at the shipped spacing base 4: 8 unscaled GUI units.</summary>
    public const float HotbarSlideBottomPaddingUnits = 8f;

    /// <summary>
    /// How far the hidden hotbar slides down at the default padding, in unscaled GUI units (multiply by the GUI scale):
    /// <see cref="HotbarSlideDistance"/>(<see cref="HotbarSlideBottomPaddingUnits"/>) = 65 - 8 = 57. The gear and the vitals bars move by
    /// the same offset; the gear's cut line is the lowest of them, so it ends <see cref="HotbarSlideBottomPaddingUnits"/> above the screen
    /// bottom and the vitals bars 18 above it. The hotbar itself (80 tall, fully faded by then) ends just above the edge instead of below
    /// it. Not configurable.
    /// </summary>
    public const float HotbarSlideUnits = GearCutLineAboveBottomUnits - HotbarSlideBottomPaddingUnits;

    /// <summary>
    /// Vanilla's satiety bar segment interval (<c>HudStatbar.UpdateSaturation</c>: <c>SetLineInterval(100)</c>, raw saturation units; max
    /// 1500 = 15 segments). Satiety crossing one of these lines wakes the vitals (<see cref="UixHudFadeRules.CrossedLine"/>).
    /// </summary>
    public const float SatietyLineInterval = 100f;

    /// <summary>How often the mod samples the game state for <see cref="UixCinematicHudFade.Observe"/> (seconds); the fade runs every frame.</summary>
    public const float SampleIntervalSeconds = 0.05f;

    public static UixCinematicHudSettings Default { get; } = new();

    public float IdleDelaySeconds { get; init; } = DefaultIdleDelaySeconds;

    public float FadeInSeconds { get; init; } = DefaultFadeInSeconds;

    public float FadeOutSeconds { get; init; } = DefaultFadeOutSeconds;

    public float HealthCriticalFraction { get; init; } = DefaultHealthCriticalFraction;

    public float SatietyCriticalFraction { get; init; } = DefaultSatietyCriticalFraction;

    public float HealthEpsilonFraction { get; init; } = DefaultHealthEpsilonFraction;

    public float SatietyEpsilonFraction { get; init; } = DefaultSatietyEpsilonFraction;

    public float OxygenEpsilonFraction { get; init; } = DefaultOxygenEpsilonFraction;

    /// <summary>
    /// This with every value made usable: non-finite values take their default; the idle delay is clamped to
    /// [<see cref="MinIdleDelaySeconds"/>, <see cref="MaxIdleDelaySeconds"/>], fades to [0, <see cref="MaxFadeSeconds"/>], fractions and
    /// epsilons to [0, 1].
    /// </summary>
    public UixCinematicHudSettings Sanitized() => new()
    {
        IdleDelaySeconds = Clamp(IdleDelaySeconds, DefaultIdleDelaySeconds, MinIdleDelaySeconds, MaxIdleDelaySeconds),
        FadeInSeconds = Clamp(FadeInSeconds, DefaultFadeInSeconds, 0f, MaxFadeSeconds),
        FadeOutSeconds = Clamp(FadeOutSeconds, DefaultFadeOutSeconds, 0f, MaxFadeSeconds),
        HealthCriticalFraction = Clamp(HealthCriticalFraction, DefaultHealthCriticalFraction, 0f, 1f),
        SatietyCriticalFraction = Clamp(SatietyCriticalFraction, DefaultSatietyCriticalFraction, 0f, 1f),
        HealthEpsilonFraction = Clamp(HealthEpsilonFraction, DefaultHealthEpsilonFraction, 0f, 1f),
        SatietyEpsilonFraction = Clamp(SatietyEpsilonFraction, DefaultSatietyEpsilonFraction, 0f, 1f),
        OxygenEpsilonFraction = Clamp(OxygenEpsilonFraction, DefaultOxygenEpsilonFraction, 0f, 1f),
    };

    /// <summary>
    /// This with the fades gated by the theme's <c>motion.enabled</c> (STYLE-GUIDE 12, MO-01): unchanged when
    /// <paramref name="motionEnabled"/>, else both fade durations 0 (the HUD snaps in and out; the idle delay stays).
    /// </summary>
    public UixCinematicHudSettings WithMotion(bool motionEnabled)
        => motionEnabled || (FadeInSeconds == 0f && FadeOutSeconds == 0f) ? this : this with { FadeInSeconds = 0f, FadeOutSeconds = 0f };

    /// <summary>
    /// The hotbar slide distance (unscaled GUI units) that leaves <paramref name="bottomPaddingUnits"/> (unscaled) between the lowest slid
    /// element and the screen bottom: min(<see cref="GearCutLineAboveBottomUnits"/>, <see cref="VitalsBottomAboveBottomUnits"/>) - padding,
    /// never below 0. A non-finite padding takes <see cref="HotbarSlideBottomPaddingUnits"/>; a negative one counts as 0.
    /// </summary>
    public static float HotbarSlideDistance(float bottomPaddingUnits)
    {
        float padding = float.IsFinite(bottomPaddingUnits) ? Math.Max(0f, bottomPaddingUnits) : HotbarSlideBottomPaddingUnits;
        return Math.Max(0f, Math.Min(GearCutLineAboveBottomUnits, VitalsBottomAboveBottomUnits) - padding);
    }

    private static float Clamp(float value, float fallback, float min, float max)
        => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}

/// <summary>One sample of the player's vitals (raw values; a max of 0 or less means "not present").</summary>
/// <param name="Health">Current health.</param>
/// <param name="MaxHealth">Max health (0 = no health tree).</param>
/// <param name="Satiety">Current satiety (saturation).</param>
/// <param name="MaxSatiety">Max satiety (0 = no hunger tree).</param>
/// <param name="Oxygen">Current oxygen.</param>
/// <param name="MaxOxygen">Max oxygen (0 = no oxygen tree).</param>
public readonly record struct UixHudVitals(float Health, float MaxHealth, float Satiety, float MaxSatiety, float Oxygen, float MaxOxygen)
{
    /// <summary>No vitals known.</summary>
    public static UixHudVitals None => new(0f, 0f, 0f, 0f, 0f, 0f);
}

/// <summary>One sample of everything the cinematic HUD fade reacts to.</summary>
/// <param name="Vitals">The player's vitals.</param>
/// <param name="ActiveSlot">The active hotbar slot number.</param>
/// <param name="HotbarVersion">A counter the caller bumps whenever a hotbar slot is modified (contents, stack size, durability).</param>
/// <param name="DialogOpen">A GUI dialog (not a HUD) is open, e.g. the inventory.</param>
/// <param name="PeekHeld">The peek key is held.</param>
/// <param name="CursorFree">The mouse cursor is free (not grabbed).</param>
public readonly record struct UixHudSignals(
    UixHudVitals Vitals, int ActiveSlot, int HotbarVersion, bool DialogOpen, bool PeekHeld, bool CursorFree);

/// <summary>The pure rules behind the cinematic HUD fade: fractions, critical checks, change detection, easing, stepping and the slide.</summary>
public static class UixHudFadeRules
{
    /// <summary><paramref name="value"/> / <paramref name="max"/> clamped to 0..1; null when max is not positive or either is not finite.</summary>
    public static float? Fraction(float value, float max)
        => float.IsFinite(value) && float.IsFinite(max) && max > 0f ? Math.Clamp(value / max, 0f, 1f) : null;

    /// <summary>A known fraction strictly below <paramref name="threshold"/>.</summary>
    public static bool IsCritical(float? fraction, float threshold) => fraction is { } f && f < threshold;

    /// <summary>
    /// Whether <paramref name="current"/> differs from <paramref name="reference"/> by more than <paramref name="epsilon"/>. A value that
    /// appears or disappears (one side null) counts as a change; both null does not.
    /// </summary>
    public static bool ChangedBeyond(float? reference, float? current, float epsilon)
    {
        if (reference is null || current is null)
        {
            return reference.HasValue != current.HasValue;
        }
        return Math.Abs(current.Value - reference.Value) > epsilon;
    }

    /// <summary>
    /// Which bar segment <paramref name="value"/> ends in, for segment lines every <paramref name="interval"/> (raw units, lines at
    /// interval, 2 x interval, ...): ceil(value / interval) - 1, so a fill ending exactly on a line counts as below it (0 for (0, interval],
    /// 1 for (interval, 2 x interval], ..., -1 for 0 or less). 0 when the interval is not positive or either value is not finite.
    /// </summary>
    public static int LineSegment(float value, float interval)
    {
        if (!float.IsFinite(value) || !float.IsFinite(interval) || interval <= 0f)
        {
            return 0;
        }
        double segment = Math.Ceiling((double)value / interval) - 1d;
        return (int)Math.Clamp(segment, -1d, int.MaxValue);
    }

    /// <summary>
    /// Whether a bar's fill end crossed (or reached) one of its segment lines every <paramref name="interval"/> raw units between
    /// <paramref name="reference"/> and <paramref name="current"/> (<see cref="LineSegment"/> differs), in either direction. A value that
    /// appears or disappears (one side null) counts as a crossing; both null does not; a non-positive or non-finite interval never crosses.
    /// </summary>
    public static bool CrossedLine(float? reference, float? current, float interval)
    {
        if (!float.IsFinite(interval) || interval <= 0f)
        {
            return false;
        }
        if (reference is null || current is null)
        {
            return reference.HasValue != current.HasValue;
        }
        return LineSegment(reference.Value, interval) != LineSegment(current.Value, interval);
    }

    /// <summary>
    /// The displayed alpha for a linear fade progress 0..1: smoothstep (3p² - 2p³), the same curve both ways, so reversing a fade
    /// midway never jumps. Out-of-range / NaN progress is clamped (NaN = 0).
    /// </summary>
    public static float Ease(float progress)
    {
        float p = float.IsNaN(progress) ? 0f : Math.Clamp(progress, 0f, 1f);
        return p * p * (3f - 2f * p);
    }

    /// <summary>
    /// Moves a linear progress toward 1 (<paramref name="show"/>) over <paramref name="fadeIn"/> seconds or toward 0 over
    /// <paramref name="fadeOut"/> seconds by <paramref name="deltaSeconds"/>; a duration of 0 or less snaps. Non-finite / negative deltas
    /// do not move it (except a snap).
    /// </summary>
    public static float Step(float progress, bool show, float deltaSeconds, float fadeIn, float fadeOut)
    {
        float p = float.IsNaN(progress) ? 0f : Math.Clamp(progress, 0f, 1f);
        float dt = float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
        if (show)
        {
            return !(fadeIn > 0f) ? 1f : Math.Min(1f, p + dt / fadeIn);
        }
        return !(fadeOut > 0f) ? 0f : Math.Max(0f, p - dt / fadeOut);
    }

    /// <summary>
    /// The downward slide of a fading group for its displayed alpha (<see cref="UixHudFadeTrack.Alpha"/>, the eased progress): 0 when fully
    /// shown, <paramref name="distance"/> when hidden, (1 - alpha) * distance between, so it eases exactly like the fade and reverses on
    /// wake (and snaps with it when motion is off). Same unit as <paramref name="distance"/> (the caller passes unscaled GUI units, e.g.
    /// <see cref="UixCinematicHudSettings.HotbarSlideUnits"/>, and multiplies by the GUI scale). NaN alpha counts as shown; alpha is clamped
    /// to 0..1; a non-positive or non-finite distance gives 0.
    /// </summary>
    public static float SlideOffset(float shownAlpha, float distance)
    {
        if (!float.IsFinite(distance) || distance <= 0f || float.IsNaN(shownAlpha))
        {
            return 0f;
        }
        return (1f - Math.Clamp(shownAlpha, 0f, 1f)) * distance;
    }
}

/// <summary>
/// The visibility of one HUD group: an idle timer, the holds that keep it visible, and a linear fade progress shown through
/// <see cref="UixHudFadeRules.Ease"/>. Starts fully shown with the idle timer at 0. Driven by <see cref="UixCinematicHudFade"/>.
/// </summary>
public sealed class UixHudFadeTrack
{
    /// <summary>Upper bound of <see cref="IdleSeconds"/> (it stops counting there; far above any idle delay).</summary>
    public const float MaxIdleSeconds = 1_000_000f;

    public UixHudFadeTrack(UixHudFadeElement element)
    {
        Element = element;
    }

    public UixHudFadeElement Element { get; }

    /// <summary>Linear fade progress, 1 = fully shown, 0 = hidden.</summary>
    public float Progress { get; private set; } = 1f;

    /// <summary>The alpha to draw with (eased <see cref="Progress"/>), 0..1.</summary>
    public float Alpha => UixHudFadeRules.Ease(Progress);

    /// <summary>Seconds since the last wake (0 while held).</summary>
    public float IdleSeconds { get; private set; }

    /// <summary>What holds the track visible now (set by the last observation).</summary>
    public UixHudFadeHold HeldBy { get; private set; }

    public bool IsHeld => HeldBy != UixHudFadeHold.None;

    /// <summary>Fully faded out: nothing of the group should draw.</summary>
    public bool IsHidden => Progress <= 0f;

    /// <summary>Fully shown.</summary>
    public bool IsShown => Progress >= 1f;

    /// <summary>Whether the track is heading to (or staying) visible: held, or idle for less than <paramref name="idleDelaySeconds"/>.</summary>
    public bool WantsVisible(float idleDelaySeconds) => WantsVisible(idleDelaySeconds, forceHidden: false);

    /// <summary>
    /// Whether the track is heading to (or staying) visible: held (the holds always win), or, unless <paramref name="forceHidden"/>, idle for
    /// less than <paramref name="idleDelaySeconds"/>.
    /// </summary>
    public bool WantsVisible(float idleDelaySeconds, bool forceHidden) => IsHeld || (!forceHidden && IdleSeconds < idleDelaySeconds);

    /// <summary>Resets the idle timer (a trigger fired); a hidden track starts fading in on the next <see cref="Advance"/>.</summary>
    public void Wake() => IdleSeconds = 0f;

    /// <summary>Sets the holds (replaces the previous ones).</summary>
    public void SetHolds(UixHudFadeHold holds) => HeldBy = holds;

    /// <summary>
    /// Advances by <paramref name="deltaSeconds"/>: the idle timer runs unless held (held = kept at 0), then the progress steps toward
    /// shown (held or idle below the delay) or hidden with the settings' fade durations.
    /// </summary>
    public void Advance(float deltaSeconds, UixCinematicHudSettings settings) => Advance(deltaSeconds, settings, forceHidden: false);

    /// <summary>
    /// <see cref="Advance(float, UixCinematicHudSettings)"/> with a force-hide input (the letterbox is up): while
    /// <paramref name="forceHidden"/> the track fades out even inside its idle delay, unless a hold keeps it (the holds always win).
    /// </summary>
    public void Advance(float deltaSeconds, UixCinematicHudSettings settings, bool forceHidden)
    {
        ArgumentNullException.ThrowIfNull(settings);
        float dt = float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
        IdleSeconds = IsHeld ? 0f : Math.Min(MaxIdleSeconds, IdleSeconds + dt);
        bool show = WantsVisible(settings.IdleDelaySeconds, forceHidden);
        Progress = UixHudFadeRules.Step(Progress, show, dt, settings.FadeInSeconds, settings.FadeOutSeconds);
    }

    /// <summary>
    /// Moves only the progress toward shown or hidden by <paramref name="deltaSeconds"/> with the settings' fade durations (no idle timer,
    /// no holds): for a group whose visibility the caller decides, e.g. the chat (<see cref="UixChatFade"/>).
    /// </summary>
    public void Step(bool show, float deltaSeconds, UixCinematicHudSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Progress = UixHudFadeRules.Step(Progress, show, deltaSeconds, settings.FadeInSeconds, settings.FadeOutSeconds);
    }

    /// <summary>Jumps to fully shown (no fade).</summary>
    public void ShowNow() => Progress = 1f;

    /// <summary>Jumps to fully hidden; the next <see cref="Step"/> / <see cref="Advance"/> toward shown fades in from there.</summary>
    public void HideNow() => Progress = 0f;

    /// <summary>
    /// Jumps to fully hidden AND idle (<see cref="IdleSeconds"/> = <see cref="MaxIdleSeconds"/>), so the track stays hidden until a
    /// <see cref="Wake"/> or a hold (the start state of <see cref="UixCinematicHudFade.StartHidden"/>). Holds are unchanged.
    /// </summary>
    public void Dismiss()
    {
        Progress = 0f;
        ExpireIdle();
    }

    /// <summary>
    /// Pins <see cref="IdleSeconds"/> at <see cref="MaxIdleSeconds"/> (past any idle delay) without touching the progress: the track no
    /// longer wants to be visible on its own and fades out normally; only a <see cref="Wake"/> or a hold brings it back.
    /// </summary>
    public void ExpireIdle() => IdleSeconds = MaxIdleSeconds;

    /// <summary>Back to the start state: fully shown, idle 0, no holds.</summary>
    public void Reset()
    {
        Progress = 1f;
        IdleSeconds = 0f;
        HeldBy = UixHudFadeHold.None;
    }
}

/// <summary>
/// The cinematic HUD fade's state machine (Harmony-free, no game types): per <see cref="UixHudFadeElement"/> a
/// <see cref="UixHudFadeTrack"/>. The caller samples the game state into <see cref="UixHudSignals"/> and calls <see cref="Observe"/>
/// (wakes on changes, sets the holds) every <see cref="UixCinematicHudSettings.SampleIntervalSeconds"/>, and <see cref="Advance"/> every
/// frame with the frame delta, then draws each group at <see cref="AlphaOf"/> (the hotbar also slides down by <see cref="HotbarSlide"/>).
/// <list type="bullet">
/// <item>Vitals wake on a health / satiety / oxygen fraction change beyond its epsilon (measured from the value at that value's last
/// trigger, so a slow drift wakes in steps), on satiety crossing one of the satiety bar's segment lines
/// (<see cref="UixCinematicHudSettings.SatietyLineInterval"/>: the hunger drain wakes them each time the bar visibly ticks past a line,
/// not on every drain step) and are held while health or satiety is critical.</item>
/// <item>Hotbar wakes on a slot switch or a contents change. Temporal stability neither wakes nor holds it: the gear never fades, so it
/// always shows the stability.</item>
/// <item>The wake is one-way (<see cref="WakeHotbar"/>): whenever the hotbar wakes, the vitals wake with it (their idle timers restart
/// together, so they fade out together), but a vitals-only wake (damage, satiety, oxygen) never brings the hotbar back.</item>
/// <item>Both are held while a dialog is open, the peek key is held or the cursor is free; both wake on <see cref="WakeAll"/> and, unless
/// <see cref="StartHidden"/>, on the first observation.</item>
/// <item>World entry (<see cref="StartHidden"/>, the mod's setting): both start fully hidden and idle and the first observation only takes
/// the change references, so the HUD first appears on a real trigger or hold. While <see cref="Intro"/> (the world-entry intro,
/// <see cref="UixCinematicDirector.IsIntroActive"/>) both stay hidden: no trigger or wake restarts an idle timer and only
/// <see cref="IntroHolds"/> keep a track visible.</item>
/// </list>
/// The chat (<see cref="UixHudFadeElement.Chat"/>) is not part of this machine: <see cref="UixChatFade"/> drives it from vanilla's own
/// chat timeout.
/// </summary>
public sealed class UixCinematicHudFade
{
    /// <summary>
    /// The holds that still keep a track visible during <see cref="Intro"/>: critical health / satiety (a player joining with low health sees
    /// the bar) and an open dialog (the hotbar slots must stay visible while they can be clicked, e.g. the inventory opened during the
    /// intro). The free cursor (the mouse is not grabbed yet while the world loads) and the peek key do not.
    /// </summary>
    public const UixHudFadeHold IntroHolds = UixHudFadeHold.HealthCritical | UixHudFadeHold.SatietyCritical | UixHudFadeHold.Dialog;

    private readonly UixHudFadeTrack[] tracks = { new(UixHudFadeElement.Vitals), new(UixHudFadeElement.Hotbar) };
    private UixCinematicHudSettings settings;
    private bool hasBaseline;
    private float? refHealth;
    private float? refSatiety;
    private float? refSatietyValue;
    private float? refOxygen;
    private int refSlot;
    private int refHotbarVersion;
    private bool forceHidden;
    private bool intro;
    private UixHudFadeHold rawVitalsHolds;
    private UixHudFadeHold rawHotbarHolds;

    /// <param name="settings">The tunables (sanitized).</param>
    /// <param name="startHidden">See <see cref="StartHidden"/>.</param>
    public UixCinematicHudFade(UixCinematicHudSettings? settings = null, bool startHidden = false)
    {
        this.settings = (settings ?? UixCinematicHudSettings.Default).Sanitized();
        StartHidden = startHidden;
        if (startHidden)
        {
            DismissAll();
        }
    }

    /// <summary>
    /// Whether the tracks start (and restart after <see cref="Reset"/>) fully hidden and idle (<see cref="UixHudFadeTrack.Dismiss"/>) and
    /// the first observation does not wake them. False keeps the original behaviour: start shown, first observation wakes both.
    /// </summary>
    public bool StartHidden { get; }

    /// <summary>
    /// The world-entry intro is running (<see cref="UixCinematicDirector.IsIntroActive"/>): every track fades out even inside its idle delay,
    /// triggers and wakes (<see cref="Wake"/>, <see cref="WakeHotbar"/>, <see cref="WakeAll"/>, a <see cref="ForceHidden"/> release) do not
    /// restart an idle timer (the change references still move, so nothing that happened during the intro wakes a track afterwards), and only
    /// <see cref="IntroHolds"/> keep a track visible. Ending the intro wakes nothing. False after construction and <see cref="Reset"/>.
    /// </summary>
    public bool Intro
    {
        get => intro;
        set
        {
            intro = value;
            ApplyHolds();
        }
    }

    /// <summary>The settings in use (sanitized on set).</summary>
    public UixCinematicHudSettings Settings
    {
        get => settings;
        set => settings = (value ?? UixCinematicHudSettings.Default).Sanitized();
    }

    public UixHudFadeTrack Vitals => tracks[(int)UixHudFadeElement.Vitals];

    public UixHudFadeTrack Hotbar => tracks[(int)UixHudFadeElement.Hotbar];

    /// <summary>The triggers that fired in the last <see cref="Observe"/>.</summary>
    public UixHudFadeTrigger LastTriggers { get; private set; }

    /// <summary>
    /// The force-hide input (FEAT-0077: true while the cinematic letterbox is up, <see cref="UixCinematicDirector.HudForceHidden"/>): every
    /// track fades out even inside its idle delay, unless a hold keeps it visible (dialog open, cursor free, peek, critical vitals: the holds
    /// always win). Wakes and triggers still restart the idle timers meanwhile. Releasing it (true to false) wakes every track
    /// (<see cref="WakeAll"/>), so the HUD comes back when the letterbox lifts and fades out again after the idle delay, except during the
    /// <see cref="Intro"/> (the welcome letterbox lifting does not bring the HUD back). False after construction and <see cref="Reset"/>.
    /// </summary>
    public bool ForceHidden
    {
        get => forceHidden;
        set
        {
            if (forceHidden && !value)
            {
                WakeAll();
            }
            forceHidden = value;
        }
    }

    /// <summary>The track of <paramref name="element"/> (<see cref="UixHudFadeElement.Chat"/> is not one here and throws: see <see cref="UixChatFade"/>).</summary>
    public UixHudFadeTrack Track(UixHudFadeElement element) => element switch
    {
        UixHudFadeElement.Vitals => Vitals,
        UixHudFadeElement.Hotbar => Hotbar,
        _ => throw new ArgumentOutOfRangeException(nameof(element), element, null),
    };

    /// <summary>The alpha to draw <paramref name="element"/> with, 0..1.</summary>
    public float AlphaOf(UixHudFadeElement element) => Track(element).Alpha;

    /// <summary>
    /// How far the hotbar is slid down now, in the unit of <paramref name="distance"/> (default
    /// <see cref="UixCinematicHudSettings.HotbarSlideUnits"/>, unscaled GUI units; the mod passes
    /// <see cref="UixCinematicHudSettings.HotbarSlideDistance"/> of the theme's padding): <see cref="UixHudFadeRules.SlideOffset"/> of the
    /// hotbar's alpha. The gear and the vitals bars move by the same offset.
    /// </summary>
    public float HotbarSlide(float distance = UixCinematicHudSettings.HotbarSlideUnits) => UixHudFadeRules.SlideOffset(Hotbar.Alpha, distance);

    /// <summary>
    /// Applies one sample: wakes the tracks whose triggers fired (see the class remarks), updates the change references of the values
    /// that fired, and sets both tracks' holds. Returns (and stores in <see cref="LastTriggers"/>) the triggers that fired.
    /// </summary>
    public UixHudFadeTrigger Observe(in UixHudSignals signals)
    {
        UixHudVitals v = signals.Vitals;
        float? health = UixHudFadeRules.Fraction(v.Health, v.MaxHealth);
        float? satiety = UixHudFadeRules.Fraction(v.Satiety, v.MaxSatiety);
        float? oxygen = UixHudFadeRules.Fraction(v.Oxygen, v.MaxOxygen);
        // Raw satiety (clamped to 0..max) for the segment lines, which vanilla draws in raw units; present exactly when the fraction is.
        float? satietyValue = satiety.HasValue ? Math.Clamp(v.Satiety, 0f, v.MaxSatiety) : null;

        UixHudFadeTrigger triggers = UixHudFadeTrigger.None;
        if (!hasBaseline)
        {
            hasBaseline = true;
            refHealth = health;
            refSatiety = satiety;
            refSatietyValue = satietyValue;
            refOxygen = oxygen;
            refSlot = signals.ActiveSlot;
            refHotbarVersion = signals.HotbarVersion;
            triggers = UixHudFadeTrigger.FirstObservation;
            if (!StartHidden)
            {
                WakeAll();
            }
        }
        else
        {
            if (UixHudFadeRules.ChangedBeyond(refHealth, health, settings.HealthEpsilonFraction))
            {
                triggers |= UixHudFadeTrigger.Health;
                refHealth = health;
            }
            // Satiety: crossing a bar segment line (what the player sees tick down) or a large jump. The references move only when this
            // fires, so a slow drain accumulates until it reaches the next line.
            if (UixHudFadeRules.CrossedLine(refSatietyValue, satietyValue, UixCinematicHudSettings.SatietyLineInterval)
                || UixHudFadeRules.ChangedBeyond(refSatiety, satiety, settings.SatietyEpsilonFraction))
            {
                triggers |= UixHudFadeTrigger.Satiety;
                refSatiety = satiety;
                refSatietyValue = satietyValue;
            }
            if (UixHudFadeRules.ChangedBeyond(refOxygen, oxygen, settings.OxygenEpsilonFraction))
            {
                triggers |= UixHudFadeTrigger.Oxygen;
                refOxygen = oxygen;
            }
            if (signals.ActiveSlot != refSlot)
            {
                triggers |= UixHudFadeTrigger.HotbarSlot;
                refSlot = signals.ActiveSlot;
            }
            if (signals.HotbarVersion != refHotbarVersion)
            {
                triggers |= UixHudFadeTrigger.HotbarContents;
                refHotbarVersion = signals.HotbarVersion;
            }
            if ((triggers & (UixHudFadeTrigger.Health | UixHudFadeTrigger.Satiety | UixHudFadeTrigger.Oxygen)) != 0)
            {
                Wake(UixHudFadeElement.Vitals);
            }
            if ((triggers & (UixHudFadeTrigger.HotbarSlot | UixHudFadeTrigger.HotbarContents)) != 0)
            {
                WakeHotbar();
            }
        }

        UixHudFadeHold shared = (signals.DialogOpen ? UixHudFadeHold.Dialog : UixHudFadeHold.None)
            | (signals.PeekHeld ? UixHudFadeHold.Peek : UixHudFadeHold.None)
            | (signals.CursorFree ? UixHudFadeHold.Cursor : UixHudFadeHold.None);
        rawVitalsHolds = shared
            | (UixHudFadeRules.IsCritical(health, settings.HealthCriticalFraction) ? UixHudFadeHold.HealthCritical : UixHudFadeHold.None)
            | (UixHudFadeRules.IsCritical(satiety, settings.SatietyCriticalFraction) ? UixHudFadeHold.SatietyCritical : UixHudFadeHold.None);
        rawHotbarHolds = shared;
        ApplyHolds();

        LastTriggers = triggers;
        return triggers;
    }

    /// <summary>
    /// Advances every track by <paramref name="deltaSeconds"/> with <see cref="ForceHidden"/> or <see cref="Intro"/> as the force-hide input
    /// (see <see cref="UixHudFadeTrack.Advance(float, UixCinematicHudSettings, bool)"/>). During the intro a track that is not held has its
    /// idle timer pinned past the delay (<see cref="UixHudFadeTrack.ExpireIdle"/>): a hold that ended inside the intro (it kept the idle
    /// timer at 0) must not bring the track back when the intro ends.
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        foreach (UixHudFadeTrack track in tracks)
        {
            if (intro && !track.IsHeld)
            {
                track.ExpireIdle();
            }
            track.Advance(deltaSeconds, settings, forceHidden || intro);
        }
    }

    /// <summary>
    /// Wakes one track (e.g. a peek key tap). <see cref="UixHudFadeElement.Hotbar"/> goes through <see cref="WakeHotbar"/> and wakes the
    /// vitals too; <see cref="UixHudFadeElement.Vitals"/> wakes only the vitals. Nothing wakes during the <see cref="Intro"/>.
    /// </summary>
    public void Wake(UixHudFadeElement element)
    {
        if (element == UixHudFadeElement.Hotbar)
        {
            WakeHotbar();
        }
        else if (!intro)
        {
            Track(element).Wake();
        }
    }

    /// <summary>
    /// The one-way wake rule: wakes the hotbar and the vitals together, so whenever the hotbar reappears the vitals reappear too and both
    /// idle timers restart at the same moment (they fade out together). The reverse never happens: a vitals wake leaves the hotbar alone.
    /// A hold on the vitals (critical health / satiety) is unaffected; the wake only restarts their idle timer. Nothing wakes during the
    /// <see cref="Intro"/>.
    /// </summary>
    public void WakeHotbar()
    {
        if (intro)
        {
            return;
        }
        Hotbar.Wake();
        Vitals.Wake();
    }

    /// <summary>Wakes every track (nothing during the <see cref="Intro"/>).</summary>
    public void WakeAll()
    {
        if (intro)
        {
            return;
        }
        foreach (UixHudFadeTrack track in tracks)
        {
            track.Wake();
        }
    }

    /// <summary>
    /// Forgets the change references, clears <see cref="ForceHidden"/>, <see cref="Intro"/> and the holds and returns every track to the start
    /// state (shown, or hidden and idle with <see cref="StartHidden"/>); the next <see cref="Observe"/> is a first observation.
    /// </summary>
    public void Reset()
    {
        hasBaseline = false;
        forceHidden = false;
        intro = false;
        rawVitalsHolds = rawHotbarHolds = UixHudFadeHold.None;
        refHealth = refSatiety = refSatietyValue = refOxygen = null;
        refSlot = 0;
        refHotbarVersion = 0;
        LastTriggers = UixHudFadeTrigger.None;
        foreach (UixHudFadeTrack track in tracks)
        {
            track.Reset();
        }
        if (StartHidden)
        {
            DismissAll();
        }
    }

    /// <summary>Sets both tracks' holds from the last observation, masked to <see cref="IntroHolds"/> during the <see cref="Intro"/>.</summary>
    private void ApplyHolds()
    {
        UixHudFadeHold mask = intro ? IntroHolds : (UixHudFadeHold)~0;
        Vitals.SetHolds(rawVitalsHolds & mask);
        Hotbar.SetHolds(rawHotbarHolds & mask);
    }

    private void DismissAll()
    {
        foreach (UixHudFadeTrack track in tracks)
        {
            track.Dismiss();
        }
    }
}

/// <summary>
/// Cinematic mode, chat fade (<see cref="UixHudFadeElement.Chat"/>, Harmony-free): vanilla <c>HudDialogChat</c> closes an open, unfocused
/// chat with a hard cut once <see cref="VanillaHideAfterSeconds"/> passed since its last activity (new message, scroll, typing) when the
/// client setting <c>AutoChat</c> is on. This fades it out over the slow fade-out so it reaches 0 exactly when vanilla closes it (the
/// fade-out starts at <see cref="FadeOutStartSeconds"/>), and fades it in over the fast fade-in when it opens (<see cref="Opened"/>) or
/// activity resets vanilla's timer. Focused (typing): fully shown at once. The caller reads vanilla's idle time every frame the chat renders
/// and calls <see cref="Advance"/>.
/// <para>
/// World entry (<see cref="Suppress"/>, the mod calls it at session start): the chat stays at alpha 0 while it is <see cref="Suppressed"/>,
/// whatever vanilla opens it for; the lines still go into the history. During the world-entry intro (the <c>introActive</c> arguments,
/// <see cref="UixCinematicDirector.IsIntroActive"/>) nothing but focus lifts it; after the intro the next new activity (a message resetting
/// vanilla's timer), a fresh open (<see cref="Opened(bool)"/>) or auto-hide being off (vanilla never closes the chat then) lifts it and the
/// chat fades in. Focus (the player opens the chat) lifts it at any time and shows the chat fully at once.
/// </para>
/// </summary>
public sealed class UixChatFade
{
    /// <summary>Vanilla's chat timeout (VS 1.22.7 <c>HudDialogChat.OnFinalizeFrame</c>: <c>EllapsedMs - lastActivityMs &gt; 15000</c>).</summary>
    public const float VanillaHideAfterSeconds = 15f;

    /// <summary>
    /// How far vanilla's idle time must drop between two <see cref="Advance"/> calls to count as new activity (seconds; well above frame
    /// jitter, well below any real gap between a line and the frame before it).
    /// </summary>
    public const float ActivityDropSeconds = 0.05f;

    private UixCinematicHudSettings settings;
    private float? lastIdle;

    public UixChatFade(UixCinematicHudSettings? settings = null)
    {
        this.settings = (settings ?? UixCinematicHudSettings.Default).Sanitized();
    }

    /// <summary>The settings in use (sanitized on set; only the fade durations matter here).</summary>
    public UixCinematicHudSettings Settings
    {
        get => settings;
        set => settings = (value ?? UixCinematicHudSettings.Default).Sanitized();
    }

    /// <summary>The chat's track (only its progress is used: no idle timer, no holds).</summary>
    public UixHudFadeTrack Track { get; } = new(UixHudFadeElement.Chat);

    /// <summary>The alpha to draw the chat with, 0..1.</summary>
    public float Alpha => Track.Alpha;

    /// <summary>
    /// Idle seconds at which the fade-out starts so it ends at <paramref name="hideAfterSeconds"/>: hideAfter - fadeOut, at least 0.
    /// Non-finite or negative inputs count as 0.
    /// </summary>
    public static float FadeOutStartSeconds(float hideAfterSeconds, float fadeOutSeconds)
    {
        float hide = float.IsFinite(hideAfterSeconds) && hideAfterSeconds > 0f ? hideAfterSeconds : 0f;
        float fade = float.IsFinite(fadeOutSeconds) && fadeOutSeconds > 0f ? fadeOutSeconds : 0f;
        return Math.Max(0f, hide - fade);
    }

    /// <summary>
    /// Whether the chat heads to (or stays) visible: focused, auto-hide off (vanilla never hides it then), or idle for less than
    /// <see cref="FadeOutStartSeconds"/>. A NaN idle time counts as visible.
    /// </summary>
    public static bool WantsVisible(bool focused, bool autoHide, float idleSeconds, float hideAfterSeconds, float fadeOutSeconds)
        => focused || !autoHide || float.IsNaN(idleSeconds) || idleSeconds < FadeOutStartSeconds(hideAfterSeconds, fadeOutSeconds);

    /// <summary>Whether the chat is held at alpha 0 since <see cref="Suppress"/> (see the class remarks for what lifts it).</summary>
    public bool Suppressed { get; private set; }

    /// <summary>Holds the chat at alpha 0 (world entry) until focus, or after the intro new activity or a fresh open, lifts it.</summary>
    public void Suppress()
    {
        Suppressed = true;
        Track.HideNow();
    }

    /// <summary>The chat (re)opened: it starts hidden and fades in on the next <see cref="Advance"/> (or snaps in when focused).</summary>
    public void Opened() => Opened(introActive: false);

    /// <summary>
    /// The chat (re)opened: it starts hidden and fades in on the next <see cref="Advance"/> (or snaps in when focused). Outside the intro a
    /// fresh open also lifts <see cref="Suppressed"/>; during it (a join line made vanilla open the chat) the chat stays at alpha 0.
    /// </summary>
    public void Opened(bool introActive)
    {
        if (!introActive)
        {
            Suppressed = false;
        }
        Track.HideNow();
    }

    /// <summary>
    /// One frame: focused snaps to fully shown; otherwise the progress steps toward <see cref="WantsVisible"/> (vanilla's timeout
    /// <see cref="VanillaHideAfterSeconds"/>) with the fade durations. Returns <see cref="Alpha"/>.
    /// </summary>
    public float Advance(float deltaSeconds, bool focused, bool autoHide, float idleSeconds)
        => Advance(deltaSeconds, focused, autoHide, idleSeconds, introActive: false);

    /// <summary>
    /// One frame: focused lifts <see cref="Suppressed"/> and snaps to fully shown. Otherwise, after the intro, new activity (vanilla's idle
    /// time dropped by more than <see cref="ActivityDropSeconds"/> since the last call) or auto-hide off lifts it; while suppressed the
    /// progress heads to 0, else it steps toward <see cref="WantsVisible"/> (vanilla's timeout <see cref="VanillaHideAfterSeconds"/>) with the
    /// fade durations. Returns <see cref="Alpha"/>.
    /// </summary>
    public float Advance(float deltaSeconds, bool focused, bool autoHide, float idleSeconds, bool introActive)
    {
        bool activity = lastIdle is { } previous && float.IsFinite(idleSeconds) && idleSeconds < previous - ActivityDropSeconds;
        lastIdle = float.IsFinite(idleSeconds) ? idleSeconds : null;
        if (focused)
        {
            Suppressed = false;
            Track.ShowNow();
            return 1f;
        }
        if (Suppressed && !introActive && (activity || !autoHide))
        {
            Suppressed = false;
        }
        bool show = !Suppressed && WantsVisible(false, autoHide, idleSeconds, VanillaHideAfterSeconds, settings.FadeOutSeconds);
        Track.Step(show, deltaSeconds, settings);
        return Track.Alpha;
    }

    /// <summary>Back to fully shown, not suppressed.</summary>
    public void Reset()
    {
        Track.Reset();
        Suppressed = false;
        lastIdle = null;
    }
}
