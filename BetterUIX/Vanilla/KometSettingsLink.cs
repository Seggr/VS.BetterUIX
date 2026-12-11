using System;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// The "Komet" page of the in-game BetterUIX settings window (<see cref="UixSettingsWindow"/>). Komet adds its options by prefixing
/// <c>GuiCompositeSettings.OnGraphicsOptions</c>, which BetterUIX's window never calls (<see cref="SettingsWindowPatch"/> replaces the
/// vanilla pages), so the window offers a button that opens Komet's own options screen instead. Not a workaround (Komet does nothing
/// wrong; BetterUIX bypasses its hook): gated on <see cref="ModCompat.IsActive"/> only, nothing logged as an error.
/// <para>
/// Opening: Komet 3.2.0 has no public API; its documented entry is the client command <c>.komet</c> (its <c>OptionsScreen</c> opens on
/// "komet-overview"). The button runs that command through <see cref="IChatCommandApi.Execute(string, TextCommandCallingArgs, Action{TextCommandResult})"/>
/// with the caller vanilla's chat uses for client commands (<c>ChatCommandApi.Execute(name, IClientPlayer, groupId, args)</c>, 1.22.7)
/// but without its chat echo. Like vanilla's Macro Editor button (<c>GuiDialogEscapeMenu.OnMacroEditor</c>) the escape menu closes
/// first. A failure is logged once per session; the click is then a no-op.
/// </para>
/// </summary>
internal static class KometSettingsLink
{
    /// <summary>Komet's modinfo id (also its Harmony id).</summary>
    public const string ModId = "komet";

    public const string PageId = "komet";

    public const string RowId = "kometSettings";

    /// <summary>The client command Komet registers (<c>OptionsScreen</c> constructor, Komet 3.2.0).</summary>
    public const string Command = "komet";

    /// <summary>Composer base name of the page (gets the host's "ingame" suffix); not one the escape menu treats as a vanilla page.</summary>
    private const string DialogName = "gamesettings-betteruix-komet";

    private static bool failureLogged;

    /// <summary>In game only (the command and Komet's screen need a world), with Komet loaded this session.</summary>
    public static bool Available(IGameSettingsHandler handler) => handler is { IsIngame: true } && ModCompat.IsActive(ModId);

    /// <summary>The page: a short note and the button.</summary>
    public static UixSettingPage Page(IGameSettingsHandler handler)
    {
        string title = L("settings-komet-page", "Komet");
        var rows = new[]
        {
            new UixSettingRow
            {
                Id = "kometNote",
                Kind = UixSettingKind.Info,
                Label = L("settings-komet-note", "Komet's options open in Komet's own window (the same as the .komet chat command)."),
                Keywords = new[] { "komet" },
            },
            new UixSettingRow
            {
                Id = RowId,
                Kind = UixSettingKind.Button,
                Label = L("settings-komet-open-label", "Komet settings"),
                Description = L("settings-komet-open-description", "Closes this menu and opens Komet's options."),
                ButtonText = L("settings-komet-open", "Komet settings..."),
                Keywords = new[] { "komet", "mod", "shader", "shaders" },
                OnClick = () => Open(handler),
            },
        };
        return new UixSettingPage(PageId, title, UixIcon.ExternalLink, DialogName, new[] { new UixSettingSection(title, rows) });
    }

    /// <summary>
    /// Next tick: closes the escape menu (vanilla <c>OnMacroEditor</c> does the same before opening its dialog), then runs <c>.komet</c>.
    /// Never throws.
    /// </summary>
    public static void Open(IGameSettingsHandler handler)
    {
        ICoreClientAPI? capi = null;
        try
        {
            capi = handler.Api;
            UixHotkeyInput.ActiveCapture?.CancelCapture();
            ICoreClientAPI api = capi;
            api.Event.EnqueueMainThreadTask(() =>
            {
                try
                {
                    (handler as GuiDialog)?.TryClose();
                    Run(api);
                }
                catch (Exception ex)
                {
                    Failed(api, ex.Message);
                }
            }, "betteruix-settings-komet");
        }
        catch (Exception ex)
        {
            Failed(capi, ex.Message);
        }
    }

    private static void Run(ICoreClientAPI capi)
    {
        // Through UixSafeApi (main-menu guard): both members throw NotImplementedException on the menu's API; this runs in game only.
        IChatCommandApi commands = UixSafeApi.ChatCommands(capi) ?? throw new InvalidOperationException("no client command API");
        var args = new TextCommandCallingArgs
        {
            // Vanilla's client-command caller (ChatCommandApi.Execute(name, IClientPlayer, groupId, args), 1.22.7).
            Caller = new Caller
            {
                Player = UixSafeApi.World(capi)?.Player,
                FromChatGroupId = GlobalConstants.GeneralChatGroup,
                CallerPrivileges = new[] { "*" },
            },
            RawArgs = new CmdArgs(""),
        };
        // Always pass a callback: Execute calls it without a null check for an unknown command.
        commands.Execute(Command, args, result =>
        {
            if (result is null || result.Status != EnumCommandStatus.Success)
            {
                Failed(capi, result is null ? "no result" : $"{result.Status} {result.ErrorCode} {result.StatusMessage}".Trim());
            }
        });
    }

    private static void Failed(ICoreClientAPI? capi, string reason)
    {
        if (failureLogged)
        {
            return;
        }
        failureLogged = true;
        try
        {
            ILogger? logger = capi?.Logger ?? VanillaUiHost.Current?.Logger;
            logger?.Warning("[BetterUIX] Settings: opening Komet's settings (.{0}) failed: {1}", Command, reason);
        }
        catch (Exception)
        {
            // Logging must never break the click.
        }
    }

    private static string L(string key, string fallback) => UixSettingsPages.L(key, fallback);

    /// <summary>Session end (<see cref="SettingsWindowPatch.Reset"/>): log a failure again in the next session.</summary>
    public static void Reset() => failureLogged = false;
}
