using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>A control that owns a floating layer (select list, menu) registered with <see cref="UixPopups"/>.</summary>
public interface IUixPopupOwner
{
    /// <summary>The owning element (its own presses are never blocked by its own popup).</summary>
    GuiElement OwnerElement { get; }

    bool IsPopupOpen { get; }

    /// <summary>Whether the open popup covers the point (render pixels, i.e. mouse coordinates).</summary>
    bool PopupContains(int x, int y);

    /// <summary>Closes the popup (e.g. Escape handled by the dialog, another popup opening).</summary>
    void ClosePopup();
}

/// <summary>What a <see cref="UixPopupLayer"/> draws and hit-tests.</summary>
public interface IUixPopupLayerHost : IUixPopupOwner
{
    /// <summary>Whether anything of the popup is on screen (open, or still fading out).</summary>
    bool IsPopupVisible { get; }

    /// <summary>The cursor over the popup at the mouse position (null for the default arrow).</summary>
    string? PopupCursor { get; }

    /// <summary>Draws the popup; called from the layer's render pass, after every other element.</summary>
    void RenderPopup(float deltaTime);
}

/// <summary>
/// Registry of open popups, shared by all composers (popups are a screen-space concept).
/// <para>
/// Why it exists: the vanilla composer delivers a mouse press to its elements in insertion order and
/// stops at the first one that handles it, so an element added BEFORE a select would steal presses that
/// land on the select's open list. Every <see cref="UixElement"/> therefore ignores presses and hover
/// inside another element's open popup (<see cref="IsBlocked"/>). Vanilla elements do not know about
/// it: keep popups from opening over vanilla interactive elements added earlier (text editors).
/// </para>
/// <para>
/// Escape: the client's GUI manager handles Escape before dialogs see the key (it calls
/// <c>GuiDialog.OnEscapePressed</c>, which closes the dialog). Dialogs hosting popups should override
/// <c>OnEscapePressed</c> and return <c>false</c> when <see cref="HandleEscape"/> closed a popup, so Escape
/// closes the popup but not the dialog. In game the mod also routes the GUI manager's Escape through
/// <see cref="UixEscapeRouting"/> before any dialog sees it, so converted vanilla dialogs (which cannot override) behave the same.
/// </para>
/// A popup whose owner stops rendering (dialog closed, composer replaced) expires after
/// <see cref="StaleAfterMs"/> so it can never block input elsewhere.
/// </summary>
public static class UixPopups
{
    /// <summary>A popup that was not rendered for this long is treated as closed.</summary>
    public const long StaleAfterMs = 300;

    private static readonly List<IUixPopupOwner> Open = new();
    private static readonly Dictionary<IUixPopupOwner, long> LastSeen = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether any popup is open.</summary>
    public static bool AnyOpen
    {
        get
        {
            Prune();
            return Open.Count > 0;
        }
    }

    /// <summary>Records a newly opened popup (topmost). Other open popups close first.</summary>
    public static void Opened(IUixPopupOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Prune();
        foreach (IUixPopupOwner other in Open.ToArray())
        {
            if (!ReferenceEquals(other, owner))
            {
                other.ClosePopup();
            }
        }
        Open.Remove(owner);
        Open.Add(owner);
        Touch(owner);
    }

    /// <summary>Removes a popup (closed or disposed).</summary>
    public static void Closed(IUixPopupOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Open.Remove(owner);
        LastSeen.Remove(owner);
    }

    /// <summary>Marks a popup as alive; called by the owner every frame it renders.</summary>
    public static void Touch(IUixPopupOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        LastSeen[owner] = Environment.TickCount64;
    }

