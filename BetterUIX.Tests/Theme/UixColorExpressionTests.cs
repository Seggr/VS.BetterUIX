using System;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixColorExpressionTests
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    private static UixTheme WithPrimary(string hex)
        => Dark with { Colors = Dark.Colors with { Primary = UixColor.FromHex(hex) } };

    // ---------- Literals ----------

    [Theory]
    [InlineData("#fff", "#ffffff")]
    [InlineData("#FFF", "#ffffff")]
    [InlineData("#1234", "#11223344")]
    [InlineData("#6366F1", "#6366f1")]
    [InlineData("#6366f180", "#6366f180")]
    [InlineData("  #000000  ", "#000000")]
    public void Parse_Hex_IsCanonicalLowercaseLiteral(string text, string canonical)
    {
        UixColorExpression e = UixColorExpression.Parse(text);
        Assert.Equal(canonical, e.Text);
        Assert.Equal(canonical, e.ToString());
        Assert.True(e.IsLiteral);
        Assert.Equal(UixColor.FromHex(canonical), e.Resolve(Dark));
    }

    [Theory]
    [InlineData("transparent")]
    [InlineData("TRANSPARENT")]
    [InlineData(" Transparent ")]
    public void Parse_Transparent_IsLiteral(string text)
    {
        UixColorExpression e = UixColorExpression.Parse(text);
        Assert.Equal(UixColorExpression.TransparentKeyword, e.Text);
        Assert.True(e.IsLiteral);
        Assert.Equal(UixColor.Transparent, e.Resolve(Dark));
    }

    [Fact]
    public void Literal_WritesToHexAndResolvesToIt()
    {
        UixColorExpression e = UixColorExpression.Literal(UixColor.FromHex("#12345678"));
        Assert.Equal("#12345678", e.Text);
        Assert.True(e.IsLiteral);
        Assert.Equal(UixColor.FromHex("#12345678"), e.Resolve(Dark));
        Assert.Equal(e, UixColorExpression.Parse("#12345678"));
    }

    // ---------- Tokens ----------

    [Fact]
    public void TokenNames_AreKebabCaseInDeclarationOrder()
    {
        string[] expected =
        {
            "background", "surface", "surface-raised", "primary", "on-primary", "secondary", "on-secondary",
            "danger", "on-danger", "success", "warning", "border", "text", "text-muted", "focus-ring", "overlay", "shadow",
        };
        Assert.Equal(expected, UixColorExpression.TokenNames.ToArray());
    }

    [Theory]
    [InlineData("primary")]
    [InlineData("PRIMARY")]
    [InlineData("Primary")]
    public void Parse_Token_IsCaseInsensitiveAndCanonicalLowercase(string text)
    {
        UixColorExpression e = UixColorExpression.Parse(text);
        Assert.Equal("primary", e.Text);
        Assert.False(e.IsLiteral);
        Assert.Equal(Dark.Colors.Primary, e.Resolve(Dark));
    }

    [Fact]
    public void Parse_EveryTokenName_ResolvesToMatchingThemeColour()
    {
        UixColorTokens c = Dark.Colors;
        var expected = new (string Name, UixColor Color)[]
        {
            ("background", c.Background), ("surface", c.Surface), ("surface-raised", c.SurfaceRaised),
            ("primary", c.Primary), ("on-primary", c.OnPrimary), ("secondary", c.Secondary),
            ("on-secondary", c.OnSecondary), ("danger", c.Danger), ("on-danger", c.OnDanger), ("success", c.Success),
            ("warning", c.Warning), ("border", c.Border), ("text", c.Text), ("text-muted", c.TextMuted),
            ("focus-ring", c.FocusRing), ("overlay", c.Overlay), ("shadow", c.Shadow),
        };
        foreach ((string name, UixColor color) in expected)
        {
            Assert.Equal(color, UixColorExpression.Parse(name).Resolve(Dark));
            Assert.Equal(color, UixColorExpression.Parse(name).Resolve(c));
        }
    }

    [Fact]
    public void Token_FollowsTheTheme()
    {
        UixColorExpression e = UixColorExpression.Parse("primary");
        Assert.Equal(UixColor.FromHex("#ff0000"), e.Resolve(WithPrimary("#ff0000")));
        Assert.Equal(UixColor.FromHex("#00ff00"), e.Resolve(WithPrimary("#00ff00")));
    }

    [Fact]
    public void TokenFactory_AcceptsTokensOnly()
    {
        Assert.Equal("on-primary", UixColorExpression.Token("On-Primary").Text);
        Assert.Throws<ArgumentException>(() => UixColorExpression.Token("bogus"));
        Assert.Throws<ArgumentException>(() => UixColorExpression.Token("#fff"));
        Assert.Throws<ArgumentException>(() => UixColorExpression.Token("transparent"));
        Assert.Throws<ArgumentException>(() => UixColorExpression.Token("lighten(primary, 0.1)"));
        Assert.Throws<ArgumentException>(() => UixColorExpression.Token(""));
    }

    // ---------- Functions ----------

    [Fact]
    public void FunctionArity_ListsTheFiveFunctions()
    {
        Assert.Equal(5, UixColorExpression.FunctionArity.Count);
        Assert.Equal(2, UixColorExpression.FunctionArity["lighten"]);
        Assert.Equal(2, UixColorExpression.FunctionArity["darken"]);
        Assert.Equal(2, UixColorExpression.FunctionArity["alpha"]);
        Assert.Equal(2, UixColorExpression.FunctionArity["multiply-alpha"]);
        Assert.Equal(3, UixColorExpression.FunctionArity["mix"]);
    }

    [Fact]
    public void Functions_CallTheMatchingUixColorMethods()
    {
        UixColorTokens c = Dark.Colors;
        Assert.Equal(c.Primary.Lighten(0.1f), UixColorExpression.Parse("lighten(primary, 0.1)").Resolve(Dark));
        Assert.Equal(c.Primary.Darken(0.25f), UixColorExpression.Parse("darken(primary, 0.25)").Resolve(Dark));
        Assert.Equal(c.Primary.WithAlpha(0.5f), UixColorExpression.Parse("alpha(primary, 0.5)").Resolve(Dark));
        Assert.Equal(c.Overlay.MultiplyAlpha(0.5f), UixColorExpression.Parse("multiply-alpha(overlay, 0.5)").Resolve(Dark));
        Assert.Equal(c.Primary.Mix(c.Danger, 0.25f), UixColorExpression.Parse("mix(primary, danger, 0.25)").Resolve(Dark));
    }

    [Fact]
    public void Functions_Nest()
    {
        UixColorTokens c = Dark.Colors;
        UixColorExpression e = UixColorExpression.Parse("alpha(mix(lighten(primary, 0.1), #000, 0.5), 0.75)");
        Assert.Equal("alpha(mix(lighten(primary, 0.1), #000000, 0.5), 0.75)", e.Text);
        Assert.Equal(c.Primary.Lighten(0.1f).Mix(UixColor.Black, 0.5f).WithAlpha(0.75f), e.Resolve(Dark));
    }

    [Theory]
    [InlineData("LIGHTEN( Primary ,0.1 )", "lighten(primary, 0.1)")]
    [InlineData("Mix(primary,#FFF,0.5)", "mix(primary, #ffffff, 0.5)")]
    [InlineData("multiply-alpha(surface,  .5)", "multiply-alpha(surface, 0.5)")]
    [InlineData("darken(primary, 1)", "darken(primary, 1)")]
    [InlineData("alpha(primary, 0.125)", "alpha(primary, 0.125)")]
    public void Functions_CanonicalTextIsLowercaseWithCommaSpace(string text, string canonical)
    {
        UixColorExpression e = UixColorExpression.Parse(text);
        Assert.Equal(canonical, e.Text);
        Assert.Equal(e, UixColorExpression.Parse(canonical));
        Assert.Equal(e.GetHashCode(), UixColorExpression.Parse(canonical).GetHashCode());
    }

    [Theory]
    [InlineData("lighten(primary, 0.1)")]
    [InlineData("mix(primary, danger, 0.333)")]
    [InlineData("alpha(#ff000080, 0.3)")]
    [InlineData("darken(primary, 0.07)")]
    public void CanonicalText_RoundTripsExactly(string canonical)
    {
        UixColorExpression e = UixColorExpression.Parse(canonical);
        Assert.Equal(canonical, e.Text);
        UixColorExpression again = UixColorExpression.Parse(e.Text);
        Assert.Equal(e.Text, again.Text);
        Assert.Equal(e.Resolve(Dark), again.Resolve(Dark));
    }

    // ---------- Number text (plain decimal, never exponent form) ----------

    [Theory]
    [InlineData("lighten(primary, 1e-5)", "lighten(primary, 0.00001)")]
    [InlineData("lighten(primary, 1E-05)", "lighten(primary, 0.00001)")]
    [InlineData("darken(primary, 1e-7)", "darken(primary, 0.0000001)")]
    [InlineData("alpha(#fff, 0.080)", "alpha(#ffffff, 0.08)")]
    [InlineData("alpha(primary, 1.50)", "alpha(primary, 1.5)")]
    [InlineData("lighten(primary, 1.0)", "lighten(primary, 1)")]
    [InlineData("lighten(primary, 5e-1)", "lighten(primary, 0.5)")]
    [InlineData("mix(primary, danger, -0)", "mix(primary, danger, 0)")]
    [InlineData("mix(primary, danger, -0.0)", "mix(primary, danger, 0)")]
    [InlineData("mix(primary, danger, +0.25)", "mix(primary, danger, 0.25)")]
    [InlineData("lighten(primary, 1e20)", "lighten(primary, 100000000000000000000)")]
    public void Functions_NumberIsCanonicalPlainDecimal(string text, string canonical)
    {
        UixColorExpression e = UixColorExpression.Parse(text);
        Assert.Equal(canonical, e.Text);
        Assert.DoesNotContain("e-", e.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("e+", e.Text, StringComparison.OrdinalIgnoreCase);
        UixColorExpression again = UixColorExpression.Parse(e.Text);
        Assert.Equal(e.Text, again.Text); // idempotent
        Assert.Equal(e, again);
        Assert.Equal(e.Resolve(Dark), again.Resolve(Dark));
    }

    [Theory]
    [InlineData("lighten(primary, 1e-5)")]
    [InlineData("alpha(mix(lighten(primary, 1e-6), #000, 2.50e-1), 0.750)")]
    [InlineData("multiply-alpha(overlay, 1E+1)")]
    [InlineData("mix(primary, danger, 0.1)")]
    public void Functions_CanonicalTextIsIdempotentAndExponentFree(string text)
    {
        string first = UixColorExpression.Parse(text).Text;
        Assert.DoesNotContain('E', first);
        Assert.DoesNotContain("e-", first);
        Assert.DoesNotContain("e+", first);
        Assert.Equal(first, UixColorExpression.Parse(first).Text);
    }

    [Theory]
    [InlineData("lighten(#fff, 0.1)", true)]
    [InlineData("mix(#fff, transparent, 0.5)", true)]
    [InlineData("alpha(transparent, 1)", true)]
    [InlineData("mix(#fff, primary, 0.5)", false)]
    [InlineData("darken(primary, 0.1)", false)]
    public void IsLiteral_TrueOnlyWithoutTokens(string text, bool literal)
    {
        Assert.Equal(literal, UixColorExpression.Parse(text).IsLiteral);
    }

    [Fact]
    public void LiteralFunction_IsIndependentOfTheme()
    {
        UixColorExpression e = UixColorExpression.Parse("lighten(#000, 0.5)");
        Assert.Equal(e.Resolve(WithPrimary("#ff0000")), e.Resolve(WithPrimary("#00ff00")));
        Assert.Equal(UixColor.Black.Lighten(0.5f), e.Resolve(Dark));
    }

    // ---------- Errors ----------

    [Theory]
    [InlineData("fff")]                          // missing '#'
    [InlineData("6366f1")]                       // missing '#'
    [InlineData("#12345")]                       // bad hex length
    [InlineData("#ggg")]                         // not hex
    [InlineData("#")]
    [InlineData("bogus")]                        // unknown token
    [InlineData("on_primary")]                   // not kebab case
    [InlineData("brighten(primary, 0.1)")]       // unknown function
    [InlineData("lighten(primary)")]             // wrong arity
    [InlineData("lighten(primary, danger, 0.1)")]
    [InlineData("mix(primary, 0.5)")]
    [InlineData("mix(primary, danger)")]
    [InlineData("lighten(primary, x)")]          // not a number
    [InlineData("lighten(primary, 0.1")]         // missing ')'
    [InlineData("primary x")]                    // trailing text
    [InlineData("#fff)")]
    [InlineData("lighten(primary, 0.1) danger")]
    [InlineData("transparent(primary, 0.1)")]
    [InlineData("")]
    [InlineData("   ")]
    public void Invalid_TryParseFailsWithMessageAndParseThrowsFormatException(string text)
    {
        Assert.False(UixColorExpression.TryParse(text, out UixColorExpression? e, out string? error));
        Assert.Null(e);
        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.Throws<FormatException>(() => UixColorExpression.Parse(text));
    }

    [Fact]
    public void TryParse_Null_Fails()
    {
        Assert.False(UixColorExpression.TryParse(null, out UixColorExpression? e, out string? error));
        Assert.Null(e);
        Assert.NotNull(error);
    }

    [Fact]
    public void Errors_NameTheProblem()
    {
        UixColorExpression.TryParse("bogus", out _, out string? token);
        Assert.Contains("unknown colour token 'bogus'", token);
        UixColorExpression.TryParse("brighten(primary, 0.1)", out _, out string? fn);
        Assert.Contains("unknown colour function 'brighten'", fn);
        UixColorExpression.TryParse("primary x", out _, out string? trailing);
        Assert.Contains("unexpected text after the colour", trailing);
    }

    [Fact]
    public void Resolve_NullArguments_Throw()
    {
        UixColorExpression e = UixColorExpression.Parse("primary");
        Assert.Throws<ArgumentNullException>(() => e.Resolve((UixTheme)null!));
        Assert.Throws<ArgumentNullException>(() => e.Resolve((UixColorTokens)null!));
    }
}
