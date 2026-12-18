using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// The inline Fixed / Movable control of a dialog title bar: a "Movable" label (vanilla lang key <c>"Movable"</c>) and a
/// <see cref="UixSwitch"/>-look switch, right-aligned just left of the close icon (<see cref="UixTitleBarMovableLayout"/>).
/// It replaces vanilla's menu icon + Fixed / Movable list. Flipping it goes through vanilla's own selection handler
/// (<see cref="SetMovable"/>), so the movable flag, the saved / restored dialog position and the auto position when fixed
/// are exactly vanilla's. One instance per title bar: used by <see cref="UixThemedDialogTitleBar"/> and, for every other
/// vanilla title bar, by <see cref="TitleBarMovablePatch"/>. Draws nothing until <see cref="Compose"/> and
/// <see cref="UpdateLayout"/> ran.
/// </summary>
internal sealed class TitleBarMovableSwitch : IDisposable
{
    private static readonly MethodInfo? SelectionChangedMethod =
        AccessTools.Method(typeof(GuiElementDialogTitleBar), "onSelectionChanged", new[] { typeof(string), typeof(bool) });
    private static readonly FieldInfo? ListMenuField = AccessTools.Field(typeof(GuiElementDialogTitleBar), "listMenu");

    private readonly ICoreClientAPI capi;
    private readonly UixTextTexture labelText;
    private readonly AnimatedValue<float> progress = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);
    private bool progressInitialized;

    public TitleBarMovableSwitch(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        labelText = new UixTextTexture(capi);
        TitleTooltip = new TitleBarTitleTooltip(capi);
    }

    /// <summary>The bar's full-title tooltip (used by <see cref="TitleBarMovablePatch"/> for vanilla bars).</summary>
    public TitleBarTitleTooltip TitleTooltip { get; }

    /// <summary>Whether vanilla's Fixed / Movable selection handler was found (else the vanilla menu stays).</summary>
    public static bool CanSetMovable => SelectionChangedMethod is not null;

    /// <summary>The current layout relative to the bar (valid once <see cref="IsReady"/>).</summary>
    public UixTitleBarSwitchLayout Layout { get; private set; }

    /// <summary>Composed and laid out.</summary>
    public bool IsReady { get; private set; }

    /// <summary>A press started on the switch (cleared on every mouse up).</summary>
    public bool Pressed { get; set; }

    /// <summary>Set after a failure: the owner falls back to vanilla behaviour for this bar.</summary>
    public bool Failed { get; set; }

    /// <summary>
    /// Switches Fixed / Movable exactly like picking the entry in vanilla's list menu: vanilla's private
    /// <c>onSelectionChanged("auto" | "manual", true)</c> and the list menu's selected index.
    /// </summary>
    public static void SetMovable(GuiElementDialogTitleBar bar, bool movable)
    {
        ArgumentNullException.ThrowIfNull(bar);
        if (SelectionChangedMethod is null)
        {
            return;
        }
        SelectionChangedMethod.Invoke(bar, new object[] { UixWorldMapFrameLayout.MenuValueFor(movable), true });
        if (ListMenuField?.GetValue(bar) is GuiElementListMenu list)
        {
            list.SetSelectedIndex(UixWorldMapFrameLayout.MenuIndexFor(movable));
        }
    }

    /// <summary>The label font: the theme's small body text (drawn muted, brightening on hover; sm since TY-03, was xs).</summary>
    public static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    /// <summary>Bakes the label for <paramref name="theme"/> (call from a compose callback).</summary>
    public void Compose(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        labelText.Generate(Lang.Get("Movable"), LabelFont(theme));
    }

    /// <summary>Lays the switch out in <paramref name="bar"/> (bounds must be calculated); returns the layout.</summary>
    public UixTitleBarSwitchLayout UpdateLayout(GuiElementDialogTitleBar bar, float titleLeft, float scale)
    {
        ArgumentNullException.ThrowIfNull(bar);
        double width = bar.Bounds.OuterWidth;
        Layout = UixTitleBarMovableLayout.Compute((float)width, (float)bar.Bounds.OuterHeight,
            UixWorldMapFrameLayout.CloseIconRect(width, scale), labelText.Width, labelText.Height, titleLeft, scale);
        IsReady = true;
        return Layout;
    }

    /// <summary>Whether the mouse position (absolute, as vanilla's hit tests) is on the label / switch.</summary>
    public bool Contains(GuiElementDialogTitleBar bar, int mouseX, int mouseY)
        => IsReady && !Failed && UixTitleBarMovableLayout.HitTest(Layout, (float)(mouseX - bar.Bounds.absX), (float)(mouseY - bar.Bounds.absY));

    /// <summary>Flips Fixed / Movable through vanilla's handler and plays the switch sound.</summary>
    public void Toggle(GuiElementDialogTitleBar bar)
    {
        capi.Gui.PlaySound("toggleswitch");
        SetMovable(bar, !bar.Movable);
    }

    /// <summary>Draws label and switch at the bar's render position (state = <c>bar.Movable</c>, animated).</summary>
    public void Render(UixRuntime runtime, GuiElementDialogTitleBar bar, float deltaTime, float z)
    {
        if (!IsReady || Failed)
        {
            return;
        }
        UixMotion motion = runtime.Theme.Motion;
        Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float bx = (float)bar.Bounds.renderX;
        float by = (float)bar.Bounds.renderY;
        UixTitleBarSwitchLayout layout = Layout;

        float target = bar.Movable ? 1f : 0f;
        if (!progressInitialized)
        {
            progress.SnapTo(target);
            progressInitialized = true;
        }
        progress.AnimateTo(target, motion.Seconds(UixDuration.Normal), easing);
        progress.Update(deltaTime);
        hover.AnimateTo(Contains(bar, capi.Input.MouseX, capi.Input.MouseY) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
        hover.Update(deltaTime);
        Draw(runtime, layout, bx, by, Math.Clamp(progress.Value, 0f, 1f), Math.Clamp(hover.Value, 0f, 1f), labelText, z);
    }

    /// <summary>
    /// Draws a laid-out label + switch at the bar's render position (<paramref name="bx"/>, <paramref name="by"/>):
    /// <paramref name="p"/> = on-progress 0..1, <paramref name="h"/> = hover 0..1. Also used by the showcase's window previews.
    /// </summary>
    internal static void Draw(UixRuntime runtime, in UixTitleBarSwitchLayout layout, float bx, float by, float p, float h,
        UixTextTexture labelText, float z)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        if (layout.ShowLabel && !labelText.IsEmpty)
        {
            labelText.Render(bx + layout.Label.X, by + layout.Label.Y, UixColor.Lerp(c.TextMuted, c.Text, h), z);
        }

        UixStateStyles off = UixFormStyles.Switch(theme, false);
        UixStateStyles on = UixFormStyles.Switch(theme, true);
        UixVisual trackVisual = UixVisual.Lerp(UixVisual.Lerp(off.Normal, off.Hover, h), UixVisual.Lerp(on.Normal, on.Hover, h), p);
        float unit = layout.Unit;
        UixRect track = layout.Track.Offset(bx, by);
        runtime.Shapes.Draw(trackVisual.ToShapeStyle(track, theme, unit), z);

        float size = UixFormMetrics.SwitchThumbSize * unit;
        UixVisual thumb = new UixVisual
        {
            Radius = UixFormMetrics.SwitchThumbSize * 0.5f,
            Elevation = 1f,
        }.WithFill(UixColor.Lerp(UixFormStyles.SwitchThumb(c, false), UixFormStyles.SwitchThumb(c, true), p));
        var thumbRect = new UixRect(track.X + UixToggleLayout.SwitchThumbX(p) * unit, track.Y + UixFormMetrics.SwitchThumbInset * unit, size, size);
        runtime.Shapes.Draw(thumb.ToShapeStyle(thumbRect, theme, unit), z);
    }

    public void Dispose()
    {
        labelText.Dispose();
        TitleTooltip.Dispose();
    }
}

