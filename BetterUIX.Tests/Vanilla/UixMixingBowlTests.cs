using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The pure parts of the A Culinary Artillery mixing bowl conversion: <see cref="UixMixingBowlLayout"/> (dialog geometry on the compact
/// machine frame) and <see cref="UixMixingBowlCompat"/> (recipe text parsing, slot ids, the missing-member warning).
/// </summary>
public class UixMixingBowlLayoutTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(6, UixMixingBowlLayout.IngredientColumns);
        Assert.Equal(1, UixMixingBowlLayout.PotColumn);
        Assert.Equal(4, UixMixingBowlLayout.OutputColumn);
        Assert.Equal(56f, UixMixingBowlLayout.PreviewHeight);
        Assert.Equal(8f, UixMixingBowlLayout.PreviewGap);
        Assert.Equal(10f, UixMixingBowlLayout.MachineRowGap);
        Assert.Equal(12f, UixMixingBowlLayout.ProgressGap);
    }

    [Fact]
    public void Compute_ExactNumbers()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        Assert.Equal(326f, g.Width);
        Assert.Equal(218f, g.Height);
        Assert.Equal(new UixRect(10f, 32f, 303f, 56f), g.Preview);
        Assert.Equal(new UixRect(10f, 96f, 306f, 51f), g.IngredientSlots);
        Assert.Equal(new UixRect(61f, 157f, 51f, 51f), g.PotSlot);
        Assert.Equal(new UixRect(214f, 157f, 51f, 51f), g.OutputSlot);
        Assert.Equal(new UixRect(121f, 171f, 81f, 20f), g.Progress);
    }

    [Fact]
    public void Compute_Deterministic()
    {
        Assert.Equal(UixMixingBowlLayout.Compute(), UixMixingBowlLayout.Compute());
    }

    [Fact]
    public void Compute_WholeUnitEdges()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        foreach (UixRect r in new[] { g.Preview, g.IngredientSlots, g.PotSlot, g.OutputSlot, g.Progress })
        {
            Assert.Equal(MathF.Floor(r.X), r.X);
            Assert.Equal(MathF.Floor(r.Y), r.Y);
            Assert.Equal(MathF.Floor(r.Width), r.Width);
            Assert.Equal(MathF.Floor(r.Height), r.Height);
        }
        Assert.Equal(MathF.Floor(g.Width), g.Width);
        Assert.Equal(MathF.Floor(g.Height), g.Height);
    }

    [Fact]
    public void Compute_FollowsTheMachineFrame()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        const float pad = UixMachineDialogLayout.Padding;
        const float pitch = UixMachineDialogLayout.Pitch;
        Assert.Equal(pad + UixMachineDialogLayout.ContentTop, g.Preview.Y);
        Assert.Equal(pad, g.Preview.X);
        Assert.Equal(pad, g.IngredientSlots.X);
        Assert.Equal(UixMixingBowlLayout.IngredientColumns * pitch, g.IngredientSlots.Width);
        Assert.Equal(g.IngredientSlots.Width + 2 * pad, g.Width);
        Assert.Equal(g.OutputSlot.Bottom + pad, g.Height);
        Assert.Equal(g.Preview.Bottom + UixMixingBowlLayout.PreviewGap, g.IngredientSlots.Y);
        Assert.Equal(g.IngredientSlots.Bottom + UixMixingBowlLayout.MachineRowGap, g.PotSlot.Y);
        Assert.Equal(g.PotSlot.Y, g.OutputSlot.Y);
        // Pot under ingredient column 1, output under column 4.
        Assert.Equal(g.IngredientSlots.X + UixMixingBowlLayout.PotColumn * pitch, g.PotSlot.X);
        Assert.Equal(g.IngredientSlots.X + UixMixingBowlLayout.OutputColumn * pitch, g.OutputSlot.X);
    }

    [Fact]
    public void Compute_PreviewEndsAtTheLastSlotFrame()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        // The last ingredient slot's 48 px frame ends at X + 5 * 51 + 48; the trailing 3 px slot padding stays outside the well.
        float lastSlotRight = g.IngredientSlots.X + 5 * UixMachineDialogLayout.Pitch + UixMachineDialogLayout.SlotSize;
        Assert.Equal(lastSlotRight, g.Preview.Right);
        Assert.Equal(g.IngredientSlots.Right - (UixMachineDialogLayout.Pitch - UixMachineDialogLayout.SlotSize), g.Preview.Right);
    }

    [Fact]
    public void Compute_ArrowTwelveUnitsFromBothSlots_VerticallyCentred()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        Assert.Equal(12f, g.Progress.X - (g.PotSlot.X + UixMachineDialogLayout.SlotSize));
        Assert.Equal(12f, g.OutputSlot.X - g.Progress.Right);
        Assert.Equal(UixMachineDialogLayout.ProgressHeight, g.Progress.Height);
        Assert.Equal(g.PotSlot.Y + UixPixel.CenterUnscaled(UixMachineDialogLayout.SlotSize, UixMachineDialogLayout.ProgressHeight), g.Progress.Y);
        Assert.True(g.Progress.Width > 0f);
    }

    [Fact]
    public void Compute_NoOverlaps_AllInsideTheDialog()
    {
        UixMixingBowlGeometry g = UixMixingBowlLayout.Compute();
        var dialog = new UixRect(0f, 0f, g.Width, g.Height);
        foreach (UixRect r in new[] { g.Preview, g.IngredientSlots, g.PotSlot, g.OutputSlot, g.Progress })
        {
            Assert.True(dialog.Contains(r), $"{r} in {dialog}");
        }
        Assert.True(g.Preview.Bottom <= g.IngredientSlots.Y);
        Assert.True(g.IngredientSlots.Bottom <= g.PotSlot.Y);
        Assert.True(g.PotSlot.Right <= g.Progress.X);
        Assert.True(g.Progress.Right <= g.OutputSlot.X);
    }
}

