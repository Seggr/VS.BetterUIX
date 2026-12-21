using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Builds the settings model (<see cref="UixSettingPage"/>s) for the settings window (in game and on the main menu) from the live game
/// settings, with value adapters that write <c>ClientSettings</c> / <c>ScreenManager.Platform</c> / the hotkey manager exactly like
/// vanilla <see cref="GuiCompositeSettings"/>'s handlers (side effects included: shader reloads, frame buffer rebuilds, the custom
/// preset, window mode, direct mouse, GL debug, language fonts + forced save, key-binding mirrors). Built fresh for every compose.
/// The main menu (<see cref="IGameSettingsHandler.IsIngame"/> false) branches like vanilla's <c>onMainScreen</c>: the mouse-controls
/// warning, no Macro Editor, the minimap switch always listed (no world), SSAO rebuilds the frame buffers, and the Theme row switches
/// the menu's theme (<see cref="MainMenu.MainMenuUi.SelectThemePreset"/>).
/// </summary>
internal sealed class UixSettingsPages
{
    public const string SepiaId = "sepiaSlider";
    public const string ContrastId = "contrastSlider";
    public const string LanguageId = "languageDropdown";
    public const string ErrorReporterId = "errorReporterSwitch";
    public const string FasterStartupId = "fasterStartupSwitch";
    public const string ThemeId = "betteruixTheme";
    public const string FontWeightId = "betteruixFontWeight";
    public const string FontItalicId = "betteruixFontItalic";

    private readonly UixSettingsWindow window;
    private readonly IGameSettingsHandler handler;
    private readonly ICoreClientAPI capi;

    public UixSettingsPages(UixSettingsWindow window)
    {
        this.window = window;
        handler = window.Handler;
        capi = window.Capi;
    }

    public IReadOnlyList<UixSettingPage> Build()
    {
        var pages = new List<UixSettingPage>
        {
            Graphics(),
            Mouse(),
            Controls(),
            Accessibility(),
            Sound(),
            Interface(),
        };
        if (ClientSettings.DeveloperMode)
        {
            pages.Add(Developer());
        }
        if (KometSettingsLink.Available(handler))
        {
            // Komet's options page hooks vanilla's graphics tab, which this window never calls: link to Komet's own screen instead.
            pages.Add(KometSettingsLink.Page(handler));
        }
        // BetterMods' per-mod config tabs as native pages (its settings tabs API), under a "Mods" heading.
        IReadOnlyList<UixSettingPage> modPages = window.Mods.Pages(window.PageId);
        // Other mods' settings tabs / page rows live in vanilla's window, which this one never builds: list them with a hand-off (last,
        // under the same heading). BetterMods is left out while its tabs are native.
        UixSettingPage? handOff = ModSettingsLink.Page(handler, window.OpenClassic);
        // Restart baselines (first build only counts): the values the game started with.
        window.Restart.Baseline(LanguageId, Lang.Get("setting-name-language"), window.StartupLanguage);
        return UixModSettingsTabs.NavPages(pages, modPages, handOff, ModSettingsBridge.Texts().Heading);
    }

    // ---------- Row helpers ----------

    private static string T(string key) => Lang.Get(key);

    /// <summary>
    /// A BetterUIX string (assets/betteruix/lang), <paramref name="fallback"/> when missing. Unformatted (<see cref="UixLang"/>): a
    /// template keeps its placeholders for the caller to fill.
    /// </summary>
    internal static string L(string key, string fallback) => UixLang.Template("betteruix:" + key, fallback);

    /// <summary>Plain help text (VTML stripped, hotkey codes replaced by their bindings).</summary>
    private static string? Help(string? key) => key is null || !Lang.HasTranslation(key) ? null : UixSettingsText.StripVtml(Lang.Get(key), HotkeyText);

    /// <summary>The help text of our own <c>betteruix:</c><paramref name="key"/>, also on the main menu before the first world; null without one.</summary>
    private static string? OwnHelp(string key) => L(key, "") is { Length: > 0 } text ? UixSettingsText.StripVtml(text, HotkeyText) : null;

    private static string? HotkeyText(string code)
        => ScreenManager.hotkeyManager?.HotKeys.TryGetValue(code, out HotKey? hk) == true && hk?.CurrentMapping is { } m ? m.ToString() : null;

    /// <summary>Vanilla's " (CTRL + B)" label suffix.</summary>
    private static string Reminder(string code) => HotkeyText(code) is { } text ? " (" + text + ")" : "";

    private static UixSettingRow Switch(string id, string nameKey, string? hoverKey, Func<bool> get, Action<bool> set, bool advanced = false,
        bool restart = false, bool rebuild = false, Func<bool>? enabled = null, string suffix = "", string? label = null)
    {
        string? help = Help(hoverKey);
        return new UixSettingRow
        {
            Id = id,
            Kind = UixSettingKind.Switch,
            Label = (label ?? T(nameKey)) + suffix,
            Help = help,
            Description = UixSettingsText.ShortDescription(help),
            Keywords = new[] { id },
            Advanced = advanced,
            RequiresRestart = restart,
            RebuildsPage = rebuild,
            IsEnabled = enabled,
            Bool = new UixSettingValue<bool>(get, set),
        };
    }

    private static UixSettingRow Slider(string id, string nameKey, string? hoverKey, Func<int> get, Action<int> set, UixSliderSpec spec,
        bool advanced = false, Func<bool>? enabled = null, string? helpOverride = null)
    {
        string? help = helpOverride ?? Help(hoverKey);
        return new UixSettingRow
        {
            Id = id,
            Kind = UixSettingKind.Slider,
            Label = T(nameKey),
            Help = help,
            Description = UixSettingsText.ShortDescription(help),
            Keywords = new[] { id },
            Advanced = advanced,
            IsEnabled = enabled,
            Int = new UixSettingValue<int>(get, set),
            Slider = spec,
        };
    }

    private static UixSettingRow Select(string id, string nameKey, string? hoverKey, IReadOnlyList<string> options, Func<int> get, Action<int> set,
        bool advanced = false, bool restart = false, bool rebuild = false, Func<int, CairoFont, CairoFont>? optionFont = null)
    {
        string? help = Help(hoverKey);
        return new UixSettingRow
        {
            Id = id,
            Kind = UixSettingKind.Select,
            Label = T(nameKey),
            Help = help,
            Description = UixSettingsText.ShortDescription(help),
            Keywords = new[] { id },
            Advanced = advanced,
            RequiresRestart = restart,
            RebuildsPage = rebuild,
            Options = options,
            OptionFont = optionFont,
            Int = new UixSettingValue<int>(get, set),
        };
    }

    private static UixSettingRow Note(string id, string text) => new() { Id = id, Kind = UixSettingKind.Info, Label = text };

    private static UixSliderSpec Spec(int min, int max, int step, Func<int, string> format, bool commit = false, int? alarm = null)
        => new(min, max, step, format, commit, alarm);

