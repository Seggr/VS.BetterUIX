using Vintagestory.API.Client;
using Vintagestory.API.Datastructures;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect A, firepit ("a cooking pot goes in / out, or the firepit is lit"): vanilla SetupDialog takes its FULL path when
/// haveCookingContainer flips (CreateCompo under the same key disposes BetterUIX's composer, no ClearComposers) and its FAST path
/// otherwise (attribute updates such as lighting it: "outputText" / "symbolDrawer" of BetterUIX's composer updated in place),
/// with the shipped FirepitPrefix / FirepitPostfix around it. A test-host crash = reproduction. Run alone:
/// <c>.\test.ps1 -Target CrashReproFirepitRebuildTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproFirepitRebuildTests
{
    private const string Patch = "BetterUIX.Vanilla.MachineDialogPatch";

    [GameInstalledTheory]
    [InlineData(1.0f, false)]
    [InlineData(1.0f, true)]
    [InlineData(1.25f, false)]
    [InlineData(1.5f, true)]
    [InlineData(1.75f, false)]
    public void PotInOutAndLighting_Rebuilds_RenderCleanly(float scale, bool startWithPot)
    {
        using var h = new MachineDialogHarness(scale);
        GuiDialogBlockEntity firepit = h.Firepit(startWithPot);
        var attributes = (ITreeAttribute)((GuiDialogGeneric)firepit).Attributes;
        h.FirepitSetupDialog(firepit); // open: full path
        h.AssertBetterUixComposer(Patch, firepit, "open");
        h.RenderFrame(firepit);

        bool pot = startWithPot;
        for (int i = 0; i < 6; i++)
        {
            // Light it / burn: fast path on BetterUIX's composer.
            attributes.SetFloat("fuelBurnTime", 5f + i);
            attributes.SetFloat("maxFuelBurnTime", 20f);
            attributes.SetString("outputText", i % 2 == 0 ? "" : "Will create 4 portions of\nmeal\nand more lines\nof output text");
            h.FirepitSetupDialog(firepit);
            h.AssertBetterUixComposer(Patch, firepit, $"fast path {i}");
            h.RenderFrame(firepit);

            // Pot in / out: full path.
            pot = !pot;
            attributes.SetInt("haveCookingContainer", pot ? 1 : 0);
            h.FirepitSetupDialog(firepit);
            h.AssertBetterUixComposer(Patch, firepit, $"pot={pot} {i}");
            h.RenderFrame(firepit);
            h.RenderFrame(firepit);
            h.AssertNoTextureFindings($"cycle {i}");
        }
        CrashReproHost.ChurnHeaps();
    }

    /// <summary>BetterUIX's composer rendered / redrawn AFTER vanilla's full path disposed it (a stale reference used once more).</summary>
    [GameInstalledFact]
    public void FirepitComposer_RenderAfterDispose_DoesNotThrow()
    {
        using var h = new MachineDialogHarness();
        GuiDialogBlockEntity firepit = h.Firepit(false);
        h.FirepitSetupDialog(firepit);
        h.AssertBetterUixComposer(Patch, firepit, "open");
        GuiComposer ours = firepit.SingleComposer;
        h.RenderFrame(firepit);

        firepit.ClearComposers();                                   // dispose #1
        h.Api.Gui.CreateCompo(ours.DialogName, ElementBounds.Fixed(0, 0, 10, 10)); // dispose #2 (manager, same key)
        ours.Render(0.016f);
        ours.PostRender(0.016f);
        ours.GetCustomDraw("symbolDrawer").Redraw();
        ours.ReCompose();
        ours.Render(0.016f);
        ours.Dispose();                                             // dispose #3
        CrashReproHost.ChurnHeaps();
    }
}
