using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu.LoginScreens;

/// <summary>
/// The account screens' background: the <c>mainmenu.home.scrim</c> overlay (<see cref="UixMainMenuStyles.HomeScrimClass"/>, the same
/// overlay that dims the home layer behind the other menu screens) over the whole window, then the card (<c>card.raised</c>,
/// <see cref="UixCardStyles.RaisedClass"/>) at this element's bounds. The window size is read at render time, so a resize (vanilla
/// recomposes the composer in <c>PostRender</c>) and a GUI-scale change keep the overlay full-window; the card bounds are aligned
/// (centred) bounds that the recompose recalculates. Drawn before every other element of the composer (Uix text fields draw at -0.01).
/// Not interactive: nothing lies under the screen's composer.
/// </summary>
internal sealed class MenuCardBackdrop : UixElement
{
    public MenuCardBackdrop(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixMainMenuStyles.HomeScrimClass)
    {
    }

    /// <summary>Under the card's labels, fields and buttons (like <c>UixCard</c> and the Worlds modal card).</summary>
    public override double DrawOrder => -0.1;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        // The overlay's fill only (a full-window overlay has no corners, border or shadow), like the home layer's scrim.
        var window = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = window,
            FillFrom = visual.FillFrom,
            FillTo = visual.FillTo,
            Opacity = opacity,
        }, ZDepth);
        UixVisual card = UixStyleRegistry.Resolve(UixCardStyles.RaisedClass, theme).Normal;
        var rect = UixPixel.Snap(new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight));
        runtime.Shapes.Draw(card.ToShapeStyle(rect, theme, scale) with { Opacity = card.Opacity }, ZDepth);
    }
}

/// <summary>
/// Draws nothing; once per frame keeps the menu runtime and theme current (<see cref="MainMenuUi.Poll"/>: these screens do not show the
/// sidebar, whose bar element does that on the other menu screens) and, after a theme or runtime change, recomposes the SAME composer on
/// the next main-thread tick (never inside its own render): the elements re-bake their fonts and every typed text stays, so nothing is
/// rebuilt from scratch.
/// </summary>
internal sealed class MenuScreenWatcher : GuiElement
{
    private int seenVersion;
    private bool queued;

    public MenuScreenWatcher(ICoreClientAPI capi)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        seenVersion = MainMenuUi.Version;
    }

    /// <summary>The composer to recompose (set once it is built).</summary>
    public GuiComposer? Composer { get; set; }

    public override bool Focusable => false;

    public override void RenderInteractiveElements(float deltaTime)
    {
        try
        {
            if (!MainMenuUi.Poll(api, ref seenVersion) || queued || Composer is not { } composer)
            {
                return;
            }
            queued = true;
            api.Event.EnqueueMainThreadTask(() =>
            {
                queued = false;
                try
                {
                    composer.ReCompose();
                }
                catch (Exception ex)
                {
                    LoginScreensFeature.Warn("recomposing after a theme change", ex);
                }
            }, "betteruix-account-recompose");
        }
        catch (Exception ex)
        {
            LoginScreensFeature.Warn("watching the theme", ex);
        }
    }
}

/// <summary>
/// Vanilla's login <c>status</c> line (still a <see cref="GuiElementRichtext"/>: vanilla's <c>GetRichtext("status").SetNewText(text,
/// CairoFont.WhiteSmallishText())</c> keeps working). Before each compose every plain text component takes the theme face at the
/// <see cref="UixTextSize.Sm"/> size in the <c>label.muted</c> colour while the line is vanilla's "Connecting..." progress, in the
/// <c>label.danger</c> colour otherwise (vanilla only ever shows the progress or a login failure reason there); links keep their colour.
/// A failure here keeps vanilla's font for that compose (logged once by the feature).
/// </summary>
internal sealed class LoginStatusText : GuiElementRichtext
{
    private readonly Func<string, bool> isProgress;

    public LoginStatusText(ICoreClientAPI capi, RichTextComponentBase[] components, ElementBounds bounds, Func<string, bool> isProgress)
        : base(capi, components, bounds)
    {
        this.isProgress = isProgress;
    }

    /// <summary>The status font: theme face, <see cref="UixTextSize.Sm"/>, body weight, the class's text colour.</summary>
    public static CairoFont Font(UixTheme theme, string styleClass)
        => MainMenuUi.Font(theme.Typography.Sizes.Get(UixTextSize.Sm), theme.Typography.BodyWeight,
            UixStyleRegistry.Resolve(styleClass, theme).Normal.TextColor);

    public override void ComposeFor(ElementBounds bounds, Context ctx, ImageSurface surface)
    {
        try
        {
            Normalize();
        }
        catch (Exception ex)
        {
            LoginScreensFeature.Warn("status line font", ex);
        }
        base.ComposeFor(bounds, ctx, surface);
    }

    private void Normalize()
    {
        if (Components is null || Components.Length == 0)
        {
            return;
        }
        UixTheme theme = MainMenuUi.Theme;
        string text = "";
        foreach (RichTextComponentBase component in Components)
        {
            if (component is RichTextComponent plain)
            {
                text += plain.DisplayText;
            }
        }
        string styleClass = isProgress(text.Trim()) ? UixFormStyles.LabelMutedClass : UixFormStyles.LabelDangerClass;
        CairoFont themed = Font(theme, styleClass);
        foreach (RichTextComponentBase component in Components)
        {
            if (component is not RichTextComponent rich || rich.Font is not { } font)
            {
                continue;
            }
            if (component is LinkTextComponent)
            {
                // Links keep their colour; face and size follow the line.
                rich.Font = themed.Clone().WithColor(font.Color);
                continue;
            }
            rich.Font = themed.Clone();
        }
        CalcHeightAndPositions();
    }
}
