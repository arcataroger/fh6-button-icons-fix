using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Fh6WheelIcons.Core.Profiles;

/// <summary>Loads and validates wheel profiles as described in docs/profile-format.md.</summary>
public static partial class ProfileLoader
{
    public const int FormatVersion = 1;
    public const int MinIconSize = 100;
    public const int MaxButton = 128;
    public const string ProfileFileName = "profile.json";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();

    [GeneratedRegex("^[1-9][0-9]*$")]
    private static partial Regex ButtonKeyPattern();

    /// <summary>Loads every immediate subfolder of <paramref name="profilesRoot"/>, ordered by profile name.</summary>
    public static IReadOnlyList<ProfileLoadResult> LoadAll(string profilesRoot)
    {
        if (!Directory.Exists(profilesRoot))
            return [];

        return Directory.EnumerateDirectories(profilesRoot)
            .Select(Load)
            .OrderBy(r => r.Profile?.Name ?? r.FolderName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.FolderName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Loads one profile folder. Bad content never throws; it is reported in <see cref="ProfileLoadResult.Errors"/>.</summary>
    public static ProfileLoadResult Load(string profileFolder)
    {
        var folderPath = Path.GetFullPath(profileFolder);
        var folderName = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var errors = new List<string>();
        var profile = TryLoad(folderPath, folderName, errors);
        return new ProfileLoadResult(folderPath, folderName, errors.Count == 0 ? profile : null, errors);
    }

    private static WheelProfile? TryLoad(string folderPath, string folderName, List<string> errors)
    {
        JsonDocument document;
        try
        {
            var bytes = File.ReadAllBytes(Path.Combine(folderPath, ProfileFileName));
            document = JsonDocument.Parse(bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            errors.Add($"{ProfileFileName}: cannot read a valid JSON file ({ex.Message})");
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{ProfileFileName}: the root must be a JSON object");
                return null;
            }

            if (!root.TryGetProperty("formatVersion", out var version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var versionNumber))
            {
                errors.Add("formatVersion: required integer");
                return null;
            }

            if (versionNumber != FormatVersion)
            {
                errors.Add($"formatVersion: unsupported version {versionNumber}; this app reads version {FormatVersion}");
                return null;
            }

            var id = ReadId(root, folderName, errors);
            var name = ReadRequiredString(root, "name", errors);
            var authors = ReadAuthors(root, errors);
            var buttons = ReadButtons(root, folderPath, errors);
            var dpad = ReadDpad(root, errors);

            if (errors.Count > 0)
                return null;

            return new WheelProfile(id!, name!, authors!, buttons!, dpad!.Value, folderPath);
        }
    }

    private static string? ReadRequiredString(JsonElement parent, string key, List<string> errors, string? path = null)
    {
        path ??= key;
        if (!parent.TryGetProperty(key, out var element) || element.ValueKind != JsonValueKind.String)
        {
            errors.Add($"{path}: required string");
            return null;
        }

        var value = element.GetString()!;
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{path}: must not be blank");
            return null;
        }

        return value;
    }

    private static string? ReadId(JsonElement root, string folderName, List<string> errors)
    {
        if (!root.TryGetProperty("id", out var element) || element.ValueKind != JsonValueKind.String)
        {
            errors.Add("id: required string");
            return null;
        }

        var id = element.GetString()!;
        if (!IdPattern().IsMatch(id))
        {
            errors.Add($"id: \"{id}\" must use only lowercase letters, digits and single hyphens");
            return null;
        }

        if (!string.Equals(id, folderName, StringComparison.Ordinal))
        {
            errors.Add($"id: \"{id}\" must equal the folder name \"{folderName}\"");
            return null;
        }

        return id;
    }

    private static List<string>? ReadAuthors(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("authors", out var element) || element.ValueKind != JsonValueKind.Array)
        {
            errors.Add("authors: required array of names");
            return null;
        }

        var authors = new List<string>();
        var ok = true;
        var index = 0;
        foreach (var item in element.EnumerateArray())
        {
            var value = item.ValueKind == JsonValueKind.String ? item.GetString() : null;
            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add($"authors.{index}: must be a non-blank string");
                ok = false;
            }
            else
            {
                authors.Add(value);
            }

            index++;
        }

