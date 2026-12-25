using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using HarmonyLib;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// The in-game config editor. Its controls are the game's (BetterMods 1.2.10 and later wrap them only to clip their drawing), so the global
/// restyles paint them once the wrappers are known as such (<see cref="LegacyRestyle.AcceptWrapper"/>). This asks for the larger switches,
/// the tall sliders with their value and the invalid fields, and colours texts and buttons (Save is the primary one).
/// </summary>
internal static partial class BetterModsIngame
{
    private static string? configComposer;
    private static string? configListKey;
    private static string? configSaveKey;

    private static void ApplyConfig(Patcher patcher)
    {
        configComposer = BetterModsPatcher.Constant(TypeOf(UixBetterModsIngameContract.ConfigDialog), "ComposerName");
        Type editor = TypeOf(UixBetterModsPopupContract.ConfigEditor);
        configListKey = BetterModsPatcher.Constant(editor, "ContainerKey");
        configSaveKey = BetterModsPatcher.Constant(editor, "SaveButtonKey");
        patcher.Patch(ComposerCompose(), prefix: nameof(ConfigComposePrefix));
        foreach (string name in UixBetterModsIngameContract.ClippedControls)
        {
            if (AccessTools.TypeByName(UixBetterModsPopupContract.ClippedPrefix + name) is { } wrapper)
            {
                LegacyRestyle.AcceptWrapper(wrapper);
            }
        }
    }

    public static void ConfigComposePrefix(GuiComposer __instance)
        => Decorate(ConfigName, ConfigOn, __instance, configComposer, static (composer, theme, undo) =>
        {
            Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
            List<GuiElement> rows;
            if (interactive.TryGetValue(configListKey!, out GuiElement? list))
            {
                if (list is not GuiElementContainer container)
                {
                    return false;
                }
                rows = container.Elements;
            }
            else
            {
                rows = new List<GuiElement>(); // a file that could not be read: a message and Cancel only
            }

            Buttons(interactive, configSaveKey, undo);
            DecorateFields(rows, undo); // before the texts change colour
            foreach (GuiElement row in rows)
            {
                switch (row)
                {
                    case GuiElementSwitch sw:
                        undo.Add(() => LegacySwitchPatch.SetLarge(sw, false));
                        LegacySwitchPatch.SetLarge(sw);
                        break;
                    case GuiElementSlider slider:
                        undo.Add(() => LegacySliderPatch.SetTall(slider, false));
                        LegacySliderPatch.SetTall(slider);
                        break;
                    case GuiElementTextButton button:
                        undo.Add(() => LegacyTextButtonPatch.SetClass(button, null));
                        LegacyTextButtonPatch.SetClass(button, UixButtonStyles.ClassName(UixButtonVariant.Outline));
                        break;
                }
            }
            foreach (GuiElement element in staticElements!(composer).Values.Concat(interactive.Values).Concat(rows))
            {
                Text(element, theme, undo);
            }
            return true;
        });

    /// <summary>The fields with an error text below them get the invalid look.</summary>
    private static void DecorateFields(List<GuiElement> rows, ComposerUndo undo)
    {
        List<UixBetterModsRowElement> kinds = rows.ConvertAll(static row => row switch
        {
            GuiElementTextInput => UixBetterModsRowElement.Field,
            GuiElementSwitch or GuiElementSlider or GuiElementDropDown => UixBetterModsRowElement.Control,
            _ when RoleOf(row) == UixBetterModsTextRole.Error => UixBetterModsRowElement.Error,
            _ => UixBetterModsRowElement.Other,
        });
        foreach (int i in UixBetterModsEditorRows.InvalidFields(kinds))
        {
            var field = (GuiElementTextInput)rows[i];
            undo.Add(() => LegacyTextInputPatch.SetClass(field, null));
            LegacyTextInputPatch.SetClass(field, UixFormStyles.InputInvalidClass);
        }
    }
}
