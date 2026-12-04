using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixSvgPathTests
{
    private const double Eps = 1e-6;

    private static void AssertPoint(double x, double y, UixPathCommand c, double eps = Eps)
    {
        Assert.True(Math.Abs(c.X - x) < eps && Math.Abs(c.Y - y) < eps, $"expected ({x}, {y}) but was ({c.X}, {c.Y})");
    }

    private static void AssertControls(double x1, double y1, double x2, double y2, UixPathCommand c, double eps = Eps)
    {
        Assert.Equal(UixPathOp.CubicTo, c.Op);
        Assert.True(
            Math.Abs(c.X1 - x1) < eps && Math.Abs(c.Y1 - y1) < eps && Math.Abs(c.X2 - x2) < eps && Math.Abs(c.Y2 - y2) < eps,
            $"expected controls ({x1}, {y1}) ({x2}, {y2}) but were ({c.X1}, {c.Y1}) ({c.X2}, {c.Y2})");
    }

    [Fact]
    public void Parse_MoveAndLine_Absolute()
    {
        var r = UixSvgPath.Parse("M1 2L3 4");
        Assert.Equal(new[] { new UixPathCommand(UixPathOp.MoveTo, 1, 2), new UixPathCommand(UixPathOp.LineTo, 3, 4) }, r);
    }

    [Theory]
    [InlineData("M1.5.5", 1.5, 0.5)]
    [InlineData("M6-6", 6, -6)]
    [InlineData("M.5.5", 0.5, 0.5)]
    [InlineData("M-.5-.25", -0.5, -0.25)]
    [InlineData("M1e2-1E-1", 100, -0.1)]
    [InlineData("M+3+4", 3, 4)]
    [InlineData("M 1 , 2", 1, 2)]
    [InlineData("M1,2", 1, 2)]
    public void Parse_CompactNumbers(string d, double x, double y)
    {
        var r = UixSvgPath.Parse(d);
        Assert.Single(r);
        Assert.Equal(UixPathOp.MoveTo, r[0].Op);
        AssertPoint(x, y, r[0]);
    }

    [Fact]
    public void Parse_CompactRelativeLineChain()
    {
        var r = UixSvgPath.Parse("M0 0l6 6 6-6");
        Assert.Equal(3, r.Count);
        AssertPoint(6, 6, r[1]);
        AssertPoint(12, 0, r[2]);
    }

    [Fact]
    public void Parse_ImplicitLineToAfterAbsoluteMove()
    {
        var r = UixSvgPath.Parse("M1 1 2 2 3 3");
        Assert.Equal(new[] { UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.LineTo }, r.Select(c => c.Op));
        AssertPoint(2, 2, r[1]);
        AssertPoint(3, 3, r[2]);
    }

    [Fact]
    public void Parse_ImplicitLineToAfterRelativeMoveIsRelative()
    {
        var r = UixSvgPath.Parse("m1 1 2 2 1 0");
        Assert.Equal(new[] { UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.LineTo }, r.Select(c => c.Op));
        AssertPoint(1, 1, r[0]);
        AssertPoint(3, 3, r[1]);
        AssertPoint(4, 3, r[2]);
    }

    [Fact]
    public void Parse_RelativeMoveIsRelativeToCurrentPoint()
    {
        var r = UixSvgPath.Parse("M1 1L4 5m2 2");
        Assert.Equal(UixPathOp.MoveTo, r[2].Op);
        AssertPoint(6, 7, r[2]);
    }

    [Fact]
    public void Parse_RepeatedCommandWithoutLetter()
    {
        var r = UixSvgPath.Parse("M0 0L1 1 2 2C1 1 2 2 3 3 4 4 5 5 6 6");
        Assert.Equal(new[] { UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.LineTo, UixPathOp.CubicTo, UixPathOp.CubicTo }, r.Select(c => c.Op));
        AssertPoint(6, 6, r[4]);
    }

    [Fact]
    public void Parse_HorizontalAndVertical_AbsoluteAndRelative()
    {
        var r = UixSvgPath.Parse("M1 2H5V7h-1v-2");
        Assert.Equal(5, r.Count);
        Assert.All(r.Skip(1), c => Assert.Equal(UixPathOp.LineTo, c.Op));
        AssertPoint(5, 2, r[1]);
        AssertPoint(5, 7, r[2]);
        AssertPoint(4, 7, r[3]);
        AssertPoint(4, 5, r[4]);
    }

    [Fact]
    public void Parse_Cubic_AbsoluteAndRelative()
    {
        var abs = UixSvgPath.Parse("M0 0C1 2 3 4 5 6");
        Assert.Equal(new UixPathCommand(UixPathOp.CubicTo, 5, 6, 1, 2, 3, 4), abs[1]);

        var rel = UixSvgPath.Parse("M10 10c1 2 3 4 5 6");
        Assert.Equal(new UixPathCommand(UixPathOp.CubicTo, 15, 16, 11, 12, 13, 14), rel[1]);
    }

    [Fact]
    public void Parse_SmoothCubic_ReflectsPreviousSecondControl()
    {
        var r = UixSvgPath.Parse("M0 0C1 1 2 2 3 3S5 5 6 6");
        AssertControls(4, 4, 5, 5, r[2]);
        AssertPoint(6, 6, r[2]);
    }

    [Fact]
    public void Parse_SmoothCubicChain_ReflectsPreviousS()
    {
        var r = UixSvgPath.Parse("M0 0S1 1 2 2S3 3 4 4");
        AssertControls(0, 0, 1, 1, r[1]); // no preceding C/S: first control = current point
        AssertControls(3, 3, 3, 3, r[2]); // reflection of (1,1) about (2,2)
        AssertPoint(4, 4, r[2]);
    }

    [Fact]
    public void Parse_SmoothCubicWithoutPrecedingCubic_UsesCurrentPoint()
    {
        var r = UixSvgPath.Parse("M1 1L3 3S5 6 7 8");
        AssertControls(3, 3, 5, 6, r[2]);
    }

    [Fact]
    public void Parse_RelativeSmoothCubic()
    {
        var r = UixSvgPath.Parse("M0 0c1 1 2 2 3 3s2 2 3 3");
        AssertControls(4, 4, 5, 5, r[2]);
        AssertPoint(6, 6, r[2]);
    }

    [Fact]
    public void Parse_Quadratic_BecomesCubic()
    {
        var r = UixSvgPath.Parse("M0 0Q3 3 6 0");
        AssertControls(2, 2, 4, 2, r[1]);
        AssertPoint(6, 0, r[1]);
    }

    [Fact]
    public void Parse_SmoothQuadratic_ReflectsPreviousControl()
    {
        // Q control (3,3) reflected about (6,0) gives (9,-3); cubic from (6,0) via (9,-3) to (12,0).
        var r = UixSvgPath.Parse("M0 0Q3 3 6 0T12 0");
        AssertControls(8, -2, 10, -2, r[2]);
        AssertPoint(12, 0, r[2]);
    }

    [Fact]
    public void Parse_SmoothQuadraticWithoutPrecedingQuadratic_IsStraight()
    {
        var r = UixSvgPath.Parse("M1 1T4 4");
        AssertControls(1, 1, 2, 2, r[1]);
        AssertPoint(4, 4, r[1]);
    }

    [Fact]
    public void Parse_SmoothQuadraticAfterCubic_DoesNotReflect()
    {
        var r = UixSvgPath.Parse("M0 0C0 3 3 3 3 0T6 0");
        // Previous command is C, not Q/T: control is the current point (3,0), i.e. a straight segment.
        AssertControls(3, 0, 4, 0, r[2]);
    }

    [Fact]
    public void Parse_Close_ReturnsToSubpathStart()
    {
        var r = UixSvgPath.Parse("M1 1L5 1L5 5Z");
        Assert.Equal(new UixPathCommand(UixPathOp.Close, 1, 1), r[^1]);
    }

    [Fact]
    public void Parse_CloseThenRelative_StartsFromSubpathStart()
    {
        var r = UixSvgPath.Parse("M1 1L5 1L5 5zl1 0");
        Assert.Equal(UixPathOp.Close, r[3].Op);
        Assert.Equal(UixPathOp.LineTo, r[4].Op);
        AssertPoint(2, 1, r[4]);
    }

    [Fact]
    public void Parse_MultipleSubpaths_CloseToTheirOwnStart()
    {
        var r = UixSvgPath.Parse("M0 0L1 0ZM5 5L6 5Z");
        Assert.Equal(new UixPathCommand(UixPathOp.Close, 0, 0), r[2]);
        Assert.Equal(new UixPathCommand(UixPathOp.Close, 5, 5), r[5]);
    }

    [Fact]
    public void Parse_NumberAfterClose_IsMalformedAndStops()
    {
        var r = UixSvgPath.Parse("M0 0L1 1Z 5 5");
        Assert.Equal(new[] { UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.Close }, r.Select(c => c.Op));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    [InlineData("1 2 L3 4", 0)]      // no leading command
    [InlineData("M1 2L3", 1)]        // missing y
    [InlineData("M1 2X3 4", 1)]      // unknown command letter
    [InlineData("M1 2L.", 1)]        // lone dot is not a number
    [InlineData("M1 2C1 2 3", 1)]    // truncated cubic
    [InlineData("M1", 0)]            // truncated move
    [InlineData("M0 0A5 5 0 2 1 10 0", 1)] // invalid arc flag
    [InlineData("M0 0A5 5 0 0 1 10", 1)]   // truncated arc
    public void Parse_MalformedInput_KeepsValidPrefix(string d, int expectedCount)
    {
        Assert.Equal(expectedCount, UixSvgPath.Parse(d).Count);
    }

    [Fact]
    public void Parse_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSvgPath.Parse(null!));
    }

    [Fact]
    public void Parse_Arc_SemicircleSplitsIntoTwoSegments()
    {
        var r = UixSvgPath.Parse("M0 0A5 5 0 0 1 10 0");
        Assert.Equal(3, r.Count);
        Assert.All(r.Skip(1), c => Assert.Equal(UixPathOp.CubicTo, c.Op));
        AssertPoint(5, -5, r[1]); // sweep=1: through the top (y-down)
        Assert.Equal(10d, r[2].X);
        Assert.Equal(0d, r[2].Y);
    }

    [Fact]
    public void Parse_Arc_CompactFlagsAreSplitPerCharacter()
    {
        var spaced = UixSvgPath.Parse("M0 0A5 5 0 0 1 10 0");
        var compact = UixSvgPath.Parse("M0 0A5 5 0 0110 0");
        Assert.Equal(spaced, compact);
    }

    [Fact]
    public void Parse_Arc_RelativeEndpoint()
    {
        var r = UixSvgPath.Parse("M10 10a5 5 0 0 0 10 0");
        AssertPoint(15, 15, r[1]); // sweep=0: through the bottom
        Assert.Equal(20d, r[^1].X);
        Assert.Equal(10d, r[^1].Y);
    }

    [Fact]
    public void ArcToCubics_SweepFlagChoosesSide()
    {
        var cw = UixSvgPath.ArcToCubics(0, 0, 5, 5, 0, false, true, 10, 0);
        var ccw = UixSvgPath.ArcToCubics(0, 0, 5, 5, 0, false, false, 10, 0);
        AssertPoint(5, -5, cw[0]);
        AssertPoint(5, 5, ccw[0]);
    }

    [Fact]
    public void ArcToCubics_QuarterCircleIsOneSegmentWithStandardControls()
    {
        // From (5,0) to (0,5) around (0,0): +90 degrees.
        var r = UixSvgPath.ArcToCubics(5, 0, 5, 5, 0, false, true, 0, 5);
        Assert.Single(r);
        double k = 4d / 3d * Math.Tan(Math.PI / 8d) * 5d; // ~2.7614
        AssertControls(5, k, k, 5, r[0]);
        Assert.Equal(0d, r[0].X);
        Assert.Equal(5d, r[0].Y);
    }

    [Fact]
    public void ArcToCubics_LargeArcSplitsIntoSegmentsOfAtMost90Degrees()
    {
        // Same endpoints, large arc the other way round (0,0): -270 degrees -> 3 segments.
        var r = UixSvgPath.ArcToCubics(5, 0, 5, 5, 0, true, false, 0, 5);
        Assert.Equal(3, r.Count);
        AssertPoint(0, -5, r[0]);
        AssertPoint(-5, 0, r[1]);
        Assert.Equal(0d, r[2].X);
        Assert.Equal(5d, r[2].Y);
        // Every segment end lies on the circle around (0,0).
        Assert.All(r, c => Assert.InRange(Math.Sqrt(c.X * c.X + c.Y * c.Y), 5 - Eps, 5 + Eps));
    }

    [Fact]
    public void ArcToCubics_RadiiTooSmallAreScaledUp()
    {
        var r = UixSvgPath.ArcToCubics(0, 0, 1, 1, 0, false, true, 10, 0);
        Assert.Equal(2, r.Count);
        AssertPoint(5, -5, r[0]);
    }

    [Fact]
    public void ArcToCubics_NegativeRadiiUseAbsoluteValue()
    {
        Assert.Equal(
            UixSvgPath.ArcToCubics(0, 0, 5, 5, 0, false, true, 10, 0),
            UixSvgPath.ArcToCubics(0, 0, -5, -5, 0, false, true, 10, 0));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 0)]
    public void ArcToCubics_ZeroRadiusIsStraightLine(double rx, double ry)
    {
        var r = UixSvgPath.ArcToCubics(0, 0, rx, ry, 0, false, true, 10, 3);
        Assert.Equal(new[] { new UixPathCommand(UixPathOp.LineTo, 10, 3) }, r);
    }

    [Fact]
    public void ArcToCubics_IdenticalEndpointsGiveNothing()
    {
        Assert.Empty(UixSvgPath.ArcToCubics(3, 4, 5, 5, 0, true, true, 3, 4));
    }

    [Fact]
    public void ArcToCubics_RotatedEllipse_EndsExactlyAtEndpoint()
    {
        var r = UixSvgPath.ArcToCubics(1, 2, 8, 3, 30, true, true, 7, 9);
        Assert.NotEmpty(r);
        Assert.InRange(r.Count, 1, 4);
        Assert.Equal(7d, r[^1].X);
        Assert.Equal(9d, r[^1].Y);
    }

    [Fact]
    public void RoundedRect_ProducesFourCornersAndClose()
    {
        var r = UixSvgPath.RoundedRect(0, 0, 10, 10, 2);
        Assert.Equal(
            new[]
            {
                UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.CubicTo, UixPathOp.LineTo, UixPathOp.CubicTo,
                UixPathOp.LineTo, UixPathOp.CubicTo, UixPathOp.LineTo, UixPathOp.CubicTo, UixPathOp.Close,
            },
            r.Select(c => c.Op));
        AssertPoint(2, 0, r[0]);
        AssertPoint(8, 0, r[1]);
        AssertPoint(10, 2, r[2]);
        AssertPoint(10, 8, r[3]);
        AssertPoint(8, 10, r[4]);
        AssertPoint(2, 10, r[5]);
        AssertPoint(0, 8, r[6]);
        AssertPoint(0, 2, r[7]);
        AssertPoint(2, 0, r[8]);
        Assert.Equal(new UixPathCommand(UixPathOp.Close, 2, 0), r[9]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void RoundedRect_ZeroOrNegativeRadiusIsPlainRectangle(double rx)
    {
        var r = UixSvgPath.RoundedRect(1, 2, 10, 5, rx);
        Assert.Equal(
            new[] { UixPathOp.MoveTo, UixPathOp.LineTo, UixPathOp.LineTo, UixPathOp.LineTo, UixPathOp.LineTo, UixPathOp.Close },
            r.Select(c => c.Op));
        AssertPoint(1, 2, r[0]);
        AssertPoint(11, 2, r[1]);
        AssertPoint(11, 7, r[2]);
        AssertPoint(1, 7, r[3]);
        AssertPoint(1, 2, r[4]);
    }

    [Fact]
    public void RoundedRect_RadiusClampedToHalfTheShortSide()
    {
        var r = UixSvgPath.RoundedRect(0, 0, 10, 4, 9);
        AssertPoint(2, 0, r[0]);
        AssertPoint(8, 0, r[1]);
        AssertPoint(10, 2, r[2]);
        Assert.Equal(UixPathOp.Close, r[^1].Op);
    }

    [Fact]
    public void RoundedRect_FractionalCoordinatesUseInvariantFormatting()
    {
        var r = UixSvgPath.RoundedRect(8.5, 8.5, 11, 11, 2);
        AssertPoint(10.5, 8.5, r[0]);
        AssertPoint(17.5, 8.5, r[1]);
        AssertPoint(19.5, 10.5, r[2]);
        Assert.Equal(10, r.Count);
    }

    [Fact]
    public void ParseIcon_PathCircleAndRect()
    {
        var r = UixSvgPath.ParseIcon("""<path d="M6 9l6 6 6-6"/><circle cx="12" cy="8" r="4"/><rect x="0" y="0" width="10" height="10" rx="2"/>""");
        Assert.Equal(new UixPathCommand(UixPathOp.MoveTo, 6, 9), r[0]);
        Assert.Equal(new UixPathCommand(UixPathOp.LineTo, 12, 15), r[1]);
        Assert.Equal(new UixPathCommand(UixPathOp.LineTo, 18, 9), r[2]);
        Assert.Equal(new UixPathCommand(UixPathOp.Circle, 12, 8, 4), r[3]);
        Assert.Equal(UixSvgPath.RoundedRect(0, 0, 10, 10, 2), r.Skip(4).ToArray());
    }

    [Fact]
    public void ParseIcon_MissingAttributesDefaultToZero_UnknownElementsIgnored()
    {
        var r = UixSvgPath.ParseIcon("""<line x1="0" y1="0" x2="5" y2="5"/><circle r="2"/><path stroke="red"/>""");
        Assert.Equal(new[] { new UixPathCommand(UixPathOp.Circle, 0, 0, 2) }, r);
    }

    [Fact]
    public void ParseIcon_EmptyAndNull()
    {
        Assert.Empty(UixSvgPath.ParseIcon(""));
        Assert.Throws<ArgumentNullException>(() => UixSvgPath.ParseIcon(null!));
    }
}

public class UixIconPathsTests
{
    private static readonly UixIcon[] HandDrawn =
    {
        UixIcon.Check, UixIcon.Dash, UixIcon.Minus, UixIcon.Plus, UixIcon.Search, UixIcon.Close, UixIcon.ErrorCircle,
    };

    public static IEnumerable<object[]> SvgIcons()
        => Enum.GetValues<UixIcon>().Where(i => Array.IndexOf(HandDrawn, i) < 0).Select(i => new object[] { i });

    public static IEnumerable<object[]> HandDrawnIcons() => HandDrawn.Select(i => new object[] { i });

    [Theory]
    [MemberData(nameof(SvgIcons))]
    public void Commands_SvgIcon_NonEmptyAndInsideViewBox(UixIcon icon)
    {
        Assert.NotNull(UixIconPaths.Body(icon));
        IReadOnlyList<UixPathCommand>? commands = UixIconPaths.Commands(icon);
        Assert.NotNull(commands);
        Assert.NotEmpty(commands!);
        Assert.Contains(commands![0].Op, new[] { UixPathOp.MoveTo, UixPathOp.Circle });
        Assert.All(commands, c =>
        {
            double r = c.Op == UixPathOp.Circle ? c.X1 : 0d;
            Assert.InRange(c.X - r, 0d, 24d);
            Assert.InRange(c.X + r, 0d, 24d);
            Assert.InRange(c.Y - r, 0d, 24d);
            Assert.InRange(c.Y + r, 0d, 24d);
        });
    }

    [Theory]
    [MemberData(nameof(SvgIcons))]
    public void Commands_SvgIcon_ParsesEveryElementAndCloseCount(UixIcon icon)
    {
        string body = UixIconPaths.Body(icon)!;
        var commands = UixIconPaths.Commands(icon)!;
        int circles = CountOf(body, "<circle");
        int rects = CountOf(body, "<rect");
        int zs = body.Count(ch => ch is 'z' or 'Z');
        Assert.Equal(circles, commands.Count(c => c.Op == UixPathOp.Circle));
        Assert.Equal(zs + rects, commands.Count(c => c.Op == UixPathOp.Close));
    }

    [Theory]
    [MemberData(nameof(SvgIcons))]
    public void Commands_AreCached(UixIcon icon)
    {
        Assert.Same(UixIconPaths.Commands(icon), UixIconPaths.Commands(icon));
    }

    [Theory]
    [MemberData(nameof(HandDrawnIcons))]
    public void Commands_HandDrawnBuiltIns_AreNull(UixIcon icon)
    {
        Assert.Null(UixIconPaths.Body(icon));
        Assert.Null(UixIconPaths.Commands(icon));
    }

    [Fact]
    public void Commands_ChevronDown_Exact()
    {
        Assert.Equal(
            new[]
            {
                new UixPathCommand(UixPathOp.MoveTo, 6, 9),
                new UixPathCommand(UixPathOp.LineTo, 12, 15),
                new UixPathCommand(UixPathOp.LineTo, 18, 9),
            },
            UixIconPaths.Commands(UixIcon.ChevronDown));
    }

    private static int CountOf(string s, string sub)
    {
        int n = 0;
        for (int i = s.IndexOf(sub, StringComparison.Ordinal); i >= 0; i = s.IndexOf(sub, i + sub.Length, StringComparison.Ordinal))
        {
            n++;
        }
        return n;
    }
}
