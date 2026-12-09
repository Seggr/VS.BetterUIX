using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main menu account screens (run 2 item m4, login fixes): <see cref="UixLoginScreenLayout"/> lays out vanilla's login form
/// (GuiScreenLogin, e-mail / password or TOTP mode) and the update download (GuiScreenGetUpdate) as a card with the home screen's
/// ornate buttons: Login across the inner width, then Forgot (left half) and Quit (right half) one <see cref="UixLoginScreenLayout.ButtonGap"/>
/// below (TOTP: Quit across the row), the status box below the buttons. Also the card's place in the window
/// (<see cref="UixLoginScreenLayout.LoginCardPosition"/>) and the background cover fit (<see cref="UixLoginScreenLayout.CoverRect"/>).
/// </summary>
public class UixLoginScreenLayoutTests
{
    private const float Eps = 1e-3f;

    // Typical measured inputs: prompt line 24, label line 18, ornate buttons 36 high (Md is 44, tested separately).
    private const float TitleH = 24f;
    private const float LabelH = 18f;
    private const float ButtonH = 36f;

    // The login background image size used for the cover-fit cases.
    private const float ImageW = 2322f;
    private const float ImageH = 1187f;

    private static void Near(float expected, float actual, string what = "") =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual, string what = "")
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps
            && Math.Abs(expected.Width - actual.Width) <= Eps && Math.Abs(expected.Height - actual.Height) <= Eps,
            $"{what}: expected {expected}, got {actual}");
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_Values()
    {
        Assert.Equal(480f, UixLoginScreenLayout.CardWidth);
        Assert.Equal(20f, UixLoginScreenLayout.Padding);
        Assert.Equal(12f, UixLoginScreenLayout.RowGap);
        Assert.Equal(4f, UixLoginScreenLayout.LabelGap);
        Assert.Equal(34f, UixLoginScreenLayout.FieldHeight);
        Assert.Equal(160f, UixLoginScreenLayout.TotpFieldWidth);
        Assert.Equal(10f, UixLoginScreenLayout.ButtonGap);
        Assert.Equal(100f, UixLoginScreenLayout.StatusMaxHeight);
        Assert.Equal(66f, UixLoginScreenLayout.UpdateStatusHeight);
        Assert.Equal(64f, UixLoginScreenLayout.LeftInset);
        Assert.Equal(40f, UixLoginScreenLayout.DownShift);
        Assert.Equal(16f, UixLoginScreenLayout.EdgeMargin);
    }

    [Fact]
    public void Constants_ShareTheModalAndHomeMetrics()
    {
        Assert.Equal(UixModalLayout.DefaultWidth, UixLoginScreenLayout.CardWidth);
        Assert.Equal(UixWorldsModalLayout.Padding, UixLoginScreenLayout.Padding);
        Assert.Equal(UixWorldsModalLayout.RowGap, UixLoginScreenLayout.RowGap);
        Assert.Equal(UixWorldsModalLayout.FieldHeight, UixLoginScreenLayout.FieldHeight);
        Assert.Equal(UixMainMenuScreenLayout.ButtonGap, UixLoginScreenLayout.ButtonGap);
        Assert.Equal(UixModalLayout.ScreenMargin, UixLoginScreenLayout.EdgeMargin);
    }

    // ---------- Login, e-mail / password mode ----------

    [Fact]
    public void Login_EmailMode_DefaultCard_Rects()
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, TitleH, LabelH, ButtonH);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 18f), r.EmailLabel, "EmailLabel");
        NearRect(new UixRect(20f, 78f, 440f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 124f, 440f, 18f), r.PasswordLabel, "PasswordLabel");
        NearRect(new UixRect(20f, 146f, 440f, 34f), r.Password, "Password");
        NearRect(new UixRect(20f, 192f, 440f, 36f), r.Login, "Login");
        // Half = (440 - 10) / 2 = 215; Quit at 20 + 440 - 215 = 245.
        NearRect(new UixRect(20f, 238f, 215f, 36f), r.Forgot, "Forgot");
        NearRect(new UixRect(245f, 238f, 215f, 36f), r.Quit, "Quit");
        NearRect(new UixRect(20f, 286f, 440f, 100f), r.Status, "Status");
        Assert.Equal(default, r.TotpLabel);
        Assert.Equal(default, r.Totp);
        Near(294f, r.Height, "Height");
    }

    [Fact]
    public void Login_EmailMode_MdButtons_Rects()
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, TitleH, LabelH, 44f);
        NearRect(new UixRect(20f, 146f, 440f, 34f), r.Password, "Password");
        NearRect(new UixRect(20f, 192f, 440f, 44f), r.Login, "Login");
        NearRect(new UixRect(20f, 246f, 215f, 44f), r.Forgot, "Forgot");
        NearRect(new UixRect(245f, 246f, 215f, 44f), r.Quit, "Quit");
        NearRect(new UixRect(20f, 302f, 440f, 100f), r.Status, "Status");
        Near(310f, r.Height, "Height");
    }

    [Fact]
    public void Login_EmailMode_RowsStackTopDown_ButtonsShareARow()
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, TitleH, LabelH, ButtonH);
        Near(r.Title.Bottom + UixLoginScreenLayout.RowGap, r.EmailLabel.Y, "EmailLabel.Y");
        Near(r.EmailLabel.Bottom + UixLoginScreenLayout.LabelGap, r.Email.Y, "Email.Y");
        Near(r.Email.Bottom + UixLoginScreenLayout.RowGap, r.PasswordLabel.Y, "PasswordLabel.Y");
        Near(r.PasswordLabel.Bottom + UixLoginScreenLayout.LabelGap, r.Password.Y, "Password.Y");
        Near(r.Password.Bottom + UixLoginScreenLayout.RowGap, r.Login.Y, "Login.Y");
        Near(r.Login.Bottom + UixLoginScreenLayout.ButtonGap, r.Forgot.Y, "Forgot.Y");
        Near(r.Forgot.Y, r.Quit.Y, "Quit.Y");
        Near(r.Forgot.Right + UixLoginScreenLayout.ButtonGap, r.Quit.X, "Quit.X");
        Near(r.Login.Right, r.Quit.Right, "Quit right edge");
        Near(r.Quit.Bottom + UixLoginScreenLayout.RowGap, r.Status.Y, "Status.Y");
        // The status box hangs below the card height: the card grows over it only while it has text.
        Near(r.Quit.Bottom + UixLoginScreenLayout.Padding, r.Height, "Height");
    }

    // ---------- Login, TOTP mode ----------

    [Fact]
    public void Login_TotpMode_DefaultCard_Rects()
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(true, TitleH, LabelH, ButtonH);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 18f), r.TotpLabel, "TotpLabel");
        NearRect(new UixRect(20f, 78f, 160f, 34f), r.Totp, "Totp");
        NearRect(new UixRect(20f, 124f, 440f, 36f), r.Login, "Login");
        NearRect(new UixRect(20f, 170f, 440f, 36f), r.Quit, "Quit");
        NearRect(new UixRect(20f, 218f, 440f, 100f), r.Status, "Status");
        Assert.Equal(default, r.EmailLabel);
        Assert.Equal(default, r.Email);
        Assert.Equal(default, r.PasswordLabel);
        Assert.Equal(default, r.Password);
        Assert.Equal(default, r.Forgot);
        Near(226f, r.Height, "Height");
    }

    // ---------- Non-finite / negative inputs count as 0 ----------

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-5f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Login_BadHeights_CountAsZero(float bad)
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, bad, bad, bad);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 0f), r.Title, "Title");
        NearRect(new UixRect(20f, 32f, 440f, 0f), r.EmailLabel, "EmailLabel");
        NearRect(new UixRect(20f, 36f, 440f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 82f, 440f, 0f), r.PasswordLabel, "PasswordLabel");
        NearRect(new UixRect(20f, 86f, 440f, 34f), r.Password, "Password");
        NearRect(new UixRect(20f, 132f, 440f, 0f), r.Login, "Login");
        NearRect(new UixRect(20f, 142f, 215f, 0f), r.Forgot, "Forgot");
        NearRect(new UixRect(245f, 142f, 215f, 0f), r.Quit, "Quit");
        NearRect(new UixRect(20f, 154f, 440f, 100f), r.Status, "Status");
        Near(162f, r.Height, "Height");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-480f)]
    [InlineData(float.NegativeInfinity)]
    public void Login_BadCardWidth_CountsAsZero(float bad)
    {
        // Width 0, inner 0: every row 0 wide, the half buttons max(0, (0 - 10) / 2) = 0 wide at the left padding.
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, TitleH, LabelH, ButtonH, bad);
        Near(0f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 0f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 192f, 0f, 36f), r.Login, "Login");
        NearRect(new UixRect(20f, 238f, 0f, 36f), r.Forgot, "Forgot");
        NearRect(new UixRect(20f, 238f, 0f, 36f), r.Quit, "Quit");
        Near(294f, r.Height, "Height");
    }

    // ---------- Update ----------

    [Fact]
    public void Update_DefaultCard_Rects_CancelRightHalf()
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(24f, 36f);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 66f), r.Status, "Status");
        NearRect(new UixRect(245f, 134f, 215f, 36f), r.Cancel, "Cancel");
        Near(190f, r.Height, "Height");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-3f)]
    [InlineData(float.PositiveInfinity)]
    public void Update_BadHeights_CountAsZero(float bad)
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(bad, bad);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 0f), r.Title, "Title");
        NearRect(new UixRect(20f, 32f, 440f, 66f), r.Status, "Status");
        NearRect(new UixRect(245f, 110f, 215f, 0f), r.Cancel, "Cancel");
        Near(130f, r.Height, "Height");
    }

    [Fact]
    public void Update_BadCardWidth_CountsAsZero()
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(24f, 36f, float.NaN);
        Near(0f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 0f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 0f, 66f), r.Status, "Status");
        NearRect(new UixRect(20f, 134f, 0f, 36f), r.Cancel, "Cancel");
        Near(190f, r.Height, "Height");
    }

    // ---------- Status line growth ----------

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(20f, 32f)]
    [InlineData(150f, 112f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(-5f, 0f)]
    public void StatusExtraHeight_RowGapPlusClampedText_ZeroWhenEmpty(float textHeight, float expected)
        => Near(expected, UixLoginScreenLayout.StatusExtraHeight(textHeight), $"StatusExtraHeight({textHeight})");

    [Fact]
    public void HeightWithStatus_AddsTheStatusExtra()
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, TitleH, LabelH, ButtonH);
        Near(326f, UixLoginScreenLayout.HeightWithStatus(r, 20f), "HeightWithStatus");
        Near(294f, UixLoginScreenLayout.HeightWithStatus(r, 0f), "HeightWithStatus (no text)");
        // At most the status box: the grown card ends Padding below the status box.
        Near(r.Status.Bottom + UixLoginScreenLayout.Padding, UixLoginScreenLayout.HeightWithStatus(r, 1000f), "HeightWithStatus (max)");
    }

    [Fact]
    public void HeightWithStatus_NullRects_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixLoginScreenLayout.HeightWithStatus(null!, 20f));

    // ---------- Login card position ----------

    [Theory]
    [InlineData(1920f, 1080f, 64f, 425f)]
    [InlineData(1280f, 720f, 64f, 245f)]
    public void LoginCardPosition_WideWindow_LeftInset_BelowCentre(float windowW, float windowH, float x, float y)
    {
        (float X, float Y) p = UixLoginScreenLayout.LoginCardPosition(windowW, windowH, 480f, 310f);
        Near(x, p.X, "X");
        Near(y, p.Y, "Y");
    }

    [Fact]
    public void LoginCardPosition_NarrowWindow_Centred()
    {
        // 560 < 480 + 2 * 64: centred, (560 - 480) / 2 = 40.
        Near(40f, UixLoginScreenLayout.LoginCardPosition(560f, 720f, 480f, 310f).X, "X");
    }

    [Fact]
    public void LoginCardPosition_ShortWindow_KeepsEdgeMarginAtTheTop()
    {
        // (330 - 310) / 2 + 40 = 50 -> bottom clamp 330 - 310 - 16 = 4 -> top clamp min(16, 20) = 16.
        Near(16f, UixLoginScreenLayout.LoginCardPosition(1920f, 330f, 480f, 310f).Y, "Y");
    }

    [Fact]
    public void LoginCardPosition_WindowShorterThanCard_ShowsTheTop()
        => Near(0f, UixLoginScreenLayout.LoginCardPosition(1920f, 300f, 480f, 310f).Y, "Y");

    // ---------- Background cover fit ----------

    [Theory]
    [InlineData(1920f, 1080f, -96.3437f, 0f, 2112.6874f, 1080f)]
    [InlineData(2560f, 1080f, 0f, -114.3325f, 2560f, 1308.6649f)]
    [InlineData(1280f, 720f, -64.2291f, 0f, 1408.4583f, 720f)]
    public void CoverRect_CoversTheArea_Centred_AspectKept(float areaW, float areaH, float x, float y, float w, float h)
    {
        UixRect r = UixLoginScreenLayout.CoverRect(areaW, areaH, ImageW, ImageH);
        NearRect(new UixRect(x, y, w, h), r, $"CoverRect({areaW}x{areaH})");
        Assert.True(Math.Abs(r.Width / r.Height - ImageW / ImageH) <= 1e-4f, "aspect ratio kept");
        Assert.True(r.Width >= areaW - Eps && r.Height >= areaH - Eps, "covers the area");
    }

    [Theory]
    [InlineData(0f, 1080f, 2322f, 1187f)]
    [InlineData(1920f, 0f, 2322f, 1187f)]
    [InlineData(1920f, 1080f, 0f, 1187f)]
    [InlineData(1920f, 1080f, 2322f, 0f)]
    [InlineData(float.NaN, 1080f, 2322f, 1187f)]
    [InlineData(1920f, float.NaN, 2322f, 1187f)]
    [InlineData(1920f, 1080f, float.NaN, float.NaN)]
    public void CoverRect_ZeroOrBadSize_Empty(float areaW, float areaH, float imageW, float imageH)
        => Assert.Equal(default, UixLoginScreenLayout.CoverRect(areaW, areaH, imageW, imageH));
}

