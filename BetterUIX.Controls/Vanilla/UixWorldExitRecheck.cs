using System;

namespace BetterUIX.Controls.Vanilla;

/// <summary>What the main menu's world-exit re-check does on one frame (<see cref="UixWorldExitRecheck.Decide"/>).</summary>
public enum UixWorldExitRecheckStep
{
    /// <summary>The world is still being left (or that cannot be read yet): check again on the next frame.</summary>
    Wait,

    /// <summary>The world is gone and the menu is ours to keep: re-apply whatever patches are missing.</summary>
    Heal,

    /// <summary>Nothing to do: the welcome screen is off, or a new world started (its start re-activates the menu anyway).</summary>
    Stop,

    /// <summary>Waited <see cref="UixWorldExitRecheck.DefaultMaxWaitFrames"/> frames and the world still looks active: stop (log once).</summary>
    GiveUp,
}

/// <summary>
/// The decision behind the main menu's world-exit re-check (mod side: <c>BetterUIX.Vanilla.MainMenu.MainMenuWorldExitRecheck</c>).
/// After a world, another mod's <c>Dispose</c> may have removed every Harmony patch in the process (<c>UnpatchAll(null)</c>: a null id
/// matches all owners), including the process-lifetime main menu patches, which nothing else re-applies before the next world. The
/// re-check is queued once per world exit and runs on later frames: it waits while the world is still being left (the singleplayer
/// server shuts down on its own thread, and its mods' <c>Dispose</c> can remove patches again), then heals. Pure and offender-agnostic.
/// </summary>
public static class UixWorldExitRecheck
{
    /// <summary>
    /// How many frames the re-check waits for the world to be fully left: about 30 s at the main menu's 60 fps cap (vanilla sets
    /// <c>MaxFps = 60</c> on every screen but the running game), room for a singleplayer server saving a large world on shutdown.
    /// </summary>
    public const int DefaultMaxWaitFrames = 1800;

    /// <summary>
    /// One frame's step. In order: a new world session started since the re-check was queued (<paramref name="sessionRestarted"/>) or
    /// the welcome screen is not active (<paramref name="menuActive"/> false) -> <see cref="UixWorldExitRecheckStep.Stop"/>; the world
    /// is known to be gone (<paramref name="worldActive"/> false) -> <see cref="UixWorldExitRecheckStep.Heal"/>; otherwise (still active,
    /// or unknown: null is never taken for "no world") <see cref="UixWorldExitRecheckStep.Wait"/> until <paramref name="framesWaited"/>
    /// reaches <paramref name="maxWaitFrames"/>, then <see cref="UixWorldExitRecheckStep.GiveUp"/>.
    /// </summary>
    /// <param name="menuActive">The main menu welcome screen gate is open (patches applied or meant to be: BetterMods on, ReplaceMainMenu on).</param>
    /// <param name="sessionRestarted">A world session started after the re-check was queued.</param>
    /// <param name="worldActive">A world is loaded, loading or being left, or the singleplayer server runs; null when that cannot be read.</param>
    /// <param name="framesWaited">Frames already waited (0 on the first run).</param>
    /// <param name="maxWaitFrames">The wait bound; 0 gives up on the first frame the world still looks active.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="framesWaited"/> or <paramref name="maxWaitFrames"/> is negative.</exception>
    public static UixWorldExitRecheckStep Decide(bool menuActive, bool sessionRestarted, bool? worldActive, int framesWaited,
        int maxWaitFrames = DefaultMaxWaitFrames)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(framesWaited);
        ArgumentOutOfRangeException.ThrowIfNegative(maxWaitFrames);
        if (sessionRestarted || !menuActive)
        {
            return UixWorldExitRecheckStep.Stop;
        }
        if (worldActive == false)
        {
            return UixWorldExitRecheckStep.Heal;
        }
        return framesWaited >= maxWaitFrames ? UixWorldExitRecheckStep.GiveUp : UixWorldExitRecheckStep.Wait;
    }
}
