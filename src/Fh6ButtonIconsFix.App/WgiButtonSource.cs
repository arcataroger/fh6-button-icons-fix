using Fh6ButtonIconsFix.Core.Builder;
using Windows.Gaming.Input;

namespace Fh6ButtonIconsFix.App;

/// <summary>
/// Reads one <see cref="RawGameController"/> through Windows.Gaming.Input, the same view of the device
/// the game has: button <c>index + 1</c> is the number the game shows, and the first switch is the D-pad.
/// </summary>
public sealed class WgiButtonSource : IButtonSource
{
    private readonly RawGameController _controller;
    private readonly bool[] _buttons;
    private readonly GameControllerSwitchPosition[] _switches;
    private readonly double[] _axes;

    public WgiButtonSource(RawGameController controller)
    {
        _controller = controller;
        _buttons = new bool[controller.ButtonCount];
        _switches = new GameControllerSwitchPosition[controller.SwitchCount];
        _axes = new double[controller.AxisCount];
    }

    public InputState Read()
    {
        try
        {
            _controller.GetCurrentReading(_buttons, _switches, _axes);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException or ObjectDisposedException)
        {
            return InputState.Idle; // the wheel was unplugged; the device list updates on its own
        }

        var pressed = new HashSet<int>();
        for (var i = 0; i < _buttons.Length; i++)
        {
            if (_buttons[i])
                pressed.Add(i + 1);
        }

        var pov = _switches.Length == 0 ? PovDirection.None : _switches[0] switch
        {
            GameControllerSwitchPosition.Up => PovDirection.Up,
            GameControllerSwitchPosition.Down => PovDirection.Down,
            GameControllerSwitchPosition.Left => PovDirection.Left,
            GameControllerSwitchPosition.Right => PovDirection.Right,
            _ => PovDirection.None, // centre and the diagonals
        };
        return new InputState(pressed, pov);
    }
}