/// <summary>
/// The <c>ReplaceMainMenuLoginUpdate</c> switch of <c>betteruix-vanilla.json</c> (run 2 item m4: login and update screens restyled):
/// default on, appended last after ShowHomeLayerBehindScreens, a plain replacement key (a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigLoginUpdateKeyTests
{
    private const string Key = "ReplaceMainMenuLoginUpdate";

    [Fact]
    public void Default_On()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuLoginUpdate);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuLoginUpdate);
    }

    [Fact]
    public void KeyConstant_EqualsPropertyName()
    {
        Assert.Equal(Key, UixVanillaUiConfigJson.ReplaceMainMenuLoginUpdateKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceMainMenuLoginUpdate), UixVanillaUiConfigJson.ReplaceMainMenuLoginUpdateKey);
    }

    [Fact]
    public void Keys_AfterReplaceMainMenuModDownloads_Once_NotInOtherGroups()
    {
        // Merge-stable (main-menu run 2 append order): only the predecessor is pinned, never the distance from the end.
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        Assert.True(keys.IndexOf("ReplaceMainMenuModDownloads") >= 0, "ReplaceMainMenuModDownloads missing from Keys");
        Assert.Equal(keys.IndexOf("ReplaceMainMenuModDownloads") + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuLoginUpdate")]
    [InlineData("replacemainmenuloginupdate")]
    [InlineData("REPLACEMAINMENULOGINUPDATE")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuLoginUpdates")]
    [InlineData("ReplaceMainMenuLogin")]
    [InlineData("ReplaceMainMenuUpdate")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuLoginUpdate = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuLoginUpdate);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int login = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && login > layer && scrollbars > login, text);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + Key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuLoginUpdate);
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
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "{{Key}}": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuLoginUpdate = false }, r.Config);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneWarning_NoRewrite()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuLoginUpdate = false })
            .Replace($"\"{Key}\": false", $"\"{Key}\": \"login\"");
        Assert.Contains($"\"{Key}\": \"login\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenuLoginUpdate);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(Key, Assert.Single(r.Warnings));
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuLoginUpdate = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuLoginUpdate = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuLoginUpdate = false }.GetHashCode());
        // Independent of the main menu gate and the continuity keys.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ShowHomeLayerBehindScreens = false });
    }
}
