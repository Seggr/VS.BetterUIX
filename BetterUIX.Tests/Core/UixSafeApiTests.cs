using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixSafeApi"/>: guarded pointer-button reads for input APIs that throw from <c>MouseButton</c> (vanilla's main-menu
/// <c>MainMenuInputAPI</c> throws <see cref="NotImplementedException"/>, which crashed the Worlds and Settings screens). The class is static,
/// so every test resets it and the class runs in the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSafeApiTests : IDisposable
{
    public UixSafeApiTests() => UixSafeApi.Reset();

    public void Dispose() => UixSafeApi.Reset();

    // ---- fakes -------------------------------------------------------------------------------------------------------------------

    /// <summary>A fake <see cref="IInputAPI"/>: <c>MouseButton</c> returns <see cref="State"/> or throws <see cref="Throw"/>; counts reads.</summary>
    public class FakeInput : DispatchProxy
    {
        public MouseButtonState State = new();
        public Exception? Throw;
        public int MouseButtonReads;

        public static (IInputAPI Api, FakeInput Fake) Create()
        {
            IInputAPI api = Create<IInputAPI, FakeInput>();
            return (api, (FakeInput)(object)api);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_MouseButton")
            {
                MouseButtonReads++;
                if (Throw is not null)
                {
                    throw Throw;
                }
                return State;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A second fake input type (DispatchProxy generates one type per proxy class), to prove per-type bookkeeping.</summary>
    public class OtherFakeInput : FakeInput
    {
        public static new (IInputAPI Api, OtherFakeInput Fake) Create()
        {
            IInputAPI api = Create<IInputAPI, OtherFakeInput>();
            return (api, (OtherFakeInput)(object)api);
        }
    }

    /// <summary>A fake <see cref="ICoreClientAPI"/> whose <c>Input</c> is <see cref="Input"/>.</summary>
    public class FakeApi : DispatchProxy
    {
        public IInputAPI? Input;

        public static ICoreClientAPI Create(IInputAPI? input)
        {
            ICoreClientAPI api = Create<ICoreClientAPI, FakeApi>();
            ((FakeApi)(object)api).Input = input;
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_Input")
            {
                return Input;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    // ---- null inputs ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void NullApi_IsNotPressed()
    {
        Assert.False(UixSafeApi.IsLeftMouseDown(null));
        Assert.False(UixSafeApi.IsMouseButtonDown((ICoreClientAPI?)null, EnumMouseButton.Right));
    }

    [Fact]
    public void NullInput_IsNotPressed()
    {
        Assert.False(UixSafeApi.IsMouseButtonDown((IInputAPI?)null, EnumMouseButton.Left));
        Assert.False(UixSafeApi.IsLeftMouseDown(FakeApi.Create(null)));
    }

    // ---- normal API passes through ---------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(EnumMouseButton.Left)]
    [InlineData(EnumMouseButton.Middle)]
    [InlineData(EnumMouseButton.Right)]
    public void WorkingInput_MirrorsMouseButtonState(EnumMouseButton button)
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        Assert.False(UixSafeApi.IsMouseButtonDown(input, button));

        fake.State.Left = button == EnumMouseButton.Left;
        fake.State.Middle = button == EnumMouseButton.Middle;
        fake.State.Right = button == EnumMouseButton.Right;

        Assert.True(UixSafeApi.IsMouseButtonDown(input, button));
        foreach (EnumMouseButton other in new[] { EnumMouseButton.Left, EnumMouseButton.Middle, EnumMouseButton.Right })
        {
            if (other != button)
            {
                Assert.False(UixSafeApi.IsMouseButtonDown(input, other));
            }
        }
        Assert.False(UixSafeApi.IsKnownUnsupported(input.GetType()));
    }

    [Fact]
    public void WorkingInput_IsReadEveryCall()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left);
        UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left);
        Assert.Equal(2, fake.MouseButtonReads);
    }

    [Fact]
    public void IsLeftMouseDown_ReadsTheApisInput()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        ICoreClientAPI api = FakeApi.Create(input);
        Assert.False(UixSafeApi.IsLeftMouseDown(api));

        fake.State.Left = true;
        Assert.True(UixSafeApi.IsLeftMouseDown(api));
        Assert.True(UixSafeApi.IsMouseButtonDown(api, EnumMouseButton.Left));
        Assert.False(UixSafeApi.IsMouseButtonDown(api, EnumMouseButton.Right));
    }

    [Theory]
    [InlineData(EnumMouseButton.Button4)]
    [InlineData(EnumMouseButton.Button8)]
    [InlineData(EnumMouseButton.Wheel)]
    [InlineData(EnumMouseButton.None)]
    public void UntrackedButtons_AreNeverPressed(EnumMouseButton button)
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.State.Left = fake.State.Middle = fake.State.Right = true;
        Assert.False(UixSafeApi.IsMouseButtonDown(input, button));
    }

    [Fact]
    public void Read_NullState_IsFalse()
    {
        Assert.False(UixSafeApi.Read(null, EnumMouseButton.Left));
        Assert.True(UixSafeApi.Read(new MouseButtonState { Left = true }, EnumMouseButton.Left));
    }

    // ---- throwing API -> safe default, read once ----------------------------------------------------------------------------------

    public static TheoryData<Exception> UnsupportedExceptions() => new()
    {
        new NotImplementedException(),
        new NotSupportedException(),
    };

    [Theory]
    [MemberData(nameof(UnsupportedExceptions))]
    public void ThrowingGetter_ReturnsFalse_MarksTypeUnsupported_AndIsNeverReadAgain(Exception thrown)
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.Throw = thrown;

        Assert.False(UixSafeApi.IsLeftMouseDown(FakeApi.Create(input)));
        Assert.True(UixSafeApi.IsKnownUnsupported(input.GetType()));
        Assert.Equal(1, fake.MouseButtonReads);

        // Even once the getter would work, the type stays unsupported (no retry): still false, getter not called again.
        fake.Throw = null;
        fake.State.Left = true;
        Assert.False(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.False(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Right));
        Assert.Equal(1, fake.MouseButtonReads);
    }

    [Fact]
    public void UnsupportedType_AppliesToEveryInstanceOfThatType()
    {
        (IInputAPI first, FakeInput firstFake) = FakeInput.Create();
        (IInputAPI second, FakeInput secondFake) = FakeInput.Create();
        Assert.Equal(first.GetType(), second.GetType());
        firstFake.Throw = new NotImplementedException();
        secondFake.State.Left = true;

        Assert.False(UixSafeApi.IsLeftMouseDown(FakeApi.Create(first)));
        Assert.False(UixSafeApi.IsMouseButtonDown(second, EnumMouseButton.Left));
        Assert.Equal(0, secondFake.MouseButtonReads);
    }

    [Fact]
    public void UnsupportedType_DoesNotAffectOtherTypes()
    {
        (IInputAPI broken, FakeInput brokenFake) = FakeInput.Create();
        (IInputAPI working, OtherFakeInput workingFake) = OtherFakeInput.Create();
        Assert.NotEqual(broken.GetType(), working.GetType());
        brokenFake.Throw = new NotImplementedException();
        workingFake.State.Left = true;

        Assert.False(UixSafeApi.IsMouseButtonDown(broken, EnumMouseButton.Left));
        Assert.True(UixSafeApi.IsMouseButtonDown(working, EnumMouseButton.Left));
        Assert.False(UixSafeApi.IsKnownUnsupported(working.GetType()));
    }

    [Fact]
    public void OtherExceptionTypes_Propagate()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.Throw = new InvalidOperationException("boom");

        Assert.Throws<InvalidOperationException>(() => UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.False(UixSafeApi.IsKnownUnsupported(input.GetType()));

        // Not marked: the next read tries the getter again.
        fake.Throw = null;
        fake.State.Left = true;
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(2, fake.MouseButtonReads);
    }

    [Fact]
    public void Reset_ForgetsUnsupportedTypes()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.Throw = new NotImplementedException();
        UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left);
        Assert.True(UixSafeApi.IsKnownUnsupported(input.GetType()));

        UixSafeApi.Reset();
        Assert.False(UixSafeApi.IsKnownUnsupported(input.GetType()));
        fake.Throw = null;
        fake.State.Left = true;
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
    }

    [Fact]
    public void IsKnownUnsupported_NullType_IsFalse() => Assert.False(UixSafeApi.IsKnownUnsupported(null!));

    // ---- registered sources ------------------------------------------------------------------------------------------------------

    [Fact]
    public void RegisteredSource_Wins_GetterNeverCalled_AndReceivesTheButton()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.Throw = new NotImplementedException();
        EnumMouseButton? asked = null;
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), b => { asked = b; return b == EnumMouseButton.Middle; });

        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Middle));
        Assert.Equal(EnumMouseButton.Middle, asked);
        Assert.False(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(EnumMouseButton.Left, asked);
        Assert.Equal(0, fake.MouseButtonReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(input.GetType()));
    }

    [Fact]
    public void RegisteredSource_WinsOverAnAlreadyUnsupportedType()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.Throw = new NotImplementedException();
        UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left);

        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => true);
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(1, fake.MouseButtonReads);
    }

    [Fact]
    public void ThrowingSource_IsNotPressed_AndNeverThrows()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.State.Left = true;
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => throw new InvalidOperationException("source broken"));

        Assert.False(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(0, fake.MouseButtonReads);
    }

    [Fact]
    public void Unregister_FallsBackToTheGetter()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.State.Left = true;
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => false);
        Assert.False(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));

        UixSafeApi.UnregisterMouseButtonSource(input.GetType());
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(1, fake.MouseButtonReads);
    }

    [Fact]
    public void Unregister_UnknownOrNullType_IsANoOp()
    {
        UixSafeApi.UnregisterMouseButtonSource(typeof(string));
        UixSafeApi.UnregisterMouseButtonSource(null!);
    }

    [Fact]
    public void RegisterTwice_LastWins()
    {
        (IInputAPI input, _) = FakeInput.Create();
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => false);
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => true);
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
    }

    [Fact]
    public void Source_IsPerExactType()
    {
        (IInputAPI input, OtherFakeInput fake) = OtherFakeInput.Create();
        fake.State.Left = true;
        Type otherType = FakeInput.Create().Api.GetType();
        Assert.NotEqual(otherType, input.GetType());
        UixSafeApi.RegisterMouseButtonSource(otherType, _ => false);

        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
        Assert.Equal(1, fake.MouseButtonReads);
    }

    [Fact]
    public void Register_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixSafeApi.RegisterMouseButtonSource(null!, _ => true));
        Assert.Throws<ArgumentNullException>(() => UixSafeApi.RegisterMouseButtonSource(typeof(FakeInput), null!));
    }

    [Fact]
    public void Reset_ForgetsSources()
    {
        (IInputAPI input, FakeInput fake) = FakeInput.Create();
        fake.State.Left = true;
        UixSafeApi.RegisterMouseButtonSource(input.GetType(), _ => false);
        UixSafeApi.Reset();
        Assert.True(UixSafeApi.IsMouseButtonDown(input, EnumMouseButton.Left));
    }

    // ---- render matrix wrappers (GlScale / GlRotate / GlLoadMatrix / GlMatrixModeModelView) ----------------------------------------

    /// <summary>A fake <see cref="IRenderAPI"/>: records every call (name + args); throws <see cref="Throw"/> from the members in <see cref="ThrowFrom"/>.</summary>
    public class FakeRender : DispatchProxy
    {
        public readonly List<(string Name, object?[] Args)> Calls = new();
        public readonly HashSet<string> ThrowFrom = new();
        public Exception? Throw;

        public static (IRenderAPI Api, FakeRender Fake) Create()
        {
            IRenderAPI api = Create<IRenderAPI, FakeRender>();
            return (api, (FakeRender)(object)api);
        }

        public int CountOf(string name) => Calls.FindAll(c => c.Name == name).Count;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            string name = targetMethod?.Name ?? "";
            Calls.Add((name, args ?? Array.Empty<object?>()));
            if (Throw is not null && ThrowFrom.Contains(name))
            {
                throw Throw;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A second fake render type, to prove the per-type bookkeeping.</summary>
    public class OtherFakeRender : FakeRender
    {
        public static new (IRenderAPI Api, OtherFakeRender Fake) Create()
        {
            IRenderAPI api = Create<IRenderAPI, OtherFakeRender>();
            return (api, (OtherFakeRender)(object)api);
        }
    }

    private static readonly string[] RenderMemberNames =
    {
        nameof(IRenderAPI.GlScale),
        nameof(IRenderAPI.GlRotate),
        nameof(IRenderAPI.GlLoadMatrix),
        nameof(IRenderAPI.GlMatrixModeModelView),
    };

    public static TheoryData<string> RenderMembers()
    {
        TheoryData<string> data = new();
        foreach (string member in RenderMemberNames)
        {
            data.Add(member);
        }
        return data;
    }

    public static TheoryData<string, Exception> RenderMembersAndUnsupportedExceptions()
    {
        TheoryData<string, Exception> data = new();
        foreach (string member in RenderMemberNames)
        {
            data.Add(member, new NotImplementedException());
            data.Add(member, new NotSupportedException());
        }
        return data;
    }

    private static readonly double[] Matrix = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

    /// <summary>Calls the <see cref="UixSafeApi"/> wrapper of <paramref name="member"/>.</summary>
    private static bool CallWrapper(string member, IRenderAPI? render) => member switch
    {
        nameof(IRenderAPI.GlScale) => UixSafeApi.GlScale(render, 2f, 3f, 4f),
        nameof(IRenderAPI.GlRotate) => UixSafeApi.GlRotate(render, 90f, 0f, 0f, 1f),
        nameof(IRenderAPI.GlLoadMatrix) => UixSafeApi.GlLoadMatrix(render, Matrix),
        nameof(IRenderAPI.GlMatrixModeModelView) => UixSafeApi.GlMatrixModeModelView(render),
        _ => throw new ArgumentOutOfRangeException(nameof(member)),
    };

    [Theory]
    [MemberData(nameof(RenderMembers))]
    public void RenderWrapper_NullRender_IsSkipped(string member) => Assert.False(CallWrapper(member, null));

    [Theory]
    [MemberData(nameof(RenderMembers))]
    public void RenderWrapper_WorkingRender_PassesThrough_EveryCall(string member)
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();

        Assert.True(CallWrapper(member, render));
        Assert.True(CallWrapper(member, render));
        Assert.Equal(2, fake.CountOf(member));
        Assert.Equal(2, fake.Calls.Count);
        Assert.False(UixSafeApi.IsKnownUnsupported(render.GetType(), member));
    }

    [Fact]
    public void RenderWrappers_ForwardTheirArguments()
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();

        UixSafeApi.GlScale(render, 2f, 3f, 4f);
        UixSafeApi.GlRotate(render, 90f, 0f, 0f, 1f);
        UixSafeApi.GlLoadMatrix(render, Matrix);
        UixSafeApi.GlMatrixModeModelView(render);

        Assert.Equal(4, fake.Calls.Count);
        Assert.Equal(nameof(IRenderAPI.GlScale), fake.Calls[0].Name);
        Assert.Equal(new object?[] { 2f, 3f, 4f }, fake.Calls[0].Args);
        Assert.Equal(nameof(IRenderAPI.GlRotate), fake.Calls[1].Name);
        Assert.Equal(new object?[] { 90f, 0f, 0f, 1f }, fake.Calls[1].Args);
        Assert.Equal(nameof(IRenderAPI.GlLoadMatrix), fake.Calls[2].Name);
        Assert.Same(Matrix, Assert.Single(fake.Calls[2].Args));
        Assert.Equal(nameof(IRenderAPI.GlMatrixModeModelView), fake.Calls[3].Name);
        Assert.Empty(fake.Calls[3].Args);
    }

    [Theory]
    [MemberData(nameof(RenderMembersAndUnsupportedExceptions))]
    public void RenderWrapper_ThrowingMember_ReturnsFalse_MarksUnsupported_AndIsNeverCalledAgain(string member, Exception thrown)
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();
        fake.ThrowFrom.Add(member);
        fake.Throw = thrown;

        Assert.False(CallWrapper(member, render));
        Assert.True(UixSafeApi.IsKnownUnsupported(render.GetType(), member));
        Assert.Equal(1, fake.CountOf(member));

        // No retry, even once the member would work.
        fake.Throw = null;
        Assert.False(CallWrapper(member, render));
        Assert.Equal(1, fake.CountOf(member));
    }

    [Fact]
    public void RenderWrapper_UnsupportedMember_DoesNotAffectOtherMembers()
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();
        fake.ThrowFrom.Add(nameof(IRenderAPI.GlScale));
        fake.Throw = new NotImplementedException();

        Assert.False(UixSafeApi.GlScale(render, 1f, 1f, 1f));
        Assert.True(UixSafeApi.GlRotate(render, 45f, 0f, 0f, 1f));
        Assert.True(UixSafeApi.GlLoadMatrix(render, Matrix));
        Assert.True(UixSafeApi.GlMatrixModeModelView(render));
        Assert.False(UixSafeApi.IsKnownUnsupported(render.GetType(), nameof(IRenderAPI.GlRotate)));
    }

    [Fact]
    public void RenderWrapper_UnsupportedMember_AppliesToEveryInstanceOfThatType_ButNotToOtherTypes()
    {
        (IRenderAPI first, FakeRender firstFake) = FakeRender.Create();
        (IRenderAPI second, FakeRender secondFake) = FakeRender.Create();
        (IRenderAPI other, OtherFakeRender otherFake) = OtherFakeRender.Create();
        Assert.Equal(first.GetType(), second.GetType());
        Assert.NotEqual(first.GetType(), other.GetType());
        firstFake.ThrowFrom.Add(nameof(IRenderAPI.GlScale));
        firstFake.Throw = new NotImplementedException();

        Assert.False(UixSafeApi.GlScale(first, 2f, 2f, 2f));
        Assert.False(UixSafeApi.GlScale(second, 2f, 2f, 2f));
        Assert.Equal(0, secondFake.CountOf(nameof(IRenderAPI.GlScale)));

        Assert.True(UixSafeApi.GlScale(other, 2f, 2f, 2f));
        Assert.Equal(1, otherFake.CountOf(nameof(IRenderAPI.GlScale)));
        Assert.False(UixSafeApi.IsKnownUnsupported(other.GetType(), nameof(IRenderAPI.GlScale)));
    }

    [Theory]
    [MemberData(nameof(RenderMembers))]
    public void RenderWrapper_OtherExceptionTypes_Propagate_AndAreNotMarked(string member)
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();
        fake.ThrowFrom.Add(member);
        fake.Throw = new InvalidOperationException("boom");

        Assert.Throws<InvalidOperationException>(() => CallWrapper(member, render));
        Assert.False(UixSafeApi.IsKnownUnsupported(render.GetType(), member));

        fake.Throw = null;
        Assert.True(CallWrapper(member, render));
        Assert.Equal(2, fake.CountOf(member));
    }

    [Fact]
    public void RenderWrapper_UnsupportedRender_DoesNotMarkTheTypeForInput()
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();
        fake.ThrowFrom.Add(nameof(IRenderAPI.GlScale));
        fake.Throw = new NotImplementedException();
        UixSafeApi.GlScale(render, 1f, 1f, 1f);

        Assert.False(UixSafeApi.IsKnownUnsupported(render.GetType()));
    }

    [Fact]
    public void Reset_ForgetsUnsupportedRenderMembers()
    {
        (IRenderAPI render, FakeRender fake) = FakeRender.Create();
        fake.ThrowFrom.Add(nameof(IRenderAPI.GlRotate));
        fake.Throw = new NotImplementedException();
        UixSafeApi.GlRotate(render, 10f, 0f, 0f, 1f);
        Assert.True(UixSafeApi.IsKnownUnsupported(render.GetType(), nameof(IRenderAPI.GlRotate)));

        UixSafeApi.Reset();
        Assert.False(UixSafeApi.IsKnownUnsupported(render.GetType(), nameof(IRenderAPI.GlRotate)));
        fake.Throw = null;
        Assert.True(UixSafeApi.GlRotate(render, 10f, 0f, 0f, 1f));
        Assert.Equal(2, fake.CountOf(nameof(IRenderAPI.GlRotate)));
    }

    [Fact]
    public void IsKnownUnsupported_RenderMember_NullArguments_AreFalse()
    {
        Assert.False(UixSafeApi.IsKnownUnsupported(null!, nameof(IRenderAPI.GlScale)));
        Assert.False(UixSafeApi.IsKnownUnsupported(typeof(FakeRender), null!));
    }

    // ---- OpenedGuis --------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A fake <see cref="ICoreClientAPI"/>: <c>OpenedGuis</c> returns <see cref="Guis"/> or throws <see cref="Throw"/>; counts reads.
    /// <c>Gui</c> is a <see cref="FakeGuiApi"/> (null when <see cref="NullGui"/>) whose <c>LoadedGuis</c> returns <see cref="Loaded"/>
    /// or throws <see cref="LoadedThrow"/>; counts those reads in <see cref="LoadedGuisReads"/>.
    /// </summary>
    public class FakeGuisApi : DispatchProxy
    {
        public IEnumerable<object>? Guis;
        public Exception? Throw;
        public int OpenedGuisReads;

        public bool NullGui;
        public List<GuiDialog>? Loaded;
        public Exception? LoadedThrow;
        public int LoadedGuisReads;
        private IGuiAPI? gui;

        public static (ICoreClientAPI Api, FakeGuisApi Fake) Create()
        {
            ICoreClientAPI api = Create<ICoreClientAPI, FakeGuisApi>();
            return (api, (FakeGuisApi)(object)api);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_OpenedGuis")
            {
                OpenedGuisReads++;
                if (Throw is not null)
                {
                    throw Throw;
                }
                return Guis;
            }
            if (targetMethod?.Name == "get_Gui")
            {
                return NullGui ? null : gui ??= FakeGuiApi.Create(this);
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A fake <see cref="IGuiAPI"/> whose <c>LoadedGuis</c> reads from (and is counted on) its owning <see cref="FakeGuisApi"/>.</summary>
    public class FakeGuiApi : DispatchProxy
    {
        private FakeGuisApi owner = null!;

        public static IGuiAPI Create(FakeGuisApi owner)
        {
            IGuiAPI gui = Create<IGuiAPI, FakeGuiApi>();
            ((FakeGuiApi)(object)gui).owner = owner;
            return gui;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_LoadedGuis")
            {
                owner.LoadedGuisReads++;
                if (owner.LoadedThrow is not null)
                {
                    throw owner.LoadedThrow;
                }
                return owner.Loaded;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A second fake client API type, to prove the per-type bookkeeping.</summary>
    public class OtherFakeGuisApi : FakeGuisApi
    {
        public static new (ICoreClientAPI Api, OtherFakeGuisApi Fake) Create()
        {
            ICoreClientAPI api = Create<ICoreClientAPI, OtherFakeGuisApi>();
            return (api, (OtherFakeGuisApi)(object)api);
        }
    }

    private sealed class TestDialog : GuiDialog
    {
        public TestDialog() : base(null!)
        {
        }

        public override string? ToggleKeyCombinationCode => null;
    }

    private sealed class TestHud : HudElement
    {
        public TestHud() : base(null!)
        {
        }
    }

    /// <summary>A dialog instance without running GuiDialog's constructor (it needs a live client API).</summary>
    private static T NewGui<T>() where T : GuiDialog => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private const string OpenedGuisMember = nameof(ICoreClientAPI.OpenedGuis);

    [Fact]
    public void OpenedGuis_NullApi_IsEmpty() => Assert.Empty(UixSafeApi.OpenedGuis(null));

    [Fact]
    public void OpenedGuis_NullList_IsEmpty_AndNotMarked()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Guis = null;

        Assert.Empty(UixSafeApi.OpenedGuis(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        Assert.Empty(UixSafeApi.OpenedGuis(api));
        Assert.Equal(2, fake.OpenedGuisReads);
    }

    [Fact]
    public void OpenedGuis_ReturnsOnlyGuiDialogs_InOrder()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        TestDialog first = NewGui<TestDialog>();
        TestHud hud = NewGui<TestHud>();
        TestDialog last = NewGui<TestDialog>();
        fake.Guis = new List<object> { "not a dialog", first, 42, hud, new object(), last };

        IReadOnlyList<GuiDialog> dialogs = UixSafeApi.OpenedGuis(api);

        Assert.Equal(3, dialogs.Count);
        Assert.Same(first, dialogs[0]);
        Assert.Same(hud, dialogs[1]);
        Assert.Same(last, dialogs[2]);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
    }

    [Fact]
    public void OpenedGuis_EmptyList_IsEmpty()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Guis = new List<object>();
        Assert.Empty(UixSafeApi.OpenedGuis(api));
    }

    [Fact]
    public void OpenedGuis_IsASnapshot()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        TestDialog dialog = NewGui<TestDialog>();
        var source = new List<object> { dialog };
        fake.Guis = source;

        IReadOnlyList<GuiDialog> dialogs = UixSafeApi.OpenedGuis(api);
        source.Add(NewGui<TestDialog>());
        source.Remove(dialog);

        Assert.Same(dialog, Assert.Single(dialogs));
    }

    [Fact]
    public void OpenedGuis_WorkingApi_IsReadEveryCall()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Guis = new List<object>();
        UixSafeApi.OpenedGuis(api);
        TestDialog dialog = NewGui<TestDialog>();
        fake.Guis = new List<object> { dialog };

        Assert.Same(dialog, Assert.Single(UixSafeApi.OpenedGuis(api)));
        Assert.Equal(2, fake.OpenedGuisReads);
    }

    [Theory]
    [MemberData(nameof(UnsupportedExceptions))]
    public void OpenedGuis_Throwing_IsEmpty_MarksTheType_AndIsNeverReadAgain(Exception thrown)
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Throw = thrown;

        Assert.Empty(UixSafeApi.OpenedGuis(api));
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        Assert.Equal(1, fake.OpenedGuisReads);

        // No retry, even once the member would work.
        fake.Throw = null;
        fake.Guis = new List<object> { NewGui<TestDialog>() };
        Assert.Empty(UixSafeApi.OpenedGuis(api));
        Assert.Equal(1, fake.OpenedGuisReads);
    }

    [Fact]
    public void OpenedGuis_Unsupported_AppliesToEveryInstanceOfThatType_ButNotToOtherTypes()
    {
        (ICoreClientAPI first, FakeGuisApi firstFake) = FakeGuisApi.Create();
        (ICoreClientAPI second, FakeGuisApi secondFake) = FakeGuisApi.Create();
        (ICoreClientAPI other, OtherFakeGuisApi otherFake) = OtherFakeGuisApi.Create();
        Assert.Equal(first.GetType(), second.GetType());
        Assert.NotEqual(first.GetType(), other.GetType());
        firstFake.Throw = new NotImplementedException();
        TestDialog dialog = NewGui<TestDialog>();
        secondFake.Guis = new List<object> { dialog };
        otherFake.Guis = new List<object> { dialog };

        Assert.Empty(UixSafeApi.OpenedGuis(first));
        Assert.Empty(UixSafeApi.OpenedGuis(second));
        Assert.Equal(0, secondFake.OpenedGuisReads);

        Assert.Same(dialog, Assert.Single(UixSafeApi.OpenedGuis(other)));
        Assert.False(UixSafeApi.IsKnownUnsupported(other.GetType(), OpenedGuisMember));
    }

    [Fact]
    public void OpenedGuis_OtherExceptionTypes_Propagate_AndAreNotMarked()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Throw = new InvalidOperationException("boom");

        Assert.Throws<InvalidOperationException>(() => UixSafeApi.OpenedGuis(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));

        fake.Throw = null;
        fake.Guis = new List<object>();
        Assert.Empty(UixSafeApi.OpenedGuis(api));
        Assert.Equal(2, fake.OpenedGuisReads);
    }

    [Fact]
    public void OpenedGuis_Unsupported_MarksOnlyThatMember()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Throw = new NotImplementedException();
        UixSafeApi.OpenedGuis(api);

        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType()));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), nameof(IRenderAPI.GlScale)));
    }

    [Fact]
    public void Reset_ForgetsUnsupportedOpenedGuis()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Throw = new NotImplementedException();
        UixSafeApi.OpenedGuis(api);
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));

        UixSafeApi.Reset();
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        fake.Throw = null;
        TestDialog dialog = NewGui<TestDialog>();
        fake.Guis = new List<object> { dialog };
        Assert.Same(dialog, Assert.Single(UixSafeApi.OpenedGuis(api)));
        Assert.Equal(2, fake.OpenedGuisReads);
    }

    // ---- LoadedGuis --------------------------------------------------------------------------------------------------------------

    private const string LoadedGuisMember = nameof(IGuiAPI.LoadedGuis);

    [Fact]
    public void LoadedGuis_NullApi_IsEmpty() => Assert.Empty(UixSafeApi.LoadedGuis(null));

    [Fact]
    public void LoadedGuis_NullGui_IsEmpty_AndNotMarked()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.NullGui = true;
        fake.Loaded = new List<GuiDialog> { NewGui<TestDialog>() };

        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
        Assert.Equal(0, fake.LoadedGuisReads);
    }

    [Fact]
    public void LoadedGuis_NullList_IsEmpty_AndNotMarked()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.Loaded = null;

        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.Equal(2, fake.LoadedGuisReads);
    }

    [Fact]
    public void LoadedGuis_SkipsNullEntries_InOrder()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        TestDialog first = NewGui<TestDialog>();
        TestHud hud = NewGui<TestHud>();
        TestDialog last = NewGui<TestDialog>();
        fake.Loaded = new List<GuiDialog> { null!, first, null!, hud, last, null! };

        IReadOnlyList<GuiDialog> dialogs = UixSafeApi.LoadedGuis(api);

        Assert.Equal(3, dialogs.Count);
        Assert.Same(first, dialogs[0]);
        Assert.Same(hud, dialogs[1]);
        Assert.Same(last, dialogs[2]);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
    }

    [Fact]
    public void LoadedGuis_IsASnapshot()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        TestDialog dialog = NewGui<TestDialog>();
        var source = new List<GuiDialog> { dialog };
        fake.Loaded = source;

        IReadOnlyList<GuiDialog> dialogs = UixSafeApi.LoadedGuis(api);
        source.Add(NewGui<TestDialog>());
        source.Remove(dialog);

        Assert.Same(dialog, Assert.Single(dialogs));
    }

    [Theory]
    [MemberData(nameof(UnsupportedExceptions))]
    public void LoadedGuis_Throwing_IsEmpty_MarksTheType_AndIsNeverReadAgain(Exception thrown)
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.LoadedThrow = thrown;

        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
        Assert.Equal(1, fake.LoadedGuisReads);

        // No retry, even once the member would work.
        fake.LoadedThrow = null;
        fake.Loaded = new List<GuiDialog> { NewGui<TestDialog>() };
        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.Equal(1, fake.LoadedGuisReads);
    }

    [Fact]
    public void LoadedGuis_Unsupported_AppliesToEveryInstanceOfThatType_ButNotToOtherTypes()
    {
        (ICoreClientAPI first, FakeGuisApi firstFake) = FakeGuisApi.Create();
        (ICoreClientAPI second, FakeGuisApi secondFake) = FakeGuisApi.Create();
        (ICoreClientAPI other, OtherFakeGuisApi otherFake) = OtherFakeGuisApi.Create();
        Assert.Equal(first.GetType(), second.GetType());
        Assert.NotEqual(first.GetType(), other.GetType());
        firstFake.LoadedThrow = new NotSupportedException();
        TestDialog dialog = NewGui<TestDialog>();
        secondFake.Loaded = new List<GuiDialog> { dialog };
        otherFake.Loaded = new List<GuiDialog> { dialog };

        Assert.Empty(UixSafeApi.LoadedGuis(first));
        Assert.Empty(UixSafeApi.LoadedGuis(second));
        Assert.Equal(0, secondFake.LoadedGuisReads);

        Assert.Same(dialog, Assert.Single(UixSafeApi.LoadedGuis(other)));
        Assert.Equal(1, otherFake.LoadedGuisReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(other.GetType(), LoadedGuisMember));
    }

    [Fact]
    public void LoadedGuis_OtherExceptionTypes_Propagate_AndAreNotMarked()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.LoadedThrow = new InvalidOperationException("boom");

        Assert.Throws<InvalidOperationException>(() => UixSafeApi.LoadedGuis(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));

        fake.LoadedThrow = null;
        fake.Loaded = new List<GuiDialog>();
        Assert.Empty(UixSafeApi.LoadedGuis(api));
        Assert.Equal(2, fake.LoadedGuisReads);
    }

    [Fact]
    public void LoadedGuis_Unsupported_MarksOnlyThatMember()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.LoadedThrow = new NotImplementedException();
        TestDialog dialog = NewGui<TestDialog>();
        fake.Guis = new List<object> { dialog };
        UixSafeApi.LoadedGuis(api);

        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        Assert.Same(dialog, Assert.Single(UixSafeApi.OpenedGuis(api)));
    }

    [Fact]
    public void Reset_ForgetsUnsupportedLoadedGuis()
    {
        (ICoreClientAPI api, FakeGuisApi fake) = FakeGuisApi.Create();
        fake.LoadedThrow = new NotImplementedException();
        UixSafeApi.LoadedGuis(api);
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));

        UixSafeApi.Reset();
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), LoadedGuisMember));
        fake.LoadedThrow = null;
        TestDialog dialog = NewGui<TestDialog>();
        fake.Loaded = new List<GuiDialog> { dialog };
        Assert.Same(dialog, Assert.Single(UixSafeApi.LoadedGuis(api)));
        Assert.Equal(2, fake.LoadedGuisReads);
    }

    // ---- World / ChatCommands ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// A fake <see cref="ICoreClientAPI"/>: <c>World</c> / <c>ChatCommands</c> return <see cref="World"/> / <see cref="ChatCommands"/> or
    /// throw <see cref="WorldThrow"/> / <see cref="ChatCommandsThrow"/>; counts reads of each.
    /// </summary>
    public class FakeWorldApi : DispatchProxy
    {
        public IClientWorldAccessor? World;
        public IChatCommandApi? ChatCommands;
        public Exception? WorldThrow;
        public Exception? ChatCommandsThrow;
        public int WorldReads;
        public int ChatCommandsReads;

        public static (ICoreClientAPI Api, FakeWorldApi Fake) Create()
        {
            ICoreClientAPI api = Create<ICoreClientAPI, FakeWorldApi>();
            return (api, (FakeWorldApi)(object)api);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_World":
                    WorldReads++;
                    if (WorldThrow is not null)
                    {
                        throw WorldThrow;
                    }
                    return World;
                case "get_ChatCommands":
                    ChatCommandsReads++;
                    if (ChatCommandsThrow is not null)
                    {
                        throw ChatCommandsThrow;
                    }
                    return ChatCommands;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>A second fake client API type, to prove the per-type bookkeeping.</summary>
    public class OtherFakeWorldApi : FakeWorldApi
    {
        public static new (ICoreClientAPI Api, OtherFakeWorldApi Fake) Create()
        {
            ICoreClientAPI api = Create<ICoreClientAPI, OtherFakeWorldApi>();
            return (api, (OtherFakeWorldApi)(object)api);
        }
    }

    /// <summary>An inert interface implementation (every member returns the default), for values passed through untouched.</summary>
    public class InertProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    private const string WorldMember = nameof(ICoreClientAPI.World);
    private const string ChatCommandsMember = nameof(ICoreAPI.ChatCommands);

    [Fact]
    public void World_NullApi_IsNull() => Assert.Null(UixSafeApi.World(null));

    [Fact]
    public void ChatCommands_NullApi_IsNull() => Assert.Null(UixSafeApi.ChatCommands(null));

    [Fact]
    public void World_WorkingApi_PassesTheValueThrough_EveryCall()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        IClientWorldAccessor world = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        fake.World = world;

        Assert.Same(world, UixSafeApi.World(api));
        Assert.Same(world, UixSafeApi.World(api));
        Assert.Equal(2, fake.WorldReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
    }

    [Fact]
    public void World_NullWorld_IsNull_AndNotMarked()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();

        Assert.Null(UixSafeApi.World(api));
        Assert.Null(UixSafeApi.World(api));
        Assert.Equal(2, fake.WorldReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
    }

    [Fact]
    public void ChatCommands_WorkingApi_PassesTheValueThrough_EveryCall()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        IChatCommandApi commands = DispatchProxy.Create<IChatCommandApi, InertProxy>();
        fake.ChatCommands = commands;

        Assert.Same(commands, UixSafeApi.ChatCommands(api));
        Assert.Same(commands, UixSafeApi.ChatCommands(api));
        Assert.Equal(2, fake.ChatCommandsReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
    }

    [Fact]
    public void ChatCommands_NullValue_IsNull_AndNotMarked()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();

        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.Equal(2, fake.ChatCommandsReads);
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
    }

    [Theory]
    [MemberData(nameof(UnsupportedExceptions))]
    public void World_Throwing_IsNull_MarksTheType_AndIsNeverReadAgain(Exception thrown)
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.WorldThrow = thrown;

        Assert.Null(UixSafeApi.World(api));
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
        Assert.Equal(1, fake.WorldReads);

        // No retry, even once the member would work.
        fake.WorldThrow = null;
        fake.World = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        Assert.Null(UixSafeApi.World(api));
        Assert.Null(UixSafeApi.World(api));
        Assert.Equal(1, fake.WorldReads);
    }

    [Theory]
    [MemberData(nameof(UnsupportedExceptions))]
    public void ChatCommands_Throwing_IsNull_MarksTheType_AndIsNeverReadAgain(Exception thrown)
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.ChatCommandsThrow = thrown;

        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
        Assert.Equal(1, fake.ChatCommandsReads);

        fake.ChatCommandsThrow = null;
        fake.ChatCommands = DispatchProxy.Create<IChatCommandApi, InertProxy>();
        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.Equal(1, fake.ChatCommandsReads);
    }

    [Fact]
    public void World_Unsupported_MarksOnlyThatMember()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.WorldThrow = new NotImplementedException();
        IChatCommandApi commands = DispatchProxy.Create<IChatCommandApi, InertProxy>();
        fake.ChatCommands = commands;

        Assert.Null(UixSafeApi.World(api));

        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), OpenedGuisMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType()));
        Assert.Same(commands, UixSafeApi.ChatCommands(api));
        Assert.Equal(1, fake.ChatCommandsReads);
    }

    [Fact]
    public void ChatCommands_Unsupported_MarksOnlyThatMember()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.ChatCommandsThrow = new NotSupportedException();
        IClientWorldAccessor world = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        fake.World = world;

        Assert.Null(UixSafeApi.ChatCommands(api));

        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
        Assert.Same(world, UixSafeApi.World(api));
        Assert.Equal(1, fake.WorldReads);
    }

    [Fact]
    public void World_Unsupported_AppliesToEveryInstanceOfThatType_ButNotToOtherTypes()
    {
        (ICoreClientAPI first, FakeWorldApi firstFake) = FakeWorldApi.Create();
        (ICoreClientAPI second, FakeWorldApi secondFake) = FakeWorldApi.Create();
        (ICoreClientAPI other, OtherFakeWorldApi otherFake) = OtherFakeWorldApi.Create();
        IClientWorldAccessor world = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        firstFake.WorldThrow = new NotImplementedException();
        secondFake.World = world;
        otherFake.World = world;

        Assert.Null(UixSafeApi.World(first));
        Assert.Null(UixSafeApi.World(second));
        Assert.Equal(0, secondFake.WorldReads);

        Assert.Same(world, UixSafeApi.World(other));
        Assert.False(UixSafeApi.IsKnownUnsupported(other.GetType(), WorldMember));
    }

    [Fact]
    public void World_OtherExceptionTypes_Propagate_AndAreNotMarked()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.WorldThrow = new InvalidOperationException("boom");

        Assert.Throws<InvalidOperationException>(() => UixSafeApi.World(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));

        fake.WorldThrow = null;
        IClientWorldAccessor world = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        fake.World = world;
        Assert.Same(world, UixSafeApi.World(api));
        Assert.Equal(2, fake.WorldReads);
    }

    [Fact]
    public void ChatCommands_OtherExceptionTypes_Propagate_AndAreNotMarked()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.ChatCommandsThrow = new NullReferenceException();

        Assert.Throws<NullReferenceException>(() => UixSafeApi.ChatCommands(api));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));

        fake.ChatCommandsThrow = null;
        Assert.Null(UixSafeApi.ChatCommands(api));
        Assert.Equal(2, fake.ChatCommandsReads);
    }

    [Fact]
    public void Reset_ForgetsUnsupportedWorldAndChatCommands()
    {
        (ICoreClientAPI api, FakeWorldApi fake) = FakeWorldApi.Create();
        fake.WorldThrow = new NotImplementedException();
        fake.ChatCommandsThrow = new NotSupportedException();
        UixSafeApi.World(api);
        UixSafeApi.ChatCommands(api);
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
        Assert.True(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));

        UixSafeApi.Reset();

        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), WorldMember));
        Assert.False(UixSafeApi.IsKnownUnsupported(api.GetType(), ChatCommandsMember));
        fake.WorldThrow = null;
        fake.ChatCommandsThrow = null;
        IClientWorldAccessor world = DispatchProxy.Create<IClientWorldAccessor, InertProxy>();
        IChatCommandApi commands = DispatchProxy.Create<IChatCommandApi, InertProxy>();
        fake.World = world;
        fake.ChatCommands = commands;
        Assert.Same(world, UixSafeApi.World(api));
        Assert.Same(commands, UixSafeApi.ChatCommands(api));
        Assert.Equal(2, fake.WorldReads);
        Assert.Equal(2, fake.ChatCommandsReads);
    }
}
