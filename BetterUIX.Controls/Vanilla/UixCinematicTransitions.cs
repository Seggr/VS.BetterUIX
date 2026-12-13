using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The motion of the cinematic transitions (FEAT-0077; user-specified functional durations, STYLE-GUIDE 12 deviation list): the fade from
/// black on world entry (<see cref="DefaultWorldEntryFadeSeconds"/>, after <see cref="DefaultWorldEntryDelaySeconds"/> once the world is
/// visible), the fade to black on death (<see cref="DefaultDeathFadeSeconds"/>), the fade from black on respawn
/// (<see cref="DefaultRespawnFadeSeconds"/>, after <see cref="DefaultRespawnDelaySeconds"/>), and the letterbox bars easing in and out
/// (<see cref="DefaultLetterboxInSeconds"/> / <see cref="DefaultLetterboxOutSeconds"/>). <see cref="WithMotion"/>(false) snaps the fades and
/// the bars but keeps every delay, hold and wait (the states stay). Playground mirror: <c>CINEMATIC_TIMING</c> in
/// <c>playground/js/interfaces.js</c> (every numeric const here).
/// </summary>
public sealed record UixCinematicTransitionTiming
{
    /// <summary>World entry: fade from black, seconds.</summary>
    public const float DefaultWorldEntryFadeSeconds = 1.5f;

    /// <summary>World entry: black held this long once the world is ready, before the fade starts (seconds; kept with motion off).</summary>
    public const float DefaultWorldEntryDelaySeconds = 0.25f;

    /// <summary>
    /// World entry and respawn: the longest wait for the player's chunk (the world being ready to show) before the fade from black starts
    /// anyway (seconds; kept with motion off).
    /// </summary>
    public const float DefaultMaxWorldWaitSeconds = 5f;

    /// <summary>Death: fade to black, seconds (vanilla opens the death screen 2.5 s after death, so the black is complete by then).</summary>
    public const float DefaultDeathFadeSeconds = 1.2f;

    /// <summary>Respawn: fade from black, seconds.</summary>
    public const float DefaultRespawnFadeSeconds = 1.2f;

    /// <summary>Respawn: black held this long once the world is ready at the respawn point, before the fade starts (seconds).</summary>
    public const float DefaultRespawnDelaySeconds = 0.25f;

    /// <summary>Letterbox bars easing in, seconds.</summary>
    public const float DefaultLetterboxInSeconds = 0.8f;

    /// <summary>Letterbox bars easing out, seconds.</summary>
    public const float DefaultLetterboxOutSeconds = 0.8f;

    /// <summary>Showcase "Trigger fade": the black hold between the fade out and the fade in (seconds; kept with motion off).</summary>
    public const float DefaultShowcaseHoldSeconds = 0.6f;

    /// <summary>Showcase "Trigger letterbox": how long the bars stay wanted (seconds; kept with motion off).</summary>
    public const float DefaultShowcaseLetterboxSeconds = 4f;

    /// <summary>
    /// Largest frame delta one advance uses (seconds): the first world frame after the loading screen (or a hitch) carries a delta of many
    /// seconds, which would otherwise finish a fade before it was ever seen.
    /// </summary>
    public const float MaxStepSeconds = 0.1f;

    /// <summary>Largest accepted duration of any fade, delay, hold or wait (seconds).</summary>
    public const float MaxSeconds = 30f;

    public static UixCinematicTransitionTiming Default { get; } = new();

    public float WorldEntryFadeSeconds { get; init; } = DefaultWorldEntryFadeSeconds;

    public float WorldEntryDelaySeconds { get; init; } = DefaultWorldEntryDelaySeconds;

    public float MaxWorldWaitSeconds { get; init; } = DefaultMaxWorldWaitSeconds;

    public float DeathFadeSeconds { get; init; } = DefaultDeathFadeSeconds;

    public float RespawnFadeSeconds { get; init; } = DefaultRespawnFadeSeconds;

    public float RespawnDelaySeconds { get; init; } = DefaultRespawnDelaySeconds;

    public float LetterboxInSeconds { get; init; } = DefaultLetterboxInSeconds;

    public float LetterboxOutSeconds { get; init; } = DefaultLetterboxOutSeconds;

    public float ShowcaseHoldSeconds { get; init; } = DefaultShowcaseHoldSeconds;

    public float ShowcaseLetterboxSeconds { get; init; } = DefaultShowcaseLetterboxSeconds;

