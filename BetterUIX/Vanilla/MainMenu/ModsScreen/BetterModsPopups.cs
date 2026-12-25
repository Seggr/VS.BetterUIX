using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using OpenTK.Graphics.OpenGL;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Main menu round 3, group 1: BetterMods' question screens restyled from BetterUIX (part of the Mods screen restyle, same config key
/// <see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>, same main-menu gate = BetterMods installed and enabled): the confirm
/// question (<c>GuiScreenBetterModsConfirm</c>, every variant), the text prompt (<c>GuiScreenBetterModsTextPrompt</c>: Import profile,
/// Save playstyle) and the profile mismatch (<c>GuiScreenProfileMismatch</c>).
/// <para>
/// PAINT ONLY, never a replacement: BetterMods composes in its constructor; a constructor POSTFIX marks that composer's dialog
/// background (the converted dialogs' card), inset (<c>bettermods.body</c>), scrollbar (BetterUIX scrollbar) and buttons (Cancel
/// outline, confirm by kind: primary, Delete danger red, Quit game primary), recolours the title (theme heading font + a kind icon,
/// <see cref="UixBetterModsPopupKinds"/>), the VTML body (theme text, links <c>bettermods.link</c>), the prompt's labels / inputs /
/// error line, then recomposes once. Every element key, type, bounds, delegate and BetterMods' centring (its OnComposed) stay; the
/// shared marked draws of <see cref="ModsScreenPatch"/> do the drawing. A <see cref="GuiScreen.RenderToDefaultFramebuffer"/> PREFIX
/// renders the PARENT screen's composer frozen (no input, no sidebar) under a <c>bettermods.scrim</c> backdrop before the question
/// (user decision 2026-12-05), then clears the depth buffer so the question draws exactly as BetterMods composed it.
/// </para>
/// <para>
/// A per-screen contract (<see cref="UixBetterModsPopupContract"/>: type + key constants + composing constructor + composer name)
/// is checked first; a miss leaves that screen as BetterMods draws it (logged once). Each screen and the frozen backdrop switch
/// themselves off on their first failure (logged once; BetterMods' look back). Applied only together with the Mods screen's shared
/// draws (they do the painting).
/// </para>
/// </summary>
internal static class BetterModsPopups
{
    public const string FrozenPart = "question backdrop (frozen parent)";
    public const string InputPart = "question text input restyle";
    public const string TitleIconKey = "betteruix-bettermods-titleicon";
    public const string CloseKey = "betteruix-bettermods-close";
    public const string HeaderIconKey = "betteruix-bettermods-headericon";

    /// <summary>
    /// One restyled BetterMods screen: its composer name, button roles by key, the keys BetterUIX looks up; <paramref name="Question"/>
    /// false = a big screen (header hairline (+ <paramref name="HeaderIcon"/>) instead of a kind icon; a question over it freezes IT, not
    /// its parent); <paramref name="Frozen"/> false = no frozen parent / scrim under it (the mod DB browser keeps the sidebar);
    /// <paramref name="CloseButton"/> = a header X calling the screen's own close action (OnBackPressed); <paramref name="PopupKind"/> = the
    /// screen's optional popup id property (<see cref="UixBetterModsPopupContract.PopupKindProperty"/>), null when BetterMods has none.
    /// </summary>
    private sealed record Spec(string Name, string ComposerName, IReadOnlyDictionary<string, UixBetterModsButtonRole> Roles,
        string? ScrollbarKey, string? ErrorKey, bool Question = true, bool Frozen = true, UixIcon? HeaderIcon = null, bool CloseButton = false,
        PropertyInfo? PopupKind = null)
    {
        public string Part => Name + " restyle";
    }

    private static readonly Dictionary<Type, Spec> Specs = new();
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static (int Texture, int Version, ICoreClientAPI? Api) scrim;
    private static UixBetterModsQuestionTitles? questionTitles;

