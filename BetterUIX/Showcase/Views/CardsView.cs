using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>Card surfaces: elevation, hover-lift, gradient override, raised style and footer anchoring.</summary>
public sealed class CardsView : IShowcaseView
{
    private const double Gap = 16;

    public string Id => "cards";

    public string Title => "Cards & Surfaces";

    public UixIcon Icon => UixIcon.Layers;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        UixTheme theme = context.Theme;

        // Row 1: three cards of equal (content-driven) height.
        CardSpec[] row1 =
        {
            new("Elevation 1", "Surface card with a hairline border and a soft shadow.", null, 1, false, false, null),
            new("Hover me", "Hover-lift: rises and deepens its shadow using the motion tokens.", null, 2, true, false, null),
            new("Gradient", "Linear gradient fill via an inline style override.", null, 3, false, false, GradientOverride(theme),
                OnTintedFill(theme)),
        };
        double y = AddRow(composer, row1, 0, context);

        // Row 2: raised style and a footer that sits at the bottom of a taller card.
        CardSpec[] row2 =
        {
            new("Raised", "The raised card style: a lighter surface for nested sections.", null, 1, false, true, null),
            new("With footer", "Footers are anchored to the bottom padding.", "Footer text", 2, false, false, null),
        };
        AddRow(composer, row2, y + Gap, context);
    }

    /// <summary>Adds one row of equal-width, equal-height cards at <paramref name="top"/>; returns the row bottom.</summary>
    private static double AddRow(GuiComposer composer, CardSpec[] cards, double top, ShowcaseViewContext context)
    {
        double width = (context.Width - (cards.Length - 1) * Gap) / cards.Length;
        double height = 0;
        foreach (CardSpec c in cards)
        {
            height = Math.Max(height, UixCard.MeasureHeight(width, c.Title, c.Body, c.Footer, theme: context.Theme));
        }

        for (int i = 0; i < cards.Length; i++)
        {
            CardSpec c = cards[i];
            string key = $"card-{top:0}-{i}";
            composer.AddUixCard(
                ElementBounds.Fixed(i * (width + Gap), top, width, height),
                title: c.Title,
                body: c.Body,
                footer: c.Footer,
                elevation: c.Elevation,
                hoverLift: c.HoverLift,
                raised: c.Raised,
                key: key);
            UixCard card = composer.GetUixCard(key);
            if (c.StyleOverride is not null)
            {
                card.StyleOverride = c.StyleOverride;
            }
            card.SecondaryTextColor = c.SecondaryText;
        }
        return top + height;
    }

    private static Func<UixStateStyles, UixStateStyles> GradientOverride(UixTheme theme)
    {
        UixColorTokens c = theme.Colors;
        return styles =>
        {
            UixVisual normal = styles.Normal.WithGradient(c.Primary.Darken(0.15f), c.Danger.Darken(0.25f), 135f)
                with { BorderColor = c.Primary.Lighten(0.2f).WithAlpha(0.6f) };
            return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = 0.6f } };
        };
    }

    /// <summary>
    /// Body text on a tinted (gradient) fill: muted grey loses contrast there, so use the foreground colour
    /// with reduced alpha instead (playground cards.js / .uix-card--gradient).
    /// </summary>
    private static UixColor OnTintedFill(UixTheme theme) => theme.Colors.Text.MultiplyAlpha(0.8f);

    private sealed record CardSpec(
        string Title,
        string Body,
        string? Footer,
        float Elevation,
        bool HoverLift,
        bool Raised,
        Func<UixStateStyles, UixStateStyles>? StyleOverride,
        UixColor? SecondaryText = null);
}
