using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Vanilla;

/// <summary>
/// Builds the BetterUIX layout of the vanilla waypoint dialogs into their <c>SingleComposer</c> (same composer key, so
/// vanilla's composer is replaced): card surface, title bar (drag) + close button, name input, Pinned switch
/// (+ "Suggest saved" for Add), colour and icon <see cref="UixChoiceGrid"/>s, Cancel / (Delete) / Save. The dialog logic
/// is the ported vanilla logic in <see cref="UixWaypointAddForm"/> / <see cref="UixWaypointEditForm"/>; commands are built
/// by <see cref="UixWaypointCommands"/> and sent exactly like vanilla. The name editor keeps vanilla's key
/// <c>"nameInput"</c> (it is a <see cref="GuiElementTextInput"/>), so <c>GetTextInput("nameInput")</c> still works; the
/// other parts use <c>betteruix-*</c> keys because their types differ from vanilla's.
/// </summary>
internal static class UixWaypointDialogs
{
    public const string NameInputKey = "nameInput";
    private const string SurfaceKey = "betteruix-surface";
    private const string CloseKey = "betteruix-close";
    private const string TitleBarKey = "betteruix-titlebar";
    private const string NameLabelKey = "betteruix-name-label";
    private const string NameChromeKey = "betteruix-name";
    private const string PinnedKey = "betteruix-pinned";
    private const string SuggestKey = "betteruix-suggest";
    private const string ColorLabelKey = "betteruix-color-label";
    private const string ColorGridKey = "betteruix-colors";
    private const string ColorTipKey = "betteruix-colors-tip";
    private const string IconLabelKey = "betteruix-icon-label";
    private const string IconGridKey = "betteruix-icons";
    private const string CancelKey = "betteruix-cancel";
    private const string DeleteKey = "betteruix-delete";
    private const string SaveKey = "betteruix-save";

    /// <summary>Restyles a vanilla <see cref="GuiDialogAddWayPoint"/> right after its own <c>ComposeDialog</c>.</summary>
    public static void ComposeAdd(GuiDialogAddWayPoint dialog, ICoreClientAPI capi)
    {
        string[] icons = ReadField<string[]>(dialog, typeof(GuiDialogAddWayPoint), "icons");
        int[] colors = ReadField<int[]>(dialog, typeof(GuiDialogAddWayPoint), "colors");
        bool suggestSaved = AccessTools.Field(typeof(GuiDialogAddWayPoint), "autoSuggestSavedNames")?.GetValue(dialog) as bool? ?? true;
        var form = new UixWaypointAddForm(icons, colors)
        {
            AutoSuggestSavedNames = suggestSaved,
            SavedNameLookup = (icon, color) =>
                GuiDialogAddWayPoint.SavedNames.TryGetValue(UixWaypointCommands.SavedNameKey(icon, color), out string? name) ? name : null,
            Translate = key => Lang.HasTranslation(key) ? Lang.Get(key) : null,
        };

        Parts parts = Build(capi, dialog, Lang.Get("Add waypoint"), form.Colors, form.SelectedColorIndex, form.Icons,
            form.SelectedIconIndex, suggest: suggestSaved, withSuggest: true, withDelete: false);
        var field = new NameField(parts.Name, parts.Save);

        bool Save()
        {
            Vec3d? pos = dialog.WorldPos;
            if (pos is null)
            {
                return false;
            }
            string name = parts.Name.Editor.GetText();
            capi.SendChatMessage(form.SaveCommand(name, parts.Pinned.Checked, pos.X, pos.Y, pos.Z));
            dialog.TryClose();
            // Vanilla SaveWaypointName + StoreSavedNames.
            GuiDialogAddWayPoint.SavedNames[form.SavedNameKey] = name;
            GuiDialogAddWayPoint.StoreSavedNames(capi.Logger);
            return true;
        }

        void RefreshTip() => parts.ColorTip!.Text = form.ColorTooltip(parts.Colors.HoveredIndex) ?? "";

        parts.Name.OnTextChanged = text => form.OnNameChanged(field, text);
        parts.Colors.OnSelected = index => form.OnColorSelected(field, index);
        parts.Colors.OnHoverChanged = _ => RefreshTip();
        parts.Icons.OnSelected = index =>
        {
            form.OnIconSelected(field, index);
            RefreshTip();
        };
        parts.Suggest!.OnChanged = on =>
        {
            form.OnAutoSuggestToggled(on);
            RefreshTip();
        };
        Wire(dialog, parts, Save, onDelete: null);
        parts.Save.Enabled = false;
    }

