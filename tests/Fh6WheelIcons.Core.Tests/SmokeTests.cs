using Fh6WheelIcons.Core;

namespace Fh6WheelIcons.Core.Tests;

public class SmokeTests
{
    [Fact]
    public void CoreAssemblyIsLoadable()
    {
        Assert.NotNull(typeof(CoreInfo).Assembly);
    }
}
