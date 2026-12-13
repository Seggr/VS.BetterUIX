using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using LangLookup = System.Func<string, string?>;

namespace BetterUIX.Controls.Vanilla;

/// <summary>What raised a title card (FEAT-0078; picks the title style class, see <see cref="UixTitleCardStyles.TitleClassOf"/>).</summary>
public enum UixTitleCardKind
{
    /// <summary>Anything else (the showcase, other callers).</summary>
    Custom = 0,

    /// <summary>The join welcome message (<see cref="UixWelcomeText"/>).</summary>
    Welcome = 1,

    /// <summary>A temporal storm warning or state (<see cref="UixStormMessages"/>).</summary>
    Storm = 2,
}

/// <summary>
/// One title card: a large <paramref name="Title"/> line (wrapped when long) and an optional smaller <paramref name="Subtitle"/>. Two
/// cards with the same title and subtitle (ordinal) are the same card for the queue's de-duplication; the kind only picks the look.
/// </summary>
/// <param name="Title">The large text, plain (no VTML; see <see cref="UixTitleCardText.Plain"/>).</param>
/// <param name="Subtitle">The smaller line under the rule, or null / blank for none.</param>
/// <param name="Kind">What raised the card.</param>
public sealed record UixTitleCard(string Title, string? Subtitle = null, UixTitleCardKind Kind = UixTitleCardKind.Custom)
{
    /// <summary>Whether a subtitle is shown (non-blank).</summary>
    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

    /// <summary>Same title and subtitle (ordinal; a blank subtitle equals none). The kind is ignored.</summary>
    public bool SameText(UixTitleCard? other)
        => other is not null && string.Equals(Title, other.Title, StringComparison.Ordinal)
            && string.Equals(HasSubtitle ? Subtitle : null, other.HasSubtitle ? other.Subtitle : null, StringComparison.Ordinal);
}

/// <summary>The phase of the card on screen (<see cref="UixTitleCardQueue.Phase"/>).</summary>
public enum UixTitleCardPhase
{
    /// <summary>No card and nothing queued.</summary>
    Idle = 0,

    /// <summary>Fading in (and rising by <see cref="UixTitleCardTiming.RiseUnits"/>).</summary>
    FadeIn = 1,

    /// <summary>Fully shown.</summary>
    Hold = 2,

    /// <summary>Fading out.</summary>
    FadeOut = 3,

    /// <summary>The pause after a card before the next one starts (nothing drawn).</summary>
    Gap = 4,
}

/// <summary>
/// The motion of a title card (FEAT-0078; user-specified durations, STYLE-GUIDE 12 deviation list): fade in over
/// <see cref="DefaultFadeInSeconds"/> while rising <see cref="DefaultRiseUnits"/> unscaled units into place, hold
/// <see cref="DefaultHoldSeconds"/>, fade out slowly over <see cref="DefaultFadeOutSeconds"/>, then a <see cref="DefaultGapSeconds"/> pause
/// before the next queued card. <see cref="WithMotion"/>(false) snaps the fades and drops the rise but keeps the hold and the gap. Playground
/// mirror: <c>TITLE_CARD_TIMING</c> in <c>playground/js/interfaces.js</c> (every numeric const here).
/// </summary>
public sealed record UixTitleCardTiming
{
    /// <summary>Fade-in seconds (slow; user-specified after the in-game test).</summary>
    public const float DefaultFadeInSeconds = 1.2f;

    /// <summary>Hold seconds (fully shown); kept when motion is off.</summary>
    public const float DefaultHoldSeconds = 5f;

    /// <summary>Fade-out seconds (slow).</summary>
    public const float DefaultFadeOutSeconds = 2.5f;

    /// <summary>Pause between two cards (nothing drawn); kept when motion is off.</summary>
    public const float DefaultGapSeconds = 0.4f;

    /// <summary>
    /// Upward drift during the fade-in, unscaled units (the card starts this far below its place and eases up; over the slow fade-in a
    /// short drift reads as settling, a longer one as sliding).
    /// </summary>
    public const float DefaultRiseUnits = 10f;

    /// <summary>Largest accepted duration of any phase (seconds).</summary>
    public const float MaxPhaseSeconds = 30f;

    /// <summary>Largest accepted rise (unscaled units).</summary>
    public const float MaxRiseUnits = 100f;

    /// <summary>
    /// Most cards waiting behind the one on screen; more are dropped (a storm of messages never builds a minute-long queue: a full queue
    /// plus the card on screen is 6 x 9.1 s of default timing).
    /// </summary>
    public const int MaxQueued = 5;

    public static UixTitleCardTiming Default { get; } = new();

    public float FadeInSeconds { get; init; } = DefaultFadeInSeconds;

    public float HoldSeconds { get; init; } = DefaultHoldSeconds;

    public float FadeOutSeconds { get; init; } = DefaultFadeOutSeconds;

    public float GapSeconds { get; init; } = DefaultGapSeconds;

    public float RiseUnits { get; init; } = DefaultRiseUnits;

    /// <summary>
    /// This with every value usable: non-finite values take their default, durations are clamped to [0, <see cref="MaxPhaseSeconds"/>], the
    /// rise to [0, <see cref="MaxRiseUnits"/>].
    /// </summary>
    public UixTitleCardTiming Sanitized() => new()
    {
        FadeInSeconds = Clamp(FadeInSeconds, DefaultFadeInSeconds, MaxPhaseSeconds),
        HoldSeconds = Clamp(HoldSeconds, DefaultHoldSeconds, MaxPhaseSeconds),
        FadeOutSeconds = Clamp(FadeOutSeconds, DefaultFadeOutSeconds, MaxPhaseSeconds),
        GapSeconds = Clamp(GapSeconds, DefaultGapSeconds, MaxPhaseSeconds),
        RiseUnits = Clamp(RiseUnits, DefaultRiseUnits, MaxRiseUnits),
    };

    /// <summary>
    /// This with the motion gated by the theme's <c>motion.enabled</c> (STYLE-GUIDE 12): unchanged when <paramref name="motionEnabled"/>, else
    /// both fades 0 and no rise (the card snaps in, holds for <see cref="HoldSeconds"/> and snaps out; the gap stays).
    /// </summary>
    public UixTitleCardTiming WithMotion(bool motionEnabled)
        => motionEnabled ? this : this with { FadeInSeconds = 0f, FadeOutSeconds = 0f, RiseUnits = 0f };

