using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The themed HUD overlay panel (replacement of vanilla's <c>AddGameOverlay</c> for converted windows; gap element
/// <c>overlay</c>): <see cref="UixHudPanelStyles.Panel"/> drawn with the SDF renderer (translucent surface, hairline border,
/// radius md, elevation 2). Vanilla's own overlays are restyled in place by the mod's tier-B patch with the same visual.
/// Add it before the HUD's content (it draws first, like cards).
/// </summary>
public class UixHudPanel : UixElement
{
    private readonly UixHudPanelKind kind;
    private readonly UixColor custom;

    /// <param name="capi">The client API.</param>
    /// <param name="bounds">The panel bounds.</param>
    /// <param name="kind">Default (block info, coordinates) or light (chat, tutorial) surface, or a custom fill.</param>
    /// <param name="custom">The fill for <see cref="UixHudPanelKind.Custom"/>.</param>
    public UixHudPanel(ICoreClientAPI capi, ElementBounds bounds, UixHudPanelKind kind = UixHudPanelKind.Default, UixColor custom = default)
        : base(capi, bounds, UixFeedbackStyles.PanelClass)
    {
        this.kind = kind;
        this.custom = custom;
    }

    /// <summary>Panels draw before default-ordered elements so the HUD content sits on top.</summary>
    public override double DrawOrder => -0.1;

    protected override UixStateStyles BuildStyles(UixTheme theme) => UixStateStyles.Uniform(UixHudPanelStyles.Panel(theme, kind, custom));

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        runtime.Shapes.Draw(visual.ToShapeStyle(LayoutRect, runtime.Theme, GuiScale), ZDepth);
    }
}
