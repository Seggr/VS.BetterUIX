using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for <c>playground/js/widgets/scroll.js</c> (TODO-0436; no JS engine): its SCROLL_* constants equal
/// <see cref="UixScrollView"/> / <see cref="UixScrollLogic"/>, and the scroll* functions keep the shape of their C# originals
/// (<see cref="UixScrollLogic"/> one-axis maths, <see cref="UixScrollAxes"/> two-axis decisions), whitespace-normalised source checked.
/// </summary>
public class ScrollPlaygroundJsSyncTests
{
    private const string ScrollJsRelativePath = "playground/js/widgets/scroll.js";

    private static string ReadRepoFile(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string ScrollJs() => ReadRepoFile("playground", "js", "widgets", "scroll.js");

    /// <summary>Whitespace-normalised body (line comments stripped) of <c>export function {name}(...) { ... }</c> in scroll.js.</summary>
    private static string Body(string name)
    {
        Match fn = Regex.Match(ScrollJs(), @"(?ms)^export\s+function\s+" + Regex.Escape(name) + @"\s*\((?<params>[^)]*)\)\s*\{(?<body>.*?)^\}");
        Assert.True(fn.Success, $"{ScrollJsRelativePath}: export function {name}(...) not found.");
        return Regex.Replace(Regex.Replace(fn.Groups["body"].Value, @"//[^\n]*", ""), @"\s+", " ").Trim();
    }

    private static string Params(string name)
    {
        Match fn = Regex.Match(ScrollJs(), @"(?ms)^export\s+function\s+" + Regex.Escape(name) + @"\s*\((?<params>[^)]*)\)\s*\{");
        Assert.True(fn.Success, $"{ScrollJsRelativePath}: export function {name}(...) not found.");
        return Regex.Replace(fn.Groups["params"].Value, @"\s+", " ").Trim();
    }

    private static void AssertBody(string function, params string[] statements)
    {
        string body = Body(function);
        foreach (string statement in statements)
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal),
                $"{ScrollJsRelativePath}: {function} no longer contains '{statement}'; body: {body}");
        }
    }

    private static double JsConst(string name)
    {
        Match m = Regex.Match(ScrollJs(), @"(?m)^export\s+const\s+" + Regex.Escape(name) + @"\s*=\s*(?<v>-?[0-9]*\.?[0-9]+)\s*;");
        Assert.True(m.Success, $"{ScrollJsRelativePath}: 'export const {name} = <number>;' not found.");
        return double.Parse(m.Groups["v"].Value, CultureInfo.InvariantCulture);
    }

    // ---------- Constants ----------

    [Theory]
    [InlineData("SCROLL_GUTTER", UixScrollView.Gutter)]
    [InlineData("SCROLL_EDGE_INSET", UixScrollView.EdgeInset)]
    [InlineData("SCROLL_MIN_THUMB", UixScrollLogic.MinThumb)]
    [InlineData("SCROLL_WHEEL_STEP", UixScrollLogic.WheelStep)]
    [InlineData("SCROLL_PAGE_FRACTION", UixScrollLogic.PageFraction)]
    public void Constant_EqualsCSharp(string jsName, float csValue)
    {
        Assert.Equal((double)csValue, JsConst(jsName), 5);
    }

    /// <summary>Every exported SCROLL_* constant is one of the synced five (a new one needs a sync row above).</summary>
    [Fact]
    public void Constants_AllSynced()
    {
        string[] exported = Regex.Matches(ScrollJs(), @"(?m)^export\s+const\s+(?<n>SCROLL_\w+)\s*=").Select(m => m.Groups["n"].Value)
            .OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "SCROLL_EDGE_INSET", "SCROLL_GUTTER", "SCROLL_MIN_THUMB", "SCROLL_PAGE_FRACTION", "SCROLL_WHEEL_STEP" }, exported);
    }

    // ---------- UixScrollLogic ports ----------

    [Fact]
    public void ScrollLogicPorts_Shape()
    {
        string js = ScrollJs();
        Assert.Contains("const num = (v) => (Number.isNaN(v) ? 0 : v);", js); // Sanitize: NaN counts as 0
        AssertBody("scrollMaxOffset", "return Math.max(0, num(content) - Math.max(0, num(viewport)));");
        AssertBody("scrollCanScroll", "return scrollMaxOffset(content, viewport) > 0.5;");
        AssertBody("scrollClamp", "return Math.min(Math.max(num(offset), 0), scrollMaxOffset(content, viewport));");
        Assert.Equal("viewport, content, track, minThumb = SCROLL_MIN_THUMB", Params("scrollThumbLength"));
        AssertBody("scrollThumbLength",
            "const t = Math.max(0, num(track));",
            "const c = num(content);",
            "const v = Math.max(0, num(viewport));",
            "if (t <= 0 || c <= v || c <= 0) return t;",
            "return Math.min(Math.max(t * v / c, Math.min(Math.max(0, minThumb), t)), t);");
        AssertBody("scrollThumbStart",
            "const max = scrollMaxOffset(content, viewport);",
            "const range = Math.max(0, track - thumb);",
            "return max <= 0 || range <= 0 ? 0 : range * scrollClamp(offset, content, viewport) / max;");
        AssertBody("scrollOffsetForThumb",
            "const max = scrollMaxOffset(content, viewport);",
            "const range = Math.max(0, track - thumb);",
            "return max <= 0 || range <= 0 ? 0 : Math.min(Math.max(num(thumbStart), 0), range) / range * max;");
        Assert.Equal("offset, notches, content, viewport, step = SCROLL_WHEEL_STEP", Params("scrollWheel"));
        AssertBody("scrollWheel", "return scrollClamp(offset - num(notches) * step, content, viewport);");
        AssertBody("scrollPage",
            "return scrollClamp(offset + Math.sign(direction) * Math.max(0, viewport) * SCROLL_PAGE_FRACTION, content, viewport);");
        AssertBody("scrollTrackPageDirection", "return pointer < thumbStart ? -1 : pointer >= thumbStart + thumbLength ? 1 : 0;");
    }

    // ---------- UixScrollAxes ports ----------

    [Fact]
    public void ScrollBars_PortsUixScrollAxesBars()
    {
        Assert.Equal("contentWidth, contentHeight, viewportWidth, viewportHeight, horizontal, verticalBarSpace = SCROLL_GUTTER, "
            + "horizontalBarSpace = SCROLL_GUTTER", Params("scrollBars"));
        AssertBody("scrollBars",
            "const cw = num(contentWidth);",
            "const ch = num(contentHeight);",
            "if (!horizontal) return { vertical: scrollCanScroll(ch, viewportHeight), horizontal: false, extentWidth: cw, extentHeight: ch };",
            "const vs = Math.max(0, num(verticalBarSpace));",
            "const hs = Math.max(0, num(horizontalBarSpace));",
            "let v = scrollCanScroll(ch, viewportHeight);",
            "let h = scrollCanScroll(cw + (v ? vs : 0), viewportWidth);",
            "v = scrollCanScroll(ch + (h ? hs : 0), viewportHeight);",
            "h = scrollCanScroll(cw + (v ? vs : 0), viewportWidth);",
            "return { vertical: v, horizontal: h, extentWidth: cw + (v ? vs : 0), extentHeight: ch + (h ? hs : 0) };");

        // The C# original has the same two settling rounds.
        string cs = Regex.Replace(ReadRepoFile("BetterUIX.Controls", "Controls", "UixScrollAxes.cs"), @"\s+", " ");
        Assert.Contains("bool v = UixScrollLogic.CanScroll(ch, viewportHeight); bool h = UixScrollLogic.CanScroll(cw + (v ? vs : 0f), viewportWidth); "
            + "v = UixScrollLogic.CanScroll(ch + (h ? hs : 0f), viewportHeight); h = UixScrollLogic.CanScroll(cw + (v ? vs : 0f), viewportWidth);", cs);
    }

    [Fact]
    public void ScrollTracks_PortUixScrollAxesTracks()
    {
        Assert.Equal("viewportHeight, horizontalBar, gutter = SCROLL_GUTTER, inset = SCROLL_EDGE_INSET", Params("scrollVerticalTrack"));
        AssertBody("scrollVerticalTrack", "return Math.max(0, num(viewportHeight) - 2 * inset - (horizontalBar ? Math.max(0, gutter) : 0));");
        Assert.Equal("viewportWidth, verticalBar, gutter = SCROLL_GUTTER, inset = SCROLL_EDGE_INSET", Params("scrollHorizontalTrack"));
        AssertBody("scrollHorizontalTrack", "return Math.max(0, num(viewportWidth) - 2 * inset - (verticalBar ? Math.max(0, gutter) : 0));");
    }

    /// <summary>
    /// scrollHitTest: viewport-local, right strip / bottom strip (only with the horizontal bar) / corner only when both bars show (bottom-right
    /// with no vertical bar is the horizontal bar's), outside 'none'. The part names are the <see cref="UixScrollPart"/> names lowercased.
    /// </summary>
    [Fact]
    public void ScrollHitTest_PortsUixScrollAxesHitTest()
    {
        Assert.Equal("x, y, w, h, bars, gutter = SCROLL_GUTTER", Params("scrollHitTest"));
        AssertBody("scrollHitTest",
            "const g = Math.max(0, gutter);",
            "if (!(x >= 0 && x < w && y >= 0 && y < h)) return 'none';",
            "const inRight = x >= w - g;",
            "const inBottom = bars.horizontal && y >= h - g;",
            "if (inRight && inBottom) return bars.vertical ? 'corner' : 'horizontal';",
            "if (inRight) return 'vertical';",
            "return inBottom ? 'horizontal' : 'none';");
        string[] names = Regex.Matches(Body("scrollHitTest"), @"'(?<n>[a-z]+)'").Select(m => m.Groups["n"].Value).Distinct()
            .OrderBy(n => n, StringComparer.Ordinal).ToArray();
        string[] expected = Enum.GetNames<UixScrollPart>().Select(n => n.ToLowerInvariant()).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, names);
    }

    [Fact]
    public void ScrollWheelAxis_PortsUixScrollAxesWheelAxis()
    {
        Assert.Equal("shift, horizontal, bars", Params("scrollWheelAxis"));
        AssertBody("scrollWheelAxis",
            "if (!horizontal) return bars.vertical ? 'vertical' : 'none';",
            "if (shift) return bars.horizontal ? 'horizontal' : bars.vertical ? 'vertical' : 'none';",
            "return bars.vertical ? 'vertical' : bars.horizontal ? 'horizontal' : 'none';");
        string[] names = Regex.Matches(Body("scrollWheelAxis"), @"'(?<n>[a-z]+)'").Select(m => m.Groups["n"].Value).Distinct()
            .OrderBy(n => n, StringComparer.Ordinal).ToArray();
        string[] expected = Enum.GetNames<UixScrollAxis>().Select(n => n.ToLowerInvariant()).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, names);
    }

    // ---------- The live widget ----------

    /// <summary>
    /// initScrollView uses the ports like UixScrollView: bars from the content size (horizontal only with data-horizontal), shift + wheel
    /// through scrollWheelAxis (shift only read with the horizontal axis on), a corner press taken by neither bar, the vertical strip only
    /// while its bar shows; registered as the 'scrollview' widget.
    /// </summary>
    [Fact]
    public void InitScrollView_UsesThePorts_RegisteredAsScrollviewWidget()
    {
        string body = Body("initScrollView");
        foreach (string statement in new[]
        {
            "const horizontal = root.hasAttribute('data-horizontal');",
            "s.bars = scrollBars(horizontal ? content.scrollWidth : 0, content.scrollHeight, vw, vh, horizontal);",
            "const shift = horizontal && e.shiftKey;",
            "const axis = scrollWheelAxis(shift, horizontal, s.bars);",
            "if (axis === 'none') return;",
            "const part = scrollHitTest(p.x, p.y, vw, vh, s.bars);",
            "if (part === 'none' || (part === 'vertical' && !s.bars.vertical)) return;",
            "if (part === 'corner') return;",
            "track.dataset.uixStyle = 'scrollbar.track';",
            "thumb.dataset.uixStyle = 'scrollbar.thumb';",
        })
        {
            Assert.True(body.Contains(statement, StringComparison.Ordinal), $"{ScrollJsRelativePath}: initScrollView no longer contains '{statement}'.");
        }
        int corner = body.IndexOf("if (part === 'corner') return;", StringComparison.Ordinal);
        int prevent = body.IndexOf("e.preventDefault(); if (part === 'corner') return;", StringComparison.Ordinal);
        Assert.True(corner >= 0 && prevent >= 0, $"{ScrollJsRelativePath}: a corner press must be taken (preventDefault) before returning.");

        string index = Regex.Replace(ReadRepoFile("playground", "js", "widgets", "index.js"), @"\s+", " ");
        Assert.Contains("import * as Sc from './scroll.js';", index);
        Assert.Contains("scrollview: Sc.initScrollView,", index);
    }

    /// <summary>scroll.js takes the thumb widths from interfaces.js SCROLLBAR (synced to UixScrollView there), not its own copies.</summary>
    [Fact]
    public void ScrollJs_ImportsScrollbarThumbWidths()
    {
        string js = ScrollJs();
        Assert.Matches(@"(?m)^import\s*\{\s*SCROLLBAR\s*\}\s*from\s*'\.\./interfaces\.js';", js);
        Assert.DoesNotMatch(@"export\s+const\s+SCROLL_THUMB", js);
        Assert.Contains("SCROLLBAR.thumbHoverWidth : SCROLLBAR.thumbWidth", js);
    }
}
