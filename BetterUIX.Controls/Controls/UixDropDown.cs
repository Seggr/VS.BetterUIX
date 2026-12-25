using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed dropdown that IS a vanilla <see cref="GuiElementDropDown"/> (batch 7c, gap G12), single or multi select: vanilla code reading it back
/// with <c>GetDropDown(key)</c> (a hard cast) keeps working, and all behaviour stays vanilla's: <see cref="GuiElementDropDown.SelectedValue"/>,
/// <see cref="GuiElementDropDown.SelectedValues"/>, <see cref="GuiElementDropDown.SelectedIndices"/>, <see cref="GuiElementDropDown.SetSelectedIndex"/>,
/// <see cref="GuiElementDropDown.SetSelectedValue"/>, <see cref="GuiElementDropDown.SetList"/>, the selection handler, the wheel / arrow keys /
/// type-ahead, the list's hit rows, its scrolling and the multi-select switches (vanilla's value text is still composed by vanilla, in the
/// themed font). Only the drawing changes: the field resolves <see cref="UixVanillaControlStyles.DropDownClass"/> with a chevron, and the list
/// (<see cref="GuiElementDropDown.listMenu"/>, replaced by a <see cref="UixListMenu"/> wired to vanilla's own selection callback) draws
/// <see cref="UixVanillaControlStyles.DropDownMenuClass"/> / <see cref="UixVanillaControlStyles.DropDownOptionClass"/> /
/// <see cref="UixVanillaControlStyles.DropDownOptionSelectedClass"/> rows in vanilla's row geometry. The open list registers with <see cref="UixPopups"/>, so the game's Escape closes it before the dialog (Escape routing). Without
/// a running <see cref="UixRuntime"/>, or after a drawing error, vanilla draws (the list too, when vanilla's private callback is missing).
/// </summary>
public class UixDropDown : GuiElementDropDown, IUixPopupOwner, IUixFocusRingOwner
{
    /// <summary>Hides vanilla's focus overlay while the themed field draws its own ring (<see cref="IUixFocusRingOwner"/>).</summary>
    /// <remarks>
    /// Closed: the field ring (drawn for <c>HasFocus &amp;&amp; enabled &amp;&amp; !open</c>). Open with the themed list
    /// (<see cref="HasThemedList"/>): the list owns the visible focus (its keyboard / hovered row is drawn in the Hover state), so
    /// vanilla's white overlay over the field is hidden too. Open with vanilla's list: vanilla's overlay stays.
    /// </remarks>
    public bool DrawsOwnFocusRing => themed && !failed && enabled && UixRuntime.Current is not null && (!IsPopupOpen || HasThemedList);

