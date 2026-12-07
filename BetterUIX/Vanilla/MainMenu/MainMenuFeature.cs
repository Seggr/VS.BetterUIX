using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// One main-menu round-2 feature as registered in <see cref="MainMenuHost"/>'s feature table. Applied only through the main-menu gate
/// (BetterMods present, <see cref="UixVanillaUiConfig.ReplaceMainMenu"/> on) and only when <paramref name="IsEnabled"/> is true for the
/// loaded config; <paramref name="Apply"/> runs inside <see cref="VanillaUiPatching.TryPatch"/> (an exception is logged and the feature
/// stays vanilla) and returns the methods it patched (Harmony id <see cref="VanillaUiHost.HarmonyId"/>; MainMenuHost unpatches exactly
/// those), or null / empty when it decided not to patch (log why). <paramref name="Reset"/> runs whenever the main-menu patches are
/// removed (BetterMods' earlyUnload, BetterMods switched off, re-apply after another mod's UnpatchAll) and must drop every cached
/// state, composer and texture the feature holds. Neither may throw into the host (both are guarded anyway).
/// </summary>
/// <param name="Name">Log / <see cref="MainMenuHost.IsApplied"/> name, e.g. "main menu worlds window".</param>
/// <param name="ConfigKey">The feature's <see cref="UixVanillaUiConfigJson"/> key (for the "is off" log line).</param>
/// <param name="IsEnabled">Reads the feature's switch from the config.</param>
/// <param name="Apply">Patches and returns the patched originals (or null / empty).</param>
/// <param name="Reset">Drops the feature's state after its patches were removed.</param>
internal sealed record MainMenuFeature(
    string Name,
    string ConfigKey,
    System.Func<UixVanillaUiConfig, bool> IsEnabled,
    System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> Apply,
    Action Reset);
