using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixRadiusRefTests
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    [Fact]
    public void FromPixels_ResolvesToPixels()
    {
        UixRadiusRef r = UixRadiusRef.FromPixels(7.5f);
        Assert.Null(r.Token);
        Assert.Equal(7.5f, r.Resolve(Dark));
        Assert.Equal("7.5", r.ToString());
    }

    [Theory]
    [InlineData(1e-5f, "0.00001")]
    [InlineData(1e-7f, "0.0000001")]
    [InlineData(1e20f, "100000000000000000000")]
    [InlineData(-0f, "0")]
    [InlineData(4f, "4")]
    public void FromPixels_ToString_IsPlainDecimal(float pixels, string expected)
    {
        Assert.Equal(expected, UixRadiusRef.FromPixels(pixels).ToString());
    }

    [Theory]
    [InlineData(UixRadius.None)]
    [InlineData(UixRadius.Sm)]
    [InlineData(UixRadius.Md)]
    [InlineData(UixRadius.Lg)]
    [InlineData(UixRadius.Full)]
    public void FromToken_ResolvesAgainstThemeRadii(UixRadius token)
    {
        UixRadiusRef r = UixRadiusRef.FromToken(token);
        Assert.Equal(token, r.Token);
        Assert.Equal(Dark.Radii.Get(token), r.Resolve(Dark));
        UixTheme other = Dark with { Radii = Dark.Radii with { Sm = 1, Md = 2, Lg = 3, Full = 4 } };
        Assert.Equal(other.Radii.Get(token), r.Resolve(other));
        Assert.Equal(UixRadiusRef.TokenName(token), r.ToString());
    }

    [Theory]
    [InlineData("none", UixRadius.None)]
    [InlineData("sm", UixRadius.Sm)]
    [InlineData("MD", UixRadius.Md)]
    [InlineData(" lg ", UixRadius.Lg)]
    [InlineData("Full", UixRadius.Full)]
    public void TryParseToken_IsCaseInsensitiveAndTrims(string name, UixRadius expected)
    {
        Assert.True(UixRadiusRef.TryParseToken(name, out UixRadius token));
        Assert.Equal(expected, token);
    }

    [Theory]
    [InlineData("huge")]
    [InlineData("")]
    [InlineData("4")]
    [InlineData(null)]
    public void TryParseToken_RejectsUnknown(string? name)
    {
        Assert.False(UixRadiusRef.TryParseToken(name, out _));
    }

    [Fact]
    public void TokenName_IsLowercaseEnumName()
    {
        Assert.Equal("none", UixRadiusRef.TokenName(UixRadius.None));
        Assert.Equal("md", UixRadiusRef.TokenName(UixRadius.Md));
        Assert.Equal("full", UixRadiusRef.TokenName(UixRadius.Full));
    }
}

