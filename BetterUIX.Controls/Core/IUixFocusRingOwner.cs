namespace BetterUIX.Controls.Core;

/// <summary>
/// A GUI element that draws its own keyboard focus ring (<see cref="UixFocusRing"/>). While <see cref="DrawsOwnFocusRing"/> is true the
/// mod hides vanilla's focus overlay for it (<c>GuiElement.RenderFocusOverlay</c>: a translucent white rectangle at z 800 drawn over
/// the focused element after Tab, which would cover the ring), behind <c>UixVanillaUiConfig.HideVanillaFocusOverlay</c>. Plain
/// vanilla elements (no ring of ours) keep vanilla's overlay. Harmony-free: the patch lives in the mod project.
/// </summary>
public interface IUixFocusRingOwner
{
    /// <summary>Whether the element currently draws its own focus ring (false, e.g., while it falls back to vanilla drawing).</summary>
    bool DrawsOwnFocusRing { get; }
}