    /// <summary>This with every value usable: non-finite values take their default, everything is clamped to [0, <see cref="MaxSeconds"/>].</summary>
    public UixCinematicTransitionTiming Sanitized() => new()
    {
        WorldEntryFadeSeconds = Clamp(WorldEntryFadeSeconds, DefaultWorldEntryFadeSeconds),
        WorldEntryDelaySeconds = Clamp(WorldEntryDelaySeconds, DefaultWorldEntryDelaySeconds),
        MaxWorldWaitSeconds = Clamp(MaxWorldWaitSeconds, DefaultMaxWorldWaitSeconds),
        DeathFadeSeconds = Clamp(DeathFadeSeconds, DefaultDeathFadeSeconds),
        RespawnFadeSeconds = Clamp(RespawnFadeSeconds, DefaultRespawnFadeSeconds),
        RespawnDelaySeconds = Clamp(RespawnDelaySeconds, DefaultRespawnDelaySeconds),
        LetterboxInSeconds = Clamp(LetterboxInSeconds, DefaultLetterboxInSeconds),
        LetterboxOutSeconds = Clamp(LetterboxOutSeconds, DefaultLetterboxOutSeconds),
        ShowcaseHoldSeconds = Clamp(ShowcaseHoldSeconds, DefaultShowcaseHoldSeconds),
        ShowcaseLetterboxSeconds = Clamp(ShowcaseLetterboxSeconds, DefaultShowcaseLetterboxSeconds),
    };

    /// <summary>
    /// This with the motion gated by the theme's <c>motion.enabled</c> (STYLE-GUIDE 12): unchanged when <paramref name="motionEnabled"/>,
    /// else every fade and the letterbox ease 0 (they snap); delays, holds and waits stay, so every state still happens in the same order.
    /// </summary>
    public UixCinematicTransitionTiming WithMotion(bool motionEnabled) => motionEnabled
        ? this
        : this with
        {
            WorldEntryFadeSeconds = 0f,
            DeathFadeSeconds = 0f,
            RespawnFadeSeconds = 0f,
            LetterboxInSeconds = 0f,
            LetterboxOutSeconds = 0f,
        };

    /// <summary>A frame delta made usable for one advance: non-finite or negative = 0, at most <see cref="MaxStepSeconds"/>.</summary>
    public static float Step(float deltaSeconds) => float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? Math.Min(deltaSeconds, MaxStepSeconds) : 0f;

    private static float Clamp(float value, float fallback) => float.IsFinite(value) ? Math.Clamp(value, 0f, MaxSeconds) : fallback;
}

/// <summary>Where the fade layer is (<see cref="UixCinematicFade.Phase"/>).</summary>
public enum UixCinematicFadePhase
{
    /// <summary>Nothing drawn (alpha 0, no fade or wait pending).</summary>
    Clear = 0,

    /// <summary>Heading to black.</summary>
    ToBlack = 1,

    /// <summary>Fully black, nothing pending (or holding before a queued fade from black).</summary>
    Black = 2,

    /// <summary>Heading back to clear (including the delay before the fade starts).</summary>
    FromBlack = 3,
}

/// <summary>
/// The fade-through-black layer's state machine (FEAT-0077; Harmony-free, no game types). A linear coverage <see cref="Progress"/> (0 =
/// clear, 1 = black) moves toward its target at a rate of 1 / duration per second (a partial fade takes its share of the duration; a
/// duration of 0 snaps) and is drawn at <see cref="Alpha"/> (<see cref="UixHudFadeRules.Ease"/>, the same curve both ways, so reversing
/// midway never jumps). Requests replace each other; <see cref="FadeFromBlack"/> may wait first (the progress holds during the wait) and
/// <see cref="FadeThroughBlack"/> queues a hold and a fade from black after reaching black. <see cref="Advance"/> takes the frame delta
/// through <see cref="UixCinematicTransitionTiming.Step"/>; time left over when a fade completes carries into the next stage.
/// </summary>
public sealed class UixCinematicFade
{
    /// <summary>Safety bound of stage changes in one <see cref="Advance"/>.</summary>
    private const int MaxStagesPerAdvance = 8;

    private float target;
    private float fadeSeconds;
    private float waitRemaining;
    private bool hasFollowUp;
    private float followUpHoldSeconds;
    private float followUpFadeSeconds;

    /// <summary>Linear coverage, 0 = clear, 1 = black.</summary>
    public float Progress { get; private set; }

    /// <summary>The alpha to draw the fade layer with (eased <see cref="Progress"/>), 0..1.</summary>
    public float Alpha => UixHudFadeRules.Ease(Progress);

