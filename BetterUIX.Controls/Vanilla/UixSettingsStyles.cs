using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the BetterUIX settings window's pages with pending edits (the native mod-settings pages, <see cref="UixModSettingsTabs"/>):
/// the Save / Revert bar strip (<c>settings.actionbar</c>) and its status line tones (<c>settings.status.{info,ok,warning,error}</c>).
/// Playground mirror: <c>SETTINGS_STYLES</c> in <c>js/interfaces.js</c>; playground classes <c>settings-actionbar</c>,
/// <c>settings-status-*</c>. The page list's <c>nav.heading</c> / <c>nav.scroll</c> are generic (<see cref="UixNavigationStyles"/>).
/// </summary>
public static class UixSettingsStyles
{
    /// <summary>
    /// The Save / Revert bar under a page's rows. The visual's fill is the strip's background, <see cref="UixVisual.BorderColor"/> /
    /// <see cref="UixVisual.BorderWidth"/> its frame, the radius its corners.
    /// </summary>
    public const string ActionBarClass = "settings.actionbar";

    public const string StatusInfoClass = "settings.status.info";

    public const string StatusOkClass = "settings.status.ok";

    public const string StatusWarningClass = "settings.status.warning";

    public const string StatusErrorClass = "settings.status.error";

    /// <summary>Alpha of the raised surface the bar is filled with (the resting-well recipe, §10.1: 55 %).</summary>
    public const float ActionBarFillAlpha = 0.55f;

    /// <summary>The status class of <paramref name="kind"/>.</summary>
    public static string StatusClass(UixSettingsStatusKind kind) => kind switch
    {
        UixSettingsStatusKind.Ok => StatusOkClass,
        UixSettingsStatusKind.Warning => StatusWarningClass,
        UixSettingsStatusKind.Error => StatusErrorClass,
        _ => StatusInfoClass,
    };

    /// <summary><c>settings.actionbar</c>: the raised surface at <see cref="ActionBarFillAlpha"/>, a 1 px border-colour frame, radius md; uniform.</summary>
    public static UixStateStyles ActionBar(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, BorderColor = c.Border, BorderWidth = 1f, TextColor = c.TextMuted }
            .WithFill(c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * ActionBarFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary><c>settings.status.info</c>: muted text.</summary>
    public static UixStateStyles StatusInfo(UixTheme theme) => Status(theme, theme?.Colors.TextMuted);

    /// <summary><c>settings.status.ok</c>: the success colour.</summary>
    public static UixStateStyles StatusOk(UixTheme theme) => Status(theme, theme?.Colors.Success);

    /// <summary><c>settings.status.warning</c>: the warning colour.</summary>
    public static UixStateStyles StatusWarning(UixTheme theme) => Status(theme, theme?.Colors.Warning);

    /// <summary><c>settings.status.error</c>: the error text colour (<see cref="UixFormStyles.ErrorText"/>, danger mixed toward white).</summary>
    public static UixStateStyles StatusError(UixTheme theme) => Status(theme, theme is null ? null : UixFormStyles.ErrorText(theme.Colors));

    /// <summary>Text only, uniform; disabled at <see cref="UixFormStyles.DisabledMutedOpacity"/>.</summary>
    private static UixStateStyles Status(UixTheme? theme, UixColor? text)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual normal = new UixVisual { TextColor = text ?? theme.Colors.TextMuted }.WithFill(UixColor.Transparent);
        return new UixStateStyles(normal, normal, normal, normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>Registers the classes (called once by <see cref="UixStyleRegistry"/>'s built-in list, also after a reset).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(ActionBarClass, ActionBar);
        UixStyleRegistry.Register(StatusInfoClass, StatusInfo);
        UixStyleRegistry.Register(StatusOkClass, StatusOk);
        UixStyleRegistry.Register(StatusWarningClass, StatusWarning);
        UixStyleRegistry.Register(StatusErrorClass, StatusError);
    }
}
