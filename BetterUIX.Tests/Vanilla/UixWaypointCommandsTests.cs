using System;
using System.Collections.Generic;
using System.Globalization;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixWaypointCommandsTests
{
    // Expected strings are derived from VSEssentials 1.22.7 GuiDialogAddWayPoint.OnSave and
    // GuiDialogEditWayPoint.onSave / onDelete (decompiled), reproduced here with the real game helpers.
    private static string VanillaAdd(string? icon, double x, double y, double z, bool pinned, string? color, string? name) =>
        string.Format("/waypoint addati {0} ={1} ={2} ={3} {4} {5} {6}",
            icon,
            x.ToString(GlobalConstants.DefaultCultureInfo),
            y.ToString(GlobalConstants.DefaultCultureInfo),
            z.ToString(GlobalConstants.DefaultCultureInfo),
            pinned,
            color,
            name);

    private static string VanillaModify(int index, int color, string? icon, bool pinned, string? title) =>
        string.Format("/waypoint modify {0} {1} {2} {3} {4}", index, ColorUtil.Int2Hex(color), icon, pinned, title);

    private static string VanillaRemove(int index) => $"/waypoint remove {index}";

    private static void WithCulture(CultureInfo culture, Action action)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    /// <summary>A culture with a comma decimal separator, dot group separator and a Unicode minus.</summary>
    private static CultureInfo HostileCulture()
    {
        var c = (CultureInfo)CultureInfo.GetCultureInfo("de-DE").Clone();
        c.NumberFormat.NegativeSign = "−";
        c.NumberFormat.NumberDecimalSeparator = ",";
        c.NumberFormat.NumberGroupSeparator = ".";
        return c;
    }

    // ---------- Formats ----------

    [Fact]
    public void Formats_MatchVanilla()
    {
        Assert.Equal("/waypoint addati {0} ={1} ={2} ={3} {4} {5} {6}", UixWaypointCommands.AddFormat);
        Assert.Equal("/waypoint modify {0} {1} {2} {3} {4}", UixWaypointCommands.ModifyFormat);
    }

    // ---------- Add ----------

    [Fact]
    public void Add_HandoverExample()
    {
        Assert.Equal("/waypoint addati circle =512000.5 =110 =-3.25 True #FF0000 My base",
            UixWaypointCommands.Add("circle", 512000.5, 110, -3.25, true, "#FF0000", "My base"));
    }

    [Fact]
    public void Add_UnpinnedFormatsFalse()
    {
        Assert.Equal("/waypoint addati home =1 =2 =3 False #00FF00 x",
            UixWaypointCommands.Add("home", 1, 2, 3, false, "#00FF00", "x"));
    }

    [Fact]
    public void Add_Nulls_FormatAsEmpty()
    {
        Assert.Equal("/waypoint addati  =1 =2 =3 False  ", UixWaypointCommands.Add(null, 1, 2, 3, false, null, null));
    }

    [Theory]
    [InlineData("  leading")]
    [InlineData("trailing  ")]
    [InlineData("a   b")]
    [InlineData("\ttab")]
    [InlineData("quote \" and {braces}")]
    [InlineData("=1 =2 percent% /slash")]
    [InlineData("Ünïcødé 名前")]
    public void Add_NameAppendedVerbatim(string name)
    {
        string cmd = UixWaypointCommands.Add("star", 0, 0, 0, true, "#123456", name);
        Assert.Equal("/waypoint addati star =0 =0 =0 True #123456 " + name, cmd);
        Assert.EndsWith(name, cmd, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_HostileCulture_CoordinatesStayInvariant()
    {
        WithCulture(HostileCulture(), () =>
        {
            Assert.Equal("/waypoint addati circle =512000.5 =110 =-3.25 True #FF0000 My base",
                UixWaypointCommands.Add("circle", 512000.5, 110, -3.25, true, "#FF0000", "My base"));
            Assert.Equal("/waypoint addati circle =-1234567.125 =0.001 =-0 False #FF0000 n",
                UixWaypointCommands.Add("circle", -1234567.125, 0.001, -0.0, false, "#FF0000", "n"));
        });
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    [InlineData("en-US")]
    public void Add_RealCultures_MatchVanilla(string cultureName)
    {
        WithCulture(CultureInfo.GetCultureInfo(cultureName), () =>
            Assert.Equal(
                VanillaAdd("circle", 512000.5, 110.75, -3.25, true, "#FF0000", "Base 1,5"),
                UixWaypointCommands.Add("circle", 512000.5, 110.75, -3.25, true, "#FF0000", "Base 1,5")));
    }

    public static IEnumerable<object?[]> AddCases() => new[]
    {
        new object?[] { "circle", 0.0, 0.0, 0.0, false, "#000000", "" },
        new object?[] { "home", 512000.5, 110.0, 511999.5, true, "#FF8800", "Home" },
        new object?[] { "x", -0.1, 1e-7, 1e21, true, "#ABCDEF", " a " },
        new object?[] { "pick", 1.0 / 3.0, double.MaxValue, double.MinValue, false, null, null },
        new object?[] { null, 123456789.123456789, -987.654321, 0.30000000000000004, true, "#FFFFFF", "n" },
    };

    [Theory]
    [MemberData(nameof(AddCases))]
    public void Add_MatchesVanillaExpression(string? icon, double x, double y, double z, bool pinned, string? color, string? name)
    {
        Assert.Equal(VanillaAdd(icon, x, y, z, pinned, color, name), UixWaypointCommands.Add(icon, x, y, z, pinned, color, name));
        WithCulture(HostileCulture(), () =>
            Assert.Equal(VanillaAdd(icon, x, y, z, pinned, color, name), UixWaypointCommands.Add(icon, x, y, z, pinned, color, name)));
    }

    // ---------- Modify / Remove ----------

    [Fact]
    public void Modify_HandoverExample()
    {
        Assert.Equal("/waypoint modify 3 #FF8800 home False Base", UixWaypointCommands.Modify(3, 0x00FF8800, "home", false, "Base"));
    }

    [Fact]
    public void Modify_AlphaIgnored_PinnedTrue_TitleVerbatim()
    {
        Assert.Equal("/waypoint modify 0 #FF8800 circle True  My  base ",
            UixWaypointCommands.Modify(0, unchecked((int)0x80FF8800), "circle", true, " My  base "));
    }

    [Fact]
    public void Modify_Nulls_FormatAsEmpty()
    {
        Assert.Equal("/waypoint modify 12 #000000  False ", UixWaypointCommands.Modify(12, 0, null, false, null));
    }

    [Theory]
    [InlineData(0, 0x00FF0000, "circle", true, "a")]
    [InlineData(1, unchecked((int)0xFF00FF00), "home", false, "")]
    [InlineData(99, -1, "x", true, "  spaced  ")]
    [InlineData(2147483647, 0x00010203, null, false, null)]
    public void Modify_MatchesVanillaExpression(int index, int color, string? icon, bool pinned, string? title)
    {
        Assert.Equal(VanillaModify(index, color, icon, pinned, title), UixWaypointCommands.Modify(index, color, icon, pinned, title));
        WithCulture(HostileCulture(), () =>
            Assert.Equal(VanillaModify(index, color, icon, pinned, title), UixWaypointCommands.Modify(index, color, icon, pinned, title)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(12345)]
    public void Remove_MatchesVanilla(int index)
    {
        Assert.Equal($"/waypoint remove {index.ToString(CultureInfo.InvariantCulture)}", UixWaypointCommands.Remove(index));
        Assert.Equal(VanillaRemove(index), UixWaypointCommands.Remove(index));
    }

    [Fact]
    public void Remove_Example()
    {
        Assert.Equal("/waypoint remove 7", UixWaypointCommands.Remove(7));
    }

    // ---------- ColorHex ----------

    [Theory]
    [InlineData(0x00FF8800, "#FF8800")]
    [InlineData(unchecked((int)0x80FF8800), "#FF8800")]
    [InlineData(0, "#000000")]
    [InlineData(-1, "#FFFFFF")]
    [InlineData(0x00ABCDEF, "#ABCDEF")]
    [InlineData(0x00010203, "#010203")]
    [InlineData(unchecked((int)0xFF000000), "#000000")]
    [InlineData(int.MinValue, "#000000")]
    [InlineData(int.MaxValue, "#FFFFFF")]
    public void ColorHex_UpperCaseRgbFromLow24Bits(int color, string expected)
    {
        Assert.Equal(expected, UixWaypointCommands.ColorHex(color));
    }

    [Fact]
    public void ColorHex_MatchesVanillaInt2Hex_AcrossRange()
    {
        var rng = new Random(1234);
        for (int i = 0; i < 5000; i++)
        {
            int c = rng.Next(int.MinValue, int.MaxValue);
            string hex = UixWaypointCommands.ColorHex(c);
            Assert.Equal(ColorUtil.Int2Hex(c), hex);
            Assert.Equal(7, hex.Length);
            Assert.Equal(hex.ToUpperInvariant(), hex);
        }
    }

    // ---------- CanSave ----------

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData("\t\n", false)]
    [InlineData(" ", false)]
    [InlineData(" a ", true)]
    [InlineData("a", true)]
    [InlineData(".", true)]
    public void CanSave_MatchesVanillaTrimRule(string? name, bool expected)
    {
        Assert.Equal(expected, UixWaypointCommands.CanSave(name));
        if (name is not null)
        {
            Assert.Equal(name.Trim() != "", UixWaypointCommands.CanSave(name));
        }
    }

    // ---------- Keys ----------

    [Fact]
    public void SavedNameKey_IconDashColor()
    {
        Assert.Equal("circle-#FF0000", UixWaypointCommands.SavedNameKey("circle", "#FF0000"));
        Assert.Equal("-", UixWaypointCommands.SavedNameKey("", ""));
    }

    [Fact]
    public void SavedNameKey_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixWaypointCommands.SavedNameKey(null!, "#FF0000"));
        Assert.Throws<ArgumentNullException>(() => UixWaypointCommands.SavedNameKey("circle", null!));
    }

    [Fact]
    public void SuggestionKey_Shapes()
    {
        Assert.Equal("wpSuggestion-home", UixWaypointCommands.SuggestionKey("home"));
        Assert.Equal("wpSuggestion-home", UixWaypointCommands.SuggestionKey("home", null));
        Assert.Equal("wpSuggestion-home-#FF0000", UixWaypointCommands.SuggestionKey("home", "#FF0000"));
        Assert.Equal("wpSuggestion-", UixWaypointCommands.SuggestionKey(null));
        Assert.Equal("wpSuggestion--#FF0000", UixWaypointCommands.SuggestionKey(null, "#FF0000"));
    }
}
