using System;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>The minor system dialogs converted by <see cref="SystemDialogPatch"/> (batch 6c, <c>ReplaceSystemDialogs</c>).</summary>
internal enum SystemDialogKind
{
    /// <summary><see cref="GuiDialogFirstlaunchInfo"/> (composer <c>helpdialog</c>).</summary>
    FirstLaunch,

    /// <summary><see cref="GuiDialogStoryGenFailed"/> (composer <c>storygenfailed</c>).</summary>
    StoryGenFailed,

    /// <summary><see cref="GuiDialogConfirmRemapping"/> (composer <c>confirmremapping</c>).</summary>
    ConfirmRemapping,

    /// <summary><see cref="GuiDialogLogViewer"/> (composer <c>dialogviewer</c>, composed in its constructor).</summary>
    LogViewer,

    /// <summary><see cref="HudDisconnected"/> (composer <c>disconnecteddialog</c> in a private field, rendered by hand).</summary>
    Disconnected,
}

/// <summary>Where shared system dialog content is placed (dialog: origin 0, vanilla keys, clipped; showcase: offset, key suffix, no clip).</summary>
internal readonly record struct SystemDialogOrigin(double X, double Y, string Suffix, bool Clip)
{
    public static SystemDialogOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;
}

/// <summary>
/// Composes the BetterUIX versions of the minor system dialogs (batch 6c, <see cref="UixSystemDialogLayout"/>) under the composer
/// names vanilla used: the first launch info, story generation failed, confirm remapping, the startup log viewer and the "host not
/// responding" HUD. Keys vanilla reads back keep a compatible element: <c>switch</c> = vanilla <see cref="GuiElementSwitch"/> (restyled
/// by tier B), <c>countertext</c> / <c>text</c> = vanilla <see cref="GuiElementDynamicText"/>, <c>storygenfailed</c> = vanilla rich text,
/// <c>scrollbar</c> = <see cref="UixScrollbar"/>. Rich text keeps vanilla's VTML rendering with the theme text colour (VTML colours mapped
/// by <see cref="UixVtmlColors"/>). Buttons call the dialogs' own private handlers. The content builders are shared with the showcase.
/// Exceptions propagate to <see cref="SystemDialogPatch"/> (it restores vanilla's composer).
/// </summary>
internal static class UixSystemDialogs
{
    // Vanilla keys.
    public const string ScrollbarKey = "scrollbar";
    public const string StoryTextKey = "storygenfailed";
    public const string SwitchKey = "switch";
    public const string LogTextKey = "text";
    public const string CounterKey = "countertext";

    // Our keys.
    public const string TextKey = "betteruix-text";
    public const string WellKey = "betteruix-well";
    public const string HeadingKey = "betteruix-heading";
    public const string NeverKey = "betteruix-never";
    public const string CloseKey = "betteruix-close";
    public const string SwitchLabelKey = "betteruix-switch-label";
    public const string RemindKey = "betteruix-remind";
    public const string IgnoreKey = "betteruix-ignore";
    public const string ApplyKey = "betteruix-apply";

    /// <summary>Starting height of the probe bounds <see cref="MeasureRich"/> measures with (any positive value: BeforeCalcBounds sets the real one).</summary>
    private const double MeasureProbeHeight = 100;
    public const string MessageKey = "betteruix-message";
    public const string SignalKey = "betteruix-signal";

    /// <summary>The log viewer heading (vanilla hardcodes the English text).</summary>
    public static string LogHeading => UixSettingsPages.L("logviewer-heading", "The following warnings and errors were reported during startup:");

    private static readonly FieldInfo? PlaystyleField = AccessTools.Field(typeof(GuiDialogFirstlaunchInfo), "playstyle");
    private static readonly MethodInfo? LinkMethod = Method(typeof(GuiDialogFirstlaunchInfo), "didClickLink", typeof(LinkTextComponent));
    private static readonly MethodInfo? NeverMethod = Method(typeof(GuiDialogFirstlaunchInfo), "OnCloseAndDontShow");
    private static readonly MethodInfo? FirstCloseMethod = Method(typeof(GuiDialogFirstlaunchInfo), "OnClose");

