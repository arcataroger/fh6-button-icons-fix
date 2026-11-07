using System.Windows.Threading;
using Windows.Gaming.Input;

namespace Fh6ButtonIconsFix.App;

/// <summary>A game controller Windows lists. The game sees wheels the same way: by number, never by model.</summary>
public sealed record WheelDevice(string Id, string Name, ushort Vid, ushort Pid, RawGameController Controller)
{
    public override string ToString() => Name;
}

/// <summary>
/// The game controllers currently connected. <see cref="Changed"/> is raised on the UI thread when one is
/// added or removed. Windows may list a wheel only after its first input, so the list can lag behind.
/// </summary>
public sealed class ConnectedWheels : IDisposable
{
    private readonly Dispatcher _dispatcher;

    public ConnectedWheels(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        try
        {
            RawGameController.RawGameControllerAdded += OnChanged;
            RawGameController.RawGameControllerRemoved += OnChanged;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            // Without Windows.Gaming.Input the list stays empty and the builder explains it.
        }
    }

    public event EventHandler? Changed;

    public IReadOnlyList<WheelDevice> List()
    {
        try
        {
            return RawGameController.RawGameControllers
                .Select(c => new WheelDevice(
                    c.NonRoamableId,
                    string.IsNullOrWhiteSpace(c.DisplayName) ? "Game controller" : c.DisplayName,
                    c.HardwareVendorId,
                    c.HardwareProductId,
                    c))
                .ToList();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return [];
        }
    }

    // These events arrive on a worker thread.
    private void OnChanged(object? sender, RawGameController controller) =>
        _dispatcher.BeginInvoke(() => Changed?.Invoke(this, EventArgs.Empty));

    public void Dispose()
    {
        try
        {
            RawGameController.RawGameControllerAdded -= OnChanged;
            RawGameController.RawGameControllerRemoved -= OnChanged;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
        }
    }
}
