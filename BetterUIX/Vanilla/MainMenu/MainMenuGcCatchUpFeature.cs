using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Vanilla fix, main menu (<see cref="UixVanillaUiConfig.CapMainMenuGcCatchUp"/>, applied by <see cref="MainMenuHost"/>'s feature table,
/// so it needs the main-menu gate): vanilla 1.22.7 <c>GuiScreenMainRight.Render(float, long, bool)</c> first calls
/// <c>ensureLOHCompacted(dt)</c>, which adds the uncapped frame time to an accumulator and forces a full compacting GC each time it
/// passes 1 s (heap over 300 MB, RAM optimisation on, at most 7 times). After leaving a world the first menu frame carries the whole
/// exit freeze, so it collects at once and every collection's long frame triggers the next: seconds of stutter.
/// <para>
/// A TRANSPILER on <c>Render</c> passes the <c>dt</c> argument of that one call through <see cref="ClampFrame"/>
/// (<see cref="UixMainMenuGcCatchUp.Clamp"/>, at most <see cref="UixMainMenuGcCatchUp.MaxFrameSeconds"/> per frame). Nothing else
/// changes: the screen still renders with the real <c>dt</c>, and vanilla's memory threshold, attempt limit and 1 s period stay. Not a
/// replacing patch (no vanilla callee is skipped). Patched on <c>Render</c> rather than on <c>ensureLOHCompacted</c> itself: that small
/// private method may sit inlined in a <c>Render</c> body compiled before this patch (the home screen renders before the menu
/// patches apply), where a patch on the callee would never run; <c>Render</c> is too large to inline and is recompiled by the
/// transpiler. When the call is not found exactly once (another mod rewrote <c>Render</c>) the feature logs and stays vanilla.
/// </para>
/// </summary>
internal static class MainMenuGcCatchUpFeature
{
    public const string Name = "main menu GC catch-up cap";

    private static readonly MethodInfo? ClampMethod = AccessTools.DeclaredMethod(typeof(MainMenuGcCatchUpFeature), nameof(ClampFrame));

    private static MethodInfo? compactMethod;
    private static bool transpiled;
    private static bool loggedCap;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type home = typeof(GuiScreenMainRight);
        MethodInfo? render = AccessTools.DeclaredMethod(home, "Render", new[] { typeof(float), typeof(long), typeof(bool) });
        compactMethod = AccessTools.DeclaredMethod(home, "ensureLOHCompacted", new[] { typeof(float) });
        if (render is null || compactMethod is null || ClampMethod is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiScreenMainRight.Render(float, long, bool) / ensureLOHCompacted(float) was not found; "
                + "keeping vanilla's GC timing on the main menu.", Name);
            return null;
        }
        int sites = CountSites(new List<CodeInstruction>(PatchProcessor.GetOriginalInstructions(render)));
        if (sites != 1)
        {
            logger.Warning("[BetterUIX] {0}: expected one ensureLOHCompacted call in GuiScreenMainRight.Render, found {1}; "
                + "keeping vanilla's GC timing on the main menu.", Name, sites);
            return null;
        }
        transpiled = false;
        HarmonyMethod transpiler = new(typeof(MainMenuGcCatchUpFeature), nameof(Transpiler));
        harmony.Patch(render, transpiler: transpiler);
        if (!transpiled)
        {
            // The IL Harmony handed over (after other mods' transpilers) no longer holds the call: take ours off again.
            harmony.Unpatch(render, transpiler.method);
            logger.Warning("[BetterUIX] {0}: the ensureLOHCompacted call in GuiScreenMainRight.Render was rewritten by another patch; "
                + "keeping vanilla's GC timing on the main menu.", Name);
            return null;
        }
        return new MethodBase[] { render };
    }

    /// <summary>Patches removed: the once-per-activation log flag cleared.</summary>
    public static void Reset()
    {
        transpiled = false;
        loggedCap = false;
    }

    /// <summary>
    /// Before the one <c>call ensureLOHCompacted(float)</c>, inserts <c>call ClampFrame</c> (stack <c>this, dt</c> becomes
    /// <c>this, ClampFrame(dt)</c>). Returns the IL unchanged when that call is not found exactly once.
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = new List<CodeInstruction>(instructions);
        int at = -1;
        for (int i = 0; i < code.Count; i++)
        {
            if (IsSite(code[i]))
            {
                if (at >= 0)
                {
                    return code;
                }
                at = i;
            }
        }
        if (at < 0)
        {
            return code;
        }
        // Inserted before the call: labels and exception blocks on the call stay on it, and the inserted call has none (nothing
        // branches between the dt load and the call).
        code.Insert(at, new CodeInstruction(OpCodes.Call, ClampMethod));
        transpiled = true;
        return code;
    }

    private static int CountSites(List<CodeInstruction> code)
    {
        int count = 0;
        foreach (CodeInstruction instruction in code)
        {
            if (IsSite(instruction))
            {
                count++;
            }
        }
        return count;
    }

    private static bool IsSite(CodeInstruction instruction) => compactMethod is not null && instruction.Calls(compactMethod);

    /// <summary>
    /// Called by the patched <c>GuiScreenMainRight.Render</c> with the frame's <c>dt</c> right before vanilla's
    /// <c>ensureLOHCompacted(dt)</c>: returns it capped (<see cref="UixMainMenuGcCatchUp.Clamp"/>). The first capped frame of an activation
    /// logs one Notification. Never throws.
    /// </summary>
    public static float ClampFrame(float dt)
    {
        if (UixMainMenuGcCatchUp.IsCapped(dt) && !loggedCap)
        {
            loggedCap = true;
            try
            {
                MainMenuHost.Logger.Notification("[BetterUIX] {0}: a {1:0.00} s main menu frame counts as {2:0.00} s toward vanilla's "
                    + "forced GC timer (key {3}); logged once.", Name, dt, UixMainMenuGcCatchUp.MaxFrameSeconds,
                    UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey);
            }
            catch (Exception)
            {
                // Logging is best effort on the render path.
            }
        }
        return UixMainMenuGcCatchUp.Clamp(dt);
    }
}
