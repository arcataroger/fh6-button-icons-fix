using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Profiles;

/// <summary>What to do with the D-pad (POV switch 1) entry of the Settings list.</summary>
public enum DpadMode
{
    /// <summary>Show the game's own D-pad icons.</summary>
    Game,

    /// <summary>Leave the entry as text.</summary>
    None,
}

/// <summary>Where a profile was loaded from.</summary>
public enum ProfileSource
{
    /// <summary>The <c>profiles</c> folder that ships next to the app.</summary>
    Shipped,

    /// <summary>The <c>profiles</c> folder in the app's data folder.</summary>
    Local,
}

/// <summary>One button of a profile: its 1-based number, symbol id, display label and absolute PNG path.</summary>
public sealed record ProfileButton(int Number, string SymbolId, string Label, string IconPath);

/// <summary>A validated wheel profile. Buttons are sorted by number.</summary>
public sealed record WheelProfile(
    string Id,
    string Model,
    SymbolStyle Style,
    IReadOnlyList<string> Authors,
    string? GameVersion,
    int Confirmations,
    string? Issue,
    IReadOnlyList<ProfileButton> Buttons,
    DpadMode Dpad,
    string FolderPath,
    ProfileSource Source);

/// <summary>The outcome of loading one profile folder. <see cref="Profile"/> is null exactly when there are errors.</summary>
public sealed record ProfileLoadResult(
    string FolderPath,
    string FolderName,
    WheelProfile? Profile,
    IReadOnlyList<string> Errors,
    ProfileSource Source)
{
    public bool IsValid => Profile is not null;
}
