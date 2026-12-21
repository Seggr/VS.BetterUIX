using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

// Pure logic of the main menu welcome screen (FEAT-0057). The mod's main-menu patches (BetterUIX/Vanilla/MainMenu) draw with
// vanilla GuiElements and Cairo only (the main menu has no shader API, so no UixRuntime / SDF): everything here is plain math,
// text parsing and colours, unit-testable without the game.

/// <summary>What a credits line is: a section heading or a person's name.</summary>
public enum UixCreditLineKind
{
    Heading,
    Name,
}

/// <summary>One line of the scrolling credits.</summary>
public readonly record struct UixCreditLine(UixCreditLineKind Kind, string Text);

/// <summary>
/// Turns the VTML of vanilla's credits screen (<c>GuiScreenCredits.credits</c>) into headings and names. Rules, per line:
/// the <c>{0}</c> title line and the "more credits in credits.txt" line are dropped; a line with a sized
/// <c>&lt;font size=...&gt;</c> is a heading (its text, tags stripped); any other line is a name: every
/// <c>&lt;font&gt;...&lt;/font&gt;</c> element (the role, e.g. <c>(Textures)</c>) is removed with its content, then the remaining
/// tags, entities are decoded and white space collapsed. Empty lines are dropped, a name repeated within one section is kept once,
/// and a heading without any name under it is dropped.
/// </summary>
public static class UixCreditsText
{
    private static readonly Regex SizedFont = new(@"<font\b[^>]*\bsize\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex FontElement = new(@"<font\b[^>]*>.*?</font\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
    private static readonly Regex AnyTag = new(@"<[^>]*>", RegexOptions.CultureInvariant);

    /// <summary>Parses <paramref name="vtml"/> (null / empty: no lines).</summary>
    public static IReadOnlyList<UixCreditLine> Parse(string? vtml)
    {
        var result = new List<UixCreditLine>();
        if (string.IsNullOrEmpty(vtml))
        {
            return result;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string raw in vtml.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Contains("{0}", StringComparison.Ordinal) || line.Contains("credits.txt", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (SizedFont.IsMatch(line))
            {
                string heading = Clean(AnyTag.Replace(line, string.Empty));
                if (heading.Length > 0)
                {
                    result.Add(new UixCreditLine(UixCreditLineKind.Heading, heading));
                    seen.Clear();
                }
                continue;
            }
            string name = Clean(AnyTag.Replace(FontElement.Replace(line, string.Empty), string.Empty));
            if (name.Length > 0 && seen.Add(name))
            {
                result.Add(new UixCreditLine(UixCreditLineKind.Name, name));
            }
        }

        // Drop headings with no name under them (the next line is another heading, or the end).
        for (int i = result.Count - 1; i >= 0; i--)
        {
            if (result[i].Kind == UixCreditLineKind.Heading && (i == result.Count - 1 || result[i + 1].Kind == UixCreditLineKind.Heading))
            {
                result.RemoveAt(i);
            }
        }
        return result;
    }

    /// <summary>Decodes entities, collapses white space (non-breaking spaces included) and trims.</summary>
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string decoded = WebUtility.HtmlDecode(text);
        var sb = new StringBuilder(decoded.Length);
        bool pendingSpace = false;
        foreach (char ch in decoded)
        {
            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }
            if (pendingSpace)
            {
                sb.Append(' ');
                pendingSpace = false;
            }
            sb.Append(ch);
        }
        return sb.ToString();
    }
}

/// <summary>
/// Geometry and timing of the slowly scrolling credits column on the main menu's right side. Lengths are unscaled pixels (multiply
/// by the GUI scale); the content scrolls up at <see cref="ScrollSpeed"/>, loops after it has left the column, and every line fades
/// in / out over <see cref="FadeHeight"/> at the column's top and bottom edges.
/// </summary>
public static class UixCreditsRoll
{
    /// <summary>Height of a name line.</summary>
    public const float NameLineHeight = 24f;

    /// <summary>Height of a heading line.</summary>
    public const float HeadingLineHeight = 34f;

    /// <summary>Extra space above every heading except the first.</summary>
    public const float SectionGap = 22f;

    /// <summary>Scroll speed in unscaled pixels per second.</summary>
    public const float ScrollSpeed = 14f;

    /// <summary>Fade band at the top and bottom of the column.</summary>
    public const float FadeHeight = 64f;

    /// <summary>Font size of a name.</summary>
    public const float NameFontSize = 16f;

    /// <summary>Font size of a heading.</summary>
    public const float HeadingFontSize = 20f;

    /// <summary>The height of a line of <paramref name="kind"/> (unscaled).</summary>
    public static float LineHeight(UixCreditLineKind kind) => kind == UixCreditLineKind.Heading ? HeadingLineHeight : NameLineHeight;

    /// <summary>
    /// The top of every line relative to the content top, times <paramref name="scale"/>, plus one final entry: the content height.
    /// Line <c>i</c> spans <c>[tops[i], tops[i] + LineHeight * scale)</c>; a heading after the first starts <see cref="SectionGap"/> lower.
    /// </summary>
    public static float[] LineTops(IReadOnlyList<UixCreditLine> lines, float scale)
    {
        ArgumentNullException.ThrowIfNull(lines);
        float s = UixPixel.SafeScale(scale);
        var tops = new float[lines.Count + 1];
        float y = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0 && lines[i].Kind == UixCreditLineKind.Heading)
            {
                y += SectionGap * s;
            }
            tops[i] = y;
            y += LineHeight(lines[i].Kind) * s;
        }
        tops[lines.Count] = y;
        return tops;
    }

    /// <summary>
    /// Where the content's top is (relative to the column top) after <paramref name="elapsedSeconds"/> of scrolling at
    /// <paramref name="speed"/> px/s: it starts at <paramref name="startTop"/> and moves up; once the content's bottom has left the
    /// top edge it re-enters from the bottom edge (cycle = content height + viewport height). Non-finite or negative input is
    /// treated as 0.
    /// </summary>
    public static float ContentTop(double elapsedSeconds, float speed, float contentHeight, float viewportHeight, float startTop)
    {
        float content = Finite(contentHeight);
        float viewport = Finite(viewportHeight);
        float cycle = content + viewport;
        if (cycle <= 0f)
        {
            return 0f;
        }
        double travelled = Math.Max(0d, double.IsFinite(elapsedSeconds) ? elapsedSeconds : 0d) * Finite(speed)
            + (viewport - Math.Clamp(float.IsFinite(startTop) ? startTop : 0f, -content, viewport));
        double inCycle = travelled % cycle;
        if (inCycle < 0)
        {
            inCycle += cycle;
        }
        return (float)(viewport - inCycle);
    }

    /// <summary>
    /// Opacity of a line whose vertical centre is at <paramref name="centerY"/> (relative to the column top): 1 in the middle,
    /// smoothly 0 at both edges over <paramref name="fadeHeight"/>, 0 outside the column.
    /// </summary>
    public static float FadeAlpha(float centerY, float viewportHeight, float fadeHeight)
    {
        if (!float.IsFinite(centerY) || !(viewportHeight > 0f) || centerY < 0f || centerY > viewportHeight)
        {
            return 0f;
        }
        if (!(fadeHeight > 0f))
        {
            return 1f;
        }
        float top = SmoothStep(centerY / fadeHeight);
        float bottom = SmoothStep((viewportHeight - centerY) / fadeHeight);
        return Math.Min(top, bottom);
    }

    /// <summary>
    /// The lines at least partly inside a column of <paramref name="viewportHeight"/> when the content top is at
    /// <paramref name="contentTop"/>: <c>[First, End)</c> indices into <paramref name="tops"/> (from <see cref="LineTops"/>);
    /// empty (First == End) when none.
    /// </summary>
    public static (int First, int End) VisibleRange(IReadOnlyList<float> tops, float contentTop, float viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(tops);
        int count = tops.Count - 1;
        if (count <= 0 || !(viewportHeight > 0f) || !float.IsFinite(contentTop))
        {
            return (0, 0);
        }
        // First line whose bottom (next top) is below the column top; first line whose top is at / below the column bottom.
        int first = LowerBound(tops, 1, count + 1, -contentTop, inclusive: false) - 1;
        int end = LowerBound(tops, 0, count, viewportHeight - contentTop, inclusive: true);
        first = Math.Clamp(first, 0, count);
        end = Math.Clamp(end, first, count);
        return (first, end);
    }

    private static int LowerBound(IReadOnlyList<float> values, int lo, int hi, float target, bool inclusive)
    {
        // Smallest index in [lo, hi) with values[i] > target (or >= target when inclusive); hi when none.
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            bool after = inclusive ? values[mid] >= target : values[mid] > target;
            if (after)
            {
                hi = mid;
            }
            else
            {
                lo = mid + 1;
            }
        }
        return lo;
    }

    private static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Finite(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}

