using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The character window's environment strip: <see cref="UixCharacterEnvironmentLayout"/> (Parse, SameShape, Compute).
/// (CharacterEnvironmentPatch / UixCharacterEnvironment / EnvironmentStripUpdater need the game client and are not covered.)
/// </summary>
public class UixCharacterEnvironmentLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    private static UixCharacterDialogGeometry Window => UixCharacterDialogLayout.Compute(29f, true);

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(8f, UixCharacterEnvironmentLayout.Gap);
        Assert.Equal(8f, UixCharacterEnvironmentLayout.Padding);
        Assert.Equal(20f, UixCharacterEnvironmentLayout.HeaderHeight);
        Assert.Equal(20f, UixCharacterEnvironmentLayout.RowHeight);
        Assert.Equal(150f, UixCharacterEnvironmentLayout.LabelWidth);
        Assert.Equal(8f, UixCharacterEnvironmentLayout.ColumnGap);
        Assert.Equal(2f, UixCharacterEnvironmentLayout.RefreshSeconds);
        Assert.Equal(29f, UixCharacterDialogLayout.TabStripHeight);
    }

    // ---------- Parse ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    [InlineData("\r\n\r\n")]
    public void Parse_NullOrBlank_Empty(string? text)
    {
        Assert.Empty(UixCharacterEnvironmentLayout.Parse(text));
    }

    private const string VanillaText = "Date: 15. May, Year 1, 08:20\nOutside Temperature: 18°C\nRainfall in this Area: Common";

    [Fact]
    public void Parse_VanillaEnglish_ThreeLabelRows()
    {
        Assert.Equal(new[]
        {
            new UixEnvironmentLine("Date", "15. May, Year 1, 08:20"),
            new UixEnvironmentLine("Outside Temperature", "18°C"),
            new UixEnvironmentLine("Rainfall in this Area", "Common"),
        }, UixCharacterEnvironmentLayout.Parse(VanillaText));
    }

    [Fact]
    public void Parse_CrLfEndings_Stripped()
    {
        Assert.Equal(UixCharacterEnvironmentLayout.Parse(VanillaText), UixCharacterEnvironmentLayout.Parse(VanillaText.Replace("\n", "\r\n") + "\r\n"));
    }

    [Fact]
    public void Parse_BlankLines_Skipped()
    {
        UixEnvironmentLine[] lines = UixCharacterEnvironmentLayout.Parse("\n\nTime: 08:20\n   \n\nSeason note\n");
        Assert.Equal(new[] { new UixEnvironmentLine("Time", "08:20"), new UixEnvironmentLine("", "Season note") }, lines);
    }

    [Theory]
    [InlineData("Season note", "", "Season note")]
    [InlineData(": leading", "", ": leading")]
    [InlineData("Time: 08:20", "Time", "08:20")]
    [InlineData("温度：18°C", "温度", "18°C")]
    [InlineData("a：b: c", "a", "b: c")]
    [InlineData("  Label:   value  ", "Label", "value")]
    [InlineData("Clock 08:20", "", "Clock 08:20")] // colon without a following space is no separator
    public void Parse_SingleLine(string text, string label, string value)
    {
        UixEnvironmentLine line = Assert.Single(UixCharacterEnvironmentLayout.Parse(text));
        Assert.Equal(label, line.Label);
        Assert.Equal(value, line.Value);
    }

    [Fact]
    public void IsNote_IffLabelEmpty()
    {
        Assert.True(new UixEnvironmentLine("", "x").IsNote);
        Assert.False(new UixEnvironmentLine("Date", "x").IsNote);
        Assert.True(UixCharacterEnvironmentLayout.Parse("Season note")[0].IsNote);
        Assert.False(UixCharacterEnvironmentLayout.Parse("Time: 08:20")[0].IsNote);
    }

    // ---------- SameShape ----------

    [Fact]
    public void SameShape_Cases()
    {
        UixEnvironmentLine[] a = UixCharacterEnvironmentLayout.Parse(VanillaText);
        UixEnvironmentLine[] otherValues = UixCharacterEnvironmentLayout.Parse("Date: 16. May, Year 1, 10:00\nOutside Temperature: -3°C\nRainfall in this Area: Rare");
        UixEnvironmentLine[] fewer = UixCharacterEnvironmentLayout.Parse("Date: x\nOutside Temperature: y");
        UixEnvironmentLine[] otherLabel = UixCharacterEnvironmentLayout.Parse("Date: x\nInside Temperature: y\nRainfall in this Area: z");

        Assert.True(UixCharacterEnvironmentLayout.SameShape(null, null));
        Assert.True(UixCharacterEnvironmentLayout.SameShape(null, Array.Empty<UixEnvironmentLine>()));
        Assert.True(UixCharacterEnvironmentLayout.SameShape(Array.Empty<UixEnvironmentLine>(), null));
        Assert.True(UixCharacterEnvironmentLayout.SameShape(a, otherValues));
        Assert.False(UixCharacterEnvironmentLayout.SameShape(a, fewer));
        Assert.False(UixCharacterEnvironmentLayout.SameShape(a, null));
        Assert.False(UixCharacterEnvironmentLayout.SameShape(a, otherLabel));
    }

    [Fact]
    public void SameShape_LabelCaseMatters()
    {
        Assert.False(UixCharacterEnvironmentLayout.SameShape(
            UixCharacterEnvironmentLayout.Parse("Date: x"), UixCharacterEnvironmentLayout.Parse("date: x")));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_ThreeLines_Window527()
    {
        UixCharacterDialogGeometry window = Window;
        Near(423f, window.Height); // character window without the strip
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(window, 3);
        Near(527f, g.WindowHeight);
        // The panel spans the content: 440 wide (UixCharacterDialogLayout.ContentWidth), 8 below its bottom (413).
        NearRect(new UixRect(10f, 421f, 440f, 96f), g.Panel);
        NearRect(new UixRect(18f, 429f, 424f, 20f), g.Header);
        Assert.Equal(3, g.Rows.Length);
        NearRect(new UixRect(18f, 449f, 150f, 20f), g.Rows[0].Label);
        NearRect(new UixRect(176f, 449f, 266f, 20f), g.Rows[0].Value);
        Near(469f, g.Rows[1].Label.Y);
        Near(489f, g.Rows[2].Label.Y);
        Near(489f, g.Rows[2].Value.Y);
        Near(g.Panel.Bottom - UixCharacterEnvironmentLayout.Padding, g.Rows[2].Label.Bottom);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Compute_ZeroOrNegativeLines_HeaderOnly(int lines)
    {
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(Window, lines);
        Near(36f, g.Panel.Height);
        Near(467f, g.WindowHeight);
        Assert.Empty(g.Rows);
    }

    [Fact]
    public void Compute_NoteRow_SpansInnerWidth()
    {
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(Window, 4, new[] { false, false, false, true });
        Near(547f, g.WindowHeight);
        NearRect(new UixRect(18f, 509f, 0f, 20f), g.Rows[3].Label);
        NearRect(new UixRect(18f, 509f, 424f, 20f), g.Rows[3].Value);
        NearRect(new UixRect(18f, 449f, 150f, 20f), g.Rows[0].Label);
    }

    [Fact]
    public void Compute_ShortNotesList_MissingAreLabelRows()
    {
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(Window, 3, new[] { true });
        NearRect(new UixRect(18f, 449f, 424f, 20f), g.Rows[0].Value);
        Near(0f, g.Rows[0].Label.Width);
        NearRect(new UixRect(18f, 469f, 150f, 20f), g.Rows[1].Label);
        NearRect(new UixRect(176f, 489f, 266f, 20f), g.Rows[2].Value);
    }

    [Fact]
    public void Compute_NullNotes_AllLabelRows()
    {
        Assert.Equal(UixCharacterEnvironmentLayout.Compute(Window, 3).Rows, UixCharacterEnvironmentLayout.Compute(Window, 3, null).Rows);
    }

    // ---------- Compute with a column (a hosted Character tab's frame, UixCharacterDialogLayout.WithColumn) ----------

    [Fact]
    public void Compute_ColumnSet_PanelFollowsTheColumn_YFollowsTheContent()
    {
        // Hosted Character tab: area 413 x 375, its 414 x 356 frame -> column (13, 65, 414, 353); content (10, 65, 419, 353).
        UixCharacterDialogGeometry window = UixCharacterDialogLayout.ComputeForCharacterTab(29f, true, 413f, 375f,
            frame: new UixRect(0, 22, 414, 356));
        NearRect(new UixRect(13f, 65f, 414f, 353f), window.Column);
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(window, 3);

        NearRect(new UixRect(13f, 426f, 414f, 96f), g.Panel); // x / width: the column; y: content bottom 418 + 8
        NearRect(new UixRect(21f, 434f, 398f, 20f), g.Header);
        NearRect(new UixRect(21f, 454f, 150f, 20f), g.Rows[0].Label);
        NearRect(new UixRect(179f, 454f, 240f, 20f), g.Rows[0].Value);
        Near(532f, g.WindowHeight);
    }

    [Fact]
    public void Compute_ColumnNarrowerThanTheContent_NoteRowSpansTheColumn()
    {
        UixCharacterDialogGeometry window = UixCharacterDialogLayout.WithColumn(Window, new UixRect(10, 0, 300, 100));
        NearRect(new UixRect(23f, 65f, 300f, 348f), window.Column);
        UixCharacterEnvironmentGeometry g = UixCharacterEnvironmentLayout.Compute(window, 2, new[] { false, true });
        NearRect(new UixRect(23f, 421f, 300f, 76f), g.Panel);
        NearRect(new UixRect(31f, 449f, 150f, 20f), g.Rows[0].Label);
        NearRect(new UixRect(189f, 449f, 126f, 20f), g.Rows[0].Value);
        NearRect(new UixRect(31f, 469f, 284f, 20f), g.Rows[1].Value);
        Near(507f, g.WindowHeight); // the height does not depend on the column
    }

    [Fact]
    public void Compute_NoColumn_SameAsTheContent()
    {
        // The default (empty) column: the card follows the content, exactly as before columns existed.
        Assert.Equal(default, Window.Column);
        UixCharacterEnvironmentGeometry withEmpty = UixCharacterEnvironmentLayout.Compute(Window with { Column = new UixRect(5, 5, 0, 10) }, 3);
        UixCharacterEnvironmentGeometry plain = UixCharacterEnvironmentLayout.Compute(Window, 3);
        Assert.Equal(plain.Panel, withEmpty.Panel);
        Assert.Equal(plain.Rows, withEmpty.Rows);
        NearRect(new UixRect(10f, 421f, 440f, 96f), plain.Panel);
    }

    [Fact]
    public void Compute_NullWindow_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCharacterEnvironmentLayout.Compute(null!, 3));
    }
}
