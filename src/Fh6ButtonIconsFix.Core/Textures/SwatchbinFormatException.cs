namespace Fh6ButtonIconsFix.Core.Textures;

/// <summary>The .swatchbin data is malformed or is not the single-mip BC7 layout the game uses.</summary>
public sealed class SwatchbinFormatException : Exception
{
    public SwatchbinFormatException(string message) : base(message)
    {
    }
}
