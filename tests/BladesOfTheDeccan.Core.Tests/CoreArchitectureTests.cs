namespace BladesOfTheDeccan.Core.Tests;

using BladesOfTheDeccan.Core;
using Xunit;

public sealed class CoreArchitectureTests
{
    [Fact]
    public void CoreDoesNotReferenceGodotSharp()
    {
        var assembly = typeof(CoreVersion).Assembly;

        Assert.DoesNotContain(
            assembly.GetReferencedAssemblies(),
            reference => string.Equals(reference.Name, "GodotSharp", System.StringComparison.Ordinal)
        );
    }
}
