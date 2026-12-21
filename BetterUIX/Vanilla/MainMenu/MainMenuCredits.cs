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
/// Both are read once and shown in the loaded language: headings, roles and the subtitle have lang keys (<see cref="UixCreditsTexts"/>), names
/// and the title never change. Both draw in the column at the right edge (<see cref="UixMainMenuScreenLayout"/>), on the home screen only (<see cref="MainMenuHomePatch"/>).
/// </summary>
internal static class MainMenuCredits
{
    public const string Name = "main menu credits";

    private static UixCreditsTranslation<UixCreditsMovieLine> movieLines = Movie(Array.Empty<UixCreditsMovieLine>());
    private static UixCreditsTranslation<UixCreditLine> plainLines = Plain(Array.Empty<UixCreditLine>());
    private static bool movieAttempted;
    private static bool movieEnabled;

    /// <summary>
    /// The game's parsed credit lines (empty until <see cref="Load"/> found them) in the loaded language; the same instance until that changes.
    /// </summary>
    public static IReadOnlyList<UixCreditLine> Lines => plainLines.For(UixLang.Language);

    /// <summary>
    /// The movie-credits lines (empty when <see cref="UixVanillaUiConfig.ShowMovieCredits"/> is off or nothing was found) in the loaded
    /// language; the same instance until that changes.
    /// </summary>
    public static IReadOnlyList<UixCreditsMovieLine> MovieLines => movieEnabled ? movieLines.For(UixLang.Language) : Array.Empty<UixCreditsMovieLine>();

    private static UixCreditsTranslation<UixCreditsMovieLine> Movie(IReadOnlyList<UixCreditsMovieLine> lines)
        => new(lines, l => UixCreditsTexts.Translate(l, UixLang.Template));

    private static UixCreditsTranslation<UixCreditLine> Plain(IReadOnlyList<UixCreditLine> lines)
        => new(lines, l => UixCreditsTexts.Translate(l, UixLang.Template));

