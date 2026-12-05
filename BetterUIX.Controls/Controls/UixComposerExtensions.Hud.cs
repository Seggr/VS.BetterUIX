using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>HUD helpers: the themed overlay panel and the themed stat bar (vanilla-compatible).</summary>
public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixHudPanel"/>: the themed counterpart of vanilla <c>AddGameOverlay(bounds, color)</c>. Add it before
    /// the HUD content.
    /// </summary>
    public static GuiComposer AddUixHudPanel(this GuiComposer composer, ElementBounds bounds, UixHudPanelKind kind = UixHudPanelKind.Default,
        UixColor custom = default, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixHudPanel(composer.Api, bounds, kind, custom), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixStatbar"/>: the themed counterpart of vanilla <c>AddStatbar</c> / <c>AddInvStatbar</c>
    /// (<paramref name="rightToLeft"/>). Read it back with vanilla's <c>GetStatbar(key)</c>.
    /// </summary>
    public static GuiComposer AddUixStatbar(this GuiComposer composer, ElementBounds bounds, double[] color, bool rightToLeft = false,
        bool hideable = false, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixStatbar(composer.Api, bounds, color, rightToLeft, hideable), key);
        }
        return composer;
    }
}
