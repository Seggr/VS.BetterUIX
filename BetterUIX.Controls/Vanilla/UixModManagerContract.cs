using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The extra BetterMods members the mod manager layout of the Mods screen (<see cref="UixModManagerLayout"/>) reads or patches by
/// reflection, on top of <see cref="UixModsScreenContract"/>. Checked when the feature is applied: any miss and only the layout is
/// left out (logged once); the paint-only restyle still applies. Written against BetterMods 1.2.x (1.22 branch).
/// </summary>
public static class UixModManagerContract
{
    public const string ModListToolbar = "BetterMods.Gui.ModListToolbar";
    public const string ProfileShareUi = "BetterMods.Gui.ProfileShareUi";
    public const string BulkToggle = "BetterMods.Gui.GuiElementBulkToggle";

    /// <summary>Every (type, member) pair the layout needs, in check order.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> Members = new (string, string)[]
    {
        (UixModsScreenContract.ModsScreenProfileUi, "BrowseButtonKey"),
        (UixModsScreenContract.ModsScreenProfileUi, "UpdateStatusKey"),
        (UixModsScreenContract.ModsScreenProfileUi, "QueuedInstallButtonKey"),
        (UixModsScreenContract.ModsScreenProfileUi, "OtherConfigsButtonKey"),
        (UixModsScreenContract.ModsScreenProfileUi, "AllEntries"),
        (UixModsScreenContract.ModsScreenProfileUi, "SuppressNextViewReset"),
        (UixModsScreenContract.ModsScreenProfileUi, "ReloadShownCells"),
        (UixModsScreenContract.ModsScreenProfileUi, "RefreshToolbar"),
        (ModListToolbar, "FilterKey"),
        (ModListToolbar, "SortKey"),
        (ModListToolbar, "CountKey"),
        (ModListToolbar, "ToggleKey"),
        (ProfileShareUi, "ExportButtonKey"),
        (ProfileShareUi, "ImportButtonKey"),
        (UixModsScreenContract.ProfileTabs, "onTabAction"),
        (UixModsScreenContract.ProfileTabs, "OnMouseDownOnElement"),
        (UixModsScreenContract.ProfileTabs, "OnMouseWheel"),
        (BulkToggle, "State"),
        (BulkToggle, "RenderInteractiveElements"),
        (BulkToggle, "ComposeElements"),
    };

    /// <summary>The pairs <paramref name="exists"/> does not find (empty = the contract holds). Never throws.</summary>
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
