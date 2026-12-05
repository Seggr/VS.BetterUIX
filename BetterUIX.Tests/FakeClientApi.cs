using System;
using System.Reflection;
using Vintagestory.API.Client;

namespace BetterUIX.Tests;

/// <summary>
/// A do-nothing <see cref="ICoreClientAPI"/> (every member returns null / default) so controls whose constructors require a
/// client API can be created in unit tests. Only logic that never reaches the game (no textures, no rendering) is testable.
/// </summary>
public class FakeClientApi : DispatchProxy
{
    public static ICoreClientAPI Create() => Create<ICoreClientAPI, FakeClientApi>();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        Type? type = targetMethod?.ReturnType;
        return type is null || type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
    }
}
