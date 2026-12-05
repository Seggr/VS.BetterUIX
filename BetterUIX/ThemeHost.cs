using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;

namespace BetterUIX;

/// <summary>
/// Owns the session's theme: the config file's token overrides, the active preset and the GuiStyle snapshot taken
/// when the theme is written into the vanilla GuiStyle statics. <see cref="SwitchPreset"/> re-applies the same
/// overrides on another preset for the running session (the config file is not changed).
/// </summary>
internal sealed class ThemeHost : IDisposable
{
    private readonly ILogger logger;
    private readonly string overridesJson;
    private GuiStyleSnapshot? guiStyleSnapshot;

    private ThemeHost(ILogger logger, UixThemeSelection selection, string overridesJson)
    {
        this.logger = logger;
        Selection = selection;
        this.overridesJson = overridesJson;
    }

    public UixThemeSelection Selection { get; private set; }

    public UixTheme Theme => Selection.Theme;

    public UixThemePreset Preset => Selection.Preset;

    public static ThemeHost Load(ILogger logger)
    {
        (UixThemeSelection selection, string json) = ThemeConfig.Load(logger);
        return new ThemeHost(logger, selection, json);
    }

    /// <summary>Writes the theme into GuiStyle (restoring the previous write first), or restores vanilla when disabled.</summary>
    public void ApplyToGuiStyle()
    {
        guiStyleSnapshot?.Restore();
        guiStyleSnapshot = Theme.ApplyToGuiStyle ? UixGuiStyleBridge.Apply(Theme) : null;
    }

    /// <summary>
    /// Switches to <paramref name="presetId"/> (keeping the config's token overrides): updates the runtime theme
    /// and GuiStyle. Returns false when nothing changed (same preset, unknown id or invalid overrides).
    /// </summary>
    public bool SwitchPreset(string presetId)
    {
        if (!UixThemePresets.TryGet(presetId, out UixThemePreset target) || ReferenceEquals(target, Preset))
        {
            return false;
        }
        UixThemeSelection? selection = ThemeConfig.Select(logger, overridesJson, target.Id, "showcase preset switch");
        if (selection is null)
        {
            return false;
        }
        Selection = selection;
        UixRuntime.Current?.SetTheme(Theme);
        ApplyToGuiStyle();
        return true;
    }

    public void Dispose()
    {
        guiStyleSnapshot?.Restore();
        guiStyleSnapshot = null;
    }
}
