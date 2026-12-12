using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu.LoginScreens;

/// <summary>
/// The account screens' background: the <c>mainmenu.login.background</c> fill (<see cref="UixMainMenuStyles.LoginBackgroundClass"/>,
/// the art's edge colour) over the whole window, then the login background image (<see cref="LoginBackgroundImage"/>) at the home
/// screen's logo rect (whole canvas fit to the window, centred, never cropped; user decision 2026-12-09), both in front of vanilla's
/// animated menu background, then the card (<c>card.raised</c>,
/// <see cref="UixCardStyles.RaisedClass"/>) at this element's bounds, grown by <see cref="ExtraHeight"/> (the login status line, only
/// while it has text). Without the image (file missing or unreadable) the <c>mainmenu.home.scrim</c> overlay
/// (<see cref="UixMainMenuStyles.HomeScrimClass"/>) dims vanilla's background instead, as before. The window size is read at render
/// time, so a resize and a GUI-scale change keep the background full-window (the image is re-baked at the new art size); the card
/// bounds are recalculated by vanilla's recompose (<see cref="LoginCardBounds"/>, aligned bounds for the update card). Drawn before
/// every other element of the composer (Uix text fields draw at -0.01). Not interactive: nothing lies under the screen's composer.
/// </summary>
internal sealed class MenuCardBackdrop : UixElement
{
    private readonly LoginBackgroundImage background;

    public MenuCardBackdrop(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixMainMenuStyles.HomeScrimClass)
    {
        background = new LoginBackgroundImage(capi);
    }

    /// <summary>Extra card height below the bounds (GUI units), read every frame; null = none.</summary>
    public System.Func<float>? ExtraHeight { get; set; }

    /// <summary>Under the card's labels, fields and buttons (like <c>UixCard</c> and the Worlds modal card).</summary>
    public override double DrawOrder => -0.1;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        var window = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        // With the art: its edge-colour fill over the whole window, the art on top at the home logo's rect. Without it: the scrim.
        UixVisual fill = background.Available
            ? UixStyleRegistry.Resolve(UixMainMenuStyles.LoginBackgroundClass, theme).Normal
            : visual;
        // The fill only (a full-window fill has no corners, border or shadow), like the home layer's scrim.
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = window,
            FillFrom = fill.FillFrom,
            FillTo = fill.FillTo,
            Opacity = fill.Opacity,
        }, ZDepth);
        background.Render(api.Render.FrameWidth, api.Render.FrameHeight, ZDepth);
        UixVisual card = UixStyleRegistry.Resolve(UixCardStyles.RaisedClass, theme).Normal;
        float extra = ExtraHeight is { } more ? Math.Max(0f, more()) * scale : 0f;
        var rect = UixPixel.Snap(new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth,
            (float)Bounds.OuterHeight + extra));
        runtime.Shapes.Draw(card.ToShapeStyle(rect, theme, scale) with { Opacity = card.Opacity }, ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        background.Dispose();
    }
}

/// <summary>
/// The login background (<c>assets/betteruix/textures/gui/mainmenu/login-background.png</c> next to the mod dll, the user's art
/// 2026-12-09: like <see cref="MainMenuLogo"/>, read from the unpacked mod folder because mod assets are not in the asset manager before
/// the first world), decoded once per backdrop with vanilla's PNG path (<c>Platform.CreateBitmapFromPng</c> -> Cairo
/// <c>ImageSurface</c>, premultiplied per STYLE-GUIDE §5.4) and baked with Cairo's best filter at exactly the home screen's logo rect
/// (<see cref="UixLoginScreenLayout.ArtRect"/> = <see cref="UixMainMenuScreenLayout.LogoRect"/>: the whole canvas uniformly fit to the
/// window, centred, never cropped; user decision 2026-12-09: the welcome screen's scale), drawn at its whole-pixel position like
/// <see cref="MainMenuLogoRenderer"/>. The art is opaque; the window around it shows the caller's <c>mainmenu.login.background</c>
/// fill (the art's edge colour). Re-baked when the art size changes; the GUI scale does not matter (window pixels).
/// <see cref="Dispose"/> frees the texture and the decoded image. A missing / unreadable file logs once per process and draws nothing
/// (the caller falls back to the scrim).
/// </summary>
internal sealed class LoginBackgroundImage : IDisposable
{
    public const string RelativePath = "assets/betteruix/textures/gui/mainmenu/login-background.png";

