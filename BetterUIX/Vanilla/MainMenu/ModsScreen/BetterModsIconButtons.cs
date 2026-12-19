using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.LoadingScreens;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// BetterMods' icon card buttons (<c>ModCardButton.Icon</c> / <c>Tooltip</c>, BetterMods 1.2.15+: its diagnostics on/off toggle on its
/// own card) skinned by BetterUIX in all three Mods screen layouts (<see cref="UixVanillaUiConfig.RestyleBetterModsIconButtons"/>, under
/// <see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>). PAINT ONLY: hit tests, actions and BetterMods' layout stay BetterMods'.
/// <list type="bullet">
/// <item>Restyled card and BetterUIX's mod manager rows: drawn by <see cref="ModsCardPatch"/> (glyph through <see cref="DrawGlyph"/> in
/// the cell texture, the frame and its hover per frame UNDER it; <c>mods.cardbutton.icon</c> / <c>.off</c> / <c>.slash</c>; the hover
/// text in the screen's one BetterUIX tooltip).</item>
/// <item><c>ModCard.TooltipAt</c> POSTFIX (optional member): null for a cell BetterUIX paints, so BetterMods' card tooltip does not show
/// the button text a second time (BetterUIX shows it where it draws the button).</item>
/// <item><c>ModCard.IsOverControl</c> POSTFIX: true over a BetterUIX row's icon button, so BetterMods' card tooltip stays out of its
/// way there (BetterMods only knows its own card geometry).</item>
/// <item><c>ModCard.TryGetHoveredIconButton</c> POSTFIX (optional, internal): false on a cell BetterUIX paints, so BetterMods' own hover
/// wash (<c>ModCardIconHover</c>, drawn after the cell) never shows over BetterUIX's button or where BetterMods' card would put it.</item>
/// <item>BetterMods' paint contract <c>ModCardIcons</c> (<c>Version</c> &gt;= 1, BetterMods 1.2.16+; BetterMods' native layout and anything
/// else BetterMods draws itself), each a PREFIX that paints BetterUIX's look and returns false: <c>Draw</c> (the glyph, for the icons
/// BetterUIX knows; others stay BetterMods'), <c>DrawFrame</c> (the resting frame under the glyph, <c>mods.cardbutton.icon</c> Normal)
/// and <c>DrawHover</c> (its Hover border only, <see cref="UixModCardIconButtons.HoverOverlay"/>: BetterMods blits it OVER the cell, so
/// a fill would hide the glyph; baked once per button size, so a theme switch shows only after the size changes). The
/// callees of the skipped bodies (and other mods' patches on them) are reported once per foreign owner (<see cref="UixBypassedHooks"/>).</item>
/// </list>
/// One part (<see cref="Part"/>): a failure is logged once and BetterMods draws its own glyphs again.
/// </summary>
internal static class BetterModsIconButtons
{
    public const string Part = "BetterMods icon buttons";

    /// <summary>The lowest <c>ModCardIcons.Version</c> (BetterMods' paint contract) this skin understands.</summary>
    public const int MinPaintContractVersion = 1;

    private static readonly UixBypassedHookLog BypassLog = new();
    private static readonly List<MethodBase> Replaced = new();
    private static bool bypassChecked;

    /// <summary>
    /// BetterMods' card tooltip no longer shows a button's own hover text on BetterUIX-painted cells (TooltipAt is patched and this part
    /// has not failed): BetterUIX shows it.
    /// </summary>
    public static bool OwnsButtonTooltips => tooltipAtPatched && ModsScreenState.Active(Part);

    private static bool tooltipAtPatched;

