using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The slowly scrolling credits of the main menu's home screen (<see cref="UixVanillaUiConfig.ReplaceMainMenu"/>). Two sources:
/// <list type="bullet">
/// <item>The game's own credits (<see cref="Lines"/>): the VTML string literal that <c>GuiScreenCredits</c>' constructor stores in its
/// private <c>credits</c> field is read from the constructor's IL (no screen is created, nothing is patched) and parsed by
/// <see cref="UixCreditsText"/> (headings and names, roles dropped). Drawn by <see cref="MainMenuCreditsRenderer"/> as the plain list
/// when <see cref="UixVanillaUiConfig.ShowMovieCredits"/> is off.</item>
/// <item>The movie credits (<see cref="MovieLines"/>, <see cref="UixVanillaUiConfig.ShowMovieCredits"/> on, FEAT-0057 c6): the curated
/// data file next to the mod dll (<see cref="UixCreditsData.RelativePath"/>, read like <see cref="MainMenuLogo"/>: mod assets are not
/// in the asset manager before the first world), parsed by <see cref="UixCreditsData"/> and flattened by
/// <see cref="UixCreditsMovieLayout.Lines"/>. A missing, unreadable, invalid or empty file (or an unsupported version) logs one
/// warning and falls back to the game's credits in the same look (<see cref="UixCreditsMovieLayout.FromVanilla"/>). Drawn by
/// <see cref="MainMenuMovieCreditsRenderer"/>.</item>
/// </list>
/// Both draw in the column at the right edge (<see cref="UixMainMenuScreenLayout"/>), on the home screen only (<see cref="MainMenuHomePatch"/>).
/// </summary>
internal static class MainMenuCredits
{
    public const string Name = "main menu credits";

    private static IReadOnlyList<UixCreditsMovieLine> movieLines = Array.Empty<UixCreditsMovieLine>();
    private static bool movieAttempted;
    private static bool movieEnabled;

    /// <summary>The game's parsed credit lines (empty until <see cref="Load"/> found them).</summary>
    public static IReadOnlyList<UixCreditLine> Lines { get; private set; } = Array.Empty<UixCreditLine>();

    /// <summary>The movie-credits lines (empty when <see cref="UixVanillaUiConfig.ShowMovieCredits"/> is off or nothing was found).</summary>
    public static IReadOnlyList<UixCreditsMovieLine> MovieLines => movieEnabled ? movieLines : Array.Empty<UixCreditsMovieLine>();

    /// <summary>The data file's full path, or null when the mod's location is unknown.</summary>
    public static string? DataFilePath
    {
        get
        {
            string location = typeof(MainMenuCredits).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : System.IO.Path.GetDirectoryName(location);
            return dir is null ? null : System.IO.Path.Combine(dir, UixCreditsData.RelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }
    }

    /// <summary>
    /// Reads and parses the game's credits once and, with <paramref name="movie"/>, the movie credits once per game run (the data
    /// file, or the fallback); false (logged) when there is nothing to show.
    /// </summary>
    public static bool Load(ILogger logger, bool movie)
    {
        bool vanilla = LoadVanilla(logger);
        movieEnabled = movie;
        if (movie && !movieAttempted)
        {
            movieAttempted = true;
            movieLines = LoadMovie(logger);
        }
        return vanilla || MovieLines.Count > 0;
    }

    /// <summary>The movie lines from the data file, or (one warning) the game's credits in the movie look.</summary>
    private static IReadOnlyList<UixCreditsMovieLine> LoadMovie(ILogger logger)
    {
        string reason;
        try
        {
            string? path = DataFilePath;
            if (path is null || !File.Exists(path))
            {
                reason = $"'{path ?? UixCreditsData.RelativePath}' is missing";
            }
            else
            {
                UixCreditsData? data = UixCreditsData.Parse(File.ReadAllText(path));
                if (data is null)
                {
                    reason = $"'{path}' is not a valid credits document";
                }
                else if (!data.IsSupported)
                {
                    reason = $"'{path}' has version {data.Version}, expected {UixCreditsData.SupportedVersion}";
                }
                else
                {
                    IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(data);
                    if (lines.Count > 0)
                    {
                        logger.Notification("[BetterUIX] {0}: {1} movie-credits lines from {2}.", Name, lines.Count, path);
                        return lines;
                    }
                    reason = $"'{path}' names no one";
                }
            }
        }
        catch (Exception ex)
        {
            reason = $"reading the credits data file failed ({ex.Message})";
        }
        IReadOnlyList<UixCreditsMovieLine> fallback = UixCreditsMovieLayout.FromVanilla(Lines);
        logger.Warning("[BetterUIX] {0}: {1}; showing the game's credits ({2} lines) instead.", Name, reason, fallback.Count);
        return fallback;
    }

    private static bool LoadVanilla(ILogger logger)
    {
        if (Lines.Count > 0)
        {
            return true;
        }
        try
        {
            IReadOnlyList<UixCreditLine> parsed = UixCreditsText.Parse(ReadVanillaCredits(logger));
            if (parsed.Count == 0)
            {
                logger.Warning("[BetterUIX] {0}: no credit names found in GuiScreenCredits; no credits.", Name);
                return false;
            }
            Lines = parsed;
            logger.Notification("[BetterUIX] {0}: {1} lines from the game's credits.", Name, parsed.Count);
            return true;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] {0}: reading the game's credits failed; no credits: {1}", Name, ex.Message);
            return false;
        }
    }

