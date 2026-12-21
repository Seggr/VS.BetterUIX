using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Theme;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// The player's UI font weight (<see cref="UixUiFontWeight"/>, <c>UiFontWeight</c> / <c>UiFontItalic</c> in betteruix-vanilla.json) at
/// the one place all Cairo text selects its face: a postfix on <c>CairoFont.SetupContext(Context)</c>. Verified against the live 1.22.7
/// VintagestoryAPI.dll: public, non-virtual, void, one parameter <c>Cairo.Context ctx</c>; its body sets the size, calls
/// <c>ctx.SelectFontFace(Fontname, Slant, FontWeight)</c> (the only call of it in the game), then the font options and the source colour.
/// Text measuring (<c>GetFontExtents</c> / <c>GetTextExtents</c>) goes through it too, on the static measuring context.
/// A second <c>SelectFontFace</c> afterwards replaces only the face: cairo keeps the font size (font matrix), the options and the
/// source. The postfix re-selects only when <see cref="UixUiFontWeights.Remap"/> says so: one of the two Alegreya Sans ROLE families
/// (body <c>Alegreya Sans</c>, medium role <c>Alegreya Sans Medium</c>), with a weight other than Regular or the italic toggle. Every
/// other family (Lora, other mods' fonts, vanilla's CJK fonts, the game's <c>sans-serif</c> on the main menu) is untouched. The face is
/// chosen at draw time, so font objects created before a change follow the new choice on their next draw.
/// <para>
/// Shared by both theme hosts (the in-game session's and the main menu's, <see cref="ThemeHost"/>), like <see cref="FocusOverlayPatch"/>:
/// a host <see cref="Acquire"/>s it the first time its choice needs a remap (so the default Regular never patches the game) and
/// <see cref="Release"/>s it on dispose; patched once per process under <see cref="VanillaUiHost.HarmonyId"/>, re-applied when someone
/// else removed it (<see cref="EnsurePatched"/>), removed by its own patch method on the last release. Never in either host's recorded
/// patches. <see cref="Plan"/> is null for the default choice, so the postfix then does nothing.
/// </para>
/// <para>
/// Font objects marked with <see cref="MarkFixed"/> are never remapped (the picker's own options draw each weight in its own cut).
/// </para>
/// </summary>
internal static class FontWeightPatch
{
    public const string Name = "UI font weight (CairoFont.SetupContext)";

    private static readonly object Gate = new();
    private static readonly MethodInfo PostfixMethod = AccessTools.DeclaredMethod(typeof(FontWeightPatch), nameof(SetupContextPostfix))!;
    private static MethodInfo? original;
    private static bool originalResolved;
    private static Harmony? harmony;
    private static int holders;
    private static volatile UixUiFontPlan? plan;

    /// <summary>Font objects the postfix leaves alone (<see cref="MarkFixed"/>); weak keys, so a marked font is collected as usual.</summary>
    private static readonly ConditionalWeakTable<CairoFont, object> FixedFonts = new();
    private static readonly object FixedMarker = new();

    /// <summary>The active choice (set by the current <see cref="ThemeHost"/>), or null: no remapping. Read on any thread that draws text.</summary>
    public static UixUiFontPlan? Plan
    {
        get => plan;
        set => plan = value;
    }

    /// <summary>
    /// Exempts <paramref name="font"/> (this instance only: a <see cref="CairoFont.Clone"/> of it is not exempt) from the remap, so the face
    /// <c>SetupContext</c> selects from the font's own family, slant and weight stands whatever the player's choice: the Font weight
    /// picker's options, each a fixed preview of its cut. Needs no hold and works with or without the patch installed. Returns
    /// <paramref name="font"/>.
    /// </summary>
    public static CairoFont MarkFixed(CairoFont font)
    {
        ArgumentNullException.ThrowIfNull(font);
        FixedFonts.AddOrUpdate(font, FixedMarker);
        return font;
    }

    /// <summary>
    /// Takes one hold on the patch (patching on the first hold, or again if another owner of the id removed it). Returns false (logged)
    /// when <c>CairoFont.SetupContext(Context)</c> is missing or patching failed; the caller then holds nothing and must not
    /// <see cref="Release"/>.
    /// </summary>
    public static bool Acquire(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        lock (Gate)
        {
            if (!PatchIfMissing(logger))
            {
                return false;
            }
            holders++;
            return true;
        }
    }

