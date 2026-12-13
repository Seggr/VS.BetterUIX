using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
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
/// Other mods' settings tabs and page rows (patches on vanilla's header / page builders, which the BetterUIX window never calls) are
/// listed on the window's "Mod settings" page (<see cref="ModSettingsLink"/>, <see cref="UixVanillaUiConfig.SettingsModTabsPage"/>), whose
/// button opens vanilla's window for one open (<see cref="OpenClassicOnce"/>). While that page is switched on, a VOID prefix of another mod
/// on <c>OpenSettingsMenu</c> (BetterMods 1.2.10, VS 1.22.7: it only drops unsaved tab edits and cannot skip vanilla) is honoured by the
/// yield policy instead of making the window yield (<see cref="UixForeignSettingsTabs.HonouredOpenHooks"/>).
/// The escape menu's home screen (<c>EscapeMenuHome</c>, where other mods add buttons) is not touched. Any exception while
/// opening or rebuilding is logged once; the settings window then stays vanilla for the rest of the session.
/// </summary>
internal static class SettingsWindowPatch
{
    public const string Name = "settings window";

    private const string EscapeMenuTypeName = "Vintagestory.Client.NoObf.GuiDialogEscapeMenu";

    private static readonly UixBypassedHookLog BypassLog = new();

    private static ConditionalWeakTable<GuiCompositeSettings, UixSettingsWindow> windows = new();
    private static Type? escapeMenuType;
    private static AccessTools.FieldRef<GuiCompositeSettings, IGameSettingsHandler>? handlerField;
    private static AccessTools.FieldRef<GuiCompositeSettings, string>? startupLanguageField;
    private static bool failed;

    /// <summary>The composite whose next <c>OpenSettingsMenu</c> runs vanilla (set only during <see cref="OpenClassicOnce"/>).</summary>
    private static GuiCompositeSettings? classicOnce;
    private static bool classicFailed;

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

        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceSettingsWindow, UixTargetRole.Compose, open);
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceSettingsWindow, UixTargetRole.Other, escape);
        if (VanillaUiHost.Current is { Config.SettingsModTabsPage: true } or { Config.SettingsNativeModTabs: true })
        {
            // Other mods' tabs are reachable through the "Mod settings" page or (BetterMods) as native pages: a void prefix on
            // OpenSettingsMenu (runs anyway) is no yield reason. Both off: such a prefix makes the window yield as before.
            VanillaUiHost.AddCompatHonouredSource(UixCompatFeatures.ReplaceSettingsWindow, ModSettingsLink.HonouredOpenHooks);
        }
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
        if (classicOnce is not null && ReferenceEquals(classicOnce, __instance))
        {
            // The "Mod settings" page's button: vanilla's window (with other mods' tabs) this once.
            classicOnce = null;
            return true;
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
            ReportBypassedHooks(handler);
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
    /// About to replace vanilla's settings window: one Notification per foreign Harmony owner per session that patches a vanilla header or
    /// page builder the BetterUIX window never calls (<see cref="ModSettingsLink.ReportBypassed"/>). Logging only; never throws.
    /// </summary>
    private static void ReportBypassedHooks(IGameSettingsHandler handler)
        => ModSettingsLink.ReportBypassed(VanillaUiHost.Current?.Logger, BypassLog, handler, "BetterUIX's settings window",
            $"Set \"{UixVanillaUiConfigJson.ReplaceSettingsWindowKey}\": false in ModConfig/betteruix-vanilla.json for the vanilla settings window");

    /// <summary>
    /// The "Mod settings" page's button (<see cref="EscapeMenuSettingsHost.OpenClassic"/>, on the main thread outside any element
    /// callback): runs <paramref name="settings"/>' <c>OpenSettingsMenu</c> with <see cref="OpenPrefix"/> stepping aside once, so vanilla
    /// builds its window with other mods' tabs (BetterMods 1.2.10's void prefix runs as usual). Vanilla's Back returns to the escape menu;
    /// the next Settings click opens the BetterUIX window again. A failure is logged once per session and recovered
    /// (<see cref="RecoverClassic"/>); never throws. The caller already released the BetterUIX window's composer.
    /// </summary>
    internal static void OpenClassicOnce(GuiCompositeSettings settings, IGameSettingsHandler handler)
    {
        try
        {
            MethodInfo open = AccessTools.Method(typeof(GuiCompositeSettings), "OpenSettingsMenu")
                ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "OpenSettingsMenu");
            classicOnce = settings;
            open.Invoke(settings, null);
        }
        catch (Exception ex)
        {
            if (!classicFailed)
            {
                classicFailed = true;
                Exception cause = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Settings: opening the classic settings window failed: {0}", cause);
            }
            classicOnce = null;
            RecoverClassic(settings, handler);
        }
        finally
        {
            classicOnce = null;
        }
    }

    /// <summary>
    /// The classic hand-off threw: when vanilla's composer did not get loaded (the handler shows nothing, or a composer that is no
    /// longer registered: the released BetterUIX one or a disposed one), the BetterUIX window opens again; when that fails too, the
    /// escape menu goes home. A vanilla composer that did load (the exception came later) stays. Never throws.
    /// </summary>
    private static void RecoverClassic(GuiCompositeSettings settings, IGameSettingsHandler handler)
    {
        try
        {
            GuiComposer? shown = (handler as GuiDialog)?.SingleComposer;
            string? name = shown?.DialogName;
            if (shown is not null && name is not null && handler.GuiComposers.Composers.TryGetValue(name, out GuiComposer? registered)
                && ReferenceEquals(registered, shown))
            {
                return;
            }
            if (Active && windows.TryGetValue(settings, out UixSettingsWindow? window))
            {
                window.Open();
                return;
            }
            handler.OnBackPressed();
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Settings: recovering from the failed classic settings window: {0}", ex.Message);
            try
            {
                handler.OnBackPressed();
            }
            catch (Exception)
            {
                // Nothing left to try; the escape menu's own Back still works.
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
        classicOnce = null;
        classicFailed = false;
        BypassLog.Reset();
        KometSettingsLink.Reset();
        ModSettingsLink.Reset();
    }
}
