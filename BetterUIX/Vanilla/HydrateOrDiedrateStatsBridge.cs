using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using BetterUIX.Compat;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Compat bridge (not a workaround: HydrateOrDiedrate does nothing wrong) between BetterUIX's character stats drawer
/// (<see cref="CharacterStatsDrawerPatch"/>, <see cref="UixCompatFeatures.ReplaceCharacterStatsPanel"/>) and HydrateOrDiedrate
/// (<see cref="UixHydrateOrDiedrateStats"/>; checked against 2.5.11), config <see cref="UixVanillaUiConfig.BridgeHydrateOrDiedrateStats"/>.
/// <para>
/// HydrateOrDiedrate adds its thirst rows to vanilla's stats window with a transpiler on <c>CharacterExtraDialogs.ComposeStatsGui</c> that
/// calls its private static row builder (<see cref="UixHydrateOrDiedrateStats.RowBuilderName"/>) before the composer's <c>Compose</c>. The
/// drawer replaces that method, which used to make it yield to the transpiler. With the bridge the drawer calls the row builder itself
/// on its own <c>"playerstats"</c> composer (<see cref="Run"/>) and the transpiler is an honoured hook of the feature
/// (<see cref="VanillaCompat.AddHonouredSource"/>), so it is no yield reason; any other foreign patch on the target still is.
/// </para>
/// <para>
/// Gates (<see cref="Register"/>, at the drawer's apply): HydrateOrDiedrate loaded (<see cref="ModCompat.IsActive"/>; without it nothing
/// happens and nothing is logged), the config switch on, and the row builder found with the expected signature (static, void,
/// (<c>CharacterExtraDialogs</c>, <c>ICoreClientAPI</c>, <c>GuiDialog.DlgComposers</c>)), resolved once into a delegate. If one fails, one
/// Notification says why and the drawer yields to the transpiler as before. On every evaluation the transpiler must still be there,
/// declared by <see cref="UixHydrateOrDiedrateStats.PatchTypeName"/>, with no other transpiler of the same owner on the target
/// (<see cref="UixHydrateOrDiedrateStats.HonouredHooks"/>); its owner is read from <see cref="Harmony.GetPatchInfo"/> (VS's automatic
/// patching uses the mod id). HydrateOrDiedrate's static element cache is refreshed by every full run of the row builder, and the drawer
/// builds a fresh composer on every compose, so its <c>UpdateStats</c> postfix always finds the drawer's current elements.
/// </para>
/// </summary>
internal static class HydrateOrDiedrateStatsBridge
{
    public const string Name = "HydrateOrDiedrate stats bridge";

    // Threading: every caller runs on the client main thread (host start, dialog compose, the compat evaluation it triggers, the world-join
    // report, the .uixcompat command). The fields are still volatile and the log flags claimed with Interlocked, so a stray other-thread
    // read sees a whole value and never logs twice.
    private static volatile Action<CharacterExtraDialogs, ICoreClientAPI, GuiDialog.DlgComposers>? rowBuilder;
    private static volatile MethodBase? target;
    private static volatile string? version;
    private static int loggedActive;
    private static int loggedReadFailure;
    private static volatile bool failed;

    /// <summary>
    /// Sets the bridge up for the drawer's target (<c>ComposeStatsGui</c>; <paramref name="extraType"/> = <c>CharacterExtraDialogs</c>), see
    /// the class summary. Call from the drawer's apply, while the host is <see cref="VanillaUiHost.Current"/>. Never throws.
    /// </summary>
    public static void Register(MethodBase composeStatsGui, Type extraType)
    {
        Reset();
        if (VanillaUiHost.Current is not { } host || !ModCompat.IsActive(UixHydrateOrDiedrateStats.ModId))
        {
            return;
        }
        try
        {
            version = host.Api.ModLoader.GetMod(UixHydrateOrDiedrateStats.ModId)?.Info?.Version;
        }
        catch (Exception)
        {
            version = null;
        }
        string? reason = !host.Config.BridgeHydrateOrDiedrateStats
            ? $"switched off (\"{UixVanillaUiConfigJson.BridgeHydrateOrDiedrateStatsKey}\": false)"
            : Resolve(host.Api, extraType);
        if (reason is not null)
        {
            host.Logger.Notification("[BetterUIX] {0}: {1}: bridge inactive ({2}); in Auto mode {1} yields to {3} {4} as before.", Name,
                UixCompatFeatures.ReplaceCharacterStatsPanel, reason, UixHydrateOrDiedrateStats.ModId, version ?? "?");
            rowBuilder = null;
            return;
        }
        target = composeStatsGui;
        VanillaUiHost.AddCompatHonouredSource(UixCompatFeatures.ReplaceCharacterStatsPanel, HonouredHooks);
    }

