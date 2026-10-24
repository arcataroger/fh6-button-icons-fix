namespace Fh6WheelIcons.Core.Profiles;

/// <summary>What to do with the D-pad (POV switch 1) entry of the Settings list.</summary>
public enum DpadMode
{
    /// <summary>Show the game's own D-pad icons.</summary>
    Game,

    /// <summary>Leave the entry as text.</summary>
    None,
}

/// <summary>One button of a profile: its 1-based number, display label and absolute icon path.</summary>
public sealed record ProfileButton(int Number, string Label, string IconPath);

/// <summary>A validated wheel profile. Buttons are sorted by number.</summary>
public sealed record WheelProfile(
    string Id,
    string Name,
    IReadOnlyList<string> Authors,
    IReadOnlyList<ProfileButton> Buttons,
    DpadMode Dpad,
    string FolderPath);

/// <summary>The outcome of loading one profile folder. <see cref="Profile"/> is null exactly when there are errors.</summary>
public sealed record ProfileLoadResult(
    string FolderPath,
    string FolderName,
    WheelProfile? Profile,
    IReadOnlyList<string> Errors)
{
    public bool IsValid => Profile is not null;
}