public class UixMixingBowlCompatTests
{
    private const string Locked = "(Locked) ";
    private const string Template = UixMixingBowlCompat.RecipeErrorFallback;

    private static UixRecipePreviewContent Parse(string? text) => UixMixingBowlCompat.ParsePreview(text, Locked, Template);

    [Fact]
    public void Constants()
    {
        Assert.Equal("aculinaryartillery", UixMixingBowlCompat.ModId);
        Assert.Equal("2.0.0-dev.33", UixMixingBowlCompat.BuiltAgainstVersion);
        Assert.Equal("ACulinaryArtillery.GuiDialogBlockEntityMixingBowl", UixMixingBowlCompat.DialogTypeName);
        Assert.Equal("SetupDialog", UixMixingBowlCompat.SetupMethodName);
        Assert.Equal("inputGrindTime", UixMixingBowlCompat.GrindTimeFieldName);
        Assert.Equal("maxGrindTime", UixMixingBowlCompat.MaxGrindTimeFieldName);
        Assert.Equal("SendInvPacket", UixMixingBowlCompat.SendPacketMethodName);
        Assert.Equal("outputText", UixMixingBowlCompat.OutputTextKey);
        Assert.Equal("symbolDrawer", UixMixingBowlCompat.SymbolDrawerKey);
        Assert.Equal("inputSlot", UixMixingBowlCompat.InputSlotKey);
        Assert.Equal("outputslot", UixMixingBowlCompat.OutputSlotKey);
        Assert.Equal("ingredSlots", UixMixingBowlCompat.IngredientSlotsKey);
        Assert.Equal(0, UixMixingBowlCompat.PotSlotId);
        Assert.Equal(1, UixMixingBowlCompat.OutputSlotId);
        Assert.Equal(2, UixMixingBowlCompat.FirstIngredientSlotId);
        Assert.Equal(6, UixMixingBowlCompat.IngredientSlotCount);
        Assert.Equal("aculinaryartillery:(Locked) ", UixMixingBowlCompat.LockedLangKey);
        Assert.Equal("mealcreation-recipeerror", UixMixingBowlCompat.RecipeErrorLangKey);
        Assert.Equal("The item ratios are wrong for {0}", UixMixingBowlCompat.RecipeErrorFallback);
    }

    // ---------- IngredientSlotIds ----------

    [Fact]
    public void IngredientSlotIds_TwoToSeven_FreshArray()
    {
        Assert.Equal(new[] { 2, 3, 4, 5, 6, 7 }, UixMixingBowlCompat.IngredientSlotIds());
        int[] a = UixMixingBowlCompat.IngredientSlotIds();
        a[0] = 99;
        Assert.Equal(2, UixMixingBowlCompat.IngredientSlotIds()[0]);
        Assert.DoesNotContain(UixMixingBowlCompat.PotSlotId, UixMixingBowlCompat.IngredientSlotIds());
        Assert.DoesNotContain(UixMixingBowlCompat.OutputSlotId, UixMixingBowlCompat.IngredientSlotIds());
    }

    // ---------- MissingMemberMessage ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingMemberMessage_NoVersion_UnknownVersion(string? version)
    {
        string m = UixMixingBowlCompat.MissingMemberMessage("SetupDialog", version);
        Assert.Contains("(unknown version)", m);
        Assert.Contains("SetupDialog", m);
        Assert.Contains("2.0.0-dev.33", m);
        Assert.StartsWith("[BetterUIX] A Culinary Artillery", m);
    }

    [Fact]
    public void MissingMemberMessage_WithVersion_NamesBothVersions()
    {
        string m = UixMixingBowlCompat.MissingMemberMessage("maxGrindTime", "2.0.0-dev.40");
        Assert.Contains("2.0.0-dev.40", m);
        Assert.Contains("2.0.0-dev.33", m);
        Assert.Contains("maxGrindTime", m);
        Assert.DoesNotContain("(unknown version)", m);
        Assert.Contains("keeping A Culinary Artillery's own mixing bowl dialog", m);
    }

