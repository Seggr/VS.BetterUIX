using System;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The pure rules of the UI font weight picker (<see cref="UixUiFontWeights"/>): option order, name parsing, the weight-to-face table,
/// the bold mapping, the medium role, the Cairo face remap (each role shifted exactly once), the required families, the typography
/// helpers and the "keep vanilla's font" language check.
/// </summary>
public class UixUiFontWeightsTests
{
    private const string Family = UixUiFontWeights.FamilyName;

    private static UixToyFace Face(string family, bool bold = false, bool italic = false) => new(family, bold, italic);

    // ---------- Constants and order ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("Alegreya Sans", Family);
        Assert.Equal("sans-serif", UixUiFontWeights.VanillaDefaultFontName);
        Assert.Equal(UixUiFontWeight.Regular, UixUiFontWeights.Default);
        Assert.Equal(Family, new UixTypography().FontFamily);
    }

    [Fact]
    public void All_LightestFirst_EveryWeightOnce()
    {
        Assert.Equal(new[]
        {
            UixUiFontWeight.Thin, UixUiFontWeight.Light, UixUiFontWeight.Regular, UixUiFontWeight.Medium, UixUiFontWeight.Bold,
            UixUiFontWeight.ExtraBold, UixUiFontWeight.Black,
        }, UixUiFontWeights.All);
        Assert.Equal(Enum.GetValues<UixUiFontWeight>().OrderBy(w => w), UixUiFontWeights.All.OrderBy(w => w));
    }

    [Fact]
    public void All_IsReadOnly()
    {
        Assert.Throws<NotSupportedException>(() => ((System.Collections.Generic.IList<UixUiFontWeight>)UixUiFontWeights.All)[0] = UixUiFontWeight.Black);
    }

    // ---------- Name / TryParse ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Thin")]
    [InlineData(UixUiFontWeight.Light, "Light")]
    [InlineData(UixUiFontWeight.Regular, "Regular")]
    [InlineData(UixUiFontWeight.Medium, "Medium")]
    [InlineData(UixUiFontWeight.Bold, "Bold")]
    [InlineData(UixUiFontWeight.ExtraBold, "ExtraBold")]
    [InlineData(UixUiFontWeight.Black, "Black")]
    public void Name_EachWeight(UixUiFontWeight weight, string expected)
    {
        Assert.Equal(expected, UixUiFontWeights.Name(weight));
    }

    [Fact]
    public void Name_Undefined_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixUiFontWeights.Name((UixUiFontWeight)99));
    }

    [Fact]
    public void TryParse_RoundTripsEveryName()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            Assert.True(UixUiFontWeights.TryParse(UixUiFontWeights.Name(weight), out UixUiFontWeight parsed));
            Assert.Equal(weight, parsed);
        }
    }

    [Theory]
    [InlineData("thin", UixUiFontWeight.Thin)]
    [InlineData("LIGHT", UixUiFontWeight.Light)]
    [InlineData("rEgUlAr", UixUiFontWeight.Regular)]
    [InlineData("  Medium  ", UixUiFontWeight.Medium)]
    [InlineData("\tbold\n", UixUiFontWeight.Bold)]
    [InlineData("extrabold", UixUiFontWeight.ExtraBold)]
    [InlineData("extra bold", UixUiFontWeight.ExtraBold)]
    [InlineData("Extra-Bold", UixUiFontWeight.ExtraBold)]
    [InlineData("EXTRA_BOLD", UixUiFontWeight.ExtraBold)]
    [InlineData("Extra - _ Bold", UixUiFontWeight.ExtraBold)]
    [InlineData("b-l_a c-k", UixUiFontWeight.Black)]
    [InlineData("-Thin_", UixUiFontWeight.Thin)]
    public void TryParse_CaseInsensitive_IgnoresSeparators(string text, UixUiFontWeight expected)
    {
        Assert.True(UixUiFontWeights.TryParse(text, out UixUiFontWeight weight));
        Assert.Equal(expected, weight);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("2")]
    [InlineData("100")]
    [InlineData("400")]
    [InlineData("700")]
    [InlineData("Normal")]
    [InlineData("Heavy")]
    [InlineData("SemiBold")]
    [InlineData("Bolder")]
    [InlineData("Extra.Bold")]
    [InlineData("Regular Italic")]
    [InlineData("-")]
    public void TryParse_Rejects_AndOutputsDefault(string? text)
    {
        Assert.False(UixUiFontWeights.TryParse(text, out UixUiFontWeight weight));
        Assert.Equal(UixUiFontWeights.Default, weight);
    }

    // ---------- FaceOf / FamilyOf ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans Thin", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans Light", false)]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans", false)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans", true)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void FaceOf_FamilyOf_Table(UixUiFontWeight weight, string family, bool bold)
    {
        Assert.Equal(Face(family, bold, false), UixUiFontWeights.FaceOf(weight, false));
        Assert.Equal(Face(family, bold, true), UixUiFontWeights.FaceOf(weight, true));
        Assert.Equal(family, UixUiFontWeights.FamilyOf(weight));
    }

    [Fact]
    public void FamilyOf_IsAlwaysALegacyFamily()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            Assert.Contains(UixUiFontWeights.FamilyOf(weight), UixUiFontWeights.LegacyFamilies);
        }
    }

    // ---------- PreviewFaceOf (the Font weight picker's per-option face) ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans Thin", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans Light", false)]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans", false)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans", true)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void PreviewFaceOf_Table(UixUiFontWeight weight, string family, bool bold)
    {
        UixToyFace preview = UixUiFontWeights.PreviewFaceOf(weight);
        Assert.Equal(Face(family, bold, false), preview);
        Assert.Equal(UixUiFontWeights.FaceOf(weight, false), preview);
    }

    [Fact]
    public void PreviewFaceOf_Medium_IsMediumFamilyName()
    {
        UixToyFace preview = UixUiFontWeights.PreviewFaceOf(UixUiFontWeight.Medium);
        Assert.Equal(UixUiFontWeights.MediumFamilyName, preview.Family);
        Assert.False(preview.Bold);
    }

    [Fact]
    public void PreviewFaceOf_EveryWeight_UprightBundledAndDistinct()
    {
        var faces = UixUiFontWeights.All.Select(UixUiFontWeights.PreviewFaceOf).ToList();
        foreach (UixToyFace face in faces)
        {
            Assert.False(face.Italic, face.ToString());
            Assert.True(UixUiFontWeights.IsBundledFamily(face.Family), face.ToString());
        }
        Assert.Equal(UixUiFontWeights.All.Count, faces.Distinct().Count());
    }

    // ---------- BoldWeightOf / BoldFaceOf ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, UixUiFontWeight.Regular)]
    [InlineData(UixUiFontWeight.Light, UixUiFontWeight.Medium)]
    [InlineData(UixUiFontWeight.Regular, UixUiFontWeight.Bold)]
    [InlineData(UixUiFontWeight.Medium, UixUiFontWeight.ExtraBold)]
    [InlineData(UixUiFontWeight.Bold, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.ExtraBold, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.Black, UixUiFontWeight.Black)]
    public void BoldWeightOf_Table(UixUiFontWeight baseWeight, UixUiFontWeight expected)
    {
        Assert.Equal(expected, UixUiFontWeights.BoldWeightOf(baseWeight));
    }

    [Fact]
    public void BoldWeightOf_NeverLighter()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            Assert.True(UixUiFontWeights.BoldWeightOf(weight) >= weight);
        }
    }

    [Fact]
    public void BoldWeightOf_Undefined_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixUiFontWeights.BoldWeightOf((UixUiFontWeight)(-1)));
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans", true)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void BoldFaceOf_Table_CarriesItalic(UixUiFontWeight baseWeight, string family, bool bold)
    {
        Assert.Equal(Face(family, bold, false), UixUiFontWeights.BoldFaceOf(baseWeight, false));
        Assert.Equal(Face(family, bold, true), UixUiFontWeights.BoldFaceOf(baseWeight, true));
    }

    // ---------- LegacyFamilies / IsBundledFamily ----------

    [Fact]
    public void LegacyFamilies_SixNames()
    {
        Assert.Equal(new[]
        {
            "Alegreya Sans", "Alegreya Sans Thin", "Alegreya Sans Light", "Alegreya Sans Medium", "Alegreya Sans ExtraBold",
            "Alegreya Sans Black",
        }, UixUiFontWeights.LegacyFamilies);
    }

    [Theory]
    [InlineData("Alegreya Sans")]
    [InlineData("alegreya sans")]
    [InlineData("  Alegreya Sans  ")]
    [InlineData("Alegreya Sans Thin")]
    [InlineData("ALEGREYA SANS LIGHT")]
    [InlineData("Alegreya Sans Medium")]
    [InlineData("alegreya sans extrabold")]
    [InlineData("Alegreya Sans Black")]
    public void IsBundledFamily_True(string family)
    {
        Assert.True(UixUiFontWeights.IsBundledFamily(family));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Lora")]
    [InlineData("sans-serif")]
    [InlineData("Malgun Gothic")]
    [InlineData("Alegreya")]
    [InlineData("Alegreya Sans Bold")]
    [InlineData("Alegreya Sans Regular")]
    [InlineData("Alegreya Sans Extra Bold")]
    [InlineData("Alegreya Sans SC")]
    [InlineData("AlegreyaSans")]
    public void IsBundledFamily_False(string? family)
    {
        Assert.False(UixUiFontWeights.IsBundledFamily(family));
    }

    // ---------- Remap ----------

    [Theory]
    [InlineData("Lora")]
    [InlineData("sans-serif")]
    [InlineData("Malgun Gothic")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Alegreya Sans Bold")]
    public void Remap_NonBundledFamily_Null_ForEveryChoice(string? family)
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            foreach (bool baseItalic in new[] { false, true })
            {
                foreach (bool bold in new[] { false, true })
                {
                    foreach (bool italic in new[] { false, true })
                    {
                        Assert.Null(UixUiFontWeights.Remap(family, bold, italic, weight, baseItalic));
                    }
                }
            }
        }
    }

    [Fact]
    public void Remap_RegularUpright_AlwaysNull()
    {
        foreach (string family in UixUiFontWeights.LegacyFamilies)
        {
            foreach (bool bold in new[] { false, true })
            {
                foreach (bool italic in new[] { false, true })
                {
                    Assert.Null(UixUiFontWeights.Remap(family, bold, italic, UixUiFontWeight.Regular, false));
                }
            }
        }
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin)]
    [InlineData(UixUiFontWeight.Light)]
    [InlineData(UixUiFontWeight.Medium)]
    [InlineData(UixUiFontWeight.ExtraBold)]
    [InlineData(UixUiFontWeight.Black)]
    public void Remap_BodyFamily_Normal_ToBaseFace(UixUiFontWeight weight)
    {
        Assert.Equal(UixUiFontWeights.FaceOf(weight, false), UixUiFontWeights.Remap(Family, false, false, weight, false));
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void Remap_BodyFamily_Bold_ToMappedBoldFace(UixUiFontWeight weight, string family, bool bold)
    {
        Assert.Equal(Face(family, bold, false), UixUiFontWeights.Remap(Family, true, false, weight, false));
    }

    [Fact]
    public void Remap_BoldBase_NormalText_SelectsBoldMember()
    {
        Assert.Equal(Face(Family, true, false), UixUiFontWeights.Remap(Family, false, false, UixUiFontWeight.Bold, false));
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin)]
    [InlineData(UixUiFontWeight.Light)]
    [InlineData(UixUiFontWeight.ExtraBold)]
    [InlineData(UixUiFontWeight.Black)]
    public void Remap_BaseWeightsOwnFamily_IsExplicitCut_NotBodyText(UixUiFontWeight weight)
    {
        // The theme keeps the role names, so a per-weight family only arrives when something asks for that cut by name:
        // it keeps its weight under every base (and its bold flag), it is not treated as body text.
        string own = UixUiFontWeights.FamilyOf(weight);
        Assert.Null(UixUiFontWeights.Remap(own, false, false, weight, false));
        Assert.Null(UixUiFontWeights.Remap(own, true, false, weight, false));
        foreach (UixUiFontWeight baseWeight in UixUiFontWeights.All.Where(w => w != UixUiFontWeight.Regular))
        {
            UixToyFace normal = UixUiFontWeights.Remap(own, false, false, baseWeight, false) ?? Face(own);
            Assert.Equal(Face(own), normal);
            UixToyFace bold = UixUiFontWeights.Remap(own, true, false, baseWeight, false) ?? Face(own, true);
            Assert.Equal(Face(own, true), bold);
        }
    }

    [Fact]
    public void Remap_MediumFamily_IsTheMediumRole_NotItsOwnCut()
    {
        // "Alegreya Sans Medium" is MediumFamilyName: under a Medium base it draws one step heavier (the Bold cut), not as Medium.
        Assert.Equal(UixUiFontWeights.MediumFamilyName, UixUiFontWeights.FamilyOf(UixUiFontWeight.Medium));
        Assert.Equal(Face(Family, true, false),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, false, false, UixUiFontWeight.Medium, false));
    }

    [Fact]
    public void Remap_BaseWeightsOwnFamily_Normal_NoChange_Null()
    {
        Assert.Null(UixUiFontWeights.Remap("Alegreya Sans Light", false, false, UixUiFontWeight.Light, false));
    }

    [Fact]
    public void Remap_OtherCut_KeepsWeight_NoChange_Null()
    {
        // A cut asked for by name (not a role) stays that cut under another base.
        Assert.Null(UixUiFontWeights.Remap("Alegreya Sans Light", false, false, UixUiFontWeight.Black, false));
        Assert.Null(UixUiFontWeights.Remap("Alegreya Sans Black", true, true, UixUiFontWeight.Thin, false));
    }

    [Fact]
    public void Remap_OtherCut_KeepsWeight_OnlyItalicApplied()
    {
        Assert.Equal(Face("Alegreya Sans Light", false, true),
            UixUiFontWeights.Remap("Alegreya Sans Light", false, false, UixUiFontWeight.Black, true));
        Assert.Equal(Face("Alegreya Sans ExtraBold", true, true),
            UixUiFontWeights.Remap("Alegreya Sans ExtraBold", true, false, UixUiFontWeight.Thin, true));
        // Regular base + italic: an explicit cut only gets the slant.
        Assert.Equal(Face("Alegreya Sans Thin", false, true),
            UixUiFontWeights.Remap("Alegreya Sans Thin", false, false, UixUiFontWeight.Regular, true));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void Remap_Italic_IsRequestedOrBase(bool requested, bool baseItalic, bool expected)
    {
        UixToyFace? face = UixUiFontWeights.Remap(Family, false, requested, UixUiFontWeight.Light, baseItalic);
        Assert.Equal(Face("Alegreya Sans Light", false, expected), face);
        UixToyFace? bold = UixUiFontWeights.Remap(Family, true, requested, UixUiFontWeight.Light, baseItalic);
        Assert.Equal(Face("Alegreya Sans Medium", false, expected), bold);
    }

    [Fact]
    public void Remap_RegularItalicBase_BodyText()
    {
        Assert.Equal(Face(Family, false, true), UixUiFontWeights.Remap(Family, false, false, UixUiFontWeight.Regular, true));
        Assert.Equal(Face(Family, true, true), UixUiFontWeights.Remap(Family, true, false, UixUiFontWeight.Regular, true));
        // Already italic: nothing changes.
        Assert.Null(UixUiFontWeights.Remap(Family, false, true, UixUiFontWeight.Regular, true));
        Assert.Null(UixUiFontWeights.Remap(Family, true, true, UixUiFontWeight.Regular, true));
    }

    [Fact]
    public void Remap_AlreadyTarget_Null()
    {
        // The face asked for is already the remap target: nothing to change.
        Assert.Null(UixUiFontWeights.Remap("Alegreya Sans Thin", false, true, UixUiFontWeight.Thin, true));
        Assert.Null(UixUiFontWeights.Remap("Alegreya Sans Black", false, false, UixUiFontWeight.Black, false));
    }

    [Theory]
    [InlineData("alegreya sans")]
    [InlineData("ALEGREYA SANS")]
    [InlineData("  Alegreya Sans ")]
    public void Remap_BodyFamily_CaseInsensitive_CanonicalTarget(string family)
    {
        Assert.Equal(Face("Alegreya Sans Light", false, false), UixUiFontWeights.Remap(family, false, false, UixUiFontWeight.Light, false));
        Assert.Equal(Face("Alegreya Sans Medium", false, false), UixUiFontWeights.Remap(family, true, false, UixUiFontWeight.Light, false));
    }

    [Fact]
    public void Remap_OtherCut_CaseInsensitiveMatch_KeepsCallersTrimmedName()
    {
        Assert.Equal(Face("alegreya sans light", false, true),
            UixUiFontWeights.Remap("alegreya sans light", false, false, UixUiFontWeight.Medium, true));
        Assert.Equal(Face("ALEGREYA SANS BLACK", false, true),
            UixUiFontWeights.Remap("  ALEGREYA SANS BLACK  ", false, false, UixUiFontWeight.Thin, true));
    }

    [Theory]
    [InlineData("alegreya sans medium")]
    [InlineData("ALEGREYA SANS MEDIUM")]
    [InlineData("  Alegreya Sans Medium ")]
    public void Remap_MediumRole_CaseInsensitive_CanonicalTarget(string family)
    {
        Assert.Equal(Face("Alegreya Sans", false, false), UixUiFontWeights.Remap(family, false, false, UixUiFontWeight.Light, false));
        Assert.Equal(Face("Alegreya Sans", true, false), UixUiFontWeights.Remap(family, true, false, UixUiFontWeight.Light, false));
    }

    [Fact]
    public void Remap_BaseWeightsOwnFamily_OtherCasing_Matched_KeepsCut()
    {
        // A per-weight family in other casing is still recognised as bundled, and as an explicit cut it keeps its weight.
        Assert.Null(UixUiFontWeights.Remap("alegreya sans light", true, false, UixUiFontWeight.Light, false));
        Assert.Equal(Face("alegreya sans light", true, true),
            UixUiFontWeights.Remap("alegreya sans light", true, false, UixUiFontWeight.Light, true));
    }

    // ---------- Medium role (exactly one shift) ----------

    [Fact]
    public void Remap_MediumRole_LightBase_RegularCut()
    {
        Assert.Equal(Face("Alegreya Sans", false, false),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, false, false, UixUiFontWeight.Light, false));
    }

    [Fact]
    public void Remap_MediumRole_MediumBase_BoldMember_MediumBoldIsBlack()
    {
        Assert.Equal(Face("Alegreya Sans", true, false),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, false, false, UixUiFontWeight.Medium, false));
        UixToyFace? bold = UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, true, false, UixUiFontWeight.Medium, false);
        Assert.Equal(Face("Alegreya Sans Black", false, false), bold);
        Assert.NotEqual("Alegreya Sans ExtraBold", bold!.Value.Family);
    }

    [Fact]
    public void Remap_MediumRole_RegularItalicBase()
    {
        // Normal: the Medium Italic cut (the input asks for upright, so the slant is the change).
        Assert.Equal(Face("Alegreya Sans Medium", false, true),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, false, false, UixUiFontWeight.Regular, true));
        // Already italic: the target is the input.
        Assert.Null(UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, false, true, UixUiFontWeight.Regular, true));
        // Bold: ExtraBold Italic.
        Assert.Equal(Face("Alegreya Sans ExtraBold", false, true),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, true, false, UixUiFontWeight.Regular, true));
        Assert.Equal(Face("Alegreya Sans ExtraBold", false, true),
            UixUiFontWeights.Remap(UixUiFontWeights.MediumFamilyName, true, true, UixUiFontWeight.Regular, true));
    }

    [Fact]
    public void Remap_RegularUpright_BothRoles_Null()
    {
        foreach (string role in new[] { Family, UixUiFontWeights.MediumFamilyName })
        {
            foreach (bool bold in new[] { false, true })
            {
                foreach (bool italic in new[] { false, true })
                {
                    Assert.Null(UixUiFontWeights.Remap(role, bold, italic, UixUiFontWeight.Regular, false));
                }
            }
        }
    }

    [Fact]
    public void Remap_BothRoles_ShiftedExactlyOnce_ForEveryBaseAndItalic()
    {
        string medium = UixUiFontWeights.MediumFamilyName;
        foreach (UixUiFontWeight baseWeight in UixUiFontWeights.All)
        {
            foreach (bool baseItalic in new[] { false, true })
            {
                bool isDefault = baseWeight == UixUiFontWeight.Regular && !baseItalic;
                foreach (bool italic in new[] { false, true })
                {
                    bool slant = italic || baseItalic;
                    // Body role: FaceOf / BoldFaceOf of the base.
                    AssertRoleFace(Family, false, italic, baseWeight, baseItalic,
                        isDefault ? Face(Family, false, italic) : UixUiFontWeights.FaceOf(baseWeight, slant));
                    AssertRoleFace(Family, true, italic, baseWeight, baseItalic,
                        isDefault ? Face(Family, true, italic) : UixUiFontWeights.BoldFaceOf(baseWeight, slant));
                    // Medium role: MediumFaceOf / MediumBoldFaceOf of the base - one step, never two.
                    AssertRoleFace(medium, false, italic, baseWeight, baseItalic,
                        isDefault ? Face(medium, false, italic) : UixUiFontWeights.MediumFaceOf(baseWeight, slant));
                    AssertRoleFace(medium, true, italic, baseWeight, baseItalic,
                        isDefault ? Face(medium, true, italic) : UixUiFontWeights.MediumBoldFaceOf(baseWeight, slant));
                    if (!isDefault)
                    {
                        UixUiFontWeight once = UixUiFontWeights.MediumWeightOf(baseWeight);
                        UixUiFontWeight twice = UixUiFontWeights.MediumWeightOf(once);
                        UixToyFace actual = UixUiFontWeights.Remap(medium, false, italic, baseWeight, baseItalic) ?? Face(medium, false, italic);
                        Assert.Equal(once, WeightOf(actual));
                        if (twice != once)
                        {
                            Assert.NotEqual(twice, WeightOf(actual));
                        }
                    }
                }
            }
        }
    }

    private static void AssertRoleFace(string role, bool bold, bool italic, UixUiFontWeight baseWeight, bool baseItalic, UixToyFace expected)
    {
        UixToyFace actual = UixUiFontWeights.Remap(role, bold, italic, baseWeight, baseItalic) ?? Face(role, bold, italic);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Remap_EveryResult_Bundled_NeverLighterThanRolesUnboldedFace()
    {
        foreach (string family in UixUiFontWeights.LegacyFamilies)
        {
            foreach (UixUiFontWeight baseWeight in UixUiFontWeights.All)
            {
                foreach (bool baseItalic in new[] { false, true })
                {
                    foreach (bool bold in new[] { false, true })
                    {
                        foreach (bool italic in new[] { false, true })
                        {
                            UixToyFace face = UixUiFontWeights.Remap(family, bold, italic, baseWeight, baseItalic) ?? Face(family, bold, italic);
                            string context = $"{family} bold={bold} italic={italic} base={baseWeight} baseItalic={baseItalic} -> {face}";
                            Assert.True(UixUiFontWeights.IsBundledFamily(face.Family), context);
                            // The role's unbolded face: the body / medium face of the base, or the requested cut itself.
                            UixToyFace unbolded = (baseWeight == UixUiFontWeight.Regular && !baseItalic)
                                ? Face(family, false, italic)
                                : family == Family ? UixUiFontWeights.FaceOf(baseWeight, false)
                                : family == UixUiFontWeights.MediumFamilyName ? UixUiFontWeights.MediumFaceOf(baseWeight, false)
                                : Face(family);
                            Assert.True(WeightOf(face) >= WeightOf(unbolded), context + " is lighter than " + unbolded);
                        }
                    }
                }
            }
        }
    }

    /// <summary>The real cut a face draws: the bold member of "Alegreya Sans" is Bold; any other bold flag is synthetic and ignored.</summary>
    private static UixUiFontWeight WeightOf(UixToyFace face)
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            if (UixUiFontWeights.FaceOf(weight, false).Family == face.Family
                && (face.Family != Family || (weight == UixUiFontWeight.Bold) == face.Bold))
            {
                return weight;
            }
        }
        throw new InvalidOperationException("Not a bundled face: " + face);
    }

    // ---------- MediumWeightOf / MediumFaceOf ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, UixUiFontWeight.Light)]
    [InlineData(UixUiFontWeight.Light, UixUiFontWeight.Regular)]
    [InlineData(UixUiFontWeight.Regular, UixUiFontWeight.Medium)]
    [InlineData(UixUiFontWeight.Medium, UixUiFontWeight.Bold)]
    [InlineData(UixUiFontWeight.Bold, UixUiFontWeight.ExtraBold)]
    [InlineData(UixUiFontWeight.ExtraBold, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.Black, UixUiFontWeight.Black)]
    public void MediumWeightOf_Table(UixUiFontWeight baseWeight, UixUiFontWeight expected)
    {
        Assert.Equal(expected, UixUiFontWeights.MediumWeightOf(baseWeight));
    }

    [Fact]
    public void MediumWeightOf_Undefined_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixUiFontWeights.MediumWeightOf((UixUiFontWeight)99));
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans Light", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans", false)]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans", true)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void MediumFaceOf_Table_CarriesItalic(UixUiFontWeight baseWeight, string family, bool bold)
    {
        Assert.Equal(Face(family, bold, false), UixUiFontWeights.MediumFaceOf(baseWeight, false));
        Assert.Equal(Face(family, bold, true), UixUiFontWeights.MediumFaceOf(baseWeight, true));
    }

    // ---------- MediumBoldWeightOf / MediumBoldFaceOf ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, UixUiFontWeight.Medium)]
    [InlineData(UixUiFontWeight.Light, UixUiFontWeight.Bold)]
    [InlineData(UixUiFontWeight.Regular, UixUiFontWeight.ExtraBold)]
    [InlineData(UixUiFontWeight.Medium, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.Bold, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.ExtraBold, UixUiFontWeight.Black)]
    [InlineData(UixUiFontWeight.Black, UixUiFontWeight.Black)]
    public void MediumBoldWeightOf_Table(UixUiFontWeight baseWeight, UixUiFontWeight expected)
    {
        Assert.Equal(expected, UixUiFontWeights.MediumBoldWeightOf(baseWeight));
        Assert.Equal(UixUiFontWeights.BoldWeightOf(UixUiFontWeights.MediumWeightOf(baseWeight)), UixUiFontWeights.MediumBoldWeightOf(baseWeight));
    }

    [Fact]
    public void MediumBoldWeightOf_NeverLighterThanMedium_HeavierUnlessBlack()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            UixUiFontWeight medium = UixUiFontWeights.MediumWeightOf(weight);
            UixUiFontWeight mediumBold = UixUiFontWeights.MediumBoldWeightOf(weight);
            Assert.True(mediumBold >= medium);
            Assert.True(mediumBold > medium || mediumBold == UixUiFontWeight.Black);
        }
    }

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans Medium", false)]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans", true)]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans ExtraBold", false)]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans Black", false)]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black", false)]
    public void MediumBoldFaceOf_Table_CarriesItalic(UixUiFontWeight baseWeight, string family, bool bold)
    {
        Assert.Equal(Face(family, bold, false), UixUiFontWeights.MediumBoldFaceOf(baseWeight, false));
        Assert.Equal(Face(family, bold, true), UixUiFontWeights.MediumBoldFaceOf(baseWeight, true));
    }

    // ---------- RequiredFamilies ----------

    [Theory]
    [InlineData(UixUiFontWeight.Thin, "Alegreya Sans Thin|Alegreya Sans|Alegreya Sans Light|Alegreya Sans Medium")]
    [InlineData(UixUiFontWeight.Light, "Alegreya Sans Light|Alegreya Sans Medium|Alegreya Sans")]
    [InlineData(UixUiFontWeight.Regular, "Alegreya Sans|Alegreya Sans Medium|Alegreya Sans ExtraBold")]
    [InlineData(UixUiFontWeight.Medium, "Alegreya Sans Medium|Alegreya Sans ExtraBold|Alegreya Sans|Alegreya Sans Black")]
    [InlineData(UixUiFontWeight.Bold, "Alegreya Sans|Alegreya Sans Black|Alegreya Sans ExtraBold")]
    [InlineData(UixUiFontWeight.ExtraBold, "Alegreya Sans ExtraBold|Alegreya Sans Black")]
    [InlineData(UixUiFontWeight.Black, "Alegreya Sans Black")]
    public void RequiredFamilies_Table_InRoleOrder(UixUiFontWeight weight, string expected)
    {
        Assert.Equal(expected.Split('|'), UixUiFontWeights.RequiredFamilies(weight));
    }

    [Fact]
    public void RequiredFamilies_Distinct_Bundled_CoverEveryRoleFace()
    {
        foreach (UixUiFontWeight weight in UixUiFontWeights.All)
        {
            var families = UixUiFontWeights.RequiredFamilies(weight);
            Assert.Equal(families.Count, families.Distinct(StringComparer.Ordinal).Count());
            Assert.All(families, f => Assert.Contains(f, UixUiFontWeights.LegacyFamilies));
            Assert.Contains(UixUiFontWeights.FaceOf(weight, false).Family, families);
            Assert.Contains(UixUiFontWeights.BoldFaceOf(weight, false).Family, families);
            Assert.Contains(UixUiFontWeights.MediumFaceOf(weight, false).Family, families);
            Assert.Contains(UixUiFontWeights.MediumBoldFaceOf(weight, false).Family, families);
        }
    }

    // ---------- AppliesTo ----------

    [Theory]
    [InlineData("Alegreya Sans")]
    [InlineData("alegreya sans")]
    [InlineData("ALEGREYA SANS")]
    [InlineData("  Alegreya Sans  ")]
    public void AppliesTo_AlegreyaSansRole_True(string family)
    {
        Assert.True(UixUiFontWeights.AppliesTo(new UixTypography { FontFamily = family }));
    }

    [Fact]
    public void AppliesTo_DefaultTypography_True()
    {
        Assert.True(UixUiFontWeights.AppliesTo(new UixTypography()));
    }

    [Theory]
    [InlineData("Lora")]
    [InlineData("sans-serif")]
    [InlineData("Malgun Gothic")]
    [InlineData("Alegreya Sans Light")]
    [InlineData("Alegreya Sans Medium")]
    [InlineData("Alegreya")]
    [InlineData("")]
    [InlineData("   ")]
    public void AppliesTo_OtherOrWeightedFamily_False(string family)
    {
        Assert.False(UixUiFontWeights.AppliesTo(new UixTypography { FontFamily = family }));
    }

    [Fact]
    public void AppliesTo_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixUiFontWeights.AppliesTo(null!));
    }

    [Fact]
    public void Remap_ResultIsAlwaysABundledFace()
    {
        foreach (string family in UixUiFontWeights.LegacyFamilies)
        {
            foreach (UixUiFontWeight weight in UixUiFontWeights.All)
            {
                foreach (bool flag in new[] { false, true })
                {
                    UixToyFace? face = UixUiFontWeights.Remap(family, flag, !flag, weight, flag);
                    if (face is not null)
                    {
                        Assert.True(UixUiFontWeights.IsBundledFamily(face.Value.Family));
                    }
                }
            }
        }
    }

    // ---------- WithVanillaFonts ----------

    [Fact]
    public void WithVanillaFonts_SetsFonts_ClearsMedium()
    {
        var typography = new UixTypography();
        UixTypography result = UixUiFontWeights.WithVanillaFonts(typography, "Malgun Gothic", "Malgun Gothic Bold");
        Assert.Equal("Malgun Gothic", result.FontFamily);
        Assert.Equal("Malgun Gothic Bold", result.DecorativeFontFamily);
        Assert.Equal("", result.MediumFontFamily);
        Assert.Equal(typography.Sizes, result.Sizes);
        Assert.Equal(typography.LineHeight, result.LineHeight);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "  ")]
    public void WithVanillaFonts_BlankFonts_KeepFamilies_StillClearMedium(string? standard, string? decorative)
    {
        var typography = new UixTypography();
        UixTypography result = UixUiFontWeights.WithVanillaFonts(typography, standard, decorative);
        Assert.Equal(typography.FontFamily, result.FontFamily);
        Assert.Equal(typography.DecorativeFontFamily, result.DecorativeFontFamily);
        Assert.Equal("", result.MediumFontFamily);
    }

    [Fact]
    public void WithVanillaFonts_NoChange_SameInstance()
    {
        var typography = new UixTypography { FontFamily = "sans-serif", DecorativeFontFamily = "Lora", MediumFontFamily = "" };
        Assert.Same(typography, UixUiFontWeights.WithVanillaFonts(typography, "sans-serif", "Lora"));
        Assert.Same(typography, UixUiFontWeights.WithVanillaFonts(typography, null, null));
    }

    [Fact]
    public void WithVanillaFonts_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixUiFontWeights.WithVanillaFonts(null!, "a", "b"));
    }

    // ---------- Languages / KeepsVanillaFont ----------

    [Theory]
    [InlineData("zh")]
    [InlineData("zh-cn")]
    [InlineData("zh-tw")]
    [InlineData("ZH-CN")]
    [InlineData("ja")]
    [InlineData("JA")]
    [InlineData("ko")]
    [InlineData("th")]
    [InlineData("ar")]
    [InlineData(" ja ")]
    public void IsVanillaScriptLanguage_True(string language)
    {
        Assert.True(UixUiFontWeights.IsVanillaScriptLanguage(language));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("ru")]
    [InlineData("de")]
    [InlineData("pt-br")]
    [InlineData("zh_cn")]
    [InlineData("zhx")]
    [InlineData("jap")]
    [InlineData("ja-jp")]
    [InlineData("kor")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void IsVanillaScriptLanguage_False(string? language)
    {
        Assert.False(UixUiFontWeights.IsVanillaScriptLanguage(language));
    }

    [Theory]
    [InlineData("zh-cn")]
    [InlineData("ja")]
    [InlineData("ko")]
    [InlineData("th")]
    [InlineData("ar")]
    public void KeepsVanillaFont_ScriptLanguage_True_EvenWithDefaultFonts(string language)
    {
        Assert.True(UixUiFontWeights.KeepsVanillaFont(language, "sans-serif", "sans-serif"));
    }

    [Theory]
    [InlineData("en", "sans-serif", "sans-serif")]
    [InlineData("ru", "sans-serif", "sans-serif")]
    [InlineData("en", "SANS-SERIF", " sans-serif ")]
    [InlineData("en", null, null)]
    [InlineData("en", "", "  ")]
    [InlineData(null, "sans-serif", "sans-serif")]
    public void KeepsVanillaFont_DefaultFonts_False(string? language, string? standard, string? configured)
    {
        Assert.False(UixUiFontWeights.KeepsVanillaFont(language, standard, configured));
    }

    [Theory]
    [InlineData("en", "Malgun Gothic", "sans-serif")]
    [InlineData("en", "sans-serif", "Noto Sans")]
    [InlineData("de", "Comic Sans", "Comic Sans")]
    [InlineData("en", "serif", null)]
    public void KeepsVanillaFont_EitherFontNotDefault_True(string language, string? standard, string? configured)
    {
        Assert.True(UixUiFontWeights.KeepsVanillaFont(language, standard, configured));
    }
}
