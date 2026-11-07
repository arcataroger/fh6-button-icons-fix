using System.Text;
using Fh6ButtonIconsFix.Core.Install;

namespace Fh6ButtonIconsFix.Core.Tests.Install;

public class GameLocatorTests : IDisposable
{
    private readonly List<FakeGame> _games = [];

    private FakeGame NewGame(string? contentPath = null, string? version = "3.461.691.0")
    {
        var game = new FakeGame(contentPath, version);
        _games.Add(game);
        return game;
    }

    public void Dispose()
    {
        foreach (var game in _games)
            game.Dispose();
    }

    private static byte[] GamingRoot(uint count, params string[] paths)
    {
        var bytes = new List<byte>();
        bytes.AddRange("RGBX"u8.ToArray());
        bytes.AddRange(BitConverter.GetBytes(count));
        foreach (var path in paths)
        {
            bytes.AddRange(Encoding.Unicode.GetBytes(path));
            bytes.AddRange(new byte[2]);
        }
        return bytes.ToArray();
    }

    private static string NewTemp() => Path.Combine(Path.GetTempPath(), "fh6-locator-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void IsGameFolder_RequiresExeAndAllThreeFiles()
    {
        var game = NewGame();
        Assert.True(GameLocator.IsGameFolder(game.Content));

        File.Delete(game.Path_(GameFiles.HiResTexturesZip));
        Assert.False(GameLocator.IsGameFolder(game.Content));
        Assert.False(GameLocator.IsGameFolder(Path.Combine(game.Root, "missing")));
    }

    [Fact]
    public void FromFolder_AcceptsContentFolderAndItsParent()
    {
        var game = NewGame();
        var parent = Path.GetDirectoryName(game.Content)!;

        var fromContent = GameLocator.FromFolder(game.Content + Path.DirectorySeparatorChar, GameStore.Manual);
        var fromParent = GameLocator.FromFolder(parent, GameStore.Manual);

        Assert.NotNull(fromContent);
        Assert.Equal(game.Content, fromContent.ContentPath);
        Assert.Equal(GameStore.Manual, fromContent.Store);
        Assert.Equal("3.461.691.0", fromContent.Version);
        Assert.Equal(game.Content, fromParent?.ContentPath);
        Assert.Null(GameLocator.FromFolder(game.Root, GameStore.Manual));
        Assert.Null(GameLocator.FromFolder("", GameStore.Manual));
    }

    [Fact]
    public void FromFolder_UsesUnknownVersionWhenManifestIsMissingOrUnreadable()
    {
        var game = NewGame(version: null);
        Assert.Equal("unknown", GameLocator.FromFolder(game.Content, GameStore.Manual)?.Version);

        File.WriteAllText(Path.Combine(game.Content, "appxmanifest.xml"), "<not xml");
        Assert.Equal("unknown", GameLocator.FromFolder(game.Content, GameStore.Manual)?.Version);
    }

    [Fact]
    public void Detect_FindsXboxInstallsFromGamingRoot()
    {
        var drive = NewTemp();
        var game = NewGame(Path.Combine(drive, "GAMES", "MS", "Forza Horizon 6", "Content"));
        File.WriteAllBytes(Path.Combine(drive, ".GamingRoot"), GamingRoot(1, @"GAMES\MS"));

        var found = GameLocator.Detect([drive], []);

        var install = Assert.Single(found);
        Assert.Equal(game.Content, install.ContentPath);
        Assert.Equal(GameStore.Xbox, install.Store);
        Assert.Equal("3.461.691.0", install.Version);
        Directory.Delete(drive, recursive: true);
    }

    [Fact]
    public void Detect_IgnoresMalformedGamingRoot()
    {
        var drive = NewTemp();
        Directory.CreateDirectory(drive);
        File.WriteAllBytes(Path.Combine(drive, ".GamingRoot"), "RGBX"u8.ToArray());
        Assert.Empty(GameLocator.Detect([drive], []));

        File.WriteAllBytes(Path.Combine(drive, ".GamingRoot"), "garbage that is long enough"u8.ToArray());
        Assert.Empty(GameLocator.Detect([drive], []));

        // Count claims more paths than the file holds, and the last one has no terminator.
        File.WriteAllBytes(Path.Combine(drive, ".GamingRoot"), GamingRoot(5, "A").Concat(Encoding.Unicode.GetBytes("B")).ToArray());
        Assert.Empty(GameLocator.Detect([drive], []));
        Directory.Delete(drive, recursive: true);
    }

    [Fact]
    public void Detect_FindsSteamInstallsInEveryLibrary()
    {
        var steam = NewTemp();
        var library = NewTemp();
        var game = NewGame(Path.Combine(library, "steamapps", "common", "Some Folder Name"));
        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        var escaped = library.Replace(@"\", @"\\");
        File.WriteAllText(
            Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
            "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + steam.Replace(@"\", @"\\") + "\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + escaped + "\"\n\t}\n}\n");

        var found = GameLocator.Detect([], [steam]);

        var install = Assert.Single(found);
        Assert.Equal(game.Content, install.ContentPath);
        Assert.Equal(GameStore.Steam, install.Store);
        Assert.Equal("3.461.691.0", install.Version);
        Directory.Delete(steam, recursive: true);
        Directory.Delete(library, recursive: true);
    }

    [Fact]
    public void Detect_ReturnsNothingWhenThereAreNoSources()
    {
        Assert.Empty(GameLocator.Detect([], []));
    }
}