    /// <summary>
    /// Whether a press / hover at (x, y) on <paramref name="element"/> is covered by another element's open
    /// popup (the element must then ignore it).
    /// </summary>
    public static bool IsBlocked(GuiElement element, int x, int y)
    {
        if (Open.Count == 0)
        {
            return false;
        }
        Prune();
        for (int i = Open.Count - 1; i >= 0; i--)
        {
            IUixPopupOwner owner = Open[i];
            if (!ReferenceEquals(owner.OwnerElement, element) && owner.IsPopupOpen && owner.PopupContains(x, y))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Closes the topmost popup. Returns false when none was open.</summary>
    public static bool CloseTopmost()
    {
        Prune();
        if (Open.Count == 0)
        {
            return false;
        }
        Open[^1].ClosePopup();
        return true;
    }

    /// <summary>
    /// For <c>GuiDialog.OnEscapePressed</c> overrides: closes the topmost popup and returns true when one was
    /// open (the dialog should then stay open).
    /// </summary>
    public static bool HandleEscape() => CloseTopmost();

    public static void CloseAll()
    {
        foreach (IUixPopupOwner owner in Open.ToArray())
        {
            owner.ClosePopup();
        }
        Open.Clear();
        LastSeen.Clear();
    }

    private static void Prune()
    {
        long now = Environment.TickCount64;
        for (int i = Open.Count - 1; i >= 0; i--)
        {
            IUixPopupOwner owner = Open[i];
            bool stale = !LastSeen.TryGetValue(owner, out long seen) || now - seen > StaleAfterMs;
            if (!owner.IsPopupOpen || stale)
            {
                Open.RemoveAt(i);
                LastSeen.Remove(owner);
                if (stale && owner.IsPopupOpen)
                {
                    owner.ClosePopup();
                }
            }
        }
    }
}

/// <summary>
/// The draw-and-cursor half of a popup: a bounds-less element with a high <see cref="DrawOrder"/>, so the
/// composer renders it after every other element and the popup appears on top. Presses are handled by
/// the owner (which sees every press first, see <see cref="UixPopups"/>); the layer only draws, reports
/// the cursor and claims the area for the composer's cursor lookup. Added right after its owner by the
/// <c>AddUix*</c> composer extensions.
/// </summary>
public sealed class UixPopupLayer : GuiElement
{
    /// <summary>Draw order of popup layers (cards -0.1, fields -0.01, default elements 0).</summary>
    public const double LayerDrawOrder = 10;

    private readonly IUixPopupLayerHost host;

    public UixPopupLayer(ICoreClientAPI capi, IUixPopupLayerHost host)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public override double DrawOrder => LayerDrawOrder;

    public override bool Focusable => false;

    public override string MouseOverCursor => host.PopupCursor!;

    public override bool IsPositionInside(int posX, int posY) => host.IsPopupOpen && host.PopupContains(posX, posY);

    public override void ComposeElements(Cairo.Context ctxStatic, Cairo.ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    /// <summary>Never handles presses (the owner does).</summary>
    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
    }

    /// <summary>
    /// The composer offers the wheel first to elements under the pointer: forward it to the owner while
    /// the pointer is over the open popup (scrolling lists), so a scroll view underneath does not take it.
    /// </summary>
    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (host.IsPopupOpen && host.PopupContains(capi.Input.MouseX, capi.Input.MouseY))
        {
            host.OwnerElement.OnMouseWheel(capi, args);
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (host.IsPopupVisible)
        {
            host.RenderPopup(deltaTime);
        }
    }
}

/// <summary>
/// Clips GUI drawing to a render-pixel rectangle via the render API's scissor stack.
/// <para>
/// Robust against vanilla elements that switch the GL scissor test off behind the stack's back (the
/// vanilla single-line text input sets its own raw scissor and disables the test when done): pushing and
/// popping always (re-)enable the test while the stack is not empty, and <see cref="Reapply"/> restores
/// the stack's top rectangle after such an element rendered.
/// </para>
/// </summary>
public static class UixScissor
{
    /// <summary>Starts clipping to <paramref name="rect"/> (intersected with any active scissor). Pair with <see cref="Pop"/>.</summary>
    public static void Push(ICoreClientAPI capi, UixRect rect)
    {
        ArgumentNullException.ThrowIfNull(capi);
        capi.Render.PushScissor(new RectBounds(rect), stacking: true);
        capi.Render.GlScissorFlag(true);
    }

    public static void Pop(ICoreClientAPI capi)
    {
        ArgumentNullException.ThrowIfNull(capi);
        capi.Render.PopScissor();
        if (capi.Render.ScissorStack.Count > 0)
        {
            capi.Render.GlScissorFlag(true);
        }
    }

    /// <summary>
    /// Re-applies the scissor stack's top rectangle (and enables the test), or disables the test when the
    /// stack is empty. Call after rendering a vanilla element that changes the GL scissor directly.
    /// </summary>
    public static void Reapply(ICoreClientAPI capi)
    {
        ArgumentNullException.ThrowIfNull(capi);
        IRenderAPI render = capi.Render;
        if (render.ScissorStack.Count == 0)
        {
            render.GlScissorFlag(false);
            return;
        }
        ElementBounds top = render.ScissorStack.Peek();
        // The same whole-pixel cover as PushScissor's RectBounds (floor / ceil of the edges), so both paths clip identically.
        UixRect r = PixelCover(RectOf(top));
        int x = (int)r.X;
        int y = (int)r.Y;
        int w = Math.Max(0, (int)r.Width);
        int h = Math.Max(0, (int)r.Height);
        render.GlScissor(x, render.FrameHeight - y - h, w, h);
        render.GlScissorFlag(true);
    }

    /// <summary>
    /// The whole-pixel clip rectangle covering <paramref name="rect"/> (render pixels): left / top floored, right / bottom
    /// ceiled (deliberate, so a clip never cuts a partly covered pixel), the size the difference of those edges (R2), not a
    /// separately rounded width. An empty (or negative, or NaN) width or height stays 0 instead of growing to a 1 px clip at a
    /// fractional origin. Used by <see cref="Push"/> and <see cref="Reapply"/> alike.
    /// </summary>
    public static UixRect PixelCover(UixRect rect)
    {
        float left = MathF.Floor(rect.X);
        float top = MathF.Floor(rect.Y);
        float width = rect.Width > 0f ? MathF.Max(0f, MathF.Ceiling(rect.X + rect.Width) - left) : 0f;
        float height = rect.Height > 0f ? MathF.Max(0f, MathF.Ceiling(rect.Y + rect.Height) - top) : 0f;
        return new UixRect(left, top, width, height);
    }

    /// <summary>The rectangle a clip bounds covers in render pixels (what <c>PushScissor</c> reads: render position and inner size).</summary>
    public static UixRect RectOf(ElementBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        return new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.InnerWidth, (float)bounds.InnerHeight);
    }

    /// <summary>Bounds that report a fixed render rectangle (all PushScissor reads).</summary>
    private sealed class RectBounds : ElementBounds
    {
        private readonly UixRect rect;

        public RectBounds(UixRect rect)
        {
            this.rect = PixelCover(rect);
        }

        public override double renderX => rect.X;

        public override double renderY => rect.Y;

        public override double InnerWidth => rect.Width;

        public override double InnerHeight => rect.Height;
    }
}
