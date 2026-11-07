using Fh6ButtonIconsFix.Core.Install;

namespace Fh6ButtonIconsFix.App;

public enum StatusTone { Ready, Installed, Warning, Error, Busy }

public enum ActionKind { Browse, Install, Adopt, Restore, Retry, CreateProfile }

public sealed record StatusAction(ActionKind Kind, string Label, bool Enabled = true);

/// <summary>What the main window shows for the current state: wording, colour and the actions on offer.</summary>
public sealed record StatusPresentation(
    string Title,
    string Body,
    StatusTone Tone,
    StatusAction? Primary,
    StatusAction? Secondary,
    bool ShowVote = false)
{
    private const string RestoreLabel = "Restore original";

    /// <summary>The window state the presentation depends on. <paramref name="Status"/> is null while it is being checked.</summary>
    public sealed record Input(
        bool HasInstall,
        bool Busy,
        string? Progress,
        string? ErrorMessage,
        InstallStatus? Status,
        string? ProfileId,
        string? ProfileName,
        bool ProfileValid,
        bool NothingSelected = false,
        string? SelectedUnmappedName = null,
        bool InstalledProfileHasIssue = false);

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
        var vote = input.InstalledProfileHasIssue;

        // Nothing is selected, or the selected wheel has no mapping: the way forward is to pick a wheel or create
        // the profile. Other game states (a game update, a repair) keep their own status below, because they come first.
        if ((input.NothingSelected || input.SelectedUnmappedName is not null) && status.Kind is InstallStatusKind.Original or InstallStatusKind.Patched)
        {
            var restoreAction = status.Kind == InstallStatusKind.Patched ? new StatusAction(ActionKind.Restore, RestoreLabel, status.CanRestore) : null;
            var patchedNote = status.Kind == InstallStatusKind.Patched ? $"{Environment.NewLine}{status.ProfileName} icons are currently installed." : "";
            if (input.SelectedUnmappedName is { } name)
            {
                return new($"Your {name} isn't mapped yet",
                    $"Nobody has mapped the {name} buttons yet. Create its profile: press each button once, it takes about two minutes. You can then send it so other players get it too." + patchedNote,
                    StatusTone.Warning, new(ActionKind.CreateProfile, "Create profile"), restoreAction);
            }

            return new("Pick your wheel", "Connect your wheel, or pick it from the list." + patchedNote,
                StatusTone.Warning, new(ActionKind.Install, "Install icons", false), restoreAction);
        }

        switch (status.Kind)
        {
            case InstallStatusKind.Original:
                return new("Ready to install",
                    "Your game shows button numbers for your wheel. Install the icons to see the real buttons.",
                    StatusTone.Ready,
                    new(ActionKind.Install, "Install icons", status.CanApply && input.ProfileValid), null);

            case InstallStatusKind.Patched when status.ProfileId == input.ProfileId:
                return new("Icons installed", $"Forza Horizon 6 shows the {status.ProfileName} icons.",
                    StatusTone.Installed, null, new(ActionKind.Restore, RestoreLabel, status.CanRestore), vote);

            case InstallStatusKind.Patched:
                return new("Other icons installed",
                    "Install the selected mapping instead, or restore the original files.",
                    StatusTone.Installed,
                    new(ActionKind.Install, "Install icons", status.CanApply && input.ProfileValid),
                    new(ActionKind.Restore, RestoreLabel, status.CanRestore), vote);

            case InstallStatusKind.UnknownWithoutMarks:
                return new("The game was updated", status.Message, StatusTone.Warning,
                    new(ActionKind.Adopt, "Use current files as originals", status.CanAdopt), restore);

            default:
                return new("Game files need a repair", status.Message, StatusTone.Warning, null, restore);
        }
    }
}