        if (index == 0)
        {
            errors.Add("authors: needs at least one name");
            return null;
        }

        return ok ? authors : null;
    }

    private static DpadMode? ReadDpad(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("dpad", out var element) || element.ValueKind != JsonValueKind.String)
        {
            errors.Add("dpad: required, \"game\" or \"none\"");
            return null;
        }

        switch (element.GetString())
        {
            case "game":
                return DpadMode.Game;
            case "none":
                return DpadMode.None;
            default:
                errors.Add($"dpad: \"{element.GetString()}\" is not valid; use \"game\" or \"none\"");
                return null;
        }
    }

    private static List<ProfileButton>? ReadButtons(JsonElement root, string folderPath, List<string> errors)
    {
        if (!root.TryGetProperty("buttons", out var element) || element.ValueKind != JsonValueKind.Object)
        {
            errors.Add("buttons: required object");
            return null;
        }

        var buttons = new List<ProfileButton>();
        var ok = true;
        var count = 0;
        foreach (var property in element.EnumerateObject())
        {
            count++;
            var key = property.Name;
            var path = $"buttons.{key}";
            if (!ButtonKeyPattern().IsMatch(key) || !int.TryParse(key, out var number) || number > MaxButton)
            {
                errors.Add($"{path}: the key must be a button number from 1 to {MaxButton}");
                ok = false;
                continue;
            }

            if (property.Value.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{path}: must be an object with \"label\" and \"icon\"");
                ok = false;
                continue;
            }

            var label = ReadRequiredString(property.Value, "label", errors, $"{path}.label");
            var icon = ReadRequiredString(property.Value, "icon", errors, $"{path}.icon");
            var iconPath = icon is null ? null : ValidateIcon(folderPath, icon, $"{path}.icon", errors);

            if (label is null || iconPath is null)
            {
                ok = false;
                continue;
            }

            buttons.Add(new ProfileButton(number, label, iconPath));
        }

        if (count == 0)
        {
            errors.Add("buttons: needs at least one entry");
            return null;
        }

        if (!ok)
            return null;

        buttons.Sort((a, b) => a.Number.CompareTo(b.Number));
        return buttons;
    }

    private static string? ValidateIcon(string folderPath, string icon, string path, List<string> errors)
    {
        if (Path.IsPathRooted(icon) || icon.StartsWith('/') || icon.StartsWith('\\'))
        {
            errors.Add($"{path}: must be a relative path inside the profile folder");
            return null;
        }

        string full;
        try
        {
            full = Path.GetFullPath(icon, folderPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add($"{path}: invalid path ({ex.Message})");
            return null;
        }

        var prefix = folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"{path}: must stay inside the profile folder");
            return null;
        }

        if (!File.Exists(full))
        {
            errors.Add($"{path}: file \"{icon}\" does not exist");
            return null;
        }

        var header = new byte[24];
        try
        {
            using var stream = File.OpenRead(full);
            if (stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length)
            {
                errors.Add($"{path}: not a PNG file");
                return null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors.Add($"{path}: cannot read the file ({ex.Message})");
            return null;
        }

        if (!header.AsSpan(0, 8).SequenceEqual(PngSignature)
            || BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8)) != 13
            || !header.AsSpan(12, 4).SequenceEqual("IHDR"u8))
        {
            errors.Add($"{path}: not a PNG file");
            return null;
        }

        var width = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(16));
        var height = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(20));
        if (width != height)
        {
            errors.Add($"{path}: the PNG must be square, but it is {width}x{height}");
            return null;
        }

        if (width < MinIconSize)
        {
            errors.Add($"{path}: the PNG must be at least {MinIconSize}x{MinIconSize}, but it is {width}x{height}");
            return null;
        }

        return full;
    }
}
