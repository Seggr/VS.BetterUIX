using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The generic "page exposes its stacks" rule of the handbook category filter (<see cref="UixHandbookPageStacks{TStack}"/>), with
/// <c>string</c> standing in for <c>ItemStack</c>: a public readable instance property (else field) named <c>Stacks</c> assignable
/// to <see cref="IEnumerable{T}"/> of the stack type; everything else, a null value, a throwing getter or a throwing / concurrently
/// modified enumeration reads as null (unknown). A successful read is a fresh snapshot copy, never the page's own collection.
/// </summary>
public class UixHandbookPageStacksTests
{
    // ---------- page shapes ----------

    public sealed class ArrayPropertyPage
    {
        public string[] Stacks { get; set; } = { "a", "b" };
    }

    public sealed class ListFieldPage
    {
        public List<string> Stacks = new() { "x", "y", "z" };
    }

    public sealed class EnumerablePropertyPage
    {
        public IEnumerable<string> Stacks => new[] { "e" };
    }

    private sealed class PrivateNestedPage
    {
        public string[] Stacks => new[] { "hidden-type" };
    }

    public class BasePage
    {
        public string[] Stacks { get; init; } = { "base" };
    }

    public sealed class DerivedPage : BasePage
    {
    }

    public sealed class NoMemberPage
    {
        public string[] Items { get; } = { "a" };
    }

    public sealed class WrongTypePage
    {
        public int[] Stacks { get; } = { 1, 2 };
    }

    public sealed class ObjectTypedPage
    {
        // Declared as object: not readable as stacks even though the value is a string[].
        public object Stacks { get; } = new[] { "a" };
    }

    public sealed class ObjectEnumerablePage
    {
        public List<object> Stacks { get; } = new() { "a" };
    }

    public sealed class StringPage
    {
        // string is IEnumerable<char>, not of stacks.
        public string Stacks { get; } = "abc";
    }

    public sealed class NonPublicPropertyPage
    {
        private string[] Stacks { get; } = { "a" };

        public int Count => Stacks.Length;
    }

    public sealed class NonPublicFieldPage
    {
        internal string[] Stacks = { "a" };
    }

    public sealed class PrivateGetterPage
    {
        public string[] Stacks { private get; set; } = { "a" };
    }

    public sealed class WriteOnlyPage
    {
        private string[] value = { "a" };

        public string[] Stacks
        {
            set => this.value = value;
        }

        public int Count => value.Length;
    }

    public sealed class StaticPage
    {
        public static string[] Stacks { get; } = { "a" };
    }

    public sealed class IndexerPage
    {
        [IndexerName("Stacks")]
        public IEnumerable<string> this[int i] => new[] { "a" };
    }

    public sealed class NullValuePage
    {
        public string[]? Stacks { get; set; }
    }

    public sealed class NullFieldPage
    {
        public List<string>? Stacks;
    }

    public sealed class ThrowingPage
    {
        public string[] Stacks => throw new InvalidOperationException("not ready");
    }

    public sealed class ThrowingEnumerationPage
    {
        // The getter succeeds; the lazy iterator throws part-way through enumeration.
        public IEnumerable<string> Stacks => Iterate();

        private static IEnumerable<string> Iterate()
        {
            yield return "a";
            throw new InvalidOperationException("enumeration failed");
        }
    }

    public sealed class SelfModifyingPage
    {
        // Enumerating the stacks modifies the backing list: List<T>'s enumerator deterministically throws on the next MoveNext.
        public List<string> Backing { get; } = new() { "a", "b" };

        public IEnumerable<string> Stacks => Iterate(Backing);

        private static IEnumerable<string> Iterate(List<string> list)
        {
            foreach (string s in list)
            {
                list.Add("late");
                yield return s;
            }
        }
    }

    public interface IStacked
    {
        string[] Stacks { get; }
    }

    public sealed class ExplicitInterfacePage : IStacked
    {
        string[] IStacked.Stacks => new[] { "a" };
    }

    public sealed class CaseMismatchPage
    {
        public string[] stacks { get; } = { "a" };
    }

    // ---------- tests ----------

