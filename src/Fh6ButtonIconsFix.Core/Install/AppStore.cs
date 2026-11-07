using System.Text.Json;

namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>The state.json document.</summary>
public sealed class StoreState
{
    public int FormatVersion { get; set; } = AppStore.FormatVersion;
    public string? LastGameFolder { get; set; }

    /// <summary>The day the player confirmed the Forza Support FAQ warning; null until then.</summary>
    public DateOnly? FaqAcknowledgedOn { get; set; }

    public Dictionary<string, InstallRecord> Installs { get; set; } = [];
}

/// <summary>What the tool knows about one game install.</summary>
public sealed class InstallRecord
{
    public string Version { get; set; } = "";
    public string BackupId { get; set; } = "";

    /// <summary>Relative path to SHA-256 of the backed-up original file.</summary>
    public Dictionary<string, string> Original { get; set; } = [];

    public List<PatchedSet> Patched { get; set; } = [];

    /// <summary>Every hash the tool ever wrote into the install; never cleared.</summary>
    public List<string> Written { get; set; } = [];
}

/// <summary>The three file hashes produced by applying one profile.</summary>
public sealed class PatchedSet
{
    public string ProfileId { get; set; } = "";
    public string ProfileName { get; set; } = "";
    public Dictionary<string, string> Files { get; set; } = [];
}

/// <summary>The tool's own data folder: state.json, backups of the original game files and temporary build output.</summary>
public sealed class AppStore
{
    public const int FormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public AppStore(string rootFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootFolder);
        RootFolder = rootFolder;
    }

    public static string DefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "fh6-button-icons-fix");

    // The pre-0.3.0 data folder name, kept only so MigrateLegacyRoot can move it.
    public static string LegacyDefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "fh6-wheel-icons");

    /// <summary>
    /// Moves the old data folder to the new location when only the old one exists. Returns true if it moved;
    /// in every other case nothing is touched and it returns false. IO errors propagate to the caller.
    /// </summary>
    public static bool MigrateLegacyRoot(string oldRoot, string newRoot)
    {
        if (!Directory.Exists(oldRoot) || Directory.Exists(newRoot) || File.Exists(newRoot))
            return false;

        Directory.Move(oldRoot, newRoot);
        return true;
    }

    public string RootFolder { get; }

    private string StatePath => Path.Combine(RootFolder, "state.json");

    public string? LastGameFolder
    {
        get => Load().LastGameFolder;
        set
        {
            var state = Load();
            state.LastGameFolder = value;
            Save(state);
        }
    }

    public DateOnly? FaqAcknowledgedOn
    {
        get => Load().FaqAcknowledgedOn;
        set
        {
            var state = Load();
            state.FaqAcknowledgedOn = value;
            Save(state);
        }
    }

    /// <summary>The key of an install in <see cref="StoreState.Installs"/>.</summary>
    public static string InstallKey(GameInstall install) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(install.ContentPath)).ToUpperInvariant();

    public string BackupFolder(string backupId) => Path.Combine(RootFolder, "backups", backupId);

    public string CreateWorkFolder()
    {
        var folder = Path.Combine(RootFolder, "work", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>Loads the state; a missing file is an empty state, a damaged one is an error (never silently discarded).</summary>
    public StoreState Load()
    {
        if (!File.Exists(StatePath))
            return new StoreState();

        try
        {
            var state = JsonSerializer.Deserialize<StoreState>(File.ReadAllText(StatePath), JsonOptions)
                ?? throw new JsonException("The file is empty.");
            Validate(state);
            return state;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            throw new InstallException(
                $"The tool's data file is damaged ({ex.Message}). Fix or delete {StatePath} after checking the backups folder next to it.",
                ex);
        }
    }

    /// <summary>Saves atomically: write a temporary file, then replace state.json.</summary>
    public void Save(StoreState state)
    {
        Directory.CreateDirectory(RootFolder);
        var temp = StatePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(temp, StatePath, overwrite: true);
    }

    private static void Validate(StoreState state)
    {
        if (state.FormatVersion != FormatVersion)
            throw new InvalidDataException($"unsupported formatVersion {state.FormatVersion}");
        state.Installs ??= [];
        foreach (var (key, record) in state.Installs)
        {
            if (record is null || record.Original is null || record.Patched is null || record.Written is null
                || string.IsNullOrEmpty(record.BackupId)
                || GameFiles.Paths.Any(p => !record.Original.ContainsKey(p))
                || record.Patched.Any(s => s is null || s.Files is null || GameFiles.Paths.Any(p => !s.Files.ContainsKey(p))))
            {
                throw new InvalidDataException($"the record for '{key}' is incomplete");
            }
        }
    }
}