    private void ReloadShaders() => handler.ReloadShaders();

    /// <summary>Vanilla <c>SetCustomPreset</c>: any single graphics change switches the preset to "Custom".</summary>
    private static void SetCustomPreset()
    {
        GraphicsPreset? custom = GraphicsPreset.Presets.FirstOrDefault(p => p.Langcode == "preset-custom");
        if (custom is not null)
        {
            ClientSettings.GraphicsPresetId = custom.PresetId;
        }
    }

    // ---------- Graphics ----------

    private UixSettingPage Graphics()
    {
        string[] presets = GraphicsPreset.Presets.Select(p => Lang.Get(p.Langcode) ?? "").ToArray();
        int? alarm = handler.MaxViewDistanceAlarmValue;
        string viewHelp = Help(alarm.HasValue ? "setting-hover-viewdist" : "setting-hover-viewdist-singleplayer") ?? "";
        string vram = Lang.Get("vram-warning");
        var quality = new List<UixSettingRow>
        {
            Select("graphicsPreset", "setting-name-preset", null, presets, () => ClientSettings.GraphicsPresetId, OnPresetChanged),
            Slider("viewDistanceSlider", "setting-name-viewdist", null, () => ClientSettings.ViewDistance, v =>
                {
                    ClientSettings.ViewDistance = v;
                    SetCustomPreset();
                },
                Spec(32, 1536, 32, v => Lang.Get("createworld-worldheight", v), commit: true, alarm: alarm),
                helpOverride: viewHelp + "\n\n" + vram),
            Switch("smoothShadowsLever", "setting-name-smoothshadows", "setting-hover-smoothshadows", () => ClientSettings.SmoothShadows, on =>
            {
                ClientSettings.SmoothShadows = on;
                SetCustomPreset();
            }, advanced: true),
            Switch("FxaaSwitch", "setting-name-fxaa", "setting-hover-fxaa", () => ClientSettings.FXAA, on =>
            {
                ClientSettings.FXAA = on;
                ReloadShaders();
                SetCustomPreset();
            }, advanced: true),
            Switch("wavingFoliageSwitch", "setting-name-grasswaves", "setting-hover-grasswaves", () => ClientSettings.WavingFoliage, on =>
            {
                ClientSettings.WavingFoliage = on;
                ReloadShaders();
                SetCustomPreset();
            }, advanced: true),
            Switch("liquidFoamEffectSwitch", "setting-name-foamandshinyeffect", "setting-hover-foamandshinyeffect",
                () => ClientSettings.LiquidFoamAndShinyEffect, on =>
                {
                    ClientSettings.LiquidFoamAndShinyEffect = on;
                    ReloadShaders();
                    SetCustomPreset();
                }, advanced: true),
            Switch("BloomSwitch", "setting-name-bloom", "setting-hover-bloom", () => ClientSettings.Bloom, on =>
            {
                ClientSettings.Bloom = on;
                ReloadShaders();
                SetCustomPreset();
            }, advanced: true),
            Select("clouds", "setting-name-clouds", "settings-hover-clouds",
                new[] { T("settings-clouds-off"), T("settings-clouds-volumetric"), T("settings-clouds-classic") },
                () => ClientSettings.CloudRenderMode, v => ClientSettings.CloudRenderMode = v, advanced: true),
            Switch("godraySwitch", "setting-name-godrays", "setting-hover-godrays", () => ClientSettings.GodRayQuality > 0, on =>
            {
                ClientSettings.GodRayQuality = on ? 1 : 0;
                ReloadShaders();
                SetCustomPreset();
            }, advanced: true),
            // SSAO and shadows: vanilla sliders with named steps; a select reads better and writes once.
            Select("ssaoSlider", "setting-name-ssao", "setting-hover-ssao", new[] { T("Off"), T("Medium quality"), T("High quality") },
                () => ClientSettings.SSAOQuality, v =>
                {
                    ClientSettings.SSAOQuality = v;
                    if (!handler.IsIngame)
                    {
                        ScreenManager.Platform.RebuildFrameBuffers();
                        ReloadShaders();
                    }
                    SetCustomPreset();
                }, advanced: true),
            Select("shadowsSlider", "setting-name-shadows", "setting-hover-dynashade",
                new[] { T("Off"), T("Low quality"), T("Medium quality"), T("High quality"), T("Very high quality") },
                () => ClientSettings.ShadowMapQuality, v =>
                {
                    ClientSettings.ShadowMapQuality = v;
                    ScreenManager.Platform.RebuildFrameBuffers();
                    ReloadShaders();
                    SetCustomPreset();
                }, advanced: true),
            Slider("particleSlider", "setting-name-particles", "setting-hover-particles", () => ClientSettings.ParticleLevel, v =>
            {
                ClientSettings.ParticleLevel = v;
                SetCustomPreset();
            }, Spec(0, 100, 2, UixSettingsFormat.Percent), advanced: true),
            Slider("dynamicLightsSlider", "setting-name-dynalight", "setting-hover-dynalight", () => ClientSettings.MaxDynamicLights, v =>
            {
                ClientSettings.MaxDynamicLights = v;
                ReloadShaders();
                SetCustomPreset();
            }, Spec(0, 100, 1, UixSettingsFormat.Count(T("units-lightsources"), T("disabled")), commit: true), advanced: true),
            Slider("resolutionSlider", "setting-name-resolution", "setting-hover-resolution", () => (int)(ClientSettings.SSAA * 100f), v =>
            {
                ClientSettings.SSAA = v / 100f;
                ScreenManager.Platform.RebuildFrameBuffers();
                SetCustomPreset();
            }, Spec(25, 100, 25, UixSettingsFormat.Scale, commit: true), advanced: true),
        };

        var appearance = new List<UixSettingRow>
        {
            Slider("gammaSlider", "setting-name-gamma", "setting-hover-gamma", () => (int)Math.Round(ClientSettings.GammaLevel * 100f),
                v => ClientSettings.GammaLevel = v / 100f, Spec(30, 300, 5, UixSettingsFormat.Percent)),
            Switch("dynamicColorGradingSwitch", "setting-name-dynamiccolorgrading", "setting-hover-dynamiccolorgrading",
                () => ClientSettings.DynamicColorGrading, OnDynamicGradingToggled),
            Slider(ContrastId, "setting-name-contrast", "setting-hover-contrast",
                () => (int)(ScreenManager.Platform.ShaderUniforms.ExtraContrastLevel * 100f) + 100, v =>
                {
                    ClientSettings.ExtraContrastLevel = (v - 100) / 100f;
                    SetCustomPreset();
                }, Spec(100, 200, 10, UixSettingsFormat.Percent), enabled: () => !ClientSettings.DynamicColorGrading),
            Slider(SepiaId, "setting-name-sepia", "setting-hover-sepia", () => (int)(ScreenManager.Platform.ShaderUniforms.SepiaLevel * 100f),
                v => ClientSettings.SepiaLevel = v / 100f, Spec(0, 100, 5, UixSettingsFormat.Percent), enabled: () => !ClientSettings.DynamicColorGrading),
            Slider("ambientBloomSlider", "setting-name-abloom", "setting-hover-abloom", () => (int)ClientSettings.AmbientBloomLevel, v =>
            {
                ClientSettings.AmbientBloomLevel = v;
                ReloadShaders();
                SetCustomPreset();
            }, Spec(0, 100, 10, UixSettingsFormat.Percent, commit: true)),
            Slider("fovSlider", "setting-name-fov", "setting-hover-fov", () => ClientSettings.FieldOfView, v => ClientSettings.FieldOfView = v,
                Spec(20, 150, 1, UixSettingsFormat.Suffix("°"))),
        };

        var display = new List<UixSettingRow>
        {
            Select("windowModeSwitch", "setting-name-windowmode", null,
                new[] { T("windowmode-normal"), T("windowmode-fullscreen"), T("windowmode-maxborderless"), T("windowmode-fullscreen-ontop") },
                () => UixSettingsWindowMode.GetIndex?.Invoke() ?? ClientSettings.GameWindowMode,
                v => UixSettingsWindowMode.Set?.Invoke(v)),
            Slider("maxFpsSlider", "setting-name-maxfps", "setting-hover-maxfps", () => Math.Clamp(ClientSettings.MaxFPS, 15, 241),
                v => ClientSettings.MaxFPS = v, Spec(15, 241, 1, UixSettingsFormat.MaxFps(T("unlimited"))), advanced: true),
            Select("vsyncMode", "setting-name-vsync", "setting-hover-vsync", new[] { T("Off"), T("On"), T("On + Sleep") },
                () => ClientSettings.VsyncMode, v => ClientSettings.VsyncMode = v, advanced: true),
            Select("windowBorder", "setting-name-windowborder", null,
                new[] { T("windowborder-resizable"), T("windowborder-fixed"), T("windowborder-hidden") },
                () => (int)ScreenManager.Platform.WindowBorder, v =>
                {
                    ClientSettings.WindowBorder = v;
                    if (ClientSettings.GameWindowMode == 2 && v != 2)
                    {
                        ClientSettings.GameWindowMode = 0;
                    }
                }, advanced: true),
        };

        var performance = new List<UixSettingRow>
        {
            Select("optimizeRamMode", "setting-name-optimizeram", "setting-hover-optimizeram",
                new[] { T("Optimize somewhat"), T("Aggressively optimize ram") },
                () => ClientSettings.OptimizeRamMode - 1, v => ClientSettings.OptimizeRamMode = v + 1, advanced: true),
            Switch("occlusionCullingSwitch", "setting-name-occlusionculling", "setting-hover-occlusionculling",
                () => ClientSettings.Occlusionculling, on => ClientSettings.Occlusionculling = on, advanced: true),
            Slider("lodbiasfarSlider", "setting-name-lodbiasfar", "setting-hover-lodbiasfar", () => (int)(ClientSettings.LodBiasFar * 100f), v =>
            {
                ClientSettings.LodBiasFar = v / 100f;
                SetCustomPreset();
            }, Spec(35, 100, 1, UixSettingsFormat.Scale, commit: true), advanced: true),
        };

        var options = new List<UixSettingRow>
        {
            // Vanilla's "general-moreoptions" ("Show all available settings") toggle, labelled with our own shorter string.
            Switch("moreGfxOptions", "general-moreoptions", null, () => ClientSettings.ShowMoreGfxOptions,
                on => ClientSettings.ShowMoreGfxOptions = on, rebuild: true, label: L("settings-advanced", "Advanced Settings")),
        };

        return new UixSettingPage("graphics", T("setting-graphics-header"), UixIcon.Eye, "gamesettings-graphics", new[]
        {
            new UixSettingSection("", options),
            new UixSettingSection(T("setting-column-graphics"), quality),
            new UixSettingSection(T("setting-column-appear"), appearance),
            new UixSettingSection(L("settings-section-display", "Display"), display),
            new UixSettingSection(L("settings-section-performance", "Performance"), performance),
        });
    }

