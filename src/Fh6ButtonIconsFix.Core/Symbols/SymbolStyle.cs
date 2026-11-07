namespace Fh6ButtonIconsFix.Core.Symbols;

/// <summary>The button-art style a profile picks for the face roles.</summary>
public enum SymbolStyle
{
    PlayStation,
    Xbox,
}

/// <summary>Conversion between <see cref="SymbolStyle"/> and the lowercase id profiles store.</summary>
public static class SymbolStyles
{
    public static string ToId(SymbolStyle style) => style switch
    {
        SymbolStyle.PlayStation => "playstation",
        SymbolStyle.Xbox => "xbox",
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    public static bool TryParse(string? id, out SymbolStyle style)
    {
        switch (id)
        {
            case "playstation": style = SymbolStyle.PlayStation; return true;
            case "xbox": style = SymbolStyle.Xbox; return true;
            default: style = default; return false;
        }
    }
}
