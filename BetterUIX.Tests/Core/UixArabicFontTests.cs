using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Tests.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// Where the language fonts and the Arabic drawing meet: button labels reach the drawing whole, and the joined letters are chosen for the
/// family the font rules give Arabic text. Changes <see cref="UixArabicDrawing.IsActive"/> and the loaded language, and restores both.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixArabicFontTests : IDisposable
{
    private readonly bool savedActive = UixArabicDrawing.IsActive;
    private readonly string savedLocale = Lang.CurrentLocale;

    public UixArabicFontTests() => SetLocale("ar");

    public void Dispose()
    {
        UixArabicDrawing.IsActive = savedActive;
        SetLocale(savedLocale);
    }

    private static void SetLocale(string locale)
        => typeof(Lang).GetProperty(nameof(Lang.CurrentLocale), BindingFlags.Static | BindingFlags.Public)!.SetValue(null, locale);

    private static List<string> ArabicTexts()
    {
        List<string> texts = UixArabicGameTextTests.Texts(UixArabicGameTextTests.OwnFile).Where(UixArabicText.Contains).ToList();
        Assert.True(texts.Count >= 100, $"Only {texts.Count} Arabic texts.");
        return texts;
    }

    /// <summary>A label cut into runs would be joined and ordered run by run.</summary>
    [Fact]
    public void OrnateButton_EveryOwnArabicText_OneRunAsWritten()
    {
        foreach (string text in ArabicTexts())
        {
            Assert.Equal(new[] { (text, false) }, UixOrnateButtonStyles.SmallCapsRuns(text));
            Assert.Equal(text, UixOrnateButtonStyles.LabelText(text));
        }
    }

    /// <summary>
    /// The family of the whole UI in Arabic and the one of a single Arabic text in another language are the same, and with that family on a
    /// real context the drawing finds a joined form for every letter and leaves the context's font alone.
    /// </summary>
    [GameInstalledFact]
    public void ChosenFamily_IsTheOneTheDrawingJoinsLettersFor()
    {
        UixLanguageFontPlan plan = UixLanguageFonts.Decide(new UixLanguageFontInputs { Language = "ar" }, _ => "not asked", _ => false, (_, _) => false);
        string? single = UixLanguageFonts.ForText(
            new UixTextFontInputs { Language = "ar", Text = UixArabicTextTests.Dar, UiFont = UixUiFontWeights.FamilyName },
            _ => "not asked", _ => false, (_, _) => false);
        Assert.NotNull(plan.Standard);
        Assert.Equal(plan.Standard, single);
        Assert.Equal(plan.Standard, plan.Decorative);

        CrashReproHost.EnsureNativeCairo();
        UixArabicDrawing.IsActive = true;
        HashSet<char> joining = UixArabicGameTextTests.LettersWithForms();
        using var surface = new ImageSurface(Format.Argb32, 4, 4);
        using var ctx = new Context(surface);
        foreach (FontWeight weight in new[] { FontWeight.Normal, FontWeight.Bold })
        {
            ctx.SelectFontFace(plan.Standard, FontSlant.Normal, weight);
            using FontFace before = ctx.GetContextFontFace();
            foreach (string text in ArabicTexts())
            {
                string shown = UixArabicDrawing.OnDraw(ctx, text);
                Assert.False(shown.Any(joining.Contains), $"{weight}: unjoined letters in \"{UixArabicTextTests.Hex(shown)}\"");
            }
            using FontFace after = ctx.GetContextFontFace();
            Assert.Equal(before.Handle, after.Handle);
        }
    }
}
