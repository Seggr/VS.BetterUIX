using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The ornate (fantasy menu-bar) buttons: every built-in palette stacked as a menu at md, then the sm / md / lg
/// sizes, a disabled button and a "Custom colours" group built with <see cref="UixOrnatePalette.FromColor"/>. Mirrors the
/// playground's "Ornate buttons" view.
/// </summary>
public sealed class OrnateButtonsView : IShowcaseView
{
    private const string CardTitle = "Ornate buttons";
    private const string CardBody =
        "Fixed-palette fantasy menu bars (UixOrnateButton): chamfered bevelled frame, vignetted panel, inset line, gems "
        + "and an embossed small-caps label. A menu of every palette (md), the sizes sm / md / lg, a disabled button, and "
        + "custom colours from UixOrnatePalette.FromColor (crimson, teal, slate with a silver frame).";

    /// <summary>Vertical gap between bars: room for the gems, which stick out half a gem above and below.</summary>
    private const double RowGap = 16;

    /// <summary>Extra gap before the sizes and the disabled example.</summary>
    private const double GroupGap = 28;

    /// <summary>Custom colour examples (same hex values as the playground's ORNATE_CUSTOM_EXAMPLES).</summary>
    private static readonly UixColor CrimsonPanel = UixColor.FromHex("#6e1a22");
    private static readonly UixColor TealPanel = UixColor.FromHex("#1d4f4f");
    private static readonly UixColor SlatePanel = UixColor.FromHex("#3a4350");
    private static readonly UixColor SilverFrame = UixColor.FromHex("#a9b0ba");

    private sealed record Row(string Text, UixOrnatePalette Palette, UixButtonSize Size, bool Enabled, double GapBefore);

    public string Id => "ornate-buttons";

    public string Title => "Ornate buttons";

    public UixIcon Icon => UixIcon.Gem;

    private static List<Row> Rows()
    {
        var rows = new List<Row>();
        foreach (UixOrnatePalette palette in UixOrnatePalette.All)
        {
            rows.Add(new Row(palette.Label, palette, UixButtonSize.Md, true, rows.Count == 0 ? 0 : RowGap));
        }
        rows.Add(new Row("Small", UixOrnatePalette.Quests, UixButtonSize.Sm, true, GroupGap));
        rows.Add(new Row("Medium", UixOrnatePalette.Quests, UixButtonSize.Md, true, RowGap));
        rows.Add(new Row("Large", UixOrnatePalette.Quests, UixButtonSize.Lg, true, RowGap));
        rows.Add(new Row("Disabled", UixOrnatePalette.Spells, UixButtonSize.Md, false, GroupGap));
        rows.Add(new Row("Crimson", UixOrnatePalette.FromColor(CrimsonPanel), UixButtonSize.Md, true, GroupGap));
        rows.Add(new Row("Teal", UixOrnatePalette.FromColor(TealPanel), UixButtonSize.Md, true, RowGap));
        rows.Add(new Row("Slate", UixOrnatePalette.FromColor(SlatePanel, SilverFrame), UixButtonSize.Md, true, RowGap));
        return rows;
    }

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        double width = context.Width;
        List<Row> rows = Rows();

        // The first and last gems stick out half a gem above / below the stack.
        double gemPad = UixOrnateButtonStyles.Metrics(UixButtonSize.Lg).GemSize / 2;
        double stackHeight = gemPad * 2;
        foreach (Row row in rows)
        {
            stackHeight += row.GapBefore + UixOrnateButtonStyles.Metrics(row.Size).Height;
        }
        double gridTop = UixCard.MeasureContentTop(width, CardTitle, CardBody, theme: context.Theme);

        composer.AddUixCard(
            ElementBounds.Fixed(0, 0, width, 0),
            title: CardTitle,
            body: CardBody,
            elevation: 1,
            raised: true,
            contentHeight: stackHeight);

        double left = context.Theme.Spacing.Get(5);
        double y = gridTop + gemPad;
        foreach (Row row in rows)
        {
            y += row.GapBefore;
            UixOrnateButtonMetrics metrics = UixOrnateButtonStyles.Metrics(row.Size);
            string name = $"Ornate {row.Palette.Label} {row.Size.ToString().ToLowerInvariant()}";
            composer.AddUixOrnateButton(
                row.Text,
                () =>
                {
                    context.ReportClick(name);
                    return true;
                },
                ElementBounds.Fixed(left, y, metrics.MinWidth, metrics.Height),
                row.Palette,
                row.Size,
                enabled: row.Enabled);
            y += metrics.Height;
        }
    }
}