public class UixVisualSpecTests
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    private static readonly UixVisual Sample = new UixVisual
    {
        FillFrom = UixColor.FromHex("#112233"),
        FillTo = UixColor.FromHex("#445566"),
        GradientAngle = 90f,
        BorderColor = UixColor.FromHex("#778899"),
        BorderWidth = 2f,
        TextColor = UixColor.FromHex("#aabbcc80"),
        Radius = 6f,
        Elevation = 1.5f,
        OffsetY = -1f,
        Opacity = 0.75f,
    };

    [Fact]
    public void Empty_IsEmptyAndKeepsEveryField()
    {
        Assert.True(UixVisualSpec.Empty.IsEmpty);
        Assert.True(new UixVisualSpec().IsEmpty);
        Assert.Equal(Sample, UixVisualSpec.Empty.ApplyTo(Sample, Dark));
    }

    [Fact]
    public void AnySetField_IsNotEmpty()
    {
        Assert.False(new UixVisualSpec { Opacity = 1f }.IsEmpty);
        Assert.False(new UixVisualSpec { Radius = UixRadiusRef.FromPixels(0) }.IsEmpty);
        Assert.False(new UixVisualSpec { TextColor = UixColorExpression.Parse("text") }.IsEmpty);
    }

    [Fact]
    public void ApplyTo_OverlaysOnlySetFields()
    {
        var spec = new UixVisualSpec
        {
            FillFrom = UixColorExpression.Parse("primary"),
            BorderWidth = 3f,
            Radius = UixRadiusRef.FromToken(UixRadius.Lg),
        };
        UixVisual v = spec.ApplyTo(Sample, Dark);
        Assert.Equal(Sample with { FillFrom = Dark.Colors.Primary, BorderWidth = 3f, Radius = Dark.Radii.Lg }, v);
    }

    [Fact]
    public void ApplyTo_ResolvesTokenColoursAgainstTheTheme()
    {
        var spec = new UixVisualSpec { TextColor = UixColorExpression.Parse("lighten(primary, 0.2)") };
        UixTheme red = Dark with { Colors = Dark.Colors with { Primary = UixColor.FromHex("#ff0000") } };
        Assert.Equal(UixColor.FromHex("#ff0000").Lighten(0.2f), spec.ApplyTo(Sample, red).TextColor);
        Assert.Equal(Dark.Colors.Primary.Lighten(0.2f), spec.ApplyTo(Sample, Dark).TextColor);
    }

    [Theory]
    [InlineData(-2f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(5f, 5f)]
    public void ApplyTo_ClampsBorderWidthToZero(float input, float expected)
    {
        Assert.Equal(expected, new UixVisualSpec { BorderWidth = input }.ApplyTo(Sample, Dark).BorderWidth);
    }

    [Theory]
    [InlineData(-5f, 0f)]
    [InlineData(12f, 12f)]
    public void ApplyTo_ClampsRadiusToZero(float input, float expected)
    {
        Assert.Equal(expected, new UixVisualSpec { Radius = UixRadiusRef.FromPixels(input) }.ApplyTo(Sample, Dark).Radius);
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(2.5f, 2.5f)]
    [InlineData(4f, 4f)]
    [InlineData(9f, 4f)]
    public void ApplyTo_ClampsElevationToMaxLevel(float input, float expected)
    {
        Assert.Equal(4, UixElevation.MaxLevel);
        Assert.Equal(expected, new UixVisualSpec { Elevation = input }.ApplyTo(Sample, Dark).Elevation);
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0.4f, 0.4f)]
    [InlineData(2f, 1f)]
    public void ApplyTo_ClampsOpacity(float input, float expected)
    {
        Assert.Equal(expected, new UixVisualSpec { Opacity = input }.ApplyTo(Sample, Dark).Opacity);
    }

    [Fact]
    public void ApplyTo_DoesNotClampOffsetOrAngle()
    {
        UixVisual v = new UixVisualSpec { OffsetY = -50f, GradientAngle = 720f }.ApplyTo(Sample, Dark);
        Assert.Equal(-50f, v.OffsetY);
        Assert.Equal(720f, v.GradientAngle);
    }

    [Fact]
    public void FromVisual_SetsEveryFieldAsLiteralsAndRoundTrips()
    {
        UixVisualSpec spec = UixVisualSpec.FromVisual(Sample);
        Assert.True(spec.FillFrom!.IsLiteral && spec.FillTo!.IsLiteral && spec.BorderColor!.IsLiteral && spec.TextColor!.IsLiteral);
        Assert.Equal("#112233", spec.FillFrom.Text);
        Assert.Equal("#aabbcc80", spec.TextColor.Text);
        Assert.Null(spec.Radius!.Value.Token);
        Assert.Equal(6f, spec.Radius.Value.Pixels);
        Assert.Equal(Sample, spec.ApplyTo(new UixVisual(), Dark));
    }

    [Fact]
    public void ApplyTo_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixVisualSpec.Empty.ApplyTo(Sample, null!));
    }
}