    /// <summary>For a holder: re-applies the postfix when another mod removed it (<c>UnpatchAll</c>). False (logged) when that failed.</summary>
    public static bool EnsurePatched(ILogger logger)
    {
        lock (Gate)
        {
            return holders > 0 && PatchIfMissing(logger);
        }
    }

    /// <summary>Drops one hold; the last one removes exactly this postfix (never the other patches of the shared id) and the plan.</summary>
    public static void Release(ILogger? logger)
    {
        lock (Gate)
        {
            if (holders <= 0)
            {
                return;
            }
            holders--;
            if (holders > 0)
            {
                return;
            }
            plan = null;
            if (harmony is null || original is null)
            {
                return;
            }
            try
            {
                harmony.Unpatch(original, PostfixMethod);
            }
            catch (Exception ex)
            {
                logger?.Warning("[BetterUIX] Could not remove the patch {0}: {1}", Name, ex.Message);
            }
        }
    }

    private static bool PatchIfMissing(ILogger logger)
    {
        try
        {
            if (!originalResolved)
            {
                originalResolved = true;
                MethodInfo? setup = AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.SetupContext), new[] { typeof(Context) });
                bool selectExists = AccessTools.DeclaredMethod(typeof(Context), nameof(Context.SelectFontFace),
                    new[] { typeof(string), typeof(FontSlant), typeof(FontWeight) }) is not null;
                original = setup is not null && setup.ReturnType == typeof(void) && !setup.IsStatic && selectExists ? setup : null;
            }
            if (original is null)
            {
                logger.Warning("[BetterUIX] {0}: CairoFont.SetupContext(Context) not found; the UI font weight stays Regular.", Name);
                return false;
            }
            harmony ??= new Harmony(VanillaUiHost.HarmonyId);
            if (!IsPatched())
            {
                harmony.Patch(original, postfix: new HarmonyMethod(PostfixMethod));
            }
            return true;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] {0} failed: {1}. The UI font weight stays Regular.", Name, ex.Message);
            return false;
        }
    }

    private static bool IsPatched()
    {
        Patches? info = original is null ? null : Harmony.GetPatchInfo(original);
        return info is not null && info.Postfixes.Any(p => p.PatchMethod == PostfixMethod && p.owner == VanillaUiHost.HarmonyId);
    }

    public static void SetupContextPostfix(CairoFont __instance, Context ctx)
    {
        if (plan is not { } active || ctx is null || __instance is null)
        {
            return;
        }
        try
        {
            if (Remapped(__instance, active) is { } face)
            {
                ctx.SelectFontFace(face.Family, face.Slant, face.Weight);
            }
        }
        catch (Exception)
        {
            // Never break text drawing: the face vanilla selected stays.
        }
    }

    /// <summary>The face <c>SetupContext</c> leaves selected for <paramref name="font"/>, this patch's choice included.</summary>
    public static (string Family, FontSlant Slant, FontWeight Weight) FaceOf(CairoFont font)
        => (plan is { } active ? Remapped(font, active) : null) ?? (font.Fontname, font.Slant, font.FontWeight);

    private static (string Family, FontSlant Slant, FontWeight Weight)? Remapped(CairoFont font, UixUiFontPlan active)
    {
        if (FixedFonts.TryGetValue(font, out _)
            || UixUiFontWeights.Remap(font.Fontname, font.FontWeight == FontWeight.Bold, font.Slant != FontSlant.Normal,
                active.Weight, active.Italic) is not { } face)
        {
            return null;
        }
        // Oblique text that maps to italic stays oblique only when the remap keeps the slant as requested.
        FontSlant slant = face.Italic ? (font.Slant == FontSlant.Oblique ? FontSlant.Oblique : FontSlant.Italic) : FontSlant.Normal;
        return (face.Family, slant, face.Bold ? FontWeight.Bold : FontWeight.Normal);
    }
}

/// <summary>The active UI font choice the <see cref="FontWeightPatch"/> applies (already validated; never the default Regular upright).</summary>
internal sealed record UixUiFontPlan(UixUiFontWeight Weight, bool Italic);