    /// <summary>
    /// Patches what this BetterMods has (see the class summary). Nothing without <c>ModCardButton.Icon</c> (older BetterMods, or the key
    /// off). A missing glyph entry point is logged and only the native layout keeps BetterMods' glyph. Throws on a Harmony failure (the
    /// caller rolls back this class's patches).
    /// </summary>
    public static void Apply(Harmony harmony, BetterModsBridge bridge, List<MethodBase> patched, ILogger logger)
    {
        Reset();
        if (!bridge.IconButtonsResolved)
        {
            return;
        }
        Type card = AccessTools.TypeByName(UixModsScreenContract.ModCard) ?? throw new TypeLoadException(UixModsScreenContract.ModCard);
        Type[] hit = { typeof(GuiElementModCell), typeof(int), typeof(int) };
        MethodInfo isOver = AccessTools.DeclaredMethod(card, "IsOverControl", hit) ?? throw new MissingMethodException(card.Name, "IsOverControl");
        harmony.Patch(isOver, postfix: Hm(nameof(IsOverControlPostfix)));
        patched.Add(isOver);

        if (AccessTools.DeclaredMethod(card, UixModsScreenContract.ModCardTooltipAt, hit) is { } tooltipAt && tooltipAt.ReturnType == typeof(string)
            && bridge.ButtonTooltipsResolved)
        {
            harmony.Patch(tooltipAt, postfix: Hm(nameof(TooltipAtPostfix)));
            patched.Add(tooltipAt);
            tooltipAtPatched = true;
        }
        else
        {
            logger.Notification("[BetterUIX] Mods screen restyle: BetterMods has no ModCard.TooltipAt / ModCardButton.Tooltip; its icon buttons keep BetterMods' tooltip.");
        }

        // BetterMods' own hover wash over its icon buttons (drawn after every cell): off on the cells BetterUIX paints.
        Type[] hovered = { typeof(GuiElementModCell), typeof(int), typeof(int), typeof(double).MakeByRefType(), typeof(double).MakeByRefType(),
            typeof(double).MakeByRefType(), typeof(double).MakeByRefType() };
        if (AccessTools.DeclaredMethod(card, "TryGetHoveredIconButton", hovered) is { } hover && hover.ReturnType == typeof(bool))
        {
            harmony.Patch(hover, postfix: Hm(nameof(HoveredIconButtonPostfix)));
            patched.Add(hover);
        }

        ApplyPaintContract(harmony, patched, logger);
    }

