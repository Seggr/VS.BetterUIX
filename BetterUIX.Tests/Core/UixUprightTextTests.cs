using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Tests.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>The decision "draw this italic text upright" from what the two faces can draw: <see cref="UixGlyphCheck.NeedsUpright"/>.</summary>
public class UixNeedsUprightTests
{
    private const string Arabic = "\u0645\u0631\u062D\u0628\u0627";

    private static Func<char, bool> Has(string characters) => c => c < 0x80 || characters.Contains(c);

    [Fact]
    public void ItalicLacksTheScript_UprightHasIt_True()
    {
        Assert.True(UixGlyphCheck.NeedsUpright(Arabic, Has(""), Has(Arabic)));
        Assert.True(UixGlyphCheck.NeedsUpright("Vintage Story " + Arabic, Has(""), Has(Arabic)));
    }

    /// <summary>One missing character is enough: it would be a box in the middle of the text.</summary>
    [Fact]
    public void ItalicLacksOneCharacter_True() => Assert.True(UixGlyphCheck.NeedsUpright(Arabic, Has(Arabic[1..]), Has(Arabic)));

    [Theory]
    [InlineData(Arabic)]
    [InlineData("Dobr\u00FD den")]
    [InlineData("\u0414\u043E\u0431\u0440\u043E")]
    public void BothHaveIt_StaysItalic(string text) => Assert.False(UixGlyphCheck.NeedsUpright(text, _ => true, _ => true));

    /// <summary>Upright would show the same boxes.</summary>
    [Fact]
    public void BothLackIt_StaysItalic() => Assert.False(UixGlyphCheck.NeedsUpright(Arabic, Has(""), Has("")));

    [Fact]
    public void ItalicHasMore_StaysItalic() => Assert.False(UixGlyphCheck.NeedsUpright(Arabic, Has(Arabic), Has("")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\u00A0\u200F")]
    [InlineData("\uD83D\uDE00")]
    [InlineData("\uD83D")]
    public void NothingToAskAbout_StaysItalic(string? text) => Assert.False(UixGlyphCheck.NeedsUpright(text, _ => false, _ => true));

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixGlyphCheck.NeedsUpright("a", null!, _ => true));
        Assert.Throws<ArgumentNullException>(() => UixGlyphCheck.NeedsUpright("a", _ => true, null!));
    }
}

