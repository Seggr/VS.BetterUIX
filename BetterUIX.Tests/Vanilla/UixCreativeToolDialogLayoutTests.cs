using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Batch 7b creative / admin tool dialog geometry (<see cref="UixCreativeToolDialogLayout"/>), exact numbers.</summary>
public class UixCreativeToolDialogLayoutTests
{
    private static readonly UixInsets EditorInsets = new(6, 8, 12, 8);

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertSane(UixRect r)
    {
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
        Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
    }

    // ---------- Command / conditional editor ----------

    [Fact]
    public void CommandEditor_Command_ExactNumbers()
    {
        UixCommandEditorGeometry g = UixCreativeToolDialogLayout.CommandEditor(false, 20, 36, EditorInsets, 100, 170, 100, 100);
        Assert.Equal(720f, g.Width);
        Assert.Equal(360f, g.Height);
        AssertRect(new UixRect(10, 32, 700, 20), g.Heading);
        AssertRect(new UixRect(10, 58, 682, 200), g.Field);
        AssertRect(new UixRect(16, 66, 664, 184), g.Editor);
        AssertRect(new UixRect(696, 58, 14, 200), g.Scrollbar);
        Assert.Equal(default, g.StatusHeading);
        Assert.Equal(default, g.Status);
        Assert.Equal(default, g.StatusIcon);
        Assert.Equal(default, g.StatusText);
        Assert.Equal(default, g.Info);
        AssertRect(new UixRect(10, 273, 25, 25), g.Switch); // R9: 268 + floor((36 - 25) / 2)
        AssertRect(new UixRect(43, 276, 100, 20), g.SwitchLabel);
        AssertRect(new UixRect(540, 268, 170, 36), g.Copy);
        AssertRect(new UixRect(10, 314, 100, 36), g.Cancel);
        AssertRect(new UixRect(610, 314, 100, 36), g.Save);
    }

    [Fact]
    public void CommandEditor_Conditional_ExactNumbers()
    {
        UixCommandEditorGeometry g = UixCreativeToolDialogLayout.CommandEditor(true, 20, 36, EditorInsets, 100, 170, 100, 100);
        Assert.Equal(620f, g.Width);
        Assert.Equal(306f, g.Height);
        AssertRect(new UixRect(10, 32, 600, 20), g.Heading);
        AssertRect(new UixRect(10, 58, 582, 80), g.Field);
        AssertRect(new UixRect(16, 66, 564, 64), g.Editor);
        AssertRect(new UixRect(596, 58, 14, 80), g.Scrollbar);
        AssertRect(new UixRect(10, 148, 600, 20), g.StatusHeading);
        AssertRect(new UixRect(10, 174, 600, 30), g.Status);
        AssertRect(new UixRect(18, 182, 14, 14), g.StatusIcon);
        AssertRect(new UixRect(38, 179, 564, 20), g.StatusText);
        AssertRect(new UixRect(10, 219, 25, 25), g.Switch); // R9: 214 + floor(5.5)
        AssertRect(new UixRect(43, 222, 100, 20), g.SwitchLabel);
        AssertRect(new UixRect(149, 224, 16, 16), g.Info);
        AssertRect(new UixRect(440, 214, 170, 36), g.Copy);
        AssertRect(new UixRect(10, 260, 100, 36), g.Cancel);
        AssertRect(new UixRect(510, 260, 100, 36), g.Save);
    }