    /// <summary>Whether the layer is heading to (or staying) black.</summary>
    public bool IsCovering => target >= 1f;

    /// <summary>Fully black.</summary>
    public bool IsBlack => Progress >= 1f;

    /// <summary>Nothing to draw: clear and not heading anywhere else.</summary>
    public bool IsClear => Progress <= 0f && target <= 0f;

    /// <summary>Seconds left before the current request starts moving (a <see cref="FadeFromBlack"/> delay or a through-black hold).</summary>
    public float WaitRemaining => waitRemaining;

    /// <summary>The current phase.</summary>
    public UixCinematicFadePhase Phase
    {
        get
        {
            if (target >= 1f)
            {
                return Progress >= 1f ? UixCinematicFadePhase.Black : UixCinematicFadePhase.ToBlack;
            }
            return Progress <= 0f ? UixCinematicFadePhase.Clear : UixCinematicFadePhase.FromBlack;
        }
    }

    /// <summary>Jumps to fully black and stays there (nothing pending).</summary>
    public void Cover()
    {
        Progress = 1f;
        target = 1f;
        fadeSeconds = 0f;
        waitRemaining = 0f;
        hasFollowUp = false;
    }

    /// <summary>Jumps to clear (nothing pending).</summary>
    public void Clear()
    {
        Progress = 0f;
        target = 0f;
        fadeSeconds = 0f;
        waitRemaining = 0f;
        hasFollowUp = false;
    }

    /// <summary>Fades to black over <paramref name="seconds"/> (for the full range) from wherever the layer is now; cancels anything pending.</summary>
    public void FadeToBlack(float seconds)
    {
        target = 1f;
        fadeSeconds = Duration(seconds);
        waitRemaining = 0f;
        hasFollowUp = false;
    }

    /// <summary>
    /// Fades back to clear over <paramref name="seconds"/> (for the full range) after <paramref name="delaySeconds"/> (the layer holds its
    /// coverage meanwhile); cancels anything pending.
    /// </summary>
    public void FadeFromBlack(float seconds, float delaySeconds = 0f)
    {
        target = 0f;
        fadeSeconds = Duration(seconds);
        waitRemaining = Duration(delaySeconds);
        hasFollowUp = false;
    }

    /// <summary>
    /// Fades to black over <paramref name="outSeconds"/>, holds black for <paramref name="holdSeconds"/>, then fades back to clear over
    /// <paramref name="inSeconds"/> (the showcase demo); cancels anything pending.
    /// </summary>
    public void FadeThroughBlack(float outSeconds, float holdSeconds, float inSeconds)
    {
        FadeToBlack(outSeconds);
        hasFollowUp = true;
        followUpHoldSeconds = Duration(holdSeconds);
        followUpFadeSeconds = Duration(inSeconds);
    }

    /// <summary>
    /// Drops the motion of the current and any queued fade (they snap on the next <see cref="Advance"/>); waits and holds stay. For the theme's
    /// <c>motion.enabled</c> turning off mid-fade.
    /// </summary>
    public void DropMotion()
    {
        fadeSeconds = 0f;
        followUpFadeSeconds = 0f;
    }

    /// <summary>
    /// Advances by <paramref name="deltaSeconds"/> (<see cref="UixCinematicTransitionTiming.Step"/>): the wait runs down first, then the
    /// progress moves toward the target; on reaching black a queued through-black hold and fade from black start, using the time left over.
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        float dt = UixCinematicTransitionTiming.Step(deltaSeconds);
        for (int stage = 0; stage < MaxStagesPerAdvance; stage++)
        {
            if (waitRemaining > 0f)
            {
                if (dt < waitRemaining)
                {
                    waitRemaining -= dt;
                    return;
                }
                dt -= waitRemaining;
                waitRemaining = 0f;
            }
            if (Progress != target)
            {
                if (!(fadeSeconds > 0f))
                {
                    Progress = target;
                }
                else
                {
                    float need = Math.Abs(target - Progress) * fadeSeconds;
                    if (dt < need)
                    {
                        float step = dt / fadeSeconds;
                        Progress = target > Progress ? Math.Min(target, Progress + step) : Math.Max(target, Progress - step);
                        return;
                    }
                    dt -= need;
                    Progress = target;
                }
            }
            if (hasFollowUp && target >= 1f)
            {
                hasFollowUp = false;
                target = 0f;
                fadeSeconds = followUpFadeSeconds;
                waitRemaining = followUpHoldSeconds;
                continue;
            }
            return;
        }
    }

    private static float Duration(float seconds)
        => float.IsFinite(seconds) ? Math.Clamp(seconds, 0f, UixCinematicTransitionTiming.MaxSeconds) : 0f;
}

