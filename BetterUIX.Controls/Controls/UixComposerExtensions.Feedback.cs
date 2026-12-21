using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>An action button of an alert (sm, under the body).</summary>
public sealed record UixAlertAction(string Text, ActionConsumable? OnClick, UixButtonVariant Variant = UixButtonVariant.Ghost, UixIcon? Icon = null);

/// <summary>Composer helpers for the containers, feedback and overlay controls (Batch C).</summary>
public static partial class UixComposerExtensions
{
    private static readonly ConditionalWeakTable<GuiComposer, Stack<UixScrollView>> OpenScrollViews = new();

    /// <summary>
    /// Starts a <see cref="UixScrollView"/> over <paramref name="viewport"/>: elements added until
    /// <see cref="EndUixScroll"/> are positioned relative to the scrolled content (x, y from its top-left)
    /// and clipped to the viewport. Lay them out <see cref="UixScrollView.Gutter"/> narrower than the
    /// viewport so the scrollbar does not cover them. <paramref name="contentHeight"/> 0 measures the
    /// content from the children. Nested scroll views in one composer are not supported (throws).
    /// </summary>
    public static GuiComposer BeginUixScroll(this GuiComposer composer, ElementBounds viewport, double contentHeight = 0, string? key = null)
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(viewport);
        if (composer.Composed)
        {
            return composer;
        }
        Stack<UixScrollView> open = OpenScrollViews.GetOrCreateValue(composer);
        if (open.Count > 0)
        {
            throw new InvalidOperationException("BetterUIX: nested scroll views in one composer are not supported.");
        }
        var view = new UixScrollView(composer.Api, viewport, contentHeight, composer);
        composer.AddInteractiveElement(view, key);
        // Vanilla clip: gives the children the viewport as InsideClipBounds and clips default-order children.
        composer.BeginClip(viewport);
        composer.BeginChildElements(view.ContentBounds);
        open.Push(view);
        return composer;
    }

    /// <summary>Ends the scroll view started by <see cref="BeginUixScroll"/>.</summary>
    public static GuiComposer EndUixScroll(this GuiComposer composer)
    {
        ArgumentNullException.ThrowIfNull(composer);
        if (composer.Composed)
        {
            return composer;
        }
        if (!OpenScrollViews.TryGetValue(composer, out Stack<UixScrollView>? open) || open.Count == 0)
        {
            throw new InvalidOperationException("BetterUIX: EndUixScroll without BeginUixScroll.");
        }
        open.Pop();
        composer.EndChildElements();
        composer.EndClip();
        return composer;
    }

    public static UixScrollView GetUixScrollView(this GuiComposer composer, string key)
        => (UixScrollView)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixPanel"/> (add it before the elements placed on it). Height 0 = content-driven
    /// from the header plus <paramref name="contentHeight"/>; place children at
    /// <see cref="UixPanel.MeasureContentTop"/> below the panel's top.
    /// </summary>
    public static GuiComposer AddUixPanel(this GuiComposer composer, ElementBounds bounds, string? title = null, string? description = null,
        double contentHeight = 0, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixPanel(composer.Api, bounds, title, description, contentHeight), key);
        }
        return composer;
    }

    public static UixPanel GetUixPanel(this GuiComposer composer, string key) => (UixPanel)composer.GetElement(key);

    /// <summary>Adds a <see cref="UixBadge"/>. Width / height 0 = content size.</summary>
    public static GuiComposer AddUixBadge(this GuiComposer composer, string text, ElementBounds bounds, UixBadgeVariant variant = UixBadgeVariant.Primary,
        UixIcon? icon = null, bool dot = false, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixBadge(composer.Api, text, bounds, variant, icon, dot), key);
        }
        return composer;
    }

    public static UixBadge GetUixBadge(this GuiComposer composer, string key) => (UixBadge)composer.GetElement(key);

    /// <summary>
    /// Adds a count <see cref="UixBadge"/> anchored on the top-right corner of a control at
    /// (<paramref name="anchorX"/>, <paramref name="anchorY"/>) of <paramref name="anchorWidth"/> (unscaled, same
    /// parent). Add it after the anchor so it draws on top.
    /// </summary>
    public static GuiComposer AddUixCountBadge(this GuiComposer composer, string text, double anchorX, double anchorY, double anchorWidth, string? key = null)
    {
        if (!composer.Composed)
        {
            (double w, double h) = UixBadge.Measure(text, UixBadgeVariant.Count);
            (double x, double y) = UixBadge.CountPosition(anchorX, anchorY, anchorWidth, w);
            composer.AddInteractiveElement(new UixBadge(composer.Api, text, ElementBounds.Fixed(x, y, w, h), UixBadgeVariant.Count), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixChip"/>: static, a filter chip (<paramref name="selectable"/>, <paramref name="onToggled"/>
    /// gets the new state) and / or removable (<paramref name="onRemoved"/>). Width / height 0 = content size.
    /// </summary>
    public static GuiComposer AddUixChip(this GuiComposer composer, string text, ElementBounds bounds, UixIcon? icon = null,
        UixChipSize size = UixChipSize.Md, bool selectable = false, bool selected = false, Action<bool>? onToggled = null,
        bool removable = false, Action? onRemoved = null, bool enabled = true, string? key = null)
    {
        if (!composer.Composed)
        {
            var chip = new UixChip(composer.Api, text, bounds, icon, size, selectable, selected, removable, enabled)
            {
                OnToggled = onToggled,
                OnRemoved = onRemoved,
            };
            composer.AddInteractiveElement(chip, key);
        }
        return composer;
    }

    public static UixChip GetUixChip(this GuiComposer composer, string key) => (UixChip)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixAlert"/> (fixed width required; height 0 = content-driven) and its sm action
    /// buttons under the body (keys <c>{key}-action-{i}</c>), which hide with the alert when it is dismissed.
    /// </summary>
    public static GuiComposer AddUixAlert(this GuiComposer composer, ElementBounds bounds, UixFeedbackTone tone, string title, string? body = null,
        bool callout = false, bool dismissible = false, Action? onDismissed = null, IReadOnlyList<UixAlertAction>? actions = null,
        UixIcon? icon = null, string? key = null)
        => AddUixAlert(composer, bounds, tone, new UixTextBlock(title), new[] { new UixTextBlock(body ?? "") }, callout, dismissible,
            onDismissed, actions, icon, key);

    /// <summary>The same with a font family per text (<see cref="UixTextBlock"/>): title and body paragraphs in another language than the UI's.</summary>
    public static GuiComposer AddUixAlert(this GuiComposer composer, ElementBounds bounds, UixFeedbackTone tone, UixTextBlock title,
        IReadOnlyList<UixTextBlock> body, bool callout = false, bool dismissible = false, Action? onDismissed = null,
        IReadOnlyList<UixAlertAction>? actions = null, UixIcon? icon = null, string? key = null)
    {
        if (composer.Composed)
        {
            return composer;
        }
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        float buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
        bool hasActions = actions is { Count: > 0 };
        var alert = new UixAlert(composer.Api, bounds, tone, title, body, callout, dismissible, icon, hasActions ? buttonHeight : 0f)
        {
            OnDismissed = onDismissed,
        };
        composer.AddInteractiveElement(alert, key);
        if (!hasActions || bounds.fixedWidth <= 0)
        {
            return composer;
        }
        (float t, float b) = UixAlert.MeasureTexts(bounds.fixedWidth, title, body, dismissible, theme);
        double x = bounds.fixedX + UixAlertLayout.TextLeft;
        double y = bounds.fixedY + UixAlertLayout.ActionsTop(t, b);
        double gap = theme.Spacing.Get(2);
        for (int i = 0; i < actions!.Count; i++)
        {
            UixAlertAction a = actions[i];
            double w = UixButton.MeasureWidth(a.Text, a.Icon, UixButtonSize.Sm, theme);
            var button = new UixButton(composer.Api, a.Text, a.OnClick, ElementBounds.Fixed(x, y, w, buttonHeight), a.Variant, UixButtonSize.Sm)
            {
                Icon = a.Icon,
            };
            composer.AddInteractiveElement(button, key is null ? null : $"{key}-action-{i}");
            alert.Attached.Add(button);
            x += w + gap;
        }
        return composer;
    }

    public static UixAlert GetUixAlert(this GuiComposer composer, string key) => (UixAlert)composer.GetElement(key);

    /// <summary>Adds a <see cref="UixProgress"/> bar. Height 0 = 8px (12px when <paramref name="large"/>).</summary>
    public static GuiComposer AddUixProgress(this GuiComposer composer, ElementBounds bounds, float value = 0f, float min = 0f, float max = 100f,
        UixFeedbackTone tone = UixFeedbackTone.Info, bool large = false, bool indeterminate = false, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixProgress(composer.Api, bounds, value, min, max, tone, large, indeterminate), key);
        }
        return composer;
    }

    public static UixProgress GetUixProgress(this GuiComposer composer, string key) => (UixProgress)composer.GetElement(key);

    /// <summary>Adds a <see cref="UixSpinner"/>. Width / height 0 = the size.</summary>
    public static GuiComposer AddUixSpinner(this GuiComposer composer, ElementBounds bounds, UixSpinnerSize size = UixSpinnerSize.Md, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSpinner(composer.Api, bounds, size), key);
        }
        return composer;
    }

    public static UixSpinner GetUixSpinner(this GuiComposer composer, string key) => (UixSpinner)composer.GetElement(key);

    /// <summary>Adds a <see cref="UixSkeleton"/> placeholder (height 0 = 14px).</summary>
    public static GuiComposer AddUixSkeleton(this GuiComposer composer, ElementBounds bounds, bool circle = false, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSkeleton(composer.Api, bounds, circle), key);
        }
        return composer;
    }

    public static UixSkeleton GetUixSkeleton(this GuiComposer composer, string key) => (UixSkeleton)composer.GetElement(key);

    /// <summary>Adds a <see cref="UixIconView"/>. Width / height 0 = the icon size.</summary>
    public static GuiComposer AddUixIcon(this GuiComposer composer, UixIcon icon, ElementBounds bounds, float size = 16f,
        UixIconTone tone = UixIconTone.Muted, string? key = null, string? styleClass = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixIconView(composer.Api, icon, bounds, size, tone, styleClass), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixTooltip"/> for the element added under <paramref name="targetKey"/> (looked up when
    /// the composer composes). Add it after the target.
    /// </summary>
    public static GuiComposer AddUixTooltip(this GuiComposer composer, string targetKey, string text, string? keyHint = null,
        UixTooltipSide side = UixTooltipSide.Top, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixTooltip(composer.Api, composer, targetKey, text, keyHint, side), key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixTooltip"/> for the most recently added element (call right after adding it).</summary>
    public static GuiComposer AddUixTooltipForLast(this GuiComposer composer, string text, string? keyHint = null,
        UixTooltipSide side = UixTooltipSide.Top, string? key = null)
    {
        if (!composer.Composed)
        {
            GuiElement target = composer.LastAddedElement ?? throw new InvalidOperationException("BetterUIX: no element to attach the tooltip to.");
            composer.AddInteractiveElement(new UixTooltip(composer.Api, target, text, keyHint, side), key);
        }
        return composer;
    }

    public static UixTooltip GetUixTooltip(this GuiComposer composer, string key) => (UixTooltip)composer.GetElement(key);

    /// <summary>
    /// Adds a draggable <see cref="UixTitleBar"/>; with no title / icon / divider it is an invisible drag
    /// handle. <paramref name="onDrag"/> receives unscaled pointer deltas.
    /// </summary>
    public static GuiComposer AddUixTitleBar(this GuiComposer composer, ElementBounds bounds, Action<double, double>? onDrag, string? title = null,
        UixIcon? icon = null, bool divider = false, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixTitleBar(composer.Api, bounds, title, icon, divider) { OnDrag = onDrag }, key);
        }
        return composer;
    }

    public static UixTitleBar GetUixTitleBar(this GuiComposer composer, string key) => (UixTitleBar)composer.GetElement(key);
}
