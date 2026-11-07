namespace Fh6ButtonIconsFix.Core.Install;

public enum InstallStatusKind
{
    Original,
    Patched,
    UnknownWithMarks,
    UnknownWithoutMarks,
}

/// <summary>What state the three game files are in and which actions are allowed.</summary>
public sealed record InstallStatus(
    InstallStatusKind Kind,
    string? ProfileId,
    string? ProfileName,
    string Message,
    bool CanApply,
    bool CanRestore,
    bool CanAdopt);