public class UixStyleDocumentTests
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Ctor_RejectsEmptyName(string? name)
    {
        Assert.Throws<ArgumentException>(() => new UixStyleDocument(name!));
    }

    [Fact]
    public void Ctor_TrimsName()
    {
        Assert.Equal("button.brand", new UixStyleDocument("  button.brand ").Name);
    }

    [Fact]
    public void Resolve_MissingStatesEqualNormal_WithoutBase()
    {
        var doc = new UixStyleDocument("x") { Normal = new UixVisualSpec { Opacity = 0.5f, BorderWidth = 2f } };
        UixStateStyles s = doc.Resolve(Dark);
        var expected = new UixVisual { Opacity = 0.5f, BorderWidth = 2f };
        Assert.Equal(expected, s.Normal);
        Assert.Equal(expected, s.Hover);
        Assert.Equal(expected, s.Active);
        Assert.Equal(expected, s.Disabled);
    }

    [Fact]
    public void Resolve_StateOverNormalOverBase()
    {
        var baseStyles = new UixStateStyles(
            new UixVisual { Opacity = 0.1f, OffsetY = 1f },
            new UixVisual { Opacity = 0.2f, OffsetY = 2f },
            new UixVisual { Opacity = 0.3f, OffsetY = 3f },
            new UixVisual { Opacity = 0.4f, OffsetY = 4f });
        var doc = new UixStyleDocument("x")
        {
            Normal = new UixVisualSpec { OffsetY = 10f, BorderWidth = 1f },
            Hover = new UixVisualSpec { BorderWidth = 5f },
            Disabled = new UixVisualSpec { Opacity = 0.9f },
        };

        UixStateStyles s = doc.Resolve(Dark, baseStyles);

        Assert.Equal(new UixVisual { Opacity = 0.1f, OffsetY = 10f, BorderWidth = 1f }, s.Normal);
        Assert.Equal(new UixVisual { Opacity = 0.2f, OffsetY = 10f, BorderWidth = 5f }, s.Hover);   // state > normal > base
        Assert.Equal(new UixVisual { Opacity = 0.3f, OffsetY = 10f, BorderWidth = 1f }, s.Active);  // missing state = normal over base
        Assert.Equal(new UixVisual { Opacity = 0.9f, OffsetY = 10f, BorderWidth = 1f }, s.Disabled);
    }

    [Fact]
    public void Get_PicksStateAndFocusedIsNormal()
    {
        var n = new UixVisualSpec { Opacity = 0.1f };
        var h = new UixVisualSpec { Opacity = 0.2f };
        var a = new UixVisualSpec { Opacity = 0.3f };
        var d = new UixVisualSpec { Opacity = 0.4f };
        var doc = new UixStyleDocument("x") { Normal = n, Hover = h, Active = a, Disabled = d };
        Assert.Same(n, doc.Get(UixInteractionState.Normal));
        Assert.Same(h, doc.Get(UixInteractionState.Hover));
        Assert.Same(a, doc.Get(UixInteractionState.Active));
        Assert.Same(d, doc.Get(UixInteractionState.Disabled));
        Assert.Same(n, doc.Get(UixInteractionState.Focused));
    }

    [Fact]
    public void FromStateStyles_HoldsLiteralsThatResolveBack()
    {
        UixStateStyles original = BetterUIX.Controls.Controls.UixButtonStyles.For(
            BetterUIX.Controls.Controls.UixButtonVariant.Primary, Dark);
        UixStyleDocument doc = UixStyleDocument.FromStateStyles("copy", original);
        Assert.Equal("copy", doc.Name);
        Assert.Null(doc.Base);
        Assert.True(doc.Hover.FillFrom!.IsLiteral);

        UixStateStyles resolved = doc.Resolve(Dark);
        foreach (UixInteractionState state in new[]
                 { UixInteractionState.Normal, UixInteractionState.Hover, UixInteractionState.Active, UixInteractionState.Disabled })
        {
            UixVisual o = original.Resolve(state);
            UixVisual r = resolved.Resolve(state);
            // Colours go through 8-bit hex literals: compare via ToHex.
            Assert.Equal(o.FillFrom.ToHex(), r.FillFrom.ToHex());
            Assert.Equal(o.FillTo.ToHex(), r.FillTo.ToHex());
            Assert.Equal(o.BorderColor.ToHex(), r.BorderColor.ToHex());
            Assert.Equal(o.TextColor.ToHex(), r.TextColor.ToHex());
            Assert.Equal(o.GradientAngle, r.GradientAngle);
            Assert.Equal(o.BorderWidth, r.BorderWidth);
            Assert.Equal(o.Radius, r.Radius);
            Assert.Equal(o.Elevation, r.Elevation);
            Assert.Equal(o.OffsetY, r.OffsetY);
            Assert.Equal(o.Opacity, r.Opacity);
        }
    }

    [Fact]
    public void Resolve_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixStyleDocument("x").Resolve(null!));
    }
}

