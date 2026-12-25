using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// BetterMods' license, install queue, log and progress windows on the main menu, painted with BetterUIX elements (approved renders:
/// <c>docs/concepts/bettermods-windows</c>). Each window has its own key (<see cref="UixVanillaUiConfig.RestyleBetterModsLicense"/>,
/// <see cref="UixVanillaUiConfig.RestyleBetterModsInstallQueue"/>, <see cref="UixVanillaUiConfig.RestyleBetterModsLog"/>,
/// <see cref="UixVanillaUiConfig.RestyleBetterModsProgress"/>) and is part of the Mods screen restyle.
/// <para>
/// PAINT ONLY. All four compose in a private <c>Compose()</c> (first show, page turns, window resizes, queue changes), which is POSTFIXED:
/// BetterMods has then set which buttons are enabled, the scroll area and the scroll position. The postfix marks the elements for the
/// shared draws of <see cref="ModsScreenPatch"/>, sets the theme's text colours, adds the header (icon, line, close X = the window's own
/// <see cref="GuiScreen.OnBackPressed"/>) and composes the same composer once more. It never sets the scroll area again: that would move
/// the list. BetterMods' license view is never asked to build itself, because that counts a text as opened.
/// </para>
/// <para>
/// A window BetterMods does not have (older versions) is skipped silently. A window that is there but does not look as expected stays
/// as BetterMods draws it (logged once), either for good (a member is missing) or for the session (its elements are not where expected).
/// The queue's cards draw themselves; BetterUIX bakes their picture instead of BetterMods (<see cref="CardPrefix"/>).
/// </para>
/// </summary>
internal static class BetterModsWindows
{
    public const string CardPart = "install queue cards restyle";
    private const string LineKey = "betteruix-bettermods-headerline";

    /// <summary>
    /// One window. <paramref name="Transient"/>: the window under it shows through when something opens on top. <paramref name="Cards"/>: it
    /// has the cards of <see cref="CardPrefix"/>.
    /// </summary>
    private sealed record Spec(string Name, string ComposerName, IReadOnlyDictionary<string, UixButtonVariant> Buttons, bool SmallButtons,
        UixIcon? HeaderIcon, bool Transient, string? BodyKey = null, string? StatusKey = null, string? AcceptKey = null, bool Cards = false)
    {
        public string Part => PartOf(Name);
    }

    private const string QueueName = "install queue";
    private static readonly string QueuePart = PartOf(QueueName);

    private static string PartOf(string window) => window + " restyle";

    private static readonly Dictionary<Type, Spec> Specs = new();
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static CardFields? card;

    /// <summary>What the picture of a card was baked for. A card never changes; BetterMods makes new ones.</summary>
    private sealed record CardBake(int Width, int Height, double Scale, int Theme);

    private static readonly ConditionalWeakTable<object, CardBake> CardBakes = new();
    private static readonly UixBypassedHookLog CardHooks = new();
    private static MethodInfo? cardCompose;

    /// <summary>Other mods' patches on what <see cref="CardPrefix"/> skips are looked for once per activation.</summary>
    private static bool cardHooksChecked;

    /// <summary>What the queue card draws, read from its private fields.</summary>
    private sealed record CardFields(AccessTools.FieldRef<object, string> Title, AccessTools.FieldRef<object, string> Subline,
        AccessTools.FieldRef<object, string> Status, AccessTools.FieldRef<object, bool> StatusIsError, AccessTools.FieldRef<object, bool> HasCheckbox,
        AccessTools.FieldRef<object, bool> IsChecked, AccessTools.FieldRef<object, bool> Dimmed, AccessTools.FieldRef<object, LoadedTexture> Texture);

