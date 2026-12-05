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

    private static ConditionalWeakTable<GuiCompositeSettings, UixSettingsWindow> windows = new();
    private static Type? escapeMenuType;
    private static AccessTools.FieldRef<GuiCompositeSettings, IGameSettingsHandler>? handlerField;
    private static AccessTools.FieldRef<GuiCompositeSettings, string>? startupLanguageField;
    private static bool failed;

    /// <summary>Vanilla's <c>GuiCompositeSettings.SetWindowMode</c> (internal static).</summary>
    internal static Action<int>? SetWindowMode { get; private set; }

    /// <summary>Vanilla's <c>GuiCompositeSettings.GetWindowModeIndex</c> (internal static).</summary>
    internal static Func<int>? GetWindowModeIndex { get; private set; }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type menu = AccessTools.TypeByName(EscapeMenuTypeName) ?? throw new MissingMemberException(EscapeMenuTypeName);
        MethodInfo open = AccessTools.Method(typeof(GuiCompositeSettings), "OpenSettingsMenu")
            ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "OpenSettingsMenu");
        MethodInfo escape = AccessTools.Method(menu, "OnEscapePressed") ?? throw new MissingMethodException(menu.Name, "OnEscapePressed");
        MethodInfo setMode = AccessTools.Method(typeof(GuiCompositeSettings), "SetWindowMode", new[] { typeof(int) })
            ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "SetWindowMode");
        MethodInfo getMode = AccessTools.Method(typeof(GuiCompositeSettings), "GetWindowModeIndex")
            ?? throw new MissingMethodException(nameof(GuiCompositeSettings), "GetWindowModeIndex");
        handlerField = AccessTools.FieldRefAccess<GuiCompositeSettings, IGameSettingsHandler>("handler");
        startupLanguageField = AccessTools.FieldRefAccess<GuiCompositeSettings, string>("startupLanguage");
        SetWindowMode = AccessTools.MethodDelegate<Action<int>>(setMode);
        GetWindowModeIndex = AccessTools.MethodDelegate<Func<int>>(getMode);
        escapeMenuType = menu;

        harmony.Patch(open, prefix: new HarmonyMethod(typeof(SettingsWindowPatch), nameof(OpenPrefix)));
        try
        {
            harmony.Patch(escape, prefix: new HarmonyMethod(typeof(SettingsWindowPatch), nameof(EscapePrefix)));
        }
        catch
        {
            harmony.Unpatch(open, HarmonyPatchType.Prefix, VanillaUiHost.HarmonyId);
            throw;
        }
        return new MethodBase[] { open, escape };
    }

    /// <summary>Whether the BetterUIX window may be used right now (runtime present, switch on, no earlier failure).</summary>
    internal static bool Active => !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.ReplaceSettingsWindow: true };

    private static bool OpenPrefix(GuiCompositeSettings __instance, ref bool __result)
    {
        if (!Active || handlerField is null)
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
            string startupLanguage = startupLanguageField?.Invoke(__instance) ?? ClientSettings.Language;
            UixSettingsWindow window = windows.GetValue(__instance, s => new UixSettingsWindow(s, handler, startupLanguage));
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

    private static bool EscapePrefix(ref bool __result)
    {
        if (UixHotkeyInput.ActiveCapture is null)
        {
            return true;
        }
        __result = false;
        return false;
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
        SetWindowMode = null;
        GetWindowModeIndex = null;
    }
}