/// <summary>
/// Layout of the main menu welcome screen in screen pixels (lengths are unscaled constants times the GUI scale): the Worlds tab
/// strip above the Singleplayer / Multiplayer dialogs, hit testing and the vanilla button keys. The screen (buttons, logo, credits,
/// greeting box, bottom bar) is <see cref="UixMainMenuScreenLayout"/>.
/// </summary>
public static class UixMainMenuLayout
{
    /// <summary>Width of one Worlds tab.</summary>
    public const float WorldTabWidth = 160f;

    /// <summary>Height of one Worlds tab (the underline sits on its bottom edge).</summary>
    public const float WorldTabHeight = 34f;

    /// <summary>Space between two Worlds tabs (space-1, like the other tab strips).</summary>
    public const float WorldTabSpacing = 4f;

    /// <summary>Space between the tab strip panel and the dialog under it.</summary>
    public const float WorldTabDialogGap = 6f;

    /// <summary>Indent of the tab strip panel from the dialog's left edge.</summary>
    public const float WorldTabIndent = 0f;

    /// <summary>Padding of the tab strip panel (<c>mainmenu.worldtabs</c>) around the tabs.</summary>
    public const float WorldTabStripPadding = 4f;

    /// <summary>Font size of a Worlds tab label.</summary>
    public const float WorldTabFontSize = 16f;

    /// <summary>
    /// <paramref name="count"/> tabs in a row above <paramref name="dialog"/> (screen pixels), inside a strip panel that sits
    /// <see cref="WorldTabDialogGap"/> above the dialog, <see cref="WorldTabIndent"/> in from its left edge, with
    /// <see cref="WorldTabStripPadding"/> around the tabs. The panel never goes above the window's top (y >= 0).
    /// </summary>
    public static UixRect[] WorldTabs(UixRect dialog, int count, float guiScale)
        => WorldTabs(dialog, new float[Math.Max(0, count)], guiScale);

    /// <summary>
    /// <see cref="WorldTabs(UixRect, int, float)"/> with one tab per <paramref name="contentWidths"/> entry, each <see cref="WorldTabWidth"/>
    /// grown to its content (unscaled: the label measured at the drawn font plus the side padding; <see cref="UixRowFit.Grow"/>), so a
    /// heavier UI font weight or a long translation widens the tab instead of cutting its label. Contents within the design width give
    /// exactly the equal-width row. Each width and the spacing are rounded to whole px and accumulated (R13: every space equal).
    /// </summary>
    public static UixRect[] WorldTabs(UixRect dialog, IReadOnlyList<float> contentWidths, float guiScale)
    {
        ArgumentNullException.ThrowIfNull(contentWidths);
        float s = UixPixel.SafeScale(guiScale);
        var tabs = new UixRect[contentWidths.Count];
        float pad = WorldTabStripPadding * s;
        // Top and bottom edges snapped (R2); the tabs placed left to right on whole px (R13: each width and the spacing rounded
        // each), so every space between two tabs is equal.
        float y = UixPixel.RoundHalfUp(Math.Max(0f, dialog.Y - (WorldTabDialogGap + WorldTabStripPadding + WorldTabHeight) * s - pad) + pad);
        float height = UixPixel.RoundHalfUp(y + WorldTabHeight * s) - y;
        float x = UixPixel.RoundHalfUp(dialog.X + (WorldTabIndent + WorldTabStripPadding) * s);
        float gap = UixPixel.RoundHalfUp(WorldTabSpacing * s);
        for (int i = 0; i < tabs.Length; i++)
        {
            float width = UixPixel.RoundHalfUp(UixRowFit.Grow(WorldTabWidth, contentWidths[i]) * s);
            tabs[i] = new UixRect(x, y, width, height);
            x += width + gap;
        }
        return tabs;
    }

