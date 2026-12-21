using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The settings window section of the Interfaces view: the in-game settings window (<see cref="UixSettingsWindowLayout"/>) composed by
/// the REAL panel code (<see cref="UixSettingsPanel"/>) from a sample model whose values live only in the preview (nothing is
/// written to the game's settings): the graphics page with the restart banner, and the controls page with real
/// <see cref="UixHotkeyInput"/>s (click one and press keys; Escape cancels; one row shows a conflict). Mirrors the playground's
/// settings section.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>The preview's "screen" height: the window comes out at 440 (the in-game window is up to 600 high).</summary>
    private const float SettingsPreviewScreenHeight = 480f;

    private static double ComposeSettingsSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Settings window (UixSettingsWindowLayout / UixHotkeyInput)", 0, y, width);
        y = t.Hint(composer, "In-game settings (escape menu → Settings): search across all pages, page list, Back; rows with label, short description (hover the label for the full help) and the control on the right; a restart banner when a restart-only setting changed; confirms open as modals. The main-menu settings stay vanilla.", 0, y, width);
        y = t.Hint(composer, "Preview only: values change here but are not written to the game. Key fields capture for real (click, press a combination; Escape cancels).", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        IReadOnlyList<UixSettingPage> pages = SamplePages(context);
        // The page list column grows to the titles measured at the drawn font, like the real window (UixSettingsPanel.NavPreferredWidth).
        float screenWidth = (float)width + 2f * UixSettingsWindowLayout.ScreenMargin;
        float navPreferred = UixSettingsPanel.NavPreferredWidth(UixSettingsPanel.NavItems(pages),
            UixSettingsWindowLayout.Compute(screenWidth, SettingsPreviewScreenHeight).Nav, context.Theme);
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(screenWidth, SettingsPreviewScreenHeight, navPreferred);
        ComposeSettingsPreview(composer, context, row, g, pages, 0, "Settings: graphics page (restart banner)",
            "Please restart the game for changes to take effect.", "Changed: Language", "-preview-graphics");
        ComposeSettingsPreview(composer, context, row, g, pages, 2, "Settings: controls page (key capture, one conflict)", null, null, "-preview-controls");
        return row.End();
    }

    private static void ComposeSettingsPreview(GuiComposer composer, ShowcaseViewContext context, Flow row, UixSettingsWindowGeometry g,
        IReadOnlyList<UixSettingPage> pages, int page, string caption, string? bannerTitle, string? bannerBody, string keySuffix)
    {
        (double x, double y) = row.Place(caption, g.Width, g.Height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, g.Height),
            Lang.Get("mainmenu-settings"), g.Width, g.Height, Array.Empty<PreviewPart>(), context.ReportClick));
        var state = new UixSettingsPanelState
        {
            Pages = pages,
            PageIndex = page,
            ShowAdvanced = true,
            BannerTitle = bannerTitle is null ? null : new UixTextBlock(bannerTitle),
            BannerBody = bannerBody is null ? Array.Empty<UixTextBlock>() : new[] { new UixTextBlock(bannerBody) },
            SearchPlaceholder = Lang.Get("Search..."),
            BackText = Lang.Get("general-back"),
        };
        var callbacks = new UixSettingsPanelCallbacks
        {
            SelectPage = i => context.ReportClick($"Settings: page {pages[i].Title} (preview only)"),
            SearchChanged = q => context.ReportClick($"Settings: search \"{q}\" (in game the rows of every page are filtered)"),
            Back = () => context.ReportClick("Settings: Back (preview only)"),
            Write = (r, write) =>
            {
                write();
                context.ReportClick($"Settings: {r.Label} changed (preview only)");
            },
            SuppressHotkeys = suppress =>
            {
                if (ScreenManager.hotkeyManager is { } manager)
                {
                    manager.ShouldTriggerHotkeys = !suppress;
                }
            },
        };
        UixSettingsPanel.Compose(composer, g, state, callbacks, scroll: false, x, y, keySuffix);
    }

    /// <summary>A small sample model (values in local variables; vanilla strings).</summary>
    private static IReadOnlyList<UixSettingPage> SamplePages(ShowcaseViewContext context)
    {
        int preset = 7;
        int viewDistance = 384;
        int gamma = 110;
        bool grading = true;
        int contrast = 120;
        int windowMode = 2;
        bool fxaa = true;
        string L(string key) => Lang.Get(key);
        string Help(string key) => UixSettingsText.StripVtml(Lang.Get(key));

        UixSettingRow Switch(string id, string name, string hover, Func<bool> get, Action<bool> set) => new()
        {
            Id = "preview-" + id, Kind = UixSettingKind.Switch, Label = L(name), Help = Help(hover),
            Description = UixSettingsText.ShortDescription(Help(hover)), Bool = new UixSettingValue<bool>(get, set),
        };
        UixSettingRow Slider(string id, string name, string hover, Func<int> get, Action<int> set, UixSliderSpec spec, Func<bool>? enabled = null) => new()
        {
            Id = "preview-" + id, Kind = UixSettingKind.Slider, Label = L(name), Help = Help(hover),
            Description = UixSettingsText.ShortDescription(Help(hover)), Int = new UixSettingValue<int>(get, set), Slider = spec, IsEnabled = enabled,
        };
        UixSettingRow Select(string id, string name, string[] options, Func<int> get, Action<int> set) => new()
        {
            Id = "preview-" + id, Kind = UixSettingKind.Select, Label = L(name), Options = options, Int = new UixSettingValue<int>(get, set),
        };

        var graphics = new UixSettingPage("graphics", L("setting-graphics-header"), UixIcon.Eye, "gamesettings-graphics", new[]
        {
            new UixSettingSection(L("setting-column-graphics"), new[]
            {
                Select("preset", "setting-name-preset", new[] { L("preset-custom"), L("preset-low"), L("preset-medium"), L("preset-high"), L("preset-ultrahigh") },
                    () => Math.Min(preset, 4), v => preset = v),
                Slider("viewdist", "setting-name-viewdist", "setting-hover-viewdist", () => viewDistance, v => viewDistance = v,
                    new UixSliderSpec(32, 1536, 32, v => Lang.Get("createworld-worldheight", v), CommitOnRelease: true, AlarmValue: 512)),
                Switch("fxaa", "setting-name-fxaa", "setting-hover-fxaa", () => fxaa, v => fxaa = v),
            }),
            new UixSettingSection(L("setting-column-appear"), new[]
            {
                Slider("gamma", "setting-name-gamma", "setting-hover-gamma", () => gamma, v => gamma = v, new UixSliderSpec(30, 300, 5, UixSettingsFormat.Percent)),
                Switch("grading", "setting-name-dynamiccolorgrading", "setting-hover-dynamiccolorgrading", () => grading, v => grading = v),
                Slider("contrast", "setting-name-contrast", "setting-hover-contrast", () => contrast, v => contrast = v,
                    new UixSliderSpec(100, 200, 10, UixSettingsFormat.Percent), () => !grading),
                Select("windowmode", "setting-name-windowmode",
                    new[] { L("windowmode-normal"), L("windowmode-fullscreen"), L("windowmode-maxborderless"), L("windowmode-fullscreen-ontop") },
                    () => windowMode, v => windowMode = v),
            }),
        });

        var bindings = new Dictionary<string, string>
        {
            ["walkforward"] = "W", ["walkbackward"] = "S", ["sneak"] = "Left Shift", ["sprint"] = "Left Control", ["jump"] = "Space",
            ["inventorydialog"] = "E", ["dropitem"] = "Q", ["dropitems"] = "CTRL + Q", ["sitdown"] = "G",
        };
        var entries = new[]
        {
            new UixHotkeyEntry("walkforward", L("Walk forward"), HotkeyType.MovementControls, bindings["walkforward"]),
            new UixHotkeyEntry("walkbackward", L("Walk backward"), HotkeyType.MovementControls, bindings["walkbackward"]),
            new UixHotkeyEntry("sneak", L("Sneak"), HotkeyType.MovementControls, bindings["sneak"]),
            new UixHotkeyEntry("sprint", L("Sprint"), HotkeyType.MovementControls, bindings["sprint"]),
            new UixHotkeyEntry("jump", L("Jump"), HotkeyType.MovementControls, bindings["jump"]),
            new UixHotkeyEntry("sitdown", L("Sit down"), HotkeyType.MovementControls, "E"),
            new UixHotkeyEntry("inventorydialog", L("Open Inventory"), HotkeyType.CharacterControls, bindings["inventorydialog"]),
            new UixHotkeyEntry("dropitem", L("Drop one item"), HotkeyType.CharacterControls, bindings["dropitem"]),
            new UixHotkeyEntry("dropitems", L("Drop all items"), HotkeyType.CharacterControls, bindings["dropitems"]),
        };
        var sections = new List<UixSettingSection>();
        foreach (UixHotkeyGroup group in UixHotkeyGrouping.KeyGroups(entries, separateCtrl: false, k => Lang.Get(k)))
        {
            var rows = new List<UixSettingRow>();
            foreach (UixHotkeyListItem item in group.Items)
            {
                string code = item.Entry.Code;
                string? conflict = item.HasConflict ? string.Join("", item.ConflictsWith.Select(n => Lang.Get("keybind-conflict-sameas", n))).Trim() : null;
                string combination = item.Entry.Combination;
                string name = item.Entry.Name;
                rows.Add(new UixSettingRow
                {
                    Id = "preview-hotkey-" + code, Kind = UixSettingKind.Hotkey, Label = item.Entry.Name, Description = conflict, Conflict = conflict,
                    HotkeyCode = code, HotkeyText = () => combination,
                    OnHotkeyCaptured = comb =>
                    {
                        combination = comb.ToString();
                        context.ReportClick($"Settings: {name} = {combination} (preview only, not saved)");
                    },
                });
            }
            sections.Add(new UixSettingSection(group.Title, rows));
        }
        var controls = new UixSettingPage("controls", L("setting-controls-header"), UixIcon.Settings, "gamesettings-controls", sections);

        UixSettingPage Empty(string id, string titleKey, UixIcon icon, string dialog) => new(id, L(titleKey), icon, dialog, Array.Empty<UixSettingSection>());
        return new[]
        {
            graphics,
            Empty("mouse", "setting-mouse-header", UixIcon.MousePointer, "gamesettings-mouse"),
            controls,
            Empty("accessibility", "setting-accessibility-header", UixIcon.User, "gamesettings-accessibility"),
            Empty("sounds", "setting-sound-header", UixIcon.Bell, "gamesettings-soundoptions"),
            Empty("interface", "setting-interface-header", UixIcon.PanelTop, "gamesettings-interfaceoptions"),
        };
    }
}
