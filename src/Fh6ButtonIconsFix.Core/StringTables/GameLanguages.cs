using Fh6ButtonIconsFix.Core.Archives;

namespace Fh6ButtonIconsFix.Core.StringTables;

/// <summary>The four directions of a wheel's D-pad.</summary>
public enum DpadDirection
{
    Up,
    Down,
    Left,
    Right,
}

/// <summary>The input-name strings of one installed game language.</summary>
public sealed record LanguageTexts(string Code, IReadOnlyDictionary<string, string> Strings);

/// <summary>The languages found in the install, and a "{code}: {reason}" line for each one that could not be used.</summary>
public sealed record InstalledLanguages(IReadOnlyList<LanguageTexts> Languages, IReadOnlyList<string> Skipped);

/// <summary>Reads the input-name string tables of every language installed with the game.</summary>
public static class GameLanguages
{
    public const string TableEntry = "InputUINames.str";

    public static InstalledLanguages Read(string stringTablesFolder)
    {
        if (!Directory.Exists(stringTablesFolder))
            throw new DirectoryNotFoundException($"String tables folder not found: {stringTablesFolder}");

        var files = Directory.GetFiles(stringTablesFolder, "*.zip")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal);

        var languages = new List<LanguageTexts>();
        var skipped = new List<string>();
        foreach (var file in files)
        {
            // A 0-byte file is a language the install does not include.
            if (new FileInfo(file).Length == 0)
                continue;

            var code = Path.GetFileNameWithoutExtension(file);
            try
            {
                var zip = File.ReadAllBytes(file);
                var strings = StringTable.Parse(AlignedZip.ReadEntry(zip, TableEntry));
                var language = new LanguageTexts(code, strings);
                var missing = SettingsTexts.MissingKey(language);
                if (missing is not null)
                    skipped.Add($"{code}: missing key {missing}");
                else
                    languages.Add(language);
            }
            catch (Exception ex) when (ex is ZipFormatException or StringTableFormatException or IOException or InvalidDataException)
            {
                skipped.Add($"{code}: {ex.Message}");
            }
        }
        return new InstalledLanguages(languages, skipped);
    }
}
