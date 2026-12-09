using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Vanilla.MainMenu.LoadingScreens;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// BetterMods' own Mods-screen close X (<c>BetterMods.Gui.GuiElementCloseButton</c>, key <c>NativeModManagerLayout.CloseKey</c>,
/// BetterMods 1.2.8+) painted with the shared close recipe (<c>button.close</c>, <see cref="UixCloseButtonStyles"/>: muted icon at rest,
/// neutral <c>surface-raised</c> square with the text icon on hover, darker and 1 down while pressed; never vanilla's red, STYLE-GUIDE D8).
/// PAINT ONLY, Cairo only (no runtime), like <see cref="BetterModsControls"/>: the element, its key, bounds (the 24 click area), tooltip,
/// focus, keys and close action stay BetterMods'.
/// <list type="bullet">
/// <item><c>ComposeElements</c> PREFIX (marked elements only): paints the muted 14 close icon centred in the click area into the static
/// texture, bakes the hover and pressed squares (compact 20, <see cref="UixCloseButtonStyles.CompactRect"/>) for this element, and skips
/// BetterMods' compose - so its vanilla cross and red hover texture are never made (its render then draws no hover of its own).</item>
/// <item><c>RenderInteractiveElements</c> POSTFIX: BetterMods' own hover rule (not blocked by an open popup, pointer inside its bounds;
/// read through its private <c>blocked</c> / <c>pressed</c> fields) shows the hover or pressed square over the static icon.</item>
/// </list>
/// Marked by <see cref="ModsScreenPatch"/> on the Mods screen only (BetterMods' X exists nowhere else). Optional: BetterMods without the
/// type patches nothing. One part (<see cref="Part"/>): a failure is logged once and the X draws like BetterMods on the next compose.
/// </summary>
internal static class BetterModsCloseRestyle
{
    public const string Part = "BetterMods close restyle";

    private static ConditionalWeakTable<GuiElement, Baked> baked = new();

    /// <summary>Every live baked pair (so <see cref="Reset"/> can release them; an element's Dispose releases its own).</summary>
    private static readonly List<Baked> Live = new();

