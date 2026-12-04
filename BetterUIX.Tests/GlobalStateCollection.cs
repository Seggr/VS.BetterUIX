using Xunit;

namespace BetterUIX.Tests;

/// <summary>
/// Tests that mutate process-wide static state (UixStyleRegistry, vanilla GuiStyle) run in this
/// collection, which is never run in parallel with anything else.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GlobalStateCollection
{
    public const string Name = "Global static state";
}