    /// <summary>
    /// BetterMods' paint contract (<c>ModCardIcons</c>: <c>Version</c> &gt;= <see cref="MinPaintContractVersion"/> with <c>Draw</c>,
    /// <c>DrawFrame</c> and <c>DrawHover</c>): all three prefixed, or none (logged) - then BetterMods' own layout keeps its own icon look.
    /// </summary>
    private static void ApplyPaintContract(Harmony harmony, List<MethodBase> patched, ILogger logger)
    {
        Type? icons = AccessTools.TypeByName(UixModsScreenContract.ModCardIcons);
        int version = icons?.GetField(UixModsScreenContract.ModCardIconsVersion, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true } field
            && field.GetRawConstantValue() is int v ? v : 0;
        if (icons is null || version < MinPaintContractVersion)
        {
            logger.Notification("[BetterUIX] Mods screen restyle: BetterMods has no icon paint contract ({0}.{1} >= {2}); its own layout keeps BetterMods' icon buttons.",
                UixModsScreenContract.ModCardIcons, UixModsScreenContract.ModCardIconsVersion, MinPaintContractVersion);
            return;
        }
        Type[] rect = { typeof(Context), typeof(double), typeof(double), typeof(double), typeof(double) };
        MethodInfo? draw = FindDraw(icons);
        MethodInfo? frame = PaintMethod(icons, UixModsScreenContract.ModCardIconsDrawFrame, rect);
        MethodInfo? hover = PaintMethod(icons, UixModsScreenContract.ModCardIconsDrawHover, rect);
        if (draw is null || frame is null || hover is null)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: BetterMods' {0} (contract {1}) lacks {2}; its own layout keeps BetterMods' icon buttons.",
                UixModsScreenContract.ModCardIcons, version, string.Join(", ", new[]
                {
                    draw is null ? UixModsScreenContract.ModCardIconsDraw : null,
                    frame is null ? UixModsScreenContract.ModCardIconsDrawFrame : null,
                    hover is null ? UixModsScreenContract.ModCardIconsDrawHover : null,
                }.Where(n => n is not null)));
            return;
        }
        harmony.Patch(draw, prefix: Hm(nameof(DrawPrefix)));
        patched.Add(draw);
        harmony.Patch(frame, prefix: Hm(nameof(DrawFramePrefix)));
        patched.Add(frame);
        harmony.Patch(hover, prefix: Hm(nameof(DrawHoverPrefix)));
        patched.Add(hover);
        Replaced.AddRange(new MethodBase[] { draw, frame, hover });
    }

    private static MethodInfo? PaintMethod(Type icons, string name, Type[] args)
        => AccessTools.DeclaredMethod(icons, name, args) is { IsStatic: true } m && m.ReturnType == typeof(void) ? m : null;

    /// <summary>Forgets the patched entry point and the per-session bypass report (patches removed / re-applied).</summary>
    public static void Reset()
    {
        tooltipAtPatched = false;
        Replaced.Clear();
        bypassChecked = false;
        BypassLog.Reset();
    }

    /// <summary>The static glyph draw: <c>Draw(Context, &lt;enum&gt;, double, double, double, double)</c> returning void; null when absent.</summary>
    private static MethodInfo? FindDraw(Type icons)
    {
        foreach (MethodInfo m in icons.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (m.Name != UixModsScreenContract.ModCardIconsDraw || m.ReturnType != typeof(void))
            {
                continue;
            }
            ParameterInfo[] p = m.GetParameters();
            if (p.Length == 6 && p[0].ParameterType == typeof(Context) && p[1].ParameterType.IsEnum && p[2].ParameterType == typeof(double)
                && p[3].ParameterType == typeof(double) && p[4].ParameterType == typeof(double) && p[5].ParameterType == typeof(double))
            {
                return m;
            }
        }
        return null;
    }

    private static HarmonyMethod Hm(string name) => new(AccessTools.DeclaredMethod(typeof(BetterModsIconButtons), name));

    // ---------- patches ----------

    public static void TooltipAtPostfix(GuiElementModCell __0, ref string? __result)
    {
        try
        {
            if (__result is not null && ModsScreenState.Active(Part) && ModsCardPatch.PaintsCell(__0))
            {
                __result = null;
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    public static void IsOverControlPostfix(GuiElementModCell __0, int __1, int __2, ref bool __result)
    {
        try
        {
            if (!__result && ModsScreenState.Active(Part) && ModsCardPatch.OverIconButton(__0, __1, __2))
            {
                __result = true;
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>BetterMods' own hover wash target: none on a cell BetterUIX paints (BetterUIX draws its own hover there).</summary>
    public static void HoveredIconButtonPostfix(GuiElementModCell __0, ref bool __result)
    {
        try
        {
            if (__result && ModsScreenState.Active(Part) && ModsCardPatch.PaintsCell(__0))
            {
                __result = false;
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>
    /// BetterMods' resting icon button (baked into the cell UNDER the glyph): the <c>mods.cardbutton.icon</c> Normal look instead (the
    /// framed card button, like the row's framed "more" button beside it).
    /// </summary>
    public static bool DrawFramePrefix(Context __0, double __1, double __2, double __3, double __4)
        => PaintState(__0, __1, __2, __3, __4, hover: false);

    /// <summary>
    /// BetterMods' hover wash (baked once per size, then blitted by <c>ModCardIconHover</c> OVER the cell, i.e. over the glyph): the
    /// <c>mods.cardbutton.icon</c> Hover look without its fill (<see cref="UixModCardIconButtons.HoverOverlay"/>) - a fill there would
    /// hide the glyph.
    /// </summary>
    public static bool DrawHoverPrefix(Context __0, double __1, double __2, double __3, double __4)
        => PaintState(__0, __1, __2, __3, __4, hover: true);

    private static bool PaintState(Context ctx, double x, double y, double w, double h, bool hover)
    {
        try
        {
            if (!ModsScreenState.Active(Part) || ctx is null)
            {
                return true;
            }
            ReportBypassedHooks();
            if (w > 0 && h > 0)
            {
                UixStateStyles styles = UixStyleRegistry.Resolve(UixModsScreenStyles.CardButtonIconClass, MainMenuUi.Theme);
                ctx.Save();
                try
                {
                    ModsPaint.Fill(ctx, hover ? UixModCardIconButtons.HoverOverlay(styles) : styles.Normal, x, y, w, h);
                }
                finally
                {
                    ctx.Restore();
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            return true;
        }
    }

    /// <summary>BetterMods' own glyph draw: the BetterUIX glyph for the icons BetterUIX knows (skip BetterMods'), else BetterMods' draw.</summary>
    public static bool DrawPrefix(object?[] __args)
    {
        try
        {
            if (!ModsScreenState.Active(Part) || __args.Length < 6 || __args[0] is not Context ctx
                || UixModCardIconButtons.Map(__args[1]?.ToString()) is not { } look)
            {
                return true;
            }
            double x = (double)__args[2]!;
            double y = (double)__args[3]!;
            double w = (double)__args[4]!;
            double h = (double)__args[5]!;
            ReportBypassedHooks();
            DrawGlyph(ctx, MainMenuUi.Theme, look, ModsPaint.Rect(x, y, w, h), (float)ModsPaint.Scale);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            return true;
        }
    }

    // ---------- drawing ----------

    /// <summary>
    /// The glyph of <paramref name="look"/> centred in <paramref name="button"/> (render px): the icon in its class's Normal text colour
    /// (<see cref="UixModCardIconLook.ClassName"/>), for an "off" look with the slash (<c>mods.cardbutton.icon.slash</c>: a halo in its
    /// border colour, then the stroke in its text colour). Cairo only; draws nothing for an empty rect.
    /// </summary>
    public static void DrawGlyph(Context ctx, UixTheme theme, UixModCardIconLook look, UixRect button, float scale)
    {
        UixRect icon = UixModCardIconButtons.IconRect(button, scale);
        if (icon.Width <= 0f)
        {
            return;
        }
        UixVisual glyph = UixStyleRegistry.Resolve(look.ClassName, theme).Normal;
        LoadingDraw.Icon(ctx, look.Icon, icon.X, icon.Y, icon.Width, glyph.TextColor.MultiplyAlpha(Math.Clamp(glyph.Opacity, 0f, 1f)));
        if (!look.Off)
        {
            return;
        }
        UixVisual slash = UixStyleRegistry.Resolve(UixModsScreenStyles.CardButtonIconSlashClass, theme).Normal;
        float opacity = Math.Clamp(slash.Opacity, 0f, 1f);
        float stroke = UixIconScale.StrokePx(UixModCardIconButtons.SlashStroke, icon.Width);
        (float x1, float y1, float x2, float y2) = UixModCardIconButtons.Slash(icon);
        ctx.Save();
        try
        {
            ctx.LineCap = LineCap.Round;
            ctx.NewPath();
            ctx.MoveTo(x1, y1);
            ctx.LineTo(x2, y2);
            float halo = slash.BorderWidth * scale;
            if (halo > 0f && slash.BorderColor.A > 0f)
            {
                UixColor b = slash.BorderColor.MultiplyAlpha(opacity);
                ctx.SetSourceRGBA(b.R, b.G, b.B, b.A);
                ctx.LineWidth = stroke + 2f * halo;
                ctx.StrokePreserve();
            }
            UixColor c = slash.TextColor.MultiplyAlpha(opacity);
            ctx.SetSourceRGBA(c.R, c.G, c.B, c.A);
            ctx.LineWidth = stroke;
            ctx.Stroke();
        }
        finally
        {
            ctx.Restore();
        }
    }

    // ---------- bypassed hooks (CLAUDE.md replacing-prefix rule) ----------

    /// <summary>
    /// First BetterUIX paint of the session: one Notification per foreign Harmony owner that patches what BetterMods' skipped paint methods
    /// (<c>ModCardIcons.Draw</c> / <c>DrawFrame</c> / <c>DrawHover</c>) would have run - transpilers on them and any patch on a method
    /// their bodies call (read from their IL, so BetterMods' private helpers are covered whatever they are named). Prefixes and
    /// postfixes on the paint methods themselves still run. Logging only; never throws.
    /// </summary>
    private static void ReportBypassedHooks()
    {
        if (bypassChecked || Replaced.Count == 0)
        {
            return;
        }
        bypassChecked = true;
        ILogger logger = ModsScreenState.Logger;
        try
        {
            var hooks = new List<UixBypassedHook>();
            var seen = new HashSet<MethodBase>();
            foreach (MethodBase replaced in Replaced)
            {
                if (Harmony.GetPatchInfo(replaced) is { } own)
                {
                    foreach (Patch p in own.Transpilers)
                    {
                        hooks.Add(new UixBypassedHook(p.owner, Name(replaced)));
                    }
                }
                foreach (KeyValuePair<OpCode, object> instruction in PatchProcessor.ReadMethodBody(replaced))
                {
                    if (instruction.Value is not MethodBase callee || !seen.Add(callee) || Harmony.GetPatchInfo(callee) is not { } info)
                    {
                        continue;
                    }
                    foreach (Patch p in Concat(info.Prefixes, info.Postfixes, info.Transpilers, info.Finalizers))
                    {
                        hooks.Add(new UixBypassedHook(p.owner, Name(callee)));
                    }
                }
            }
            foreach (UixBypassedHookGroup group in UixBypassedHooks.ByForeignOwner(hooks))
            {
                if (BypassLog.TryReport(group.Owner))
                {
                    logger.Notification("{0}", UixBypassedHooks.Message("BetterUIX's look of BetterMods' icon card buttons", group,
                        $"Set \"{UixVanillaUiConfigJson.RestyleBetterModsIconButtonsKey}\": false in {VanillaUiConfig.FileName} for BetterMods' own glyph"));
                }
            }
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] {0}: checking other mods' hooks failed: {1}", Part, ex.Message);
        }
    }

    private static IEnumerable<Patch> Concat(params IEnumerable<Patch>?[] lists)
    {
        foreach (IEnumerable<Patch>? list in lists)
        {
            if (list is null)
            {
                continue;
            }
            foreach (Patch p in list)
            {
                yield return p;
            }
        }
    }

    private static string Name(MethodBase method) => method.DeclaringType?.Name + "." + method.Name;
}