/// <summary>The moments that want the letterbox (several may be active at once; the bars are up while any is).</summary>
[Flags]
public enum UixLetterboxMoment
{
    None = 0,

    /// <summary>The welcome title card on world entry is on screen (fading in or held) or waiting in the queue.</summary>
    Welcome = 1 << 0,

    /// <summary>The death screen is up.</summary>
    Death = 1 << 1,

    /// <summary>The player sleeps in a bed.</summary>
    Sleep = 1 << 2,

    /// <summary>The showcase's "Trigger letterbox" demo.</summary>
    Showcase = 1 << 3,
}

/// <summary>
/// The letterbox controller (FEAT-0077; Harmony-free): the set of active <see cref="UixLetterboxMoment"/>s is the target (bars wanted while
/// any is set), a linear <see cref="Progress"/> eases toward it over <see cref="InSeconds"/> / <see cref="OutSeconds"/>
/// (<see cref="UixHudFadeRules.Step"/>; 0 snaps) and <see cref="Amount"/> is the eased bar height fraction 0..1
/// (<see cref="UixHudFadeRules.Ease"/>), for <see cref="UixLetterboxLayout.Compute"/>. Starts hidden with no moment.
/// </summary>
public sealed class UixLetterbox
{
    private float inSeconds = UixCinematicTransitionTiming.DefaultLetterboxInSeconds;
    private float outSeconds = UixCinematicTransitionTiming.DefaultLetterboxOutSeconds;

    /// <summary>The active moments.</summary>
    public UixLetterboxMoment Moments { get; private set; }

    /// <summary>Whether any moment wants the bars (the target; also the cinematic HUD's force-hide input).</summary>
    public bool IsWanted => Moments != UixLetterboxMoment.None;

    /// <summary>Linear progress, 0 = no bars, 1 = full bars.</summary>
    public float Progress { get; private set; }

    /// <summary>The eased bar height fraction 0..1 to draw with.</summary>
    public float Amount => UixHudFadeRules.Ease(Progress);

    /// <summary>Fully out (nothing to draw).</summary>
    public bool IsHidden => Progress <= 0f;

    /// <summary>Fully in.</summary>
    public bool IsShown => Progress >= 1f;

    /// <summary>Ease-in duration (seconds; non-finite = default, clamped to [0, <see cref="UixCinematicTransitionTiming.MaxSeconds"/>]).</summary>
    public float InSeconds
    {
        get => inSeconds;
        set => inSeconds = Duration(value, UixCinematicTransitionTiming.DefaultLetterboxInSeconds);
    }

    /// <summary>Ease-out duration (seconds; same rules as <see cref="InSeconds"/>).</summary>
    public float OutSeconds
    {
        get => outSeconds;
        set => outSeconds = Duration(value, UixCinematicTransitionTiming.DefaultLetterboxOutSeconds);
    }

    /// <summary>Sets or clears <paramref name="moment"/> (any combination of flags).</summary>
    public void Set(UixLetterboxMoment moment, bool active)
        => Moments = active ? Moments | moment : Moments & ~moment;

    /// <summary>Whether every flag of <paramref name="moment"/> is active.</summary>
    public bool Has(UixLetterboxMoment moment) => moment != UixLetterboxMoment.None && (Moments & moment) == moment;

    /// <summary>Moves the progress toward <see cref="IsWanted"/> by <paramref name="deltaSeconds"/> (<see cref="UixCinematicTransitionTiming.Step"/>).</summary>
    public void Advance(float deltaSeconds)
        => Progress = UixHudFadeRules.Step(Progress, IsWanted, UixCinematicTransitionTiming.Step(deltaSeconds), inSeconds, outSeconds);

    /// <summary>No moments, no bars.</summary>
    public void Reset()
    {
        Moments = UixLetterboxMoment.None;
        Progress = 0f;
    }

    private static float Duration(float seconds, float fallback)
        => float.IsFinite(seconds) ? Math.Clamp(seconds, 0f, UixCinematicTransitionTiming.MaxSeconds) : fallback;
}

