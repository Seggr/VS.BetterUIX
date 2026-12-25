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

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Round 3, group 2: the vanilla controls inside BetterMods' config editor (and any other BetterMods screen element marked by
/// <see cref="BetterModsPopups"/>) painted in the BetterUIX look, Cairo only (no runtime needed), PAINT ONLY: bounds, values, input,
/// keys and BetterMods' handlers stay vanilla's / BetterMods'.
/// <list type="bullet">
/// <item><see cref="GuiElementSwitch"/>: compose prefix paints the OFF switch (<see cref="UixLegacyStyles.SwitchTrack"/> / thumb in
/// <see cref="UixLegacySwitchLayout"/> geometry) and sends vanilla's box to a scratch target; postfix re-bakes vanilla's
/// <c>onTexture</c> (drawn only while On) as the ON switch. SHARED with the in-game switch restyle (same Harmony id), so it is
/// self-managed through <see cref="ModsScreenPatch.AddShared"/>.</item>
/// <item><see cref="GuiElementSlider"/>: compose prefix paints a <c>slider.track</c> pill (vanilla's well to scratch); a render prefix
/// swaps vanilla's fill / handle texture ids for a <c>slider.fill</c> stripe and a <c>slider</c> thumb (restored by a finalizer), so
/// vanilla still positions both and draws its value text. With <see cref="ElementLookOptions.Large"/> (BetterMods' clipped config rows)
/// it is the tall slider instead (<see cref="BetterModsRowPaint"/>): the prefix draws bar and thumb itself, because the thumb is wider
/// than vanilla's handle quad and must lie below the value text, and vanilla draws blank textures for the call.</item>
/// <item><see cref="GuiElementDropDown"/>: compose prefix paints the <c>dropdown</c> look (vanilla's well to scratch); postfix re-bakes
/// the arrow (chevron, pressed = text colour) and the hover highlight. The open list popup stays vanilla's.</item>
/// <item><see cref="GuiElementNumberInput"/>: compose prefix paints the <c>input</c> look and the <c>input.stepper</c> column with
/// chevrons (vanilla's to scratch); postfix re-bakes the focus highlight as a ring.</item>
/// </list>
/// One part (<see cref="Part"/>): any failure switches every control back to vanilla's look (logged once).
/// </summary>
internal static class BetterModsControls
{
    public const string Part = "config editor controls restyle";

    private static readonly Dictionary<(int W, int H, int Kind, int Version), int> Textures = new();
    private static ICoreClientAPI? textureApi;
    private static AccessTools.FieldRef<GuiElementSlider, LoadedTexture>? sliderHandle;
    private static AccessTools.FieldRef<GuiElementSlider, LoadedTexture>? sliderFill;
    private static AccessTools.FieldRef<GuiElementSlider, int>? sliderValue;
    private static AccessTools.FieldRef<GuiElementSlider, int>? sliderMin;
    private static AccessTools.FieldRef<GuiElementSlider, int>? sliderMax;

