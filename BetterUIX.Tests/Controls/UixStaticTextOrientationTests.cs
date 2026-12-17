using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixStaticText.Orientation"/>: horizontal alignment of the text in its box, default <see cref="EnumTextOrientation.Left"/>,
/// passed to the painter. <see cref="CairoFont"/> cannot be instantiated in the test host (its type initializer loads native libcairo-2), so
/// the constructor cannot run: the checks use uninitialised instances (no font: the setter must cope with a null
/// <see cref="GuiElementTextBase.Font"/>; Left is the enum's zero value, so the compiler may elide the field initialiser) and the IL of
/// <see cref="UixStaticText.RenderInteractiveElements"/>.
/// </summary>
[Collection(GlobalStateCollection.Name)] // vanilla GUI element types (kept with the other text element tests)
public class UixStaticTextOrientationTests
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static UixStaticText Uninitialised() => (UixStaticText)RuntimeHelpers.GetUninitializedObject(typeof(UixStaticText));

    private static FieldInfo OrientationField()
    {
        FieldInfo? field = typeof(UixStaticText).GetField("orientation", Instance | BindingFlags.DeclaredOnly);
        Assert.NotNull(field);
        Assert.Equal(typeof(EnumTextOrientation), field!.FieldType);
        return field;
    }

    [Fact]
    public void Property_IsPublicReadWrite_OfVanillaEnum()
    {
        PropertyInfo? p = typeof(UixStaticText).GetProperty(nameof(UixStaticText.Orientation), BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(p);
        Assert.Equal(typeof(EnumTextOrientation), p!.PropertyType);
        Assert.True(p.CanRead);
        Assert.True(p.CanWrite);
        Assert.True(p.SetMethod!.IsPublic);
    }

    [Fact]
    public void Default_IsLeft()
    {
        // Left is the enum's zero value, so even an instance whose initialisers did not run starts left-aligned.
        Assert.Equal(0, (int)EnumTextOrientation.Left);
        Assert.Equal(EnumTextOrientation.Left, Uninitialised().Orientation);
    }

    [Theory]
    [InlineData(EnumTextOrientation.Left)]
    [InlineData(EnumTextOrientation.Center)]
    [InlineData(EnumTextOrientation.Right)]
    [InlineData(EnumTextOrientation.Justify)]
    public void Set_WithoutFont_StoresTheValue(EnumTextOrientation value)
    {
        UixStaticText text = Uninitialised();
        Assert.Null(text.Font);
        text.Orientation = value;
        Assert.Equal(value, text.Orientation);
        Assert.Equal(value, (EnumTextOrientation)OrientationField().GetValue(text)!);
        Assert.Null(text.Font);
    }

    [Fact]
    public void Set_Twice_LastWins()
    {
        UixStaticText text = Uninitialised();
        text.Orientation = EnumTextOrientation.Right;
        text.Orientation = EnumTextOrientation.Center;
        Assert.Equal(EnumTextOrientation.Center, text.Orientation);
    }

    [Fact]
    public void Render_PassesTheOrientationField_ToThePainter()
    {
        // RenderInteractiveElements loads the orientation field (no longer a hard-coded EnumTextOrientation.Left).
        MethodInfo render = typeof(UixStaticText).GetMethod(nameof(UixStaticText.RenderInteractiveElements),
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)!;
        Assert.NotNull(render);
        Assert.Contains(FieldTokens(render, 0x7B), f => f == OrientationField()); // ldfld
    }

    /// <summary>Fields referenced by one-byte opcode <paramref name="opcode"/> (ldfld 0x7B, stfld 0x7D) in <paramref name="method"/>'s IL.</summary>
    private static FieldInfo[] FieldTokens(MethodBase method, byte opcode)
    {
        byte[] il = method.GetMethodBody()!.GetILAsByteArray()!;
        var found = new System.Collections.Generic.List<FieldInfo>();
        for (int i = 0; i + 4 < il.Length; i++)
        {
            if (il[i] != opcode)
            {
                continue;
            }
            int token = BitConverter.ToInt32(il, i + 1);
            if ((token >> 24) is not (0x04 or 0x0A))
            {
                continue; // FieldDef, MemberRef only
            }
            try
            {
                if (method.Module.ResolveField(token) is { } f)
                {
                    found.Add(f);
                }
            }
            catch (Exception)
            {
                // A false positive offset: not a field token.
            }
        }
        return found.Distinct().ToArray();
    }
}
