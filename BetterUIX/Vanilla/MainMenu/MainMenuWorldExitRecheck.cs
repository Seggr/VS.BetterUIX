using System;
using System.Reflection;
using System.Threading;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Self-heal of the main menu welcome screen after a world (offender-agnostic; BetterUIX keeping its own patches intact, so no
/// <c>ModCompat</c> gate and no Error). The main menu patches live for the whole process and are only (re)applied by
/// <see cref="MainMenuHost.Activate"/> at startup and at world start, so a mod that removes every Harmony patch in the process while a
/// world closes (an <c>UnpatchAll</c> with a null id matches all owners) would leave the menu vanilla until the next world. Example
/// trigger: <c>overhaulliblegacycompat</c> 1.2.18 runs <c>new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)</c> in
/// <c>CombatOverhaulSystem.Dispose</c> on world exit. Nothing here names or detects a particular mod.
/// <para>
/// <see cref="Schedule"/> (BetterUIX's mod system <c>Dispose</c>) queues one check per world exit through the static
/// <c>ScreenManager.EnqueueMainThreadTask</c>, whose queue <c>ScreenManager.OnNewFrame</c> drains at the top of every frame, in the
/// main menu too (only the tasks queued before the drain started: a task queuing itself runs again on the NEXT frame). So it runs after
/// the whole <c>ModLoader.Dispose</c> loop, whatever the dispose order. Each frame <see cref="UixWorldExitRecheck.Decide"/> picks the
/// step: wait while the world is still being left (the singleplayer server shuts down on its own thread and its mods' <c>Dispose</c>
/// can remove patches again; bounded, one log line on giving up), stop when a new world started (its start re-activates the menu) or
/// the welcome screen is not active, else heal: <see cref="MainMenuHost.Activate"/> (re-applies the patches when they are missing,
/// re-reading <c>ReplaceMainMenu</c>; a no-op when they are in place), a full menu rebuild when the home screen was composed vanilla
/// meanwhile (the runtime then starts on the next menu frame: "Main menu UixRuntime started"), and the shared patches the menu needs
/// (<see cref="MainMenuHost.EnsureSharedPatches"/>).
/// </para>
/// </summary>
internal static class MainMenuWorldExitRecheck
{
    private const string Source = "world exit re-check";

    /// <summary>Bumped by every world session start (<see cref="SessionStarted"/>).</summary>
    private static int session;

    /// <summary>The session a queued check belongs to, or -1: one check per world exit, however often <c>Dispose</c> runs.</summary>
    private static int queuedFor = -1;

    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreenRef;
    private static bool refResolved;

    /// <summary>BetterUIX's <c>StartClientSide</c>: a world session starts (a check still queued for the previous one stops).</summary>
    public static void SessionStarted() => Interlocked.Increment(ref session);

    /// <summary>
    /// BetterUIX's mod system <c>Dispose</c> (world left): queues the check for the next frame. Only in a process with a game window
    /// (never on a dedicated server) and once per session. Never throws.
    /// </summary>
    public static void Schedule()
    {
        try
        {
            if (ScreenManager.Platform is null)
            {
                return;
            }
            int forSession = Volatile.Read(ref session);
            if (Interlocked.Exchange(ref queuedFor, forSession) == forSession)
            {
                return;
            }
            ScreenManager.EnqueueMainThreadTask(() => Run(forSession, 0));
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref queuedFor, -1);
            // Worst case: the menu stays vanilla until the next world if another mod removed its patches.
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: could not schedule the {0}: {1}", Source, ex.Message);
        }
    }

    /// <summary>One frame of the check, on the main thread. Never throws (<c>OnNewFrame</c> runs queued tasks unguarded).</summary>
    private static void Run(int forSession, int framesWaited)
    {
        bool requeued = false;
        try
        {
            bool restarted = Volatile.Read(ref session) != forSession;
            UixWorldExitRecheckStep step = UixWorldExitRecheck.Decide(MainMenuHost.IsActive, restarted, WorldActive(), framesWaited);
            switch (step)
            {
                case UixWorldExitRecheckStep.Wait:
                    ScreenManager.EnqueueMainThreadTask(() => Run(forSession, framesWaited + 1));
                    requeued = true;
                    break;
                case UixWorldExitRecheckStep.GiveUp:
                    MainMenuHost.Logger.Notification(
                        "[BetterUIX] Main menu {0}: the world still looks active after {1} frames; not checking the main menu patches now.",
                        Source, framesWaited);
                    break;
                case UixWorldExitRecheckStep.Heal:
                    Heal();
                    break;
            }
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu {0} failed: {1}", Source, ex);
        }
        finally
        {
            if (!requeued)
            {
                Interlocked.CompareExchange(ref queuedFor, -1, forSession);
            }
        }
    }

    private static void Heal()
    {
        ScreenManager? manager = ClientProgram.screenManager;
        // Missing before Activate re-applies them: a home screen composed meanwhile (StartMainMenu runs before this check) is vanilla.
        bool missing = MainMenuHost.PatchesMissing;
        bool homeShowing = missing && manager is not null && CurrentScreen(manager) is GuiScreenMainRight;
        MainMenuHost.Activate(Source, recompose: !homeShowing);
        if (homeShowing && MainMenuHost.IsActive)
        {
            // The whole menu again (sidebar, home screen, cached screens), like a way home that needs a rebuild.
            MainMenuHost.Logger.Notification("[BetterUIX] Main menu {0}: rebuilding the menu composed while the patches were missing.", Source);
            if (!MainMenuUi.RebuildMenu(manager))
            {
                MainMenuHost.Recompose();
            }
        }
        MainMenuHost.EnsureSharedPatches();
    }

    /// <summary>
    /// Whether a world is loaded, being loaded or being left, or the singleplayer server still runs. Null when it cannot be read (no
    /// platform yet), which is never taken for "no world".
    /// </summary>
    private static bool? WorldActive()
    {
        if (ScreenManager.Platform is not { } platform)
        {
            return null;
        }
        if (platform.IsServerRunning)
        {
            return true;
        }
        ScreenManager? manager = ClientProgram.screenManager;
        if (manager is null)
        {
            return null;
        }
        if (!ResolveRef())
        {
            // The screen cannot be read: the server state above is all there is.
            return false;
        }
        GuiScreen? screen = CurrentScreen(manager);
        for (int depth = 0; screen is not null && depth < 8; depth++, screen = screen.ParentScreen)
        {
            if (IsNamed(screen, "GuiScreenRunningGame") || IsNamed(screen, "GuiScreenConnectingToServer")
                || IsNamed(screen, "GuiScreenExitingServer"))
            {
                return true;
            }
        }
        return false;
    }

    private static GuiScreen? CurrentScreen(ScreenManager manager) => ResolveRef() ? currentScreenRef!(manager) : null;

    private static bool ResolveRef()
    {
        if (!refResolved)
        {
            refResolved = true;
            FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
            if (current?.FieldType == typeof(GuiScreen))
            {
                currentScreenRef = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
            }
            else
            {
                MainMenuHost.Logger.Warning("[BetterUIX] Main menu {0}: ScreenManager.CurrentScreen not found; only the server state is checked.", Source);
            }
        }
        return currentScreenRef is not null;
    }

    /// <summary>For the game's internal screen types, which cannot all be named in code.</summary>
    private static bool IsNamed(GuiScreen screen, string typeName)
    {
        for (Type? type = screen.GetType(); type is not null; type = type.BaseType)
        {
            if (type.Name == typeName)
            {
                return true;
            }
        }
        return false;
    }
}