    /// <summary>Seconds a card is on screen: fade-in + hold + fade-out (the gap not included).</summary>
    public float VisibleSeconds => FadeInSeconds + HoldSeconds + FadeOutSeconds;

    /// <summary>The duration of <paramref name="phase"/> (0 for <see cref="UixTitleCardPhase.Idle"/>).</summary>
    public float DurationOf(UixTitleCardPhase phase) => phase switch
    {
        UixTitleCardPhase.FadeIn => FadeInSeconds,
        UixTitleCardPhase.Hold => HoldSeconds,
        UixTitleCardPhase.FadeOut => FadeOutSeconds,
        UixTitleCardPhase.Gap => GapSeconds,
        _ => 0f,
    };

    private static float Clamp(float value, float fallback, float max) => float.IsFinite(value) ? Math.Clamp(value, 0f, max) : fallback;
}

/// <summary>What to draw this frame (<see cref="UixTitleCardQueue.Frame"/>).</summary>
/// <param name="Card">The card on screen, or null (idle or in the gap).</param>
/// <param name="Phase">Its phase.</param>
/// <param name="Alpha">Opacity 0..1 of the whole card (text, rule, scrim).</param>
/// <param name="Rise">How far below its place the text and rule are drawn, unscaled units (0 once faded in).</param>
public readonly record struct UixTitleCardFrame(UixTitleCard? Card, UixTitleCardPhase Phase, float Alpha, float Rise)
{
    /// <summary>Nothing to draw.</summary>
    public bool IsEmpty => Card is null || Alpha <= 0f;
}

/// <summary>The pure curves of the title card motion.</summary>
public static class UixTitleCardRules
{
    /// <summary>
    /// Opacity for a linear phase <paramref name="progress"/> 0..1: smoothstep in <see cref="UixTitleCardPhase.FadeIn"/>, 1 in
    /// <see cref="UixTitleCardPhase.Hold"/>, smoothstep down in <see cref="UixTitleCardPhase.FadeOut"/>, 0 otherwise. NaN progress counts as 0.
    /// </summary>
    public static float Alpha(UixTitleCardPhase phase, float progress)
    {
        float p = Clamp01(progress);
        return phase switch
        {
            UixTitleCardPhase.FadeIn => UixHudFadeRules.Ease(p),
            UixTitleCardPhase.Hold => 1f,
            UixTitleCardPhase.FadeOut => UixHudFadeRules.Ease(1f - p),
            _ => 0f,
        };
    }

    /// <summary>
    /// The remaining rise (unscaled units, positive = below the resting place) for a fade-in <paramref name="progress"/>: ease-out cubic,
    /// <c>(1 - p)^3 * distance</c>, so the card decelerates into place; 0 outside <see cref="UixTitleCardPhase.FadeIn"/> or for a non-positive /
    /// non-finite distance.
    /// </summary>
    public static float Rise(UixTitleCardPhase phase, float progress, float distance)
    {
        if (phase != UixTitleCardPhase.FadeIn || !float.IsFinite(distance) || distance <= 0f)
        {
            return 0f;
        }
        float rest = 1f - Clamp01(progress);
        return rest * rest * rest * distance;
    }

    private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Clamp(v, 0f, 1f);
}

/// <summary>
/// The title card queue and timeline (FEAT-0078; Harmony-free, no game types): cards play one after another (fade in, hold, fade out, gap),
/// never overlapping. The caller enqueues cards and calls <see cref="Advance"/> once per frame with the frame delta, then draws
/// <see cref="Frame"/>. A card whose text equals the one on screen or one already waiting is dropped, as is any card beyond
/// <see cref="UixTitleCardTiming.MaxQueued"/> waiting ones.
/// </summary>
public sealed class UixTitleCardQueue
{
    /// <summary>Safety bound of phase changes in one <see cref="Advance"/> (zero-length phases chain; this stops a degenerate loop).</summary>
    private const int MaxStepsPerAdvance = 64;

    private readonly Queue<UixTitleCard> pending = new();
    private UixTitleCardTiming timing;

    public UixTitleCardQueue(UixTitleCardTiming? timing = null)
    {
        this.timing = (timing ?? UixTitleCardTiming.Default).Sanitized();
    }

    /// <summary>The timing in use (sanitized on set; applies from the current phase on).</summary>
    public UixTitleCardTiming Timing
    {
        get => timing;
        set => timing = (value ?? UixTitleCardTiming.Default).Sanitized();
    }

    /// <summary>The card on screen (null when idle or in the gap after a card).</summary>
    public UixTitleCard? Current { get; private set; }

    /// <summary>The current phase.</summary>
    public UixTitleCardPhase Phase { get; private set; } = UixTitleCardPhase.Idle;

    /// <summary>Seconds spent in the current phase.</summary>
    public float PhaseElapsed { get; private set; }

    /// <summary>Cards waiting behind the current one.</summary>
    public int PendingCount => pending.Count;

    /// <summary>True when nothing is on screen, in the gap or waiting.</summary>
    public bool IsIdle => Phase == UixTitleCardPhase.Idle && pending.Count == 0;

    /// <summary>Linear progress 0..1 through the current phase (1 for a zero-length phase).</summary>
    public float PhaseProgress
    {
        get
        {
            float duration = timing.DurationOf(Phase);
            return duration > 0f ? Math.Clamp(PhaseElapsed / duration, 0f, 1f) : 1f;
        }
    }

    /// <summary>The card's opacity now (<see cref="UixTitleCardRules.Alpha"/>; 0 without a card).</summary>
    public float Alpha => Current is null ? 0f : UixTitleCardRules.Alpha(Phase, PhaseProgress);

    /// <summary>The card's remaining rise now, unscaled units (<see cref="UixTitleCardRules.Rise"/>).</summary>
    public float Rise => Current is null ? 0f : UixTitleCardRules.Rise(Phase, PhaseProgress, timing.RiseUnits);

    /// <summary>What to draw now.</summary>
    public UixTitleCardFrame Frame => new(Current, Phase, Alpha, Rise);