/// <summary>
/// <see cref="UixUprightText"/> on real faces in the game's Cairo. The system's <c>sans-serif</c> (Arial) has Arabic in its upright and bold
/// cuts and none in its italic and bold italic ones.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixUprightTextTests : IDisposable
{
    private const string Family = "sans-serif";
    private const string Arabic = "\u0645\u0631\u062D\u0628\u0627 \u0628\u0643";
    private readonly bool savedActive = UixArabicDrawing.IsActive;
    private readonly string savedLocale = Lang.CurrentLocale;
    private readonly float savedScale = RuntimeEnv.GUIScale;

    /// <summary>At GUI scale 0, which another test may leave, a font has size 0 and Cairo fails.</summary>
    public UixUprightTextTests() => RuntimeEnv.GUIScale = 1f;

    public void Dispose()
    {
        RuntimeEnv.GUIScale = savedScale;
        UixArabicDrawing.IsActive = savedActive;
        SetLocale(savedLocale);
    }

    private static void SetLocale(string locale)
        => typeof(Lang).GetProperty(nameof(Lang.CurrentLocale), BindingFlags.Static | BindingFlags.Public)!.SetValue(null, locale);

    private static CairoFont Font(FontSlant slant, FontWeight weight)
        => new CairoFont(18, Family, new[] { 1.0, 1.0, 1.0, 1.0 }).WithSlant(slant).WithWeight(weight);

    private static nint HandleOf(Context ctx)
    {
        using FontFace face = ctx.GetContextFontFace();
        return face.Handle;
    }

    /// <summary>What the patched <c>CairoFont.SetupContext</c> does.</summary>
    private static void Setup(CairoFont font, Context ctx)
    {
        font.SetupContext(ctx);
        UixUprightText.Selected(ctx, font.Fontname, font.Slant, font.FontWeight);
    }

    private static void OnContext(Action<Context> test)
    {
        CrashReproHost.EnsureNativeCairo();
        using var surface = new ImageSurface(Format.Argb32, 4, 4);
        using var ctx = new Context(surface);
        test(ctx);
        // The next test's contexts start unknown.
        UixUprightText.Selected(ctx, Family, FontSlant.Normal, FontWeight.Normal);
    }

    [GameInstalledFact]
    public void ArabicItalicAndBoldItalic_DrawnAndMeasuredUpright_ThenItalicAgain() => OnContext(ctx =>
    {
        foreach (FontWeight weight in new[] { FontWeight.Normal, FontWeight.Bold })
        {
            Setup(Font(FontSlant.Normal, weight), ctx);
            using FontFace upright = ctx.GetContextFontFace();
            double width = ctx.TextExtents(Arabic).XAdvance;
            Assert.True(width > 0);
            Setup(Font(FontSlant.Italic, weight), ctx);
            nint italic = HandleOf(ctx);
            Assert.NotEqual(upright.Handle, italic);

            FontFace? before = UixUprightText.Use(ctx, Arabic);
            Assert.NotNull(before);
            Assert.Equal(upright.Handle, HandleOf(ctx));
            Assert.Equal(width, ctx.TextExtents(Arabic).XAdvance);
            UixUprightText.Restore(ctx, before);
            Assert.Equal(italic, HandleOf(ctx));
        }
    });

    [GameInstalledFact]
    public void LatinCyrillicAndPunctuation_KeepTheirItalics() => OnContext(ctx =>
    {
        foreach (FontWeight weight in new[] { FontWeight.Normal, FontWeight.Bold })
        {
            Setup(Font(FontSlant.Italic, weight), ctx);
            foreach (string? text in new[]
                { null, "", "Vintage Story", "\u201CDobr\u00FD\u2026\u201D \u2013", "\u0414\u043E\u0431\u0440\u043E", "Ti\u1EBFng Vi\u1EC7t" })
            {
                Assert.Null(UixUprightText.Use(ctx, text));
            }
        }
    });

    [GameInstalledFact]
    public void UprightText_LeftAlone() => OnContext(ctx =>
    {
        Setup(Font(FontSlant.Normal, FontWeight.Normal), ctx);
        Assert.Null(UixUprightText.Use(ctx, Arabic));
        UixUprightText.Restore(ctx, null);
    });

    /// <summary>A face selected without <c>SetupContext</c> since (a restored context) is not replaced by the last font's upright cut.</summary>
    [GameInstalledFact]
    public void AnotherFaceSinceSelected_LeftAlone() => OnContext(ctx =>
    {
        Setup(Font(FontSlant.Italic, FontWeight.Normal), ctx);
        ctx.SelectFontFace("Times New Roman", FontSlant.Normal, FontWeight.Normal);
        nint handle = HandleOf(ctx);
        Assert.Null(UixUprightText.Use(ctx, Arabic));
        Assert.Equal(handle, HandleOf(ctx));
    });

    /// <summary>The game measures on one context and draws on another; each keeps its own font.</summary>
    [GameInstalledFact]
    public void MeasuringAndDrawingContexts_AreKeptApart() => OnContext(ctx =>
    {
        Context measuring = CairoFont.FontMeasuringContext;
        Setup(Font(FontSlant.Italic, FontWeight.Normal), ctx);
        Setup(Font(FontSlant.Normal, FontWeight.Normal), measuring);
        Assert.Null(UixUprightText.Use(measuring, Arabic));
        FontFace? before = UixUprightText.Use(ctx, Arabic);
        Assert.NotNull(before);
        UixUprightText.Restore(ctx, before);
    });

    /// <summary>With italic text set up, the joined letters are the upright cut's: the italic one has none, so letters would stay apart.</summary>
    [GameInstalledFact]
    public void ArabicDrawing_JoinsLettersOfItalicText() => OnContext(ctx =>
    {
        UixArabicDrawing.IsActive = true;
        SetLocale("ar");
        Setup(Font(FontSlant.Normal, FontWeight.Normal), ctx);
        string upright = UixArabicDrawing.OnDraw(ctx, Arabic);
        Assert.NotEqual(Arabic, upright);
        Setup(Font(FontSlant.Italic, FontWeight.Normal), ctx);
        Assert.Equal(upright, UixArabicDrawing.OnDraw(ctx, Arabic));
    });

    /// <summary>
    /// The fonts of the other languages that are on this machine: their italics have the script (Windows slants the upright cut), so they stay.
    /// </summary>
    [GameInstalledFact]
    public void ChineseJapaneseKoreanThai_WindowsFonts_KeepTheirItalics() => OnContext(ctx =>
    {
        var fonts = new Dictionary<string, string>
        {
            ["Microsoft YaHei Light"] = "\u7B80\u4F53\u4E2D\u6587",
            ["Microsoft JhengHei UI Light"] = "\u7E41\u9AD4\u4E2D\u6587",
            ["Malgun Gothic"] = "\uD55C\uAD6D\uC5B4",
            ["Leelawadee UI"] = "\u0E44\u0E17\u0E22",
        };
        foreach ((string family, string text) in fonts)
        {
            foreach (FontWeight weight in new[] { FontWeight.Normal, FontWeight.Bold })
            {
                CairoFont font = new CairoFont(18, family, new[] { 1.0, 1.0, 1.0, 1.0 }).WithSlant(FontSlant.Italic).WithWeight(weight);
                Setup(font, ctx);
                Assert.Null(UixUprightText.Use(ctx, text));
            }
        }
    });
}