    private static readonly MethodInfo? DidSelectMethod =
        typeof(GuiElementDropDown).GetMethod("didSelect", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(bool) }, null);

    private readonly UixIconTexture chevronDown;
    private readonly UixIconTexture chevronUp;
    private AnimatedValue<UixVisual>? field;
    private bool themed;
    private bool failed;
    private bool registered;

    /// <param name="capi">The client API.</param>
    /// <param name="values">Option values.</param>
    /// <param name="names">Option labels (same length as <paramref name="values"/>).</param>
    /// <param name="selectedIndex">Initially selected index (-1: none).</param>
    /// <param name="onSelectionChanged">Vanilla's handler (value, selected).</param>
    /// <param name="bounds">The field bounds (the list opens below it).</param>
    /// <param name="font">The value and list font (pass a theme font; vanilla measures the list width with it).</param>
    /// <param name="multiSelect">Multi select (switch per row, <see cref="GuiElementDropDown.SelectedValues"/>).</param>
    public UixDropDown(ICoreClientAPI capi, string[] values, string[] names, int selectedIndex, SelectionChangedDelegate? onSelectionChanged,
        ElementBounds bounds, CairoFont font, bool multiSelect)
        : base(capi, values, names, selectedIndex, onSelectionChanged!, bounds, font, multiSelect)
    {
        chevronDown = new UixIconTexture(capi);
        chevronUp = new UixIconTexture(capi);
        InstallThemedList(capi, values, names, selectedIndex, font, multiSelect);
    }

    /// <summary>Ortho depth of the themed field.</summary>
    public float ZDepth { get; set; } = 50f;

    /// <summary>True when the themed field drawing is in use (runtime present at compose, no drawing error since).</summary>
    public bool IsThemed => themed && !failed;

    /// <summary>True when the list is the themed <see cref="UixListMenu"/> (vanilla's private selection callback was found).</summary>
    public bool HasThemedList => listMenu is UixListMenu;

    private void InstallThemedList(ICoreClientAPI capi, string[] values, string[] names, int selectedIndex, CairoFont font, bool multiSelect)
    {
        if (DidSelectMethod is null)
        {
            return;
        }
        GuiElementListMenu vanilla = listMenu;
        var didSelect = (SelectionChangedDelegate)Delegate.CreateDelegate(typeof(SelectionChangedDelegate), this, DidSelectMethod);
        listMenu = new UixListMenu(capi, values, names, selectedIndex, didSelect, vanilla.Bounds, font, multiSelect) { HoveredIndex = selectedIndex };
        vanilla.Dispose();
    }

    // ---------- IUixPopupOwner (Escape routing) ----------

    public GuiElement OwnerElement => this;

    public bool IsPopupOpen => listMenu?.IsOpened ?? false;

    public bool PopupContains(int x, int y) => IsPopupOpen && listMenu.IsPositionInside(x, y);

    public void ClosePopup()
    {
        if (listMenu is UixListMenu themedList)
        {
            themedList.CloseMenu();
        }
        else
        {
            // Vanilla's Close is internal; losing focus closes the list.
            listMenu?.OnFocusLost();
        }
    }

    private void TrackPopup()
    {
        if (IsPopupOpen)
        {
            if (!registered)
            {
                UixPopups.Opened(this);
                registered = true;
            }
            else
            {
                UixPopups.Touch(this);
            }
        }
        else if (registered)
        {
            UixPopups.Closed(this);
            registered = false;
        }
    }

    // ---------- drawing ----------

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        themed = UixRuntime.Current is not null && !failed;
        if (!themed)
        {
            base.ComposeElements(ctx, surface);
            return;
        }
        // Vanilla embosses its well into the composer's static texture: draw it into a throwaway surface instead (vanilla still builds its
        // value text, arrow textures and the list).
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        base.ComposeElements(scratchCtx, scratch);
        try
        {
            float size = UixVanillaControlLayout.DropDownChevronSize * (float)Scale;
            chevronDown.Generate(UixIcon.ChevronDown, size);
            chevronUp.Generate(UixIcon.ChevronUp, size);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        TrackPopup();
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed || failed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            RenderField(runtime, deltaTime);
        }
        catch (Exception ex)
        {
            Fail(ex);
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        listMenu.RenderInteractiveElements(deltaTime);
    }

    private void RenderField(UixRuntime runtime, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        bool open = listMenu.IsOpened;
        var rect = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        bool hovered = Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
        UixInteractionState state = !enabled ? UixInteractionState.Disabled
            : open ? UixInteractionState.Active
            : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;
        UixVisual v = Animate(UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownClass, theme).Resolve(state), state, theme, deltaTime);
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), ZDepth);
        if (HasFocus && enabled && !open)
        {
            runtime.Shapes.Draw(UixFocusRing.Build(rect, v.Radius, theme.Colors.FocusRing, scale, 1f), ZDepth);
        }

        // Vanilla's value text (composed in the theme font by vanilla's own private ComposeCurrentValue), placed like vanilla.
        if (currentValueTexture.TextureId != 0)
        {
            api.Render.Render2DTexturePremultipliedAlpha(currentValueTexture.TextureId, (int)Bounds.renderX,
                (int)Bounds.renderY + (Bounds.InnerHeight - currentValueTexture.Height) / 2.0, currentValueTexture.Width, currentValueTexture.Height,
                ZDepth);
        }
        UixRect arrow = UixVanillaControlLayout.DropDownArrowRect(rect, (float)(scale * Scale));
        (open ? chevronUp : chevronDown).RenderCentered(arrow.CenterX, arrow.CenterY, v.TextColor.MultiplyAlpha(v.Opacity), ZDepth);
    }

    private UixVisual Animate(UixVisual target, UixInteractionState state, UixTheme theme, float deltaTime)
    {
        if (field is null)
        {
            field = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixMotion motion = theme.Motion;
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            field.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        field.Update(deltaTime);
        return field.Value;
    }

    private void Fail(Exception ex)
    {
        if (!failed)
        {
            failed = true;
            api.Logger.Error("[BetterUIX] The themed dropdown failed; drawing it like vanilla: {0}", ex);
        }
    }

    public override void Dispose()
    {
        if (registered)
        {
            UixPopups.Closed(this);
            registered = false;
        }
        base.Dispose();
        chevronDown.Dispose();
        chevronUp.Dispose();
    }
}

