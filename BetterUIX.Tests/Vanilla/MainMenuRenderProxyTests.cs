using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The model-view matrix on the main menu: <c>SdfShapeRenderer</c> reads <c>render.MvMatrix.Top</c> for every shape, and there
/// <c>MainMenuUixRuntime.MenuRenderProxy</c> of the built mod answers it (vanilla's <c>MainMenuRenderAPI</c> throws). The real proxy is
/// created over a <c>MainMenuRenderAPI</c> whose constructor did not run (it needs the game window; these getters never use it) and read
/// through <see cref="IRenderAPI"/>, as the renderer does.
/// </summary>
public class MainMenuRenderProxyTests
{
    private static IRenderAPI CreateProxy()
    {
        Type proxy = CrashReproHost.ModType("BetterUIX.Vanilla.MainMenu.MainMenuUixRuntime+MenuRenderProxy");
        MethodInfo create = proxy.GetMethod("Create", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        object menuRender = RuntimeHelpers.GetUninitializedObject(create.GetParameters()[0].ParameterType);
        GC.SuppressFinalize(menuRender);

        var render = Assert.IsAssignableFrom<IRenderAPI>(CrashReproHost.Invoke(create, null, new[] { menuRender }));
        Assert.True(proxy.IsInstanceOfType(render), $"{render.GetType()} is not a MenuRenderProxy.");
        return render;
    }

    [GameInstalledFact]
    public void MvMatrix_HoldsOneMatrix()
    {
        StackMatrix4 stack = CreateProxy().MvMatrix;

        Assert.NotNull(stack);
        Assert.Equal(1, stack.Count);
        Assert.Equal(16, stack.Top.Length);
    }

    [GameInstalledFact]
    public void MvMatrixTop_AsFloat_EqualsCurrentModelviewMatrix()
    {
        IRenderAPI render = CreateProxy();

        float[] single = render.CurrentModelviewMatrix;

        Assert.Equal(16, single.Length);
        Assert.Equal(single, Array.ConvertAll(render.MvMatrix.Top, v => (float)v));
    }

    /// <summary>The z values the menu draws at (scrim, base, tooltip box and its text), the layers above the base, and fractions.</summary>
    [GameInstalledTheory]
    [InlineData(0f)]
    [InlineData(UixZ.ModalScrim)]
    [InlineData(UixZ.Base)]
    [InlineData(UixZ.Base + 0.5f)]
    [InlineData(UixZ.Base + 1f)]
    [InlineData(UixZ.Base + UixZ.SlotTagOffset)]
    [InlineData(UixZ.Base + UixZ.PopupOffset)]
    [InlineData(UixZ.Base + UixZ.PopupOffset + 1f)]
    [InlineData(UixZ.TopHudTooltipInner)]
    [InlineData(50.1f)]
    public void ShapeDepth_IsVanillasMenuTextureDepth(float z)
    {
        var shape = new float[16];
        UixDepthMatrix.TranslateZ(CreateProxy().MvMatrix.Top, z, shape);

        // MainMenuRenderAPI.Render2DTexture: Mat4f.Translate by z - 20000f + 151f on an identity matrix.
        float vanilla = z - 20000f + 151f;
        Assert.Equal(BitConverter.SingleToInt32Bits(vanilla), BitConverter.SingleToInt32Bits(shape[14]));
        // Nothing but the depth translation.
        float[] expected = Mat4f.Create();
        expected[14] = vanilla;
        Assert.Equal(expected, shape);
    }
}
