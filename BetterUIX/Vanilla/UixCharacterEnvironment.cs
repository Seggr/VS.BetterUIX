using System;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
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
/// Folds vanilla's separate "Environment" window of the character window (<c>Vintagestory.GameContent.CharacterExtraDialogs</c>,
/// public virtual <c>ComposeEnvGui</c>, VSEssentials) into the BetterUIX character window, gated by
/// <see cref="UixVanillaUiConfig.MergeEnvironmentPanel"/> (patch applied only with <see cref="UixVanillaUiConfig.ReplaceCharacterDialog"/>).
/// <list type="bullet">
/// <item><see cref="UixCharacterWindow"/> asks <see cref="BeginStrip"/> while composing; when merging, the window grows by an
/// environment strip (<see cref="UixCharacterEnvironment"/>) built from vanilla's own <c>getEnvText</c> (so mods' <c>OnEnvText</c>
/// lines are included) and refreshed every 2 s like vanilla's tick.</item>
/// <item>A REPLACING prefix on <c>ComposeEnvGui</c> then skips vanilla's window when the strip is present. Vanilla's
/// <c>ComposeStatsGui</c> (used when the stats drawer is off or falls back) reads <c>Composers["environment"].Bounds</c>, so the
/// prefix installs an empty 1 x 1 placeholder composer under that name; <see cref="RemovePlaceholder"/> (called right after the
/// extra GUIs were composed) removes and disposes it again, so it is never rendered.</item>
/// </list>
/// Merged only for the exact vanilla type, when its dialog is the exact <see cref="GuiDialogCharacter"/> composed by BetterUIX,
/// and when no other Harmony owner patches <c>ComposeEnvGui</c> (a mod reshaping the environment window: vanilla window kept,
/// logged once). Any exception while building the strip logs once and marks the merge failed for the session (vanilla window).
/// </summary>
internal static class CharacterEnvironmentPatch
{
    public const string Name = "character environment panel";
    public const string TypeName = CharacterStatsDrawerPatch.TypeName;
    public const string EnvironmentComposerKey = "environment";

