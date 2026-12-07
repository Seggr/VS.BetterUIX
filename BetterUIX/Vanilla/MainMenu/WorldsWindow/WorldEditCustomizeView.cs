using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>Whether a world config differs from its playstyle (Modify World's "customized" badge, Create New World's selected card).</summary>
internal static class WorldEditCustomization
{
    /// <summary>True when a custom value differs from the playstyle's value (or the attribute default).</summary>
    public static bool IsCustomized(WorldConfig wcu)
    {
        foreach (KeyValuePair<string, WorldConfigurationValue> kv in wcu.WorldConfigsCustom)
        {
            object? baseline = wcu.WorldConfigsPlaystyle.TryGetValue(kv.Key, out WorldConfigurationValue? p) ? p?.Value : kv.Value?.Attribute?.TypedDefault;
            if (Format(kv.Value?.Value) != Format(baseline))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>A culture-invariant text of a world config value (bool lower case, doubles round-trip).</summary>
    public static string Format(object? value) => value switch
    {
        null => "",
        bool b => b ? "true" : "false",
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        float f => ((double)f).ToString("R", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}

/// <summary>
/// Customize Playstyle (vanilla <see cref="GuiScreenWorldCustomize"/>, from Modify World and from Create New World) in the Worlds window,
/// laid out like the settings window: search + page list left ("Playstyle and world" = vanilla's top fields: playstyle, world height,
/// seed; then one page per world config category, every vanilla row), the rows right (label + short description, full help on hover,
/// the control in a right column). In an existing world the rows vanilla locks are dimmed with a lock and the note sits above the rows.
/// Footer Copy settings (new), Paste settings | Cancel, Apply. The values live in the view until Apply writes them into vanilla's
/// <c>wcu</c> exactly like vanilla's OnApply (seed, height, every attribute into WorldConfigsCustom, updateJWorldConfig) and calls
/// vanilla's didApply; Cancel / Escape call vanilla's OnBack (asking first when something changed). The playstyle dropdown calls
/// vanilla's <c>onPlayStyleChanged</c> (BetterMods' preset height prefix runs; the feature's prefix does vanilla's data part).
/// <para>
/// With <see cref="UixVanillaUiConfig.CustomizePlaystyleAsDialog"/> (default) and a live parent view (Create New World / Modify World) it
/// is a modal dialog over the parent's frozen window (<see cref="WorldEditView.PresentAsDialog"/>, <see cref="UixCustomizeDialogLayout"/>):
/// title "Customize Playstyle" with the context ("New world · Creative Building") as its subtitle, X / Cancel / Escape = Back, Apply as
/// before. The page list is as wide as its longest label needs (clamped; longer labels are ellipsized by the list, full text on hover).
/// </para>
/// </summary>
internal sealed class WorldEditCustomizeView : WorldEditView
{
    private const string SearchKey = "cz-search";
    private const string SeedKey = "worldseed";
    private const string WorldPage = "\u0001world";
    private const int SearchDebounceMs = 200;
    private const int PasteKeyCode = (int)GlKeys.V;

    private readonly GuiScreenWorldCustomize customize;
    private readonly Dictionary<string, object> values = new(StringComparer.Ordinal);
    private List<WorldConfigurationAttribute> attributes = new();
    private List<PlaystyleListEntry> cells = new();
    private List<(string Id, string Title, UixIcon Icon)> pages = new();
    private bool initialized;
    private string snapshot = "";
    private string seed = "";
    private int height = UixWorldHeightRules.DefaultHeight;
    private int page;
    private string query = "";
    private string pendingQuery = "";
    private long searchDue = -1;
    private bool searchFocused;
    private float keepScroll;

    public WorldEditCustomizeView(GuiScreenWorldCustomize screen)
        : base(screen)
    {
        customize = screen;
    }

    protected override string ComposerName => "mainmenu-singleplayercustomize";

    protected override bool PresentAsDialog
        => MainMenuUi.Config.CustomizePlaystyleAsDialog && MainMenuWorldEditFeature.TryGetView(Screen.ParentScreen, out _);

    private WorldConfig Wcu => customize.wcu;

    private bool IsNew => Wcu.IsNewWorld;

    /// <summary>After vanilla's <c>InitGui</c> (first open, window resize, GUI scale): read vanilla's lists, keep the edited values, build.</summary>
    public void Init()
    {
        attributes = (WorldEditVanilla.CustomizeAttributes(customize) ?? new List<WorldConfigurationAttribute>()).Where(a => a is not null && a.OnCustomizeScreen).ToList();
        cells = (WorldEditVanilla.CustomizeCells(customize) ?? new List<PlaystyleListEntry>()).Where(c => c?.PlayStyle is not null).ToList();
        pages = BuildPages();
        if (!initialized)
        {
            initialized = true;
            LoadValues(onlyEnabled: false);
            seed = Wcu.Seed ?? "";
            height = IsNew ? UixWorldHeightRules.SliderValue(UixWorldHeightRules.Range(Wcu.CurrentPlayStyle?.Code), Wcu.MapsizeY) : Wcu.MapsizeY;
            snapshot = Snapshot();
        }
        Compose();
    }

    private List<(string Id, string Title, UixIcon Icon)> BuildPages()
    {
        var list = new List<(string, string, UixIcon)> { (WorldPage, T("worlds-edit-page-world", "Playstyle and world"), UixIcon.Sliders) };
        foreach (WorldConfigurationAttribute a in attributes)
        {
            string cat = a.Category ?? "";
            if (!list.Any(p => p.Item1 == cat))
            {
                list.Add((cat, L("worldconfig-category-" + cat), CategoryIcon(cat)));
            }
        }
        return list;
    }

    private static UixIcon CategoryIcon(string category) => category switch
    {
        "spawnndeath" => UixIcon.Heart,
        "survivalchallenges" => UixIcon.Shield,
        "temporalstability" => UixIcon.Clock,
        "worldgen" => UixIcon.Map,
        "multiplayer" => UixIcon.User,
        _ => UixIcon.Settings,
    };

    // ------------------------------------------------------------------ values (vanilla's types per data type)

    private void LoadValues(bool onlyEnabled)
    {
        foreach (WorldConfigurationAttribute a in attributes)
        {
            if (onlyEnabled && !Enabled(a))
            {
                continue;
            }
            object? stored = Wcu[a.Code]?.Value;
            values[a.Code] = Typed(a, stored ?? SafeDefault(a));
        }
    }

    private static object? SafeDefault(WorldConfigurationAttribute a)
    {
        try
        {
            return a.TypedDefault;
        }
        catch (Exception)
        {
            return a.Default;
        }
    }

    /// <summary>The value as vanilla's control would hand it to OnApply (bool / double / int / string by data type).</summary>
    private static object Typed(WorldConfigurationAttribute a, object? value)
    {
        try
        {
            switch (a.DataType)
            {
                case EnumDataType.Bool:
                    return value is bool b ? b : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                case EnumDataType.DoubleInput:
                case EnumDataType.DoubleRange:
                    return value is double d ? d : Convert.ToDouble(value, CultureInfo.InvariantCulture);
                case EnumDataType.IntInput:
                case EnumDataType.IntRange:
                    return value is int i ? i : (int)Math.Round(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                default:
                    return value as string ?? WorldEditCustomization.Format(value);
            }
        }
        catch (Exception)
        {
            return a.DataType switch
            {
                EnumDataType.Bool => false,
                EnumDataType.DoubleInput or EnumDataType.DoubleRange => 0d,
                EnumDataType.IntInput or EnumDataType.IntRange => 0,
                _ => a.Default ?? "",
            };
        }
    }

    private string Snapshot()
        => (Wcu.CurrentPlayStyle?.Code ?? "") + "|" + height + "|" + seed + "|"
            + string.Join("|", attributes.Select(a => a.Code + "=" + (values.TryGetValue(a.Code, out object? v) ? WorldEditCustomization.Format(v) : "")));

    private bool Dirty => Snapshot() != snapshot;

    private bool Enabled(WorldConfigurationAttribute a) => UixWorldEditRules.RowEnabled(IsNew, a.OnlyDuringWorldCreate);

    /// <summary>Writes the view's values into <paramref name="target"/> exactly like vanilla's OnApply.</summary>
    private void WriteTo(WorldConfig target)
    {
        target.Seed = seed;
        target.MapsizeY = height;
        target.WorldConfigsCustom.Clear();
        foreach (WorldConfigurationAttribute a in attributes)
        {
            object value = values.TryGetValue(a.Code, out object? v) ? v : Typed(a, SafeDefault(a));
            target.WorldConfigsCustom[a.Code] = new WorldConfigurationValue { Attribute = a, Code = a.Code, Value = value };
        }
        target.updateJWorldConfig();
    }

    // ------------------------------------------------------------------ header and footer

    protected override string Title() => L("singleplayer-customize");

    protected override string BackLabel() => Screen.ParentScreen is GuiScreenSingleplayerNewWorld
        ? T("worlds-edit-back-newworld", "New World")
        : L("Modify World");

    protected override void UpdateHeader(WorldEditHeaderElement header)
    {
        string playstyle = cells.FirstOrDefault(c => c.PlayStyle?.Code == Wcu.CurrentPlayStyle?.Code)?.Title ?? Wcu.CurrentPlayStyle?.Code ?? "";
        if (IsNew)
        {
            header.ContextLock = false;
            header.ContextText = string.Format(T("worlds-edit-context-new", "New world · {0}"), playstyle);
        }
        else
        {
            string world = Screen.ParentScreen is GuiScreenSingleplayerModify parent && MainMenuWorldEditFeature.TryGetView(parent, out WorldEditView? v)
                && v is WorldEditModifyView modify ? modify.WorldName : "";
            header.ContextLock = true;
            header.ContextText = string.Format(T("worlds-edit-context-existing", "{0} · existing world"), world);
        }
        header.SetBadge(Dirty ? T("worlds-edit-unsaved", "Unsaved changes") : null, UixBadgeVariant.Warning);
    }

    protected override IReadOnlyList<WorldEditFooterButton> FooterLeft() => new[]
    {
        new WorldEditFooterButton(UixWorldEditButtonWidths.CopySettingsWidth, T("worlds-edit-copysettings", "Copy settings"), UixIcon.Copy,
            UixButtonVariant.Outline, CopySettings, Tooltip: T("worlds-edit-copysettings-tip", "Copies the playstyle and full world configuration to your clipboard"),
            Key: "cz-copy"),
        new WorldEditFooterButton(UixWorldEditButtonWidths.PasteSettingsWidth, T("worlds-edit-pastesettings", "Paste settings"), UixIcon.File,
            UixButtonVariant.Outline, PasteSettings, Tooltip: L("playstyle-pastefromclipboard") + " (Ctrl+V)", Key: "cz-paste"),
    };

    protected override IReadOnlyList<WorldEditFooterButton> FooterRight() => new[]
    {
        new WorldEditFooterButton(UixWorldEditButtonWidths.CancelWidth, L("general-cancel"), null, UixButtonVariant.Outline, Back,
            Tooltip: T("worlds-edit-cancel-tip", "Discards the changes (Escape)"), Key: "cz-cancel"),
        new WorldEditFooterButton(UixWorldEditButtonWidths.ApplyWidth, L("general-apply"), UixIcon.Check, UixButtonVariant.Primary, Apply, Key: "cz-apply"),
    };

    // ------------------------------------------------------------------ compose

    protected override void BeforeCompose()
    {
        if (Screen.ElementComposer?.GetElement("cz-scroll") is UixScrollView view)
        {
            keepScroll = view.TargetOffset;
        }
        searchFocused = Screen.ElementComposer?.GetElement(SearchKey + "-editor") is { HasFocus: true };
    }

    private sealed record Entry(string? Header, WorldConfigurationAttribute? Attr, int TopField = -1);

    protected override void ComposeContent(GuiComposer c, UixTheme theme)
    {
        bool searching = query.Trim().Length > 0;
        var items = new List<UixTabItem>();
        for (int i = 0; i < pages.Count; i++)
        {
            (string id, string title, UixIcon icon) = pages[i];
            int? count = id == WorldPage ? (searching ? null : 3) : attributes.Count(a => a.Category == id && (!searching || Matches(a)));
            items.Add(new UixTabItem(title, icon, count));
        }
        // The page list is as wide as its longest label needs (clamped); a label that still does not fit is ellipsized by the list.
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(Shell.Content, !IsNew, UixTabs.PreferredVerticalWidth(items, theme));
        if (g.Nav.Width < 170f)
        {
            // Narrow list: the labels get the icons' room.
            items = items.Select(it => it with { Icon = null }).ToList();
        }

        c.AddUixSearchInput(B(g.Search), pendingQuery, T("worlds-edit-search", "Search settings..."), OnSearchChanged, key: SearchKey);
        c.AddUixNavList(items, Math.Clamp(page, 0, Math.Max(0, items.Count - 1)), SelectPage, B(g.Nav), key: "cz-nav");
        if (!IsNew)
        {
            c.AddUixAlert(B(g.Note), UixFeedbackTone.Info, L("singleplayer-disabledcustomizations"), icon: UixIcon.Info, key: "cz-note");
        }

        // The entries to show.
        var entries = new List<Entry>();
        if (searching)
        {
            foreach ((string id, string title, _) in pages.Where(p => p.Id != WorldPage))
            {
                List<WorldConfigurationAttribute> hits = attributes.Where(a => a.Category == id && Matches(a)).ToList();
                if (hits.Count == 0)
                {
                    continue;
                }
                entries.Add(new Entry(title, null));
                entries.AddRange(hits.Select(a => new Entry(null, a)));
            }
        }
        else if (page <= 0 || page >= pages.Count)
        {
            entries.Add(new Entry(null, null, 0));
            entries.Add(new Entry(null, null, 1));
            entries.Add(new Entry(null, null, 2));
        }
        else
        {
            string id = pages[page].Id;
            entries.AddRange(attributes.Where(a => a.Category == id).Select(a => new Entry(null, a)));
        }

        float w = Math.Max(0f, g.Rows.Width - UixScrollView.Gutter);
        float textW = Math.Max(10f, w - g.ControlWidth - UixWorldEditLayout.LabelGap - 2f * UixWorldEditLayout.FormPaddingX);
        var layoutItems = new List<UixWorldEditRowItem>();
        var texts = new List<(string Label, string? Desc, string? Help, bool Locked, string? Mod)>();
        foreach (Entry e in entries)
        {
            if (e.Header is not null)
            {
                layoutItems.Add(UixWorldEditRowItem.Section());
                texts.Add((e.Header, null, null, false, null));
                continue;
            }
            (string label, string? desc, string? help, bool locked, string? mod) = RowTexts(e);
            texts.Add((label, desc, help, locked, mod));
            layoutItems.Add(UixWorldEditRowItem.Row(WorldEditFonts.RowTextHeight(label, desc, textW, theme), ControlHeight(e, theme)));
        }
        UixWorldEditRows rows = UixWorldEditLayout.Rows(layoutItems, w, textW, g.ControlWidth);
        c.BeginUixScroll(B(g.Rows), Math.Max(1f, rows.Height), "cz-scroll");
        if (entries.Count == 0 && searching)
        {
            string none = string.Format(T("worlds-edit-nomatch", "No setting matches \"{0}\""), query.Trim());
            c.AddUixLabel(none, ElementBounds.Fixed(0, 16, w, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: "cz-nomatch");
            string clear = T("worlds-clearsearch", "Clear search");
            float bw = (float)UixButton.MeasureWidth(clear, UixIcon.Close, UixButtonSize.Md, theme);
            c.AddUixButton(clear, () => { Defer(ClearSearch); return true; }, ElementBounds.Fixed(0, 44, bw, UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height),
                UixButtonVariant.Ghost, icon: UixIcon.Close, key: "cz-clearsearch");
        }
        for (int i = 0; i < entries.Count; i++)
        {
            Entry e = entries[i];
            UixRect row = rows.Rows[i];
            if (e.Header is not null)
            {
                c.AddInteractiveElement(new WorldEditTextElement(Api, B(new UixRect(UixWorldEditLayout.FormPaddingX, row.Y, row.Width - 2f * UixWorldEditLayout.FormPaddingX, row.Height)),
                    UixWorldEditStyles.SectionClass, e.Header, WorldEditFonts.Section) { AlignBottom = true }, "cz-header-" + i);
                continue;
            }
            (string label, string? desc, string? help, bool locked, string? mod) = texts[i];
            UixRect t = rows.Texts[i];
            string style = locked ? UixWorldEditStyles.RowDisabledClass : mod is not null ? UixWorldEditStyles.RowModClass : UixWorldEditStyles.RowClass;
            c.AddInteractiveElement(new WorldEditRowElement(Api, B(row), style, new UixRect(t.X - row.X, t.Y - row.Y, t.Width, t.Height), label, desc, locked, mod),
                "cz-row-" + i);
            if (!string.IsNullOrEmpty(help))
            {
                c.AddInteractiveElement(new WorldEditTipTarget(Api, B(t)), "cz-tip-" + i);
                c.AddUixTooltip("cz-tip-" + i, help, side: UixTooltipSide.Top);
            }
            AddControl(c, e, rows.Controls[i], !locked, theme, i);
        }
        c.EndUixScroll();
    }

    protected override void AfterCompose(GuiComposer composer)
    {
        if (composer.GetElement("cz-scroll") is UixScrollView view && keepScroll > 0f)
        {
            view.ScrollTo(keepScroll, animate: false);
        }
        keepScroll = 0f;
        if (searchFocused && composer.GetElement(SearchKey) is UixSearchInput search)
        {
            FocusAfterCompose = SearchKey + "-editor";
            search.Editor.SetCaretPos(pendingQuery.Length);
        }
    }

    private bool Matches(WorldConfigurationAttribute a)
    {
        (string label, string? desc, _, _, _) = RowTexts(new Entry(null, a));
        return UixWorldEditRules.MatchesSearch(query, label, desc, OptionNames(a));
    }

    private IEnumerable<string> OptionNames(WorldConfigurationAttribute a)
    {
        if (a.Names is null)
        {
            return Array.Empty<string>();
        }
        return a.Names.Select(n => L("worldconfig-" + a.Code + "-" + n));
    }

    /// <summary>Label, short description, full hover help, locked and the adding mod's name (non-core mods) of a row.</summary>
    private (string Label, string? Desc, string? Help, bool Locked, string? Mod) RowTexts(Entry e)
    {
        if (e.Attr is not { } a)
        {
            bool locked = !IsNew;
            string lockNote = locked ? T("worlds-edit-locked-tip", "Can only be set when creating a world.") : "";
            return e.TopField switch
            {
                0 => (L("singleplayer-playstyle"), T("worlds-edit-playstyle-desc", "Picking another playstyle resets the other pages to its values."),
                    Join(T("worlds-edit-playstyle-desc", "Picking another playstyle resets the other pages to its values."), lockNote), locked, null),
                1 => (L("singleplayer-worldheight"), string.Format(T("worlds-edit-height-desc", "Blocks from bedrock to sky. Above {0} chunk loading gets slow."),
                        UixWorldHeightRules.Range(Wcu.CurrentPlayStyle?.Code).Alarm),
                    Join(L("createworld-worldheight-warning"), lockNote), locked, null),
                _ => (L("singleplayer-seed"), T("worlds-edit-seed-desc", "Leave empty for a random seed."), lockNote.Length > 0 ? lockNote : null, locked, null),
            };
        }
        string label = L("worldattribute-" + a.Code);
        string? full = Lang.GetIfExists("worldattribute-" + a.Code + "-desc");
        string plain = UixSettingsText.StripVtml(full);
        string? desc = plain.Length > 0 ? UixSettingsText.ShortDescription(plain) : null;
        bool rowLocked = !Enabled(a);
        bool core = a.ModInfo?.CoreMod ?? true;
        string? mod = core ? null : a.ModInfo?.Name;
        string help = Join(plain, rowLocked ? T("worlds-edit-locked-tip", "Can only be set when creating a world.") : "",
            mod is null ? "" : L("createworld-worldattribute-notcoremodhover", mod));
        return (label, desc, help.Length > 0 && (UixSettingsText.HasMoreThan(help, desc) || rowLocked || mod is not null) ? help : null, rowLocked, mod);
    }

    private static string Join(params string[] parts) => string.Join("\n\n", parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static float ControlHeight(Entry e, UixTheme theme)
    {
        float input = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        if (e.Attr is not { } a)
        {
            return e.TopField == 1 ? UixFormMetrics.SliderHeight : input;
        }
        return a.DataType switch
        {
            EnumDataType.Bool => UixFormMetrics.SwitchHeight,
            EnumDataType.IntRange or EnumDataType.DoubleRange or EnumDataType.StringRange => UixFormMetrics.SliderHeight,
            _ => input,
        };
    }

    private void AddControl(GuiComposer c, Entry e, UixRect r, bool enabled, UixTheme theme, int index)
    {
        string key = "cz-ctl-" + index;
        if (e.Attr is not { } a)
        {
            AddTopField(c, e.TopField, r, enabled, key);
            return;
        }
        object value = values.TryGetValue(a.Code, out object? v) ? v : Typed(a, SafeDefault(a));
        string code = a.Code;
        switch (a.DataType)
        {
            case EnumDataType.Bool:
                c.AddUixSwitch("", value is true, on => SetValue(code, on), ElementBounds.Fixed(r.Right - UixFormMetrics.SwitchWidth, r.Y, UixFormMetrics.SwitchWidth, r.Height),
                    enabled: enabled, key: key);
                break;
            case EnumDataType.DropDown:
            {
                string current = value as string ?? "";
                List<string> vals = (a.Values ?? Array.Empty<string>()).ToList();
                List<string> names = OptionNames(a).ToList();
                while (names.Count < vals.Count)
                {
                    names.Add(vals[names.Count]);
                }
                int selected = vals.IndexOf(current);
                if (selected < 0)
                {
                    // Vanilla: an unknown stored value is appended as its own option.
                    vals.Add(current);
                    names.Add(current);
                    selected = vals.Count - 1;
                }
                c.AddUixSelect(B(r), names.Take(vals.Count).Select(n => new UixSelectOption(n)).ToArray(), selected,
                    i => { if (i >= 0 && i < vals.Count) { SetValue(code, vals[i]); } }, enabled: enabled, key: key);
                break;
            }
            case EnumDataType.IntRange:
            case EnumDataType.DoubleRange:
            {
                decimal mult = a.DataType == EnumDataType.DoubleRange ? a.Multiplier : 1m;
                int min = (int)((decimal)a.Min * mult);
                int max = (int)((decimal)a.Max * mult);
                int step = Math.Max(1, (int)((decimal)a.Step * mult));
                int[] stops = UixWorldEditRules.SliderStops(min, max, step, UixWorldEditRules.SkipValues(a.SkipValues, mult, (decimal)a.Step));
                int current = a.DataType == EnumDataType.DoubleRange ? (int)((decimal)Convert.ToDouble(value, CultureInfo.InvariantCulture) * mult) : Convert.ToInt32(value, CultureInfo.InvariantCulture);
                int alarm = (int)((decimal)Math.Clamp(a.Alarm, a.Min, a.Max) * mult);
                bool isDouble = a.DataType == EnumDataType.DoubleRange;
                AddSlider(c, r, enabled, key, stops.Length - 1, UixWorldEditRules.NearestStop(stops, current),
                    alarm < max ? UixWorldEditRules.NearestStop(stops, alarm) : null,
                    i => RangeText(a, stops[Math.Clamp(i, 0, stops.Length - 1)], mult),
                    i =>
                    {
                        int s = stops[Math.Clamp(i, 0, stops.Length - 1)];
                        SetValue(code, isDouble ? (object)(double)((decimal)s / mult) : s);
                    });
                break;
            }
            case EnumDataType.StringRange:
            {
                string[] vals = a.Values ?? Array.Empty<string>();
                string[] names = OptionNames(a).ToArray();
                int current = Math.Max(0, Array.IndexOf(vals, value as string));
                AddSlider(c, r, enabled, key, Math.Max(0, vals.Length - 1), current, null,
                    i => i >= 0 && i < names.Length ? names[i] : i >= 0 && i < vals.Length ? vals[i] : "",
                    i => { if (i >= 0 && i < vals.Length) { SetValue(code, vals[i]); } });
                break;
            }
            case EnumDataType.IntInput:
            case EnumDataType.DoubleInput:
            {
                bool isInt = a.DataType == EnumDataType.IntInput;
                c.AddUixNumberInput(B(r), Convert.ToDouble(value, CultureInfo.InvariantCulture),
                    d => SetValue(code, isInt ? (object)(int)Math.Round(d) : d), step: 1, enabled: enabled, key: key);
                break;
            }
            default:
                c.AddUixTextInput(B(r), value as string ?? "", null, s => SetValue(code, s ?? ""), enabled: enabled, key: key);
                break;
        }
    }

    /// <summary>A slider over stop indices 0..<paramref name="maxIndex"/> (vanilla's skip values left out) with the value label and alarm.</summary>
    private void AddSlider(GuiComposer c, UixRect r, bool enabled, string key, int maxIndex, int index, int? alarmIndex, System.Func<int, string> format, Action<int> changed)
    {
        var slider = new UixSlider(c.Api, B(r), 0, Math.Max(0, maxIndex), Math.Clamp(index, 0, Math.Max(0, maxIndex)), 1, null, null, UixSliderTooltip.Auto,
            UixSettingsWindowLayout.ValueLabelWidth, enabled)
        {
            ValueFormatter = v => format((int)Math.Round(v)),
            AlarmValue = alarmIndex,
            OnValueChanged = v => changed((int)Math.Round(v)),
        };
        c.AddInteractiveElement(slider, key);
    }

    /// <summary>Vanilla's slider text of a range value: the option name when the value is one of the attribute's values, else the unit text.</summary>
    private static string RangeText(WorldConfigurationAttribute a, int sliderValue, decimal mult)
    {
        decimal v = sliderValue / mult;
        string text = v.ToString(CultureInfo.InvariantCulture);
        if (a.Values is not null && a.Names is not null)
        {
            int i = Array.IndexOf(a.Values, text);
            if (i >= 0 && i < a.Names.Length)
            {
                return L("worldconfig-" + a.Code + "-" + a.Names[i]);
            }
        }
        decimal unit = a.DisplayUnit == 0m ? 1m : a.DisplayUnit;
        return Lang.GetWithFallback("worldattribute-" + a.Code + "-unit", "{0}", v / unit);
    }

    /// <summary>Vanilla's top fields: playstyle dropdown, world height slider, world seed (vanilla key "worldseed").</summary>
    private void AddTopField(GuiComposer c, int field, UixRect r, bool enabled, string key)
    {
        switch (field)
        {
            case 0:
            {
                string current = Wcu.CurrentPlayStyle?.Code ?? "";
                int selected = cells.FindIndex(x => x.PlayStyle?.Code == current);
                List<PlaystyleListEntry> options = cells;
                c.AddUixSelect(B(r), options.Select(x => new UixSelectOption(x.Title ?? x.PlayStyle.Code)).ToArray(), selected,
                    i => { if (i >= 0 && i < options.Count) { string code = options[i].PlayStyle.Code; Defer(() => ChangePlaystyle(code)); } },
                    enabled: enabled, key: key);
                break;
            }
            case 1:
            {
                UixWorldHeightRange range = UixWorldHeightRules.Range(Wcu.CurrentPlayStyle?.Code);
                int[] stops = UixWorldEditRules.SliderStops(range.Min, range.Max, range.Step, null);
                AddSlider(c, r, enabled, key, stops.Length - 1, UixWorldEditRules.NearestStop(stops, height), UixWorldEditRules.NearestStop(stops, range.Alarm),
                    i => L("createworld-worldheight", stops[Math.Clamp(i, 0, stops.Length - 1)]),
                    i =>
                    {
                        // Vanilla onNewWorldHeightValue: the slider writes MapsizeY at once.
                        height = stops[Math.Clamp(i, 0, stops.Length - 1)];
                        Wcu.MapsizeY = height;
                        RefreshHeader();
                    });
                break;
            }
            default:
                WorldEditModifyView.AddVanillaKeyedInput(c, B(r), SeedKey, seed, T("worlds-edit-seed-placeholder", "Random"), s =>
                {
                    seed = s;
                    RefreshHeader();
                }).Enabled = enabled;
                break;
        }
    }

    private void SetValue(string code, object value)
    {
        values[code] = value;
        RefreshHeader();
    }

    private void RefreshHeader()
    {
        if (Header is { } h)
        {
            UpdateHeader(h);
        }
    }

    // ------------------------------------------------------------------ search and pages

    private void OnSearchChanged(string text)
    {
        pendingQuery = text ?? "";
        searchDue = Environment.TickCount64 + SearchDebounceMs;
    }

    protected override void Tick()
    {
        if (searchDue >= 0 && Environment.TickCount64 >= searchDue)
        {
            searchDue = -1;
            if (pendingQuery != query)
            {
                query = pendingQuery;
                keepScroll = 0f;
                RequestCompose();
            }
        }
    }

    private void SelectPage(int index)
    {
        if (index < 0 || index >= pages.Count)
        {
            return;
        }
        page = index;
        query = "";
        pendingQuery = "";
        searchDue = -1;
        keepScroll = 0f;
        RequestCompose();
    }

    private void ClearSearch()
    {
        query = "";
        pendingQuery = "";
        searchDue = -1;
        RequestCompose(SearchKey + "-editor");
    }

    // ------------------------------------------------------------------ actions

    /// <summary>The playstyle dropdown: vanilla's onPlayStyleChanged (custom values cleared, playstyle values loaded; BetterMods' preset height).</summary>
    private void ChangePlaystyle(string code)
    {
        if (code == Wcu.CurrentPlayStyle?.Code)
        {
            return;
        }
        WorldEditVanilla.Call(WorldEditVanilla.CustomizePlayStyleChanged, customize, code, true);
        // Vanilla setFieldValues: the editable rows show the new playstyle's values (locked rows keep theirs).
        LoadValues(onlyEnabled: true);
        height = UixWorldHeightRules.SliderValue(UixWorldHeightRules.Range(Wcu.CurrentPlayStyle?.Code), Wcu.MapsizeY);
        RequestCompose();
    }

    private void Apply()
    {
        WriteTo(Wcu);
        Action<bool>? didApply = WorldEditVanilla.CustomizeDidApply(customize);
        didApply?.Invoke(true);
    }

    protected override void Back()
    {
        if (Dirty)
        {
            AskDiscard(LeaveBack);
            return;
        }
        LeaveBack();
    }

    protected override void Close()
    {
        if (Dirty)
        {
            AskDiscard(GoHome);
            return;
        }
        GoHome();
    }

    /// <summary>Vanilla's Back (<c>OnBack</c>: didApply(false), back to Modify World / Create New World).</summary>
    private void LeaveBack() => MainMenuWorldEditFeature.RunBypassed(() => WorldEditVanilla.Call(WorldEditVanilla.CustomizeOnBack, customize));

    /// <summary>Decision 4: the current settings (playstyle, height, every value) as vanilla's ToJson, like Modify World's copy.</summary>
    private void CopySettings()
    {
        RunVanilla("copying the settings", () =>
        {
            WorldConfig copy = Wcu.Clone();
            WriteTo(copy);
            ScreenManager.Platform.XPlatInterface.SetClipboardText(copy.ToJson());
        });
    }

    /// <summary>Vanilla OnPasteWorldConfig: a JSON world config from the clipboard (FromJson); locked rows of an existing world keep their values.</summary>
    private void PasteSettings()
    {
        string text;
        try
        {
            text = ScreenManager.Platform.XPlatInterface.GetClipboardText() ?? "";
        }
        catch (Exception ex)
        {
            ShowError("reading the clipboard", ex);
            return;
        }
        if (!text.StartsWith("{", StringComparison.Ordinal))
        {
            OpenModal(new WorldEditModal(
                T("worlds-edit-pastesettings", "Paste settings"),
                WorldsGlyph.Of(UixIcon.Info),
                T("worlds-edit-paste-none", "The clipboard holds no world configuration. Copy one with Copy settings, or from Modify World."),
                null,
                null,
                new[] { new WorldEditModalButton(T("worlds-ok", "Ok"), UixButtonVariant.Primary, () => CloseModal()) }));
            return;
        }
        try
        {
            Wcu.FromJson(text);
            Manager.GamePlatform.Logger.Notification("Pasted world config loaded!");
        }
        catch (Exception ex)
        {
            Manager.GamePlatform.Logger.Warning("Unable to load pasted world config:");
            Manager.GamePlatform.Logger.Warning(ex);
            ShowError("pasting the world config", ex);
            return;
        }
        LoadValues(onlyEnabled: true);
        height = IsNew ? UixWorldHeightRules.SliderValue(UixWorldHeightRules.Range(Wcu.CurrentPlayStyle?.Code), Wcu.MapsizeY) : Wcu.MapsizeY;
        RequestCompose();
    }

    /// <summary>The whole key handling of the screen (vanilla's OnKeyDown is replaced): modal, composer + Tab, Ctrl+V pastes the world config.</summary>
    public void ScreenKeyDown(KeyEvent e)
    {
        if (KeyDown(e))
        {
            return;
        }
        bool typing = Screen.ElementComposer?.CurrentTabIndexElement is GuiElementEditableTextBase { HasFocus: true };
        BaseKeyDown(e);
        if (!e.Handled && !typing && e.CtrlPressed && e.KeyCode == PasteKeyCode)
        {
            e.Handled = true;
            Defer(PasteSettings);
        }
    }

    /// <summary>The playstyle changed (feature prefix on vanilla's onPlayStyleChanged): vanilla's data part, without its controls.</summary>
    public void PlaystyleChangedData(string code)
    {
        Wcu.WorldConfigsCustom.Clear();
        Wcu.selectPlayStyle(code);
    }
}