    /// <summary>
    /// Whether the drawer should call the row builder now: the bridge is set up, has not failed this session and HydrateOrDiedrate's
    /// transpiler is still on the target (the hook it reproduces).
    /// </summary>
    public static bool Active => rowBuilder is not null && !failed && HonouredHooks().Count > 0;

    /// <summary>
    /// Calls HydrateOrDiedrate's row builder on the dialog's composers (the drawer's <c>"playerstats"</c> is installed). Exceptions are the
    /// caller's (it logs and falls back to vanilla, <see cref="Fail"/>).
    /// </summary>
    public static void Run(ModSystem extra, GuiDialog dialog, ICoreClientAPI capi)
    {
        if (rowBuilder is not { } build || extra is not CharacterExtraDialogs dialogs)
        {
            return;
        }
        build(dialogs, capi, dialog.Composers);
    }

    /// <summary>
    /// The bridge failed (the row builder threw, or its rows were not where the drawer expects them): no further calls this session, the
    /// transpiler is no longer honoured and the feature's cached compat decision is dropped, so the report and the next ask re-evaluate it
    /// (yielded to HydrateOrDiedrate). The drawer falls back to vanilla, which runs HydrateOrDiedrate's own path.
    /// </summary>
    public static void Fail()
    {
        failed = true;
        VanillaUiHost.InvalidateCompat(UixCompatFeatures.ReplaceCharacterStatsPanel);
    }

    /// <summary>HydrateOrDiedrate's version as loaded (for logs), or "?".</summary>
    public static string Version => version ?? "?";

    /// <summary>Forgets the session state (host disposal, or a new <see cref="Register"/>).</summary>
    public static void Reset()
    {
        rowBuilder = null;
        target = null;
        version = null;
        loggedActive = 0;
        loggedReadFailure = 0;
        failed = false;
    }

