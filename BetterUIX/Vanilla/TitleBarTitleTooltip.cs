using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// The full-title tooltip of a dialog title bar whose title had to be ellipsized: hovering the drawn title shows the full
/// title in a BetterUIX tooltip (<see cref="UixTooltipPresenter"/>: same look and 450 ms delay as every BetterUIX tooltip,
/// hidden while a mouse button is down, e.g. while dragging the bar). Titles that fit show nothing. Used by
/// <see cref="UixThemedDialogTitleBar"/> and, for vanilla title bars, by <see cref="TitleBarMovablePatch"/>.
/// </summary>
internal sealed class TitleBarTitleTooltip : IDisposable
{
    private readonly ICoreClientAPI capi;
    private readonly UixTooltipPresenter presenter;
    private string? text;
    private UixRect hover;

    public TitleBarTitleTooltip(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        presenter = new UixTooltipPresenter(capi, "", null, UixTooltipSide.Top);
    }

    /// <summary>
    /// Sets what the bar draws (call when composing): the full title, the drawn (possibly ellipsized) title, where it starts
    /// and how wide it is (render px, relative to the bar) and the bar height.
    /// </summary>
    public void Update(string? fullTitle, string? shownTitle, float titleLeft, float shownWidth, float barHeight)
    {
        text = UixTitleBarMovableLayout.TitleTooltip(fullTitle, shownTitle);
        hover = UixTitleBarMovableLayout.TitleHoverRect(titleLeft, shownWidth, barHeight);
        if (text is not null)
        {
            // Regenerates the texture (theme / GUI scale may have changed since the last compose).
            presenter.Text = text;
        }
    }

    /// <summary>Advances the hover timer and draws the tooltip while the title of <paramref name="bar"/> is hovered.</summary>
    public void Render(UixRuntime runtime, GuiElement bar, float deltaTime)
    {
        if (text is null)
        {
            return;
        }
        int mx = capi.Input.MouseX;
        int my = capi.Input.MouseY;
        float ax = (float)bar.Bounds.absX + hover.X;
        float ay = (float)bar.Bounds.absY + hover.Y;
        bool hovered = !UixOverlays.IsPointerCovered && mx >= ax && mx < ax + hover.Width && my >= ay && my < ay + hover.Height;
        UixRect anchor = hover.Offset((float)bar.Bounds.renderX, (float)bar.Bounds.renderY);
        presenter.Render(runtime, anchor, hovered, false, UixSafeApi.IsLeftMouseDown(capi), deltaTime);
    }

    public void Dispose() => presenter.Dispose();
}
