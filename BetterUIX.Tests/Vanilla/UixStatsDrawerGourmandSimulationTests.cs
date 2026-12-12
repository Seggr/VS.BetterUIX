using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The stats drawer's vanilla <c>"playerstats"</c> contract (TODO-0370) against Gourmand 1.9.7's real layout steps, with real
/// <see cref="ElementBounds"/> maths (a plain API class: no game, no Cairo, no composer). The drawer's bounds tree is built the way
/// <c>UixCharacterStatsDrawer.Compose</c> builds it from <see cref="UixCharacterStatsDrawerLayout.Compute"/> and
/// <see cref="UixCharacterStatsDrawerLayout.LabelBox"/>: card / scrollbar / clip / clip end / follower at fixed y 0 or the padding, the
/// tab's y in its fixed OFFSET (fixedY 0), every row element a child of one content box inside the viewport clip. Then Gourmand's
/// <c>PlayerStatsDialog.Compose</c> (github.com/bluelightning32/vs-gourmand, src/Gui/PlayerStatsDialog.cs) runs on it verbatim:
/// <list type="number">
/// <item><c>barSpacingY = dairyBar.fixedY - proteinBar.fixedY</c>;</item>
/// <item><c>ShiftElementsDown(all, dairyBar.fixedY + dairyBar.OuterHeight, barSpacingY)</c>: every element whose <c>fixedY</c> is
/// strictly greater than the threshold moves down by the spacing (note: <c>OuterHeight</c> is SCALED px, so the threshold grows with
/// the GUI scale: 116 at scale 1, 132 at scale 3);</item>
/// <item>a static text at the Dairy label's <c>BelowCopy()</c> and a stat bar at the dairy bar's <c>CopyOffsetedSibling(0, spacing)</c>.</item>
/// </list>
/// Run at GUI scales 1, 1.5, 2 and 3, with and without the scrollbar. The extra content height is measured like
/// <c>UixCharacterStatsDrawer.AfterExtraGuis</c> measures it (own rows by their shifted bottom, foreign elements by their box).
/// Mutates <see cref="RuntimeEnv.GUIScale"/>, hence the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixStatsDrawerGourmandSimulationTests : IDisposable
{
    private const double Eps = 1e-6;
    private const UixStatsDrawerRowKind H = UixStatsDrawerRowKind.Header;
    private const UixStatsDrawerRowKind B = UixStatsDrawerRowKind.Bar;
    private const UixStatsDrawerRowKind V = UixStatsDrawerRowKind.Value;

    /// <summary>Vanilla's default stats: Nutrition heading + 5 bars (fruit, vegetable, grain, protein, dairy), Physical heading + 8 values.</summary>
    private static readonly UixStatsDrawerRowKind[] DefaultRows =
        new[] { H }.Concat(Enumerable.Repeat(B, 5)).Concat(new[] { H }).Concat(Enumerable.Repeat(V, 8)).ToArray();

    private const int ProteinRow = 4;
    private const int DairyRow = 5;
    private const int PhysicalHeaderRow = 6;

    private readonly float savedScale;

    public UixStatsDrawerGourmandSimulationTests()
    {
        savedScale = RuntimeEnv.GUIScale;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    public static IEnumerable<object[]> Cases()
    {
        foreach (float scale in new[] { 1f, 1.5f, 2f, 3f })
        {
            yield return new object[] { scale, 378f }; // the character window: no scrollbar
            yield return new object[] { scale, 250f }; // a short window: scrollbar
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gourmand_AppendsItsRowBelowDairy_AtEveryGuiScale(float scale, float windowHeight)
    {
        RuntimeEnv.GUIScale = scale;
        Drawer d = Drawer.Build(windowHeight);

        (ElementBounds newLabel, ElementBounds newBar, double spacing, double threshold) = RunGourmand(d);

        // Gourmand's spacing is our row pitch; its threshold grows with the scale (OuterHeight is scaled).
        Assert.Equal(20.0, spacing, 6);
        Assert.Equal(108.0 + 8.0 * scale, threshold, 6);

        // The new label: the Dairy label's BelowCopy, one 20-unit box below it, in the content box.
        Assert.Equal(122.0, newLabel.fixedY, 6);
        Assert.Equal(20.0, newLabel.fixedHeight, 6);
        Assert.Equal(0.0, newLabel.fixedX, 6);
        Assert.Equal(UixCharacterStatsDrawerLayout.BarLabelWidth, newLabel.fixedWidth, 6);
        Assert.Same(d.Content, newLabel.ParentBounds);

        // The new bar: the dairy bar offset by the spacing, same column and size, in the content box.
        ElementBounds dairyBar = d.Bars[DairyRow];
        Assert.Equal(128.0, newBar.fixedY, 6);
        Assert.Equal(UixCharacterStatsDrawerLayout.BarHeight, newBar.fixedHeight, 6);
        Assert.Equal(dairyBar.fixedX, newBar.fixedX, 6);
        Assert.Equal(dairyBar.fixedWidth, newBar.fixedWidth, 6);
        Assert.Same(d.Content, newBar.ParentBounds);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gourmand_PhysicalRowsMoveDown20_NutritionRowsStay(float scale, float windowHeight)
    {
        RuntimeEnv.GUIScale = scale;
        Drawer d = Drawer.Build(windowHeight);
        Snapshot before = d.Take();

        RunGourmand(d);

        foreach ((ElementBounds bounds, int row) in d.RowElements)
        {
            double expected = before.FixedY[bounds] + (row >= PhysicalHeaderRow ? 20.0 : 0.0);
            Assert.True(Math.Abs(expected - bounds.fixedY) < Eps,
                $"scale {scale}: row {row} element at fixedY {before.FixedY[bounds]} should be at {expected}, is at {bounds.fixedY}");
        }
        // The Physical heading's label box (y 134) is past Gourmand's threshold even at scale 3 (132): the header label box sits at the
        // bottom of its 22-unit row, a box at the row top (132) would stay behind and overlap the shifted values.
        Assert.Equal(154.0, d.Labels[PhysicalHeaderRow].fixedY, 6);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gourmand_NewRow_OverlapsNothing_InUnitsAndRenderedPixels(float scale, float windowHeight)
    {
        RuntimeEnv.GUIScale = scale;
        Drawer d = Drawer.Build(windowHeight);

        (ElementBounds newLabel, ElementBounds newBar, _, _) = RunGourmand(d);
        d.Recalculate(newLabel, newBar);

        ElementBounds dairyLabel = d.Labels[DairyRow];
        ElementBounds physical = d.Labels[PhysicalHeaderRow];

        // Units: Dairy label 102..122 | new label 122..142 | (gap) | Physical heading 154..174.
        Assert.True(dairyLabel.fixedY + dairyLabel.fixedHeight <= newLabel.fixedY + Eps);
        Assert.True(newLabel.fixedY + newLabel.fixedHeight <= physical.fixedY + Eps);
        // Bars: dairy 108..116 | new 128..136, the new bar inside the new label's row.
        Assert.True(d.Bars[DairyRow].fixedY + d.Bars[DairyRow].fixedHeight <= newBar.fixedY + Eps);
        Assert.True(newBar.fixedY >= newLabel.fixedY && newBar.fixedY + newBar.fixedHeight <= newLabel.fixedY + newLabel.fixedHeight);

        // Rendered px: every own row element and the new pair as boxes; no two rows share pixels.
        var boxes = new List<(string Name, double Top, double Bottom)>();
        foreach ((ElementBounds b, int row) in d.RowElements.Where(e => d.Labels.ContainsValue(e.Bounds)))
        {
            boxes.Add(($"label row {row}", b.renderY, b.renderY + b.OuterHeight));
        }
        boxes.Add(("gourmand label", newLabel.renderY, newLabel.renderY + newLabel.OuterHeight));
        boxes = boxes.OrderBy(b => b.Top).ToList();
        for (int i = 1; i < boxes.Count; i++)
        {
            Assert.True(boxes[i - 1].Bottom <= boxes[i].Top + 1e-3,
                $"scale {scale}: {boxes[i - 1].Name} ({boxes[i - 1].Top}..{boxes[i - 1].Bottom}) overlaps {boxes[i].Name} ({boxes[i].Top}..{boxes[i].Bottom})");
        }
        Assert.Equal(d.Content.renderY + 122.0 * scale, newLabel.renderY, 3);
        Assert.Equal(d.Content.renderY + 128.0 * scale, newBar.renderY, 3);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gourmand_ChromeIsNotShifted_TabCardScrollbarClipStay(float scale, float windowHeight)
    {
        RuntimeEnv.GUIScale = scale;
        Drawer d = Drawer.Build(windowHeight);
        Snapshot before = d.Take();

        RunGourmand(d);
        d.Recalculate();

        foreach ((string name, ElementBounds b) in d.Chrome)
        {
            Assert.True(Math.Abs(before.FixedY[b] - b.fixedY) < Eps, $"scale {scale}: {name} fixedY moved {before.FixedY[b]} -> {b.fixedY}");
            Assert.True(Math.Abs(before.RenderY[b] - b.renderY) < 1e-3, $"scale {scale}: {name} renderY moved {before.RenderY[b]} -> {b.renderY}");
        }
        // The tab keeps its (vertically centred) place through its fixed offset, not its fixedY.
        Assert.Equal(0.0, d.Toggle.fixedY, 6);
        Assert.Equal(d.Geometry.Toggle.Y, d.Toggle.fixedOffsetY, 6);
        Assert.Equal(d.Composer.renderY + d.Geometry.Toggle.Y * scale, d.Toggle.renderY, 3);
        Assert.Equal(d.Geometry.IsScrollable, d.Chrome.Any(c => c.Name == "scrollbar"));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gourmand_ExtraContentHeightIs20_AndFeedsTheNextCompute(float scale, float windowHeight)
    {
        RuntimeEnv.GUIScale = scale;
        Drawer d = Drawer.Build(windowHeight);
        Snapshot before = d.Take();

        (ElementBounds newLabel, ElementBounds newBar, _, _) = RunGourmand(d);
        d.Recalculate(newLabel, newBar);

        // Measured like UixCharacterStatsDrawer.AfterExtraGuis: own row elements by their row bottom moved as they were shifted,
        // foreign content children by their unscaled box.
        var boxes = new List<(float Top, float Height)>();
        foreach ((ElementBounds b, int row) in d.RowElements)
        {
            boxes.Add(((float)(d.Geometry.Rows[row].Row.Bottom + (b.fixedY - before.FixedY[b])), 0f));
        }
        foreach (ElementBounds b in new[] { newLabel, newBar })
        {
            boxes.Add(((float)(b.fixedY + b.fixedOffsetY), (float)(b.fixedHeight + 2 * b.fixedPaddingY)));
        }
        float rowsHeight = UixCharacterStatsDrawerLayout.ContentHeight(DefaultRows);
        float extra = UixCharacterStatsDrawerLayout.ExtraContentHeight(rowsHeight, boxes);

        Assert.Equal(314f, rowsHeight);
        Assert.Equal(20f, extra);

        UixCharacterStatsDrawerGeometry next = UixCharacterStatsDrawerLayout.Compute(windowHeight, DefaultRows, extra);
        Assert.Equal(334f, next.ContentHeight);
        Assert.Equal(windowHeight < 354f, next.IsScrollable);
        Assert.Equal(d.Geometry.Rows.Select(r => r.Row.Y), next.Rows.Select(r => r.Row.Y));
    }

    // ---------- Gourmand 1.9.7 PlayerStatsDialog.Compose, on bounds ----------

    /// <summary>
    /// Gourmand's layout steps, verbatim on the bounds: spacing from the protein and dairy bars, ShiftElementsDown over EVERY element of
    /// the composer (strictly below <c>dairyBar.fixedY + dairyBar.OuterHeight</c>), then the new label and bar (calculated, as
    /// <c>Compose()</c> does).
    /// </summary>
    private static (ElementBounds Label, ElementBounds Bar, double Spacing, double Threshold) RunGourmand(Drawer d)
    {
        ElementBounds secondToLastBar = d.Bars[ProteinRow];
        ElementBounds lastBar = d.Bars[DairyRow];
        double barSpacingY = lastBar.fixedY - secondToLastBar.fixedY;
        ElementBounds lastText = d.Labels[DairyRow];

        double onlyBelow = lastBar.fixedY + lastBar.OuterHeight;
        foreach (ElementBounds element in d.AllElements)
        {
            if (element.fixedY > onlyBelow)
            {
                element.fixedY += barSpacingY;
            }
        }

        ElementBounds textBounds = lastText.BelowCopy();
        ElementBounds barBounds = lastBar.CopyOffsetedSibling(0, barSpacingY);
        textBounds.CalcWorldBounds();
        barBounds.CalcWorldBounds();
        return (textBounds, barBounds, barSpacingY, onlyBelow);
    }

    // ---------- the drawer's bounds tree ----------

    private sealed record Snapshot(Dictionary<ElementBounds, double> FixedY, Dictionary<ElementBounds, double> RenderY);

    /// <summary>The drawer's element bounds as <c>UixCharacterStatsDrawer.Compose</c> lays them out (expanded, on screen).</summary>
    private sealed class Drawer
    {
        public required UixCharacterStatsDrawerGeometry Geometry { get; init; }
        public required ElementBounds Composer { get; init; }
        public required ElementBounds Content { get; init; }
        public required ElementBounds Toggle { get; init; }
        public List<(string Name, ElementBounds Bounds)> Chrome { get; } = new();
        public Dictionary<int, ElementBounds> Labels { get; } = new();
        public Dictionary<int, ElementBounds> Bars { get; } = new();
        public List<(ElementBounds Bounds, int Row)> RowElements { get; } = new();

        public IEnumerable<ElementBounds> AllElements => Chrome.Select(c => c.Bounds).Concat(RowElements.Select(r => r.Bounds));

        public static Drawer Build(float windowHeight)
        {
            UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(windowHeight, DefaultRows);
            ElementBounds composer = ElementBounds.Fixed(500, 100, g.Width, g.Height);
            composer.ParentBounds = ElementBounds.Empty;

            // The tab: UixCharacterStatsDrawer.ToggleBounds (y in the fixed offset).
            ElementBounds toggle = UixFixedBounds.Of(g.Toggle);
            toggle.fixedOffsetY = toggle.fixedY;
            toggle.fixedY = 0;

            ElementBounds clip = UixFixedBounds.Of(g.Viewport);
            ElementBounds content = ElementBounds.Fixed(0, 0, g.Viewport.Width, g.ContentHeight);
            var d = new Drawer { Geometry = g, Composer = composer, Content = content, Toggle = toggle };

            d.AddChrome("follower", ElementBounds.Fixed(0, 0, 0, 0));
            d.AddChrome("toggle", toggle);
            d.AddChrome("card", ElementBounds.Fixed(0, 0, g.Width, g.Height));
            if (g.IsScrollable)
            {
                d.AddChrome("scrollbar", UixFixedBounds.Of(g.Scrollbar));
            }
            d.AddChrome("clip end", ElementBounds.Fixed(0, 0, 0, 0));
            d.AddChrome("clip", clip);
            clip.WithChild(content);

            float textOffset = UixCharacterStatsDrawerLayout.LabelTextOffset(UixCharacterStatsDrawerLayout.RowHeight, 14f);
            for (int i = 0; i < g.Rows.Count; i++)
            {
                UixStatsDrawerRow row = g.Rows[i];
                ElementBounds label = UixFixedBounds.Of(UixCharacterStatsDrawerLayout.LabelBox(row));
                d.Labels[i] = label;
                d.AddRowElement(label, i);
                if (row.Kind == B)
                {
                    ElementBounds bar = UixFixedBounds.Of(row.Value);
                    d.Bars[i] = bar;
                    d.AddRowElement(bar, i);
                }
                else if (row.Kind == V)
                {
                    d.AddRowElement(ElementBounds.Fixed(row.Value.X, row.Value.Y + textOffset, row.Value.Width, row.Value.Height), i);
                }
            }
            d.Recalculate();
            return d;
        }

        private void AddChrome(string name, ElementBounds bounds)
        {
            Composer.WithChild(bounds);
            Chrome.Add((name, bounds));
        }

        private void AddRowElement(ElementBounds bounds, int row)
        {
            Content.WithChild(bounds);
            RowElements.Add((bounds, row));
        }

        /// <summary>CalcWorldBounds top-down (what <c>Compose()</c> does through each element's compose).</summary>
        public void Recalculate(params ElementBounds[] extra)
        {
            Composer.MarkDirtyRecursive();
            Composer.CalcWorldBounds();
            foreach ((_, ElementBounds b) in Chrome)
            {
                b.CalcWorldBounds();
            }
            Content.CalcWorldBounds();
            foreach ((ElementBounds b, _) in RowElements)
            {
                b.CalcWorldBounds();
            }
            foreach (ElementBounds b in extra)
            {
                b.CalcWorldBounds();
            }
        }

        public Snapshot Take()
        {
            var fixedY = new Dictionary<ElementBounds, double>(ReferenceEqualityComparer.Instance);
            var renderY = new Dictionary<ElementBounds, double>(ReferenceEqualityComparer.Instance);
            foreach (ElementBounds b in AllElements)
            {
                fixedY[b] = b.fixedY;
                renderY[b] = b.renderY;
            }
            return new Snapshot(fixedY, renderY);
        }
    }
}
