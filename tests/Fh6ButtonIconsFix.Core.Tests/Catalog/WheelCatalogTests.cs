using Fh6ButtonIconsFix.Core.Catalog;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Tests.Catalog;

public sealed class WheelCatalogTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "fh6bif-catalog-" + Guid.NewGuid().ToString("N"));

    public WheelCatalogTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Write(string json)
    {
        var path = Path.Combine(_folder, "catalog.json");
        File.WriteAllText(path, json);
        return path;
    }

    private WheelCatalog LoadValid(string json)
    {
        var result = WheelCatalog.Load(Write(json));
        Assert.True(result.Catalog is not null, string.Join(Environment.NewLine, result.Errors));
        return result.Catalog!;
    }

    private IReadOnlyList<string> LoadErrors(string json)
    {
        var result = WheelCatalog.Load(Write(json));
        Assert.Null(result.Catalog);
        Assert.NotEmpty(result.Errors);
        return result.Errors;
    }

    private const string Sample = """
        [
          { "model": "Rim", "style": "playstation", "platforms": "PC, PS4", "usb": [{ "vid": "0EEB", "pid": "0001" }] },
          { "model": "Base", "style": "xbox", "platforms": "PC, Xbox One", "usb": [{ "vid": "0eeb", "pid": "0001" }, { "vid": "046d", "pid": "c24f" }] },
          { "model": "Empty", "style": "xbox", "platforms": "PC", "usb": [] }
        ]
        """;

    private static WheelProfile Profile(string id, string model, int confirmations = 0, ProfileSource source = ProfileSource.Shipped) =>
        new(id, model, SymbolStyle.PlayStation, ["author"], null, confirmations, null, [], DpadMode.Game, id, source);

    [Fact]
    public void Load_ValidFile_KeepsFileOrderAndParsesFields()
    {
        var catalog = LoadValid(Sample);

        Assert.Equal(["Rim (PC, PS4)", "Base (PC, Xbox One)", "Empty (PC)"], catalog.Models.Select(m => m.DisplayName));
        Assert.Equal(SymbolStyle.Xbox, catalog.Models[1].Style);
        Assert.Equal(new UsbId(0x0eeb, 0x0001), catalog.Models[0].Usb[0]);
        Assert.Empty(catalog.Models[2].Usb);
    }

    [Fact]
    public void Empty_HasNoModelsAndGroupsProfilesAsMapped()
    {
        var catalog = WheelCatalog.Empty;

        Assert.Empty(catalog.Models);
        Assert.Null(catalog.FindByUsb(0x046d, 0xc24f));
        var view = catalog.Group([Profile("a", "Own wheel (PC)")]);
        Assert.Equal(["Own wheel (PC)"], view.Mapped.Select(e => e.DisplayName));
        Assert.Empty(view.NotMapped);
    }

    [Fact]
    public void Load_MissingFile_ReportsError()
    {
        var result = WheelCatalog.Load(Path.Combine(_folder, "nope.json"));

        Assert.Null(result.Catalog);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Load_InvalidJson_ReportsError() => Assert.Single(LoadErrors("[ {"));

    [Fact]
    public void Load_RootNotArray_ReportsError() =>
        Assert.Contains(LoadErrors("{}"), e => e.StartsWith("$:", StringComparison.Ordinal));

    [Fact]
    public void Load_EntryNotObject_ReportsPath() =>
        Assert.Contains("[0]: must be an object", LoadErrors("[1]"));

    [Theory]
    [InlineData("""{ "style": "xbox", "platforms": "PC", "usb": [] }""", "[0].model")]
    [InlineData("""{ "model": "  ", "style": "xbox", "platforms": "PC", "usb": [] }""", "[0].model")]
    [InlineData("""{ "model": "A", "style": "xbox", "usb": [] }""", "[0].platforms")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": " ", "usb": [] }""", "[0].platforms")]
    [InlineData("""{ "model": "A", "style": "nintendo", "platforms": "PC", "usb": [] }""", "[0].style")]
    [InlineData("""{ "model": "A", "platforms": "PC", "usb": [] }""", "[0].style")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC" }""", "[0].usb")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": {} }""", "[0].usb")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": [1] }""", "[0].usb[0]")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": [{ "pid": "0001" }] }""", "[0].usb[0].vid")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": [{ "vid": "46d", "pid": "0001" }] }""", "[0].usb[0].vid")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": [{ "vid": "046d", "pid": "zzzz" }] }""", "[0].usb[0].pid")]
    [InlineData("""{ "model": "A", "style": "xbox", "platforms": "PC", "usb": [{ "vid": "046d", "pid": "00001" }] }""", "[0].usb[0].pid")]
    public void Load_InvalidEntry_ReportsPath(string entry, string path)
    {
        var errors = LoadErrors($"[{entry}]");

        Assert.Contains(errors, e => e.StartsWith(path + ":", StringComparison.Ordinal));
    }

    [Fact]
    public void Load_DuplicateDisplayName_ReportsTheLaterEntry()
    {
        var errors = LoadErrors("""
            [
              { "model": "A", "style": "xbox", "platforms": "PC", "usb": [] },
              { "model": "B", "style": "xbox", "platforms": "PC", "usb": [] },
              { "model": "a", "style": "playstation", "platforms": "pc", "usb": [] }
            ]
            """);

        Assert.Single(errors);
        Assert.StartsWith("[2]:", errors[0], StringComparison.Ordinal);
    }

    [Fact]
    public void FindByUsb_ReturnsFirstMatchInFileOrder()
    {
        var catalog = LoadValid(Sample);

        Assert.Equal("Rim (PC, PS4)", catalog.FindByUsb(0x0eeb, 0x0001)!.DisplayName);
        Assert.Equal("Base (PC, Xbox One)", catalog.FindByUsb(0x046d, 0xc24f)!.DisplayName);
        Assert.Null(catalog.FindByUsb(0x1234, 0x5678));
    }

    [Fact]
    public void FindByDisplayName_IgnoresCase()
    {
        var catalog = LoadValid(Sample);

        Assert.Equal("Base", catalog.FindByDisplayName("base (pc, xbox one)")!.Model);
        Assert.Null(catalog.FindByDisplayName("Base"));
    }

    [Fact]
    public void DefaultPlatforms_AndNameWithPlatforms()
    {
        Assert.Equal("PC, PS4, PS5", WheelCatalog.DefaultPlatforms(SymbolStyle.PlayStation));
        Assert.Equal("PC, Xbox One, Xbox Series X|S", WheelCatalog.DefaultPlatforms(SymbolStyle.Xbox));
        Assert.Equal("My Wheel (PC, PS4, PS5)", WheelCatalog.NameWithPlatforms("My Wheel", SymbolStyle.PlayStation));
    }

    [Fact]
    public void OrderMappings_MostConfirmationsThenShippedThenId()
    {
        var ordered = WheelCatalog.OrderMappings(
        [
            Profile("b-local", "X", 1, ProfileSource.Local),
            Profile("z-shipped", "X", 1),
            Profile("a-shipped", "X", 1),
            Profile("a-local", "X", 1, ProfileSource.Local),
            Profile("popular", "X", 5, ProfileSource.Local),
        ]);

        Assert.Equal(["popular", "a-shipped", "z-shipped", "a-local", "b-local"], ordered.Select(p => p.Id));
    }

    [Fact]
    public void Group_SplitsMappedAndNotMapped_AndSorts()
    {
        var catalog = LoadValid(Sample);

        var view = catalog.Group(
        [
            Profile("base-b", "Base (PC, Xbox One)", 1),
            Profile("base-a", "base (pc, xbox one)", 3),
            Profile("zeta", "Zeta wheel (PC)"),
            Profile("alpha", "alpha wheel (PC)"),
            Profile("alpha-2", "Alpha Wheel (PC)", 2),
        ]);

        Assert.Equal(["alpha wheel (PC)", "Base (PC, Xbox One)", "Zeta wheel (PC)"], view.Mapped.Select(e => e.DisplayName));
        Assert.Equal(["Empty (PC)", "Rim (PC, PS4)"], view.NotMapped.Select(e => e.DisplayName));

        var alpha = view.Mapped[0];
        Assert.Null(alpha.Model);
        Assert.Equal(["alpha-2", "alpha"], alpha.Mappings.Select(p => p.Id));

        var baseEntry = view.Mapped[1];
        Assert.Equal("Base", baseEntry.Model!.Model);
        Assert.Equal(["base-a", "base-b"], baseEntry.Mappings.Select(p => p.Id));

        Assert.All(view.NotMapped, e => Assert.Empty(e.Mappings));
        Assert.All(view.NotMapped, e => Assert.NotNull(e.Model));
    }

    [Fact]
    public void Group_NoProfiles_EverythingNotMapped()
    {
        var view = LoadValid(Sample).Group([]);

        Assert.Empty(view.Mapped);
        Assert.Equal(3, view.NotMapped.Count);
    }

    // Tests on the real repository files.

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "fh6-button-icons-fix.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root (fh6-button-icons-fix.slnx) not found.");
    }

    private static WheelCatalog ShippedCatalog()
    {
        var result = WheelCatalog.Load(Path.Combine(FindRepoRoot(), WheelCatalog.FileName));
        Assert.True(result.Catalog is not null, string.Join(Environment.NewLine, result.Errors));
        return result.Catalog!;
    }

    [Fact]
    public void ShippedCatalog_LoadsWithoutErrors()
    {
        var result = WheelCatalog.Load(Path.Combine(FindRepoRoot(), WheelCatalog.FileName));

        Assert.Empty(result.Errors);
        Assert.NotEmpty(result.Catalog!.Models);
    }

    [Fact]
    public void ShippedCatalog_FindsTheG29ByUsbId() =>
        Assert.Equal("Logitech G29 (PC, PS4, PS5)", ShippedCatalog().FindByUsb(0x046d, 0xc24f)!.DisplayName);

    [Fact]
    public void ShippedProfiles_AllMatchACatalogModel()
    {
        var root = FindRepoRoot();
        var catalog = ShippedCatalog();
        var results = ProfileLoader.LoadAll(Path.Combine(root, "profiles"), null, new SymbolSet(Path.Combine(root, SymbolSet.FolderName)));

        foreach (var profile in results.Where(r => r.IsValid).Select(r => r.Profile!))
            Assert.True(catalog.FindByDisplayName(profile.Model) is not null, $"{profile.Id}: model '{profile.Model}' is not in the catalog.");
    }
}