    /// <summary>The VTML literal stored into <c>GuiScreenCredits.credits</c> by its constructor (field initialiser), or null.</summary>
    private static string? ReadVanillaCredits(ILogger logger)
    {
        FieldInfo? field = AccessTools.Field(typeof(GuiScreenCredits), "credits");
        if (field?.FieldType != typeof(string))
        {
            logger.Warning("[BetterUIX] {0}: GuiScreenCredits.credits was not found.", Name);
            return null;
        }
        foreach (ConstructorInfo ctor in AccessTools.GetDeclaredConstructors(typeof(GuiScreenCredits)))
        {
            if (ctor.IsStatic)
            {
                continue;
            }
            List<CodeInstruction> il = PatchProcessor.GetOriginalInstructions(ctor);
            for (int i = 0; i + 1 < il.Count; i++)
            {
                if (il[i].opcode == OpCodes.Ldstr && il[i].operand is string text
                    && il[i + 1].opcode == OpCodes.Stfld && il[i + 1].operand is FieldInfo stored && stored == field)
                {
                    return text;
                }
            }
        }
        logger.Warning("[BetterUIX] {0}: GuiScreenCredits' constructor does not store a string literal in 'credits'.", Name);
        return null;
    }
}

/// <summary>
/// The credits roll's clock (STYLE-GUIDE 12): advances by the frame time (capped at <see cref="MaxFrameSeconds"/>, so a home screen
/// that was hidden resumes where it was) only while the theme's continuous motion is on (<see cref="UixMotion.AdvanceContinuous"/>);
/// with motion off it rests at 0, the roll's start (the first lines just below the top fade).
/// </summary>
internal struct MainMenuCreditsClock
{
    private const float MaxFrameSeconds = 0.25f;

    private long lastMs;
    private bool started;
    private float seconds;

    /// <summary>The roll's time in seconds after this frame.</summary>
    public float Advance(UixMotion motion)
    {
        long now = ScreenManager.Platform.EllapsedMs;
        float delta = started ? Math.Clamp((now - lastMs) / 1000f, 0f, MaxFrameSeconds) : 0f;
        started = true;
        lastMs = now;
        seconds = motion.AdvanceContinuous(seconds, delta);
        return seconds;
    }
}

/// <summary>
/// The plain credits list (<see cref="UixVanillaUiConfig.ShowMovieCredits"/> off; drawn by <see cref="MainMenuHomePatch"/> before
/// vanilla's home screen, screen pixels): the visible lines scroll up (<see cref="MainMenuCreditsClock"/>: still while motion is off)
/// and fade at both edges per <see cref="UixCreditsRoll"/>, centred in the column. Each line is a vanilla text texture in
/// its <c>mainmenu.credits.*</c> colour with the class's text outline (<see cref="UixTextOutline"/>, black by default:
/// <see cref="UixCreditsOutline"/>), made when it scrolls into view and freed when it leaves (about 20 live); a GUI scale, theme or
/// column width change frees them all. A line wider than the column is fitted as a display label (TY-06, D6: shrinks by at most 15 %,
/// never below <c>sm</c>, then ends in the ellipsis; no tooltip on the scrolling roll) instead of overflowing the column. Any exception
/// logs once and stops the credits for the session.
/// </summary>
internal sealed class MainMenuCreditsRenderer : IDisposable
{
    private const float Z = MainMenuLogoRenderer.CreditsZ;
    private static bool disabled;

