using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using VsDatastructures = Vintagestory.API.Datastructures;

namespace BetterUIX.Vanilla;

/// <summary>
/// The BetterUIX hotbar look, drawn by <see cref="HotbarPatch"/> in place of the vanilla <c>"hotbar"</c> composer
/// (inside vanilla's render pass, so z-order and spectator / open state are vanilla's). Every frame it reads the
/// vanilla slot grids (<c>"offhandgrid"</c>, <c>"hotbargrid"</c>, <c>"backpackgrid"</c>) and draws at their
/// <c>SlotBounds</c>, so the vanilla hit areas (clicks, drags, hover tooltips) match the visuals:
/// a themed panel, themed slot frames (<see cref="UixSlotStyles"/>; the active slot is Selected), the hotbar key labels
/// (no offhand / backpack symbols: <see cref="UixHotbarLayout.ShowsBackgroundIcon"/>), items
/// exactly like vanilla (<c>RenderItemstackToGui</c>, durability bar, unavailable cross), the item-name popup
/// mirrored from vanilla's <c>"iteminfoHover"</c> (fading, <see cref="UixHotbarPopupTimer"/>) and the
/// temporal-stability tooltip when the pointer is over vanilla's <c>"tempStabHoverText"</c> area.
/// <see cref="Render"/> returns false when the vanilla grids cannot be read (the caller then renders vanilla).
/// <para>
/// Cinematic HUD fade (<see cref="CinematicHudFadePatch"/>): <see cref="Render"/>'s alpha fades the textures, items and text drawn here;
/// the SDF shapes (panel, slot frames, popup) already follow the shape renderer's ambient opacity, which the fade sets around the
/// whole HUD render. Item stack-size numbers are vanilla textures without a colour: they show only at alpha 0.5 and above.
/// </para>
/// </summary>
internal sealed class UixHotbarHud : IDisposable
{
    public const string HotbarGridKey = "hotbargrid";
    public const string OffhandGridKey = "offhandgrid";
    public const string BackpackGridKey = "backpackgrid";
    public const string ItemInfoKey = "iteminfoHover";
    public const string TempStabKey = "tempStabHoverText";

    /// <summary>Alpha of slot background icons / key labels (as in <see cref="UixItemSlotGrid"/>).</summary>
    private const float BackgroundIconAlpha = UixItemSlotGrid.BackgroundIconAlpha;

    private const float PanelZ = 50f;
    private const float PopupZ = 60f;
    private const float TooltipZ = 300f;

    /// <summary>Fade alpha from which vanilla's item stack-size numbers (drawn without a colour) are shown.</summary>
    private const float StackSizeMinAlpha = 0.5f;

    /// <summary>Unscaled maximum width of the item-name popup text (vanilla: 400; playground <c>HOTBAR_LAYOUT.popupMaxWidth</c>).</summary>
    private const float PopupMaxWidth = UixHotbarLayout.PopupMaxWidth;

    private static readonly FieldInfo? ScissorField = AccessTools.Field(typeof(GuiElementItemSlotGridBase), "scissorBounds");
    private static readonly FieldInfo? DistributeField = AccessTools.Field(typeof(GuiElementItemSlotGridBase),
        "distributeStacksPrevStackSizeBySlotId");

    private readonly ICoreClientAPI capi;
    private readonly List<UixRect> slotRects = new();
    private readonly UixVisual[] slotVisuals = new UixVisual[4];
    private readonly Dictionary<string, LoadedTexture> iconTextures = new(StringComparer.Ordinal);
    private readonly UixTextTexture popupText;
    private readonly UixTextTexture stabilityText;
    private readonly UixHotbarPopupTimer popup = new();
    private readonly Vintagestory.API.MathTools.Vec4f fadeColor = new(1f, 1f, 1f, 1f);
    private float fadeAlpha = 1f;
    private bool skipSlotScissors;
    private UixVisual panelVisual;
    private UixVisual popupVisual;
    private UixTheme? visualsTheme;
    private UixRuntime? subscribedRuntime;
    private GuiComposer? lastComposer;
    private FieldInfo? stampField;
    private Type? stampFieldOwner;
    private double[] iconColor = { 0, 0, 0, 0.2 };
    private float textScale = -1f;
    private bool themeDirty = true;
    private bool popupTextDirty = true;
    private int stabilityShown = -1;
    private bool disposed;

    public UixHotbarHud(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        popupText = new UixTextTexture(capi);
        stabilityText = new UixTextTexture(capi);
    }