    private void OnPresetChanged(int index)
    {
        if (index < 0 || index >= GraphicsPreset.Presets.Count)
        {
            return;
        }
        GraphicsPreset preset = GraphicsPreset.Presets[index];
        if (preset.Langcode == "preset-custom")
        {
            return;
        }
        ShaderRegistry.SupressShaderAndBufferReloads = true;
        try
        {
            ClientSettings.GraphicsPresetId = preset.PresetId;
            ClientSettings.ViewDistance = preset.ViewDistance;
            ClientSettings.SmoothShadows = preset.SmoothLight;
            ClientSettings.FXAA = preset.FXAA;
            ClientSettings.SSAOQuality = preset.SSAO;
            ClientSettings.WavingFoliage = preset.WavingFoliage;
            ClientSettings.LiquidFoamAndShinyEffect = preset.LiquidFoamEffect;
            ClientSettings.Bloom = preset.Bloom;
            ClientSettings.GodRayQuality = preset.GodRays ? 1 : 0;
            ClientSettings.ShadowMapQuality = preset.ShadowMapQuality;
            ClientSettings.ParticleLevel = preset.ParticleLevel;
            ClientSettings.MaxDynamicLights = preset.DynamicLights;
            ClientSettings.SSAA = preset.Resolution;
            ClientSettings.LodBiasFar = preset.LodBiasFar;
        }
        finally
        {
            ShaderRegistry.SupressShaderAndBufferReloads = false;
        }
        ScreenManager.Platform.RebuildFrameBuffers();
        ReloadShaders();
    }

    private static void OnDynamicGradingToggled(bool on)
    {
        ClientSettings.DynamicColorGrading = on;
        if (!on)
        {
            ScreenManager.Platform.ShaderUniforms.SepiaLevel = ClientSettings.SepiaLevel;
            ScreenManager.Platform.ShaderUniforms.ExtraContrastLevel = ClientSettings.ExtraContrastLevel;
        }
    }

    // ---------- Mouse ----------

