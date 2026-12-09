using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.LoadingScreens;

/// <summary>
/// Developer mode's world loading dialog restyled (<see cref="UixVanillaUiConfig.RestyleMainMenuDevLog"/>, applied by
/// <see cref="MainMenuHost"/> through the main-menu gate like <see cref="LoadingScreensFeature"/>). A POSTFIX on
/// <c>GuiScreenConnectingToServer.ComposeDeveloperLogDialog(string, string, string)</c>, which vanilla calls instead of
/// <c>ComposePlayerLogDialog</c> while <c>ClientSettings.DeveloperMode</c> is on: the singleplayer world load (<c>startingspserver</c>,
/// title "Launching singleplayer server...") and leaving a world (<c>exitingspserver</c>, GuiScreenExitingServer, "Shutting down
/// singleplayer server..."). Vanilla's screen is repainted IN PLACE (<see cref="LoadingScreensFeature.Restyle"/>,
/// <see cref="LoadingScreenBuilder"/>): the composer code and the keys vanilla reads stay (<c>centertext</c> as a dynamic text,
/// <c>scrollbar</c>, <c>cancelButton</c> and <c>logsButton</c> as text buttons); the look is a log viewer window consistent with the
/// BetterUIX log viewer (<see cref="UixDevLogLayout"/>) on a full-window backdrop. It shares the loading screens' window watcher and
/// failure switch (<see cref="LoadingScreensFeature.Failed"/>: the first failure in either switches both off for the activation, the
/// elements then draw like vanilla) but not their key: either can be on without the other.
/// </summary>
internal static class DevLogScreenFeature
{
    public const string Name = "main menu developer log restyle";

    private static MethodInfo? onCancel, onOpenLogs;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type? connecting = AccessTools.TypeByName("Vintagestory.Client.GuiScreenConnectingToServer");
        MethodInfo? compose = connecting is null ? null
            : AccessTools.DeclaredMethod(connecting, "ComposeDeveloperLogDialog", new[] { typeof(string), typeof(string), typeof(string) });
        MethodInfo? cancel = connecting is null ? null : AccessTools.DeclaredMethod(connecting, "onCancel", Type.EmptyTypes);
        MethodInfo? logs = connecting is null ? null : AccessTools.DeclaredMethod(connecting, "onOpenLogs", Type.EmptyTypes);

        string? missing = connecting is null ? "GuiScreenConnectingToServer"
            : compose is null ? "GuiScreenConnectingToServer.ComposeDeveloperLogDialog(string, string, string)"
            : !IsButtonHandler(cancel) ? "GuiScreenConnectingToServer.onCancel"
            : !IsButtonHandler(logs) ? "GuiScreenConnectingToServer.onOpenLogs"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's developer log dialog.", Name, missing);
            return null;
        }
        onCancel = cancel;
        onOpenLogs = logs;
        harmony.Patch(compose, postfix: new HarmonyMethod(typeof(DevLogScreenFeature), nameof(ComposePostfix)));
        return new MethodBase[] { compose! };
    }

    /// <summary>Patch removed (or re-applied): forget the handlers (the screens themselves live in <see cref="LoadingScreensFeature"/>).</summary>
    public static void Reset()
    {
        onCancel = null;
        onOpenLogs = null;
    }

    private static bool IsButtonHandler(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(bool);

    private static void ComposePostfix(GuiScreen __instance, string __0, string __1)
    {
        MethodInfo? cancel = onCancel, logs = onOpenLogs;
        if (cancel is null || logs is null || !LoadingScreensFeature.Active)
        {
            return;
        }
        try
        {
            bool exit = __0 == LoadingScreensFeature.ExitingCode;
            if (!exit && __0 != LoadingScreensFeature.StartingCode)
            {
                return;
            }
            var state = new LoadingScreenState(UixLoadingScreenKind.Log, __0)
            {
                DevLog = true,
                Exit = exit,
                Title = __1 ?? "",
                Cancel = LoadingScreensFeature.Handler(__instance, cancel),
                OpenLogs = LoadingScreensFeature.Handler(__instance, logs),
            };
            LoadingScreensFeature.Restyle(__instance, state);
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("restyling the developer log screen", ex);
        }
    }
}
