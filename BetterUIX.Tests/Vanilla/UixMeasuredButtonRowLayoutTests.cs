using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// TODO-0421 fixed-width audit: the dialog layouts take measured button / switch widths (all optional, 0 = not measured = the old
/// geometry). Design widths are minimums (<see cref="UixRowFit.Row"/>); a dialog with room to spare widens (text input, books), a fixed
/// width dialog keeps its buttons inside the content (sign post, confirm, journal reader, handbook, barber), single controls are capped
/// (Show dressed at the preview width, Seal short of the meter, world-edit back at a third of the header).
/// </summary>
public class UixMeasuredButtonRowLayoutTests
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Gap = UixGapRoles.ButtonRow;
    private const float Eps = 1e-3f;
    private static readonly UixInsets FieldInsets = new(9f, 8f, 12f, 8f);

    private static void AssertRect(UixRect expected, UixRect actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
        Assert.Equal(expected.Width, actual.Width, 3);
        Assert.Equal(expected.Height, actual.Height, 3);
    }

    private static void AssertWithin(float left, float right, params UixRect[] rects)
    {
        foreach (UixRect r in rects)
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Width) && r.Width >= 0f, r.ToString());
            Assert.True(r.X >= left - Eps && r.Right <= right + Eps, $"{r} outside [{left}, {right}]");
        }
    }

    /// <summary>Left to right, at least <paramref name="gap"/> apart.</summary>
    private static void AssertOrderedWithGap(float gap, params UixRect[] rects)
    {
        for (int i = 1; i < rects.Length; i++)
        {
            Assert.True(rects[i].X - rects[i - 1].Right >= gap - Eps, $"{rects[i - 1]} and {rects[i]} closer than {gap}");
        }
    }

    // ---------- constants ----------

    [Fact]
    public void ButtonGap_IsTheButtonRowGap()
    {
        Assert.Equal(8f, UixTextDialogLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixTextDialogLayout.ButtonGap);
    }

    // ---------- TextInput ----------

    [Fact]
    public void TextInput_ZeroRequired_IsTheOldGeometry()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 0f, 0f, 0f);
        Assert.Equal(UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 0f), g);
        AssertRect(new UixRect(10, 223, 90, 36), g.Cancel);
        AssertRect(new UixRect(115, 223, 80, 36), g.FontSize);
        AssertRect(new UixRect(210, 223, 90, 36), g.Save);
        Assert.Equal(310f, g.Width);
        // Measured widths within the design widths change nothing.
        Assert.Equal(g, UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 0f, 89.5f, 40f));
    }

    [Fact]
    public void TextInput_WideButtons_DialogWidens_FieldCentred()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 0f, 200f, 179.2f);
        float cw = 200f + 80f + 180f + 2f * Gap; // 476
        Assert.Equal(cw + 2f * P, g.Width);
        AssertRect(new UixRect(P, 223, 200, 36), g.Cancel);
        AssertRect(new UixRect(P + cw - 180f, 223, 180, 36), g.Save);
        Assert.Equal(80f, g.FontSize.Width);
        AssertOrderedWithGap(Gap, g.Cancel, g.FontSize, g.Save);
        Assert.Equal(185f, g.Field.Width);
        Assert.Equal(P + MathF.Floor((cw - 185f) / 2f), g.Field.X);
        Assert.Equal(g.Field.X + 9f, g.Editor.X);
        AssertWithin(P, g.Width - P, g.Field, g.Editor, g.Cancel, g.FontSize, g.Save);
    }

    [Fact]
    public void TextInput_WideButtons_WithInk_InkRowFollowsField()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 20f, 300f, 300f);
        Assert.True(g.HasInk);
        AssertWithin(P, g.Width - P, g.Field, g.Editor, g.InkSwatch, g.InkText, g.Cancel, g.FontSize, g.Save);
        AssertOrderedWithGap(Gap, g.Cancel, g.FontSize, g.Save);
    }

    // ---------- SignPost ----------

    [Fact]
    public void SignPost_ZeroRequired_IsTheOldGeometry()
    {
        UixSignPostDialogGeometry a = UixTextDialogLayout.SignPost(70f, 36f, 36f);
        UixSignPostDialogGeometry b = UixTextDialogLayout.SignPost(70f, 36f, 36f, 0f, 0f);
        Assert.Equal(a.Width, b.Width);
        Assert.Equal(a.Height, b.Height);
        Assert.Equal(a.Cancel, b.Cancel);
        Assert.Equal(a.Save, b.Save);
        float cw = a.Width - 2f * P;
        Assert.Equal(P, a.Cancel.X);
        Assert.Equal(UixTextDialogLayout.SignPostButtonWidth, a.Cancel.Width);
        Assert.Equal(P + cw - UixTextDialogLayout.SignPostButtonWidth, a.Save.X);
    }

    [Theory]
    [InlineData(150f, 120f)]
    [InlineData(300f, 300f)]
    [InlineData(1e6f, 1e6f)]
    public void SignPost_WideButtons_StayInsideContent_WidthUnchanged(float cancel, float save)
    {
        UixSignPostDialogGeometry old = UixTextDialogLayout.SignPost(100f, 36f, 36f);
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(100f, 36f, 36f, cancel, save);
        Assert.Equal(old.Width, g.Width);
        Assert.Equal(old.Height, g.Height);
        AssertWithin(P, g.Width - P, g.Cancel, g.Save);
        AssertOrderedWithGap(Gap, g.Cancel, g.Save);
        Assert.Equal(P, g.Cancel.X);
        Assert.Equal(g.Width - P, g.Save.Right, 3);
    }

    [Fact]
    public void SignPost_ModerateButtons_GrowToMeasured()
    {
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(100f, 36f, 36f, 150f, 120f);
        Assert.Equal(150f, g.Cancel.Width);
        Assert.Equal(120f, g.Save.Width);
    }

    // ---------- ReadonlyBook ----------

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void ReadonlyBook_ZeroRequired_IsTheOldGeometry(bool paged, bool transcribe)
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(20f, 10, paged, transcribe, 36f, 0f, 0f);
        Assert.Equal(UixTextDialogLayout.ReadonlyBook(20f, 10, paged, transcribe, 36f), g);
        float cw = UixTextDialogLayout.BookPageWidth + 2f * UixTextDialogLayout.BookPagePaddingX;
        Assert.Equal(cw + 2f * P, g.Width);
        Assert.Equal(P, g.Page.X);
        Assert.Equal(new UixRect(P, g.Close.Y, UixTextDialogLayout.BookButtonWidth, 36f), g.Close);
        Assert.Equal(transcribe ? new UixRect(P + cw - UixTextDialogLayout.BookWideButtonWidth, g.Close.Y, UixTextDialogLayout.BookWideButtonWidth, 36f) : default,
            g.Action);
    }

    [Fact]
    public void ReadonlyBook_WideButtons_DialogWidens_PageCentred()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(20f, 10, true, true, 36f, 300f, 200f);
        float pageW = UixTextDialogLayout.BookPageWidth + 2f * UixTextDialogLayout.BookPagePaddingX; // 424
        float cw = 300f + 200f + Gap; // 508
        Assert.Equal(cw + 2f * P, g.Width);
        Assert.Equal(pageW, g.Page.Width);
        Assert.Equal(P + MathF.Floor((cw - pageW) / 2f), g.Page.X);
        Assert.Equal(g.Page.X + UixTextDialogLayout.BookPagePaddingX, g.Text.X);
        AssertRect(new UixRect(P, g.Close.Y, 300, 36), g.Close);
        AssertRect(new UixRect(P + cw - 200f, g.Close.Y, 200, 36), g.Action);
        AssertWithin(P, g.Width - P, g.Page, g.Text, g.Previous, g.PageNumber, g.Next, g.Close, g.Action);
        AssertOrderedWithGap(Gap, g.Close, g.Action);
    }

    [Fact]
    public void ReadonlyBook_NoTranscribe_OnlyCloseCounts()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(20f, 10, false, false, 36f, 500f, 9999f);
        Assert.Equal(500f + 2f * P, g.Width);
        AssertRect(new UixRect(P, g.Close.Y, 500, 36), g.Close);
        Assert.Equal(default, g.Action);
        Assert.Equal(UixTextDialogLayout.ReadonlyBook(20f, 10, false, false, 36f, 0f, 0f).Width,
            UixTextDialogLayout.ReadonlyBook(20f, 10, false, false, 36f, 0f, 9999f).Width); // transcribe width ignored without the button
    }

    // ---------- EditableBook ----------

    [Fact]
    public void EditableBook_ZeroRequired_IsTheOldGeometry()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(20f, 10, FieldInsets, 30f, 36f, 0f, 0f, 0f);
        Assert.Equal(UixTextDialogLayout.EditableBook(20f, 10, FieldInsets, 30f, 36f), g);
        float cw = UixTextDialogLayout.BookPageWidth + 9f + 12f;
        Assert.Equal(cw + 2f * P, g.Width);
        Assert.Equal(new UixRect(P, Top, cw, 30f), g.Title);
        Assert.Equal(P, g.Page.X);
        Assert.Equal(cw, g.Page.Width);
        Assert.Equal(P, g.Close.X);
        Assert.Equal(P + MathF.Floor((cw - UixTextDialogLayout.BookButtonWidth) / 2f), g.Sign.X);
        Assert.Equal(P + cw - UixTextDialogLayout.BookWideButtonWidth, g.Action.X);
    }

    [Fact]
    public void EditableBook_WideButtons_DialogWidens_TitleWidens_FieldCentred()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(20f, 10, FieldInsets, 30f, 36f, 200f, 200f, 200f);
        float fieldW = UixTextDialogLayout.BookPageWidth + 9f + 12f; // 421
        float cw = 3f * 200f + 2f * Gap; // 616
        Assert.Equal(cw + 2f * P, g.Width);
        Assert.Equal(new UixRect(P, Top, cw, 30f), g.Title);
        Assert.Equal(fieldW, g.Page.Width);
        Assert.Equal(P + MathF.Floor((cw - fieldW) / 2f), g.Page.X);
        Assert.Equal(g.Page.X + 9f, g.Text.X);
        AssertRect(new UixRect(P, g.Close.Y, 200, 36), g.Close);
        AssertRect(new UixRect(P + 208f, g.Close.Y, 200, 36), g.Sign);
        AssertRect(new UixRect(P + cw - 200f, g.Close.Y, 200, 36), g.Action);
        AssertOrderedWithGap(Gap, g.Close, g.Sign, g.Action);
        AssertWithin(P, g.Width - P, g.Title, g.Page, g.Text, g.Previous, g.PageNumber, g.Next, g.Close, g.Sign, g.Action);
    }

    // ---------- JournalReader ----------

    [Fact]
    public void JournalReader_ZeroRequired_IsTheOldGeometry()
    {
        UixJournalReaderGeometry g = UixTextDialogLayout.JournalReader(36f, 285f, 0f, 0f);
        Assert.Equal(UixTextDialogLayout.JournalReader(36f, 285f), g);
        float inner = UixTextDialogLayout.JournalNavButtonWidth + UixTextDialogLayout.JournalNavTextGap;
        Assert.Equal(new UixRect(P, g.Previous.Y, UixTextDialogLayout.JournalNavButtonWidth, 36f), g.Previous);
        Assert.Equal(new UixRect(P + inner, g.Previous.Y, UixTextDialogLayout.JournalPageWidth - 2f * inner, 36f), g.PageNumber);
        Assert.Equal(new UixRect(P + UixTextDialogLayout.JournalPageWidth - UixTextDialogLayout.JournalNavButtonWidth, g.Previous.Y,
            UixTextDialogLayout.JournalNavButtonWidth, 36f), g.Next);
    }

    [Theory]
    [InlineData(300f, 300f, 10f)]
    [InlineData(400f, 400f, 0f)]
    [InlineData(1e6f, 0f, 0f)]
    public void JournalReader_WideButtons_InsidePage_NumberShrinks(float previous, float next, float numberWidth)
    {
        UixJournalReaderGeometry old = UixTextDialogLayout.JournalReader(36f, 285f);
        UixJournalReaderGeometry g = UixTextDialogLayout.JournalReader(36f, 285f, previous, next);
        Assert.Equal(old.Width, g.Width);
        Assert.Equal(old.Height, g.Height);
        Assert.Equal(old.OffsetX, g.OffsetX);
        AssertWithin(P, P + UixTextDialogLayout.JournalPageWidth, g.Previous, g.PageNumber, g.Next);
        Assert.Equal(numberWidth, g.PageNumber.Width);
        Assert.True(g.PageNumber.Width < old.PageNumber.Width);
        Assert.Equal(g.Previous.Right + UixTextDialogLayout.JournalNavTextGap, g.PageNumber.X);
        Assert.True(g.Next.X - g.Previous.Right >= 2f * UixTextDialogLayout.JournalNavTextGap - Eps);
    }

    // ---------- Confirm ----------

    [Fact]
    public void Confirm_ZeroRequired_IsTheOldGeometry()
    {
        UixConfirmDialogGeometry g = UixTextDialogLayout.Confirm(40f, 36f, 0f, 0f);
        Assert.Equal(UixTextDialogLayout.Confirm(40f, 36f), g);
        Assert.Equal(new UixRect(P, g.Cancel.Y, 100f, 36f), g.Cancel);
        Assert.Equal(new UixRect(P + 500f - 100f, g.Cancel.Y, 100f, 36f), g.Confirm);
    }

    [Theory]
    [InlineData(180f, 150f)]
    [InlineData(300f, 300f)]
    [InlineData(1e6f, 1e6f)]
    public void Confirm_WideButtons_StayInsideText_WidthUnchanged(float cancel, float confirm)
    {
        UixConfirmDialogGeometry g = UixTextDialogLayout.Confirm(40f, 36f, cancel, confirm);
        Assert.Equal(UixTextDialogLayout.ConfirmTextWidth + 2f * P, g.Width);
        AssertWithin(P, P + UixTextDialogLayout.ConfirmTextWidth, g.Cancel, g.Confirm);
        AssertOrderedWithGap(Gap, g.Cancel, g.Confirm);
        Assert.Equal(P, g.Cancel.X);
        Assert.Equal(P + UixTextDialogLayout.ConfirmTextWidth, g.Confirm.Right, 3);
    }

    [Fact]
    public void Confirm_SqueezedEvenly_WhenBothTooWide()
    {
        UixConfirmDialogGeometry g = UixTextDialogLayout.Confirm(40f, 36f, 300f, 300f);
        Assert.Equal(246f, g.Cancel.Width); // floor(300 x 492 / 600)
        Assert.Equal(246f, g.Confirm.Width);
    }

    // ---------- Handbook ----------

    private static (float MainX, float MainW, float By) HandbookRow(UixHandbookGeometry g)
        => (g.ListWell.X, g.PageScrollbar.Right - g.ListWell.X, g.Back.Y);

    [Fact]
    public void Handbook_ZeroRequired_IsTheOldGeometry()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, 0f, 0f, 0f, 0f);
        Assert.Equal(UixHandbookLayout.Compute(36f, 500f), g);
        (float mainX, float mainW, float by) = HandbookRow(g);
        Assert.Equal(new UixRect(mainX, by, UixHandbookLayout.BackWidth, 36f), g.Back);
        Assert.Equal(new UixRect(mainX + mainW - UixHandbookLayout.CloseHandbookWidth, by, UixHandbookLayout.CloseHandbookWidth, 36f), g.CloseHandbook);
        Assert.Equal(new UixRect(mainX + UixPixel.CenterUnscaled(mainW, UixHandbookLayout.OverviewWidth), by, UixHandbookLayout.OverviewWidth, 36f),
            g.Overview);
        Assert.Equal(new UixRect(mainX + mainW - UixHandbookLayout.CloseWidth, by, UixHandbookLayout.CloseWidth, 36f), g.Close);
    }

    [Theory]
    [InlineData(300f, 300f, 300f, 300f)]
    [InlineData(1e6f, 1e6f, 1e6f, 1e6f)]
    [InlineData(0f, 600f, 0f, 600f)]
    public void Handbook_WideButtons_StayInsideMainColumn(float back, float closeHandbook, float overview, float close)
    {
        UixHandbookGeometry old = UixHandbookLayout.Compute(36f, 500f);
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, back, closeHandbook, overview, close);
        Assert.Equal(old.Width, g.Width);
        Assert.Equal(old.Height, g.Height);
        (float mainX, float mainW, _) = HandbookRow(g);
        AssertWithin(mainX, mainX + mainW, g.Back, g.CloseHandbook, g.Overview, g.Close);
        AssertOrderedWithGap(Gap, g.Back, g.CloseHandbook);
        AssertOrderedWithGap(Gap, g.Back, g.Overview, g.Close);
    }

    [Fact]
    public void Handbook_ModerateOverview_StaysCentred()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, 0f, 0f, 200f, 0f);
        (float mainX, float mainW, _) = HandbookRow(g);
        Assert.Equal(200f, g.Overview.Width);
        Assert.Equal(mainX + UixPixel.CenterUnscaled(mainW, 200f), g.Overview.X);
    }

    [Fact]
    public void Handbook_OneBackRect_IsTheNarrowerOfBothRows()
    {
        UixHandbookGeometry old = UixHandbookLayout.Compute(36f, 500f);
        (float mainX, float mainW, float by) = HandbookRow(old);

        // The page row (Back / Overview / Close) has to squeeze; the list row (Back / Close handbook) does not.
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f, 200f, 0f, mainW, mainW);
        UixRect[] pageRow = UixRowFit.Row(new[] { UixHandbookLayout.BackWidth, UixHandbookLayout.OverviewWidth, UixHandbookLayout.CloseWidth },
            new[] { 200f, mainW, mainW }, 1, 1, mainX, by, mainW, 36f, Gap);
        Assert.Equal(pageRow[0], g.Back);
        Assert.True(g.Back.Width < 200f, g.Back.ToString());
        Assert.Equal(pageRow[1], g.Overview);
        Assert.Equal(pageRow[2], g.Close);

        // The list row squeezes instead.
        UixHandbookGeometry h = UixHandbookLayout.Compute(36f, 500f, 200f, mainW, 0f, 0f);
        UixRect[] listRow = UixRowFit.Row(new[] { UixHandbookLayout.BackWidth, UixHandbookLayout.CloseHandbookWidth }, new[] { 200f, mainW }, 1, 1,
            mainX, by, mainW, 36f, Gap);
        Assert.Equal(listRow[0], h.Back);
        Assert.True(h.Back.Width < 200f, h.Back.ToString());
        Assert.Equal(listRow[1], h.CloseHandbook);
        // Back never overlaps the Overview on the page that uses the narrower rect either.
        Assert.True(h.Overview.X - h.Back.Right >= Gap - Eps);
    }

    // ---------- Character creation / barber ----------

    private static UixSkinPartRow[] Parts() => new[]
    {
        new UixSkinPartRow(UixSkinPartControl.Swatches, 8, false),
        new UixSkinPartRow(UixSkinPartControl.Picker, 0, false),
        new UixSkinPartRow(UixSkinPartControl.Picker, 0, true),
        new UixSkinPartRow(UixSkinPartControl.Swatches, 12, false),
        new UixSkinPartRow(UixSkinPartControl.Picker, 0, false),
    };

    private static void AssertSameButtons(UixCharacterCreationGeometry a, UixCharacterCreationGeometry b)
    {
        Assert.Equal(a.Width, b.Width);
        Assert.Equal(a.Height, b.Height);
        Assert.Equal(a.ShowDressed, b.ShowDressed);
        Assert.Equal(a.Randomize, b.Randomize);
        Assert.Equal(a.LastSelection, b.LastSelection);
        Assert.Equal(a.ConfirmSkin, b.ConfirmSkin);
        Assert.Equal(a.ConfirmClass, b.ConfirmClass);
        Assert.Equal(a.Preview, b.Preview);
    }

    [Fact]
    public void Create_DefaultLabels_IsTheOldGeometry()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f);
        AssertSameButtons(g, UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f, new UixCharacterCreationLabelWidths()));
        AssertSameButtons(g, UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f, new UixCharacterCreationLabelWidths(10f, 10f, 10f, 10f, 10f, 10f)));
        float right = g.Width - P;
        float by = g.Randomize.Y;
        Assert.Equal(new UixRect(P, by, UixCharacterCreationLayout.RandomizeWidth, 36f), g.Randomize);
        Assert.Equal(new UixRect(P + UixCharacterCreationLayout.RandomizeWidth + UixCharacterCreationLayout.ButtonGap, by,
            UixCharacterCreationLayout.LastSelectionWidth, 36f), g.LastSelection);
        Assert.Equal(new UixRect(right - UixCharacterCreationLayout.ConfirmWidth, by, UixCharacterCreationLayout.ConfirmWidth, 36f), g.ConfirmSkin);
        Assert.Equal(g.ConfirmSkin, g.ConfirmClass);
        Assert.Equal(new UixRect(g.Preview.X + UixPixel.CenterUnscaled(UixCharacterCreationLayout.PreviewWidth, UixCharacterCreationLayout.ToggleWidth),
            g.Preview.Bottom + UixCharacterCreationLayout.ToggleGap, UixCharacterCreationLayout.ToggleWidth, UixCharacterCreationLayout.ToggleHeight),
            g.ShowDressed);
    }

    [Theory]
    [InlineData(300f)]
    [InlineData(1e6f)]
    public void Create_WideLabels_StayInsideContent(float w)
    {
        UixCharacterCreationGeometry old = UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f);
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f,
            new UixCharacterCreationLabelWidths(w, w, w, w, w, w));
        Assert.Equal(old.Width, g.Width);
        float right = g.Width - P;
        AssertWithin(P, right, g.Randomize, g.LastSelection, g.ConfirmSkin, g.ConfirmClass);
        AssertOrderedWithGap(UixCharacterCreationLayout.ButtonGap, g.Randomize, g.LastSelection, g.ConfirmSkin);
        Assert.Equal(P, g.Randomize.X);
        Assert.Equal(g.Randomize.Right + UixCharacterCreationLayout.ButtonGap, g.LastSelection.X);
        Assert.Equal(right, g.ConfirmSkin.Right, 3);
        Assert.Equal(right, g.ConfirmClass.Right, 3);
        // Show dressed: capped at the preview width, centred (flush) under it.
        Assert.Equal(new UixRect(g.Preview.X, g.Preview.Bottom + UixCharacterCreationLayout.ToggleGap, UixCharacterCreationLayout.PreviewWidth,
            UixCharacterCreationLayout.ToggleHeight), g.ShowDressed);
    }

    [Fact]
    public void Create_ModerateLabels_GrowToMeasured()
    {
        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(Parts(), 36f, 20f, 41f,
            new UixCharacterCreationLabelWidths(Randomize: 150.5f, ConfirmClass: 180f, ShowDressed: 200.4f));
        float right = g.Width - P;
        Assert.Equal(151f, g.Randomize.Width);
        Assert.Equal(P + 151f + UixCharacterCreationLayout.ButtonGap, g.LastSelection.X);
        Assert.Equal(UixCharacterCreationLayout.LastSelectionWidth, g.LastSelection.Width);
        Assert.Equal(UixCharacterCreationLayout.ConfirmWidth, g.ConfirmSkin.Width);
        Assert.Equal(new UixRect(right - 180f, g.Randomize.Y, 180f, 36f), g.ConfirmClass);
        Assert.Equal(201f, g.ShowDressed.Width);
        Assert.Equal(g.Preview.X + UixPixel.CenterUnscaled(UixCharacterCreationLayout.PreviewWidth, 201f), g.ShowDressed.X);
    }

    [Fact]
    public void Barber_DefaultLabels_IsTheOldGeometry()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(Parts(), 36f, 20f, 30f);
        UixBarberGeometry z = UixCharacterCreationLayout.Barber(Parts(), 36f, 20f, 30f, default);
        Assert.Equal(g.Cancel, z.Cancel);
        Assert.Equal(g.Confirm, z.Confirm);
        Assert.Equal(g.ShowDressed, z.ShowDressed);
        float right = g.Width - P;
        Assert.Equal(new UixRect(P, g.Cancel.Y, UixCharacterCreationLayout.CancelWidth, 36f), g.Cancel);
        Assert.Equal(new UixRect(right - UixCharacterCreationLayout.ConfirmWidth, g.Cancel.Y, UixCharacterCreationLayout.ConfirmWidth, 36f), g.Confirm);
        Assert.Equal(UixCharacterCreationLayout.ToggleWidth, g.ShowDressed.Width);
    }

    [Theory]
    [InlineData(400f, 400f, 400f)]
    [InlineData(1e6f, 0f, 1e6f)]
    public void Barber_WideLabels_StayInsideContent(float cancel, float confirm, float showDressed)
    {
        UixBarberGeometry old = UixCharacterCreationLayout.Barber(Parts(), 36f, 20f, 30f);
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(Parts(), 36f, 20f, 30f,
            new UixCharacterCreationLabelWidths(ConfirmSkin: confirm, Cancel: cancel, ShowDressed: showDressed));
        Assert.Equal(old.Width, g.Width);
        float right = g.Width - P;
        AssertWithin(P, right, g.Cancel, g.Confirm);
        AssertOrderedWithGap(UixCharacterCreationLayout.ButtonGap, g.Cancel, g.Confirm);
        Assert.Equal(P, g.Cancel.X);
        Assert.Equal(right, g.Confirm.Right, 3);
        Assert.Equal(UixCharacterCreationLayout.PreviewWidth, g.ShowDressed.Width);
        Assert.Equal(g.Preview.X, g.ShowDressed.X);
    }

    [Fact]
    public void Barber_ConfirmSkinLabel_SizesConfirm_ConfirmClassIgnored()
    {
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(Parts(), 36f, 20f, 30f,
            new UixCharacterCreationLabelWidths(ConfirmSkin: 170f, ConfirmClass: 400f, Randomize: 400f, LastSelection: 400f));
        Assert.Equal(170f, g.Confirm.Width);
        Assert.Equal(UixCharacterCreationLayout.CancelWidth, g.Cancel.Width);
    }

    [Theory]
    [InlineData(0f, 150f)]
    [InlineData(100f, 150f)]
    [InlineData(200.4f, 201f)]
    [InlineData(265f, 265f)]
    [InlineData(1000f, 265f)]
    [InlineData(float.NaN, 150f)]
    [InlineData(float.PositiveInfinity, 150f)]
    [InlineData(-20f, 150f)]
    public void ShowDressedRect_GrownCappedAtPreview_Centred(float required, float width)
    {
        UixRect r = UixCharacterCreationLayout.ShowDressedRect(100f, 200f, required);
        Assert.Equal(width, r.Width);
        Assert.Equal(100f + UixPixel.CenterUnscaled(UixCharacterCreationLayout.PreviewWidth, width), r.X);
        Assert.Equal(200f + UixCharacterCreationLayout.ToggleGap, r.Y);
        Assert.Equal(UixCharacterCreationLayout.ToggleHeight, r.Height);
        Assert.True(r.X >= 100f && r.Right <= 100f + UixCharacterCreationLayout.PreviewWidth);
    }

    // ---------- Barrel ----------

    [Theory]
    [InlineData(0f, 84f)]
    [InlineData(50f, 84f)]
    [InlineData(88.3f, 89f)]
    [InlineData(92f, 92f)]
    [InlineData(200f, 92f)]
    [InlineData(float.NaN, 84f)]
    [InlineData(float.PositiveInfinity, 84f)]
    public void Barrel_SealGrown_CappedShortOfMeter(float required, float width)
    {
        UixBarrelLayout old = UixMachineDialogLayout.Barrel();
        UixBarrelLayout l = UixMachineDialogLayout.Barrel(required);
        Assert.Equal(width, l.SealButton.Width);
        Assert.Equal(old.SealButton.X, l.SealButton.X);
        Assert.Equal(old.SealButton.Y, l.SealButton.Y);
        Assert.Equal(old.SealButton.Height, l.SealButton.Height);
        Assert.Equal(old.Meter, l.Meter);
        Assert.Equal(old.Width, l.Width);
        Assert.True(l.Meter.X - l.SealButton.Right >= UixMachineDialogLayout.SealGap - Eps);
        Assert.True(l.SealButton.Width <= 92f);
    }

    [Fact]
    public void Barrel_ZeroRequired_IsTheOldGeometry()
    {
        Assert.Equal(UixMachineDialogLayout.Barrel(), UixMachineDialogLayout.Barrel(0f));
        Assert.Equal(UixMachineDialogLayout.SealWidth, UixMachineDialogLayout.Barrel().SealButton.Width);
    }

    // ---------- World edit shell ----------

    [Theory]
    [InlineData(609f, 460f)]
    [InlineData(900f, 680f)]
    [InlineData(300f, 300f)]
    public void WorldEditShell_ZeroRequired_IsTheOldGeometry(float w, float h)
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(w, h, 0f);
        Assert.Equal(UixWorldEditLayout.Shell(w, h), s);
        Assert.Equal(Math.Min(UixWorldEditLayout.BackButtonWidth, s.Header.Width / 3f), s.Back.Width);
    }

    [Theory]
    [InlineData(609f, 460f, 180f)]
    [InlineData(900f, 680f, 200.2f)]
    [InlineData(609f, 460f, 1e6f)]
    [InlineData(300f, 300f, 400f)]
    [InlineData(609f, 460f, float.NaN)]
    public void WorldEditShell_BackGrown_CappedAtAThirdOfTheHeader(float w, float h, float required)
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(w, h, required);
        float expected = Math.Min(UixRowFit.Grow(UixWorldEditLayout.BackButtonWidth, required), s.Header.Width / 3f);
        Assert.Equal(expected, s.Back.Width, 3);
        Assert.True(s.Back.Width <= s.Header.Width / 3f + Eps);
        Assert.Equal(s.Header.X, s.Back.X);
        Assert.Equal(s.Back.Right + UixWorldEditLayout.HeaderGap, s.Title.X, 3);
        Assert.True(s.Title.Width >= 0f);
        Assert.True(s.Title.Right <= s.Context.X + Eps);
        Assert.True(s.Context.Right <= s.Header.Right + Eps);
    }

    [Fact]
    public void WorldEditShell_ModerateBack_Grows()
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(900f, 680f, 180.5f);
        Assert.True(s.Header.Width / 3f > 181f);
        Assert.Equal(181f, s.Back.Width);
    }
}
