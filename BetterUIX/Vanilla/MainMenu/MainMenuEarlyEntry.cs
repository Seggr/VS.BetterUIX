using System;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// BetterMods' early-load entry points (modinfo.json <c>"custom": { "betterMods": { "earlyLoad", "earlyUnload" } }</c>, under
/// <c>custom</c> because the mod DB's modinfo validator rejects unknown root keys; read there by BetterMods 1.2.9+; contract in BetterMods'
/// docs/EARLY-LOAD.md): public static, no parameters, idempotent, nothing that needs <c>ICoreAPI</c>, <c>Lang</c> or assets, no
/// reference to another mod's dll. The main menu welcome screen runs only with BetterMods installed and enabled: on a launch
/// through BetterMods' startup hook, being called here proves it (the patches then work on the very first menu); otherwise
/// <see cref="BetterUixModSystem"/> calls <see cref="LoadFromModSystem"/> at world load, which checks that the <c>bettermods</c>
/// mod is enabled (the new menu then shows from the first return to the menu).
/// </summary>
public static class MainMenuEarlyEntry
{
    /// <summary>BetterMods' mod id.</summary>
    public const string BetterModsModId = "bettermods";

    /// <summary>The <c>AppContext</c> switch BetterMods sets after <see cref="Load"/> ran without throwing.</summary>
    public const string PreloadedKey = "BetterMods.EarlyLoaded.betteruix";

    /// <summary>True when BetterMods ran <see cref="Load"/> at startup in this process (stays true after an unload).</summary>
    public static bool Preloaded => AppContext.GetData(PreloadedKey) is bool value && value;

    /// <summary>modinfo.json <c>earlyLoad</c>: applies the main menu patches (a no-op when they are in place). Never throws.</summary>
    public static void Load()
    {
        try
        {
            MainMenuHost.Activate("BetterMods early load", recompose: true);
        }
        catch (Exception ex)
        {
            // Never throw into BetterMods: log and leave the vanilla menu.
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu early load failed; keeping the vanilla main menu: {0}", ex);
        }
    }

    /// <summary>modinfo.json <c>earlyUnload</c>: removes exactly the main menu patches and rebuilds the menu as vanilla. Never throws.</summary>
    public static void Unload()
    {
        try
        {
            MainMenuHost.Deactivate("BetterMods early unload");
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu early unload failed: {0}", ex);
        }
    }

    /// <summary>
    /// The same entry from <c>StartClientSide</c> (the contract's step 2): applies the patches only when the BetterMods mod is
    /// enabled; a no-op when the early load already applied them.
    /// </summary>
    internal static void LoadFromModSystem(ICoreClientAPI api)
    {
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            if (!api.ModLoader.IsModEnabled(BetterModsModId))
            {
                if (MainMenuHost.IsActive)
                {
                    // Patched earlier this process (BetterMods was on then): it is off now, so is the welcome screen.
                    MainMenuHost.Deactivate("BetterMods is not enabled");
                }
                return;
            }
            MainMenuHost.Activate(Preloaded ? "mod system, BetterMods early-loaded" : "mod system, BetterMods enabled", recompose: false);
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[BetterUIX] Main menu welcome screen could not start; keeping the vanilla main menu: {0}", ex);
        }
    }
}