    [Fact]
    public void MemberName() => Assert.Equal("Stacks", UixHandbookPageStacks<string>.MemberName);

    [Fact]
    public void ArrayProperty_Read()
    {
        var page = new ArrayPropertyPage();
        IEnumerable<string>? stacks = UixHandbookPageStacks<string>.Read(page);
        Assert.NotNull(stacks);
        Assert.Equal(page.Stacks, stacks);
        // A snapshot copy, never the page's own array.
        Assert.NotSame(page.Stacks, stacks);
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ArrayPropertyPage)));
    }

    [Fact]
    public void PublicListField_Read()
    {
        var page = new ListFieldPage();
        IEnumerable<string>? stacks = UixHandbookPageStacks<string>.Read(page);
        Assert.NotNull(stacks);
        Assert.Equal(page.Stacks, stacks);
        Assert.NotSame(page.Stacks, stacks);
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ListFieldPage)));
    }

    [Fact]
    public void Read_ReturnsFreshCopyEachCall()
    {
        var page = new ArrayPropertyPage();
        IEnumerable<string>? first = UixHandbookPageStacks<string>.Read(page);
        IEnumerable<string>? second = UixHandbookPageStacks<string>.Read(page);
        Assert.Equal(first, second);
        Assert.NotSame(first, second);
    }

    [Fact]
    public void ListField_MutatedAfterRead_SnapshotUnchanged()
    {
        var page = new ListFieldPage();
        IEnumerable<string>? stacks = UixHandbookPageStacks<string>.Read(page);
        page.Stacks.Add("w");
        page.Stacks[0] = "changed";
        page.Stacks.RemoveAt(1);
        Assert.Equal(new[] { "x", "y", "z" }, stacks);
        // The next read sees the current contents.
        Assert.Equal(new[] { "changed", "z", "w" }, UixHandbookPageStacks<string>.Read(page));
    }

    [Fact]
    public void ArrayProperty_MutatedAfterRead_SnapshotUnchanged()
    {
        var page = new ArrayPropertyPage();
        IEnumerable<string>? stacks = UixHandbookPageStacks<string>.Read(page);
        page.Stacks[0] = "changed";
        Assert.Equal(new[] { "a", "b" }, stacks);
    }

    [Fact]
    public void ThrowingEnumeration_ReadsNull()
    {
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ThrowingEnumerationPage)));
        Assert.Null(UixHandbookPageStacks<string>.Read(new ThrowingEnumerationPage()));
        Assert.Null(UixHandbookPageStacks<string>.Read(new ThrowingEnumerationPage()));
    }

    [Fact]
    public void ModifiedDuringEnumeration_ReadsNull()
    {
        var page = new SelfModifyingPage();
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(SelfModifyingPage)));
        Assert.Null(UixHandbookPageStacks<string>.Read(page));
        // The failed read swallowed the exception; the list did get modified once before the enumerator noticed.
        Assert.Equal(new[] { "a", "b", "late" }, page.Backing);
    }

    [Fact]
    public void EnumerableProperty_Read()
        => Assert.Equal(new[] { "e" }, UixHandbookPageStacks<string>.Read(new EnumerablePropertyPage()));

    [Fact]
    public void PublicPropertyOnPrivateNestedClass_Read()
    {
        Assert.Equal(new[] { "hidden-type" }, UixHandbookPageStacks<string>.Read(new PrivateNestedPage()));
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(PrivateNestedPage)));
    }

    [Fact]
    public void InheritedProperty_Read()
        => Assert.Equal(new[] { "base" }, UixHandbookPageStacks<string>.Read(new DerivedPage()));

    [Theory]
    [InlineData(typeof(NoMemberPage))]
    [InlineData(typeof(WrongTypePage))]
    [InlineData(typeof(ObjectTypedPage))]
    [InlineData(typeof(ObjectEnumerablePage))]
    [InlineData(typeof(StringPage))]
    [InlineData(typeof(NonPublicPropertyPage))]
    [InlineData(typeof(NonPublicFieldPage))]
    [InlineData(typeof(PrivateGetterPage))]
    [InlineData(typeof(WriteOnlyPage))]
    [InlineData(typeof(StaticPage))]
    [InlineData(typeof(IndexerPage))]
    [InlineData(typeof(ExplicitInterfacePage))]
    [InlineData(typeof(CaseMismatchPage))]
    public void NotExposed_ReadsNull(Type pageType)
    {
        Assert.False(UixHandbookPageStacks<string>.Exposes(pageType));
        Assert.Null(UixHandbookPageStacks<string>.Read(Activator.CreateInstance(pageType)));
    }

    [Fact]
    public void NullPage_ReadsNull() => Assert.Null(UixHandbookPageStacks<string>.Read(null));

    [Fact]
    public void Exposes_NullType_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixHandbookPageStacks<string>.Exposes(null!));

    [Fact]
    public void NullValue_ReadsNull_ButTypeExposes()
    {
        Assert.Null(UixHandbookPageStacks<string>.Read(new NullValuePage()));
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(NullValuePage)));
        Assert.Null(UixHandbookPageStacks<string>.Read(new NullFieldPage()));
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(NullFieldPage)));
    }

    [Fact]
    public void ThrowingGetter_ReadsNull()
    {
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ThrowingPage)));
        Assert.Null(UixHandbookPageStacks<string>.Read(new ThrowingPage()));
        // Still null on the next read (the cached reader keeps throwing; never surfaces).
        Assert.Null(UixHandbookPageStacks<string>.Read(new ThrowingPage()));
    }

    [Fact]
    public void Cache_StablePerType_ReadsEachInstance()
    {
        for (int i = 0; i < 3; i++)
        {
            Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ArrayPropertyPage)));
            Assert.False(UixHandbookPageStacks<string>.Exposes(typeof(NoMemberPage)));
        }
        // The cached reader is per type, not per instance.
        var first = new ArrayPropertyPage { Stacks = new[] { "1" } };
        var second = new ArrayPropertyPage { Stacks = new[] { "2", "3" } };
        Assert.Equal(new[] { "1" }, UixHandbookPageStacks<string>.Read(first));
        Assert.Equal(new[] { "2", "3" }, UixHandbookPageStacks<string>.Read(second));
        // A changed value is read live, not cached.
        first.Stacks = new[] { "changed" };
        Assert.Equal(new[] { "changed" }, UixHandbookPageStacks<string>.Read(first));
        // A null value on one instance does not poison the type.
        var nullPage = new NullValuePage();
        Assert.Null(UixHandbookPageStacks<string>.Read(nullPage));
        nullPage.Stacks = new[] { "now" };
        Assert.Equal(new[] { "now" }, UixHandbookPageStacks<string>.Read(nullPage));
    }

    [Fact]
    public void Resolve_MatchesExposes()
    {
        Type[] types = { typeof(ArrayPropertyPage), typeof(ListFieldPage), typeof(NoMemberPage), typeof(WrongTypePage), typeof(IndexerPage) };
        foreach (Type t in types)
        {
            Assert.Equal(UixHandbookPageStacks<string>.Resolve(t) is not null, UixHandbookPageStacks<string>.Exposes(t));
        }
    }

    [Fact]
    public void Cache_IsPerStackType()
    {
        // Same page type, other stack type: a string[] is not an IEnumerable<Uri>.
        Assert.True(UixHandbookPageStacks<string>.Exposes(typeof(ArrayPropertyPage)));
        Assert.False(UixHandbookPageStacks<Uri>.Exposes(typeof(ArrayPropertyPage)));
        Assert.Null(UixHandbookPageStacks<Uri>.Read(new ArrayPropertyPage()));
        // Covariance: a string[] is an IEnumerable<object>.
        Assert.True(UixHandbookPageStacks<object>.Exposes(typeof(ArrayPropertyPage)));
    }

    [Fact]
    public void ConcurrentReads_Consistent()
    {
        bool[] results = Enumerable.Range(0, 64).AsParallel()
            .Select(i => UixHandbookPageStacks<string>.Read(new EnumerablePropertyPage()) is { } s && s.Single() == "e")
            .ToArray();
        Assert.All(results, Assert.True);
    }
}