/// <summary>The two letterbox bars this frame (render px; <see cref="UixLetterboxLayout.Compute"/>). Empty rects have no height.</summary>
/// <param name="Top">The top bar, from the frame's top edge down.</param>
/// <param name="Bottom">The bottom bar, from the frame's bottom edge up.</param>
public readonly record struct UixLetterboxGeometry(UixRect Top, UixRect Bottom)
{
    /// <summary>Nothing to draw.</summary>
    public bool IsEmpty => Top.Height <= 0f && Bottom.Height <= 0f;
}

/// <summary>
/// Letterbox geometry (FEAT-0077): each bar is <see cref="HeightFraction"/> of the FRAME height times the eased amount (not GUI-scaled:
/// it frames the picture, not the GUI), whole px, spanning the frame width. A keep-clear rect (the death screen's card) shortens a bar so it
/// ends at least <see cref="KeepClearMarginUnits"/> (x the GUI scale) away from it, never below 0. Playground mirror: <c>LETTERBOX_LAYOUT</c>.
/// </summary>
public static class UixLetterboxLayout
{
    /// <summary>Full bar height as a fraction of the frame height (each bar).</summary>
    public const float HeightFraction = 0.1f;

    /// <summary>Gap a bar keeps from a keep-clear rect, unscaled units (x the GUI scale).</summary>
    public const float KeepClearMarginUnits = 8f;

    /// <summary>The bar height in whole px for a frame <paramref name="frameHeight"/> px high at the eased <paramref name="amount"/> 0..1.</summary>
    public static float BarHeight(float frameHeight, float amount)
    {
        float h = float.IsFinite(frameHeight) && frameHeight > 0f ? frameHeight : 0f;
        float a = float.IsNaN(amount) ? 0f : Math.Clamp(amount, 0f, 1f);
        return UixPixel.RoundHalfUp(h * HeightFraction * a);
    }

    /// <summary>
    /// The bars for a frame <paramref name="frameWidth"/> x <paramref name="frameHeight"/> render px at <paramref name="amount"/>; with
    /// <paramref name="keepClear"/> (render px) each bar stops <see cref="KeepClearMarginUnits"/> x <paramref name="scale"/> short of it
    /// (floored to whole px, never negative). A keep-clear rect without height is ignored.
    /// </summary>
    public static UixLetterboxGeometry Compute(float frameWidth, float frameHeight, float amount, float scale = 1f, UixRect? keepClear = null)
    {
        float fw = float.IsFinite(frameWidth) && frameWidth > 0f ? frameWidth : 0f;
        float fh = float.IsFinite(frameHeight) && frameHeight > 0f ? frameHeight : 0f;
        float bar = BarHeight(fh, amount);
        float top = bar;
        float bottom = bar;
        if (keepClear is { } k && k.Height > 0f && float.IsFinite(k.Y) && float.IsFinite(k.Height))
        {
            float margin = KeepClearMarginUnits * UixPixel.SafeScale(scale);
            top = Math.Min(top, Math.Max(0f, MathF.Floor(k.Y - margin)));
            bottom = Math.Min(bottom, Math.Max(0f, MathF.Floor(fh - (k.Y + k.Height) - margin)));
        }
        return new UixLetterboxGeometry(new UixRect(0f, 0f, fw, top), new UixRect(0f, fh - bottom, fw, bottom));
    }
}

/// <summary>One sample of everything the cinematic transitions react to (taken once per frame by the mod).</summary>
/// <param name="PlayerPresent">The own player entity exists (the world is on screen; the loading screen is gone).</param>
/// <param name="WorldReady">The chunk at the player's position is loaded (only read while a fade from black waits for it).</param>
/// <param name="Alive">The own player is alive.</param>
/// <param name="DeathScreenOpen">The death screen is up.</param>
/// <param name="Sleeping">The player lies in a bed.</param>
/// <param name="WelcomeCard">The welcome title card is on screen (not yet fading out) or queued.</param>
/// <param name="DialogOpen">
/// A real GUI dialog other than the death screen is open (a <c>Dialog</c>-type GUI that takes focus, e.g. character creation on a new world,
/// the inventory; never the chat HUD, even while typing): the welcome and sleep bars step aside so they never cover it.
/// </param>
/// <param name="WelcomeInProgress">
/// The welcome title card is anywhere in the title card queue: waiting, fading in, held or fading out (it has not finished). Keeps the
/// world-entry intro running (<see cref="UixCinematicDirector.IsIntroActive"/>), like <paramref name="WelcomeCard"/>.
/// </param>
/// <param name="WelcomeExpected">
/// Title cards are on and the join welcome line has not arrived yet: the intro waits for it, at most
/// <see cref="UixCinematicDirector.IntroWelcomeWaitSeconds"/> after the player first appeared.
/// </param>
public readonly record struct UixCinematicSignals(
    bool PlayerPresent, bool WorldReady, bool Alive, bool DeathScreenOpen, bool Sleeping, bool WelcomeCard, bool DialogOpen = false,
    bool WelcomeInProgress = false, bool WelcomeExpected = false);

