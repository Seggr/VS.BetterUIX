using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The BetterMods contract of the Mods screen restyle (FEAT-0063): every BetterMods type and member BetterUIX reads or calls by
/// reflection (BetterUIX never references BetterMods' dll). Checked once when the feature is applied; any miss and BetterUIX patches
/// nothing on the screen (BetterMods' own look stays), logged once. Written against BetterMods 1.2.x (1.22 branch).
/// </summary>
public static class UixModsScreenContract
{
    public const string ModIconGate = "BetterMods.Patches.ModIconGate";
    public const string ModCard = "BetterMods.Gui.ModCard";
    public const string ModCardButton = "BetterMods.Gui.ModCardButton";
    public const string ModCellLayout = "BetterMods.Gui.ModCellLayout";
    public const string ModsScreenProfileUi = "BetterMods.Gui.ModsScreenProfileUi";
    public const string PopupClickGate = "BetterMods.Gui.PopupClickGate";
    public const string ProfileTabs = "BetterMods.Gui.GuiElementProfileTabs";
    public const string CardTooltip = "BetterMods.Gui.GuiElementModCardTooltip";
    public const string ProfileStore = "BetterMods.Profiles.ProfileStore";
    public const string ModProfile = "BetterMods.Profiles.ModProfile";

    /// <summary>Every (type, member) pair the restyle needs, in check order.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> Members = new (string, string)[]
    {
        (ModIconGate, "Enabled"),
        (ModIconGate, "DrawIcon"),
        (ModIconGate, "DrawTitle"),
        (ModIconGate, "DrawDetail"),
        (ModCard, "States"),
        (ModCard, "Layout"),
        (ModCard, "IsOverControl"),
        (ModCardButton, "Label"),
        (ModCardButton, "Style"),
        (ModCardButton, "Clickable"),
        (ModCardButton, "OnClick"),
        (ModCellLayout, "TryGetVersionZone"),
        (ModCellLayout, "HasVersionPicker"),
        (ModsScreenProfileUi, "GroupFor"),
        (ModsScreenProfileUi, "OpenVersionMenu"),
        (ModsScreenProfileUi, "PopupOpen"),
        (ModsScreenProfileUi, "ViewedProfileId"),
        (ModsScreenProfileUi, "TabsElementKey"),
        (ModsScreenProfileUi, "NoticeKey"),
        (ModsScreenProfileUi, "SelfNoticeKey"),
        (ModsScreenProfileUi, "ApplyButtonKey"),
        (ModsScreenProfileUi, "UpdateButtonKey"),
        (PopupClickGate, "ClickConsumed"),
        (ProfileTabs, "RenderInteractiveElements"),
        (ProfileTabs, "TryGetTabRect"),
        (CardTooltip, "RenderInteractiveElements"),
        (ProfileStore, "Profiles"),
        (ProfileStore, "ActiveProfile"),
        (ModProfile, "Id"),
        (ModProfile, "Name"),
    };

    /// <summary>
    /// The pairs <paramref name="exists"/> does not find (type name, member name; a missing type reports every one of its members).
    /// Empty = the contract holds.
    /// </summary>
    public static IReadOnlyList<string> Missing(Func<string, string, bool> exists)
    {
        ArgumentNullException.ThrowIfNull(exists);
        var missing = new List<string>();
        foreach ((string type, string member) in Members)
        {
            bool found;
            try
            {
                found = exists(type, member);
            }
            catch (Exception)
            {
                found = false;
            }
            if (!found)
            {
                missing.Add(type + "." + member);
            }
        }
        return missing;
    }
}