    private readonly ICoreClientAPI api;
    private readonly IReadOnlyList<UixCreditLine> lines;
    private readonly Dictionary<int, LoadedTexture> textures = new();
    private readonly List<int> evict = new();
    private readonly Vec4f tint = new(1f, 1f, 1f, 1f);
    private float[] tops = Array.Empty<float>();
    private float topsScale;
    private float texturesWidth;
    private MainMenuCreditsClock clock;
    private UixTheme? theme;

    public MainMenuCreditsRenderer(ICoreClientAPI api, IReadOnlyList<UixCreditLine> lines)
    {
        this.api = api;
        this.lines = lines;
    }

    /// <summary>Lets the credits draw again (patches re-applied).</summary>
    public static void Reset() => disabled = false;

    /// <summary>Draws the credits into <paramref name="viewport"/> (screen pixels); nothing for an empty viewport.</summary>
    public void Render(UixRect viewport)
    {
        if (disabled || lines.Count == 0 || viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return;
        }
        try
        {
            Draw(viewport);
        }
        catch (Exception ex)
        {
            disabled = true;
            DisposeTextures();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the credits failed; no credits this session: {1}", MainMenuCredits.Name, ex);
        }
    }

    private void Draw(UixRect viewport)
    {
        // The lines are drawn with a fade tint: without the menu quad fix vanilla's menu renders every tinted texture black.
        MainMenuApiFixes.Ensure(api);
        UixTheme current = MainMenuHost.Theme;
        float scale = MainMenuUi.GuiScale;
        if (!ReferenceEquals(current, theme) || scale != topsScale)
        {
            DisposeTextures();
            theme = current;
            tops = UixCreditsRoll.LineTops(lines, scale);
            topsScale = scale;
        }
        if (viewport.Width != texturesWidth)
        {
            // The lines are fitted to the column width: a new width re-fits them.
            DisposeTextures();
            texturesWidth = viewport.Width;
        }
        if (tops.Length == 0)
        {
            return;
        }
        float height = viewport.Height;
        float fade = UixCreditsRoll.FadeHeight * scale;
        float contentTop = UixCreditsRoll.ContentTop(clock.Advance(current.Motion), UixCreditsRoll.ScrollSpeed * scale, tops[^1], height, fade);
        (int first, int end) = UixCreditsRoll.VisibleRange(tops, contentTop, height);

        evict.Clear();
        foreach (int index in textures.Keys)
        {
            if (index < first || index >= end)
            {
                evict.Add(index);
            }
        }
        foreach (int index in evict)
        {
            textures[index].Dispose();
            textures.Remove(index);
        }

        UixVisual nameVisual = UixStyleRegistry.Resolve(UixMainMenuStyles.CreditsNameClass, current).Normal;
        UixVisual headingVisual = UixStyleRegistry.Resolve(UixMainMenuStyles.CreditsHeadingClass, current).Normal;
        // The classes' border fields are the text outline (black by default, UixCreditsOutline): legible over the busy background.
        UixTextOutline nameOutline = UixTextOutline.Of(nameVisual, scale);
        UixTextOutline headingOutline = UixTextOutline.Of(headingVisual, scale);
        float left = viewport.X;
        float width = viewport.Width;
        float top0 = viewport.Y;
        for (int i = first; i < end; i++)
        {
            UixCreditLine line = lines[i];
            bool heading = line.Kind == UixCreditLineKind.Heading;
            UixVisual visual = heading ? headingVisual : nameVisual;
            UixTextOutline outline = heading ? headingOutline : nameOutline;
            float lineHeight = UixCreditsRoll.LineHeight(line.Kind) * scale;
            float y = contentTop + tops[i];
            float alpha = UixCreditsRoll.FadeAlpha(y + lineHeight / 2f, height, fade) * Math.Clamp(visual.Opacity, 0f, 1f);
            if (alpha <= 0.004f)
            {
                continue;
            }
            if (!textures.TryGetValue(i, out LoadedTexture? texture))
            {
                // The stroked texture is padded by the outline on every side (vanilla pads a stroked font's texture): fit the glyphs
                // into the column minus that padding so the outline stays inside it too.
                UixFittedText fit = Fit(line.Text, heading, Math.Max(0f, width - 2f * outline.Padding));
                texture = api.Gui.TextTexture.GenTextTexture(fit.Text, outline.ApplyTo(Font(visual, heading, fit.FontSize)));
                textures[i] = texture;
            }
            // Premultiplied texture: fade all four channels.
            tint.Set(alpha, alpha, alpha, alpha);
            float x = UixPixel.RoundHalfUp(left + (width - texture.Width) / 2f);
            float top = UixPixel.RoundHalfUp(top0 + y + (lineHeight - texture.Height) / 2f);
            api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x, top, texture.Width, texture.Height, Z, tint);
        }
    }

    private static float FontSize(bool heading) => heading ? UixCreditsRoll.HeadingFontSize : UixCreditsRoll.NameFontSize;

    private static UixFontWeight Weight(bool heading)
    {
        UixTypography typography = MainMenuUi.Theme.Typography;
        return heading ? typography.HeadingWeight : typography.BodyWeight;
    }

    /// <summary>A line fitted to the column (<see cref="UixTextFit.DisplayLabel"/>, render px): shrink <= 15 % (floor sm), then the ellipsis.</summary>
    private static UixFittedText Fit(string text, bool heading, float width)
    {
        UixFontWeight weight = Weight(heading);
        return UixTextFit.DisplayLabel(text, width, FontSize(heading), MainMenuUi.Theme.Typography.Sizes.Sm,
            (s, size) => UixTextTexture.Measure(s, MainMenuUi.Font(size, weight)).Width);
    }

    private static CairoFont Font(in UixVisual visual, bool heading, float size)
    {
        // TY-04: the theme face (UixFonts), heading weight for headings.
        CairoFont font = MainMenuUi.Font(size, Weight(heading));
        font.Color = visual.TextColor.ToDoubles();
        return font;
    }

    private void DisposeTextures()
    {
        foreach (LoadedTexture texture in textures.Values)
        {
            texture.Dispose();
        }
        textures.Clear();
    }

    public void Dispose() => DisposeTextures();
}

