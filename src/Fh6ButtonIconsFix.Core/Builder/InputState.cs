namespace Fh6ButtonIconsFix.Core.Builder;

/// <summary>The direction of the first POV (hat) switch. Diagonals are reported as <see cref="None"/>.</summary>
public enum PovDirection
{
    None,
    Up,
    Down,
    Left,
    Right,
}

/// <summary>What a device reports at one instant. Buttons are 1-based, like the numbers the game shows.</summary>
public sealed record InputState(IReadOnlySet<int> PressedButtons, PovDirection Pov)
{
    public static InputState Idle { get; } = new(new HashSet<int>(), PovDirection.None);
}

/// <summary>Reads the current state of the device the player picked.</summary>
public interface IButtonSource
{
    InputState Read();
}

/// <summary>One input the player can press: a numbered button or a POV direction.</summary>
public abstract record CapturedInput;

public sealed record ButtonInput(int Number) : CapturedInput;

public sealed record PovInput(PovDirection Direction) : CapturedInput;
