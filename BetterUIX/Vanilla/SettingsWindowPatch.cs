using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the in-game settings window (vanilla <see cref="GuiCompositeSettings"/> hosted by the internal
/// <c>GuiDialogEscapeMenu</c>, gated by <see cref="UixVanillaUiConfig.ReplaceSettingsWindow"/>) with <see cref="UixSettingsWindow"/>.
/// <list type="bullet">
/// <item>REPLACING prefix on <c>GuiCompositeSettings.OpenSettingsMenu</c> (the escape menu's Settings button): when the
/// composite's private <c>handler</c> is exactly the escape menu, the BetterUIX window is loaded into it and vanilla's page
/// builder is skipped. The main-menu host (<c>GuiScreenSettings</c>) and any other handler stay vanilla.</item>
/// <item>Prefix on <c>GuiDialogEscapeMenu.OnEscapePressed</c>: returns false while a <see cref="UixHotkeyInput"/> captures (vanilla
/// blocks Escape the same way through its own <c>hotkeyCapturer</c>, which the BetterUIX window does not use).</item>
/// </list>
/// The escape menu's home screen (<c>EscapeMenuHome</c>, where other mods add buttons) is not touched. Any exception while
/// opening or rebuilding is logged once; the settings window then stays vanilla for the rest of the session.
/// </summary>
internal static class SettingsWindowPatch
{
    public const string Name = "settings window";

    private const string EscapeMenuTypeName = "Vintagestory.Client.NoObf.GuiDialogEscapeMenu";

    /// <summary>
    /// The vanilla tab builders <c>OpenSettingsMenu</c> (via <c>OnGraphicsOptions(true)</c>) and the vanilla tab buttons would call;
    /// the BetterUIX window calls none of them, so other mods' patches on them never run (logged, <see cref="ReportBypassedHooks"/>).
    /// </summary>
    private static readonly string[] SkippedTabMethods =
    {
        "OnGraphicsOptions", "OnMouseOptions", "OnAccessibilityOptions", "OnSoundOptions", "OnInterfaceOptions", "OnDeveloperOptions",
    };

    private static readonly UixBypassedHookLog BypassLog = new();

    private static ConditionalWeakTable<GuiCompositeSettings, UixSettingsWindow> windows = new();
    private static Type? escapeMenuType;
    private static AccessTools.FieldRef<GuiCompositeSettings, IGameSettingsHandler>? handlerField;
    private static AccessTools.FieldRef<GuiCompositeSettings, string>? startupLanguageField;
    private static MethodBase[] skippedTabs = Array.Empty<MethodBase>();
    private static bool bypassCheckFailed;
    private static bool failed;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type menu = AccessTools.TypeByName(EscapeMenuTypeName) ?? throw new MissingMemberException(EscapeMenuTypeName);
        MethodInfo open = AccessTools.Method(typeof(GuiCompositeSettings), "OpenSettingsMenu")
            ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "OpenSettingsMenu");
        MethodInfo escape = AccessTools.Method(menu, "OnEscapePressed") ?? throw new MissingMethodException(menu.Name, "OnEscapePressed");
        // Vanilla's internal static window mode helpers (used through UixSettingsWindowMode): missing -> not applied.
        _ = UixSettingsWindowMode.Set ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "SetWindowMode");
        _ = UixSettingsWindowMode.GetIndex ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "GetWindowModeIndex");
        handlerField = AccessTools.FieldRefAccess<GuiCompositeSettings, IGameSettingsHandler>("handler");
        startupLanguageField = AccessTools.FieldRefAccess<GuiCompositeSettings, string>("startupLanguage");
        escapeMenuType = menu;
        var tabs = new List<MethodBase>();
        foreach (string tab in SkippedTabMethods)
        {
            // Missing on this game version: nothing of it to report (the replacement itself does not depend on these).
            if (AccessTools.Method(typeof(GuiCompositeSettings), tab, new[] { typeof(bool) }) is { } method)
            {
                tabs.Add(method);
            }
        }
        skippedTabs = tabs.ToArray();

        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceSettingsWindow, UixTargetRole.Compose, open);
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceSettingsWindow, UixTargetRole.Other, escape);
        harmony.Patch(open, prefix: VanillaCompat.LastPrefix(typeof(SettingsWindowPatch), nameof(OpenPrefix)));
        try
        {
            harmony.Patch(escape, prefix: VanillaCompat.LastPrefix(typeof(SettingsWindowPatch), nameof(EscapePrefix)));
        }
        catch
        {
            // Only this class's own prefix: never every prefix of the shared id (TODO-0295).
            VanillaUiPatching.RollBack(harmony, new MethodBase[] { open, escape }, typeof(SettingsWindowPatch));
            throw;
        }
        return new MethodBase[] { open, escape };
    }

    /// <summary>Whether the BetterUIX window may be used right now (runtime present, switch on, no earlier failure).</summary>
    internal static bool Active => !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.ReplaceSettingsWindow: true };

    /// <summary>Runs last among the prefixes; yield mode is re-evaluated per open (another mod patching the settings menu wins).</summary>
    [HarmonyPriority(Priority.Last)]
    private static bool OpenPrefix(GuiCompositeSettings __instance, ref bool __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Active || handlerField is null || VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceSettingsWindow))
        {
            return true;
        }
        try
        {
            IGameSettingsHandler handler = handlerField(__instance);
            // Exact type: the in-game escape menu only (the main menu's GuiScreenSettings and anything else stay vanilla).
            if (handler is null || handler.GetType() != escapeMenuType)
            {
                return true;
            }
            ReportBypassedHooks();
            string startupLanguage = startupLanguageField?.Invoke(__instance) ?? ClientSettings.Language;
            UixSettingsWindow window = windows.GetValue(__instance,
                s => new UixSettingsWindow(new EscapeMenuSettingsHost(s, handler), handler, startupLanguage));
            window.Open();
            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    private static bool EscapePrefix(ref bool __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (UixHotkeyInput.ActiveCapture is null)
        {
            return true;
        }
        __result = false;
        return false;
    }

    /// <summary>
    /// About to replace vanilla's settings window: one Notification per foreign Harmony owner per session that patches one of the
    /// <see cref="SkippedTabMethods"/> (they never run under the BetterUIX window). Logging only, behaviour unchanged; never throws.
    /// </summary>
    private static void ReportBypassedHooks()
    {
        ILogger? logger = VanillaUiHost.Current?.Logger;
        if (logger is null || skippedTabs.Length == 0)
        {
            return;
        }
        try
        {
            var hooks = new List<UixBypassedHook>();
            foreach (MethodBase method in skippedTabs)
            {
                if (Harmony.GetPatchInfo(method) is not { } info)
                {
                    continue;
                }
                string name = nameof(GuiCompositeSettings) + "." + method.Name;
                foreach (IEnumerable<Patch>? patches in new[]
                {
                    info.Prefixes, info.Postfixes, info.Transpilers, info.Finalizers, info.InnerPrefixes, info.InnerPostfixes,
                })
                {
                    foreach (Patch patch in patches ?? Array.Empty<Patch>())
                    {
                        hooks.Add(new UixBypassedHook(patch.owner, name));
                    }
                }
            }
            foreach (UixBypassedHookGroup group in UixBypassedHooks.ByForeignOwner(hooks))
            {
                if (!BypassLog.TryReport(group.Owner))
                {
                    continue;
                }
                string? hint = UixBypassedHooks.IsOwnedBy(group.Owner, KometSettingsLink.ModId)
                    ? "Komet's options are reachable through the \"Komet\" page of BetterUIX's settings window (or the .komet chat command)"
                    : null;
                logger.Notification("{0}", UixBypassedHooks.Message("BetterUIX's settings window", group,
                    $"Set \"{UixVanillaUiConfigJson.ReplaceSettingsWindowKey}\": false in ModConfig/betteruix-vanilla.json for the vanilla settings window",
                    hint));
            }
        }
        catch (Exception ex)
        {
            if (!bypassCheckFailed)
            {
                bypassCheckFailed = true;
                logger.Warning("[BetterUIX] Settings window: checking other mods' patches on the vanilla settings pages failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Logs a failure once and switches the window back to vanilla for the session; <paramref name="reopen"/> (the vanilla
    /// <c>OpenSettingsMenu</c> of the instance) then shows vanilla's window in place of the broken one.
    /// </summary>
    internal static void Fail(Exception ex, GuiCompositeSettings? reopen = null)
    {
        if (!failed)
        {
            failed = true;
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] The settings window failed; using the vanilla settings window for this session: {0}", ex);
        }
        if (reopen is null)
        {
            return;
        }
        try
        {
            AccessTools.Method(typeof(GuiCompositeSettings), "OpenSettingsMenu")?.Invoke(reopen, null);
        }
        catch (Exception inner)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Reopening the vanilla settings window failed: {0}", inner.Message);
        }
    }

    public static void Reset()
    {
        failed = false;
        windows = new ConditionalWeakTable<GuiCompositeSettings, UixSettingsWindow>();
        escapeMenuType = null;
        handlerField = null;
        startupLanguageField = null;
        skippedTabs = Array.Empty<MethodBase>();
        bypassCheckFailed = false;
        BypassLog.Reset();
        KometSettingsLink.Reset();
    }
}
