using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX death screen in place of vanilla's private <c>GuiDialogDead.ComposeDialog</c> (called by
/// <see cref="CoreWindowPatch"/>): the composers <c>Composers["backgroundd"]</c> (<c>"deadbg"</c>, a themed full-screen
/// backdrop instead of the grey background) and <c>Composers["menu"]</c> (<c>"deadmenu"</c>, a centred themed card). The
/// card shows vanilla's title (lives left / forever), the revival countdown as vanilla's <c>"reviveCountdown"</c> dynamic text
/// (vanilla's tick keeps updating it; themed font) and the buttons vanilla would show (<see cref="UixDeathScreenLayout"/>),
/// calling vanilla's private <c>OnRespawn</c> / <c>OnDeleteWorld</c> / <c>OnLeaveWorld</c>. The buttons use their own keys:
/// vanilla's <c>GetButton("respawnbtn")</c> casts to its text button type and simply finds nothing.
/// <para>
/// The card's width and offset are baked from the frame size and GUI scale at compose time, so the screen keeps the
/// <see cref="UixRebuildKey"/> it was built with and recomposes when the window is resized or the GUI scale changes (audit SC-01,
/// STYLE-GUIDE §9.3; the backdrop, which renders every frame while the screen is open, does the check). A recompose of the open
/// screen continues the backdrop's fade instead of fading in again.
/// </para>
/// </summary>
internal static class UixDeathScreen
{
    public const string BackdropComposerKey = "deadbg";
    public const string MenuComposerKey = "deadmenu";
    public const string BackdropKey = "backgroundd";
    public const string MenuKey = "menu";
    public const string CountdownKey = "reviveCountdown";
    public const string TitleKey = "betteruix-deathtitle";
    public const string RespawnKey = "betteruix-respawn";
    public const string DeleteWorldKey = "betteruix-deleteworld";
    public const string RageQuitKey = "betteruix-ragequit";
    public const string BackdropElementKey = "betteruix-deadbackdrop";

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(typeof(GuiDialogDead), "ComposeDialog", Type.EmptyTypes);

    private static readonly FieldInfo? RespawningField = AccessTools.Field(typeof(GuiDialogDead), "respawning");
    private static readonly FieldInfo? LivesLeftField = AccessTools.Field(typeof(GuiDialogDead), "livesLeft");
    private static readonly FieldInfo? MinutesLeftField = AccessTools.Field(typeof(GuiDialogDead), "ingameMinutesRevivableLeft");
    private static readonly FieldInfo? PrevMinutesField = AccessTools.Field(typeof(GuiDialogDead), "prevIngMinLeftInt");
    private static readonly MethodInfo? RespawnMethod = AccessTools.Method(typeof(GuiDialogDead), "OnRespawn", Type.EmptyTypes);
    private static readonly MethodInfo? DeleteWorldMethod = AccessTools.Method(typeof(GuiDialogDead), "OnDeleteWorld", Type.EmptyTypes);
    private static readonly MethodInfo? LeaveWorldMethod = AccessTools.Method(typeof(GuiDialogDead), "OnLeaveWorld", Type.EmptyTypes);

    /// <summary>The first private vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
        => RespawningField is null ? "GuiDialogDead.respawning"
            : LivesLeftField is null ? "GuiDialogDead.livesLeft"
            : MinutesLeftField is null ? "GuiDialogDead.ingameMinutesRevivableLeft"
            : PrevMinutesField is null ? "GuiDialogDead.prevIngMinLeftInt"
            : RespawnMethod is null ? "GuiDialogDead.OnRespawn"
            : DeleteWorldMethod is null ? "GuiDialogDead.OnDeleteWorld"
            : LeaveWorldMethod is null ? "GuiDialogDead.OnLeaveWorld" : null;

