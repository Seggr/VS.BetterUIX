using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Cinematic mode, chat fade (<see cref="UixVanillaUiConfig.CinematicChatFade"/>; pure side <see cref="UixChatFade"/>). Vanilla
/// <c>HudDialogChat</c> (VS 1.22.7) dims its unfocused <c>"chat"</c> composer to 0.5 through <c>GuiComposer.Color.W</c> in
/// <c>OnRenderGUI</c> and, with the client setting AutoChat on, closes the chat with a hard cut in <c>OnFinalizeFrame</c> 15 s after its last
/// activity (<c>lastActivityMs</c>). This fades the whole chat out over the slow fade-out so it reaches 0 exactly when vanilla closes it, and
/// fades it in over the fast fade-in when it opens or a message resets vanilla's timer; focused (typing) it is fully shown at once. Vanilla's
/// timeout, open / close, focus and input are untouched.
/// <para>What carries the alpha (no replacing prefix, so no vanilla callee is bypassed):</para>
/// <list type="bullet">
/// <item>TRANSPILER on <c>HudDialogChat.OnRenderGUI</c>: its single <c>stfld Vec4f::W</c> (vanilla's <c>composer.Color.W = lastAlpha</c>) goes
/// through <see cref="StoreComposerAlpha"/>, which multiplies the fade in while the chat renders (pass-through otherwise). That colour tints
/// the composer's static texture (the backdrop) and is the alpha source of the BetterUIX chat input and tabs (<c>UixChatInput</c> /
/// <c>UixChatTabs</c> via <c>UixChatStyles.ComposerAlpha</c>: chrome, chip, labels, unread dots). Transpiled IL cannot be taken back at
/// runtime: <see cref="StoreComposerAlpha"/> is the gate. Not exactly one such store: nothing is patched (logged).</item>
/// <item>PREFIX + FINALIZER on <c>HudDialogChat.OnRenderGUI</c>: the prefix advances the fade and, below alpha 1, sets
/// <see cref="ChatRenderAlpha"/> (read by the global scrollbar restyle, <see cref="LegacyScrollbarPatch"/>, for the chat's scrollbar) and the
/// current group's history rich text <c>RenderColor</c> (premultiplied: (a, a, a, a)); at alpha 0 it disables the chat's enabled composers
/// for the call. The finalizer restores all of it even when the render throws.</item>
/// <item>POSTFIX on <c>HudDialogChat.OnGuiOpened</c>: the chat (re)opened, so the fade starts from 0.</item>
/// </list>
/// <para>
/// World entry: vanilla opens the chat at join on its own (<c>OnOwnPlayerDataReceived</c> when the chat was left open,
/// <c>ClientSettings.ChatDialogVisible</c>; and <c>OnFinalizeFrame</c> about 50 ms after any new line, e.g. the welcome). The fade starts
/// suppressed (<see cref="UixChatFade.Suppress"/>): through the world-entry intro (<see cref="CinematicTransitionPatch.IsIntroActive"/>) the
/// chat stays at alpha 0 however vanilla opens it, while every line still goes into the history; after it the next new line, a fresh open
/// or (AutoChat off) the intro's end shows it again. The player opening the chat (focus) shows it fully at once, intro or not. Vanilla's open
/// call and the lines themselves are untouched. Without an intro (fades and title cards off) the first line shows the chat as usual.
/// </para>
/// Parts drawn without a colour cannot take a partial alpha and vanish only at 0 (when vanilla closes the chat anyway): link text in the
/// history (<c>LinkTextComponent</c>), typed text left in the unfocused input, and with <see cref="UixVanillaUiConfig.ReplaceChatDialog"/> off
/// vanilla's tab strip and input text (and the scrollbar handle with <see cref="UixVanillaUiConfig.RestyleScrollbars"/> off). Exact type only.
/// Any exception logs once and turns the fade off (vanilla's look) for the session.
/// </summary>
internal static class CinematicChatFadePatch
{
    public const string Name = "cinematic chat fade";

    private const string ChatComposerKey = "chat";
    private const string GroupKeyPrefix = "chat-group-";
    private const string HistoryKey = "chathistory";

    private static readonly MethodInfo? RenderMethod =
        AccessTools.DeclaredMethod(typeof(HudDialogChat), nameof(HudDialogChat.OnRenderGUI), new[] { typeof(float) });

