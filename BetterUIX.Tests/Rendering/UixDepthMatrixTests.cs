using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Tests.Theme;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// <see cref="UixDepthMatrix"/>: a shape and vanilla's text at the same z must get bit-identical depths when both evaluate
/// <c>projection * modelView * vertex</c> alike: either order of multiplication, with or without fused multiply-add, but always the same
/// mode on both sides. One side fused and the other separate is not covered (it can differ by one depth step).
/// The vanilla side is rebuilt with the game's own matrix classes, in the call order of
/// <c>ClientMain.Render2DTexture</c> / <c>MainMenuRenderAPI.Render2DTexture</c> (1.22.7).
/// </summary>
public class UixDepthMatrixTests
{
    /// <summary>The model-view z of the game's ortho mode (<c>ClientMain.OrthoMode</c>) and of the menu (-20000 + 151).</summary>
    private const double OrthoBase = -19849.0;

    private static readonly float[] Depths =
    {
        10f, 25f, 30f, UixZ.ModalScrim, UixZ.Base - 1f, UixZ.Base, UixZ.Base + 0.5f, UixZ.Base + 1f, UixZ.Discovery, 60f, 80f, UixZ.CinematicFade,
        UixZ.CinematicLetterbox, UixZ.TitleCard, UixZ.ErrorToast, UixZ.Tag(UixZ.Base), UixZ.Popup(UixZ.Base), UixZ.Popup(UixZ.Base) + 1f,
        310f, 350f, UixZ.TopHudTooltip, UixZ.TopHudTooltipInner, 2000f, 50.1f, 0.3f,
    };

    /// <summary>Every depth, on the plain ortho base, on dialogs moved forward (<c>GuiManager</c> adds each ZSize), also by a fraction.</summary>
    public static IEnumerable<object[]> Cases() =>
        from offset in new[] { 0f, 150f, 450f, 0.1f, 300.7f }
        from z in Depths
        select new object[] { offset, z };

    public static IEnumerable<object[]> DepthCases() => Depths.Select(z => new object[] { z });

    // ---------- Equal depth ----------

    [Theory]
    [MemberData(nameof(Cases))]
    public void InGame_ShapeDepth_IsBitEqualToVanillaTexture(float dialogOffset, float z)
    {
        StackMatrix4 stack = GameStack(dialogOffset);
        var shape = new float[16];
        UixDepthMatrix.TranslateZ(stack.Top, z, shape);

        stack.Push();
        stack.Translate(123.4f, 567.8f, z);
        stack.Scale(210f, 34f, 0.0);
        stack.Scale(0.5, 0.5, 0.0);
        stack.Translate(1.0, 1.0, 0.0);
        float[] text = ToFloat(stack.Top);

        AssertSameDepth(GameProjection(), text, shape);
    }

    [Theory]
    [MemberData(nameof(DepthCases))]
    public void MainMenu_ShapeDepth_IsBitEqualToVanillaTexture(float z)
    {
        var shape = new float[16];
        UixDepthMatrix.TranslateZ(GameStack(0f).Top, z, shape);

        float[] text = Mat4f.Create();
        Mat4f.Translate(text, text, Vec3Utilsf.FromValues(123.4f, 567.8f, z - 20000f + 151f));
        Mat4f.Scale(text, text, Vec3Utilsf.FromValues(210f, 34f, 0f));
        Mat4f.Scale(text, text, Vec3Utilsf.FromValues(0.5f, 0.5f, 0f));
        Mat4f.Translate(text, text, Vec3Utilsf.FromValues(1f, 1f, 0f));

        float[] projection = Mat4f.Create();
        Mat4f.Ortho(projection, 0f, 1920f, 1080f, 0f, 0f, 20001f);
        AssertSameDepth(projection, text, shape);
    }

    /// <summary>
    /// Why z is not in the vertex: with the in-game projection, multiplying the matrices first (separate multiply and add) puts vanilla's
    /// text behind the panel at the base z (LEQUAL can reject it); evaluated right to left the depths agree.
    /// </summary>
    [Fact]
    public void ZInTheVertex_PutsTextBehindThePanel_WhenMatricesAreMultipliedFirst()
    {
        float[] projection = GameProjection();
        float[] panel = ToFloat(GameStack(0f).Top);
        var text = new float[16];
        UixDepthMatrix.TranslateZ(GameStack(0f).Top, UixZ.Base, text);

        float panelFirst = ClipZ(projection, panel, 700f, 400f, UixZ.Base, matricesFirst: true, fma: false);
        float textFirst = ClipZ(projection, text, 1f, 1f, 0f, matricesFirst: true, fma: false);
        Assert.True(textFirst > panelFirst, $"text {textFirst:R} should be behind panel {panelFirst:R}");

        Assert.Equal(
            ClipZ(projection, panel, 700f, 400f, UixZ.Base, matricesFirst: false, fma: false),
            ClipZ(projection, text, 1f, 1f, 0f, matricesFirst: false, fma: false));
    }

    // ---------- The matrix ----------