    /// <summary>The tab strip panel (<c>mainmenu.worldtabs</c>): the tabs' bounding box grown by <see cref="WorldTabStripPadding"/>.</summary>
    public static UixRect WorldTabStrip(IReadOnlyList<UixRect> tabs, float guiScale)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        if (tabs.Count == 0)
        {
            return default;
        }
        return Union(tabs).Inflate(UixPixel.RoundHalfUp(WorldTabStripPadding * UixPixel.SafeScale(guiScale)));
    }

    /// <summary>
    /// The sidebar button keys vanilla's <c>GuiCompositeMainMenuLeft.updateButtonActiveFlag</c> dereferences without a null check
    /// (<c>GetButton(key).SetActive</c>; <c>gameserver</c> is the only one read null-safely). Every one of them must exist in the
    /// rebuilt sidebar composer: a Harmony replacement compiled before the BetterUIX patch (BetterMods' postfix on
    /// <c>GuiScreenMainRight.OnScreenLoaded</c>) can carry vanilla's body inlined, bypassing the BetterUIX prefix.
    /// </summary>
    public static readonly IReadOnlyList<string> VanillaRequiredButtonKeys =
        new[] { "singleplayer", "multiplayer", "settings", "credits", "mods", "quit" };

    /// <summary>
    /// The <see cref="VanillaRequiredButtonKeys"/> missing from <paramref name="presentKeys"/>, in vanilla's order: the sidebar adds
    /// a hidden, disabled placeholder button for each, so vanilla's flag update finds every key it reads.
    /// </summary>
    public static IReadOnlyList<string> MissingVanillaButtonKeys(IEnumerable<string> presentKeys)
    {
        ArgumentNullException.ThrowIfNull(presentKeys);
        var present = new HashSet<string>(presentKeys, StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (string key in VanillaRequiredButtonKeys)
        {
            if (!present.Contains(key))
            {
                missing.Add(key);
            }
        }
        return missing;
    }

    /// <summary>The bounding box of <paramref name="rects"/> (empty for none).</summary>
    public static UixRect Union(IReadOnlyList<UixRect> rects)
    {
        ArgumentNullException.ThrowIfNull(rects);
        if (rects.Count == 0)
        {
            return default;
        }
        float left = rects[0].X, top = rects[0].Y, right = rects[0].Right, bottom = rects[0].Bottom;
        for (int i = 1; i < rects.Count; i++)
        {
            left = Math.Min(left, rects[i].X);
            top = Math.Min(top, rects[i].Y);
            right = Math.Max(right, rects[i].Right);
            bottom = Math.Max(bottom, rects[i].Bottom);
        }
        return new UixRect(left, top, right - left, bottom - top);
    }

    /// <summary>The index of the rect containing (<paramref name="x"/>, <paramref name="y"/>) (right / bottom edges exclusive), or -1.</summary>
    public static int HitTest(IReadOnlyList<UixRect> rects, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(rects);
        for (int i = 0; i < rects.Count; i++)
        {
            UixRect r = rects[i];
            if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// What a key does on the Worlds tab strip (audit ST-02, STYLE-GUIDE 10.2). Unfocused strip: the first Tab (no Shift) while nothing in
    /// the screen's dialog has focus enters it (the strip comes first in reading order); anything else is vanilla's. Focused strip:
    /// Left / Right move the focus, Enter / keypad Enter / Space open the focused tab, Tab / Shift+Tab leave to vanilla's focus order,
    /// Escape leaves too (and stays vanilla's); every other key is vanilla's. A focused strip whose dialog also holds a focused element
    /// (e.g. a text field focused by the screen) gives every key up: <see cref="UixStripKey.Leave"/>, so the key reaches that element.
    /// </summary>
    public static UixStripKey StripKey(int keyCode, bool shift, bool stripFocused, bool dialogHasFocus)
    {
        if (!stripFocused)
        {
            return keyCode == (int)GlKeys.Tab && !shift && !dialogHasFocus ? UixStripKey.Enter : UixStripKey.None;
        }
        if (dialogHasFocus)
        {
            return UixStripKey.Leave;
        }
        return keyCode switch
        {
            (int)GlKeys.Left => UixStripKey.Previous,
            (int)GlKeys.Right => UixStripKey.Next,
            (int)GlKeys.Enter or (int)GlKeys.KeypadEnter or (int)GlKeys.Space => UixStripKey.Activate,
            (int)GlKeys.Tab or (int)GlKeys.Escape => UixStripKey.Leave,
            _ => UixStripKey.None,
        };
    }
}

/// <summary>
/// The main menu screen in screen pixels (screen layout 2026-12-05, playground <c>mainMenuScreen</c>). Lengths are unscaled
/// constants times the GUI scale.
/// </summary>
/// <param name="Bar">The bottom bar (<c>mainmenu.bar</c>), edge to edge: account text, quote, version.</param>
/// <param name="Buttons">One rect per menu button, top to bottom, in the left column.</param>
/// <param name="Credits">The credits column at the right edge, window top to the bar; empty (width 0) when hidden.</param>
/// <param name="Logo">The logo (static, drawn exactly here, behind everything else): the whole image at its aspect ratio, as
/// large as the window allows, centred on the window.</param>
/// <param name="Greeting">Vanilla's greeting box (<c>mainmenu.greeting</c>) right of the window centre, above the bar, over the
/// logo; empty when it does not fit.</param>
/// <param name="GreetingClose">The greeting box's close button (<c>mainmenu.greeting.close</c>) in its top-right corner; empty
/// when the box is.</param>
/// <param name="CreditsMode">Which credits column <see cref="Credits"/> is: <see cref="UixMainMenuCreditsMode.Wide"/>
/// (<see cref="UixMainMenuScreenLayout.CreditsWidth"/>, role and name side by side), <see cref="UixMainMenuCreditsMode.Narrow"/>
/// (<see cref="UixMainMenuScreenLayout.CreditsNarrowWidth"/>, roles stacked over names) or <see cref="UixMainMenuCreditsMode.Hidden"/>.</param>
public readonly record struct UixMainMenuScreen(UixRect Bar, UixRect[] Buttons, UixRect Credits, UixRect Logo, UixRect Greeting,
    UixRect GreetingClose, UixMainMenuCreditsMode CreditsMode = UixMainMenuCreditsMode.Hidden);

/// <summary>What <see cref="UixMainMenuScreenLayout.FitGreeting"/> decided: the greeting's font size and its box height (unscaled).</summary>
public readonly record struct UixGreetingFit(float FontSize, float Height)
{
    /// <summary>The box of a text that fits the least height at full size.</summary>
    public static UixGreetingFit Default => new(UixMainMenuScreenLayout.GreetingFontSize, UixMainMenuScreenLayout.GreetingHeight);
}

/// <summary>
/// The credits column a window gets (<see cref="UixMainMenuScreen.CreditsMode"/>, playground <c>creditsMode</c>; narrow fallback,
/// user decision 2026-12-08): the wide column when it fits, else the narrow one, else none.
/// </summary>
public enum UixMainMenuCreditsMode
{
    /// <summary>No credits (the column would reach the left column or be shorter than <see cref="UixMainMenuScreenLayout.CreditsMinHeight"/>).</summary>
    Hidden,

    /// <summary><see cref="UixMainMenuScreenLayout.CreditsNarrowWidth"/> wide: the movie credits stack each role over its names
    /// (<see cref="UixCreditsMovieLayout.Layout"/> with <c>stacked</c>).</summary>
    Narrow,

    /// <summary><see cref="UixMainMenuScreenLayout.CreditsWidth"/> wide: role and name side by side.</summary>
    Wide,
}

/// <summary>
/// Layout of <see cref="UixMainMenuScreen"/> (pure; screen pixels from the window's top-left corner; a function of the CURRENT
/// window size and GUI scale only, recomputed by the mod on every resize / GUI-scale change; playground mirror
/// <c>MAIN_MENU_SCREEN</c> / <c>mainMenuScreen</c>):
/// <list type="bullet">
/// <item>Bar: edge to edge along the window bottom (always the full window width), <see cref="BarHeight"/> high.</item>
/// <item>Left column: the buttons vertically centred in the window (user decision 2026-12-06), kept <see cref="ButtonsBarGap"/>
/// clear of the bar and not above <see cref="Top"/> (only a window too short for the stack moves them off-centre). Vanilla's
/// invisible top-left home-click zone may overlap them: the mod hands clicks on a button to the button first.</item>
/// <item>Credits: <see cref="CreditsMargin"/> from the right edge, from the window top down to the bar; <see cref="CreditsWidth"/>
/// wide when that stays <see cref="CenterGap"/> clear of the left column, else <see cref="CreditsNarrowWidth"/> wide when that does
/// (narrow fallback, user decision 2026-12-08: the credits show at every size they did at the old 240 width), else hidden; hidden
/// too when shorter than <see cref="CreditsMinHeight"/>. <see cref="UixMainMenuScreen.CreditsMode"/> says which.</item>
/// <item>Logo (user decision 2026-12-06): the whole image scaled uniformly to fit the whole window ("contain", never cropped,
/// no cap), centred on the window; static. Everything else draws over it.</item>
/// <item>Greeting (user decision 2026-12-06): <see cref="GreetingWidth"/> wide and as high as its text needs, at least
/// <see cref="GreetingHeight"/> (<see cref="FitGreeting"/>; it grows upwards), horizontally centred
/// between the window centre and the credits column's left edge (the window's right edge when the credits are hidden),
/// <see cref="GreetingBarGap"/> above the bar. It is shifted left as far as needed to stay <see cref="CenterGap"/> clear of the
/// credits, and hidden when it does not fit between the column and the credits (<see cref="CenterGap"/> each side) or below
/// <see cref="Top"/>.</item>
/// <item>Greeting close button: <see cref="GreetingCloseSize"/> square, <see cref="GreetingCloseInset"/> in from the box's
/// top-right corner.</item>
/// </list>
/// </summary>
public static class UixMainMenuScreenLayout
{
    /// <summary>Left and right inset of the buttons in vanilla's sidebar width (303 px, kept for the right screens).</summary>
    public const float Padding = 24f;

    /// <summary>
    /// Vanilla's invisible "click the logo to go home" zone ends this far down (GuiCompositeMainMenuLeft.OnMouseDown: the 230 px
    /// tree logo, checked before the buttons get the click). Not a layout limit any more (the buttons are centred and may sit in
    /// it): the mod hands a click on a visible menu button to the button before vanilla's zone sees it.
    /// </summary>
    public const float HomeClickBottom = 230f;

    /// <summary>Space between two stacked ornate buttons.</summary>
    public const float ButtonGap = 10f;

    /// <summary>Height of the bottom bar.</summary>
    public const float BarHeight = 32f;

    /// <summary>Inset of the bar's content (account text, version) from the window's left and right edges; also the least space
    /// between the quote and them.</summary>
    public const float BarPadding = 12f;

    /// <summary>Least space between the last button and the bar.</summary>
    public const float ButtonsBarGap = 16f;

    /// <summary>Space between the centre zone and the column / the credits (also the least space between the credits and the
    /// sidebar).</summary>
    public const float CenterGap = 24f;

    /// <summary>Top of the centre zone (and the highest a button goes on a tiny window).</summary>
    public const float Top = 24f;

    /// <summary>Width of vanilla's greeting box (450 px text plus <see cref="GreetingPadding"/> each side).</summary>
    public const float GreetingWidth = 490f;

    /// <summary>Padding around the greeting text inside its box (vanilla's dialog padding: (490 - 450) / 2).</summary>
    public const float GreetingPadding = 20f;

    /// <summary>Least height of the greeting box (170 px text plus the dialog padding each side); a longer text makes it higher.</summary>
    public const float GreetingHeight = 210f;

    /// <summary>Space between the greeting box and the bar.</summary>
    public const float GreetingBarGap = 24f;

    /// <summary>
    /// Width of the credits column (400: room for a role and a name side by side in the movie credits, FEAT-0057 c6, user decision
    /// 2026-12-08; was 240; 400 still leaves the greeting box room at 1280 x 720). <see cref="UixCreditsMovieLayout.ColumnWidth"/> mirrors it.
    /// </summary>
    public const float CreditsWidth = 400f;

    /// <summary>
    /// Width of the narrow credits column, used when the <see cref="CreditsWidth"/> column would reach the left column (narrow
    /// fallback, user decision 2026-12-08; the old width, e.g. 1280 x 720 at GUI scale 2). The movie credits stack each role over
    /// its names in it. <see cref="UixCreditsMovieLayout.NarrowColumnWidth"/> mirrors it.
    /// </summary>
    public const float CreditsNarrowWidth = 240f;

    /// <summary>Space between the credits column and the window's right edge.</summary>
    public const float CreditsMargin = 24f;

    /// <summary>The credits are hidden when their column would be shorter than this.</summary>
    public const float CreditsMinHeight = 96f;

    /// <summary>Side of the greeting box's square close button.</summary>
    public const float GreetingCloseSize = 20f;

    /// <summary>Space between the close button and the greeting box's top and right edges.</summary>
    public const float GreetingCloseInset = 6f;

    /// <summary>
    /// Font size of the bar texts (account text, quote, version; unscaled): vanilla's detail size (<c>GuiStyle.DetailFontSize</c>, 14),
    /// kept for the menu bar (§6 exception; PG-01: the playground drew 13).
    /// </summary>
    public const float BarFontSize = 14f;

    /// <summary>Line height multiplier of the bar's account text (vanilla's login VTML <c>lineHeight="1.15"</c>; PG-01).</summary>
    public const float BarAccountLineHeight = 1.15f;

    /// <summary>Font size of vanilla's greeting text (unscaled; PG-01: the playground drew 14).</summary>
    public const float GreetingFontSize = 15f;

    /// <summary>Line height multiplier of the greeting text (PG-01).</summary>
    public const float GreetingLineHeight = 1.1f;

    /// <summary>The greeting text shrinks down to this size (the <c>xs</c> token) when its box has too little room.</summary>
    public const float GreetingMinFontSize = 13f;

    /// <summary>The quote shrinks down to this size (the <c>xs</c> token) when the bar has too little room, then it is left out.</summary>
    public const float QuoteMinFontSize = 13f;

    /// <summary>Lower edge of the title's letters in the logo image, as a part of its height (<c>title.png</c>: 381 of 1187).</summary>
    public const float LogoTitleBottom = 0.321f;

    /// <summary>
    /// The screen for a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/>, vanilla's sidebar
    /// <paramref name="sidebarWidth"/> wide (screen pixels), <paramref name="buttonCount"/> buttons <paramref name="buttonHeight"/>
    /// high (unscaled) and a logo of aspect <paramref name="logoAspect"/> (width / height; 0 = no logo). <paramref name="greetingHeight"/>:
    /// the greeting box's unscaled height (<see cref="FitGreeting"/>), never less than <see cref="GreetingHeight"/>.
    /// </summary>
    public static UixMainMenuScreen Compute(float windowWidth, float windowHeight, float guiScale, float sidebarWidth, int buttonCount,
        float buttonHeight, float logoAspect, float greetingHeight = GreetingHeight)
    {
        float s = UixPixel.SafeScale(guiScale);
        float w = Finite(windowWidth);
        float h = Finite(windowHeight);
        float side = Finite(sidebarWidth);

        // The bottom bar, edge to edge.
        float barH = Math.Min(h, BarHeight * s);
        float barTop = h - barH;
        var bar = new UixRect(0f, barTop, w, barH);

        // Left column: the buttons only, on whole device px (R13: button height and gap rounded each, then stacked by the whole-px
        // pitch, so every gap is equal; R2 for the column's left and right edges). The buttons draw these rects without re-rounding.
        float colLeft = UixPixel.RoundHalfUp(Padding * s);
        float colW = Math.Max(0f, UixPixel.RoundHalfUp(side - Padding * s) - colLeft);
        int count = Math.Max(0, buttonCount);
        UixPixelStack pitch = UixPixel.Stack(0f, Finite(buttonHeight), ButtonGap, s);
        float stack = pitch.Total(count);
        // Vertically centred in the window by the rounded total; a window too short for that keeps the stack clear of the bar,
        // then below Top.
        float latest = barTop - ButtonsBarGap * s - stack;
        float buttonsTop = Math.Max(Top * s, Math.Min(h / 2f - stack / 2f, latest));
        UixPixelStack column = UixPixel.Stack(buttonsTop, Finite(buttonHeight), ButtonGap, s);
        var buttons = new UixRect[count];
        for (int i = 0; i < count; i++)
        {
            buttons[i] = new UixRect(colLeft, column.Start(i), colW, column.Size);
        }

        // Right: the credits column, from the window top to the bar: wide when it clears the left column, else narrow, else none.
        float cg = CenterGap * s;
        float creditsX = w - (CreditsMargin + CreditsWidth) * s;
        float narrowX = w - (CreditsMargin + CreditsNarrowWidth) * s;
        bool tallEnough = barTop >= CreditsMinHeight * s;
        UixMainMenuCreditsMode mode = !tallEnough ? UixMainMenuCreditsMode.Hidden
            : creditsX >= side + cg ? UixMainMenuCreditsMode.Wide
            : narrowX >= side + cg ? UixMainMenuCreditsMode.Narrow
            : UixMainMenuCreditsMode.Hidden;
        UixRect credits = mode switch
        {
            UixMainMenuCreditsMode.Wide => new UixRect(creditsX, 0f, CreditsWidth * s, barTop),
            UixMainMenuCreditsMode.Narrow => new UixRect(narrowX, 0f, CreditsNarrowWidth * s, barTop),
            _ => default,
        };

        // The logo: the whole image, uniformly scaled to fit the whole window ("contain", never cropped), centred on it; the
        // buttons, credits, greeting box and bar draw over it.
        UixRect logo = LogoRect(w, h, logoAspect);

        // The greeting box: centred between the window centre and the credits' left edge (the window's right edge without
        // credits), GreetingBarGap above the bar; shifted left to stay CenterGap clear of the credits, never into the button
        // column; hidden when the zone between them is too narrow or the box would reach above Top.
        float creditsLeft = credits.Width > 0f ? credits.X : w;
        float zoneLeft = side + cg;
        float zoneRight = creditsLeft - cg;
        float zoneW = Math.Max(0f, zoneRight - zoneLeft);
        float cx = (w / 2f + creditsLeft) / 2f;

        float gw = GreetingWidth * s;
        float gh = Math.Max(GreetingHeight, Finite(greetingHeight)) * s;
        float greetingBottom = barTop - GreetingBarGap * s;
        UixRect greeting = gw > 0f && gw <= zoneW && greetingBottom - gh >= Top * s
            ? new UixRect(Math.Clamp(cx - gw / 2f, zoneLeft, zoneRight - gw), greetingBottom - gh, gw, gh)
            : default;
        float cs = GreetingCloseSize * s;
        float ci = GreetingCloseInset * s;
        UixRect close = greeting.Width > 0f ? new UixRect(greeting.Right - ci - cs, greeting.Y + ci, cs, cs) : default;
        return new UixMainMenuScreen(bar, buttons, credits, logo, greeting, close, mode);
    }

    /// <summary>
    /// The font size and box height (unscaled) the greeting text gets on <paramref name="screen"/> (any <see cref="Compute"/> of the same
    /// window and scale). <paramref name="textHeight"/>: the height the text needs at a font size. The box grows upwards from its place above
    /// the bar: full size below the logo's title if there is room, else the text shrinks down to <see cref="GreetingMinFontSize"/>, else the
    /// box may cover the title up to <see cref="Top"/>. Text that fits nowhere gets a height <see cref="Compute"/> hides the box for: a box
    /// never shows with text running out of it.
    /// </summary>
    public static UixGreetingFit FitGreeting(UixMainMenuScreen screen, float guiScale, Func<float, float> textHeight)
    {
        ArgumentNullException.ThrowIfNull(textHeight);
        float s = UixPixel.SafeScale(guiScale);
        float bottom = screen.Bar.Y / s - GreetingBarGap;
        float room = bottom - Top;
        float roomBelowTitle = Math.Min(room, bottom - (screen.Logo.Y + screen.Logo.Height * LogoTitleBottom) / s);
        float needed = GreetingHeight;
        foreach (float limit in new[] { Math.Max(GreetingHeight, roomBelowTitle), room })
        {
            for (float size = GreetingFontSize; size >= GreetingMinFontSize; size -= 0.5f)
            {
                needed = Math.Max(GreetingHeight, MathF.Ceiling(Finite(textHeight(size)) + 2f * GreetingPadding));
                if (needed <= limit)
                {
                    return new UixGreetingFit(size, needed);
                }
            }
        }
        return new UixGreetingFit(GreetingMinFontSize, needed);
    }

    /// <summary>
    /// The font size for one line of bar text that is <paramref name="width"/> wide at <paramref name="size"/> and has
    /// <paramref name="room"/> (same unit): unchanged when it fits, smaller down to <paramref name="minSize"/>, 0 when that is not enough.
    /// </summary>
    public static float FitBarText(float width, float room, float size, float minSize)
    {
        if (width <= room)
        {
            return size;
        }
        // Rounded down to a quarter: hinted widths do not shrink exactly with the size.
        float fitting = MathF.Floor(size * Finite(room) / width * 4f) / 4f;
        return fitting >= minSize ? fitting : 0f;
    }

    /// <summary>
    /// Vanilla's account VTML (<c>mainmenu-loggedin</c>: name, line break, two links) as one line of the bar: <see cref="BarSeparator"/>
    /// instead of the line break, between the links (vanilla leaves them one thin space, which reads as one link) and before
    /// <paramref name="offline"/> (null: online).
    /// </summary>
    public static string AccountText(string vtml, string? offline)
    {
        ArgumentNullException.ThrowIfNull(vtml);
        string line = LinkGap.Replace(LineBreaks.Replace(vtml, BarSeparator), "$1" + BarSeparator + "$2");
        return offline is null ? line : line + BarSeparator + offline;
    }

    /// <summary>Between the parts of the bar's account text (VTML).</summary>
    public const string BarSeparator = "&nbsp;&nbsp;\u00B7&nbsp;&nbsp;";

    private static readonly Regex LineBreaks = new(@"<br\s*/?>|\n", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex LinkGap = new(@"(</a>)(?:\s|&nbsp;)*(<a\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// The logo rect of <see cref="Compute"/> (<see cref="UixMainMenuScreen.Logo"/>): an image of aspect <paramref name="logoAspect"/>
    /// (width / height) scaled uniformly to fit a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> ("contain",
    /// never cropped, no cap), centred on it. Any unit (it is linear: screen pixels in, screen pixels out; GUI units in, GUI units
    /// out). Empty for a non-positive / non-finite size or aspect. Also the login screens' background art rect
    /// (<see cref="UixLoginScreenLayout.ArtRect"/>, user decision 2026-12-09: the home screen's scale).
    /// </summary>
    public static UixRect LogoRect(float windowWidth, float windowHeight, float logoAspect)
    {
        float w = Finite(windowWidth);
        float h = Finite(windowHeight);
        float aspect = logoAspect > 0f && float.IsFinite(logoAspect) ? logoAspect : 0f;
        float logoH = aspect > 0f ? Math.Min(w / aspect, h) : 0f;
        float logoW = logoH * aspect;
        return logoW > 0f && logoH > 0f ? new UixRect((w - logoW) / 2f, (h - logoH) / 2f, logoW, logoH) : default;
    }

    private static float Finite(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}

/// <summary>The Worlds tab strip's reaction to a key (<see cref="UixMainMenuLayout.StripKey"/>).</summary>
public enum UixStripKey
{
    /// <summary>Not the strip's key: vanilla handles it.</summary>
    None,

    /// <summary>Focus the strip (on the shown screen's tab).</summary>
    Enter,

    /// <summary>Move the focus to the previous tab (wrapping).</summary>
    Previous,

    /// <summary>Move the focus to the next tab (wrapping).</summary>
    Next,

    /// <summary>Open the focused tab's screen.</summary>
    Activate,

    /// <summary>Clear the strip focus and let the key through to vanilla (Tab continues into the dialog; Escape, dialog focus).</summary>
    Leave,
}

/// <summary>
/// The main menu welcome screen's style classes (<see cref="UixStyleRegistry"/>; a <c>betteruix-styles</c> document can restyle them):
/// <c>mainmenu.credits.name</c> / <c>mainmenu.credits.heading</c> (text colours of the scrolling credits; <see cref="UixVisual.Opacity"/>
/// multiplies them; the border fields are the text outline, black by default, <see cref="UixCreditsOutline"/>; the movie credits add <c>mainmenu.credits.title</c> / <c>.subtitle</c> (title card), <c>.subheading</c> (translator
/// language) and <c>.role</c>, <see cref="CreditsClasses"/>; the roll's fade is applied per line at draw time, never baked in), <c>mainmenu.footer</c> (the account text's colour), <c>mainmenu.greeting</c> (vanilla's greeting box, translucent
/// over the logo), <c>mainmenu.greeting.close</c> (its "hide until the message changes" close button), <c>mainmenu.bar</c> (the edge-to-edge bottom bar; its text colour draws the quote and the version),
/// <c>mainmenu.worldtabs</c> (the Worlds tab strip panel) and
/// <c>mainmenu.worldtab</c> / <c>mainmenu.worldtab.active</c> (its Singleplayer / Multiplayer tabs, the underline look of the other
/// tab strips), <c>mainmenu.home.scrim</c> (the dim overlay over the logo and credits behind the other menu screens) and
/// <c>mainmenu.login.background</c> (the account screens' fill around the login background art). The menu
/// buttons reuse the ornate button class <see cref="ButtonClass"/> (<c>button.ornate.adventure</c>).
/// </summary>
public static class UixMainMenuStyles
{
    public const string CreditsNameClass = "mainmenu.credits.name";
    public const string CreditsHeadingClass = "mainmenu.credits.heading";
    public const string CreditsTitleClass = "mainmenu.credits.title";
    public const string CreditsSubtitleClass = "mainmenu.credits.subtitle";
    public const string CreditsSubheadingClass = "mainmenu.credits.subheading";
    public const string CreditsRoleClass = "mainmenu.credits.role";
    public const string FooterClass = "mainmenu.footer";
    public const string GreetingClass = "mainmenu.greeting";
    public const string GreetingCloseClass = "mainmenu.greeting.close";
    public const string BarClass = "mainmenu.bar";
    public const string WorldTabsClass = "mainmenu.worldtabs";
    public const string WorldTabClass = "mainmenu.worldtab";
    public const string WorldTabActiveClass = "mainmenu.worldtab.active";

    /// <summary>
    /// The dim overlay over the home layer (logo + credits) behind the other menu screens
    /// (<see cref="UixVanillaUiConfig.ShowHomeLayerBehindScreens"/>, user decision 2026-12-08): its fill covers the whole window.
    /// </summary>
    public const string HomeScrimClass = "mainmenu.home.scrim";

    /// <summary>
    /// The account screens' (login, game update) fill behind the login background art: the whole window, so the part outside the
    /// art rect (<see cref="UixLoginScreenLayout.ArtRect"/>, the home logo's rect) matches the art's own opaque background.
    /// </summary>
    public const string LoginBackgroundClass = "mainmenu.login.background";

    /// <summary>
    /// Default fill of <see cref="LoginBackgroundClass"/>: the login background art's edge colour (<c>login-background.png</c>, opaque
    /// <c>#2f2824</c> on every edge), so the window around the art reads as one seamless image. Theme-independent like the art.
    /// </summary>
    public const string LoginBackgroundHex = "#2f2824";

    /// <summary>
    /// The movie-credits column's classes in <see cref="UixCreditsMoviePart"/> order (playground <c>MAIN_MENU_CREDITS_STYLE_CLASSES</c>):
    /// title, subtitle, heading, subheading, role, name.
    /// </summary>
    public static IReadOnlyList<string> CreditsClasses { get; } = new[]
    {
        CreditsTitleClass, CreditsSubtitleClass, CreditsHeadingClass, CreditsSubheadingClass, CreditsRoleClass, CreditsNameClass,
    };

    /// <summary>The style class of a movie-credits <paramref name="part"/>.</summary>
    public static string CreditsClass(UixCreditsMoviePart part) => part switch
    {
        UixCreditsMoviePart.Title => CreditsTitleClass,
        UixCreditsMoviePart.Subtitle => CreditsSubtitleClass,
        UixCreditsMoviePart.Heading => CreditsHeadingClass,
        UixCreditsMoviePart.Subheading => CreditsSubheadingClass,
        UixCreditsMoviePart.Role => CreditsRoleClass,
        _ => CreditsNameClass,
    };

    /// <summary>The menu buttons' style class: the ornate Adventure palette (<see cref="UixOrnateButtonStyles.ClassName"/>).</summary>
    public const string ButtonClass = "button.ornate.adventure";

    /// <summary>The fixed ornate palette of the menu buttons (frame, gems, emboss; <see cref="ButtonClass"/> holds the animated part).</summary>
    public static UixOrnatePalette ButtonPalette => UixOrnatePalette.Adventure;

    /// <summary>The menu buttons' ornate size (Md: 44 px bars, which fit vanilla's 303 px sidebar width with the column padding).</summary>
    public static UixButtonSize ButtonSize => UixButtonSize.Md;

    /// <summary>Alpha of a credit name (white; 1 = opaque white, user request 2026-12-05).</summary>
    public const float NameAlpha = 1f;

    /// <summary>
    /// How far a heading's theme primary is lightened toward white: 1 (default) = pure white like the names (user request
    /// 2026-12-05; headings stay distinct through their bold, larger font); lower values tint the headings toward the primary.
    /// </summary>
    public const float HeadingTextMix = 1f;

    /// <summary>Alpha multiplier of the theme background for the Worlds tab strip panel (the pill track's 70 %).</summary>
    public const float TabFillAlpha = 0.7f;

    /// <summary>Alpha multiplier of the raised surface for a hovered Worlds tab (the tab strips' hover fill, 50 %).</summary>
    public const float TabHoverFillAlpha = 0.5f;

    /// <summary>Alpha multiplier of the border colour for the Worlds tab strip panel (70 %).</summary>
    public const float TabBorderAlpha = 0.7f;

    /// <summary>Alpha multiplier of the theme surface for the greeting box's fill (translucent: the logo shows through).</summary>
    public const float GreetingFillAlpha = 0.6f;

    /// <summary>Alpha multiplier of the border colour for the greeting box's hairline.</summary>
    public const float GreetingBorderAlpha = 0.7f;

    /// <summary>Alpha multiplier of the theme background for the bottom bar's fill.</summary>
    public const float BarFillAlpha = 0.6f;

    /// <summary>Alpha multiplier of the border colour for the bottom bar's top hairline.</summary>
    public const float BarBorderAlpha = 0.5f;

    /// <summary>
    /// Alpha multiplier of the theme overlay token for the home scrim (<see cref="HomeScrimClass"/>; the pause scrim's 75 %): with the
    /// default overlay (black at 60 %) the logo and the credits behind another menu screen show at 55 % brightness.
    /// </summary>
    public const float HomeScrimAlpha = 0.75f;

    /// <summary>
    /// Home scrim (<see cref="HomeScrimClass"/>): the theme overlay at <see cref="HomeScrimAlpha"/> over the whole window, no radius, no
    /// border; drawn over the home layer and under the menu screen's own windows.
    /// </summary>
    public static UixStateStyles HomeScrim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { TextColor = c.Text }.WithFill(c.Overlay.MultiplyAlpha(HomeScrimAlpha)));
    }

    /// <summary>
    /// Login background fill (<see cref="LoginBackgroundClass"/>): opaque <see cref="LoginBackgroundHex"/> (the art's edge colour,
    /// theme-independent) over the whole window, no radius, no border; drawn under the login background art and the card.
    /// </summary>
    public static UixStateStyles LoginBackground(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.Text }.WithFill(UixColor.FromHex(LoginBackgroundHex)));
    }

    /// <summary>
    /// Credit name: white at <see cref="NameAlpha"/> (theme-independent) with the black credits outline (<see cref="UixCreditsOutline"/>,
    /// border fields = text outline, <see cref="UixTextOutline"/>). The roll's fade multiplies the alpha of both.
    /// </summary>
    public static UixStateStyles CreditsName(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = UixColor.White.WithAlpha(NameAlpha) }));
    }

    /// <summary>
    /// Credit heading: the theme primary lightened <see cref="HeadingTextMix"/> toward white (white by default), opaque. Headings
    /// are told apart from names by their bold font (flat list <see cref="UixCreditsRoll.HeadingFontSize"/>; movie credits the
    /// theme's xl size, <see cref="UixCreditsMovieSize.Heading"/>, heading weight) and the section gap.
    /// </summary>
    public static UixStateStyles CreditsHeading(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = theme.Colors.Primary.Lighten(HeadingTextMix).WithAlpha(1f) }));
    }

    /// <summary>Movie-credits title ("Vintage Story"): the theme primary lightened <see cref="UixCreditsMovieStyle.TitleTextMix"/>, opaque.</summary>
    public static UixStateStyles CreditsTitle(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = theme.Colors.Primary.Lighten(UixCreditsMovieStyle.TitleTextMix).WithAlpha(1f) }));
    }

    /// <summary>Movie-credits subtitle ("by Anego Studios"): the muted text colour at <see cref="UixCreditsMovieStyle.SubtitleAlpha"/>.</summary>
    public static UixStateStyles CreditsSubtitle(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = theme.Colors.TextMuted.MultiplyAlpha(UixCreditsMovieStyle.SubtitleAlpha) }));
    }

    /// <summary>Movie-credits sub-heading (a translator language): the theme primary lightened <see cref="UixCreditsMovieStyle.SubheadingTextMix"/>, opaque.</summary>
    public static UixStateStyles CreditsSubheading(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = theme.Colors.Primary.Lighten(UixCreditsMovieStyle.SubheadingTextMix).WithAlpha(1f) }));
    }

    /// <summary>Movie-credits role (right-aligned left of the gutter): the muted text colour at <see cref="UixCreditsMovieStyle.RoleAlpha"/>.</summary>
    public static UixStateStyles CreditsRole(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixCreditsOutline.Apply(new UixVisual { TextColor = theme.Colors.TextMuted.MultiplyAlpha(UixCreditsMovieStyle.RoleAlpha) }));
    }

    /// <summary>
    /// Greeting box: the theme surface at <see cref="GreetingFillAlpha"/>, border hairline at <see cref="GreetingBorderAlpha"/>,
    /// radius md, the theme text colour.
    /// </summary>
    public static UixStateStyles Greeting(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(GreetingBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Surface.MultiplyAlpha(GreetingFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// The greeting box's close button: the shared close recipe (<see cref="UixCloseButtonStyles.Close"/>, STYLE-GUIDE 10.7, D8): no fill
    /// and the muted text colour for the "x" at rest; hover the raised surface with the text colour (never danger); pressed the raised
    /// surface darkened 20 % and 1 px down; disabled 60 % (CO-04); radius md. Drawn as the compact 20 square, hit padded to 24.
    /// </summary>
    public static UixStateStyles GreetingClose(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        // CO-01 (D8): the shared close recipe (UixCloseButtonStyles.Close): neutral hover, never danger.
        return UixCloseButtonStyles.Close(theme);
    }

    /// <summary>
    /// Bottom bar: the theme background at <see cref="BarFillAlpha"/>, a top hairline in the border colour at
    /// <see cref="BarBorderAlpha"/>, no radius; its muted text colour draws the quote and the version.
    /// </summary>
    public static UixStateStyles Bar(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { TextColor = c.TextMuted, BorderColor = c.Border.MultiplyAlpha(BarBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Background.MultiplyAlpha(BarFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Account footer text: the theme's muted text colour.</summary>
    public static UixStateStyles Footer(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.TextMuted });
    }

    /// <summary>
    /// Worlds tab strip panel: theme background at <see cref="TabFillAlpha"/>, border at <see cref="TabBorderAlpha"/>, radius md (like
    /// the pill tab track); its border colour also draws the strip's bottom hairline under the tabs.
    /// </summary>
    public static UixStateStyles WorldTabs(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(TabBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Background.MultiplyAlpha(TabFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// Inactive Worlds tab, the underline tab look (UixTabs): no fill, muted text; hover the raised surface at
    /// <see cref="TabHoverFillAlpha"/> (sm top corners) and the text colour; pressed (audit ST-01, the <c>tabs.item</c> recipe) that fill
    /// darkened 20 % with the label 1 px down (<see cref="UixItemStates.Pressed"/>; the fill stays in place).
    /// </summary>
    public static UixStateStyles WorldTab(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted }.WithFill(UixColor.Transparent);
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(TabHoverFillAlpha)) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), normal with { Opacity = 0.5f });
    }

    /// <summary>
    /// Active Worlds tab (the screen shown): no fill, the text colour, and its border colour (primary) draws the
    /// <see cref="UixNavigationStyles.IndicatorThickness"/> underline indicator.
    /// </summary>
    public static UixStateStyles WorldTabActive(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = c.Primary, BorderWidth = UixNavigationStyles.IndicatorThickness }
            .WithFill(UixColor.Transparent);
        return new UixStateStyles(v, v, v, v with { Opacity = 0.5f });
    }
}

/// <summary>
/// "Hide until the message changes" for vanilla's main-menu greeting (<c>Lang.Get("mainmenu-greeting")</c>, a game lang entry):
/// the dismissal stores a hash of the exact text that was shown, so any change to it (a game update, a language switch, a mod
/// or resource pack overriding the entry) shows the box again.
/// </summary>
public static class UixGreetingDismissal
{
    /// <summary>
    /// A stable fingerprint of <paramref name="text"/> (null counts as empty): the upper-case hex SHA-256 of its UTF-8 bytes.
    /// Stable across runs and machines (unlike <see cref="string.GetHashCode()"/>); every character counts, nothing is trimmed.
    /// </summary>
    public static string Hash(string? text)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text ?? string.Empty)));

    /// <summary>True when <paramref name="dismissedHash"/> is the <see cref="Hash"/> of <paramref name="text"/> (case-insensitive).</summary>
    public static bool IsDismissed(string? text, string? dismissedHash)
        => !string.IsNullOrWhiteSpace(dismissedHash) && string.Equals(Hash(text), dismissedHash.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// <c>ModConfig/betteruix-mainmenu.json</c>: the main menu's remembered state. <see cref="DismissedGreetingHash"/> is the
/// <see cref="UixGreetingDismissal.Hash"/> of the greeting text the player closed (null = never closed). Unknown or malformed
/// content reads as <see cref="Default"/>.
/// </summary>
public sealed record UixMainMenuPrefs(string? DismissedGreetingHash)
{
    public const string FileName = "betteruix-mainmenu.json";

    private const string DismissedGreetingKey = "dismissedGreetingHash";

    private static readonly System.Text.Json.JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = System.Text.Json.JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly System.Text.Json.JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>Nothing dismissed.</summary>
    public static UixMainMenuPrefs Default { get; } = new((string?)null);

    public static UixMainMenuPrefs Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }
        try
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(json, DocumentOptions);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
            {
                return Default;
            }
            foreach (System.Text.Json.JsonProperty p in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(p.Name, DismissedGreetingKey, StringComparison.OrdinalIgnoreCase)
                    && p.Value.ValueKind == System.Text.Json.JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString()))
                {
                    return new UixMainMenuPrefs(p.Value.GetString()!.Trim());
                }
            }
            return Default;
        }
        catch (System.Text.Json.JsonException)
        {
            return Default;
        }
    }

    public string Serialize()
    {
        var root = new System.Text.Json.Nodes.JsonObject { [DismissedGreetingKey] = DismissedGreetingHash };
        return root.ToJsonString(WriteOptions);
    }
}

