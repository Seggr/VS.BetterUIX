using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The developer-mode log screen layout (<see cref="UixDevLogLayout"/>, playground <c>devLogLayout</c> in js/mainmenu-loading-consts.js):
/// constants, the full rect set at two window sizes / scales, the well and text box shrink policies and input sanitising.
/// </summary>
public class UixDevLogLayoutTests
{
    private const float Tol = 1e-3f;

    private static void Near(float x, float y, float w, float h, UixRect r, string what)
    {
        Assert.True(Math.Abs(r.X - x) <= Tol && Math.Abs(r.Y - y) <= Tol && Math.Abs(r.Width - w) <= Tol && Math.Abs(r.Height - h) <= Tol,
            $"{what}: expected ({x}, {y}, {w}, {h}), got ({r.X}, {r.Y}, {r.Width}, {r.Height}).");
    }

    private static void Finite(UixRect r, string what)
        => Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height)
            && r.Width >= 0f && r.Height >= 0f, $"{what}: not finite / negative size: {r}.");

    private static IEnumerable<(UixRect Rect, string Name)> All(UixDevLogRects r) => new[]
    {
        (r.Bar, "bar"), (r.Card, "card"), (r.TitleBar, "titleBar"), (r.Title, "title"), (r.Well, "well"), (r.Text, "text"),
        (r.Scrollbar, "scrollbar"), (r.Logs, "logs"), (r.Cancel, "cancel"),
    };

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixDevLogLayout.Padding);
        Assert.Equal(26f, UixDevLogLayout.TitleBarHeight);
        Assert.Equal(32f, UixDevLogLayout.ContentTop);
        Assert.Equal(4f, UixDevLogLayout.InsetPadding);
        Assert.Equal(20f, UixDevLogLayout.TitlePaddingLeft);
        Assert.Equal(1f, UixDevLogLayout.TitleDividerInset);
        Assert.Equal(900f, UixDevLogLayout.TextWidth);
        Assert.Equal(300f, UixDevLogLayout.MinTextWidth);
        Assert.Equal(300f, UixDevLogLayout.WellHeight);
        Assert.Equal(100f, UixDevLogLayout.MinWellHeight);
        Assert.Equal(4f, UixDevLogLayout.ScrollbarGap);
        Assert.Equal(14f, UixDevLogLayout.ScrollbarWidth);
        Assert.Equal(10f, UixDevLogLayout.FooterGap);
        Assert.Equal(8f, UixDevLogLayout.ButtonGap);
    }

    [Fact]
    public void ChromeWidth_PaddingInsetsScrollbar() => Assert.Equal(46f, UixDevLogLayout.ChromeWidth);

    [Fact]
    public void Constants_ShareTheShellAndLogViewerMetrics()
    {
        Assert.Equal(UixDialogShellLayout.Padding, UixDevLogLayout.Padding);
        Assert.Equal(UixDialogShellLayout.TitleBarHeight, UixDevLogLayout.TitleBarHeight);
        Assert.Equal(UixDialogShellLayout.ContentTop, UixDevLogLayout.ContentTop);
        Assert.Equal(UixDialogShellLayout.InsetPadding, UixDevLogLayout.InsetPadding);
        Assert.Equal(UixSystemDialogLayout.LogTextWidth, UixDevLogLayout.TextWidth);
        Assert.Equal(UixSystemDialogLayout.LogTextHeight, UixDevLogLayout.WellHeight);
        Assert.Equal(UixSystemDialogLayout.ScrollbarGap, UixDevLogLayout.ScrollbarGap);
        Assert.Equal(UixSystemDialogLayout.ScrollbarWidth, UixDevLogLayout.ScrollbarWidth);
        Assert.Equal(UixSystemDialogLayout.FooterGap, UixDevLogLayout.FooterGap);
        Assert.Equal(UixSystemDialogLayout.ButtonGap, UixDevLogLayout.ButtonGap);
    }

    [Fact]
    public void Compute_1920x1080_Scale1125_WithCancel()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(1920, 1080, 1.125f, 36, 150, 100, true);
        Near(0, 1044, 1920, 36, r.Bar, "bar"); // 32 * 1.125
        Near(427.875f, 308.25f, 1064.25f, 436.5f, r.Card, "card");
        Near(427.875f, 308.25f, 1064.25f, 29.25f, r.TitleBar, "titleBar");
        Near(450.375f, 308.25f, 1019.25f, 29.25f, r.Title, "title");
        Near(439.125f, 344.25f, 1021.5f, 337.5f, r.Well, "well");
        Near(443.625f, 348.75f, 1012.5f, 328.5f, r.Text, "text");
        Near(1465.125f, 344.25f, 15.75f, 337.5f, r.Scrollbar, "scrollbar");
        Near(439.125f, 693, 168.75f, 40.5f, r.Logs, "logs");
        Near(1368.375f, 693, 112.5f, 40.5f, r.Cancel, "cancel");
    }

    [Fact]
    public void Compute_800x500_Scale1_NoCancel_LogsRight()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(800, 500, 1, 36, 150, 100, false);
        Near(0, 468, 800, 32, r.Bar, "bar");
        Near(24, 44, 752, 388, r.Card, "card");
        Near(24, 44, 752, 26, r.TitleBar, "titleBar");
        Near(44, 44, 712, 26, r.Title, "title");
        Near(34, 76, 714, 300, r.Well, "well");
        Near(38, 80, 706, 292, r.Text, "text");
        Near(752, 76, 14, 300, r.Scrollbar, "scrollbar");
        Near(616, 386, 150, 36, r.Logs, "logs");
        Assert.Equal(default, r.Cancel);
        Assert.Equal(r.Scrollbar.Right, r.Logs.Right, 3);
    }

    [Fact]
    public void Compute_Short_WellShrinks_CardAtTop()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(1920, 300, 1, 36, 150, 100, true);
        Assert.Equal(140f, r.Well.Height, 3);
        Assert.Equal(228f, r.Card.Height, 3);
        Assert.Equal(24f, r.Card.Y, 3);
    }

    [Fact]
    public void Compute_VeryShort_WellClampedToMin_CardAtTop()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(1920, 200, 1, 36, 150, 100, true);
        Assert.Equal(UixDevLogLayout.MinWellHeight, r.Well.Height, 3);
        Assert.Equal(100f, r.Well.Height, 3);
        Assert.Equal(188f, r.Card.Height, 3);
        Assert.Equal(24f, r.Card.Y, 3);
    }

    [Fact]
    public void Compute_Narrow_TextClampedToMin_CardCentredOverflowing()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(300, 1080, 1, 36, 150, 100, true);
        Assert.Equal(UixDevLogLayout.MinTextWidth, r.Text.Width, 3);
        Assert.Equal(300f, r.Text.Width, 3);
        Assert.Equal(346f, r.Card.Width, 3);
        Assert.Equal(-23f, r.Card.X, 3);
    }

    [Fact]
    public void Compute_FooterButtons_SitUnderTheWell_RightAligned()
    {
        UixDevLogRects r = UixDevLogLayout.Compute(1920, 1080, 1, 36, 150, 100, true);
        float footerY = r.Well.Bottom + UixDevLogLayout.FooterGap;
        Assert.Equal(footerY, r.Logs.Y, 3);
        Assert.Equal(footerY, r.Cancel.Y, 3);
        Assert.Equal(r.Scrollbar.Right, r.Cancel.Right, 3);
        Assert.Equal(r.Well.X, r.Logs.X, 3);
        Assert.Equal(r.Card.Bottom - UixDevLogLayout.Padding, r.Cancel.Bottom, 3);
    }

    public static IEnumerable<object[]> BadInputs() => new[]
    {
        new object[] { float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN },
        new object[] { -100f, -100f, -1f, -36f, -150f, -100f },
        new object[] { float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NaN },
        new object[] { 0f, 0f, 0f, 0f, 0f, 0f },
    };

    [Theory]
    [MemberData(nameof(BadInputs))]
    public void Compute_NaNOrNegativeInputs_FiniteRects(float w, float h, float scale, float control, float logs, float cancel)
    {
        foreach (bool withCancel in new[] { true, false })
        {
            UixDevLogRects r = UixDevLogLayout.Compute(w, h, scale, control, logs, cancel, withCancel);
            foreach ((UixRect rect, string name) in All(r))
            {
                Finite(rect, name);
            }
        }
    }
}

