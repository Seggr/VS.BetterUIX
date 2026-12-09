using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure rules of the restyled Vintagehosting server dashboard (vanilla <c>GuiScreenServerDashboard</c>, the main menu's "Game server"
/// screen; <see cref="UixVanillaUiConfig.ReplaceMainMenuServerDashboard"/>). The screen is repainted IN PLACE (a faithful restyle, not a
/// conversion): vanilla keeps composing every sub-screen (loading, region select, version select, server settings, status dashboard,
/// expired, log) with its own element keys, handlers and async status probes; BetterUIX only repaints the window frame (the
/// <see cref="FrameClass"/> card), the text buttons (<c>button.*</c> per <see cref="ButtonVariant"/>, sized per <see cref="ButtonSize"/>)
/// and adds the shared close X (<c>button.close</c>, <see cref="CloseRect"/>) that goes home. No new style class: every look reuses an
/// existing one. Lengths are unscaled.
/// </summary>
public static class UixServerDashboardStyles
{
    /// <summary>Vanilla's composer code of every dashboard sub-screen (<c>dialogBase("mainmenu-servercontrol-dashboard", 650)</c>).</summary>
    public const string DialogCode = "mainmenu-servercontrol-dashboard";

    /// <summary>The window frame: the converted windows' card (the Worlds window shell's class).</summary>
    public const string FrameClass = UixCardStyles.DefaultClass;

    // Vanilla's currentScreen values (GuiScreenServerDashboard.currentScreen, set before each sub-screen composes).
    public const string ScreenLoading = "loading";
    public const string ScreenSelectRegion = "selectregion";
    public const string ScreenSelectVersion = "selectversion";
    public const string ScreenSettings = "settings";
    public const string ScreenDashboard = "dashboard";
    public const string ScreenExpired = "expired";
    public const string ScreenLog = "logscreen";

    // Vanilla's button keys.
    public const string JoinKey = "joinButton";
    public const string StartKey = "startButton";
    public const string StopKey = "stopButton";
    public const string KillKey = "killButton";
    public const string SaveKey = "saveButton";
    public const string CancelKey = "cancelButton";
    public const string DeleteSavesKey = "deleteButton";
    public const string DeleteAllKey = "deleteallButton";
    public const string RequestDownloadExpiredKey = "requestDlExpired";
    public const string DownloadWorldKey = "worldDownloadButton";
    public const string MainMenuKey = "menuButton";

    /// <summary>The close X's composer key (BetterUIX's; vanilla never reads it).</summary>
    public const string CloseKey = "betteruix-dashboard-close";

    /// <summary>
    /// Vanilla label sizes at or above this (unscaled px) are the large <c>AddButton</c> text (<c>CairoFont.ButtonText</c>, 24); below it
    /// the <c>AddSmallButton</c> text (<c>GuiStyle.SmallFontSize</c>, 16).
    /// </summary>
    public const double LargeLabelThreshold = 20;

    /// <summary>Room kept free on each side of a repainted button's label (unscaled px; the label shrinks / elides inside the rest).</summary>
    public const float LabelInset = 4f;

    /// <summary>
    /// The button look per sub-screen and vanilla key: Join Server, the Confirm of the region / version pickers, Save of the server
    /// settings and the expired screen's download actions are <see cref="UixButtonVariant.Primary"/>; the destructive actions (Delete
    /// Savegame, Delete everything, Force Stop Server; vanilla confirms each) <see cref="UixButtonVariant.Danger"/> (STYLE-GUIDE 4.1);
    /// everything else <see cref="UixButtonVariant.Secondary"/>. Vanilla's server settings swap the keys: <c>saveButton</c> is its Cancel
    /// and <c>cancelButton</c> its Save.
    /// </summary>
    public static UixButtonVariant ButtonVariant(string? screen, string? key)
    {
        switch (key)
        {
            case JoinKey:
                return UixButtonVariant.Primary;
            case DeleteSavesKey:
            case DeleteAllKey:
            case KillKey:
                return UixButtonVariant.Danger;
        }
        return screen switch
        {
            ScreenSettings when key == CancelKey => UixButtonVariant.Primary,
            ScreenSelectRegion or ScreenSelectVersion when key == SaveKey => UixButtonVariant.Primary,
            ScreenExpired when key is RequestDownloadExpiredKey or DownloadWorldKey => UixButtonVariant.Primary,
            _ => UixButtonVariant.Secondary,
        };
    }

    /// <summary>
    /// The button size token whose label size, radius and padding the repaint uses: <see cref="UixButtonSize.Lg"/> for vanilla's large
    /// <c>AddButton</c> text (at or above <see cref="LargeLabelThreshold"/>), else <see cref="UixButtonSize.Md"/> (the 16 px small
    /// button text; a non-finite size counts as small). The geometry stays vanilla's.
    /// </summary>
    public static UixButtonSize ButtonSize(double vanillaFontSize)
        => double.IsFinite(vanillaFontSize) && vanillaFontSize >= LargeLabelThreshold ? UixButtonSize.Lg : UixButtonSize.Md;

    /// <summary>
    /// The close X (unscaled, relative to the window frame's top left) for a frame <paramref name="frameWidth"/> wide: the shared compact
    /// close of the Worlds / Settings / Mods windows (<see cref="UixModManagerLayout.WindowCloseRect"/>: 20 square, 28 in from the right
    /// edge, 4 down; hit padded to 24 by <see cref="UixModManagerLayout.CloseHitSlop"/>).
    /// </summary>
    public static UixRect CloseRect(double frameWidth) => UixModManagerLayout.WindowCloseRect(frameWidth);
}