    /// <summary>
    /// Checks the contract per screen and patches the screens that hold (their composing constructor) plus the frozen backdrop and the
    /// input restyle. Patched originals are added to <paramref name="patched"/> only on success; on a Harmony failure every patch of
    /// this part is removed one by one (other features' patches on the same methods stay) and the questions keep BetterMods' look.
    /// Never throws.
    /// </summary>
    public static void Apply(Harmony harmony, ILogger logger, List<MethodBase> patched)
    {
        Reset();
        var applied = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            staticElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
            interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
            var ctors = new List<MethodBase>();
            var missing = new List<string>();
            TryAdd(UixBetterModsPopupContract.Confirm, UixBetterModsPopupContract.ConfirmMembers, "confirm question",
                UixBetterModsText.ConfirmComposer, ctors, missing, keys => (new Dictionary<string, UixBetterModsButtonRole>(StringComparer.Ordinal)
                {
                    [keys["CancelButtonKey"]] = UixBetterModsButtonRole.Cancel,
                    [keys["ConfirmButtonKey"]] = UixBetterModsButtonRole.Confirm,
                    [keys["ExtraButtonKey"]] = UixBetterModsButtonRole.Extra,
                }, keys["ScrollbarKey"], null));
            TryAdd(UixBetterModsPopupContract.TextPrompt, UixBetterModsPopupContract.TextPromptMembers, "text prompt",
                UixBetterModsText.PromptComposer, ctors, missing, keys => (new Dictionary<string, UixBetterModsButtonRole>(StringComparer.Ordinal)
                {
                    [keys["CancelButtonKey"]] = UixBetterModsButtonRole.Cancel,
                    [keys["ConfirmButtonKey"]] = UixBetterModsButtonRole.Confirm,
                }, null, keys["ErrorKey"]));
            TryAdd(UixBetterModsPopupContract.ProfileMismatch, UixBetterModsPopupContract.ProfileMismatchMembers, "profile mismatch",
                UixBetterModsText.MismatchComposer, ctors, missing, keys => (new Dictionary<string, UixBetterModsButtonRole>(StringComparer.Ordinal)
                {
                    [keys["CancelButtonKey"]] = UixBetterModsButtonRole.Cancel,
                    [keys["PlayButtonKey"]] = UixBetterModsButtonRole.Play,
                    [keys["SwitchButtonKey"]] = UixBetterModsButtonRole.Switch,
                    [keys["MigrateButtonKey"]] = UixBetterModsButtonRole.Migrate,
                }, keys["ScrollbarKey"], null));
            TryAddEditor(ctors, missing);
            bool browser = TryAddBrowser(ctors, missing);
            if (missing.Count > 0)
            {
                logger.Warning("[BetterUIX] BetterMods question screens: BetterMods does not match the expected build (missing {0}); those screens keep BetterMods' look.",
                    string.Join(", ", missing));
            }
            if (Specs.Count == 0)
            {
                return;
            }

            MethodInfo ctorPostfix = AccessTools.DeclaredMethod(typeof(BetterModsPopups), nameof(CtorPostfix));
            foreach (MethodBase ctor in ctors)
            {
                harmony.Patch(ctor, postfix: new HarmonyMethod(ctorPostfix));
                applied.Add((ctor, ctorPostfix));
            }
            MethodInfo render = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) })
                ?? throw new MissingMethodException(nameof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer));
            MethodInfo renderPrefix = AccessTools.DeclaredMethod(typeof(BetterModsPopups), nameof(RenderPrefix));
            harmony.Patch(render, prefix: new HarmonyMethod(renderPrefix));
            applied.Add((render, renderPrefix));
            MethodInfo inputCompose = AccessTools.DeclaredMethod(typeof(GuiElementTextInput), nameof(GuiElementTextInput.ComposeTextElements),
                new[] { typeof(Context), typeof(ImageSurface) }) ?? throw new MissingMethodException(nameof(GuiElementTextInput), "ComposeTextElements");
            MethodInfo inputPrefix = AccessTools.DeclaredMethod(typeof(BetterModsPopups), nameof(InputComposePrefix));
            MethodInfo inputPostfix = AccessTools.DeclaredMethod(typeof(BetterModsPopups), nameof(InputComposePostfix));
            harmony.Patch(inputCompose, prefix: new HarmonyMethod(inputPrefix), postfix: new HarmonyMethod(inputPostfix));
            applied.Add((inputCompose, inputPrefix));
            applied.Add((inputCompose, inputPostfix));
            BetterModsControls.Apply(harmony, logger, applied);
            BetterModsBrowser.Apply(harmony, applied, browser);
            questionTitles = BetterModsQuestionTitles.Resolve();
        }
        catch (Exception ex)
        {
            foreach ((MethodBase original, MethodInfo patch) in applied)
            {
                try
                {
                    harmony.Unpatch(original, patch);
                }
                catch (Exception)
                {
                    // Best effort: the rest is removed with the main-menu patches.
                }
            }
            Specs.Clear();
            logger.Warning("[BetterUIX] BetterMods question screens: could not patch them; they keep BetterMods' look: {0}", ex.Message);
            return;
        }
        foreach (MethodBase original in applied.Select(a => a.Original).Distinct())
        {
            patched.Add(original);
        }
        logger.Notification("[BetterUIX] BetterMods question screens restyled: {0}.", string.Join(", ", Specs.Values.Select(s => s.Name)));
    }

    /// <summary>
    /// Group 2: the config editor screen (<c>GuiScreenConfigEditor</c>, not a question: header instead of a kind icon, no button kinds).
    /// It composes in its private <c>Compose()</c> (constructor, deferred rebuilds, window resize), which is postfixed instead of a ctor.
    /// </summary>
    private static void TryAddEditor(List<MethodBase> targets, List<string> missing)
    {
        IReadOnlyList<string> miss = UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ConfigEditorMembers,
            (t, m) => ConstField(AccessTools.TypeByName(t), m) is not null);
        Type? screen = AccessTools.TypeByName(UixBetterModsPopupContract.ConfigEditorScreen);
        Type? editor = AccessTools.TypeByName(UixBetterModsPopupContract.ConfigEditor);
        MethodInfo? compose = screen is null ? null : AccessTools.DeclaredMethod(screen, "Compose", Type.EmptyTypes);
        if (miss.Count > 0 || screen is null || editor is null || compose is null || compose.IsStatic)
        {
            missing.AddRange(miss);
            if (screen is not null && (compose is null || compose.IsStatic))
            {
                missing.Add(UixBetterModsPopupContract.ConfigEditorScreen + ".Compose()");
            }
            return;
        }
        string composerName = ConstField(screen, "ComposerName")!;
        if (!string.Equals(composerName, UixBetterModsText.EditorComposer, StringComparison.Ordinal))
        {
            missing.Add(UixBetterModsPopupContract.ConfigEditorScreen + ".ComposerName == " + UixBetterModsText.EditorComposer);
            return;
        }
        var roles = new Dictionary<string, UixBetterModsButtonRole>(StringComparer.Ordinal)
        {
            [ConstField(editor, "CancelButtonKey")!] = UixBetterModsButtonRole.Cancel,
            [ConstField(editor, "SaveButtonKey")!] = UixBetterModsButtonRole.Confirm,
        };
        Specs[screen] = new Spec("config editor", composerName, roles, ConstField(editor, "ScrollbarKey"), null, Question: false, CloseButton: true);
        targets.Add(compose);
    }

    private static void TryAdd(string typeName, IReadOnlyList<(string Type, string Member)> members, string name, string composerName,
        List<MethodBase> ctors, List<string> missing,
        System.Func<IReadOnlyDictionary<string, string>, (Dictionary<string, UixBetterModsButtonRole> Roles, string? Scrollbar, string? Error)> build)
    {
        Type? type = AccessTools.TypeByName(typeName);
        IReadOnlyList<string> miss = UixBetterModsPopupContract.Missing(members, (t, m) => ConstField(AccessTools.TypeByName(t), m) is not null);
        ConstructorInfo? ctor = type is null ? null : ComposingCtor(type);
        if (miss.Count > 0 || type is null || ctor is null)
        {
            missing.AddRange(miss);
            if (type is not null && ctor is null)
            {
                missing.Add(typeName + "..ctor");
            }
            return;
        }
        var keys = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((_, string member) in members)
        {
            keys[member] = ConstField(type, member)!;
        }
        (Dictionary<string, UixBetterModsButtonRole> roles, string? scrollbar, string? error) = build(keys);
        Specs[type] = new Spec(name, composerName, roles, scrollbar, error, PopupKind: FindPopupKind(type));
        ctors.Add(ctor);
    }

    /// <summary>
    /// Group 3: the mod DB browser (<c>GuiScreenModDbBrowser</c>; composes in its private <c>Rebuild()</c>, postfixed): header with the
    /// external-link icon + hairline, controls, rows (<see cref="BetterModsBrowser"/>), Install primary; it keeps the sidebar and its own
    /// backdrop (no frozen parent); a question over it freezes it.
    /// </summary>
    private static bool TryAddBrowser(List<MethodBase> targets, List<string> missing)
    {
        IReadOnlyList<string> miss = UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ModDbBrowserMembers, MemberExists);
        Type? screen = AccessTools.TypeByName(UixBetterModsPopupContract.ModDbBrowserScreen);
        Type? ui = AccessTools.TypeByName(UixBetterModsPopupContract.ModDbBrowserUi);
        MethodInfo? rebuild = screen is null ? null : AccessTools.DeclaredMethod(screen, "Rebuild", Type.EmptyTypes);
        if (miss.Count > 0 || screen is null || ui is null || rebuild is null || rebuild.IsStatic
            || ConstField(ui, "InstallKey") is not { } install)
        {
            missing.AddRange(miss);
            if (miss.Count == 0)
            {
                missing.Add(UixBetterModsPopupContract.ModDbBrowserScreen + ".Rebuild()");
            }
            return false;
        }
        var roles = new Dictionary<string, UixBetterModsButtonRole>(StringComparer.Ordinal) { [install] = UixBetterModsButtonRole.Confirm };
        Specs[screen] = new Spec("mod DB browser", UixBetterModsText.BrowserComposer, roles, null, null, Question: false, Frozen: false,
            HeaderIcon: UixIcon.ExternalLink);
        targets.Add(rebuild);
        return true;
    }

    /// <summary>True when <paramref name="typeName"/> has a member called <paramref name="member"/> (any visibility; false for a missing type).</summary>
    internal static bool MemberExists(string typeName, string member)
        => AccessTools.TypeByName(typeName) is { } type
            && type.GetMember(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance).Length > 0;

    /// <summary>The value of a (private) string constant, or null.</summary>
    private static string? ConstField(Type? type, string name)
        => type?.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as string;

    /// <summary>The screen's optional popup id property (public instance string with a public getter), or null; never a contract miss.</summary>
    private static PropertyInfo? FindPopupKind(Type type)
    {
        try
        {
            PropertyInfo? property = type.GetProperty(UixBetterModsPopupContract.PopupKindProperty, BindingFlags.Public | BindingFlags.Instance,
                null, typeof(string), Type.EmptyTypes, null);
            return property?.GetGetMethod() is null ? null : property;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The popup id BetterMods gave <paramref name="screen"/>, or null (no such property, or reading it failed): the title decides then.</summary>
    private static string? ReadPopupKind(GuiScreen screen, Spec spec)
    {
        try
        {
            return spec.PopupKind?.GetValue(screen) as string;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The constructor that composes: takes the ScreenManager and the parent screen, the most parameters (others chain to it).</summary>
    private static ConstructorInfo? ComposingCtor(Type type)
        => type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(c => c.GetParameters().Any(p => p.ParameterType == typeof(ScreenManager))
                && c.GetParameters().Any(p => p.ParameterType == typeof(GuiScreen)))
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault();

    /// <summary>Drops the screen table and the scrim texture (patches removed / re-applied).</summary>
    public static void Reset()
    {
        Specs.Clear();
        questionTitles = null;
        BetterModsControls.Reset();
        if (scrim.Texture != 0)
        {
            try
            {
                scrim.Api?.Render.GLDeleteTexture(scrim.Texture);
            }
            catch (Exception)
            {
                // The GL context may be gone.
            }
        }
        scrim = default;
    }

    // ---------- compose ----------

    /// <summary>After BetterMods composed one of its question screens: mark, recolour, recompose once (exact types only).</summary>
    public static void CtorPostfix(GuiScreen __instance)
    {
        if (__instance is null || !Specs.TryGetValue(__instance.GetType(), out Spec? spec) || !ModsScreenState.Active(spec.Part))
        {
            return;
        }
        GuiComposer? composer = __instance.ElementComposer;
        try
        {
            Decorate(__instance, composer, spec);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(spec.Part, ex);
            try
            {
                if (composer is not null && !composer.Composed)
                {
                    composer.Compose(focusFirstElement: false);
                }
            }
            catch (Exception recompose)
            {
                ModsScreenState.Logger.Warning("[BetterUIX] BetterMods {0}: recomposing after the failure failed: {1}", spec.Name, recompose.Message);
            }
        }
    }

    /// <summary>
    /// The question's look: by BetterMods' popup id, else one of the questions without an id (compared with the titles BetterMods
    /// itself gives now, so in any language), else by the older title table.
    /// </summary>
    private static UixBetterModsPopupKind QuestionKind(GuiScreen screen, Spec spec, string? title)
    {
        string? id = ReadPopupKind(screen, spec);
        if ((id is null || !UixBetterModsPopupKinds.ById.ContainsKey(id)) && questionTitles is { } titles)
        {
            try
            {
                if (UixBetterModsQuestions.Recognise(title, titles) is { } question)
                {
                    return UixBetterModsQuestions.Kinds[question];
                }
            }
            catch (Exception)
            {
                // BetterMods' own text code failed: the question just gets no icon.
            }
        }
        return UixBetterModsPopupKinds.For(id, title);
    }

    private static void Decorate(GuiScreen screen, GuiComposer? composer, Spec spec)
    {
        if (composer is null || !composer.Composed || staticElements is null || interactiveElements is null)
        {
            return;
        }
        if (!string.Equals(composer.DialogName, spec.ComposerName, StringComparison.Ordinal))
        {
            ModsScreenState.Fail(spec.Part, new InvalidOperationException(
                $"its composer is '{composer.DialogName}', expected '{spec.ComposerName}'"));
            return;
        }
        ModsScreenPatch.TryEnsureShared();
        UixTheme theme = MainMenuUi.Theme;
        Dictionary<string, GuiElement> statics = staticElements(composer);
        Dictionary<string, GuiElement> interactive = interactiveElements(composer);

        GuiElementStaticText? title = null;
        foreach (GuiElement element in statics.Values.ToArray())
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementDialogBackground))
            {
                ModsScreenState.Mark(element);
            }
            else if (type == typeof(GuiElementInset))
            {
                ModsScreenState.MarkStyled(element, UixBetterModsStyles.BodyClass);
            }
            else if (type == typeof(GuiElementStaticText) && element is GuiElementStaticText text && !interactive.ContainsValue(element))
            {
                if (title is null && text.Font?.FontWeight == FontWeight.Bold && text.Bounds.fixedY == 0)
                {
                    title = text;
                }
                else if (spec.Question && text.Font is { } font && IsNeutral(font))
                {
                    // Prompt labels (BetterMods' 24 px label rows) in the text colour; the intro paragraph muted. Sizes stay BetterMods'.
                    bool label = Math.Abs(text.Bounds.fixedHeight - UixBetterModsPopupLayout.PromptLabelHeight) < 0.01;
                    text.Font = Recoloured(font, label ? theme.Colors.Text : theme.Colors.TextMuted);
                }
                else
                {
                    RecolourByTone(text, theme);
                }
            }
        }

        UixBetterModsPopupKind kind = spec.Question ? QuestionKind(screen, spec, title?.Text) : UixBetterModsPopupKinds.Neutral;
        // Cancel is the only button when no other known button is on the composer (confirm "OK only" forms, an editor that cannot save).
        bool onlyCancel = !spec.Roles.Any(r => r.Value != UixBetterModsButtonRole.Cancel && interactive.ContainsKey(r.Key));
        bool hasAlternative = spec.Roles.Any(r => r.Value is UixBetterModsButtonRole.Switch or UixBetterModsButtonRole.Migrate
            && interactive.ContainsKey(r.Key));
        GuiElementRichtext? body = null;
        GuiElementScrollbar? scrollbar = null;
        foreach ((string key, GuiElement element) in interactive.ToArray())
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementTextButton))
            {
                UixBetterModsButtonRole role = spec.Roles.TryGetValue(key, out UixBetterModsButtonRole r) ? r : UixBetterModsButtonRole.Extra;
                UixButtonVariant variant = UixBetterModsPopupKinds.ButtonVariant(role, kind, onlyCancel, hasAlternative);
                ModsScreenState.MarkStyled(element, UixButtonStyles.ClassName(variant), spec.Question ? theme.Typography.Sizes.Base : theme.Typography.Sizes.Sm);
            }
            else if (element is GuiElementScrollbar bar && (type == typeof(GuiElementScrollbar)
                || (!spec.Question && type.FullName == "BetterMods.Gui.GuiElementBoundedScrollbar")))
            {
                if (key == spec.ScrollbarKey)
                {
                    scrollbar = bar;
                }
                ModsScreenState.Mark(element);
            }
            else if (type == typeof(GuiElementRichtext))
            {
                body = (GuiElementRichtext)element;
                RecolourRichtext(body, theme);
            }
            else if (type == typeof(GuiElementTextInput) && element is GuiElementTextInput input)
            {
                ModsScreenState.Mark(input);
                input.Font = Recoloured(input.Font, theme.Colors.Text);
            }
            else if (element is GuiElementDynamicText error && key == spec.ErrorKey)
            {
                error.Font = Recoloured(error.Font, UixBetterModsStyles.ErrorText(theme));
            }
            else if (type == typeof(GuiElementContainer))
            {
                DecorateContainer((GuiElementContainer)element, theme);
            }
            else if (!BetterModsBrowser.TryDecorateRow(element, theme))
            {
                MarkControl(element, theme);
            }
        }

        composer.Composed = false;
        if (title is not null)
        {
            title.Font = ModsPaint.Font(theme, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight, theme.Colors.Text);
            bool header = !spec.Question;
            if ((kind.Icon is not null || header) && composer.GetElement(TitleIconKey) is null && title.Bounds.ParentBounds is { } parent)
            {
                // Questions: the kind icon left of the title. Big screens (config editor): the header hairline under the title row.
                ElementBounds decorBounds = ElementBounds.Fixed(title.Bounds.fixedX, title.Bounds.fixedY,
                    header ? title.Bounds.fixedWidth : UixBetterModsPopupLayout.TitleIconSize, title.Bounds.fixedHeight);
                decorBounds.Alignment = title.Bounds.Alignment;
                UixColor color = header
                    ? UixStyleRegistry.Resolve(UixBetterModsStyles.HeaderClass, theme).Normal.BorderColor
                    : UixBetterModsStyles.ToneColor(theme, kind.Tone);
                composer.AddStaticElement(new BetterModsTitleIcon(composer.Api, decorBounds, header ? null : kind.Icon, color, title), TitleIconKey);
                composer.Bounds.ChildBounds.Remove(decorBounds);
                decorBounds.ParentBounds = null;
                parent.WithChild(decorBounds);
                if (!header)
                {
                    title.offsetX = GuiElement.scaled(UixBetterModsPopupLayout.TitleIconSize + UixBetterModsPopupLayout.TitleIconGap);
                }
            }
            if (header && spec.HeaderIcon is { } headerIcon && composer.GetElement(HeaderIconKey) is null && title.Bounds.ParentBounds is { } row)
            {
                ElementBounds iconBounds = ElementBounds.Fixed(title.Bounds.fixedX, title.Bounds.fixedY, UixBetterModsPopupLayout.TitleIconSize,
                    title.Bounds.fixedHeight);
                iconBounds.Alignment = title.Bounds.Alignment;
                composer.AddStaticElement(new BetterModsTitleIcon(composer.Api, iconBounds, headerIcon,
                    UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Info), title), HeaderIconKey);
                composer.Bounds.ChildBounds.Remove(iconBounds);
                iconBounds.ParentBounds = null;
                row.WithChild(iconBounds);
                title.offsetX = GuiElement.scaled(UixBetterModsPopupLayout.TitleIconSize + UixBetterModsPopupLayout.TitleIconGap);
            }
            if (header && spec.CloseButton && composer.GetElement(CloseKey) is null && title.Bounds.ParentBounds is { } bar)
            {
                // BetterMods' own close action is the screen's OnBackPressed (Escape = Cancel); the X calls exactly that.
                double size = BetterModsCloseButton.Size;
                ElementBounds closeBounds = ElementBounds.Fixed(title.Bounds.fixedX + title.Bounds.fixedWidth - size,
                    title.Bounds.fixedY + (title.Bounds.fixedHeight - size) / 2, size, size);
                closeBounds.Alignment = title.Bounds.Alignment;
                composer.AddInteractiveElement(new BetterModsCloseButton(composer.Api, closeBounds, screen), CloseKey);
                composer.Bounds.ChildBounds.Remove(closeBounds);
                closeBounds.ParentBounds = null;
                bar.WithChild(closeBounds);
            }
        }

        // BetterMods' own compose tail: dirty, calculate, compose (its OnComposed centring runs again), then the scrollbar's heights.
        composer.Bounds.MarkDirtyRecursive();
        composer.Bounds.CalcWorldBounds();
        composer.Compose(focusFirstElement: false);
        if (scrollbar is not null && body?.Bounds.ParentBounds is { } clip)
        {
            clip.CalcWorldBounds();
            scrollbar.SetHeights((float)clip.fixedHeight, (float)body.Bounds.fixedHeight);
        }
    }

    /// <summary>
    /// The config editor's list (a vanilla <see cref="GuiElementContainer"/> that composes its rows itself): Reset buttons outline, row
    /// texts in the theme's tones, the controls marked for <see cref="BetterModsControls"/>. A field with an error text under it gets the
    /// <c>input.invalid</c> look (the rows have no keys, <see cref="UixBetterModsEditorRows"/> reads their order).
    /// </summary>
    private static void DecorateContainer(GuiElementContainer container, UixTheme theme)
    {
        GuiElement[] children = container.Elements.ToArray();
        // Before the texts are recoloured: BetterMods' error colour tells the error lines apart.
        IReadOnlyList<int> invalid = UixBetterModsEditorRows.InvalidFields(Array.ConvertAll(children, RowElement));
        for (int i = 0; i < children.Length; i++)
        {
            GuiElement child = children[i];
            if (Is(child, typeof(GuiElementTextButton)))
            {
                UixButtonVariant variant = UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Reset, UixBetterModsPopupKinds.Neutral);
                ModsScreenState.MarkStyled(child, UixButtonStyles.ClassName(variant), theme.Typography.Sizes.Sm, ElementLookOptions.DisabledLook);
            }
            else if (child.GetType() == typeof(GuiElementStaticText))
            {
                RecolourByTone((GuiElementStaticText)child, theme);
            }
            else if (Is(child, typeof(GuiElementTextInput)) && child is GuiElementTextInput input)
            {
                ModsScreenState.Mark(input);
                input.Font = Recoloured(input.Font, theme.Colors.Text);
            }
            else
            {
                MarkControl(child, theme);
            }
            if (invalid.Contains(i))
            {
                ModsScreenState.MarkStyled(child, UixFormStyles.InputInvalidClass);
            }
        }
    }

    private static UixBetterModsRowElement RowElement(GuiElement element)
        => Is(element, typeof(GuiElementTextInput)) || Is(element, typeof(GuiElementNumberInput)) ? UixBetterModsRowElement.Field
            : Is(element, typeof(GuiElementSwitch)) || Is(element, typeof(GuiElementSlider)) || Is(element, typeof(GuiElementDropDown))
                ? UixBetterModsRowElement.Control
            : element is GuiElementStaticText { Font.Color: { } color } && Same(color, GuiStyle.ErrorTextColor) ? UixBetterModsRowElement.Error
            : UixBetterModsRowElement.Other;

    /// <summary>
    /// Exactly the vanilla type <paramref name="vanilla"/>, or BetterMods' own version of it that only clips the drawing
    /// (<see cref="UixBetterModsPopupContract.ClippedPrefix"/>). Any other subclass draws itself and is left alone.
    /// </summary>
    private static bool Is(GuiElement element, Type vanilla) => element.GetType() == vanilla || IsClipped(element, vanilla);

    private static bool IsClipped(GuiElement element, Type vanilla)
        => vanilla.IsInstanceOfType(element)
            && element.GetType().FullName == UixBetterModsPopupContract.ClippedPrefix + vanilla.Name["GuiElement".Length..];

    /// <summary>
    /// A switch / slider / drop-down / number input: marked for <see cref="BetterModsControls"/>, text in the theme colour. BetterMods' own
    /// clipped versions get the large switch and the tall slider (approved with them); vanilla's types keep the look they had.
    /// </summary>
    private static void MarkControl(GuiElement element, UixTheme theme)
    {
        if (IsClipped(element, typeof(GuiElementSwitch)))
        {
            ModsScreenState.MarkStyled(element, UixFormStyles.SwitchClass, null, ElementLookOptions.Large);
        }
        else if (IsClipped(element, typeof(GuiElementSlider)))
        {
            ModsScreenState.MarkStyled(element, UixFormStyles.SliderClass, null, ElementLookOptions.Large);
        }
        else if (element.GetType() == typeof(GuiElementSwitch) || element.GetType() == typeof(GuiElementSlider))
        {
            ModsScreenState.Mark(element);
        }
        else if (Is(element, typeof(GuiElementDropDown)) && element is GuiElementDropDown dropDown)
        {
            ModsScreenState.Mark(dropDown);
            dropDown.Font = Recoloured(dropDown.Font, theme.Colors.Text);
        }
        else if (Is(element, typeof(GuiElementNumberInput)) && element is GuiElementNumberInput number)
        {
            ModsScreenState.Mark(number);
            number.Font = Recoloured(number.Font, theme.Colors.Text);
        }
    }

    /// <summary>True for BetterMods' default (white-ish) text colour.</summary>
    private static bool IsNeutral(CairoFont font)
        => font.Color is { Length: >= 3 } c && c[0] >= 0.85 && c[1] >= 0.85 && c[2] >= 0.85;

    /// <summary>
    /// A text in the theme's tone of its vanilla colour: default white = text, vanilla's error / warning / success text colours = the
    /// theme's danger / warning / success (lightened); any other explicit colour stays. Alpha (BetterMods' dim text) is kept.
    /// </summary>
    private static void RecolourByTone(GuiElementTextBase text, UixTheme theme)
    {
        if (text.Font is not { Color: { Length: >= 4 } c } font)
        {
            return;
        }
        UixColor? target = IsNeutral(font) ? theme.Colors.Text
            : Same(c, GuiStyle.ErrorTextColor) ? UixBetterModsStyles.ErrorText(theme)
            : Same(c, GuiStyle.WarningTextColor) ? UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning)
            : Same(c, GuiStyle.SuccessTextColor) ? theme.Colors.Success.Lighten(0.2f)
            : null;
        if (target is { } color)
        {
            text.Font = Recoloured(font, color);
        }
    }

    /// <summary>The same colour, alpha aside (false for a missing colour).</summary>
    internal static bool Same(double[]? a, double[]? b)
        => a is { Length: >= 3 } && b is { Length: >= 3 } && Math.Abs(a[0] - b[0]) < 0.01 && Math.Abs(a[1] - b[1]) < 0.01 && Math.Abs(a[2] - b[2]) < 0.01;

    /// <summary>A copy of <paramref name="font"/> in <paramref name="color"/>, keeping its own alpha (BetterMods' dim text stays dim).</summary>
    private static CairoFont Recoloured(CairoFont font, UixColor color)
    {
        double alpha = font.Color is { Length: >= 4 } c ? c[3] : 1.0;
        return font.Clone().WithColor(color.WithAlpha((float)(color.A * alpha)).ToDoubles());
    }

    /// <summary>
    /// The VTML body in the theme's text colour (BetterMods' default white only; explicit VTML colours stay) and its links in
    /// <c>bettermods.link</c>. Sizes, weights and families stay BetterMods' (its measured heights keep holding).
    /// </summary>
    private static void RecolourRichtext(GuiElementRichtext richtext, UixTheme theme)
    {
        UixColor link = UixStyleRegistry.Resolve(UixBetterModsStyles.LinkClass, theme).Normal.TextColor;
        foreach (RichTextComponentBase component in richtext.Components ?? Array.Empty<RichTextComponentBase>())
        {
            if (component is not RichTextComponent text || text.Font is not { Color: { Length: >= 4 } c } font)
            {
                continue;
            }
            bool isLink = component is LinkTextComponent;
            bool neutral = c[0] >= 0.85 && c[1] >= 0.85 && c[2] >= 0.85;
            if (isLink || neutral)
            {
                text.Font = Recoloured(font, isLink ? link : theme.Colors.Text);
            }
        }
    }

    // ---------- frozen parent + scrim ----------

    /// <summary>
    /// Before a restyled question draws: the parent screen's composer (frozen: it gets no input, the sidebar is not drawn) and the
    /// <c>bettermods.scrim</c> over the whole window; then the depth buffer is cleared the way ScreenManager does before a screen, so
    /// the question draws exactly as BetterMods composed it. Chained questions show the first non-question screen underneath.
    /// </summary>
    public static void RenderPrefix(GuiScreen __instance, float __0)
    {
        if (Specs.Count == 0 || __instance is null
            || !(Specs.TryGetValue(__instance.GetType(), out Spec? own) ? own.Frozen : BetterModsWindows.Covers(__instance.GetType()))
            || !ModsScreenState.Active(FrozenPart))
        {
            return;
        }
        ICoreClientAPI? api = null;
        bool depthOff = false;
        try
        {
            GuiScreen? parent = __instance.ParentScreen;
            for (int i = 0; i < 8 && parent is not null && ShowsThrough(parent.GetType()); i++)
            {
                parent = parent.ParentScreen;
            }
            if (parent is null || ReferenceEquals(parent, __instance) || parent.ElementComposer is not { Composed: true } frozen)
            {
                return;
            }
            api = MainMenuUi.Api(__instance.ScreenManager);
            if (api is null)
            {
                return;
            }
            frozen.Render(__0);
            api.Render.GLDisableDepthTest();
            depthOff = true;
            int texture = ScrimTexture(api);
            api.Render.Render2DTexturePremultipliedAlpha(texture, 0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(FrozenPart, ex);
        }
        finally
        {
            if (depthOff)
            {
                try
                {
                    api!.Render.GLEnableDepthTest();
                    float far = 20000f;
                    GL.ClearBuffer(ClearBuffer.Depth, 0, ref far);
                }
                catch (Exception ex)
                {
                    ModsScreenState.Fail(FrozenPart, ex);
                }
            }
        }
    }

    /// <summary>A question (or a transient window) under this one is skipped: the screen it was opened on shows instead.</summary>
    private static bool ShowsThrough(Type screen)
        => Specs.TryGetValue(screen, out Spec? spec) ? spec.Question : BetterModsWindows.IsTransient(screen);

    private static int ScrimTexture(ICoreClientAPI api)
    {
        int version = MainMenuUi.Version;
        if (scrim.Texture != 0 && scrim.Version == version && ReferenceEquals(scrim.Api, api))
        {
            return scrim.Texture;
        }
        const int size = 8;
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using var ctx = new Context(surface);
        UixVisual v = UixStyleRegistry.Resolve(UixBetterModsStyles.ScrimClass, MainMenuUi.Theme).Normal;
        ModsPaint.Fill(ctx, v with { Radius = 0f, BorderWidth = 0f }, 0, 0, size, size);
        int texture = scrim.Texture;
        ModsPaint.Upload(api, surface, ref texture);
        scrim = (texture, version, api);
        return texture;
    }

    // ---------- text input ----------

    /// <summary>Scratch Cairo target vanilla's input background (emboss + dark fill) is drawn into instead of the dialog.</summary>
    internal sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Surface = new ImageSurface(Format.Argb32, 1, 1);
            Context = new Context(Surface);
        }

        public ImageSurface Surface { get; }

        public Context Context { get; }

        public void Dispose()
        {
            Context.Dispose();
            Surface.Dispose();
        }
    }

    /// <summary>
    /// Marked inputs (the prompt's name / description): the <c>input</c> look is painted where vanilla embosses its field, and vanilla's
    /// own background drawing is sent to a 1 x 1 scratch surface (the rest of vanilla's method - highlight texture, text - runs as is).
    /// </summary>
    public static void InputComposePrefix(GuiElementTextInput __instance, ref Context __0, out object? __state)
    {
        __state = null;
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(InputPart))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixVisual v = BetterModsControls.FieldLook(__instance, MainMenuUi.Theme);
            ModsPaint.Fill(__0, v, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight);
            var scratch = new Scratch();
            __state = scratch;
            __0 = scratch.Context;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(InputPart, ex);
        }
    }

    /// <summary>A field's focus highlight (vanilla: white 20 % over the field) as a focus ring with a faint primary wash, field-sized.</summary>
    internal static void BakeFocusRing(ICoreClientAPI api, ElementBounds b, ref LoadedTexture texture)
    {
        int w = Math.Max(1, (int)b.OuterWidth);
        int h = Math.Max(1, (int)b.OuterHeight);
        UixTheme theme = MainMenuUi.Theme;
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        UixVisual ring = UixStyleRegistry.Resolve(UixBetterModsStyles.InputFocusClass, theme).Normal; // bettermods.input.focus (CL-02)
        ModsPaint.Fill(ctx, ring, 0, 0, w, h);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
    }

    /// <summary>Disposes the scratch target and re-bakes vanilla's focus highlight as a focus ring (radius of the input look).</summary>
    public static void InputComposePostfix(GuiElementTextInput __instance, object? __state, ICoreClientAPI ___api, ref LoadedTexture ___highlightTexture)
    {
        if (__state is not Scratch scratch)
        {
            return;
        }
        scratch.Dispose();
        try
        {
            BakeFocusRing(___api, __instance.Bounds, ref ___highlightTexture);
        }
        catch (Exception ex)
        {
            // Vanilla's white highlight stays.
            ModsScreenState.Fail(InputPart, ex);
        }
    }
}