    /// <summary>Patches the windows whose key is on and that this BetterMods has. Never throws; each window cleans up after itself.</summary>
    public static void Apply(Harmony harmony, ILogger logger, List<MethodBase> patched)
    {
        Reset();
        UixVanillaUiConfig config = MainMenuHost.Config;
        try
        {
            staticElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
            interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] BetterMods windows: GuiComposer does not look as expected; they keep BetterMods' look: {0}", ex.Message);
            return;
        }

        if (config.RestyleBetterModsLicense)
        {
            BetterModsPatcher.Apply(harmony, logger, patched, "license window", UixBetterModsPopupContract.LicenseScreen,
                UixBetterModsPopupContract.LicenseMembers, p =>
                {
                    Type view = p.Type(UixBetterModsPopupContract.LicenseView);
                    string accept = BetterModsPatcher.Constant(view, "AcceptKey");
                    Add(p, new Spec("license window", UixBetterModsText.LicenseComposer, Buttons((accept, UixButtonVariant.Primary)), true,
                        UixIcon.File, true, BodyKey: BetterModsPatcher.Constant(view, "BodyKey"), AcceptKey: accept));
                });
        }
        if (config.RestyleBetterModsInstallQueue)
        {
            BetterModsPatcher.Apply(harmony, logger, patched, QueueName, UixBetterModsPopupContract.QueueScreen,
                UixBetterModsPopupContract.QueueMembers, p =>
                {
                    Type cardType = p.Type(UixBetterModsPopupContract.QueueCard);
                    card = new CardFields(AccessTools.FieldRefAccess<string>(cardType, "title"), AccessTools.FieldRefAccess<string>(cardType, "subline"),
                        AccessTools.FieldRefAccess<string>(cardType, "status"), AccessTools.FieldRefAccess<bool>(cardType, "statusIsError"),
                        AccessTools.FieldRefAccess<bool>(cardType, "hasCheckbox"), AccessTools.FieldRefAccess<bool>(cardType, "isChecked"),
                        AccessTools.FieldRefAccess<bool>(cardType, "dimmed"), AccessTools.FieldRefAccess<LoadedTexture>(cardType, "cardTexture"));
                    cardCompose = p.Method(cardType, nameof(GuiElement.ComposeElements), typeof(Context), typeof(ImageSurface));
                    p.LastPrefix(cardCompose, typeof(BetterModsWindows), nameof(CardPrefix));
                    Add(p, new Spec(QueueName, UixBetterModsText.QueueComposer, Buttons((p.Constant("BackButtonKey"), UixButtonVariant.Outline),
                        (p.Constant("ClearButtonKey"), UixButtonVariant.Outline), (p.Constant("InstallButtonKey"), UixButtonVariant.Primary)), false,
                        UixIcon.Download, false, StatusKey: p.Constant("StatusKey"), Cards: true));
                });
        }
        if (config.RestyleBetterModsLog)
        {
            BetterModsPatcher.Apply(harmony, logger, patched, "log window", UixBetterModsPopupContract.LogScreen,
                UixBetterModsPopupContract.LogMembers, p =>
                {
                    p.Postfix(p.Method(p.Main, "SetStatus", typeof(string), typeof(bool)), typeof(BetterModsWindows), nameof(LogStatusPostfix));
                    Add(p, new Spec("log window", UixBetterModsText.LogComposer, Buttons((p.Constant("CloseButtonKey"), UixButtonVariant.Outline),
                        (p.Constant("OpenFileButtonKey"), UixButtonVariant.Outline), (p.Constant("CopyButtonKey"), UixButtonVariant.Primary)), false,
                        UixIcon.List, true, BodyKey: p.Constant("BodyKey"), StatusKey: p.Constant("StatusKey")));
                });
        }
        if (config.RestyleBetterModsProgress)
        {
            BetterModsPatcher.Apply(harmony, logger, patched, "progress window", UixBetterModsPopupContract.ProgressScreen,
                UixBetterModsPopupContract.ProgressMembers,
                p => Add(p, new Spec("progress window", UixBetterModsText.ProgressComposer, Buttons(), true, null, true, StatusKey: p.Constant("StatusKey"))));
        }
        if (Specs.Count > 0)
        {
            logger.Notification("[BetterUIX] BetterMods windows restyled: {0}.", string.Join(", ", Specs.Values.Select(s => s.Name)));
        }
    }

    private static void Add(BetterModsPatcher p, Spec spec)
    {
        p.Postfix(p.Method(p.Main, "Compose"), typeof(BetterModsWindows), nameof(ComposePostfix));
        Specs[p.Main] = spec;
    }

    private static Dictionary<string, UixButtonVariant> Buttons(params (string Key, UixButtonVariant Variant)[] buttons)
        => buttons.ToDictionary(b => b.Key, b => b.Variant, StringComparer.Ordinal);

    /// <summary>Forgets the windows (patches removed / re-applied).</summary>
    public static void Reset()
    {
        Specs.Clear();
        card = null;
        cardCompose = null;
        cardHooksChecked = false;
        CardBakes.Clear();
        CardHooks.Reset();
    }

    /// <summary>Whether <paramref name="screen"/> is one of these windows and is painted (the frozen parent then shows under it).</summary>
    public static bool Covers(Type screen) => Specs.TryGetValue(screen, out Spec? spec) && ModsScreenState.Active(spec.Part);

    /// <summary>Whether something opened over <paramref name="screen"/> shows the window below it instead.</summary>
    public static bool IsTransient(Type screen) => Specs.TryGetValue(screen, out Spec? spec) && spec.Transient;

    // ---------- compose ----------

    /// <summary>After BetterMods composed one of its windows.</summary>
    public static void ComposePostfix(GuiScreen __instance)
    {
        if (__instance is null || !Specs.TryGetValue(__instance.GetType(), out Spec? spec) || !ModsScreenState.Active(spec.Part)
            || __instance.ElementComposer is not { Composed: true } composer)
        {
            return;
        }
        var undo = new ComposerUndo();
        try
        {
            if (Unexpected(composer, spec) is { } reason)
            {
                ModsScreenState.Fail(spec.Part, new InvalidOperationException(reason));
                if (spec.Cards)
                {
                    TakeBack(composer, spec, undo); // the cards were baked before the window was checked
                }
                return;
            }
            Decorate(__instance, composer, spec, undo);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(spec.Part, ex);
            TakeBack(composer, spec, undo);
        }
    }

    /// <summary>The part is off: takes back what was changed and composes the window as BetterMods made it.</summary>
    private static void TakeBack(GuiComposer composer, Spec spec, ComposerUndo undo)
    {
        Exception? failure = undo.Run();
        try
        {
            Recompose(composer);
        }
        catch (Exception ex)
        {
            failure ??= ex;
        }
        if (failure is not null)
        {
            ModsScreenState.Logger.Warning("[BetterUIX] BetterMods {0}: recomposing after the failure failed: {1}", spec.Name, failure.Message);
        }
    }

    private static void Recompose(GuiComposer composer)
    {
        composer.Composed = false;
        composer.Bounds.MarkDirtyRecursive();
        composer.Bounds.CalcWorldBounds();
        composer.Compose(focusFirstElement: false);
    }

    /// <summary>What is not where BetterUIX expects it (only the cards are painted yet), or null when the window looks right.</summary>
    private static string? Unexpected(GuiComposer composer, Spec spec)
    {
        if (!string.Equals(composer.DialogName, spec.ComposerName, StringComparison.Ordinal))
        {
            return $"its composer is '{composer.DialogName}', expected '{spec.ComposerName}'";
        }
        Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
        if (Title(composer) is not { Bounds.ParentBounds: not null })
        {
            return "it has no title";
        }
        if (spec.Buttons.Keys.FirstOrDefault(k => composer.GetElement(k)?.GetType() != typeof(GuiElementTextButton)) is { } button)
        {
            return $"it has no button '{button}'";
        }
        if (spec.BodyKey is { } body && composer.GetElement(body) is not GuiElementRichtext)
        {
            return $"it has no text '{body}'";
        }
        if (spec.StatusKey is { } status && composer.GetElement(status) is not GuiElementTextBase)
        {
            return $"it has no status line '{status}'";
        }
        return spec.AcceptKey is { } accept && !UixBetterModsButtons.IsLicense(BetterModsPatcher.ButtonPlaces(interactive), accept)
            ? "its buttons are not arranged as expected" : null;
    }

    /// <summary>The title: BetterMods' bold text at the very top.</summary>
    private static GuiElementStaticText? Title(GuiComposer composer)
        => staticElements!(composer).Values.FirstOrDefault(e => e.GetType() == typeof(GuiElementStaticText) && e.Bounds.fixedY == 0
            && ((GuiElementStaticText)e).Font?.FontWeight == FontWeight.Bold) as GuiElementStaticText;

    private static void Decorate(GuiScreen screen, GuiComposer composer, Spec spec, ComposerUndo undo)
    {
        ModsScreenPatch.TryEnsureShared();
        UixTheme theme = MainMenuUi.Theme;
        GuiElementStaticText title = Title(composer)!;
        GuiElement? status = spec.StatusKey is null ? null : composer.GetElement(spec.StatusKey);
        GuiElement? body = spec.BodyKey is null ? null : composer.GetElement(spec.BodyKey);

        foreach (GuiElement element in staticElements!(composer).Values)
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementDialogBackground))
            {
                undo.Mark(element);
            }
            else if (type == typeof(GuiElementInset))
            {
                undo.MarkStyled(element, UixBetterModsStyles.BodyClass);
            }
            else if (type == typeof(GuiElementStaticText) && !ReferenceEquals(element, title))
            {
                var text = (GuiElementStaticText)element;
                undo.SetFont(text, ReferenceEquals(element, status) ? StatusFont(text.Font, theme)
                    : text.Font.Clone().WithColor(theme.Colors.TextMuted.ToDoubles()));
            }
        }
        foreach ((string key, GuiElement element) in interactiveElements!(composer))
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementTextButton))
            {
                UixButtonVariant variant = spec.Buttons.GetValueOrDefault(key, UixButtonVariant.Outline);
                undo.MarkStyled(element, UixButtonStyles.ClassName(variant), spec.SmallButtons ? theme.Typography.Sizes.Sm : theme.Typography.Sizes.Base,
                    ElementLookOptions.DisabledLook);
            }
            else if (type == typeof(GuiElementScrollbar))
            {
                undo.Mark(element);
            }
            else if (type == typeof(GuiElementRichtext))
            {
                Recolour((GuiElementRichtext)element, theme, notice: !ReferenceEquals(element, body), undo);
            }
            else if (element is GuiElementDynamicText text && ReferenceEquals(element, status))
            {
                // The progress window's only text is its message; the log's is a status line.
                undo.SetFont(text, spec.BodyKey is null ? text.Font.Clone().WithColor(theme.Colors.Text.ToDoubles()) : StatusFont(text.Font, theme));
            }
        }

        composer.Composed = false;
        Header(screen, composer, spec, title, theme, undo);
        Recompose(composer);
    }

    /// <summary>The title in the heading font, centred in its row; icon, line and close X as in the config editor.</summary>
    private static void Header(GuiScreen screen, GuiComposer composer, Spec spec, GuiElementStaticText title, UixTheme theme,
        ComposerUndo undo)
    {
        ElementBounds row = title.Bounds.ParentBounds;
        double width = row.fixedWidth;
        double height = title.Bounds.fixedHeight;
        bool header = spec.HeaderIcon is not null;
        double scale = ModsPaint.Scale;
        (string text, double offsetX, double offsetY) = (title.Text, title.offsetX, title.offsetY);
        undo.Add(() => (title.Text, title.offsetX, title.offsetY) = (text, offsetX, offsetY));
        undo.SetFont(title, ModsPaint.Font(theme, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight, theme.Colors.Text));
        // BetterMods made its title fit its own font; the heading font is wider, and the X needs room.
        title.Text = ModsPaint.Elide(title.Text, title.Font, UixBetterModsWindowLayout.TitleTextWidth(width, header, header) * scale);
        title.offsetY = UixBetterModsWindowLayout.CentreOffset(height * scale, title.Font.GetFontExtents().Height);
        if (!header || composer.GetElement(LineKey) is not null)
        {
            return;
        }
        title.offsetX = GuiElement.scaled(UixBetterModsPopupLayout.TitleIconSize + UixBetterModsPopupLayout.TitleIconGap);
        ElementBounds line = ElementBounds.Fixed(0, title.Bounds.fixedY, width, height);
        AddToRow(composer, new BetterModsTitleIcon(composer.Api, line, null,
            UixStyleRegistry.Resolve(UixBetterModsStyles.HeaderClass, theme).Normal.BorderColor, title), LineKey, row, undo);
        ElementBounds icon = ElementBounds.Fixed(0, title.Bounds.fixedY, UixBetterModsPopupLayout.TitleIconSize, height);
        AddToRow(composer, new BetterModsTitleIcon(composer.Api, icon, spec.HeaderIcon,
            UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Info), title), BetterModsPopups.HeaderIconKey, row, undo);
        ElementBounds close = ElementBounds.Fixed(UixBetterModsWindowLayout.CloseX(width), UixBetterModsWindowLayout.CloseTop,
            UixBetterModsWindowLayout.CloseSize, UixBetterModsWindowLayout.CloseSize);
        AddToRow(composer, new BetterModsCloseButton(composer.Api, close, screen), BetterModsPopups.CloseKey, row, undo);
    }

    /// <summary>
    /// Adds an element of BetterUIX's to the title row (the close X takes input). The composer files new bounds under itself; they belong
    /// into the window's content box.
    /// </summary>
    private static void AddToRow(GuiComposer composer, GuiElement element, string key, ElementBounds row, ComposerUndo undo)
    {
        ElementBounds bounds = element.Bounds;
        undo.Add(() =>
        {
            staticElements!(composer).Remove(key);
            interactiveElements!(composer).Remove(key);
            composer.Bounds.ChildBounds.Remove(bounds);
            row.ChildBounds.Remove(bounds);
            element.Dispose();
        });
        if (element is BetterModsCloseButton)
        {
            composer.AddInteractiveElement(element, key);
        }
        else
        {
            composer.AddStaticElement(element, key);
        }
        composer.Bounds.ChildBounds.Remove(bounds);
        bounds.ParentBounds = null;
        row.WithChild(bounds);
    }

    /// <summary>A status line: the lighter red for BetterMods' error colour, else <c>bettermods.status</c>.</summary>
    private static CairoFont StatusFont(CairoFont font, UixTheme theme)
    {
        UixColor color = BetterModsPopups.Same(font.Color, GuiStyle.ErrorTextColor) ? UixBetterModsStyles.ErrorText(theme)
            : UixStyleRegistry.Resolve(UixBetterModsStyles.StatusClass, theme).Normal.TextColor;
        return font.Clone().WithColor(color.ToDoubles());
    }

    /// <summary>
    /// The game's default text colour becomes the theme's, links <c>bettermods.link</c>, and with <paramref name="notice"/> the game's
    /// warning colour the theme's. Every other colour stays: the log marks its lines with them.
    /// </summary>
    private static void Recolour(GuiElementRichtext richtext, UixTheme theme, bool notice, ComposerUndo undo)
    {
        foreach (RichTextComponentBase component in richtext.Components ?? Array.Empty<RichTextComponentBase>())
        {
            if (component is not RichTextComponent { Font: { Color: { Length: >= 4 } c } font } text)
            {
                continue;
            }
            UixColor? color = component is LinkTextComponent ? UixStyleRegistry.Resolve(UixBetterModsStyles.LinkClass, theme).Normal.TextColor
                : BetterModsPopups.Same(c, GuiStyle.DialogDefaultTextColor) ? theme.Colors.Text
                : notice && BetterModsPopups.Same(c, GuiStyle.WarningTextColor) ? UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning)
                : null;
            if (color is { } target)
            {
                undo.SetFont(text, font.Clone().WithColor(target.MultiplyAlpha((float)c[3]).ToDoubles()));
            }
        }
    }

    // ---------- log: status line ----------

    /// <summary>BetterMods gives the status line a new font with every message.</summary>
    public static void LogStatusPostfix(GuiScreen __instance)
    {
        if (__instance is null || !Specs.TryGetValue(__instance.GetType(), out Spec? spec) || !ModsScreenState.Active(spec.Part)
            || spec.StatusKey is not { } key || __instance.ElementComposer?.GetElement(key) is not GuiElementDynamicText status || status.Font is null)
        {
            return;
        }
        try
        {
            status.Font = StatusFont(status.Font, MainMenuUi.Theme);
            status.RecomposeText();
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(spec.Part, ex);
        }
    }

    // ---------- install queue: cards ----------

    /// <summary>
    /// A card's picture in the theme's looks instead of BetterMods' (which only bakes this picture there), in the same texture and size,
    /// once per card: every refresh composes the window twice, and nothing on a card changes in between. When BetterUIX does not or cannot
    /// paint it, BetterMods bakes its own. The logo is not in the picture; BetterMods draws it over the card every frame.
    /// </summary>
    public static bool CardPrefix(GuiElement __instance, ICoreClientAPI ___api)
    {
        if (card is not { } fields || !ModsScreenState.Active(QueuePart) || !ModsScreenState.Active(CardPart))
        {
            return true;
        }
        try
        {
            ref LoadedTexture texture = ref fields.Texture(__instance);
            if (texture is null)
            {
                return true;
            }
            __instance.Bounds.CalcWorldBounds();
            int w = Math.Max(1, (int)Math.Ceiling(__instance.Bounds.OuterWidth));
            int h = Math.Max(1, (int)Math.Ceiling(__instance.Bounds.OuterHeight));
            UixTheme theme = MainMenuUi.Theme;
            var bake = new CardBake(w, h, ModsPaint.Scale, MainMenuUi.Version);
            if (texture.TextureId != 0 && CardBakes.TryGetValue(__instance, out CardBake? done) && done == bake)
            {
                return false;
            }
            if (!cardHooksChecked)
            {
                cardHooksChecked = true;
                VanillaBypassedHooks.Report(ModsScreenState.Logger, CardHooks, "BetterUIX's look of BetterMods' install queue cards",
                    $"Set \"{UixVanillaUiConfigJson.RestyleBetterModsInstallQueueKey}\": false in {VanillaUiConfig.FileName} for BetterMods' own cards", SkippedByCard());
            }
            using var surface = new ImageSurface(Format.Argb32, w, h);
            using Context ctx = GuiElement.GenContext(surface);
            bool checkbox = fields.HasCheckbox(__instance);
            if (fields.Dimmed(__instance))
            {
                ctx.PushGroup();
                CardBody(ctx, __instance, fields, checkbox, w, h, theme);
                ctx.PopGroupToSource();
                ctx.PaintWithAlpha(UixBetterModsQueueCardLayout.DimAlpha);
            }
            else
            {
                CardBody(ctx, __instance, fields, checkbox, w, h, theme);
            }
            if (checkbox)
            {
                CardBox(ctx, fields.IsChecked(__instance), w, h, theme);
            }
            ___api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            CardBakes.AddOrUpdate(__instance, bake);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(CardPart, ex);
            return true;
        }
    }

    /// <summary>
    /// BetterMods' card bake and what it calls, through the card's own helpers. Left out are the types BetterUIX's picture goes through too:
    /// patches on those still run.
    /// </summary>
    private static IEnumerable<VanillaSkippedMethod> SkippedByCard()
    {
        if (cardCompose is null)
        {
            yield break;
        }
        yield return new VanillaSkippedMethod(cardCompose, BodyOnly: true);
        var seen = new HashSet<MethodBase> { cardCompose };
        var open = new Queue<MethodBase>(seen);
        while (open.TryDequeue(out MethodBase? method))
        {
            foreach (MethodBase callee in PatchProcessor.ReadMethodBody(method).Select(i => i.Value).OfType<MethodBase>())
            {
                if (callee.DeclaringType == typeof(ElementBounds) || callee.DeclaringType == typeof(CairoFont) || callee.DeclaringType == typeof(TextDrawUtil)
                    || !seen.Add(callee))
                {
                    continue;
                }
                if (callee.DeclaringType == cardCompose.DeclaringType)
                {
                    open.Enqueue(callee);
                }
                yield return new VanillaSkippedMethod(callee);
            }
        }
    }

    private static void CardBody(Context ctx, GuiElement element, CardFields fields, bool checkbox, int w, int h, UixTheme theme)
    {
        double s = ModsPaint.Scale;
        ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseRowClass, theme).Normal, 0, 0, w, h);
        double pad = UixBetterModsQueueCardLayout.Pad * s;
        double logo = UixBetterModsQueueCardLayout.Logo * s;
        ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseLogoClass, theme).Normal, pad, pad, logo, logo);

        double width = UixBetterModsQueueCardLayout.TextWidth(w / s, checkbox) * s;
        UixColor status = fields.StatusIsError(element) ? UixBetterModsStyles.ErrorText(theme)
            : theme.Colors.Text.MultiplyAlpha(UixBetterModsQueueCardLayout.StatusAlpha);
        CardLine(ctx, CairoFont.WhiteSmallishText().WithWeight(FontWeight.Bold), theme.Colors.Text, fields.Title(element),
            UixBetterModsQueueCardLayout.TitleTop * s, width);
        CardLine(ctx, CairoFont.WhiteDetailText(), theme.Colors.TextMuted, fields.Subline(element), UixBetterModsQueueCardLayout.SublineTop * s, width);
        CardLine(ctx, CairoFont.WhiteDetailText(), status, fields.Status(element), UixBetterModsQueueCardLayout.StatusTop * s, width);
    }

    /// <summary>A line in BetterMods' own font and place, in <paramref name="color"/>.</summary>
    private static void CardLine(Context ctx, CairoFont font, UixColor color, string? text, double y, double width)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        font.WithColor(color.ToDoubles());
        string line = ModsPaint.Elide(text, font, width);
        font.SetupContext(ctx);
        new TextDrawUtil().DrawTextLine(ctx, font, line, UixBetterModsQueueCardLayout.TextLeft * ModsPaint.Scale, y);
    }

    private static void CardBox(Context ctx, bool isChecked, int w, int h, UixTheme theme)
    {
        double s = ModsPaint.Scale;
        double size = UixBetterModsQueueCardLayout.Box * s;
        double x = UixBetterModsQueueCardLayout.BoxLeft(w / s) * s;
        double y = (h - size) / 2;
        UixVisual box = UixStyleRegistry.Resolve(isChecked ? UixFormStyles.CheckboxCheckedClass : UixFormStyles.CheckboxClass, theme).Normal;
        ModsPaint.Fill(ctx, box, x, y, size, size);
        if (isChecked)
        {
            double icon = size * UixFormMetrics.CheckIconSize / UixFormMetrics.CheckSize;
            ModsPaint.Icon(ctx, UixIcon.Check, x + (size - icon) / 2, y + (size - icon) / 2, icon, box.TextColor, 3.0);
        }
    }
}
