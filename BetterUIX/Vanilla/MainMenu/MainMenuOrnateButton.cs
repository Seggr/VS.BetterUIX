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
/// <c>updateButtonActiveFlag</c>), <c>Enabled</c>, the click handler, sounds and keyboard activation stay vanilla's (Enter; Space
/// activates too, audit ST-02). Four textures are baked at compose (normal, hover, pressed / current screen, disabled) from the style
/// class's visuals and the palette's <see cref="UixOrnament"/> layers (<see cref="UixCairo.FillShape"/>), each with a margin for the
/// gems, the drop shadow and the focus ring, plus a fifth: the focus-visible ring (STYLE-GUIDE 10.1, Cairo-baked controls), the
/// <see cref="UixFocusRing"/> geometry chamfered like the button, in the palette's frame-light gold like <see cref="UixOrnateButton"/>,
/// drawn over the state texture while the button has keyboard focus (focus gained without a pointer press); the
/// label is the ornate small-caps label with its emboss passes. Fonts: the theme's (<see cref="MainMenuUi.Font"/>; the menu runtime
/// registers the bundled fonts on first use and falls back to the game font only where a family does not resolve).
/// </summary>
internal sealed class MainMenuOrnateButton : GuiElementTextButton, IUixFocusRingOwner
{
    private static readonly AccessTools.FieldRef<GuiElementTextButton, bool>? ActiveRef = BoolField("active");
    private static readonly AccessTools.FieldRef<GuiElementTextButton, bool>? MouseDownRef = BoolField("currentlyMouseDownOnElement");

    private readonly string label;
    private readonly ICoreClientAPI capi;
    private readonly ActionConsumable onClick;
    private LoadedTexture? normal;
    private LoadedTexture? hover;
    private LoadedTexture? pressed;
    private LoadedTexture? disabled;
    private LoadedTexture? focusRing;
    private int margin;
    private bool focusVisible;
    private string shownLabel = "";
    private float labelSize;
    private string? labelTooltip;
    private UixRect labelRect;
    private UixTextTips? textTips;

