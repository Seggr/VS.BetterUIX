using System;
using System.Collections.Generic;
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
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// A main menu button with the ornate look (<see cref="UixMainMenuStyles.ButtonClass"/>, <c>button.ornate.adventure</c>) drawn with
/// Cairo: the main menu has no shader API, so <see cref="UixOrnateButton"/> (SDF) cannot run there. It IS a
/// <see cref="GuiElementTextButton"/>, so <c>GuiComposer.GetButton(key)</c>, <c>SetActive</c> (vanilla's
/// <c>updateButtonActiveFlag</c>), <c>Enabled</c>, the click handler, sounds and keyboard activation stay vanilla's. Four textures
/// are baked at compose (normal, hover, pressed / current screen, disabled) from the style class's visuals and the palette's
/// <see cref="UixOrnament"/> layers (<see cref="UixCairo.FillShape"/>), each with a margin for the gems and the drop shadow; the
/// label is the ornate small-caps label with its emboss passes. Fonts: the theme's (<see cref="MainMenuUi.Font"/>; the menu runtime
/// registers the bundled fonts on first use and falls back to the game font only where a family does not resolve).
/// </summary>
internal sealed class MainMenuOrnateButton : GuiElementTextButton
{
    private static readonly AccessTools.FieldRef<GuiElementTextButton, bool>? ActiveRef = BoolField("active");
    private static readonly AccessTools.FieldRef<GuiElementTextButton, bool>? MouseDownRef = BoolField("currentlyMouseDownOnElement");

    private readonly string label;
    private readonly ICoreClientAPI capi;
    private LoadedTexture? normal;
    private LoadedTexture? hover;
    private LoadedTexture? pressed;
    private LoadedTexture? disabled;
    private int margin;

    public MainMenuOrnateButton(ICoreClientAPI capi, string text, ActionConsumable onClick, ElementBounds bounds)
        : base(capi, text, LabelFont(UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize).FontSize),
            LabelFont(UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize).FontSize), onClick, bounds, EnumButtonStyle.None)
    {
        this.capi = capi;
        label = text ?? "";
    }

    private static AccessTools.FieldRef<GuiElementTextButton, bool>? BoolField(string name)
    {
        try
        {
            return AccessTools.FieldRefAccess<GuiElementTextButton, bool>(name);
        }
        catch (Exception)
        {
            // Without it the button shows hover / normal only; it still works.
            return null;
        }
    }

    // TY-04: the theme face (UixFonts), Bold like the ornate label (STYLE-GUIDE §6); not the game's button font.
    private static CairoFont LabelFont(float size) => MainMenuUi.Font(size, UixFontWeight.Bold);

    /// <summary>The bounds are the layout's (full column width); vanilla's text auto-size must not change them.</summary>
    public override void BeforeCalcBounds()
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        DisposeTextures();
        UixTheme theme = MainMenuHost.Theme;
        float scale = MainMenuUi.GuiScale;
        UixOrnateButtonMetrics metrics = UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize);
        UixOrnament ornament = UixOrnament.Create(UixMainMenuStyles.ButtonPalette, metrics, scale);
        UixStateStyles styles = UixStyleRegistry.Resolve(UixMainMenuStyles.ButtonClass, theme);
        // The layout rect is already whole device px (UixMainMenuScreenLayout.Compute, R13 stack); rounding here only strips the
        // float noise of the rect -> fixed (/ scale) -> render (* scale) round trip, it never moves an edge (R8: snap once).
        int width = Math.Max(1, (int)UixPixel.RoundHalfUp(Bounds.OuterWidth));
        int height = Math.Max(1, (int)UixPixel.RoundHalfUp(Bounds.OuterHeight));
        var rect = new UixRect(0f, 0f, width, height);

        float grow = ornament.GemSize * 0.5f + 2f;
        foreach (UixVisual visual in new[] { styles.Normal, styles.Hover, styles.Active, styles.Disabled })
        {
            UixShapeStyle body = visual.ToShapeStyle(rect, theme, scale);
            grow = Math.Max(grow, body.ShadowBlur + Math.Abs(body.ShadowOffsetY) + Math.Abs(body.Rect.Y) + 2f);
        }
        margin = (int)Math.Ceiling(grow);

        normal = Bake(styles.Normal, ornament, theme, scale, width, height, metrics);
        hover = Bake(styles.Hover, ornament, theme, scale, width, height, metrics);
        pressed = Bake(styles.Active, ornament, theme, scale, width, height, metrics);
        disabled = Bake(styles.Disabled, ornament, theme, scale, width, height, metrics);
    }

    private LoadedTexture Bake(UixVisual visual, UixOrnament ornament, UixTheme theme, float scale, int width, int height,
        UixOrnateButtonMetrics metrics)
    {
        using var surface = new ImageSurface(Format.Argb32, width + 2 * margin, height + 2 * margin);
        using (Context ctx = genContext(surface))
        {
            UixShapeStyle body = visual.ToShapeStyle(new UixRect(margin, margin, width, height), theme, scale);
            var layers = new UixShapeStyle[UixOrnament.LayerCount];
            ornament.BuildLayers(body, layers);
            foreach (UixShapeStyle layer in layers)
            {
                UixCairo.FillShape(ctx, layer);
            }
            DrawLabel(ctx, body.Rect, visual, ornament, metrics);
        }
        var texture = new LoadedTexture(capi);
        generateTexture(surface, ref texture);
        return texture;
    }

    /// <summary>The small-caps label, its capitals optically centred, with the palette's emboss (highlight above, shadow below).</summary>
    private void DrawLabel(Context ctx, UixRect body, UixVisual visual, UixOrnament ornament, UixOrnateButtonMetrics metrics)
    {
        IReadOnlyList<(string Text, bool Small)> runs = UixOrnateButtonStyles.SmallCapsRuns(label);
        if (runs.Count == 0)
        {
            return;
        }
        CairoFont full = LabelFont(metrics.FontSize);
        CairoFont small = LabelFont(metrics.FontSize * UixOrnateButtonStyles.SmallCapsScale);
        double total = 0;
        var advances = new double[runs.Count];
        for (int i = 0; i < runs.Count; i++)
        {
            (runs[i].Small ? small : full).SetupContext(ctx);
            advances[i] = ctx.TextExtents(runs[i].Text).XAdvance;
            total += advances[i];
        }
        full.SetupContext(ctx);
        double capHeight = -ctx.TextExtents("H").YBearing;
        double x = UixPixel.RoundHalfUp((float)(body.X + (body.Width - total) / 2.0));
        double baseline = UixPixel.RoundHalfUp((float)(body.Y + (body.Height + capHeight) / 2.0));
        float opacity = Math.Clamp(visual.Opacity, 0f, 1f);
        UixOrnatePalette palette = UixMainMenuStyles.ButtonPalette;
        DrawRuns(ctx, runs, advances, full, small, x, baseline - ornament.EmbossHighlightOffset, palette.InkHighlight.MultiplyAlpha(opacity));
        DrawRuns(ctx, runs, advances, full, small, x, baseline + ornament.EmbossShadowOffset, palette.InkShadow.MultiplyAlpha(opacity));
        DrawRuns(ctx, runs, advances, full, small, x, baseline, visual.TextColor.MultiplyAlpha(opacity));
    }

    private static void DrawRuns(Context ctx, IReadOnlyList<(string Text, bool Small)> runs, double[] advances, CairoFont full,
        CairoFont small, double x, double baseline, UixColor color)
    {
        for (int i = 0; i < runs.Count; i++)
        {
            (runs[i].Small ? small : full).SetupContext(ctx);
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.MoveTo(x, baseline);
            ctx.ShowText(runs[i].Text);
            x += advances[i];
        }
        ctx.NewPath();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!Visible || normal is null)
        {
            return;
        }
        bool down = ActiveRef?.Invoke(this) == true || MouseDownRef?.Invoke(this) == true;
        bool over = Enabled && Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
        LoadedTexture? texture = !Enabled ? disabled : down ? pressed : over ? hover : normal;
        if (texture is null)
        {
            return;
        }
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(Bounds.renderX) - margin, UixPixel.RoundHalfUp(Bounds.renderY) - margin,
            texture.Width, texture.Height);
    }

    private void DisposeTextures()
    {
        normal?.Dispose();
        hover?.Dispose();
        pressed?.Dispose();
        disabled?.Dispose();
        normal = hover = pressed = disabled = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
    }
}