    [Fact]
    public void GeneralMatrix_IsTranslatedAlongItsOwnZAxis_AndNotModified()
    {
        double[] matrix = Mat4d.Create();
        Mat4d.Translate(matrix, matrix, 10.25, -20.5, 30.75);
        Mat4d.Rotate(matrix, matrix, 0.7, new[] { 0.3, 0.9, 0.2 });
        Mat4d.Scale(matrix, matrix, new[] { 1.5, 2.5, 3.5 });
        double[] before = (double[])matrix.Clone();
        float[] expected = ToFloat(Mat4d.Translate(Mat4d.Create(), matrix, 0.0, 0.0, 50.5));

        var result = new float[16];
        UixDepthMatrix.TranslateZ(matrix, 50.5f, result);

        Assert.Equal(expected, result);
        Assert.Equal(before, matrix);
        Assert.NotEqual((float)before[12], result[12]);
    }

    [Fact]
    public void TranslateZ_OverwritesAReusedBuffer()
    {
        float[] reused = Enumerable.Repeat(7f, 16).ToArray();
        var fresh = new float[16];
        UixDepthMatrix.TranslateZ(GameStack(0f).Top, 50f, reused);
        UixDepthMatrix.TranslateZ(GameStack(0f).Top, 50f, fresh);
        Assert.Equal(fresh, reused);
        Assert.Equal(-19799f, fresh[14]);
    }

    [Fact]
    public void TranslateZ_RejectsShortArrays()
    {
        Assert.Throws<ArgumentException>(() => UixDepthMatrix.TranslateZ(new double[15], 1f, new float[16]));
        Assert.Throws<ArgumentException>(() => UixDepthMatrix.TranslateZ(new double[16], 1f, new float[15]));
    }

    // ---------- The shader ----------

    [Fact]
    public void VertexShader_HasNoDepthInput_AndUsesVertexZZero()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "shaders", "uixshape.vsh");
        string code = Regex.Replace(File.ReadAllText(path), "//[^\n]*", "");
        Assert.DoesNotContain("zDepth", code);
        Assert.Matches(@"gl_Position\s*=\s*projectionMatrix\s*\*\s*modelViewMatrix\s*\*\s*vec4\(p, 0\.0, 1\.0\);", code);
    }

    // ---------- Helpers ----------

    private static StackMatrix4 GameStack(float dialogOffset)
    {
        var stack = new StackMatrix4(4);
        stack.PushIdentity();
        stack.Translate(0.0, 0.0, OrthoBase);
        stack.Translate(0.0, 0.0, dialogOffset);
        return stack;
    }

    private static float[] GameProjection()
        => ToFloat(Mat4d.Ortho(Mat4d.Create(), 0.0, 1920.0, 1080.0, 0.0, 0.4000000059604645, 20001.0));

    private static float[] ToFloat(double[] matrix) => Array.ConvertAll(matrix, v => (float)v);

    private static void AssertSameDepth(float[] projection, float[] text, float[] shape)
    {
        Assert.Equal(BitConverter.SingleToInt32Bits(text[14]), BitConverter.SingleToInt32Bits(shape[14]));
        foreach (bool matricesFirst in new[] { true, false })
        {
            foreach (bool fma in new[] { true, false })
            {
                // Vanilla's quad spans -1..1, a shape's vertices are render pixels.
                float textDepth = ClipZ(projection, text, 1f, -1f, 0f, matricesFirst, fma);
                float shapeDepth = ClipZ(projection, shape, 700.5f, 400f, 0f, matricesFirst, fma);
                Assert.True(BitConverter.SingleToInt32Bits(textDepth) == BitConverter.SingleToInt32Bits(shapeDepth),
                    $"matricesFirst {matricesFirst}, fma {fma}: text {textDepth:R}, shape {shapeDepth:R}");
            }
        }
    }

    /// <summary>Clip-space z of a vertex (x, y, z, 1) in float32, as (P * M) * v or P * (M * v), with or without fused multiply-add.</summary>
    private static float ClipZ(float[] p, float[] m, float x, float y, float z, bool matricesFirst, bool fma)
    {
        float[] v = { x, y, z, 1f };
        float[] row = { p[2], p[6], p[10], p[14] };
        var right = new float[4];
        for (int i = 0; i < 4; i++)
        {
            right[i] = matricesFirst
                ? Dot(row, new[] { m[i * 4], m[i * 4 + 1], m[i * 4 + 2], m[i * 4 + 3] }, fma)
                : Dot(new[] { m[i], m[4 + i], m[8 + i], m[12 + i] }, v, fma);
        }
        return matricesFirst ? Dot(right, v, fma) : Dot(row, right, fma);
    }

    private static float Dot(float[] a, float[] b, bool fma)
    {
        float sum = a[0] * b[0];
        for (int i = 1; i < 4; i++)
        {
            sum = fma ? MathF.FusedMultiplyAdd(a[i], b[i], sum) : (float)((float)(a[i] * b[i]) + sum);
        }
        return sum;
    }
}