    // ---------- ParsePreview ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t ")]
    public void ParsePreview_NoText_EmptyUnlocked(string? text)
    {
        Assert.Equal(UixRecipePreviewContent.Empty, Parse(text));
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Empty, false, ""), Parse(text));
    }

    [Theory]
    [InlineData("(Locked) ")]
    [InlineData("(Locked)")]
    [InlineData("  (Locked)   ")]
    public void ParsePreview_LockMarkerAlone_EmptyLocked(string text)
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Empty, true, ""), Parse(text));
    }

    [Theory]
    [InlineData("(Locked) Will create 4 servings of dough")]
    [InlineData("(Locked)Will create 4 servings of dough")]
    [InlineData("  (Locked)   Will create 4 servings of dough  ")]
    public void ParsePreview_LockedRecipe_MarkerStripped(string text)
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, true, "Will create 4 servings of dough"), Parse(text));
    }

    [Theory]
    [InlineData("(Locked) ")]
    [InlineData("(Locked)")]
    [InlineData("  (Locked)  ")]
    public void ParsePreview_PrefixWithOrWithoutTrailingSpace_Matches(string prefix)
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, true, "Bread"),
            UixMixingBowlCompat.ParsePreview("(Locked) Bread", prefix, Template));
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, true, "Bread"),
            UixMixingBowlCompat.ParsePreview("(Locked)Bread", prefix, Template));
    }

    [Fact]
    public void ParsePreview_Recipe_Unlocked_Trimmed()
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, false, "Will create 4 servings of dough"),
            Parse("  Will create 4 servings of dough \n"));
    }

    [Fact]
    public void ParsePreview_ErrorTemplateMatch_Error()
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Error, false, "The item ratios are wrong for Dough"),
            Parse("The item ratios are wrong for Dough"));
    }

    [Fact]
    public void ParsePreview_LockedError_ErrorLocked()
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Error, true, "The item ratios are wrong for Dough"),
            Parse("(Locked) The item ratios are wrong for Dough"));
    }

    [Theory]
    [InlineData("The item ratios are wrong for")]
    [InlineData("The item ratios are wrong for ")]
    public void ParsePreview_OnlyTheErrorHead_NotAnError(string text)
    {
        UixRecipePreviewContent c = Parse(text);
        Assert.Equal(UixRecipePreviewKind.Recipe, c.Kind);
        Assert.Equal("The item ratios are wrong for", c.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParsePreview_NoPrefix_LockCheckDisabled(string? prefix)
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, false, "(Locked) Bread"),
            UixMixingBowlCompat.ParsePreview("(Locked) Bread", prefix, Template));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ParsePreview_NoTemplate_ErrorCheckDisabled(string? template)
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Recipe, false, "The item ratios are wrong for Dough"),
            UixMixingBowlCompat.ParsePreview("The item ratios are wrong for Dough", Locked, template));
    }

    [Theory]
    [InlineData("Bread (Locked) ")]          // not at the start
    [InlineData("(locked) Bread")]           // ordinal: case matters
    public void ParsePreview_MarkerNotLeading_NotLocked(string text)
    {
        UixRecipePreviewContent c = Parse(text);
        Assert.False(c.Locked);
        Assert.Equal(text.Trim(), c.Text);
    }

    [Fact]
    public void ParsePreview_LocalisedPrefixAndTemplate()
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Error, true, "Les proportions sont fausses pour Pâte"),
            UixMixingBowlCompat.ParsePreview("(Verrouillé) Les proportions sont fausses pour Pâte", "(Verrouillé) ",
                "Les proportions sont fausses pour {0}"));
    }

    // ---------- MatchesTemplate ----------

    [Theory]
    [InlineData("Wrong for Dough", "Wrong for {0}", true)]           // head only
    [InlineData("Wrong for", "Wrong for {0}", false)]
    [InlineData("Dough is wrong", "{0} is wrong", true)]             // tail only
    [InlineData("is wrong", "{0} is wrong", false)]
    [InlineData("A x B", "A {0} B", true)]                           // head and tail
    [InlineData("A B", "A {0} B", false)]                            // shorter than head + tail: they would overlap
    [InlineData("A x C", "A {0} B", false)]
    [InlineData("Exact", "Exact", true)]                             // no placeholder: equality (trimmed)
    [InlineData("  Exact ", " Exact", true)]
    [InlineData("Exact!", "Exact", false)]
    [InlineData("exact", "Exact", false)]                            // ordinal
    [InlineData("anything", "{0}", false)]                           // only the placeholder matches nothing
    [InlineData("anything", "  {0}  ", false)]
    [InlineData("", "Wrong for {0}", false)]
    [InlineData(null, "Wrong for {0}", false)]
    [InlineData("   ", "Wrong for {0}", false)]
    [InlineData("Wrong for Dough", null, false)]
    [InlineData("Wrong for Dough", "", false)]
    [InlineData("Wrong for Dough", "   ", false)]
    [InlineData("  Wrong for Dough  ", "Wrong for {0}", true)]        // text trimmed
    public void MatchesTemplate(string? text, string? template, bool expected)
    {
        Assert.Equal(expected, UixMixingBowlCompat.MatchesTemplate(text, template));
    }
}
