using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The greeting box holds its text (<see cref="UixMainMenuScreenLayout.FitGreeting"/>): it grows upwards from its place, then the text
/// shrinks, then the box is hidden. Made-up text heights; <see cref="UixMainMenuGreetingLanguagesTests"/> has the real texts.
/// </summary>
public class UixMainMenuGreetingFitTests
{
    internal const float Aspect = 2322f / 1187f;
    private const float Eps = 0.01f;

    internal static readonly (float W, float H)[] Windows = { (1280f, 720f), (1920f, 1080f), (2560f, 1440f) };
    internal static readonly float[] Scales = { 1f, 1.375f, 2f };

    internal static UixMainMenuScreen Compute(float w, float h, float s, float greetingHeight = UixMainMenuScreenLayout.GreetingHeight)
        => UixMainMenuScreenLayout.Compute(w, h, s, 303f * s, 4, 44f, Aspect, greetingHeight);

    /// <summary>A text <paramref name="full"/> high at full size whose height goes with the font size.</summary>
    private static System.Func<float, float> Text(float full) => size => full * size / UixMainMenuScreenLayout.GreetingFontSize;

    public static IEnumerable<object[]> Sweep()
    {
        foreach ((float w, float h) in Windows.Concat(new[] { (2560f, 1080f), (3440f, 700f), (1920f, 400f), (1920f, 290f), (1920f, 240f), (3840f, 2160f) }))
        {
            foreach (float s in Scales)
            {
                yield return new object[] { w, h, s };
            }
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(100f)]
    [InlineData(170f)]
    [InlineData(float.NaN)]
    [InlineData(-5f)]
    public void ShortText_KeepsTheOldBox(float textHeight)
    {
        foreach ((float w, float h) in Windows)
        {
            foreach (float s in Scales)
            {
                UixMainMenuScreen before = Compute(w, h, s);
                UixGreetingFit fit = UixMainMenuScreenLayout.FitGreeting(before, s, _ => textHeight);
                Assert.Equal(UixGreetingFit.Default, fit);
                Assert.Equal(new UixGreetingFit(15f, 210f), fit);
                Assert.Equal(before.Greeting, Compute(w, h, s, fit.Height).Greeting);
                Assert.Equal(before.GreetingClose, Compute(w, h, s, fit.Height).GreetingClose);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void HigherBox_GrowsUpwards_NothingElseMoves(float w, float h, float s)
    {
        UixMainMenuScreen before = Compute(w, h, s);
        UixMainMenuScreen after = Compute(w, h, s, 377f);
        Assert.Equal(before.Bar, after.Bar);
        Assert.Equal(before.Buttons, after.Buttons);
        Assert.Equal(before.Credits, after.Credits);
        Assert.Equal(before.Logo, after.Logo);
        if (after.Greeting.Width <= 0f)
        {
            Assert.Equal(default, after.GreetingClose);
            return;
        }
        Assert.Equal(before.Greeting.X, after.Greeting.X);
        Assert.Equal(before.Greeting.Width, after.Greeting.Width);
        Assert.Equal(before.Greeting.Bottom, after.Greeting.Bottom, 1e-2f);
        Assert.Equal(377f * s, after.Greeting.Height, 1e-2f);
        // The close button stays in the top-right corner.
        Assert.Equal(before.GreetingClose.X, after.GreetingClose.X);
        Assert.Equal(before.GreetingClose.Y - before.Greeting.Y, after.GreetingClose.Y - after.Greeting.Y, 1e-2f);
        Assert.Equal(before.GreetingClose.Width, after.GreetingClose.Width);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(209f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_NeverLowerThanTheLeastHeight(float height)
        => Assert.Equal(Compute(1920f, 1080f, 1f).Greeting, Compute(1920f, 1080f, 1f, height).Greeting);

    /// <summary>Every shown box holds its text, stays below the top and above the bar, whatever the window and the text.</summary>
    [Theory]
    [MemberData(nameof(Sweep))]
    public void ShownBox_HoldsItsText(float w, float h, float s)
    {
        for (float full = 0f; full <= 900f; full += 30f)
        {
            UixMainMenuScreen screen = Compute(w, h, s);
            UixGreetingFit fit = UixMainMenuScreenLayout.FitGreeting(screen, s, Text(full));
            Assert.InRange(fit.FontSize, UixMainMenuScreenLayout.GreetingMinFontSize, UixMainMenuScreenLayout.GreetingFontSize);
            UixRect box = Compute(w, h, s, fit.Height).Greeting;
            if (box.Width <= 0f)
            {
                continue;
            }
            Assert.True(Text(full)(fit.FontSize) + 40f <= box.Height / s + Eps, $"text {full} at {fit.FontSize} in {box.Height / s}");
            Assert.True(box.Y >= 24f * s - Eps, $"top {box.Y}");
            Assert.Equal(screen.Bar.Y - 24f * s, box.Bottom, 1e-2f);
        }
    }

    [Fact]
    public void LongText_FullSizeBelowTheTitle_ThenSmaller_ThenOverTheTitle_ThenHidden()
    {
        // 2560 x 1080 at scale 2: 540 units, the bar's top at 508, the box's bottom at 484, the title's bottom at 173.3 (540 x 0.321).
        UixMainMenuScreen screen = Compute(2560f, 1080f, 2f);
        UixGreetingFit Fit(float full) => UixMainMenuScreenLayout.FitGreeting(screen, 2f, Text(full));
        Assert.Equal(new UixGreetingFit(15f, 310f), Fit(270f)); // room below the title: 310.7
        Assert.Equal(new UixGreetingFit(14.5f, 309f), Fit(278f));
        Assert.Equal(new UixGreetingFit(13f, 310f), Fit(311f));
        Assert.Equal(new UixGreetingFit(15f, 353f), Fit(313f)); // over the title rather than smaller than 13
        Assert.Equal(new UixGreetingFit(15f, 460f), Fit(420f)); // up to Top
        Assert.Equal(new UixGreetingFit(13f, 456f), Fit(480f));
        UixGreetingFit none = Fit(600f);
        Assert.Equal(13f, none.FontSize);
        Assert.Equal(default, Compute(2560f, 1080f, 2f, none.Height).Greeting);
    }

    /// <summary>Without a logo there is no title to stay clear of.</summary>
    [Fact]
    public void NoLogo_WholeRoom()
    {
        UixMainMenuScreen screen = UixMainMenuScreenLayout.Compute(2560f, 1080f, 2f, 606f, 4, 44f, 0f);
        Assert.Equal(new UixGreetingFit(15f, 440f), UixMainMenuScreenLayout.FitGreeting(screen, 2f, Text(400f)));
    }

    /// <summary>The letters of the shipped title image end where the constant says.</summary>
    [Fact]
    public void LogoTitleBottom_WithinTheImage() => Assert.Equal(381f / 1187f, UixMainMenuScreenLayout.LogoTitleBottom, 0.001f);

    [Theory]
    [InlineData(500f, 500f, 14f)]
    [InlineData(100f, 500f, 14f)]
    [InlineData(505f, 500f, 13.75f)]
    [InlineData(861f, 819f, 13.25f)]
    [InlineData(538f, 500f, 13f)]
    [InlineData(560f, 500f, 0f)]
    [InlineData(500f, 0f, 0f)]
    [InlineData(500f, -20f, 0f)]
    [InlineData(500f, float.NaN, 0f)]
    public void FitBarText_AsBigAsFits_OrZero(float width, float room, float expected)
        => Assert.Equal(expected, UixMainMenuScreenLayout.FitBarText(width, room, 14f, 13f));
}

/// <summary>The account line of the bottom bar: one line, every part separated (<see cref="UixMainMenuScreenLayout.AccountText"/>).</summary>
public class UixMainMenuAccountTextTests
{
    private const string Sep = UixMainMenuScreenLayout.BarSeparator;

    [Fact]
    public void English_LineBreakAndLinkGap_BecomeSeparators()
        => Assert.Equal(
            "<font lineHeight=\"1.15\">Logged in as Seggr" + Sep + "<a href=\"https://account.vintagestory.at\">Account Settings</a>" + Sep
                + "<a href=\"action://logout\">Logout</a></font>",
            UixMainMenuScreenLayout.AccountText("<font lineHeight=\"1.15\">Logged in as Seggr<br><a href=\"https://account.vintagestory.at\">Account Settings</a>"
                + "&nbsp;&nbsp;<a href=\"action://logout\">Logout</a></font>", null));

    [Theory]
    [InlineData("a<br>b", "a" + Sep + "b")]
    [InlineData("a<BR />b\nc", "a" + Sep + "b" + Sep + "c")]
    [InlineData("<a href=\"x\">1</a><a href=\"y\">2</a>", "<a href=\"x\">1</a>" + Sep + "<a href=\"y\">2</a>")]
    [InlineData("<a href=\"x\">1</a>  &nbsp; <A href=\"y\">2</A>", "<a href=\"x\">1</a>" + Sep + "<A href=\"y\">2</A>")]
    [InlineData("<a href=\"x\">1</a> or <a href=\"y\">2</a>", "<a href=\"x\">1</a> or <a href=\"y\">2</a>")]
    [InlineData("", "")]
    public void OtherForms(string vtml, string expected) => Assert.Equal(expected, UixMainMenuScreenLayout.AccountText(vtml, null));

    [Fact]
    public void Offline_AtTheEnd() => Assert.Equal("a" + Sep + "b" + Sep + "Offline Mode", UixMainMenuScreenLayout.AccountText("a<br>b", "Offline Mode"));

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => UixMainMenuScreenLayout.AccountText(null!, null));

    /// <summary>Every translation of the game gives one line with two links, a separator before each.</summary>
    [GameInstalledFact]
    public void EveryLanguage_OneLine_TwoSeparatedLinks()
    {
        foreach (string code in GameTexts.Languages())
        {
            string line = UixMainMenuScreenLayout.AccountText(GameTexts.Get(code, "mainmenu-loggedin"), null);
            Assert.False(Regex.IsMatch(line, @"<br|\n", RegexOptions.IgnoreCase), code + ": " + line);
            Assert.Equal(2, Regex.Matches(line, Regex.Escape(Sep) + "<a ").Count);
        }
    }
}

/// <summary>The real greeting of every game language, measured with the font the menu draws it in.</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixMainMenuGreetingLanguagesTests : IDisposable
{
    private readonly float savedScale = RuntimeEnv.GUIScale;
    private readonly string savedLocale = Lang.CurrentLocale;
    private readonly List<string> addedLanguages = new();
    private readonly List<string> addedFonts = new();

    public void Dispose()
    {
        RuntimeEnv.GUIScale = savedScale;
        SetLocale(savedLocale);
        foreach (string code in addedLanguages)
        {
            Lang.AvailableLanguages.Remove(code);
        }
        foreach (string file in addedFonts)
        {
            RemoveFontResourceEx(file, Private, 0);
        }
    }

    private const uint Private = 0x10;

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "AddFontResourceExW")]
    private static extern int AddFontResourceEx(string file, uint flags, nint reserved);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RemoveFontResourceExW")]
    private static extern bool RemoveFontResourceEx(string file, uint flags, nint reserved);

    private static void SetLocale(string locale)
        => typeof(Lang).GetProperty(nameof(Lang.CurrentLocale), BindingFlags.Static | BindingFlags.Public)!.SetValue(null, locale);

    /// <summary>A translation that only knows where lines break.</summary>
    public class LineBreaks : DispatchProxy
    {
        public EnumLinebreakBehavior Behavior { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name == "get_LineBreakBehavior" ? Behavior
                : targetMethod?.ReturnType is { IsValueType: true } type && type != typeof(void) ? Activator.CreateInstance(type) : null;
    }

    private void Load(string code)
    {
        if (!Lang.AvailableLanguages.ContainsKey(code))
        {
            var service = DispatchProxy.Create<ITranslationService, LineBreaks>();
            ((LineBreaks)(object)service).Behavior = code is "ja" or "ko" ? EnumLinebreakBehavior.AfterCharacter : EnumLinebreakBehavior.AfterWord;
            Lang.AvailableLanguages[code] = service;
            addedLanguages.Add(code);
        }
        SetLocale(code);
    }

    private void AddFonts()
    {
        string assets = Path.Combine(Path.GetDirectoryName(MainMenuApiGuardTests.FindModAssembly())!, "assets", "betteruix");
        foreach (string file in new[] { "fonts", "fonts-lang" }.SelectMany(d => Directory.EnumerateFiles(Path.Combine(assets, d), "*.*tf", SearchOption.AllDirectories)))
        {
            if (AddFontResourceEx(file, Private, 0) > 0)
            {
                addedFonts.Add(file);
            }
        }
        Assert.True(addedFonts.Count >= 14, $"Only {addedFonts.Count} fonts.");
    }

    private static UixTypography Typography(string code)
        => UixLanguageFonts.Decide(new UixLanguageFontInputs { Language = code, MainMenu = true }, font => font.Shipped ? null : UixLanguageFonts.NoFiles,
            _ => true, (_, _) => true).Apply(new UixTypography());

    private static (RichTextComponentBase[] Components, float Height) Text(string code, UixTypography typography, float size)
        => UixGreetingText.Create(FakeClientApi.Create(), GameTexts.Get(code, "mainmenu-greeting"),
            UixFonts.Create(typography, size, typography.BodyWeight).WithLineHeightMultiplier(UixMainMenuScreenLayout.GreetingLineHeight), 450.0);

    [GameInstalledFact]
    public void EveryLanguage_TextInsideItsBox_BoxClearOfEverything()
    {
        CrashReproHost.EnsureNativeCairo();
        AddFonts();
        string[] codes = GameTexts.Languages();
        Assert.True(codes.Length >= 33, $"Only {codes.Length} languages.");
        int shown = 0;
        foreach (string code in codes)
        {
            Load(code);
            UixTypography typography = Typography(code);
            foreach (float s in UixMainMenuGreetingFitTests.Scales)
            {
                RuntimeEnv.GUIScale = s;
                // The same text for every window size: measured once.
                var measured = new Dictionary<float, (RichTextComponentBase[] Components, float Height)>();
                (RichTextComponentBase[] Components, float Height) Measured(float size)
                    => measured.TryGetValue(size, out var known) ? known : measured[size] = Text(code, typography, size);
                foreach ((float w, float h) in UixMainMenuGreetingFitTests.Windows)
                {
                    string where = $"{code} {w}x{h} at {s}";
                    UixMainMenuScreen before = UixMainMenuGreetingFitTests.Compute(w, h, s);
                    if (before.Greeting.Width <= 0f)
                    {
                        // Too narrow for the box beside the buttons and the credits, in every language.
                        Assert.Contains((w, s), new[] { (1280f, 1.375f), (1280f, 2f), (1920f, 2f) });
                        continue;
                    }
                    shown++;
                    UixGreetingFit fit = UixMainMenuScreenLayout.FitGreeting(before, s, size => Measured(size).Height);
                    // At the usual sizes no text has to shrink, English least of all.
                    Assert.True(fit.FontSize == UixMainMenuScreenLayout.GreetingFontSize, $"{where}: font size {fit.FontSize}");
                    UixMainMenuScreen screen = UixMainMenuGreetingFitTests.Compute(w, h, s, fit.Height);
                    UixRect box = screen.Greeting;
                    Assert.True(box.Width > 0f, where + ": hidden");
                    Assert.True(box.X == before.Greeting.X && box.Width == before.Greeting.Width, where + ": moved sideways");
                    Assert.True(Math.Abs(box.Bottom - before.Greeting.Bottom) < 0.01f, where + ": bottom moved");
                    Assert.True(box.Y >= screen.Logo.Y + screen.Logo.Height * UixMainMenuScreenLayout.LogoTitleBottom, where + ": over the title");
                    Assert.False(box.Intersects(screen.Bar) || box.Intersects(screen.Credits) || screen.Buttons.Any(b => b.Intersects(box)), where + ": overlap");

                    RichTextComponentBase[] text = Measured(fit.FontSize).Components;
                    foreach (RichTextComponent part in text.OfType<RichTextComponent>())
                    {
                        string shownText = string.Concat(part.Lines.Select(l => l.Text));
                        Assert.True(Letters(part.DisplayText) == Letters(shownText), $"{where}: '{part.DisplayText}' shown as '{shownText}'");
                    }
                    float inner = box.Height - 40f * s + 0.01f;
                    foreach (TextLine line in text.OfType<RichTextComponent>().SelectMany(c => c.Lines))
                    {
                        if (!string.IsNullOrWhiteSpace(line.Text))
                        {
                            Assert.True(line.Bounds.Y + line.Bounds.Height <= inner, $"{where}: '{line.Text}' ends at {line.Bounds.Y + line.Bounds.Height} of {inner}");
                            Assert.True(line.Bounds.X + line.Bounds.Width <= 452f * s + 1f, $"{where}: '{line.Text}' is {line.Bounds.X + line.Bounds.Width} wide");
                        }
                    }
                }
            }
        }
        // 1280 x 720 at 1, 1920 x 1080 at 1 and 1.375, 2560 x 1440 at all three.
        Assert.Equal(6 * codes.Length, shown);

        static string Letters(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
    }

    /// <summary>
    /// English keeps its font size, line breaks and line spacing: the lines are where vanilla's rich text element puts them. Only the box is
    /// higher than the old 210, which these lines never fitted in Alegreya Sans.
    /// </summary>
    [GameInstalledFact]
    public void English_LinesWhereTheyAlwaysWere()
    {
        CrashReproHost.EnsureNativeCairo();
        AddFonts();
        Load("en");
        UixTypography typography = Typography("en");
        Assert.Equal(UixUiFontWeights.FamilyName, typography.FontFamily);
        foreach (float s in UixMainMenuGreetingFitTests.Scales)
        {
            RuntimeEnv.GUIScale = s;
            CairoFont font = UixFonts.Create(typography, 15f, typography.BodyWeight).WithLineHeightMultiplier(1.1f);
            ElementBounds bounds = ElementBounds.Fixed(20.0, 20.0, 450.0, 170.0);
            bounds.ParentBounds = ElementBounds.Empty;
            var vanilla = new GuiElementRichtext(FakeClientApi.Create(), VtmlUtil.Richtextify(FakeClientApi.Create(), GameTexts.Get("en", "mainmenu-greeting"), font), bounds);
            vanilla.CalcHeightAndPositions();

            (RichTextComponentBase[] components, float height) = Text("en", typography, UixMainMenuScreenLayout.GreetingFontSize);
            Assert.Equal(Lines(vanilla.Components), Lines(components));
            Assert.InRange(height, 300f, 340f);
        }

        static (string, double, double, double)[] Lines(RichTextComponentBase[] components)
            => components.OfType<RichTextComponent>().SelectMany(c => c.Lines).Select(l => (l.Text, l.Bounds.X, l.Bounds.Y, l.Bounds.Width)).ToArray();
    }

    /// <summary>Chinese has no spaces and the game wraps at spaces: a line wider than the box wraps after any character.</summary>
    [GameInstalledFact]
    public void LongWordWithoutSpaces_WrapsInsideTheBox()
    {
        CrashReproHost.EnsureNativeCairo();
        Load("zh-tw");
        RuntimeEnv.GUIScale = 1f;
        var font = new CairoFont(15, "Microsoft JhengHei UI Light", new[] { 1.0, 1.0, 1.0, 1.0 });
        (RichTextComponentBase[] components, float height) = UixGreetingText.Create(FakeClientApi.Create(), new string('\u6211', 100), font, 200.0);
        TextLine[] lines = ((RichTextComponent)components[0]).Lines;
        Assert.True(lines.Length > 5, $"{lines.Length} lines");
        Assert.All(lines, l => Assert.True(l.Bounds.Width <= 201, $"{l.Bounds.Width}"));
        Assert.True(height > 100f);
    }

    /// <summary>The line break at the end of the game's text needs no room.</summary>
    [GameInstalledFact]
    public void BlankLinesAtTheEnd_NotCounted()
    {
        CrashReproHost.EnsureNativeCairo();
        Load("en");
        RuntimeEnv.GUIScale = 1.375f;
        var font = new CairoFont(15, "sans-serif", new[] { 1.0, 1.0, 1.0, 1.0 });
        float Height(string vtml) => UixGreetingText.Create(FakeClientApi.Create(), vtml, font, 450.0).Height;
        Assert.Equal(Height("one\ntwo"), Height("one\ntwo\n\n"));
        Assert.True(Height("one\n\ntwo") > Height("one\ntwo"));
        Assert.Equal(0f, Height(""));
    }
}

/// <summary>Texts of the installed game's lang files (<c>assets/game/lang</c>), English where a language has none.</summary>
internal static class GameTexts
{
    private static readonly Dictionary<string, string> Files = new();

    private static string File(string name)
    {
        lock (Files)
        {
            if (!Files.TryGetValue(name, out string? text))
            {
                text = System.IO.File.ReadAllText(Path.Combine(MainMenuApiGuardTests.GameDir, "assets", "game", "lang", name + ".json"));
                Files[name] = text;
            }
            return text;
        }
    }

    public static string[] Languages()
        => Regex.Matches(File("languages"), "code:\\s*\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();

    public static string Get(string code, string key)
    {
        Match m = Regex.Match(File(code), "\"" + Regex.Escape(key) + "\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\")");
        return m.Success ? JsonSerializer.Deserialize<string>(m.Groups[1].Value)! : Get("en", key);
    }
}