/// <summary>
/// The kind icon left of a BetterMods question's title (baked into the composer's static texture; its bounds sit at the title's
/// position, the title text is shifted right by <see cref="UixBetterModsPopupLayout.TitleIconSize"/> + gap). Centred on the title's
/// capital height.
/// </summary>
internal sealed class BetterModsTitleIcon : GuiElement
{
    private readonly UixIcon? icon;
    private readonly UixColor color;
    private readonly GuiElementStaticText title;

    /// <summary><paramref name="icon"/> null: the header hairline (1 px in <paramref name="color"/>) along the bottom of the bounds.</summary>
    public BetterModsTitleIcon(ICoreClientAPI capi, ElementBounds bounds, UixIcon? icon, UixColor color, GuiElementStaticText title)
        : base(capi, bounds)
    {
        this.icon = icon;
        this.color = color;
        this.title = title;
    }

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        Bounds.CalcWorldBounds();
        if (icon is null)
        {
            double line = Math.Max(1.0, UixPixel.RoundHalfUp(scaled(1.0)));
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Rectangle(Bounds.drawX, Bounds.drawY + Bounds.OuterHeight - line, Bounds.OuterWidth, line);
            ctx.Fill();
            return;
        }
        double size = scaled(UixBetterModsPopupLayout.TitleIconSize);
        double cy;
        ctx.Save();
        try
        {
            title.Font.SetupContext(ctx);
            FontExtents fe = ctx.FontExtents;
            TextExtents te = ctx.TextExtents("H");
            cy = title.Bounds.drawY + title.offsetY + fe.Ascent + te.YBearing / 2.0;
        }
        finally
        {
            ctx.Restore();
        }
        ModsPaint.Icon(ctx, icon.Value, Bounds.drawX, cy - size / 2.0, size, color);
    }
}