/// <summary>
/// The movie-credits column (<see cref="UixVanillaUiConfig.ShowMovieCredits"/> on, FEAT-0057 c6; drawn by <see cref="MainMenuHomePatch"/>
/// before vanilla's home screen, screen pixels). <see cref="UixCreditsMovieLayout.Layout"/> lays the lines out once per theme, GUI
/// scale, column width and mode (wide: role and name side by side; narrow, <see cref="UixMainMenuCreditsMode.Narrow"/>: each role
/// stacked over its names, both centred; measured at each part's theme font: <see cref="UixCreditsMovieSize"/>, <see cref="UixCreditsMovieWeight"/>);
/// the content scrolls up and loops per <see cref="UixCreditsRoll.ContentTop"/> (start just below the top fade band,
/// <see cref="MainMenuCreditsClock"/>: still while motion is off) and every visible line gets its own opacity from the linear fade band
/// (<see cref="UixCreditsMovieLayout.BandAlpha"/>, applied as the draw tint, never baked into a style). Each text part is a vanilla
/// text texture in its <c>mainmenu.credits.*</c> colour and text outline (<see cref="UixMainMenuStyles.CreditsClass"/>,
/// <see cref="UixTextOutline"/>; black by default, <see cref="UixCreditsOutline"/>), made when its line scrolls into
/// view and freed when it leaves. Any exception logs once and stops the credits for the session.
/// </summary>
internal sealed class MainMenuMovieCreditsRenderer : IDisposable
{
    private const float Z = MainMenuLogoRenderer.CreditsZ;
    private const int PartCount = 6;
    private static bool disabled;

    private readonly ICoreClientAPI api;
    private readonly IReadOnlyList<UixCreditsMovieLine> lines;
    private readonly Dictionary<int, Segment[]> textures = new();
    private readonly List<int> evict = new();
    private readonly List<Segment> build = new();
    private readonly Vec4f tint = new(1f, 1f, 1f, 1f);
    private readonly CairoFont[] fonts = new CairoFont[PartCount];
    private readonly float[] opacity = new float[PartCount];
    private readonly int[] outlinePadding = new int[PartCount];
    private UixCreditsMovieColumn? column;
    private (UixTheme? Host, UixTheme? Ui, float Scale, float Width, bool Stacked) key;
    private MainMenuCreditsClock clock;