    private static readonly MethodInfo? OpenedMethod = AccessTools.DeclaredMethod(typeof(HudDialogChat), nameof(GuiDialog.OnGuiOpened), Type.EmptyTypes);

    private static readonly FieldInfo? ColorWField = AccessTools.DeclaredField(typeof(Vec4f), nameof(Vec4f.W));

    private static readonly MethodInfo? StoreMethod = AccessTools.DeclaredMethod(typeof(CinematicChatFadePatch), nameof(StoreComposerAlpha));

    private static readonly AccessTools.FieldRef<HudDialogChat, long>? LastActivityRef =
        AccessTools.DeclaredField(typeof(HudDialogChat), "lastActivityMs") is { } field && field.FieldType == typeof(long)
            ? AccessTools.FieldRefAccess<HudDialogChat, long>(field)
            : null;

    /// <summary>Composers disabled for one hidden render call (restored by the finalizer; render thread only).</summary>
    private static readonly List<GuiComposer> Disabled = new();

    /// <summary>The premultiplied history tint, reused (render thread only).</summary>
    private static readonly Vec4f HistoryColor = new(1f, 1f, 1f, 1f);

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static UixChatFade? fade;
    private static UixCinematicHudSettings baseSettings = UixCinematicHudSettings.Default;
    private static bool? motionApplied;
    private static float renderAlpha = 1f;
    private static bool failed;

    /// <summary>The chat's fade alpha while <c>HudDialogChat.OnRenderGUI</c> runs, else 1. Render thread only.</summary>
    public static float ChatRenderAlpha => renderAlpha;

    /// <summary>What the render prefix changed, for its finalizer.</summary>
    public struct RenderScope
    {
        public bool Active;
        public float PreviousAlpha;
        public GuiElementRichtext? History;
        public Vec4f? PreviousHistoryColor;
        public int DisabledFrom;
    }

