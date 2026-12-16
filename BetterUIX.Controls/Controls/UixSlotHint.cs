using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// What an EMPTY slot of a <see cref="UixItemSlotGrid"/> shows about what belongs in it (<see cref="UixItemSlotGrid.EmptySlotHint"/>), like
/// vanilla's slot background icons: a faint <paramref name="Icon"/> centred in the well and, while the empty slot is hovered, a tooltip
/// with <paramref name="Tooltip"/> (null or empty = no tooltip). A slot's own vanilla <c>BackgroundIcon</c> wins over the hint icon.
/// The icon colour comes from the <see cref="UixSlotHintStyles.HintClass"/> style class.
/// </summary>
/// <param name="Icon">The hint icon.</param>
/// <param name="Tooltip">Localised tooltip text, resolved by the caller when it composes (Lang order, language switches).</param>
public sealed record UixSlotHint(UixIcon Icon, string? Tooltip = null)
{
    /// <summary>Hint icon edge length (unscaled; vanilla draws background icons inside the 48 slot minus 4 x its 3 padding = 36, a hint stays smaller).</summary>
    public const float IconSize = 26f;

    /// <summary>Whether the hint shows in a slot: only while it is empty and has no vanilla background icon of its own.</summary>
    public static bool ShowsIn(bool slotEmpty, string? backgroundIcon) => slotEmpty && string.IsNullOrEmpty(backgroundIcon);

    /// <summary>Whether a hovered slot shows the hint's tooltip: the hint shows in it and there is a tooltip text.</summary>
    public bool ShowsTooltip(bool slotEmpty, string? backgroundIcon) => ShowsIn(slotEmpty, backgroundIcon) && !string.IsNullOrEmpty(Tooltip);
}

/// <summary>
/// Style class of the empty-slot hint icon (<see cref="UixSlotHint"/>), registered in <see cref="UixStyleRegistry"/> so a style document
/// (playground Style exporter) can restyle it: its text colour (x opacity) is the icon colour, Normal at rest, Hover while the empty slot
/// is hovered. Playground: <c>.uix-slot__hint</c> (<c>data-uix-style="slot.hint"</c>).
/// </summary>
public static class UixSlotHintStyles
{
    /// <summary>The hint icon (TextColor): Normal at rest, Hover while the empty slot is hovered.</summary>
    public const string HintClass = "slot.hint";

    /// <summary>Text-muted alpha of the hint icon at rest (the background-icon alpha, <see cref="UixItemSlotGrid.BackgroundIconAlpha"/>).</summary>
    public const float RestAlpha = UixItemSlotGrid.BackgroundIconAlpha;

    /// <summary>Text-muted alpha of the hint icon while its empty slot is hovered.</summary>
    public const float HoverAlpha = 0.6f;

    /// <summary>Every class of this file, in registration order.</summary>
    public static readonly string[] AllClasses = { HintClass };

    /// <summary>Registers the classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(HintClass, Hint);

    /// <summary>Hint icon: muted at <see cref="RestAlpha"/>, <see cref="HoverAlpha"/> when hovered; disabled at rest alpha halved.</summary>
    public static UixStateStyles Hint(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor muted = theme.Colors.TextMuted;
        var rest = new UixVisual { TextColor = muted.MultiplyAlpha(RestAlpha) };
        var hover = new UixVisual { TextColor = muted.MultiplyAlpha(HoverAlpha) };
        return new UixStateStyles(rest, hover, hover, new UixVisual { TextColor = muted.MultiplyAlpha(RestAlpha * 0.5f) });
    }

    /// <summary>The icon colour (text colour x opacity) for a hovered / resting hint, resolved through <see cref="HintClass"/>.</summary>
    public static UixColor IconColor(UixTheme theme, bool hovered)
    {
        UixStateStyles s = UixStyleRegistry.Resolve(HintClass, theme);
        UixVisual v = hovered ? s.Hover : s.Normal;
        return v.TextColor.MultiplyAlpha(v.Opacity);
    }
}
