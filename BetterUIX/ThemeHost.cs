using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;

namespace BetterUIX;

/// <summary>
/// Owns the session's theme: the config file's token overrides, the active preset and the GuiStyle snapshot taken
/// when the theme is written into the vanilla GuiStyle statics. <see cref="SwitchPreset"/> re-applies the same
/// overrides on another preset for the running session (the config file is not changed); <see cref="SelectAndSave"/>
/// does the same and persists the preset to the config file (in-game settings window, <c>.uixtheme</c> command).
/// <see cref="Current"/> is the session's host (set by <see cref="Load"/>, cleared by <see cref="Dispose"/>).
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

    /// <summary>The running session's host, null before load / after dispose.</summary>
    public static ThemeHost? Current { get; private set; }

    /// <summary>Raised after the active preset changed (any source), so open views such as the showcase can rebuild.</summary>
    public event Action<UixThemePreset>? PresetChanged;

    public UixThemeSelection Selection { get; private set; }

    public UixTheme Theme => Selection.Theme;

    public UixThemePreset Preset => Selection.Preset;

    public static ThemeHost Load(ILogger logger)
    {
        (UixThemeSelection selection, string json) = ThemeConfig.Load(logger);
        var host = new ThemeHost(logger, selection, json);
        Current = host;
        return host;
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
    public bool SwitchPreset(string presetId) => SwitchPreset(presetId, "showcase preset switch");

    /// <summary>
    /// Switches to <paramref name="presetId"/> (live, like <see cref="SwitchPreset(string)"/>) and saves it as the config
    /// file's preset. Returns false for an unknown id or when the switch failed (invalid overrides); the file is then not
    /// touched. Saving is attempted even when the preset is already active (the file may name another one).
    /// </summary>
    public bool SelectAndSave(string presetId, string source)
    {
        if (!UixThemePresets.TryGet(presetId, out UixThemePreset target))
        {
            return false;
        }
        SwitchPreset(target.Id, source);
        if (!ReferenceEquals(Preset, target))
        {
            return false;
        }
        ThemeConfig.SavePreset(logger, target.Id);
        return true;
    }

    private bool SwitchPreset(string presetId, string source)
    {
        if (!UixThemePresets.TryGet(presetId, out UixThemePreset target) || ReferenceEquals(target, Preset))
        {
            return false;
        }
        UixThemeSelection? selection = ThemeConfig.Select(logger, overridesJson, target.Id, source);
        if (selection is null)
        {
            return false;
        }
        Selection = selection;
        UixRuntime.Current?.SetTheme(Theme);
        ApplyToGuiStyle();
        PresetChanged?.Invoke(Preset);
        return true;
    }

    public void Dispose()
    {
        guiStyleSnapshot?.Restore();
        guiStyleSnapshot = null;
        PresetChanged = null;
        if (ReferenceEquals(Current, this))
        {
            Current = null;
        }
    }
}