    /// <summary>
    /// Patches <c>HudDialogChat.OnRenderGUI</c> (transpiler + prefix + finalizer) and <c>OnGuiOpened</c> (postfix). Returns the patched methods,
    /// or null (logged, nothing patched) when a member is missing or vanilla's colour store is not found exactly once.
    /// </summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger log, ICoreClientAPI api, UixCinematicHudSettings settings)
    {
        if (RenderMethod is null || OpenedMethod is null || ColorWField is null || StoreMethod is null || LastActivityRef is null)
        {
            log.Warning("[BetterUIX] {0}: HudDialogChat.OnRenderGUI / OnGuiOpened / lastActivityMs or Vec4f.W was not found; the chat keeps "
                + "vanilla's hard cut.", Name);
            return null;
        }
        int sites = 0;
        foreach (CodeInstruction instruction in PatchProcessor.GetOriginalInstructions(RenderMethod))
        {
            if (IsColorStore(instruction))
            {
                sites++;
            }
        }
        if (sites != 1)
        {
            log.Warning("[BetterUIX] {0}: expected one 'Color.W = ...' store in HudDialogChat.OnRenderGUI, found {1}; the chat keeps vanilla's "
                + "hard cut.", Name, sites);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(RenderMethod, prefix: new HarmonyMethod(typeof(CinematicChatFadePatch), nameof(RenderPrefix)),
                finalizer: new HarmonyMethod(typeof(CinematicChatFadePatch), nameof(RenderFinalizer)),
                transpiler: new HarmonyMethod(typeof(CinematicChatFadePatch), nameof(Transpiler)));
            patched.Add(RenderMethod);
            harmony.Patch(OpenedMethod, postfix: new HarmonyMethod(typeof(CinematicChatFadePatch), nameof(OpenedPostfix)));
            patched.Add(OpenedMethod);
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(CinematicChatFadePatch));
            throw;
        }
        capi = api;
        logger = log;
        baseSettings = settings ?? UixCinematicHudSettings.Default;
        fade = new UixChatFade(baseSettings);
        // World entry: the chat starts hidden; join lines opening it during the intro keep it at alpha 0 (UixChatFade remarks).
        fade.Suppress();
        motionApplied = null;
        failed = false;
        renderAlpha = 1f;
        return patched;
    }

    private static bool IsColorStore(CodeInstruction instruction)
        => instruction.opcode == OpCodes.Stfld && instruction.operand is FieldInfo field && field == ColorWField;

    /// <summary>
    /// Swaps the single <c>stfld Vec4f::W</c> for <c>call StoreComposerAlpha(Vec4f, float)</c> (same stack); returns the IL unchanged when it
    /// is not exactly one (Apply already checked: defence in depth against another transpiler).
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = new List<CodeInstruction>(instructions);
        int index = list.FindIndex(IsColorStore);
        if (index < 0 || list.FindIndex(index + 1, IsColorStore) >= 0 || StoreMethod is null)
        {
            return list;
        }
        // Keep the instruction object so its labels and exception blocks stay attached.
        list[index].opcode = OpCodes.Call;
        list[index].operand = StoreMethod;
        return list;
    }

    /// <summary>
    /// Replaces vanilla's <c>composer.Color.W = lastAlpha</c>: stores <paramref name="w"/> times the chat fade while the chat renders below
    /// alpha 1 (<see cref="ChatRenderAlpha"/>), else <paramref name="w"/> unchanged (fade off, failed, focused, fully shown).
    /// </summary>
    public static void StoreComposerAlpha(Vec4f color, float w)
    {
        float alpha = renderAlpha;
        color.W = alpha < 1f && !float.IsNaN(alpha) ? w * Math.Max(0f, alpha) : w;
    }

    public static void OpenedPostfix(HudDialogChat __instance)
    {
        if (fade is not null && !failed && __instance.GetType() == typeof(HudDialogChat))
        {
            fade.Opened(CinematicTransitionPatch.IsIntroActive);
        }
    }

    public static void RenderPrefix(HudDialogChat __instance, float deltaTime, out RenderScope __state)
    {
        __state = default;
        if (fade is null || failed || capi is null || LastActivityRef is null || __instance.GetType() != typeof(HudDialogChat))
        {
            return;
        }
        float alpha;
        try
        {
            bool motion = UixRuntime.Current?.Theme.Motion.Enabled ?? true;
            if (motionApplied != motion)
            {
                motionApplied = motion;
                fade.Settings = baseSettings.WithMotion(motion);
            }
            float idle = (capi.ElapsedMilliseconds - LastActivityRef(__instance)) / 1000f;
            alpha = fade.Advance(deltaTime, __instance.Focused, ClientSettings.AutoChat, idle, CinematicTransitionPatch.IsIntroActive);
        }
        catch (Exception ex)
        {
            Fail(ex);
            return;
        }
        if (alpha >= 1f)
        {
            return;
        }
        __state.Active = true;
        __state.PreviousAlpha = renderAlpha;
        __state.DisabledFrom = Disabled.Count;
        renderAlpha = alpha;
        try
        {
            if (capi.World is ClientMain game
                && __instance.Composers[GroupKeyPrefix + game.currentGroupid]?.GetRichtext(HistoryKey) is { } history)
            {
                __state.History = history;
                __state.PreviousHistoryColor = history.RenderColor;
                HistoryColor.X = HistoryColor.Y = HistoryColor.Z = HistoryColor.W = Math.Max(0f, alpha);
                history.RenderColor = HistoryColor;
            }
            if (alpha <= 0f)
            {
                foreach (KeyValuePair<string, GuiComposer> pair in __instance.Composers)
                {
                    if (pair.Value is { Enabled: true } composer)
                    {
                        composer.Enabled = false;
                        Disabled.Add(composer);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // The finalizer still restores what was set; the chat draws like vanilla from the next frame.
            Fail(ex);
        }
    }

    public static void RenderFinalizer(RenderScope __state)
    {
        if (!__state.Active)
        {
            return;
        }
        for (int i = Disabled.Count - 1; i >= __state.DisabledFrom && i >= 0; i--)
        {
            Disabled[i].Enabled = true;
            Disabled.RemoveAt(i);
        }
        if (__state.History is { } history)
        {
            history.RenderColor = __state.PreviousHistoryColor!;
        }
        renderAlpha = __state.PreviousAlpha;
    }

    private static void Fail(Exception ex)
    {
        failed = true;
        (logger ?? capi?.Logger)?.Error("[BetterUIX] The cinematic chat fade failed and is off for this session (vanilla's chat look): {0}", ex);
    }

    /// <summary>Forgets the session state (host disposal); re-enables any composer a render left disabled.</summary>
    public static void Reset()
    {
        foreach (GuiComposer composer in Disabled)
        {
            composer.Enabled = true;
        }
        Disabled.Clear();
        fade = null;
        capi = null;
        logger = null;
        renderAlpha = 1f;
        failed = false;
        motionApplied = null;
    }
}
