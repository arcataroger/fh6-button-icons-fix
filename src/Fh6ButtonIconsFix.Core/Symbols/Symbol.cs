namespace Fh6ButtonIconsFix.Core.Symbols;

/// <summary>Where a symbol is listed. Only <see cref="Face"/> symbols have separate art per style.</summary>
public enum SymbolGroup
{
    Face,
    Common,
    Shifter,
    Extra,
}

/// <summary>One built-in symbol a profile can assign to a wheel button.</summary>
public sealed record Symbol(string Id, SymbolGroup Group, string PlayStationLabel, string XboxLabel)
{
    public string Label(SymbolStyle style) => style == SymbolStyle.Xbox ? XboxLabel : PlayStationLabel;
}