    /// <summary>
    /// Patches BetterMods' close X type when this BetterMods has the whole close API (the type, <c>CloseKey</c> and
    /// <c>HasOwnClose</c>): with only part of it nothing would be marked and BetterUIX adds its own X instead, so nothing is patched
    /// (logged once). Throws on a Harmony failure (the caller cleans up).
    /// </summary>
    public static void Apply(Harmony harmony, BetterModsBridge bridge, List<MethodBase> patched, ILogger logger)
    {
        if (bridge.CloseButtonType is not { } type)
        {
            return;
        }
        if (bridge.CloseKey is null || !bridge.HasOwnCloseResolved)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: BetterMods has a close button type but not its CloseKey / HasOwnClose; leaving its close button as it is.");
            return;
        }
        MethodInfo compose = AccessTools.DeclaredMethod(type, nameof(GuiElement.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) })
            ?? throw new MissingMethodException(type.Name, nameof(GuiElement.ComposeElements));
        MethodInfo render = AccessTools.DeclaredMethod(type, nameof(GuiElement.RenderInteractiveElements), new[] { typeof(float) })
            ?? throw new MissingMethodException(type.Name, nameof(GuiElement.RenderInteractiveElements));
        MethodInfo dispose = AccessTools.DeclaredMethod(type, nameof(GuiElement.Dispose), Type.EmptyTypes)
            ?? AccessTools.Method(type, nameof(GuiElement.Dispose), Type.EmptyTypes)
            ?? throw new MissingMethodException(type.Name, nameof(GuiElement.Dispose));
        // The private fields the render postfix reads (Harmony injects them by name; a rename fails here, not per frame).
        _ = AccessTools.Field(type, "blocked") ?? throw new MissingFieldException(type.Name, "blocked");
        _ = AccessTools.Field(type, "pressed") ?? throw new MissingFieldException(type.Name, "pressed");
        harmony.Patch(compose, prefix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BetterModsCloseRestyle), nameof(ComposePrefix))));
        patched.Add(compose);
        harmony.Patch(render, postfix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BetterModsCloseRestyle), nameof(RenderPostfix))));
        patched.Add(render);
        harmony.Patch(dispose, postfix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BetterModsCloseRestyle), nameof(DisposePostfix))));
        patched.Add(dispose);
    }

    /// <summary>Releases every baked square (patches removed / re-applied).</summary>
    public static void Reset()
    {
        lock (Live)
        {
            foreach (Baked b in Live)
            {
                b.Dispose();
            }
            Live.Clear();
        }
        baked = new ConditionalWeakTable<GuiElement, Baked>();
    }

    /// <summary>The element was disposed (screen closed / rebuilt): its baked squares go with it.</summary>
    public static void DisposePostfix(GuiElement __instance)
    {
        try
        {
            if (baked.TryGetValue(__instance, out Baked? textures))
            {
                baked.Remove(__instance);
                Release(textures);
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Logger.Warning("[BetterUIX] Mods screen restyle: could not release BetterMods' close button textures: {0}", ex.Message);
        }
    }

    private static void Release(Baked textures)
    {
        textures.Dispose();
        lock (Live)
        {
            Live.Remove(textures);
        }
    }

    private static bool Applies(GuiElement element) => ModsScreenState.IsMarked(element) && ModsScreenState.Active(Part);

    public static bool ComposePrefix(GuiElement __instance, Context __0, ICoreClientAPI ___api)
    {
        if (!Applies(__instance))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            float scale = (float)ModsPaint.Scale;
            UixStateStyles styles = UixCloseButtonStyles.Resolve(MainMenuUi.Theme);
            double icon = UixCloseButtonStyles.IconSize * scale;
            double cx = b.drawX + b.OuterWidth / 2.0;
            double cy = b.drawY + b.OuterHeight / 2.0;
            UixRect square = UixCloseButtonStyles.CompactRect(0f, 0f, scale);
            int size = Math.Max(1, (int)square.Width);

            // Bake first: on a failure nothing of ours is drawn and BetterMods composes its own look (no double cross).
            var fresh = new Baked();
            try
            {
                fresh.Hover = Bake(___api, styles.Hover, size, icon);
                fresh.Pressed = Bake(___api, styles.Active, size, icon);
            }
            catch (Exception)
            {
                fresh.Dispose();
                throw;
            }
            // At rest: the muted icon alone (transparent fill), into the composer's static texture.
            try
            {
                LoadingDraw.Icon(__0, UixIcon.Close, UixPixel.RoundHalfUp((float)(cx - icon / 2.0)), UixPixel.RoundHalfUp((float)(cy - icon / 2.0)), icon,
                    styles.Normal.TextColor);
            }
            catch (Exception)
            {
                fresh.Dispose();
                throw;
            }

            if (baked.TryGetValue(__instance, out Baked? old))
            {
                baked.Remove(__instance);
                Release(old);
            }
            baked.Add(__instance, fresh);
            lock (Live)
            {
                Live.Add(fresh);
            }
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            return true;
        }
    }

    public static void RenderPostfix(GuiElement __instance, ICoreClientAPI ___api, System.Func<bool>? ___blocked, bool ___pressed)
    {
        if (!Applies(__instance) || !baked.TryGetValue(__instance, out Baked? textures))
        {
            return;
        }
        try
        {
            ICoreClientAPI api = ___api;
            bool blocked;
            try
            {
                blocked = ___blocked is not null && ___blocked();
            }
            catch (Exception)
            {
                blocked = true;
            }
            ElementBounds b = __instance.Bounds;
            if (blocked || !b.PointInside(api.Input.MouseX, api.Input.MouseY))
            {
                return;
            }
            LoadedTexture? texture = ___pressed ? textures.Pressed : textures.Hover;
            if (texture is null || texture.TextureId == 0)
            {
                return;
            }
            float scale = (float)ModsPaint.Scale;
            UixRect square = UixCloseButtonStyles.CompactRect((float)(b.renderX + b.OuterWidth / 2.0), (float)(b.renderY + b.OuterHeight / 2.0), scale);
            // Pressed: 1 down (the recipe's OffsetY), like every BetterUIX button.
            float offset = ___pressed ? UixPixel.RoundHalfUp(UixCloseButtonStyles.Resolve(MainMenuUi.Theme).Active.OffsetY * scale) : 0f;
            api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, square.X, square.Y + offset, texture.Width, texture.Height);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>A hover / pressed square: the state's fill (radius md) with the close icon in its text colour, centred.</summary>
    private static LoadedTexture Bake(ICoreClientAPI api, in UixVisual visual, int size, double icon)
    {
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using (var ctx = new Context(surface))
        {
            ModsPaint.Fill(ctx, visual, 0, 0, size, size);
            LoadingDraw.Icon(ctx, UixIcon.Close, UixPixel.RoundHalfUp((float)((size - icon) / 2.0)), UixPixel.RoundHalfUp((float)((size - icon) / 2.0)), icon,
                visual.TextColor);
        }
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        return texture;
    }

    private sealed class Baked : IDisposable
    {
        public LoadedTexture? Hover;
        public LoadedTexture? Pressed;

        public void Dispose()
        {
            Hover?.Dispose();
            Pressed?.Dispose();
            Hover = null;
            Pressed = null;
        }
    }
}
