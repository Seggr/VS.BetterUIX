using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixOverrideInfoTests
{
    // Shaped like BlockEntityOpenableContainer.OnReceivedServerPacket(int, byte[]) and its subclasses.
    public class Base
    {
        public virtual void OnPacket(int id, byte[] data) { }

        public virtual void OnPacket(int id) { } // overload: must not be confused with the (int, byte[]) slot

        protected virtual void Hidden() { }
    }

    public class NoOverride : Base { }

    public class Override : Base
    {
        public override void OnPacket(int id, byte[] data) { }

        protected override void Hidden() { }
    }

    public class GrandchildNoOverride : Override { }

    public class GrandchildOverride : Override
    {
        public override void OnPacket(int id, byte[] data) { }
    }

    public class OverridesOtherOverload : Base
    {
        public override void OnPacket(int id) { }
    }

    public class NewHiding : Base
    {
        public new void OnPacket(int id, byte[] data) { }
    }

    public class NewVirtualHiding : Override
    {
        public new virtual void OnPacket(int id, byte[] data) { }
    }

    public class OverridesNewSlot : NewVirtualHiding
    {
        public override void OnPacket(int id, byte[] data) { }
    }

    public sealed class SealedOverride : Base
    {
        public sealed override void OnPacket(int id, byte[] data) { }
    }

    public abstract class AbstractBase
    {
        public abstract void Run();
    }

    public class Concrete : AbstractBase
    {
        public override void Run() { }
    }

    public class ConcreteChild : Concrete { }

    public class Generic<T>
    {
        public virtual void Run() { }
    }

    public class ClosedGeneric : Generic<int> { }

    public class ClosedGenericOverride : Generic<int>
    {
        public override void Run() { }
    }

    public class OtherClosedGeneric : Generic<string> { }

    public class Unrelated
    {
        public virtual void OnPacket(int id, byte[] data) { }
    }

    private static MethodInfo PacketMethod(Type type) => type.GetMethod("OnPacket", new[] { typeof(int), typeof(byte[]) })!;

    private static readonly MethodInfo BasePacket = PacketMethod(typeof(Base));

    public static IEnumerable<object[]> PacketCases() => new[]
    {
        new object[] { typeof(Base), typeof(Base) },                       // declares the virtual
        new object[] { typeof(NoOverride), typeof(Base) },                 // inherits it (the tree hollow case)
        new object[] { typeof(Override), typeof(Override) },
        new object[] { typeof(GrandchildNoOverride), typeof(Override) },
        new object[] { typeof(GrandchildOverride), typeof(GrandchildOverride) },
        new object[] { typeof(OverridesOtherOverload), typeof(Base) },     // other overload does not count
        new object[] { typeof(NewHiding), typeof(Base) },                  // 'new' method does not count
        new object[] { typeof(NewVirtualHiding), typeof(Override) },       // 'new virtual' starts another slot
        new object[] { typeof(OverridesNewSlot), typeof(Override) },       // overriding the new slot does not count either
        new object[] { typeof(SealedOverride), typeof(SealedOverride) },
    };

    [Theory]
    [MemberData(nameof(PacketCases))]
    public void ImplementingType_FromBaseDeclaration(Type type, Type expected)
    {
        Assert.Equal(expected, UixOverrideInfo.ImplementingType(type, BasePacket));
    }

    [Theory]
    [MemberData(nameof(PacketCases))]
    public void ImplementingType_FromAnOverride_SameAnswer(Type type, Type expected)
    {
        // Passing an override's MethodInfo resolves to the same virtual slot (GetBaseDefinition).
        Assert.Equal(expected, UixOverrideInfo.ImplementingType(type, PacketMethod(typeof(Override))));
    }

    [Fact]
    public void ImplementingType_NonPublicVirtual()
    {
        MethodInfo hidden = typeof(Base).GetMethod("Hidden", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.Equal(typeof(Base), UixOverrideInfo.ImplementingType(typeof(NoOverride), hidden));
        Assert.Equal(typeof(Override), UixOverrideInfo.ImplementingType(typeof(GrandchildOverride), hidden));
    }

    [Fact]
    public void ImplementingType_OtherOverload()
    {
        MethodInfo single = typeof(Base).GetMethod("OnPacket", new[] { typeof(int) })!;
        Assert.Equal(typeof(OverridesOtherOverload), UixOverrideInfo.ImplementingType(typeof(OverridesOtherOverload), single));
        Assert.Equal(typeof(Base), UixOverrideInfo.ImplementingType(typeof(Override), single));
    }

    [Fact]
    public void ImplementingType_Abstract()
    {
        MethodInfo run = typeof(AbstractBase).GetMethod("Run")!;
        Assert.Equal(typeof(AbstractBase), UixOverrideInfo.ImplementingType(typeof(AbstractBase), run));
        Assert.Equal(typeof(Concrete), UixOverrideInfo.ImplementingType(typeof(Concrete), run));
        Assert.Equal(typeof(Concrete), UixOverrideInfo.ImplementingType(typeof(ConcreteChild), run));
    }

    [Fact]
    public void ImplementingType_ClosedGenericBase()
    {
        MethodInfo run = typeof(Generic<int>).GetMethod("Run")!;
        Assert.Equal(typeof(Generic<int>), UixOverrideInfo.ImplementingType(typeof(ClosedGeneric), run));
        Assert.Equal(typeof(ClosedGenericOverride), UixOverrideInfo.ImplementingType(typeof(ClosedGenericOverride), run));
    }

    [Fact]
    public void ImplementingType_FrameworkTypes()
    {
        MethodInfo toString = typeof(object).GetMethod(nameof(ToString))!;
        Assert.Equal(typeof(object), UixOverrideInfo.ImplementingType(typeof(object), toString));
        Assert.Equal(typeof(string), UixOverrideInfo.ImplementingType(typeof(string), toString));
        Assert.Equal(typeof(object), UixOverrideInfo.ImplementingType(typeof(List<int>), toString));
    }

    [Fact]
    public void ImplementingType_UnrelatedType_IsNull()
    {
        Assert.Null(UixOverrideInfo.ImplementingType(typeof(Unrelated), BasePacket));
        Assert.Null(UixOverrideInfo.ImplementingType(typeof(string), BasePacket));
        Assert.Null(UixOverrideInfo.ImplementingType(typeof(Base), PacketMethod(typeof(Unrelated))));
    }

    [Fact]
    public void ImplementingType_OtherClosedGeneric_IsNull()
    {
        MethodInfo run = typeof(Generic<int>).GetMethod("Run")!;
        Assert.Null(UixOverrideInfo.ImplementingType(typeof(OtherClosedGeneric), run));
    }

    [Fact]
    public void ImplementingType_NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixOverrideInfo.ImplementingType(null!, BasePacket));
        Assert.Throws<ArgumentNullException>(() => UixOverrideInfo.ImplementingType(typeof(Base), null!));
    }
}
