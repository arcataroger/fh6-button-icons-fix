using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Windows.Gaming.Input;

namespace ButtonProbe;

public partial class MainWindow : Window
{
    private const int MaxLogLines = 200;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly List<RawGameController> _controllers = [];

    private RawGameController? _selected;
    private bool[] _buttons = [];
    private GameControllerSwitchPosition[] _switches = [];
    private double[] _axes = [];
    private bool[] _lastButtons = [];
    private GameControllerSwitchPosition[] _lastSwitches = [];

    public MainWindow()
    {
        InitializeComponent();

        // These events fire on another thread; marshal to the dispatcher.
        RawGameController.RawGameControllerAdded += (_, controller) =>
            Dispatcher.BeginInvoke(() => OnControllerAdded(controller));
        RawGameController.RawGameControllerRemoved += (_, controller) =>
            Dispatcher.BeginInvoke(() => OnControllerRemoved(controller));

        Activated += (_, _) => Log("Window focused");
        Deactivated += (_, _) => Log("Window lost focus");

        _controllers.AddRange(RawGameController.RawGameControllers);
        RefreshList();

        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    private void OnControllerAdded(RawGameController controller)
    {
        if (!_controllers.Contains(controller))
        {
            _controllers.Add(controller);
        }
        Log($"Controller added: {Describe(controller)}");
        RefreshList();
    }

    private void OnControllerRemoved(RawGameController controller)
    {
        _controllers.Remove(controller);
        Log($"Controller removed: {controller.DisplayName}");
        RefreshList();
    }

    private static string Describe(RawGameController c) =>
        $"{c.DisplayName}  VID {c.HardwareVendorId:X4}  PID {c.HardwareProductId:X4}  " +
        $"buttons {c.ButtonCount}  switches {c.SwitchCount}  axes {c.AxisCount}";

    private void RefreshList()
    {
        var previous = _selected;
        ControllerList.Items.Clear();
        foreach (var controller in _controllers)
        {
            ControllerList.Items.Add(Describe(controller));
        }
        HintText.Visibility = _controllers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var index = previous is null ? -1 : _controllers.IndexOf(previous);
        if (index < 0 && _controllers.Count > 0)
        {
            index = 0;
        }
        ControllerList.SelectedIndex = index;
        if (index < 0)
        {
            Select(null);
        }
    }

    private void ControllerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var index = ControllerList.SelectedIndex;
        Select(index >= 0 && index < _controllers.Count ? _controllers[index] : null);
    }

    private void Select(RawGameController? controller)
    {
        if (ReferenceEquals(controller, _selected))
        {
            return;
        }
        _selected = controller;
        if (controller is null)
        {
            LiveText.Text = string.Empty;
            return;
        }
        _buttons = new bool[controller.ButtonCount];
        _switches = new GameControllerSwitchPosition[controller.SwitchCount];
        _axes = new double[controller.AxisCount];
        _lastButtons = new bool[_buttons.Length];
        _lastSwitches = new GameControllerSwitchPosition[_switches.Length];
        Array.Fill(_lastSwitches, GameControllerSwitchPosition.Center);
    }

    private void Poll()
    {
        if (_selected is null)
        {
            return;
        }

        try
        {
            _selected.GetCurrentReading(_buttons, _switches, _axes);
        }
        catch (Exception ex)
        {
            LiveText.Text = $"Read failed: {ex.Message}";
            return;
        }

        for (var i = 0; i < _buttons.Length; i++)
        {
            if (_buttons[i] != _lastButtons[i])
            {
                Log($"Button {i + 1} {(_buttons[i] ? "down" : "up")}");
                _lastButtons[i] = _buttons[i];
            }
        }
        for (var i = 0; i < _switches.Length; i++)
        {
            if (_switches[i] != _lastSwitches[i])
            {
                Log($"Switch {i + 1}: {_switches[i]}");
                _lastSwitches[i] = _switches[i];
            }
        }

        var pressed = new List<string>();
        for (var i = 0; i < _buttons.Length; i++)
        {
            if (_buttons[i])
            {
                pressed.Add((i + 1).ToString(CultureInfo.InvariantCulture));
            }
        }
        var lines = new List<string> { "Pressed: " + string.Join(", ", pressed) };
        for (var i = 0; i < _switches.Length; i++)
        {
            lines.Add($"Switch {i + 1}: {_switches[i]}");
        }
        lines.Add("Axes: " + string.Join("  ", _axes.Select((v, i) =>
            $"{i + 1}={v.ToString("0.00", CultureInfo.InvariantCulture)}")));
        LiveText.Text = string.Join(Environment.NewLine, lines);
    }

    private void Log(string message)
    {
        LogList.Items.Insert(0, $"{DateTime.Now:HH:mm:ss.fff}  {message}");
        while (LogList.Items.Count > MaxLogLines)
        {
            LogList.Items.RemoveAt(LogList.Items.Count - 1);
        }
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e) => LogList.Items.Clear();

    private void CopyLog_Click(object sender, RoutedEventArgs e)
    {
        if (LogList.Items.Count == 0)
        {
            return;
        }
        // Oldest first reads more naturally when pasted.
        var lines = LogList.Items.Cast<string>().Reverse();
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, lines));
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Clipboard briefly locked by another process; the user can click again.
        }
    }
}
