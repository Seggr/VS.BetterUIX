using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixBuildStampTests
{
    [Fact]
    public void Describe_FormatsNameVersionAndStamp()
    {
        Assert.Equal("BetterUIX 1.0.4 (main@6f15077)", UixBuildStamp.Describe("BetterUIX", "1.0.4", "main@6f15077"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Describe_BlankVersion_UsesQuestionMark(string? version)
    {
        Assert.Equal("BetterUIX ? (main@6f15077)", UixBuildStamp.Describe("BetterUIX", version, "main@6f15077"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Describe_BlankStamp_UsesUnknown(string? stamp)
    {
        Assert.Equal("BetterUIX 1.0.4 (unknown)", UixBuildStamp.Describe("BetterUIX", "1.0.4", stamp));
    }

    [Fact]
    public void Describe_TrimsVersionAndStamp()
    {
        Assert.Equal("BetterUIX 1.0.4 (main@6f15077-dirty)", UixBuildStamp.Describe("BetterUIX", "  1.0.4\t", " main@6f15077-dirty \n"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Normalize_BlankIsUnknown(string? stamp)
    {
        Assert.Equal(UixBuildStamp.Unknown, UixBuildStamp.Normalize(stamp));
        Assert.Equal("unknown", UixBuildStamp.Normalize(stamp));
    }

    [Fact]
    public void Normalize_TrimsValue()
    {
        Assert.Equal("main@6f15077", UixBuildStamp.Normalize("  main@6f15077  "));
    }

    [Fact]
    public void Read_NullAssembly_IsUnknown()
    {
        Assert.Equal("unknown", UixBuildStamp.Read(null));
    }

    [Fact]
    public void Read_AssemblyWithoutStampAttribute_IsUnknown()
    {
        // BetterUIX.Controls.csproj emits no AssemblyMetadata("BetterUIX.BuildStamp", ...); only BetterUIX.csproj does.
        Assert.Equal("unknown", UixBuildStamp.Read(typeof(UixBuildStamp).Assembly));
    }

    [Fact]
    public void MetadataKey_MatchesCsprojAttributeKey()
    {
        Assert.Equal("BetterUIX.BuildStamp", UixBuildStamp.MetadataKey);
    }
}