    private UixSettingPage Mouse()
    {
        var mouse = new List<UixSettingRow>
        {
            Slider("mouseSensivitySlider", "setting-name-mousesensivity", null, () => ClientSettings.MouseSensivity,
                v => ClientSettings.MouseSensivity = v, Spec(1, 200, 5, UixSettingsFormat.Percent)),
            Slider("mouseSmoothingSlider", "setting-name-mousesmoothing", null, () => 100 - ClientSettings.MouseSmoothing,
                v => ClientSettings.MouseSmoothing = 100 - v, Spec(0, 95, 5, UixSettingsFormat.Percent)),
            Slider("mouseWheelSensivitySlider", "setting-name-mousewheelsensivity", null, () => (int)(ClientSettings.MouseWheelSensivity * 10f),
                v => ClientSettings.MouseWheelSensivity = v / 10f, Spec(1, 100, 1, UixSettingsFormat.Multiplier(10f))),
            Switch("directMouseModeSwitch", "setting-name-directmousemode", "setting-hover-directmousemode", () => ClientSettings.DirectMouseMode, on =>
            {
                ClientSettings.DirectMouseMode = on;
                ScreenManager.Platform.SetDirectMouseMode(on);
            }),
            Switch("invertYAxisSwitch", "setting-name-invertyaxis", null, () => ClientSettings.InvertMouseYAxis, on => ClientSettings.InvertMouseYAxis = on),
            Select("itemCollectionMode", "setting-name-itemCollectMode", null, new[] { T("Always collect items"), T("Only collect items when sneaking") },
                () => ClientSettings.ItemCollectMode, v => ClientSettings.ItemCollectMode = v),
        };
        var controls = new List<UixSettingRow> { Note("mousecontrols-note", Help("hover-mousecontrols") ?? "") };
        controls.AddRange(UixHotkeyGrouping.MouseControls(HotkeyEntries()).Select(HotkeyRow));
        if (!handler.IsIngame)
        {
            // Vanilla (onMainscreen): mouse button bindings do nothing on the main menu.
            controls.Add(Note("mousecontrols-mainmenuwarning", UixSettingsText.StripVtml(T("mousecontrols-mainmenuwarning"))));
        }
        return new UixSettingPage("mouse", T("setting-mouse-header"), UixIcon.MousePointer, "gamesettings-mouse", new[]
        {
            new UixSettingSection(T("setting-mouse-header"), mouse),
            new UixSettingSection(T("mousecontrols"), controls),
        });
    }

    // ---------- Controls ----------

    private static IReadOnlyList<UixHotkeyEntry> HotkeyEntries()
    {
        HotkeyManager? manager = ScreenManager.hotkeyManager;
        if (manager is null)
        {
            return Array.Empty<UixHotkeyEntry>();
        }
        return manager.HotKeys.Select(kv => new UixHotkeyEntry(kv.Key, kv.Value.Name ?? kv.Key, kv.Value.KeyCombinationType,
            kv.Value.CurrentMapping?.ToString() ?? "?")).ToArray();
    }

    private UixSettingRow HotkeyRow(UixHotkeyListItem item)
    {
        string code = item.Entry.Code;
        string? conflict = item.HasConflict
            ? string.Join("", item.ConflictsWith.Select(n => Lang.Get("keybind-conflict-sameas", n))).Trim()
            : null;
        return new UixSettingRow
        {
            Id = "hotkey-" + code,
            Kind = UixSettingKind.Hotkey,
            Label = item.Entry.Name,
            Description = conflict,
            Conflict = conflict,
            Keywords = new[] { code },
            HotkeyCode = code,
            HotkeyText = () => HotkeyText(code) ?? "?",
            OnHotkeyCaptured = comb => ApplyHotkey(code, comb),
            RebuildsPage = true,
        };
    }

    /// <summary>Vanilla <c>CompletedCapture</c>: store the binding, mirror Sneak / Sprint to the click modifiers while locked.</summary>
    private void ApplyHotkey(string code, KeyCombination comb)
    {
        HotkeyManager manager = ScreenManager.hotkeyManager;
        HotKey clone = manager.HotKeys[code].Clone();
        clone.CurrentMapping = comb;
        manager.HotKeys[code] = clone;
        ClientSettings.Inst.SetKeyMapping(code, comb);
        bool changed = false;
        if (code == "sneak" && !ClientSettings.SeparateCtrl)
        {
            manager.HotKeys["shift"].CurrentMapping = comb;
            changed = true;
        }
        if (code == "sprint" && !ClientSettings.SeparateCtrl)
        {
            manager.HotKeys["ctrl"].CurrentMapping = comb;
            changed = true;
        }
        if (code is "shift" or "ctrl" or "primarymouse" or "secondarymouse" or "toolmodeselect")
        {
            changed = true;
        }
        if (changed)
        {
            HotkeysChanged();
        }
    }

    private void HotkeysChanged() => (capi.Event as ClientEventAPI)?.TriggerHotkeysChanged();

    private UixSettingPage Controls()
    {
        var options = new List<UixSettingRow>
        {
            Switch("separateCtrl", "setting-name-noseparatectrlkeys", "setting-hover-noseparatectrlkeys", () => !ClientSettings.SeparateCtrl,
                OnSeparateCtrl, rebuild: true),
            new()
            {
                Id = "resetControls",
                Kind = UixSettingKind.Button,
                Label = T("setting-name-setdefault"),
                Description = T("Really reset key controls to default settings?"),
                ButtonText = T("setting-name-setdefault"),
                Danger = true,
                Keywords = new[] { "reset", "default" },
                OnClick = () => window.Confirm(T("Please Confirm"), T("Really reset key controls to default settings?"), T("Confirm"), danger: true,
                    ResetControls),
            },
        };
        if (handler.IsIngame)
        {
            options.Add(new UixSettingRow
            {
                Id = "macroEditor",
                Kind = UixSettingKind.Button,
                Label = T("setting-name-macroeditor"),
                Description = HotkeyText("macroeditor") is { } k ? k : null,
                ButtonText = T("setting-name-macroeditor"),
                Keywords = new[] { "macro" },
                OnClick = () => handler.OnMacroEditor(),
            });
        }
        var sections = new List<UixSettingSection> { new(T("keycontrols"), options) };
        foreach (UixHotkeyGroup group in UixHotkeyGrouping.KeyGroups(HotkeyEntries(), ClientSettings.SeparateCtrl, k => Lang.Get(k)))
        {
            sections.Add(new UixSettingSection(group.Title, group.Items.Select(HotkeyRow).ToArray()));
        }
        return new UixSettingPage("controls", T("setting-controls-header"), UixIcon.Settings, "gamesettings-controls", sections);
    }

    /// <summary>Vanilla <c>onSeparateCtrl</c> (the switch shows "locked", i.e. NOT SeparateCtrl).</summary>
    private static void OnSeparateCtrl(bool locked)
    {
        ClientSettings.SeparateCtrl = !locked;
        HotkeyManager manager = ScreenManager.hotkeyManager;
        if (locked)
        {
            HotKey shift = manager.HotKeys["shift"];
            shift.CurrentMapping = manager.HotKeys["sneak"].CurrentMapping;
            ClientSettings.Inst.SetKeyMapping("shift", shift.CurrentMapping);
            HotKey ctrl = manager.HotKeys["ctrl"];
            ctrl.CurrentMapping = manager.HotKeys["sprint"].CurrentMapping;
            ClientSettings.Inst.SetKeyMapping("ctrl", ctrl.CurrentMapping);
        }
        else
        {
            HotKey shift = manager.HotKeys["shift"];
            shift.CurrentMapping = new KeyCombination { KeyCode = 1 };
            ClientSettings.Inst.SetKeyMapping("shift", shift.CurrentMapping);
            HotKey ctrl = manager.HotKeys["ctrl"];
            ctrl.CurrentMapping = new KeyCombination { KeyCode = 3 };
            ClientSettings.Inst.SetKeyMapping("ctrl", ctrl.CurrentMapping);
        }
    }

