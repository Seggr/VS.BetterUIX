using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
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
/// keep theirs) and re-renders it only when one changed;</item>
/// <item>while Komet is loaded, the prefix / FINALIZER make every rebuild upload into fresh textures (<see cref="KometTextures"/>).</item>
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
            transpiler: new HarmonyMethod(typeof(BlockInfoHudPatch), nameof(Transpiler)),
            finalizer: new HarmonyMethod(typeof(BlockInfoHudPatch), nameof(ComposeFinalizer)));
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
        KometTextures.Lend(___composer, __state as GuiElementRichtext);
    }

    /// <summary>Settles the Komet texture loan (<see cref="KometTextures"/>) whether or not vanilla's compose threw.</summary>
    public static void ComposeFinalizer() => KometTextures.Settle();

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
                KometTextures.Recompose(rich);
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

    /// <summary>
    /// Workaround for a Komet (modid <c>komet</c>, seen on 3.2.0, Vulkan-only "lean" mode) bug: an in-place whole-texture
    /// <c>TexSubImage2D</c> from <c>LoadOrUpdateCairoTexture</c> is written to Komet's Vulkan image and skipped on the GL side, then
    /// Komet's <c>LoadOrUpdateCairoTexture</c> postfix marks the image stale and reads the never-updated GL pixels back, so the HUD
    /// keeps showing the previous block / entity text. Vanilla hits that path on every rebuild: it hands the old rich text texture
    /// to the new element and keeps the composer's static texture, and both compose at max(new, old) size, so a shrinking HUD is
    /// always an in-place update. A brand-new texture (<c>TexImage2D</c>) syncs correctly, so while Komet is loaded the prefix
    /// LENDS the composer an empty texture in each slot (rich text, static elements) and keeps the real ones; the finalizer then
    /// gives a real texture back where its slot still holds the untouched loan (no rebuild), and disposes it where vanilla adopted
    /// the loan (rebuild: it now holds a fresh texture, created while the old one was still alive, so its id is new). One compose
    /// per rebuild, no GL work and no compose without one. Any failure logs once and turns the workaround off (vanilla behaviour).
    /// Main thread only (texture uploads throw elsewhere); vanilla's compose does not re-enter itself.
    /// Other-mod workaround rules (<see cref="ModCompat"/>): gated on Komet being loaded (<see cref="ModCompat.IsActive"/>; without it
    /// vanilla's in-place updates stay), and every compose that actually ends on a fresh texture reports <see cref="Workaround"/>.
    /// Found in Komet 3.2.0.
    /// </summary>
    private static class KometTextures
    {
        private const string KometModId = "komet";

        /// <summary>Found in Komet 3.2.0 (Vulkan-only lean mode).</summary>
        private static readonly UixWorkaround Workaround = new(
            Id: "komet-inplace-gui-texture-update",
            OffendingModId: KometModId,
            FoundInVersion: "3.2.0",
            TheirMistake: "Komet (Vulkan-only lean mode) skips the GL upload for same-size in-place texture updates "
                + "(glTexSubImage2D -> GlBehind), but its LoadOrUpdateCairoTexture postfix marks the Vulkan image stale and ReadBack "
                + "re-imports the old GL pixels, so in-place GUI texture updates show stale content",
            OurWorkaround: "the block / entity info HUD (Ctrl+B) composed into fresh textures instead of updating its rich text and "
                + "static textures in place, and disposed the replaced ones");

        private static readonly AccessTools.FieldRef<GuiComposer, LoadedTexture>? StaticTextureRef = TryStaticTextureRef();

        private static bool failed;

        [ThreadStatic]
        private static Loan? pending;

        /// <summary>Lends <paramref name="composer"/> empty textures while Komet is loaded (<paramref name="rich"/>: its current rich text).</summary>
        public static void Lend(GuiComposer? composer, GuiElementRichtext? rich)
        {
            pending = null;
            if (composer is null || !Active(out ICoreClientAPI? api))
            {
                return;
            }
            try
            {
                var loan = new Loan(composer, rich);
                pending = loan;
                // Real textures are recorded only after their slot holds the loan: a recorded real one is always settled.
                if (rich?.richtTextTexture is { TextureId: not 0 } richReal)
                {
                    var lent = new LoadedTexture(api);
                    rich.richtTextTexture = lent;
                    loan.RichLent = lent;
                    loan.RichReal = richReal;
                }
                if (StaticTextureRef is { } staticRef && staticRef(composer) is { TextureId: not 0 } staticReal)
                {
                    var lent = new LoadedTexture(api);
                    staticRef(composer) = lent;
                    loan.StaticLent = lent;
                    loan.StaticReal = staticReal;
                }
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        /// <summary>Gives each real texture back where its loan is untouched, else disposes it (exactly once). Never throws.</summary>
        public static void Settle()
        {
            Loan? loan = pending;
            pending = null;
            if (loan is null)
            {
                return;
            }
            bool adopted = false;
            try
            {
                if (loan.RichReal is { } richReal)
                {
                    if (loan.Rich is { } rich && ReferenceEquals(rich.richtTextTexture, loan.RichLent) && loan.RichLent!.TextureId == 0)
                    {
                        rich.richtTextTexture = richReal;
                    }
                    else
                    {
                        richReal.Dispose();
                        adopted = true;
                    }
                }
                if (loan.StaticReal is { } staticReal)
                {
                    if (StaticTextureRef is { } staticRef && ReferenceEquals(staticRef(loan.Composer), loan.StaticLent)
                        && loan.StaticLent!.TextureId == 0)
                    {
                        staticRef(loan.Composer) = staticReal;
                    }
                    else
                    {
                        staticReal.Dispose();
                        adopted = true;
                    }
                }
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
            if (adopted)
            {
                // Vanilla rebuilt into the lent (fresh) texture where it would have updated the old one in place.
                ModCompat.Used(Workaround);
            }
        }

        /// <summary>
        /// <see cref="GuiElementRichtext.RecomposeText"/>, into a fresh texture while Komet is loaded (the recompose after a rebuild
        /// is a same-size in-place update otherwise). Throws like <c>RecomposeText</c>; the element keeps a valid texture.
        /// </summary>
        public static void Recompose(GuiElementRichtext rich)
        {
            LoadedTexture? previous = rich.richtTextTexture;
            if (previous is not { TextureId: not 0 } || !Active(out ICoreClientAPI? api))
            {
                rich.RecomposeText();
                return;
            }
            var fresh = new LoadedTexture(api);
            rich.richtTextTexture = fresh;
            try
            {
                rich.RecomposeText();
            }
            catch
            {
                rich.richtTextTexture = previous;
                fresh.Dispose();
                throw;
            }
            previous.Dispose();
            ModCompat.Used(Workaround);
        }

        private static bool Active([NotNullWhen(true)] out ICoreClientAPI? api)
        {
            api = null;
            if (failed || VanillaUiHost.Current is not { } host)
            {
                return false;
            }
            api = host.Api;
            // Cached per session by ModCompat; a lookup failure means "not loaded": vanilla behaviour.
            return ModCompat.IsActive(KometModId);
        }

        private static void Fail(Exception ex)
        {
            if (!failed)
            {
                failed = true;
                VanillaUiHost.Current?.Logger.Warning(
                    "[BetterUIX] {0}: the Komet texture workaround failed and is off for this session (vanilla texture reuse): {1}", Name, ex);
            }
        }

        private static AccessTools.FieldRef<GuiComposer, LoadedTexture>? TryStaticTextureRef()
        {
            try
            {
                return AccessTools.DeclaredField(typeof(GuiComposer), "staticElementsTexture") is null
                    ? null
                    : AccessTools.FieldRefAccess<GuiComposer, LoadedTexture>("staticElementsTexture");
            }
            catch (Exception)
            {
                // Missing or changed field: the rich text loan still applies.
                return null;
            }
        }

        /// <summary>One compose call's loan: the empty textures handed to the composer and the real ones held back.</summary>
        private sealed class Loan(GuiComposer composer, GuiElementRichtext? rich)
        {
            public GuiComposer Composer { get; } = composer;
            public GuiElementRichtext? Rich { get; } = rich;
            public LoadedTexture? RichReal { get; set; }
            public LoadedTexture? RichLent { get; set; }
            public LoadedTexture? StaticReal { get; set; }
            public LoadedTexture? StaticLent { get; set; }
        }
    }

    /// <summary>What the HUD text was built with: the theme (null = vanilla fonts) and the style registry generation.</summary>
    private readonly record struct BuildStamp(UixTheme? Theme, int Generation)
    {
        public bool Matches(BuildStamp other)
            => ReferenceEquals(Theme, other.Theme) && (Theme is null || Generation == other.Generation);
    }
}
