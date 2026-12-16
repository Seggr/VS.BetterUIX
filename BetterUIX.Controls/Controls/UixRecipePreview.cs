using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>What a recipe preview shows (<see cref="UixRecipePreviewContent"/>).</summary>
public enum UixRecipePreviewKind
{
    /// <summary>No recipe text: the preview shows its empty hint (e.g. "Add ingredients") in the muted colour.</summary>
    Empty,

    /// <summary>A recipe the machine will make (e.g. "Will create 4 servings of dough"), in the well's text colour.</summary>
    Recipe,

    /// <summary>The ingredients match a recipe but cannot make it (e.g. wrong ratios): the text in the warning colour.</summary>
    Error,
}

/// <summary>
/// The parsed content of a machine's recipe text: what to show (<see cref="Kind"/>), whether the input is locked (shown as a small
/// badge, not as text) and the text itself without any lock marker.
/// </summary>
public readonly record struct UixRecipePreviewContent(UixRecipePreviewKind Kind, bool Locked, string Text)
{
    /// <summary>Nothing to show, unlocked.</summary>
    public static UixRecipePreviewContent Empty { get; } = new(UixRecipePreviewKind.Empty, false, "");
}

/// <summary>Inner geometry of a recipe preview well (render pixels): the text box and the lock badge (when shown).</summary>
/// <param name="Text">Where the text wraps and is centred vertically.</param>
/// <param name="Badge">The lock badge (empty when <paramref name="HasBadge"/> is false).</param>
/// <param name="HasBadge">Whether the badge is shown.</param>
public readonly record struct UixRecipePreviewGeometry(UixRect Text, UixRect Badge, bool HasBadge);

/// <summary>
/// Pure geometry of the recipe preview (<see cref="UixRecipePreview"/>): the text sits inside the well with <see cref="PaddingX"/> /
/// <see cref="PaddingY"/>; when locked, the badge sits at the right end, vertically centred, and the text wraps <see cref="BadgeGap"/>
/// before it. Inputs and outputs in render pixels; the constants are unscaled and multiplied by the GUI scale.
/// </summary>
public static class UixRecipePreviewLayout
{
    /// <summary>Horizontal padding inside the well (unscaled).</summary>
    public const float PaddingX = 8f;

    /// <summary>Vertical padding inside the well (unscaled).</summary>
    public const float PaddingY = 6f;

    /// <summary>Gap between the text and the lock badge (unscaled).</summary>
    public const float BadgeGap = 6f;

    /// <summary>
    /// The text box and badge in <paramref name="well"/> (render px). The badge (<paramref name="badgeWidth"/> x
    /// <paramref name="badgeHeight"/> render px) is laid out only when <paramref name="locked"/> and both sizes are positive; it is
    /// clamped to the inner width. Non-finite inputs count as 0; sizes never go negative. Edges are whole pixels (floor).
    /// </summary>
    public static UixRecipePreviewGeometry Compute(UixRect well, float badgeWidth, float badgeHeight, bool locked, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float x = Finite(well.X);
        float y = Finite(well.Y);
        float w = Math.Max(0f, Finite(well.Width));
        float h = Math.Max(0f, Finite(well.Height));
        float padX = Math.Min(MathF.Floor(PaddingX * s), MathF.Floor(w * 0.5f));
        float padY = Math.Min(MathF.Floor(PaddingY * s), MathF.Floor(h * 0.5f));
        float left = x + padX;
        float top = y + padY;
        float right = x + w - padX;
        float innerHeight = Math.Max(0f, h - 2f * padY);
        float bw = Math.Max(0f, Finite(badgeWidth));
        float bh = Math.Max(0f, Finite(badgeHeight));
        if (!locked || bw <= 0f || bh <= 0f)
        {
            return new UixRecipePreviewGeometry(new UixRect(left, top, Math.Max(0f, right - left), innerHeight), default, false);
        }
        bw = Math.Min(MathF.Ceiling(bw), Math.Max(0f, right - left));
        bh = Math.Min(MathF.Ceiling(bh), innerHeight);
        var badge = new UixRect(right - bw, top + MathF.Floor((innerHeight - bh) * 0.5f), bw, bh);
        float textRight = Math.Max(left, badge.X - MathF.Floor(BadgeGap * s));
        return new UixRecipePreviewGeometry(new UixRect(left, top, textRight - left, innerHeight), badge, true);
    }

    /// <summary>
    /// Top of a text block of <paramref name="textHeight"/> render px in <paramref name="text"/>: vertically centred (floor) when it fits,
    /// else at the top (the text box's own top edge).
    /// </summary>
    public static float TextTop(UixRect text, float textHeight)
    {
        float room = Finite(text.Height);
        float height = Finite(textHeight);
        return Finite(text.Y) + (height < room ? MathF.Floor((room - height) * 0.5f) : 0f);
    }

