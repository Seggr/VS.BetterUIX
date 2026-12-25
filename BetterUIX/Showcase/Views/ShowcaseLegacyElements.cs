using System;
using System.Collections.Generic;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// Hosts one STATIC vanilla element (<see cref="GuiElementInset"/>, <see cref="GuiElementDialogBackground"/>) inside the
/// showcase's scroll view: static composer elements are baked into the composer texture and would not scroll, so the host
/// composes the real vanilla element (through whatever global restyle patch is active) into its own texture and renders it
/// at its own, scrolling position. <paramref name="padding"/> (constructor) leaves room for a dialog background's outer shade.
/// </summary>
internal sealed class ShowcaseStaticHost : UixElement
{
    private readonly GuiElement inner;
    private readonly ElementBounds surfaceBounds;
    private readonly double width;
    private readonly double height;
    private LoadedTexture texture;

    public ShowcaseStaticHost(ICoreClientAPI capi, ElementBounds bounds, double padding, Func<ElementBounds, GuiElement> create)
        : base(capi, bounds, UixFeedbackStyles.PanelClass)
    {
        ArgumentNullException.ThrowIfNull(create);
        width = Math.Max(1, bounds.fixedWidth);
        height = Math.Max(1, bounds.fixedHeight);
        surfaceBounds = ElementBounds.Fixed(0, 0, width, height).WithEmptyParent();
        surfaceBounds.IsDrawingSurface = true;
        double pad = Math.Clamp(padding, 0, Math.Min(width, height) / 2);
        ElementBounds innerBounds = ElementBounds.Fixed(pad, pad, width - 2 * pad, height - 2 * pad);
        surfaceBounds.WithChild(innerBounds);
        inner = create(innerBounds);
        texture = new LoadedTexture(capi);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        surfaceBounds.CalcWorldBounds();
        int w = Math.Max(1, (int)Math.Ceiling(scaled(width)));
        int h = Math.Max(1, (int)Math.Ceiling(scaled(height)));
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using Context ctx = genContext(surface);
        inner.ComposeElements(ctx, surface);
        TextureUpload.Upload(api, surface, ref texture);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (texture.TextureId == 0)
        {
            return;
        }
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, (float)Bounds.renderX, (float)Bounds.renderY, texture.Width, texture.Height,
            ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        texture.Dispose();
        inner.Dispose();
    }
}

/// <summary>
/// Gives the showcase's real vanilla scrollbars their heights. <c>SetHeights</c> needs calculated bounds, so this invisible
/// element is added after the scrollbars: the composer composes elements in insertion order, so its
/// <see cref="ComposeElements"/> runs once theirs have calculated their bounds.
/// </summary>
internal sealed class ShowcaseScrollbarFeeder : UixElement
{
    private readonly IReadOnlyList<(GuiElementScrollbar Scrollbar, float Visible, float Total)> scrollbars;

    public ShowcaseScrollbarFeeder(ICoreClientAPI capi, IReadOnlyList<(GuiElementScrollbar, float, float)> scrollbars)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0), UixFeedbackStyles.PanelClass)
    {
        this.scrollbars = scrollbars ?? throw new ArgumentNullException(nameof(scrollbars));
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        foreach ((GuiElementScrollbar scrollbar, float visible, float total) in scrollbars)
        {
            scrollbar.Bounds.CalcWorldBounds();
            scrollbar.SetHeights((float)scaled(visible), (float)scaled(total));
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        // Invisible.
    }
}
