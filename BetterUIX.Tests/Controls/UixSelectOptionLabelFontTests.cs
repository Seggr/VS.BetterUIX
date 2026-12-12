using System;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixSelectOption.LabelFont"/> reaches the option's list row: <see cref="UixSelectOption.ToMenuItem"/> carries the hook
/// across unchanged and leaves it null when the option has none (so plain options draw exactly as before).
/// </summary>
public sealed class UixSelectOptionLabelFontTests
{
    [Fact]
    public void ToMenuItem_CarriesLabelFont()
    {
        Func<CairoFont, CairoFont> hook = f => f;
        var option = new UixSelectOption("Thin", Hint: "h", Enabled: false) { LabelFont = hook };

        UixMenuItem item = option.ToMenuItem();

        Assert.Same(hook, item.LabelFont);
        // The rest of the mapping is unchanged.
        Assert.Equal(UixMenuItemKind.Action, item.Kind);
        Assert.Equal("Thin", item.Label);
        Assert.Equal("h", item.Shortcut);
        Assert.False(item.Enabled);
    }

    [Fact]
    public void ToMenuItem_NoLabelFont_StaysNull()
    {
        Assert.Null(new UixSelectOption("Regular").ToMenuItem().LabelFont);
        foreach (UixSelectOption option in UixSelectOption.From("A", "B"))
        {
            Assert.Null(option.LabelFont);
            Assert.Null(option.ToMenuItem().LabelFont);
        }
    }

    [Fact]
    public void MenuItemFactories_DefaultLabelFontNull()
    {
        Assert.Null(UixMenuItem.Action("Cut").LabelFont);
    }
}
