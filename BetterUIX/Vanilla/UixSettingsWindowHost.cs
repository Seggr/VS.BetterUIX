using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Vanilla;

/// <summary>
/// Where a <see cref="UixSettingsWindow"/> lives: the in-game escape menu (<see cref="EscapeMenuSettingsHost"/>) or the main menu's
/// Settings screen (<c>MainMenu.SettingsScreen.GuiScreenUixSettings</c>). The window, its pages and panel are shared; only placement,
/// composer creation, navigation away, the confirm modal and failure handling differ.
/// <para>
/// The main-menu implementation must not reach in-game-only types (no <c>UixMachineDialogs</c>: its static constructor loads
/// VSSurvivalMod types, which do not resolve on a cold main menu).
/// </para>
/// </summary>
internal interface IUixSettingsWindowHost
{
    /// <summary>Vanilla's composer name suffix after <c>gamesettings-&lt;page&gt;</c>: <c>ingame</c> or <c>main</c>.</summary>
    string ComposerSuffix { get; }

    /// <summary>True on the main menu: no Movable switch (the window is fixed), no per-frame colour grading refresh.</summary>
    bool OnMainMenu { get; }

    /// <summary>
    /// The window geometry for the current frame size and GUI scale, the page list column sized for <paramref name="navPreferred"/> (the
    /// width the measured page list needs; <see cref="UixSettingsWindowLayout.NavWidthFor"/>).
    /// </summary>
    UixSettingsWindowGeometry Geometry(float navPreferred);

    /// <summary>Creates the (empty) window composer under <paramref name="name"/>, placed and sized for <paramref name="g"/>.</summary>
    GuiComposer CreateComposer(string name, UixSettingsWindowGeometry g);

    /// <summary>Whether <paramref name="composer"/> is the one the host shows right now.</summary>
    bool IsShowing(GuiComposer composer);

    /// <summary>Leaves the settings (Back / close): the escape menu's home screen, or the main menu's home screen.</summary>
    void Leave();

    /// <summary>Opens a confirm modal; returns its close action, or null when it could not open (the caller then cancels).</summary>
    Action<UixModalCloseReason>? OpenConfirm(UixModalOptions options);

    /// <summary>A rebuild failed: log it and fall back to the vanilla settings.</summary>
    void Fail(Exception ex);

    /// <summary>
    /// The "Mod settings" page's button (<see cref="ModSettingsLink"/>): shows vanilla's settings window for this one open, with the
    /// tabs and rows other mods add to it; the next open uses the BetterUIX window again. Called on the main thread outside any element
    /// callback. Never throws.
    /// </summary>
    void OpenClassic();
}

/// <summary>
/// The in-game host: the escape menu (<c>GuiDialogEscapeMenu</c>, <see cref="SettingsWindowPatch"/>). The window is centred on the
/// screen at <see cref="UixSettingsWindowLayout.Compute"/>'s size; Back runs the escape menu's own Back; confirms are
/// <see cref="UixModalDialog"/>s above the escape menu; a failed rebuild switches to vanilla's window for the session.
/// </summary>
internal sealed class EscapeMenuSettingsHost : IUixSettingsWindowHost
{
    private readonly GuiCompositeSettings settings;
    private readonly IGameSettingsHandler handler;
    private readonly ICoreClientAPI capi;

    public EscapeMenuSettingsHost(GuiCompositeSettings settings, IGameSettingsHandler handler)
    {
        this.settings = settings;
        this.handler = handler;
        capi = handler.Api;
    }

    public string ComposerSuffix => "ingame";

    public bool OnMainMenu => false;

    public UixSettingsWindowGeometry Geometry(float navPreferred)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return UixSettingsWindowLayout.Compute(capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale, navPreferred);
    }

    public GuiComposer CreateComposer(string name, UixSettingsWindowGeometry g)
    {
        ElementBounds placement = UixMachineDialogs.Placement(EnumDialogArea.CenterMiddle, 0, 0);
        return UixMachineDialogs.CreateShellComposer(capi, name, placement, g.Width, g.Height);
    }

    public bool IsShowing(GuiComposer composer)
        => handler is GuiDialog d && d.IsOpened() && ReferenceEquals(d.SingleComposer, composer);

    public void Leave() => handler.OnBackPressed();

    public Action<UixModalCloseReason>? OpenConfirm(UixModalOptions options)
    {
        var dialog = new UixSettingsWindow.SettingsConfirmModal(capi, options);
        return dialog.TryOpen() ? dialog.Close : null;
    }

    public void Fail(Exception ex) => SettingsWindowPatch.Fail(ex, settings);

    public void OpenClassic() => SettingsWindowPatch.OpenClassicOnce(settings, handler);
}

/// <summary>
/// Vanilla's window mode helpers (<c>GuiCompositeSettings.GetWindowModeIndex</c> / <c>SetWindowMode</c>, internal static), resolved on
/// first use (both hosts; the main menu has no in-game patch to resolve them). Missing → the window mode row reads
/// <c>ClientSettings.GameWindowMode</c> and writes nothing (logged by the caller's write guard as a no-op).
/// </summary>
internal static class UixSettingsWindowMode
{
    private static Func<int>? getIndex;
    private static Action<int>? set;
    private static bool resolved;

    /// <summary>Vanilla's <c>GetWindowModeIndex</c>, or null when it is missing.</summary>
    public static Func<int>? GetIndex
    {
        get
        {
            Resolve();
            return getIndex;
        }
    }

    /// <summary>Vanilla's <c>SetWindowMode</c>, or null when it is missing.</summary>
    public static Action<int>? Set
    {
        get
        {
            Resolve();
            return set;
        }
    }

    private static void Resolve()
    {
        if (resolved)
        {
            return;
        }
        resolved = true;
        try
        {
            MethodInfo? setMode = AccessTools.Method(typeof(GuiCompositeSettings), "SetWindowMode", new[] { typeof(int) });
            MethodInfo? getMode = AccessTools.Method(typeof(GuiCompositeSettings), "GetWindowModeIndex");
            set = setMode is null ? null : AccessTools.MethodDelegate<Action<int>>(setMode);
            getIndex = getMode is null ? null : AccessTools.MethodDelegate<Func<int>>(getMode);
        }
        catch (Exception)
        {
            set = null;
            getIndex = null;
        }
    }
}
