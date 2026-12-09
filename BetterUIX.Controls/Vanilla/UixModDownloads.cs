using System;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Layout of the restyled mod download screen (vanilla <c>GuiScreenDownloadMods</c>, main menu run 2,
/// <see cref="UixVanillaUiConfig.ReplaceMainMenuModDownloads"/>), unscaled pixels. Two cards, each centred in the menu's content area
/// (right of the sidebar, above the bottom bar; <see cref="Area"/>) and clamped to it like every menu modal
/// (<see cref="UixWorldsModalLayout.Card"/>): the disclaimer card (M preset, <see cref="DisclaimerWidth"/>: title bar, the request text
/// with vanilla's disclaimer, footer Cancel | Download mods) and the install card (L preset, <see cref="ListWidth"/>: title bar, the
/// retraction alert when a release was retracted, the scrolling list of mod rows, footer Cancel | Install Anyways, Join Server /
/// Continue). Paddings, gaps and the footer follow <see cref="UixWorldsModalLayout"/>. Playground mirror: <c>MOD_DOWNLOADS</c>.
/// </summary>
public static class UixModDownloadsLayout
{
    /// <summary>Disclaimer card width: the M modal preset (D17), clamped to the area minus the modal margin.</summary>
    public const float DisclaimerWidth = UixModalLayout.DefaultWidth;

    /// <summary>Install card width: the L modal preset (a list of rows), clamped to the area minus the modal margin.</summary>
    public const float ListWidth = UixModalLayout.LargeWidth;

    /// <summary>Card padding (the menu modal padding).</summary>
    public const float Padding = UixWorldsModalLayout.Padding;

    /// <summary>Gap between the body blocks (alert, list) and before the footer (plus <see cref="UixWorldsModalLayout.FooterGap"/>).</summary>
    public const float BlockGap = UixWorldsModalLayout.RowGap;

    /// <summary>
    /// Smallest body of the disclaimer card: vanilla shows a ModDB error in the body's place (the request text is blanked), so the
    /// body keeps room for a few error lines even when the request text is short.
    /// </summary>
    public const float BodyMinHeight = 72f;

    /// <summary>Gap between two mod rows.</summary>
    public const float RowGap = 8f;

    /// <summary>Horizontal padding inside a mod row.</summary>
    public const float RowPaddingX = 12f;

    /// <summary>Vertical padding inside a mod row.</summary>
    public const float RowPaddingY = 10f;

    /// <summary>One text line of a row (mod id, version, error, status).</summary>
    public const float LineHeight = 22f;

    /// <summary>Gap between the second text line and the progress bar.</summary>
    public const float ProgressGap = 4f;

    /// <summary>Width of the left column (mod id over version; vanilla's 200 px name column).</summary>
    public const float NameColumnWidth = 200f;

    /// <summary>Gap between the name column and the status column.</summary>
    public const float ColumnGap = 12f;

    /// <summary>The progress bar height (the <c>progress.track</c> bar, <see cref="UixFeedbackStyles.ProgressHeight"/>).</summary>
    public const float ProgressHeight = UixFeedbackStyles.ProgressHeight;

    /// <summary>A mod row's height: padding, two text lines, the progress gap and bar, padding (76).</summary>
    public const float RowHeight = RowPaddingY + 2f * LineHeight + ProgressGap + ProgressHeight + RowPaddingY;

    /// <summary>The list never gets shorter than one row (a card clamped to a small window clips the list, it scrolls).</summary>
    public const float ListMinHeight = RowHeight;

    /// <summary>
    /// The menu content area (unscaled): right of the sidebar (<paramref name="sidebarW"/>, screen pixels) and above the bottom bar
    /// (<paramref name="barH"/>, screen pixels), the whole window height otherwise. Non-finite / negative inputs count as 0; whole
    /// units (edges snapped). 1920x1080 s1, sidebar 303, bar 32 -> (303, 0, 1617, 1048).
    /// </summary>
    public static UixRect Area(float screenW, float screenH, float scale, float sidebarW, float barH)
    {
        float s = UixPixel.SafeScale(scale);
        float left = Fin(sidebarW) / s;
        float w = Math.Max(0f, Fin(screenW) / s - left);
        float h = Math.Max(0f, (Fin(screenH) - Fin(barH)) / s);
        return UixPixel.Snap(new UixRect(left, 0f, w, h));
    }

    /// <summary>Height of a list of <paramref name="rows"/> rows (rows a <see cref="RowGap"/> apart; 0 for none).</summary>
    public static float ListHeight(int rows) => rows <= 0 ? 0f : rows * RowHeight + (rows - 1) * RowGap;

    /// <summary>Top of row <paramref name="index"/> in the list content.</summary>
    public static float RowTop(int index) => Math.Max(0, index) * (RowHeight + RowGap);

    /// <summary>
    /// The parts of a mod row <paramref name="width"/> wide (row coordinates). Left column: mod id over version. Right column: the
    /// ModDB error line on top when <paramref name="hasError"/>, the status line under it (on top without an error), and the progress
    /// bar along the bottom.
    /// </summary>
    public static UixModDownloadRow Row(float width, bool hasError)
    {
        float w = Fin(width);
        float right = RowPaddingX + NameColumnWidth + ColumnGap;
        float rightW = Math.Max(0f, w - right - RowPaddingX);
        float nameW = Math.Max(0f, Math.Min(NameColumnWidth, w - 2f * RowPaddingX));
        var name = new UixRect(RowPaddingX, RowPaddingY, nameW, LineHeight);
        var version = new UixRect(RowPaddingX, RowPaddingY + LineHeight, nameW, LineHeight);
        UixRect error = hasError ? new UixRect(right, RowPaddingY, rightW, LineHeight) : new UixRect(right, RowPaddingY, rightW, 0f);
        var status = new UixRect(right, hasError ? RowPaddingY + LineHeight : RowPaddingY, rightW, LineHeight);
        var progress = new UixRect(right, RowHeight - RowPaddingY - ProgressHeight, rightW, ProgressHeight);
        return new UixModDownloadRow(new UixRect(0f, 0f, w, RowHeight), name, version, error, status, progress);
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}

/// <summary>The parts of one mod row (row coordinates, unscaled; see <see cref="UixModDownloadsLayout.Row"/>).</summary>
public readonly record struct UixModDownloadRow(UixRect Row, UixRect Name, UixRect Version, UixRect Error, UixRect Status, UixRect Progress);

/// <summary>What a mod row's status line says (see <see cref="UixModDownloadStatus.Classify"/>).</summary>
public enum UixModDownloadPhase
{
    /// <summary>No status yet (before the install starts, or nothing to say).</summary>
    None,

    /// <summary>A note that is neither progress nor a failure (already enabled, newer installed, hover for the retraction reason, ...).</summary>
    Info,

    /// <summary>Downloading (vanilla's <c>downloading-progress-1</c> / <c>-2</c>).</summary>
    Downloading,

    /// <summary>Installed (<c>mod-installed-success</c>).</summary>
    Done,

    /// <summary>The install failed (blocked mod, or any other text after a download started: vanilla's exception message).</summary>
    Failed,
}

/// <summary>
/// A row's classified status: the phase, the download fraction (0..1; 1 when done) and whether the size is unknown (indeterminate
/// bar).
/// </summary>
public readonly record struct UixModDownloadState(UixModDownloadPhase Phase, float Fraction, bool Indeterminate)
{
    /// <summary>The progress bar shows while downloading and after a download finished or failed.</summary>
    public bool ShowsProgress => Phase is UixModDownloadPhase.Downloading or UixModDownloadPhase.Done
        || (Phase == UixModDownloadPhase.Failed && Fraction > 0f);

    /// <summary>The bar tone: success when done, danger when failed, info while downloading.</summary>
    public UixFeedbackTone Tone => Phase switch
    {
        UixModDownloadPhase.Done => UixFeedbackTone.Success,
        UixModDownloadPhase.Failed => UixFeedbackTone.Danger,
        _ => UixFeedbackTone.Info,
    };
}

/// <summary>
/// The lang texts vanilla writes into a row's status line, as templates with their placeholders left in (<c>Lang.Get(key, "{0}",
/// "{1}")</c>): <paramref name="ProgressBytes"/> = <c>downloading-progress-2</c> ("Downloading {0} / {1} ..."),
/// <paramref name="ProgressUnknown"/> = <c>downloading-progress-1</c> ("Downloading {0} ..."), <paramref name="Success"/> =
/// <c>mod-installed-success</c>, <paramref name="Blocked"/> = <c>modloader-blockedmod</c> ("Mod was blocked from loading: {0}").
/// </summary>
public sealed record UixModDownloadTexts(string ProgressBytes, string ProgressUnknown, string Success, string Blocked)
{
    /// <summary>The English texts of 1.22.7 (tests, and the fallback when the game's lang is not loaded).</summary>
    public static UixModDownloadTexts English { get; } = new(
        "Downloading {0} / {1} ...", "Downloading {0} ...", "Installation complete!", "Mod was blocked from loading: {0}");
}

/// <summary>
/// Pure status logic of the restyled mod download screen: vanilla writes plain status strings into each row (progress, success,
/// notes, exception messages); these helpers turn them into the row's progress bar and tone. Placeholders of a template match a
/// (possibly negative) whole number for the byte counts, anything for other placeholders.
/// </summary>
public static class UixModDownloadStatus
{
    private static readonly Regex Tags = new("<[^>]*>", RegexOptions.CultureInvariant);

    private static readonly Regex HtmlTag = new("</?([\\w\\-]+)(?: [^>]*?)?/?>", RegexOptions.CultureInvariant);

    /// <summary>
    /// Classifies a row's status text. <paramref name="wasDownloading"/>: the row showed download progress before (an unknown text
    /// after that is vanilla's exception message, so the download failed). Null / blank = <see cref="UixModDownloadPhase.None"/>.
    /// </summary>
    public static UixModDownloadState Classify(string? status, UixModDownloadTexts texts, bool wasDownloading)
    {
        ArgumentNullException.ThrowIfNull(texts);
        string text = (status ?? "").Trim();
        if (text.Length == 0)
        {
            return new UixModDownloadState(UixModDownloadPhase.None, 0f, false);
        }
        if (TryParseProgress(text, texts.ProgressBytes, out long done, out long total))
        {
            return total > 0
                ? new UixModDownloadState(UixModDownloadPhase.Downloading, Math.Clamp((float)((double)Math.Max(0L, done) / total), 0f, 1f), false)
                : new UixModDownloadState(UixModDownloadPhase.Downloading, 0f, true);
        }
        if (Matches(text, texts.ProgressUnknown))
        {
            return new UixModDownloadState(UixModDownloadPhase.Downloading, 0f, true);
        }
        if (string.Equals(text, (texts.Success ?? "").Trim(), StringComparison.Ordinal))
        {
            return new UixModDownloadState(UixModDownloadPhase.Done, 1f, false);
        }
        if (Matches(text, texts.Blocked))
        {
            return new UixModDownloadState(UixModDownloadPhase.Failed, 0f, false);
        }
        return wasDownloading
            ? new UixModDownloadState(UixModDownloadPhase.Failed, 1f, false)
            : new UixModDownloadState(UixModDownloadPhase.Info, 0f, false);
    }

    /// <summary>
    /// Reads the byte counts out of a <c>downloading-progress-2</c> text: <paramref name="template"/> with <c>{0}</c> (done) and
    /// <c>{1}</c> (total) placeholders. False when the text does not match or a count is not a whole number.
    /// </summary>
    public static bool TryParseProgress(string? text, string? template, out long done, out long total)
    {
        done = 0;
        total = 0;
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(template) || !template.Contains("{0}", StringComparison.Ordinal)
            || !template.Contains("{1}", StringComparison.Ordinal))
        {
            return false;
        }
        Match m = Regex.Match(text.Trim(), Pattern(template.Trim(), number: true), RegexOptions.CultureInvariant);
        return m.Success
            && long.TryParse(m.Groups["p0"].Value, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out done)
            && long.TryParse(m.Groups["p1"].Value, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out total);
    }

    /// <summary>True when <paramref name="text"/> is <paramref name="template"/> with its <c>{n}</c> placeholders filled in (any text).</summary>
    public static bool Matches(string? text, string? template)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(template))
        {
            return false;
        }
        return Regex.IsMatch(text.Trim(), Pattern(template.Trim(), number: false), RegexOptions.CultureInvariant | RegexOptions.Singleline);
    }

    /// <summary>
    /// The status text without VTML tags: vanilla writes <c>mod-installed-willenable</c> (a <c>&lt;font&gt;</c> tag) into a plain text
    /// element, which showed the tag literally.
    /// </summary>
    public static string StripVtml(string? text) => string.IsNullOrEmpty(text) ? "" : Tags.Replace(text, "");

    /// <summary>
    /// A ModDB retraction reason (HTML) as plain text: <c>&amp;nbsp;</c> to a space, <c>&lt;br&gt;</c> to a line break, every other tag
    /// removed, trimmed. (Vanilla's version compared the whole tag with "br", so its line breaks never appeared.)
    /// </summary>
    public static string CleanRetractionReason(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return "";
        }
        string text = html.Replace("&nbsp;", " ", StringComparison.Ordinal);
        return HtmlTag.Replace(text, m => string.Equals(m.Groups[1].Value, "br", StringComparison.OrdinalIgnoreCase) ? "\n" : "").Trim();
    }

    /// <summary>The template as an anchored regex: literal text escaped, <c>{n}</c> placeholders as groups <c>pN</c>.</summary>
    private static string Pattern(string template, bool number)
    {
        string escaped = Regex.Escape(template);
        // Regex.Escape turns "{0}" into "\{0}".
        string body = Regex.Replace(escaped, "\\\\\\{(\\d+)}", m => "(?<p" + m.Groups[1].Value + ">" + (number ? "-?\\d+" : ".*?") + ")");
        return "^" + body + "$";
    }
}

/// <summary>
/// How long the restyled mod download screen keeps forwarding writes that land in a replaced composer's elements (a worker thread or a
/// queued main-thread task that captured an element before a rebuild): the elements retired by the last <see cref="RetiredGenerations"/>
/// builds of the same stage stay forwarded, older ones are dropped, so theme / window rebuilds do not grow the lists without bound. A
/// captured element is written within a frame or two of the capture, and a screen rebuilds at most once per frame (plus vanilla's own
/// re-layout), so three generations cover every write in flight.
/// </summary>
public static class UixModDownloadsForwarding
{
    /// <summary>Builds whose retired elements stay forwarded (the current one included).</summary>
    public const int RetiredGenerations = 3;

    /// <summary>
    /// Whether an element retired by build <paramref name="retiredAt"/> is still forwarded after build <paramref name="current"/>
    /// (build numbers count up from 0 per screen).
    /// </summary>
    public static bool Keep(int retiredAt, int current) => current - retiredAt < RetiredGenerations;
}
