namespace Fh6ButtonIconsFix.Core.Archives;

/// <summary>The ZIP archive is malformed, unsupported, or violates the layout the game requires.</summary>
public sealed class ZipFormatException : Exception
{
    public ZipFormatException(string message) : base(message)
    {
    }
}