    /// <summary>
    /// Whether a card of <paramref name="kind"/> is on screen and not yet fading out (<see cref="UixTitleCardPhase.FadeIn"/> or
    /// <see cref="UixTitleCardPhase.Hold"/>) or waiting in the queue (FEAT-0077: the welcome letterbox follows this, so the bars ease out as
    /// the card starts to fade out).
    /// </summary>
    public bool ShowsOrAwaits(UixTitleCardKind kind)
    {
        if (Current is { } card && card.Kind == kind && (Phase == UixTitleCardPhase.FadeIn || Phase == UixTitleCardPhase.Hold))
        {
            return true;
        }
        foreach (UixTitleCard waiting in pending)
        {
            if (waiting.Kind == kind)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether a card of <paramref name="kind"/> has not finished: on screen in any phase (fading in, held or fading out) or waiting in the
    /// queue (FEAT-0077: the world-entry intro lasts until the welcome card has finished, <see cref="UixCinematicSignals.WelcomeInProgress"/>).
    /// </summary>
    public bool Contains(UixTitleCardKind kind)
    {
        if (Current is { } card && card.Kind == kind)
        {
            return true;
        }
        foreach (UixTitleCard waiting in pending)
        {
            if (waiting.Kind == kind)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Queues <paramref name="card"/>. Returns false (dropped) for a null card or a blank title, a card with the same text as the one on
    /// screen (<see cref="UixTitleCard.SameText"/>, any phase but the gap) or one already waiting, or when
    /// <see cref="UixTitleCardTiming.MaxQueued"/> cards already wait. It starts on the next <see cref="Advance"/> when idle.
    /// </summary>
    public bool Enqueue(UixTitleCard? card)
    {
        if (card is null || string.IsNullOrWhiteSpace(card.Title) || pending.Count >= UixTitleCardTiming.MaxQueued || card.SameText(Current))
        {
            return false;
        }
        foreach (UixTitleCard waiting in pending)
        {
            if (card.SameText(waiting))
            {
                return false;
            }
        }
        pending.Enqueue(card);
        return true;
    }

    /// <summary>
    /// Advances the timeline by <paramref name="deltaSeconds"/> (non-finite or negative = 0): a phase ends when its time is used up and the
    /// rest of the delta carries into the next (zero-length phases pass at once). After the gap the next waiting card starts; with none
    /// the queue goes idle. An idle queue with a waiting card starts it at once.
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        float dt = float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
        for (int step = 0; step < MaxStepsPerAdvance; step++)
        {
            if (Phase == UixTitleCardPhase.Idle)
            {
                if (pending.Count == 0)
                {
                    return;
                }
                Current = pending.Dequeue();
                Phase = UixTitleCardPhase.FadeIn;
                PhaseElapsed = 0f;
            }
            float remaining = timing.DurationOf(Phase) - PhaseElapsed;
            if (remaining > 0f && dt < remaining)
            {
                PhaseElapsed += dt;
                return;
            }
            dt -= Math.Max(0f, remaining);
            NextPhase();
        }
    }

    /// <summary>Drops the card on screen and every waiting one (idle at once).</summary>
    public void Clear()
    {
        pending.Clear();
        Current = null;
        Phase = UixTitleCardPhase.Idle;
        PhaseElapsed = 0f;
    }

    private void NextPhase()
    {
        PhaseElapsed = 0f;
        switch (Phase)
        {
            case UixTitleCardPhase.FadeIn:
                Phase = UixTitleCardPhase.Hold;
                break;
            case UixTitleCardPhase.Hold:
                Phase = UixTitleCardPhase.FadeOut;
                break;
            case UixTitleCardPhase.FadeOut:
                Current = null;
                Phase = UixTitleCardPhase.Gap;
                break;
            default:
                Phase = UixTitleCardPhase.Idle;
                break;
        }
    }
}

/// <summary>Text helpers for title cards: chat lines are VTML, cards draw plain text.</summary>
public static class UixTitleCardText
{
    private static readonly Regex Tag = new("<[^<>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex Space = new(@"\s+", RegexOptions.CultureInvariant);

    /// <summary>
    /// <paramref name="vtml"/> as plain one-line text: tags removed (<c>&lt;br&gt;</c> becomes a space), the entities <c>&amp;lt;</c>,
    /// <c>&amp;gt;</c>, <c>&amp;quot;</c>, <c>&amp;apos;</c>, <c>&amp;nbsp;</c> and <c>&amp;amp;</c> decoded, whitespace runs collapsed to one
    /// space, trimmed. Null gives "".
    /// </summary>
    public static string Plain(string? vtml)
    {
        if (string.IsNullOrEmpty(vtml))
        {
            return "";
        }
        string text = Tag.Replace(vtml, " ");
        text = text.Replace("&lt;", "<", StringComparison.Ordinal)
            .Replace("&gt;", ">", StringComparison.Ordinal)
            .Replace("&quot;", "\"", StringComparison.Ordinal)
            .Replace("&apos;", "'", StringComparison.Ordinal)
            .Replace("&nbsp;", " ", StringComparison.Ordinal)
            .Replace("&amp;", "&", StringComparison.Ordinal);
        return Space.Replace(text, " ").Trim();
    }

    /// <summary>
    /// Whether <paramref name="message"/> (plain) is <paramref name="template"/> with its placeholders filled in: <c>{0}</c>, <c>{1:0.##}</c>
    /// ... and <c>{playername}</c> match any text, the rest must match exactly (case-insensitive, whitespace runs collapsed, trimmed). A
    /// blank template never matches.
    /// </summary>
    public static bool MatchesTemplate(string? message, string? template)
    {
        if (string.IsNullOrWhiteSpace(template) || message is null)
        {
            return false;
        }
        string plain = Space.Replace(message, " ").Trim();
        return TemplateRegex(Space.Replace(template, " ").Trim()).IsMatch(plain);
    }

    private static Regex TemplateRegex(string template)
    {
        var pattern = new StringBuilder("^");
        int i = 0;
        while (i < template.Length)
        {
            int open = template.IndexOf('{', i);
            int close = open < 0 ? -1 : template.IndexOf('}', open + 1);
            if (open < 0 || close < 0)
            {
                pattern.Append(Regex.Escape(template.Substring(i)));
                break;
            }
            pattern.Append(Regex.Escape(template.Substring(i, open - i)));
            string inner = template.Substring(open + 1, close - open - 1);
            if (IsPlaceholder(inner))
            {
                pattern.Append("(.+?)");
            }
            else
            {
                pattern.Append(Regex.Escape(template.Substring(open, close - open + 1)));
            }
            i = close + 1;
        }
        pattern.Append('$');
        return new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Singleline);
    }

    /// <summary>A <c>string.Format</c> index (optionally with alignment / format) or the server's <c>playername</c> token.</summary>
    private static bool IsPlaceholder(string inner)
    {
        if (string.Equals(inner, "playername", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        int end = 0;
        while (end < inner.Length && char.IsAsciiDigit(inner[end]))
        {
            end++;
        }
        return end > 0 && (end == inner.Length || inner[end] == ':' || inner[end] == ',');
    }
}

/// <summary>The resolved welcome card (<see cref="UixWelcomeText.Resolve"/>).</summary>
/// <param name="Card">The card to show, or null when the welcome is blank (nothing to show).</param>
/// <param name="IsVanillaDefault">The server sent vanilla's default welcome (lang <c>survive-and-star-trek</c>).</param>
public readonly record struct UixWelcomeResolution(UixTitleCard? Card, bool IsVanillaDefault);

/// <summary>
/// Welcome text resolution (FEAT-0078). VS 1.22.7 (<c>ServerMain.HandleClientLoaded</c>) sends <c>ServerConfig.WelcomeMessage</c> to the
/// joining player once the client reports it loaded: one chat line, <see cref="EnumChatType.Notification"/>, group
/// <see cref="GlobalConstants.GeneralChatGroup"/>, no data, after replacing <c>{playername}</c> with <c>{0}</c> and formatting it with the
/// player name. The default is <c>Lang.GetUnformatted("survive-and-star-trek")</c> in the SERVER's language at the time the server config was
/// created ("Welcome {0}, may you survive well and prosper"). The vanilla default is detected by template match against the candidates the
/// caller passes (the client's translation and <see cref="VanillaEnglishTemplate"/>) and replaced by the BetterUIX title (the player name
/// formatted into it, no subtitle); a custom welcome is shown as sent (VTML stripped). Only the card is resolved here: the chat keeps the
/// server's line unchanged either way.
/// </summary>
public static class UixWelcomeText
{
    /// <summary>The vanilla lang key of the default welcome message.</summary>
    public const string VanillaLangKey = "survive-and-star-trek";

    /// <summary>The English default welcome template (VS 1.22.7 <c>game:lang/en.json</c>).</summary>
    public const string VanillaEnglishTemplate = "Welcome {0}, may you survive well and prosper";

    /// <summary>BetterUIX lang key (domain <c>betteruix</c>) of the replacement title template (<c>{0}</c> = the player name).</summary>
    public const string ReplacementLangKey = "titlecard-welcome";

    /// <summary>The replacement title template when the lang entry is missing (the user's wording, casing and punctuation).</summary>
    public const string ReplacementFallback = "Survive and then Prosper, {0}";

    /// <summary>Whether <paramref name="message"/> is vanilla's default welcome under any of <paramref name="defaultTemplates"/>.</summary>
    public static bool IsVanillaDefault(string? message, IEnumerable<string?>? defaultTemplates)
    {
        if (message is null || defaultTemplates is null)
        {
            return false;
        }
        string plain = UixTitleCardText.Plain(message);
        foreach (string? template in defaultTemplates)
        {
            if (UixTitleCardText.MatchesTemplate(plain, UixTitleCardText.Plain(template)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The card for a welcome line. Vanilla default (<see cref="IsVanillaDefault"/>) and <paramref name="replaceDefault"/>: title
    /// <see cref="ReplacementTitle"/>(<paramref name="replacementTemplate"/>, <paramref name="playerName"/>), no subtitle. Otherwise the plain
    /// message as the title, no subtitle. A blank message gives no card.
    /// </summary>
    public static UixWelcomeResolution Resolve(string? message, string? playerName, IEnumerable<string?>? defaultTemplates, bool replaceDefault,
        string? replacementTemplate)
    {
        string plain = UixTitleCardText.Plain(message);
        bool isDefault = IsVanillaDefault(message, defaultTemplates);
        if (isDefault && replaceDefault)
        {
            return new UixWelcomeResolution(new UixTitleCard(ReplacementTitle(replacementTemplate, playerName), null, UixTitleCardKind.Welcome),
                true);
        }
        return new UixWelcomeResolution(plain.Length == 0 ? null : new UixTitleCard(plain, null, UixTitleCardKind.Welcome), isDefault);
    }

    /// <summary>
    /// The replacement title: <paramref name="template"/> (blank, or one that does not format = <see cref="ReplacementFallback"/>) formatted
    /// with the trimmed <paramref name="playerName"/>, trimmed. Without a name the placeholder formats empty and the separator before it
    /// (trailing spaces, commas, semicolons, colons) is trimmed, so "Survive and then Prosper, {0}" becomes "Survive and then Prosper".
    /// Never blank.
    /// </summary>
    public static string ReplacementTitle(string? template, string? playerName)
    {
        string name = playerName?.Trim() ?? "";
        string text = Format(string.IsNullOrWhiteSpace(template) ? ReplacementFallback : template, name) ?? Format(ReplacementFallback, name)!;
        if (name.Length == 0)
        {
            text = text.TrimEnd(' ', ',', ';', ':');
        }
        return text.Length == 0 ? Format(ReplacementFallback, name)!.TrimEnd(' ', ',', ';', ':') : text;
    }

    private static string? Format(string template, string name)
    {
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, name).Trim();
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

/// <summary>
/// Picks the join welcome line out of the incoming chat (FEAT-0078; pure). The welcome is the first <see cref="EnumChatType.Notification"/>
/// line in <see cref="GlobalConstants.GeneralChatGroup"/> without data after the own player spawned (the client reports itself loaded right
/// then and the server answers with the welcome), within <see cref="WindowSeconds"/>. <see cref="Arm"/> when the own player exists; once a
/// line was taken (or the window passed) the watch is done for the session. A heuristic: another mod's notification arriving first would be
/// taken instead, but the chat keeps every line unchanged, so a wrong pick can only mis-title a card, never hide a message.
/// </summary>
public sealed class UixWelcomeWatch
{
    /// <summary>Seconds after <see cref="Arm"/> during which the welcome is expected (it normally arrives within a second).</summary>
    public const float WindowSeconds = 15f;

    private double armedAt;

    public UixWelcomeWatchState State { get; private set; } = UixWelcomeWatchState.Waiting;

    /// <summary>The own player spawned at <paramref name="nowSeconds"/>: starts the window (only from <see cref="UixWelcomeWatchState.Waiting"/>).</summary>
    public void Arm(double nowSeconds)
    {
        if (State == UixWelcomeWatchState.Waiting)
        {
            State = UixWelcomeWatchState.Armed;
            armedAt = double.IsFinite(nowSeconds) ? nowSeconds : 0d;
        }
    }

    /// <summary>
    /// Offers one incoming chat line. True (and done) when it is the welcome: armed, within the window, a <see cref="EnumChatType.Notification"/>
    /// in <see cref="GlobalConstants.GeneralChatGroup"/> without data (a blank message counts: the server sends a blank welcome as is). Past
    /// the window the watch is done and nothing is taken. Lines of other groups / types / with data do not end the watch.
    /// </summary>
    public bool Offer(int groupId, EnumChatType chatType, string? data, double nowSeconds)
    {
        if (State != UixWelcomeWatchState.Armed)
        {
            return false;
        }
        if (!double.IsFinite(nowSeconds) || nowSeconds - armedAt > WindowSeconds)
        {
            State = UixWelcomeWatchState.Done;
            return false;
        }
        if (groupId != GlobalConstants.GeneralChatGroup || chatType != EnumChatType.Notification || !string.IsNullOrEmpty(data))
        {
            return false;
        }
        State = UixWelcomeWatchState.Done;
        return true;
    }

    /// <summary>Back to <see cref="UixWelcomeWatchState.Waiting"/> (a new session).</summary>
    public void Reset()
    {
        State = UixWelcomeWatchState.Waiting;
        armedAt = 0d;
    }
}

/// <summary>Where <see cref="UixWelcomeWatch"/> stands.</summary>
public enum UixWelcomeWatchState
{
    /// <summary>The own player has not spawned yet.</summary>
    Waiting = 0,

    /// <summary>Spawned; the next matching line is the welcome.</summary>
    Armed = 1,

    /// <summary>The welcome was taken or the window passed.</summary>
    Done = 2,
}

/// <summary>The temporal storm messages a card is shown for (<see cref="UixStormMessages"/>).</summary>
public enum UixStormMessageKind
{
    /// <summary>"A light / medium / heavy temporal storm is approaching" (vanilla, ~0.35 to 0.03 days ahead).</summary>
    Approaching = 0,

    /// <summary>"A light / medium / heavy temporal storm is imminent" (vanilla, 0.02 days ahead).</summary>
    Imminent = 1,

    /// <summary>"The temporal storm seems to be waning" (vanilla, 0.02 days before the end).</summary>
    Waning = 2,

    /// <summary>"{0} days until the first temporal storm." (vanilla, new world, on joining).</summary>
    FirstStormCountdown = 3,

    /// <summary>The storm began (no vanilla message: BetterUIX's card from the storm state, <see cref="UixStormStateWatch"/>).</summary>
    Active = 4,
}

/// <summary>Storm strength (mirror of vanilla <c>EnumTempStormStrength</c>: Light 0, Medium 1, Heavy 2).</summary>
public enum UixStormStrength
{
    Light = 0,
    Medium = 1,
    Heavy = 2,
}

/// <summary>
/// The temporal storm messages (FEAT-0078). VS 1.22.7 <c>SystemTemporalStability</c> (survival mod) runs the storm on the SERVER and announces
/// it with <c>BroadcastMessageToAllGroups(text, EnumChatType.Notification)</c> (one chat line per client, group
/// <see cref="GlobalConstants.AllChatGroups"/>), the text <c>Lang.Get</c>'d in the server's language: approaching and imminent per strength,
/// waning; on a new world <c>"{0} days until the first temporal storm."</c> goes to the joining player (general group). There is no message when
/// the storm begins: the client only gets the <c>temporalstability</c> network channel's <c>TemporalStormRunTimeData</c>
/// (<c>nowStormActive</c>, <c>nextStormStrength</c>), so the "has begun" card comes from <see cref="UixStormStateWatch"/>. The vanilla lang keys
/// are the English texts, so a line is classified against the client's translation of each key and the key itself.
/// </summary>
public static class UixStormMessages
{
    /// <summary>Vanilla lang key of the first-storm countdown (a template, <c>{0}</c> = whole days).</summary>
    public const string FirstStormKey = "{0} days until the first temporal storm.";

    /// <summary>BetterUIX lang key prefix of the "has begun" titles (<c>titlecard-storm-active-light</c> / <c>-medium</c> / <c>-heavy</c>).</summary>
    public const string ActiveLangKeyPrefix = "titlecard-storm-active-";

    /// <summary>Every vanilla storm lang key a card is shown for, with its kind (the keys are the English texts).</summary>
    public static IReadOnlyList<(string Key, UixStormMessageKind Kind)> VanillaKeys { get; } = new[]
    {
        ("A light temporal storm is approaching", UixStormMessageKind.Approaching),
        ("A medium temporal storm is approaching", UixStormMessageKind.Approaching),
        ("A heavy temporal storm is approaching", UixStormMessageKind.Approaching),
        ("A light temporal storm is imminent", UixStormMessageKind.Imminent),
        ("A medium temporal storm is imminent", UixStormMessageKind.Imminent),
        ("A heavy temporal storm is imminent", UixStormMessageKind.Imminent),
        ("The temporal storm seems to be waning", UixStormMessageKind.Waning),
        (FirstStormKey, UixStormMessageKind.FirstStormCountdown),
    };

    /// <summary>
    /// The kind of a storm chat line, or null: a <see cref="EnumChatType.Notification"/> whose plain text matches a <see cref="VanillaKeys"/>
    /// entry, either its English key or <paramref name="translate"/>(key) (the client's unformatted translation; null / throwing = key only),
    /// placeholders matching any text (<see cref="UixTitleCardText.MatchesTemplate"/>).
    /// </summary>
    public static UixStormMessageKind? Classify(string? message, EnumChatType chatType, LangLookup? translate)
    {
        if (chatType != EnumChatType.Notification || string.IsNullOrWhiteSpace(message))
        {
            return null;
        }
        string plain = UixTitleCardText.Plain(message);
        foreach ((string key, UixStormMessageKind kind) in VanillaKeys)
        {
            if (UixTitleCardText.MatchesTemplate(plain, key))
            {
                return kind;
            }
            string? translated = Translate(translate, key);
            if (translated is not null && !string.Equals(translated, key, StringComparison.Ordinal)
                && UixTitleCardText.MatchesTemplate(plain, UixTitleCardText.Plain(translated)))
            {
                return kind;
            }
        }
        return null;
    }

    /// <summary>The card for a classified storm line: the vanilla wording as received (plain), storm look, no subtitle; null when blank.</summary>
    public static UixTitleCard? CardFor(string? message)
    {
        string plain = UixTitleCardText.Plain(message);
        return plain.Length == 0 ? null : new UixTitleCard(plain, null, UixTitleCardKind.Storm);
    }

    /// <summary>The BetterUIX lang key of the "has begun" title for <paramref name="strength"/> (unknown values = light).</summary>
    public static string ActiveLangKey(UixStormStrength strength) => ActiveLangKeyPrefix + strength switch
    {
        UixStormStrength.Medium => "medium",
        UixStormStrength.Heavy => "heavy",
        _ => "light",
    };

    /// <summary>English fallback of <see cref="ActiveLangKey"/>.</summary>
    public static string ActiveFallback(UixStormStrength strength) => strength switch
    {
        UixStormStrength.Medium => "A medium temporal storm has begun",
        UixStormStrength.Heavy => "A heavy temporal storm has begun",
        _ => "A light temporal storm has begun",
    };

    private static string? Translate(LangLookup? translate, string key)
    {
        if (translate is null)
        {
            return null;
        }
        try
        {
            return translate(key);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

/// <summary>
/// Detects a temporal storm beginning from the client's storm state (FEAT-0078; pure): <see cref="Observe"/> the
/// <c>nowStormActive</c> flag; a change from inactive to active after <see cref="GraceSeconds"/> since <see cref="Arm"/> returns true once.
/// Changes inside the grace (the join packet bringing a storm already raging) only update the reference.
/// </summary>
public sealed class UixStormStateWatch
{
    /// <summary>Seconds after <see cref="Arm"/> during which state changes are taken as the initial state, not a storm beginning.</summary>
    public const float GraceSeconds = 10f;

    private bool armed;
    private double armedAt;
    private bool active;

    /// <summary>Whether the last observation was active.</summary>
    public bool Active => active;

    /// <summary>The own player spawned at <paramref name="nowSeconds"/> (the first call wins until <see cref="Reset"/>).</summary>
    public void Arm(double nowSeconds)
    {
        if (!armed)
        {
            armed = true;
            armedAt = double.IsFinite(nowSeconds) ? nowSeconds : 0d;
        }
    }

    /// <summary>One sample; true when the storm just began (inactive to active, armed, past the grace).</summary>
    public bool Observe(bool nowActive, double nowSeconds)
    {
        bool began = nowActive && !active && armed && double.IsFinite(nowSeconds) && nowSeconds - armedAt >= GraceSeconds;
        active = nowActive;
        return began;
    }

    /// <summary>Unarmed, inactive.</summary>
    public void Reset()
    {
        armed = false;
        armedAt = 0d;
        active = false;
    }
}

/// <summary>The resolved paint of a title card (<see cref="UixTitleCardStyles.Paint"/>), colours with their class opacity folded in.</summary>
/// <param name="TitleColor">Title glyph colour.</param>
/// <param name="TitleShadowColor">Drop shadow under the title glyphs.</param>
/// <param name="SubtitleColor">Subtitle glyph colour.</param>
/// <param name="SubtitleShadowColor">Drop shadow under the subtitle glyphs.</param>
/// <param name="ShadowOffset">Shadow offset straight down, device px (whole pixels; 0 = no shadow).</param>
/// <param name="RuleColor">The ornamental rule's colour at its centre (it fades out to both ends).</param>
/// <param name="ScrimColor">The soft dark band's colour at its centre line (it fades out above and below).</param>
/// <param name="TitleSize">Unscaled title font size.</param>
/// <param name="SubtitleSize">Unscaled subtitle font size.</param>
/// <param name="TitleWeight">Title weight (the theme heading weight).</param>
/// <param name="SubtitleWeight">Subtitle weight (the theme button weight, the medium face).</param>
public readonly record struct UixTitleCardPaint(
    UixColor TitleColor, UixColor TitleShadowColor, UixColor SubtitleColor, UixColor SubtitleShadowColor, float ShadowOffset,
    UixColor RuleColor, UixColor ScrimColor, float TitleSize, float SubtitleSize, UixFontWeight TitleWeight, UixFontWeight SubtitleWeight);

/// <summary>
/// The title card look (FEAT-0078): named style classes so a style document (<c>ModConfig/betteruix-styles/*.json</c>) can restyle them.
/// <list type="bullet">
/// <item><see cref="TitleClass"/> <c>titlecard.title</c> (welcome and custom cards) and <see cref="StormTitleClass"/>
/// <c>titlecard.title.storm</c> (storm cards; same default until the <c>instability</c> token exists, TODO-0224): TextColor = glyphs (theme
/// text), BorderColor = the drop shadow (theme shadow x <see cref="ShadowAlpha"/>), BorderWidth = its offset straight down (unscaled,
/// <see cref="ShadowOffset"/>, rounded per scale); Opacity fades both.</item>
/// <item><see cref="SubtitleClass"/> <c>titlecard.subtitle</c>: same fields; theme text x <see cref="SubtitleAlpha"/>.</item>
/// <item><see cref="RuleClass"/> <c>titlecard.rule</c> (colour-only: Normal fill, class opacity folded in): the thin rule under the title,
/// theme text-muted x <see cref="RuleAlpha"/>, fading out to both ends.</item>
/// <item><see cref="ScrimClass"/> <c>titlecard.scrim</c> (colour-only): the soft full-width dark band behind the card for legibility on
/// bright scenes, theme shadow x <see cref="ScrimAlpha"/> at its centre line, fading out above and below.</item>
/// </list>
/// Type: the theme heading face (TY-01: the decorative family is not shipped, STYLE-GUIDE 3.6) at the theme <c>2xl</c> size x
/// <see cref="TitleSizeFactor"/> (48 by default; STYLE-GUIDE 6 exception), the subtitle in the medium (button) face at <c>lg</c>. Playground mirror:
/// <c>TITLE_CARD_STYLE</c> / <c>TITLE_CARD_CLASSES</c> in <c>playground/js/interfaces.js</c>.
/// </summary>
public static class UixTitleCardStyles
{
    public const string TitleClass = "titlecard.title";
    public const string StormTitleClass = "titlecard.title.storm";
    public const string SubtitleClass = "titlecard.subtitle";
    public const string RuleClass = "titlecard.rule";
    public const string ScrimClass = "titlecard.scrim";

    /// <summary>Alpha multiplier of the theme shadow colour for the text drop shadows.</summary>
    public const float ShadowAlpha = 0.8f;

    /// <summary>Unscaled drop shadow offset straight down (rounded per scale).</summary>
    public const float ShadowOffset = 2f;

    /// <summary>Alpha multiplier of theme text-muted for the rule.</summary>
    public const float RuleAlpha = 0.7f;

    /// <summary>Alpha multiplier of the theme shadow colour for the scrim's centre line.</summary>
    public const float ScrimAlpha = 0.55f;

    /// <summary>Alpha multiplier of theme text for the subtitle (a step quieter than the title, still legible over bright scenes).</summary>
    public const float SubtitleAlpha = 0.85f;

    /// <summary>Title size = the theme <see cref="TitleTextSize"/> size times this (display size of a full-screen card).</summary>
    public const float TitleSizeFactor = 1.6f;

    /// <summary>Theme text size the title scales from (<c>2xl</c>, 30 by default).</summary>
    public const UixTextSize TitleTextSize = UixTextSize.Xxl;

    /// <summary>Theme text size of the subtitle (<c>lg</c>, 20 by default).</summary>
    public const UixTextSize SubtitleTextSize = UixTextSize.Lg;

    /// <summary>Every class, in registration order (playground <c>TITLE_CARD_CLASSES</c>).</summary>
    public static IReadOnlyList<string> Classes { get; } = new[] { TitleClass, StormTitleClass, SubtitleClass, RuleClass, ScrimClass };

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(TitleClass, Title);
        UixStyleRegistry.Register(StormTitleClass, Title);
        UixStyleRegistry.Register(SubtitleClass, Subtitle);
        UixStyleRegistry.Register(RuleClass, Rule);
        UixStyleRegistry.Register(ScrimClass, Scrim);
    }

    /// <summary>The title class of a card kind: storm cards <see cref="StormTitleClass"/>, the others <see cref="TitleClass"/>.</summary>
    public static string TitleClassOf(UixTitleCardKind kind) => kind == UixTitleCardKind.Storm ? StormTitleClass : TitleClass;

    /// <summary><c>titlecard.title</c> / <c>.storm</c> default: theme text, shadow = theme shadow x <see cref="ShadowAlpha"/>, offset <see cref="ShadowOffset"/>.</summary>
    public static UixStateStyles Title(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual
        {
            TextColor = theme.Colors.Text,
            BorderColor = theme.Colors.Shadow.MultiplyAlpha(ShadowAlpha),
            BorderWidth = ShadowOffset,
        });
    }

    /// <summary><c>titlecard.subtitle</c> default: theme text x <see cref="SubtitleAlpha"/>, the title's shadow.</summary>
    public static UixStateStyles Subtitle(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual
        {
            TextColor = theme.Colors.Text.MultiplyAlpha(SubtitleAlpha),
            BorderColor = theme.Colors.Shadow.MultiplyAlpha(ShadowAlpha),
            BorderWidth = ShadowOffset,
        });
    }

    /// <summary><c>titlecard.rule</c> default fill: theme text-muted x <see cref="RuleAlpha"/>.</summary>
    public static UixStateStyles Rule(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.TextMuted.MultiplyAlpha(RuleAlpha)));
    }

    /// <summary><c>titlecard.scrim</c> default fill: theme shadow x <see cref="ScrimAlpha"/>.</summary>
    public static UixStateStyles Scrim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.Shadow.MultiplyAlpha(ScrimAlpha)));
    }

    /// <summary>
    /// The paint at GUI scale <paramref name="scale"/>, resolved through the registry (style documents apply): text colours and shadows with
    /// their class opacity folded in, the shadow offset as whole device px (<see cref="UixPixel.RoundHalfUp(float)"/> of the title class's
    /// BorderWidth x scale; 0 when not positive), rule and scrim via their fill (<see cref="UixFeedbackStyles.FillOf"/>), sizes from the theme.
    /// </summary>
    public static UixTitleCardPaint Paint(UixTheme theme, float scale, UixTitleCardKind kind = UixTitleCardKind.Custom)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float s = UixPixel.SafeScale(scale);
        UixVisual title = UixStyleRegistry.Resolve(TitleClassOf(kind), theme).Normal;
        UixVisual subtitle = UixStyleRegistry.Resolve(SubtitleClass, theme).Normal;
        float titleOpacity = Opacity(title.Opacity);
        float subtitleOpacity = Opacity(subtitle.Opacity);
        float offset = float.IsFinite(title.BorderWidth) && title.BorderWidth > 0f ? Math.Max(1f, UixPixel.RoundHalfUp(title.BorderWidth * s)) : 0f;
        return new UixTitleCardPaint(
            title.TextColor.MultiplyAlpha(titleOpacity),
            title.BorderColor.MultiplyAlpha(titleOpacity),
            subtitle.TextColor.MultiplyAlpha(subtitleOpacity),
            subtitle.BorderColor.MultiplyAlpha(subtitleOpacity),
            offset,
            UixFeedbackStyles.FillOf(RuleClass, theme),
            UixFeedbackStyles.FillOf(ScrimClass, theme),
            TitleSize(theme),
            UixBlockInfoHudStyles.FontSize(theme.Typography.Sizes.Get(SubtitleTextSize), 20f),
            theme.Typography.HeadingWeight,
            theme.Typography.ButtonWeight);
    }

    /// <summary>The unscaled title size: the theme <see cref="TitleTextSize"/> size x <see cref="TitleSizeFactor"/> (30 x 1.6 when unusable).</summary>
    public static float TitleSize(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixBlockInfoHudStyles.FontSize(theme.Typography.Sizes.Get(TitleTextSize), 30f) * TitleSizeFactor;
    }

    private static float Opacity(float o) => float.IsFinite(o) ? Math.Clamp(o, 0f, 1f) : 1f;
}

/// <summary>Where the parts of a title card go this frame (render px; <see cref="UixTitleCardLayout.Compute"/>).</summary>
/// <param name="CenterX">Horizontal centre of every line and the rule (whole px).</param>
/// <param name="TitleTop">Top of the first title line (whole px; lines stack at their texture heights).</param>
/// <param name="RuleLeft">Left half of the rule (fades in from its left end).</param>
/// <param name="RuleRight">Right half of the rule (fades out to its right end).</param>
/// <param name="SubtitleTop">Top of the subtitle line (whole px; meaningless without a subtitle).</param>
/// <param name="ScrimTop">Upper half of the scrim band (transparent at its top edge, full at its bottom edge).</param>
/// <param name="ScrimBottom">Lower half of the scrim band (full at its top edge, transparent at its bottom edge).</param>
public readonly record struct UixTitleCardGeometry(
    float CenterX, float TitleTop, UixRect RuleLeft, UixRect RuleRight, float SubtitleTop, UixRect ScrimTop, UixRect ScrimBottom);

/// <summary>
/// Title card geometry (FEAT-0078, unscaled constants x the GUI scale, STYLE-GUIDE 9): the block (title lines, rule, subtitle) is centred
/// horizontally and its centre sits at <see cref="CenterYFraction"/> of the frame height (the upper third); the text wraps at
/// <see cref="MaxWidthFraction"/> of the frame width, at most <see cref="MaxWidthUnits"/>, into at most <see cref="MaxTitleLines"/> lines.
/// The rule is <see cref="RuleWidthFactor"/> of the title width within [<see cref="RuleMinWidth"/>, <see cref="RuleMaxWidth"/>],
/// <see cref="RuleThickness"/> thick (<see cref="UixPixel.Line"/>), <see cref="RuleGap"/> under the title, the subtitle
/// <see cref="SubtitleGap"/> under the rule. The scrim spans the frame width and reaches <see cref="ScrimPadding"/> above and below the
/// block. The rise moves the text and the rule, never the scrim. Playground mirror: <c>TITLE_CARD_LAYOUT</c> (every numeric const).
/// </summary>
public static class UixTitleCardLayout
{
    /// <summary>The block's vertical centre as a fraction of the frame height (inside the upper third).</summary>
    public const float CenterYFraction = 0.22f;

    /// <summary>Widest text as a fraction of the frame width.</summary>
    public const float MaxWidthFraction = 0.7f;

    /// <summary>Widest text, unscaled units.</summary>
    public const float MaxWidthUnits = 960f;

    /// <summary>Most title lines; a longer title ends its last line with an ellipsis.</summary>
    public const int MaxTitleLines = 3;

    /// <summary>Gap between the title and the rule, unscaled.</summary>
    public const float RuleGap = 10f;

    /// <summary>Gap between the rule and the subtitle, unscaled.</summary>
    public const float SubtitleGap = 8f;

    /// <summary>Rule width as a fraction of the title width.</summary>
    public const float RuleWidthFactor = 0.6f;

    /// <summary>Shortest rule, unscaled.</summary>
    public const float RuleMinWidth = 80f;

    /// <summary>Longest rule, unscaled.</summary>
    public const float RuleMaxWidth = 360f;

    /// <summary>Rule thickness, unscaled (whole device px per scale).</summary>
    public const float RuleThickness = 1f;

    /// <summary>How far the scrim reaches above and below the block, unscaled.</summary>
    public const float ScrimPadding = 48f;

    /// <summary>The wrap width in device px for a frame <paramref name="frameWidth"/> wide at <paramref name="scale"/> (at least 1).</summary>
    public static int MaxTextWidthPx(float frameWidth, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float w = float.IsFinite(frameWidth) && frameWidth > 0f ? frameWidth : 0f;
        return Math.Max(1, (int)MathF.Floor(Math.Min(w * MaxWidthFraction, MaxWidthUnits * s)));
    }

    /// <summary>
    /// Places the card in a frame <paramref name="frameWidth"/> x <paramref name="frameHeight"/> render px at <paramref name="scale"/>:
    /// <paramref name="titleWidth"/> / <paramref name="titleHeight"/> are the widest title line and the summed line heights (px),
    /// <paramref name="subtitleHeight"/> the subtitle texture height (0 = none), <paramref name="rise"/> the remaining rise (unscaled,
    /// <see cref="UixTitleCardRules.Rise"/>). Text tops and the centre are whole px; the rule halves are pixel-snapped.
    /// </summary>
    public static UixTitleCardGeometry Compute(float frameWidth, float frameHeight, float titleWidth, float titleHeight, float subtitleHeight,
        float scale, float rise)
    {
        float s = UixPixel.SafeScale(scale);
        float fw = Finite(frameWidth);
        float fh = Finite(frameHeight);
        float tw = Finite(titleWidth);
        float th = Finite(titleHeight);
        float sh = Finite(subtitleHeight);
        float ruleHeight = UixPixel.Line(RuleThickness, s);
        float ruleGap = UixPixel.RoundHalfUp(RuleGap * s);
        float subtitleGap = sh > 0f ? UixPixel.RoundHalfUp(SubtitleGap * s) : 0f;
        float blockHeight = th + ruleGap + ruleHeight + subtitleGap + sh;
        float blockTop = UixPixel.RoundHalfUp(fh * CenterYFraction - blockHeight / 2f);
        float shift = float.IsFinite(rise) && rise > 0f ? UixPixel.RoundHalfUp(rise * s) : 0f;

        float centerX = UixPixel.RoundHalfUp(fw / 2f);
        float titleTop = blockTop + shift;
        float ruleTop = titleTop + th + ruleGap;
        float ruleWidth = Math.Clamp(tw * RuleWidthFactor, RuleMinWidth * s, RuleMaxWidth * s);
        float half = UixPixel.RoundHalfUp(ruleWidth / 2f);
        var ruleLeft = UixPixel.Snap(new UixRect(centerX - half, ruleTop, half, ruleHeight));
        var ruleRight = UixPixel.Snap(new UixRect(centerX, ruleTop, half, ruleHeight));
        float subtitleTop = ruleTop + ruleHeight + subtitleGap;

        float pad = UixPixel.RoundHalfUp(ScrimPadding * s);
        float scrimTop = blockTop - pad;
        float scrimHalf = (blockHeight + 2f * pad) / 2f;
        var upper = new UixRect(0f, scrimTop, fw, UixPixel.RoundHalfUp(scrimHalf));
        var lower = new UixRect(0f, upper.Bottom, fw, blockHeight + 2f * pad - upper.Height);
        return new UixTitleCardGeometry(centerX, titleTop, ruleLeft, ruleRight, subtitleTop, upper, lower);
    }

    private static float Finite(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
