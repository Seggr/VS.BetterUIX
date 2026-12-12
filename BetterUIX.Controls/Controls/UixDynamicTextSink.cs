using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A <see cref="GuiElementDynamicText"/> that vanilla (or a mod) writes into and reads back by key - <c>GetDynamicText(key)</c>,
/// <c>GetElement(key) as GuiElementDynamicText</c>, <c>SetNewText</c>, <c>Text</c> - while a themed element of ours shows the text, or
/// nobody does. It draws nothing, is never hit (<see cref="IsPositionInside"/> is false, so hover, presses and the wheel all pass on)
/// and leaves any press unhandled: unlike a plain hidden dynamic text, whose default marks every press inside its bounds handled (a
/// 1 x 1 one still covers the pixels at its parent's origin, bounds tests including the edges).
/// <para>
/// Its bounds stay tiny by default (4 x 4): vanilla's <c>SetNewText</c> still bakes the text into a texture of the bounds' size (that
/// recompose is not virtual and cannot be skipped), so small bounds keep it cheap. Only <c>ComposeTextElements</c> (the composer's own
/// compose pass) is skipped.
/// </para>
/// </summary>
public sealed class UixDynamicTextSink : GuiElementDynamicText
{
    /// <param name="capi">The client API.</param>
    /// <param name="text">Initial text (null = empty).</param>
    /// <param name="bounds">Bounds; null = <c>ElementBounds.Fixed(0, 0, 4, 4)</c>.</param>
    /// <param name="font">Font vanilla measures / bakes with on <c>SetNewText</c>; null = <see cref="CairoFont.WhiteDetailText"/>.</param>
    public UixDynamicTextSink(ICoreClientAPI capi, string? text = "", ElementBounds? bounds = null, CairoFont? font = null)
        : base(capi, text ?? "", font ?? CairoFont.WhiteDetailText(), bounds ?? ElementBounds.Fixed(0, 0, 4, 4))
    {
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
    }

    /// <summary>Never hit: hover, presses and the wheel go on to the elements under it.</summary>
    public override bool IsPositionInside(int posX, int posY) => false;

    /// <summary>Leaves the press unhandled (only reachable when a caller bypasses <see cref="IsPositionInside"/>).</summary>
    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }
}