/// <summary>
/// A themed dialog title bar: vanilla <see cref="GuiElementDialogTitleBar"/> behaviour (close icon, Fixed / Movable state,
/// dragging when movable, saved dialog position keyed by the composer's <c>DialogName</c>, first-frame clamping) with
/// BetterUIX drawing. Used by the world map frame and the BetterUIX container dialog. Vanilla's menu icon and
/// Fixed / Movable list are replaced by the inline <see cref="TitleBarMovableSwitch"/> (when vanilla's selection handler
/// exists; else a themed menu icon opens vanilla's list). After vanilla's first-frame clamp a movable (saved-position)
/// dialog is also pulled fully onto the screen (<see cref="UixWorldMapSizing.ClampPosition"/>). Vanilla's compose runs on
/// a small scratch surface (it initialises the movable state, hit rects, hover textures and the list; its pixels are
/// discarded); its hover icons are blanked; title (ellipsized to stay clear of the switch), divider, close icon and switch
/// are drawn themed every frame at vanilla's hit rects; hovering an ellipsized title shows the full title in a BetterUIX
/// tooltip (<see cref="TitleBarTitleTooltip"/>). When no BetterUIX runtime exists or anything fails, it draws and behaves
/// exactly like vanilla.
/// </summary>
internal sealed class UixThemedDialogTitleBar : GuiElementDialogTitleBar
{
    private const float IconSize = 14f;

