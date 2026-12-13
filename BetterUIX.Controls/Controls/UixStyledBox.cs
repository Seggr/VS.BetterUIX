using BetterUIX.Controls.Core;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A non-interactive box drawn in one style class's Normal look (fill, border, radius; Disabled while not enabled): backgrounds of
/// composed parts that have their own class but no behaviour, e.g. the settings window's Save / Revert bar (<c>settings.actionbar</c>).
/// Drawn behind content (<see cref="DrawOrder"/> -0.1, like cards).
/// </summary>
public class UixStyledBox : UixElement
{
    public UixStyledBox(ICoreClientAPI capi, ElementBounds bounds, string styleClass)
        : base(capi, bounds, styleClass)
    {
    }

    public override double DrawOrder => -0.1;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime) => DrawShape(runtime, visual);
}