    /// <summary>One text texture of a line, at (<see cref="X"/>, <see cref="Y"/>) from the column's left edge and the line's top.</summary>
    private readonly record struct Segment(LoadedTexture Texture, UixCreditsMoviePart Part, float X, float Y);

    public MainMenuMovieCreditsRenderer(ICoreClientAPI api, IReadOnlyList<UixCreditsMovieLine> lines)
    {
        this.api = api;
        this.lines = lines;
    }

    /// <summary>Lets the credits draw again (patches re-applied).</summary>
    public static void Reset() => disabled = false;

    /// <summary>
    /// Draws the credits into <paramref name="viewport"/> (screen pixels) in the column <paramref name="mode"/> of the screen layout
    /// (<see cref="UixMainMenuCreditsMode.Narrow"/>: stacked rows); nothing for an empty viewport or a hidden column.
    /// </summary>
    public void Render(UixRect viewport, UixMainMenuCreditsMode mode)
    {
        if (disabled || lines.Count == 0 || mode == UixMainMenuCreditsMode.Hidden || viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return;
        }
        try
        {
            Draw(viewport, mode == UixMainMenuCreditsMode.Narrow);
        }
        catch (Exception ex)
        {
            disabled = true;
            DisposeTextures();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the movie credits failed; no credits this session: {1}", MainMenuCredits.Name, ex);
        }
    }