/// <summary>
/// The cinematic transitions' director (FEAT-0077; Harmony-free, no game types): turns per-frame <see cref="UixCinematicSignals"/> into
/// <see cref="Fade"/> requests and <see cref="Letterbox"/> moments.
/// <list type="bullet">
/// <item>World entry: with fades the layer starts black (<see cref="UixCinematicFade.Cover"/> at construction). Once the player exists the
/// fade from black (<see cref="UixCinematicTransitionTiming.WorldEntryFadeSeconds"/> after
/// <see cref="UixCinematicTransitionTiming.WorldEntryDelaySeconds"/>) waits for <see cref="UixCinematicSignals.WorldReady"/>, at most
/// <see cref="UixCinematicTransitionTiming.MaxWorldWaitSeconds"/>. A player who joins dead stays black (the death screen follows).</item>
/// <item>Death (alive to dead): fade to black over <see cref="UixCinematicTransitionTiming.DeathFadeSeconds"/>; any waiting reveal is
/// dropped.</item>
/// <item>Respawn (dead to alive): fade from black like world entry, with the respawn duration and delay (also waits for the world).</item>
/// <item>Letterbox: <see cref="UixLetterboxMoment.Welcome"/>, <see cref="UixLetterboxMoment.Death"/> and
/// <see cref="UixLetterboxMoment.Sleep"/> follow their signals every observation (welcome and sleep only while no other GUI dialog is open,
/// <see cref="UixCinematicSignals.DialogOpen"/>, so the bars never cover one; the death screen keeps its bars, which stop short of its card); <see cref="UixLetterboxMoment.Showcase"/> runs for
/// <see cref="UixCinematicTransitionTiming.ShowcaseLetterboxSeconds"/>. Storm warnings never raise it.</item>
/// <item>World-entry intro (<see cref="IsIntroActive"/>, read by the cinematic HUD and chat fades): from construction (before the first world
/// frame) until, after the player first appeared, the entry fade is clear (no reveal waiting; always with <see cref="FadesEnabled"/> false),
/// the welcome card has finished (<see cref="UixCinematicSignals.WelcomeCard"/> / <see cref="UixCinematicSignals.WelcomeInProgress"/>) and
/// no welcome is still expected (<see cref="UixCinematicSignals.WelcomeExpected"/>, waited for at most
/// <see cref="IntroWelcomeWaitSeconds"/>). It ends once per session. A player who joins dead stays in the intro until the respawn fade has
/// cleared.</item>
/// </list>
/// With <see cref="FadesEnabled"/> false the fade stays clear; with <see cref="LetterboxEnabled"/> false no moment is set and
/// <see cref="HudForceHidden"/> stays false. Call <see cref="Observe"/> then <see cref="Advance"/> once per frame.
/// </summary>
public sealed class UixCinematicDirector
{
    /// <summary>
    /// Longest wait for the join welcome line after the player first appeared (seconds): the server sends it right after the client reports
    /// itself loaded, normally within a second; a server that sends none must not hold the intro for long.
    /// </summary>
    public const float IntroWelcomeWaitSeconds = 3f;

    private UixCinematicTransitionTiming timing;
    private bool entered;
    private bool wasAlive = true;
    private bool revealPending;
    private float revealWaited;
    private float revealSeconds;
    private float revealDelay;
    private float showcaseLetterboxRemaining;
    private bool introDone;
    private float introWelcomeWaited;

    public UixCinematicDirector(bool fadesEnabled, bool letterboxEnabled, UixCinematicTransitionTiming? timing = null)
    {
        FadesEnabled = fadesEnabled;
        LetterboxEnabled = letterboxEnabled;
        this.timing = (timing ?? UixCinematicTransitionTiming.Default).Sanitized();
        ApplyLetterboxTiming();
        if (FadesEnabled)
        {
            Fade.Cover();
        }
    }

    /// <summary>Whether the fade-through-black transitions run (<c>CinematicFadeTransitions</c>).</summary>
    public bool FadesEnabled { get; }

    /// <summary>Whether the letterbox runs (<c>CinematicLetterbox</c>).</summary>
    public bool LetterboxEnabled { get; }

    /// <summary>The fade layer.</summary>
    public UixCinematicFade Fade { get; } = new();

