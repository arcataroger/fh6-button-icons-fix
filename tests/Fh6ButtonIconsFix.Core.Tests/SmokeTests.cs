using Fh6ButtonIconsFix.Core;

namespace Fh6ButtonIconsFix.Core.Tests;

public class SmokeTests
{
    [Fact]
    public void CoreAssemblyIsLoadable()
    {
        Assert.NotNull(typeof(CoreInfo).Assembly);
    }
}
