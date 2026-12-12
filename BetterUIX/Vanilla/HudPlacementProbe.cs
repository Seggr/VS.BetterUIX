using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// The live HUD positions the moved block info panel and held-item name avoid (<see cref="UixHudPlacement"/>), read from the open
/// HUDs at most every <see cref="RefreshMs"/> ms (main thread only):
/// <list type="bullet">
/// <item>the temporal gear: vanilla <c>HudHotbar</c> while it is open, temporal stability is on and the player is not a spectator
/// (<c>renderGear</c>'s own conditions), from the hotbar dialog's height (<see cref="UixHudPlacement.VanillaGearTop"/>);</item>
/// <item>the highest status bar: every visible <see cref="GuiElementStatbar"/> (vanilla health / satiety / oxygen of <c>HudStatbar</c>,
/// and any other mod's HUD built from statbar elements or subclasses) in an enabled composer of an open dialog, in the lower half of the
/// screen and the hotbar band (<see cref="UixHudPlacement.IsStatusBarCandidate"/>). Hidden bars (<c>HideWhenFull</c> at max, like a full
/// oxygen bar) do not count; vanilla's bars do not count for a spectator (vanilla does not draw them). Bars a mod draws itself (no
/// statbar element) are not seen;</item>
/// <item>whether vanilla's tool-mode icon is showing (<c>HudHotbar.currentToolModeTexture</c>).</item>
/// </list>
/// Any read failure logs once and reports nothing for that part (the placement then uses the screen bottom / no icon).
/// </summary>
internal static class HudPlacementProbe
{
    /// <summary>How long a snapshot is reused (positions change on resize, GUI scale, game mode or a bar showing / hiding).</summary>
    public const long RefreshMs = 100;

    private const string HudStatbarTypeName = "Vintagestory.Client.NoObf.HudStatbar";

    private static readonly FieldInfo? InteractiveElementsField = AccessTools.Field(typeof(GuiComposer), "interactiveElements");
    private static readonly FieldInfo? StatbarMaxField = AccessTools.Field(typeof(GuiElementStatbar), "maxValue");

    private static Type? hotbarType;
    private static FieldInfo? hotbarBoundsField;
    private static FieldInfo? temporalStabilityField;
    private static FieldInfo? toolModeTextureField;
    private static bool hotbarFieldsResolved;

    private static long lastMs = long.MinValue;
    private static Snapshot cached;
    private static bool loggedFailure;

    /// <summary>What the probe saw (render pixels).</summary>
    /// <param name="FrameWidth">Frame width.</param>
    /// <param name="FrameHeight">Frame height.</param>
    /// <param name="Scale">GUI scale (safe).</param>
    /// <param name="GearTop">Top of the visible gear disc, null when no gear is drawn.</param>
    /// <param name="BarsTop">Top of the highest visible status bar, null when none.</param>
    /// <param name="ToolModeShown">Whether vanilla's hotbar has a tool-mode texture to show.</param>
    public readonly record struct Snapshot(float FrameWidth, float FrameHeight, float Scale, float? GearTop, float? BarsTop, bool ToolModeShown);

    /// <summary>The current snapshot; <paramref name="fresh"/> re-reads now instead of reusing one up to <see cref="RefreshMs"/> old.</summary>
    public static Snapshot Get(ICoreClientAPI capi, bool fresh = false)
    {
        long now = capi.ElapsedMilliseconds;
        if (!fresh && lastMs != long.MinValue && now - lastMs >= 0 && now - lastMs < RefreshMs)
        {
            return cached;
        }
        lastMs = now;
        cached = Read(capi);
        return cached;
    }

    /// <summary>The tool-mode icon box at the crosshair while vanilla shows one and the move is active, else null.</summary>
    public static UixRect? MovedToolModeIcon(in Snapshot snapshot)
        => snapshot.ToolModeShown && ToolModeIconPatch.Active()
            ? UixHudPlacement.ToolModeIconRect(snapshot.FrameWidth / 2f, snapshot.FrameHeight / 2f, snapshot.Scale)
            : null;

