namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>A failed install operation. The message is meant to be shown to the user.</summary>
public sealed class InstallException : Exception
{
    public InstallException(string message, Exception? inner = null, bool accessDenied = false)
        : base(message, inner)
    {
        AccessDenied = accessDenied;
    }

    /// <summary>True when the failure was a permission error, so the UI can suggest running as administrator.</summary>
    public bool AccessDenied { get; }
}
