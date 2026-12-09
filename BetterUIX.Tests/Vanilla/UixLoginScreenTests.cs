using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main menu account screens (run 2 item m4): <see cref="UixLoginScreenLayout"/> lays out vanilla's login form (GuiScreenLogin, e-mail /
/// password or TOTP mode) and the update download (GuiScreenGetUpdate) as a modal card with the Worlds modal footer.
/// </summary>
public class UixLoginScreenLayoutTests
{
    private const float Eps = 1e-3f;

    // Typical measured inputs: prompt line 24, label line 18, "Forgot Password?" 120 x 28, footer buttons 36 high, Quit 80, Login 90.
    private const float TitleH = 24f;
    private const float LabelH = 18f;
    private const float ForgotW = 120f;
    private const float ForgotH = 28f;
    private const float ButtonH = 36f;
    private const float QuitW = 80f;
    private const float LoginW = 90f;

    private static void Near(float expected, float actual, string what = "") =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual, string what = "")
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps
            && Math.Abs(expected.Width - actual.Width) <= Eps && Math.Abs(expected.Height - actual.Height) <= Eps,
            $"{what}: expected {expected}, got {actual}");
    }

    private static UixLoginScreenRects Login(bool totp, float cardWidth = UixLoginScreenLayout.CardWidth)
        => UixLoginScreenLayout.Login(totp, TitleH, LabelH, ForgotW, ForgotH, ButtonH, QuitW, LoginW, cardWidth);

    // ---------- Constants ----------

    [Fact]
    public void Constants_Values()
    {
        Assert.Equal(160f, UixLoginScreenLayout.Top);
        Assert.Equal(480f, UixLoginScreenLayout.CardWidth);
        Assert.Equal(20f, UixLoginScreenLayout.Padding);
        Assert.Equal(12f, UixLoginScreenLayout.RowGap);
        Assert.Equal(4f, UixLoginScreenLayout.LabelGap);
        Assert.Equal(34f, UixLoginScreenLayout.FieldHeight);
        Assert.Equal(160f, UixLoginScreenLayout.TotpFieldWidth);
        Assert.Equal(44f, UixLoginScreenLayout.StatusHeight);
        Assert.Equal(66f, UixLoginScreenLayout.UpdateStatusHeight);
    }

    [Fact]
    public void Constants_ShareTheModalMetrics()
    {
        Assert.Equal(UixModalLayout.DefaultWidth, UixLoginScreenLayout.CardWidth);
        Assert.Equal(UixWorldsModalLayout.Padding, UixLoginScreenLayout.Padding);
        Assert.Equal(UixWorldsModalLayout.RowGap, UixLoginScreenLayout.RowGap);
        Assert.Equal(UixWorldsModalLayout.FieldHeight, UixLoginScreenLayout.FieldHeight);
    }

    // ---------- Login, e-mail / password mode ----------

    [Fact]
    public void Login_EmailMode_DefaultCard_Rects()
    {
        UixLoginScreenRects r = Login(totp: false);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 18f), r.EmailLabel, "EmailLabel");
        NearRect(new UixRect(20f, 78f, 440f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 124f, 440f, 18f), r.PasswordLabel, "PasswordLabel");
        NearRect(new UixRect(20f, 146f, 440f, 34f), r.Password, "Password");
        // Right-aligned under the password field, LabelGap below it: 20 + 440 - 120 = 340.
        NearRect(new UixRect(340f, 184f, 120f, 28f), r.Forgot, "Forgot");
        NearRect(new UixRect(20f, 224f, 440f, 44f), r.Status, "Status");
        Assert.Equal(default, r.TotpLabel);
        Assert.Equal(default, r.Totp);
        Near(280f, r.FooterTop, "FooterTop");
        Near(336f, r.Height, "Height");
    }

    [Fact]
    public void Login_EmailMode_DefaultCard_Footer_QuitLeft_LoginRight_OneRow()
    {
        UixWorldsModalFooter f = Login(totp: false).Footer;
        Assert.False(f.Stacked);
        Assert.Single(f.Right);
        NearRect(new UixRect(370f, 0f, 90f, 36f), f.Right[0], "Login");
        NearRect(new UixRect(20f, 0f, 80f, 36f), f.Left, "Quit");
        Near(36f, f.Height, "Footer.Height");
    }

    [Fact]
    public void Login_EmailMode_RowsStackTopDown_WithoutOverlap()
    {
        UixLoginScreenRects r = Login(totp: false);
        Near(r.Title.Bottom + UixLoginScreenLayout.RowGap, r.EmailLabel.Y, "EmailLabel.Y");
        Near(r.EmailLabel.Bottom + UixLoginScreenLayout.LabelGap, r.Email.Y, "Email.Y");
        Near(r.Email.Bottom + UixLoginScreenLayout.RowGap, r.PasswordLabel.Y, "PasswordLabel.Y");
        Near(r.PasswordLabel.Bottom + UixLoginScreenLayout.LabelGap, r.Password.Y, "Password.Y");
        Near(r.Password.Bottom + UixLoginScreenLayout.LabelGap, r.Forgot.Y, "Forgot.Y");
        Near(r.Forgot.Bottom + UixLoginScreenLayout.RowGap, r.Status.Y, "Status.Y");
        Near(r.Status.Bottom + UixLoginScreenLayout.RowGap, r.FooterTop, "FooterTop");
        Near(r.Password.Right, r.Forgot.Right, "Forgot right-aligned with the field");
    }

    [Fact]
    public void Login_EmailMode_NarrowCard_StacksFooter_ClampsForgot()
    {
        // inner 160: Quit 80 + gap 8 + Login 90 = 178 > 160 -> stacked, primary (Login) on top, Quit last.
        UixLoginScreenRects r = Login(totp: false, cardWidth: 200f);
        Near(200f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 160f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 78f, 160f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 146f, 160f, 34f), r.Password, "Password");
        NearRect(new UixRect(60f, 184f, 120f, 28f), r.Forgot, "Forgot");
        NearRect(new UixRect(20f, 224f, 160f, 44f), r.Status, "Status");
        Near(280f, r.FooterTop, "FooterTop");
        Assert.True(r.Footer.Stacked);
        NearRect(new UixRect(20f, 0f, 160f, 36f), r.Footer.Right[0], "Login");
        NearRect(new UixRect(20f, 44f, 160f, 36f), r.Footer.Left, "Quit");
        Near(80f, r.Footer.Height, "Footer.Height");
        Near(380f, r.Height, "Height");
    }

    [Fact]
    public void Login_EmailMode_ForgotWiderThanInner_ClampedToInnerWidth()
    {
        // inner 100 (card 140): Forgot 120 -> 100 wide at the left padding.
        UixLoginScreenRects r = Login(totp: false, cardWidth: 140f);
        NearRect(new UixRect(20f, 184f, 100f, 28f), r.Forgot, "Forgot");
    }

    // ---------- Login, TOTP mode ----------

    [Fact]
    public void Login_TotpMode_DefaultCard_Rects()
    {
        UixLoginScreenRects r = Login(totp: true);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 18f), r.TotpLabel, "TotpLabel");
        NearRect(new UixRect(20f, 78f, 160f, 34f), r.Totp, "Totp");
        NearRect(new UixRect(20f, 124f, 440f, 44f), r.Status, "Status");
        Assert.Equal(default, r.EmailLabel);
        Assert.Equal(default, r.Email);
        Assert.Equal(default, r.PasswordLabel);
        Assert.Equal(default, r.Password);
        Assert.Equal(default, r.Forgot);
        Near(180f, r.FooterTop, "FooterTop");
        Assert.False(r.Footer.Stacked);
        NearRect(new UixRect(370f, 0f, 90f, 36f), r.Footer.Right[0], "Login");
        NearRect(new UixRect(20f, 0f, 80f, 36f), r.Footer.Left, "Quit");
        Near(236f, r.Height, "Height");
    }

    [Fact]
    public void Login_TotpMode_NarrowCard_TotpFieldClampedToInner()
    {
        // inner 110 (card 150) < TotpFieldWidth 160; footer 178 > 110 -> stacked (80 high).
        UixLoginScreenRects r = Login(totp: true, cardWidth: 150f);
        NearRect(new UixRect(20f, 78f, 110f, 34f), r.Totp, "Totp");
        Near(180f, r.FooterTop, "FooterTop");
        Assert.True(r.Footer.Stacked);
        Near(280f, r.Height, "Height");
    }

    // ---------- Update ----------

    [Fact]
    public void Update_DefaultCard_Rects_CancelRightNoLeft()
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(24f, 36f, 90f);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 440f, 66f), r.Status, "Status");
        Near(134f, r.FooterTop, "FooterTop");
        Assert.False(r.Footer.Stacked);
        Assert.Single(r.Footer.Right);
        NearRect(new UixRect(370f, 0f, 90f, 36f), r.Footer.Right[0], "Cancel");
        NearRect(new UixRect(20f, 0f, 0f, 0f), r.Footer.Left, "Left (none)");
        Near(36f, r.Footer.Height, "Footer.Height");
        Near(190f, r.Height, "Height");
    }

    // ---------- Height invariant ----------

    public static IEnumerable<object[]> CardWidths() => new[]
    {
        new object[] { 480f }, new object[] { 300f }, new object[] { 200f }, new object[] { 150f }, new object[] { 40f }, new object[] { 0f },
    };

    [Theory]
    [MemberData(nameof(CardWidths))]
    public void Height_IsFooterTopPlusFooterPlusPadding(float cardWidth)
    {
        foreach (bool totp in new[] { false, true })
        {
            UixLoginScreenRects r = Login(totp, cardWidth);
            Near(r.FooterTop + r.Footer.Height + UixLoginScreenLayout.Padding, r.Height, $"login totp={totp} card={cardWidth}");
            Near(r.Status.Bottom + UixLoginScreenLayout.RowGap, r.FooterTop, $"login totp={totp} card={cardWidth} FooterTop");
        }
        UixUpdateScreenRects u = UixLoginScreenLayout.Update(TitleH, ButtonH, 90f, cardWidth);
        Near(u.FooterTop + u.Footer.Height + UixLoginScreenLayout.Padding, u.Height, $"update card={cardWidth}");
        Near(u.Status.Bottom + UixLoginScreenLayout.RowGap, u.FooterTop, $"update card={cardWidth} FooterTop");
    }

    // ---------- Non-finite / negative inputs count as 0 ----------

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-5f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Login_BadHeightsAndWidths_CountAsZero(float bad)
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(false, bad, bad, bad, bad, bad, bad, bad);
        Near(480f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 440f, 0f), r.Title, "Title");
        NearRect(new UixRect(20f, 32f, 440f, 0f), r.EmailLabel, "EmailLabel");
        NearRect(new UixRect(20f, 36f, 440f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 82f, 440f, 0f), r.PasswordLabel, "PasswordLabel");
        NearRect(new UixRect(20f, 86f, 440f, 34f), r.Password, "Password");
        NearRect(new UixRect(460f, 124f, 0f, 0f), r.Forgot, "Forgot");
        NearRect(new UixRect(20f, 136f, 440f, 44f), r.Status, "Status");
        Near(192f, r.FooterTop, "FooterTop");
        Assert.False(r.Footer.Stacked);
        NearRect(new UixRect(460f, 0f, 0f, 0f), r.Footer.Right[0], "Login");
        NearRect(new UixRect(20f, 0f, 0f, 0f), r.Footer.Left, "Quit");
        Near(0f, r.Footer.Height, "Footer.Height");
        Near(212f, r.Height, "Height");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    public void Login_Totp_BadHeights_CountAsZero(float bad)
    {
        UixLoginScreenRects r = UixLoginScreenLayout.Login(true, bad, bad, ForgotW, ForgotH, ButtonH, QuitW, LoginW);
        NearRect(new UixRect(20f, 20f, 440f, 0f), r.Title, "Title");
        NearRect(new UixRect(20f, 32f, 440f, 0f), r.TotpLabel, "TotpLabel");
        NearRect(new UixRect(20f, 36f, 160f, 34f), r.Totp, "Totp");
        NearRect(new UixRect(20f, 82f, 440f, 44f), r.Status, "Status");
        Near(138f, r.FooterTop, "FooterTop");
        Near(194f, r.Height, "Height");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-480f)]
    [InlineData(float.NegativeInfinity)]
    public void Login_BadCardWidth_CountsAsZero(float bad)
    {
        // Width 0, inner 0: every row 0 wide; the footer cannot fit and stacks (Login 36, gap 8, Quit 36).
        UixLoginScreenRects r = Login(totp: false, cardWidth: bad);
        Near(0f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 0f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 78f, 0f, 34f), r.Email, "Email");
        NearRect(new UixRect(20f, 184f, 0f, 28f), r.Forgot, "Forgot");
        NearRect(new UixRect(20f, 224f, 0f, 44f), r.Status, "Status");
        Assert.True(r.Footer.Stacked);
        NearRect(new UixRect(20f, 0f, 0f, 36f), r.Footer.Right[0], "Login");
        NearRect(new UixRect(20f, 44f, 0f, 36f), r.Footer.Left, "Quit");
        Near(380f, r.Height, "Height");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-3f)]
    [InlineData(float.PositiveInfinity)]
    public void Update_BadInputs_CountAsZero(float bad)
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(bad, bad, bad);
        NearRect(new UixRect(20f, 20f, 440f, 0f), r.Title, "Title");
        NearRect(new UixRect(20f, 32f, 440f, 66f), r.Status, "Status");
        Near(110f, r.FooterTop, "FooterTop");
        NearRect(new UixRect(460f, 0f, 0f, 0f), r.Footer.Right[0], "Cancel");
        Near(0f, r.Footer.Height, "Footer.Height");
        Near(130f, r.Height, "Height");
    }

    [Fact]
    public void Update_BadCardWidth_CountsAsZero()
    {
        UixUpdateScreenRects r = UixLoginScreenLayout.Update(TitleH, ButtonH, 90f, float.NaN);
        Near(0f, r.Width, "Width");
        NearRect(new UixRect(20f, 20f, 0f, 24f), r.Title, "Title");
        NearRect(new UixRect(20f, 56f, 0f, 66f), r.Status, "Status");
        // Cancel 90 > inner 0 -> stacked: one full-width (0) row.
        Assert.True(r.Footer.Stacked);
        NearRect(new UixRect(20f, 0f, 0f, 36f), r.Footer.Right[0], "Cancel");
        Near(36f, r.Footer.Height, "Footer.Height");
        Near(190f, r.Height, "Height");
    }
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
