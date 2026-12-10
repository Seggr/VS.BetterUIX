using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX version of a generic JSON dialog (batch 7c, <see cref="GuiJsonDialog"/>: the teleporter manager and WorldEdit's tool bar,
/// settings, controls and tool options) in vanilla's layout and footprint (<see cref="UixJsonDialogLayout"/>) on a themed card without a title
/// bar, under vanilla's composer key <c>cmdDlg</c> + code. Every element vanilla (<c>ReloadValues</c>, WorldEdit's
/// <c>GetNumberInput("numberinput-5")</c>) or another caller reads by key keeps its exact <c>&lt;type&gt;-&lt;n&gt;</c> key and a castable type:
/// <c>slider-n</c> = <see cref="UixSliderControl"/>, <c>switch-n</c> = vanilla <see cref="GuiElementSwitch"/> (tier B restyle), <c>input-n</c> =
/// <see cref="UixTextEditor"/> (inside a <see cref="UixTextInput"/> chrome), <c>numberinput-n</c> = <see cref="UixNumberEditor"/>,
/// <c>dropdown-n</c> = <see cref="UixDropDown"/>, <c>togglebuttons-n-i</c> = <see cref="UixToggleButton"/>, <c>tooltip-&lt;code&gt;</c> = vanilla
/// <see cref="GuiElementHoverText"/> in the theme font. Values come from the dialog's <c>OnGet</c> and changes go to its <c>OnSet</c> exactly as
/// vanilla's handlers do. Exceptions propagate to <see cref="JsonDialogPatch"/> (vanilla's compose then runs). Labels and texts are dynamic
/// texts (interactive), never static texts: the card is drawn per frame over the composer's static texture and would hide them.
/// </summary>
internal static class UixJsonDialogs
{
    /// <summary>Vanilla's composer key prefix (<c>"cmdDlg" + settings.Code</c>).</summary>
    public const string ComposerPrefix = "cmdDlg";

    // Our keys (vanilla's text, label and button elements have no key).
    public const string CardKey = "betteruix-json-card";
    public const string LabelKeyPrefix = "betteruix-json-label-";
    public const string TextKeyPrefix = "betteruix-json-text-";
    public const string ButtonKeyPrefix = "betteruix-json-button-";
    public const string InputChromeKeyPrefix = "betteruix-json-input-";

    private static readonly AccessTools.FieldRef<GuiJsonDialog, JsonDialogSettings>? SettingsRef =
        AccessTools.Field(typeof(GuiJsonDialog), "settings") is null ? null : AccessTools.FieldRefAccess<GuiJsonDialog, JsonDialogSettings>("settings");

    /// <summary>The replaced method: <c>GuiJsonDialog.ComposeDialog(bool)</c>.</summary>
    public static readonly MethodInfo? ComposeMethod = AccessTools.DeclaredMethod(typeof(GuiJsonDialog), nameof(GuiJsonDialog.ComposeDialog), new[] { typeof(bool) });

    /// <summary>The first vanilla member the renderer needs that was not found (another game version), or null.</summary>
    public static string? MissingMember()
        => ComposeMethod is null ? "GuiJsonDialog.ComposeDialog(bool)" : SettingsRef is null ? "GuiJsonDialog.settings" : null;

    /// <summary>The dialog's settings (vanilla private <c>settings</c>).</summary>
    public static JsonDialogSettings? SettingsOf(GuiJsonDialog dialog) => SettingsRef is null ? null : SettingsRef(dialog);

    /// <summary>Composes our dialog and installs it like vanilla (<c>Composers["cmdDlg" + code]</c>).</summary>
    public static void Compose(GuiJsonDialog dialog, JsonDialogSettings settings, ICoreClientAPI capi, bool focusFirstElement)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        JsonDialogPlan plan = Plan(settings, theme);
        // Vanilla's dialog bounds (alignment, position, the 10 px margin), sized to our card instead of fitted to the children.
        ElementBounds bounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(settings.Alignment).WithFixedPadding(UixJsonDialogLayout.DialogMargin)
            .WithScale(settings.SizeMultiplier).WithFixedPosition(settings.PosX, settings.PosY);
        bounds.BothSizing = ElementSizing.Fixed;
        bounds.fixedWidth = plan.Geometry.CardWidth;
        bounds.fixedHeight = plan.Geometry.CardHeight;
        string key = ComposerPrefix + settings.Code;
        GuiComposer composer = capi.Gui.CreateCompo(key, bounds);
        AddContent(composer, capi, settings, plan, ToolDialogOrigin.Dialog, theme);
        dialog.Composers[key] = composer.Compose(focusFirstElement);
    }

    /// <summary>The measured layout of a dialog (elements in vanilla's order, paired with their geometry).</summary>
    internal sealed record JsonDialogPlan(UixJsonDialogGeometry Geometry, IReadOnlyList<DialogElement> Elements, float SizeMultiplier, float LabelLineHeight);

    /// <summary>Measures the labels in the theme font and lays the dialog out like vanilla.</summary>
    public static JsonDialogPlan Plan(JsonDialogSettings settings, UixTheme theme)
    {
        float m = Multiplier(settings);
        CairoFont labelFont = LabelFont(theme, m);
        float lineHeight = (float)(labelFont.GetFontExtents().Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));
        var rows = new List<UixJsonRowSpec>();
        var elements = new List<DialogElement>();
        foreach (DialogRow row in settings.Rows)
        {
            var specs = new List<UixJsonElementSpec>();
            foreach (DialogElement e in row.Elements)
            {
                float labelWidth = e.Label is null ? 0f
                    : UixJsonDialogLayout.LabelWidth(labelFont.GetTextExtents(Lang.Get(e.Label)).Width, UixPixel.SafeScale(RuntimeEnv.GUIScale), m);
                specs.Add(new UixJsonElementSpec(e.Width, e.Height, e.PaddingLeft, labelWidth, KindOf(e), e.Icons?.Length ?? 0));
                elements.Add(e);
            }
            rows.Add(new UixJsonRowSpec(row.TopPadding, row.BottomPadding, specs));
        }
        return new JsonDialogPlan(UixJsonDialogLayout.Compute(rows, m, settings.Padding, lineHeight), elements, m, lineHeight);
    }

    private static UixJsonElementKind KindOf(DialogElement e) => e.Type switch
    {
        EnumDialogElementType.Switch => UixJsonElementKind.Switch,
        EnumDialogElementType.Button when e.Icon is null => UixJsonElementKind.TextButton,
        EnumDialogElementType.Select or EnumDialogElementType.DynamicSelect when e.Mode != EnumDialogElementMode.DropDown =>
            e.Icons is { Length: > 0 } ? UixJsonElementKind.ToggleGroup : UixJsonElementKind.None,
        _ => UixJsonElementKind.Control,
    };

    private static float Multiplier(JsonDialogSettings settings)
        => (float)(double.IsFinite(settings.SizeMultiplier) && settings.SizeMultiplier > 0 ? settings.SizeMultiplier : 1.0);

    private static CairoFont LabelFont(UixTheme theme, float m)
        => UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm * m, theme.Colors.Text);

    /// <summary>
    /// Adds the card and every element of <paramref name="plan"/> at <paramref name="o"/> (dialog: origin 0, vanilla keys; showcase: offset and a
    /// key suffix). Handlers read <c>settings.OnSet</c> when they fire, like vanilla's.
    /// </summary>
    public static void AddContent(GuiComposer composer, ICoreClientAPI capi, JsonDialogSettings settings, JsonDialogPlan plan, ToolDialogOrigin o,
        UixTheme theme)
    {
        UixJsonDialogGeometry g = plan.Geometry;
        float m = plan.SizeMultiplier;
        composer.AddUixCard(o.Bounds(new UixRect(0f, 0f, g.CardWidth, g.CardHeight)), elevation: 4f, key: o.Key(CardKey));
        for (int i = 0; i < plan.Elements.Count; i++)
        {
            AddElement(composer, capi, settings, plan.Elements[i], g.Elements[i], m, plan.LabelLineHeight, o, theme);
        }
    }

    private static void AddElement(GuiComposer composer, ICoreClientAPI capi, JsonDialogSettings settings, DialogElement e, UixJsonElementGeometry geo,
        float m, float labelLineHeight, ToolDialogOrigin o, UixTheme theme)
    {
        int n = geo.Key;
        if (e.Label is not null)
        {
            // Dynamic (interactive) text: a static text would sit in the static texture under the per-frame card (invisible).
            composer.AddDynamicText(Lang.Get(e.Label), LabelFont(theme, m), o.Bounds(UixJsonDialogLayout.LabelTextRect(geo.Label, labelLineHeight, m)),
                o.Key(LabelKeyPrefix + n));
            if (e.Tooltip is not null)
            {
                AddTooltip(composer, Lang.Get(e.Tooltip), o.Bounds(geo.LabelHover), o.Key("tooltip-" + e.Code), theme, m);
            }
        }
        string? current = settings.OnGet?.Invoke(e.Code);
        ElementBounds control = o.Bounds(geo.Control);
        switch (e.Type)
        {
            case EnumDialogElementType.Slider:
            {
                string key = o.Key("slider-" + n);
                composer.AddUixSliderControl(value =>
                {
                    settings.OnSet?.Invoke(e.Code, value.ToString() ?? "");
                    return true;
                }, control, key);
                int.TryParse(current, out int result);
                composer.GetSlider(key).SetValues(result, e.MinValue, e.MaxValue, e.Step);
                composer.GetSlider(key).Scale = m;
                break;
            }
            case EnumDialogElementType.Switch:
            {
                string key = o.Key("switch-" + n);
                composer.AddSwitch(on => settings.OnSet?.Invoke(e.Code, on ? "1" : "0"), control, key, UixJsonDialogLayout.SwitchSize * m,
                    UixJsonDialogLayout.SwitchPadding * m);
                composer.GetSwitch(key).SetValue(current == "1");
                break;
            }
            case EnumDialogElementType.Input:
            {
                var input = new UixTextInput(capi, control, current ?? "", null, text => settings.OnSet?.Invoke(e.Code, text), UixInputSize.Sm);
                composer.AddInteractiveElement(input.Editor, o.Key("input-" + n));
                composer.AddInteractiveElement(input, o.Key(InputChromeKeyPrefix + n));
                break;
            }
            case EnumDialogElementType.NumberInput:
            {
                CairoFont font = UixNumberEditor.EditorFont();
                font.UnscaledFontsize *= m;
                composer.AddInteractiveElement(new UixNumberEditor(capi, control, text => settings.OnSet?.Invoke(e.Code, text), font)
                {
                    InitialText = current ?? "",
                }, o.Key("numberinput-" + n));
                break;
            }
            case EnumDialogElementType.Button:
                if (e.Icon is not null)
                {
                    composer.AddUixIconButton(e.Icon, _ => settings.OnSet?.Invoke(e.Code, null), control, o.Key(ButtonKeyPrefix + n),
                        UixComposerExtensions.VanillaControlFont(m));
                }
                else
                {
                    UixButtonSize size = geo.Control.Height >= UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height ? UixButtonSize.Md : UixButtonSize.Sm;
                    composer.AddUixTextButton(Lang.Get(e.Text), () =>
                    {
                        settings.OnSet?.Invoke(e.Code, null);
                        return true;
                    }, control, UixButtonVariant.Secondary, size, key: o.Key(ButtonKeyPrefix + n));
                }
                if (e.Tooltip is not null && e.Label is null)
                {
                    AddTooltip(composer, Lang.Get(e.Tooltip), o.Bounds(geo.Control), o.Key("tooltip-" + e.Code), theme, m);
                }
                break;
            case EnumDialogElementType.Text:
                if (geo.Control.Width > 0f)
                {
                    CairoFont textFont = UixFonts.Create(theme.Typography, e.FontSize, UixFontWeight.Medium, theme.Colors.Text);
                    float textLine = (float)(textFont.GetFontExtents().Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));
                    // Dynamic (interactive) text like the labels; it clips to its bounds, so at least one line tall.
                    composer.AddDynamicText(Lang.Get(e.Text), textFont,
                        o.Bounds(geo.Control with { Height = Math.Max(geo.Control.Height, textLine) }), o.Key(TextKeyPrefix + n));
                }
                break;
            case EnumDialogElementType.Select:
            case EnumDialogElementType.DynamicSelect:
                AddSelect(composer, settings, e, geo, current, m, o, theme);
                break;
        }
    }

    private static void AddSelect(GuiComposer composer, JsonDialogSettings settings, DialogElement e, UixJsonElementGeometry geo, string? current, float m,
        ToolDialogOrigin o, UixTheme theme)
    {
        int n = geo.Key;
        string[] values = e.Values;
        string[] names = e.Names;
        string? value = current;
        if (e.Type == EnumDialogElementType.DynamicSelect)
        {
            (values, names, value) = UixJsonDialogLayout.SplitDynamicSelect(current!);
        }
        names = names.Select(s => Lang.Get(s)).ToArray();
        int selected = Array.FindIndex(values, w => w.Equals(value));
        if (e.Mode == EnumDialogElementMode.DropDown)
        {
            string key = o.Key("dropdown-" + n);
            composer.AddUixDropDown(values, names, selected, (newValue, _) => settings.OnSet?.Invoke(e.Code, newValue), o.Bounds(geo.Control), key,
                UixComposerExtensions.VanillaControlFont());
            GuiElementDropDown dropDown = composer.GetDropDown(key);
            dropDown.Scale = m;
            dropDown.Font.UnscaledFontsize *= m;
            return;
        }
        if (e.Icons is not { Length: > 0 } icons)
        {
            return;
        }
        string groupKey = o.Key("togglebuttons-" + n);
        ElementBounds[] bounds = geo.Toggles.Select(o.Bounds).ToArray();
        CairoFont font = UixComposerExtensions.VanillaControlFont(m);
        composer.AddUixIconToggleButtons(icons, font, index => settings.OnSet?.Invoke(e.Code, e.Values[index]), bounds, groupKey);
        if (!string.IsNullOrEmpty(value))
        {
            composer.ToggleButtonsSetValue(groupKey, selected);
        }
        if (e.Tooltips is not null)
        {
            for (int i = 0; i < e.Tooltips.Length && i < geo.Toggles.Count; i++)
            {
                AddTooltip(composer, Lang.Get(e.Tooltips[i]), o.Bounds(geo.Toggles[i]), o.Suffix.Length > 0 ? o.Key($"betteruix-json-tip-{n}-{i}") : null,
                    theme, m);
            }
        }
    }

    /// <summary>Vanilla's hover text (350 wide, auto width) in the theme font.</summary>
    private static void AddTooltip(GuiComposer composer, string text, ElementBounds bounds, string? key, UixTheme theme, float m)
    {
        composer.AddHoverText(text, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm * m, theme.Colors.Text), (int)UixJsonDialogLayout.TooltipMaxWidth,
            bounds, key);
        if (key is not null)
        {
            composer.GetHoverText(key).SetAutoWidth(on: true);
        }
    }
}