    /// <summary>Whether the wrapped text (<paramref name="textHeight"/> render px) overflows the text box and must use the smaller size.</summary>
    public static bool NeedsSmallText(float textHeight, float roomHeight) => Finite(textHeight) > Finite(roomHeight);

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}

/// <summary>
/// The style classes of the recipe preview (<see cref="UixRecipePreview"/>), registered in <see cref="UixStyleRegistry"/> so a style
/// document (playground Style exporter) can restyle them:
/// <list type="bullet">
/// <item><c>recipe.preview</c> (<see cref="PreviewClass"/>): the inset well (fill, border, radius) and the recipe text colour.</item>
/// <item><c>recipe.preview.error</c> (<see cref="ErrorClass"/>): the well while the text is a recipe error; its text colour (warning) is the
/// error text colour.</item>
/// </list>
/// Reused classes: the empty hint text takes <c>label.muted</c>'s text colour, the lock badge is a <c>badge.info</c>. Playground:
/// <c>.uix-recipe-preview</c> (<c>data-uix-style="recipe.preview"</c> / <c>"recipe.preview.error"</c>).
/// </summary>
public static class UixRecipePreviewStyles
{
    public const string PreviewClass = "recipe.preview";
    public const string ErrorClass = "recipe.preview.error";

    /// <summary>The lock badge class (reused): <c>badge.info</c>.</summary>
    public static string BadgeClass => UixFeedbackStyles.BadgeClass(UixBadgeVariant.Info);

    /// <summary>The empty hint's text class (reused): <c>label.muted</c>.</summary>
    public const string HintClass = UixFormStyles.LabelMutedClass;

    /// <summary>Every class of this file, in registration order.</summary>
    public static readonly string[] AllClasses = { PreviewClass, ErrorClass };

    /// <summary>Registers the classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(PreviewClass, theme => Preview(theme, error: false));
        UixStyleRegistry.Register(ErrorClass, theme => Preview(theme, error: true));
    }

    /// <summary>
    /// The well: the input well fill (<see cref="UixFormStyles.WellFill"/>), a 1 px border, radius md (the <c>hotkey.well</c> look without
    /// hover, it is read-only); text colour = text (<paramref name="error"/>: warning). Uniform states, disabled at the form disabled opacity.
    /// </summary>
    public static UixStateStyles Preview(UixTheme theme, bool error)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = error ? c.Warning : c.Text,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(UixFormStyles.WellFill(c));
        return new UixStateStyles(normal, normal, normal, normal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>The well class for a content kind (<see cref="UixRecipePreviewKind.Error"/>: <see cref="ErrorClass"/>).</summary>
    public static string WellClass(UixRecipePreviewKind kind) => kind == UixRecipePreviewKind.Error ? ErrorClass : PreviewClass;
}

/// <summary>
/// A read-only recipe preview: an inset well (<c>recipe.preview</c>) showing a machine's recipe text, read every frame from
/// <paramref name="source"/> (e.g. the hidden <c>"outputText"</c> dynamic text a mod writes into) and parsed by <paramref name="parse"/>.
/// The text wraps inside the well and is vertically centred (sm, xs when it would overflow); a recipe error turns the well to
/// <c>recipe.preview.error</c> (warning text); a locked input shows a small <c>badge.info</c> instead of the mod's "(Locked)" text; no text
/// shows the localised empty hint in <c>label.muted</c>. Never takes a press (not clickable).
/// </summary>
public sealed class UixRecipePreview : UixElement
{
    private readonly Func<string?> source;
    private readonly Func<string?, UixRecipePreviewContent> parse;
    private readonly UixTextTexture text;
    private readonly UixTextTexture badge;
    private string? lastRaw;
    private bool parsed;
    private bool dirty = true;
    private UixTheme? builtTheme;
    private int builtGeneration = -1;
    private int builtScaleKey;
    private UixRecipePreviewGeometry geometry;

    /// <param name="capi">The client API.</param>
    /// <param name="bounds">The well.</param>
    /// <param name="source">The raw recipe text (polled every frame; only a change regenerates the textures).</param>
    /// <param name="parse">Raw text to content (pure; e.g. <c>UixMixingBowlCompat.ParsePreview</c>).</param>
    /// <param name="emptyText">Localised hint shown when there is no recipe text.</param>
    /// <param name="lockedText">Localised lock badge label.</param>
    public UixRecipePreview(ICoreClientAPI capi, ElementBounds bounds, Func<string?> source, Func<string?, UixRecipePreviewContent> parse,
        string emptyText, string lockedText)
        : base(capi, bounds, UixRecipePreviewStyles.PreviewClass)
    {
        this.source = source ?? throw new ArgumentNullException(nameof(source));
        this.parse = parse ?? throw new ArgumentNullException(nameof(parse));
        EmptyText = emptyText ?? "";
        LockedText = lockedText ?? "";
        text = new UixTextTexture(capi);
        badge = new UixTextTexture(capi);
    }