/// <summary>
/// The BetterUIX logo on the main menu's home screen (drawn by <see cref="MainMenuHomePatch"/> full-window at <see cref="HomeZ"/>,
/// before everything else of the screen, so the buttons, credits, greeting box and bar lie over it; it is a plain draw, not an
/// element, so it never takes a click; the loading screens show no logo): a texture baked at the displayed size
/// (<see cref="MainMenuLogo.CreateTexture"/>, uniform scale, centred, premultiplied) and re-baked when that size changes. It is static (user decision 2026-12-05: no bob, sway or other motion; it
/// moves only when the layout rect does, i.e. on a window / GUI scale change). Vanilla's own title logo, which sways and follows
/// the mouse, is hidden while the menu shows (<see cref="MainMenuLeftPatch"/>).
/// </summary>
internal sealed class MainMenuLogoRenderer : IDisposable
{
    private readonly ICoreClientAPI api;
    private LoadedTexture? texture;
    private int width, height;
    private bool attempted;

    public MainMenuLogoRenderer(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>
    /// Depth of the home screen's logo: in front of vanilla's menu background (z 10) and its hidden title logo (z 20), behind every
    /// other part of the menu (z 50 and up). The menu draws with depth test LEQUAL (larger z in front), so the full-window logo can
    /// never hide a later draw, whatever the order.
    /// </summary>
    public const float HomeZ = 30f;

    /// <summary>Draws the logo into <paramref name="rect"/> (screen pixels, whole-pixel position) at depth <paramref name="z"/>;
    /// nothing for an empty rect.</summary>
    public void Render(UixRect rect, float z = 50f)
    {
        int w = (int)UixPixel.RoundHalfUp(rect.Width);
        int h = (int)UixPixel.RoundHalfUp(rect.Height);
        if (w <= 0 || h <= 0)
        {
            return;
        }
        if (w != width || h != height || (texture is null && !attempted))
        {
            texture?.Dispose();
            texture = MainMenuLogo.CreateTexture(api, MainMenuHost.Logger, w, h);
            width = w;
            height = h;
            attempted = true;
        }
        if (texture is null)
        {
            return;
        }
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(rect.X), UixPixel.RoundHalfUp(rect.Y), texture.Width, texture.Height, z);
    }

    public void Dispose()
    {
        texture?.Dispose();
        texture = null;
        width = height = 0;
        attempted = false;
    }
}
