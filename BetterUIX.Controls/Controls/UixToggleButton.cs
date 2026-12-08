using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed toggle / icon button that IS a vanilla <see cref="GuiElementToggleButton"/> (batch 7c, gap G11): vanilla code reading it back with
/// <c>GetToggleButton(key)</c> (a hard cast, also <c>ToggleButtonsSetValue</c> for groups) keeps working, and all behaviour stays vanilla's
/// (<see cref="GuiElementToggleButton.On"/>, <see cref="GuiElementToggleButton.Toggleable"/>, <see cref="GuiElementToggleButton.SetValue"/>,
/// the press toggling On and calling the handler, the momentary reset on release, Enter while focused, the toggle sound). Only the drawing
/// changes: the button resolves <see cref="UixVanillaControlStyles.ToggleClass"/> / <see cref="UixVanillaControlStyles.ToggleOnClass"/>
/// (normal / hover / pressed / disabled), its <see cref="GuiElementToggleButton.icon"/> is drawn with vanilla's icon set
/// (<c>capi.Gui.Icons</c>: built-in names and registered ones such as <c>worldedit/chiselbrush</c>) tinted by the state's text colour, and its
/// text in the theme font. Without a running <see cref="UixRuntime"/> (main menu), or after any drawing error, vanilla draws.
/// </summary>
public class UixToggleButton : GuiElementToggleButton
{
    private readonly UixVanillaIconTexture iconTexture;
    private readonly UixTextTexture label;
    private AnimatedValue<UixVisual>? visual;
    private bool wasOn;
    private bool themed;
    private bool failed;

    /// <param name="capi">The client API.</param>
    /// <param name="icon">Vanilla icon code (empty / null: text only).</param>
    /// <param name="text">Button text (empty for icon buttons).</param>
    /// <param name="font">Vanilla's font (its size sizes the themed label; vanilla draws with it in the fallback).</param>
    /// <param name="onToggled">Vanilla's handler (receives the new <see cref="GuiElementToggleButton.On"/>).</param>
    /// <param name="bounds">The button bounds (also the hit area).</param>
    /// <param name="toggleable">True: stays on until pressed again; false: momentary (on while pressed).</param>
    public UixToggleButton(ICoreClientAPI capi, string? icon, string? text, CairoFont font, Action<bool>? onToggled, ElementBounds bounds,
        bool toggleable = false)
        : base(capi, icon!, text ?? "", font, onToggled!, bounds, toggleable)
    {
        iconTexture = new UixVanillaIconTexture(capi);
        label = new UixTextTexture(capi);
    }

    /// <summary>Ortho depth of the themed drawing.</summary>
    public float ZDepth { get; set; } = 50f;

    /// <summary>True when the themed drawing is in use (runtime present at compose, no drawing error since).</summary>
    public bool IsThemed => themed && !failed;

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        // Vanilla's textures (only drawn by the fallback) are composed into their own surfaces, never into the static one.
        base.ComposeElements(ctx, surface);
        themed = UixRuntime.Current is not null;
        if (!themed)
        {
            return;
        }
        try
        {
            UixTheme theme = UixRuntime.Current!.Theme;
            float unit = (float)(UixPixel.SafeScale(RuntimeEnv.GUIScale) * Scale);
            UixRect iconRect = UixVanillaControlLayout.ToggleIconRect(BoundsRect(), unit);
            if (!string.IsNullOrEmpty(icon))
            {
                iconTexture.Generate(icon, (int)UixPixel.RoundHalfUp(iconRect.Width), (int)UixPixel.RoundHalfUp(iconRect.Height));
            }
            else
            {
                iconTexture.Release();
            }
            string text = GetText() ?? "";
            if (text.Length > 0)
            {
                float size = Font is { UnscaledFontsize: > 0 } f ? (float)f.UnscaledFontsize : theme.Typography.Sizes.Sm;
                label.Generate(text, UixFonts.Create(theme.Typography, size, theme.Typography.ButtonWeight));
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed || failed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            RenderThemed(runtime, deltaTime);
        }
        catch (Exception ex)
        {
            Fail(ex);
            base.RenderInteractiveElements(deltaTime);
        }
    }