public class UixVisualJsonTests
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    private const string FullDocument = """
        {
          // exporter output
          "format": "betteruix-style", "version": 1,
          "name": "button.brand",
          "base": "button.primary",
          "report": { "dropped": ["box-shadow"] },
          "source": ".brand { }",
          "states": {
            "normal": { "fill-from": "lighten(primary, 0.08)", "fill-to": "darken(primary, 0.06)", "gradient-angle": 180,
                        "border-color": "transparent", "border-width": 0, "text-color": "on-primary",
                        "radius": "md", "elevation": 1, "offset-y": 0, "opacity": 1, "unknown-field": 3 },
            "hover": { "fill": "lighten(primary, 0.16)", "elevation": 2, },
            "disabled": { "opacity": 0.5 },
          },
        }
        """;

    [Fact]
    public void Constants_MatchTheFormat()
    {
        Assert.Equal("betteruix-style", UixVisualJson.Format);
        Assert.Equal(1, UixVisualJson.Version);
        Assert.Equal(new[] { "normal", "hover", "active", "disabled" }, UixVisualJson.StateKeys);
        Assert.Equal(
            new[] { "fill-from", "fill-to", "gradient-angle", "border-color", "border-width", "text-color", "radius", "elevation", "offset-y", "opacity" },
            UixVisualJson.FieldKeys);
    }

    [Fact]
    public void Parse_FullDocument_WithCommentsTrailingCommasAndUnknownKeys()
    {
        UixStyleDocument doc = UixVisualJson.Parse(FullDocument);

        Assert.Equal("button.brand", doc.Name);
        Assert.Equal("button.primary", doc.Base);
        Assert.Equal(new UixVisualSpec
        {
            FillFrom = UixColorExpression.Parse("lighten(primary, 0.08)"),
            FillTo = UixColorExpression.Parse("darken(primary, 0.06)"),
            GradientAngle = 180f,
            BorderColor = UixColorExpression.Parse("transparent"),
            BorderWidth = 0f,
            TextColor = UixColorExpression.Parse("on-primary"),
            Radius = UixRadiusRef.FromToken(UixRadius.Md),
            Elevation = 1f,
            OffsetY = 0f,
            Opacity = 1f,
        }, doc.Normal);
        Assert.Equal(new UixVisualSpec
        {
            FillFrom = UixColorExpression.Parse("lighten(primary, 0.16)"),
            FillTo = UixColorExpression.Parse("lighten(primary, 0.16)"),
            Elevation = 2f,
        }, doc.Hover);
        Assert.True(doc.Active.IsEmpty);
        Assert.Equal(new UixVisualSpec { Opacity = 0.5f }, doc.Disabled);
    }

    [Fact]
    public void Parse_KeysAreCaseInsensitive()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""
            { "FORMAT": "BetterUIX-Style", "Name": "x", "BASE": "card",
              "States": { "Normal": { "Fill-From": "#fff", "OPACITY": 0.5, "Radius": "LG" } } }
            """);
        Assert.Equal("x", doc.Name);
        Assert.Equal("card", doc.Base);
        Assert.Equal("#ffffff", doc.Normal.FillFrom!.Text);
        Assert.Null(doc.Normal.FillTo);
        Assert.Equal(0.5f, doc.Normal.Opacity);
        Assert.Equal(UixRadius.Lg, doc.Normal.Radius!.Value.Token);
    }

    [Fact]
    public void Parse_JsonNull_IsUnset()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""
            { "format": null, "version": null, "name": "x", "base": null,
              "states": { "normal": { "fill": null, "opacity": null, "radius": null, "border-width": 2 }, "hover": null } }
            """);
        Assert.Null(doc.Base);
        Assert.Equal(new UixVisualSpec { BorderWidth = 2f }, doc.Normal);
        Assert.True(doc.Hover.IsEmpty);
    }

    [Fact]
    public void Parse_StatesNull_GivesEmptyStates()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""{ "name": "x", "states": null }""");
        Assert.True(doc.Normal.IsEmpty && doc.Hover.IsEmpty && doc.Active.IsEmpty && doc.Disabled.IsEmpty);
    }

    [Fact]
    public void Parse_FillShorthand_SetsBothStopsAndExplicitStopsWin()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""
            { "name": "x", "states": {
                "normal": { "fill": "#ffffff", "fill-from": "#000000" },
                "hover":  { "fill-to": "#112233", "fill": "primary" },
                "active": { "fill": "danger" } } }
            """);
        Assert.Equal("#000000", doc.Normal.FillFrom!.Text);
        Assert.Equal("#ffffff", doc.Normal.FillTo!.Text);
        Assert.Equal("primary", doc.Hover.FillFrom!.Text);
        Assert.Equal("#112233", doc.Hover.FillTo!.Text);
        Assert.Equal("danger", doc.Active.FillFrom!.Text);
        Assert.Equal("danger", doc.Active.FillTo!.Text);
    }

    [Fact]
    public void Parse_RadiusNumber_IsPixels()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""{ "name": "x", "states": { "normal": { "radius": 7.5 } } }""");
        Assert.Equal(UixRadiusRef.FromPixels(7.5f), doc.Normal.Radius);
    }

    [Fact]
    public void Parse_NameAndBaseAreTrimmed_BlankBaseIsNull()
    {
        UixStyleDocument doc = UixVisualJson.Parse("""{ "name": "  x ", "base": "   " }""");
        Assert.Equal("x", doc.Name);
        Assert.Null(doc.Base);
        Assert.Equal("card", UixVisualJson.Parse("""{ "name": "x", "base": " card " }""").Base);
    }

    [Fact]
    public void Parse_FormatAndVersionAreOptional_OlderVersionAccepted()
    {
        Assert.Equal("x", UixVisualJson.Parse("""{ "name": "x" }""").Name);
        Assert.Equal("x", UixVisualJson.Parse("""{ "name": "x", "version": 0 }""").Name);
        Assert.Equal("x", UixVisualJson.Parse("""{ "name": "x", "version": 1 }""").Name);
    }

    [Theory]
    [InlineData("""{ "format": "betteruix-theme", "name": "x" }""", "format")]
    [InlineData("""{ "format": 1, "name": "x" }""", "format")]
    [InlineData("""{ "version": 2, "name": "x" }""", "version")]
    [InlineData("""{ "version": 1.5, "name": "x" }""", "version")]
    [InlineData("""{ "version": "1", "name": "x" }""", "version")]
    [InlineData("""{ "states": {} }""", "name")]
    [InlineData("""{ "name": "" }""", "name")]
    [InlineData("""{ "name": "   " }""", "name")]
    [InlineData("""{ "name": 5 }""", "name")]
    [InlineData("""{ "name": "x", "base": 5 }""", "base")]
    [InlineData("""{ "name": "x", "states": [] }""", "states")]
    [InlineData("""{ "name": "x", "states": "normal" }""", "states")]
    [InlineData("""{ "name": "x", "states": { "normal": "primary" } }""", "states.normal")]
    [InlineData("""{ "name": "x", "states": { "hover": [] } }""", "states.hover")]
    [InlineData("""{ "name": "x", "states": { "normal": { "fill": "fff" } } }""", "states.normal.fill")]
    [InlineData("""{ "name": "x", "states": { "normal": { "text-color": "bogus" } } }""", "states.normal.text-color")]
    [InlineData("""{ "name": "x", "states": { "normal": { "border-color": 5 } } }""", "states.normal.border-color")]
    [InlineData("""{ "name": "x", "states": { "active": { "fill-from": "lighten(primary)" } } }""", "states.active.fill-from")]
    [InlineData("""{ "name": "x", "states": { "normal": { "radius": "huge" } } }""", "states.normal.radius")]
    [InlineData("""{ "name": "x", "states": { "normal": { "radius": true } } }""", "states.normal.radius")]
    [InlineData("""{ "name": "x", "states": { "normal": { "opacity": "1" } } }""", "states.normal.opacity")]
    public void Parse_Invalid_ThrowsJsonExceptionNamingThePath(string json, string path)
    {
        JsonException ex = Assert.Throws<JsonException>(() => UixVisualJson.Parse(json));
        Assert.StartsWith(path, ex.Message);
        Assert.False(UixVisualJson.TryParse(json, out UixStyleDocument? doc, out string? error));
        Assert.Null(doc);
        Assert.Equal(ex.Message, error);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("42")]
    [InlineData("\"x\"")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("{ not json")]
    public void Parse_NotAnObject_IsRejected(string json)
    {
        Assert.ThrowsAny<JsonException>(() => UixVisualJson.Parse(json));
        Assert.False(UixVisualJson.TryParse(json, out UixStyleDocument? doc, out string? error));
        Assert.Null(doc);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Parse_Array_MessageSaysStyleDocument()
    {
        JsonException ex = Assert.Throws<JsonException>(() => UixVisualJson.Parse("[]"));
        Assert.Equal("A style document must be a JSON object.", ex.Message);
    }

    [Fact]
    public void Serialize_RoundTrips()
    {
        UixStyleDocument doc = UixVisualJson.Parse(FullDocument);
        string json = UixVisualJson.Serialize(doc);
        UixStyleDocument again = UixVisualJson.Parse(json);
        Assert.Equal(doc, again);
        Assert.Equal(json, UixVisualJson.Serialize(again));
    }

    [Fact]
    public void Serialize_RoundTripsPixelRadiusAndFractions()
    {
        var doc = new UixStyleDocument("x")
        {
            Normal = new UixVisualSpec
            {
                Radius = UixRadiusRef.FromPixels(3.3f), Opacity = 0.1f, Elevation = 0.7f, OffsetY = -1.25f,
                FillFrom = UixColorExpression.Parse("mix(primary, #12345678, 0.3)"),
            },
        };
        Assert.Equal(doc, UixVisualJson.Parse(UixVisualJson.Serialize(doc)));
    }

    [Fact]
    public void Serialize_TinyAndHugeNumbers_ArePlainDecimalAndRoundTrip()
    {
        var doc = new UixStyleDocument("x")
        {
            Normal = new UixVisualSpec
            {
                Opacity = 0.00001f, OffsetY = 1e-7f, Radius = UixRadiusRef.FromPixels(1e-5f),
                GradientAngle = 1e20f, BorderWidth = -0f, Elevation = 0.08f,
                FillFrom = UixColorExpression.Parse("lighten(primary, 1e-5)"),
            },
            Hover = new UixVisualSpec { OffsetY = -1e-7f, Opacity = float.Epsilon },
        };
        string json = UixVisualJson.Serialize(doc);

        Assert.DoesNotMatch(@"\d[eE][-+]?\d", json);
        JsonObject normal = JsonNode.Parse(json)!["states"]!["normal"]!.AsObject();
        Assert.Equal("0.00001", normal["opacity"]!.ToJsonString());
        Assert.Equal("0.0000001", normal["offset-y"]!.ToJsonString());
        Assert.Equal("0.00001", normal["radius"]!.ToJsonString());
        Assert.Equal("100000000000000000000", normal["gradient-angle"]!.ToJsonString());
        Assert.Equal("0", normal["border-width"]!.ToJsonString());
        Assert.Equal("0.08", normal["elevation"]!.ToJsonString());
        Assert.Equal("lighten(primary, 0.00001)", (string)normal["fill-from"]!);
        JsonObject hover = JsonNode.Parse(json)!["states"]!["hover"]!.AsObject();
        Assert.Equal("-0.0000001", hover["offset-y"]!.ToJsonString());
        Assert.Equal("0." + new string('0', 44) + "1", hover["opacity"]!.ToJsonString());

        UixStyleDocument again = UixVisualJson.Parse(json);
        Assert.Equal(0.00001f, again.Normal.Opacity);
        Assert.Equal(1e-7f, again.Normal.OffsetY);
        Assert.Equal(UixRadiusRef.FromPixels(1e-5f), again.Normal.Radius);
        Assert.Equal(1e20f, again.Normal.GradientAngle);
        Assert.Equal(0f, again.Normal.BorderWidth);
        Assert.Equal(0.08f, again.Normal.Elevation);
        Assert.Equal(-1e-7f, again.Hover.OffsetY);
        Assert.Equal(float.Epsilon, again.Hover.Opacity);
        Assert.Equal(doc.Normal.FillFrom, again.Normal.FillFrom);
        Assert.Equal(json, UixVisualJson.Serialize(again)); // stable
    }

    [Fact]
    public void Serialize_ParsedExponentInput_IsRewrittenAsPlainDecimal()
    {
        UixStyleDocument doc = UixVisualJson.Parse(
            """{ "name": "x", "states": { "normal": { "opacity": 1E-05, "offset-y": 2.5e-7, "radius": 1e-5, "fill": "alpha(#fff, 1e-2)" } } }""");
        string json = UixVisualJson.Serialize(doc);
        Assert.DoesNotMatch(@"\d[eE][-+]?\d", json);
        JsonObject normal = JsonNode.Parse(json)!["states"]!["normal"]!.AsObject();
        Assert.Equal("0.00001", normal["opacity"]!.ToJsonString());
        Assert.Equal("0.00000025", normal["offset-y"]!.ToJsonString());
        Assert.Equal("0.00001", normal["radius"]!.ToJsonString());
        Assert.Equal("alpha(#ffffff, 0.01)", (string)normal["fill-from"]!);
        Assert.Equal(doc, UixVisualJson.Parse(json));
    }

    [Fact]
    public void Serialize_WritesHeaderAndOmitsEmptyStatesAndUnsetFields()
    {
        var doc = new UixStyleDocument("x")
        {
            Normal = new UixVisualSpec { Opacity = 0.5f, Radius = UixRadiusRef.FromToken(UixRadius.Sm) },
            Disabled = new UixVisualSpec { TextColor = UixColorExpression.Parse("text-muted") },
        };
        JsonObject root = JsonNode.Parse(UixVisualJson.Serialize(doc))!.AsObject();

        Assert.Equal("betteruix-style", (string?)root["format"]);
        Assert.Equal(1, (int?)root["version"]);
        Assert.Equal("x", (string?)root["name"]);
        Assert.False(root.ContainsKey("base"));
        JsonObject states = root["states"]!.AsObject();
        Assert.Equal(new[] { "normal", "disabled" }, StateNames(states));
        JsonObject normal = states["normal"]!.AsObject();
        Assert.Equal(2, normal.Count);
        Assert.Equal("sm", (string?)normal["radius"]);
        Assert.Equal(0.5f, (float?)normal["opacity"]);
        Assert.Equal("text-muted", (string?)states["disabled"]!["text-color"]);
    }

    [Fact]
    public void Serialize_WithBase_WritesBase_AndAllEmptyStatesGiveEmptyObject()
    {
        JsonObject root = JsonNode.Parse(UixVisualJson.Serialize(new UixStyleDocument("x") { Base = "card" }))!.AsObject();
        Assert.Equal("card", (string?)root["base"]);
        Assert.Empty(root["states"]!.AsObject());
    }

    [Fact]
    public void Serialize_WritesFieldsInFieldKeyOrder()
    {
        UixStyleDocument doc = UixStyleDocument.FromStateStyles("x", UixStateStyles.Uniform(new UixVisual()));
        JsonObject normal = JsonNode.Parse(UixVisualJson.Serialize(doc))!["states"]!["normal"]!.AsObject();
        Assert.Equal(UixVisualJson.FieldKeys, StateNames(normal));
    }

    [Fact]
    public void ParsedDocument_ResolvesAgainstTheme()
    {
        UixStyleDocument doc = UixVisualJson.Parse(FullDocument) with { Base = null };
        UixStateStyles s = doc.Resolve(Dark);
        Assert.Equal(Dark.Colors.Primary.Lighten(0.08f), s.Normal.FillFrom);
        Assert.Equal(Dark.Radii.Md, s.Normal.Radius);
        Assert.Equal(Dark.Colors.Primary.Lighten(0.16f), s.Hover.FillTo);
        Assert.Equal(2f, s.Hover.Elevation);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    private static string[] StateNames(JsonObject o)
    {
        var names = new System.Collections.Generic.List<string>();
        foreach (var p in o)
        {
            names.Add(p.Key);
        }
        return names.ToArray();
    }
}
