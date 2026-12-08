using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
/// The slowly scrolling credits of the main menu's home screen (<see cref="UixVanillaUiConfig.ReplaceMainMenu"/>). The names come
/// from vanilla's own credits screen: the VTML string literal that <c>GuiScreenCredits</c>' constructor stores in its private
/// <c>credits</c> field is read from the constructor's IL (no screen is created, nothing is patched) and parsed by
/// <see cref="UixCreditsText"/> (headings and names, roles dropped). <see cref="MainMenuCreditsRenderer"/> draws them in the column
/// at the right edge (<see cref="UixMainMenuScreenLayout"/>), on the home screen only (<see cref="MainMenuHomePatch"/>).
/// </summary>
internal static class MainMenuCredits
{
    public const string Name = "main menu credits";

    /// <summary>The parsed credit lines (empty until <see cref="Load"/> found them).</summary>
    public static IReadOnlyList<UixCreditLine> Lines { get; private set; } = Array.Empty<UixCreditLine>();

    /// <summary>Reads and parses the game's credits once; false (logged) when none were found.</summary>
    public static bool Load(ILogger logger)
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
/// The credits column (drawn by <see cref="MainMenuHomePatch"/> before vanilla's home screen, screen pixels): the visible lines
/// scroll up and fade at both edges per <see cref="UixCreditsRoll"/>, centred in the column. Each line is a vanilla text texture in
/// its <c>mainmenu.credits.*</c> colour, made when it scrolls into view and freed when it leaves (about 20 live); a GUI scale or
/// theme change frees them all. Any exception logs once and stops the credits for the session.
/// </summary>
internal sealed class MainMenuCreditsRenderer : IDisposable
{
    private const float Z = 50f;
    private static bool disabled;

    private readonly ICoreClientAPI api;
    private readonly IReadOnlyList<UixCreditLine> lines;
    private readonly Dictionary<int, LoadedTexture> textures = new();
    private readonly List<int> evict = new();
    private readonly Vec4f tint = new(1f, 1f, 1f, 1f);
    private float[] tops = Array.Empty<float>();
    private float topsScale;
    private long startMs = -1;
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
        if (tops.Length == 0)
        {
            return;
        }
        float height = viewport.Height;
        long now = ScreenManager.Platform.EllapsedMs;
        if (startMs < 0)
        {
            startMs = now;
        }
        float fade = UixCreditsRoll.FadeHeight * scale;
        float contentTop = UixCreditsRoll.ContentTop((now - startMs) / 1000.0, UixCreditsRoll.ScrollSpeed * scale, tops[^1], height, fade);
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
        float left = viewport.X;
        float width = viewport.Width;
        float top0 = viewport.Y;
        for (int i = first; i < end; i++)
        {
            UixCreditLine line = lines[i];
            bool heading = line.Kind == UixCreditLineKind.Heading;
            UixVisual visual = heading ? headingVisual : nameVisual;
            float lineHeight = UixCreditsRoll.LineHeight(line.Kind) * scale;
            float y = contentTop + tops[i];
            float alpha = UixCreditsRoll.FadeAlpha(y + lineHeight / 2f, height, fade) * Math.Clamp(visual.Opacity, 0f, 1f);
            if (alpha <= 0.004f)
            {
                continue;
            }
            if (!textures.TryGetValue(i, out LoadedTexture? texture))
            {
                texture = api.Gui.TextTexture.GenTextTexture(line.Text, Font(visual, heading));
                textures[i] = texture;
            }
            // Premultiplied texture: fade all four channels.
            tint.Set(alpha, alpha, alpha, alpha);
            float x = UixPixel.RoundHalfUp(left + (width - texture.Width) / 2f);
            float top = UixPixel.RoundHalfUp(top0 + y + (lineHeight - texture.Height) / 2f);
            api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x, top, texture.Width, texture.Height, Z, tint);
        }
    }

    private static CairoFont Font(in UixVisual visual, bool heading)
    {
        // TY-04: the theme face (UixFonts), heading weight for headings.
        UixTypography typography = MainMenuUi.Theme.Typography;
        CairoFont font = MainMenuUi.Font(heading ? UixCreditsRoll.HeadingFontSize : UixCreditsRoll.NameFontSize,
            heading ? typography.HeadingWeight : typography.BodyWeight);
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