    /// <summary>
    /// Patches the four control types (switch through the shared list), each on its own: a control the game changed keeps the game's look
    /// (logged), the others get theirs. Never throws.
    /// </summary>
    public static void Apply(Harmony harmony, ILogger logger, List<(MethodBase Original, MethodInfo Patch)> applied)
    {
        Type[] compose = { typeof(Context), typeof(ImageSurface) };
        TryControl(harmony, logger, applied, "switches", _ =>
        {
            MethodInfo original = Declared(typeof(GuiElementSwitch), nameof(GuiElement.ComposeElements), compose);
            try
            {
                ModsScreenPatch.AddShared(original, Own(nameof(SwitchComposePrefix)), prefix: true);
                ModsScreenPatch.AddShared(original, Own(nameof(SwitchComposePostfix)), prefix: false);
            }
            catch (Exception)
            {
                ModsScreenPatch.DropShared(original, Own(nameof(SwitchComposePrefix)));
                ModsScreenPatch.DropShared(original, Own(nameof(SwitchComposePostfix)));
                throw;
            }
        });
        bool sliders = TryControl(harmony, logger, applied, "sliders", own =>
        {
            sliderHandle = AccessTools.FieldRefAccess<GuiElementSlider, LoadedTexture>("handleTexture");
            sliderFill = AccessTools.FieldRefAccess<GuiElementSlider, LoadedTexture>("sliderFillTexture");
            sliderValue = AccessTools.FieldRefAccess<GuiElementSlider, int>("currentValue");
            sliderMin = AccessTools.FieldRefAccess<GuiElementSlider, int>("minValue");
            sliderMax = AccessTools.FieldRefAccess<GuiElementSlider, int>("maxValue");
            Patch(harmony, own, Declared(typeof(GuiElementSlider), nameof(GuiElement.ComposeElements), compose),
                prefix: nameof(ScratchComposePrefix), postfix: nameof(ScratchDispose));
            Patch(harmony, own, Declared(typeof(GuiElementSlider), nameof(GuiElement.RenderInteractiveElements), new[] { typeof(float) }),
                prefix: nameof(SliderRenderPrefix), finalizer: nameof(SliderRenderFinalizer));
            Patch(harmony, own, Declared(typeof(GuiElementSlider), "ComposeFillTexture", Type.EmptyTypes), postfix: nameof(SliderFillPostfix));
            Patch(harmony, own, Declared(typeof(GuiElementSlider), "ComposeRestingTextElement", Type.EmptyTypes), postfix: nameof(SliderValuePostfix));
        });
        if (!sliders)
        {
            sliderHandle = sliderFill = null;
            sliderValue = sliderMin = sliderMax = null;
        }
        TryControl(harmony, logger, applied, "drop-downs", own => Patch(harmony, own, Declared(typeof(GuiElementDropDown), nameof(GuiElement.ComposeElements), compose),
            prefix: nameof(ScratchComposePrefix), postfix: nameof(DropDownComposePostfix)));
        TryControl(harmony, logger, applied, "number fields", own => Patch(harmony, own,
            Declared(typeof(GuiElementNumberInput), nameof(GuiElementNumberInput.ComposeTextElements), compose),
            prefix: nameof(ScratchComposePrefix), postfix: nameof(NumberComposePostfix)));
    }