/// <summary>
/// The <c>RestyleMainMenuDevLog</c> switch of <c>betteruix-vanilla.json</c> (developer log screen): default on, appended after
/// ReplaceMainMenuServerDashboard (SkinEvenBetterHandbook follows it), a plain replacement key (a missing one requests a rewrite), not
/// in the restyle / HUD / mod API groups.
/// </summary>
public class UixVanillaUiConfigDevLogKeyTests
{
    private const string Key = "RestyleMainMenuDevLog";

    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleMainMenuDevLog);
        Assert.True(new UixVanillaUiConfig().RestyleMainMenuDevLog);
        Assert.Equal(Key, UixVanillaUiConfigJson.RestyleMainMenuDevLogKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleMainMenuDevLog), UixVanillaUiConfigJson.RestyleMainMenuDevLogKey);
    }

    [Fact]
    public void Keys_AfterReplaceMainMenuServerDashboard_Once_NotInOtherGroups()
    {
        // Merge-stable (main-menu run 2 append order): only the predecessor is pinned, never the distance from the end.
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        Assert.True(keys.IndexOf("ReplaceMainMenuServerDashboard") >= 0, "ReplaceMainMenuServerDashboard missing from Keys");
        Assert.Equal(keys.IndexOf("ReplaceMainMenuServerDashboard") + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("RestyleMainMenuDevLog")]
    [InlineData("restylemainmenudevlog")]
    [InlineData("RESTYLEMAINMENUDEVLOG")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("RestyleMainMenuDevLogs")]
    [InlineData("RestyleMainMenuDev")]
    [InlineData("RestyleDevLog")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleMainMenuDevLog = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.RestyleMainMenuDevLog);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int devLog = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && devLog > layer && scrollbars > devLog, text);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + Key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.RestyleMainMenuDevLog);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleMainMenuDevLog = false });
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(UixVanillaUiConfig.Default with { RestyleMainMenuDevLog = false }, r.Config);
        Assert.True(r.Config.RestyleLoadingScreens);
    }

    [Fact]
    public void EqualityAndHash_IncludeKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleMainMenuDevLog = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.Equal(off, new UixVanillaUiConfig { RestyleMainMenuDevLog = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { RestyleMainMenuDevLog = false }.GetHashCode());
    }
}