    private static readonly FieldInfo? CloseHoverField = AccessTools.Field(typeof(GuiElementDialogTitleBar), "closeIconHoverTexture");
    private static readonly FieldInfo? MenuHoverField = AccessTools.Field(typeof(GuiElementDialogTitleBar), "menuIconHoverTexture");
    private static readonly FieldInfo? ListMenuField = AccessTools.Field(typeof(GuiElementDialogTitleBar), "listMenu");

    private readonly UixTextTexture titleText;
    private readonly UixIconTexture closeIcon;
    private readonly UixIconTexture menuIcon;
    private readonly TitleBarMovableSwitch? movableSwitch;
    private readonly TitleBarTitleTooltip titleTooltip;
    private readonly TitleBarStatusText status;
    private readonly AnimatedValue<float> closeHover = AnimatedValue.Float(0f);

    /// <summary>A press that started in the close button's slop ring (outside vanilla's own icon rect), see <see cref="OnMouseDown"/>.</summary>
    private bool closePressed;

    private readonly Action? closeAction;
    private readonly AnimatedValue<float> menuHover = AnimatedValue.Float(0f);
    private readonly GuiComposer ownerComposer;
    private readonly Action<Exception> logFailure;
    private readonly bool fixedOnly;
    private bool themed;
    private bool positionClamped;

    /// <param name="showMovable">False: a fixed window (main menu screens): neither the Movable switch nor the menu icon is shown or
    /// clickable while themed.</param>
    public UixThemedDialogTitleBar(ICoreClientAPI capi, string text, GuiComposer composer, Action? onClose, CairoFont? font, ElementBounds? bounds,
        Action<Exception> logFailure, bool showMovable = true)
        : base(capi, text, composer, onClose, font, bounds)
    {
        ownerComposer = composer;
        closeAction = onClose;
        this.logFailure = logFailure ?? throw new ArgumentNullException(nameof(logFailure));
        fixedOnly = !showMovable;
        titleText = new UixTextTexture(capi);
        closeIcon = new UixIconTexture(capi);
        menuIcon = new UixIconTexture(capi);
        movableSwitch = showMovable && TitleBarMovableSwitch.CanSetMovable ? new TitleBarMovableSwitch(capi) : null;
        titleTooltip = new TitleBarTitleTooltip(capi);
        status = new TitleBarStatusText(capi);
    }

    /// <summary>
    /// A single muted status line right-aligned between the title and the Movable switch / close icon (<see cref="TitleBarStatusText"/>,
    /// ellipsized; class <c>label.muted</c>); null / empty = none. Can change every frame: it is redrawn in place, without a recompose.
    /// Shown only while the bar draws themed.
    /// </summary>
    public string? StatusText
    {
        get => status.Text;
        set => status.Text = value;
    }

    /// <summary>Vanilla's close icon rect in screen (abs) px.</summary>
    private UixRect VanillaCloseAbs()
        => Offset(UixWorldMapFrameLayout.CloseIconRect(Bounds.OuterWidth, UixPixel.SafeScale(RuntimeEnv.GUIScale)), (float)Bounds.absX, (float)Bounds.absY);

    private bool InVanillaClose(int x, int y) => Contains(VanillaCloseAbs(), x, y);

    /// <summary>Inside the padded close hit (<see cref="CloseHit"/>) but outside vanilla's own icon rect (which vanilla handles).</summary>
    private bool InCloseSlop(int x, int y)
    {
        UixRect icon = VanillaCloseAbs();
        return Contains(CloseHit(icon, UixPixel.SafeScale(RuntimeEnv.GUIScale)), x, y) && !Contains(icon, x, y);
    }

