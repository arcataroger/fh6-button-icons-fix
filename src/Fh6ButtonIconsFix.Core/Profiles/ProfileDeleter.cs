namespace Fh6ButtonIconsFix.Core.Profiles;

/// <summary>Deletes profiles made on this PC. Shipped profiles and folders outside the local root are never touched.</summary>
public static class ProfileDeleter
{
    /// <summary>
    /// Deletes the folder of a local profile. Throws <see cref="InvalidOperationException"/> for a shipped profile
    /// and <see cref="ArgumentException"/> when the folder is not a direct child of <paramref name="localRoot"/>.
    /// </summary>
    public static void DeleteLocal(WheelProfile profile, string localRoot)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Source != ProfileSource.Local)
            throw new InvalidOperationException("Only profiles made on this PC can be deleted.");

        var root = Path.GetFullPath(localRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var folder = Path.GetFullPath(profile.FolderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var parent = Path.GetDirectoryName(folder);
        if (parent is null || !string.Equals(parent, root, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The profile folder is not inside the local profiles folder.", nameof(profile));

        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }
}
