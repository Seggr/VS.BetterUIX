using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A full-screen backdrop in the theme's overlay colour (the death screen's replacement for vanilla's grey background),
/// fading in over the theme's slow motion duration from <c>startOpacity</c>. Draws nothing without a <see cref="UixRuntime"/>.
/// It renders every frame while its screen is open, so it also watches the screen's <see cref="UixRebuildKey"/>: the first frame
/// whose current key no longer matches the one the screen was built with calls <c>onSizeChanged</c>, once (SC-01).
/// <para>
/// Passive to input (<see cref="UixPassiveElement"/>): it is added as an interactive element (for the per-frame fade and the size
/// check) but never consumes a mouse press, release or wheel event and never takes focus. Its composer comes before the menu composer
/// and fills the screen, so the content composers walked after it (the menu card and its buttons) still get every click - like
/// vanilla's static grey background, which never sees mouse events.
/// </para>
/// </summary>
public sealed class UixScreenBackdrop : UixPassiveElement
{
    private readonly AnimatedValue<float> opacity;
    private readonly GuiComposer composer;
    private readonly UixRebuildKey builtSize;
    private readonly Func<UixRebuildKey>? currentSize;
    private readonly Action? onSizeChanged;
    private bool started;
    private bool sizeChangeRaised;

    public UixScreenBackdrop(ICoreClientAPI capi, ElementBounds bounds, GuiComposer composer, float startOpacity = 0f,
        UixRebuildKey builtSize = default, Func<UixRebuildKey>? currentSize = null, Action? onSizeChanged = null)
        : base(capi, bounds)
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        opacity = AnimatedValue.Float(Math.Clamp(startOpacity, 0f, 1f));
        this.builtSize = builtSize;
        this.currentSize = currentSize;
        this.onSizeChanged = onSizeChanged;
    }

    public override bool Focusable => false;

    /// <summary>The current fade opacity (0..1), carried into the backdrop of a recompose.</summary>
    public float Opacity => Math.Clamp(opacity.Value, 0f, 1f);

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!sizeChangeRaised && currentSize is not null && onSizeChanged is not null
            && UixRebuildKey.NeedsRebuild(builtSize, currentSize()))
        {
            // Raised once: the recompose replaces this element with one built for the new size.
            sizeChangeRaised = true;
            onSizeChanged();
        }
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        if (!started)
        {
            started = true;
            opacity.AnimateTo(1f, theme.Motion.Seconds(UixDuration.Slow), UixEasing.Resolve(theme.Motion.EasingStandard));
        }
        opacity.Update(deltaTime);
        var screen = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        // At the backdrop composer's depth, like vanilla's grey background (the menu composer is drawn after it).
        runtime.Shapes.Draw(UixShapeStyle.Solid(screen, theme.Colors.Overlay, 0f) with { Opacity = Math.Clamp(opacity.Value, 0f, 1f) },
            composer.zDepth);
    }
}
