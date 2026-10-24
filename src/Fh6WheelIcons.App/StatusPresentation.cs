using Fh6WheelIcons.Core.Install;

namespace Fh6WheelIcons.App;

public enum StatusTone { Ready, Installed, Warning, Error, Busy }

public enum ActionKind { Browse, Install, Adopt, Restore, Retry }

public sealed record StatusAction(ActionKind Kind, string Label, bool Enabled = true);

/// <summary>What the main window shows for the current state: wording, colour and the actions on offer.</summary>
public sealed record StatusPresentation(
    string Title,
    string Body,
    StatusTone Tone,
    StatusAction? Primary,
    StatusAction? Secondary)
{
    private const string RestoreLabel = "Restore original game files";

    /// <summary>The window state the presentation depends on. <paramref name="Status"/> is null while it is being checked.</summary>
    public sealed record Input(
        bool HasInstall,
        bool Busy,
        string? Progress,
        string? ErrorMessage,
        InstallStatus? Status,
        string? ProfileId,
        string? ProfileName,
        bool ProfileValid);

    public static StatusPresentation From(Input input)
    {
        if (input.Busy)
            return new("Working…", input.Progress ?? "", StatusTone.Busy, null, null);

        if (!input.HasInstall)
        {
            return new("Forza Horizon 6 not found", "Click Browse… under Game and pick the game's Content folder.",
                StatusTone.Warning, new(ActionKind.Browse, "Find game folder"), null);
        }

        if (input.ErrorMessage is not null)
        {
            return new("Something went wrong", input.ErrorMessage, StatusTone.Error,
                new(ActionKind.Retry, "Check again"), null);
        }

        if (input.Status is not { } status)
            return new("Checking…", "Looking at your game files.", StatusTone.Busy, null, null);

        var restore = status.CanRestore ? new StatusAction(ActionKind.Restore, RestoreLabel) : null;
        var profileName = input.ProfileName ?? "";
        switch (status.Kind)
        {
            case InstallStatusKind.Original:
                return new("Ready to install",
                    "Your game shows button numbers for your wheel. Install the icons to see the real buttons.",
                    StatusTone.Ready,
                    new(ActionKind.Install, "Install icons", status.CanApply && input.ProfileValid), null);

            case InstallStatusKind.Patched when status.ProfileId == input.ProfileId:
                return new("Icons installed", $"Forza Horizon 6 shows the {status.ProfileName} icons.",
                    StatusTone.Installed, null, new(ActionKind.Restore, RestoreLabel, status.CanRestore));

            case InstallStatusKind.Patched:
                return new($"{status.ProfileName} icons installed",
                    $"Install the {profileName} icons instead, or restore the original files.",
                    StatusTone.Installed,
                    new(ActionKind.Install, $"Install {profileName} icons", status.CanApply && input.ProfileValid),
                    new(ActionKind.Restore, RestoreLabel, status.CanRestore));

            case InstallStatusKind.UnknownWithoutMarks:
                return new("The game was updated", status.Message, StatusTone.Warning,
                    new(ActionKind.Adopt, "Use current files as originals", status.CanAdopt), restore);

            default:
                return new("Game files need a repair", status.Message, StatusTone.Warning, null, restore);
        }
    }
}
