using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Fonts;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX;

/// <summary>
/// Owns the session's theme: the config file's token overrides, the active preset and the GuiStyle snapshot taken
/// when the theme is written into the vanilla GuiStyle statics. <see cref="SwitchPreset"/> re-applies the same
/// overrides on another preset for the running session (the config file is not changed); <see cref="SelectAndSave"/>
/// does the same and persists the preset to the config file (in-game settings window, <c>.uixtheme</c> command).
/// <see cref="Current"/> is the session's host (set by <see cref="Load"/>, cleared by <see cref="Dispose"/>).
/// </summary>
internal sealed class ThemeHost : IDisposable
{
    /// <summary>
    /// The player's UI font choice, process-wide: the main menu's host and every session's host apply the same one, so a choice made in
    /// game shows on the menu after the world and vice versa. Set by <see cref="RememberFontChoice"/> (config read) and
    /// <see cref="SetFontChoice"/>.
    /// </summary>
    private static UixUiFontWeight requestedFontWeight = UixUiFontWeights.Default;
    private static bool requestedFontItalic;

    /// <summary>How often <see cref="Theme"/> looks at the game's font settings again (ms); the loaded language is checked every time.</summary>
    private const long FontSettingsCheckMs = 500;

    /// <summary>The <c>LanguageFonts</c> switch, process-wide like the font choice (<see cref="RememberLanguageFonts"/>).</summary>
    private static bool languageFonts = true;

    private readonly ILogger logger;
    private readonly string overridesJson;
    private readonly bool writesGuiStyle;
    private UixGuiStyleWriter? guiStyle;
    private UixThemeSelection selection;
    private UixTheme? effectiveTheme;
    private FontKey effectiveFontKey;
    private long fontSettingsChecked;
    private UixTheme? shownTheme;
    private string? loggedFontState;
    private bool holdsFontPatch;
    private bool disposed;

    private ThemeHost(ILogger logger, UixThemeSelection selection, string overridesJson, bool writesGuiStyle)
    {
        this.logger = logger;
        this.selection = selection;
        this.overridesJson = overridesJson;
        this.writesGuiStyle = writesGuiStyle;
    }

    /// <summary>The running session's host, null before load / after dispose.</summary>
    public static ThemeHost? Current { get; private set; }

    /// <summary>
    /// Raised after the active preset or the UI font choice changed (any source), so open views such as the showcase can rebuild.
    /// </summary>
    public event Action<UixThemePreset>? PresetChanged;

    public UixThemeSelection Selection
    {
        get => selection;
        private set
        {
            selection = value;
            effectiveTheme = null;
        }
    }

    /// <summary>
    /// The host's theme: the selected preset with the UI font applied (<see cref="SetFontChoice"/>). The typography keeps the Alegreya
    /// Sans role families whatever the weight (<see cref="UixUiFontWeights"/>: <see cref="FontWeightPatch"/> picks the cut when text is
    /// drawn); a non-default choice gives a NEW theme instance, so every view that re-bakes text when the theme instance changes redraws.
    /// A CJK / Thai / Arabic language or a font the player set replaces the theme's fonts (<see cref="FontPlan"/>). The selected preset's
    /// own instance for the default choice. Same instance until the preset, the font choice or the font for the loaded language changes
    /// (vanilla loads the configured language on each world join, without a restart).
    /// </summary>
    public UixTheme Theme
    {
        get
        {
            if (effectiveTheme is not { } current)
            {
                return effectiveTheme = Effective(selection.Theme);
            }
            if (!FontKeyChanged())
            {
                return current;
            }
            UixLanguageFontPlan before = FontPlan;
            UixTheme next = Effective(selection.Theme);
            // Same font after all (a language that uses the same one, a setting that only matters for another language): nothing to redraw.
            return effectiveTheme = FontPlan.HasSameFonts(before) ? current : next;
        }
    }

    /// <summary>The UI font weight in effect (the requested one, or Regular when Cairo cannot resolve it / another font replaces the theme's).</summary>
    public UixUiFontWeight FontWeight { get; private set; } = UixUiFontWeights.Default;

    /// <summary>Whether the UI font's italic cut is in effect.</summary>
    public bool FontItalic { get; private set; }

    /// <summary>The weight the player chose (betteruix-vanilla.json / settings window), whether or not it is in effect.</summary>
    public UixUiFontWeight RequestedFontWeight => requestedFontWeight;

    /// <summary>The italic switch the player chose, whether or not it is in effect.</summary>
    public bool RequestedFontItalic => requestedFontItalic;

