namespace Fh6ButtonIconsFix.Core.Symbols;

/// <summary>The built-in symbols and where their art lives under the shipped <c>symbols</c> folder.</summary>
public sealed class SymbolSet
{
    public const string FolderName = "symbols";

    private readonly string _root;

    /// <param name="rootFolder">The folder that contains <c>playstation/</c>, <c>xbox/</c> and <c>common/</c>.</param>
    public SymbolSet(string rootFolder) => _root = rootFolder;

    private static Symbol Both(string id, SymbolGroup group, string label) => new(id, group, label, label);

    public static IReadOnlyList<Symbol> All { get; } =
    [
        new("cross", SymbolGroup.Face, "Cross", "A"),
        new("circle", SymbolGroup.Face, "Circle", "B"),
        new("square", SymbolGroup.Face, "Square", "X"),
        new("triangle", SymbolGroup.Face, "Triangle", "Y"),
        new("l1", SymbolGroup.Face, "L1", "LB"),
        new("r1", SymbolGroup.Face, "R1", "RB"),
        new("l2", SymbolGroup.Face, "L2", "LT"),
        new("r2", SymbolGroup.Face, "R2", "RT"),
        new("l3", SymbolGroup.Face, "L3", "LS"),
        new("r3", SymbolGroup.Face, "R3", "RS"),
        new("share", SymbolGroup.Face, "SHARE", "View"),
        new("options", SymbolGroup.Face, "OPTIONS", "Menu"),
        new("home", SymbolGroup.Face, "PS", "Xbox"),
        Both("plus", SymbolGroup.Common, "Plus"),
        Both("minus", SymbolGroup.Common, "Minus"),
        Both("dial-cw", SymbolGroup.Common, "Dial clockwise"),
        Both("dial-ccw", SymbolGroup.Common, "Dial counter-clockwise"),
        Both("dial-press", SymbolGroup.Common, "Dial press"),
        Both("dpad-up", SymbolGroup.Common, "D-pad up"),
        Both("dpad-down", SymbolGroup.Common, "D-pad down"),
        Both("dpad-left", SymbolGroup.Common, "D-pad left"),
        Both("dpad-right", SymbolGroup.Common, "D-pad right"),
        Both("gear-1", SymbolGroup.Shifter, "1st gear"),
        Both("gear-2", SymbolGroup.Shifter, "2nd gear"),
        Both("gear-3", SymbolGroup.Shifter, "3rd gear"),
        Both("gear-4", SymbolGroup.Shifter, "4th gear"),
        Both("gear-5", SymbolGroup.Shifter, "5th gear"),
        Both("gear-6", SymbolGroup.Shifter, "6th gear"),
        Both("gear-7", SymbolGroup.Shifter, "7th gear"),
        Both("gear-r", SymbolGroup.Shifter, "Reverse"),
        Both("enter", SymbolGroup.Extra, "Enter"),
        Both("back", SymbolGroup.Extra, "Back"),
        Both("horn", SymbolGroup.Extra, "Horn"),
        Both("star", SymbolGroup.Extra, "Star"),
        Both("num-1", SymbolGroup.Extra, "Button 1"),
        Both("num-2", SymbolGroup.Extra, "Button 2"),
        Both("num-3", SymbolGroup.Extra, "Button 3"),
        Both("num-4", SymbolGroup.Extra, "Button 4"),
        Both("num-5", SymbolGroup.Extra, "Button 5"),
        Both("num-6", SymbolGroup.Extra, "Button 6"),
    ];

    public static bool TryGet(string id, out Symbol symbol)
    {
        symbol = All.FirstOrDefault(s => s.Id == id)!;
        return symbol is not null;
    }

    /// <summary>The PNG for a symbol: face symbols use the style folder, all others <c>common</c>.</summary>
    public string PngPath(string id, SymbolStyle style)
    {
        if (!TryGet(id, out var symbol))
            throw new ArgumentException($"Unknown symbol id '{id}'.", nameof(id));
        var folder = symbol.Group == SymbolGroup.Face ? SymbolStyles.ToId(style) : "common";
        return Path.Combine(_root, folder, id + ".png");
    }
}
