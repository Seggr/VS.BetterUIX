using OpenTK.Graphics.OpenGL;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Captures the GL state a custom GUI draw call may disturb and restores it on dispose:
/// the active VS shader program (stopped on capture, re-used on restore), blend enable/func/equation,
/// depth test and depth mask, cull face, and the scissor test and box.
/// Must be created and disposed on the render thread, inside a render callback.
/// </summary>
public readonly ref struct UixGlStateGuard
{
    // Render-thread only; reused to avoid a per-draw allocation.
    private static readonly int[] ScissorBuffer = new int[4];

    private readonly IShaderProgram? previousShader;
    private readonly bool blend;
    private readonly int blendSrcRgb;
    private readonly int blendDstRgb;
    private readonly int blendSrcAlpha;
    private readonly int blendDstAlpha;
    private readonly int blendEquationRgb;
    private readonly int blendEquationAlpha;
    private readonly bool depthTest;
    private readonly bool depthMask;
    private readonly bool cullFace;
    private readonly bool scissorTest;
    private readonly int scissorX;
    private readonly int scissorY;
    private readonly int scissorWidth;
    private readonly int scissorHeight;

    private UixGlStateGuard(IRenderAPI render)
    {
        previousShader = render.CurrentActiveShader;
        previousShader?.Stop();

        blend = GL.IsEnabled(EnableCap.Blend);
        GL.GetInteger(GetPName.BlendSrcRgb, out blendSrcRgb);
        GL.GetInteger(GetPName.BlendDstRgb, out blendDstRgb);
        GL.GetInteger(GetPName.BlendSrcAlpha, out blendSrcAlpha);
        GL.GetInteger(GetPName.BlendDstAlpha, out blendDstAlpha);
        GL.GetInteger(GetPName.BlendEquationRgb, out blendEquationRgb);
        GL.GetInteger(GetPName.BlendEquationAlpha, out blendEquationAlpha);

        depthTest = GL.IsEnabled(EnableCap.DepthTest);
        GL.GetBoolean(GetPName.DepthWritemask, out depthMask);
        cullFace = GL.IsEnabled(EnableCap.CullFace);

        scissorTest = GL.IsEnabled(EnableCap.ScissorTest);
        int[] box = ScissorBuffer;
        GL.GetInteger(GetPName.ScissorBox, box);
        scissorX = box[0];
        scissorY = box[1];
        scissorWidth = box[2];
        scissorHeight = box[3];
    }

    /// <summary>Captures the current state and stops the active shader program.</summary>
    public static UixGlStateGuard Capture(IRenderAPI render) => new(render);

    /// <summary>
    /// The captured depth write mask: lets a draw turn depth writes off for one pass (a shadow) and give the next pass the caller's
    /// state back before <see cref="Dispose"/> restores everything.
    /// </summary>
    public bool DepthWriteEnabled => depthMask;

    public void Dispose()
    {
        SetCap(EnableCap.Blend, blend);
        GL.BlendFuncSeparate(
            (BlendingFactorSrc)blendSrcRgb, (BlendingFactorDest)blendDstRgb,
            (BlendingFactorSrc)blendSrcAlpha, (BlendingFactorDest)blendDstAlpha);
        GL.BlendEquationSeparate((BlendEquationMode)blendEquationRgb, (BlendEquationMode)blendEquationAlpha);

        SetCap(EnableCap.DepthTest, depthTest);
        GL.DepthMask(depthMask);
        SetCap(EnableCap.CullFace, cullFace);

        SetCap(EnableCap.ScissorTest, scissorTest);
        GL.Scissor(scissorX, scissorY, scissorWidth, scissorHeight);

        previousShader?.Use();
    }

    private static void SetCap(EnableCap cap, bool enabled)
    {
        if (enabled)
        {
            GL.Enable(cap);
        }
        else
        {
            GL.Disable(cap);
        }
    }
}
