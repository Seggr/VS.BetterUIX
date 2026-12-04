using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>A registered view whose components are not built yet: a single "coming soon" card.</summary>
public sealed class PlaceholderView : IShowcaseView
{
    public PlaceholderView(string id, string title, UixIcon icon)
    {
        Id = id;
        Title = title;
        Icon = icon;
    }

    public string Id { get; }

    public string Title { get; }

    public UixIcon Icon { get; }

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        // Fixed height 0: the card sizes itself to its text.
        composer.AddUixCard(
            ElementBounds.Fixed(0, 0, context.Width, 0),
            title: Title,
            body: "Coming soon. The components for this view arrive in a later batch.",
            elevation: 1);
    }
}