    /// <summary>Restyles a vanilla <see cref="GuiDialogEditWayPoint"/> right after its own <c>ComposeDialog</c>.</summary>
    public static void ComposeEdit(GuiDialogEditWayPoint dialog, ICoreClientAPI capi)
    {
        Waypoint waypoint = dialog.Waypoint ?? throw new InvalidOperationException("The dialog has no waypoint.");
        int index = dialog.WpIndex;
        // Vanilla's ComposeDialog has already appended the waypoint's colour to its list when it was missing.
        string[] icons = ReadField<string[]>(dialog, typeof(GuiDialogEditWayPoint), "icons");
        int[] colors = ReadField<int[]>(dialog, typeof(GuiDialogEditWayPoint), "colors");
        var form = new UixWaypointEditForm(icons, colors, waypoint.Icon, waypoint.Color);

        Parts parts = Build(capi, dialog, Lang.Get("Modify waypoint"), form.Colors, form.ColorIndex, form.Icons, form.IconIndex,
            suggest: false, withSuggest: false, withDelete: true);
        var field = new NameField(parts.Name, parts.Save);

        bool Save()
        {
            capi.SendChatMessage(form.SaveCommand(index, parts.Pinned.Checked, parts.Name.Editor.GetText()));
            dialog.TryClose();
            return true;
        }

        bool Delete()
        {
            capi.SendChatMessage(UixWaypointEditForm.DeleteCommand(index));
            dialog.TryClose();
            return true;
        }

        parts.Name.OnTextChanged = text => field.SaveEnabled = UixWaypointCommands.CanSave(text);
        // Like vanilla, a pick changes the client-side waypoint right away (Save sends it, Cancel does not revert it).
        parts.Colors.OnSelected = i =>
        {
            form.SelectColor(i);
            waypoint.Color = form.Color;
        };
        parts.Icons.OnSelected = i =>
        {
            form.SelectIcon(i);
            waypoint.Icon = form.Icon;
        };
        Wire(dialog, parts, Save, Delete);
        // Vanilla sets the values after composing; SetValue raises the change handler, which sets the Save state.
        field.SetText(waypoint.Title ?? "");
        parts.Pinned.Checked = waypoint.Pinned;
    }

    private static T ReadField<T>(object instance, Type type, string name) where T : class
        => AccessTools.Field(type, name)?.GetValue(instance) as T
            ?? throw new MissingFieldException(type.Name, name);

    private sealed class Parts
    {
        public required GuiComposer Composer { get; init; }
        public required UixTextInput Name { get; init; }
        public required UixButton Save { get; init; }
        public required UixButton Cancel { get; init; }
        public UixButton? Delete { get; init; }
        public required UixSwitch Pinned { get; init; }
        public UixSwitch? Suggest { get; init; }
        public required UixChoiceGrid Colors { get; init; }
        public UixTooltip? ColorTip { get; init; }
        public required UixChoiceGrid Icons { get; init; }
    }

    /// <summary>Adapter between the form logic and the composed name input / Save button.</summary>
    private sealed class NameField : IUixWaypointNameField
    {
        private readonly UixTextInput input;
        private readonly UixButton save;

        public NameField(UixTextInput input, UixButton save)
        {
            this.input = input;
            this.save = save;
        }

        public string Text => input.Editor.GetText();

        // GuiElementEditableTextBase.SetValue raises OnTextChanged synchronously, like vanilla's text input.
        public void SetText(string text) => input.Editor.SetValue(text);

        public bool SaveEnabled
        {
            get => save.Enabled;
            set => save.Enabled = value;
        }
    }