    /// <summary>Drops the cached snapshot and the resolved fields (session end).</summary>
    public static void Reset()
    {
        lastMs = long.MinValue;
        cached = default;
        hotbarType = null;
        hotbarBoundsField = null;
        temporalStabilityField = null;
        toolModeTextureField = null;
        hotbarFieldsResolved = false;
        loggedFailure = false;
    }

    private static Snapshot Read(ICoreClientAPI capi)
    {
        float width = capi.Render.FrameWidth;
        float height = capi.Render.FrameHeight;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float? gearTop = null;
        float? barsTop = null;
        bool toolMode = false;
        try
        {
            bool spectator = capi.World?.Player?.WorldData?.CurrentGameMode == EnumGameMode.Spectator;
            float centerX = width / 2f;
            foreach (GuiDialog dialog in UixSafeApi.OpenedGuis(capi))
            {
                if (dialog is null)
                {
                    continue;
                }
                Type type = dialog.GetType();
                if (string.Equals(type.FullName, HotbarPatch.HudHotbarTypeName, StringComparison.Ordinal))
                {
                    ReadHotbar(dialog, type, height, scale, spectator, ref gearTop, ref toolMode);
                    continue;
                }
                if (spectator && string.Equals(type.FullName, HudStatbarTypeName, StringComparison.Ordinal))
                {
                    continue;
                }
                ReadBars(dialog, centerX, height, scale, ref barsTop);
            }
        }
        catch (Exception ex)
        {
            if (!loggedFailure)
            {
                loggedFailure = true;
                capi.Logger.Warning("[BetterUIX] HUD placement: reading the gear / status bar positions failed; placing against the "
                    + "screen bottom: {0}", ex.Message);
            }
            gearTop = null;
            barsTop = null;
        }
        return new Snapshot(width, height, scale, gearTop, barsTop, toolMode);
    }

    private static void ReadHotbar(GuiDialog hotbar, Type type, float height, float scale, bool spectator, ref float? gearTop, ref bool toolMode)
    {
        if (!hotbarFieldsResolved || !ReferenceEquals(type, hotbarType))
        {
            hotbarType = type;
            hotbarBoundsField = AccessTools.Field(type, "dialogBounds");
            temporalStabilityField = AccessTools.Field(type, "temporalStabilityEnabled");
            toolModeTextureField = AccessTools.Field(type, "currentToolModeTexture");
            hotbarFieldsResolved = true;
        }
        toolMode = toolModeTextureField?.GetValue(hotbar) is LoadedTexture;
        if (spectator || temporalStabilityField?.GetValue(hotbar) is not true)
        {
            return;
        }
        float? hotbarHeight = hotbarBoundsField?.GetValue(hotbar) is ElementBounds { OuterHeight: > 0 } bounds ? (float)bounds.OuterHeight : null;
        gearTop = UixHudPlacement.VanillaGearTop(height, scale, hotbarHeight);
    }

    private static void ReadBars(GuiDialog dialog, float centerX, float height, float scale, ref float? barsTop)
    {
        if (InteractiveElementsField is null || dialog.Composers is null)
        {
            return;
        }
        foreach (KeyValuePair<string, GuiComposer> pair in dialog.Composers)
        {
            GuiComposer composer = pair.Value;
            if (composer is null || !composer.Enabled || InteractiveElementsField.GetValue(composer) is not Dictionary<string, GuiElement> elements)
            {
                continue;
            }
            foreach (GuiElement element in elements.Values)
            {
                if (element is not GuiElementStatbar bar || bar.Bounds is not { } b || IsHidden(bar))
                {
                    continue;
                }
                var rect = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
                if (UixHudPlacement.IsStatusBarCandidate(rect, centerX, height, scale) && (barsTop is not { } top || rect.Y < top))
                {
                    barsTop = rect.Y;
                }
            }
        }
    }

    /// <summary>Vanilla's own hide rule (<c>GuiElementStatbar.RenderInteractiveElements</c>: HideWhenFull and value == max).</summary>
    private static bool IsHidden(GuiElementStatbar bar)
        => bar.HideWhenFull && StatbarMaxField?.GetValue(bar) is float max && bar.GetValue() == max;
}
