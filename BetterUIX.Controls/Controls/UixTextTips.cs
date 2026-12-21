using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The ONE text tooltip of a screen or a control (STYLE-GUIDE §6 text fit, App. A D6, TY-06): a single
/// <see cref="UixTooltipPresenter"/> created lazily on the first hovered cut text and reused for every other (its
/// <see cref="UixTooltipPresenter.Text"/> is swapped, never a new presenter per text), owned by the source (a
/// <see cref="UixTextTips"/>) that last had a hovered cut text. Only the owner advances it while nothing is hovered, so it hides (and
/// its hover delay resets) before another source shows it. The tooltip draws outside any active scissor (scroll views, clipped
/// lists): it is a floating layer like vanilla's hover text. Dispose it with its screen / control (<see cref="Reset"/>; reusable).
/// </summary>
public sealed class UixTextTipHost : IDisposable
{
    private UixTooltipPresenter? presenter;
    private object? owner;
    private UixRect anchor;

    /// <summary>Whether the tooltip is showing.</summary>
    public bool IsShowing => presenter?.IsShowing == true;

    /// <summary>
    /// One frame of <paramref name="source"/>: with a <paramref name="text"/> it takes the tooltip and shows that text at
    /// <paramref name="rect"/> (render px, the drawn text rect), in <paramref name="font"/>'s face when given; without, the owner lets it
    /// hide (non-owners do nothing).
    /// </summary>
    public void Drive(object source, ICoreClientAPI capi, UixRuntime runtime, string? text, UixRect rect, bool pointerPressed, float deltaTime,
        Func<CairoFont, CairoFont>? font = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (text is not null)
        {
            presenter ??= new UixTooltipPresenter(capi, text);
            presenter.SetText(text, font);
            owner = source;
            anchor = rect;
            Draw(capi, runtime, true, pointerPressed, deltaTime);
            return;
        }
        if (presenter is null || !ReferenceEquals(owner, source))
        {
            return;
        }
        Draw(capi, runtime, false, pointerPressed, deltaTime);
        if (!presenter.IsShowing)
        {
            owner = null;
        }
    }

    private void Draw(ICoreClientAPI capi, UixRuntime runtime, bool hovered, bool pointerPressed, float deltaTime)
    {
        // Above and outside any clip (a cut cell in a scroll view): the scissor test is off while the tooltip draws, then restored.
        bool clipped = capi.Render.ScissorStack.Count > 0;
        if (clipped)
        {
            capi.Render.GlScissorFlag(false);
        }
        try
        {
            presenter!.Render(runtime, anchor, hovered, false, pointerPressed, deltaTime);
        }
        finally
        {
            if (clipped)
            {
                UixScissor.Reapply(capi);
            }
        }
    }

    /// <summary>Drops <paramref name="source"/>'s ownership; a still showing tooltip is reset (disposed, re-created on the next hover).</summary>
    public void Release(object source)
    {
        if (ReferenceEquals(owner, source))
        {
            Reset();
        }
    }

    /// <summary>Disposes the presenter and clears the owner (screen rebuilt / left); the host stays usable.</summary>
    public void Reset()
    {
        presenter?.Dispose();
        presenter = null;
        owner = null;
    }

    public void Dispose() => Reset();
}

/// <summary>
/// The cut (ellipsized) texts of one control or painter and their full texts (STYLE-GUIDE §6 text fit, D6, TY-06): every frame the
/// owner clears the list, records each cut text with the rect it was drawn in (<see cref="Add(UixRect, string?)"/> /
/// <see cref="AddCut"/>; render px, optionally relative to an origin) and calls <see cref="Render"/>, which hit-tests the pointer and
/// drives the tooltip: hover and the tooltip anchor use the drawn text rect. One tooltip per control (its own
/// <see cref="UixTextTipHost"/>, disposed with it) unless a screen passes its shared host. Nothing is recorded for a text drawn as ""
/// (not even the ellipsis fitted): there is nothing to hover.
/// </summary>
public sealed class UixTextTips : IDisposable
{
    private readonly ICoreClientAPI capi;
    private readonly UixTextTipHost host;
    private readonly bool ownsHost;
    private readonly List<(UixRect Rect, string Text, Func<CairoFont, CairoFont>? Font)> tips = new();

