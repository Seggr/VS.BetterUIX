using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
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
    private readonly bool writesGuiStyle;
    private UixGuiStyleWriter? guiStyle;

    private ThemeHost(ILogger logger, UixThemeSelection selection, string overridesJson, bool writesGuiStyle)
    {
        this.logger = logger;
        Selection = selection;
        this.overridesJson = overridesJson;
        this.writesGuiStyle = writesGuiStyle;
    }

    /// <summary>The running session's host, null before load / after dispose.</summary>
    public static ThemeHost? Current { get; private set; }

    /// <summary>Raised after the active preset changed (any source), so open views such as the showcase can rebuild.</summary>
    public event Action<UixThemePreset>? PresetChanged;

    public UixThemeSelection Selection { get; private set; }

    public UixTheme Theme => Selection.Theme;

    public UixThemePreset Preset => Selection.Preset;

    /// <summary>False for the main menu's host (<see cref="Load"/> with <c>writesGuiStyle: false</c>): it never touches GuiStyle.</summary>
    public bool WritesGuiStyle => writesGuiStyle;

    /// <summary>
    /// Reads the theme config and makes the new host <see cref="Current"/>. With <paramref name="writesGuiStyle"/> false (the main
    /// menu's host, <see cref="Vanilla.MainMenu.MainMenuUi"/>) <see cref="ApplyToGuiStyle"/> never touches vanilla's GuiStyle statics,
    /// so the vanilla menu screens keep their look while a preset switch still updates the BetterUIX theme.
    /// </summary>
    public static ThemeHost Load(ILogger logger, bool writesGuiStyle = true)
    {
        (UixThemeSelection selection, string json) = ThemeConfig.Load(logger);
        var host = new ThemeHost(logger, selection, json, writesGuiStyle);
        Current = host;
        return host;
    }

    /// <summary>
    /// Yield mode of the GuiStyle bridge (<see cref="UixCompatFeatures.GuiStyleBridge"/> in <c>CompatModes</c>): Auto leaves a field
    /// another mod changed to that mod, Force writes every field, Off never writes GuiStyle. Set before <see cref="ApplyToGuiStyle"/>.
    /// </summary>
    public UixCompatMode GuiStyleMode { get; set; } = UixCompatMode.Auto;

    /// <summary>The GuiStyle fields left to another mod (yield mode), empty when none / not writing.</summary>
    public IReadOnlyList<string> YieldedGuiStyleFields => guiStyle?.YieldedFields ?? Array.Empty<string>();

    /// <summary>
    /// Writes the theme into GuiStyle, or restores vanilla when the theme disables it. Field by field (<see cref="UixGuiStyleWriter"/>):
    /// a field holding neither its startup value nor a value BetterUIX wrote this process is left to the mod that set it (logged once),
    /// unless <see cref="GuiStyleMode"/> is Force.
    /// </summary>
    public void ApplyToGuiStyle()
    {
        if (!writesGuiStyle || GuiStyleMode == UixCompatMode.Off)
        {
            return;
        }
        guiStyle ??= new UixGuiStyleWriter();
        LogYielded(guiStyle.Apply(Theme.ApplyToGuiStyle ? Theme : null, GuiStyleMode == UixCompatMode.Force));
    }

    /// <summary>Detects GuiStyle fields another mod changed since our last write (world join); logs and returns them.</summary>
    public IReadOnlyList<string> CheckGuiStyle()
    {
        if (guiStyle is null || GuiStyleMode == UixCompatMode.Force)
        {
            return Array.Empty<string>();
        }
        IReadOnlyList<string> fields = guiStyle.Check();
        LogYielded(fields);
        return fields;
    }

    private void LogYielded(IReadOnlyList<string> fields)
    {
        foreach (string field in fields)
        {
            logger.Notification("[BetterUIX] Compat: {0}: GuiStyle.{1} was changed by another mod; leaving it to that mod.",
                UixCompatFeatures.GuiStyleBridge, field);
        }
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
        guiStyle?.Restore();
        guiStyle = null;
        PresetChanged = null;
        if (ReferenceEquals(Current, this))
        {
            Current = null;
        }
    }
}
