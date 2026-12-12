using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect A, tool mode menu ("Prospecting Pick tool-mode menu opened"): GuiDialogToolMode.ComposeDialog runs on every open:
/// ClearComposers() (disposes BetterUIX's composer from the last open) then CreateCompo("toolmodeselect") (the manager still holds
/// that composer under the key: disposed again), then the shipped ToolModePostfix builds BetterUIX's composer. A test-host crash =
/// reproduction. Run alone: <c>.\test.ps1 -Target CrashReproToolModeRebuildTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproToolModeRebuildTests
{
    private const string Patch = "BetterUIX.Vanilla.SelectorDialogPatch";

    [GameInstalledTheory]
    [InlineData(1.0f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(1.75f)]
    public void ProspectingPickMenu_RepeatedOpens_DoubleDisposeRebuilds_RenderCleanly(float scale)
    {
        using var h = new MachineDialogHarness(scale);
        GuiDialog menu = h.ToolMode(VanillaDialogBackgrounds.ProspectingPickModes);
        for (int i = 0; i < 6; i++)
        {
            if (i > 0)
            {
                // The double dispose really is set up: the dialog AND the manager both hold BetterUIX's composer under the key.
                Assert.Same(menu.SingleComposer, h.Game.ManagerComposer("toolmodeselect"));
            }
            h.ToolModeComposeDialog(menu); // OnGuiOpened
            h.AssertBetterUixComposer(Patch, menu, $"open {i}");
            h.RenderFrame(menu);
            menu.SingleComposer.GetDynamicText("name").SetNewText(VanillaDialogBackgrounds.ProspectingPickModes[i % 2]); // OnSlotOver
            h.RenderFrame(menu);
            h.AssertNoTextureFindings($"open {i}");
        }
        CrashReproHost.ChurnHeaps();
    }

    /// <summary>BetterUIX's composer rendered / recomposed AFTER the double dispose (a stale reference used once more).</summary>
    [GameInstalledFact]
    public void ToolModeComposer_RenderAfterDoubleDispose_DoesNotThrow()
    {
        using var h = new MachineDialogHarness();
        GuiDialog menu = h.ToolMode(VanillaDialogBackgrounds.ProspectingPickModes);
        h.ToolModeComposeDialog(menu);
        h.AssertBetterUixComposer(Patch, menu, "first open");
        GuiComposer ours = menu.SingleComposer;
        h.RenderFrame(menu);

        menu.ClearComposers();                                      // dispose #1
        h.Api.Gui.CreateCompo("toolmodeselect", ElementBounds.Fixed(0, 0, 10, 10)); // dispose #2 (manager, same key)
        ours.Render(0.016f);
        ours.PostRender(0.016f);
        ours.ReCompose();
        ours.Render(0.016f);
        ours.Dispose();                                             // dispose #3
        CrashReproHost.ChurnHeaps();
    }
}