    /// <param name="capi">The client API (the presenter is made on the first hover).</param>
    /// <param name="sharedHost">The screen's one tooltip; null for a tooltip of this control's own.</param>
    public UixTextTips(ICoreClientAPI capi, UixTextTipHost? sharedHost = null)
    {
        this.capi = capi;
        ownsHost = sharedHost is null;
        host = sharedHost ?? new UixTextTipHost();
    }

    /// <summary>The number of recorded cut texts.</summary>
    public int Count => tips.Count;

    /// <summary>Forgets the recorded rects (call before recording a frame / a paint).</summary>
    public void Clear() => tips.Clear();

    /// <summary>
    /// Records a cut text drawn in <paramref name="rect"/> with its full text (shown in <paramref name="font"/>'s face when the text has its
    /// own); blank texts and empty rects are ignored.
    /// </summary>
    public void Add(UixRect rect, string? fullText, Func<CairoFont, CairoFont>? font = null)
    {
        if (!string.IsNullOrWhiteSpace(fullText) && rect.Width > 0f && rect.Height > 0f)
        {
            tips.Add((rect, fullText, font));
        }
    }

    /// <summary>Records a cut text drawn in (x, y, w, h).</summary>
    public void Add(float x, float y, float width, float height, string? fullText) => Add(new UixRect(x, y, width, height), fullText);

    /// <summary>
    /// Records <paramref name="texture"/> drawn at (x, y) when its text is a cut of <paramref name="fullText"/>
    /// (<see cref="UixTextFit.TooltipFor"/>); nothing when it shows the full text or nothing at all.
    /// </summary>
    public void AddCut(UixTextTexture texture, float x, float y, string? fullText, Func<CairoFont, CairoFont>? font = null)
    {
        ArgumentNullException.ThrowIfNull(texture);
        if (!texture.IsEmpty && UixTextFit.TooltipFor(fullText, texture.Text) is { } tip)
        {
            Add(new UixRect(x, y, texture.Width, texture.Height), tip, font);
        }
    }

    /// <summary>
    /// The full text of the recorded cut text under (x, y) with its rect (offset by the origin), or null. Half-open rects: the right
    /// and bottom edges are outside.
    /// </summary>
    public string? Find(float x, float y, out UixRect rect, float originX = 0f, float originY = 0f)
        => Find(x, y, out rect, out _, originX, originY);

    private string? Find(float x, float y, out UixRect rect, out Func<CairoFont, CairoFont>? font, float originX, float originY)
    {
        foreach ((UixRect r, string text, Func<CairoFont, CairoFont>? face) in tips)
        {
            float left = originX + r.X;
            float top = originY + r.Y;
            if (x >= left && x < left + r.Width && y >= top && y < top + r.Height)
            {
                rect = new UixRect(left, top, r.Width, r.Height);
                font = face;
                return text;
            }
        }
        rect = default;
        font = null;
        return null;
    }

    /// <summary>
    /// Every frame (also with nothing recorded, so the tooltip can hide): shows the full text of the cut text under the pointer when
    /// <paramref name="pointerAllowed"/> (the owner's hover test: inside it, not covered by a popup / modal), else lets the tooltip
    /// hide. Rects are offset by (<paramref name="originX"/>, <paramref name="originY"/>).
    /// </summary>
    public void Render(UixRuntime runtime, int pointerX, int pointerY, bool pointerAllowed, bool pointerPressed, float deltaTime,
        float originX = 0f, float originY = 0f)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        string? text = null;
        UixRect rect = default;
        Func<CairoFont, CairoFont>? font = null;
        if (pointerAllowed)
        {
            text = Find(pointerX, pointerY, out rect, out font, originX, originY);
        }
        host.Drive(this, capi, runtime, text, rect, pointerPressed, deltaTime, font);
    }

    /// <summary>Gives up the tooltip (the control is hidden or rebuilt); the next hover makes it again.</summary>
    public void Release()
    {
        if (ownsHost)
        {
            host.Reset();
        }
        else
        {
            host.Release(this);
        }
    }

    public void Dispose()
    {
        tips.Clear();
        Release();
    }
}