    /// <summary>Builds both composers (replaces vanilla's compose; same side effects on the dialog's state).</summary>
    public static void Compose(GuiDialogDead dialog, ICoreClientAPI capi)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        bool respawning = (bool)(RespawningField!.GetValue(dialog) ?? false);
        int livesLeft = (int)(LivesLeftField!.GetValue(dialog) ?? -1);
        bool singleplayer = capi.IsSinglePlayer;
        ActionConsumable respawn = UixMachineDialogs.Bind<ActionConsumable>(dialog, RespawnMethod!);
        ActionConsumable deleteWorld = UixMachineDialogs.Bind<ActionConsumable>(dialog, DeleteWorldMethod!);
        ActionConsumable leaveWorld = UixMachineDialogs.Bind<ActionConsumable>(dialog, LeaveWorldMethod!);

        UixDeathTitleKind kind = UixDeathScreenLayout.TitleKind(livesLeft);
        string title = kind == UixDeathTitleKind.LivesLeft
            ? Lang.Get(UixDeathScreenLayout.TitleLangKey(kind), livesLeft)
            : Lang.Get(UixDeathScreenLayout.TitleLangKey(kind));
        UixRebuildKey size = CurrentSize(capi);
        float scale = size.Scale;
        float cardWidth = UixDeathScreenLayout.Width(size.Width / scale);
        CairoFont titleFont = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight, theme.Colors.Text)
            .WithOrientation(EnumTextOrientation.Center);
        CairoFont countdownFont = UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted)
            .WithOrientation(EnumTextOrientation.Center);
        float titleHeight = (float)Math.Ceiling(UixLabel.Measure(title, UixTextSize.Lg, theme.Typography.HeadingWeight,
            UixDeathScreenLayout.ContentWidth(cardWidth), theme).Height);
        float countdownHeight = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        float buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(UixDeathScreenLayout.Actions(livesLeft, singleplayer), titleHeight, countdownHeight,
            buttonHeight, size.Width, size.Height, scale);

        // A recompose of the open screen (resize, GUI scale, theme, respawn) continues the backdrop's fade instead of restarting it.
        float backdropOpacity = dialog.IsOpened() && dialog.Composers[BackdropKey]?.GetElement(BackdropElementKey) is UixScreenBackdrop shown
            ? shown.Opacity
            : 0f;
        dialog.ClearComposers();
        GuiComposer backdrop = capi.Gui.CreateCompo(BackdropComposerKey, ElementBounds.Fill);
        backdrop.AddInteractiveElement(new UixScreenBackdrop(capi, ElementBounds.Fill, backdrop, backdropOpacity, size,
            () => CurrentSize(capi),
            () => capi.Event.EnqueueMainThreadTask(() => CoreWindowPatch.RecomposeAfterResize(dialog), "betteruix-deathscreen-resize")),
            BackdropElementKey);
        dialog.Composers[BackdropKey] = backdrop.Compose();

        GuiComposer menu = UixMachineDialogs.CreateShellComposer(capi, MenuComposerKey,
            UixMachineDialogs.Placement(EnumDialogArea.CenterMiddle, 0, g.OffsetY), g.Width, g.Height);
        menu.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 4f, key: UixMachineDialogs.SurfaceKey);
        menu.AddDynamicText(title, titleFont, UixMachineDialogs.Bounds(g.Title), TitleKey);
        menu.AddDynamicText("", countdownFont, UixMachineDialogs.Bounds(g.Countdown), CountdownKey);
        foreach (UixDeathScreenButton button in g.Buttons)
        {
            ElementBounds bounds = UixMachineDialogs.Bounds(button.Rect);
            switch (button.Action)
            {
                case UixDeathScreenAction.Respawn:
                    // Respawn recomposes this screen: queued so it never runs inside the button's own mouse handling.
                    menu.AddUixButton(Lang.Get(UixDeathScreenLayout.RespawnLangKey(respawning)), () =>
                    {
                        capi.Event.EnqueueMainThreadTask(() => respawn(), "betteruix-respawn");
                        return true;
                    }, bounds, UixButtonVariant.Primary, UixButtonSize.Md, enabled: !respawning, key: RespawnKey);
                    break;
                case UixDeathScreenAction.DeleteWorld:
                    menu.AddUixButton(Lang.Get("Delete World"), deleteWorld, bounds, UixButtonVariant.Danger, UixButtonSize.Md, key: DeleteWorldKey);
                    break;
                default:
                    menu.AddUixButton(Lang.Get("Rage Quit"), leaveWorld, bounds, UixButtonVariant.Outline, UixButtonSize.Md, key: RageQuitKey);
                    break;
            }
        }
        dialog.Composers[MenuKey] = menu.Compose();

        if (UixDeathScreenLayout.ShowsRevivalTime(respawning, singleplayer, capi.OpenedToLan))
        {
            double minutes = (capi.World.Player?.Entity?.RevivableIngameHoursLeft() ?? 0.0) * 60.0;
            MinutesLeftField!.SetValue(dialog, minutes);
            PrevMinutesField!.SetValue(dialog, (int)minutes);
            menu.GetDynamicText(CountdownKey)?.SetNewText(Lang.Get("ingame-minutes-left-for-player-revival", (int)minutes));
        }
    }

    /// <summary>The frame size (device px) and GUI scale the card layout is baked from (SC-01 rebuild key).</summary>
    internal static UixRebuildKey CurrentSize(ICoreClientAPI capi)
        => UixRebuildKey.Of(capi.Render.FrameWidth, capi.Render.FrameHeight, UixPixel.SafeScale(RuntimeEnv.GUIScale));

    /// <summary>Recomposes the open death screen (theme change, resize, GUI scale); keeps the countdown text vanilla last wrote.</summary>
    public static void Recompose(GuiDialogDead dialog)
    {
        string countdown = UixMachineDialogs.TextOf(dialog.Composers[MenuKey], CountdownKey);
        TargetMethod?.Invoke(dialog, null);
        if (countdown.Length > 0)
        {
            dialog.Composers[MenuKey]?.GetDynamicText(CountdownKey)?.SetNewText(countdown);
        }
    }
}

