using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic title cards (FEAT-0078), the messages: <see cref="UixTitleCardText"/> (VTML to plain, template match),
/// <see cref="UixWelcomeText"/> (vanilla default detection, replacement title), <see cref="UixWelcomeWatch"/> (picking the join welcome
/// line), <see cref="UixStormMessages"/> (classifying the vanilla storm lines, the has-begun keys) and <see cref="UixStormStateWatch"/>
/// (the storm-began edge after the grace).
/// </summary>
public class UixTitleCardMessagesTests
{
    private static readonly string?[] EnglishOnly = { UixWelcomeText.VanillaEnglishTemplate };

    private const string GermanWelcome = "Willkommen {0}, mögest du gut überleben und gedeihen";

    // ---------- UixTitleCardText.Plain ----------

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("plain text", "plain text")]
    [InlineData("<font color=\"#ff0000\">Hello</font> world", "Hello world")]
    [InlineData("<strong>bold</strong><i>italic</i>", "bold italic")]
    [InlineData("line one<br>line two", "line one line two")]
    [InlineData("line one<br/>line two", "line one line two")]
    [InlineData("<a href=\"https://x\">link</a>!", "link !")]
    [InlineData("  a \n\t  b  ", "a b")]
    [InlineData("<icon name=\"x\"></icon>", "")]
    public void Plain_StripsTags_CollapsesWhitespace(string? vtml, string expected)
    {
        Assert.Equal(expected, UixTitleCardText.Plain(vtml));
    }

    [Theory]
    [InlineData("&lt;tag&gt;", "<tag>")]
    [InlineData("&quot;quoted&quot;", "\"quoted\"")]
    [InlineData("it&apos;s", "it's")]
    [InlineData("a&nbsp;b", "a b")]
    [InlineData("salt &amp; pepper", "salt & pepper")]
    [InlineData("&amp;lt;", "&lt;")] // &amp; decodes last: no double decode
    [InlineData("<b>1 &lt; 2</b>", "1 < 2")]
    public void Plain_DecodesEntities(string vtml, string expected)
    {
        Assert.Equal(expected, UixTitleCardText.Plain(vtml));
    }

    // ---------- UixTitleCardText.MatchesTemplate ----------

    [Theory]
    [InlineData("Welcome Bob, may you survive well and prosper", "Welcome {0}, may you survive well and prosper")]
    [InlineData("Welcome Some Long Name 123, may you survive well and prosper", "Welcome {0}, may you survive well and prosper")]
    [InlineData("3 days until the first temporal storm.", "{0} days until the first temporal storm.")]
    [InlineData("3.5 days until the first temporal storm.", "{0:0.##} days until the first temporal storm.")]
    [InlineData("12 days until the first temporal storm.", "{0:N0} days until the first temporal storm.")]
    [InlineData("x   7 y", "x {0,5} y")]
    [InlineData("Hello Tyron!", "Hello {playername}!")]
    [InlineData("Hello Tyron!", "Hello {PlayerName}!")]
    [InlineData("Alice and Bob", "{0} and {1}")]
    public void MatchesTemplate_Placeholders(string message, string template)
    {
        Assert.True(UixTitleCardText.MatchesTemplate(message, template), $"'{message}' vs '{template}'");
    }

    [Theory]
    [InlineData("WELCOME BOB, MAY YOU SURVIVE WELL AND PROSPER")]
    [InlineData("welcome bob, may you survive well and prosper")]
    [InlineData("Welcome   Bob,\n may  you survive\twell and prosper")]
    [InlineData("  Welcome Bob, may you survive well and prosper  ")]
    public void MatchesTemplate_CaseInsensitive_WhitespaceCollapsed(string message)
    {
        Assert.True(UixTitleCardText.MatchesTemplate(message, UixWelcomeText.VanillaEnglishTemplate));
        Assert.True(UixTitleCardText.MatchesTemplate("Welcome Bob, may you survive well and prosper",
            "  Welcome  {0},\r\n may you   survive well and prosper "));
    }

    [Theory]
    [InlineData("Welcome Bob, may you survive well and prosper!", "Welcome {0}, may you survive well and prosper")]
    [InlineData("Oh, Welcome Bob, may you survive well and prosper", "Welcome {0}, may you survive well and prosper")]
    [InlineData("Welcome to my server", "Welcome {0}, may you survive well and prosper")]
    [InlineData("axb c", "a.b {0}")] // regex metacharacters are literal
    [InlineData("x foo y", "x {abc} y")] // a non-placeholder brace pair is literal
    [InlineData("anything", "")]
    [InlineData("anything", "   ")]
    [InlineData("anything", null)]
    [InlineData(null, "{0}")]
    public void MatchesTemplate_NoMatch(string? message, string? template)
    {
        Assert.False(UixTitleCardText.MatchesTemplate(message, template), $"'{message}' vs '{template}'");
    }

    [Fact]
    public void MatchesTemplate_LiteralBracesAndMetacharacters_MatchThemselves()
    {
        Assert.True(UixTitleCardText.MatchesTemplate("x {abc} y", "x {abc} y"));
        Assert.True(UixTitleCardText.MatchesTemplate("a.b (c) 4", "a.b (c) {0}"));
        Assert.True(UixTitleCardText.MatchesTemplate("open { brace", "open { brace"));
    }

    // ---------- UixWelcomeText ----------

    [Fact]
    public void Welcome_Constants()
    {
        Assert.Equal("survive-and-star-trek", UixWelcomeText.VanillaLangKey);
        Assert.Equal("Welcome {0}, may you survive well and prosper", UixWelcomeText.VanillaEnglishTemplate);
        Assert.Equal("titlecard-welcome", UixWelcomeText.ReplacementLangKey);
        Assert.Equal("Survive and then Prosper, {0}", UixWelcomeText.ReplacementFallback);
    }

    [Theory]
    [InlineData("Tyron")]
    [InlineData("a")]
    [InlineData("Player_With-Odd.Chars123")]
    [InlineData("Two Words")]
    [InlineData("{0}")]
    public void IsVanillaDefault_AnyPlayerName(string name)
    {
        string message = string.Format(UixWelcomeText.VanillaEnglishTemplate, name);
        Assert.True(UixWelcomeText.IsVanillaDefault(message, EnglishOnly), message);
        Assert.True(UixWelcomeText.IsVanillaDefault("<strong>" + message + "</strong>", EnglishOnly), message);
    }

    [Fact]
    public void IsVanillaDefault_AnyCandidateTemplate()
    {
        string german = string.Format(GermanWelcome, "Bob");
        Assert.False(UixWelcomeText.IsVanillaDefault(german, EnglishOnly));
        Assert.True(UixWelcomeText.IsVanillaDefault(german, new[] { GermanWelcome, UixWelcomeText.VanillaEnglishTemplate }));
        Assert.True(UixWelcomeText.IsVanillaDefault("Welcome Bob, may you survive well and prosper",
            new string?[] { null, "", GermanWelcome, UixWelcomeText.VanillaEnglishTemplate }));
    }

    [Fact]
    public void IsVanillaDefault_CustomOrMissingInput_False()
    {
        Assert.False(UixWelcomeText.IsVanillaDefault("Welcome to the server, read the rules!", EnglishOnly));
        Assert.False(UixWelcomeText.IsVanillaDefault("Welcome Bob, may you survive well and prosper. Rules: /rules", EnglishOnly));
        Assert.False(UixWelcomeText.IsVanillaDefault(null, EnglishOnly));
        Assert.False(UixWelcomeText.IsVanillaDefault("Welcome Bob, may you survive well and prosper", null));
        Assert.False(UixWelcomeText.IsVanillaDefault("Welcome Bob, may you survive well and prosper", Array.Empty<string?>()));
        Assert.False(UixWelcomeText.IsVanillaDefault("", EnglishOnly));
    }

    [Fact]
    public void Resolve_VanillaDefault_Replaced_WhenReplaceDefault()
    {
        UixWelcomeResolution r = UixWelcomeText.Resolve("Welcome Bob, may you survive well and prosper", "Bob", EnglishOnly, true,
            UixWelcomeText.ReplacementFallback);
        Assert.True(r.IsVanillaDefault);
        Assert.NotNull(r.Card);
        Assert.Equal("Survive and then Prosper, Bob", r.Card!.Title);
        Assert.Null(r.Card.Subtitle);
        Assert.False(r.Card.HasSubtitle);
        Assert.Equal(UixTitleCardKind.Welcome, r.Card.Kind);
    }

    [Fact]
    public void Resolve_VanillaDefault_TitleIsReplacementTitle_NoSubtitle()
    {
        const string msg = "Welcome Bob, may you survive well and prosper";
        Assert.Equal("Custom title", UixWelcomeText.Resolve(msg, "Bob", EnglishOnly, true, "  Custom title  ").Card!.Title);
        Assert.Equal("Hail, Bob", UixWelcomeText.Resolve(msg, " Bob ", EnglishOnly, true, "Hail, {0}").Card!.Title);
        Assert.Equal("Survive and then Prosper, Bob", UixWelcomeText.Resolve(msg, "Bob", EnglishOnly, true, null).Card!.Title);
        Assert.Equal("Survive and then Prosper, Bob", UixWelcomeText.Resolve(msg, "Bob", EnglishOnly, true, "   ").Card!.Title);
        Assert.Equal("Survive and then Prosper, Bob", UixWelcomeText.Resolve(msg, "Bob", EnglishOnly, true, "{1}").Card!.Title);
        Assert.Equal("Survive and then Prosper",
            UixWelcomeText.Resolve(msg, null, EnglishOnly, true, "Survive and then Prosper, {0}").Card!.Title);
        foreach (string? template in new[] { null, "t", "Hail, {0}", "{1}" })
        {
            UixWelcomeResolution r = UixWelcomeText.Resolve(msg, "Bob", EnglishOnly, true, template);
            Assert.True(r.IsVanillaDefault);
            Assert.Null(r.Card!.Subtitle);
            Assert.Equal(UixTitleCardKind.Welcome, r.Card.Kind);
        }
    }

    [Fact]
    public void Resolve_VanillaDefault_KeepsVanillaText_WhenNotReplaceDefault()
    {
        UixWelcomeResolution r = UixWelcomeText.Resolve("<font color=\"#fff\">Welcome Bob, may you survive well and prosper</font>", "Bob",
            EnglishOnly, false, UixWelcomeText.ReplacementFallback);
        Assert.True(r.IsVanillaDefault);
        Assert.Equal("Welcome Bob, may you survive well and prosper", r.Card!.Title);
        Assert.Null(r.Card.Subtitle);
        Assert.Equal(UixTitleCardKind.Welcome, r.Card.Kind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Resolve_CustomMessage_PassesThroughAsIs(bool replaceDefault)
    {
        UixWelcomeResolution r = UixWelcomeText.Resolve("<strong>Welcome to Riverlands</strong> &amp; have fun", "Bob", EnglishOnly,
            replaceDefault, UixWelcomeText.ReplacementFallback);
        Assert.False(r.IsVanillaDefault);
        Assert.Equal("Welcome to Riverlands & have fun", r.Card!.Title);
        Assert.Null(r.Card.Subtitle);
        Assert.Equal(UixTitleCardKind.Welcome, r.Card.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<br>")]
    public void Resolve_BlankMessage_NoCard(string? message)
    {
        UixWelcomeResolution r = UixWelcomeText.Resolve(message, "Bob", EnglishOnly, true, UixWelcomeText.ReplacementFallback);
        Assert.Null(r.Card);
        Assert.False(r.IsVanillaDefault);
    }

    // ---------- UixWelcomeText.ReplacementTitle ----------

    [Theory]
    [InlineData("Survive and then Prosper, {0}", "Bob", "Survive and then Prosper, Bob")]
    [InlineData("Survive and then Prosper, {0}", "  Bob  ", "Survive and then Prosper, Bob")]
    [InlineData("{0}", "Bob", "Bob")]
    [InlineData("  Hail, {0}!  ", "Bob", "Hail, Bob!")]
    [InlineData("No placeholder", "Bob", "No placeholder")]
    [InlineData("{0} / {0}", "Two Words", "Two Words / Two Words")]
    public void ReplacementTitle_FormatsTheTrimmedName(string template, string name, string expected)
    {
        Assert.Equal(expected, UixWelcomeText.ReplacementTitle(template, name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReplacementTitle_NoName_TrailingSeparatorTrimmed(string? name)
    {
        Assert.Equal("Survive and then Prosper", UixWelcomeText.ReplacementTitle("Survive and then Prosper, {0}", name));
        Assert.Equal("Hail", UixWelcomeText.ReplacementTitle("Hail; {0}", name));
        Assert.Equal("Hail", UixWelcomeText.ReplacementTitle("Hail: {0}", name));
        Assert.Equal("Hail", UixWelcomeText.ReplacementTitle("Hail ,;: {0}", name));
        Assert.Equal("No placeholder", UixWelcomeText.ReplacementTitle("No placeholder", name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReplacementTitle_BlankTemplate_FallsBack(string? template)
    {
        Assert.Equal("Survive and then Prosper, Bob", UixWelcomeText.ReplacementTitle(template, "Bob"));
        Assert.Equal("Survive and then Prosper", UixWelcomeText.ReplacementTitle(template, null));
    }

    [Theory]
    [InlineData("{1}")]
    [InlineData("{0")]
    [InlineData("oops }")]
    public void ReplacementTitle_BadTemplate_FallsBack(string template)
    {
        Assert.Equal("Survive and then Prosper, Bob", UixWelcomeText.ReplacementTitle(template, "Bob"));
        Assert.Equal("Survive and then Prosper", UixWelcomeText.ReplacementTitle(template, ""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReplacementTitle_PlaceholderOnly_NoName_FallsBackTrimmed(string? name)
    {
        Assert.Equal("Survive and then Prosper", UixWelcomeText.ReplacementTitle("{0}", name));
        Assert.Equal("Survive and then Prosper", UixWelcomeText.ReplacementTitle("  {0} ,", name));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("{0}", null)]
    [InlineData("{1}", "  ")]
    [InlineData(",", null)]
    public void ReplacementTitle_NeverBlank(string? template, string? name)
    {
        Assert.False(string.IsNullOrWhiteSpace(UixWelcomeText.ReplacementTitle(template, name)));
    }

    [Fact]
    public void LangFile_HasTheWelcomeAndStormKeys_WithTheFallbacks()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "en.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        Dictionary<string, string> lang = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        Assert.Equal(UixWelcomeText.ReplacementFallback, lang[UixWelcomeText.ReplacementLangKey]);
        Assert.Equal(UixWelcomeText.ReplacementFallback, lang["titlecard-welcome"]);
        Assert.False(lang.ContainsKey("titlecard-welcome-subtitle"), "titlecard-welcome-subtitle was removed");
        foreach (UixStormStrength s in Enum.GetValues<UixStormStrength>())
        {
            Assert.Equal(UixStormMessages.ActiveFallback(s), lang[UixStormMessages.ActiveLangKey(s)]);
        }
    }

    // ---------- UixWelcomeWatch ----------

    private static UixWelcomeWatch Armed(double at = 100d)
    {
        var w = new UixWelcomeWatch();
        w.Arm(at);
        Assert.Equal(UixWelcomeWatchState.Armed, w.State);
        return w;
    }

    [Fact]
    public void WelcomeWatch_WindowConstant()
    {
        Assert.Equal(15f, UixWelcomeWatch.WindowSeconds);
    }

    [Fact]
    public void WelcomeWatch_BeforeArm_RejectsAndStaysWaiting()
    {
        var w = new UixWelcomeWatch();
        Assert.Equal(UixWelcomeWatchState.Waiting, w.State);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 1d));
        Assert.Equal(UixWelcomeWatchState.Waiting, w.State);
    }

    [Fact]
    public void WelcomeWatch_AcceptsTheFirstGeneralNotificationWithoutData_ThenDone()
    {
        UixWelcomeWatch w = Armed();
        Assert.True(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 101d));
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 101.5d));
    }

    [Fact]
    public void WelcomeWatch_EmptyDataCountsAsNone()
    {
        Assert.True(Armed().Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, "", 100d));
    }

    public static IEnumerable<object?[]> OtherLines() => new[]
    {
        new object?[] { GlobalConstants.GeneralChatGroup + 7, EnumChatType.Notification, null },
        new object?[] { GlobalConstants.AllChatGroups, EnumChatType.Notification, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.OthersMessage, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.OwnMessage, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.CommandSuccess, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.CommandError, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.JoinLeave, null },
        new object?[] { GlobalConstants.GeneralChatGroup, EnumChatType.Notification, "from:123" },
    };

    [Theory]
    [MemberData(nameof(OtherLines))]
    public void WelcomeWatch_OtherLines_Rejected_StayArmed(int group, EnumChatType type, string? data)
    {
        UixWelcomeWatch w = Armed();
        Assert.False(w.Offer(group, type, data, 101d));
        Assert.Equal(UixWelcomeWatchState.Armed, w.State);
        // The welcome after an unrelated line is still taken.
        Assert.True(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 102d));
    }

    [Fact]
    public void WelcomeWatch_AtTheWindowEdge_Accepted()
    {
        Assert.True(Armed(100d).Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 115d));
    }

    [Fact]
    public void WelcomeWatch_AfterTheWindow_RejectedAndDone()
    {
        UixWelcomeWatch w = Armed(100d);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 115.01d));
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 101d));
    }

    [Fact]
    public void WelcomeWatch_LateLineOfAnotherKind_AlsoEndsTheWatch()
    {
        UixWelcomeWatch w = Armed(100d);
        Assert.False(w.Offer(5, EnumChatType.OthersMessage, null, 200d));
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void WelcomeWatch_NonFiniteNow_RejectedAndDone(double now)
    {
        UixWelcomeWatch w = Armed(100d);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, now));
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
    }

    [Fact]
    public void WelcomeWatch_SecondArm_DoesNotMoveTheWindow()
    {
        UixWelcomeWatch w = Armed(100d);
        w.Arm(200d);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 205d)); // 105 s after the first Arm
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
    }

    [Fact]
    public void WelcomeWatch_ArmAfterDone_StaysDone_ResetStartsOver()
    {
        UixWelcomeWatch w = Armed(100d);
        Assert.True(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 100d));
        w.Arm(300d);
        Assert.Equal(UixWelcomeWatchState.Done, w.State);
        Assert.False(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 300d));

        w.Reset();
        Assert.Equal(UixWelcomeWatchState.Waiting, w.State);
        w.Arm(400d);
        Assert.True(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 410d));
    }

    [Fact]
    public void WelcomeWatch_NonFiniteArm_CountsAsZero()
    {
        var w = new UixWelcomeWatch();
        w.Arm(double.NaN);
        Assert.Equal(UixWelcomeWatchState.Armed, w.State);
        Assert.True(w.Offer(GlobalConstants.GeneralChatGroup, EnumChatType.Notification, null, 10d));
    }

    // ---------- UixStormMessages.Classify ----------

    [Fact]
    public void Storm_VanillaKeys_ListAndFirstStormKey()
    {
        Assert.Equal("{0} days until the first temporal storm.", UixStormMessages.FirstStormKey);
        Assert.Equal(8, UixStormMessages.VanillaKeys.Count);
        Assert.Equal(3, UixStormMessages.VanillaKeys.Count(k => k.Kind == UixStormMessageKind.Approaching));
        Assert.Equal(3, UixStormMessages.VanillaKeys.Count(k => k.Kind == UixStormMessageKind.Imminent));
        Assert.Single(UixStormMessages.VanillaKeys, k => k.Kind == UixStormMessageKind.Waning);
        Assert.Single(UixStormMessages.VanillaKeys, k => k.Kind == UixStormMessageKind.FirstStormCountdown && k.Key == UixStormMessages.FirstStormKey);
        Assert.DoesNotContain(UixStormMessages.VanillaKeys, k => k.Kind == UixStormMessageKind.Active);
    }

    [Theory]
    [InlineData("A light temporal storm is approaching", UixStormMessageKind.Approaching)]
    [InlineData("A medium temporal storm is approaching", UixStormMessageKind.Approaching)]
    [InlineData("A heavy temporal storm is approaching", UixStormMessageKind.Approaching)]
    [InlineData("A light temporal storm is imminent", UixStormMessageKind.Imminent)]
    [InlineData("A medium temporal storm is imminent", UixStormMessageKind.Imminent)]
    [InlineData("A heavy temporal storm is imminent", UixStormMessageKind.Imminent)]
    [InlineData("The temporal storm seems to be waning", UixStormMessageKind.Waning)]
    [InlineData("5 days until the first temporal storm.", UixStormMessageKind.FirstStormCountdown)]
    [InlineData("12 days until the first temporal storm.", UixStormMessageKind.FirstStormCountdown)]
    [InlineData("<font color=\"#ff6\">A HEAVY temporal storm is imminent</font>", UixStormMessageKind.Imminent)]
    [InlineData("  the temporal  storm seems to be WANING ", UixStormMessageKind.Waning)]
    public void Classify_VanillaEnglishLines(string message, UixStormMessageKind expected)
    {
        Assert.Equal(expected, UixStormMessages.Classify(message, EnumChatType.Notification, null));
        Assert.Equal(expected, UixStormMessages.Classify(message, EnumChatType.Notification, key => key));
    }

    [Theory]
    [InlineData("Hello world")]
    [InlineData("A temporal storm is approaching")]
    [InlineData("A light temporal storm is approaching!")]
    [InlineData("Warning: A light temporal storm is approaching")]
    [InlineData("A light temporal storm has begun")]
    [InlineData("days until the first temporal storm.")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Classify_OtherChat_Null(string? message)
    {
        Assert.Null(UixStormMessages.Classify(message, EnumChatType.Notification, Translations));
    }

    [Theory]
    [InlineData(EnumChatType.OthersMessage)]
    [InlineData(EnumChatType.OwnMessage)]
    [InlineData(EnumChatType.CommandSuccess)]
    [InlineData(EnumChatType.CommandError)]
    [InlineData(EnumChatType.JoinLeave)]
    public void Classify_NotANotification_Null(EnumChatType type)
    {
        Assert.Null(UixStormMessages.Classify("A heavy temporal storm is imminent", type, null));
    }

    private static readonly Dictionary<string, string> German = new()
    {
        ["A light temporal storm is approaching"] = "Ein leichter temporaler Sturm zieht auf",
        ["A heavy temporal storm is imminent"] = "Ein <strong>schwerer</strong> temporaler Sturm steht unmittelbar bevor",
        ["The temporal storm seems to be waning"] = "Der temporale Sturm scheint nachzulassen",
        [UixStormMessages.FirstStormKey] = "Noch {0} Tage bis zum ersten temporalen Sturm.",
    };

    private static string? Translations(string key) => German.TryGetValue(key, out string? t) ? t : key;

    [Theory]
    [InlineData("Ein leichter temporaler Sturm zieht auf", UixStormMessageKind.Approaching)]
    [InlineData("Ein schwerer temporaler Sturm steht unmittelbar bevor", UixStormMessageKind.Imminent)]
    [InlineData("Der temporale Sturm scheint nachzulassen", UixStormMessageKind.Waning)]
    [InlineData("Noch 3 Tage bis zum ersten temporalen Sturm.", UixStormMessageKind.FirstStormCountdown)]
    [InlineData("A medium temporal storm is approaching", UixStormMessageKind.Approaching)] // the English key still counts
    public void Classify_WithTranslate_MatchesTheClientTranslation(string message, UixStormMessageKind expected)
    {
        Assert.Equal(expected, UixStormMessages.Classify(message, EnumChatType.Notification, Translations));
    }

    [Fact]
    public void Classify_WithoutTranslate_TranslatedLineIsNotRecognised()
    {
        Assert.Null(UixStormMessages.Classify("Ein leichter temporaler Sturm zieht auf", EnumChatType.Notification, null));
        Assert.Null(UixStormMessages.Classify("Ein leichter temporaler Sturm zieht auf", EnumChatType.Notification, _ => null));
    }

    [Fact]
    public void Classify_ThrowingTranslate_FallsBackToTheKeys()
    {
        static string? Throws(string key) => throw new InvalidOperationException("lang not loaded");
        Assert.Equal(UixStormMessageKind.Waning,
            UixStormMessages.Classify("The temporal storm seems to be waning", EnumChatType.Notification, Throws));
        Assert.Null(UixStormMessages.Classify("Der temporale Sturm scheint nachzulassen", EnumChatType.Notification, Throws));
    }

    // ---------- UixStormMessages.CardFor / ActiveLangKey / ActiveFallback ----------

    [Fact]
    public void CardFor_PlainText_StormKind_NoSubtitle()
    {
        UixTitleCard? card = UixStormMessages.CardFor("<font color=\"#f00\">A heavy temporal storm is imminent</font>");
        Assert.NotNull(card);
        Assert.Equal("A heavy temporal storm is imminent", card!.Title);
        Assert.Null(card.Subtitle);
        Assert.False(card.HasSubtitle);
        Assert.Equal(UixTitleCardKind.Storm, card.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("<br>")]
    public void CardFor_Blank_Null(string? message)
    {
        Assert.Null(UixStormMessages.CardFor(message));
    }

    [Theory]
    [InlineData(UixStormStrength.Light, "titlecard-storm-active-light", "A light temporal storm has begun")]
    [InlineData(UixStormStrength.Medium, "titlecard-storm-active-medium", "A medium temporal storm has begun")]
    [InlineData(UixStormStrength.Heavy, "titlecard-storm-active-heavy", "A heavy temporal storm has begun")]
    [InlineData((UixStormStrength)99, "titlecard-storm-active-light", "A light temporal storm has begun")]
    [InlineData((UixStormStrength)(-1), "titlecard-storm-active-light", "A light temporal storm has begun")]
    public void ActiveLangKeyAndFallback_PerStrength(UixStormStrength strength, string key, string fallback)
    {
        Assert.Equal(key, UixStormMessages.ActiveLangKey(strength));
        Assert.StartsWith(UixStormMessages.ActiveLangKeyPrefix, UixStormMessages.ActiveLangKey(strength));
        Assert.Equal(fallback, UixStormMessages.ActiveFallback(strength));
    }

    [Fact]
    public void StormStrength_MirrorsVanillaValues()
    {
        Assert.Equal(0, (int)UixStormStrength.Light);
        Assert.Equal(1, (int)UixStormStrength.Medium);
        Assert.Equal(2, (int)UixStormStrength.Heavy);
    }

    // ---------- UixStormStateWatch ----------

    [Fact]
    public void StormWatch_GraceConstant()
    {
        Assert.Equal(10f, UixStormStateWatch.GraceSeconds);
    }

    [Fact]
    public void StormWatch_Unarmed_NeverFires_TracksState()
    {
        var w = new UixStormStateWatch();
        Assert.False(w.Active);
        Assert.False(w.Observe(true, 1000d));
        Assert.True(w.Active);
        Assert.False(w.Observe(false, 1001d));
        Assert.False(w.Observe(true, 1002d));
    }

    [Fact]
    public void StormWatch_InactiveToActive_AfterGrace_FiresOnce()
    {
        var w = new UixStormStateWatch();
        w.Arm(0d);
        Assert.False(w.Observe(false, 11d));
        Assert.True(w.Observe(true, 12d));
        Assert.True(w.Active);
        Assert.False(w.Observe(true, 13d)); // stays active
        Assert.False(w.Observe(true, 500d));
        Assert.False(w.Observe(false, 600d)); // ends
        Assert.False(w.Active);
        Assert.True(w.Observe(true, 700d)); // the next storm
    }

    [Fact]
    public void StormWatch_ChangeInsideTheGrace_OnlyUpdatesTheReference()
    {
        var w = new UixStormStateWatch();
        w.Arm(100d);
        Assert.False(w.Observe(true, 101d)); // the join packet brings a storm already raging
        Assert.True(w.Active);
        Assert.False(w.Observe(true, 130d)); // still the same storm after the grace
        Assert.False(w.Observe(false, 131d));
        Assert.True(w.Observe(true, 132d));
    }

    [Fact]
    public void StormWatch_InactiveToActive_InsideTheGrace_NoFire()
    {
        var w = new UixStormStateWatch();
        w.Arm(100d);
        Assert.False(w.Observe(false, 101d));
        Assert.False(w.Observe(true, 109.9d));
    }

    [Fact]
    public void StormWatch_ExactlyAtTheGrace_Fires()
    {
        var w = new UixStormStateWatch();
        w.Arm(100d);
        Assert.True(w.Observe(true, 110d));
    }

    [Fact]
    public void StormWatch_FirstArmWins_UntilReset()
    {
        var w = new UixStormStateWatch();
        w.Arm(0d);
        w.Arm(1000d);
        Assert.True(w.Observe(true, 10d));

        w.Reset();
        Assert.False(w.Active);
        Assert.False(w.Observe(false, 11d));
        Assert.False(w.Observe(true, 2000d)); // unarmed after the reset
        Assert.False(w.Observe(false, 2001d));
        w.Arm(2000d);
        Assert.False(w.Observe(true, 2005d)); // the new grace
        Assert.False(w.Observe(false, 2011d));
        Assert.True(w.Observe(true, 2012d));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void StormWatch_NonFiniteNow_NoFire_StateStillTracked(double now)
    {
        var w = new UixStormStateWatch();
        w.Arm(0d);
        Assert.False(w.Observe(true, now));
        Assert.True(w.Active);
    }

    [Fact]
    public void StormWatch_NonFiniteArm_CountsAsZero()
    {
        var w = new UixStormStateWatch();
        w.Arm(double.NaN);
        Assert.False(w.Observe(true, 9d));
        Assert.False(w.Observe(false, 9.5d));
        Assert.True(w.Observe(true, 10d));
    }
}