    private void RenderThemed(UixRuntime runtime, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixRect rect = BoundsRect();
        bool hovered = Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
        // A momentary button (icon / action buttons) is On only while pressed: that is its pressed look. A toggleable one shows on / off.
        bool toggledOn = Toggleable && On;
        UixInteractionState state = !enabled ? UixInteractionState.Disabled
            : !Toggleable && On ? UixInteractionState.Active
            : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;
        string cls = toggledOn ? UixVanillaControlStyles.ToggleOnClass : UixVanillaControlStyles.ToggleClass;
        UixVisual target = UixStyleRegistry.Resolve(cls, theme).Resolve(state);
        UixVisual v = Animate(target, state, toggledOn != wasOn, theme, deltaTime);
        wasOn = toggledOn;
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), ZDepth);
        UixColor tint = v.TextColor.MultiplyAlpha(v.Opacity);
        if (!iconTexture.IsEmpty)
        {
            UixRect iconRect = UixVanillaControlLayout.ToggleIconRect(rect, (float)(scale * Scale));
            iconTexture.Render(iconRect.X, iconRect.Y, tint, ZDepth);
        }
        if (!label.IsEmpty)
        {
            label.Render(UixPixel.RoundHalfUp(rect.CenterX - label.Width / 2f), UixPixel.RoundHalfUp(rect.CenterY - label.Height / 2f), tint, ZDepth);
        }
    }

    private UixVisual Animate(UixVisual target, UixInteractionState state, bool snap, UixTheme theme, float deltaTime)
    {
        if (visual is null || snap)
        {
            visual = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixMotion motion = theme.Motion;
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            visual.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        visual.Update(deltaTime);
        return visual.Value;
    }

    private UixRect BoundsRect() => new((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);

    private void Fail(Exception ex)
    {
        // Draw vanilla from now on (log once); On, the handler and the hit area never depended on the themed drawing.
        if (!failed)
        {
            failed = true;
            api.Logger.Error("[BetterUIX] The themed toggle button failed; drawing it like vanilla: {0}", ex);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        iconTexture.Dispose();
        label.Dispose();
    }
}

/// <summary>
/// A vanilla icon (<c>capi.Gui.Icons</c>, built-in names and registered custom / SVG icons) rasterised in white at a fixed pixel size and drawn
/// tinted (premultiplied), so themed controls can show the icon codes vanilla dialogs and mods pass around.
/// </summary>
public sealed class UixVanillaIconTexture : IDisposable
{
    private static readonly double[] White = { 1.0, 1.0, 1.0, 1.0 };

    private readonly ICoreClientAPI capi;
    private LoadedTexture? texture;

    public UixVanillaIconTexture(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
    }

    /// <summary>The icon code last generated (null before).</summary>
    public string? Icon { get; private set; }

    public bool IsEmpty => texture is null || texture.TextureId == 0;

    public int Width => texture?.Width ?? 0;

    public int Height => texture?.Height ?? 0;

    /// <summary>Rasterises <paramref name="icon"/> into a <paramref name="widthPx"/> x <paramref name="heightPx"/> texture (render pixels).</summary>
    public void Generate(string icon, int widthPx, int heightPx)
    {
        Release();
        Icon = icon;
        if (string.IsNullOrEmpty(icon) || widthPx <= 0 || heightPx <= 0)
        {
            return;
        }
        var surface = new ImageSurface(Format.Argb32, widthPx, heightPx);
        var ctx = new Context(surface);
        try
        {
            ctx.SetSourceRGBA(White[0], White[1], White[2], White[3]);
            capi.Gui.Icons.DrawIcon(ctx, icon, 0, 0, widthPx, heightPx, White);
            var loaded = new LoadedTexture(capi);
            capi.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref loaded);
            texture = loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    /// <summary>Draws the icon with its top-left at (<paramref name="x"/>, <paramref name="y"/>) render pixels, tinted by <paramref name="color"/>.</summary>
    public void Render(float x, float y, UixColor color, float z = 50f)
    {
        if (texture is null || texture.TextureId == 0 || color.A <= 0f)
        {
            return;
        }
        UixColor p = color.Premultiplied();
        capi.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), texture.Width, texture.Height, z,
            new Vec4f(p.R, p.G, p.B, p.A));
    }

    public void Release()
    {
        texture?.Dispose();
        texture = null;
    }

    public void Dispose() => Release();
}