    /// <summary>
    /// Which font the loaded language uses (<see cref="UixLanguageFonts.Decide"/>). While it replaces the theme's font
    /// (<see cref="UixLanguageFontPlan.ReplacesThemeFont"/>) no weight mapping applies. Valid once <see cref="Theme"/> was read.
    /// </summary>
    public UixLanguageFontPlan FontPlan { get; private set; } = new(UixLanguageFontSource.Theme, null, null, "");

    /// <summary>
    /// Whether the UI font choice can apply: the theme's font not replaced (<see cref="FontPlan"/>), the theme's base family Alegreya
    /// Sans (a theme file that sets another family turns the picker off) and the font patch available. Valid once <see cref="Theme"/> was read.
    /// </summary>
    public bool FontWeightApplies { get; private set; }

    /// <summary>True when the last non-default choice could not apply because <see cref="FontWeightPatch"/> could not be installed.</summary>
    public bool FontPatchUnavailable { get; private set; }

    /// <summary>The process-wide UI font weight the player chose (what <see cref="RequestedFontWeight"/> returns), host or not.</summary>
    public static UixUiFontWeight ChosenFontWeight => requestedFontWeight;

    /// <summary>The process-wide italic switch the player chose.</summary>
    public static bool ChosenFontItalic => requestedFontItalic;

    /// <summary>
    /// Sets the process-wide UI font choice without applying it (a config read: the main menu's activation). The next host, or the next
    /// <see cref="Theme"/> computation, uses it.
    /// </summary>
    public static void RememberFontChoice(UixUiFontWeight weight, bool italic)
    {
        requestedFontWeight = Enum.IsDefined(weight) ? weight : UixUiFontWeights.Default;
        requestedFontItalic = italic;
    }

    /// <summary>Sets the process-wide <c>LanguageFonts</c> switch (a config read, before a host computes its theme).</summary>
    public static void RememberLanguageFonts(bool enabled) => languageFonts = enabled;

    /// <summary>
    /// The family for one text in a language that may not be the loaded one (<see cref="UixLanguageFonts.ForText"/>), or null to draw it in
    /// <paramref name="typography"/>'s font (the UI's). Loads a shipped font the first time it is wanted. Main thread (Cairo), in game and on
    /// the main menu; never throws.
    /// </summary>
    public static string? FontForText(ILogger logger, string? language, string? text, UixTypography typography)
    {
        try
        {
            string? configured = ClientSettings.DefaultFontName;
            string? startup = UixGuiStyleWriter.VanillaStandardFontName ?? GuiStyle.StandardFontName;
            return UixLanguageFonts.ForText(new UixTextFontInputs
            {
                Language = language,
                Text = text,
                UiFont = typography.FontFamily,
                PlayerFont = !UixLanguageFonts.IsAutomaticFontName(configured) ? configured
                    : !UixLanguageFonts.IsAutomaticFontName(startup) ? startup : null,
                Enabled = languageFonts,
            }, font => LanguageFonts.Problem(font, logger), LanguageFonts.Resolves, LanguageFonts.DrawsText);
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Choosing a font for text in language '{0}' failed; using the UI font: {1}", language, ex.Message);
            return null;
        }
    }

    /// <summary>A paragraph in <paramref name="language"/> (<see cref="FontForText"/>), wrapped by that language's rule, not the loaded one's.</summary>
    public static UixTextBlock TextIn(ILogger logger, string language, string text, UixTypography typography)
    {
        EnumLinebreakBehavior own = LineBreak(language);
        return new UixTextBlock(text, FontForText(logger, language, text, typography),
            own == LineBreak(Lang.CurrentLocale) ? EnumLinebreakBehavior.Default : own);
    }

    private static EnumLinebreakBehavior LineBreak(string? language)
        => language is not null && Lang.AvailableLanguages.TryGetValue(language, out ITranslationService? service)
            ? service.LineBreakBehavior : EnumLinebreakBehavior.Default;

    public UixThemePreset Preset => Selection.Preset;

    /// <summary>False for the main menu's host (<see cref="Load"/> with <c>writesGuiStyle: false</c>): it never touches GuiStyle.</summary>
    public bool WritesGuiStyle => writesGuiStyle;

    /// <summary>
    /// Reads the theme config and makes the new host <see cref="Current"/>. With <paramref name="writesGuiStyle"/> false (the main
    /// menu's host, <see cref="Vanilla.MainMenu.MainMenuUi"/>) <see cref="ApplyToGuiStyle"/> never touches vanilla's GuiStyle statics,
    /// so the vanilla menu screens keep their look while a preset switch still updates the BetterUIX theme.
    /// </summary>
    public static ThemeHost Load(ILogger logger, bool writesGuiStyle = true)
    {
        (UixThemeSelection selection, string json) = ThemeConfig.Load(logger);
        var host = new ThemeHost(logger, selection, json, writesGuiStyle);
        Current = host;
        return host;
    }

