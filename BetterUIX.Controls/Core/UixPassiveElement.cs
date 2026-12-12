using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Base for interactive-registered elements that never act on a mouse press: decorative surfaces drawn per frame (backdrops, panels,
/// status text, live portraits) and invisible watchers / tickers / followers / tooltip layers that only need
/// <see cref="GuiElement.RenderInteractiveElements"/>.
/// <para>
/// Vanilla's <see cref="GuiElement.OnMouseDownOnElement"/> marks every press inside the element handled (its mouse up, move and wheel
/// defaults do nothing). <see cref="GuiComposer.OnMouseDown"/> walks the interactive elements in insertion order and stops at the first
/// one that handled the press, and <see cref="GuiDialog.OnMouseDown"/> stops at the first composer that did. So an element added with
/// <c>AddInteractiveElement</c> before the controls it sits under (or a zero-size watcher at its parent's origin: bounds tests include
/// the edges) would swallow presses meant for those controls. This base leaves the press unhandled; the dialog still marks a press
/// inside one of its composers handled after every composer had its turn, so nothing clicks through to the world.
/// </para>
/// <para>Elements that need no per-frame pass and no input are better added with <c>AddStaticElement</c>, which never sees mouse events.</para>
/// </summary>
public abstract class UixPassiveElement : GuiElement
{
    protected UixPassiveElement(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds)
    {
    }

    /// <summary>Leaves the press unhandled, so the elements and composers after this one still receive it.</summary>
    public sealed override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }
}
