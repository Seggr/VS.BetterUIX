using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Vanilla.MainMenu;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Applies a UI font choice (settings window: Font weight / Italic) to the running UI at once, in game and on the main menu, and makes
/// everything that baked text with the old face draw again. The face itself is picked at draw time (<see cref="FontWeightPatch"/>, the
/// theme keeps the Alegreya Sans role families), so what is left is to re-bake:
/// <list type="bullet">
/// <item>the theme: a new theme instance (<see cref="ThemeHost.SetFontChoice"/>), so BetterUIX controls and windows that re-bake text
/// when the theme instance changes (ThemeChanged subscribers, the settings window's ticker, main-menu screens through
/// <see cref="MainMenuUi.Poll"/>) redraw;</item>
/// <item>every vanilla composer (dialogs, HUDs; in game <c>ClientMain.GuiComposers</c>, on the menu <c>ScreenManager.GuiComposers</c>):
/// <c>MarkAllDialogsForRecompose</c>, what vanilla does after a GUI scale change, so each re-bakes on its next render;</item>
/// <item>in game, vanilla's stack-size number textures (<c>InventoryItemRenderer.StackSizeTextures</c>, cached per count and size);</item>
/// <item>on the menu, the sidebar (<see cref="MainMenuHost.Recompose"/>, which also drops the cached screens for the next way home).</item>
/// </list>
/// Main thread only; never throws (a failed step is logged and the rest still runs).
/// </summary>
internal static class UiFontLive
{
    private static FieldInfo? renderItemRenderer;
    private static FieldInfo? guiItemRenderer;
    private static FieldInfo? stackSizeTextures;
    private static bool fieldsResolved;

    /// <summary>Applies (<paramref name="weight"/>, <paramref name="italic"/>) live. <paramref name="mainMenu"/>: the menu's settings screen.</summary>
    public static void Apply(ICoreClientAPI capi, ILogger logger, UixUiFontWeight weight, bool italic, bool mainMenu)
    {
        if (mainMenu)
        {
            // Theme + plan first, then the recompose marks (the sidebar rebuild below makes a fresh composer, not marked twice).
            MainMenuUi.SetFontChoice(weight, italic);
            Step(logger, "main menu dialogs", () => ScreenManager.GuiComposers?.MarkAllDialogsForRecompose());
            Step(logger, "main menu sidebar", MainMenuHost.Recompose);
            return;
        }
        Step(logger, "theme", () => ThemeHost.Current?.SetFontChoice(weight, italic, live: true));
        RedrawInGame(capi, logger);
    }

    /// <summary>In game, after the theme and GuiStyle got another font: every vanilla composer and the stack-size numbers draw again.</summary>
    public static void RedrawInGame(ICoreClientAPI capi, ILogger logger)
    {
        Step(logger, "open dialogs", () => (UixSafeApi.World(capi) as ClientMain)?.GuiComposers?.MarkAllDialogsForRecompose());
        Step(logger, "stack size numbers", () => ClearStackSizeTextures(capi));
    }

    private static void Step(ILogger logger, string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] UI font change: could not update the {0}: {1}", what, ex.Message);
        }
    }

    /// <summary>
    /// Disposes vanilla's cached stack-size number textures (both <c>InventoryItemRenderer</c> instances: <c>RenderAPIGame</c>'s and
    /// <c>GuiManager</c>'s), exactly like vanilla's own GUI scale watcher does; they are regenerated on the next draw.
    /// </summary>
    private static void ClearStackSizeTextures(ICoreClientAPI capi)
    {
        if (!fieldsResolved)
        {
            fieldsResolved = true;
            renderItemRenderer = AccessTools.Field(typeof(RenderAPIGame), "inventoryItemRenderer");
            guiItemRenderer = AccessTools.Field(typeof(GuiManager), "inventoryItemRenderer");
            stackSizeTextures = AccessTools.Field(typeof(InventoryItemRenderer), "StackSizeTextures");
        }
        if (stackSizeTextures?.FieldType != typeof(Dictionary<string, LoadedTexture>))
        {
            return;
        }
        Clear(capi.Render is RenderAPIGame render ? renderItemRenderer?.GetValue(render) : null);
        Clear(capi.Gui is GuiAPI gui && gui.guimgr is { } manager ? guiItemRenderer?.GetValue(manager) : null);
    }

    private static void Clear(object? renderer)
    {
        if (renderer is not InventoryItemRenderer || stackSizeTextures!.GetValue(renderer) is not Dictionary<string, LoadedTexture> cache)
        {
            return;
        }
        foreach (LoadedTexture? texture in cache.Values)
        {
            texture?.Dispose();
        }
        cache.Clear();
    }
}
