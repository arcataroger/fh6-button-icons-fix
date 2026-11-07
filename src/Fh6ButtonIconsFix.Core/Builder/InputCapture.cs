namespace Fh6ButtonIconsFix.Core.Builder;

/// <summary>
/// Turns raw device states into single, deliberate presses. A shifter bounces between two buttons
/// for a moment and a dial sends very short pulses, so an input counts only when it is the only
/// active one for <see cref="StableTime"/> (hold), or when it was alone for its whole press and is
/// released (tap). Time is passed in, so there are no timers.
/// </summary>
public sealed class InputCapture
{
    public static readonly TimeSpan DefaultStableTime = TimeSpan.FromMilliseconds(150);

    private sealed class Press
    {
        public bool Tainted;
    }

    private readonly Dictionary<CapturedInput, Press> _presses = [];
    private readonly HashSet<CapturedInput> _captured = [];
    private CapturedInput? _solo;
    private TimeSpan _soloSince;

    public InputCapture(TimeSpan? stableTime = null) => StableTime = stableTime ?? DefaultStableTime;

    public TimeSpan StableTime { get; }

    /// <summary>
    /// Forgets everything. Inputs held in <paramref name="held"/> (the device state right now) are treated as
    /// captured, so a gear left engaged is not taken again until it is released and pressed again.
    /// </summary>
    public void Reset(InputState held)
    {
        _presses.Clear();
        _captured.Clear();
        _captured.UnionWith(ActiveInputs(held));
        _solo = null;
    }

    /// <summary>Feeds one reading. Returns the input when this reading completes a press, otherwise null.</summary>
    public CapturedInput? Update(InputState state, TimeSpan now)
    {
        var active = ActiveInputs(state);

        CapturedInput? result = null;

        // Tap: released after being alone for its whole press.
        foreach (var (input, press) in _presses.ToList())
        {
            if (active.Contains(input))
                continue;
            _presses.Remove(input);
            if (!press.Tainted && !_captured.Contains(input))
                result ??= input;
        }

        _captured.RemoveWhere(input => !active.Contains(input));

        foreach (var input in active)
            _presses.TryAdd(input, new Press());

        // A captured input that is still held does not count when deciding what is "the only input".
        var effective = active.Where(input => !_captured.Contains(input)).ToList();
        if (effective.Count > 1)
        {
            foreach (var input in effective)
                _presses[input].Tainted = true;
        }

        if (effective.Count == 1)
        {
            var single = effective[0];
            if (!Equals(_solo, single))
            {
                _solo = single;
                _soloSince = now;
            }

            if (result is null && now - _soloSince >= StableTime)
            {
                result = single;
                _captured.Add(single);
            }
        }
        else
        {
            _solo = null;
        }

        return result;
    }

    private static HashSet<CapturedInput> ActiveInputs(InputState state)
    {
        var active = new HashSet<CapturedInput>();
        foreach (var number in state.PressedButtons)
            active.Add(new ButtonInput(number));
        if (state.Pov != PovDirection.None)
            active.Add(new PovInput(state.Pov));
        return active;
    }
}
