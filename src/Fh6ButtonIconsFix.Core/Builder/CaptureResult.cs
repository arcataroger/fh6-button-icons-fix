namespace Fh6ButtonIconsFix.Core.Builder;

/// <summary>What the player did for one symbol: pressed a button, moved the D-pad, or skipped it.</summary>
public abstract record CaptureResult
{
    /// <summary>Short text for the UI, such as "Button 3" or "D-pad up".</summary>
    public abstract string Describe();

    public static CaptureResult FromInput(CapturedInput input) => input switch
    {
        ButtonInput b => new ButtonResult(b.Number),
        PovInput p => new PovResult(p.Direction),
        _ => throw new ArgumentOutOfRangeException(nameof(input)),
    };
}

public sealed record ButtonResult(int Number) : CaptureResult
{
    public override string Describe() => $"Button {Number}";
}

public sealed record PovResult(PovDirection Direction) : CaptureResult
{
    public override string Describe() => $"D-pad {Direction.ToString().ToLowerInvariant()}";
}

public sealed record SkippedResult : CaptureResult
{
    public static SkippedResult Instance { get; } = new();

    public override string Describe() => "Skipped";
}

/// <summary>An extra button (not in the standard list) with the symbol the player picked for it.</summary>
public sealed record ExtraButton(int Number, string SymbolId);
