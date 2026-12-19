using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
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

    /// <summary>
    /// Moves the panel above the temporal gear (<see cref="UixVanillaUiConfig.MoveBlockInfoHud"/>, approved HUD layout mockup, anchor
    /// "Bottom fixed"; geometry <see cref="UixHudPlacement.PlaceBlockInfo"/>, live gear / bar positions <see cref="HudPlacementProbe"/>).
    /// Bounds only, no replacing prefix:
    /// <list type="bullet">
    /// <item>a TRANSPILER on <c>ComposeBlockInfoHud</c> routes its one <c>composer.Compose()</c> call through <see cref="ComposeAndPlace"/>.
    /// Before vanilla's compose it measures the built panel, sets the dialog bounds' top offset (vanilla's <c>CenterTop</c> alignment keeps
    /// the horizontal centring) and, when the panel is taller than the effective cap, shortens the rich text bounds and caps its texture
    /// (<see cref="GuiElementRichtext.MaxHeight"/>) so the overlay and the text stop at the cap;</item>
    /// <item>a POSTFIX (<see cref="Priority.Last"/>, after the text restyle's VTML recompose) re-asserts the capped bounds and re-renders the
    /// clipped rich text into a fresh texture with its last <see cref="UixHudPlacement.ClipFadeHeight"/> rows faded out;</item>
    /// <item>a POSTFIX on <c>Every15ms</c> follows the live positions (resize, GUI scale, bars showing / hiding, the tool-mode icon): a
    /// new top moves the bounds, a new clip amount forces vanilla's rebuild (clears the private <c>title</c> and calls
    /// <c>ComposeBlockInfoHud</c>);</item>
    /// <item>the held-item interaction help of <c>HudHotbar</c> is lifted above the visible panel when they would overlap
    /// (<see cref="KeepHeldHelpClear"/>, TODO-0468, called from <see cref="HotbarPatch.RenderComposers"/>).</item>
    /// </list>
    /// When not even the name line fits below the crosshair the panel keeps vanilla's top centre. Exact vanilla type only; any failure
    /// logs once and rebuilds the panel vanilla's way for the rest of the session.
    /// </summary>
    internal static class Placement
    {
        public const string Name = "block info HUD placement";

        private static readonly MethodInfo? ComposerCompose =
            AccessTools.DeclaredMethod(typeof(GuiComposer), nameof(GuiComposer.Compose), new[] { typeof(bool) });

        private static readonly MethodInfo? Hook = AccessTools.DeclaredMethod(typeof(Placement), nameof(ComposeAndPlace));

        /// <summary>What each HUD instance was last placed with.</summary>
        private static readonly ConditionalWeakTable<object, State> States = new();

        /// <summary>Vanilla <c>HudHotbar</c>'s held-item interaction help composer (<c>DrawWorldInteractionUtil</c>, suffix <c>-heldItem</c>).</summary>
        public const string HeldHelpComposerKey = "worldInteractionHelp-heldItem";

        /// <summary>The block info HUD instance last placed (main thread; the HUD lives for the whole session).</summary>
        private static WeakReference<HudElementBlockAndEntityInfo>? placedHud;

        private static AccessTools.FieldRef<HudElementBlockAndEntityInfo, string?>? titleRef;
        private static Action<HudElementBlockAndEntityInfo>? rebuild;
        private static bool failed;
        private static bool helpFailed;

        [ThreadStatic]
        private static PendingClip? pending;

        /// <summary>Whether the move applies now: key on, not yielded, not failed.</summary>
        public static bool Active()
            => !failed && VanillaUiHost.Current is { Config.MoveBlockInfoHud: true }
                && !VanillaUiHost.ShouldYield(UixCompatFeatures.MoveBlockInfoHud);

        public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
        {
            Type type = typeof(HudElementBlockAndEntityInfo);
            MethodInfo? compose = AccessTools.DeclaredMethod(type, "ComposeBlockInfoHud", Type.EmptyTypes);
            MethodInfo? tick = AccessTools.DeclaredMethod(type, "Every15ms", new[] { typeof(float) });
            if (compose is null || tick is null || ComposerCompose is null || Hook is null || AccessTools.DeclaredField(type, "title") is null)
            {
                logger.Warning("[BetterUIX] {0}: HudElementBlockAndEntityInfo.ComposeBlockInfoHud / Every15ms (or its title field) was not found; "
                    + "keeping the block info HUD at the top centre.", Name);
                return null;
            }
            int calls = PatchProcessor.GetOriginalInstructions(compose).Count(ins => ins.Calls(ComposerCompose));
            if (calls != 1)
            {
                logger.Warning("[BetterUIX] {0}: expected one GuiComposer.Compose call in ComposeBlockInfoHud, found {1}; keeping the block info "
                    + "HUD at the top centre.", Name, calls);
                return null;
            }
            titleRef = AccessTools.FieldRefAccess<HudElementBlockAndEntityInfo, string?>("title");
            rebuild = AccessTools.MethodDelegate<Action<HudElementBlockAndEntityInfo>>(compose);
            VanillaUiHost.AddCompatTargets(UixCompatFeatures.MoveBlockInfoHud, UixTargetRole.Other, compose, tick);
            var patched = new List<MethodBase>();
            try
            {
                harmony.Patch(compose,
                    postfix: new HarmonyMethod(typeof(Placement), nameof(ComposePostfix)) { priority = Priority.Last },
                    transpiler: new HarmonyMethod(typeof(Placement), nameof(Transpiler)));
                patched.Add(compose);
                harmony.Patch(tick, postfix: new HarmonyMethod(typeof(Placement), nameof(TickPostfix)));
                patched.Add(tick);
                // TODO-0468: the held-item help also on the vanilla hotbar path (HudHotbar.OnRenderGUI -> base.OnRenderGUI). Not a compat
                // target: other mods' patches on this shared base method say nothing about the block info panel.
                MethodInfo? hudRender = AccessTools.DeclaredMethod(typeof(HudElement), nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
                if (hudRender is not null)
                {
                    harmony.Patch(hudRender, prefix: new HarmonyMethod(typeof(Placement), nameof(HudRenderPrefix)));
                    patched.Add(hudRender);
                }
            }
            catch
            {
                VanillaUiPatching.RollBack(harmony, patched, typeof(Placement));
                throw;
            }
            return patched;
        }

        /// <summary>
        /// Replaces the one <c>callvirt GuiComposer.Compose(bool)</c> with <c>ldarg.0; call ComposeAndPlace(GuiComposer, bool, object)</c>
        /// (same stack plus the HUD). Leaves the IL unchanged (reported as no-op) when that call is not found exactly once.
        /// </summary>
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> code = instructions.ToList();
            int[] calls = code.Select((ins, i) => (ins, i)).Where(t => ComposerCompose is not null && t.ins.Calls(ComposerCompose))
                .Select(t => t.i).ToArray();
            if (calls.Length != 1 || Hook is null)
            {
                VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.MoveBlockInfoHud,
                    $"IL did not match (one GuiComposer.Compose call expected in ComposeBlockInfoHud, found {calls.Length})");
                return code;
            }
            int at = calls[0];
            CodeInstruction call = code[at];
            var load = new CodeInstruction(OpCodes.Ldarg_0);
            load.labels.AddRange(call.labels);
            call.labels.Clear();
            code[at] = new CodeInstruction(OpCodes.Call, Hook) { blocks = call.blocks };
            code.Insert(at, load);
            return code;
        }

        /// <summary>Vanilla's <c>composer.Compose(focusFirstElement)</c>, with the panel placed (and capped) first while the move is active.</summary>
        public static GuiComposer ComposeAndPlace(GuiComposer composer, bool focusFirstElement, object hud)
        {
            pending = null;
            if (hud is HudElementBlockAndEntityInfo info && IsVanillaHud(hud) && Active() && VanillaUiHost.Current is { } host)
            {
                try
                {
                    PlaceBeforeCompose(host.Api, info, composer);
                }
                catch (Exception ex)
                {
                    pending = null;
                    Fail(ex);
                }
            }
            else
            {
                States.Remove(hud);
            }
            return composer.Compose(focusFirstElement);
        }

        /// <summary>After vanilla's compose (and the text restyle's postfix): keeps the cap and fades the clipped text.</summary>
        public static void ComposePostfix(object __instance)
        {
            PendingClip? clip = pending;
            pending = null;
            if (clip is null || !ReferenceEquals(clip.Hud, __instance) || failed)
            {
                return;
            }
            try
            {
                // The restyle's VTML recompose (RecomposeText) recalculates the natural height: put the cap back.
                clip.Rich.Bounds.fixedHeight = clip.FixedHeight;
                clip.Rich.MaxHeight = clip.MaxHeight;
                clip.Composer.Bounds.CalcWorldBounds();
                RenderFaded(clip.Api, clip.Rich, clip.MaxHeight, clip.Scale);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        /// <summary>Follows the live gear / bar / icon positions (vanilla's 15 ms tick, main thread).</summary>
        public static void TickPostfix(object __instance, GuiComposer? ___composer)
        {
            if (!States.TryGetValue(__instance, out State? state) || __instance is not HudElementBlockAndEntityInfo info)
            {
                return;
            }
            if (!Active())
            {
                // Failed or yielded since the last build: back to vanilla's layout.
                States.Remove(__instance);
                Rebuild(info);
                return;
            }
            if (!info.IsOpened() || ___composer is null || VanillaUiHost.Current is not { } host)
            {
                return;
            }
            try
            {
                float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
                if (Math.Abs(scale - state.Scale) > 1e-4f)
                {
                    Rebuild(info);
                    return;
                }
                UixBlockInfoPlacement placed = Compute(host.Api, state, scale, fresh: false);
                if (placed.Fits != state.Applied.Fits || Math.Abs(placed.ClippedHeight - state.Applied.ClippedHeight) > 0.5f)
                {
                    Rebuild(info);
                    return;
                }
                if (placed.Fits && Math.Abs(placed.Top - state.Applied.Top) > 0.5f)
                {
                    ___composer.Bounds.fixedOffsetY = placed.Top / scale;
                    ___composer.Bounds.CalcWorldBounds();
                    state.Applied = placed;
                }
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private static void PlaceBeforeCompose(ICoreClientAPI capi, HudElementBlockAndEntityInfo hud, GuiComposer composer)
        {
            if (composer.GetElement(RichtextKey) is not GuiElementRichtext rich)
            {
                States.Remove(hud);
                return;
            }
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds dialog = composer.Bounds;
            // Measure the freshly built (not yet composed) panel: vanilla sized the title (auto box) and the rich text already.
            dialog.CalcWorldBounds();
            var state = new State
            {
                Scale = scale,
                Content = (float)dialog.OuterHeight,
                Rich = (float)rich.Bounds.OuterHeight,
                LineHeight = FirstLineHeight(rich),
            };
            UixBlockInfoPlacement placed = Compute(capi, state, scale, fresh: true);
            state.Applied = placed;
            States.AddOrUpdate(hud, state);
            placedHud = new WeakReference<HudElementBlockAndEntityInfo>(hud);
            if (!placed.Fits)
            {
                return; // vanilla's top centre, uncapped
            }
            if (placed.ClippedHeight > 0.5f)
            {
                float visible = Math.Max(1f, state.Rich - placed.ClippedHeight);
                double fixedHeight = visible / scale;
                int maxHeight = Math.Max(1, (int)MathF.Ceiling(visible));
                rich.Bounds.fixedHeight = fixedHeight;
                rich.MaxHeight = maxHeight;
                pending = new PendingClip(hud, composer, rich, capi, fixedHeight, maxHeight, scale);
            }
            dialog.fixedOffsetY = placed.Top / scale;
        }

        private static UixBlockInfoPlacement Compute(ICoreClientAPI capi, State state, float scale, bool fresh)
        {
            HudPlacementProbe.Snapshot snapshot = HudPlacementProbe.Get(capi, fresh);
            var input = new UixHudPlacementInput(snapshot.FrameHeight, scale, snapshot.FrameHeight / 2f,
                HudPlacementProbe.MovedToolModeIcon(snapshot), snapshot.GearTop, snapshot.BarsTop, state.Content, state.LineHeight);
            return UixHudPlacement.PlaceBlockInfo(input);
        }

        /// <summary>
        /// Re-renders <paramref name="rich"/> into a fresh texture <paramref name="height"/> px high whose last rows fade to transparent
        /// (Cairo DEST_OUT gradient), and disposes the texture it replaces (a fresh upload also sidesteps Komet's in-place update bug).
        /// </summary>
        private static void RenderFaded(ICoreClientAPI capi, GuiElementRichtext rich, int height, float scale)
        {
            int width = Math.Max(1, (int)Math.Ceiling(rich.Bounds.InnerWidth));
            using var surface = new ImageSurface(Format.Argb32, width, height);
            using var ctx = new Context(surface);
            ctx.SetSourceRGBA(0, 0, 0, 0);
            ctx.Paint();
            ctx.Antialias = Antialias.Best;
            rich.ComposeFor(rich.Bounds.CopyOnlySize(), ctx, surface);
            double fade = Math.Min(height, UixPixel.RoundHalfUp(UixHudPlacement.ClipFadeHeight * scale));
            if (fade > 0)
            {
                ctx.Operator = Operator.DestOut;
                using (var gradient = new LinearGradient(0, height - fade, 0, height))
                {
                    gradient.AddColorStop(0, new Color(0, 0, 0, 0));
                    gradient.AddColorStop(1, new Color(0, 0, 0, 1));
                    ctx.SetSource(gradient);
                    ctx.Rectangle(0, height - fade, width, fade);
                    ctx.Fill();
                }
                ctx.Operator = Operator.Over;
            }
            var fresh = new LoadedTexture(capi);
            capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref fresh);
            LoadedTexture? previous = rich.richtTextTexture;
            rich.richtTextTexture = fresh;
            if (previous is not null && !ReferenceEquals(previous, fresh))
            {
                previous.Dispose();
            }
        }

        /// <summary>Height of the rich text's first line (for the clipped line count); 0 when it has none.</summary>
        private static float FirstLineHeight(GuiElementRichtext rich)
        {
            foreach (RichTextComponentBase component in rich.Components ?? Array.Empty<RichTextComponentBase>())
            {
                if (component?.BoundsPerLine is { Length: > 0 } lines && lines[0] is { } line)
                {
                    return (float)line.Height;
                }
            }
            return 0f;
        }

        /// <summary>Forces vanilla's rebuild now (title cleared: vanilla rebuilds when it differs); main thread.</summary>
        private static void Rebuild(HudElementBlockAndEntityInfo hud)
        {
            if (titleRef is null || rebuild is null)
            {
                return;
            }
            try
            {
                titleRef(hud) = null;
                rebuild(hud);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private static void Fail(Exception ex)
        {
            if (!failed)
            {
                failed = true;
                VanillaUiHost.Current?.Logger.Error(
                    "[BetterUIX] {0} failed and is off for this session (the block info HUD returns to the top centre): {1}", Name, ex);
            }
        }

        /// <summary>
        /// TODO-0468: keeps the held-item interaction help (<paramref name="hotbar"/>'s <see cref="HeldHelpComposerKey"/> composer, e.g.
        /// "Shift + [mouse]: Place on ground") clear of the moved panel. Called by <see cref="HotbarPatch.RenderComposers"/> every frame, after
        /// vanilla's <c>HudHotbar.OnRenderGUI</c> set the help's position (bottom at frame height - 95 x scale) and before the composers
        /// render; <paramref name="slide"/> is the cinematic translate the help is drawn with. While the move is active and the panel is
        /// visible (HUD open, a block or entity in view, placed above the gear) the help's top becomes
        /// <see cref="UixHudPlacement.InteractionHelpTop"/>: lifted above the panel when they would overlap, whatever either's height. Vanilla
        /// re-sets the position every frame, so the panel hiding or the move turning off brings the help straight back to vanilla's place.
        /// </summary>
        public static void KeepHeldHelpClear(GuiDialog hotbar, float slide)
        {
            if (helpFailed || failed || hotbar.Composers?[HeldHelpComposerKey] is not { } help || !Active() || VisiblePanel() is not { } panel)
            {
                return;
            }
            try
            {
                ElementBounds b = help.Bounds;
                var rect = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
                float top = UixHudPlacement.InteractionHelpTop(rect, panel, UixPixel.SafeScale(RuntimeEnv.GUIScale), slide);
                if (Math.Abs(top - rect.Y) > 0.01f)
                {
                    b.absFixedY += top - rect.Y;
                }
            }
            catch (Exception ex)
            {
                // Only this part turns off (the help keeps vanilla's place); the panel placement itself stays.
                helpFailed = true;
                VanillaUiHost.Current?.Logger.Error(
                    "[BetterUIX] {0}: keeping the interaction help above the block info panel failed and is off for this session: {1}", Name, ex);
            }
        }

        /// <summary>
        /// <c>HudElement.OnRenderGUI</c> prefix: for vanilla's <c>HudHotbar</c> (exact type) the same as <see cref="KeepHeldHelpClear"/> without a
        /// slide. That path runs when the BetterUIX hotbar transpiler is not applied (the hotbar replacement off or incompatible); with it,
        /// <see cref="HotbarPatch.RenderComposers"/> already lifted the help (idempotent: a lifted help no longer overlaps).
        /// </summary>
        public static void HudRenderPrefix(HudElement __instance)
        {
            if (!failed && !helpFailed && __instance.GetType() == typeof(HudHotbar))
            {
                KeepHeldHelpClear(__instance, 0f);
            }
        }

        /// <summary>The moved panel as drawn (render pixels) while it is visible and placed above the gear, else null.</summary>
        private static UixRect? VisiblePanel()
        {
            if (placedHud is null || !placedHud.TryGetTarget(out HudElementBlockAndEntityInfo? hud) || !States.TryGetValue(hud, out State? state)
                || !state.Applied.Fits || !hud.IsOpened() || !hud.ShouldReceiveRenderEvents()
                || hud.Composers?["blockinfohud"] is not { Enabled: true } composer)
            {
                return null;
            }
            ElementBounds b = composer.Bounds;
            var rect = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
            return rect.Width > 0f && rect.Height > 0f ? rect : null;
        }

        /// <summary>Session end: clears the failure flag (the per-HUD states die with their HUDs).</summary>
        public static void Reset()
        {
            failed = false;
            pending = null;
            placedHud = null;
            helpFailed = false;
        }

        /// <summary>One HUD's last placement: natural (uncapped) sizes in render px at <see cref="Scale"/>, and what was applied.</summary>
        private sealed class State
        {
            public float Scale;
            public float Content;
            public float Rich;
            public float LineHeight;
            public UixBlockInfoPlacement Applied;
        }

        /// <summary>A capped rebuild waiting for <see cref="ComposePostfix"/>.</summary>
        private sealed record PendingClip(HudElementBlockAndEntityInfo Hud, GuiComposer Composer, GuiElementRichtext Rich, ICoreClientAPI Api,
            double FixedHeight, int MaxHeight, float Scale);
    }

    /// <summary>What the HUD text was built with: the theme (null = vanilla fonts) and the style registry generation.</summary>
    private readonly record struct BuildStamp(UixTheme? Theme, int Generation)
    {
        public bool Matches(BuildStamp other)
            => ReferenceEquals(Theme, other.Theme) && (Theme is null || Generation == other.Generation);
    }
}
