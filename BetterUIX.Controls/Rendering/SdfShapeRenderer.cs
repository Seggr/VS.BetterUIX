using System;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Draws rounded (and/or chamfered) rectangles with gradient fill, optional vignette, border and soft shadow using the <c>uixshape</c>
/// SDF shader. Call <see cref="Draw"/> only from inside a GUI render callback
/// (e.g. <see cref="GuiElement.RenderInteractiveElements"/>), where the ortho matrices are current.
/// One instance is shared by all elements through <c>UixRuntime</c>.
/// </summary>
public sealed class SdfShapeRenderer : IDisposable
{
    /// <summary>Program name; the files are <c>shaders/uixshape.vsh</c> and <c>shaders/uixshape.fsh</c>.</summary>
    public const string ProgramName = "uixshape";

    private readonly ICoreClientAPI capi;
    private readonly string assetDomain;
    private IShaderProgram? program;
    private MeshRef? quad;
    private bool disposed;
    private bool loggedFallback;

    public SdfShapeRenderer(ICoreClientAPI capi, string assetDomain)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        this.assetDomain = assetDomain ?? throw new ArgumentNullException(nameof(assetDomain));

        // Unit quad (0..1) with uv; the vertex shader stretches it over the shape's quad rect.
        quad = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(0f, 0f, 0f, 1f, 1f));

        capi.Event.ReloadShader += LoadShader;
        LoadShader();
    }

    /// <summary>True when the shader compiled and the quad mesh exists.</summary>
    public bool IsReady => !disposed && program is { Disposed: false, LoadError: false } && quad is not null;

    /// <summary>
    /// (Re)creates and compiles the program. Registered on <c>capi.Event.ReloadShader</c>: the game's
    /// shader registry disposes every registered program on reload, so a fresh one is built each time.
    /// </summary>
    public bool LoadShader()
    {
        if (disposed)
        {
            return true;
        }
        try
        {
            IShaderProgram prog = capi.Shader.NewShaderProgram();
            prog.VertexShader = capi.Shader.NewShader(EnumShaderType.VertexShader);
            prog.FragmentShader = capi.Shader.NewShader(EnumShaderType.FragmentShader);
            prog.AssetDomain = assetDomain;
            capi.Shader.RegisterFileShaderProgram(ProgramName, prog);
            bool ok = prog.Compile();
            program = prog;
            if (!ok)
            {
                capi.Logger.Error("[BetterUIX] Shader '{0}:{1}' failed to compile; falling back to flat rectangles.", assetDomain, ProgramName);
            }
            loggedFallback = false;
            return ok;
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX] Could not load shader '{0}:{1}': {2}", assetDomain, ProgramName, ex);
            program = null;
            return false;
        }
    }

    /// <summary>
    /// Draws one shape. Saves and restores the active shader and the GL state it touches.
    /// </summary>
    /// <param name="style">Geometry and paint, in render pixels.</param>
    /// <param name="z">Ortho depth, same convention as <c>Render2DTexture</c> (GUI elements use 50).</param>
    public void Draw(in UixShapeStyle style, float z = Core.UixZ.Base)
    {
        if (disposed || style.IsInvisible)
        {
            return;
        }
        if (!IsReady)
        {
            DrawFallback(style, z);
            return;
        }

        IRenderAPI render = capi.Render;
        IShaderProgram prog = program!;
        UixRect quadRect = style.ComputeQuad();
        UixCornerRadii radii = style.Radii.ClampTo(style.Rect.Width, style.Rect.Height);
        UixCornerCuts cuts = style.Cuts.ClampTo(style.Rect.Width, style.Rect.Height);
        (float gx, float gy) = UixShapeStyle.GradientDirection(style.GradientAngleDegrees);
        float opacity = Math.Clamp(style.Opacity, 0f, 1f);

        using UixGlStateGuard guard = UixGlStateGuard.Capture(render);
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        prog.Use();
        try
        {
            prog.UniformMatrix("projectionMatrix", render.CurrentProjectionMatrix);
            prog.UniformMatrix("modelViewMatrix", render.CurrentModelviewMatrix);
            prog.Uniform("quadRect", quadRect.X, quadRect.Y, quadRect.Width, quadRect.Height);
            prog.Uniform("zDepth", z);
            prog.Uniform("shapeRect", style.Rect.X, style.Rect.Y, style.Rect.Width, style.Rect.Height);
            prog.Uniform("cornerRadii", radii.TopLeft, radii.TopRight, radii.BottomRight, radii.BottomLeft);
            prog.Uniform("cornerCuts", cuts.TopLeft, cuts.TopRight, cuts.BottomRight, cuts.BottomLeft);
            SetColor(prog, "fillFrom", style.FillFrom);
            SetColor(prog, "fillTo", style.FillTo);
            prog.Uniform("gradientDir", gx, gy);
            // Uniforms keep their last value per program, so the defaults (no vignette) are sent every draw.
            SetColor(prog, "vignetteColor", style.VignetteColor);
            prog.Uniform("vignetteRange", Math.Clamp(style.VignetteRange, 0f, 1f));
            SetColor(prog, "borderColor", style.BorderColor);
            prog.Uniform("borderWidth", Math.Max(0f, style.BorderWidth));
            SetColor(prog, "shadowColor", style.ShadowColor);
            prog.Uniform("shadowOffset", style.ShadowOffsetX, style.ShadowOffsetY);
            prog.Uniform("shadowBlur", Math.Max(0f, style.ShadowBlur));
            prog.Uniform("opacity", opacity);
            render.RenderMesh(quad);
        }
        finally
        {
            prog.Stop();
        }
    }

    private static void SetColor(IShaderProgram prog, string name, UixColor c)
        => prog.Uniform(name, c.R, c.G, c.B, c.A);

    /// <summary>Flat, square-cornered fallback used when the shader is unavailable.</summary>
    private void DrawFallback(in UixShapeStyle style, float z)
    {
        if (!loggedFallback)
        {
            capi.Logger.Warning("[BetterUIX] SDF shader not ready; drawing flat fallback rectangles.");
            loggedFallback = true;
        }
        UixColor fill = UixColor.Lerp(style.FillFrom, style.FillTo, 0.5f).MultiplyAlpha(style.Opacity);
        if (fill.A <= 0f && style.BorderWidth > 0f)
        {
            fill = style.BorderColor.MultiplyAlpha(style.Opacity * 0.5f);
        }
        if (fill.A <= 0f)
        {
            return;
        }
        // RenderRectangle decodes the int as ARGB (ColorUtil.ToRGBAVec4f).
        int argb = ColorUtil.ToRgba((int)(fill.A * 255f), (int)(fill.R * 255f), (int)(fill.G * 255f), (int)(fill.B * 255f));
        UixRect r = style.Rect;
        capi.Render.RenderRectangle(r.X, r.Y, z, r.Width, r.Height, argb);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        capi.Event.ReloadShader -= LoadShader;
        quad?.Dispose();
        quad = null;
        if (program is { Disposed: false })
        {
            program.Dispose();
        }
        program = null;
    }
}
