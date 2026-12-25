using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure part of the global restyle (tier B, TODO-0127) of vanilla text buttons (<c>AddButton</c> / <c>AddSmallButton</c>,
/// <see cref="GuiElementTextButton"/>): which vanilla button styles are repainted, the state vanilla's own render shows, and the
/// look, the <c>button.secondary</c> class (<see cref="UixButtonStyles"/>) at the <see cref="UixButtonSize.Md"/> radius, which is
/// <see cref="UixTextButton"/>'s default look. Bounds, hit area, text, font and orientation stay vanilla's.
/// </summary>
public static class UixLegacyTextButtonStyle
{
    /// <summary>The button variant whose style class a restyled vanilla button resolves (<c>button.secondary</c>).</summary>
    public const UixButtonVariant Variant = UixButtonVariant.Secondary;

    /// <summary>The size whose corner radius the restyled button uses (Sm and Md share <c>theme.Radii.Md</c>).</summary>
    public const UixButtonSize Size = UixButtonSize.Md;

    /// <summary>Ortho depth of the themed drawing: vanilla renders its button textures at 50.</summary>
    public const float Z = 50f;

    /// <summary>The style class of the restyled look (<c>button.secondary</c>).</summary>
    public static string ClassName => UixButtonStyles.ClassName(Variant);

    /// <summary>
    /// Whether a vanilla button of <paramref name="style"/> is repainted: every style that draws a button body (Normal, Small,
    /// MainMenu). <see cref="EnumButtonStyle.None"/> buttons are text-only in vanilla (links, labels over custom art) and stay vanilla.
    /// </summary>
    public static bool Restyles(EnumButtonStyle style) => style != EnumButtonStyle.None;

    /// <summary>
    /// The interaction state vanilla's <c>RenderInteractiveElements</c> shows, in vanilla's priority: disabled, then active
    /// (<c>SetActive(true)</c> or mouse held down on it), then hovered (vanilla's <c>isOver</c>, the same rect the click tests), else normal.
    /// </summary>
    public static UixInteractionState State(bool enabled, bool active, bool mouseDown, bool over)
    {
        if (!enabled)
        {
            return UixInteractionState.Disabled;
        }
        if (active || mouseDown)
        {
            return UixInteractionState.Active;
        }
        return over ? UixInteractionState.Hover : UixInteractionState.Normal;
    }

    /// <summary>The <see cref="ClassName"/> styles with the <see cref="Size"/> corner radius (resolve once per theme and registry generation).</summary>
    public static UixStateStyles Styles(UixTheme theme) => Styles(theme, ClassName);

    /// <summary>The same for another button class (<c>button.primary</c>, <c>button.outline</c>).</summary>
    public static UixStateStyles Styles(UixTheme theme, string className)
        => UixButtonStyles.WithSizeRadius(UixStyleRegistry.Resolve(className, theme), Size, theme);
}
