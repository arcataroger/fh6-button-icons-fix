using Fh6ButtonIconsFix.Core.Install;

namespace Fh6ButtonIconsFix.Core.Tests.Install;

public class AppStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "fh6-store-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void MissingState_IsEmpty()
    {
        var state = new AppStore(_root).Load();

        Assert.Equal(1, state.FormatVersion);
        Assert.Null(state.LastGameFolder);
        Assert.Empty(state.Installs);
    }

    [Fact]
    public void LastGameFolder_RoundTripsAndLeavesNoTempFile()
    {
        var store = new AppStore(_root);

        store.LastGameFolder = @"D:\Games\Forza\Content";

        Assert.Equal(@"D:\Games\Forza\Content", new AppStore(_root).LastGameFolder);
        Assert.False(File.Exists(Path.Combine(_root, "state.json.tmp")));
        Assert.Contains("\"lastGameFolder\"", File.ReadAllText(Path.Combine(_root, "state.json")));
    }

    [Fact]
    public void FaqAcknowledgedOn_IsNullUntilSetAndRoundTrips()
    {
        var store = new AppStore(_root);
        Assert.Null(store.FaqAcknowledgedOn);

        store.FaqAcknowledgedOn = new DateOnly(2026, 10, 24);

        Assert.Equal(new DateOnly(2026, 10, 24), new AppStore(_root).FaqAcknowledgedOn);
        Assert.Contains("\"faqAcknowledgedOn\": \"2026-10-24\"", File.ReadAllText(Path.Combine(_root, "state.json")));
    }

    [Fact]
    public void StateWithoutFaqField_LoadsWithNullAndKeepsInstalls()
    {
        var files = string.Join(",", GameFiles.Paths.Select(p => $"\"{p}\": \"ab\""));
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "state.json"),
            "{\"formatVersion\": 1, \"lastGameFolder\": \"D:\\\\X\", \"installs\": {\"K\": {\"version\": \"1.0\", \"backupId\": \"b\", "
            + "\"original\": {" + files + "}, \"patched\": [], \"written\": [\"ab\"]}}}");
        var store = new AppStore(_root);

        Assert.Null(store.FaqAcknowledgedOn);
        Assert.Equal("b", store.Load().Installs["K"].BackupId);
        Assert.Equal(@"D:\X", store.LastGameFolder);
    }

    [Fact]
    public void Records_RoundTrip()
    {
        var store = new AppStore(_root);
        var state = new StoreState();
        var files = GameFiles.Paths.ToDictionary(p => p, p => "ab" + p.Length);
        state.Installs["D:\\X"] = new InstallRecord
        {
            Version = "1.0",
            BackupId = "1.0-abc",
            Original = files,
            Patched = [new PatchedSet { ProfileId = "p", ProfileName = "P", Files = files }],
            Written = ["ab1"],
        };

        store.Save(state);
        var loaded = store.Load().Installs["D:\\X"];

        Assert.Equal("1.0-abc", loaded.BackupId);
        Assert.Equal(files, loaded.Original);
        Assert.Equal("P", Assert.Single(loaded.Patched).ProfileName);
        Assert.Equal(["ab1"], loaded.Written);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("{\"formatVersion\": 99}")]
    [InlineData("{\"formatVersion\": 1, \"installs\": {\"X\": {\"backupId\": \"a\", \"original\": {}, \"patched\": [], \"written\": []}}}")]
    public void DamagedState_ThrowsInsteadOfBeingDiscarded(string content)
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "state.json"), content);
        var store = new AppStore(_root);

        Assert.Throws<InstallException>(() => store.Load());
        Assert.Equal(content, File.ReadAllText(Path.Combine(_root, "state.json")));
    }

    [Fact]
    public void DamagedState_IsReportedByTheInstaller()
    {
        using var game = new FakeGame();
        Directory.CreateDirectory(game.StoreFolder);
        File.WriteAllText(Path.Combine(game.StoreFolder, "state.json"), "{ nope");

        Assert.Throws<InstallException>(() => game.NewInstaller().GetStatus(game.Install));
    }

    [Fact]
    public void DefaultRoot_IsUnderLocalAppData()
    {
        Assert.EndsWith("fh6-button-icons-fix", AppStore.DefaultRoot);
    }

    [Fact]
    public void MigrateLegacyRoot_OnlyOldExists_MovesEverything()
    {
        var oldRoot = Path.Combine(_root, "old");
        var newRoot = Path.Combine(_root, "new");
        Directory.CreateDirectory(Path.Combine(oldRoot, "backups", "abc"));
        File.WriteAllText(Path.Combine(oldRoot, "state.json"), "{}");
        File.WriteAllText(Path.Combine(oldRoot, "backups", "abc", "UI.zip"), "original");

        Assert.True(AppStore.MigrateLegacyRoot(oldRoot, newRoot));

        Assert.False(Directory.Exists(oldRoot));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(newRoot, "state.json")));
        Assert.Equal("original", File.ReadAllText(Path.Combine(newRoot, "backups", "abc", "UI.zip")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MigrateLegacyRoot_NewExists_ChangesNothing(bool oldExists)
    {
        var oldRoot = Path.Combine(_root, "old");
        var newRoot = Path.Combine(_root, "new");
        Directory.CreateDirectory(newRoot);
        File.WriteAllText(Path.Combine(newRoot, "state.json"), "new");
        if (oldExists)
        {
            Directory.CreateDirectory(oldRoot);
            File.WriteAllText(Path.Combine(oldRoot, "state.json"), "old");
        }

        Assert.False(AppStore.MigrateLegacyRoot(oldRoot, newRoot));

        Assert.Equal("new", File.ReadAllText(Path.Combine(newRoot, "state.json")));
        Assert.Equal(oldExists, Directory.Exists(oldRoot));
        if (oldExists)
            Assert.Equal("old", File.ReadAllText(Path.Combine(oldRoot, "state.json")));
    }

    [Fact]
    public void MigrateLegacyRoot_NeitherExists_CreatesNothing()
    {
        var oldRoot = Path.Combine(_root, "old");
        var newRoot = Path.Combine(_root, "new");

        Assert.False(AppStore.MigrateLegacyRoot(oldRoot, newRoot));

        Assert.False(Directory.Exists(oldRoot));
        Assert.False(Directory.Exists(newRoot));
    }
}