    /// <summary>
    /// Draws the hotbar for <paramref name="composer"/> (vanilla's <c>"hotbar"</c>) at <paramref name="alpha"/> (the cinematic HUD fade,
    /// 1 = opaque); false = could not, render vanilla. <paramref name="sliding"/>: the caller draws this under a model-view translate (the
    /// cinematic slide), so the per-slot item scissors (screen coordinates, not translated) are skipped while it lasts.
    /// </summary>
    public bool Render(HudElement hud, GuiComposer composer, float deltaTime, float alpha = 1f, bool sliding = false)
    {
        if (disposed)
        {
            return false;
        }
        fadeAlpha = float.IsNaN(alpha) ? 1f : Math.Clamp(alpha, 0f, 1f);
        skipSlotScissors = sliding;
        fadeColor.X = fadeColor.Y = fadeColor.Z = fadeColor.W = fadeAlpha;
        UixRuntime? runtime = UixRuntime.Current;
        IClientPlayer? player = capi.World?.Player;
        if (runtime is null || player?.InventoryManager is null)
        {
            return false;
        }
        if (composer.GetElement(HotbarGridKey) is not GuiElementItemSlotGridBase hotbarGrid || hotbarGrid.SlotBounds is null)
        {
            return false;
        }
        var offhandGrid = composer.GetElement(OffhandGridKey) as GuiElementItemSlotGridBase;
        var backpackGrid = composer.GetElement(BackpackGridKey) as GuiElementItemSlotGridBase;

        Prepare(runtime, composer);
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);

        IInventory? hotbarInv = player.InventoryManager.GetOwnInventory("hotbar");
        bool skillFilled = hotbarInv is not null && hotbarInv.Count > UixHotbarLayout.SkillSlotId
            && hotbarInv[UixHotbarLayout.SkillSlotId] is { Empty: false };
        UixHotbarActive active = UixHotbarLayout.ResolveActive(player.InventoryManager.ActiveHotbarSlotNumber, skillFilled);

        // Panel behind every slot (vanilla bounds; computed vanilla layout if they are not calculated yet).
        slotRects.Clear();
        AddRects(offhandGrid);
        AddRects(hotbarGrid);
        AddRects(backpackGrid);
        UixRect? panel = UixHotbarLayout.PanelRect(slotRects, UixHotbarLayout.PanelPadding * scale);
        if (panel is null)
        {
            UixHotbarSlotRects fallback = UixHotbarLayout.VanillaFallback(capi.Render.FrameWidth, capi.Render.FrameHeight, scale);
            slotRects.Add(fallback.Offhand);
            slotRects.AddRange(fallback.Hotbar);
            slotRects.AddRange(fallback.Backpack);
            panel = UixHotbarLayout.PanelRect(slotRects, UixHotbarLayout.PanelPadding * scale);
        }
        if (panel is { } panelRect)
        {
            runtime.Shapes.Draw(panelVisual.ToShapeStyle(panelRect, theme, scale), PanelZ);
        }

        if (offhandGrid is not null)
        {
            DrawGrid(runtime, offhandGrid, OffhandGridKey, UixHotbarBar.Offhand, -1, scale, deltaTime);
        }
        DrawGrid(runtime, hotbarGrid, HotbarGridKey, UixHotbarBar.Hotbar, active.Bar == UixHotbarBar.Hotbar ? active.Index : -1, scale, deltaTime);
        if (backpackGrid is not null)
        {
            DrawGrid(runtime, backpackGrid, BackpackGridKey, UixHotbarBar.Backpack, active.Bar == UixHotbarBar.Backpack ? active.Index : -1, scale, deltaTime);
        }

