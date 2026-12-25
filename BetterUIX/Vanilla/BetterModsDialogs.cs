using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// BetterMods' license, "Open mod page" and Mod Performance windows in a world. The global restyles already paint them (window, title
/// bar, text buttons, toggles, well, scrollbar, text colours); this only adds what those cannot know: which button is the primary one
/// (<see cref="LegacyTextButtonPatch.SetClass"/>; the others <c>button.outline</c>), and in the license window the muted page number and
/// the notice in the lighter warning tone. A key each (<see cref="UixVanillaUiConfig.RestyleBetterModsLicenseDialog"/>,
/// <see cref="UixVanillaUiConfig.RestyleBetterModsOpenPageDialog"/>, <see cref="UixVanillaUiConfig.RestyleBetterModsPerformanceDialog"/>),
/// all of them only with <see cref="UixVanillaUiConfig.RestyleTextButtons"/>.
/// <para>
/// PAINT ONLY, by a POSTFIX on each window's private <c>Compose()</c>. The buttons have no element keys (only Accept has one), so they are
/// told apart by where they are (<see cref="UixBetterModsButtons"/>), never by their translated text. A window that does not look as
/// expected keeps the global restyles' look (logged once). A BetterMods without a window: nothing is patched or logged for it.
/// </para>
/// </summary>
internal static class BetterModsDialogs
{
    public const string LicenseName = "BetterMods license dialog";
    public const string OpenPageName = "BetterMods open mod page dialog";
    public const string PerformanceName = "BetterMods performance dialog";

    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static readonly object Marker = new();

    /// <summary>The license windows whose text colours are BetterUIX's, and their notice texts (the game's warning colour is gone from them).</summary>
    private static readonly ConditionalWeakTable<GuiComposer, object> LicenseComposers = new();
    private static readonly ConditionalWeakTable<RichTextComponentBase, object> Notices = new();
    private static string? acceptKey;
    private static string? bodyKey;

    /// <summary>Patches the windows whose key is on and that the loaded BetterMods has.</summary>
    public static void Register(VanillaUiHost host, UixVanillaUiConfig config)
    {
        if (!config.RestyleTextButtons || !ModCompat.IsActive(BetterModsSettingsApi.ModId))
        {
            return;
        }
        Register(host, config.RestyleBetterModsLicenseDialog, LicenseName, UixBetterModsPopupContract.LicenseDialog, nameof(LicensePostfix), () =>
        {
            Type view = AccessTools.TypeByName(UixBetterModsPopupContract.LicenseView) ?? throw new TypeLoadException(UixBetterModsPopupContract.LicenseView);
            acceptKey = BetterModsPatcher.Constant(view, "AcceptKey");
            bodyKey = BetterModsPatcher.Constant(view, "BodyKey");
        });
        Register(host, config.RestyleBetterModsOpenPageDialog, OpenPageName, UixBetterModsPopupContract.OpenPageDialog, nameof(OpenPagePostfix));
        Register(host, config.RestyleBetterModsPerformanceDialog, PerformanceName, UixBetterModsPopupContract.PerformanceDialog, nameof(PerformancePostfix));
    }

