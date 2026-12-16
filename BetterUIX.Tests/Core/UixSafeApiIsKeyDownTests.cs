using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixSafeApi.IsKeyDown"/>: the guarded raw key-state read (<c>KeyboardKeyStateRaw</c>) behind <c>UixTabs</c>' keyboard-only
/// focus ring. Null input, out-of-range codes and throwing implementations all read as "not held"; never throws. The class is static
/// (unsupported-member bookkeeping), so every test resets it and the class runs in the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSafeApiIsKeyDownTests : IDisposable
{
    private const string KeyStateMember = nameof(IInputAPI.KeyboardKeyStateRaw);

    public UixSafeApiIsKeyDownTests() => UixSafeApi.Reset();

    public void Dispose() => UixSafeApi.Reset();

    /// <summary>A fake <see cref="IInputAPI"/>: <c>KeyboardKeyStateRaw</c> returns <see cref="Keys"/> or throws <see cref="Throw"/>; counts reads.</summary>
    public class FakeKeyInput : DispatchProxy
    {
        public bool[]? Keys = new bool[512];
        public Exception? Throw;
        public int KeyStateReads;

        public static (IInputAPI Api, FakeKeyInput Fake) Create()
        {
            IInputAPI api = Create<IInputAPI, FakeKeyInput>();
            return (api, (FakeKeyInput)(object)api);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_" + KeyStateMember)
            {
                KeyStateReads++;
                if (Throw is not null)
                {
                    throw Throw;
                }
                return Keys;
            }
            Type? type = targetMethod?.ReturnType;
            return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    [Fact]
    public void NullInput_False()
    {
        Assert.False(UixSafeApi.IsKeyDown(null, (int)GlKeys.Tab));
    }

    [Fact]
    public void NullKeyState_False()
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Keys = null;
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
    }

    [Fact]
    public void HeldKey_True_OthersFalse()
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));

        fake.Keys![(int)GlKeys.Tab] = true;
        Assert.True(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Enter));
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Right));

        fake.Keys[(int)GlKeys.Tab] = false;
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void OutOfRangeCode_False(int code)
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        Array.Fill(fake.Keys!, true);
        Assert.False(UixSafeApi.IsKeyDown(input, code));
    }

    [Fact]
    public void CodeEqualToLength_False_LastIndexTrue()
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Keys = new[] { false, false, true };
        Assert.False(UixSafeApi.IsKeyDown(input, 3));
        Assert.True(UixSafeApi.IsKeyDown(input, 2));
    }

    [Fact]
    public void EmptyKeyState_False()
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Keys = Array.Empty<bool>();
        Assert.False(UixSafeApi.IsKeyDown(input, 0));
    }

    [Theory]
    [InlineData(typeof(NotImplementedException))]
    [InlineData(typeof(NotSupportedException))]
    public void UnsupportedGetter_False_MarkedUnsupported_NeverReadAgain(Type exceptionType)
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Throw = (Exception)Activator.CreateInstance(exceptionType)!;

        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
        Assert.True(UixSafeApi.IsKnownUnsupported(input.GetType(), KeyStateMember));

        fake.Throw = null;
        fake.Keys![(int)GlKeys.Tab] = true;
        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab)); // not asked again
        Assert.Equal(1, fake.KeyStateReads);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(NullReferenceException))]
    [InlineData(typeof(IndexOutOfRangeException))]
    public void OtherException_False_NotMarked_ReadAgainNextTime(Type exceptionType)
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Throw = (Exception)Activator.CreateInstance(exceptionType)!;

        Assert.False(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab)); // never throws
        Assert.False(UixSafeApi.IsKnownUnsupported(input.GetType(), KeyStateMember));

        fake.Throw = null;
        fake.Keys![(int)GlKeys.Tab] = true;
        Assert.True(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
        Assert.Equal(2, fake.KeyStateReads);
    }

    [Fact]
    public void Reset_ForgetsUnsupportedKeyState()
    {
        (IInputAPI input, FakeKeyInput fake) = FakeKeyInput.Create();
        fake.Throw = new NotImplementedException();
        UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab);
        Assert.True(UixSafeApi.IsKnownUnsupported(input.GetType(), KeyStateMember));

        UixSafeApi.Reset();
        fake.Throw = null;
        fake.Keys![(int)GlKeys.Tab] = true;
        Assert.True(UixSafeApi.IsKeyDown(input, (int)GlKeys.Tab));
    }
}
