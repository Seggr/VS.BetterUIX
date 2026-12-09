using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla.MainMenu.ModDownloads;

/// <summary>Which of vanilla's two layouts a restyled mod download screen shows.</summary>
internal enum ModDownloadsStage
{
    None,
    Disclaimer,
    Install,
}

/// <summary>
/// One restyled <c>GuiScreenDownloadMods</c>: vanilla's handlers and texts it was built from, our current composer and the elements
/// the per-frame <see cref="Sync"/> keeps in step with what vanilla writes (main thread only).
/// </summary>
internal sealed class ModDownloadsState
{
    private readonly List<(string Key, GuiElementDynamicText Element, string Seen, int Build)> retiredTexts = new();
    private readonly List<(string Key, GuiElementTextButton Element, bool Seen, int Build)> retiredButtons = new();

    /// <summary>Builds of the current stage so far (the retired elements' age, <see cref="UixModDownloadsForwarding"/>).</summary>
    private int build;

    public ModDownloadsState(GuiScreen screen, string title, string text, ActionConsumable confirm, ActionConsumable cancel,
        ActionConsumable @continue, ActionConsumable ignoreRetractions, Action<LinkTextComponent> link)
    {
        Screen = new WeakReference<GuiScreen>(screen);
        Title = title;
        Text = text;
        Confirm = confirm;
        Cancel = cancel;
        Continue = @continue;
        IgnoreRetractions = ignoreRetractions;
        Link = link;
        Texts = new UixModDownloadTexts(Lang.Get("downloading-progress-2", "{0}", "{1}"), Lang.Get("downloading-progress-1", "{0}"),
            Lang.Get("mod-installed-success"), Lang.Get("modloader-blockedmod", "{0}"));
    }

    public WeakReference<GuiScreen> Screen { get; }

    /// <summary>The disclaimer's title and request text (vanilla's constructor arguments).</summary>
    public string Title { get; }

    public string Text { get; }

    /// <summary>Vanilla's handlers, bound to the screen.</summary>
    public ActionConsumable Confirm { get; }

    public ActionConsumable Cancel { get; }

    public ActionConsumable Continue { get; }

    public ActionConsumable IgnoreRetractions { get; }

    public Action<LinkTextComponent> Link { get; }

    /// <summary>Vanilla's status texts as templates (progress bar classification).</summary>
    public UixModDownloadTexts Texts { get; }

    public ModDownloadsStage Stage { get; private set; }

    /// <summary>Our composer (the screen shows it while it is its ElementComposer).</summary>
    public GuiComposer? Composer { get; set; }

    /// <summary>A composer being built (registered under its code by Create, not yet composed); null outside a build.</summary>
    public GuiComposer? Building { get; set; }

    /// <summary>
    /// Vanilla's composer of the current stage (the one our first build of the stage replaced; disposed by that build's Create),
    /// kept to put vanilla's screen back (<c>MainMenuModDownloadsFeature.ShowVanilla</c>).
    /// </summary>
    public GuiComposer? Vanilla { get; set; }

    /// <summary>Vanilla's own <c>StatusEl</c> of each install entry (entry handle, element), re-pointed when vanilla's screen comes back.</summary>
    public List<(object Handle, GuiElementDynamicText? Status)> VanillaStatus { get; set; } = new();

    /// <summary>Window, GUI scale, sidebar and bar the composer was built for.</summary>
    public (int Width, int Height, float Scale, float Sidebar, float Bar) Window { get; set; }

    /// <summary>The <see cref="MainMenuUi.Version"/> seen at the last build (a theme switch rebuilds).</summary>
    public int SeenVersion = -1;

    /// <summary>Set by <see cref="Sync"/> when the card must be rebuilt (the retraction note changed).</summary>
    public bool RebuildRequested { get; set; }

    // Disclaimer.
    public GuiElementRichtext? Body { get; set; }

    public CairoFont? BodyFont { get; set; }

    public bool BodyBlanked { get; set; }

    public ModDownloadsTextSink? ErrorSink { get; set; }

