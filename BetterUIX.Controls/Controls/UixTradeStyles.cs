using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The style classes of the trade looks (batch 6d), registered in <see cref="UixStyleRegistry"/> so a style document
/// (<c>ModConfig/betteruix-styles/*.json</c>, exported by the playground) can restyle them:
/// <list type="bullet">
/// <item><c>slot.tag</c> (<see cref="SlotTagClass"/>): the price tag pill over a trade slot (fill, border, radius, text colour).</item>
/// <item><c>currency</c> (<see cref="CurrencyClass"/>): the currency glyph (the gear after prices); only its text colour is used.</item>
/// <item><c>auction.cell</c> (<see cref="AuctionCellClass"/>): an auction list row; normal / hover / active (pressed) / disabled.</item>
/// <item><c>auction.cell.selected</c> (<see cref="AuctionCellSelectedClass"/>): the selected row (same states).</item>
/// <item><c>auction.cell.icon</c> (<see cref="AuctionIconClass"/>): the item well at the left of a row.</item>
/// </list>
/// Rows use the visual's text colour for the item name and price; the muted columns use <see cref="UixColorTokens.TextMuted"/>.
/// </summary>
public static class UixTradeStyles
{
    public const string SlotTagClass = "slot.tag";
    public const string CurrencyClass = "currency";
    public const string AuctionCellClass = "auction.cell";
    public const string AuctionCellSelectedClass = "auction.cell.selected";
    public const string AuctionIconClass = "auction.cell.icon";

    /// <summary>Price tag: background at 70 %, no border, small radius, text colour (playground <c>.uix-slot-tag</c>).</summary>
    public static UixStateStyles SlotTag(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = UixColor.Transparent }
            .WithFill(c.Background.MultiplyAlpha(0.7f));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Currency glyph: the warning tone as text colour, nothing else drawn.</summary>
    public static UixStateStyles Currency(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = new UixVisual { TextColor = theme.Colors.Warning, BorderColor = UixColor.Transparent }.WithFill(UixColor.Transparent);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// Auction row (playground <c>.uix-auction-cell</c>): transparent at rest, raised surface 60 % on hover, 85 % pressed; the
    /// <paramref name="selected"/> row is tinted with the primary colour (18 % fill, 50 % border).
    /// </summary>
    public static UixStateStyles AuctionCell(UixTheme theme, bool selected)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = UixColor.Transparent, BorderWidth = 1f }
            .WithFill(UixColor.Transparent);
        if (selected)
        {
            normal = normal.WithFill(c.Primary.MultiplyAlpha(0.18f)) with { BorderColor = c.Primary.MultiplyAlpha(0.5f) };
            UixVisual hoverSel = normal.WithFill(c.Primary.MultiplyAlpha(0.24f));
            return new UixStateStyles(normal, hoverSel, hoverSel.WithFill(c.Primary.MultiplyAlpha(0.3f)), normal with { Opacity = 0.5f });
        }
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(0.6f));
        UixVisual active = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(0.85f));
        return new UixStateStyles(normal, hover, active, normal with { Opacity = 0.5f });
    }

    /// <summary>The item well of an auction row: raised surface at 60 %, small radius.</summary>
    public static UixStateStyles AuctionIcon(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = UixColor.Transparent }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(0.6f));
        return UixStateStyles.Uniform(v);
    }
}
