using System;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCharacterCreationLayoutTests
{
    private const float Ch = 36f;
    private const float Lh = 20f;
    private const float TabStrip = 41f;

    private static UixSkinPartRow Sw(int count, bool colBreak = false) => new(UixSkinPartControl.Swatches, count, colBreak);

    private static UixSkinPartRow Pk(bool colBreak = false) => new(UixSkinPartControl.Picker, 0, colBreak);

    private static UixSkinPartRow[] DefaultParts() => new[]
    {
        Sw(20), Sw(24), Pk(), Pk(), Pk(colBreak: true), Pk(), Pk(), Pk(), Pk(), Pk(), Sw(40),
    };

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    // ---------- Create ----------

    [Fact]
    public void Create_DefaultParts_WindowFrame()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(DefaultParts(), Ch, Lh, TabStrip);
        Assert.Equal(757f, g.Width, 4);
        Assert.Equal(627f, g.Height, 4);
        Assert.Equal(83f, g.PaneTop, 4);
        Assert.Equal(534f, g.PaneHeight, 4);
        AssertRect(new UixRect(10, 32, 737, 41), g.Tabs);
    }

    [Fact]
    public void Create_DefaultParts_PartSlots()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(DefaultParts(), Ch, Lh, TabStrip);
        Assert.Equal(11, g.Parts.Count);

        Assert.Equal(0, g.Parts[0].Column);
        AssertRect(new UixRect(10, 83, 220, 20), g.Parts[0].Label);
        AssertRect(new UixRect(10, 109, 220, 68), g.Parts[0].Control);

        Assert.Equal(189f, g.Parts[1].Label.Y, 4);
        Assert.Equal(215f, g.Parts[1].Control.Y, 4);

        Assert.Equal(295f, g.Parts[2].Label.Y, 4);
        AssertRect(new UixRect(10, 317, 220, 36), g.Parts[2].Control);

        Assert.Equal(0, g.Parts[4].Column);
        Assert.Equal(431f, g.Parts[4].Label.Y, 4);

        Assert.Equal(1, g.Parts[5].Column);
        AssertRect(new UixRect(527, 83, 220, 20), g.Parts[5].Label);

        Assert.Equal(355f, g.Parts[9].Label.Y, 4);

        Assert.Equal(1, g.Parts[10].Column);
        Assert.Equal(423f, g.Parts[10].Label.Y, 4);
        AssertRect(new UixRect(527, 449, 220, 116), g.Parts[10].Control);
    }

    [Fact]
    public void Create_DefaultParts_SkinTabControls()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(DefaultParts(), Ch, Lh, TabStrip);
        AssertRect(new UixRect(246, 83, 265, 446), g.Preview);
        AssertRect(new UixRect(303, 537, 150, 32), g.ShowDressed); // R9: 246 + floor((265 - 150) / 2)
        AssertRect(new UixRect(10, 581, 120, 36), g.Randomize);
        AssertRect(new UixRect(138, 581, 140, 36), g.LastSelection);
        AssertRect(new UixRect(607, 581, 140, 36), g.ConfirmSkin);
    }

    [Fact]
    public void Create_DefaultParts_ClassTabControls()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(DefaultParts(), Ch, Lh, TabStrip);
        AssertRect(new UixRect(10, 83, 190, 486), g.ClassPreview);
        AssertRect(new UixRect(216, 83, 36, 36), g.ClassPrev);
        AssertRect(new UixRect(260, 83, 200, 36), g.ClassName);
        AssertRect(new UixRect(468, 83, 36, 36), g.ClassNext);
        AssertRect(new UixRect(516, 83, 231, 36), g.ClassCounter);
        AssertRect(new UixRect(216, 135, 531, 434), g.ClassDescription);
        AssertRect(new UixRect(607, 581, 140, 36), g.ConfirmClass);
    }

    [Fact]
    public void Create_DefaultParts_NoChildOverflowsWindow()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(DefaultParts(), Ch, Lh, TabStrip);
        var rects = g.Parts.SelectMany(p => new[] { p.Label, p.Control })
            .Concat(new[]
            {
                g.Tabs, g.Preview, g.ShowDressed, g.Randomize, g.LastSelection, g.ConfirmSkin, g.ClassPreview, g.ClassPrev,
                g.ClassName, g.ClassNext, g.ClassCounter, g.ClassDescription, g.ConfirmClass,
            });
        foreach (UixRect r in rects)
        {
            Assert.True(r.X >= 0f && r.Y >= 0f && r.Right <= g.Width + 1e-3f && r.Bottom <= g.Height + 1e-3f, $"{r} overflows {g.Width}x{g.Height}");
        }
    }

    [Fact]
    public void Create_EmptyParts_MinimumPane()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(Array.Empty<UixSkinPartRow>(), Ch, Lh, TabStrip);
        Assert.Equal(605f, g.Height, 4);
        Assert.Equal(512f, g.PaneHeight, 4);
        Assert.Equal(UixCharacterCreationLayout.MinPaneHeight, g.PaneHeight, 4);
        Assert.Equal(757f, g.Width, 4);
        Assert.Empty(g.Parts);
    }

    [Fact]
    public void Create_NoTabStrip_PaneStartsAtContentTop()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(Array.Empty<UixSkinPartRow>(), Ch, Lh, 0f);
        Assert.Equal(32f, g.PaneTop, 4);
        Assert.Equal(0f, g.Tabs.Height, 4);
        Assert.Equal(32f, g.Preview.Y, 4);
    }

    [Fact]
    public void Create_TwoColumnBreaks_ThreeColumns()
    {
        var parts = new[] { Pk(colBreak: true), Pk(colBreak: true), Pk() };
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(parts, Ch, Lh, TabStrip);
        Assert.Equal(993f, g.Width, 4);
        Assert.Equal(0, g.Parts[0].Column);
        Assert.Equal(1, g.Parts[1].Column);
        Assert.Equal(2, g.Parts[2].Column);
        Assert.Equal(10f, g.Parts[0].Label.X, 4);
        Assert.Equal(527f, g.Parts[1].Label.X, 4);
        Assert.Equal(763f, g.Parts[2].Label.X, 4);
        Assert.Equal(83f, g.Parts[2].Label.Y, 4);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-5f)]
    [InlineData(float.PositiveInfinity)]
    public void Create_InvalidSizes_CountAsZero(float bad)
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(new[] { Pk() }, bad, bad, bad);
        UixCharacterCreationGeometry zero = UixCharacterCreationLayout.Create(new[] { Pk() }, 0f, 0f, 0f);
        Assert.Equal(zero.Width, g.Width, 4);
        Assert.Equal(zero.Height, g.Height, 4);
        Assert.Equal(32f, g.PaneTop, 4);
        Assert.Equal(0f, g.Tabs.Height, 4);
        Assert.Equal(0f, g.Parts[0].Label.Height, 4);
        Assert.Equal(0f, g.Parts[0].Control.Height, 4);
        Assert.Equal(0f, g.Randomize.Height, 4);
    }

    [Fact]
    public void Create_NullParts_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixCharacterCreationLayout.Create(null!, Ch, Lh, TabStrip));

    // ---------- Barber ----------

    [Fact]
    public void Barber_FourPickers_ExactNumbers()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(new[] { Pk(), Pk(), Pk(), Pk() }, Ch, Lh, 30f);
        Assert.Equal(521f, g.Width, 4);
        Assert.Equal(478f, g.Height, 4);
        float[] labels = { 32, 100, 168, 236 };
        float[] controls = { 54, 122, 190, 258 };
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(0, g.Parts[i].Column);
            Assert.Equal(labels[i], g.Parts[i].Label.Y, 4);
            AssertRect(new UixRect(10, controls[i], 220, 36), g.Parts[i].Control);
        }
        AssertRect(new UixRect(10, 310, 220, 20), g.CostLine);
        AssertRect(new UixRect(10, 332, 220, 30), g.CostNote);
        AssertRect(new UixRect(246, 32, 265, 348), g.Preview);
        AssertRect(new UixRect(303, 388, 150, 32), g.ShowDressed); // R9: 246 + floor(57.5)
        AssertRect(new UixRect(10, 432, 110, 36), g.Cancel);
        AssertRect(new UixRect(371, 432, 140, 36), g.Confirm);
    }

    [Fact]
    public void Barber_ColumnBreaks_Ignored()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(new[] { Pk(colBreak: true), Pk(colBreak: true), Pk() }, Ch, Lh, 30f);
        Assert.All(g.Parts, p => Assert.Equal(0, p.Column));
        Assert.All(g.Parts, p => Assert.Equal(10f, p.Label.X, 4));
        Assert.Equal(new[] { 32f, 100f, 168f }, g.Parts.Select(p => p.Label.Y).ToArray());
        Assert.Equal(521f, g.Width, 4);
    }

    [Fact]
    public void Barber_EmptyParts_CostLineAtContentTop()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(Array.Empty<UixSkinPartRow>(), Ch, Lh, 30f);
        Assert.Empty(g.Parts);
        Assert.Equal(32f, g.CostLine.Y, 4);
        Assert.Equal(478f, g.Height, 4);
    }

    [Fact]
    public void Barber_TallNote_GrowsBodyPast400()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(new[] { Pk(), Pk(), Pk(), Pk() }, Ch, Lh, 200f);
        // note bottom 332 + 200 = 532 -> body 532 - 32 + 12 = 512 -> buttons at 544.
        Assert.True(g.Cancel.Y - 32f > UixCharacterCreationLayout.BarberMinBodyHeight);
        Assert.Equal(544f, g.Cancel.Y, 4);
        Assert.Equal(590f, g.Height, 4);
        Assert.True(g.CostNote.Bottom + 12f <= g.Cancel.Y + 1e-3f);
    }

    [Fact]
    public void Barber_NullParts_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixCharacterCreationLayout.Barber(null!, Ch, Lh, 30f));

    // ---------- SwatchHeight / PartHeight / RowGap ----------

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(9, 20f)]
    [InlineData(10, 44f)]
    [InlineData(40, 116f)]
    [InlineData(-3, 0f)]
    public void SwatchHeight_Values(int count, float expected)
        => Assert.Equal(expected, UixCharacterCreationLayout.SwatchHeight(count), 4);

    [Fact]
    public void PartHeight_PickerAndSwatches()
    {
        Assert.Equal(58f, UixCharacterCreationLayout.PartHeight(Pk(), Ch, Lh), 4);
        Assert.Equal(98f, UixCharacterCreationLayout.PartHeight(Sw(20), Ch, Lh), 4);
    }

    [Fact]
    public void RowGap_SwatchesAndPicker()
    {
        Assert.Equal(8f, UixCharacterCreationLayout.RowGap(Sw(20)), 4);
        Assert.Equal(10f, UixCharacterCreationLayout.RowGap(Pk()), 4);
    }

    // ---------- PickerParts ----------

    [Fact]
    public void PickerParts_Default()
    {
        var (prev, select, next) = UixCharacterCreationLayout.PickerParts(new UixRect(10, 54, 220, 36), Ch);
        AssertRect(new UixRect(10, 54, 36, 36), prev);
        AssertRect(new UixRect(50, 54, 140, 36), select);
        AssertRect(new UixRect(194, 54, 36, 36), next);
    }

    [Fact]
    public void PickerParts_NarrowControl_ShrinksButtons()
    {
        var (prev, select, next) = UixCharacterCreationLayout.PickerParts(new UixRect(10, 54, 20, 36), Ch);
        Assert.Equal(6f, prev.Width, 4);
        Assert.Equal(6f, prev.Height, 4);
        Assert.Equal(6f, next.Width, 4);
        Assert.Equal(24f, next.X, 4);
        Assert.Equal(0f, select.Width, 4);
    }

    // ---------- Step ----------

    [Theory]
    [InlineData(2, 1, 5, 3)]
    [InlineData(4, 1, 5, 0)]
    [InlineData(0, -1, 5, 4)]
    [InlineData(-1, 1, 5, 0)]
    [InlineData(-1, -1, 5, 4)]
    [InlineData(7, 1, 5, 0)]
    [InlineData(7, -1, 5, 4)]
    [InlineData(2, -7, 5, 0)]
    [InlineData(3, 1, 0, -1)]
    public void Step_Values(int index, int delta, int count, int expected)
        => Assert.Equal(expected, UixCharacterCreationLayout.Step(index, delta, count));

    // ---------- PartCost ----------

    [Theory]
    [InlineData("a", "a", 4, 0)]
    [InlineData("a", "b", 4, 4)]
    [InlineData(null, null, 4, 0)]
    [InlineData(null, "a", 4, 4)]
    [InlineData("a", "A", 4, 4)]
    public void PartCost_Values(string? original, string? current, int price, int expected)
        => Assert.Equal(expected, UixCharacterCreationLayout.PartCost(original, current, price));

    // ---------- ClassCounter ----------

    [Theory]
    [InlineData(1, 6, "2 / 6")]
    [InlineData(0, 0, "")]
    [InlineData(-1, 3, "")]
    [InlineData(3, 3, "")]
    public void ClassCounter_Values(int index, int count, string expected)
        => Assert.Equal(expected, UixCharacterCreationLayout.ClassCounter(index, count));
}