    /// <summary>The letterbox bars.</summary>
    public UixLetterbox Letterbox { get; } = new();

    /// <summary>
    /// The timing in use (sanitized on set). New fade requests use it; the letterbox durations change at once; a timing without fade motion
    /// (<see cref="UixCinematicTransitionTiming.WithMotion"/>(false)) also snaps a fade already running (<see cref="UixCinematicFade.DropMotion"/>).
    /// </summary>
    public UixCinematicTransitionTiming Timing
    {
        get => timing;
        set
        {
            timing = (value ?? UixCinematicTransitionTiming.Default).Sanitized();
            ApplyLetterboxTiming();
            if (timing.WorldEntryFadeSeconds == 0f && timing.DeathFadeSeconds == 0f && timing.RespawnFadeSeconds == 0f)
            {
                Fade.DropMotion();
            }
        }
    }

    /// <summary>True once the player was first observed (the world entry reveal was decided).</summary>
    public bool HasEntered => entered;

    /// <summary>A fade from black waits for <see cref="UixCinematicSignals.WorldReady"/> (or the max wait); the mod samples the chunk only then.</summary>
    public bool IsAwaitingWorld => revealPending;

    /// <summary>
    /// The cinematic HUD fade's force-hide input (<see cref="UixCinematicHudFade.ForceHidden"/>): true while the letterbox is enabled and
    /// wanted by any moment.
    /// </summary>
    public bool HudForceHidden => LetterboxEnabled && Letterbox.IsWanted;

    /// <summary>
    /// The world-entry intro is running (see the class remarks): true from construction until its end conditions first hold in an
    /// <see cref="Observe"/>, then false for good.
    /// </summary>
    public bool IsIntroActive => !introDone;

    /// <summary>Applies one sample (see the class remarks). Nothing happens before the player exists (the world entry black holds).</summary>
    public void Observe(in UixCinematicSignals signals)
    {
        if (!signals.PlayerPresent)
        {
            return;
        }
        if (!entered)
        {
            entered = true;
            wasAlive = signals.Alive;
            if (signals.Alive)
            {
                BeginReveal(timing.WorldEntryFadeSeconds, timing.WorldEntryDelaySeconds);
            }
        }
        else if (wasAlive && !signals.Alive)
        {
            wasAlive = false;
            revealPending = false;
            if (FadesEnabled)
            {
                Fade.FadeToBlack(timing.DeathFadeSeconds);
            }
        }
        else if (!wasAlive && signals.Alive)
        {
            wasAlive = true;
            BeginReveal(timing.RespawnFadeSeconds, timing.RespawnDelaySeconds);
        }

        if (revealPending && (signals.WorldReady || revealWaited >= timing.MaxWorldWaitSeconds))
        {
            revealPending = false;
            if (FadesEnabled)
            {
                Fade.FadeFromBlack(revealSeconds, revealDelay);
            }
        }

        if (LetterboxEnabled)
        {
            Letterbox.Set(UixLetterboxMoment.Welcome, signals.WelcomeCard && !signals.DialogOpen);
            Letterbox.Set(UixLetterboxMoment.Death, signals.DeathScreenOpen);
            Letterbox.Set(UixLetterboxMoment.Sleep, signals.Sleeping && !signals.DialogOpen);
        }

        if (!introDone)
        {
            bool fadeClear = !FadesEnabled || (!revealPending && Fade.IsClear);
            bool welcome = signals.WelcomeCard || signals.WelcomeInProgress;
            bool awaitingWelcome = signals.WelcomeExpected && introWelcomeWaited < IntroWelcomeWaitSeconds;
            introDone = fadeClear && !welcome && !awaitingWelcome;
        }
    }

