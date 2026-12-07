using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Welcome screen resize fix (2026-12-06): <see cref="UixMainMenuScreenLayout.Compute"/> is a pure function of the CURRENT window
/// size and GUI scale, checked over a sweep of sizes, scales and button counts against the layout rules (expectations computed
/// from the rules, not hard-coded). Sidebar 303 px x scale, ornate Md buttons (44 px), logo aspect 2000 / 1022.
/// </summary>
public class UixMainMenuScreenLayoutSweepTests
{
    private const float Eps = 1e-3f;
    private const float Aspect = 2000f / 1022f;
    private const float Md = 44f;
    private const float Sidebar = 303f;

    private static UixMainMenuScreen Compute(float w, float h, float s, int count)
        => UixMainMenuScreenLayout.Compute(w, h, s, Sidebar * s, count, Md, Aspect);

    private static void Near(float expected, float actual, string what) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    public static IEnumerable<object[]> Sweep()
    {
        (float, float)[] sizes =
        {
            (800f, 400f), (1024f, 768f), (1105f, 720f), (1280f, 720f), (1366f, 768f), (1600f, 900f), (1920f, 1080f),
            (2000f, 800f), (2560f, 1080f), (2560f, 1440f), (3840f, 2160f), (600f, 300f), (400f, 200f), (1280f, 300f),
        };
        foreach ((float w, float h) in sizes)
        {
            foreach (float s in new[] { 1f, 1.25f, 1.5f, 2f, 3f })
            {
                foreach (int n in new[] { 3, 4, 5 })
                {
                    yield return new object[] { w, h, s, n };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void Compute_Deterministic(float w, float h, float s, int count)
    {
        UixMainMenuScreen a = Compute(w, h, s, count);
        // A different size in between must not leak into the next result (no cached state).
        Compute(w * 0.5f + 17f, h * 0.75f + 3f, s + 0.5f, count + 1);
        UixMainMenuScreen b = Compute(w, h, s, count);
        Assert.Equal(a.Bar, b.Bar);
        Assert.Equal(a.Buttons, b.Buttons);
        Assert.Equal(a.Credits, b.Credits);
        Assert.Equal(a.Logo, b.Logo);
        Assert.Equal(a.Greeting, b.Greeting);
        Assert.Equal(a.GreetingClose, b.GreetingClose);
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void Compute_Bar_FullWidth_AtTheBottom(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        Near(0f, m.Bar.X, "bar x");
        Near(w, m.Bar.Width, "bar width");
        Near(h, m.Bar.Bottom, "bar bottom");
        Near(Math.Min(h, 32f * s), m.Bar.Height, "bar height");
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void Compute_Buttons_CentredWhenTheyFit_ClearOfBar_ClampedAtTop(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        // R13: the stack is whole-px button heights and gaps (each rounded), its top snapped to a whole px, so centring and the
        // bar gap hold within half a pixel.
        const float Half = 0.5f + Eps;
        float stack = count * UixPixel.RoundHalfUp(Md * s) + (count - 1) * UixPixel.RoundHalfUp(10f * s);
        float barTop = m.Bar.Y;
        float centredTop = h / 2f - stack / 2f;
        Assert.Equal(count, m.Buttons.Length);
        float top = m.Buttons[0].Y;
        float bottom = m.Buttons[^1].Bottom;
        Near(stack, bottom - top, "stack height");
        Assert.Equal(MathF.Round(top), top);
        Near(UixPixel.RoundHalfUp(Math.Max(24f * s, Math.Min(centredTop, barTop - 16f * s - stack))), top, "stack top");

        if (centredTop >= 24f * s && centredTop + stack <= barTop - 16f * s)
        {
            // Fits: centred on the window's middle.
            Assert.True(Math.Abs(h / 2f - (top + bottom) / 2f) <= Half, $"stack centre {(top + bottom) / 2f} vs {h / 2f}");
        }
        else if (barTop - 16f * s - stack >= 24f * s)
        {
            // Too low for centring: pushed up to keep the bar gap.
            Assert.True(Math.Abs(barTop - 16f * s - bottom) <= Half, $"stack bottom {bottom} vs bar gap {barTop - 16f * s}");
        }
        else
        {
            // Tiny window: clamped at Top.
            Near(UixPixel.RoundHalfUp(24f * s), top, "stack top at Top");
        }

        Assert.True(top >= 24f * s - Half, $"stack top {top} above Top");
        if (barTop - 16f * s - stack >= 24f * s)
        {
            Assert.True(bottom <= barTop - 16f * s + Half, $"stack bottom {bottom} reaches into the bar gap");
            Assert.All(m.Buttons, b => Assert.False(b.Intersects(m.Bar), $"button {b} overlaps the bar"));
        }
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void Compute_Greeting_RightOfCentre_ClearOfColumnAndCredits_AboveBar(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        if (m.Greeting.Width <= 0f)
        {
            Assert.Equal(default, m.Greeting);
            Assert.Equal(default, m.GreetingClose);
            return;
        }

        float creditsLeft = m.Credits.Width > 0f ? m.Credits.X : w;
        float zoneLeft = Sidebar * s + 24f * s;
        float zoneRight = creditsLeft - 24f * s;
        Near(490f * s, m.Greeting.Width, "greeting width");
        Near(210f * s, m.Greeting.Height, "greeting height");
        Near(m.Bar.Y - 24f * s, m.Greeting.Bottom, "greeting bottom");
        Assert.True(m.Greeting.Right <= zoneRight + Eps, $"greeting right {m.Greeting.Right} past {zoneRight}");
        Assert.True(m.Greeting.X >= zoneLeft - Eps, $"greeting left {m.Greeting.X} before {zoneLeft}");
        Assert.True(m.Greeting.Y >= 24f * s - Eps, "greeting top below Top");

        float cx = (w / 2f + creditsLeft) / 2f;
        bool clamped = cx + 245f * s > zoneRight + Eps || cx - 245f * s < zoneLeft - Eps;
        if (!clamped)
        {
            Near(cx, m.Greeting.CenterX, "greeting centre x");
        }
        else
        {
            Near(Math.Clamp(cx - 245f * s, zoneLeft, zoneRight - 490f * s), m.Greeting.X, "greeting x (clamped)");
        }

        Assert.All(m.Buttons, b => Assert.False(b.Intersects(m.Greeting), $"button {b} overlaps the greeting"));
        Assert.False(m.Greeting.Intersects(m.Credits), "greeting overlaps the credits");
        Assert.False(m.Greeting.Intersects(m.Bar), "greeting overlaps the bar");
    }

    [Theory]
    [MemberData(nameof(Sweep))]
    public void Compute_GreetingClose_TopRightInset_EmptyWithoutGreeting(float w, float h, float s, int count)
    {
        UixMainMenuScreen m = Compute(w, h, s, count);
        if (m.Greeting.Width <= 0f)
        {
            Assert.Equal(default, m.GreetingClose);
            return;
        }
        Near(20f * s, m.GreetingClose.Width, "close width");
        Near(20f * s, m.GreetingClose.Height, "close height");
        Near(m.Greeting.Right - 6f * s, m.GreetingClose.Right, "close right");
        Near(m.Greeting.Y + 6f * s, m.GreetingClose.Y, "close top");
        Assert.True(m.Greeting.Inflate(Eps).Contains(m.GreetingClose), "close inside the greeting");
    }

    [Fact]
    public void Compute_CreditsHidden_GreetingNeverFits_WindowRightEdgeBranchUnreachable()
    {
        // With the credits hidden the greeting zone would end at the window's right edge (w - CenterGap). The credits hide when
        // w - 264 s < sidebar + 24 s (zone narrower than 240 s < 490 s) or when the bar top is under 96 s (no room for 210 s): in
        // both cases the greeting is hidden too, so the right-edge zone never produces a box with these constants.
        foreach (float s in new[] { 1f, 1.5f, 2f, 3f })
        {
            for (float w = 200f; w <= 4000f; w += 37f)
            {
                foreach (float h in new[] { 60f, 120f, 300f, 720f, 1440f })
                {
                    foreach (float side in new[] { 0f, 150f, 303f * s, 900f })
                    {
                        UixMainMenuScreen m = UixMainMenuScreenLayout.Compute(w, h, s, side, 4, Md, Aspect);
                        if (m.Credits.Width <= 0f)
                        {
                            Assert.True(m.Greeting.Width <= 0f, $"greeting {m.Greeting} without credits at {w}x{h} s{s} side {side}");
                            Assert.Equal(default, m.GreetingClose);
                        }
                    }
                }
            }
        }
    }
}

/// <summary>"Hide until the message changes" fingerprint: <see cref="UixGreetingDismissal"/>.</summary>
public class UixGreetingDismissalTests
{
    private const string Greeting = "Welcome to Vintage Story 1.22! Check the <a href=\"https://example\">changelog</a>.";

    [Fact]
    public void Hash_Deterministic_64UpperCaseHex()
    {
        string a = UixGreetingDismissal.Hash(Greeting);
        Assert.Equal(a, UixGreetingDismissal.Hash(Greeting));
        Assert.Equal(64, a.Length);
        Assert.All(a, c => Assert.True(c is >= '0' and <= '9' or >= 'A' and <= 'F', $"char '{c}'"));
    }

    [Fact]
    public void Hash_KnownValue_Sha256OfUtf8()
    {
        // SHA-256 of "" and of "abc" (FIPS 180-2 test vectors).
        Assert.Equal("E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855", UixGreetingDismissal.Hash(""));
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", UixGreetingDismissal.Hash("abc"));
    }

    [Fact]
    public void Hash_NullEqualsEmpty()
    {
        Assert.Equal(UixGreetingDismissal.Hash(""), UixGreetingDismissal.Hash(null));
    }

    [Theory]
    [InlineData("Welcome to Vintage Story 1.23! Check the <a href=\"https://example\">changelog</a>.")]
    [InlineData("welcome to Vintage Story 1.22! Check the <a href=\"https://example\">changelog</a>.")]
    [InlineData("Welcome to Vintage Story 1.22! Check the <a href=\"https://example\">changelog</a>. ")]
    [InlineData(" Welcome to Vintage Story 1.22! Check the <a href=\"https://example\">changelog</a>.")]
    [InlineData("Welcome to Vintage Story 1.22! Check the <a href=\"https://example\">changelog</a>")]
    public void Hash_OneCharacterChange_Differs(string changed)
    {
        Assert.NotEqual(UixGreetingDismissal.Hash(Greeting), UixGreetingDismissal.Hash(changed));
        Assert.False(UixGreetingDismissal.IsDismissed(changed, UixGreetingDismissal.Hash(Greeting)));
    }

    [Fact]
    public void IsDismissed_MatchingHash_AnyCase_SurroundingWhitespace()
    {
        string hash = UixGreetingDismissal.Hash(Greeting);
        Assert.True(UixGreetingDismissal.IsDismissed(Greeting, hash));
        Assert.True(UixGreetingDismissal.IsDismissed(Greeting, hash.ToLowerInvariant()));
        Assert.True(UixGreetingDismissal.IsDismissed(Greeting, "  " + hash + "\t\n"));
        Assert.True(UixGreetingDismissal.IsDismissed(null, UixGreetingDismissal.Hash("")));
        Assert.True(UixGreetingDismissal.IsDismissed("", UixGreetingDismissal.Hash(null)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    [InlineData("not-a-hash")]
    [InlineData("E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855")] // hash of ""
    public void IsDismissed_NullEmptyWhitespaceOrOtherHash_False(string? dismissed)
    {
        Assert.False(UixGreetingDismissal.IsDismissed(Greeting, dismissed));
    }

    [Fact]
    public void IsDismissed_EmptyText_NullOrBlankHash_False()
    {
        Assert.False(UixGreetingDismissal.IsDismissed(null, null));
        Assert.False(UixGreetingDismissal.IsDismissed("", ""));
        Assert.False(UixGreetingDismissal.IsDismissed("", "  "));
    }
}

/// <summary><c>ModConfig/betteruix-mainmenu.json</c>: <see cref="UixMainMenuPrefs"/>.</summary>
public class UixMainMenuPrefsTests
{
    private const string Hash = "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD";

    [Fact]
    public void FileName_AndDefault()
    {
        Assert.Equal("betteruix-mainmenu.json", UixMainMenuPrefs.FileName);
        Assert.Null(UixMainMenuPrefs.Default.DismissedGreetingHash);
        Assert.Same(UixMainMenuPrefs.Default, UixMainMenuPrefs.Default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[]")]
    [InlineData("[\"" + Hash + "\"]")]
    [InlineData("\"" + Hash + "\"")]
    [InlineData("42")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("{")]
    [InlineData("{ \"dismissedGreetingHash\": ")]
    [InlineData("not json at all")]
    [InlineData("{ dismissedGreetingHash: \"abc\" }")]
    [InlineData("{}")]
    [InlineData("{ \"dismissedGreetingHash\": null }")]
    [InlineData("{ \"dismissedGreetingHash\": 42 }")]
    [InlineData("{ \"dismissedGreetingHash\": true }")]
    [InlineData("{ \"dismissedGreetingHash\": [\"" + Hash + "\"] }")]
    [InlineData("{ \"dismissedGreetingHash\": { \"v\": \"" + Hash + "\" } }")]
    [InlineData("{ \"dismissedGreetingHash\": \"\" }")]
    [InlineData("{ \"dismissedGreetingHash\": \"   \" }")]
    [InlineData("{ \"otherKey\": \"" + Hash + "\" }")]
    public void Parse_NullEmptyNonObjectMalformedNonStringBlank_Default(string? json)
    {
        UixMainMenuPrefs prefs = UixMainMenuPrefs.Parse(json);
        Assert.Null(prefs.DismissedGreetingHash);
        Assert.Equal(UixMainMenuPrefs.Default, prefs);
    }

    [Theory]
    [InlineData("{ \"dismissedGreetingHash\": \"" + Hash + "\" }")]
    [InlineData("{ \"DismissedGreetingHash\": \"" + Hash + "\" }")]
    [InlineData("{ \"DISMISSEDGREETINGHASH\": \"" + Hash + "\" }")]
    [InlineData("{ \"dismissedGreetingHash\": \"  " + Hash + "\\t\" }")]
    [InlineData("// comment\n{ /* block */ \"dismissedGreetingHash\": \"" + Hash + "\", }")]
    [InlineData("{ \"unknown\": 1, \"dismissedGreetingHash\": \"" + Hash + "\", }")]
    public void Parse_KeyCaseInsensitive_CommentsTrailingCommas_ValueTrimmed(string json)
    {
        Assert.Equal(Hash, UixMainMenuPrefs.Parse(json).DismissedGreetingHash);
    }

    [Fact]
    public void Serialize_Parse_RoundTrip()
    {
        var prefs = new UixMainMenuPrefs(Hash);
        string json = prefs.Serialize();
        Assert.Contains("\"dismissedGreetingHash\"", json, StringComparison.Ordinal);
        Assert.Equal(prefs, UixMainMenuPrefs.Parse(json));

        string defaults = UixMainMenuPrefs.Default.Serialize();
        Assert.Equal(UixMainMenuPrefs.Default, UixMainMenuPrefs.Parse(defaults));
    }

    [Fact]
    public void Serialize_RealGreetingHash_RoundTrip_IsDismissed()
    {
        const string text = "Hello player";
        var prefs = new UixMainMenuPrefs(UixGreetingDismissal.Hash(text));
        UixMainMenuPrefs read = UixMainMenuPrefs.Parse(prefs.Serialize());
        Assert.True(UixGreetingDismissal.IsDismissed(text, read.DismissedGreetingHash));
        Assert.False(UixGreetingDismissal.IsDismissed(text + "!", read.DismissedGreetingHash));
    }
}