    private static readonly FieldInfo? BackupField = AccessTools.Field(typeof(GuiDialogConfirmRemapping), "genBackup");
    private static readonly MethodInfo? ToggleBackupMethod = Method(typeof(GuiDialogConfirmRemapping), "onToggleBackup", typeof(bool));
    private static readonly MethodInfo? RemindMethod = Method(typeof(GuiDialogConfirmRemapping), "onRemindMeLater");
    private static readonly MethodInfo? IgnoreMethod = Method(typeof(GuiDialogConfirmRemapping), "onIgnore");
    private static readonly MethodInfo? ApplyMethod = Method(typeof(GuiDialogConfirmRemapping), "onApplyNow");

    private static readonly MethodInfo? LogCloseMethod = Method(typeof(GuiDialogLogViewer), "OnButtonClose");

    private static readonly FieldInfo? DisconnectedField = AccessTools.Field(typeof(HudDisconnected), "disconnectedDialog");

    private static MethodInfo? Method(Type type, string name, params Type[] parameters) => AccessTools.DeclaredMethod(type, name, parameters);

    /// <summary>The first private vanilla member a kind needs that was not found (another game version), or null.</summary>
    public static string? MissingMember(SystemDialogKind kind)
    {
        if (ComposerManagerMissing())
        {
            return "GuiComposer.composerManager";
        }
        (string Name, MemberInfo? Member)[] members = kind switch
        {
            SystemDialogKind.FirstLaunch => new (string, MemberInfo?)[]
            {
                ("GuiDialogFirstlaunchInfo.playstyle", PlaystyleField), ("GuiDialogFirstlaunchInfo.didClickLink", LinkMethod),
                ("GuiDialogFirstlaunchInfo.OnCloseAndDontShow", NeverMethod), ("GuiDialogFirstlaunchInfo.OnClose", FirstCloseMethod),
            },
            SystemDialogKind.StoryGenFailed => Array.Empty<(string, MemberInfo?)>(),
            SystemDialogKind.ConfirmRemapping => new (string, MemberInfo?)[]
            {
                ("GuiDialogConfirmRemapping.genBackup", BackupField), ("GuiDialogConfirmRemapping.onToggleBackup", ToggleBackupMethod),
                ("GuiDialogConfirmRemapping.onRemindMeLater", RemindMethod), ("GuiDialogConfirmRemapping.onIgnore", IgnoreMethod),
                ("GuiDialogConfirmRemapping.onApplyNow", ApplyMethod),
            },
            SystemDialogKind.LogViewer => new (string, MemberInfo?)[] { ("GuiDialogLogViewer.OnButtonClose", LogCloseMethod) },
            SystemDialogKind.Disconnected => new (string, MemberInfo?)[] { ("HudDisconnected.disconnectedDialog", DisconnectedField) },
            _ => new (string, MemberInfo?)[] { ("unknown dialog kind", null) },
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    private static bool ComposerManagerMissing() => AccessTools.Field(typeof(GuiComposer), "composerManager") is null;

    /// <summary>The HUD's composer (vanilla renders it by hand from this field).</summary>
    public static GuiComposer? DisconnectedComposer(HudDisconnected hud) => DisconnectedField!.GetValue(hud) as GuiComposer;

    public static void SetDisconnectedComposer(HudDisconnected hud, GuiComposer composer) => DisconnectedField!.SetValue(hud, composer);

    // ---------- builds (create and compose; the patch installs) ----------

    /// <summary>Builds the composer of <paramref name="kind"/> under <paramref name="current"/>'s name at <paramref name="placement"/>.</summary>
    public static GuiComposer Build(SystemDialogKind kind, GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, string? logText,
        Action<Exception> log) => kind switch
    {
        SystemDialogKind.FirstLaunch => BuildFirstLaunch((GuiDialogFirstlaunchInfo)dialog, capi, current, placement, log),
        SystemDialogKind.StoryGenFailed => BuildStoryGenFailed((GuiDialogStoryGenFailed)dialog, capi, current, placement, log),
        SystemDialogKind.ConfirmRemapping => BuildConfirmRemapping((GuiDialogConfirmRemapping)dialog, capi, current, placement, log),
        SystemDialogKind.LogViewer => BuildLogViewer((GuiDialogLogViewer)dialog, capi, current, placement, logText ?? "", log),
        SystemDialogKind.Disconnected => BuildDisconnected(capi, current, placement, log),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static GuiComposer BuildFirstLaunch(GuiDialogFirstlaunchInfo dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        bool creative = PlaystyleField!.GetValue(dialog) as string == "creativebuilding";
        RichTextComponentBase[] text = FirstLaunchText(capi, creative, UixMachineDialogs.Bind<Action<LinkTextComponent>>(dialog, LinkMethod!), theme);
        UixFirstLaunchGeometry g = FirstLaunchGeometry(capi, text, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, null, () => dialog.TryClose(), log);
        AddFirstLaunchContent(composer, g, SystemDialogOrigin.Dialog, text, UixMachineDialogs.Bind<ActionConsumable>(dialog, NeverMethod!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, FirstCloseMethod!));
        return composer.Compose();
    }

    /// <summary>The intro (vanilla <c>start-survivalintro</c> / <c>start-creativeintro</c>, line height 1.15) in the theme text colour.</summary>
    public static RichTextComponentBase[] FirstLaunchText(ICoreClientAPI capi, bool creative, Action<LinkTextComponent>? onLink, UixTheme theme)
    {
        RichTextComponentBase[] text = VtmlUtil.Richtextify(capi, Lang.Get(creative ? "start-creativeintro" : "start-survivalintro"), RichFont(theme, 1.15), onLink);
        Recolour(text, theme);
        return text;
    }

    public static UixFirstLaunchGeometry FirstLaunchGeometry(ICoreClientAPI capi, RichTextComponentBase[] text, UixTheme theme)
        => UixSystemDialogLayout.FirstLaunch(MeasureRich(capi, text, UixSystemDialogLayout.FirstLaunchTextWidth), ControlHeight(theme),
            ButtonWidth(Lang.Get("button-close-noshow"), theme), ButtonWidth(Lang.Get("button-close"), theme));

    private static GuiComposer BuildStoryGenFailed(GuiDialogStoryGenFailed dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixStoryGenFailedGeometry g = UixSystemDialogLayout.StoryGenFailed();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height,
            Lang.Get("Automatic Story Location Generation Failed"), () => dialog.TryClose(), log);
        GuiElementRichtext text = AddStoryGenFailedContent(composer, capi, g, SystemDialogOrigin.Dialog, StoryText(dialog.storyGenFailed?.MissingStructures),
            theme);
        composer.Compose();
        composer.GetScrollbar(ScrollbarKey).SetHeights(g.Text.Height, (float)text.Bounds.fixedHeight);
        return composer;
    }

    /// <summary>Vanilla's text: <c>storygenfailed-text</c>, the missing structure codes, two breaks.</summary>
    public static string StoryText(System.Collections.Generic.IEnumerable<string>? missing)
        => Lang.Get("storygenfailed-text") + "\n" + (missing is null ? "" : string.Join(",", missing)) + "<br><br>";

    private static GuiComposer BuildConfirmRemapping(GuiDialogConfirmRemapping dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        RichTextComponentBase[] text = RemapText(capi, theme);
        UixConfirmRemappingGeometry g = ConfirmRemappingGeometry(capi, text, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Upgrade required"),
            () => dialog.TryClose(), log);
        AddConfirmRemappingContent(composer, g, SystemDialogOrigin.Dialog, text, UixMachineDialogs.Bind<Action<bool>>(dialog, ToggleBackupMethod!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, RemindMethod!), UixMachineDialogs.Bind<ActionConsumable>(dialog, IgnoreMethod!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, ApplyMethod!));
        composer.Compose();
        // As vanilla after its compose.
        composer.GetSwitch(SwitchKey).On = (bool)BackupField!.GetValue(dialog)!;
        return composer;
    }

    public static RichTextComponentBase[] RemapText(ICoreClientAPI capi, UixTheme theme)
    {
        RichTextComponentBase[] text = VtmlUtil.Richtextify(capi, Lang.Get("requireremapping-text"), RichFont(theme, 1.0), null);
        Recolour(text, theme);
        return text;
    }

    public static UixConfirmRemappingGeometry ConfirmRemappingGeometry(ICoreClientAPI capi, RichTextComponentBase[] text, UixTheme theme)
    {
        float labelWidth = UixSystemDialogLayout.RemapTextWidth - UixSystemDialogLayout.SwitchSize - UixSystemDialogLayout.SwitchLabelGap;
        float label = (float)Math.Ceiling(UixLabel.Measure(Lang.Get("remapper-backup"), UixTextSize.Sm, null, labelWidth, theme).Height);
        return UixSystemDialogLayout.ConfirmRemapping(MeasureRich(capi, text, UixSystemDialogLayout.RemapTextWidth), label, ControlHeight(theme),
            ButtonWidth(Lang.Get("Remind me later"), theme), ButtonWidth(Lang.Get("No, Ignore"), theme), ButtonWidth(Lang.Get("Ok, Apply now"), theme));
    }

    private static GuiComposer BuildLogViewer(GuiDialogLogViewer dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement, string logText,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        UixLogViewerGeometry g = LogViewerGeometry(theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle ?? "",
            () => dialog.TryClose(), log);
        GuiElementDynamicText text = AddLogViewerContent(composer, g, SystemDialogOrigin.Dialog, theme, UixMachineDialogs.Bind<ActionConsumable>(dialog, LogCloseMethod!));
        composer.Compose();
        text.SetNewText(logText, autoHeight: true);
        composer.GetScrollbar(ScrollbarKey).SetHeights(g.Text.Height, (float)text.Bounds.fixedHeight);
        return composer;
    }

    public static UixLogViewerGeometry LogViewerGeometry(UixTheme theme, float maxWidth = float.PositiveInfinity)
        => UixSystemDialogLayout.LogViewerFitted((float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme)), ControlHeight(theme),
            ButtonWidth(Lang.Get("general-close"), theme), maxWidth);

    private static GuiComposer BuildDisconnected(ICoreClientAPI capi, GuiComposer current, ElementBounds placement, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        string message = DisconnectedMessage(ScreenManager.Platform?.IsServerRunning == true);
        UixDisconnectedGeometry g = DisconnectedGeometry(message, theme);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, null, () => { }, log);
        AddDisconnectedContent(composer, g, SystemDialogOrigin.Dialog, message, theme);
        return composer.Compose();
    }

