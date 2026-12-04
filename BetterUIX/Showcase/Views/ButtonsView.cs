using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>Every button variant x size, plus a disabled md button per variant.</summary>
public sealed class ButtonsView : IShowcaseView
{
    private const string CardTitle = "Buttons";
    private const string CardBody = "Variants (rows) x sizes sm / md / lg, and a disabled md button in the last column.";

    // One row per variant; columns sm, md, lg, disabled (md).
    private static readonly double[] ColumnWidths = { 120, 140, 160, 140 };
    private const double ColumnGap = 12;
    private const double RowHeight = 44;
    private const double RowGap = 10;

    private static readonly UixButtonVariant[] Variants =
    {
        UixButtonVariant.Primary,
        UixButtonVariant.Secondary,
        UixButtonVariant.Outline,
        UixButtonVariant.Ghost,
        UixButtonVariant.Danger,
    };

    private static readonly UixButtonSize[] Sizes = { UixButtonSize.Sm, UixButtonSize.Md, UixButtonSize.Lg };

    public string Id => "buttons";

    public string Title => "Buttons";

    public UixIcon Icon => UixIcon.MousePointer;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        double width = context.Width;
        double gridHeight = Variants.Length * (RowHeight + RowGap) - RowGap;
        double gridTop = UixCard.MeasureContentTop(width, CardTitle, CardBody, theme: context.Theme);

        // Auto height: title + body + the reserved grid height. Added before the buttons on top of it.
        composer.AddUixCard(
            ElementBounds.Fixed(0, 0, width, 0),
            title: CardTitle,
            body: CardBody,
            elevation: 1,
            raised: true,
            contentHeight: gridHeight);

        // Left edge of the grid = the card's padding (default padding token).
        double left = context.Theme.Spacing.Get(5);
        for (int row = 0; row < Variants.Length; row++)
        {
            UixButtonVariant variant = Variants[row];
            double rowY = gridTop + row * (RowHeight + RowGap);
            double x = left;
            for (int col = 0; col < ColumnWidths.Length; col++)
            {
                bool disabled = col == 3;
                UixButtonSize size = disabled ? UixButtonSize.Md : Sizes[col];
                double height = UixButtonStyles.Metrics(size, context.Theme).Height;
                string name = $"{variant} {size.ToString().ToLowerInvariant()}";
                composer.AddUixButton(
                    disabled ? "Disabled" : name,
                    () =>
                    {
                        context.ReportClick(name);
                        return true;
                    },
                    ElementBounds.Fixed(x, rowY + (RowHeight - height) / 2, ColumnWidths[col], height),
                    variant,
                    size,
                    enabled: !disabled);
                x += ColumnWidths[col] + ColumnGap;
            }
        }
    }
}
