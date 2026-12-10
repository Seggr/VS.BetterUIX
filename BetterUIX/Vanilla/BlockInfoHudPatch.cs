using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B, run 2 item h1) of the block / entity info HUD text (VintagestoryLib <see cref="HudElementBlockAndEntityInfo"/>,
/// Ctrl+B), behind <see cref="UixVanillaUiConfig.RestyleBlockInfoHud"/>. The panel is already the game overlay restyle; this themes the
/// text without touching content or layout behaviour:
/// <list type="bullet">
/// <item>a TRANSPILER on the private <c>ComposeBlockInfoHud</c> swaps its one <c>CairoFont.WhiteSmallishText()</c> (title) and one
/// <c>CairoFont.WhiteDetailText()</c> (rich-text base font) call for <see cref="TitleFont"/> / <see cref="DetailFont"/>: the theme's
/// faces at the theme's text sizes (<see cref="UixBlockInfoHudStyles.TitleSize"/> / <see cref="UixBlockInfoHudStyles.DetailSize"/>,
/// 17 / 15 by default instead of vanilla's 20 / 14) in the <see cref="UixBlockInfoHudStyles"/> label colours, vanilla's fonts for
/// subclasses, without a runtime, with the key off or after a failure. Vanilla still measures and lays out with the swapped fonts
/// (auto box title, rich text width up to 500), so the box fits the new sizes;</item>
/// <item>a PREFIX forces vanilla's rebuild (clears the private <c>title</c>) when the theme, the style registry generation or the
/// restyle state changed since the HUD was last built, so theme / style-document changes apply within vanilla's 500 ms tick;</item>
/// <item>a POSTFIX maps VTML trait / flavour colours of the freshly built rich text to the theme (<see cref="UixVtmlColors"/>; links
/// keep theirs) and re-renders it only when one changed.</item>
/// </list>
/// The element keys, composer, timing, rich text links and icons stay vanilla.
/// </summary>
internal static class BlockInfoHudPatch
{
    public const string Name = "block info HUD text restyle";

    /// <summary>Vanilla's rich text element key in the <c>blockinfohud</c> composer.</summary>
    private const string RichtextKey = "rt";

    private static readonly MethodInfo? WhiteSmallishText =
        AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.WhiteSmallishText), Type.EmptyTypes);

    private static readonly MethodInfo? WhiteDetailText =
        AccessTools.DeclaredMethod(typeof(CairoFont), nameof(CairoFont.WhiteDetailText), Type.EmptyTypes);

    /// <summary>What each HUD instance was last built with.</summary>
    private static readonly ConditionalWeakTable<object, StrongBox<BuildStamp>> Stamps = new();

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(HudElementBlockAndEntityInfo);
        MethodInfo? compose = AccessTools.DeclaredMethod(type, "ComposeBlockInfoHud", Type.EmptyTypes);
        if (compose is null || WhiteSmallishText is null || WhiteDetailText is null
            || AccessTools.DeclaredField(type, "title") is null || AccessTools.DeclaredField(type, "composer") is null)
        {
            logger.Warning("[BetterUIX] {0}: HudElementBlockAndEntityInfo.ComposeBlockInfoHud (or its fields) was not found; keeping vanilla block info text.", Name);
            return null;
        }
        // Transpiled IL cannot be taken back at runtime: TitleFont / DetailFont are the gate (vanilla's fonts while the feature yields).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleBlockInfoHud, UixTargetRole.Other, compose);
        harmony.Patch(compose,
            prefix: new HarmonyMethod(typeof(BlockInfoHudPatch), nameof(ComposePrefix)),
            postfix: new HarmonyMethod(typeof(BlockInfoHudPatch), nameof(ComposePostfix)),
            transpiler: new HarmonyMethod(typeof(BlockInfoHudPatch), nameof(Transpiler)));
        return compose;
    }

    /// <summary>
    /// Replaces the one <c>call CairoFont.WhiteSmallishText()</c> and the one <c>call CairoFont.WhiteDetailText()</c> with
    /// <c>ldarg.0; call TitleFont(object)</c> / <c>ldarg.0; call DetailFont(object)</c>. Throws (so the host keeps vanilla) when either
    /// call is not found exactly once.
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        Swap(code, WhiteSmallishText!, nameof(TitleFont));
        Swap(code, WhiteDetailText!, nameof(DetailFont));
        return code;
    }

    private static void Swap(List<CodeInstruction> code, MethodInfo vanilla, string replacement)
    {
        int[] calls = code.Select((ins, i) => (ins, i)).Where(t => t.ins.Calls(vanilla)).Select(t => t.i).ToArray();
        if (calls.Length != 1)
        {
            string reason = $"expected one CairoFont.{vanilla.Name}() call in ComposeBlockInfoHud, found {calls.Length}";
            VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.RestyleBlockInfoHud, "IL did not match: " + reason);
            throw new InvalidOperationException(reason);
        }
        int at = calls[0];
        CodeInstruction call = code[at];
        var load = new CodeInstruction(OpCodes.Ldarg_0);
        load.labels.AddRange(call.labels);
        call.labels.Clear();
        code[at] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(BlockInfoHudPatch), replacement, new[] { typeof(object) }))
        {
            blocks = call.blocks,
        };
        code.Insert(at, load);
    }

    /// <summary>The title font for <paramref name="hud"/> (themed for the exact vanilla type, vanilla's otherwise).</summary>
    public static CairoFont TitleFont(object hud) => IsVanillaHud(hud) ? CreateTitleFont() : CairoFont.WhiteSmallishText();

    /// <summary>The rich-text base font for <paramref name="hud"/> (themed for the exact vanilla type, vanilla's otherwise).</summary>
    public static CairoFont DetailFont(object hud) => IsVanillaHud(hud) ? CreateDetailFont() : CairoFont.WhiteDetailText();

    /// <summary>The themed title font while the restyle is active (also the showcase demo), else vanilla's <c>WhiteSmallishText</c>.</summary>
    internal static CairoFont CreateTitleFont()
    {
        if (Runtime() is { } runtime)
        {
            try
            {
                UixTheme theme = runtime.Theme;
                return UixFonts.Create(theme.Typography,
                    UixBlockInfoHudStyles.TitleSize(theme),
                    UixBlockInfoHudStyles.TitleWeight, UixBlockInfoHudStyles.TitleColor(theme));
            }
            catch (Exception ex)
            {
                LegacyRestyle.Fail(Name, ex);
            }
        }
        return CairoFont.WhiteSmallishText();
    }

    /// <summary>The themed detail base font while the restyle is active (also the showcase demo), else vanilla's <c>WhiteDetailText</c>.</summary>
    internal static CairoFont CreateDetailFont()
    {
        if (Runtime() is { } runtime)
        {
            try
            {
                UixTheme theme = runtime.Theme;
                return UixFonts.Create(theme.Typography,
                    UixBlockInfoHudStyles.DetailSize(theme),
                    UixBlockInfoHudStyles.DetailWeight(theme), UixBlockInfoHudStyles.DetailColor(theme));
            }
            catch (Exception ex)
            {
                LegacyRestyle.Fail(Name, ex);
            }
        }
        return CairoFont.WhiteDetailText();
    }

    /// <summary>Forces vanilla's rebuild when what the HUD was built with is stale; remembers the rich text to spot a rebuild.</summary>
    public static void ComposePrefix(object __instance, ref string? ___title, GuiComposer? ___composer, out GuiElement? __state)
    {
        __state = null;
        try
        {
            __state = ___composer?.GetElement(RichtextKey);
            if (Stamps.TryGetValue(__instance, out StrongBox<BuildStamp>? built) && !built.Value.Matches(CurrentStamp(__instance)))
            {
                // Vanilla rebuilds when the title or detail differ; null never equals the freshly read name.
                ___title = null;
            }
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    /// <summary>After a rebuild: records the stamp and maps the VTML colours of the new rich text.</summary>
    public static void ComposePostfix(object __instance, GuiComposer? ___composer, GuiElement? __state)
    {
        if (___composer?.GetElement(RichtextKey) is not GuiElementRichtext rich || ReferenceEquals(rich, __state))
        {
            return;
        }
        BuildStamp stamp = CurrentStamp(__instance);
        Stamps.AddOrUpdate(__instance, new StrongBox<BuildStamp>(stamp));
        if (stamp.Theme is not { } theme)
        {
            return;
        }
        try
        {
            if (RecolourVtml(rich, theme))
            {
                rich.RecomposeText();
            }
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    /// <summary>Maps vanilla VTML colours of the text components to the theme (links keep theirs); true when any changed.</summary>
    private static bool RecolourVtml(GuiElementRichtext rich, UixTheme theme)
    {
        bool changed = false;
        foreach (RichTextComponentBase component in rich.Components ?? Array.Empty<RichTextComponentBase>())
        {
            if (component is RichTextComponent { Font: { } font } text and not LinkTextComponent
                && UixVtmlColors.Map(font.Color, theme) is { } mapped)
            {
                text.Font = font.Clone().WithColor(mapped);
                changed = true;
            }
        }
        return changed;
    }

    private static bool IsVanillaHud(object? hud) => hud is not null && hud.GetType() == typeof(HudElementBlockAndEntityInfo);

    private static UixRuntime? Runtime() => LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleBlockInfoHud, c => c.RestyleBlockInfoHud);

    private static BuildStamp CurrentStamp(object hud)
        => IsVanillaHud(hud) && Runtime() is { } runtime
            ? new BuildStamp(runtime.Theme, UixStyleRegistry.Generation)
            : new BuildStamp(null, 0);

    /// <summary>What the HUD text was built with: the theme (null = vanilla fonts) and the style registry generation.</summary>
    private readonly record struct BuildStamp(UixTheme? Theme, int Generation)
    {
        public bool Matches(BuildStamp other)
            => ReferenceEquals(Theme, other.Theme) && (Theme is null || Generation == other.Generation);
    }
}