    /// <summary>Whether the inline switch is active (themed drawing on, vanilla handler found, no failure).</summary>
    private bool UsesSwitch => themed && movableSwitch is { Failed: false };

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        // A stale press (its release went to another dialog, which handled it, so GuiDialog.OnMouseUp never reached this bar) ends here.
        closePressed = false;
        // ST-03 / D27: the close button's hit area is padded to 24 (slop ring around vanilla's 17 unit icon rect). A left press in
        // the ring is the close button's (no drag); vanilla keeps handling presses inside its own rect.
        if (themed && !args.Handled && args.Button == Vintagestory.API.Common.EnumMouseButton.Left && InCloseSlop(args.X, args.Y))
        {
            closePressed = true;
            args.Handled = true;
            return;
        }
        // A press on the switch must not start a drag.
        if (UsesSwitch && !args.Handled && movableSwitch!.Contains(this, args.X, args.Y))
        {
            movableSwitch.Pressed = true;
            args.Handled = true;
            return;
        }
        base.OnMouseDown(capi, args);
    }

    public override void OnMouseUpOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (closePressed && args.Button == Vintagestory.API.Common.EnumMouseButton.Left)
        {
            closePressed = false;
            if (InCloseSlop(args.X, args.Y) || InVanillaClose(args.X, args.Y))
            {
                args.Handled = true;
                try
                {
                    closeAction?.Invoke();
                }
                catch (Exception ex)
                {
                    logFailure(ex);
                }
                return;
            }
        }
        if (UsesSwitch)
        {
            if (movableSwitch!.Contains(this, args.X, args.Y))
            {
                if (movableSwitch.Pressed)
                {
                    try
                    {
                        movableSwitch.Toggle(this);
                    }
                    catch (Exception ex)
                    {
                        logFailure(ex);
                    }
                }
                args.Handled = true;
                return;
            }
            // Vanilla's (now hidden) menu icon must not open the list.
            if (Contains(Offset(UixWorldMapFrameLayout.MenuIconRect(Bounds.OuterWidth, UixPixel.SafeScale(RuntimeEnv.GUIScale)), (float)Bounds.absX, (float)Bounds.absY),
                    args.X, args.Y))
            {
                return;
            }
        }
        // A fixed-only bar hides the menu icon: it must not open vanilla's Fixed / Movable list either.
        if (fixedOnly && themed
            && Contains(Offset(UixWorldMapFrameLayout.MenuIconRect(Bounds.OuterWidth, UixPixel.SafeScale(RuntimeEnv.GUIScale)), (float)Bounds.absX, (float)Bounds.absY),
                args.X, args.Y))
        {
            return;
        }
        base.OnMouseUpOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        // VS 1.22.7: GuiComposer.OnMouseUp calls each element's OnMouseUp; GuiElement.OnMouseUp (reached through
        // GuiElementDialogTitleBar.OnMouseUp's base call) calls OnMouseUpOnElement when the release is inside. So the close above has
        // already run when base returns; clearing afterwards only cancels a press released outside the bar.
        base.OnMouseUp(capi, args);
        if (args.Button == Vintagestory.API.Common.EnumMouseButton.Left)
        {
            closePressed = false;
        }
        if (movableSwitch is not null)
        {
            movableSwitch.Pressed = false;
        }
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        themed = false;
        if (UixRuntime.Current is not { } runtime)
        {
            base.ComposeTextElements(ctx, surface);
            return;
        }
        try
        {
            Bounds.CalcWorldBounds();
            int w = Math.Clamp((int)Math.Ceiling(Bounds.bgDrawX + Bounds.OuterWidth) + 2, 1, Math.Max(1, surface.Width));
            int h = Math.Clamp((int)Math.Ceiling(Bounds.bgDrawY + Bounds.OuterHeight) + 2, 1, Math.Max(1, surface.Height));
            using (var scratch = new ImageSurface(Format.Argb32, w, h))
            using (var scratchCtx = new Context(scratch))
            {
                base.ComposeTextElements(scratchCtx, scratch);
            }
            BlankHoverTexture(CloseHoverField);
            BlankHoverTexture(MenuHoverField);
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            float titleLeft = UixModalLayout.TitlePaddingLeft * scale;
            float titleMax;
            if (movableSwitch is { Failed: false })
            {
                movableSwitch.Compose(theme);
                titleMax = movableSwitch.UpdateLayout(this, titleLeft, scale).TitleMaxWidth;
            }
            else
            {
                UixRect menu = UixWorldMapFrameLayout.MenuIconRect(Bounds.OuterWidth, scale);
                titleMax = Math.Max(0f, menu.X - UixTitleBarMovableLayout.TitleGap * scale - titleLeft);
            }
            CairoFont titleFont = UixTitleBar.TitleFont(theme);
            string shown = UixTitleBarMovableLayout.Ellipsize(text ?? "", titleMax, s => UixTextTexture.Measure(s, titleFont).Width);
            titleText.Generate(shown, titleFont);
            titleTooltip.Update(text, shown, titleLeft, titleText.Width, (float)Bounds.OuterHeight);
            status.Layout(titleLeft, titleText.Width, titleMax, (float)Bounds.OuterHeight, scale);
            closeIcon.Generate(UixIcon.Close, IconSize);
            menuIcon.Generate(UixIcon.More, IconSize);
            themed = true;
        }
        catch (Exception ex)
        {
            logFailure(ex);
            themed = false;
            // Draw the vanilla bar into the real surface (a second vanilla compose only regenerates its textures).
            base.ComposeTextElements(ctx, surface);
        }
    }

    /// <summary>Replaces one of vanilla's hover icon textures with a transparent pixel (the themed icons show hover).</summary>
    private void BlankHoverTexture(FieldInfo? field)
    {
        if (field?.GetValue(this) is not LoadedTexture texture)
        {
            return;
        }
        using var pixel = new ImageSurface(Format.Argb32, 1, 1);
        api.Gui.LoadOrUpdateCairoTexture(pixel, linearMag: false, ref texture);
        field.SetValue(this, texture);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (themed && UixRuntime.Current is { } runtime)
        {
            try
            {
                RenderThemed(runtime, deltaTime);
            }
            catch (Exception ex)
            {
                logFailure(ex);
                themed = false;
            }
        }
        // Vanilla: first-frame position clamp / save, (blanked) hover icons, the (unused) list menu.
        base.RenderInteractiveElements(deltaTime);
        if (!positionClamped)
        {
            positionClamped = true;
            ClampIntoScreen();
        }
    }

    /// <summary>
    /// After vanilla's first-frame clamp (which only keeps the top-left corner on screen): a movable dialog restored from
    /// a saved position is moved so the whole window fits (plus margin); the corrected position is saved like vanilla's.
    /// </summary>
    private void ClampIntoScreen()
    {
        if (!Movable || UixRuntime.Current is null || Bounds.ParentBounds is not { } dialog)
        {
            return;
        }
        try
        {
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            double x = dialog.fixedX + dialog.fixedOffsetX;
            double y = dialog.fixedY + dialog.fixedOffsetY;
            (double nx, double ny) = UixWorldMapSizing.ClampPosition(x, y, dialog.OuterWidth / scale, dialog.OuterHeight / scale,
                api.Render.FrameWidth / (double)scale, api.Render.FrameHeight / (double)scale);
            if (Math.Abs(nx - x) < 0.5 && Math.Abs(ny - y) < 0.5)
            {
                return;
            }
            dialog.fixedX = nx - dialog.fixedOffsetX;
            dialog.fixedY = ny - dialog.fixedOffsetY;
            dialog.CalcWorldBounds();
            api.Gui.SetDialogPosition(ownerComposer.DialogName, new Vec2i((int)dialog.fixedX, (int)dialog.fixedY));
        }
        catch (Exception ex)
        {
            logFailure(ex);
        }
    }

    private void RenderThemed(UixRuntime runtime, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float x = (float)Bounds.renderX;
        float y = (float)Bounds.renderY;
        float width = (float)Bounds.OuterWidth;
        float height = (float)Bounds.OuterHeight;
        float z = ownerComposer.zDepth;

        // Divider: all four edges on whole device px (R2, PX-11): inset a rounded unit from the snapped bar's sides.
        float thickness = UixPixel.Line(1f, scale);
        UixRect bar = UixPixel.Snap(new UixRect(x, y, width, height));
        float inset = UixPixel.RoundHalfUp(DividerInset * scale);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(bar.X + inset, bar.Bottom - thickness, bar.Width - 2f * inset, thickness),
            UixFeedbackStyles.DividerColor(theme), 0f), z);
        if (!titleText.IsEmpty)
        {
            float tx = x + UixModalLayout.TitlePaddingLeft * scale;
            titleText.Render(tx, y + (height - thickness - titleText.Height) * 0.5f, c.Text, z);
        }
        status.Render(theme, x, y, height, thickness, z);

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        UixRect close = UixWorldMapFrameLayout.CloseIconRect(width, scale).Offset(x, y);
        closeHover.AnimateTo(Contains(CloseHit(close, scale), mx, my) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
        closeHover.Update(deltaTime);
        DrawCloseButton(runtime, closeIcon, close, closeHover.Value, closePressed ? 1f : 0f, 1f, theme, scale, z);

        titleTooltip.Render(runtime, this, deltaTime);
        if (UsesSwitch)
        {
            movableSwitch!.Render(runtime, this, deltaTime, z);
            return;
        }
        if (fixedOnly)
        {
            return;
        }
        // Fallback (vanilla handler missing): themed menu icon over vanilla's list menu.
        UixRect menu = UixWorldMapFrameLayout.MenuIconRect(width, scale).Offset(x, y);
        bool menuOpen = ListMenuField?.GetValue(this) is GuiElementListMenu { IsOpened: true };
        menuHover.AnimateTo(menuOpen || Contains(menu, mx, my) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
        menuHover.Update(deltaTime);
        DrawIconButton(runtime, menuIcon, menu, menuHover.Value, UixColor.Lerp(c.TextMuted, c.Text, menuHover.Value), theme, scale, z);
    }

    /// <summary>
    /// The compact close button of the shared recipe (<c>button.close</c>, STYLE-GUIDE 10.7, audit CO-01 / ST-03; user decision
    /// 2026-12-07): a <see cref="UixCloseButtonStyles.CompactSize"/> square centred on <paramref name="iconRect"/> (the vanilla close
    /// icon's hit rect, so no layout moves), neutral hover / press fill, the 14 close icon muted at rest and text on hover. Also
    /// used by the Worlds window shell and the showcase's window previews.
    /// </summary>
    internal static void DrawCloseButton(UixRuntime runtime, UixIconTexture icon, UixRect iconRect, float hover, float press, float opacity,
        UixTheme theme, float scale, float z)
    {
        UixStateStyles styles = UixCloseButtonStyles.Resolve(theme);
        UixRect box = UixCloseButtonStyles.CompactRect(iconRect.CenterX, iconRect.CenterY, scale);
        if (hover > 0.001f || press > 0.001f)
        {
            float radius = styles.Hover.Radius * scale;
            runtime.Shapes.Draw(UixShapeStyle.Solid(box, UixCloseButtonStyles.FillColor(styles, hover, press), radius) with { Opacity = opacity }, z);
        }
        icon.RenderCentered(iconRect.CenterX, iconRect.CenterY, UixCloseButtonStyles.IconColor(styles, Math.Max(hover, press)).MultiplyAlpha(opacity), z);
    }

    /// <summary>
    /// Effective hit rect of the compact close drawn on <paramref name="iconRect"/>: the drawn square padded to
    /// <see cref="UixCloseButtonStyles.MinHit"/> (24) and never smaller than vanilla's own icon rect.
    /// </summary>
    internal static UixRect CloseHit(UixRect iconRect, float scale) => UixCloseButtonStyles.CompactHitRect(iconRect, scale);

    /// <summary>A title-bar icon button (hover wash + icon); also used by the showcase's window previews.</summary>
    internal static void DrawIconButton(UixRuntime runtime, UixIconTexture icon, UixRect hit, float hover, UixColor color, UixTheme theme,
        float scale, float z)
    {
        // A whole-pixel square centred on the icon (R6 centring), IconHoverPad units larger than the hit rect.
        float box = UixPixel.RoundHalfUp(Math.Max(hit.Width, hit.Height) + IconHoverPad * scale);
        var back = new UixRect(UixPixel.Center(hit.CenterX, box), UixPixel.Center(hit.CenterY, box), box, box);
        if (hover > 0.001f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(back, UixDataStyles.ItemHover(theme.Colors), theme.Radii.Sm * scale) with { Opacity = hover }, z);
        }
        icon.RenderCentered(hit.CenterX, hit.CenterY, color, z);
    }

    /// <summary>Unscaled inset of the title-bar divider from the bar's left and right edges.</summary>
    private const float DividerInset = 1f;

    /// <summary>Unscaled amount the hover square of a title-bar icon button exceeds the icon's hit rect (3 per side).</summary>
    private const float IconHoverPad = 6f;

    private static UixRect Offset(UixRect r, float x, float y) => r.Offset(x, y);

    private static bool Contains(UixRect r, int px, int py) => px >= r.X && px < r.Right && py >= r.Y && py < r.Bottom;

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        closeIcon.Dispose();
        menuIcon.Dispose();
        movableSwitch?.Dispose();
        titleTooltip.Dispose();
        status.Dispose();
    }
}
