using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// What restyling one composer changed, so that a restyle that fails half-way can be taken back completely: marks, fonts and whatever
/// <see cref="Add"/> is told. The composer has to be composed again afterwards.
/// </summary>
internal sealed class ComposerUndo
{
    private readonly Stack<Action> steps = new();

    /// <summary>Remembers how to take back a change; call it before the change.</summary>
    public void Add(Action step) => steps.Push(step);

    /// <summary><see cref="ModsScreenState.Mark"/>.</summary>
    public void Mark(object element)
    {
        Add(() => ModsScreenState.Unmark(element));
        ModsScreenState.Mark(element);
    }

    /// <summary><see cref="ModsScreenState.MarkStyled"/>.</summary>
    public void MarkStyled(object element, string className, float? fontSize = null, ElementLookOptions options = ElementLookOptions.None)
    {
        Add(() => ModsScreenState.Unmark(element));
        ModsScreenState.MarkStyled(element, className, fontSize, options);
    }

    public void SetFont(GuiElementTextBase text, CairoFont font)
    {
        CairoFont before = text.Font;
        Add(() => text.Font = before);
        text.Font = font;
    }

    public void SetFont(RichTextComponent text, CairoFont font)
    {
        CairoFont before = text.Font;
        Add(() => text.Font = before);
        text.Font = font;
    }

    /// <summary>Takes everything back, the last change first. A step that fails does not stop the others; returns the first failure.</summary>
    public Exception? Run()
    {
        Exception? failure = null;
        while (steps.TryPop(out Action? step))
        {
            try
            {
                step();
            }
            catch (Exception ex)
            {
                failure ??= ex;
            }
        }
        return failure;
    }
}