    private static Type? extraType;
    private static MethodInfo? targetMethod;
    private static MethodInfo? envTextMethod;
    private static FieldInfo? dialogField;
    private static bool applied;
    private static bool failed;
    private static bool loggedFailure;
    private static bool? foreignPatches;
    private static GuiComposer? placeholder;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        extraType = AccessTools.TypeByName(TypeName);
        targetMethod = extraType is null ? null : AccessTools.DeclaredMethod(extraType, "ComposeEnvGui", Type.EmptyTypes);
        envTextMethod = extraType is null ? null : AccessTools.Method(extraType, "getEnvText", Type.EmptyTypes);
        dialogField = extraType is null ? null : AccessTools.Field(extraType, "dlg");
        string? missing = targetMethod is null ? "CharacterExtraDialogs.ComposeEnvGui"
            : envTextMethod is null || envTextMethod.ReturnType != typeof(string) ? "CharacterExtraDialogs.getEnvText"
            : dialogField is null ? "CharacterExtraDialogs.dlg"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla environment window.", Name, missing);
            return null;
        }
        harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(CharacterEnvironmentPatch), nameof(Prefix)));
        applied = true;
        return targetMethod;
    }

    /// <summary>
    /// For the character window composing right now (not yet installed): the strip to add (initial lines read from vanilla's
    /// <c>getEnvText</c>), or null when the environment stays vanilla.
    /// </summary>
    public static UixCharacterEnvironment? BeginStrip(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (!Enabled() || capi.ModLoader.GetModSystem(TypeName) is not { } extra || extra.GetType() != extraType
            || !ReferenceEquals(dialogField!.GetValue(extra), dialog) || HasForeignPatches())
        {
            return null;
        }
        try
        {
            var getText = (Func<string>)envTextMethod!.CreateDelegate(typeof(Func<string>), extra);
            return new UixCharacterEnvironment(dialog, getText, UixCharacterEnvironmentLayout.Parse(getText()));
        }
        catch (Exception ex)
        {
            Fail(ex);
            return null;
        }
    }

    /// <summary>Replaces <c>CharacterExtraDialogs.ComposeEnvGui</c> when the BetterUIX character window carries the strip.</summary>
    public static bool Prefix(ModSystem __instance)
    {
        if (!Enabled() || __instance.GetType() != extraType || dialogField!.GetValue(__instance) is not GuiDialogCharacter dialog
            || dialog.GetType() != typeof(GuiDialogCharacter) || !UixCharacterWindow.IsComposedByBetterUix(dialog)
            || !UixCharacterEnvironment.HasStrip(dialog) || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        // Vanilla's ComposeStatsGui reads Composers["environment"].Bounds: an empty placeholder (removed right after).
        placeholder = host.Api.Gui.CreateCompo(EnvironmentComposerKey, ElementBounds.Fixed(0, 0, 1, 1));
        dialog.Composers[EnvironmentComposerKey] = placeholder;
        return false;
    }

    /// <summary>Removes and disposes the placeholder <c>"environment"</c> composer once the extra GUIs are composed.</summary>
    public static void RemovePlaceholder(GuiDialogCharacter dialog)
    {
        if (placeholder is null)
        {
            return;
        }
        if (ReferenceEquals(dialog.Composers[EnvironmentComposerKey], placeholder))
        {
            dialog.Composers.Remove(EnvironmentComposerKey);
        }
        placeholder.Dispose();
        placeholder = null;
    }

    /// <summary>Logs a strip failure once and keeps the vanilla environment window for the rest of the session.</summary>
    public static void Fail(Exception ex)
    {
        failed = true;
        if (!loggedFailure && VanillaUiHost.Current is { } host)
        {
            loggedFailure = true;
            host.Logger.Error("[BetterUIX] Building the BetterUIX {0} failed; using the vanilla environment window: {1}", Name, ex);
        }
    }

    private static bool Enabled()
        => applied && !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.MergeEnvironmentPanel: true };

    /// <summary>
    /// Whether a Harmony owner other than <see cref="VanillaUiHost.HarmonyId"/> patches <c>ComposeEnvGui</c> (keep vanilla's
    /// window). Checked on first use and cached for the session; logged once.
    /// </summary>
    private static bool HasForeignPatches()
    {
        if (foreignPatches is { } known)
        {
            return known;
        }
        string? owner = targetMethod is not null && Harmony.GetPatchInfo(targetMethod) is { } info
            ? info.Owners.FirstOrDefault(o => !string.Equals(o, VanillaUiHost.HarmonyId, StringComparison.Ordinal))
            : null;
        foreignPatches = owner is not null;
        if (owner is not null)
        {
            VanillaUiHost.Current?.Logger.Notification(
                "[BetterUIX] {0}: Harmony owner '{1}' also patches CharacterExtraDialogs.ComposeEnvGui; keeping the vanilla environment window.", Name, owner);
        }
        return foreignPatches.Value;
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        extraType = null;
        targetMethod = null;
        envTextMethod = null;
        dialogField = null;
        applied = false;
        failed = false;
        loggedFailure = false;
        foreignPatches = null;
        placeholder?.Dispose();
        placeholder = null;
    }
}

/// <summary>
/// The environment strip of the BetterUIX character window (<see cref="CharacterEnvironmentPatch"/>): a themed panel
/// (<c>panel</c> class, <see cref="UixPanel"/>) under the window content with an "Environment" heading and one label / value row
/// per line of vanilla's environment text (<see cref="UixCharacterEnvironmentLayout"/>; labels as muted <see cref="UixLabel"/>s,
/// values as dynamic texts in the theme body font like the stats drawer's values). An <see cref="EnvironmentStripUpdater"/>
/// refreshes the values every <see cref="UixCharacterEnvironmentLayout.RefreshSeconds"/> while the window renders (vanilla's
/// cadence), changing only values that differ; when the row shape changes (a mod adds or removes a line) the window is
/// recomposed.
/// </summary>
internal sealed class UixCharacterEnvironment
{
    public const string PanelKey = "betteruix-env-panel";
    public const string UpdaterKey = "betteruix-env-updater";
    private const string HeaderKey = "betteruix-env-header";

    private readonly GuiDialogCharacter dialog;
    private readonly Func<string> getText;

    public UixCharacterEnvironment(GuiDialogCharacter dialog, Func<string> getText, UixEnvironmentLine[] lines)
    {
        this.dialog = dialog;
        this.getText = getText;
        Lines = lines;
    }

    /// <summary>The lines the strip is composed with.</summary>
    public UixEnvironmentLine[] Lines { get; }

    /// <summary>Whether the dialog's window composer carries the strip.</summary>
    public static bool HasStrip(GuiDialogCharacter dialog)
        => dialog.Composers[UixCharacterWindow.ComposerKey]?.GetElement(UpdaterKey) is EnvironmentStripUpdater;

