using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// The log-and-fall-back step shared by every vanilla UI patch, usable without a game API: the in-game <see cref="VanillaUiHost"/>
/// and the process-lifetime main menu host (<see cref="MainMenu.MainMenuHost"/>, which runs before any world, without
/// <c>ICoreAPI</c>) both apply their patches through <see cref="TryPatch"/>. Deliberately references no VSSurvivalMod /
/// VSEssentials type, so the main menu's early-load path does not make the JIT load those dlls.
/// </summary>
internal static class VanillaUiPatching
{
    /// <summary>
    /// Runs <paramref name="apply"/>, which patches and returns the patched methods (it must undo its own partial patches before
    /// throwing), or null / empty when it decided not to patch (it logs why). Logs the outcome; any exception is logged as a
    /// warning and that piece of UI stays vanilla. Returns the patched methods, or null.
    /// </summary>
    public static IReadOnlyList<MethodBase>? TryPatch(Harmony harmony, ILogger logger, string name,
        System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> apply)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(apply);
        try
        {
            IReadOnlyList<MethodBase>? originals = apply(harmony, logger);
            if (originals is null || originals.Count == 0)
            {
                return null;
            }
            logger.Notification("[BetterUIX] Vanilla UI patch '{0}' applied ({1}).", name,
                string.Join(", ", originals.Select(m => m.DeclaringType?.Name + "." + m.Name)));
            return originals;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Vanilla UI patch '{0}' failed; keeping the vanilla UI: {1}", name, ex);
            return null;
        }
    }
}