    /// <summary>
    /// Advances by <paramref name="deltaSeconds"/> (<see cref="UixCinematicTransitionTiming.Step"/>): the world wait, the fade, the
    /// letterbox and the showcase letterbox timer.
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        float dt = UixCinematicTransitionTiming.Step(deltaSeconds);
        if (revealPending)
        {
            revealWaited = Math.Min(UixCinematicTransitionTiming.MaxSeconds, revealWaited + dt);
        }
        if (entered && !introDone)
        {
            introWelcomeWaited = Math.Min(UixCinematicTransitionTiming.MaxSeconds, introWelcomeWaited + dt);
        }
        if (showcaseLetterboxRemaining > 0f)
        {
            showcaseLetterboxRemaining -= dt;
            if (showcaseLetterboxRemaining <= 0f)
            {
                showcaseLetterboxRemaining = 0f;
                Letterbox.Set(UixLetterboxMoment.Showcase, false);
            }
        }
        Fade.Advance(dt);
        Letterbox.Advance(dt);
    }

    /// <summary>
    /// The showcase's "Trigger fade": fade to black (death duration), hold <see cref="UixCinematicTransitionTiming.ShowcaseHoldSeconds"/>,
    /// fade from black (respawn duration). False (nothing happens) when fades are off.
    /// </summary>
    public bool ShowcaseFade()
    {
        if (!FadesEnabled)
        {
            return false;
        }
        Fade.FadeThroughBlack(timing.DeathFadeSeconds, timing.ShowcaseHoldSeconds, timing.RespawnFadeSeconds);
        return true;
    }

    /// <summary>
    /// The showcase's "Trigger letterbox": the bars are wanted for <see cref="UixCinematicTransitionTiming.ShowcaseLetterboxSeconds"/>
    /// (a second trigger restarts the time). False (nothing happens) when the letterbox is off.
    /// </summary>
    public bool ShowcaseLetterbox()
    {
        if (!LetterboxEnabled)
        {
            return false;
        }
        Letterbox.Set(UixLetterboxMoment.Showcase, true);
        showcaseLetterboxRemaining = Math.Max(timing.ShowcaseLetterboxSeconds, float.Epsilon);
        return true;
    }

    private void BeginReveal(float seconds, float delay)
    {
        revealPending = true;
        revealWaited = 0f;
        revealSeconds = seconds;
        revealDelay = delay;
    }

    private void ApplyLetterboxTiming()
    {
        Letterbox.InSeconds = timing.LetterboxInSeconds;
        Letterbox.OutSeconds = timing.LetterboxOutSeconds;
    }
}

/// <summary>
/// The cinematic transitions' look (FEAT-0077): named colour-only style classes (Normal fill, class opacity folded in) so a style document
/// (<c>ModConfig/betteruix-styles/*.json</c>) can restyle them.
/// <list type="bullet">
/// <item><see cref="FadeClass"/> <c>cinematic.fade</c>: the fade-through-black layer at full coverage, theme shadow x <see cref="FadeAlpha"/>
/// (opaque black by default; a translucent override leaves the world dimly visible at full coverage, the death screen included).</item>
/// <item><see cref="LetterboxClass"/> <c>cinematic.letterbox</c>: both letterbox bars, theme shadow x <see cref="LetterboxAlpha"/>.</item>
/// </list>
/// Playground mirror: <c>CINEMATIC_STYLE</c> / <c>CINEMATIC_CLASSES</c> in <c>playground/js/interfaces.js</c>.
/// </summary>
public static class UixCinematicStyles
{
    public const string FadeClass = "cinematic.fade";
    public const string LetterboxClass = "cinematic.letterbox";

    /// <summary>Alpha multiplier of the theme shadow colour for the fade layer at full coverage.</summary>
    public const float FadeAlpha = 1f;

    /// <summary>Alpha multiplier of the theme shadow colour for the letterbox bars.</summary>
    public const float LetterboxAlpha = 1f;

    /// <summary>Every class, in registration order (playground <c>CINEMATIC_CLASSES</c>).</summary>
    public static IReadOnlyList<string> Classes { get; } = new[] { FadeClass, LetterboxClass };

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(FadeClass, Fade);
        UixStyleRegistry.Register(LetterboxClass, Letterbox);
    }

    /// <summary><c>cinematic.fade</c> default fill: theme shadow x <see cref="FadeAlpha"/>.</summary>
    public static UixStateStyles Fade(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.Shadow.MultiplyAlpha(FadeAlpha)));
    }

    /// <summary><c>cinematic.letterbox</c> default fill: theme shadow x <see cref="LetterboxAlpha"/>.</summary>
    public static UixStateStyles Letterbox(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.Shadow.MultiplyAlpha(LetterboxAlpha)));
    }

    /// <summary>The fade layer's colour at full coverage, resolved through the registry (<see cref="UixFeedbackStyles.FillOf"/>).</summary>
    public static UixColor FadeColor(UixTheme theme) => UixFeedbackStyles.FillOf(FadeClass, theme);

    /// <summary>The letterbox bars' colour, resolved through the registry (<see cref="UixFeedbackStyles.FillOf"/>).</summary>
    public static UixColor LetterboxColor(UixTheme theme) => UixFeedbackStyles.FillOf(LetterboxClass, theme);
}