        if (panel is { } popupAnchor)
        {
            DrawItemNamePopup(runtime, hud, composer, popupAnchor, scale, deltaTime);
        }
        DrawStabilityTooltip(runtime, player, composer, scale);
        return true;
    }

    /// <summary>Rebuilds cached visuals / textures after a theme, GUI scale or vanilla recompose change.</summary>
    private void Prepare(UixRuntime runtime, GuiComposer composer)
    {
        if (!ReferenceEquals(runtime, subscribedRuntime))
        {
            if (subscribedRuntime is not null)
            {
                subscribedRuntime.ThemeChanged -= OnThemeChanged;
            }
            runtime.ThemeChanged += OnThemeChanged;
            subscribedRuntime = runtime;
            themeDirty = true;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        bool scaleChanged = Math.Abs(scale - textScale) > 0.0001f;
        if (themeDirty || !ReferenceEquals(theme, visualsTheme) || scaleChanged)
        {
            themeDirty = false;
            visualsTheme = theme;
            textScale = scale;
            for (int i = 0; i < slotVisuals.Length; i++)
            {
                slotVisuals[i] = UixSlotStyles.Resolve(theme, (UixSlotState)i);
            }
            panelVisual = UixHotbarStyles.Panel(theme);
            popupVisual = UixHotbarStyles.Popup(theme);
            UixColor muted = theme.Colors.TextMuted;
            iconColor = new double[] { muted.R, muted.G, muted.B, BackgroundIconAlpha };
            DisposeIconTextures();
            popupTextDirty = true;
            stabilityShown = -1;
        }
        if (!ReferenceEquals(composer, lastComposer))
        {
            // Vanilla re-creates the composer when hotbar keys are remapped: the key labels change.
            lastComposer = composer;
            DisposeIconTextures();
        }
    }

    private void OnThemeChanged(UixTheme theme) => themeDirty = true;

    private void AddRects(GuiElementItemSlotGridBase? grid)
    {
        if (grid?.SlotBounds is not { } bounds || grid.renderedSlots is null)
        {
            return;
        }
        int count = Math.Min(grid.renderedSlots.Count, bounds.Length);
        for (int i = 0; i < count; i++)
        {
            if (bounds[i] is { } b)
            {
                slotRects.Add(new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight));
            }
        }
    }

    /// <summary>
    /// Slot frames, icons and items of one vanilla grid (vanilla's item drawing, themed frames). Empty-slot background
    /// icons only where <see cref="UixHotbarLayout.ShowsBackgroundIcon"/> allows (the hotbar's key labels).
    /// </summary>
    private void DrawGrid(UixRuntime runtime, GuiElementItemSlotGridBase grid, string gridKey, UixHotbarBar gridBar, int selectedSlotId,
        float scale, float deltaTime)
    {
        bool drawIcons = UixHotbarLayout.ShowsBackgroundIcon(gridBar);
        ElementBounds[]? slotBounds = grid.SlotBounds;
        VsDatastructures.OrderedDictionary<int, ItemSlot>? slots = grid.renderedSlots;
        if (slotBounds is null || slots is null)
        {
            return;
        }
        ElementBounds[]? scissors = ScissorField?.GetValue(grid) as ElementBounds[];
        var distributing = DistributeField?.GetValue(grid) as VsDatastructures.OrderedDictionary<int, int>;
        LoadedTexture[]? durability = grid.slotQuantityTextures;
        IRenderAPI render = capi.Render;
        double slotPx = GuiElement.scaled(UixSlotGridLayout.SlotSize);
        double padPx = GuiElement.scaled(UixSlotGridLayout.SlotPadding);
        double half = slotPx / 2.0;
        float itemPx = (float)GuiElement.scaled(UixSlotGridLayout.ItemSize);

        int count = Math.Min(slots.Count, slotBounds.Length);
        for (int index = 0; index < count; index++)
        {
            ElementBounds bounds = slotBounds[index];
            if (bounds is null)
            {
                continue;
            }
            int slotId = slots.GetKeyAtIndex(index);
            ItemSlot slot = slots.GetValueAtIndex(index);
            if (slot is null)
            {
                continue;
            }

            bool selected = selectedSlotId >= 0 && slotId == selectedSlotId;
            bool highlighted = (grid.highlightSlotId == slotId && !selected) || (distributing is not null && distributing.ContainsKey(slotId));
            UixSlotState state = UixSlotStyles.StateFor(grid.hoverSlotId == slotId, highlighted, selected);
            var rect = new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.OuterWidth, (float)bounds.OuterHeight);
            runtime.Shapes.Draw(UixSlotStyles.ToShape(slotVisuals[(int)state], rect, scale), PanelZ);

            if (drawIcons && (slot.Itemstack is null || grid.AlwaysRenderIcon) && slot.BackgroundIcon is { } icon)
            {
                int iconTexture = IconTexture(grid, gridKey, icon, slotPx, padPx);
                if (iconTexture != 0)
                {
                    render.Render2DTexturePremultipliedAlpha(iconTexture, bounds, PanelZ, FadeColor);
                }
            }

            if (slot.Itemstack is null)
            {
                continue;
            }

            // While slid (cinematic HUD fade) the scissor would clip the moved item at the unmoved slot: skip it (an oversized item may
            // overhang its slot during the slide).
            ElementBounds? scissor = !skipSlotScissors && scissors is not null && index < scissors.Length ? scissors[index] : null;
            if (scissor is not null)
            {
                render.PushScissor(scissor, stacking: true);
            }
            try
            {
                render.RenderItemstackToGui(slot, bounds.renderX + half, bounds.renderY + half, 90.0, itemPx, ItemColor, deltaTime,
                    showStackSize: fadeAlpha >= StackSizeMinAlpha);
            }
            finally
            {
                if (scissor is not null)
                {
                    render.PopScissor();
                }
            }

            if (slot.DrawUnavailable && grid.crossedOutTexture is { TextureId: not 0 } cross)
            {
                render.Render2DTexturePremultipliedAlpha(cross.TextureId, (int)bounds.renderX, (int)bounds.renderY, cross.Width, cross.Height, 250f,
                    FadeColor);
            }
            if (durability is not null && index < durability.Length && durability[index] is { TextureId: not 0 } bar)
            {
                render.Render2DTexturePremultipliedAlpha(bar.TextureId, bounds, PanelZ, FadeColor);
            }
        }
    }

    /// <summary>The premultiplied tint of faded textures (null = vanilla's white when not fading).</summary>
    private Vintagestory.API.MathTools.Vec4f? FadeColor => fadeAlpha >= 1f ? null : fadeColor;

    /// <summary>The item render colour: opaque white (vanilla's -1), or white with the fade alpha.</summary>
    private int ItemColor => fadeAlpha >= 1f ? -1 : Vintagestory.API.MathTools.ColorUtil.ToRgba((int)(fadeAlpha * 255f), 255, 255, 255);

    /// <summary>The cached texture of a slot icon / key label, drawn with the grid's own icon handler in the muted colour.</summary>
    private int IconTexture(GuiElementItemSlotGridBase grid, string gridKey, string icon, double slotPx, double padPx)
    {
        string key = gridKey + "\n" + icon;
        if (iconTextures.TryGetValue(key, out LoadedTexture? cached))
        {
            return cached.TextureId;
        }
        var texture = new LoadedTexture(capi);
        iconTextures[key] = texture;
        DrawIconDelegate? draw = grid.DrawIconHandler;
        if (draw is null)
        {
            return 0;
        }
        int size = Math.Max(1, (int)slotPx);
        try
        {
            using var surface = new ImageSurface(Format.Argb32, size, size);
            using var ctx = new Context(surface);
            int inset = 2 * (int)padPx;
            float inner = (float)(slotPx - 4.0 * padPx);
            draw(ctx, icon, inset, inset, inner, inner, iconColor);
            capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            iconTextures[key] = texture;
        }
        catch (Exception ex)
        {
            capi.Logger.Warning("[BetterUIX] Could not draw hotbar slot icon '{0}': {1}", icon, ex.Message);
        }
        return texture.TextureId;
    }

    /// <summary>The item-name popup, mirrored from vanilla's (now undrawn) hover text: same text and show / hide moments, faded.</summary>
    private void DrawItemNamePopup(UixRuntime runtime, HudElement hud, GuiComposer composer, UixRect panel, float scale, float deltaTime)
    {
        var vanilla = composer.GetElement(ItemInfoKey) as GuiElementHoverText;
        bool visible = vanilla?.IsVisible ?? false;
        string? text = visible ? vanilla!.Text : null;
        popup.MotionEnabled = runtime.Theme.Motion.Enabled; // MO-01: motion off snaps the fades
        bool changed = popup.Update(visible, text, ReadPopupStamp(hud), deltaTime);
        if (changed || popupTextDirty)
        {
            popupTextDirty = false;
            UixTypography t = runtime.Theme.Typography;
            int wrap = Math.Max(1, (int)Math.Floor((PopupMaxWidth - 2f * UixHotbarLayout.PopupPaddingX) * scale));
            popupText.Generate(popup.Text, UixFonts.Create(t, t.Sizes.Base, t.HeadingWeight), wrap);
        }
        if (!popup.IsShowing || popupText.IsEmpty)
        {
            return;
        }
        float alpha = popup.Alpha;
        float w = MathF.Ceiling(popupText.Width + 2f * UixHotbarLayout.PopupPaddingX * scale);
        float h = MathF.Ceiling(popupText.Height + 2f * UixHotbarLayout.PopupPaddingY * scale);
        UixRect box = MovedPopupAnchor() is { } anchor
            ? UixHudPlacement.HeldItemNameRect(capi.Render.FrameWidth / 2f, anchor, w, h, scale)
            : UixHotbarLayout.PopupRect(panel, w, h, UixHotbarLayout.PopupGap * scale, capi.Render.FrameWidth);
        UixTheme theme = runtime.Theme;
        runtime.Shapes.Draw((popupVisual with { Opacity = alpha }).ToShapeStyle(box, theme, scale), PopupZ);
        popupText.Render(box.X + UixHotbarLayout.PopupPaddingX * scale, box.Y + UixHotbarLayout.PopupPaddingY * scale,
            theme.Colors.Text.MultiplyAlpha(alpha * fadeAlpha), PopupZ);
    }

    /// <summary>
    /// With <see cref="UixVanillaUiConfig.MoveHeldItemName"/> active (not yielded): the top the moved popup sits above (the highest status
    /// bar, else the gear top; <see cref="HudPlacementProbe"/>), or null to keep the lane above the hotbar.
    /// </summary>
    private float? MovedPopupAnchor()
    {
        if (VanillaUiHost.Current is not { Config.MoveHeldItemName: true } || VanillaUiHost.ShouldYield(UixCompatFeatures.MoveHeldItemName))
        {
            return null;
        }
        HudPlacementProbe.Snapshot snapshot = HudPlacementProbe.Get(capi);
        return snapshot.BarsTop ?? snapshot.GearTop;
    }

    /// <summary>Vanilla's private show time of the popup (changes every time vanilla re-shows it); 0 when unreadable.</summary>
    private long ReadPopupStamp(HudElement hud)
    {
        try
        {
            Type type = hud.GetType();
            if (!ReferenceEquals(type, stampFieldOwner))
            {
                stampFieldOwner = type;
                stampField = AccessTools.Field(type, "itemInfoTextActiveMs");
            }
            return stampField?.GetValue(hud) is long stamp ? stamp : 0L;
        }
        catch (Exception)
        {
            stampField = null;
            return 0L;
        }
    }

    /// <summary>The "NN%" temporal-stability tooltip while the pointer is over vanilla's gear hover area.</summary>
    private void DrawStabilityTooltip(UixRuntime runtime, IClientPlayer player, GuiComposer composer, float scale)
    {
        if (composer.GetElement(TempStabKey) is not GuiElementHoverText area)
        {
            return;
        }
        int mx = capi.Input.MouseX;
        int my = capi.Input.MouseY;
        if (!area.IsPositionInside(mx, my))
        {
            return;
        }
        double stability = player.Entity?.WatchedAttributes?.GetDouble("temporalStability") ?? 0.0;
        int percent = UixHotbarLayout.StabilityPercent(stability);
        UixTheme theme = runtime.Theme;
        if (percent != stabilityShown || stabilityText.IsEmpty)
        {
            stabilityShown = percent;
            UixTypography t = theme.Typography;
            stabilityText.Generate(percent + "%", UixFonts.Create(t, t.Sizes.Sm, t.BodyWeight));
        }
        if (stabilityText.IsEmpty)
        {
            return;
        }
        float w = MathF.Ceiling(stabilityText.Width + 2f * UixHotbarLayout.TooltipPaddingX * scale);
        float h = MathF.Ceiling(stabilityText.Height + 2f * UixHotbarLayout.TooltipPaddingY * scale);
        UixRect box = UixHotbarLayout.TooltipRect(mx, my, w, h, UixHotbarLayout.TooltipOffsetX * scale, UixHotbarLayout.TooltipOffsetY * scale,
            capi.Render.FrameWidth, capi.Render.FrameHeight);
        runtime.Shapes.Draw(popupVisual.ToShapeStyle(box, theme, scale), TooltipZ);
        stabilityText.Render(box.X + UixHotbarLayout.TooltipPaddingX * scale, box.Y + UixHotbarLayout.TooltipPaddingY * scale,
            theme.Colors.Text.MultiplyAlpha(fadeAlpha), TooltipZ);
    }

    private void DisposeIconTextures()
    {
        foreach (LoadedTexture texture in iconTextures.Values)
        {
            texture.Dispose();
        }
        iconTextures.Clear();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        if (subscribedRuntime is not null)
        {
            subscribedRuntime.ThemeChanged -= OnThemeChanged;
            subscribedRuntime = null;
        }
        DisposeIconTextures();
        popupText.Dispose();
        stabilityText.Dispose();
        popup.Reset();
    }
}
