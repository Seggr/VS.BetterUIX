using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The style classes of the chat looks (batch 6e), registered in <see cref="UixStyleRegistry"/> so a style document
/// (<c>ModConfig/betteruix-styles/*.json</c>, exported by the playground) can restyle them:
/// <list type="bullet">
/// <item><c>chat.tab</c> (<see cref="TabClass"/>): a group tab (normal / hover / active = pressed / disabled); its text colour is the label's.</item>
/// <item><c>chat.tab.active</c> (<see cref="TabActiveClass"/>): the selected group tab (same states).</item>
/// <item><c>chat.unread</c> (<see cref="UnreadClass"/>): the unread dot of a tab with new lines (vanilla <c>TabHasAlarm</c>).</item>
/// <item><c>chat.input</c> (<see cref="InputClass"/>): the chat input chrome; normal = unfocused, active = typing (focused); its text colour is
/// the typed text's.</item>
/// <item><c>chat.input.group</c> (<see cref="InputGroupClass"/>): the target group chip at the input's right end.</item>
/// </list>
/// Every chat look follows the chat composer's alpha (vanilla fades the unfocused chat to 50 %, gap G7): <see cref="Fade"/>.
/// </summary>
public static class UixChatStyles
{
    public const string TabClass = "chat.tab";
    public const string TabActiveClass = "chat.tab.active";
    public const string UnreadClass = "chat.unread";
    public const string InputClass = "chat.input";
    public const string InputGroupClass = "chat.input.group";

    /// <summary>Group tab (playground <c>.uix-chat-tab</c>): surface 55 %, muted text; hover raised 70 % + text; pressed raised 85 %.</summary>
    public static UixStateStyles Tab(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = UixColor.Transparent, BorderWidth = 1f }
            .WithFill(c.Surface.MultiplyAlpha(0.55f));
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(0.7f)) with { TextColor = c.Text };
        UixVisual active = hover.WithFill(c.SurfaceRaised.MultiplyAlpha(0.85f));
        return new UixStateStyles(normal, hover, active, normal with { Opacity = 0.5f });
    }

    /// <summary>Selected group tab: surface 85 %, primary border at 60 %, text colour; hover raised 85 %.</summary>
    public static UixStateStyles TabActive(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = c.Primary.MultiplyAlpha(0.6f), BorderWidth = 1f }
            .WithFill(c.Surface.MultiplyAlpha(0.85f));
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(0.85f));
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>Unread dot: danger fill, background hairline (reads on any tab), full radius.</summary>
    public static UixStateStyles Unread(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Full, TextColor = c.OnDanger, BorderColor = c.Background.MultiplyAlpha(0.6f), BorderWidth = 1f }
            .WithFill(c.Danger);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// Chat input chrome (playground <c>.uix-chat-input</c>): background 55 % with a border at 60 % while unfocused; focused (active) background
    /// 72 % with the focus-ring border.
    /// </summary>
    public static UixStateStyles Input(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(0.6f), BorderWidth = 1f }
            .WithFill(c.Background.MultiplyAlpha(0.55f));
        UixVisual focused = normal.WithFill(c.Background.MultiplyAlpha(0.72f)) with { BorderColor = c.FocusRing };
        return new UixStateStyles(normal, normal, focused, normal with { Opacity = 0.5f });
    }

    /// <summary>Target group chip: primary at 24 %, text colour, small radius, no border.</summary>
    public static UixStateStyles InputGroup(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = UixColor.Transparent }
            .WithFill(c.Primary.MultiplyAlpha(0.24f));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// The alpha a composer colour asks for (vanilla's chat sets <c>GuiComposer.Color.W</c>; the static texture is tinted with it): W clamped to
    /// 0..1; no colour or NaN -> 1.
    /// </summary>
    public static float ComposerAlpha(Vec4f? color)
    {
        if (color is null || float.IsNaN(color.W))
        {
            return 1f;
        }
        return Math.Clamp(color.W, 0f, 1f);
    }

    /// <summary>A visual faded by <paramref name="alpha"/> (multiplies its opacity; NaN -> unchanged, clamped 0..1).</summary>
    public static UixVisual Fade(UixVisual visual, float alpha)
    {
        if (float.IsNaN(alpha) || alpha >= 1f)
        {
            return visual;
        }
        return visual with { Opacity = visual.Opacity * Math.Max(0f, alpha) };
    }
}
