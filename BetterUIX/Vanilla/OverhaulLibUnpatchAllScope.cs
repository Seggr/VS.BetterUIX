using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Compat;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// Workaround for ANOTHER mod's bug (<see cref="ModCompat"/> rules; config <see cref="UixVanillaUiConfig.FixOverhaulLibUnpatchAll"/>;
/// decision and descriptor: <see cref="UixUnpatchAllScope"/>). Found in Overhaul lib legacy compat (<c>overhaulliblegacycompat</c>)
/// 1.2.18: <c>CombatOverhaulSystem.Dispose</c> -> <c>HarmonyPatchesManager.UnpatchUniversalSide</c> runs
/// <c>new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)</c> when a world closes (on the singleplayer server's thread), and the null
/// id removes every mod's Harmony patches in the process: BetterUIX's process-lifetime main menu patches go with it, so the world exit
/// screen and the first main menu composed vanilla until <see cref="MainMenu.MainMenuWorldExitRecheck"/> re-applied them.
/// <para>
/// Hook: a PREFIX on HarmonyLib's own <c>Harmony.UnpatchAll(string harmonyID)</c> (0Harmony 2.4.2 in VS 1.22.7: an instance method of
/// 381 IL bytes, never inlined; its body copies <c>harmonyID</c> into the id-check closure at its first instruction, after the prefix ran,
/// so a changed argument is what the check sees). With the gate on, a null id on an instance whose own id is <c>OverhaulLib:Transpilers</c>
/// becomes that id: the mod removes its own transpilers exactly as intended and every other owner's patches stay. Every other call runs
/// unchanged. The guarded call cannot remove this prefix: the prefix runs first and scopes it.
/// </para>
/// <para>
/// Process-lifetime like <see cref="GuiStyleSessionEndReset"/>: patched under <see cref="VanillaUiHost.HarmonyId"/> on the first
/// <see cref="Install"/> of a session in which the gate is on (BetterUIX's <c>StartClientSide</c>, before any world can close), re-applied
/// when someone else removed it, never recorded in a host's owned patches and never removed (with the gate off it does nothing). The gate
/// is decided on the main thread at <see cref="Install"/> (switch + <see cref="ModCompat.IsActive"/>, which also caches the mod's version
/// for the log) and kept in a volatile field, because the call arrives on the server thread. Never throws.
/// </para>
/// </summary>
internal static class OverhaulLibUnpatchAllScope
{
    public const string Name = "Overhaul lib UnpatchAll(null) scope (other mods' Harmony patches kept)";

    private static readonly object Gate = new();
    private static readonly MethodInfo PrefixMethod = AccessTools.DeclaredMethod(typeof(OverhaulLibUnpatchAllScope), nameof(Prefix))!;
    private static Harmony? harmony;
    private static ILogger? fallbackLogger;
    private static volatile bool gateOn;

    /// <summary>
    /// Decides the session's gate and, when it is on, patches <c>Harmony.UnpatchAll</c> unless the prefix is already on it (idempotent;
    /// Harmony does not de-duplicate). BetterUIX's <c>StartClientSide</c>, every session, after <see cref="ModCompat.Init"/>. Never throws
    /// (a failure is logged; the mod's call then runs as written).
    /// </summary>
    public static void Install(ILogger logger, UixVanillaUiConfig config)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(config);
        try
        {
            lock (Gate)
            {
                fallbackLogger = logger;
                bool loaded = ModCompat.IsActive(UixUnpatchAllScope.ModId);
                bool on = UixUnpatchAllScope.IsOn(config.FixOverhaulLibUnpatchAll, loaded);
                gateOn = on;
                if (!on)
                {
                    if (loaded)
                    {
                        logger.Notification("[BetterUIX] {0}: off ({1} is false); {2}'s UnpatchAll(null) runs as written.", Name,
                            UixVanillaUiConfigJson.FixOverhaulLibUnpatchAllKey, UixUnpatchAllScope.ModId);
                    }
                    return;
                }
                harmony ??= new Harmony(VanillaUiHost.HarmonyId);
                if (!IsPatched())
                {
                    VanillaUiPatching.TryPatch(harmony, logger, Name, Apply);
                }
                logger.Notification("[BetterUIX] {0}: on for {1} {2}{3}.", Name, UixUnpatchAllScope.ModId,
                    ModCompat.VersionOf(UixUnpatchAllScope.ModId) ?? UixWorkaround.UnknownVersion,
                    IsPatched() ? "" : " (the prefix is not in place: other mods' patches are removed when that mod disposes)");
            }
        }
        catch (Exception ex)
        {
            gateOn = false;
            logger.Warning("[BetterUIX] {0} failed to install: {1}", Name, ex);
        }
    }

    private static IReadOnlyList<MethodBase>? Apply(Harmony h, ILogger logger)
    {
        MethodInfo? original = Original();
        if (original is null)
        {
            logger.Warning("[BetterUIX] {0}: Harmony.UnpatchAll(string) was not found; {1}'s UnpatchAll(null) runs as written.", Name,
                UixUnpatchAllScope.ModId);
            return null;
        }
        h.Patch(original, prefix: new HarmonyMethod(PrefixMethod));
        return new MethodBase[] { original };
    }

    private static MethodInfo? Original()
    {
        MethodInfo? method = AccessTools.DeclaredMethod(typeof(Harmony), nameof(Harmony.UnpatchAll), new[] { typeof(string) });
        // The prefix takes the argument by name and by ref: refuse a shape it was not written for.
        return method is { IsStatic: false } && method.GetParameters() is [{ Name: "harmonyID" }] ? method : null;
    }

    private static bool IsPatched()
    {
        MethodInfo? original = Original();
        if (original is null)
        {
            return false;
        }
        Patches? info = Harmony.GetPatchInfo(original);
        return info is not null && info.Prefixes.Any(p => p.owner == VanillaUiHost.HarmonyId && p.PatchMethod == PrefixMethod);
    }

    /// <summary>
    /// Runs on whichever thread calls <c>UnpatchAll</c> (the singleplayer server's for the offending call). Reads only the volatile gate
    /// and the instance id; <see cref="ModCompat.Used"/> is thread-safe and answers the version from the cache <see cref="Install"/> filled.
    /// </summary>
    private static void Prefix(Harmony __instance, ref string? harmonyID)
    {
        try
        {
            if (!gateOn)
            {
                return;
            }
            string? scoped = UixUnpatchAllScope.Decide(harmonyID, __instance?.Id, gateOn: true);
            if (scoped is null)
            {
                return;
            }
            // Overhaul lib legacy compat 1.2.18: only their own patches, never every owner's.
            harmonyID = scoped;
            ModCompat.Used(UixUnpatchAllScope.Workaround, ScreenManager.Platform?.Logger ?? fallbackLogger);
        }
        catch (Exception)
        {
            // Never break the caller's UnpatchAll; worst case it runs as written (the main menu re-check heals our patches).
        }
    }
}