/// <summary>
/// The themed list of a <see cref="UixDropDown"/>: a vanilla <see cref="GuiElementListMenu"/> (selection, hover row, keyboard, type-ahead, the
/// multi-select switches, scrolling and every hit test stay vanilla's) that draws <see cref="UixVanillaControlStyles.DropDownMenuClass"/> and
/// <see cref="UixVanillaControlStyles.DropDownOptionClass"/> / <see cref="UixVanillaControlStyles.DropDownOptionSelectedClass"/> rows
/// (<see cref="UixVanillaControlStyles.ListRow"/>) at vanilla's row pitch (<see cref="UixVanillaControlLayout.ListLineHeight"/> x
/// <see cref="GuiElement.Scale"/>) instead of vanilla's baked list texture; multi-select rows show a check box where vanilla draws its switch.
/// The scrollbar is vanilla's (restyled globally by <c>RestyleScrollbars</c>). Labels are re-rasterised when the names change
/// (<see cref="GuiElementListMenu.SetList"/>). Any drawing error: vanilla draws from then on.
/// </summary>
public class UixListMenu : GuiElementListMenu
{
    private const float ListZ = 310f;

    private static readonly Func<GuiElementListMenu, GuiElementSwitch[]?>? SwitchesGetter = FieldGetter<GuiElementSwitch[]?>("switches");

    private readonly UixIconTexture check;
    private UixTextTexture[] labels = Array.Empty<UixTextTexture>();
    private string[]? labelsFor;
    private double labelsFontSize = -1;
    private double checkFor = -1;
    private bool failed;

    public UixListMenu(ICoreClientAPI capi, string[] values, string[] names, int selectedIndex, SelectionChangedDelegate onSelectionChanged,
        ElementBounds bounds, CairoFont font, bool multiSelect)
        : base(capi, values, names, selectedIndex, onSelectionChanged, bounds, font, multiSelect)
    {
        check = new UixIconTexture(capi);
    }

    /// <summary>Whether the list allows several selected rows.</summary>
    public bool IsMultiSelect => multiSelect;

