using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// One overflow arrow of a vertical nav list (class <c>nav.scroll</c>, <see cref="UixNavigationStyles.ScrollArrow"/>): a full-width strip
/// with a chevron above (<see cref="Down"/> false) or below the list. A click or Enter / Space runs <see cref="OnStep"/> (the host scrolls the
/// list by one entry, <see cref="UixNavOverflow.Step"/>). <see cref="CanStep"/> is read every frame: false (the list is at that end) shows
/// the Disabled state and ignores clicks. Layout: <see cref="UixNavOverflow.Layout"/>.
/// </summary>
public class UixNavScrollArrow : UixElement
{
    private readonly UixIconTexture icon;

    public UixNavScrollArrow(ICoreClientAPI capi, ElementBounds bounds, bool down, Action? onStep = null)
        : base(capi, bounds, UixNavigationStyles.ScrollArrowClass)
    {
        Down = down;
        OnStep = onStep;
        icon = new UixIconTexture(capi);
    }

    /// <summary>The arrow below the list (chevron down); false = above it (chevron up).</summary>
    public bool Down { get; }

    /// <summary>Runs on a click / Enter / Space while enabled.</summary>
    public Action? OnStep { get; set; }

    /// <summary>Whether the list can scroll this way (null = always); polled every frame into <see cref="UixElement.Enabled"/>.</summary>
    public Func<bool>? CanStep { get; set; }

    protected override bool IsClickable => true;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        icon.Generate(Down ? UixIcon.ChevronDown : UixIcon.ChevronUp, UixNavOverflow.IconSize);
        SyncEnabled();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        SyncEnabled();
        DrawShape(runtime, visual);
        UixRect rect = LayoutRect;
        icon.RenderCentered(rect.CenterX, rect.CenterY + visual.OffsetPx(GuiScale), visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
    }

    protected override void OnActivated()
    {
        SyncEnabled();
        if (!Enabled)
        {
            return;
        }
        api.Gui.PlaySound("menubutton_press");
        OnStep?.Invoke();
    }

    private void SyncEnabled()
    {
        if (CanStep is not { } can)
        {
            return;
        }
        bool enabled;
        try
        {
            enabled = can();
        }
        catch (Exception)
        {
            enabled = false;
        }
        if (enabled != Enabled)
        {
            Enabled = enabled;
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        icon.Dispose();
    }
}
