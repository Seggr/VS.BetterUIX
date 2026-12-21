using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Joined, right-to-left Arabic everywhere text is drawn (<see cref="UixVanillaUiConfig.ArabicText"/>; rules: <see cref="UixArabicText"/>,
/// <see cref="UixArabicDrawing"/>, <see cref="UixArabicRichText"/>). Cairo's toy text API draws one glyph per character from left to right.
/// <list type="bullet">
/// <item><b>Text calls</b>, in every language: prefixes on <c>Cairo.Context.ShowText</c>, <c>TextPath</c> and <c>TextExtents</c> (the string
/// overloads), the only three text calls of the game, BetterUIX and other mods. They exchange the string for its drawn form, so drawing and
/// measuring agree and nobody's stored text changes. A string without Arabic costs one vectorised scan.</item>
/// <item><b>Italic text</b>, in every language and script: a postfix on <c>CairoFont.SetupContext</c> names the selected faces, and the same
/// text calls draw and measure a string upright when only the upright cut has its characters (<see cref="UixUprightText"/>; Arial's italic
/// has no Arabic).</item>
/// <item><b>Layout and text fields</b>, from the first time the loaded language is a right-to-left one: the order of rich text parts in a line
/// (<c>GuiElementRichtext.CalcHeightAndPositions</c>), wrapped static text (<c>TextDrawUtil.DrawMultilineText</c> inside the two callers that
/// know the whole text), and the caret, selection, clicks and arrow keys of <c>GuiElementEditableTextBase</c>.</item>
/// </list>
/// <para>
/// Inlining (measured with 0Harmony 2.4.2 on .NET 10): the three Cairo methods are tiny. The JIT inlines them into callers that got hot, and
/// such a caller never sees a later patch. The main menu can make vanilla's text methods hot before a world loads this mod, so together with
/// the second group they are compiled again (<see cref="Recompiled"/>, an empty transpiler). Methods compiled after the patch do not inline it.
/// </para>
/// <para>
/// Process-lifetime under <see cref="VanillaUiHost.HarmonyId"/>, like <see cref="GuiStyleSessionEndReset"/>: applied once by whichever comes
/// first, the main menu (<see cref="MainMenu.MainMenuHost.Activate"/>) or a world, applied again when another mod removed it, never in a
/// host's recorded patches. With the switch off nothing is patched, or (switched off later) every patch does nothing.
/// </para>
/// </summary>
internal static class ArabicTextPatch
{
    public const string Name = "Arabic text (joined letters, right to left)";
    private const string ItalicName = "Arabic text: italic text upright where the italic font lacks its letters";
    private const string LayoutName = "Arabic text: rich text order and right-aligned paragraphs";
    private const string FieldsName = "Arabic text: caret, selection and arrow keys of text fields";
    private const string RecompileName = "Arabic text: vanilla text methods compiled again";

    private const int LeftKey = (int)GlKeys.Left;
    private const int RightKey = (int)GlKeys.Right;

    private static readonly object Gate = new();
    private static Harmony? harmony;
    private static bool enabled;
    private static bool rtlApplied;

    /// <summary>The text of the static text being drawn on this thread (its wrapped lines alone do not show where paragraphs end).</summary>
    [ThreadStatic]
    private static string? drawnText;

    /// <summary>
    /// Applies the patches the switch and the loaded language ask for, unless they are in place. The main menu's activation and every world
    /// start. Never throws.
    /// </summary>
    public static void Install(ILogger logger, UixVanillaUiConfig config)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(config);
        lock (Gate)
        {
            enabled = config.ArabicText;
        }
        Sync(logger);
    }

    /// <summary>
    /// The same after the loaded language may have changed: the patches a right-to-left language needs come with the first one. Never throws.
    /// </summary>
    public static void Sync(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        try
        {
            lock (Gate)
            {
                if (!enabled)
                {
                    UixArabicDrawing.IsActive = false;
                    return;
                }
                harmony ??= new Harmony(VanillaUiHost.HarmonyId);
                if (!IsPatched(TextCall(nameof(Context.ShowText)), nameof(TextPrefix)))
                {
                    // Also after another mod's UnpatchAll(null): then the second group is gone too.
                    rtlApplied = false;
                    UixArabicDrawing.IsActive = VanillaUiPatching.TryPatch(harmony, logger, Name, ApplyTextCalls) is not null;
                    if (UixArabicDrawing.IsActive)
                    {
                        VanillaUiPatching.TryPatch(harmony, logger, ItalicName, ApplyItalic);
                    }
                }
                else
                {
                    UixArabicDrawing.IsActive = true;
                }
                if (UixArabicDrawing.IsRtlLanguage && !rtlApplied)
                {
                    rtlApplied = true;
                    VanillaUiPatching.TryPatch(harmony, logger, LayoutName, ApplyLayout);
                    UixArabicDrawing.OrdersTextFields = VanillaUiPatching.TryPatch(harmony, logger, FieldsName, ApplyTextFields) is not null;
                    VanillaUiPatching.TryPatch(harmony, logger, RecompileName, ApplyRecompile);
                }
            }
        }
        catch (Exception ex)
        {
            UixArabicDrawing.IsActive = false;
            logger.Warning("[BetterUIX] {0} failed to install; Arabic stays as vanilla draws it: {1}", Name, ex);
        }
    }

    // --- Cairo's text calls ---

    private static IReadOnlyList<MethodBase> ApplyTextCalls(Harmony h, ILogger logger)
        => Patch(h,
            (TextCall(nameof(Context.ShowText)), nameof(TextPrefix), null, nameof(TextFinalizer)),
            (TextCall(nameof(Context.TextPath)), nameof(TextPrefix), null, nameof(TextFinalizer)),
            (TextCall(nameof(Context.TextExtents)), nameof(TextPrefix), null, nameof(TextFinalizer)));

    private static IReadOnlyList<MethodBase> ApplyItalic(Harmony h, ILogger logger)
        => Patch(h, (Method(typeof(CairoFont), nameof(CairoFont.SetupContext), typeof(Context)), null, nameof(FontPostfix), null));

    private static MethodInfo TextCall(string name) => Method(typeof(Context), name, typeof(string));

    /// <summary>The face first: which joined letters can be used depends on it.</summary>
    private static void TextPrefix(Context __instance, ref string __0, out FontFace? __state)
    {
        __state = UixArabicDrawing.IsActive ? UixUprightText.Use(__instance, __0) : null;
        if (UixArabicText.Contains(__0))
        {
            __0 = UixArabicDrawing.OnDraw(__instance, __0);
        }
    }

    private static void TextFinalizer(Context __instance, FontFace? __state) => UixUprightText.Restore(__instance, __state);

    /// <summary>After <see cref="FontWeightPatch"/>'s postfix, which may select another cut.</summary>
    [HarmonyPriority(Priority.Last)]
    private static void FontPostfix(CairoFont __instance, Context ctx)
    {
        try
        {
            (string family, FontSlant slant, FontWeight weight) = FontWeightPatch.FaceOf(__instance);
            UixUprightText.Selected(ctx, family, slant, weight);
        }
        catch (Exception)
        {
            // Never break text drawing: the text stays slanted.
        }
    }

    // --- Layout ---

    private static IReadOnlyList<MethodBase> ApplyLayout(Harmony h, ILogger logger)
        => Patch(h,
            (Method(typeof(GuiElementRichtext), nameof(GuiElementRichtext.CalcHeightAndPositions)), null, nameof(RichTextPostfix), null),
            (Method(typeof(TextDrawUtil), nameof(TextDrawUtil.AutobreakAndDrawMultilineText), typeof(Context), typeof(CairoFont), typeof(string),
                typeof(double), typeof(double), typeof(TextFlowPath[]), typeof(EnumTextOrientation), typeof(EnumLinebreakBehavior)),
                nameof(StaticTextPrefix), null, nameof(StaticTextFinalizer)),
            (Method(typeof(GuiElementTextBase), nameof(GuiElementTextBase.DrawMultilineTextAt), typeof(Context), typeof(double), typeof(double),
                typeof(EnumTextOrientation)), nameof(ElementTextPrefix), null, nameof(StaticTextFinalizer)),
            (Method(typeof(TextDrawUtil), nameof(TextDrawUtil.DrawMultilineText), typeof(Context), typeof(CairoFont), typeof(TextLine[]),
                typeof(EnumTextOrientation)), nameof(DrawLinesPrefix), null, null));

    private static void RichTextPostfix(GuiElementRichtext __instance, TextFlowPath[] ___flowPath) => UixArabicRichText.Order(__instance, ___flowPath);

    private static void StaticTextPrefix(string text) => drawnText = UixArabicText.Contains(text) ? text : null;

    private static void ElementTextPrefix(string ___text) => drawnText = UixArabicText.Contains(___text) ? ___text : null;

    private static void StaticTextFinalizer() => drawnText = null;

    private static void DrawLinesPrefix(CairoFont font, TextLine[] lines, EnumTextOrientation orientation)
    {
        if (drawnText is { } text)
        {
            drawnText = null;
            UixArabicDrawing.OrderLines(font, text, lines, align: orientation == EnumTextOrientation.Left);
        }
    }

    // --- Text fields ---

    private static IReadOnlyList<MethodBase> ApplyTextFields(Harmony h, ILogger logger)
    {
        Type field = typeof(GuiElementEditableTextBase);
        return Patch(h,
            (Method(field, "RecomposeText"), nameof(EditedTextPrefix), null, nameof(EditedTextFinalizer)),
            (Method(field, nameof(GuiElementEditableTextBase.SetCaretPos), typeof(int), typeof(int)), null, nameof(CaretPostfix), null),
            (Method(field, nameof(GuiElementEditableTextBase.SetCaretPos), typeof(double), typeof(double)), null, nameof(ClickPostfix), null),
            (Method(field, "RenderSelectionLine", typeof(int), typeof(int), typeof(int)), nameof(SelectionPrefix), null, null),
            (Method(field, nameof(GuiElementEditableTextBase.OnKeyDown), typeof(ICoreClientAPI), typeof(KeyEvent)), nameof(KeyPrefix), null,
                nameof(KeyFinalizer)));
    }

    private static void EditedTextPrefix() => UixArabicDrawing.SetEditing(true);

    private static void EditedTextFinalizer() => UixArabicDrawing.SetEditing(false);

    /// <summary>Vanilla puts the caret behind the width of the text before it, as if that text grew to the right.</summary>
    private static void CaretPostfix(GuiElementEditableTextBase __instance, List<string> ___lines, bool ___hideCharacters, double ___rightSpacing,
        ref double ___caretX, ref double ___renderLeftOffset)
    {
        try
        {
            if (___hideCharacters || !UixArabicDrawing.IsRtlLanguage)
            {
                return;
            }
            string line = ___lines[__instance.CaretPosLine];
            if (UixArabicText.Contains(line))
            {
                ___caretX = UixArabicDrawing.CaretX(__instance.Font, line, __instance.CaretPosInLine);
                ___renderLeftOffset = Math.Max(0.0, ___caretX - __instance.Bounds.InnerWidth + ___rightSpacing);
            }
        }
        catch (Exception)
        {
            // The caret stays where vanilla put it.
        }
    }

    private static void ClickPostfix(GuiElementEditableTextBase __instance, double x, List<string> ___lines, bool ___hideCharacters)
    {
        try
        {
            if (!___hideCharacters && UixArabicDrawing.IsRtlLanguage
                && UixArabicDrawing.CaretAt(__instance.Font, ___lines[__instance.CaretPosLine], x) is { } at && at != __instance.CaretPosInLine)
            {
                __instance.SetCaretPos(at, __instance.CaretPosLine);
            }
        }
        catch (Exception)
        {
            // The caret stays where vanilla put it.
        }
    }

    /// <summary>
    /// Replaces vanilla's one rectangle for lines with Arabic only (its callees: two measurements and one <c>Render2DTexture...</c> call, which
    /// this makes too). Any failure: vanilla's rectangle.
    /// </summary>
    private static bool SelectionPrefix(GuiElementEditableTextBase __instance, int fromX, int toX, int lineIndex, List<string> ___lines,
        bool ___hideCharacters, double ___leftPadding, double ___topPadding, double ___renderLeftOffset, int ___selectionTextureId, ICoreClientAPI ___api)
    {
        try
        {
            if (___hideCharacters || !UixArabicDrawing.IsRtlLanguage || !UixArabicText.Contains(___lines[lineIndex]))
            {
                return true;
            }
            string line = ___lines[lineIndex];
            if (UixArabicDrawing.SelectionSpans(__instance.Font, line, fromX, toX == -1 ? line.Length : toX) is not { } spans)
            {
                return true;
            }
            double left = __instance.Bounds.renderX + ___leftPadding - ___renderLeftOffset;
            double height = __instance.Font.GetFontExtents().Height;
            double top = __instance.Bounds.renderY + ___topPadding + height * lineIndex;
            foreach ((double from, double to) in spans)
            {
                ___api.Render.Render2DTexturePremultipliedAlpha(___selectionTextureId, left + from, top, to - from, height);
            }
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }

    /// <summary>
    /// In a right-to-left line the left arrow goes to the next character: the two arrow keys change places for vanilla's handler (with its Ctrl
    /// and Shift variants) and are put back afterwards.
    /// </summary>
    private static void KeyPrefix(GuiElementEditableTextBase __instance, KeyEvent args, List<string> ___lines, out int __state)
    {
        __state = args?.KeyCode ?? 0;
        if (args is null || __state is not (LeftKey or RightKey) || !__instance.HasFocus)
        {
            return;
        }
        int line = __instance.CaretPosLine;
        if (line >= 0 && line < ___lines.Count && UixArabicDrawing.ReadsRightToLeft(___lines[line]))
        {
            args.KeyCode = __state == LeftKey ? RightKey : LeftKey;
        }
    }

    private static void KeyFinalizer(KeyEvent args, int __state)
    {
        if (args is not null && __state is LeftKey or RightKey)
        {
            args.KeyCode = __state;
        }
    }

    // --- Stale inlined copies ---

    /// <summary>
    /// Vanilla methods that call Cairo's text calls (or the tiny <c>CairoFont.GetTextExtents</c>) for translated text and can be hot before
    /// this mod runs. Others are missing on purpose: a stale one only measures or draws like vanilla.
    /// </summary>
    private static IEnumerable<MethodInfo?> Recompiled()
    {
        yield return AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.GetTextExtents), new[] { typeof(string) });
        yield return AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.AutoBoxSize));
        yield return AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.AutoFontSize));
        yield return AccessTools.DeclaredMethod(typeof(TextDrawUtil), nameof(TextDrawUtil.DrawTextLine));
        yield return AccessTools.DeclaredMethod(typeof(TextDrawUtil), nameof(TextDrawUtil.Lineize), new[]
        {
            typeof(Context), typeof(string), typeof(EnumLinebreakBehavior), typeof(TextFlowPath[]), typeof(double), typeof(double), typeof(double),
            typeof(bool),
        });
        yield return AccessTools.DeclaredMethod(typeof(TextTextureUtil), nameof(TextTextureUtil.GenTextTexture),
            new[] { typeof(string), typeof(CairoFont), typeof(int), typeof(int), typeof(TextBackground) });
        yield return AccessTools.DeclaredMethod(typeof(GuiElementTextButton), "ComposeButton");
        yield return AccessTools.DeclaredMethod(typeof(GuiElementHorizontalTabs), nameof(GuiElementHorizontalTabs.ComposeTextElements));
        yield return AccessTools.DeclaredMethod(typeof(GuiElementVerticalTabs), nameof(GuiElementVerticalTabs.ComposeTextElements));
    }

    private static IReadOnlyList<MethodBase> ApplyRecompile(Harmony h, ILogger logger)
    {
        var done = new List<MethodBase>();
        var same = new HarmonyMethod(typeof(ArabicTextPatch), nameof(SameCode));
        foreach (MethodInfo method in Recompiled().OfType<MethodInfo>())
        {
            h.Patch(method, transpiler: same);
            done.Add(method);
        }
        return done;
    }

    private static IEnumerable<CodeInstruction> SameCode(IEnumerable<CodeInstruction> instructions) => instructions;

    // --- Helpers ---

    private static MethodInfo Method(Type type, string name, params Type[] parameters)
        => AccessTools.DeclaredMethod(type, name, parameters)
            ?? throw new MissingMethodException(type.Name, name + "(" + string.Join(", ", parameters.Select(p => p.Name)) + ")");

    /// <summary>Patches all targets or none: a failure removes what this call added.</summary>
    private static IReadOnlyList<MethodBase> Patch(Harmony h, params (MethodInfo Original, string? Prefix, string? Postfix, string? Finalizer)[] targets)
    {
        static HarmonyMethod? Of(string? name) => name is null ? null : new HarmonyMethod(typeof(ArabicTextPatch), name);
        var done = new List<MethodBase>();
        try
        {
            foreach ((MethodInfo original, string? prefix, string? postfix, string? finalizer) in targets)
            {
                h.Patch(original, Of(prefix), Of(postfix), finalizer: Of(finalizer));
                done.Add(original);
            }
            return done;
        }
        catch (Exception)
        {
            foreach ((MethodInfo original, string? prefix, string? postfix, string? finalizer) in targets.Take(done.Count))
            {
                foreach (string name in new[] { prefix, postfix, finalizer }.OfType<string>())
                {
                    h.Unpatch(original, AccessTools.DeclaredMethod(typeof(ArabicTextPatch), name));
                }
            }
            throw;
        }
    }

    private static bool IsPatched(MethodInfo original, string prefix)
    {
        MethodInfo patch = AccessTools.DeclaredMethod(typeof(ArabicTextPatch), prefix);
        return Harmony.GetPatchInfo(original) is { } info && info.Prefixes.Any(p => p.owner == VanillaUiHost.HarmonyId && p.PatchMethod == patch);
    }
}