    /// <summary>The hint shown when there is no recipe text.</summary>
    public string EmptyText { get; }

    /// <summary>The lock badge label.</summary>
    public string LockedText { get; }

    /// <summary>The content currently shown (parsed from the last source text).</summary>
    public UixRecipePreviewContent Content { get; private set; } = UixRecipePreviewContent.Empty;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        dirty = true;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        if (Refresh(theme))
        {
            // The well class changed with the content: draw this frame with the new class already.
            visual = ResolveStyles(theme).Normal;
        }
        DrawShape(runtime, visual);
        float scale = GuiScale;
        if (geometry.HasBadge && !badge.IsEmpty)
        {
            UixVisual b = UixStyleRegistry.Resolve(UixRecipePreviewStyles.BadgeClass, theme).Normal;
            runtime.Shapes.Draw(b.ToShapeStyle(geometry.Badge, theme, scale), ZDepth);
            float bx = UixPixel.RoundHalfUp(geometry.Badge.CenterX - badge.Width * 0.5f);
            float by = UixPixel.RoundHalfUp(geometry.Badge.CenterY - badge.Height * 0.5f);
            badge.Render(bx, by, b.TextColor.MultiplyAlpha(b.Opacity * visual.Opacity), ZDepth);
        }
        if (!text.IsEmpty)
        {
            UixColor color = visual.TextColor;
            if (Content.Kind == UixRecipePreviewKind.Empty)
            {
                UixVisual hint = UixStyleRegistry.Resolve(UixRecipePreviewStyles.HintClass, theme).Normal;
                color = hint.TextColor.MultiplyAlpha(hint.Opacity);
            }
            text.Render(geometry.Text.X, UixRecipePreviewLayout.TextTop(geometry.Text, text.Height), color.MultiplyAlpha(visual.Opacity), ZDepth);
        }
    }

    /// <summary>
    /// Re-reads the source; regenerates the textures when the text, theme, style registry, GUI scale or bounds changed. Returns whether
    /// the well class changed.
    /// </summary>
    private bool Refresh(UixTheme theme)
    {
        string? raw;
        try
        {
            raw = source();
        }
        catch (Exception)
        {
            raw = null;
        }
        float scale = GuiScale;
        int scaleKey = (int)Math.Round(scale * 100f);
        int generation = UixStyleRegistry.Generation;
        bool textChanged = !parsed || !string.Equals(raw, lastRaw, StringComparison.Ordinal);
        if (!textChanged && !dirty && ReferenceEquals(theme, builtTheme) && generation == builtGeneration && scaleKey == builtScaleKey)
        {
            return false;
        }
        bool classChanged = false;
        if (textChanged)
        {
            lastRaw = raw;
            parsed = true;
            Content = parse(raw);
            string wellClass = UixRecipePreviewStyles.WellClass(Content.Kind);
            if (StyleClass != wellClass)
            {
                StyleClass = wellClass;
                classChanged = true;
            }
        }
        dirty = false;
        builtTheme = theme;
        builtGeneration = generation;
        builtScaleKey = scaleKey;

        float badgeWidth = 0f;
        float badgeHeight = 0f;
        if (Content.Locked && LockedText.Length > 0)
        {
            (double w, double h) = UixBadge.Measure(LockedText, UixBadgeVariant.Info, theme: theme);
            badgeWidth = (float)(w * scale);
            badgeHeight = (float)(h * scale);
            badge.Generate(LockedText, UixBadge.Font(theme));
        }
        geometry = UixRecipePreviewLayout.Compute(LayoutRect, badgeWidth, badgeHeight, Content.Locked, scale);

        string shown = Content.Kind == UixRecipePreviewKind.Empty ? EmptyText : Content.Text;
        int wrap = Math.Max(1, (int)MathF.Floor(geometry.Text.Width));
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);
        if (UixRecipePreviewLayout.NeedsSmallText(UixTextTexture.Measure(shown, font, wrap).Height, geometry.Text.Height))
        {
            font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight);
        }
        text.Generate(shown, font, wrap);
        return classChanged;
    }

    public override void Dispose()
    {
        base.Dispose();
        text.Dispose();
        badge.Dispose();
    }
}