    private void Draw(UixRect viewport, bool stacked)
    {
        // The lines are drawn with a fade tint: without the menu quad fix vanilla's menu renders every tinted texture black.
        MainMenuApiFixes.Ensure(api);
        UixTheme host = MainMenuHost.Theme;
        UixTheme ui = MainMenuUi.Theme;
        float scale = MainMenuUi.GuiScale;
        if (column is null || !ReferenceEquals(host, key.Host) || !ReferenceEquals(ui, key.Ui) || scale != key.Scale || viewport.Width != key.Width
            || stacked != key.Stacked)
        {
            Relayout(host, ui, scale, viewport.Width, stacked);
        }
        UixCreditsMovieColumn laid = column!;
        if (laid.Lines.Count == 0)
        {
            return;
        }
        float height = viewport.Height;
        float band = UixCreditsMovieLayout.FadeBand(height, scale);
        float contentTop = UixPixel.RoundHalfUp(UixCreditsRoll.ContentTop(clock.Advance(host.Motion), UixCreditsRoll.ScrollSpeed * scale,
            laid.Height, height, band));
        (int first, int end) = UixCreditsMovieLayout.VisibleRange(laid, contentTop, height);

        evict.Clear();
        foreach (int index in textures.Keys)
        {
            if (index < first || index >= end)
            {
                evict.Add(index);
            }
        }
        foreach (int index in evict)
        {
            Free(textures[index]);
            textures.Remove(index);
        }

        for (int i = first; i < end; i++)
        {
            UixCreditsMovieLaidLine line = laid.Lines[i];
            float lineTop = contentTop + line.Top;
            float alpha = UixCreditsMovieLayout.BandAlpha(lineTop + line.Height / 2f, height, band);
            if (alpha <= 0.004f)
            {
                continue;
            }
            if (!textures.TryGetValue(i, out Segment[]? segments))
            {
                segments = Create(line, laid);
                textures[i] = segments;
            }
            foreach (Segment segment in segments)
            {
                // Premultiplied texture: fade all four channels by the band and the part's class opacity.
                float a = alpha * opacity[(int)segment.Part];
                if (a <= 0.004f)
                {
                    continue;
                }
                tint.Set(a, a, a, a);
                float x = UixPixel.RoundHalfUp(viewport.X + segment.X);
                float y = UixPixel.RoundHalfUp(viewport.Y + lineTop + segment.Y);
                LoadedTexture texture = segment.Texture;
                api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x, y, texture.Width, texture.Height, Z, tint);
            }
        }
    }

    /// <summary>New fonts, class opacities and layout for the theme / scale / width / mode; every texture freed.</summary>
    private void Relayout(UixTheme host, UixTheme ui, float scale, float width, bool stacked)
    {
        DisposeTextures();
        key = (host, ui, scale, width, stacked);
        UixTypography typography = ui.Typography;
        for (int p = 0; p < PartCount; p++)
        {
            var part = (UixCreditsMoviePart)p;
            UixVisual visual = UixStyleRegistry.Resolve(UixMainMenuStyles.CreditsClass(part), host).Normal;
            opacity[p] = Math.Clamp(visual.Opacity, 0f, 1f);
            // The class's border fields are the text outline (black by default, UixCreditsOutline). Measuring ignores the stroke.
            UixTextOutline outline = UixTextOutline.Of(visual, scale);
            outlinePadding[p] = outline.Padding;
            fonts[p] = outline.ApplyTo(MainMenuUi.Font(UixCreditsMovieSize.FontSize(typography, part), UixCreditsMovieWeight.Of(typography, part),
                visual.TextColor));
        }
        using var surface = new ImageSurface(Format.Argb32, 1, 1);
        using var ctx = new Context(surface);
        column = UixCreditsMovieLayout.Layout(lines, width, scale, (text, part) =>
        {
            fonts[(int)part].SetupContext(ctx);
            return (float)ctx.TextExtents(text).XAdvance;
        }, stacked);
    }

    /// <summary>The text textures of <paramref name="line"/>, placed per the column's role / name / centred / stacked rules.</summary>
    private Segment[] Create(UixCreditsMovieLaidLine line, UixCreditsMovieColumn laid)
    {
        build.Clear();
        if (line.Line.Kind == UixCreditsMovieKind.Credit && laid.Stacked)
        {
            // Narrow column: the role centred from the line top, the names centred NameTop below it.
            for (int k = 0; k < line.Role.Count; k++)
            {
                LoadedTexture t = Texture(line.Role[k], UixCreditsMoviePart.Role);
                build.Add(new Segment(t, UixCreditsMoviePart.Role, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    line.RoleTop + k * line.RoleLineHeight + UixPixel.RoundHalfUp((line.RoleLineHeight - t.Height) / 2f)));
            }
            for (int k = 0; k < line.Name.Count; k++)
            {
                LoadedTexture t = Texture(line.Name[k], UixCreditsMoviePart.Name);
                build.Add(new Segment(t, UixCreditsMoviePart.Name, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    line.NameTop + k * line.NameLineHeight + UixPixel.RoundHalfUp((line.NameLineHeight - t.Height) / 2f)));
            }
        }
        else if (line.Line.Kind == UixCreditsMovieKind.Credit)
        {
            for (int k = 0; k < line.Role.Count; k++)
            {
                LoadedTexture t = Texture(line.Role[k], UixCreditsMoviePart.Role);
                // A stroked texture is padded by the outline on both sides: keep the glyphs (not the padding) on the gutter edge.
                build.Add(new Segment(t, UixCreditsMoviePart.Role, laid.RoleRight - t.Width + outlinePadding[(int)UixCreditsMoviePart.Role],
                    line.RoleTop + k * line.RoleLineHeight + UixPixel.RoundHalfUp((line.RoleLineHeight - t.Height) / 2f)));
            }
            for (int k = 0; k < line.Name.Count; k++)
            {
                LoadedTexture t = Texture(line.Name[k], UixCreditsMoviePart.Name);
                build.Add(new Segment(t, UixCreditsMoviePart.Name, laid.NameLeft - outlinePadding[(int)UixCreditsMoviePart.Name],
                    k * line.NameLineHeight + UixPixel.RoundHalfUp((line.NameLineHeight - t.Height) / 2f)));
            }
        }
        else
        {
            UixCreditsMoviePart part = UixCreditsMovieLayout.PartOf(line.Line.Kind);
            for (int k = 0; k < line.Text.Count; k++)
            {
                LoadedTexture t = Texture(line.Text[k], part);
                build.Add(new Segment(t, part, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    k * line.LineHeight + UixPixel.RoundHalfUp((line.LineHeight - t.Height) / 2f)));
            }
        }
        return build.ToArray();
    }

    private LoadedTexture Texture(string text, UixCreditsMoviePart part) => api.Gui.TextTexture.GenTextTexture(text, fonts[(int)part]);

    private static void Free(Segment[] segments)
    {
        foreach (Segment segment in segments)
        {
            segment.Texture.Dispose();
        }
    }

    private void DisposeTextures()
    {
        foreach (Segment[] segments in textures.Values)
        {
            Free(segments);
        }
        textures.Clear();
    }

    public void Dispose() => DisposeTextures();
}