    public UixLabel? ErrorLabel { get; set; }

    // Install list.
    public ModDownloadsTextSink? TitleSink { get; set; }

    public UixLabel? TitleLabel { get; set; }

    public ModDownloadsTextSink? WarningSink { get; set; }

    /// <summary>The retraction note the current alert shows.</summary>
    public string WarningShown { get; set; } = "";

    public List<ModDownloadsRow> Rows { get; set; } = new();

    /// <summary>Switches to <paramref name="stage"/>: the other stage's elements and forwarding are dropped.</summary>
    public void BeginStage(ModDownloadsStage stage)
    {
        Stage = stage;
        retiredTexts.Clear();
        retiredButtons.Clear();
        build = 0;
        VanillaStatus = new List<(object, GuiElementDynamicText?)>();
        Rows = new List<ModDownloadsRow>();
        Body = null;
        BodyFont = null;
        BodyBlanked = false;
        ErrorSink = null;
        ErrorLabel = null;
        TitleSink = null;
        TitleLabel = null;
        WarningSink = null;
        WarningShown = "";
    }

    /// <summary>A new build of the current stage starts (elements retired from now on belong to it).</summary>
    public void BeginBuild() => build++;

    /// <summary>
    /// Drops the elements retired by builds older than <see cref="UixModDownloadsForwarding.RetiredGenerations"/> (same-stage rebuilds:
    /// theme, window, retraction note), so the forwarding lists stay bounded.
    /// </summary>
    public void PruneRetired()
    {
        int current = build;
        retiredTexts.RemoveAll(r => !UixModDownloadsForwarding.Keep(r.Build, current));
        retiredButtons.RemoveAll(r => !UixModDownloadsForwarding.Keep(r.Build, current));
    }

    /// <summary>A replaced composer's text element under <paramref name="key"/>: later writes to it are forwarded to the current one.</summary>
    public void RetireText(string key, GuiElementDynamicText? element)
    {
        if (element is not null && !(Composer?.GetElement(key) is { } current && ReferenceEquals(current, element)))
        {
            retiredTexts.Add((key, element, element.GetText() ?? "", build));
        }
    }

    /// <summary>A replaced composer's button under <paramref name="key"/>: a later Enabled change is forwarded to the current one.</summary>
    public void RetireButton(string key, GuiElementTextButton? element)
    {
        if (element is not null && !(Composer?.GetElement(key) is { } current && ReferenceEquals(current, element)))
        {
            retiredButtons.Add((key, element, element.Enabled, build));
        }
    }

    /// <summary>
    /// Forwards what vanilla wrote into a replaced composer's elements (a worker thread that read <c>ElementComposer</c> before a swap,
    /// or vanilla's captured join button) to the current composer's elements under the same key.
    /// </summary>
    public void Forward()
    {
        GuiComposer? composer = Composer;
        if (composer is null)
        {
            return;
        }
        for (int i = 0; i < retiredTexts.Count; i++)
        {
            (string key, GuiElementDynamicText element, string seen, int retiredAt) = retiredTexts[i];
            string now = element.GetText() ?? "";
            if (now != seen)
            {
                retiredTexts[i] = (key, element, now, retiredAt);
                (composer.GetElement(key) as GuiElementDynamicText)?.SetNewText(now);
            }
        }
        for (int i = 0; i < retiredButtons.Count; i++)
        {
            (string key, GuiElementTextButton element, bool seen, int retiredAt) = retiredButtons[i];
            bool now = element.Enabled;
            if (now != seen)
            {
                retiredButtons[i] = (key, element, now, retiredAt);
                if (composer.GetElement(key) is GuiElementTextButton current)
                {
                    current.Enabled = now;
                }
            }
        }
    }

    /// <summary>Once per frame before the composer renders: forwarding, then the sinks into the visible labels and bars.</summary>
    public void Sync()
    {
        Forward();
        if (Stage == ModDownloadsStage.Disclaimer)
        {
            SyncDisclaimer();
        }
        else if (Stage == ModDownloadsStage.Install)
        {
            SyncInstall();
        }
    }

