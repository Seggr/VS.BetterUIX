using System;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The decision behind the Overhaul lib <c>UnpatchAll(null)</c> workaround (mod side: <c>BetterUIX.Vanilla.OverhaulLibUnpatchAllScope</c>,
/// a prefix on HarmonyLib's <c>Harmony.UnpatchAll(string harmonyID)</c>; config <see cref="UixVanillaUiConfig.FixOverhaulLibUnpatchAll"/>).
/// Found in Overhaul lib legacy compat (<see cref="ModId"/>) 1.2.18: <c>HarmonyPatchesManager.UnpatchUniversalSide</c>, run from
/// <c>CombatOverhaulSystem.Dispose</c> when a world closes, calls <c>new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)</c>. Harmony
/// reads a null id as "every owner", so that call removes every mod's patches in the process (BetterUIX's process-lifetime main menu and
/// loading screen patches included), not only the mod's own transpilers. While the mod is loaded and the switch is on, exactly that call
/// (null id on a Harmony instance whose own id is <see cref="TheirHarmonyId"/>) is scoped to the instance's own id; every other
/// <c>UnpatchAll</c> runs unchanged. Pure.
/// </summary>
public static class UixUnpatchAllScope
{
    /// <summary>Overhaul lib legacy compat's modinfo id.</summary>
    public const string ModId = "overhaulliblegacycompat";

    /// <summary>The Harmony id of the instance whose <c>UnpatchAll(null)</c> is scoped (the mod's transpiler patches).</summary>
    public const string TheirHarmonyId = "OverhaulLib:Transpilers";

    /// <summary>The workaround descriptor (<c>ModCompat</c> rules). Found in Overhaul lib legacy compat 1.2.18.</summary>
    public static UixWorkaround Workaround { get; } = new(
        Id: "olc-unpatchall-null",
        OffendingModId: ModId,
        FoundInVersion: "1.2.18",
        TheirMistake: "CombatOverhaulSystem.Dispose calls new Harmony(\"OverhaulLib:Transpilers\").UnpatchAll(null), which removes every "
            + "mod's Harmony patches in the process, not only their own",
        OurWorkaround: "Scope that UnpatchAll call to their own Harmony id OverhaulLib:Transpilers so other mods' patches stay applied");

    /// <summary>
    /// Whether the workaround is on for a session: the switch (<see cref="UixVanillaUiConfig.FixOverhaulLibUnpatchAll"/>) is on AND the
    /// offending mod is loaded. Without the mod every <c>UnpatchAll</c> runs as vanilla Harmony does.
    /// </summary>
    public static bool IsOn(bool switchOn, bool modLoaded) => switchOn && modLoaded;

    /// <summary>
    /// The Harmony id one <c>UnpatchAll(harmonyID)</c> call must use instead, or null to leave the call unchanged. Only the offending call
    /// is changed: <paramref name="gateOn"/> (<see cref="IsOn"/>), a null <paramref name="harmonyId"/> (every owner) and an instance
    /// whose own id is exactly <see cref="TheirHarmonyId"/> (ordinal) -> that instance id. Any explicit id (also an empty one, which
    /// matches no owner) and any other instance -> null.
    /// </summary>
    /// <param name="harmonyId">The id argument the caller passed (null: every owner).</param>
    /// <param name="instanceId">The calling Harmony instance's own id (<c>Harmony.Id</c>).</param>
    /// <param name="gateOn">The session's workaround gate (<see cref="IsOn"/>).</param>
    public static string? Decide(string? harmonyId, string? instanceId, bool gateOn)
        => gateOn && harmonyId is null && string.Equals(instanceId, TheirHarmonyId, StringComparison.Ordinal) ? TheirHarmonyId : null;
}
