using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// TODO-0348: after a world, puts vanilla back into every GuiStyle field that still holds a value BetterUIX wrote
/// (<see cref="UixGuiStyleWriter.RestoreOursToVanilla"/>), so the vanilla main-menu screens never compose with our theme.
/// <para>
/// Why: BetterUIX disposes early (ExecuteOrder 0.01) and its <see cref="ThemeHost"/> restores vanilla then; a mod disposed later that
/// snapshotted GuiStyle after our write and restores that snapshot on dispose (ConfiGUI, <c>esconfiggui</c>) puts our theme values back.
/// Hook: a POSTFIX on <c>ClientMain.Dispose</c>, which every way out of a world runs (<c>DestroyGameSession</c> on leave / disconnect,
/// the connecting screen's failure paths) after every mod system's <c>Dispose</c> (the mod loader is one of its client systems) and
/// before any menu screen composes (<c>StartMainMenu</c>, the disconnected / exiting-server screens). A main-thread task or the
/// first menu frame would run after <c>StartMainMenu</c> composed the menu with the themed values.
/// </para>
/// <para>
/// Process-lifetime (the menu shows after the session that installed it): patched once on the first <see cref="Install"/> under
/// <see cref="VanillaUiHost.HarmonyId"/>, re-applied when someone else removed it, never recorded in a host's owned patches and never
/// removed. Only values BetterUIX itself wrote are ever reset, whatever the session's <c>GuiStyleBridge</c> compat mode (Auto, Force
/// and Off alike: a field another mod set stays that mod's; with Off and nothing written in this process nothing is reset). Skipped
/// while a GuiStyle-writing <see cref="ThemeHost"/> is still current. Logs one line per session end; never throws.
/// </para>
/// </summary>
internal static class GuiStyleSessionEndReset
{
    public const string Name = "GuiStyle reset after a world (values BetterUIX wrote, left behind by other mods)";

    private static readonly object Gate = new();
    private static readonly MethodInfo PostfixMethod = AccessTools.DeclaredMethod(typeof(GuiStyleSessionEndReset), nameof(Postfix))!;
    private static Harmony? harmony;
    private static ILogger? fallbackLogger;
    private static UixCompatMode mode = UixCompatMode.Auto;

    /// <summary>
    /// Patches <c>ClientMain.Dispose</c> unless the postfix is already on it (BetterUIX's <c>StartClientSide</c>, every session) and
    /// remembers the session's <c>GuiStyleBridge</c> mode for the log line. Never throws (a failure is logged; the reset is then skipped).
    /// </summary>
    public static void Install(ILogger logger, UixCompatMode sessionMode)
    {
        ArgumentNullException.ThrowIfNull(logger);
        lock (Gate)
        {
            fallbackLogger = logger;
            mode = sessionMode;
            harmony ??= new Harmony(VanillaUiHost.HarmonyId);
            if (IsPatched())
            {
                return;
            }
            VanillaUiPatching.TryPatch(harmony, logger, Name, Apply);
        }
    }

    private static IReadOnlyList<MethodBase>? Apply(Harmony h, ILogger logger)
    {
        MethodInfo? original = Original();
        if (original is null)
        {
            logger.Warning("[BetterUIX] {0}: ClientMain.Dispose was not found; GuiStyle values other mods restore after a world stay.", Name);
            return null;
        }
        h.Patch(original, postfix: new HarmonyMethod(PostfixMethod));
        return new MethodBase[] { original };
    }

    private static MethodInfo? Original() => AccessTools.DeclaredMethod(typeof(ClientMain), nameof(ClientMain.Dispose), Type.EmptyTypes);

    private static bool IsPatched()
    {
        MethodInfo? original = Original();
        if (original is null)
        {
            return false;
        }
        Patches? info = Harmony.GetPatchInfo(original);
        return info is not null && info.Postfixes.Any(p => p.owner == VanillaUiHost.HarmonyId && p.PatchMethod == PostfixMethod);
    }

    private static void Postfix()
    {
        ILogger? logger = null;
        try
        {
            logger = ScreenManager.Platform?.Logger ?? fallbackLogger;
            if (ThemeHost.Current is { WritesGuiStyle: true })
            {
                // A session's theme host still owns GuiStyle (its Dispose did not run): leave its values alone.
                return;
            }
            IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();
            logger?.Notification("[BetterUIX] {0} ({1}): {2} GuiStyle field(s) still held BetterUIX values after the world and were reset to vanilla{3}",
                UixCompatFeatures.GuiStyleBridge, mode, reset.Count, reset.Count == 0 ? "." : ": " + string.Join(", ", reset) + ".");
        }
        catch (Exception ex)
        {
            logger?.Warning("[BetterUIX] {0} failed: {1}", Name, ex);
        }
    }
}