    /// <summary>Vanilla's message (the integrated server running = "Server overloaded or crashed").</summary>
    public static string DisconnectedMessage(bool serverRunning)
        => Lang.Get("Host not responding. Possible causes: {0}", Lang.Get(serverRunning ? "Server overloaded or crashed" : "Bad connection or server overloaded/crashed"));

    public static UixDisconnectedGeometry DisconnectedGeometry(string message, UixTheme theme)
        => UixSystemDialogLayout.Disconnected(
            (float)Math.Ceiling(UixLabel.Measure(message, UixTextSize.Sm, null, UixSystemDialogLayout.DisconnectedTextWidth, theme).Height),
            (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Medium, theme)));

    // ---------- shared content (dialogs and showcase) ----------

    /// <summary>First launch info: the intro rich text and Close &amp; never show again (ghost, left) / Close (primary, right).</summary>
    internal static void AddFirstLaunchContent(GuiComposer composer, UixFirstLaunchGeometry g, SystemDialogOrigin o, RichTextComponentBase[] text,
        ActionConsumable? onNever, ActionConsumable? onClose)
    {
        composer.AddRichtext(text, o.Bounds(g.Text), o.Key(TextKey));
        composer.AddUixButton(Lang.Get("button-close-noshow"), onNever, o.Bounds(g.Never), UixButtonVariant.Ghost, key: o.Key(NeverKey));
        composer.AddUixButton(Lang.Get("button-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Primary, key: o.Key(CloseKey));
    }

    /// <summary>Story generation failed: the text well, the rich text (key <c>storygenfailed</c>) scrolled by <c>scrollbar</c>. Returns the text.</summary>
    internal static GuiElementRichtext AddStoryGenFailedContent(GuiComposer composer, ICoreClientAPI capi, UixStoryGenFailedGeometry g, SystemDialogOrigin o,
        string vtml, UixTheme theme)
    {
        composer.AddUixPanel(o.Bounds(g.Well), key: o.Key(WellKey));
        RichTextComponentBase[] components = VtmlUtil.Richtextify(capi, vtml, RichFont(theme, 1.0), null);
        Recolour(components, theme);
        var text = new GuiElementRichtext(capi, components, o.Bounds(g.Text));
        AddScrolled(composer, text, o, o.Key(StoryTextKey));
        composer.AddUixScrollbar(value => Scroll(text, value), o.Bounds(g.Scrollbar), o.Key(ScrollbarKey));
        return text;
    }

    /// <summary>Confirm remapping: the question, the backup switch (vanilla element, key <c>switch</c>) with its label, the three buttons.</summary>
    internal static void AddConfirmRemappingContent(GuiComposer composer, UixConfirmRemappingGeometry g, SystemDialogOrigin o, RichTextComponentBase[] text,
        Action<bool> onToggle, ActionConsumable? onRemind, ActionConsumable? onIgnore, ActionConsumable? onApply)
    {
        composer.AddRichtext(text, o.Bounds(g.Text), o.Key(TextKey));
        composer.AddSwitch(onToggle, o.Bounds(g.Switch), o.Key(SwitchKey), UixSystemDialogLayout.SwitchSize);
        composer.AddUixLabel(Lang.Get("remapper-backup"), o.Bounds(g.SwitchLabel), UixTextSize.Sm, key: o.Key(SwitchLabelKey));
        composer.AddUixButton(Lang.Get("Remind me later"), onRemind, o.Bounds(g.Remind), UixButtonVariant.Ghost, key: o.Key(RemindKey));
        composer.AddUixButton(Lang.Get("No, Ignore"), onIgnore, o.Bounds(g.Ignore), UixButtonVariant.Outline, key: o.Key(IgnoreKey));
        composer.AddUixButton(Lang.Get("Ok, Apply now"), onApply, o.Bounds(g.Apply), UixButtonVariant.Primary, key: o.Key(ApplyKey));
    }

    /// <summary>Log viewer: heading, the log well with the dynamic text (key <c>text</c>) scrolled by <c>scrollbar</c>, Close. Returns the text.</summary>
    internal static GuiElementDynamicText AddLogViewerContent(GuiComposer composer, UixLogViewerGeometry g, SystemDialogOrigin o, UixTheme theme,
        ActionConsumable? onClose, string initialText = "")
    {
        composer.AddUixLabel(LogHeading, o.Bounds(g.Heading), UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(HeadingKey));
        composer.AddUixPanel(o.Bounds(g.Well), key: o.Key(WellKey));
        var text = new GuiElementDynamicText(composer.Api, initialText, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text), o.Bounds(g.Text));
        AddScrolled(composer, text, o, o.Key(LogTextKey));
        composer.AddUixScrollbar(value => Scroll(text, value), o.Bounds(g.Scrollbar), o.Key(ScrollbarKey));
        composer.AddUixButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Primary, key: o.Key(CloseKey));
        return text;
    }

    /// <summary>
    /// "Host not responding": the message, the connection glyph (danger bars) and the seconds counter (vanilla dynamic text
    /// <c>countertext</c>, the <c>label</c> text colour: CO-03).
    /// </summary>
    internal static void AddDisconnectedContent(GuiComposer composer, UixDisconnectedGeometry g, SystemDialogOrigin o, string message, UixTheme theme,
        string counter = "")
    {
        composer.AddUixLabel(message, o.Bounds(g.Text), UixTextSize.Sm, key: o.Key(MessageKey));
        composer.AddStaticCustomDraw(o.Bounds(g.Signal), (ctx, _, bounds) => DrawSignal(ctx, bounds, theme));
        // CO-03 (STYLE-GUIDE 4.3, D20): no danger text at sm on the panel (3.12:1 on Ash & Blood); the counter is plain text (the
        // registered label class) and the connection glyph beside it carries the danger tone.
        UixVisual counterLook = UixStyleRegistry.Resolve(UixFormStyles.LabelClass, theme).Normal;
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, UixFontWeight.Medium,
                counterLook.TextColor.MultiplyAlpha(Math.Clamp(counterLook.Opacity, 0f, 1f)))
            .WithOrientation(EnumTextOrientation.Center);
        composer.AddDynamicText(counter, font, o.Bounds(g.Counter), o.Key(CounterKey));
    }

    /// <summary>The connection glyph: rising bars, the first <see cref="UixSystemDialogLayout.SignalLitBars"/> in the danger tone.</summary>
    private static void DrawSignal(Context ctx, ElementBounds bounds, UixTheme theme)
    {
        UixRect[] bars = UixSystemDialogLayout.SignalBars(new UixRect((float)bounds.drawX, (float)bounds.drawY, (float)bounds.InnerWidth, (float)bounds.InnerHeight));
        double radius = UixPixel.SafeScale(RuntimeEnv.GUIScale); // 1 unit corner radius (a radius, not a line: R3 does not apply)
        for (int i = 0; i < bars.Length; i++)
        {
            // system.signal / system.signal.lit (CL-03).
            UixColor color = UixWindowPartStyles.ColorOf(i < UixSystemDialogLayout.SignalLitBars ? UixWindowPartStyles.SignalLitClass : UixWindowPartStyles.SignalClass, theme);
            UixRect bar = UixPixel.Snap(bars[i]);
            ctx.NewPath();
            UixCairo.RoundedRect(ctx, bar.X, bar.Y, bar.Width, bar.Height, radius);
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Fill();
        }
    }

    // ---------- helpers ----------

    /// <summary>Adds a scrolling text inside a clip that takes its place (it scrolls by its fixedY); no clip in the showcase.</summary>
    private static void AddScrolled(GuiComposer composer, GuiElement text, SystemDialogOrigin o, string key)
    {
        if (o.Clip)
        {
            composer.BeginClip(text.Bounds.ForkBoundingParent());
            composer.AddInteractiveElement(text, key);
            composer.EndClip();
        }
        else
        {
            composer.AddInteractiveElement(text, key);
        }
    }

    private static void Scroll(GuiElement text, float value)
    {
        text.Bounds.fixedY = -value;
        text.Bounds.CalcWorldBounds();
    }

    /// <summary>Vanilla's rich text font (small text) in the theme text colour.</summary>
    public static CairoFont RichFont(UixTheme theme, double lineHeight)
    {
        CairoFont font = CairoFont.WhiteSmallText().WithLineHeightMultiplier(lineHeight);
        font.Color = theme.Colors.Text.ToDoubles();
        return font;
    }

    private static void Recolour(RichTextComponentBase[] components, UixTheme theme) => UixNpcDialogue.RecolourComponents(components, theme);

    /// <summary>Unscaled height of rich text components wrapped at <paramref name="width"/> (vanilla's own measuring: BeforeCalcBounds).</summary>
    public static float MeasureRich(ICoreClientAPI capi, RichTextComponentBase[] components, float width)
    {
        ElementBounds bounds = ElementBounds.Fixed(0, 0, width, MeasureProbeHeight);
        bounds.ParentBounds = ElementBounds.Empty;
        var probe = new GuiElementRichtext(capi, components, bounds);
        probe.BeforeCalcBounds();
        return (float)Math.Ceiling(bounds.fixedY + bounds.fixedHeight);
    }

    public static float ControlHeight(UixTheme theme) => UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;

    public static float ButtonWidth(string text, UixTheme theme) => UixSystemDialogLayout.ButtonWidth(UixButton.MeasureWidth(text, null, UixButtonSize.Md, theme));
}