    private void SyncDisclaimer()
    {
        if (ErrorSink is null || ErrorLabel is null)
        {
            return;
        }
        string error = ErrorSink.GetText() ?? "";
        if (error != ErrorLabel.Text)
        {
            ErrorLabel.Text = error;
            ErrorLabel.Visible = error.Length > 0;
        }
        // Vanilla blanks the request text when the error appears; its blanking task may have hit a replaced composer's element.
        if (error.Length > 0 && !BodyBlanked && Body is not null)
        {
            BodyBlanked = true;
            Body.SetNewText("", BodyFont ?? CairoFont.WhiteSmallText());
        }
    }

    private void SyncInstall()
    {
        if (TitleSink is not null && TitleLabel is not null)
        {
            string title = TitleSink.GetText() ?? "";
            if (title != TitleLabel.Text)
            {
                TitleLabel.Text = title;
            }
        }
        // The retraction note only changes when "Install Anyways" failed (vanilla shows the ModDB error there): a new alert.
        if (WarningSink is not null && (WarningSink.GetText() ?? "") != WarningShown)
        {
            RebuildRequested = true;
        }
        foreach (ModDownloadsRow row in Rows)
        {
            row.Sync(Texts);
        }
    }
}

/// <summary>One mod row: vanilla's entry, the sink vanilla's <c>StatusEl</c> points at, and the label and bar showing it.</summary>
internal sealed class ModDownloadsRow
{
    private string? seen;

    public ModDownloadsRow(ModDownloadsEntry entry, ModDownloadsTextSink sink, UixLabel status, UixProgress progress)
    {
        Entry = entry;
        Sink = sink;
        Status = status;
        Progress = progress;
    }

    public ModDownloadsEntry Entry { get; }

    public ModDownloadsTextSink Sink { get; }

    public UixLabel Status { get; }

    public UixProgress Progress { get; }

    /// <summary>The row showed download progress (a later unknown text is vanilla's exception message: failed).</summary>
    public bool WasDownloading { get; set; }

    public void Sync(UixModDownloadTexts texts)
    {
        string raw = Sink.GetText() ?? "";
        if (raw == seen)
        {
            return;
        }
        seen = raw;
        UixModDownloadState state = UixModDownloadStatus.Classify(raw, texts, WasDownloading);
        if (state.Phase == UixModDownloadPhase.Downloading)
        {
            WasDownloading = true;
        }
        Status.Text = UixModDownloadStatus.StripVtml(raw);
        Status.Tone = state.Phase switch
        {
            UixModDownloadPhase.Done => UixLabelTone.Default,
            UixModDownloadPhase.Failed => UixLabelTone.Danger,
            _ => UixLabelTone.Muted,
        };
        Progress.Visible = state.ShowsProgress;
        Progress.Tone = state.Tone;
        Progress.Indeterminate = state.Indeterminate;
        Progress.Value = state.Fraction;
    }
}

/// <summary>
/// A <see cref="GuiElementDynamicText"/> vanilla writes into (it reads the element back by key or holds it as <c>StatusEl</c>) that
/// draws nothing and takes no input: a label or bar of ours shows the text (<see cref="ModDownloadsState.Sync"/>). Its tiny bounds keep
/// vanilla's text recompose (it cannot be skipped) cheap.
/// </summary>
internal sealed class ModDownloadsTextSink : GuiElementDynamicText
{
    public ModDownloadsTextSink(ICoreClientAPI capi, string text)
        : base(capi, text ?? "", CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 4, 4))
    {
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
    }

    public override bool IsPositionInside(int posX, int posY) => false;
}

/// <summary>A mod row's <c>card.raised</c> surface at the default draw order (inside the list's clip; cards normally draw at -0.1).</summary>
internal sealed class ModDownloadsRowCard : UixCard
{
    public ModDownloadsRowCard(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, elevation: 0f, raised: true)
    {
    }

    public override double DrawOrder => 0;
}
