using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// One page of the showcase. The shell composes a view into its own content composer, so switching
/// views recomposes only the content. To add a view: create a class here and register it in
/// <see cref="ShowcaseViews.All"/>.
/// </summary>
public interface IShowcaseView
{
    /// <summary>Stable id (used for the nav element key and to remember the last selected view).</summary>
    string Id { get; }

    /// <summary>Label shown in the sidebar.</summary>
    string Title { get; }

    /// <summary>Sidebar icon (the playground view's icon).</summary>
    UixIcon Icon { get; }

    /// <summary>
    /// Adds the view's elements to <paramref name="composer"/>. The shell has already begun child elements
    /// with <paramref name="contentBounds"/> (the content of a scroll view), so element bounds are relative
    /// to the content area, whose unscaled visible size is <see cref="ShowcaseViewContext.Width"/> x
    /// <see cref="ShowcaseViewContext.Height"/> (the width already excludes the scrollbar gutter). Content
    /// taller than that scrolls. Do not start another scroll view inside a view (nesting is unsupported).
    /// </summary>
    void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context);
}

/// <summary>What a view gets from the shell.</summary>
/// <param name="Width">Unscaled content width (the content area minus the scrollbar gutter).</param>
/// <param name="Height">Unscaled visible content-area height.</param>
/// <param name="ReportClick">Shows "Last clicked: ..." in the shell footer.</param>
/// <param name="IsShowing">
/// Whether a view composer is still the one on screen (the dialog is open and the view was not switched);
/// timers started by a view stop when it returns false.
/// </param>
/// <param name="Preset">The theme preset <see cref="Theme"/> was built on (before the config's token overrides).</param>
/// <param name="SwitchPreset">
/// Switches the session to another preset id (keeping the config's overrides) and rebuilds the showcase; the
/// config file is not changed.
/// </param>
public sealed record ShowcaseViewContext(
    ICoreClientAPI Capi,
    UixTheme Theme,
    double Width,
    double Height,
    Action<string> ReportClick,
    Func<GuiComposer, bool> IsShowing,
    UixThemePreset Preset,
    Action<string> SwitchPreset);