    /// <summary>
    /// The language whose font <paramref name="text"/> needs: told by its characters, Chinese characters by <paramref name="group"/> (a
    /// translator's language) or else the loaded language.
    /// </summary>
    internal static string? FontLanguage(string text, string? group = null) => UixTextScript.LanguageOf(text, group ?? UixLang.Language);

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
            movieLines = Movie(LoadMovie(logger));
        }
        return vanilla || (movie && movieLines.Source.Count > 0);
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
        IReadOnlyList<UixCreditsMovieLine> fallback = UixCreditsMovieLayout.FromVanilla(plainLines.Source);
        logger.Warning("[BetterUIX] {0}: {1}; showing the game's credits ({2} lines) instead.", Name, reason, fallback.Count);
        return fallback;
    }

    private static bool LoadVanilla(ILogger logger)
    {
        if (plainLines.Source.Count > 0)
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
            plainLines = Plain(parsed);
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
/// column width change, or another language, frees them all. A text the UI font cannot draw gets a font of its own at that moment
/// (<see cref="ThemeHost.FontForText"/>). A line wider than the column is fitted as a display label (TY-06, D6: shrinks by at most 15 %,
/// never below <c>sm</c>, then ends in the ellipsis; no tooltip on the scrolling roll) instead of overflowing the column. Any exception
/// logs once and stops the credits for the session.
/// </summary>
internal sealed class MainMenuCreditsRenderer : IDisposable
{
    private const float Z = MainMenuLogoRenderer.CreditsZ;
    private static bool disabled;

    private readonly ICoreClientAPI api;
    private IReadOnlyList<UixCreditLine> lines = Array.Empty<UixCreditLine>();
    private readonly Dictionary<int, LoadedTexture> textures = new();
    private readonly List<int> evict = new();
    private readonly Vec4f tint = new(1f, 1f, 1f, 1f);
    private float[] tops = Array.Empty<float>();
    private float topsScale;
    private float texturesWidth;
    private MainMenuCreditsClock clock;
    private UixTheme? theme;

    public MainMenuCreditsRenderer(ICoreClientAPI api) => this.api = api;

    /// <summary>Lets the credits draw again (patches re-applied).</summary>
    public static void Reset() => disabled = false;

    /// <summary>
    /// Draws <paramref name="credits"/> (<see cref="MainMenuCredits.Lines"/>) into <paramref name="viewport"/> (screen pixels); nothing for an
    /// empty viewport.
    /// </summary>
    public void Render(IReadOnlyList<UixCreditLine> credits, UixRect viewport)
    {
        if (disabled || credits.Count == 0 || viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return;
        }
        try
        {
            Draw(credits, viewport);
        }
        catch (Exception ex)
        {
            disabled = true;
            DisposeTextures();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the credits failed; no credits this session: {1}", MainMenuCredits.Name, ex);
        }
    }

    private void Draw(IReadOnlyList<UixCreditLine> credits, UixRect viewport)
    {
        // The lines are drawn with a fade tint: without the menu quad fix vanilla's menu renders every tinted texture black.
        MainMenuApiFixes.Ensure(api);
        UixTheme current = MainMenuHost.Theme;
        float scale = MainMenuUi.GuiScale;
        if (!ReferenceEquals(current, theme) || scale != topsScale || !ReferenceEquals(credits, lines))
        {
            DisposeTextures();
            lines = credits;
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
                UixTypography typography = MainMenuUi.Theme.Typography;
                typography = UixLanguageFonts.WithTextFont(typography,
                    ThemeHost.FontForText(MainMenuHost.Logger, MainMenuCredits.FontLanguage(line.Text), line.Text, typography));
                UixFittedText fit = Fit(line.Text, typography, heading, Math.Max(0f, width - 2f * outline.Padding));
                texture = api.Gui.TextTexture.GenTextTexture(fit.Text, outline.ApplyTo(Font(visual, typography, heading, fit.FontSize)));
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

    private static UixFontWeight Weight(UixTypography typography, bool heading) => heading ? typography.HeadingWeight : typography.BodyWeight;

    /// <summary>A line fitted to the column (<see cref="UixTextFit.DisplayLabel"/>, render px): shrink <= 15 % (floor sm), then the ellipsis.</summary>
    private static UixFittedText Fit(string text, UixTypography typography, bool heading, float width)
    {
        UixFontWeight weight = Weight(typography, heading);
        return UixTextFit.DisplayLabel(text, width, FontSize(heading), typography.Sizes.Sm,
            (s, size) => UixTextTexture.Measure(s, UixFonts.Create(typography, size, weight)).Width);
    }

    /// <summary>TY-04: the theme face (or the text's own, <see cref="UixLanguageFonts.WithTextFont"/>), heading weight for headings.</summary>
    private static CairoFont Font(in UixVisual visual, UixTypography typography, bool heading, float size)
        => UixFonts.Create(typography, size, Weight(typography, heading), visual.TextColor);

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
/// view and freed when it leaves. Another list of lines (another language) is laid out anew. Any exception logs once and stops the credits
/// for the session.
/// <para>
/// A text the UI font cannot draw (names in other scripts) is measured and drawn in a font of its own (<see cref="ThemeHost.FontForText"/>).
/// That is found out, and the font loaded, in the frame the line comes into view (<see cref="ResolveFonts"/>): until then the line is laid out
/// in the UI font, so the menu starts without checking some 500 texts or reading font files.
/// </para>
/// </summary>
internal sealed class MainMenuMovieCreditsRenderer : IDisposable
{
    private const float Z = MainMenuLogoRenderer.CreditsZ;
    private const int PartCount = 6;
    private static bool disabled;

    private readonly ICoreClientAPI api;
    private IReadOnlyList<UixCreditsMovieLine> lines = Array.Empty<UixCreditsMovieLine>();
    private readonly Dictionary<int, Segment[]> textures = new();
    private readonly List<int> evict = new();
    private readonly List<Segment> build = new();
    private readonly Vec4f tint = new(1f, 1f, 1f, 1f);
    private readonly CairoFont[] fonts = new CairoFont[PartCount];
    private readonly UixTextOutline[] outlines = new UixTextOutline[PartCount];
    private readonly UixColor[] colors = new UixColor[PartCount];
    private readonly float[] opacity = new float[PartCount];

    /// <summary>The fonts of the texts their part's font cannot draw.</summary>
    private readonly Dictionary<(string Text, string? Language, UixCreditsMoviePart Part), CairoFont> textFonts = new();
    private readonly Dictionary<(string Family, UixCreditsMoviePart Part), CairoFont> familyFonts = new();

    /// <summary>What was wrapped since the last <see cref="Relayout"/>: a new layout for one line's font measures that line only.</summary>
    private readonly Dictionary<(string Text, CairoFont Font, float Width), IReadOnlyList<string>> wraps = new();

    /// <summary>Per line: whether <see cref="textFonts"/> has its fonts.</summary>
    private bool[] resolved = Array.Empty<bool>();
    private UixCreditsMovieColumn? column;
    private (UixTheme? Host, UixTheme? Ui, float Scale, float Width, bool Stacked) key;
    private MainMenuCreditsClock clock;

    /// <summary>One text texture of a line, at (<see cref="X"/>, <see cref="Y"/>) from the column's left edge and the line's top.</summary>
    private readonly record struct Segment(LoadedTexture Texture, UixCreditsMoviePart Part, float X, float Y);

    public MainMenuMovieCreditsRenderer(ICoreClientAPI api) => this.api = api;

    /// <summary>Lets the credits draw again (patches re-applied).</summary>
    public static void Reset() => disabled = false;

    /// <summary>
    /// Draws <paramref name="credits"/> (<see cref="MainMenuCredits.MovieLines"/>) into <paramref name="viewport"/> (screen pixels) in the
    /// column <paramref name="mode"/> of the screen layout (<see cref="UixMainMenuCreditsMode.Narrow"/>: stacked rows); nothing for an empty viewport or a hidden column.
    /// </summary>
    public void Render(IReadOnlyList<UixCreditsMovieLine> credits, UixRect viewport, UixMainMenuCreditsMode mode)
    {
        if (disabled || credits.Count == 0 || mode == UixMainMenuCreditsMode.Hidden || viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return;
        }
        try
        {
            Draw(credits, viewport, mode == UixMainMenuCreditsMode.Narrow);
        }
        catch (Exception ex)
        {
            disabled = true;
            DisposeTextures();
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the movie credits failed; no credits this session: {1}", MainMenuCredits.Name, ex);
        }
    }

    private void Draw(IReadOnlyList<UixCreditsMovieLine> credits, UixRect viewport, bool stacked)
    {
        // The lines are drawn with a fade tint: without the menu quad fix vanilla's menu renders every tinted texture black.
        MainMenuApiFixes.Ensure(api);
        UixTheme host = MainMenuHost.Theme;
        UixTheme ui = MainMenuUi.Theme;
        float scale = MainMenuUi.GuiScale;
        if (column is null || !ReferenceEquals(host, key.Host) || !ReferenceEquals(ui, key.Ui) || scale != key.Scale || viewport.Width != key.Width
            || stacked != key.Stacked || !ReferenceEquals(credits, lines))
        {
            lines = credits;
            Relayout(host, ui, scale, viewport.Width, stacked);
        }
        UixCreditsMovieColumn laid = column!;
        if (laid.Lines.Count == 0)
        {
            return;
        }
        float height = viewport.Height;
        float band = UixCreditsMovieLayout.FadeBand(height, scale);
        float time = clock.Advance(host.Motion);
        float ContentTop(UixCreditsMovieColumn content)
            => UixPixel.RoundHalfUp(UixCreditsRoll.ContentTop(time, UixCreditsRoll.ScrollSpeed * scale, content.Height, height, band));
        float contentTop = ContentTop(laid);
        (int first, int end) = UixCreditsMovieLayout.VisibleRange(laid, contentTop, height);
        while (ResolveFonts(first, end))
        {
            // Measured in its own font a line may wrap differently: the lines below it move.
            laid = column!;
            contentTop = ContentTop(laid);
            (first, end) = UixCreditsMovieLayout.VisibleRange(laid, contentTop, height);
        }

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
            outlines[p] = outline;
            colors[p] = visual.TextColor;
            fonts[p] = Font(typography, part);
        }
        textFonts.Clear();
        familyFonts.Clear();
        wraps.Clear();
        resolved = new bool[lines.Count];
        LayOut();
    }

    private CairoFont Font(UixTypography typography, UixCreditsMoviePart part)
        => outlines[(int)part].ApplyTo(UixFonts.Create(typography, UixCreditsMovieSize.FontSize(typography, part),
            UixCreditsMovieWeight.Of(typography, part), colors[(int)part]));

    /// <summary>The column for the current lines, fonts and <see cref="key"/>.</summary>
    private void LayOut()
    {
        using var surface = new ImageSurface(Format.Argb32, 1, 1);
        using var ctx = new Context(surface);
        CairoFont? set = null;
        column = UixCreditsMovieLayout.LayoutWith(lines, key.Width, key.Scale, (line, part, text, width) =>
        {
            CairoFont font = FontOf(line, part, text);
            if (!wraps.TryGetValue((text, font, width), out IReadOnlyList<string>? wrapped))
            {
                if (!ReferenceEquals(set, font))
                {
                    font.SetupContext(ctx);
                    set = font;
                }
                wrapped = UixCreditsLineBreak.Wrap(text, width, t => (float)ctx.TextExtents(t).XAdvance);
                wraps[(text, font, width)] = wrapped;
            }
            return wrapped;
        }, key.Stacked);
    }

    /// <summary>The font <paramref name="text"/> (one part of <paramref name="line"/>) is measured and drawn in.</summary>
    private CairoFont FontOf(in UixCreditsMovieLine line, UixCreditsMoviePart part, string text)
        => textFonts.TryGetValue((text, line.Language, part), out CairoFont? font) ? font : fonts[(int)part];

    /// <summary>
    /// Finds the fonts of the lines [<paramref name="first"/>, <paramref name="end"/>), each line once, loading a shipped one when it is needed.
    /// True when a line got another font than its part's and the column was laid out again.
    /// </summary>
    private bool ResolveFonts(int first, int end)
    {
        bool changed = false;
        for (int i = first; i < end; i++)
        {
            if (resolved[i])
            {
                continue;
            }
            resolved[i] = true;
            UixCreditsMovieLine line = lines[i];
            if (line.Kind == UixCreditsMovieKind.Credit)
            {
                changed |= ResolveFont(line, UixCreditsMoviePart.Role, line.Role);
                changed |= ResolveFont(line, UixCreditsMoviePart.Name, line.Name);
            }
            else
            {
                changed |= ResolveFont(line, UixCreditsMovieLayout.PartOf(line.Kind), line.Text);
            }
        }
        if (changed)
        {
            LayOut();
        }
        return changed;
    }

    private bool ResolveFont(in UixCreditsMovieLine line, UixCreditsMoviePart part, string text)
    {
        UixTypography typography = key.Ui!.Typography;
        string? family = ThemeHost.FontForText(MainMenuHost.Logger, MainMenuCredits.FontLanguage(text, line.Language), text, typography);
        if (family is null)
        {
            return false;
        }
        if (!familyFonts.TryGetValue((family, part), out CairoFont? font))
        {
            familyFonts[(family, part)] = font = Font(UixLanguageFonts.WithTextFont(typography, family), part);
        }
        return textFonts.TryAdd((text, line.Language, part), font);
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
                LoadedTexture t = Texture(line.Role[k], FontOf(line.Line, UixCreditsMoviePart.Role, line.Line.Role));
                build.Add(new Segment(t, UixCreditsMoviePart.Role, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    line.RoleTop + k * line.RoleLineHeight + UixPixel.RoundHalfUp((line.RoleLineHeight - t.Height) / 2f)));
            }
            for (int k = 0; k < line.Name.Count; k++)
            {
                LoadedTexture t = Texture(line.Name[k], FontOf(line.Line, UixCreditsMoviePart.Name, line.Line.Name));
                build.Add(new Segment(t, UixCreditsMoviePart.Name, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    line.NameTop + k * line.NameLineHeight + UixPixel.RoundHalfUp((line.NameLineHeight - t.Height) / 2f)));
            }
        }
        else if (line.Line.Kind == UixCreditsMovieKind.Credit)
        {
            for (int k = 0; k < line.Role.Count; k++)
            {
                LoadedTexture t = Texture(line.Role[k], FontOf(line.Line, UixCreditsMoviePart.Role, line.Line.Role));
                // A stroked texture is padded by the outline on both sides: keep the glyphs (not the padding) on the gutter edge.
                build.Add(new Segment(t, UixCreditsMoviePart.Role, laid.RoleRight - t.Width + outlines[(int)UixCreditsMoviePart.Role].Padding,
                    line.RoleTop + k * line.RoleLineHeight + UixPixel.RoundHalfUp((line.RoleLineHeight - t.Height) / 2f)));
            }
            for (int k = 0; k < line.Name.Count; k++)
            {
                LoadedTexture t = Texture(line.Name[k], FontOf(line.Line, UixCreditsMoviePart.Name, line.Line.Name));
                build.Add(new Segment(t, UixCreditsMoviePart.Name, laid.NameLeft - outlines[(int)UixCreditsMoviePart.Name].Padding,
                    k * line.NameLineHeight + UixPixel.RoundHalfUp((line.NameLineHeight - t.Height) / 2f)));
            }
        }
        else
        {
            UixCreditsMoviePart part = UixCreditsMovieLayout.PartOf(line.Line.Kind);
            for (int k = 0; k < line.Text.Count; k++)
            {
                LoadedTexture t = Texture(line.Text[k], FontOf(line.Line, part, line.Line.Text));
                build.Add(new Segment(t, part, UixPixel.RoundHalfUp((laid.Width - t.Width) / 2f),
                    k * line.LineHeight + UixPixel.RoundHalfUp((line.LineHeight - t.Height) / 2f)));
            }
        }
        return build.ToArray();
    }

    private LoadedTexture Texture(string text, CairoFont font) => api.Gui.TextTexture.GenTextTexture(text, font);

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