/// <summary>
/// The header close X of BetterMods' big screens (config editor, license, install queue, log): an icon button at the title row's right end
/// that calls the screen's own close action, <see cref="GuiScreen.OnBackPressed"/> (BetterMods: Cancel / close, the same as Escape), on a
/// left click that began on it. The shared close recipe (<c>button.close</c>): muted icon, text icon on a neutral square on hover; 24 hit.
/// </summary>
internal sealed class BetterModsCloseButton : GuiElement
{
    /// <summary>Edge of the button, unscaled.</summary>
    public const double Size = 24;

    private readonly WeakReference<GuiScreen> screen;
    private readonly UixClickLatch click = new();
    private LoadedTexture hover;

    public BetterModsCloseButton(ICoreClientAPI capi, ElementBounds bounds, GuiScreen screen)
        : base(capi, bounds)
    {
        this.screen = new WeakReference<GuiScreen>(screen);
        hover = new LoadedTexture(capi);
        MouseOverCursor = "linkselect";
    }

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = MainMenuUi.Theme;
        // The shared close recipe (button.close, CO-01): muted icon at rest, neutral hover square with the text icon.
        UixStateStyles styles = UixCloseButtonStyles.Resolve(theme);
        ModsPaint.CloseMark(ctx, Bounds.drawX, Bounds.drawY, Bounds.OuterWidth, styles.Normal.TextColor);
        int px = Math.Max(1, (int)Bounds.OuterWidth);
        using var hs = new ImageSurface(Format.Argb32, px, px);
        using var hc = new Context(hs);
        ModsPaint.Fill(hc, styles.Hover, 0, 0, px, px);
        ModsPaint.CloseMark(hc, 0, 0, px, styles.Hover.TextColor);
        api.Gui.LoadOrUpdateCairoTexture(hs, true, ref hover);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!Bounds.PointInside(api.Input.MouseX, api.Input.MouseY))
        {
            click.Cancel(); // a press whose release never came must not wait for the end of a later drag
        }
        else if (hover.TextureId != 0)
        {
            api.Render.Render2DTexturePremultipliedAlpha(hover.TextureId, Bounds.renderX, Bounds.renderY, hover.Width, hover.Height);
        }
    }

    public override void OnMouseDown(ICoreClientAPI api, MouseEvent args)
    {
        click.Down(args.Button == EnumMouseButton.Left, IsPositionInside(args.X, args.Y));
        base.OnMouseDown(api, args);
    }

    /// <summary>
    /// The composer tells every element about a release, so one that ends a drag of the scrollbar over the X arrives here too; closing then
    /// would answer the license question.
    /// </summary>
    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseUp(api, args);
        if (!click.Up(args.Button == EnumMouseButton.Left, IsPositionInside(args.X, args.Y)))
        {
            return;
        }
        args.Handled = true;
        if (screen.TryGetTarget(out GuiScreen? target))
        {
            try
            {
                target.OnBackPressed();
            }
            catch (Exception ex)
            {
                ModsScreenState.Logger.Warning("[BetterUIX] BetterMods screen close button: {0}", ex.Message);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        hover.Dispose();
    }
}