    /// <summary>Vanilla <c>OnConfirmReset</c> (with <c>HotkeyManager.ResetKeyMapping</c>, internal, inlined).</summary>
    private static void ResetControls()
    {
        ClientSettings.KeyMapping.Clear();
        foreach (HotKey hotkey in ScreenManager.hotkeyManager.HotKeys.Values)
        {
            hotkey.CurrentMapping = hotkey.DefaultMapping.Clone();
            ClientSettings.Inst.SetKeyMapping(hotkey.Code, hotkey.CurrentMapping);
        }
    }

    // ---------- Accessibility ----------

    private UixSettingPage Accessibility()
    {
        var rows = new List<UixSettingRow>
        {
            Note("accessibility-notes", T("setting-accessibility-notes")),
            Switch("toggleSprint", "setting-name-togglesprint", "setting-hover-togglesprint", () => ClientSettings.ToggleSprint,
                on => ClientSettings.ToggleSprint = on),
            Switch("viewBobbingSwitch", "setting-name-bobblehead", "setting-hover-bobblehead", () => ClientSettings.ViewBobbing,
                on => ClientSettings.ViewBobbing = on),
            Slider("cameraShakeSlider", "setting-name-camerashake", "setting-hover-camerashake", () => (int)(ClientSettings.CameraShakeStrength * 100f),
                v => ClientSettings.CameraShakeStrength = v / 100f, Spec(0, 100, 1, UixSettingsFormat.Percent)),
            Slider("wireframethicknessSlider", "setting-name-wireframethickness", "setting-hover-wireframethickness",
                () => (int)(ClientSettings.Wireframethickness * 2f), v => ClientSettings.Wireframethickness = v / 2f,
                Spec(1, 16, 1, UixSettingsFormat.Multiplier(2f))),
            Select("wireframecolorsDropdown", "setting-name-wireframecolors", "setting-hover-wireframecolors",
                new[] { T("Preset 1"), T("Preset 2"), T("Preset 3") }, () => ClientSettings.guiColorsPreset - 1, v =>
                {
                    ClientSettings.guiColorsPreset = v + 1;
                    capi.ColorPreset?.OnUpdateSetting();
                }),
            Slider("instabilityWavingStrengthSlider", "setting-name-instabilityWavingStrength", "setting-hover-instabilityWavingStrength",
                () => (int)(ClientSettings.InstabilityWavingStrength * 100f), v => ClientSettings.InstabilityWavingStrength = v / 100f,
                Spec(0, 150, 1, UixSettingsFormat.Percent)),
        };
        return new UixSettingPage("accessibility", T("setting-accessibility-header"), UixIcon.User, "gamesettings-accessibility",
            new[] { new UixSettingSection(T("setting-accessibility-header"), rows) });
    }

    // ---------- Sound ----------

    private UixSettingPage Sound()
    {
        static UixSliderSpec Level() => Spec(0, 100, 1, UixSettingsFormat.Percent);
        string?[] devices = new string?[] { null }.Concat(ScreenManager.Platform.AvailableAudioDevices).ToArray();
        string[] deviceNames = new[] { L("settings-audiodevice-default", "Default") }.Concat(ScreenManager.Platform.AvailableAudioDevices).ToArray();
        var levels = new List<UixSettingRow>
        {
            Slider("mastersoundLevel", "setting-name-mastersoundlevel", null, () => ClientSettings.MasterSoundLevel, v => ClientSettings.MasterSoundLevel = v, Level()),
            Slider("soundLevel", "setting-name-soundlevel", null, () => ClientSettings.SoundLevel, v => ClientSettings.SoundLevel = v, Level()),
            Slider("entitySoundLevel", "setting-name-entitysoundlevel", null, () => ClientSettings.EntitySoundLevel, v => ClientSettings.EntitySoundLevel = v, Level()),
            Slider("ambientSoundLevel", "setting-name-ambientsoundlevel", null, () => ClientSettings.AmbientSoundLevel, v => ClientSettings.AmbientSoundLevel = v, Level()),
            Slider("weatherSoundLevel", "setting-name-weathersoundlevel", null, () => ClientSettings.WeatherSoundLevel, v => ClientSettings.WeatherSoundLevel = v, Level()),
            Slider("musicLevel", "setting-name-musiclevel", null, () => ClientSettings.MusicLevel, v => ClientSettings.MusicLevel = v, Level()),
            Select("musicFrequency", "setting-name-musicfrequency", null,
                new[] { T("setting-musicfrequency-low"), T("setting-musicfrequency-medium"), T("setting-musicfrequency-often"), T("setting-musicfrequency-veryoften") },
                () => ClientSettings.MusicFrequency, v => ClientSettings.MusicFrequency = v),
        };
        var output = new List<UixSettingRow>
        {
            Switch("hrtfmode", "setting-name-hrtfmode", "setting-hover-hrtfmode", () => ClientSettings.UseHRTFAudio, on => ClientSettings.UseHRTFAudio = on),
            Select("audiooutputdevice", "setting-name-audiooutputdevice", null, deviceNames,
                () => Math.Max(0, Array.IndexOf(devices, ClientSettings.AudioDevice)), v => ClientSettings.AudioDevice = devices[Math.Clamp(v, 0, devices.Length - 1)]),
        };
        return new UixSettingPage("sounds", T("setting-sound-header"), UixIcon.Bell, "gamesettings-soundoptions", new[]
        {
            new UixSettingSection(T("setting-sound-header"), levels),
            new UixSettingSection(L("settings-section-output", "Output"), output),
        });
    }

    // ---------- Interface ----------

