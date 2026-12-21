namespace BetterUIX.Controls.Core;

/// <summary>
/// The controls library's own user-facing strings (STYLE-GUIDE §6 "Strings", LO-01): lang keys in the mod's
/// <c>assets/betteruix/lang/en.json</c> (domain <c>betteruix</c>, the <c>controls-*</c> block) with these English defaults, used
/// whenever the key has no translation (a modder's copy of the library without the lang file, tests, a missing entry). The
/// defaults are the strings the library showed before the keys existed.
/// </summary>
public static class UixStrings
{
    /// <summary>The lang domain of the keys (the mod id).</summary>
    public const string Domain = "betteruix";

    /// <summary>Modal close button tooltip.</summary>
    public const string ModalCloseKey = "controls-modal-close";
    public const string ModalCloseDefault = "Close";

    /// <summary>Key hint of the modal close button tooltip.</summary>
    public const string ModalCloseHintKey = "controls-modal-close-hint";
    public const string ModalCloseHintDefault = "Esc";

    /// <summary>Placeholder of a select / multi-select with nothing chosen.</summary>
    public const string SelectPlaceholderKey = "controls-select-placeholder";
    public const string SelectPlaceholderDefault = "Select…";

    /// <summary>Hotkey input prompt while capturing.</summary>
    public const string HotkeyPromptKey = "controls-hotkey-prompt";
    public const string HotkeyPromptDefault = "Press a key\u2026"; // U+2026 (D6 retires the ASCII "..."; the glyph is in every face we draw with)

    /// <summary>Icon picker search placeholder.</summary>
    public const string IconFilterKey = "controls-iconpicker-filter";
    public const string IconFilterDefault = "Filter icons…";

    /// <summary>Icon picker with nothing left by the filter (<c>{0}</c> = the filter text).</summary>
    public const string IconNoMatchKey = "controls-iconpicker-empty";
    public const string IconNoMatchDefault = "No icons match “{0}”.";

    /// <summary>Stepper Next button: Next / Finish (last step) / Restart (all complete).</summary>
    public const string StepNextKey = "controls-stepper-next";
    public const string StepNextDefault = "Next";
    public const string StepFinishKey = "controls-stepper-finish";
    public const string StepFinishDefault = "Finish";
    public const string StepRestartKey = "controls-stepper-restart";
    public const string StepRestartDefault = "Restart";

    /// <summary>The full lang key (<c>betteruix:</c> + <paramref name="key"/>).</summary>
    public static string FullKey(string key) => Domain + ":" + key;

    /// <summary>
    /// The translation of <c>betteruix:</c><paramref name="key"/> (unformatted: a template keeps its placeholders, see
    /// <see cref="UixLang"/>), or <paramref name="fallback"/> when the key has none or the game's translation service is not
    /// available. Never throws.
    /// </summary>
    public static string Text(string key, string fallback) => UixLang.Template(FullKey(key), fallback);
}
