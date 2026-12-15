using System;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// <see cref="UixVanillaUiConfig.HideVanillaFocusOverlay"/> (wave 5 review of ST-02 / ST-04): a PREFIX on
/// <see cref="GuiElement.RenderFocusOverlay"/> (non-virtual; the composer calls it for its focused element after Tab and draws a
/// translucent white rectangle at z 800 over it) that skips vanilla's overlay for elements drawing their own BetterUIX focus ring
/// (<see cref="IUixFocusRingOwner"/> with <see cref="IUixFocusRingOwner.DrawsOwnFocusRing"/> true, and vanilla dropdowns / text fields while the
/// global restyle draws their ring, <see cref="LegacyFormRestyle.DrawsOwnFocusRing"/>). Every other element keeps vanilla's overlay.
/// <para>
/// Shared by both hosts (the in-game <see cref="VanillaUiHost"/> and the main-menu host), which use the same Harmony id
/// <see cref="VanillaUiHost.HarmonyId"/>: the prefix is therefore NOT in either host's recorded patches (each host's teardown removes
/// only the entries its own apply steps added, <see cref="VanillaUiPatching.Unpatch"/>). Each host <see cref="Acquire"/>s it while its config enables the key and
/// <see cref="Release"/>s it on teardown; the prefix is patched once per process on the first acquire (and re-applied if someone else
/// removed it; a holder re-checks with <see cref="EnsurePatched"/>) and removed on the last release by its own patch method only
/// (<c>Unpatch(original, prefix)</c>). The prefix acts only
/// while at least one holder is live (<see cref="Enabled"/>); it never throws.
/// </para>
/// </summary>
internal static class FocusOverlayPatch
{
    public const string Name = "vanilla focus overlay (hidden for BetterUIX focus rings)";

    private static readonly object Gate = new();
    private static readonly MethodInfo PrefixMethod = AccessTools.DeclaredMethod(typeof(FocusOverlayPatch), nameof(Prefix))!;
    private static MethodInfo? original;
    private static Harmony? harmony;
    private static int holders;
    private static volatile bool enabled;

    /// <summary>Whether the prefix hides the overlay (at least one host holds the patch).</summary>
    public static bool Enabled => enabled;

    /// <summary>
    /// Takes one hold on the patch (patching on the first hold, or re-patching if another owner of the id removed it). Returns false
    /// (logged) when the method is missing or patching failed; the caller then holds nothing and must not <see cref="Release"/>.
    /// </summary>
    public static bool Acquire(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        lock (Gate)
        {
            try
            {
                original ??= AccessTools.DeclaredMethod(typeof(GuiElement), nameof(GuiElement.RenderFocusOverlay), new[] { typeof(float) });
                if (original is null)
                {
                    logger.Warning("[BetterUIX] {0}: GuiElement.RenderFocusOverlay was not found; vanilla's focus overlay stays.", Name);
                    return false;
                }
                harmony ??= new Harmony(VanillaUiHost.HarmonyId);
                if (!IsPatched())
                {
                    harmony.Patch(original, prefix: new HarmonyMethod(PrefixMethod));
                }
                holders++;
                enabled = true;
                return true;
            }
            catch (Exception ex)
            {
                logger.Warning("[BetterUIX] {0} failed: {1}. Vanilla's focus overlay stays.", Name, ex.Message);
                return false;
            }
        }
    }

    /// <summary>
    /// For a holder: re-applies the prefix when another mod removed it (<c>UnpatchAll</c>) without taking another hold. False when
    /// nobody holds it (nothing done) or re-patching failed (logged).
    /// </summary>
    public static bool EnsurePatched(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        lock (Gate)
        {
            if (holders <= 0 || original is null)
            {
                return false;
            }
            try
            {
                harmony ??= new Harmony(VanillaUiHost.HarmonyId);
                if (!IsPatched())
                {
                    harmony.Patch(original, prefix: new HarmonyMethod(PrefixMethod));
                    logger.Notification("[BetterUIX] {0}: the patch was removed by someone else; applied again.", Name);
                }
                return true;
            }
            catch (Exception ex)
            {
                logger.Warning("[BetterUIX] {0}: re-applying failed: {1}. Vanilla's focus overlay shows.", Name, ex.Message);
                return false;
            }
        }
    }

    /// <summary>Drops one hold; the last one removes exactly this prefix (never the other patches of the shared id).</summary>
    public static void Release(ILogger logger)
    {
        lock (Gate)
        {
            if (holders <= 0)
            {
                return;
            }
            holders--;
            if (holders > 0)
            {
                return;
            }
            enabled = false;
            if (harmony is null || original is null)
            {
                return;
            }
            try
            {
                harmony.Unpatch(original, PrefixMethod);
            }
            catch (Exception ex)
            {
                logger?.Warning("[BetterUIX] Could not remove the patch {0}: {1}", Name, ex.Message);
            }
        }
    }

    private static bool IsPatched()
    {
        Patches? info = original is null ? null : Harmony.GetPatchInfo(original);
        return info is not null && info.Prefixes.Any(p => p.PatchMethod == PrefixMethod && p.owner == VanillaUiHost.HarmonyId);
    }

    /// <summary>False (skip vanilla's overlay) for an element that draws its own focus ring right now, while the patch is held.</summary>
    public static bool Prefix(GuiElement __instance)
    {
        try
        {
            return !enabled || (__instance is not IUixFocusRingOwner { DrawsOwnFocusRing: true } && !LegacyFormRestyle.DrawsOwnFocusRing(__instance));
        }
        catch (Exception)
        {
            return true;
        }
    }
}
