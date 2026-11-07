using System.Globalization;
using System.Text.Json;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Catalog;

/// <summary>A USB vendor and product id pair.</summary>
public sealed record UsbId(ushort Vid, ushort Pid);

/// <summary>One wheel model of the catalog.</summary>
public sealed record CatalogModel(string Model, SymbolStyle Style, string Platforms, IReadOnlyList<UsbId> Usb)
{
    public string DisplayName => $"{Model} ({Platforms})";
}

/// <summary>The outcome of loading the catalog. <see cref="Catalog"/> is null exactly when there are errors.</summary>
public sealed record CatalogLoadResult(WheelCatalog? Catalog, IReadOnlyList<string> Errors);

/// <summary>A catalog model (or an off-catalog wheel name) with the profiles that map it, official mapping first.</summary>
public sealed record CatalogEntry(string DisplayName, CatalogModel? Model, IReadOnlyList<WheelProfile> Mappings);

/// <summary>Profiles grouped by wheel: the wheels that have a mapping and the catalog models that have none.</summary>
public sealed record CatalogView(IReadOnlyList<CatalogEntry> Mapped, IReadOnlyList<CatalogEntry> NotMapped);

/// <summary>The list of known wheel models (catalog.json), used for detection and for grouping profiles.</summary>
public sealed class WheelCatalog
{
    public const string FileName = "catalog.json";

    private WheelCatalog(IReadOnlyList<CatalogModel> models) => Models = models;

    /// <summary>A catalog with no models, used when catalog.json cannot be loaded.</summary>
    public static WheelCatalog Empty => new([]);

    /// <summary>Models in file order.</summary>
    public IReadOnlyList<CatalogModel> Models { get; }

    /// <summary>Loads and validates the catalog file. Bad content never throws; it is reported in the errors.</summary>
    public static CatalogLoadResult Load(string path)
    {
        var errors = new List<string>();
        var models = TryLoad(path, errors);
        if (errors.Count == 0 && models is not null)
        {
            AppLog.Info("catalog", $"Loaded {models.Count} catalog models from {path}");
            return new CatalogLoadResult(new WheelCatalog(models), errors);
        }

        AppLog.Error("catalog", $"Could not load the catalog {path}: {string.Join(" | ", errors)}");
        return new CatalogLoadResult(null, errors);
    }

    private static List<CatalogModel>? TryLoad(string path, List<string> errors)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(File.ReadAllBytes(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            errors.Add($"{FileName}: {ex.Message}");
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array)
            {
                errors.Add("$: must be an array");
                return null;
            }

            var models = new List<CatalogModel>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var index = 0;
            foreach (var item in root.EnumerateArray())
            {
                var model = ReadModel(item, $"[{index}]", errors);
                if (model is not null)
                {
                    if (!names.Add(model.DisplayName))
                        errors.Add($"[{index}]: duplicate display name '{model.DisplayName}'");
                    models.Add(model);
                }

                index++;
            }

            return models;
        }
    }

    private static CatalogModel? ReadModel(JsonElement item, string path, List<string> errors)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"{path}: must be an object");
            return null;
        }

        var before = errors.Count;
        var model = ReadText(item, "model", path, errors);
        var platforms = ReadText(item, "platforms", path, errors);

        var style = default(SymbolStyle);
        if (!item.TryGetProperty("style", out var styleElement) || styleElement.ValueKind != JsonValueKind.String
            || !SymbolStyles.TryParse(styleElement.GetString(), out style))
        {
            errors.Add($"{path}.style: must be \"playstation\" or \"xbox\"");
        }

        var usb = new List<UsbId>();
        if (!item.TryGetProperty("usb", out var usbElement) || usbElement.ValueKind != JsonValueKind.Array)
        {
            errors.Add($"{path}.usb: must be an array");
        }
        else
        {
            var i = 0;
            foreach (var entry in usbElement.EnumerateArray())
            {
                var entryPath = $"{path}.usb[{i}]";
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"{entryPath}: must be an object");
                }
                else
                {
                    var vid = ReadHex(entry, "vid", entryPath, errors);
                    var pid = ReadHex(entry, "pid", entryPath, errors);
                    if (vid is { } v && pid is { } p)
                        usb.Add(new UsbId(v, p));
                }

                i++;
            }
        }

        return errors.Count == before ? new CatalogModel(model!, style, platforms!, usb) : null;
    }

    private static string? ReadText(JsonElement item, string name, string path, List<string> errors)
    {
        if (item.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
            return element.GetString()!.Trim();

        errors.Add($"{path}.{name}: must be a non-blank string");
        return null;
    }

    private static ushort? ReadHex(JsonElement entry, string name, string path, List<string> errors)
    {
        if (entry.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String
            && element.GetString() is { Length: 4 } text
            && ushort.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
            return value;

        errors.Add($"{path}.{name}: must be exactly 4 hex digits");
        return null;
    }

    /// <summary>The first model, in file order, that lists this USB id.</summary>
    public CatalogModel? FindByUsb(ushort vid, ushort pid) =>
        Models.FirstOrDefault(m => m.Usb.Any(u => u.Vid == vid && u.Pid == pid));

    public CatalogModel? FindByDisplayName(string name) =>
        Models.FirstOrDefault(m => string.Equals(m.DisplayName, name, StringComparison.OrdinalIgnoreCase));

    public static string DefaultPlatforms(SymbolStyle style) => style switch
    {
        SymbolStyle.PlayStation => "PC, PS4, PS5",
        SymbolStyle.Xbox => "PC, Xbox One, Xbox Series X|S",
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    /// <summary>The display name for a wheel outside the catalog.</summary>
    public static string NameWithPlatforms(string model, SymbolStyle style) => $"{model} ({DefaultPlatforms(style)})";

    /// <summary>Most confirmations first, then shipped before local, then id. The first one is the official mapping.</summary>
    public static IReadOnlyList<WheelProfile> OrderMappings(IEnumerable<WheelProfile> profiles) =>
        profiles
            .OrderByDescending(p => p.Confirmations)
            .ThenBy(p => p.Source == ProfileSource.Shipped ? 0 : 1)
            .ThenBy(p => p.Id, StringComparer.Ordinal)
            .ToList();

    public CatalogView Group(IEnumerable<WheelProfile> profiles)
    {
        var groups = profiles
            .GroupBy(p => p.Model, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => OrderMappings(g), StringComparer.OrdinalIgnoreCase);

        var mapped = new List<CatalogEntry>();
        var notMapped = new List<CatalogEntry>();
        foreach (var model in Models)
        {
            if (groups.Remove(model.DisplayName, out var mappings))
                mapped.Add(new CatalogEntry(model.DisplayName, model, mappings));
            else
                notMapped.Add(new CatalogEntry(model.DisplayName, model, []));
        }

        foreach (var (name, mappings) in groups)
            mapped.Add(new CatalogEntry(name, null, mappings));

        return new CatalogView(
            mapped.OrderBy(e => e.DisplayName, StringComparer.OrdinalIgnoreCase).ToList(),
            notMapped.OrderBy(e => e.DisplayName, StringComparer.OrdinalIgnoreCase).ToList());
    }
}