    private UixSettingPage Interface()
    {
        GuiCompositeSettings.getLanguages(out string[] codes, out string[] names);
        // Each language's own name in a font that can draw it. Asked for the selected row when the page is built and for the others when the
        // list is opened (UixSelect), so a language font loads then, once.
        CairoFont LanguageFace(int index, CairoFont font)
        {
            if (index < 0 || index >= codes.Length || UixRuntime.Current?.Theme.Typography is not { } typography)
            {
                return font;
            }
            return UixFonts.WithFamily(font, typography, ThemeHost.FontForText(capi.Logger, codes[index], names[index], typography));
        }
        int guiMax = ScreenManager.Platform.ScreenSize.Width > 3000 ? 24 : 16;
        var general = new List<UixSettingRow>
        {
            Slider("guiScaleSlider", "setting-name-guiscale", "setting-hover-guiscale", () => (int)(8f * ClientSettings.GUIScale),
                v => ClientSettings.GUIScale = v / 8f, Spec(4, guiMax, 1, UixSettingsFormat.GuiScale, commit: true)),
            Select(LanguageId, "setting-name-language", "setting-hover-language", names, () => Array.IndexOf(codes, ClientSettings.Language),
                v =>
                {
                    if (v >= 0 && v < codes.Length)
                    {
                        OnLanguageChanged(codes[v]);
                    }
                }, restart: true, optionFont: LanguageFace),
        };
        if (window.StartupLanguage != "en")
        {
            general.Add(Note("lang-communitycreated", UixSettingsText.StripVtml(Lang.Get("setting-notice-lang-communitycreated"))));
        }
        var chat = new List<UixSettingRow>
        {
            Switch("autoChatSwitch", "setting-name-autochat", "setting-hover-autochat", () => ClientSettings.AutoChat, on => ClientSettings.AutoChat = on),
            Switch("autoChatOpenSelectedSwitch", "setting-name-autochat-selected", "setting-hover-autochat-selected", () => ClientSettings.AutoChatOpenSelected,
                on => ClientSettings.AutoChatOpenSelected = on),
        };
        var hud = new List<UixSettingRow>
        {
            Switch("blockinfohudSwitch", "setting-name-blockinfohud", "setting-hover-blockinfohud", () => ClientSettings.ShowBlockInfoHud,
                on => ClientSettings.ShowBlockInfoHud = on, suffix: Reminder("blockinfohud")),
            Switch("blockinteractioninfohudSwitch", "setting-name-blockinteractioninfohud", "setting-hover-blockinteractioninfohud",
                () => ClientSettings.ShowBlockInteractionHelp, on => ClientSettings.ShowBlockInteractionHelp = on, suffix: Reminder("blockinteractionhelp")),
            Switch("coordinatehudSwitch", "setting-name-coordinatehud", "setting-hover-coordinatehud", () => ClientSettings.ShowCoordinateHud,
                on => ClientSettings.ShowCoordinateHud = on, suffix: Reminder("coordinateshud")),
        };
        // Vanilla: the minimap switch only when the world allows the map; always on the main menu (MainMenuAPI.World throws).
        if (!handler.IsIngame || (capi.World?.Config?.GetBool("allowMap", true) ?? true))
        {
            hud.Add(Switch("minimaphudSwitch", "setting-name-minimaphud", "setting-hover-minimaphud", () => capi.Settings.Bool["showMinimapHud"],
                on => capi.Settings.Bool["showMinimapHud"] = on, suffix: Reminder("worldmaphud")));
        }
        var firstPerson = new List<UixSettingRow>
        {
            Switch("immersiveMouseModeSwitch", "setting-name-immersivemousemode", "setting-hover-immersivemousemode", () => ClientSettings.ImmersiveMouseMode,
                on => ClientSettings.ImmersiveMouseMode = on),
            Switch("immersiveFpModeSwitch", "setting-name-immersivefpmode", "setting-hover-immersivefpmode", () => ClientSettings.ImmersiveFpMode,
                on => ClientSettings.ImmersiveFpMode = on),
            Slider("fpmodeYOffsetSlider", "setting-name-fpmodeyoffset", "setting-hover-fpmodeyoffset", () => (int)(ClientSettings.FpHandsYOffset * 100f),
                v => ClientSettings.FpHandsYOffset = v / 100f, Spec(-100, 10, 1, UixSettingsFormat.Plain)),
            Slider("fpmodefovSlider", "setting-name-fpmodefov", "setting-hover-fpmodefov", () => ClientSettings.FpHandsFoV,
                v => ClientSettings.FpHandsFoV = v, Spec(70, 90, 1, UixSettingsFormat.Suffix("°"))),
        };
        var developer = new List<UixSettingRow>
        {
            Switch("developerSwitch", "setting-name-developermode", "setting-hover-developermode", () => ClientSettings.DeveloperMode,
                OnDeveloperModeChanged, rebuild: true),
        };
        var sections = new List<UixSettingSection> { new(T("setting-interface-header"), general) };
        if (ThemeRow() is { } themeRow)
        {
            var betterUix = new List<UixSettingRow> { themeRow };
            betterUix.AddRange(FontRows());
            sections.Add(new UixSettingSection(L("settings-section-betteruix", "BetterUIX"), betterUix));
        }
        sections.AddRange(new[]
        {
            new UixSettingSection(L("settings-section-chat", "Chat"), chat),
            new UixSettingSection(T("In-game Help and Overlays"), hud),
            new UixSettingSection(L("settings-section-firstperson", "First person"), firstPerson),
            new UixSettingSection(T("setting-dev-header"), developer),
        });
        return new UixSettingPage("interface", T("setting-interface-header"), UixIcon.PanelTop, "gamesettings-interfaceoptions", sections);
    }

    /// <summary>
    /// BetterUIX theme preset (by display name): applied live and saved to <c>ModConfig/betteruix-theme.json</c>
    /// (<see cref="ThemeHost.SelectAndSave"/>). The switch runs on the next tick (theme-change handlers recompose open dialogs,
    /// this window included, via its ticker); until then the select keeps showing the choice. On the main menu (no in-game
    /// <see cref="ThemeHost.Current"/>) it goes through the menu's theme host (<see cref="MainMenu.MainMenuUi.SelectThemePreset"/>, which
    /// syncs the menu runtime) and rebuilds the menu's sidebar; this window follows through its ticker.
    /// </summary>
    private UixSettingRow? ThemeRow()
    {
        bool menu = !handler.IsIngame;
        if (menu ? MainMenu.MainMenuUi.Preset is null : ThemeHost.Current is null)
        {
            return null;
        }
        IReadOnlyList<UixThemePreset> presets = UixThemePresets.All;
        int? pending = null;
        string? help = OwnHelp("setting-hover-theme");
        var value = new UixSettingValue<int>(
            () => pending ?? Math.Max(0, UixThemePresets.IndexOf(menu ? MainMenu.MainMenuUi.Preset?.Id : ThemeHost.Current?.Preset.Id)),
            v =>
            {
                if (v < 0 || v >= presets.Count)
                {
                    return;
                }
                pending = v;
                string id = presets[v].Id;
                capi.Event.EnqueueMainThreadTask(() =>
                {
                    try
                    {
                        if (menu)
                        {
                            MainMenu.MainMenuUi.SelectThemePreset(id, "main menu settings");
                            MainMenu.MainMenuHost.Recompose();
                        }
                        else
                        {
                            ThemeHost.Current?.SelectAndSave(id, "settings window");
                        }
                    }
                    catch (Exception ex)
                    {
                        capi.Logger.Error("[BetterUIX] Switching the theme preset to '{0}' failed: {1}", id, ex);
                    }
                }, "betteruix-settings-theme");
            });
        return new UixSettingRow
        {
            Id = ThemeId,
            Kind = UixSettingKind.Select,
            Label = L("setting-name-theme", "Theme"),
            Help = help,
            Description = UixSettingsText.ShortDescription(help),
            Keywords = new[] { ThemeId, "theme", "preset", "betteruix" }.Concat(UixThemePresets.Ids).ToArray(),
            Options = presets.Select(PresetLabel).ToArray(),
            Int = value,
        };
    }