    private static void Register(VanillaUiHost host, bool enabled, string name, string typeName, string postfix, Action? resolve = null)
    {
        if (!enabled || AccessTools.TypeByName(typeName) is not { } type)
        {
            return;
        }
        host.TryPatch(name, (harmony, _) =>
        {
            MethodInfo compose = AccessTools.DeclaredMethod(type, "Compose", Type.EmptyTypes) ?? throw new MissingMethodException(type.Name, "Compose");
            staticElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
            interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
            resolve?.Invoke();
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(BetterModsDialogs), postfix));
            return compose;
        });
    }

    public static void LicensePostfix(GuiDialog __instance)
        => Decorate(LicenseName, __instance, UixBetterModsText.LicenseDialogComposer, c => c.RestyleBetterModsLicenseDialog, static (composer, theme) =>
        {
            Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
            if (acceptKey is not { } accept || !UixBetterModsButtons.IsLicense(BetterModsPatcher.ButtonPlaces(interactive), accept)
                || composer.GetElement(bodyKey) is not GuiElementRichtext body)
            {
                return false;
            }
            Buttons(interactive, accept);
            if (LicenseTexts(staticElements!(composer).Values, interactive.Values, body, theme))
            {
                LicenseComposers.AddOrUpdate(composer, Marker);
                composer.ReCompose(); // keeps the scroll position and which buttons are enabled
            }
            return true;
        });

    public static void OpenPagePostfix(GuiDialog __instance)
        => Decorate(OpenPageName, __instance, UixBetterModsText.OpenPageDialogComposer, c => c.RestyleBetterModsOpenPageDialog, static (composer, _) =>
        {
            Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
            if (UixBetterModsButtons.OpenPage(BetterModsPatcher.ButtonPlaces(interactive)) is not { } open)
            {
                return false;
            }
            Buttons(interactive, open);
            return true;
        });

    public static void PerformancePostfix(GuiDialog __instance)
        => Decorate(PerformanceName, __instance, UixBetterModsText.PerformanceDialogComposer, c => c.RestyleBetterModsPerformanceDialog,
            static (composer, _) =>
            {
                Buttons(interactiveElements!(composer), null);
                return true;
            });

    private static void Decorate(string name, GuiDialog dialog, string composerName, System.Func<UixVanillaUiConfig, bool> enabled,
        System.Func<GuiComposer, UixTheme, bool> decorate)
    {
        if (dialog?.SingleComposer is not { Composed: true } composer || LegacyRestyle.Runtime(name, enabled) is not { } runtime)
        {
            return;
        }
        try
        {
            if (!string.Equals(composer.DialogName, composerName, StringComparison.Ordinal) || !decorate(composer, runtime.Theme))
            {
                LegacyRestyle.Fail(name, new InvalidOperationException("BetterMods' window is not arranged as expected"));
            }
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(name, ex);
        }
    }

    private static void Buttons(Dictionary<string, GuiElement> interactive, string? primary)
    {
        foreach ((string key, GuiElement element) in interactive)
        {
            if (element is GuiElementTextButton button)
            {
                LegacyTextButtonPatch.SetClass(button, UixButtonStyles.ClassName(key == primary ? UixButtonVariant.Primary : UixButtonVariant.Outline));
            }
        }
    }

    /// <summary>
    /// The page number muted, the notice (the only text in the game's warning colour) in the lighter warning tone. The colours are copied
    /// into the fonts, so this runs again for another theme. True when a text got a colour: the window must be composed again.
    /// </summary>
    internal static bool LicenseTexts(IEnumerable<GuiElement> statics, IEnumerable<GuiElement> interactive, GuiElement body, UixTheme theme)
    {
        bool changed = false;
        foreach (GuiElement element in statics)
        {
            if (element.GetType() == typeof(GuiElementStaticText) && element is GuiElementStaticText { Font: { } font } text)
            {
                text.Font = font.Clone().WithColor(theme.Colors.TextMuted.ToDoubles());
                changed = true;
            }
        }
        double[] tone = UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning).ToDoubles();
        foreach (GuiElement element in interactive)
        {
            if (ReferenceEquals(element, body) || element is not GuiElementRichtext { Components: { } components })
            {
                continue;
            }
            foreach (RichTextComponentBase component in components)
            {
                if (component is RichTextComponent { Font: { } font } text
                    && (Notices.TryGetValue(text, out _) || BetterModsPopups.Same(font.Color, GuiStyle.WarningTextColor)))
                {
                    Notices.AddOrUpdate(text, Marker);
                    text.Font = font.Clone().WithColor(tone);
                    changed = true;
                }
            }
        }
        return changed;
    }

    /// <summary>
    /// The theme changed while <paramref name="composer"/> is open: the license window's texts get the new theme's colours. The caller
    /// composes it again; BetterMods is not asked to rebuild its window, because that would count a text as opened.
    /// </summary>
    public static void ApplyTheme(GuiComposer composer)
    {
        if (!LicenseComposers.TryGetValue(composer, out _)
            || LegacyRestyle.Runtime(LicenseName, c => c.RestyleBetterModsLicenseDialog) is not { } runtime
            || composer.GetElement(bodyKey) is not { } body)
        {
            return;
        }
        try
        {
            LicenseTexts(staticElements!(composer).Values, interactiveElements!(composer).Values, body, runtime.Theme);
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(LicenseName, ex);
        }
    }

    /// <summary>Forgets what was read from BetterMods (host disposal).</summary>
    public static void Reset()
    {
        acceptKey = null;
        bodyKey = null;
        LicenseComposers.Clear();
        Notices.Clear();
    }
}