    /// <summary>Creates, composes and installs the composer (vanilla's is disposed by the same-key create).</summary>
    private static Parts Build(ICoreClientAPI capi, GuiDialog dialog, string title, IReadOnlyList<int> colors, int colorIndex,
        IReadOnlyList<string> icons, int iconIndex, bool suggest, bool withSuggest, bool withDelete)
    {
        GuiComposer previous = dialog.SingleComposer;
        string composerKey = previous.DialogName;
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

        const double pad = UixWaypointDialogLayout.Padding;
        const double contentWidth = UixWaypointDialogLayout.ContentWidth;
        double width = UixWaypointDialogLayout.DialogWidth;
        double line = UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        double inputHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        double buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        double switchRow = Math.Max(UixFormMetrics.SwitchHeight, line);
        float colorHeight = UixChoiceGrid.MeasureHeight(contentWidth, colors.Count, UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap);
        float iconHeight = UixChoiceGrid.MeasureHeight(contentWidth, icons.Count, UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap);

        double y = UixWaypointDialogLayout.ContentTop;
        double nameY = y;
        y += inputHeight + UixWaypointDialogLayout.RowGap;
        double switchY = y;
        y += switchRow + UixWaypointDialogLayout.RowGap;
        double colorLabelY = y;
        y += line + UixWaypointDialogLayout.LabelGap;
        double colorY = y;
        // The selected swatch's ring sticks out by RingOffset + 2.
        y += colorHeight + UixWaypointDialogLayout.RowGap + UixChoiceGrid.RingOffset + 2;
        double iconLabelY = y;
        y += line + UixWaypointDialogLayout.LabelGap;
        double iconY = y;
        y += iconHeight + UixWaypointDialogLayout.RowGap + 4;
        double buttonY = y;
        double height = buttonY + buttonHeight + pad;

        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog
            .WithAlignment(EnumDialogArea.CenterMiddle)
            .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0);
        bool immersive = capi.Settings.Bool["immersiveMouseMode"];
        GuiComposer composer = capi.Gui.CreateCompo(composerKey, dialogBounds);

        composer.AddUixCard(ElementBounds.Fixed(0, 0, width, height), elevation: 4f, key: SurfaceKey);
        // The close button goes before the full-width draggable title bar: presses are offered in add order.
        composer.AddUixButton("", () => dialog.TryClose(),
            ElementBounds.Fixed(width - UixWaypointDialogLayout.CloseRightInset - UixWaypointDialogLayout.CloseSize,
                (UixWaypointDialogLayout.TitleBarHeight - 1 - UixWaypointDialogLayout.CloseSize) / 2,
                UixWaypointDialogLayout.CloseSize, UixWaypointDialogLayout.CloseSize),
            UixButtonVariant.Ghost, UixButtonSize.Sm, key: CloseKey, icon: UixIcon.Close);
        composer.AddInteractiveElement(
            new UixTitleBar(capi, ElementBounds.Fixed(0, 0, width, UixWaypointDialogLayout.TitleBarHeight), title, divider: true, draggable: !immersive)
            {
                OnDrag = immersive ? null : (dx, dy) => MoveBy(capi, dialog, dx, dy),
            },
            TitleBarKey);

        // Name row. Vanilla focuses the name input on compose (its first focusable); here the close button comes first,
        // so the editor is focused explicitly after composing.
        composer.AddUixLabel(Lang.Get("Name"),
            ElementBounds.Fixed(pad, nameY + (inputHeight - line) / 2, UixWaypointDialogLayout.LabelWidth, line), UixTextSize.Sm, key: NameLabelKey);
        var name = new UixTextInput(capi,
            ElementBounds.Fixed(pad + UixWaypointDialogLayout.LabelWidth, nameY, contentWidth - UixWaypointDialogLayout.LabelWidth, inputHeight),
            null, null, null, UixInputSize.Md);
        composer.AddInteractiveElement(name.Editor, NameInputKey);
        composer.AddInteractiveElement(name, NameChromeKey);

        var pinned = new UixSwitch(capi, Lang.Get("Pinned"), false, null, ElementBounds.Fixed(pad, switchY, 0, 0));
        composer.AddInteractiveElement(pinned, PinnedKey);
        UixSwitch? suggestSwitch = null;
        if (withSuggest)
        {
            suggestSwitch = new UixSwitch(capi, Lang.Get("Suggest saved"), suggest, null, ElementBounds.Fixed(pad + Math.Floor(contentWidth / 2), switchY, 0, 0)); // whole units (R9)
            composer.AddInteractiveElement(suggestSwitch, SuggestKey);
        }

        composer.AddUixLabel(Lang.Get("waypoint-color"), ElementBounds.Fixed(pad, colorLabelY, contentWidth, line), UixTextSize.Sm, key: ColorLabelKey);
        UixColor[] swatches = colors.Select(c => UixColor.FromBytes((byte)(c >> 16), (byte)(c >> 8), (byte)c)).ToArray();
        var colorGrid = new UixChoiceGrid(capi, ElementBounds.Fixed(pad, colorY, contentWidth, colorHeight), colors.Count,
            UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap, swatches, null, colorIndex);
        composer.AddInteractiveElement(colorGrid, ColorGridKey);
        UixTooltip? colorTip = null;
        if (withSuggest)
        {
            colorTip = new UixTooltip(capi, colorGrid, "");
            composer.AddInteractiveElement(colorTip, ColorTipKey);
        }