    /// <summary>
    /// Yield mode of the GuiStyle bridge (<see cref="UixCompatFeatures.GuiStyleBridge"/> in <c>CompatModes</c>): Auto leaves a field
    /// another mod changed to that mod, Force writes every field, Off never writes GuiStyle. Set before <see cref="ApplyToGuiStyle"/>.
    /// </summary>
    public UixCompatMode GuiStyleMode { get; set; } = UixCompatMode.Auto;

    /// <summary>The GuiStyle fields left to another mod (yield mode), empty when none / not writing.</summary>
    public IReadOnlyList<string> YieldedGuiStyleFields => guiStyle?.YieldedFields ?? Array.Empty<string>();

    /// <summary>
    /// Writes the theme into GuiStyle, or restores vanilla when the theme disables it. Field by field (<see cref="UixGuiStyleWriter"/>):
    /// a field holding neither its startup value nor a value BetterUIX wrote this process is left to the mod that set it (logged once),
    /// unless <see cref="GuiStyleMode"/> is Force.
    /// </summary>
    public void ApplyToGuiStyle()
    {
        shownTheme = Theme;
        if (!writesGuiStyle || GuiStyleMode == UixCompatMode.Off)
        {
            return;
        }
        guiStyle ??= new UixGuiStyleWriter();
        LogYielded(guiStyle.Apply(Theme.ApplyToGuiStyle ? Theme : null, GuiStyleMode == UixCompatMode.Force));
    }

    /// <summary>Detects GuiStyle fields another mod changed since our last write (world join); logs and returns them.</summary>
    public IReadOnlyList<string> CheckGuiStyle()
    {
        if (guiStyle is null || GuiStyleMode == UixCompatMode.Force)
        {
            return Array.Empty<string>();
        }
        IReadOnlyList<string> fields = guiStyle.Check();
        LogYielded(fields);
        return fields;
    }

    private void LogYielded(IReadOnlyList<string> fields)
    {
        foreach (string field in fields)
        {
            logger.Notification("[BetterUIX] Compat: {0}: GuiStyle.{1} was changed by another mod; leaving it to that mod.",
                UixCompatFeatures.GuiStyleBridge, field);
        }
    }

    /// <summary>
    /// Switches to <paramref name="presetId"/> (keeping the config's token overrides): updates the runtime theme
    /// and GuiStyle. Returns false when nothing changed (same preset, unknown id or invalid overrides).
    /// </summary>
    public bool SwitchPreset(string presetId) => SwitchPreset(presetId, "showcase preset switch");

    /// <summary>
    /// Switches to <paramref name="presetId"/> (live, like <see cref="SwitchPreset(string)"/>) and saves it as the config
    /// file's preset. Returns false for an unknown id or when the switch failed (invalid overrides); the file is then not
    /// touched. Saving is attempted even when the preset is already active (the file may name another one).
    /// </summary>
    public bool SelectAndSave(string presetId, string source)
    {
        if (!UixThemePresets.TryGet(presetId, out UixThemePreset target))
        {
            return false;
        }
        SwitchPreset(target.Id, source);
        if (!ReferenceEquals(Preset, target))
        {
            return false;
        }
        ThemeConfig.SavePreset(logger, target.Id);
        return true;
    }

    private bool SwitchPreset(string presetId, string source)
    {
        if (!UixThemePresets.TryGet(presetId, out UixThemePreset target) || ReferenceEquals(target, Preset))
        {
            return false;
        }
        UixThemeSelection? next = ThemeConfig.Select(logger, overridesJson, target.Id, source);
        if (next is null)
        {
            return false;
        }
        Selection = next;
        UixRuntime.Current?.SetTheme(Theme);
        ApplyToGuiStyle();
        PresetChanged?.Invoke(Preset);
        return true;
    }

