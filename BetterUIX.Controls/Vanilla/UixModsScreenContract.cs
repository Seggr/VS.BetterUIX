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

    // ---------- optional members (not in Members: a miss only turns their part off) ----------

    /// <summary>BetterMods 1.2.15+: <c>ModCardButton.Icon</c> (enum <c>ModCardIcon</c>, read by member name; <see cref="UixModCardIconButtons.Map"/>).</summary>
    public const string ModCardButtonIcon = "Icon";

    /// <summary>BetterMods 1.2.15+: <c>ModCardButton.Tooltip</c> (VTML hover text of one button).</summary>
    public const string ModCardButtonTooltip = "Tooltip";

    /// <summary>
    /// BetterMods 1.2.15+: <c>ModCardButton.Kind</c> (enum <c>ModCardActionKind</c>, read by member name; <see cref="UixModCardActions.MapKind"/>):
    /// what the button does, in every language. Missing = its English label decides.
    /// </summary>
    public const string ModCardButtonActionKind = "Kind";

    /// <summary>BetterMods 1.2.15+: <c>ModCardButton.Busy</c> (bool): the button's action is running ("Updating...", "Fixing...").</summary>
    public const string ModCardButtonBusy = "Busy";

    /// <summary>BetterMods 1.2.15+: <c>ModCardButton.UpdateVersion</c> (string): the version an update button offers.</summary>
    public const string ModCardButtonUpdateVersion = "UpdateVersion";

    /// <summary>
    /// BetterMods 1.2.15+: <c>ModsScreenProfileUi.UpdateButtonInstalls</c> (static bool): the update header button installs ("Update all")
    /// rather than checks. Missing = its English text decides.
    /// </summary>
    public const string UpdateButtonInstalls = "UpdateButtonInstalls";

    /// <summary>BetterMods 1.2.15+: <c>ModCard.TooltipAt(GuiElementModCell, int, int)</c> (the hovered button's hover text for its card tooltip).</summary>
    public const string ModCardTooltipAt = "TooltipAt";

    /// <summary>
    /// BetterMods' icon button paint contract (public static class, <see cref="ModCardIconsVersion"/> &gt;= 1): <see cref="ModCardIconsDraw"/>,
    /// <see cref="ModCardIconsDrawFrame"/>, <see cref="ModCardIconsDrawHover"/> (device px rect in the context's space).
    /// </summary>
    public const string ModCardIcons = "BetterMods.Gui.ModCardIcons";

    /// <summary><c>public const int Version</c> of <see cref="ModCardIcons"/>: the paint contract version.</summary>
    public const string ModCardIconsVersion = "Version";

    /// <summary><c>static void Draw(Context, ModCardIcon, double x, double y, double width, double height)</c>: the glyph alone.</summary>
    public const string ModCardIconsDraw = "Draw";

    /// <summary><c>static void DrawFrame(Context, double x, double y, double width, double height)</c>: the resting button, baked into the card.</summary>
    public const string ModCardIconsDrawFrame = "DrawFrame";

    /// <summary><c>static void DrawHover(Context, double x, double y, double width, double height)</c>: the hover wash, baked once per size.</summary>
    public const string ModCardIconsDrawHover = "DrawHover";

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
