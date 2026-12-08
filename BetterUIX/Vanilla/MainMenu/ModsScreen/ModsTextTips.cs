using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The cut texts of one Mods screen painter (STYLE-GUIDE §6 text fit, TY-06): every ellipsized text is recorded with the rect it was
/// drawn in (<see cref="Add"/> / <see cref="AddLine"/>, render px relative to an origin) and its full text. <see cref="Render"/> (every
/// frame, with that origin) hit-tests the pointer and drives the screen's one shared tooltip (<see cref="ModsTooltipHost"/>); hover and
/// the tooltip anchor use the drawn text rect. Holds no GPU resources.
/// </summary>
internal sealed class ModsTextTips
{
    private readonly List<(UixRect Rect, string Text)> tips = new();

    /// <summary>Forgets the recorded rects (call before re-painting).</summary>
    public void Clear() => tips.Clear();

    /// <summary>Records a cut text drawn in (x, y, w, h); blank texts and empty rects are ignored.</summary>
    public void Add(double x, double y, double w, double h, string fullText)
    {
        if (!string.IsNullOrWhiteSpace(fullText) && w > 0 && h > 0)
        {
            tips.Add((new UixRect((float)x, (float)y, (float)w, (float)h), fullText));
        }
    }

    /// <summary>
    /// Records <paramref name="shown"/> drawn by <see cref="ModsPaint.Line"/> at (x, centreY): its real advance by its ink band. Nothing
    /// when nothing was drawn ("" from an elision that could not fit even the ellipsis): there is no text to hover.
    /// </summary>
    public void AddLine(CairoFont font, string shown, double x, double centreY, string fullText)
    {
        if (string.IsNullOrEmpty(shown))
        {
            return;
        }
        double h = ModsPaint.InkHeight(font);
        Add(x, centreY - h / 2, ModsPaint.Width(font, shown), h, fullText);
    }

    /// <summary>
    /// Every frame: shows the full text of the recorded cut text under the pointer (rects offset by the origin) when
    /// <paramref name="pointerAllowed"/>, and lets the shared tooltip hide when this painter owned it and nothing is hovered (also when
    /// nothing is recorded).
    /// </summary>
    public void Render(ICoreClientAPI api, UixRuntime runtime, double originX, double originY, bool pointerAllowed, float deltaTime)
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        if (pointerAllowed)
        {
            foreach ((UixRect r, string text) in tips)
            {
                double x = originX + r.X;
                double y = originY + r.Y;
                if (mx >= x && mx < x + r.Width && my >= y && my < y + r.Height)
                {
                    ModsTooltipHost.Drive(this, api, runtime, text, new UixRect((float)x, (float)y, r.Width, r.Height), deltaTime);
                    return;
                }
            }
        }
        ModsTooltipHost.Drive(this, api, runtime, null, default, deltaTime);
    }

    /// <summary>Gives up the shared tooltip if this painter owns it (its element goes away).</summary>
    public void Release() => ModsTooltipHost.Release(this);
}

/// <summary>
/// The Mods screen's ONE text tooltip (review 2026-12-07): a single <see cref="UixTooltipPresenter"/> created lazily and reused for
/// every cut text (its <see cref="UixTooltipPresenter.Text"/> is swapped, never a new presenter per text), owned by the painter that
/// last had a hovered cut text. Only the owner advances it while nothing is hovered, so it hides (and its hover delay resets) before
/// another painter shows it. Disposed with the screen: at every Mods screen decoration, when the mod manager layout's tip layer is
/// disposed, and when the Mods screen patches reset.
/// </summary>
internal static class ModsTooltipHost
{
    private static UixTooltipPresenter? presenter;
    private static object? owner;
    private static UixRect anchor;

    /// <summary>
    /// One frame of <paramref name="source"/>: with a <paramref name="text"/> it takes the tooltip and shows that text at
    /// <paramref name="rect"/>; without, the owner lets it hide (non-owners do nothing).
    /// </summary>
    public static void Drive(object source, ICoreClientAPI api, UixRuntime runtime, string? text, UixRect rect, float deltaTime)
    {
        if (text is not null)
        {
            if (presenter is null)
            {
                presenter = new UixTooltipPresenter(api, text);
            }
            else if (!string.Equals(presenter.Text, text, StringComparison.Ordinal))
            {
                presenter.Text = text;
            }
            owner = source;
            anchor = rect;
            presenter.Render(runtime, anchor, true, false, UixSafeApi.IsLeftMouseDown(api), deltaTime);
            return;
        }
        if (presenter is null || !ReferenceEquals(owner, source))
        {
            return;
        }
        presenter.Render(runtime, anchor, false, false, UixSafeApi.IsLeftMouseDown(api), deltaTime);
        if (!presenter.IsShowing)
        {
            owner = null;
        }
    }

    /// <summary>Drops <paramref name="source"/>'s ownership; a still showing tooltip is reset (disposed, re-created on the next hover).</summary>
    public static void Release(object source)
    {
        if (ReferenceEquals(owner, source))
        {
            Reset();
        }
    }

    /// <summary>Disposes the presenter and clears the owner (screen rebuilt / left, patches reset).</summary>
    public static void Reset()
    {
        presenter?.Dispose();
        presenter = null;
        owner = null;
    }
}

/// <summary>
/// The per-frame pass for the <see cref="ModsTextTips"/> of a static element (the mod manager chrome): rects relative to the screen
/// position <paramref name="origin"/> returns, the same point the element painted from.
/// </summary>
internal sealed class ModsTextTipLayer : GuiElement
{
    private readonly ModsTextTips tips;
    private readonly Func<(double X, double Y)> origin;

    public ModsTextTipLayer(ICoreClientAPI capi, ElementBounds bounds, ModsTextTips tips, Func<(double X, double Y)> origin)
        : base(capi, bounds)
    {
        this.tips = tips;
        this.origin = origin;
    }

    public override bool Focusable => false;

    public override void ComposeElements(Cairo.Context ctxStatic, Cairo.ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!ModsScreenState.Active(ModManagerLayout.Part) || !MainMenuUi.TryGetRuntime(api, out UixRuntime? rt))
        {
            return;
        }
        try
        {
            (double x, double y) = origin();
            // No early return without tips: the owner must keep driving the tooltip until it has hidden.
            tips.Render(api, rt, x, y, !UixPopups.IsBlocked(this, api.Input.MouseX, api.Input.MouseY), deltaTime);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        // The layout goes away with its composer: the screen's shared tooltip goes with it.
        ModsTooltipHost.Reset();
    }
}
