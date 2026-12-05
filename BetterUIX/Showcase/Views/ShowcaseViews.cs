using System.Collections.Generic;

namespace BetterUIX.Showcase.Views;

/// <summary>The showcase's views in sidebar order. Register new views here.</summary>
public static class ShowcaseViews
{
    public static IReadOnlyList<IShowcaseView> All { get; } = new IShowcaseView[]
    {
        new ButtonsView(),
        new OrnateButtonsView(),
        new CardsView(),
        new FormsView(),
        new SelectionView(),
        new NavigationView(),
        new FeedbackView(),
        new OverlaysView(),
        new DataView(),
        new InventoryView(),
        new InterfacesView(),
        new TokensView(),
    };

    /// <summary>The view with <paramref name="id"/>, or the first view when the id is unknown or null.</summary>
    public static IShowcaseView Find(string? id)
    {
        foreach (IShowcaseView view in All)
        {
            if (view.Id == id)
            {
                return view;
            }
        }
        return All[0];
    }
}