    /// <summary>
    /// The honoured hooks now (none while the bridge is off or failed, or the transpiler is missing or joined by an unknown one of the same
    /// owner); logs one Notification the first time the bridge is active. Never throws.
    /// </summary>
    private static IReadOnlyList<UixHonouredHook> HonouredHooks()
    {
        if (rowBuilder is null || failed || target is not { } method)
        {
            return Array.Empty<UixHonouredHook>();
        }
        try
        {
            Patches? info = Harmony.GetPatchInfo(method);
            if (info is null)
            {
                return Array.Empty<UixHonouredHook>();
            }
            var transpilers = new List<(string Owner, string? PatchType)>();
            foreach (Patch patch in info.Transpilers ?? (IEnumerable<Patch>)Array.Empty<Patch>())
            {
                transpilers.Add((patch.owner, patch.PatchMethod?.DeclaringType?.FullName));
            }
            // Inner prefixes / postfixes rewrite the body too and VanillaCompat reports them with the Transpiler kind, so an honoured
            // (owner, Transpiler, target) hook would cover them as well. They are never reproduced: listed under a type name that never
            // matches, any inner patch of an owner (HydrateOrDiedrate's own included) keeps that owner unhonoured, i.e. a yield reason.
            foreach (IEnumerable<Patch>? inner in new[] { info.InnerPrefixes, info.InnerPostfixes })
            {
                foreach (Patch patch in inner ?? (IEnumerable<Patch>)Array.Empty<Patch>())
                {
                    transpilers.Add((patch.owner, "inner:" + patch.PatchMethod?.DeclaringType?.FullName));
                }
            }
            IReadOnlyList<UixHonouredHook> hooks = UixHydrateOrDiedrateStats.HonouredHooks(transpilers);
            if (hooks.Count > 0 && Interlocked.Exchange(ref loggedActive, 1) == 0)
            {
                VanillaUiHost.Current?.Logger.Notification("[BetterUIX] {0}: bridging {1} {2} thirst rows (its transpiler on {3}, owner {4}).",
                    UixCompatFeatures.ReplaceCharacterStatsPanel, UixHydrateOrDiedrateStats.ModId, Version, UixHydrateOrDiedrateStats.Target,
                    hooks[0].Owner);
            }
            return hooks;
        }
        catch (Exception ex)
        {
            // An unreadable patch table: no bridge (the feature yields to the transpiler as before). One Warning per session.
            if (Interlocked.Exchange(ref loggedReadFailure, 1) == 0)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: reading the patches on {1} failed; the bridge is inactive and {2} "
                    + "yields to {3} as before: {4}", Name, UixHydrateOrDiedrateStats.Target, UixCompatFeatures.ReplaceCharacterStatsPanel,
                    UixHydrateOrDiedrateStats.ModId, ex.Message);
            }
            return Array.Empty<UixHonouredHook>();
        }
    }

    /// <summary>Resolves the row builder into <see cref="rowBuilder"/>; returns why it failed, or null.</summary>
    private static string? Resolve(ICoreClientAPI api, Type extraType)
    {
        if (extraType != typeof(CharacterExtraDialogs))
        {
            return $"{CharacterStatsDrawerPatch.TypeName} is not the type BetterUIX was built against";
        }
        try
        {
            Type? patchType = FindPatchType(api);
            if (patchType is null)
            {
                return $"{UixHydrateOrDiedrateStats.PatchTypeName} was not found";
            }
            Type[] parameters = { typeof(CharacterExtraDialogs), typeof(ICoreClientAPI), typeof(GuiDialog.DlgComposers) };
            MethodInfo? method = AccessTools.DeclaredMethod(patchType, UixHydrateOrDiedrateStats.RowBuilderName, parameters);
            if (method is null || !method.IsStatic || method.ReturnType != typeof(void) || method.IsGenericMethodDefinition)
            {
                return $"{UixHydrateOrDiedrateStats.PatchTypeName}.{UixHydrateOrDiedrateStats.RowBuilderName}(CharacterExtraDialogs, "
                    + "ICoreClientAPI, GuiDialog.DlgComposers) was not found as a static void method";
            }
            rowBuilder = (Action<CharacterExtraDialogs, ICoreClientAPI, GuiDialog.DlgComposers>)Delegate.CreateDelegate(
                typeof(Action<CharacterExtraDialogs, ICoreClientAPI, GuiDialog.DlgComposers>), method);
            return null;
        }
        catch (Exception ex)
        {
            return $"resolving {UixHydrateOrDiedrateStats.PatchTypeName}.{UixHydrateOrDiedrateStats.RowBuilderName} failed: {ex.Message}";
        }
    }

    /// <summary>HydrateOrDiedrate's patch class from its own assembly (else by name).</summary>
    private static Type? FindPatchType(ICoreClientAPI api)
    {
        try
        {
            if (api.ModLoader.GetMod(UixHydrateOrDiedrateStats.ModId) is { } mod)
            {
                foreach (ModSystem system in mod.Systems)
                {
                    if (system.GetType().Assembly.GetType(UixHydrateOrDiedrateStats.PatchTypeName, throwOnError: false) is { } type)
                    {
                        return type;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Fall through to the name lookup.
        }
        return AccessTools.TypeByName(UixHydrateOrDiedrateStats.PatchTypeName);
    }
}
