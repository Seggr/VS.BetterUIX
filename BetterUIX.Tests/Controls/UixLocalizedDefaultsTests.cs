using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Library strings resolve through <see cref="UixStrings"/> on each read (LO-01) unless the caller set its own: with no Lang loaded
/// the English default is shown. Construction only, no rendering.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixLocalizedDefaultsTests
{
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    private static readonly UixSelectOption[] Options = UixSelectOption.From("Iron", "Copper");

    [Fact]
    public void Select_NoCallerPlaceholder_FollowsUixStrings()
    {
        var select = new UixSelect(capi, ElementBounds.Fixed(0, 0, 200, 32), Options);
        Assert.Equal(UixStrings.SelectPlaceholderDefault, select.Placeholder);
        Assert.Equal("Select…", select.Placeholder);
    }

    [Fact]
    public void Select_CallerPlaceholder_Wins()
    {
        var select = new UixSelect(capi, ElementBounds.Fixed(0, 0, 200, 32), Options, placeholder: "Pick a metal");
        Assert.Equal("Pick a metal", select.Placeholder);
    }

    [Fact]
    public void HotkeyInput_CapturePrompt_DefaultThenCallerOverride()
    {
        var input = new UixHotkeyInput(capi, ElementBounds.Fixed(0, 0, 200, 32), "CTRL + Q", _ => { });
        Assert.Equal(UixStrings.HotkeyPromptDefault, input.CapturePrompt);
        input.CapturePrompt = "Press now";
        Assert.Equal("Press now", input.CapturePrompt);
    }
}
