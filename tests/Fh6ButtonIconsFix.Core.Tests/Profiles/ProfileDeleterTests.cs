using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Tests.Profiles;

public sealed class ProfileDeleterTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "fh6-delete-tests-" + Guid.NewGuid().ToString("N"));
    private string LocalRoot => Path.Combine(_temp, "profiles");

    public ProfileDeleterTests() => Directory.CreateDirectory(LocalRoot);

    public void Dispose()
    {
        if (Directory.Exists(_temp))
            Directory.Delete(_temp, recursive: true);
    }

    private string MakeFolder(string path)
    {
        Directory.CreateDirectory(Path.Combine(path, "icons"));
        File.WriteAllText(Path.Combine(path, "profile.json"), "{}");
        return path;
    }

    private static WheelProfile Profile(string folder, ProfileSource source) =>
        new("test", "Test", SymbolStyle.Xbox, [], null, 0, null, [], DpadMode.Game, folder, source);

    [Fact]
    public void Deletes_a_local_profile_folder_and_leaves_siblings()
    {
        var target = MakeFolder(Path.Combine(LocalRoot, "mine"));
        var sibling = MakeFolder(Path.Combine(LocalRoot, "other"));

        ProfileDeleter.DeleteLocal(Profile(target, ProfileSource.Local), LocalRoot);

        Assert.False(Directory.Exists(target));
        Assert.True(File.Exists(Path.Combine(sibling, "profile.json")));
    }

    [Fact]
    public void Refuses_a_shipped_profile()
    {
        var folder = MakeFolder(Path.Combine(LocalRoot, "shipped"));

        Assert.Throws<InvalidOperationException>(() => ProfileDeleter.DeleteLocal(Profile(folder, ProfileSource.Shipped), LocalRoot));
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void Refuses_a_folder_outside_the_root()
    {
        var outside = MakeFolder(Path.Combine(_temp, "elsewhere", "mine"));

        Assert.Throws<ArgumentException>(() => ProfileDeleter.DeleteLocal(Profile(outside, ProfileSource.Local), LocalRoot));
        Assert.True(Directory.Exists(outside));
    }

    [Fact]
    public void Refuses_dot_dot_escapes_the_root_itself_and_nested_folders()
    {
        var outside = MakeFolder(Path.Combine(_temp, "escape"));
        var nested = MakeFolder(Path.Combine(LocalRoot, "mine", "deeper"));

        Assert.Throws<ArgumentException>(() => ProfileDeleter.DeleteLocal(Profile(Path.Combine(LocalRoot, "..", "escape"), ProfileSource.Local), LocalRoot));
        Assert.Throws<ArgumentException>(() => ProfileDeleter.DeleteLocal(Profile(LocalRoot, ProfileSource.Local), LocalRoot));
        Assert.Throws<ArgumentException>(() => ProfileDeleter.DeleteLocal(Profile(nested, ProfileSource.Local), LocalRoot));
        Assert.True(Directory.Exists(outside));
        Assert.True(Directory.Exists(nested));
    }
}