    [Fact]
    public void CommandEditor_Conditional_WideSwitchLabel_GrowsContent()
    {
        // 25 + 8 + 600 + (6 + 16) + 8 + 170 = 833 content, + 2 x 10 padding.
        UixCommandEditorGeometry g = UixCreativeToolDialogLayout.CommandEditor(true, 20, 36, EditorInsets, 600, 170, 100, 100);
        Assert.Equal(853f, g.Width);
        Assert.Equal(833f, g.Heading.Width);
        Assert.Equal(833f, g.Status.Width);
        AssertRect(new UixRect(673, 214, 170, 36), g.Copy);
        AssertRect(new UixRect(743, 260, 100, 36), g.Save);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommandEditor_NaNAndNegativeInputs_CountAsZero(bool conditional)
    {
        var zeroInsets = new UixInsets(0, 0, 0, 0);
        UixCommandEditorGeometry bad = UixCreativeToolDialogLayout.CommandEditor(conditional, float.NaN, -36, zeroInsets, float.NaN, -170,
            float.PositiveInfinity, float.NegativeInfinity);
        UixCommandEditorGeometry zero = UixCreativeToolDialogLayout.CommandEditor(conditional, 0, 0, zeroInsets, 0, 0, 0, 0);
        Assert.Equal(zero, bad);
        Assert.Equal(conditional ? 620f : 720f, bad.Width);
        foreach (UixRect r in new[] { bad.Heading, bad.Field, bad.Editor, bad.Scrollbar, bad.StatusHeading, bad.Status, bad.StatusIcon,
                     bad.StatusText, bad.Switch, bad.SwitchLabel, bad.Info, bad.Copy, bad.Cancel, bad.Save })
        {
            AssertSane(r);
        }
        Assert.True(float.IsFinite(bad.Height) && bad.Height > 0f);
    }

    // ---------- Ticker ----------

    [Fact]
    public void Ticker_ExactNumbers()
    {
        UixTickerGeometry g = UixCreativeToolDialogLayout.Ticker(20, 36, 70, 45, 100, 100);
        Assert.Equal(420f, g.Width);
        Assert.Equal(124f, g.Height);
        AssertRect(new UixRect(10, 40, 70, 20), g.Label);
        AssertRect(new UixRect(92, 32, 130, 36), g.Input);
        AssertRect(new UixRect(332, 37, 25, 25), g.Switch); // R9: 32 + floor(5.5); 365 - 8 - 25
        AssertRect(new UixRect(365, 40, 45, 20), g.SwitchLabel);
        AssertRect(new UixRect(10, 78, 100, 36), g.Cancel);
        AssertRect(new UixRect(310, 78, 100, 36), g.Save);
    }

    // ---------- Loot randomizer ----------

    [Fact]
    public void LootRandomizer_ExactNumbers()
    {
        UixLootRandomizerGeometry g = UixCreativeToolDialogLayout.LootRandomizer(36, 100, 100);
        Assert.Equal(535f, g.Width);
        Assert.Equal(186f, g.Height);
        AssertRect(new UixRect(10, 32, 515, 56), g.Well);
        AssertRect(new UixRect(14, 36, 507, 48), g.Grid);
        Assert.Equal(10, g.Chances.Length);
        for (int i = 0; i < 10; i++)
        {
            AssertRect(new UixRect(14 + 51 * i, 94, 48, 36), g.Chances[i]);
        }
        AssertRect(new UixRect(473, 94, 48, 36), g.Chances[9]);
        AssertRect(new UixRect(10, 140, 100, 36), g.Close);
        // (515 - 160) / 2 = 177.5 -> MathF.Round (to even) = 178, same as the playground's Math.round.
        AssertRect(new UixRect(188, 140, 160, 36), g.Total);
        AssertRect(new UixRect(425, 140, 100, 36), g.Save);
    }

    // ---------- Stack randomizer ----------

    [Fact]
    public void StackRandomizer_ExactNumbers()
    {
        UixStackRandomizerGeometry g = UixCreativeToolDialogLayout.StackRandomizer(20, 36, 190, 100, 100);
        Assert.Equal(360f, g.Width);
        Assert.Equal(124f, g.Height);
        AssertRect(new UixRect(10, 40, 190, 20), g.Label);
        AssertRect(new UixRect(212, 32, 110, 36), g.Input);
        AssertRect(new UixRect(10, 78, 100, 36), g.Close);
        AssertRect(new UixRect(250, 78, 100, 36), g.Save);
    }

    // ---------- Tiled dungeon ----------

    [Fact]
    public void TiledDungeon_ExactNumbers()
    {
        UixTiledDungeonGeometry g = UixCreativeToolDialogLayout.TiledDungeon(20, 36, 40, 100, 100);
        Assert.Equal(520f, g.Width);
        Assert.Equal(220f, g.Height);
        AssertRect(new UixRect(10, 40, 100, 20), g.NameLabel);
        AssertRect(new UixRect(110, 32, 350, 36), g.Name);
        AssertRect(new UixRect(10, 86, 100, 20), g.TargetLabel);
        AssertRect(new UixRect(110, 78, 350, 36), g.Target);
        AssertRect(new UixRect(10, 124, 500, 40), g.Help);
        AssertRect(new UixRect(10, 174, 100, 36), g.Close);
        AssertRect(new UixRect(410, 174, 100, 36), g.Save);
    }

    // ---------- Macro editor ----------

    [Fact]
    public void MacroEditor_ExactNumbers()
    {
        UixMacroEditorGeometry g = UixCreativeToolDialogLayout.MacroEditor(20, 36, 20, EditorInsets, 100, 100);
        Assert.Equal(433f, g.Width);
        Assert.Equal(423f, g.Height);
        AssertRect(new UixRect(10, 32, 413, 107), g.GridWell);
        AssertRect(new UixRect(14, 36, 405, 99), g.Grid);
        AssertRect(new UixRect(10, 149, 201, 20), g.NameLabel);
        AssertRect(new UixRect(222, 149, 201, 20), g.HotkeyLabel);
        AssertRect(new UixRect(10, 175, 201, 36), g.Name);
        AssertRect(new UixRect(222, 175, 201, 36), g.HotkeyWell);
        AssertRect(new UixRect(230, 183, 185, 20), g.HotkeyText);
        AssertRect(new UixRect(10, 221, 413, 20), g.CommandsLabel);
        AssertRect(new UixRect(10, 247, 395, 120), g.Field);
        AssertRect(new UixRect(16, 255, 377, 104), g.Editor);
        AssertRect(new UixRect(409, 247, 14, 120), g.Scrollbar);
        AssertRect(new UixRect(10, 377, 100, 36), g.Delete);
        AssertRect(new UixRect(323, 377, 100, 36), g.Save);
    }

    [Fact]
    public void MacroEditor_HotkeyTextTallerThanControl_ClampedToControlHeight()
    {
        UixMacroEditorGeometry g = UixCreativeToolDialogLayout.MacroEditor(20, 36, 50, EditorInsets, 100, 100);
        AssertRect(new UixRect(230, 175, 185, 36), g.HotkeyText);
        Assert.Equal(g.HotkeyWell.Y, g.HotkeyText.Y);
        Assert.Equal(g.HotkeyWell.Height, g.HotkeyText.Height);
    }

    // ---------- WorldEdit scroll tool mode ----------

    [Fact]
    public void ScrollToolMode_FiveModes_ExactNumbers()
    {
        UixScrollToolModeGeometry g = UixCreativeToolDialogLayout.ScrollToolMode(5, 150, 20, 60, 20);
        Assert.Equal(275f, g.Width);
        Assert.Equal(123f, g.Height);
        AssertRect(new UixRect(10, 10, 255, 20), g.Heading);
        AssertRect(new UixRect(10, 36, 255, 51), g.Grid);
        AssertRect(new UixRect(10, 93, 255, 20), g.Name);
    }

    [Fact]
    public void ScrollToolMode_NoModes_MinimumTwoSlotWidth()
    {
        UixScrollToolModeGeometry g = UixCreativeToolDialogLayout.ScrollToolMode(0, 0, 20, 0, 20);
        Assert.Equal(122f, g.Width);
        Assert.Equal(72f, g.Height);
        Assert.Equal(102f, g.Heading.Width);
        AssertRect(new UixRect(10, 36, 0, 0), g.Grid);
        AssertRect(new UixRect(10, 42, 102, 20), g.Name);
    }

    [Fact]
    public void ScrollToolMode_HeadingWiderThanRow_RowCentred()
    {
        // Content 150 (heading), row 2 x 51 = 102 (visible 99): floor((150 - 99) / 2) = 25.
        UixScrollToolModeGeometry g = UixCreativeToolDialogLayout.ScrollToolMode(2, 150, 20, 60, 20);
        AssertRect(new UixRect(10, 10, 150, 20), g.Heading);
        AssertRect(new UixRect(35, 36, 102, 51), g.Grid);
        AssertRect(new UixRect(10, 93, 150, 20), g.Name);
    }

    [Fact]
    public void ScrollToolMode_OneMode_CentredInTheTwoSlotMinimum()
    {
        // Content 102 (two-slot minimum), row 51 (visible 48): floor(54 / 2) = 27.
        UixScrollToolModeGeometry g = UixCreativeToolDialogLayout.ScrollToolMode(1, 0, 20, 0, 20);
        Assert.Equal(10f + 27f, g.Grid.X);
        Assert.Equal(51f, g.Grid.Width);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-50)]
    [InlineData(int.MinValue)]
    public void ScrollToolMode_NegativeCount_SameAsZero(int count)
    {
        Assert.Equal(UixCreativeToolDialogLayout.ScrollToolMode(0, 0, 20, 0, 20), UixCreativeToolDialogLayout.ScrollToolMode(count, 0, 20, 0, 20));
    }