    /// <summary>A theme preset's shown name: the default one is translated, the others are proper names.</summary>
    internal static string PresetLabel(UixThemePreset preset)
        => preset.Id == UixThemePresets.DefaultId ? L("setting-theme-default", preset.Label) : preset.Label;

    /// <summary>
    /// The UI font weight (Alegreya Sans Thin .. Black) and italic rows under the Theme row: saved to betteruix-vanilla.json
    /// (<see cref="VanillaUiConfig.SaveFontChoice"/>) and applied live on the next tick, in game and on the main menu alike
    /// (<see cref="UiFontLive.Apply"/>: the theme host's theme and the font plan, then every BetterUIX view and vanilla composer that baked
    /// text redraws, this window included through its theme check). Disabled, with a note, while another font replaces the theme's (a CJK /
    /// Thai / Arabic language or a font the player set, <see cref="ThemeHost.FontPlan"/>), the theme's font is not Alegreya Sans, or the font patch could not be installed.
    /// </summary>
    private IEnumerable<UixSettingRow> FontRows()
    {
        bool menu = !handler.IsIngame;
        ThemeHost? host = menu ? MainMenu.MainMenuHost.ActiveThemeHost : ThemeHost.Current;
        if (!menu && host is null)
        {
            yield break;
        }
        // Reading the theme computes the host's font state (FontPlan, FontWeightApplies).
        _ = host?.Theme;
        bool otherFont = host?.FontPlan.ReplacesThemeFont
            ?? UixUiFontWeights.KeepsVanillaFont(Lang.CurrentLocale, UixGuiStyleWriter.VanillaStandardFontName ?? GuiStyle.StandardFontName,
                ClientSettings.DefaultFontName);
        bool patchMissing = !otherFont && host is { FontPatchUnavailable: true };
        bool otherFamily = !otherFont && !patchMissing && host is { FontWeightApplies: false };
        bool enabled = !otherFont && !otherFamily;
        IReadOnlyList<UixUiFontWeight> weights = UixUiFontWeights.All;
        int? pendingWeight = null;
        bool? pendingItalic = null;
        UixUiFontWeight CurrentWeight() => ThemeHost.ChosenFontWeight;
        bool CurrentItalic() => ThemeHost.ChosenFontItalic;

        void Apply(UixUiFontWeight weight, bool italic)
        {
            capi.Event.EnqueueMainThreadTask(() =>
            {
                try
                {
                    VanillaUiConfig.SaveFontChoice(capi.Logger, weight, italic);
                    UiFontLive.Apply(capi, capi.Logger, weight, italic, menu);
                }
                catch (Exception ex)
                {
                    capi.Logger.Error("[BetterUIX] Changing the UI font to {0}{1} failed: {2}", UixUiFontWeights.Name(weight), italic ? " italic" : "", ex);
                }
                finally
                {
                    pendingWeight = null;
                    pendingItalic = null;
                }
            }, "betteruix-settings-font");
        }

        // Each option is a fixed preview of its own cut, upright, whatever the chosen weight and italic toggle (PreviewFaceOf, exempt from
        // the remap through FontWeightPatch.MarkFixed). Only while the picker is enabled: a language's or the player's font or another
        // theme family keeps the list's font. A family Cairo does not resolve keeps it too (checked once per family per page build, at
        // compose on the main thread).
        var resolvedFamilies = new Dictionary<string, bool>(StringComparer.Ordinal);
        CairoFont OptionFace(int index, CairoFont font)
        {
            if (index < 0 || index >= weights.Count)
            {
                return font;
            }
            UixToyFace face = UixUiFontWeights.PreviewFaceOf(weights[index]);
            if (!resolvedFamilies.TryGetValue(face.Family, out bool resolves))
            {
                try
                {
                    resolves = Fonts.FontRegistrar.CairoResolvesFamily(face.Family);
                }
                catch (Exception)
                {
                    resolves = false;
                }
                resolvedFamilies[face.Family] = resolves;
            }
            if (!resolves)
            {
                return font;
            }
            return FontWeightPatch.MarkFixed(font.WithFont(face.Family)
                .WithWeight(face.Bold ? Cairo.FontWeight.Bold : Cairo.FontWeight.Normal)
                .WithSlant(Cairo.FontSlant.Normal));
        }

        string? weightHelp = OwnHelp("setting-hover-fontweight");
        yield return new UixSettingRow
        {
            Id = FontWeightId,
            Kind = UixSettingKind.Select,
            Label = L("setting-name-fontweight", "Font weight"),
            Help = weightHelp,
            Description = UixSettingsText.ShortDescription(weightHelp),
            Keywords = new[] { FontWeightId, "font", "weight", "bold", "light", "thin", "alegreya", "betteruix" },
            Options = weights.Select(w => L("setting-fontweight-" + UixUiFontWeights.Name(w).ToLowerInvariant(), UixUiFontWeights.Name(w))).ToArray(),
            OptionFont = enabled ? OptionFace : null,
            IsEnabled = () => enabled,
            Int = new UixSettingValue<int>(
                () => pendingWeight ?? Math.Max(0, IndexOf(weights, CurrentWeight())),
                v =>
                {
                    if (!enabled || v < 0 || v >= weights.Count)
                    {
                        return;
                    }
                    pendingWeight = v;
                    Apply(weights[v], pendingItalic ?? CurrentItalic());
                }),
        };
        string? italicHelp = OwnHelp("setting-hover-fontitalic");
        yield return new UixSettingRow
        {
            Id = FontItalicId,
            Kind = UixSettingKind.Switch,
            Label = L("setting-name-fontitalic", "Italic"),
            Help = italicHelp,
            Description = UixSettingsText.ShortDescription(italicHelp),
            Keywords = new[] { FontItalicId, "font", "italic", "slant", "alegreya", "betteruix" },
            IsEnabled = () => enabled,
            Bool = new UixSettingValue<bool>(
                () => pendingItalic ?? CurrentItalic(),
                on =>
                {
                    if (!enabled)
                    {
                        return;
                    }
                    pendingItalic = on;
                    Apply(pendingWeight is { } w ? weights[w] : CurrentWeight(), on);
                }),
        };
        if (host?.FontPlan.Source == UixLanguageFontSource.Player)
        {
            yield return Note("betteruixFontNote", L("setting-note-fontweight-custom",
                "The game's settings name a font of your own, so BetterUIX keeps it and the font weight cannot be changed."));
        }
        else if (otherFont)
        {
            yield return Note("betteruixFontNote", L("setting-note-fontweight-language",
                "Your language uses its own font, which has no other weights to choose from, so the font weight cannot be changed."));
        }
        else if (otherFamily)
        {
            yield return Note("betteruixFontNote", L("setting-note-fontweight-family",
                "The theme sets a font other than Alegreya Sans, so the font weight cannot be changed."));
        }
        else if (patchMissing)
        {
            yield return Note("betteruixFontNote", L("setting-note-fontweight-unavailable",
                "The font weight could not be applied in this game version (see the client log); the UI keeps Regular."));
        }
    }