    private static bool loggedMissing;

    private readonly ICoreClientAPI api;
    private ImageSurface? source;
    private bool attempted;
    private LoadedTexture? texture;
    private int width;
    private int height;

    public LoginBackgroundImage(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>The image file's full path, or null when the mod's location is unknown.</summary>
    public static string? FilePath
    {
        get
        {
            string location = typeof(LoginBackgroundImage).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : System.IO.Path.GetDirectoryName(location);
            return dir is null ? null : System.IO.Path.Combine(dir, RelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }
    }

    /// <summary>True when the image file is (or can be) loaded; loads it on first use.</summary>
    public bool Available => Source() is not null;

    /// <summary>Draws the image at its art rect in a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> px at depth
    /// <paramref name="z"/>; false (nothing drawn) without an image or for an empty window.</summary>
    public bool Render(int windowWidth, int windowHeight, float z)
    {
        if (Source() is not { } image)
        {
            return false;
        }
        UixRect art = UixLoginScreenLayout.ArtRect(windowWidth, windowHeight, image.Width, image.Height);
        int w = (int)UixPixel.RoundHalfUp(art.Width);
        int h = (int)UixPixel.RoundHalfUp(art.Height);
        if (w <= 0 || h <= 0)
        {
            return false;
        }
        if (texture is null || w != width || h != height)
        {
            texture?.Dispose();
            texture = Bake(image, w, h);
            width = w;
            height = h;
        }
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(art.X), UixPixel.RoundHalfUp(art.Y),
            texture.Width, texture.Height, z);
        return true;
    }

    private LoadedTexture Bake(ImageSurface image, int w, int h)
    {
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using (var ctx = new Context(surface))
        {
            // One factor for both axes (contain), centred, like MainMenuLogo.CreateTexture: the aspect ratio holds even when the
            // rounded size differs from it by a fraction of a pixel.
            double k = Math.Min(w / (double)image.Width, h / (double)image.Height);
            ctx.Translate((w - image.Width * k) / 2.0, (h - image.Height * k) / 2.0);
            ctx.Scale(k, k);
            using var pattern = new SurfacePattern(image);
            // Best like the home logo (one bake per art size): the same art at the same scale looks the same on both screens.
            pattern.Filter = Filter.Best;
            ctx.SetSource(pattern);
            ctx.Paint();
        }
        var baked = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref baked);
        return baked;
    }

    private ImageSurface? Source()
    {
        if (attempted)
        {
            return source;
        }
        attempted = true;
        string? path = FilePath;
        if (path is null || !System.IO.File.Exists(path))
        {
            LogOnce("[BetterUIX] Login background not found at {0}; the account screens dim the menu background instead.", path ?? RelativePath);
            return null;
        }
        try
        {
            byte[] data = System.IO.File.ReadAllBytes(path);
            Vintagestory.API.Common.BitmapRef bitmap = Vintagestory.Client.ScreenManager.Platform.CreateBitmapFromPng(data, data.Length);
            ImageSurface surface;
            try
            {
                surface = new ImageSurface(Format.Argb32, bitmap.Width, bitmap.Height);
                surface.Image(bitmap, 0, 0, bitmap.Width, bitmap.Height);
            }
            finally
            {
                bitmap.Dispose();
            }
            Premultiply(surface);
            source = surface;
        }
        catch (Exception ex)
        {
            LogOnce("[BetterUIX] Login background could not be loaded from {0}; the account screens dim the menu background instead: {1}",
                path, ex.Message);
        }
        return source;
    }

    /// <summary>The decoder yields straight alpha (STYLE-GUIDE §5.4); premultiplied before any scaling or upload.</summary>
    private static void Premultiply(ImageSurface surface)
    {
        surface.Flush();
        int stride = surface.Stride;
        var pixels = new byte[stride * surface.Height];
        System.Runtime.InteropServices.Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        if (UixPixelAlpha.Premultiply(pixels, surface.Width, surface.Height, stride) > 0)
        {
            System.Runtime.InteropServices.Marshal.Copy(pixels, 0, surface.DataPtr, pixels.Length);
            surface.MarkDirty();
        }
    }

