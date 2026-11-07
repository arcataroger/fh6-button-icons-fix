using Fh6ButtonIconsFix.Core.Builder;

namespace Fh6ButtonIconsFix.Core.Tests.Builder;

internal sealed class FakeButtonSource : IButtonSource
{
    public HashSet<int> Buttons { get; } = [];

    public PovDirection Pov { get; set; }

    public InputState Read() => new(new HashSet<int>(Buttons), Pov);

    public void Release()
    {
        Buttons.Clear();
        Pov = PovDirection.None;
    }
}