    private static readonly MethodInfo? DropDownDidSelect =
        typeof(GuiElementDropDown).GetMethod("didSelect", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(bool) }, null);

    /// <summary>
    /// Replaces the plain vanilla list of a vanilla <paramref name="dropDown"/> with a themed list wired to the dropdown's own private selection
    /// callback (what <see cref="UixDropDown"/> does in its constructor), for the global dropdown restyle (tier B, <c>RestyleDropDowns</c>).
    /// Call right after the dropdown's constructor, with its arguments. Does nothing and returns false when the list is not exactly a
    /// <see cref="GuiElementListMenu"/> (already themed, or a mod's own list) or vanilla's callback is missing.
    /// </summary>
    public static bool TryInstall(GuiElementDropDown dropDown, ICoreClientAPI capi, string[] values, string[] names, int selectedIndex, CairoFont font,
        bool multiSelect)
    {
        ArgumentNullException.ThrowIfNull(dropDown);
        ArgumentNullException.ThrowIfNull(capi);
        GuiElementListMenu? vanilla = dropDown.listMenu;
        if (DropDownDidSelect is null || vanilla is null || vanilla.GetType() != typeof(GuiElementListMenu))
        {
            return false;
        }
        var didSelect = (SelectionChangedDelegate)Delegate.CreateDelegate(typeof(SelectionChangedDelegate), dropDown, DropDownDidSelect);
        dropDown.listMenu = new UixListMenu(capi, values, names, selectedIndex, didSelect, vanilla.Bounds, font, multiSelect)
        {
            HoveredIndex = vanilla.HoveredIndex,
        };
        vanilla.Dispose();
        return true;
    }

    /// <summary>Closes the open list (vanilla's own Close is internal).</summary>
    public void CloseMenu() => expanded = false;

    private static Func<GuiElementListMenu, T>? FieldGetter<T>(string name)
    {
        FieldInfo? info = typeof(GuiElementListMenu).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info is null || !typeof(T).IsAssignableFrom(info.FieldType))
        {
            return null;
        }
        ParameterExpression list = Expression.Parameter(typeof(GuiElementListMenu), "list");
        Expression body = Expression.Field(list, info);
        if (body.Type != typeof(T))
        {
            body = Expression.Convert(body, typeof(T));
        }
        return Expression.Lambda<Func<GuiElementListMenu, T>>(body, list).Compile();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!expanded)
        {
            return;
        }
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || failed || visibleBounds is null)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            RenderThemed(runtime);
        }
        catch (Exception ex)
        {
            failed = true;
            api.Logger.Error("[BetterUIX] The themed dropdown list failed; drawing it like vanilla: {0}", ex);
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        RenderScrollbar(deltaTime);
    }

    private void RenderThemed(UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float gs = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float unit = (float)(Scale * gs);
        EnsureLabels(theme);

        float left = (float)Bounds.renderX;
        float top = (float)(Bounds.renderY + Bounds.InnerHeight);
        float width = (float)expandedBoxWidth;
        float visible = (float)visibleBounds.OuterHeight;
        bool scrolls = expandedBoxHeight > visible + 0.5;
        var box = new UixRect(left, top, width, visible);
        UixVisual menu = UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownMenuClass, theme).Normal;
        runtime.Shapes.Draw(menu.ToShapeStyle(box, theme, gs), ListZ);

        UixStateStyles option = UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownOptionClass, theme);
        UixStateStyles selectedOption = UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownOptionSelectedClass, theme);
        GuiElementSwitch[]? switches = multiSelect ? SwitchesGetter?.Invoke(this) : null;
        float checkSize = (float)checkFor;
        api.Render.PushScissor(visibleBounds);
        try
        {
            for (int i = 0; i < labels.Length; i++)
            {
                UixRect row = UixVanillaControlLayout.ListRowRect(left, top, width, i, unit, (float)scrollOffY, scrolls);
                if (row.Bottom < top || row.Y > box.Bottom)
                {
                    continue;
                }
                bool selected = IsSelected(i, switches);
                UixVisual v = UixVanillaControlStyles.ListRow(option, selectedOption, selected, multiSelect, i == HoveredIndex);
                if (v.FillFrom.A > 0.001f || v.FillTo.A > 0.001f)
                {
                    runtime.Shapes.Draw(v.ToShapeStyle(row, theme, gs), ListZ + 1f);
                }
                if (multiSelect)
                {
                    UixRect box2 = UixVanillaControlLayout.ListCheckRect(row, checkSize, unit);
                    UixVisual cb = UixStyleRegistry.Resolve(selected ? UixFormStyles.CheckboxCheckedClass : UixFormStyles.CheckboxClass, theme).Normal;
                    runtime.Shapes.Draw(cb.ToShapeStyle(box2, theme, gs), ListZ + 2f);
                    if (selected)
                    {
                        // The tick colour of UixCheckbox.
                        check.RenderCentered(box2.CenterX, box2.CenterY, theme.Colors.OnPrimary.MultiplyAlpha(cb.Opacity), ListZ + 3f);
                    }
                }
                UixTextTexture label = labels[i];
                if (!label.IsEmpty)
                {
                    float x = UixVanillaControlLayout.ListTextX(row.X, multiSelect, checkSize, unit);
                    label.Render(x, UixPixel.RoundHalfUp(row.CenterY - label.Height / 2f), v.TextColor.MultiplyAlpha(v.Opacity), ListZ + 2f);
                }
            }
        }
        finally
        {
            api.Render.PopScissor();
        }
    }

    /// <summary>Vanilla's scrollbar (texture + handle), only when the rows do not fit.</summary>
    private void RenderScrollbar(float deltaTime)
    {
        if (expandedBoxHeight <= visibleBounds.OuterHeight + 0.5)
        {
            return;
        }
        if (api.Render.ScissorStack.Count > 0)
        {
            api.Render.GlScissorFlag(enable: false);
        }
        api.Render.GlPushMatrix();
        api.Render.GlTranslate(0f, 0f, 200f);
        api.Render.Render2DTexturePremultipliedAlpha(scrollbarTexture.TextureId, (int)visibleBounds.renderX, (int)visibleBounds.renderY,
            scrollbarTexture.Width, scrollbarTexture.Height, 316f);
        scrollbar.Bounds.WithParent(Bounds);
        scrollbar.Bounds.absFixedY = Bounds.InnerHeight;
        scrollbar.RenderInteractiveElements(deltaTime);
        api.Render.GlPopMatrix();
        if (api.Render.ScissorStack.Count > 0)
        {
            api.Render.GlScissorFlag(enable: true);
        }
    }

    private bool IsSelected(int index, GuiElementSwitch[]? switches)
    {
        if (switches is not null && index < switches.Length && switches[index] is { } sw)
        {
            return sw.On;
        }
        int[]? selected = SelectedIndices;
        return selected is not null && Array.IndexOf(selected, index) >= 0;
    }

    private void EnsureLabels(UixTheme theme)
    {
        string[] names = Names ?? Array.Empty<string>();
        double fontSize = Font?.UnscaledFontsize ?? theme.Typography.Sizes.Sm;
        if (ReferenceEquals(labelsFor, names) && labels.Length == names.Length && labelsFontSize.Equals(fontSize))
        {
            return;
        }
        DisposeLabels();
        CairoFont font = UixFonts.Create(theme.Typography, (float)fontSize, theme.Typography.BodyWeight);
        labels = names.Select(n =>
        {
            var t = new UixTextTexture(api);
            t.Generate(n ?? "", font);
            return t;
        }).ToArray();
        labelsFor = names;
        labelsFontSize = fontSize;
        // Vanilla's multi-select switch is the font height x Scale square.
        double checkSize = (Font ?? font).GetFontExtents().Height * Scale;
        if (!checkSize.Equals(checkFor))
        {
            checkFor = checkSize;
            check.Generate(UixIcon.Check, (float)(checkSize / UixPixel.SafeScale(RuntimeEnv.GUIScale) * 0.8), strokeWidth: 3.0);
        }
    }

    private void DisposeLabels()
    {
        foreach (UixTextTexture label in labels)
        {
            label.Dispose();
        }
        labels = Array.Empty<UixTextTexture>();
        labelsFor = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeLabels();
        check.Dispose();
    }
}