    private static int IndexOf(IReadOnlyList<UixUiFontWeight> weights, UixUiFontWeight weight)
    {
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] == weight)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Vanilla <c>onLanguageChanged</c>: language, CJK / Thai / Arabic fonts, forced save; the restart banner instead of the rich text.</summary>
    private void OnLanguageChanged(string lang)
    {
        bool save = lang != ClientSettings.Language;
        ClientSettings.Language = lang;
        window.Restart.Changed(LanguageId, Lang.Get("setting-name-language"), lang);
        window.LanguageFontNotice = null;
        bool cjk = lang.StartsWith("zh-", StringComparison.Ordinal) || lang is "ar" or "ja" or "ko" or "th";
        if (cjk)
        {
            if (RuntimeEnv.OS != OS.Windows)
            {
                if (lang != window.StartupLanguage && ClientSettings.DefaultFontName == "sans-serif")
                {
                    ClientSettings.DecorativeFontName = "sans-serif";
                    window.LanguageFontNotice = UixSettingsText.StripVtml(Lang.GetL(window.StartupLanguage, "setting-notice-lang-nonwindowsfonts"));
                }
            }
            else
            {
                switch (lang)
                {
                    case "ko":
                        SetFonts("Malgun Gothic", "Malgun Gothic");
                        break;
                    case "th":
                        SetFonts("Leelawadee UI Semilight", "Leelawadee UI");
                        break;
                    case "ja":
                        SetFonts("meiryo", "meiryo");
                        break;
                    case "zh-cn":
                        SetFonts("Microsoft YaHei Light", "Microsoft YaHei");
                        break;
                    case "zh-tw":
                        SetFonts("Microsoft JhengHei UI Light", "Microsoft JhengHei UI");
                        break;
                    default:
                        ClientSettings.DecorativeFontName = "sans-serif";
                        break;
                }
                save = true;
            }
        }
        else
        {
            string font = ClientSettings.DefaultFontName;
            if (font is "meiryo" or "Malgun Gothic" or "Leelawadee UI Semilight" or "Microsoft YaHei Light" or "Microsoft JhengHei UI Light")
            {
                ClientSettings.DefaultFontName = "sans-serif";
                save = true;
            }
            if (ClientSettings.DefaultFontName == "sans-serif")
            {
                ClientSettings.DecorativeFontName = "Lora";
                save = true;
            }
        }
        if (save)
        {
            ClientSettings.Inst.Save(force: true);
        }
    }

    private static void SetFonts(string baseFont, string decorativeFont)
    {
        ClientSettings.DefaultFontName = baseFont;
        ClientSettings.DecorativeFontName = decorativeFont;
    }

    /// <summary>Vanilla <c>onDeveloperModeChanged</c>: off resets the developer switches; on asks first (confirm page → modal).</summary>
    private void OnDeveloperModeChanged(bool on)
    {
        if (!on)
        {
            ClientSettings.DeveloperMode = false;
            ClientSettings.StartupErrorDialog = false;
            ClientSettings.ExtendedDebugInfo = false;
            ClientSettings.GlDebugMode = false;
            ClientSettings.GlErrorChecking = false;
            RuntimeEnv.DebugTextureDispose = false;
            RuntimeEnv.DebugVAODispose = false;
            RuntimeEnv.DebugSoundDispose = false;
            return;
        }
        window.Confirm(T("Please Confirm"), T("confirmEnableDevMode"), T("Confirm"), danger: false, () =>
        {
            ClientSettings.DeveloperMode = true;
            window.ShowPage("developer");
        });
    }

    // ---------- Developer ----------

    private UixSettingPage Developer()
    {
        var rows = new List<UixSettingRow>
        {
            Switch(ErrorReporterId, "setting-name-errorreporter", "setting-hover-errorreporter", () => ClientSettings.StartupErrorDialog, on =>
            {
                ClientSettings.StartupErrorDialog = on;
                window.Restart.Changed(ErrorReporterId, T("setting-name-errorreporter"), on.ToString());
            }, restart: true),
            Switch("extDbgInfoSwitch", "setting-name-extdebuginfo", "setting-hover-extdebuginfo", () => ClientSettings.ExtendedDebugInfo,
                on => ClientSettings.ExtendedDebugInfo = on),
            Switch("openglDebugSwitch", "setting-name-opengldebug", "setting-hover-opengldebug", () => ClientSettings.GlDebugMode, on =>
            {
                ClientSettings.GlDebugMode = on;
                ScreenManager.Platform.GlDebugMode = on;
            }),
            Switch("openglErrorCheckingSwitch", "setting-name-openglerrorchecking", "setting-hover-openglerrorchecking", () => ClientSettings.GlErrorChecking, on =>
            {
                ClientSettings.GlErrorChecking = on;
                ScreenManager.Platform.GlErrorChecking = on;
            }),
            Switch("debugTextureDisposeSwitch", "setting-name-debugtexturedispose", "setting-hover-debugtexturedispose", () => RuntimeEnv.DebugTextureDispose,
                on => RuntimeEnv.DebugTextureDispose = on),
            Switch("debugVaoDisposeSwitch", "setting-name-debugvaodispose", "setting-hover-debugvaodispose", () => RuntimeEnv.DebugVAODispose,
                on => RuntimeEnv.DebugVAODispose = on),
            Switch("debugSoundDisposeSwitch", "setting-name-debugsounddispose", "setting-hover-debugsounddispose", () => RuntimeEnv.DebugSoundDispose,
                on => RuntimeEnv.DebugSoundDispose = on),
            Switch(FasterStartupId, "setting-name-fasterstartup", "setting-hover-fasterstartup", () => ClientSettings.OffThreadMipMapCreation, on =>
            {
                ClientSettings.OffThreadMipMapCreation = on;
                window.Restart.Changed(FasterStartupId, T("setting-name-fasterstartup"), on.ToString());
            }, restart: true),
        };
        window.Restart.Baseline(ErrorReporterId, T("setting-name-errorreporter"), ClientSettings.StartupErrorDialog.ToString());
        window.Restart.Baseline(FasterStartupId, T("setting-name-fasterstartup"), ClientSettings.OffThreadMipMapCreation.ToString());
        return new UixSettingPage("developer", T("setting-dev-header"), UixIcon.Hammer, "gamesettings-developeroptions",
            new[] { new UixSettingSection(T("setting-dev-header"), rows) });
    }
}