    /// <summary>
    /// Runs <paramref name="patch"/>, which lists its patches in the list it gets. They join <paramref name="applied"/>, or are removed when
    /// it throws (one warning, false).
    /// </summary>
    internal static bool TryControl(Harmony harmony, ILogger logger, List<(MethodBase Original, MethodInfo Patch)> applied, string name,
        Action<List<(MethodBase Original, MethodInfo Patch)>> patch)
    {
        var own = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            patch(own);
        }
        catch (Exception ex)
        {
            BetterModsPatcher.Unpatch(harmony, own);
            logger.Warning("[BetterUIX] BetterMods config editor: could not restyle its {0}; they keep the game's look: {1}", name, ex.Message);
            return false;
        }
        applied.AddRange(own);
        return true;
    }

    /// <summary>Deletes the cached textures (patches removed / re-applied).</summary>
    public static void Reset()
    {
        if (textureApi is { } api)
        {
            foreach (int id in Textures.Values)
            {
                try
                {
                    api.Render.GLDeleteTexture(id);
                }
                catch (Exception)
                {
                    // The GL context may be gone.
                }
            }
        }
        Textures.Clear();
        textureApi = null;
    }

    private static MethodInfo Declared(Type type, string name, Type[] args)
        => AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.Name, name);

    private static MethodInfo Own(string name) => AccessTools.DeclaredMethod(typeof(BetterModsControls), name);

    private static void Patch(Harmony harmony, List<(MethodBase, MethodInfo)> applied, MethodInfo original, string? prefix = null, string? postfix = null,
        string? finalizer = null)
    {
        MethodInfo? pre = prefix is null ? null : Own(prefix);
        MethodInfo? post = postfix is null ? null : Own(postfix);
        MethodInfo? fin = finalizer is null ? null : Own(finalizer);
        // Listed first, so that a failed patch is removed too.
        if (pre is not null)
        {
            applied.Add((original, pre));
        }
        if (post is not null)
        {
            applied.Add((original, post));
        }
        if (fin is not null)
        {
            applied.Add((original, fin));
        }
        harmony.Patch(original, prefix: pre is null ? null : new HarmonyMethod(pre), postfix: post is null ? null : new HarmonyMethod(post),
            finalizer: fin is null ? null : new HarmonyMethod(fin));
    }

    private static bool Applies(object element) => ModsScreenState.IsMarked(element) && ModsScreenState.Active(Part);

    private static bool IsLarge(object element) => ModsScreenState.LookOf(element)?.Has(ElementLookOptions.Large) == true;

    private static double S => ModsPaint.Scale;

    // ---------- shared compose prefix: paint the BetterUIX look, send vanilla's background to a scratch target ----------

    /// <summary>Slider / drop-down / number input: the look into the real context, vanilla's own background into scratch.</summary>
    public static void ScratchComposePrefix(GuiElement __instance, ref Context __0, out object? __state)
    {
        __state = null;
        if (!Applies(__instance))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixTheme theme = MainMenuUi.Theme;
            switch (__instance)
            {
                case GuiElementSlider slider:
                    PaintSliderTrack(__0, slider, theme);
                    break;
                case GuiElementDropDown dropDown:
                    ModsPaint.Fill(__0, Look(UixVanillaControlStyles.DropDownClass, theme, dropDown.Enabled), b.drawX, b.drawY, b.InnerWidth, b.InnerHeight);
                    break;
                case GuiElementNumberInput number:
                    PaintNumberInput(__0, number, theme);
                    break;
                default:
                    return;
            }
            var scratch = new BetterModsPopups.Scratch();
            __state = scratch;
            __0 = scratch.Context;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>Disposes the scratch target (slider; the others dispose in their own postfix).</summary>
    public static void ScratchDispose(object? __state) => (__state as IDisposable)?.Dispose();

    internal static UixVisual Look(string cls, UixTheme theme, bool enabled)
    {
        UixStateStyles s = UixStyleRegistry.Resolve(cls, theme);
        return enabled ? s.Normal : s.Disabled;
    }

    /// <summary>The look of a text or number field: its own class (<c>input.invalid</c> on a row with an error) or <c>input</c>.</summary>
    internal static UixVisual FieldLook(GuiElementTextInput field, UixTheme theme)
        => Look(ModsScreenState.LookOf(field)?.Class ?? UixFormStyles.InputClass, theme, field.Enabled);

    // ---------- switch ----------

    private static UixLegacySwitchGeometry SwitchGeometry(ElementBounds b, double unscaledPadding, double x, double y)
    {
        float size = (float)Math.Min(b.InnerWidth, b.InnerHeight);
        return UixLegacySwitchLayout.Compute((float)(x + b.absPaddingX), (float)(y + b.absPaddingY), size, (float)GuiElement.scaled(unscaledPadding));
    }

    private static void PaintSwitch(Context ctx, UixLegacySwitchGeometry g, float progress, bool enabled, UixTheme theme, double dx, double dy)
    {
        UixVisual track = UixLegacyStyles.SwitchTrack(theme, progress, 0f, enabled);
        UixVisual thumb = UixLegacyStyles.SwitchThumb(theme, progress, enabled);
        UixRect t = g.Track;
        UixRect k = UixLegacySwitchLayout.Thumb(g, progress);
        LegacyRestyle.FillVisual(ctx, track, t.X - dx, t.Y - dy, t.Width, t.Height, g.Unit);
        LegacyRestyle.FillVisual(ctx, thumb, k.X - dx, k.Y - dy, k.Width, k.Height, g.Unit);
    }

    /// <summary>The OFF switch into the static texture; vanilla's box to scratch.</summary>
    public static void SwitchComposePrefix(GuiElementSwitch __instance, ref Context __0, ref double ___unscaledPadding, out object? __state)
    {
        __state = null;
        if (!Applies(__instance))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            // The large switch fills its square. Vanilla uses this padding for drawing only (where the "on" picture goes), never for input.
            double padding = IsLarge(__instance) ? 0.0 : ___unscaledPadding;
            UixLegacySwitchGeometry g = SwitchGeometry(b, padding, b.drawX, b.drawY);
            if (g.Unit <= 0f)
            {
                return;
            }
            PaintSwitch(__0, g, 0f, __instance.Enabled, MainMenuUi.Theme, 0, 0);
            ___unscaledPadding = padding;
            var scratch = new BetterModsPopups.Scratch();
            __state = scratch;
            __0 = scratch.Context;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>Re-bakes vanilla's "on" overlay (drawn at the switch + padding while On) as the whole ON switch.</summary>
    public static void SwitchComposePostfix(GuiElementSwitch __instance, object? __state, double ___unscaledPadding, ICoreClientAPI ___api,
        ref LoadedTexture ___onTexture)
    {
        if (__state is not BetterModsPopups.Scratch scratch)
        {
            return;
        }
        scratch.Dispose();
        try
        {
            ElementBounds b = __instance.Bounds;
            double pad = GuiElement.scaled(___unscaledPadding);
            UixLegacySwitchGeometry g = SwitchGeometry(b, ___unscaledPadding, b.drawX, b.drawY);
            int w = Math.Max(1, (int)Math.Ceiling(b.OuterWidth - pad));
            int h = Math.Max(1, (int)Math.Ceiling(b.OuterHeight - pad));
            using var surface = new ImageSurface(Format.Argb32, w, h);
            using var ctx = new Context(surface);
            // Texture origin = (drawX + pad, drawY + pad), where vanilla draws it.
            PaintSwitch(ctx, g, 1f, __instance.Enabled, MainMenuUi.Theme, b.drawX + pad, b.drawY + pad);
            ___api.Gui.LoadOrUpdateCairoTexture(surface, true, ref ___onTexture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    // ---------- slider ----------

    private static double SliderPadding(GuiElementSlider slider) => GuiElement.scaled(4.0) * slider.Scale;

    /// <summary>Height of the track / fill stripe: 45 % of vanilla's inner fill height, at least 4 px.</summary>
    private static double StripeHeight(GuiElementSlider slider)
        => Math.Max(4.0, UixPixel.RoundHalfUp((slider.Bounds.InnerHeight - 2 * SliderPadding(slider)) * 0.45));

    private static void PaintSliderTrack(Context ctx, GuiElementSlider slider, UixTheme theme)
    {
        ElementBounds b = slider.Bounds;
        if (IsLarge(slider))
        {
            BetterModsRowPaint.SliderTrack(ctx, TallGeometry(slider).Track, b.drawX, b.drawY, slider.Enabled, theme, S);
            return;
        }
        double pad = SliderPadding(slider);
        double th = StripeHeight(slider);
        UixVisual track = Look(UixVanillaControlStyles.SliderTrackClass, theme, slider.Enabled);
        ModsPaint.Fill(ctx, track, b.drawX + pad, b.drawY + (b.InnerHeight - th) / 2, b.InnerWidth - 2 * pad, th);
    }

    /// <summary>The tall slider's geometry at its current value, in px from its top left corner.</summary>
    private static UixTallSliderGeometry TallGeometry(GuiElementSlider slider)
        => UixTallSliderLayout.Compute(slider.Bounds.InnerWidth, slider.Bounds.InnerHeight, sliderValue!(slider), sliderMin!(slider), sliderMax!(slider),
            GuiElement.scaled(1.0) * slider.Scale);

    /// <summary>Tall slider: vanilla's fill texture (it re-bakes it on every value change and disposes it) as the bar up to the thumb.</summary>
    public static void SliderFillPostfix(GuiElementSlider __instance, ICoreClientAPI ___api, ref LoadedTexture ___sliderFillTexture)
    {
        if (!Applies(__instance) || !IsLarge(__instance))
        {
            return;
        }
        try
        {
            UixRect fill = TallGeometry(__instance).Fill;
            using var surface = new ImageSurface(Format.Argb32, Math.Max(1, (int)Math.Ceiling(fill.Width)), Math.Max(1, (int)Math.Ceiling(fill.Height)));
            using var ctx = new Context(surface);
            BetterModsRowPaint.SliderFill(ctx, fill.Width, fill.Height, __instance.Enabled, MainMenuUi.Theme, S);
            ___api.Gui.LoadOrUpdateCairoTexture(surface, true, ref ___sliderFillTexture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>
    /// Tall slider: vanilla's value text (re-baked on every value change) in the theme's colours. Vanilla draws it at the left end of the
    /// bar when there is room before the handle, else right of the handle; its box is made a little wider here, so that it changes sides
    /// before the larger thumb would touch it.
    /// </summary>
    public static void SliderValuePostfix(GuiElementSlider __instance, ICoreClientAPI ___api, GuiElementStaticText ___textElemResting,
        ref LoadedTexture ___restingTextTexture)
    {
        if (!Applies(__instance) || !IsLarge(__instance) || ___textElemResting is null)
        {
            return;
        }
        try
        {
            ElementBounds b = ___textElemResting.Bounds;
            b.fixedWidth += UixTallSliderLayout.ValueClearance;
            b.CalcWorldBounds();
            double at = UixTallSliderLayout.HandlePosition(__instance.Bounds.InnerWidth, sliderValue!(__instance), sliderMin!(__instance),
                sliderMax!(__instance), GuiElement.scaled(1.0) * __instance.Scale);
            bool onBar = UixTallSliderLayout.ValueOnBar(at, b.InnerWidth);
            ___textElemResting.Font = ___textElemResting.Font.Clone()
                .WithColor(BetterModsRowPaint.SliderValueColor(MainMenuUi.Theme, onBar, __instance.Enabled).ToDoubles());
            using var surface = new ImageSurface(Format.Argb32, Math.Max(1, (int)b.OuterWidth), Math.Max(1, (int)b.OuterHeight));
            using var ctx = new Context(surface);
            ctx.Translate(GuiElement.scaled(UixTallSliderLayout.ValueShift(onBar)), 0);
            ___textElemResting.ComposeElements(ctx, surface);
            ___api.Gui.LoadOrUpdateCairoTexture(surface, true, ref ___restingTextTexture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>Draws the tall slider's bar and thumb at vanilla's depth. Nothing is allocated once the thumb is baked.</summary>
    private static void DrawTallSlider(ICoreClientAPI api, GuiElementSlider slider, LoadedTexture fill)
    {
        UixTallSliderGeometry g = TallGeometry(slider);
        ElementBounds b = slider.Bounds;
        if (g.Fill.Width >= 1f && fill.TextureId != 0)
        {
            api.Render.Render2DTexturePremultipliedAlpha(fill.TextureId, UixPixel.RoundHalfUp(b.renderX + g.Fill.X),
                UixPixel.RoundHalfUp(b.renderY + g.Fill.Y), fill.Width, fill.Height);
        }
        int size = BetterModsRowPaint.ThumbTextureSize(g.Thumb.Width);
        int thumb = ThumbTexture(api, size, g.Thumb.Width, slider.Enabled);
        double margin = (size - g.Thumb.Width) / 2.0;
        api.Render.Render2DTexturePremultipliedAlpha(thumb, UixPixel.RoundHalfUp(b.renderX + g.Thumb.X - margin),
            UixPixel.RoundHalfUp(b.renderY + g.Thumb.Y - margin), size, size);
    }

    private static int ThumbTexture(ICoreClientAPI api, int size, float diameter, bool enabled)
    {
        int kind = enabled ? 5 : 6;
        return Textures.TryGetValue((size, size, kind, MainMenuUi.Version), out int id) ? id : BakeThumb(api, size, diameter, enabled, kind);
    }

    private static int BakeThumb(ICoreClientAPI api, int size, float diameter, bool enabled, int kind)
        => Texture(api, size, size, kind, (ctx, _, _) => BetterModsRowPaint.SliderThumb(ctx, size, diameter, enabled, MainMenuUi.Theme, S));

    private static int BlankTexture(ICoreClientAPI api)
        => Textures.TryGetValue((2, 2, 7, MainMenuUi.Version), out int id) ? id : Texture(api, 2, 2, 7, static (_, _, _) => { });

    /// <summary>Vanilla draws its fill and handle textures; for the duration of the call they are BetterUIX's stripe and thumb.</summary>
    public static void SliderRenderPrefix(GuiElementSlider __instance, ICoreClientAPI ___api, out (LoadedTexture Fill, int FillId, LoadedTexture Handle, int HandleId)? __state)
    {
        __state = null;
        if (!Applies(__instance) || sliderFill is null || sliderHandle is null)
        {
            return;
        }
        try
        {
            LoadedTexture fill = sliderFill(__instance);
            LoadedTexture handle = sliderHandle(__instance);
            if (IsLarge(__instance))
            {
                DrawTallSlider(___api, __instance, fill);
                int blank = BlankTexture(___api);
                __state = (fill, fill.TextureId, handle, handle.TextureId);
                fill.TextureId = blank;
                handle.TextureId = blank;
                return;
            }
            (int fillTex, int handleTex) = StripeTextures(___api, __instance);
            __state = (fill, fill.TextureId, handle, handle.TextureId);
            fill.TextureId = fillTex;
            handle.TextureId = handleTex;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>The slim slider's fill stripe and thumb, in the sizes vanilla draws them.</summary>
    private static (int Fill, int Handle) StripeTextures(ICoreClientAPI api, GuiElementSlider slider)
    {
        int fillH = Math.Max(1, (int)(slider.Bounds.InnerHeight - 2 * SliderPadding(slider)));
        double hw = GuiElement.scaled(15) * slider.Scale;
        double hh = GuiElement.scaled(35) * slider.Scale;
        int fill = Texture(api, 4, fillH, slider.Enabled ? 1 : 2, (ctx, w, h) =>
        {
            double th = StripeHeight(slider);
            ModsPaint.Fill(ctx, Look(UixVanillaControlStyles.SliderFillClass, MainMenuUi.Theme, slider.Enabled) with { Radius = 0f },
                0, (h - th) / 2, w, th);
        });
        int handle = Texture(api, (int)hw + 4, (int)hh + 4, slider.Enabled ? 3 : 4, (ctx, w, h) =>
        {
            double d = Math.Min(w - 2, Math.Max(StripeHeight(slider) + 8 * S, 14 * S));
            ModsPaint.Fill(ctx, Look(UixFormStyles.SliderClass, MainMenuUi.Theme, slider.Enabled), (w - d) / 2, (h - d) / 2, d, d);
        });
        return (fill, handle);
    }

    /// <summary>Gives vanilla its own texture ids back, also when the render threw.</summary>
    public static Exception? SliderRenderFinalizer(Exception? __exception, (LoadedTexture Fill, int FillId, LoadedTexture Handle, int HandleId)? __state)
    {
        if (__state is { } s)
        {
            s.Fill.TextureId = s.FillId;
            s.Handle.TextureId = s.HandleId;
        }
        return __exception;
    }

    /// <summary>A cached texture of <paramref name="w"/> x <paramref name="h"/> px painted by <paramref name="paint"/> (per theme version).</summary>
    private static int Texture(ICoreClientAPI api, int w, int h, int kind, Action<Context, int, int> paint)
    {
        w = Math.Max(1, w);
        h = Math.Max(1, h);
        var key = (w, h, kind, MainMenuUi.Version);
        if (Textures.TryGetValue(key, out int id))
        {
            return id;
        }
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        paint(ctx, w, h);
        id = 0;
        ModsPaint.Upload(api, surface, ref id);
        Textures[key] = id;
        textureApi = api;
        return id;
    }

    // ---------- drop-down ----------

    /// <summary>Re-bakes the arrow buttons (a chevron on the drop-down look) and the hover highlight.</summary>
    public static void DropDownComposePostfix(GuiElementDropDown __instance, object? __state, ICoreClientAPI ___api,
        ref LoadedTexture ___arrowDownButtonReleased, ref LoadedTexture ___arrowDownButtonPressed, ref LoadedTexture ___highlightTexture)
    {
        if (__state is not BetterModsPopups.Scratch scratch)
        {
            return;
        }
        scratch.Dispose();
        try
        {
            UixTheme theme = MainMenuUi.Theme;
            ElementBounds b = __instance.Bounds;
            int w = Math.Max(1, (int)(GuiElement.scaled(20.0) * __instance.Scale));
            int h = Math.Max(1, (int)b.InnerHeight);
            Arrow(___api, w, h, __instance.Enabled ? theme.Colors.TextMuted : theme.Colors.TextMuted.MultiplyAlpha(0.5f), ref ___arrowDownButtonReleased);
            Arrow(___api, w, h, theme.Colors.Text, ref ___arrowDownButtonPressed);
            using var surface = new ImageSurface(Format.Argb32, Math.Max(1, (int)b.OuterWidth - w), Math.Max(1, (int)b.OuterHeight));
            using var ctx = new Context(surface);
            // bettermods.dropdown.highlight (CL-02).
            UixColor highlight = UixFeedbackStyles.FillOf(UixBetterModsStyles.DropDownHighlightClass, theme);
            ctx.SetSourceRGBA(highlight.R, highlight.G, highlight.B, highlight.A);
            ctx.Paint();
            ___api.Gui.LoadOrUpdateCairoTexture(surface, true, ref ___highlightTexture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    private static void Arrow(ICoreClientAPI api, int w, int h, UixColor color, ref LoadedTexture texture)
    {
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        ModsPaint.Chevron(ctx, w / 2.0, h / 2.0, Math.Min(w * 0.5, 10 * S), color);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
    }

    // ---------- number input ----------

    private static void PaintNumberInput(Context ctx, GuiElementNumberInput number, UixTheme theme)
    {
        ElementBounds b = number.Bounds;
        bool enabled = number.Enabled;
        ModsPaint.Fill(ctx, FieldLook(number, theme), b.drawX, b.drawY, b.OuterWidth, b.OuterHeight);
        // Vanilla's stepper column: 17 px wide at the right edge, two halves (up / down).
        double spacing = UixPixel.RoundHalfUp(GuiElement.scaled(17.0) * number.Scale);
        double x = UixPixel.RoundHalfUp(b.drawX + b.InnerWidth - GuiElement.scaled(18.0) * number.Scale);
        double half = b.OuterHeight / 2.0;
        UixVisual stepper = Look(UixNumberEditor.StepperClass, theme, enabled);
        // Two halves on whole device px: a hairline inset at the top and bottom, a hairline gap at the middle (R2, R3).
        double hair = UixPixel.Line(1f, (float)S);
        double top = UixPixel.RoundHalfUp(b.drawY) + hair;
        double split = UixPixel.RoundHalfUp(b.drawY + half);
        double bottom = UixPixel.RoundHalfUp(b.drawY + b.OuterHeight) - hair;
        ModsPaint.Fill(ctx, stepper with { Radius = theme.Radii.Sm }, x, top, spacing, Math.Max(0.0, split - top));
        ModsPaint.Fill(ctx, stepper with { Radius = theme.Radii.Sm }, x, split + hair, spacing, Math.Max(0.0, bottom - split - hair));
        UixColor glyph = enabled ? theme.Colors.TextMuted : theme.Colors.TextMuted.MultiplyAlpha(0.5f);
        double cw = Math.Min(spacing * 0.55, 9 * S);
        double cx = x + spacing / 2;
        UpChevron(ctx, cx, b.drawY + half / 2, cw, glyph);
        ModsPaint.Chevron(ctx, cx, b.drawY + half + half / 2, cw, glyph);
    }

    private static void UpChevron(Context ctx, double cx, double cy, double width, UixColor color)
    {
        double h = width * 0.55;
        ctx.Save();
        try
        {
            ctx.NewPath();
            ctx.MoveTo(cx - width / 2, cy + h / 2);
            ctx.LineTo(cx + width / 2, cy + h / 2);
            ctx.LineTo(cx, cy - h / 2);
            ctx.ClosePath();
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Fill();
        }
        finally
        {
            ctx.Restore();
        }
    }

    /// <summary>Disposes the scratch target and re-bakes the text highlight (focus) as a ring, like the text inputs.</summary>
    public static void NumberComposePostfix(GuiElementNumberInput __instance, object? __state, ICoreClientAPI ___api, ref LoadedTexture ___highlightTexture)
    {
        if (__state is not BetterModsPopups.Scratch scratch)
        {
            return;
        }
        scratch.Dispose();
        try
        {
            BetterModsPopups.BakeFocusRing(___api, __instance.Bounds, ref ___highlightTexture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }
}