    // ---------- WorldEdit file confirmation ----------

    [Fact]
    public void ConfirmAcceptFile_ExactNumbers()
    {
        UixConfirmAcceptFileGeometry g = UixCreativeToolDialogLayout.ConfirmAcceptFile(40, 36, 120, 160, 100);
        Assert.Equal(520f, g.Width);
        Assert.Equal(128f, g.Height);
        AssertRect(new UixRect(10, 32, 500, 40), g.Text);
        AssertRect(new UixRect(10, 82, 120, 36), g.Ignore);
        AssertRect(new UixRect(242, 82, 160, 36), g.AcceptNext);
        AssertRect(new UixRect(410, 82, 100, 36), g.Accept);
    }

    [Fact]
    public void ConfirmAcceptFile_WideButtons_GrowContent()
    {
        // 300 + 8 + 300 + 8 + 300 = 916 content.
        UixConfirmAcceptFileGeometry g = UixCreativeToolDialogLayout.ConfirmAcceptFile(40, 36, 300, 300, 300);
        Assert.Equal(936f, g.Width);
        Assert.Equal(916f, g.Text.Width);
        AssertRect(new UixRect(10, 82, 300, 36), g.Ignore);
        AssertRect(new UixRect(318, 82, 300, 36), g.AcceptNext);
        AssertRect(new UixRect(626, 82, 300, 36), g.Accept);
    }