    /// <summary>
    /// Sets the player's UI font choice (betteruix-vanilla.json <c>UiFontWeight</c> / <c>UiFontItalic</c>; process-wide, see
    /// <see cref="RememberFontChoice"/>) and recomputes <see cref="Theme"/> and <see cref="FontWeightPatch.Plan"/>. Call after the bundled
    /// fonts are registered (a weight Cairo cannot resolve falls back to Regular, logged). <paramref name="live"/>: the running UI follows at
    /// once like a preset switch (in game: the runtime theme and GuiStyle; both hosts: <see cref="PresetChanged"/>); the caller then
    /// redraws what bakes text (<see cref="Vanilla.UiFontLive"/>). The main menu's host leaves its runtime to
    /// <c>MainMenuUixRuntime.SyncTheme</c> (that runtime draws a font-checked copy of this theme). False at session start, before the
    /// runtime exists.
    /// </summary>
    public void SetFontChoice(UixUiFontWeight weight, bool italic, bool live)
    {
        RememberFontChoice(weight, italic);
        effectiveTheme = null;
        UixTheme theme = Theme;
        if (!live)
        {
            return;
        }
        if (writesGuiStyle)
        {
            UixRuntime.Current?.SetTheme(theme);
            ApplyToGuiStyle();
        }
        PresetChanged?.Invoke(Preset);
    }

    /// <summary>
    /// For the running session: puts the font of the loaded language into the runtime theme and GuiStyle when it changed since the last
    /// write (vanilla loads the configured language again on a language asset reload). True when it did; the caller then redraws what bakes
    /// text (<see cref="Vanilla.UiFontLive.RedrawInGame"/>). The main menu follows by itself, it reads <see cref="Theme"/> every frame.
    /// </summary>
    public bool SyncLanguageFont()
    {
        if (!writesGuiStyle || disposed)
        {
            return false;
        }
        UixTheme theme = Theme;
        if (shownTheme is null || ReferenceEquals(theme, shownTheme))
        {
            return false;
        }
        UixRuntime.Current?.SetTheme(theme);
        ApplyToGuiStyle();
        PresetChanged?.Invoke(Preset);
        return true;
    }

    /// <summary>What <see cref="FontPlan"/> was decided from, as far as it can change while a host lives.</summary>
    private readonly record struct FontKey(string? Language, string? Standard, string? Decorative, bool LanguageFonts);

    private static FontKey CurrentFontKey()
        => new(Lang.CurrentLocale, ClientSettings.DefaultFontName, ClientSettings.DecorativeFontName, languageFonts);

    private bool FontKeyChanged()
    {
        if (Lang.CurrentLocale == effectiveFontKey.Language && languageFonts == effectiveFontKey.LanguageFonts)
        {
            // Reading a setting allocates, and the theme is read many times per frame.
            long now = Environment.TickCount64;
            if (now - fontSettingsChecked < FontSettingsCheckMs)
            {
                return false;
            }
            fontSettingsChecked = now;
        }
        return CurrentFontKey() != effectiveFontKey;
    }

