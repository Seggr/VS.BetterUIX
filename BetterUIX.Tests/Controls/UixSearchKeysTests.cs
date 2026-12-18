using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The keyboard rule of a search field with a trailing action (<see cref="UixSearchKeys.Decide"/>): with the action closed Down (with or
/// without Alt) raises it and Escape clears a non-empty field; with it open Alt+Up / Alt+Down toggle it, Escape closes it, the navigation
/// keys go to the menu and everything else stays with the editor.
/// </summary>
public sealed class UixSearchKeysTests
{
    private static UixSearchKeyAction Closed(GlKeys key, bool alt = false, bool hasAction = true, bool hasText = false)
        => UixSearchKeys.Decide((int)key, alt, hasAction, actionActive: false, hasText);

    private static UixSearchKeyAction Open(GlKeys key, bool alt = false, bool hasAction = true, bool hasText = false)
        => UixSearchKeys.Decide((int)key, alt, hasAction, actionActive: true, hasText);

    /// <summary>Every distinct key code (GlKeys has aliases with the same value).</summary>
    private static readonly int[] AllKeyCodes = Enum.GetValues<GlKeys>().Select(k => (int)k).Distinct().ToArray();

    private static readonly int[] MenuKeyCodes =
    {
        (int)GlKeys.Up, (int)GlKeys.Down, (int)GlKeys.Home, (int)GlKeys.End, (int)GlKeys.PageUp, (int)GlKeys.PageDown,
        (int)GlKeys.Enter, (int)GlKeys.KeypadEnter, (int)GlKeys.Tab,
    };

    // ---------- Action closed ----------

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Closed_Down_OpensTheAction_WithOrWithoutAlt(bool alt, bool hasText)
        => Assert.Equal(UixSearchKeyAction.ToggleAction, Closed(GlKeys.Down, alt, hasAction: true, hasText));

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Closed_Down_NoAction_None(bool alt, bool hasText)
        => Assert.Equal(UixSearchKeyAction.None, Closed(GlKeys.Down, alt, hasAction: false, hasText));

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Closed_EscapeWithText_Clears(bool alt, bool hasAction)
        => Assert.Equal(UixSearchKeyAction.Clear, Closed(GlKeys.Escape, alt, hasAction, hasText: true));

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Closed_EscapeWithoutText_None(bool alt, bool hasAction)
        => Assert.Equal(UixSearchKeyAction.None, Closed(GlKeys.Escape, alt, hasAction, hasText: false));

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void Closed_Up_None(bool alt, bool hasAction, bool hasText)
        => Assert.Equal(UixSearchKeyAction.None, Closed(GlKeys.Up, alt, hasAction, hasText));

    [Theory]
    [InlineData(GlKeys.Home)]
    [InlineData(GlKeys.End)]
    [InlineData(GlKeys.PageUp)]
    [InlineData(GlKeys.PageDown)]
    [InlineData(GlKeys.Enter)]
    [InlineData(GlKeys.KeypadEnter)]
    [InlineData(GlKeys.Tab)]
    [InlineData(GlKeys.Space)]
    [InlineData(GlKeys.A)]
    public void Closed_MenuKeys_StayWithTheEditor(GlKeys key)
    {
        Assert.Equal(UixSearchKeyAction.None, Closed(key, alt: false, hasAction: true, hasText: true));
        Assert.Equal(UixSearchKeyAction.None, Closed(key, alt: true, hasAction: true, hasText: true));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void Closed_EveryKey_OnlyDownAndEscapeAct(bool alt, bool hasAction, bool hasText)
    {
        foreach (int code in AllKeyCodes)
        {
            UixSearchKeyAction expected =
                code == (int)GlKeys.Down && hasAction ? UixSearchKeyAction.ToggleAction
                : code == (int)GlKeys.Escape && hasText ? UixSearchKeyAction.Clear
                : UixSearchKeyAction.None;
            Assert.Equal(expected, UixSearchKeys.Decide(code, alt, hasAction, actionActive: false, hasText));
        }
    }

    [Fact]
    public void Closed_NeverMenuOrClose()
    {
        foreach (int code in AllKeyCodes)
        {
            foreach (bool alt in new[] { false, true })
            {
                foreach (bool hasAction in new[] { false, true })
                {
                    foreach (bool hasText in new[] { false, true })
                    {
                        UixSearchKeyAction a = UixSearchKeys.Decide(code, alt, hasAction, actionActive: false, hasText);
                        Assert.NotEqual(UixSearchKeyAction.Menu, a);
                        Assert.NotEqual(UixSearchKeyAction.CloseAction, a);
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void UnknownKeyCode_None(int code)
    {
        Assert.Equal(UixSearchKeyAction.None, UixSearchKeys.Decide(code, false, true, false, true));
        Assert.Equal(UixSearchKeyAction.None, UixSearchKeys.Decide(code, true, true, true, true));
    }

    // ---------- Action open ----------

    [Theory]
    [InlineData(GlKeys.Up, false)]
    [InlineData(GlKeys.Up, true)]
    [InlineData(GlKeys.Down, false)]
    [InlineData(GlKeys.Down, true)]
    public void Open_AltUpAltDown_Toggle(GlKeys key, bool hasText)
        => Assert.Equal(UixSearchKeyAction.ToggleAction, Open(key, alt: true, hasAction: true, hasText));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_Escape_Closes_EvenWithText(bool hasText)
    {
        Assert.Equal(UixSearchKeyAction.CloseAction, Open(GlKeys.Escape, alt: false, hasAction: true, hasText));
        Assert.Equal(UixSearchKeyAction.CloseAction, Open(GlKeys.Escape, alt: true, hasAction: true, hasText));
    }

    [Theory]
    [InlineData(GlKeys.Up)]
    [InlineData(GlKeys.Down)]
    [InlineData(GlKeys.Home)]
    [InlineData(GlKeys.End)]
    [InlineData(GlKeys.PageUp)]
    [InlineData(GlKeys.PageDown)]
    [InlineData(GlKeys.Enter)]
    [InlineData(GlKeys.KeypadEnter)]
    [InlineData(GlKeys.Tab)]
    public void Open_NavigationKeys_GoToTheMenu(GlKeys key)
    {
        Assert.Equal(UixSearchKeyAction.Menu, Open(key, hasText: false));
        Assert.Equal(UixSearchKeyAction.Menu, Open(key, hasText: true));
    }

    [Theory]
    [InlineData(GlKeys.Space)]
    [InlineData(GlKeys.A)]
    [InlineData(GlKeys.Z)]
    [InlineData(GlKeys.Number1)]
    [InlineData(GlKeys.BackSpace)]
    [InlineData(GlKeys.Delete)]
    [InlineData(GlKeys.Left)]
    [InlineData(GlKeys.Right)]
    public void Open_SpaceLettersAndCaretKeys_StayWithTheEditor(GlKeys key)
    {
        Assert.Equal(UixSearchKeyAction.None, Open(key, hasText: false));
        Assert.Equal(UixSearchKeyAction.None, Open(key, hasText: true));
    }

    [Theory]
    [InlineData(GlKeys.Home)]
    [InlineData(GlKeys.End)]
    [InlineData(GlKeys.PageUp)]
    [InlineData(GlKeys.PageDown)]
    [InlineData(GlKeys.Enter)]
    [InlineData(GlKeys.KeypadEnter)]
    [InlineData(GlKeys.Tab)]
    [InlineData(GlKeys.Escape)]
    [InlineData(GlKeys.Space)]
    [InlineData(GlKeys.A)]
    [InlineData(GlKeys.Left)]
    public void Open_AltOtherKeys_FollowTheNonAltMapping(GlKeys key)
        => Assert.Equal(Open(key, alt: false), Open(key, alt: true));

    [Fact]
    public void Open_EveryKey_MatchesTheRule()
    {
        foreach (int code in AllKeyCodes)
        {
            foreach (bool alt in new[] { false, true })
            {
                UixSearchKeyAction expected =
                    alt && (code == (int)GlKeys.Up || code == (int)GlKeys.Down) ? UixSearchKeyAction.ToggleAction
                    : code == (int)GlKeys.Escape ? UixSearchKeyAction.CloseAction
                    : MenuKeyCodes.Contains(code) ? UixSearchKeyAction.Menu
                    : UixSearchKeyAction.None;
                foreach (bool hasText in new[] { false, true })
                {
                    Assert.Equal(expected, UixSearchKeys.Decide(code, alt, hasAction: true, actionActive: true, hasText));
                }
            }
        }
    }

    [Fact]
    public void Open_NeverClear()
    {
        foreach (int code in AllKeyCodes)
        {
            Assert.NotEqual(UixSearchKeyAction.Clear, UixSearchKeys.Decide(code, false, true, true, true));
            Assert.NotEqual(UixSearchKeyAction.Clear, UixSearchKeys.Decide(code, true, true, true, true));
        }
    }

    /// <summary>The open rule reads actionActive only: hasAction false while active still routes the keys (no handler check there).</summary>
    [Theory]
    [InlineData(GlKeys.Escape, false, UixSearchKeyAction.CloseAction)]
    [InlineData(GlKeys.Down, true, UixSearchKeyAction.ToggleAction)]
    [InlineData(GlKeys.Enter, false, UixSearchKeyAction.Menu)]
    public void Open_IgnoresHasAction(GlKeys key, bool alt, UixSearchKeyAction expected)
        => Assert.Equal(expected, Open(key, alt, hasAction: false));
}