        composer.AddUixLabel(Lang.Get("Icon"), ElementBounds.Fixed(pad, iconLabelY, contentWidth, line), UixTextSize.Sm, key: IconLabelKey);
        var white = new double[] { 1, 1, 1, 1 };
        var iconGrid = new UixChoiceGrid(capi, ElementBounds.Fixed(pad, iconY, contentWidth, iconHeight), icons.Count,
            UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap, null,
            (i, ctx, x, yy, size) => capi.Gui.Icons.DrawIcon(ctx, "wp" + icons[i].UcFirst(), x, yy, size, size, white), iconIndex);
        composer.AddInteractiveElement(iconGrid, IconGridKey);

        // Cancel left, Delete centred, Save right: the design width (vanilla 100) is a minimum, grown to each label at the drawn font (UI
        // font weight included) and fitted into the content row (UixRowFit).
        string cancelText = Lang.Get("general-cancel");
        string deleteText = Lang.Get("Delete");
        string saveText = Lang.Get("general-save");
        float bw = (float)UixWaypointDialogLayout.ButtonWidth;
        float Measure(string t) => (float)UixButton.MeasureWidth(t, null, UixButtonSize.Md, theme);
        float[] design = withDelete ? new[] { bw, bw, bw } : new[] { bw, bw };
        float[] required = withDelete
            ? new[] { Measure(cancelText), Measure(deleteText), Measure(saveText) }
            : new[] { Measure(cancelText), Measure(saveText) };
        UixRect[] row = UixRowFit.Row(design, required, 1, 1, (float)pad, (float)buttonY, (float)contentWidth, (float)buttonHeight,
            UixGapRoles.ButtonRow);
        static ElementBounds Fixed(UixRect r) => ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);
        var cancel = new UixButton(capi, cancelText, null, Fixed(row[0]), UixButtonVariant.Outline, UixButtonSize.Md);
        composer.AddInteractiveElement(cancel, CancelKey);
        UixButton? delete = null;
        if (withDelete)
        {
            delete = new UixButton(capi, deleteText, null, Fixed(row[1]), UixButtonVariant.Danger, UixButtonSize.Md);
            composer.AddInteractiveElement(delete, DeleteKey);
        }
        // Added enabled so it gets a tab index; the caller sets the vanilla initial state after composing.
        var save = new UixButton(capi, saveText, null, Fixed(row[^1]), UixButtonVariant.Primary, UixButtonSize.Md);
        composer.AddInteractiveElement(save, SaveKey);

        composer.Compose(focusFirstElement: false);
        dialog.SingleComposer = composer;
        composer.FocusElement(name.Editor.TabIndex);
        return new Parts
        {
            Composer = composer,
            Name = name,
            Save = save,
            Cancel = cancel,
            Delete = delete,
            Pinned = pinned,
            Suggest = suggestSwitch,
            Colors = colorGrid,
            ColorTip = colorTip,
            Icons = iconGrid,
        };
    }

    /// <summary>Button handlers and Enter-to-save on the name editor (only while Save is enabled).</summary>
    private static void Wire(GuiDialog dialog, Parts parts, ActionConsumable onSave, ActionConsumable? onDelete)
    {
        parts.Cancel.OnClick = () => dialog.TryClose();
        parts.Save.OnClick = onSave;
        if (parts.Delete is not null)
        {
            parts.Delete.OnClick = onDelete;
        }
        parts.Name.TextEditor.KeyFilter = args =>
        {
            if (args.KeyCode is not ((int)GlKeys.Enter or (int)GlKeys.KeypadEnter) || !parts.Save.Enabled)
            {
                return false;
            }
            onSave();
            return true;
        };
    }

    /// <summary>Drags the dialog by an unscaled delta, keeping its title reachable on screen (as the container dialog does).</summary>
    private static void MoveBy(ICoreClientAPI capi, GuiDialog dialog, double dx, double dy)
    {
        GuiComposer? composer = dialog.SingleComposer;
        if (composer is null)
        {
            return;
        }
        ElementBounds b = composer.Bounds;
        b.fixedOffsetX += dx;
        b.fixedOffsetY += dy;
        b.CalcWorldBounds();

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float x = (float)(b.renderX / scale);
        float y = (float)(b.renderY / scale);
        (float cx, float cy) = UixDragLogic.Clamp(x, y, (float)(b.OuterWidth / scale),
            capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale);
        if (cx != x || cy != y)
        {
            b.fixedOffsetX += cx - x;
            b.fixedOffsetY += cy - y;
            b.CalcWorldBounds();
        }
    }
}