    public MainMenuOrnateButton(ICoreClientAPI capi, string text, ActionConsumable onClick, ElementBounds bounds)
        : base(capi, text, LabelFont(UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize).FontSize),
            LabelFont(UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize).FontSize), onClick, bounds, EnumButtonStyle.None)
    {
        this.capi = capi;
        this.onClick = onClick;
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

        // The margin also holds the outset focus ring (ring width + gap, whole px).
        float grow = Math.Max(ornament.GemSize * 0.5f + 2f, UixFocusRing.Grow(scale) + 1f);
        foreach (UixVisual visual in new[] { styles.Normal, styles.Hover, styles.Active, styles.Disabled })
        {
            UixShapeStyle body = visual.ToShapeStyle(rect, theme, scale);
            grow = Math.Max(grow, body.ShadowBlur + Math.Abs(body.ShadowOffsetY) + Math.Abs(body.Rect.Y) + 2f);
        }
        margin = (int)Math.Ceiling(grow);
        FitLabel(width, metrics, scale);

        normal = Bake(styles.Normal, ornament, theme, scale, width, height, metrics);
        hover = Bake(styles.Hover, ornament, theme, scale, width, height, metrics);
        pressed = Bake(styles.Active, ornament, theme, scale, width, height, metrics);
        disabled = Bake(styles.Disabled, ornament, theme, scale, width, height, metrics);
        focusRing = BakeFocusRing(styles.Normal, theme, scale, width, height, metrics);
    }

    /// <summary>
    /// The label fitted to the button (TY-06, D6: a display label): shrinks by at most 15 % (never below the essential <c>sm</c>), then
    /// ends in the ellipsis with the full label in a tooltip (<see cref="RenderInteractiveElements"/>). Measured as drawn: small-caps
    /// runs at the full and the small size (device px), inside the ornate padding.
    /// </summary>
    private void FitLabel(int width, UixOrnateButtonMetrics metrics, float scale)
    {
        using var surface = new ImageSurface(Format.Argb32, 1, 1);
        using var ctx = new Context(surface);
        float room = width - 2f * metrics.PaddingX * scale;
        UixFittedText fit = UixTextFit.DisplayLabel(label, room, metrics.FontSize, MainMenuUi.Theme.Typography.Sizes.Sm,
            (text, size) => (float)RunsWidth(ctx, text, size));
        shownLabel = fit.Text;
        labelSize = fit.FontSize;
        labelTooltip = fit.Tooltip;
        labelRect = default;
    }

    /// <summary>The unscaled width that shows <paramref name="text"/> in full: the label at its design size plus the ornate padding.</summary>
    public static float RequiredWidth(string text)
    {
        using var surface = new ImageSurface(Format.Argb32, 1, 1);
        using var ctx = new Context(surface);
        UixOrnateButtonMetrics metrics = UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize);
        return MathF.Ceiling((float)RunsWidth(ctx, text, metrics.FontSize) / MainMenuUi.GuiScale) + 2f * metrics.PaddingX;
    }

    private static double RunsWidth(Context ctx, string text, float size)
    {
        CairoFont full = LabelFont(size);
        CairoFont small = LabelFont(size * UixOrnateButtonStyles.SmallCapsScale);
        double total = 0;
        foreach ((string run, bool isSmall) in UixOrnateButtonStyles.SmallCapsRuns(text))
        {
            (isSmall ? small : full).SetupContext(ctx);
            total += ctx.TextExtents(run).XAdvance;
        }
        return total;
    }

    /// <summary>
    /// The fifth texture (ST-02): only the focus ring, around the Normal body rect (<see cref="UixFocusRing.Build(UixRect, float, UixColor, float, float)"/>
    /// + <see cref="UixFocusRing.Chamfer"/> by the ornate cut), same size and margin as the state textures.
    /// </summary>
    private LoadedTexture BakeFocusRing(UixVisual visual, UixTheme theme, float scale, int width, int height, UixOrnateButtonMetrics metrics)
    {
        using var surface = new ImageSurface(Format.Argb32, width + 2 * margin, height + 2 * margin);
        using (Context ctx = genContext(surface))
        {
            UixShapeStyle body = visual.ToShapeStyle(new UixRect(margin, margin, width, height), theme, scale);
            UixShapeStyle ring = UixFocusRing.Build(body.Rect, visual.Radius, UixMainMenuStyles.ButtonPalette.FrameLight, scale, 1f);
            UixCairo.FillShape(ctx, UixFocusRing.Chamfer(ring, metrics.Cut, scale));
        }
        var texture = new LoadedTexture(capi);
        generateTexture(surface, ref texture);
        return texture;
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
            // The first bake after FitLabel (Normal) records the label rect; the other states draw the same label.
            DrawLabel(ctx, body.Rect, visual, ornament, labelRect.Width <= 0f);
        }
        var texture = new LoadedTexture(capi);
        generateTexture(surface, ref texture);
        return texture;
    }

    /// <summary>
    /// The small-caps label (fitted, <see cref="FitLabel"/>), its capitals optically centred, with the palette's emboss (highlight above,
    /// shadow below). <paramref name="record"/>: keep the drawn label's rect (button-relative) as the tooltip's hit rect.
    /// </summary>
    private void DrawLabel(Context ctx, UixRect body, UixVisual visual, UixOrnament ornament, bool record)
    {
        IReadOnlyList<(string Text, bool Small)> runs = UixOrnateButtonStyles.SmallCapsRuns(shownLabel);
        if (runs.Count == 0)
        {
            return;
        }
        CairoFont full = LabelFont(labelSize);
        CairoFont small = LabelFont(labelSize * UixOrnateButtonStyles.SmallCapsScale);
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
        if (record)
        {
            FontExtents extents = ctx.FontExtents;
            labelRect = new UixRect((float)(x - margin), (float)(baseline - extents.Ascent - margin), (float)total, (float)(extents.Ascent + extents.Descent));
        }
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
        bool over = Enabled && IsPositionInside(api.Input.MouseX, api.Input.MouseY);
        LoadedTexture? texture = !Enabled ? disabled : down ? pressed : over ? hover : normal;
        if (texture is null)
        {
            return;
        }
        double x = UixPixel.RoundHalfUp(Bounds.renderX) - margin;
        double y = UixPixel.RoundHalfUp(Bounds.renderY) - margin;
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x, y, texture.Width, texture.Height);
        if (Enabled && HasFocus && focusVisible && focusRing is not null)
        {
            // ST-02: focus-visible (keyboard focus only), over whichever state texture is shown.
            api.Render.Render2DTexturePremultipliedAlpha(focusRing.TextureId, x, y, focusRing.Width, focusRing.Height);
        }
        RenderLabelTip(x + margin, y + margin, deltaTime);
    }

    /// <summary>TY-06: an ellipsized label shows the full label on hover (hit rect = the drawn label; the button's one tooltip).</summary>
    private void RenderLabelTip(double originX, double originY, float deltaTime)
    {
        if (labelTooltip is null && textTips is null)
        {
            return;
        }
        if (!MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
        {
            return;
        }
        textTips ??= new UixTextTips(capi);
        textTips.Clear();
        if (labelTooltip is not null)
        {
            // A label cut to nothing has no drawn rect: the whole button names it.
            UixRect rect = labelRect.Width > 0f ? labelRect : new UixRect(0f, 0f, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
            textTips.Add(rect, labelTooltip);
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, Bounds.PointInside(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime, (float)originX, (float)originY);
    }

    /// <summary>
    /// ST-03 / PX-10: the hit is the snapped rect the state texture is drawn on (<see cref="UixHitTarget.Snapped"/> at
    /// <c>Bounds.renderX</c> / <c>renderY</c>, half-open), not vanilla's fractional, right / bottom-inclusive <c>Bounds.PointInside</c>,
    /// and it follows a render offset like the draw. Hover, mouse-down (vanilla's <c>OnMouseDown</c>), mouse-up
    /// (<see cref="OnMouseUpOnElement"/>) and the main menu's click routing (<see cref="MainMenuLeftPatch"/>) all use it. The pressed
    /// look's offset is baked inside the texture, so it never moves the hit rect.
    /// </summary>
    private UixRect HitRect => UixHitTarget.Snapped(Bounds.renderX, Bounds.renderY, Bounds.OuterWidth, Bounds.OuterHeight);

    public override bool IsPositionInside(int posX, int posY)
        => UixHitTarget.Contains(HitRect, posX, posY) && (InsideClipBounds is null || InsideClipBounds.PointInside(posX, posY));

    /// <summary>
    /// Vanilla's release test, on <see cref="IsPositionInside"/> instead of <c>Bounds.PointInside</c> (ST-03), so a press and its release
    /// agree at the edge. Without the private field (another game build) vanilla's handler runs.
    /// </summary>
    public override void OnMouseUpOnElement(ICoreClientAPI api, MouseEvent args)
    {
        if (MouseDownRef is null)
        {
            base.OnMouseUpOnElement(api, args);
            return;
        }
        ref bool mouseDown = ref MouseDownRef(this);
        if (Enabled && mouseDown && IsPositionInside(args.X, args.Y)
            && (args.Button == EnumMouseButton.Left || args.Button == EnumMouseButton.Right))
        {
            args.Handled = onClick();
        }
        mouseDown = false;
    }

    /// <summary>The baked ring replaces vanilla's focus overlay (<see cref="IUixFocusRingOwner"/>) once the textures exist.</summary>
    public bool DrawsOwnFocusRing => focusRing is not null;

    /// <summary>A focus that arrives with a pointer press (the composer focuses right after the mouse-down) shows no ring.</summary>
    public override void OnFocusGained()
    {
        base.OnFocusGained();
        focusVisible = MouseDownRef?.Invoke(this) != true;
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        focusVisible = false;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseDownOnElement(api, args);
        focusVisible = false;
    }

    /// <summary>Enter stays vanilla's; Space activates the focused button the same way (STYLE-GUIDE 10.2, audit ST-02).</summary>
    public override void OnKeyDown(ICoreClientAPI api, KeyEvent args)
    {
        if (Visible && HasFocus && args.KeyCode == (int)GlKeys.Space)
        {
            args.Handled = true;
            if (Enabled)
            {
                if (PlaySound)
                {
                    api.Gui.PlaySound("menubutton_press");
                }
                args.Handled = onClick();
            }
            return;
        }
        base.OnKeyDown(api, args);
    }

    private void DisposeTextures()
    {
        normal?.Dispose();
        hover?.Dispose();
        pressed?.Dispose();
        disabled?.Dispose();
        focusRing?.Dispose();
        normal = hover = pressed = disabled = focusRing = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
        textTips?.Dispose();
        textTips = null;
    }
}

/// <summary>
/// The BetterUIX title image (<see cref="MainMenuLogo"/>, <c>title.png</c>) on the main menu's home screen and the home layer (drawn by <see cref="MainMenuHomePatch"/> full-window at <see cref="HomeZ"/>,
/// after the credits column and before everything else of the screen, so it lies over the credits (user decision 2026-12-18) and the
/// buttons, greeting box and bar lie over it; it is a plain draw, not an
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
    /// Depth of the home screen's logo: in front of vanilla's menu background (z 10), its hidden title logo (z 20) and the credits
    /// (<see cref="CreditsZ"/>), behind every other part of the menu (z 50 and up). The menu draws with depth test LEQUAL (larger z in
    /// front), so the full-window logo can never hide a later draw at z 50 and up, whatever the order.
    /// </summary>
    public const float HomeZ = 30f;

    /// <summary>
    /// Depth of the credits column (both credits renderers): in front of vanilla's background and hidden title logo, BEHIND the logo
    /// (<see cref="HomeZ"/>; user decision 2026-12-18: the title lies over the credits where they overlap). <see cref="MainMenuHomePatch"/>
    /// draws the credits before the logo, so with the depth test off (home layer) painter's order gives the same result.
    /// </summary>
    public const float CreditsZ = 25f;

    /// <summary>Draws the logo into <paramref name="rect"/> (screen pixels, whole-pixel position) at depth <paramref name="z"/>;
    /// nothing for an empty rect.</summary>
    public void Render(UixRect rect, float z = UixZ.Base)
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
