using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect A, quern ("any quern is opened"): vanilla SetupDialog runs once in the constructor and again on every slot change,
/// each time ClearComposers() (disposes BetterUIX's composer: it is the dialog's "single") and then CreateCompo under the same
/// key (the composer manager still holds BetterUIX's composer under that key and disposes it AGAIN - GuiComposer.Dispose has no
/// guard); the shipped QuernPostfix then builds BetterUIX's composer under the key (disposing vanilla's). A test-host crash while
/// one of these runs is the reproduction. Run alone: <c>.\test.ps1 -Target CrashReproQuernRebuildTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproQuernRebuildTests
{
    private const string Patch = "BetterUIX.Vanilla.MachineDialogPatch";

    [GameInstalledTheory]
    [InlineData(1.0f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(1.75f)]
    public void QuernOpenAndSlotChanges_DoubleDisposeRebuilds_RenderCleanly(float scale)
    {
        using var h = new MachineDialogHarness(scale);
        GuiDialogBlockEntity quern = h.Quern();
        for (int i = 0; i < 6; i++)
        {
            if (i > 0)
            {
                // The double dispose really is set up: the dialog AND the manager both hold BetterUIX's composer under the key.
                GuiComposer ours = quern.SingleComposer;
                Assert.Same(ours, h.Game.ManagerComposer(ours.DialogName));
            }
            h.QuernSetupDialog(quern); // constructor, then slot changes
            h.AssertBetterUixComposer(Patch, quern, $"rebuild {i}");
            h.RenderFrame(quern);
            h.RenderFrame(quern);
            quern.SingleComposer.GetCustomDraw("symbolDrawer").Redraw(); // vanilla Update(): every 500 ms
            h.RenderFrame(quern);
            h.AssertNoTextureFindings($"rebuild {i}");
        }
        CrashReproHost.ChurnHeaps();
    }

    /// <summary>BetterUIX's composer rendered / redrawn AFTER the double dispose (a stale reference used once more).</summary>
    [GameInstalledFact]
    public void QuernComposer_RenderAfterDoubleDispose_DoesNotThrow()
    {
        using var h = new MachineDialogHarness();
        GuiDialogBlockEntity quern = h.Quern();
        h.QuernSetupDialog(quern);
        h.AssertBetterUixComposer(Patch, quern, "first build");
        GuiComposer ours = quern.SingleComposer;
        h.RenderFrame(quern);

        quern.ClearComposers();                                    // dispose #1 (dialog's composers)
        h.Api.Gui.CreateCompo(ours.DialogName, ElementBounds.Fixed(0, 0, 10, 10)); // dispose #2 (manager, same key)
        ours.Render(0.016f);
        ours.PostRender(0.016f);
        ours.GetCustomDraw("symbolDrawer").Redraw();
        ours.ReCompose();
        ours.Render(0.016f);
        ours.Dispose();                                            // dispose #3
        CrashReproHost.ChurnHeaps();
    }
}