    private static void LogOnce(string format, params object[] args)
    {
        if (loggedMissing)
        {
            return;
        }
        loggedMissing = true;
        MainMenuHost.Logger.Notification(format, args);
    }

    public void Dispose()
    {
        texture?.Dispose();
        texture = null;
        source?.Dispose();
        source = null;
        attempted = false;
        width = height = 0;
    }
}

/// <summary>
/// The login card's bounds: fixed size, placed on every <see cref="CalcWorldBounds"/> (vanilla's compose and its recompose after a window
/// resize or a GUI-scale change) at <see cref="UixLoginScreenLayout.LoginCardPosition"/> in its parent (the composer's full-window
/// bounds), so no rebuild key is needed (STYLE-GUIDE §9.4, DES-0012 c22's alignment alternative). The position is rounded to whole
/// device pixels once here (R9); the children are fixed offsets from it.
/// </summary>
internal sealed class LoginCardBounds : ElementBounds
{
    public LoginCardBounds(float width, float height)
    {
        Alignment = EnumDialogArea.None;
        BothSizing = ElementSizing.Fixed;
        fixedWidth = width;
        fixedHeight = height;
    }

    public override void CalcWorldBounds()
    {
        base.CalcWorldBounds();
        if (ParentBounds is not { } parent)
        {
            return;
        }
        float scale = MainMenuUi.GuiScale;
        (float x, float y) = UixLoginScreenLayout.LoginCardPosition((float)parent.InnerWidth / scale, (float)parent.InnerHeight / scale,
            (float)fixedWidth, (float)fixedHeight);
        absMarginX = UixPixel.RoundHalfUp(x * scale);
        absMarginY = UixPixel.RoundHalfUp(y * scale);
    }
}

/// <summary>
/// Draws nothing; once per frame keeps the menu runtime and theme current (<see cref="MainMenuUi.Poll"/>: these screens do not show the
/// sidebar, whose bar element does that on the other menu screens) and, after a theme or runtime change, recomposes the SAME composer on
/// the next main-thread tick (never inside its own render): the elements re-bake their fonts and every typed text stays, so nothing is
/// rebuilt from scratch.
/// </summary>
internal sealed class MenuScreenWatcher : UixPassiveElement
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
/// A failure here keeps vanilla's font for that compose (logged once by the feature). <see cref="ContentHeight"/> is the drawn text's
/// height (0 while the line is empty): the card grows by it below the buttons (<see cref="UixLoginScreenLayout.StatusExtraHeight"/>).
/// </summary>
internal sealed class LoginStatusText : GuiElementRichtext
{
    private readonly System.Func<string, bool> isProgress;

    public LoginStatusText(ICoreClientAPI capi, RichTextComponentBase[] components, ElementBounds bounds, System.Func<string, bool> isProgress)
        : base(capi, components, bounds)
    {
        this.isProgress = isProgress;
    }

    /// <summary>Height of the text at the last compose (GUI units); 0 while the line shows no text.</summary>
    public float ContentHeight { get; private set; }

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
        try
        {
            ContentHeight = PlainText().Trim().Length > 0 ? (float)(TotalHeight / MainMenuUi.GuiScale) : 0f;
        }
        catch (Exception ex)
        {
            ContentHeight = 0f;
            LoginScreensFeature.Warn("status line height", ex);
        }
        base.ComposeFor(bounds, ctx, surface);
    }

    /// <summary>The line's plain text (links and other components left out).</summary>
    private string PlainText()
    {
        string text = "";
        if (Components is null)
        {
            return text;
        }
        foreach (RichTextComponentBase component in Components)
        {
            if (component is RichTextComponent plain)
            {
                text += plain.DisplayText;
            }
        }
        return text;
    }

    private void Normalize()
    {
        if (Components is null || Components.Length == 0)
        {
            return;
        }
        UixTheme theme = MainMenuUi.Theme;
        string text = PlainText();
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
