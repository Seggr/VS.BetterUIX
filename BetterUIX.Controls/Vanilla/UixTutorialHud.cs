using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Pure geometry and paint of the tutorial HUD restyle (vanilla HudTutorial, key RestyleTutorialHud, TODO-0139). Harmony-free;
// the mod's TutorialHudPatch builds the composer with these and the playground mirrors the constants (playground/js/interfaces.js
// TUTORIAL_HUD / TUTORIAL_HUD_STYLE).

/// <summary>
/// Layout of the restyled tutorial HUD (<c>HudTutorial.loadHud</c>): vanilla's composer (key <see cref="ComposerKey"/>, a light game
/// overlay with half the element-to-dialog padding around a <see cref="TextWidth"/> x <see cref="TextHeight"/> rich text, RightMiddle,
/// <see cref="OffsetY"/> up) moved <see cref="RightInset"/> off the right screen edge (vanilla sits flush; 10 = vanilla's
/// <c>GuiStyle.DialogToScreenPadding</c>). The step text keeps vanilla's sizes and line height: the current step
/// <see cref="FontSize"/>, finished steps <see cref="DoneFontSize"/>, both <see cref="LineHeightMultiplier"/> (CairoFont extents multiple).
/// </summary>
public static class UixTutorialHudLayout
{
    /// <summary>Vanilla's composer key (kept so nothing that looks it up breaks).</summary>
    public const string ComposerKey = "tutorialhud";

    /// <summary>Vanilla's rich text element key.</summary>
    public const string RichTextKey = "richtext";

    /// <summary>Prefix of tutorial page codes (<c>tutorial-firststeps</c>); the rest is the <c>ModSystemTutorial.Tutorials</c> key.</summary>
    public const string PageCodePrefix = "tutorial-";

    /// <summary>The checkmark icon vanilla puts before a finished step (VTML <c>icon path</c>).</summary>
    public const string CheckIconPath = "icons/checkmark.svg";

    /// <summary>Unscaled rich text width (vanilla).</summary>
    public const float TextWidth = 300f;

    /// <summary>Unscaled rich text height (vanilla).</summary>
    public const float TextHeight = 200f;

    /// <summary>Unscaled vertical offset of the RightMiddle box (vanilla: 225 above the middle).</summary>
    public const float OffsetY = -225f;

    /// <summary>Unscaled gap between the box and the right screen edge (vanilla 0; = GuiStyle.DialogToScreenPadding).</summary>
    public const float RightInset = 10f;

    /// <summary>Unscaled font size of the current (unfinished) steps (vanilla).</summary>
    public const float FontSize = 18f;

    /// <summary>Unscaled font size of finished steps (vanilla).</summary>
    public const float DoneFontSize = 15f;

    /// <summary>CairoFont line height multiplier of the step text (vanilla's <c>WithLineHeightMultiplier(1.5)</c>).</summary>
    public const float LineHeightMultiplier = 1.5f;

    /// <summary>The box's fixed x for RightMiddle alignment: <c>-RightInset</c> (moves it left of the edge).</summary>
    public static float OffsetX => -RightInset;

    /// <summary>The unscaled font size of a step: <see cref="DoneFontSize"/> when finished, else <see cref="FontSize"/>.</summary>
    public static float StepFontSize(bool complete) => complete ? DoneFontSize : FontSize;

    /// <summary>
    /// The <c>ModSystemTutorial.Tutorials</c> key of a page code (<c>tutorial-firststeps</c> -> <c>firststeps</c>), like vanilla's
    /// <c>pagecode.Substring("tutorial-".Length)</c>; null for null or a code without the <see cref="PageCodePrefix"/> (vanilla would
    /// throw or look up a wrong key there).
    /// </summary>
    public static string? TutorialKey(string? pageCode)
        => pageCode is not null && pageCode.StartsWith(PageCodePrefix, StringComparison.Ordinal) ? pageCode.Substring(PageCodePrefix.Length) : null;
}

/// <summary>
/// Style classes of the tutorial HUD steps (TODO-0139): the text colour of the current step, of finished steps and of the
/// checkmark before a finished step. Text classes: the colour is the class <see cref="UixVisual.TextColor"/> with its
/// <see cref="UixVisual.Opacity"/> folded in. Playground: the HudTutorial mock (<c>views/mockups/batch2-hud.js</c>) carries the classes.
/// </summary>
public static class UixTutorialHudStyles
{
    /// <summary>Current (unfinished) step text: theme text.</summary>
    public const string StepClass = "tutorial.step";

    /// <summary>Finished step text: theme text at <see cref="DoneAlpha"/> (vanilla fades finished steps to 0.7).</summary>
    public const string StepDoneClass = "tutorial.step.done";

    /// <summary>Checkmark before a finished step: theme success at <see cref="DoneAlpha"/> (it fades with its line; vanilla: opaque VTML green).</summary>
    public const string CheckClass = "tutorial.check";

    /// <summary>Every class of this file, in registration order.</summary>
    public static readonly string[] AllClasses = { StepClass, StepDoneClass, CheckClass };

    /// <summary>Alpha multiplier of finished steps and their checkmark (vanilla's 0.7).</summary>
    public const float DoneAlpha = 0.7f;

    /// <summary>Registers the classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(StepClass, Step);
        UixStyleRegistry.Register(StepDoneClass, StepDone);
        UixStyleRegistry.Register(CheckClass, Check);
    }

    /// <summary>Current step: theme text.</summary>
    public static UixStateStyles Step(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return Text(theme.Colors.Text);
    }

    /// <summary>Finished step: theme text at <see cref="DoneAlpha"/>.</summary>
    public static UixStateStyles StepDone(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return Text(theme.Colors.Text.MultiplyAlpha(DoneAlpha));
    }

    /// <summary>Checkmark: theme success at <see cref="DoneAlpha"/>.</summary>
    public static UixStateStyles Check(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return Text(theme.Colors.Success.MultiplyAlpha(DoneAlpha));
    }

    /// <summary>The text colour of a step as drawn: <see cref="StepDoneClass"/> when finished, else <see cref="StepClass"/> (style documents apply).</summary>
    public static UixColor StepColor(UixTheme theme, bool complete) => TextOf(complete ? StepDoneClass : StepClass, theme);

    /// <summary>The checkmark colour as drawn (<see cref="CheckClass"/>, style documents apply).</summary>
    public static UixColor CheckColor(UixTheme theme) => TextOf(CheckClass, theme);

    /// <summary>A text class's colour: its Normal <see cref="UixVisual.TextColor"/> with the class opacity folded in.</summary>
    public static UixColor TextOf(string cls, UixTheme theme)
    {
        UixVisual v = UixStyleRegistry.Resolve(cls, theme).Normal;
        float opacity = float.IsFinite(v.Opacity) ? Math.Clamp(v.Opacity, 0f, 1f) : 1f;
        return v.TextColor.MultiplyAlpha(opacity);
    }

    private static UixStateStyles Text(UixColor color) => UixStateStyles.Uniform(new UixVisual { TextColor = color });
}
