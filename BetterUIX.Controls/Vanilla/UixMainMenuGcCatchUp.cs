namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Vanilla fix for the main menu's garbage-collection catch-up (<see cref="UixVanillaUiConfig.CapMainMenuGcCatchUp"/>, VS 1.22.7).
/// Vanilla's home screen (<c>GuiScreenMainRight.Render</c> -> <c>ensureLOHCompacted(dt)</c>) adds every frame's <c>dt</c> to an
/// accumulator that starts at -5 s when the screen loads; once it passes 1 s while the managed heap is over 300 MB it forces a full
/// compacting GC (with the game's RAM optimisation on), resets the accumulator to 0 and counts an attempt (at most 7). The frame time
/// is uncapped (<c>ClientPlatformWindows</c>), so the first menu frame after leaving a world carries the whole exit freeze (often 10 s
/// and more) and collects at once, and each collection's own multi-second frame pushes the accumulator over 1 s again on the very next
/// frame: the collections chain on consecutive frames and the menu stutters for seconds.
/// <para>
/// <see cref="Clamp"/> caps what a single frame adds (<see cref="MaxFrameSeconds"/>), so the accumulator follows real time at any frame
/// rate the menu actually renders at, while one long frame (the exit freeze, a collection) can no longer skip the 5 s grace or the 1 s
/// period on its own. Vanilla's memory threshold, attempt limit and periodic behaviour are unchanged.
/// </para>
/// </summary>
public static class UixMainMenuGcCatchUp
{
    /// <summary>
    /// The most one frame adds to vanilla's GC accumulator, in seconds: a quarter second (4 fps). Any frame rate the menu really renders
    /// at (even a slow machine's 10 to 20 fps) stays below it and counts exactly as in vanilla; only hitches longer than that (the exit
    /// freeze, a forced collection) are cut. Small enough that the first collection (accumulator from -5 s to past 1 s) needs more than
    /// 24 frames and every later one more than 4 frames after the previous, so collections can no longer run on consecutive frames;
    /// large enough that a uniformly slow menu (one hitch after another) still reaches vanilla's compaction within a few seconds.
    /// </summary>
    public const float MaxFrameSeconds = 0.25f;

    /// <summary>
    /// <paramref name="dt"/> capped at <see cref="MaxFrameSeconds"/> (positive infinity too); every value up to it, including zero,
    /// negative values and NaN, passes unchanged (vanilla's own handling).
    /// </summary>
    public static float Clamp(float dt) => dt > MaxFrameSeconds ? MaxFrameSeconds : dt;

    /// <summary>True when <see cref="Clamp"/> changes <paramref name="dt"/> (the frame was longer than <see cref="MaxFrameSeconds"/>).</summary>
    public static bool IsCapped(float dt) => dt > MaxFrameSeconds;
}