    /// <summary>The strip geometry under the window's content.</summary>
    public UixCharacterEnvironmentGeometry Layout(UixCharacterDialogGeometry window)
        => UixCharacterEnvironmentLayout.Compute(window, Lines.Length, Lines.Select(l => l.IsNote).ToArray());

    /// <summary>Adds the panel, heading, rows and the updater to the (not yet composed) window composer.</summary>
    public void Add(GuiComposer composer, ICoreClientAPI capi, UixCharacterEnvironmentGeometry g)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont valueFont = UixMachineDialogs.BodyFont(theme, (float)GuiStyle.DetailFontSize, theme.Colors.Text);
        float lineHeight = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        float textOffset = MathF.Max(0f, MathF.Floor((UixCharacterEnvironmentLayout.RowHeight - lineHeight) / 2f));

        composer.AddUixPanel(UixMachineDialogs.Bounds(g.Panel), key: PanelKey);
        composer.AddUixLabel(Lang.Get("Environment"), Text(g.Header, textOffset), UixTextSize.Sm, theme.Typography.ButtonWeight,
            UixLabelTone.Default, key: HeaderKey);
        var values = new GuiElementDynamicText[Lines.Length];
        for (int i = 0; i < Lines.Length; i++)
        {
            UixEnvironmentLine line = Lines[i];
            UixEnvironmentRow row = g.Rows[i];
            if (!line.IsNote)
            {
                composer.AddUixLabel(line.Label, Text(row.Label, textOffset), UixTextSize.Sm, null, UixLabelTone.Muted);
            }
            values[i] = new GuiElementDynamicText(capi, line.Value, valueFont,
                ElementBounds.Fixed(row.Value.X, row.Value.Y + textOffset, row.Value.Width, row.Value.Height));
            composer.AddInteractiveElement(values[i], "betteruix-env-value-" + i);
        }
        composer.AddInteractiveElement(new EnvironmentStripUpdater(capi, dialog, getText, Lines, values), UpdaterKey);
    }

    /// <summary>Label bounds: the rect's x / width at its y + <paramref name="offset"/>, auto height.</summary>
    private static ElementBounds Text(UixRect rect, float offset) => ElementBounds.Fixed(rect.X, rect.Y + offset, rect.Width, 0);
}

/// <summary>
/// Refreshes the environment strip's values from vanilla's <c>getEnvText</c> every
/// <see cref="UixCharacterEnvironmentLayout.RefreshSeconds"/> of rendering (the window is open), like vanilla's 2 s tick; only
/// values that changed are re-rendered. A changed row shape queues one recompose of the window (new rows). No allocation per
/// frame (the 2 s refresh allocates the text like vanilla's).
/// </summary>
internal sealed class EnvironmentStripUpdater : GuiElement
{
    private readonly GuiDialogCharacter dialog;
    private readonly Func<string> getText;
    private readonly UixEnvironmentLine[] lines;
    private readonly GuiElementDynamicText[] values;
    private float elapsed;
    private bool recomposeQueued;

    public EnvironmentStripUpdater(ICoreClientAPI capi, GuiDialogCharacter dialog, Func<string> getText, UixEnvironmentLine[] lines,
        GuiElementDynamicText[] values)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.dialog = dialog;
        this.getText = getText;
        this.lines = (UixEnvironmentLine[])lines.Clone();
        this.values = values;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (recomposeQueued)
        {
            return;
        }
        elapsed += deltaTime;
        if (elapsed < UixCharacterEnvironmentLayout.RefreshSeconds)
        {
            return;
        }
        elapsed = 0f;
        try
        {
            UixEnvironmentLine[] fresh = UixCharacterEnvironmentLayout.Parse(getText());
            if (!UixCharacterEnvironmentLayout.SameShape(lines, fresh))
            {
                recomposeQueued = true;
                api.Event.EnqueueMainThreadTask(() => UixCharacterWindow.Recompose(dialog), "betteruix-character-environment");
                return;
            }
            for (int i = 0; i < fresh.Length; i++)
            {
                if (!string.Equals(fresh[i].Value, lines[i].Value, StringComparison.Ordinal))
                {
                    lines[i] = fresh[i];
                    values[i].SetNewText(fresh[i].Value);
                }
            }
        }
        catch (Exception ex)
        {
            // Keep the last values; the next compose falls back to the vanilla window.
            recomposeQueued = true;
            CharacterEnvironmentPatch.Fail(ex);
        }
    }
}
