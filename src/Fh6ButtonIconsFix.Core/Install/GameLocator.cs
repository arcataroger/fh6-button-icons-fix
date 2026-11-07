using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Fh6ButtonIconsFix.Core.Install;

public enum GameStore
{
    Xbox,
    Steam,
    Manual,
}

/// <summary>A game install. <paramref name="ContentPath"/> holds forzahorizon6.exe and media/.</summary>
public sealed record GameInstall(string ContentPath, GameStore Store, string Version);

/// <summary>Finds the game on this PC (Xbox app and Steam) or validates a folder the user picked.</summary>
public static partial class GameLocator
{
    public const string UnknownVersion = "unknown";

    private const string ManifestName = "appxmanifest.xml";
    private const string GamingRootName = ".GamingRoot";

    public static bool IsGameFolder(string path)
    {
        try
        {
            return File.Exists(Path.Combine(path, GameFiles.ExeName))
                && GameFiles.Paths.All(p => File.Exists(GameFiles.ToDiskPath(path, p)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Accepts the Content folder itself or a parent folder that has a Content subfolder holding the game.</summary>
    public static GameInstall? FromFolder(string path, GameStore store)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        string full;
        try
        {
            full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        if (!IsGameFolder(full))
        {
            full = Path.Combine(full, "Content");
            if (!IsGameFolder(full))
                return null;
        }
        return new GameInstall(full, store, ReadVersion(full));
    }

    public static IReadOnlyList<GameInstall> Detect(IEnumerable<string>? driveRoots = null, IEnumerable<string>? steamRoots = null)
    {
        var found = new List<GameInstall>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(GameInstall? install)
        {
            if (install is not null && seen.Add(install.ContentPath))
                found.Add(install);
        }

        foreach (var root in driveRoots ?? DefaultDriveRoots())
        {
            foreach (var folder in GamingRootFolders(root))
            {
                foreach (var sub in SafeSubdirectories(folder))
                    Add(FromFolder(Path.Combine(sub, "Content"), GameStore.Xbox));
            }
        }

        foreach (var root in steamRoots ?? DefaultSteamRoots())
        {
            foreach (var library in SteamLibraries(root))
            {
                foreach (var sub in SafeSubdirectories(Path.Combine(library, "steamapps", "common")))
                {
                    if (IsGameFolder(sub))
                        Add(FromFolder(sub, GameStore.Steam));
                }
            }
        }
        return found;
    }

    private static string ReadVersion(string contentPath)
    {
        try
        {
            var document = XDocument.Load(Path.Combine(contentPath, ManifestName));
            var version = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "Identity")?.Attribute("Version")?.Value;
            return string.IsNullOrWhiteSpace(version) ? UnknownVersion : version;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return UnknownVersion;
        }
    }

    private static IEnumerable<string> DefaultDriveRoots()
    {
        try
        {
            return DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
                .Select(d => d.RootDirectory.FullName)
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static IEnumerable<string> DefaultSteamRoots()
    {
        var roots = new List<string>();
        var registry = SteamPathFromRegistry();
        if (!string.IsNullOrWhiteSpace(registry))
            roots.Add(registry);
        roots.Add(@"C:\Program Files (x86)\Steam");
        return roots;
    }

    private static string? SteamPathFromRegistry()
    {
        if (!OperatingSystem.IsWindows())
            return null;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            return key?.GetValue("SteamPath") as string;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads the folders listed in a .GamingRoot file: "RGBX", u32 count, then NUL-terminated UTF-16LE relative paths.</summary>
    private static List<string> GamingRootFolders(string driveRoot)
    {
        var folders = new List<string>();
        try
        {
            var file = Path.Combine(driveRoot, GamingRootName);
            if (!File.Exists(file))
                return folders;
            var data = File.ReadAllBytes(file);
            if (data.Length < 8 || data[0] != 'R' || data[1] != 'G' || data[2] != 'B' || data[3] != 'X')
                return folders;

            var count = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4));
            var position = 8;
            for (uint i = 0; i < count && position + 2 <= data.Length; i++)
            {
                var start = position;
                while (position + 2 <= data.Length && (data[position] != 0 || data[position + 1] != 0))
                    position += 2;
                if (position + 2 > data.Length)
                    break; // not terminated: malformed
                var relative = Encoding.Unicode.GetString(data, start, position - start);
                position += 2;
                if (relative.Length > 0)
                    folders.Add(Path.Combine(driveRoot, relative));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // An unreadable or malformed file just means no Xbox games from this drive.
        }
        return folders;
    }

    private static List<string> SteamLibraries(string steamRoot)
    {
        var libraries = new List<string> { steamRoot };
        try
        {
            var file = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            if (File.Exists(file))
            {
                foreach (Match match in VdfPath().Matches(File.ReadAllText(file)))
                    libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Fall back to the Steam root alone.
        }
        return libraries;
    }

    private static string[] SafeSubdirectories(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetDirectories(folder) : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    [GeneratedRegex("\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex VdfPath();
}
