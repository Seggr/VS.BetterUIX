using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure logic of the chat copy feature (<see cref="UixChatCopy"/>): the history-cap range, the groups a chat line lands in (like vanilla's
/// <c>OnNewServerToClientChatLine</c>), per-message heights from their top edges, the right-click to message mapping, the reconciliation
/// with vanilla's own history after a <c>.clearchat</c>, and the plain text that goes to the clipboard.
/// </summary>
public class UixChatCopyTests
{
    // ---------- Constants / ClampHistoryMax ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(500, UixChatCopy.DefaultHistoryMax);
        Assert.Equal(30, UixChatCopy.MinHistoryMax);
        Assert.Equal(5000, UixChatCopy.MaxHistoryMax);
        Assert.Equal(30, UixChatCopy.VanillaHistoryMax);
        Assert.InRange(UixChatCopy.DefaultHistoryMax, UixChatCopy.MinHistoryMax, UixChatCopy.MaxHistoryMax);
    }

    [Theory]
    [InlineData(int.MinValue, 30)]
    [InlineData(-1, 30)]
    [InlineData(0, 30)]
    [InlineData(29, 30)]
    [InlineData(30, 30)]
    [InlineData(31, 31)]
    [InlineData(500, 500)]
    [InlineData(4999, 4999)]
    [InlineData(5000, 5000)]
    [InlineData(5001, 5000)]
    [InlineData(int.MaxValue, 5000)]
    public void ClampHistoryMax_ClampedTo30Through5000(int value, int expected)
        => Assert.Equal(expected, UixChatCopy.ClampHistoryMax(value));

    // ---------- TargetGroups ----------

    [Fact]
    public void ChatGroupConstants_AreTheVanillaOnes()
    {
        Assert.Equal(-3, GlobalConstants.AllChatGroups);
        Assert.Equal(-2, GlobalConstants.CurrentChatGroup);
    }

    [Fact]
    public void TargetGroups_AllChatGroups_EveryKnownGroup_DistinctInOrder()
    {
        IReadOnlyList<int> groups = UixChatCopy.TargetGroups(GlobalConstants.AllChatGroups, 7, new[] { 0, 5, 0, -1, 5, 12 });
        Assert.Equal(new[] { 0, 5, -1, 12 }, groups);
    }

    [Fact]
    public void TargetGroups_AllChatGroups_NoKnownGroups_Empty()
        => Assert.Empty(UixChatCopy.TargetGroups(GlobalConstants.AllChatGroups, 7, Array.Empty<int>()));

    [Theory]
    [InlineData(7)]
    [InlineData(0)]
    [InlineData(-1)]
    public void TargetGroups_CurrentChatGroup_IsTheCurrentGroup(int current)
    {
        IReadOnlyList<int> groups = UixChatCopy.TargetGroups(GlobalConstants.CurrentChatGroup, current, new[] { 0, 5 });
        Assert.Equal(new[] { current }, groups);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(-4)]
    [InlineData(-5)]
    [InlineData(int.MaxValue)]
    public void TargetGroups_OtherId_IsItself_KnownGroupsIgnored(int groupId)
    {
        IReadOnlyList<int> groups = UixChatCopy.TargetGroups(groupId, 7, new[] { 0, 5, 9 });
        Assert.Equal(new[] { groupId }, groups);
    }

    [Fact]
    public void TargetGroups_NullKnownGroups_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixChatCopy.TargetGroups(3, 0, null!));

    [Fact]
    public void TargetGroups_AllChatGroups_EnumeratesLazySequenceOnce()
    {
        int enumerations = 0;
        IEnumerable<int> Known()
        {
            enumerations++;
            yield return 1;
            yield return 2;
        }
        Assert.Equal(new[] { 1, 2 }, UixChatCopy.TargetGroups(GlobalConstants.AllChatGroups, 0, Known()));
        Assert.Equal(1, enumerations);
    }

    // ---------- HeightsFromTops ----------

    [Fact]
    public void HeightsFromTops_SpansToNextTop_LastToTotal()
        => Assert.Equal(new[] { 10.0, 15.0, 15.0 }, UixChatCopy.HeightsFromTops(new[] { 0.0, 10.0, 25.0 }, 40.0));

    [Fact]
    public void HeightsFromTops_Single_UsesTotal()
        => Assert.Equal(new[] { 15.0 }, UixChatCopy.HeightsFromTops(new[] { 5.0 }, 20.0));

    [Fact]
    public void HeightsFromTops_Empty_Empty()
        => Assert.Empty(UixChatCopy.HeightsFromTops(Array.Empty<double>(), 100.0));

    [Fact]
    public void HeightsFromTops_NegativeSpans_BecomeZero()
    {
        // Out-of-order tops and a total above the last top: the negative spans are 0, the others unchanged.
        Assert.Equal(new[] { 10.0, 0.0, 0.0 }, UixChatCopy.HeightsFromTops(new[] { 0.0, 10.0, 5.0 }, 3.0));
        Assert.Equal(new[] { 0.0, 5.0 }, UixChatCopy.HeightsFromTops(new[] { 20.0, 10.0 }, 15.0));
    }

    [Fact]
    public void HeightsFromTops_EqualTops_ZeroHeight()
        => Assert.Equal(new[] { 0.0, 10.0 }, UixChatCopy.HeightsFromTops(new[] { 4.0, 4.0 }, 14.0));

    [Fact]
    public void HeightsFromTops_NullTops_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixChatCopy.HeightsFromTops(null!, 1.0));

    // ---------- MessageIndexAt ----------

    private static readonly double[] Heights = { 10.0, 20.0, 30.0 }; // spans [0,10) [10,30) [30,60)

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(9.999, 0)]
    [InlineData(10.0, 1)] // upper bound of message 0 excluded
    [InlineData(29.999, 1)]
    [InlineData(30.0, 2)]
    [InlineData(39.999, 2)]
    public void MessageIndexAt_NoScroll_Boundaries(double clickY, int expected)
        => Assert.Equal(expected, UixChatCopy.MessageIndexAt(Heights, 0.0, clickY, 40.0));

    [Theory]
    [InlineData(-0.001)]
    [InlineData(-10.0)]
    [InlineData(40.0)] // viewport bottom excluded
    [InlineData(100.0)]
    public void MessageIndexAt_OutsideViewport_MinusOne(double clickY)
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(Heights, 0.0, clickY, 40.0));

    [Theory]
    [InlineData(25.0, 4.999, 1)]
    [InlineData(25.0, 5.0, 2)]
    [InlineData(25.0, 34.999, 2)]
    [InlineData(5.0, 0.0, 0)]
    [InlineData(5.0, 5.0, 1)]
    public void MessageIndexAt_ScrollOffsetAdded(double scroll, double clickY, int expected)
        => Assert.Equal(expected, UixChatCopy.MessageIndexAt(Heights, scroll, clickY, 40.0));

    [Theory]
    [InlineData(25.0, 35.0)] // y = 60 = end of the last message (excluded)
    [InlineData(50.0, 10.0)]
    [InlineData(100.0, 0.0)]
    public void MessageIndexAt_BelowLastMessage_MinusOne(double scroll, double clickY)
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(Heights, scroll, clickY, 40.0));

    [Fact]
    public void MessageIndexAt_ShortText_ClickBelowIt_MinusOne()
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(new[] { 10.0 }, 0.0, 15.0, 40.0));

    [Fact]
    public void MessageIndexAt_NegativeScroll_AboveTextTop_MinusOne_ThenFirstMessage()
    {
        // Text starts 10 below the viewport top.
        Assert.Equal(-1, UixChatCopy.MessageIndexAt(Heights, -10.0, 5.0, 40.0));
        Assert.Equal(0, UixChatCopy.MessageIndexAt(Heights, -10.0, 10.0, 40.0));
        Assert.Equal(1, UixChatCopy.MessageIndexAt(Heights, -10.0, 20.0, 40.0));
    }

    [Fact]
    public void MessageIndexAt_NoMessages_MinusOne()
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(Array.Empty<double>(), 0.0, 5.0, 40.0));

    [Theory]
    [InlineData(double.NaN, 5.0, 40.0)]
    [InlineData(double.PositiveInfinity, 5.0, 40.0)]
    [InlineData(double.NegativeInfinity, 5.0, 40.0)]
    [InlineData(0.0, double.NaN, 40.0)]
    [InlineData(0.0, double.PositiveInfinity, 40.0)]
    [InlineData(0.0, double.NegativeInfinity, 40.0)]
    [InlineData(0.0, 5.0, double.NaN)]
    [InlineData(0.0, 5.0, double.PositiveInfinity)]
    [InlineData(0.0, 5.0, double.NegativeInfinity)]
    public void MessageIndexAt_NonFiniteInput_MinusOne(double scroll, double clickY, double viewport)
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(Heights, scroll, clickY, viewport));

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    public void MessageIndexAt_EmptyOrNegativeViewport_MinusOne(double viewport)
        => Assert.Equal(-1, UixChatCopy.MessageIndexAt(Heights, 0.0, 0.0, viewport));

    [Fact]
    public void MessageIndexAt_NegativeHeight_CountsAsZero()
    {
        double[] heights = { 10.0, -5.0, 10.0 }; // [0,10) [10,10) [10,20)
        Assert.Equal(0, UixChatCopy.MessageIndexAt(heights, 0.0, 9.0, 40.0));
        Assert.Equal(2, UixChatCopy.MessageIndexAt(heights, 0.0, 10.0, 40.0));
        Assert.Equal(2, UixChatCopy.MessageIndexAt(heights, 0.0, 19.0, 40.0));
        Assert.Equal(-1, UixChatCopy.MessageIndexAt(heights, 0.0, 20.0, 40.0));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void MessageIndexAt_NonFiniteHeight_CountsAsZero(double bad)
    {
        double[] heights = { bad, 10.0 };
        Assert.Equal(1, UixChatCopy.MessageIndexAt(heights, 0.0, 0.0, 40.0));
        Assert.Equal(1, UixChatCopy.MessageIndexAt(heights, 0.0, 9.0, 40.0));
        Assert.Equal(-1, UixChatCopy.MessageIndexAt(heights, 0.0, 10.0, 40.0));
    }

    [Fact]
    public void MessageIndexAt_NullHeights_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixChatCopy.MessageIndexAt(null!, 0.0, 0.0, 1.0));

    [Fact]
    public void MessageIndexAt_WithHeightsFromTops_PicksTheClickedMessage()
    {
        double[] heights = UixChatCopy.HeightsFromTops(new[] { 0.0, 18.0, 54.0 }, 72.0);
        Assert.Equal(0, UixChatCopy.MessageIndexAt(heights, 0.0, 17.0, 72.0));
        Assert.Equal(1, UixChatCopy.MessageIndexAt(heights, 0.0, 18.0, 72.0));
        Assert.Equal(2, UixChatCopy.MessageIndexAt(heights, 0.0, 71.0, 72.0));
    }

    // ---------- KeepCount ----------

    [Theory]
    [InlineData(100, 30, 30, 100)] // vanilla full: keep everything of our own (longer) log
    [InlineData(10, 10, 30, 10)] // both still short and in step
    [InlineData(30, 30, 30, 30)]
    [InlineData(5, 30, 30, 5)] // vanilla holds more than we logged (seeded late): keep ours
    [InlineData(0, 0, 30, 0)]
    [InlineData(0, 12, 30, 0)]
    public void KeepCount_InStep_KeepsAllOwnLines(int own, int vanilla, int vanillaMax, int expected)
        => Assert.Equal(expected, UixChatCopy.KeepCount(own, vanilla, vanillaMax));

    [Theory]
    [InlineData(100, 0, 30, 0)] // .clearchat
    [InlineData(100, 5, 30, 5)] // cleared, then 5 new lines
    [InlineData(100, 29, 30, 29)]
    [InlineData(10, 4, 30, 4)]
    [InlineData(10, 9, 30, 9)]
    public void KeepCount_VanillaCleared_KeepsOnlyVanillasNewestCount(int own, int vanilla, int vanillaMax, int expected)
        => Assert.Equal(expected, UixChatCopy.KeepCount(own, vanilla, vanillaMax));

    [Theory]
    [InlineData(100, 0, 0, 0)]
    [InlineData(100, 1, 0, 100)]
    [InlineData(100, 0, -5, 0)]
    [InlineData(100, 3, -5, 100)]
    [InlineData(0, 0, 0, 0)]
    public void KeepCount_VanillaMaxZeroOrNegative_TreatedAsOne(int own, int vanilla, int vanillaMax, int expected)
        => Assert.Equal(expected, UixChatCopy.KeepCount(own, vanilla, vanillaMax));

    [Theory]
    [InlineData(-5, 10, 30, 0)]
    [InlineData(100, -1, 30, 0)]
    [InlineData(-1, -1, 30, 0)]
    public void KeepCount_NegativeCounts_TreatedAsZero(int own, int vanilla, int vanillaMax, int expected)
        => Assert.Equal(expected, UixChatCopy.KeepCount(own, vanilla, vanillaMax));

    // ---------- PlainLine ----------

    [Theory]
    [InlineData("a\r\nb\rc\nd", "\n", "a\nb\nc\nd")]
    [InlineData("a\r\nb\rc\nd", "\r\n", "a\r\nb\r\nc\r\nd")]
    [InlineData("a\r\n\r\nb", "\r\n", "a\r\n\r\nb")]
    [InlineData("a\n\rb", "\n", "a\n\nb")]
    [InlineData("a\r\nb", " | ", "a | b")]
    [InlineData("a\nb", "", "ab")]
    public void PlainLine_LineBreaksNormalisedToNewline(string vtml, string newline, string expected)
        => Assert.Equal(expected, UixChatCopy.PlainLine(vtml, null, newline));

    [Fact]
    public void PlainLine_BrBecomesNewline()
        => Assert.Equal("a\r\nb", UixChatCopy.PlainLine("<strong>a</strong><br>b", null, "\r\n"));

    [Fact]
    public void PlainLine_NoBreaks_SameAsToPlainText()
        => Assert.Equal("Player: hi & bye", UixChatCopy.PlainLine("<font color=\"#fff\">Player</font>: hi &amp; bye", null, "\r\n"));

    [Fact]
    public void PlainLine_HotkeyResolverPassedThrough()
        => Assert.Equal("Press T", UixChatCopy.PlainLine("Press <hk>chat</hk>", code => code == "chat" ? "T" : null, "\n"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void PlainLine_NullOrEmpty_Empty(string? vtml)
        => Assert.Equal("", UixChatCopy.PlainLine(vtml, null, "\r\n"));

    [Fact]
    public void PlainLine_NullNewline_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixChatCopy.PlainLine("a", null, null!));

    // ---------- PlainText ----------

    [Fact]
    public void PlainText_JoinsLinesWithNewline_OldestFirst_NullLineEmpty()
    {
        string text = UixChatCopy.PlainText(new[] { "a", "<b>b</b>", null, "c<br>d", "e\nf" }, null, "\r\n");
        Assert.Equal("a\r\nb\r\n\r\nc\r\nd\r\ne\r\nf", text);
    }

    [Fact]
    public void PlainText_Empty_Empty()
        => Assert.Equal("", UixChatCopy.PlainText(Array.Empty<string?>(), null, "\n"));

    [Fact]
    public void PlainText_Single_NoSeparator()
        => Assert.Equal("only", UixChatCopy.PlainText(new[] { "only" }, null, "\r\n"));

    [Fact]
    public void PlainText_OnlyNullLines_JustSeparators()
        => Assert.Equal("\n\n", UixChatCopy.PlainText(new string?[] { null, null, null }, null, "\n"));

    [Fact]
    public void PlainText_CustomSeparator()
        => Assert.Equal("a | b | c", UixChatCopy.PlainText(new[] { "a", "b", "c" }, null, " | "));

    [Fact]
    public void PlainText_HotkeyResolverPassedToEveryLine()
    {
        var seen = new List<string>();
        string text = UixChatCopy.PlainText(new[] { "<hk>a</hk>", "x", "<hk>b</hk>" }, code =>
        {
            seen.Add(code);
            return code.ToUpperInvariant();
        }, "\n");
        Assert.Equal("A\nx\nB", text);
        Assert.Equal(new[] { "a", "b" }, seen);
    }

    [Fact]
    public void PlainText_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixChatCopy.PlainText(null!, null, "\n"));
        Assert.Throws<ArgumentNullException>(() => UixChatCopy.PlainText(new[] { "a" }, null, null!));
    }
}
