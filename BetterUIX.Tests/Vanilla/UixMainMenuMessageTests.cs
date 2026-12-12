using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The main-menu message screen card (<see cref="UixMainMenuMessageLayout"/>: vanilla's <c>GuiScreenMessage</c> as a modal card centred in
/// the Settings window's content area). Expected values are computed from the code: area = Settings area (sidebar + 24, top 24, right 24,
/// bar 32 + gap 24), MaxBodyHeight = area - 2 x 16 - (title + 2 x 20 + footer), at least 40; card offsets half-up rounded, x / y &gt;= 0.
/// </summary>
public class UixMainMenuMessageLayoutTests
{
    private static readonly UixRect Area1080 = new(327f, 24f, 1569f, 1000f);

    [Fact]
    public void Constants()
    {
        Assert.Equal(480f, UixMainMenuMessageLayout.Width);
        Assert.Equal(UixModalLayout.DefaultWidth, UixMainMenuMessageLayout.Width);
        Assert.Equal(40f, UixMainMenuMessageLayout.MinBodyHeight);
    }

    [Fact]
    public void Area_1920x1080_Scale1_IsTheSettingsArea()
    {
        UixRect area = UixMainMenuMessageLayout.Area(1920f, 1080f, 1f, 303f);
        Assert.Equal(Area1080, area);
        Assert.Equal(UixMainMenuSettingsLayout.Compute(1920f, 1080f, 1f, 303f).Area, area);
    }

    [Theory]
    [InlineData(1920f, 1080f, 2f, 606f)]
    [InlineData(1280f, 720f, 1f, 303f)]
    [InlineData(800f, 600f, 1.5f, 454.5f)]
    [InlineData(0f, 0f, float.NaN, -1f)]
    public void Area_EqualsSettingsArea(float w, float h, float scale, float sidebar)
        => Assert.Equal(UixMainMenuSettingsLayout.Compute(w, h, scale, sidebar).Area, UixMainMenuMessageLayout.Area(w, h, scale, sidebar));

    [Fact]
    public void Area_1920x1080_Scale2()
        => Assert.Equal(new UixRect(654f, 48f, 1218f, 920f), UixMainMenuMessageLayout.Area(1920f, 1080f, 2f, 606f));

    [Theory]
    [InlineData(1000f, 53f, 56f, 819f)]
    [InlineData(100f, 53f, 56f, 40f)]
    [InlineData(221f, 53f, 56f, 40f)]
    [InlineData(222f, 53f, 56f, 41f)]
    [InlineData(1000f, 0f, 0f, 928f)]
    [InlineData(float.NaN, -1f, float.PositiveInfinity, 40f)]
    [InlineData(float.PositiveInfinity, 53f, 56f, 40f)]
    public void MaxBodyHeight(float areaHeight, float titleBar, float footer, float expected)
        => Assert.Equal(expected, UixMainMenuMessageLayout.MaxBodyHeight(areaHeight, titleBar, footer));

    [Fact]
    public void Card_Scale1_CentredHalfUp()
        => Assert.Equal(new UixRect(872f, 424f, 480f, 200f), UixMainMenuMessageLayout.Card(480f, 200f, Area1080, 1f));

    [Fact]
    public void Card_Scale2_CentredHalfUp()
        => Assert.Equal(new UixRect(632f, 324f, 960f, 400f), UixMainMenuMessageLayout.Card(480f, 200f, Area1080, 2f));

    [Fact]
    public void Card_Scale2_InTheScale2Area()
    {
        UixRect area = UixMainMenuMessageLayout.Area(1920f, 1080f, 2f, 606f);
        Assert.Equal(new UixRect(783f, 308f, 960f, 400f), UixMainMenuMessageLayout.Card(480f, 200f, area, 2f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(0.01f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Card_UnusableScale_BehavesAs1(float scale)
    {
        Assert.Equal(UixMainMenuMessageLayout.Card(480f, 200f, Area1080, 1f), UixMainMenuMessageLayout.Card(480f, 200f, Area1080, scale));
        Assert.Equal(new UixRect(872f, 424f, 480f, 200f), UixMainMenuMessageLayout.Card(480f, 200f, Area1080, scale));
    }

    [Fact]
    public void Card_AreaSmallerThanCard_ClampedToWindowOrigin()
        => Assert.Equal(new UixRect(0f, 0f, 480f, 200f), UixMainMenuMessageLayout.Card(480f, 200f, new UixRect(10f, 5f, 100f, 50f), 1f));

    [Fact]
    public void Card_AreaNarrowerThanCard_OnlyNegativeAxisClamped()
        => Assert.Equal(new UixRect(287f, 0f, 480f, 200f), UixMainMenuMessageLayout.Card(480f, 200f, new UixRect(327f, 24f, 400f, 100f), 1f));

    [Fact]
    public void Card_NonFiniteOrNegativeSize_CountsAsZero()
        => Assert.Equal(new UixRect(1112f, 524f, 0f, 0f), UixMainMenuMessageLayout.Card(float.NaN, -5f, Area1080, 1f));
}

/// <summary>
/// The <c>ReplaceMainMenuMessage</c> switch of <c>betteruix-vanilla.json</c> (the main-menu message screen as a themed card; default on,
/// appended last after ShowHomeLayerBehindScreens, a plain replacement key so a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigMainMenuMessageKeyTests
{
    private const string Key = "ReplaceMainMenuMessage";

    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuMessage);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuMessage);
        Assert.Equal(Key, UixVanillaUiConfigJson.ReplaceMainMenuMessageKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceMainMenuMessage), UixVanillaUiConfigJson.ReplaceMainMenuMessageKey);
    }

    [Fact]
    public void Keys_AfterReplaceMainMenuConfirm_Once_NotInOtherGroups()
    {
        // Merge-stable (main-menu run 2 append order): only the predecessor is pinned, never the distance from the end.
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        Assert.True(keys.IndexOf("ReplaceMainMenuConfirm") >= 0, "ReplaceMainMenuConfirm missing from Keys");
        Assert.Equal(keys.IndexOf("ReplaceMainMenuConfirm") + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuMessage")]
    [InlineData("replacemainmenumessage")]
    [InlineData("REPLACEMAINMENUMESSAGE")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuMessages")]
    [InlineData("ReplaceMessage")]
    [InlineData("ReplaceMainMenuMsg")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuMessage = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuMessage);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleKeys_Once()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int message = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && message > layer && scrollbars > message, text);
        Assert.Equal(message, text.LastIndexOf($"\"{Key}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{Key}}": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuMessage = false }, r.Config);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + Key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuMessage);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError_NoRewrite()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuMessage = false })
            .Replace($"\"{Key}\": false", $"\"{Key}\": \"note\"");
        Assert.Contains($"\"{Key}\": \"note\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenuMessage);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(Key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuMessage = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuMessage = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuMessage = false }.GetHashCode());
    }
}