    /// <summary>
    /// The selected theme with the UI font applied, <see cref="FontWeightPatch.Plan"/> updated (while this host is <see cref="Current"/>)
    /// and the font patch held once the choice needs it.
    /// </summary>
    private UixTheme Effective(UixTheme theme)
    {
        string? vanillaStandard;
        string? vanillaDecorative;
        if (writesGuiStyle)
        {
            UixGuiStyleWriter.CaptureVanilla();
            vanillaStandard = UixGuiStyleWriter.VanillaStandardFontName;
            vanillaDecorative = UixGuiStyleWriter.VanillaDecorativeFontName;
        }
        else
        {
            // The main menu never writes GuiStyle (and must not take the process snapshot): vanilla's values are the live ones there.
            vanillaStandard = UixGuiStyleWriter.VanillaStandardFontName ?? GuiStyle.StandardFontName;
            vanillaDecorative = UixGuiStyleWriter.VanillaDecorativeFontName ?? GuiStyle.DecorativeFontName;
        }
        FontKey key = CurrentFontKey();
        effectiveFontKey = key;
        fontSettingsChecked = Environment.TickCount64;
        // Arabic needs more than a font; the first right-to-left language brings its patches.
        ArabicTextPatch.Sync(logger);
        FontPlan = UixLanguageFonts.Decide(new UixLanguageFontInputs
        {
            Language = key.Language,
            ConfiguredStandard = key.Standard,
            ConfiguredDecorative = key.Decorative,
            StartupStandard = vanillaStandard,
            StartupDecorative = vanillaDecorative,
            Enabled = key.LanguageFonts,
            MainMenu = !writesGuiStyle,
        }, font => LanguageFonts.Problem(font, logger), LanguageFonts.Resolves, LanguageFonts.Draws);
        UixTypography typography = theme.Typography;
        UixUiFontPlan? plan = null;
        string state;
        FontWeightApplies = false;
        FontPatchUnavailable = false;
        FontWeight = UixUiFontWeights.Default;
        FontItalic = false;
        if (FontPlan.ReplacesThemeFont)
        {
            typography = FontPlan.Apply(typography);
            state = $"language '{key.Language}': '{typography.FontFamily}', {FontPlan.Reason}; UI font weight off";
        }
        else if (!UixUiFontWeights.AppliesTo(typography))
        {
            state = $"theme font family '{typography.FontFamily}' is not {UixUiFontWeights.FamilyName}; UI font weight off";
        }
        else
        {
            UixUiFontWeight weight = requestedFontWeight;
            bool italic = requestedFontItalic;
            if (weight != UixUiFontWeights.Default && UnresolvedFamily(weight) is { } missing)
            {
                logger.Warning("[BetterUIX] Cairo does not resolve the UI font family '{0}' (needed for {1}); using {2} {3}.", missing,
                    UixUiFontWeights.Name(weight), UixUiFontWeights.FamilyName, UixUiFontWeights.Name(UixUiFontWeights.Default));
                weight = UixUiFontWeights.Default;
            }
            if ((weight != UixUiFontWeights.Default || italic) && !HoldFontPatch())
            {
                FontPatchUnavailable = true;
                state = $"weight {UixUiFontWeights.Name(weight)}{(italic ? " italic" : "")} needs the font patch, which is not available; "
                    + "UI font weight off";
            }
            else
            {
                FontWeightApplies = true;
                FontWeight = weight;
                FontItalic = italic;
                plan = weight == UixUiFontWeights.Default && !italic ? null : new UixUiFontPlan(weight, italic);
                string slant = italic ? " Italic" : "";
                state = $"weight {UixUiFontWeights.Name(weight)}{(italic ? " italic" : "")}{(plan is null ? " (default)" : "")}: "
                    + $"body {UixUiFontWeights.Name(weight)}{slant}, bold text {UixUiFontWeights.Name(UixUiFontWeights.BoldWeightOf(weight))}{slant}, "
                    + $"buttons / labels {UixUiFontWeights.Name(UixUiFontWeights.MediumWeightOf(weight))}{slant} "
                    + $"(bold {UixUiFontWeights.Name(UixUiFontWeights.MediumBoldWeightOf(weight))}{slant})";
            }
        }
        if (!disposed && ReferenceEquals(Current, this))
        {
            FontWeightPatch.Plan = plan;
        }
        if (state != loggedFontState)
        {
            loggedFontState = state;
            logger.Notification("[BetterUIX] UI font{0}: {1}.", writesGuiStyle ? "" : " (main menu)", state);
        }
        if (ReferenceEquals(typography, theme.Typography))
        {
            // The role families stay as they are (FontWeightPatch picks the cut at draw time): a new instance for any non-default
            // choice, so views that re-bake text when the theme instance changes follow. The default keeps the preset's own instance.
            return plan is null ? theme : theme with { };
        }
        return theme with { Typography = typography };
    }

    /// <summary>Takes this host's hold on <see cref="FontWeightPatch"/> (once), or re-applies it if someone removed it. False when unavailable.</summary>
    private bool HoldFontPatch()
    {
        if (holdsFontPatch)
        {
            return FontWeightPatch.EnsurePatched(logger);
        }
        if (disposed)
        {
            return false;
        }
        holdsFontPatch = FontWeightPatch.Acquire(logger);
        return holdsFontPatch;
    }

    /// <summary>
    /// The first family <paramref name="weight"/> needs (<see cref="UixUiFontWeights.RequiredFamilies"/>) that Cairo does not resolve, or
    /// null. Not cached: fonts are registered and unregistered per session and per main-menu activation, and the check only runs when the
    /// theme is recomputed (a preset or font choice change).
    /// </summary>
    private static string? UnresolvedFamily(UixUiFontWeight weight)
    {
        foreach (string family in UixUiFontWeights.RequiredFamilies(weight))
        {
            bool ok;
            try
            {
                ok = FontRegistrar.CairoResolvesFamily(family);
            }
            catch (Exception)
            {
                ok = false;
            }
            if (!ok)
            {
                return family;
            }
        }
        return null;
    }

    public void Dispose()
    {
        bool current = ReferenceEquals(Current, this);
        disposed = true;
        guiStyle?.Restore();
        guiStyle = null;
        PresetChanged = null;
        if (current)
        {
            FontWeightPatch.Plan = null;
            Current = null;
        }
        if (holdsFontPatch)
        {
            holdsFontPatch = false;
            FontWeightPatch.Release(logger);
        }
    }
}
