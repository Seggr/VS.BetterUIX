using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixSettingsModelTests
{
    // ---------- Sample model ----------

    private static UixSettingRow Row(string id, string label, string? description = null, bool advanced = false,
        UixSettingKind kind = UixSettingKind.Switch, string[]? keywords = null, string? hotkey = null)
        => new()
        {
            Id = id,
            Label = label,
            Description = description,
            Advanced = advanced,
            Kind = kind,
            Keywords = keywords ?? Array.Empty<string>(),
            HotkeyText = hotkey is null ? null : () => hotkey,
        };

    private static readonly UixSettingRow Gamma = Row("gammaSlider", "Gamma", "Brightness of the image", kind: UixSettingKind.Slider,
        keywords: new[] { "gammaSlider" });

    private static readonly UixSettingRow Bloom = Row("bloom", "Bloom", "Glow around bright light", advanced: true);

    private static readonly UixSettingRow Fov = Row("fov", "Field of view", "Wider view, more distortion", kind: UixSettingKind.Slider);

    private static readonly UixSettingRow WindowMode = Row("windowmode", "Window mode", kind: UixSettingKind.Select);

    private static readonly UixSettingRow Jump = Row("jump", "Jump", kind: UixSettingKind.Hotkey, hotkey: "SPACE");

    private static readonly UixSettingRow Sneak = Row("sneak", "Sneak", kind: UixSettingKind.Hotkey, hotkey: "SHIFT");

    private static readonly UixSettingRow Master = Row("master", "Master volume", "Overall loudness", kind: UixSettingKind.Slider);

    private static readonly UixSettingSection Quality = new("Graphics Quality", new[] { Gamma, Bloom });

    private static readonly UixSettingSection Untitled = new("", new[] { Fov, WindowMode });

    private static readonly UixSettingPage Graphics = new("graphics", "Graphics", UixIcon.Check, "gamesettings-graphics",
        new[] { Quality, Untitled });

    private static readonly UixSettingPage Controls = new("controls", "Controls", UixIcon.Check, "gamesettings-controls",
        new[] { new UixSettingSection("Movement controls", new[] { Jump, Sneak }) });

    private static readonly UixSettingPage Sounds = new("sounds", "Sound", UixIcon.Check, "gamesettings-soundoptions",
        new[] { new UixSettingSection("Levels", new[] { Master }) });

    private static readonly IReadOnlyList<UixSettingPage> Pages = new[] { Graphics, Controls, Sounds };

    // ---------- Rows / sections / pages ----------

    [Fact]
    public void Row_Defaults()
    {
        var row = new UixSettingRow();
        Assert.Equal("", row.Id);
        Assert.Equal("", row.Label);
        Assert.Empty(row.Keywords);
        Assert.False(row.Advanced);
        Assert.False(row.RequiresRestart);
        Assert.False(row.RebuildsPage);
        Assert.Null(row.IsEnabled);
        Assert.Equal("betteruix-setting-", row.ControlKey);
    }

    [Fact]
    public void Row_ControlKey_UsesPrefix()
    {
        Assert.Equal("betteruix-setting-", UixSettingsKeys.Prefix);
        Assert.Equal("betteruix-setting-gammaSlider", Gamma.ControlKey);
        Assert.Equal("betteruix-setting-x", UixSettingsKeys.Control("x"));
    }

    [Fact]
    public void Section_NullArguments_Empty()
    {
        var section = new UixSettingSection(null!, null!);
        Assert.Equal("", section.Title);
        Assert.Empty(section.Rows);
    }

    [Fact]
    public void Page_NullArguments_Empty()
    {
        var page = new UixSettingPage(null!, null!, UixIcon.Check, null!, null!);
        Assert.Equal("", page.Id);
        Assert.Equal("", page.Title);
        Assert.Equal("", page.DialogName);
        Assert.Empty(page.Sections);
        Assert.Empty(page.AllRows);
        Assert.Empty(page.VisibleSections(true));
        Assert.Empty(page.VisibleSections(false));
    }

    [Fact]
    public void Page_AllRows_InOrder()
    {
        Assert.Equal(new[] { Gamma, Bloom, Fov, WindowMode }, Graphics.AllRows.ToArray());
    }

    [Fact]
    public void ValueAdapter_ReadsAndWrites()
    {
        int stored = 5;
        var value = new UixSettingValue<int>(() => stored, v => stored = v);
        value.Set(42);
        Assert.Equal(42, value.Get());
        Assert.Equal(42, stored);
    }

    [Fact]
    public void SliderSpec_Defaults()
    {
        var spec = new UixSliderSpec(0, 100, 1, UixSettingsFormat.Plain);
        Assert.False(spec.CommitOnRelease);
        Assert.Null(spec.AlarmValue);
        Assert.Equal("7", spec.Format(7));
        var alarmed = spec with { CommitOnRelease = true, AlarmValue = 64 };
        Assert.True(alarmed.CommitOnRelease);
        Assert.Equal(64, alarmed.AlarmValue);
    }

    // ---------- VisibleSections ----------

    [Fact]
    public void VisibleSections_ShowAdvanced_SameInstances()
    {
        IReadOnlyList<UixSettingSection> visible = Graphics.VisibleSections(true);
        Assert.Equal(2, visible.Count);
        Assert.Same(Quality, visible[0]);
        Assert.Same(Untitled, visible[1]);
    }

    [Fact]
    public void VisibleSections_HideAdvanced_FiltersRows_NewInstanceOnlyWhenChanged()
    {
        IReadOnlyList<UixSettingSection> visible = Graphics.VisibleSections(false);
        Assert.Equal(2, visible.Count);
        Assert.NotSame(Quality, visible[0]);
        Assert.Equal("Graphics Quality", visible[0].Title);
        Assert.Equal(new[] { Gamma }, visible[0].Rows.ToArray());
        Assert.Same(Untitled, visible[1]);
    }

    [Fact]
    public void VisibleSections_AdvancedOnlySection_Dropped()
    {
        var page = new UixSettingPage("p", "P", UixIcon.Check, "d", new[]
        {
            new UixSettingSection("Adv", new[] { Bloom }),
            new UixSettingSection("Normal", new[] { Fov }),
        });
        IReadOnlyList<UixSettingSection> visible = page.VisibleSections(false);
        Assert.Single(visible);
        Assert.Equal("Normal", visible[0].Title);
        Assert.Equal(2, page.VisibleSections(true).Count);
    }

    [Fact]
    public void VisibleSections_EmptySection_DroppedEvenWithAdvanced()
    {
        var page = new UixSettingPage("p", "P", UixIcon.Check, "d", new[]
        {
            new UixSettingSection("Empty", Array.Empty<UixSettingRow>()),
            new UixSettingSection("Normal", new[] { Fov }),
        });
        Assert.Single(page.VisibleSections(true));
        Assert.Single(page.VisibleSections(false));
    }

    // ---------- Search: Normalize / Tokens ----------

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("\t\r\n", "")]
    [InlineData("Gamma", "gamma")]
    [InlineData("Gamma ÄÖ", "gamma ao")]
    [InlineData("ÉCLAIRÉ", "eclaire")]
    [InlineData("  Hello \t  World  ", "hello world")]
    [InlineData("a\nb", "a b")]
    [InlineData("FIELD of View", "field of view")]
    public void Normalize(string? input, string expected)
    {
        Assert.Equal(expected, UixSettingsSearch.Normalize(input));
    }

    [Fact]
    public void Tokens_SplitNormalized()
    {
        Assert.Empty(UixSettingsSearch.Tokens(null));
        Assert.Empty(UixSettingsSearch.Tokens("   "));
        Assert.Equal(new[] { "view", "distance" }, UixSettingsSearch.Tokens("  View   DISTANCE "));
    }

    // ---------- Search: Matches ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void Matches_BlankQuery_True(string? query)
    {
        Assert.True(UixSettingsSearch.Matches(Gamma, query));
    }

    [Theory]
    [InlineData("gamma")]
    [InlineData("GAMMA")]
    [InlineData("  gAmMa  ")]
    [InlineData("gämma")]
    [InlineData("gam")]
    [InlineData("gamma brightness")]
    [InlineData("image gamma")]
    [InlineData("gammaslider")]
    public void Matches_LabelDescriptionKeywords_CaseInsensitive(string query)
    {
        Assert.True(UixSettingsSearch.Matches(Gamma, query));
    }

    [Theory]
    [InlineData("gamma bloom")]
    [InlineData("volume")]
    [InlineData("zzz")]
    public void Matches_EveryTokenRequired(string query)
    {
        Assert.False(UixSettingsSearch.Matches(Gamma, query));
    }

    [Fact]
    public void Matches_SectionAndPageTitles()
    {
        Assert.True(UixSettingsSearch.Matches(Gamma, "quality", "Graphics Quality", "Graphics"));
        Assert.True(UixSettingsSearch.Matches(Gamma, "graphics gamma", "Graphics Quality", "Graphics"));
        Assert.False(UixSettingsSearch.Matches(Gamma, "quality"));
    }

    [Fact]
    public void Matches_HotkeyBinding_OnlyForHotkeyRows()
    {
        Assert.True(UixSettingsSearch.Matches(Jump, "space"));
        Assert.False(UixSettingsSearch.Matches(Jump, "shift"));

        // HotkeyText on a non-hotkey row is not searched.
        UixSettingRow notHotkey = Row("x", "Something", kind: UixSettingKind.Switch, hotkey: "SPACE");
        Assert.False(UixSettingsSearch.Matches(notHotkey, "space"));
    }

    [Fact]
    public void Matches_HotkeyRowWithNullBinding_DoesNotThrow()
    {
        var row = new UixSettingRow { Id = "h", Label = "Hotkey", Kind = UixSettingKind.Hotkey, HotkeyText = () => null };
        Assert.True(UixSettingsSearch.Matches(row, "hotkey"));
        Assert.False(UixSettingsSearch.Matches(row, "space"));
    }

    [Fact]
    public void Matches_TokensDoNotSpanFields()
    {
        // "Gamma" + "Brightness ..." must not join into "gammabrightness".
        Assert.False(UixSettingsSearch.Matches(Gamma, "gammabrightness"));
    }

    [Fact]
    public void Matches_NullRowThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSettingsSearch.Matches(null!, "x"));
    }

    // ---------- Search: Filter / Count ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t ")]
    public void Filter_BlankQuery_EmptyList(string? query)
    {
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, query);
        Assert.Empty(groups);
        Assert.Equal(0, UixSettingsSearch.Count(groups));
    }

    [Fact]
    public void Filter_NoHits_EmptyList()
    {
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, "nonexistent setting");
        Assert.Empty(groups);
        Assert.Equal(0, UixSettingsSearch.Count(groups));
    }

    [Fact]
    public void Filter_IncludesAdvancedRows()
    {
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, "BLOOM");
        UixSettingsSearchGroup group = Assert.Single(groups);
        Assert.Same(Graphics, group.Page);
        Assert.Same(Quality, group.Section);
        Assert.Equal(new[] { Bloom }, group.Rows.ToArray());
    }

    [Fact]
    public void Filter_PageTitle_MatchesWholePage_InOrder_EmptySectionsDropped()
    {
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, "graphics");
        Assert.Equal(2, groups.Count);
        Assert.Equal(new[] { Gamma, Bloom }, groups[0].Rows.ToArray());
        Assert.Equal(new[] { Fov, WindowMode }, groups[1].Rows.ToArray());
        Assert.Equal(4, UixSettingsSearch.Count(groups));
    }

    [Fact]
    public void Filter_AcrossPages_PageOrderKept()
    {
        // "o" occurs in rows on every page (Bloom, Field of view, Window mode, Movement controls, Master volume).
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, "o");
        Assert.Equal(new[] { Graphics, Graphics, Controls, Sounds }, groups.Select(g => g.Page).ToArray());
    }

    [Fact]
    public void Filter_PartialSection_OnlyMatchingRows()
    {
        IReadOnlyList<UixSettingsSearchGroup> groups = UixSettingsSearch.Filter(Pages, "space");
        UixSettingsSearchGroup group = Assert.Single(groups);
        Assert.Equal(new[] { Jump }, group.Rows.ToArray());
        Assert.Equal(1, UixSettingsSearch.Count(groups));
    }

    [Fact]
    public void Filter_EmptyPages_EmptyList()
    {
        Assert.Empty(UixSettingsSearch.Filter(Array.Empty<UixSettingPage>(), "gamma"));
        var emptyPage = new UixSettingPage("e", "Empty", UixIcon.Check, "d", Array.Empty<UixSettingSection>());
        Assert.Empty(UixSettingsSearch.Filter(new[] { emptyPage }, "empty"));
    }

    [Fact]
    public void Filter_NullPagesThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSettingsSearch.Filter(null!, "x"));
    }

    [Fact]
    public void Count_Null_Zero()
    {
        Assert.Equal(0, UixSettingsSearch.Count(null!));
    }

    [Fact]
    public void SearchGroup_Title()
    {
        Assert.Equal("Graphics › Graphics Quality", new UixSettingsSearchGroup(Graphics, Quality, new[] { Gamma }).Title);
        Assert.Equal("Graphics", new UixSettingsSearchGroup(Graphics, Untitled, new[] { Fov }).Title);
    }

    // ---------- Format ----------

    [Fact]
    public void Format_PlainPercentSuffix()
    {
        Assert.Equal("5", UixSettingsFormat.Plain(5));
        Assert.Equal("-3", UixSettingsFormat.Plain(-3));
        Assert.Equal("50%", UixSettingsFormat.Percent(50));
        Assert.Equal("128 blocks", UixSettingsFormat.Suffix(" blocks")(128));
        Assert.Equal("90°", UixSettingsFormat.Suffix("°")(90));
        Assert.Equal("3", UixSettingsFormat.Suffix(null!)(3));
    }

    [Theory]
    [InlineData(0, 0, "Off")]
    [InlineData(1, 0, "Medium")]
    [InlineData(2, 0, "High")]
    [InlineData(5, 0, "High")]
    [InlineData(-1, 0, "Off")]
    [InlineData(1, 1, "Off")]
    [InlineData(3, 1, "High")]
    [InlineData(0, 1, "Off")]
    public void Format_Named_ClampsWithMinOffset(int value, int min, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Named(new[] { "Off", "Medium", "High" }, min)(value));
    }

    [Fact]
    public void Format_Named_EmptyNames_Plain_NullThrows()
    {
        Assert.Equal("7", UixSettingsFormat.Named(Array.Empty<string>())(7));
        Assert.Throws<ArgumentNullException>(() => UixSettingsFormat.Named(null!));
    }

    [Theory]
    [InlineData(30, "30")]
    [InlineData(240, "240")]
    [InlineData(241, "Unlimited")]
    [InlineData(300, "Unlimited")]
    public void Format_MaxFps(int value, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.MaxFps("Unlimited")(value));
    }

    [Fact]
    public void Format_MaxFps_CustomMax()
    {
        Assert.Equal("Off", UixSettingsFormat.MaxFps("Off", 100)(100));
        Assert.Equal("99", UixSettingsFormat.MaxFps("Off", 100)(99));
    }

    [Theory]
    [InlineData(0, "Disabled")]
    [InlineData(1, "1 lights")]
    [InlineData(16, "16 lights")]
    public void Format_Count(int value, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Count("lights", "Disabled")(value));
    }

    [Theory]
    [InlineData(15, 10f, "1.5x")]
    [InlineData(3, 2f, "1.5x")]
    [InlineData(4, 2f, "2x")]
    [InlineData(1, 10f, "0.1x")]
    [InlineData(1, 3f, "0.33x")]
    [InlineData(0, 10f, "0x")]
    public void Format_Multiplier(int value, float divisor, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Multiplier(divisor)(value));
    }

    [Theory]
    [InlineData(50, "0.5x (25%)")]
    [InlineData(100, "1x (100%)")]
    [InlineData(150, "1.5x (225%)")]
    [InlineData(25, "0.25x (6%)")]
    public void Format_Scale(int value, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Scale(value));
    }

    [Theory]
    [InlineData(8, "100%")]
    [InlineData(12, "150%")]
    [InlineData(4, "50%")]
    [InlineData(9, "112.5%")]
    [InlineData(16, "200%")]
    public void Format_GuiScale(int value, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.GuiScale(value));
    }

    [Fact]
    public void Format_CultureInvariant()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("112.5%", UixSettingsFormat.GuiScale(9));
            Assert.Equal("1.5x", UixSettingsFormat.Multiplier(10f)(15));
            Assert.Equal("0.5x (25%)", UixSettingsFormat.Scale(50));
            Assert.Equal("1000 blocks", UixSettingsFormat.Template("{0} blocks")(1000));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("{0} blocks", 256, "256 blocks")]
    [InlineData(null, 256, "256")]
    [InlineData("", 256, "256")]
    [InlineData("view {0}", -1, "view -1")]
    public void Format_Template(string? template, int value, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Template(template!)(value));
    }

    // ---------- Text: StripVtml ----------

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain", "plain")]
    [InlineData("a<br>b", "a\nb")]
    [InlineData("a<BR/>b", "a\nb")]
    [InlineData("a<br />b", "a\nb")]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a\n\n\n\nb", "a\n\nb")]
    [InlineData("a<br><br><br><br>b", "a\n\nb")]
    [InlineData("a    b\t\tc", "a b c")]
    [InlineData("  a  \n  b  ", "a\nb")]
    [InlineData("<font color=\"#fff\"><strong>Bold</strong> <a href=\"x\">link</a></font>", "Bold link")]
    [InlineData("a &lt;b&gt; &amp; &quot;c&quot;&nbsp;d", "a <b> & \"c\" d")]
    [InlineData("&amp;lt;", "&lt;")]
    public void StripVtml(string? vtml, string expected)
    {
        Assert.Equal(expected, UixSettingsText.StripVtml(vtml));
    }

    [Fact]
    public void StripVtml_Hotkey_WithoutResolver_Code()
    {
        Assert.Equal("Press jump to jump", UixSettingsText.StripVtml("Press <hk>jump</hk> to jump"));
        Assert.Equal("Press sneak", UixSettingsText.StripVtml("Press <HK> sneak </HK>"));
    }

    [Fact]
    public void StripVtml_Hotkey_WithResolver()
    {
        Func<string, string?> resolve = code => code == "jump" ? "SPACE" : null;
        Assert.Equal("Press SPACE to jump", UixSettingsText.StripVtml("Press <hk>jump</hk> to jump", resolve));
        // Unknown code: the resolver returns null -> the code itself.
        Assert.Equal("Press fly", UixSettingsText.StripVtml("Press <hk>fly</hk>", resolve));
    }

    // ---------- Text: ShortDescription / HasMoreThan ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n ")]
    public void ShortDescription_Blank_Empty(string? plain)
    {
        Assert.Equal("", UixSettingsText.ShortDescription(plain));
    }

    [Theory]
    [InlineData("Short text", "Short text")]
    [InlineData("First line\nSecond line", "First line")]
    [InlineData("This is the first sentence. Second one.", "This is the first sentence.")]
    [InlineData("Is this the first question? Yes it is.", "Is this the first question?")]
    [InlineData("This is quite loud indeed! Really.", "This is quite loud indeed!")]
    [InlineData("Hi. This continues on.", "Hi. This continues on.")] // first sentence shorter than minLength
    [InlineData("  padded text  ", "padded text")]
    public void ShortDescription_FirstLineFirstSentence(string plain, string expected)
    {
        Assert.Equal(expected, UixSettingsText.ShortDescription(plain));
    }

    [Fact]
    public void ShortDescription_LongText_EllipsisAtWordBoundary()
    {
        string plain = string.Join(" ", Enumerable.Repeat("word", 40)); // 199 chars, no sentence end
        string result = UixSettingsText.ShortDescription(plain);
        Assert.EndsWith("…", result);
        Assert.True(result.Length <= 110, $"length {result.Length}");
        Assert.EndsWith("word…", result);
    }

    [Fact]
    public void ShortDescription_LongTextWithoutSpaces_HardCut()
    {
        string result = UixSettingsText.ShortDescription(new string('a', 150));
        Assert.Equal(new string('a', 109) + "…", result);
    }

    [Fact]
    public void ShortDescription_TrailingPunctuationTrimmedBeforeEllipsis()
    {
        Assert.Equal("Hello there…", UixSettingsText.ShortDescription("Hello there, general Kenobi", maxLength: 20, minLength: 5));
    }

    [Fact]
    public void ShortDescription_ExactlyMaxLength_Unchanged()
    {
        string text = new('a', 110);
        Assert.Equal(text, UixSettingsText.ShortDescription(text));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-5)]
    public void ShortDescription_TinyMaxLength_NoTruncation(int maxLength)
    {
        string text = new('a', 200);
        Assert.Equal(text, UixSettingsText.ShortDescription(text, maxLength));
    }

    [Theory]
    [InlineData(null, "x", false)]
    [InlineData("   ", "x", false)]
    [InlineData("abc", "abc", false)]
    [InlineData(" abc ", "abc", false)]
    [InlineData("abc def", "abc", true)]
    [InlineData("abc", null, true)]
    [InlineData("Abc", "abc", true)]
    public void HasMoreThan(string? help, string? description, bool expected)
    {
        Assert.Equal(expected, UixSettingsText.HasMoreThan(help, description));
    }

    // ---------- Restart tracker ----------

    [Fact]
    public void Restart_New_NothingPending()
    {
        var t = new UixSettingsRestartTracker();
        Assert.False(t.AnyPending);
        Assert.Empty(t.PendingLabels);
        Assert.False(t.IsPending("lang"));
    }

    [Fact]
    public void Restart_BaselineFirstWins_ChangeAwayAndBack()
    {
        var t = new UixSettingsRestartTracker();
        t.Baseline("lang", "Language", "en");
        t.Baseline("lang", "Language", "de"); // ignored
        Assert.False(t.IsPending("lang"));

        t.Changed("lang", "Language", "de");
        Assert.True(t.IsPending("lang"));
        Assert.True(t.AnyPending);
        Assert.Equal(new[] { "Language" }, t.PendingLabels);

        t.Changed("lang", "Language", "en");
        Assert.False(t.IsPending("lang"));
        Assert.False(t.AnyPending);
        Assert.Empty(t.PendingLabels);
    }

    [Fact]
    public void Restart_ChangedUnknownId_BecomesBaseline()
    {
        var t = new UixSettingsRestartTracker();
        t.Changed("errorreporter", "Error reporter", "true");
        Assert.False(t.IsPending("errorreporter"));
        t.Changed("errorreporter", "Error reporter", "false");
        Assert.True(t.IsPending("errorreporter"));
    }

    [Fact]
    public void Restart_PendingLabels_FirstRecordedOrder()
    {
        var t = new UixSettingsRestartTracker();
        t.Baseline("a", "A", "1");
        t.Baseline("b", "B", "1");
        t.Baseline("c", "C", "1");
        t.Changed("c", "C", "2");
        t.Changed("a", "A", "2");
        Assert.Equal(new[] { "A", "C" }, t.PendingLabels);
    }

    [Fact]
    public void Restart_NullValuesAndLabels()
    {
        var t = new UixSettingsRestartTracker();
        t.Baseline("x", null!, null);
        t.Changed("x", null!, "");
        Assert.False(t.IsPending("x"));
        t.Changed("x", null!, "v");
        Assert.Equal(new[] { "x" }, t.PendingLabels); // label falls back to the id

        t.Changed("x", "Renamed", "w");
        Assert.Equal(new[] { "Renamed" }, t.PendingLabels);
    }

    [Fact]
    public void Restart_NullIdThrows()
    {
        var t = new UixSettingsRestartTracker();
        Assert.Throws<ArgumentNullException>(() => t.Baseline(null!, "L", "v"));
        Assert.Throws<ArgumentNullException>(() => t.Changed(null!, "L", "v"));
    }
}