    // ---------- Helpers ----------

    [Theory]
    [InlineData(80.2, 100f)]
    [InlineData(120.2, 121f)]
    [InlineData(100.0, 100f)]
    [InlineData(double.NaN, 100f)]
    [InlineData(double.PositiveInfinity, 100f)]
    [InlineData(-20.0, 100f)]
    public void ButtonWidth_CeilAtLeastMinimum(double measured, float expected)
    {
        Assert.Equal(expected, UixCreativeToolDialogLayout.ButtonWidth(measured));
    }

    [Theory]
    [InlineData(10, 507f)]
    [InlineData(8, 405f)]
    [InlineData(2, 99f)]
    [InlineData(1, 48f)]
    [InlineData(0, 0f)]
    [InlineData(-1, 0f)]
    public void GridExtent_PitchTimesCountMinusPadding(int count, float expected)
    {
        Assert.Equal(expected, UixCreativeToolDialogLayout.GridExtent(count));
    }

    [Theory]
    [InlineData(null, UixConditionStatus.None)]
    [InlineData("", UixConditionStatus.None)]
    [InlineData("  ", UixConditionStatus.None)]
    [InlineData("Ok", UixConditionStatus.Ok)]
    [InlineData(" Ok ", UixConditionStatus.Ok)]
    [InlineData("ok", UixConditionStatus.Error)]
    [InlineData("OK", UixConditionStatus.Error)]
    [InlineData("Missing argument", UixConditionStatus.Error)]
    public void StatusOf_EmptyNone_OkOrdinal_ElseError(string? text, UixConditionStatus expected)
    {
        Assert.Equal(expected, UixCreativeToolDialogLayout.StatusOf(text));
    }

    [Theory]
    [InlineData(10, 20f, 184f, 200f)]
    [InlineData(3, 20f, 184f, 184f)]
    [InlineData(-1, 20f, 184f, 184f)]
    [InlineData(5, float.NaN, 100f, 100f)]
    [InlineData(5, 20f, float.NaN, 100f)]
    [InlineData(0, 20f, 0f, 0f)]
    public void TextAreaContentHeight_LinesTimesHeight_AtLeastVisible(int lines, float lineHeight, float visible, float expected)
    {
        Assert.Equal(expected, UixCreativeToolDialogLayout.TextAreaContentHeight(lines, lineHeight, visible));
    }

    [Fact]
    public void SameColor_ToleranceAndInvalidInputs()
    {
        double[] white = { 1, 1, 1, 0.9 };
        Assert.True(UixCreativeToolDialogLayout.SameColor(white, new double[] { 1, 1, 1, 0.9 }));
        Assert.True(UixCreativeToolDialogLayout.SameColor(white, new double[] { 1, 1, 1, 0.901 }));
        Assert.False(UixCreativeToolDialogLayout.SameColor(white, new double[] { 1, 1, 1, 0.91 }));
        Assert.False(UixCreativeToolDialogLayout.SameColor(null, white));
        Assert.False(UixCreativeToolDialogLayout.SameColor(white, null));
        Assert.False(UixCreativeToolDialogLayout.SameColor(null, null));
        Assert.False(UixCreativeToolDialogLayout.SameColor(new double[] { 1, 1, 1 }, new double[] { 1, 1, 1 }));
        Assert.False(UixCreativeToolDialogLayout.SameColor(white, new double[] { 1, 1, 1 }));
        Assert.False(UixCreativeToolDialogLayout.SameColor(new double[] { 1, 1, 1, double.NaN }, new double[] { 1, 1, 1, double.NaN }));
        Assert.False(UixCreativeToolDialogLayout.SameColor(white, new double[] { 1, 1, double.NaN, 0.9 }));
    }
}