/// <summary>
/// A full-screen backdrop in the theme's overlay colour (the death screen's replacement for vanilla's grey background),
/// fading in over the theme's slow motion duration from <c>startOpacity</c>. Draws nothing without a <see cref="UixRuntime"/>.
/// It renders every frame while its screen is open, so it also watches the screen's <see cref="UixRebuildKey"/>: the first frame
/// whose current key no longer matches the one the screen was built with calls <c>onSizeChanged</c>, once (SC-01).
/// </summary>
internal sealed class UixScreenBackdrop : GuiElement
{
    private readonly AnimatedValue<float> opacity;
    private readonly GuiComposer composer;
    private readonly UixRebuildKey builtSize;
    private readonly Func<UixRebuildKey>? currentSize;
    private readonly Action? onSizeChanged;
    private bool started;
    private bool sizeChangeRaised;

    public UixScreenBackdrop(ICoreClientAPI capi, ElementBounds bounds, GuiComposer composer, float startOpacity = 0f,
        UixRebuildKey builtSize = default, Func<UixRebuildKey>? currentSize = null, Action? onSizeChanged = null)
        : base(capi, bounds)
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        opacity = AnimatedValue.Float(Math.Clamp(startOpacity, 0f, 1f));
        this.builtSize = builtSize;
        this.currentSize = currentSize;
        this.onSizeChanged = onSizeChanged;
    }

    public override bool Focusable => false;

    /// <summary>The current fade opacity (0..1), carried into the backdrop of a recompose.</summary>
    public float Opacity => Math.Clamp(opacity.Value, 0f, 1f);

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!sizeChangeRaised && currentSize is not null && onSizeChanged is not null
            && UixRebuildKey.NeedsRebuild(builtSize, currentSize()))
        {
            // Raised once: the recompose replaces this element with one built for the new size.
            sizeChangeRaised = true;
            onSizeChanged();
        }
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        if (!started)
        {
            started = true;
            opacity.AnimateTo(1f, theme.Motion.Seconds(UixDuration.Slow), UixEasing.Resolve(theme.Motion.EasingStandard));
        }
        opacity.Update(deltaTime);
        var screen = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        // At the backdrop composer's depth, like vanilla's grey background (the menu composer is drawn after it).
        runtime.Shapes.Draw(UixShapeStyle.Solid(screen, theme.Colors.Overlay, 0f) with { Opacity = Math.Clamp(opacity.Value, 0f, 1f) },
            composer.zDepth);
    }
}
