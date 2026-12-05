using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixTextDialogLayoutTests
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private static readonly UixInsets FieldInsets = new(9f, 8f, 12f, 8f);

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertInside(float width, float height, IEnumerable<UixRect> rects)
    {
        var content = new UixRect(P, P, width - 2 * P, height - 2 * P);
        foreach (UixRect r in rects)
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
            Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
            if (r == default)
            {
                continue;
            }
            // Tiny tolerance: fractional line heights (21.6) accumulate float rounding.
            Assert.True(r.X >= content.X - 1e-3f && r.Right <= content.Right + 1e-3f, $"{r} outside {content}");
            Assert.True(r.Y >= Top - 1e-3f && r.Bottom <= content.Bottom + 1e-3f, $"{r} outside {content}");
        }
    }

    private static void AssertNoOverlaps(params UixRect[] rects)
    {
        UixRect[] present = rects.Where(r => r != default).ToArray();
        for (int i = 0; i < present.Length; i++)
        {
            for (int j = i + 1; j < present.Length; j++)
            {
                Assert.False(present[i].Intersects(present[j]), $"{present[i]} overlaps {present[j]}");
            }
        }
    }

    // ---------- TextInput ----------

    [Fact]
    public void TextInput_NoInk_ExactNumbers()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 0f);
        AssertRect(new UixRect(71, 40, 164, 163), g.Editor);
        AssertRect(new UixRect(62, 32, 185, 179), g.Field);
        Assert.False(g.HasInk);
        Assert.Equal(default, g.InkSwatch);
        Assert.Equal(default, g.InkText);
        AssertRect(new UixRect(10, 223, 90, 36), g.Cancel);
        AssertRect(new UixRect(115, 223, 80, 36), g.FontSize);
        AssertRect(new UixRect(210, 223, 90, 36), g.Save);
        Assert.Equal(310f, g.Width);
        Assert.Equal(269f, g.Height);
    }

    [Fact]
    public void TextInput_WithInk_ExactNumbers()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, 36f, 20f);
        Assert.True(g.HasInk);
        AssertRect(new UixRect(10, 223, 12, 12), g.InkSwatch);
        AssertRect(new UixRect(28, 219, 272, 20), g.InkText);
        AssertRect(new UixRect(10, 251, 90, 36), g.Cancel);
        AssertRect(new UixRect(115, 251, 80, 36), g.FontSize);
        AssertRect(new UixRect(210, 251, 90, 36), g.Save);
        Assert.Equal(310f, g.Width);
        Assert.Equal(297f, g.Height);
    }

    [Fact]
    public void TextInput_WideField_ContentIsFieldWidth()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(500, 165, FieldInsets, 36f, 0f);
        Assert.Equal(504f, g.Editor.Width);
        AssertRect(new UixRect(10, 32, 525, 179), g.Field);
        Assert.Equal(545f, g.Width);
        AssertRect(new UixRect(445, 223, 90, 36), g.Save);
        AssertRect(new UixRect(10 + MathF.Floor((525 - 80) / 2f), 223, 80, 36), g.FontSize);
    }

    [Fact]
    public void TextInput_NegativeBox_EditorAtLeastOne()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(-50, -50, FieldInsets, 36f, 0f);
        Assert.Equal(4f, g.Editor.Width);
        Assert.Equal(1f, g.Editor.Height);
        Assert.Equal(310f, g.Width);
    }

    [Fact]
    public void TextInput_HugeBox_Clamps()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(int.MaxValue, int.MaxValue, FieldInsets, 36f, 0f);
        Assert.Equal(4100f, g.Editor.Width);
        Assert.Equal(4094f, g.Editor.Height);
    }

    [Fact]
    public void TextInput_NaNControlAndInk_CountAsZero()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, FieldInsets, float.NaN, float.NaN);
        Assert.False(g.HasInk);
        Assert.Equal(0f, g.Cancel.Height);
        Assert.Equal(0f, g.Save.Height);
        Assert.Equal(233f, g.Height);
    }

    [Fact]
    public void TextInput_InvalidInsets_CountAsZero()
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(160, 165, new UixInsets(float.NaN, -3f, float.PositiveInfinity, -1f), 36f, 0f);
        AssertRect(g.Field with { }, new UixRect(g.Field.X, 32, 164, 163));
        Assert.Equal(g.Field.X, g.Editor.X);
        Assert.Equal(g.Field.Y, g.Editor.Y);
    }

    [Theory]
    [InlineData(160, 165, 0f)]
    [InlineData(160, 165, 20f)]
    [InlineData(500, 300, 24f)]
    [InlineData(0, 0, 0f)]
    public void TextInput_Invariants(int maxWidth, int maxHeight, float ink)
    {
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(maxWidth, maxHeight, FieldInsets, 36f, ink);
        AssertInside(g.Width, g.Height, new[] { g.Field, g.Editor, g.InkSwatch, g.InkText, g.Cancel, g.FontSize, g.Save });
        Assert.True(g.Field.Contains(g.Editor));
        Assert.Equal(Top, g.Field.Y);
        AssertNoOverlaps(g.Field, g.InkText, g.Cancel, g.FontSize, g.Save);
        AssertNoOverlaps(g.Field, g.InkSwatch);
    }

    // ---------- FontSizes / InkColor ----------

    [Fact]
    public void FontSizes_VanillaSize_SameInstance()
    {
        Assert.Same(UixTextDialogLayout.VanillaFontSizes, UixTextDialogLayout.FontSizes("20"));
        Assert.Same(UixTextDialogLayout.VanillaFontSizes, UixTextDialogLayout.FontSizes(null));
        Assert.Same(UixTextDialogLayout.VanillaFontSizes, UixTextDialogLayout.FontSizes(""));
        Assert.Equal(new[] { "14", "18", "20", "24", "28", "32", "36", "40" }, UixTextDialogLayout.VanillaFontSizes);
    }

    [Fact]
    public void FontSizes_CustomSize_Appended()
    {
        IReadOnlyList<string> sizes = UixTextDialogLayout.FontSizes("22");
        Assert.Equal(9, sizes.Count);
        Assert.Equal("22", sizes[^1]);
        Assert.Equal(UixTextDialogLayout.VanillaFontSizes, sizes.Take(8));
        Assert.Equal(8, UixTextDialogLayout.VanillaFontSizes.Count); // the shared list is not mutated
    }

    [Fact]
    public void InkColor_FromVanillaRgba_Opaque()
    {
        UixColor c = UixTextDialogLayout.InkColor(ColorUtil.ToRgba(255, 0x24, 0x20, 0x1d));
        Assert.Equal("#24201d", c.ToHex());
        Assert.Equal(1f, c.A);
        Assert.Equal("#24201d", UixTextDialogLayout.InkColor(ColorUtil.ToRgba(0, 0x24, 0x20, 0x1d)).ToHex());
    }

    // ---------- SignPost ----------

    [Fact]
    public void SignPost_ExactNumbers()
    {
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(70f, 36f, 36f);
        Assert.Equal(8, g.Labels.Count);
        Assert.Equal(8, g.Inputs.Count);
        for (int i = 0; i < 8; i++)
        {
            AssertRect(new UixRect(10, 32 + 42 * i, 70, 36), g.Labels[i]);
            AssertRect(new UixRect(90, 32 + 42 * i, 250, 36), g.Inputs[i]);
        }
        AssertRect(new UixRect(10, 378, 100, 36), g.Cancel);
        AssertRect(new UixRect(240, 378, 100, 36), g.Save);
        Assert.Equal(350f, g.Width);
        Assert.Equal(424f, g.Height);
    }

    [Fact]
    public void SignPost_WideLabel_Clamps()
    {
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(400f, 36f, 36f);
        Assert.Equal(160f, g.Labels[0].Width);
        Assert.Equal(180f, g.Inputs[0].X);
        Assert.Equal(440f, g.Width);
    }

    [Fact]
    public void SignPost_NaN_CountsAsZero()
    {
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(float.NaN, float.NaN, float.NaN);
        Assert.Equal(0f, g.Labels[0].Width);
        Assert.Equal(0f, g.Inputs[0].Height);
        Assert.Equal(20f, g.Inputs[0].X);
        // 7 row gaps + buttons gap.
        AssertRect(new UixRect(10, 32 + 7 * 6 + 16, 100, 0), g.Cancel);
    }

    [Fact]
    public void SignPost_Invariants()
    {
        UixSignPostDialogGeometry g = UixTextDialogLayout.SignPost(70f, 36f, 36f);
        AssertInside(g.Width, g.Height, g.Labels.Concat(g.Inputs).Append(g.Cancel).Append(g.Save));
        AssertNoOverlaps(g.Labels.Concat(g.Inputs).Append(g.Cancel).Append(g.Save).ToArray());
        Assert.Equal(UixTextDialogLayout.SignPostDirectionKeys.Count, g.Inputs.Count);
    }

    // ---------- Books ----------

    [Fact]
    public void BookTextHeight_ExactNumbers()
    {
        Assert.Equal(433f, UixTextDialogLayout.BookTextHeight(21.6f, 20, false), 3);
        Assert.Equal(22 * 21.6f + 1f, UixTextDialogLayout.BookTextHeight(21.6f, 20, true), 3);
        Assert.Equal(1f, UixTextDialogLayout.BookTextHeight(21.6f, -5, false));
        Assert.Equal(2 * 21.6f + 1f, UixTextDialogLayout.BookTextHeight(21.6f, -5, true), 3);
        Assert.Equal(1f, UixTextDialogLayout.BookTextHeight(float.NaN, 20, true));
    }

    [Fact]
    public void ReadonlyBook_PagedWithTranscribe_ExactNumbers()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(21.6f, 20, true, true, 36f);
        float th = 22 * 21.6f + 1f;
        Assert.Equal(444f, g.Width);
        Assert.Equal(default, g.Title);
        Assert.Equal(default, g.Sign);
        AssertRect(new UixRect(10, 32, 424, th + 16), g.Page);
        AssertRect(new UixRect(22, 40, 400, th), g.Text);
        float navY = 32 + th + 16 + 10;
        AssertRect(new UixRect(10, navY, 48, 36), g.Previous);
        AssertRect(new UixRect(68, navY, 308, 36), g.PageNumber);
        AssertRect(new UixRect(386, navY, 48, 36), g.Next);
        float by = navY + 36 + 12;
        AssertRect(new UixRect(10, by, 90, 36), g.Close);
        AssertRect(new UixRect(304, by, 130, 36), g.Action);
        Assert.Equal(by + 46, g.Height, 3);
    }

    [Fact]
    public void ReadonlyBook_SinglePageNoTranscribe()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(21.6f, 20, false, false, 36f);
        Assert.Equal(433f, g.Text.Height, 3);
        Assert.Equal(default, g.Previous);
        Assert.Equal(default, g.Next);
        Assert.Equal(default, g.Action);
        AssertRect(new UixRect(68, 32 + 449 + 10, 308, 36), g.PageNumber);
        Assert.Equal(444f, g.Width);
    }

    [Fact]
    public void EditableBook_ExactNumbers()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(21.6f, 20, FieldInsets, 36f, 36f);
        AssertRect(new UixRect(10, 32, 421, 36), g.Title);
        AssertRect(new UixRect(10, 74, 421, 449), g.Page);
        AssertRect(new UixRect(19, 82, 400, 433), g.Text);
        AssertRect(new UixRect(10, 533, 48, 36), g.Previous);
        AssertRect(new UixRect(68, 533, 305, 36), g.PageNumber);
        AssertRect(new UixRect(383, 533, 48, 36), g.Next);
        AssertRect(new UixRect(10, 581, 90, 36), g.Close);
        AssertRect(new UixRect(175, 581, 90, 36), g.Sign);
        AssertRect(new UixRect(301, 581, 130, 36), g.Action);
        Assert.Equal(441f, g.Width);
        Assert.Equal(627f, g.Height, 3);
    }

    [Fact]
    public void EditableBook_EditorAlwaysVanillaWidth()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(21.6f, 20, new UixInsets(30f, 2f, 40f, 2f), 36f, 36f);
        Assert.Equal(400f, g.Text.Width);
        Assert.Equal(470f, g.Page.Width);
        Assert.True(g.Page.Contains(g.Text));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void ReadonlyBook_Invariants(bool paged, bool transcribe)
    {
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(21.6f, 20, paged, transcribe, 36f);
        AssertInside(g.Width, g.Height, new[] { g.Page, g.Text, g.Previous, g.PageNumber, g.Next, g.Close, g.Action });
        Assert.True(g.Page.Contains(g.Text));
        AssertNoOverlaps(g.Page, g.Previous, g.PageNumber, g.Next, g.Close, g.Action);
    }

    [Fact]
    public void EditableBook_Invariants()
    {
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(21.6f, 20, FieldInsets, 36f, 36f);
        AssertInside(g.Width, g.Height, new[] { g.Title, g.Page, g.Text, g.Previous, g.PageNumber, g.Next, g.Close, g.Sign, g.Action });
        Assert.True(g.Page.Contains(g.Text));
        AssertNoOverlaps(g.Title, g.Page, g.Previous, g.PageNumber, g.Next, g.Close, g.Sign, g.Action);
    }

    // ---------- Journal ----------

    [Fact]
    public void JournalList_ExactNumbers()
    {
        UixJournalListGeometry g = UixTextDialogLayout.JournalList();
        AssertRect(new UixRect(14, 36, 297, 500), g.Viewport);
        AssertRect(new UixRect(10, 32, 305, 508), g.Panel);
        Assert.Equal(325f, g.Width);
        Assert.Equal(550f, g.Height);
        Assert.Equal(285f, g.ListWidth);
        Assert.True(g.Panel.Contains(g.Viewport));
        AssertInside(g.Width, g.Height, new[] { g.Panel, g.Viewport });
    }

    [Fact]
    public void JournalReader_ExactNumbers()
    {
        UixJournalReaderGeometry g = UixTextDialogLayout.JournalReader(36f, 325f);
        AssertRect(new UixRect(10, 32, 630, 450), g.Page);
        AssertRect(new UixRect(10, 494, 130, 36), g.Previous);
        AssertRect(new UixRect(150, 494, 350, 36), g.PageNumber);
        AssertRect(new UixRect(510, 494, 130, 36), g.Next);
        Assert.Equal(650f, g.Width);
        Assert.Equal(540f, g.Height);
        Assert.Equal(340f, g.OffsetX);
        AssertInside(g.Width, g.Height, new[] { g.Page, g.Previous, g.PageNumber, g.Next });
        AssertNoOverlaps(g.Page, g.Previous, g.PageNumber, g.Next);
    }

    [Fact]
    public void JournalReader_PlacedRightOfTheList()
    {
        UixJournalListGeometry list = UixTextDialogLayout.JournalList();
        UixJournalReaderGeometry g = UixTextDialogLayout.JournalReader(36f, list.Width);
        Assert.Equal(UixTextDialogLayout.JournalListOffsetX + list.Width + UixTextDialogLayout.JournalWindowGap, g.OffsetX);
        Assert.Equal(15f, UixTextDialogLayout.JournalReader(36f, float.NaN).OffsetX);
        Assert.Equal(0f, UixTextDialogLayout.JournalReader(float.NaN, 325f).Previous.Height);
    }

    // ---------- Confirm ----------

    [Fact]
    public void Confirm_ExactNumbers()
    {
        UixConfirmDialogGeometry g = UixTextDialogLayout.Confirm(40f, 36f);
        AssertRect(new UixRect(10, 32, 500, 40), g.Text);
        AssertRect(new UixRect(10, 92, 100, 36), g.Cancel);
        AssertRect(new UixRect(410, 92, 100, 36), g.Confirm);
        Assert.Equal(520f, g.Width);
        Assert.Equal(138f, g.Height);
        AssertInside(g.Width, g.Height, new[] { g.Text, g.Cancel, g.Confirm });
        AssertNoOverlaps(g.Text, g.Cancel, g.Confirm);
    }

    [Fact]
    public void Confirm_NaN_CountsAsZero()
    {
        UixConfirmDialogGeometry g = UixTextDialogLayout.Confirm(float.NaN, -1f);
        Assert.Equal(0f, g.Text.Height);
        Assert.Equal(0f, g.Cancel.Height);
        Assert.Equal(52f, g.Cancel.Y);
        Assert.Equal(62f, g.Height);
    }
}