/// <summary>
/// Makes a logo drawn on a flat background colour transparent ("colour key"), for logo images without an alpha channel. Works on
/// Cairo ARGB32 pixel bytes (memory order B, G, R, A; premultiplied). A pixel within <see cref="InnerTolerance"/> of the key colour
/// (largest channel difference) becomes transparent, one beyond <see cref="OuterTolerance"/> stays opaque, in between it fades and
/// the key colour is subtracted (no coloured halo around anti-aliased edges).
/// </summary>
public static class UixChromaKey
{
    /// <summary>At or below this channel difference from the key colour a pixel is fully transparent.</summary>
    public const int InnerTolerance = 16;

    /// <summary>At or above this channel difference a pixel stays opaque.</summary>
    public const int OuterTolerance = 64;

    /// <summary>The four corners must be within this channel difference of the top-left one to key the image.</summary>
    public const int CornerTolerance = 24;

    /// <summary>
    /// Whether the image should be keyed: all four corner pixels are opaque and within <paramref name="tolerance"/> of the top-left
    /// one (an image that already has transparency, or no flat background, is left alone). False for an empty or too small buffer.
    /// </summary>
    public static bool ShouldKey(ReadOnlySpan<byte> bgra, int width, int height, int stride, int tolerance = CornerTolerance)
    {
        if (!ValidBuffer(bgra.Length, width, height, stride))
        {
            return false;
        }
        int tl = 0;
        int tr = (width - 1) * 4;
        int bl = (height - 1) * stride;
        int br = bl + tr;
        foreach (int corner in new[] { tl, tr, bl, br })
        {
            if (bgra[corner + 3] != 255 || Distance(bgra, corner, bgra[0], bgra[1], bgra[2]) > tolerance)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Keys out the colour (<paramref name="keyB"/>, <paramref name="keyG"/>, <paramref name="keyR"/>) in place; only opaque pixels are
    /// touched. Returns how many pixels changed. A tolerance pair with outer &lt;= inner keys exactly the pixels within inner.
    /// </summary>
    public static int Apply(Span<byte> bgra, int width, int height, int stride, byte keyB, byte keyG, byte keyR,
        int innerTolerance = InnerTolerance, int outerTolerance = OuterTolerance)
    {
        if (!ValidBuffer(bgra.Length, width, height, stride))
        {
            return 0;
        }
        int inner = Math.Max(0, innerTolerance);
        int outer = Math.Max(inner, outerTolerance);
        int changed = 0;
        for (int y = 0; y < height; y++)
        {
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int i = row + x * 4;
                if (bgra[i + 3] != 255)
                {
                    continue;
                }
                int d = Distance(bgra, i, keyB, keyG, keyR);
                if (d >= outer && outer > inner)
                {
                    continue;
                }
                if (d <= inner)
                {
                    bgra[i] = bgra[i + 1] = bgra[i + 2] = bgra[i + 3] = 0;
                    changed++;
                    continue;
                }
                if (outer <= inner)
                {
                    continue;
                }
                // Partly keyed: pixel = a * colour + (1 - a) * key  =>  premultiplied colour = pixel - (1 - a) * key.
                float a = (d - inner) / (float)(outer - inner);
                float keep = 1f - a;
                bgra[i] = Subtract(bgra[i], keyB, keep);
                bgra[i + 1] = Subtract(bgra[i + 1], keyG, keep);
                bgra[i + 2] = Subtract(bgra[i + 2], keyR, keep);
                byte alpha = (byte)Math.Clamp((int)MathF.Round(a * 255f), 0, 255);
                bgra[i + 3] = alpha;
                // Premultiplied channels never exceed alpha.
                bgra[i] = Math.Min(bgra[i], alpha);
                bgra[i + 1] = Math.Min(bgra[i + 1], alpha);
                bgra[i + 2] = Math.Min(bgra[i + 2], alpha);
                changed++;
            }
        }
        return changed;
    }

    private static bool ValidBuffer(int length, int width, int height, int stride)
        => width > 0 && height > 0 && stride >= width * 4 && (long)(height - 1) * stride + width * 4L <= length;

    private static int Distance(ReadOnlySpan<byte> px, int i, byte b, byte g, byte r)
        => Math.Max(Math.Abs(px[i] - b), Math.Max(Math.Abs(px[i + 1] - g), Math.Abs(px[i + 2] - r)));

    private static byte Subtract(byte value, byte key, float keep)
        => (byte)Math.Clamp((int)MathF.Round(value - key * keep), 0, 255);
}
