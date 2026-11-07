namespace Fh6ButtonIconsFix.Core.Xaml;

/// <summary>A game XAML file cannot be patched: unexpected content, a missing or ambiguous anchor, or invalid output.</summary>
public sealed class XamlPatchException : Exception
{
    public XamlPatchException(string message) : base(message)
    {
    }
}
