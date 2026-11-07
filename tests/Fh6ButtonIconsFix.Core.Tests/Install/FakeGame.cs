using Fh6ButtonIconsFix.Core.Symbols;
using System.IO.Compression;
using System.Text;
using Fh6ButtonIconsFix.Core.Archives;
using Fh6ButtonIconsFix.Core.Install;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.StringTables;
using Fh6ButtonIconsFix.Core.Tests.StringTables;
using Fh6ButtonIconsFix.Core.Tests.Textures;
using Fh6ButtonIconsFix.Core.Tests.Xaml;
using Fh6ButtonIconsFix.Core.Textures;
using Fh6ButtonIconsFix.Core.Xaml;

namespace Fh6ButtonIconsFix.Core.Tests.Install;

internal sealed class FakeProcess : IGameProcess
{
    public bool Running { get; set; }

    public bool IsRunning() => Running;
}

/// <summary>A synthetic game install, a synthetic tool data folder and profiles, all in temp folders.</summary>
internal sealed class FakeGame : IDisposable
{
    public const int RootSize = 8;
    public const int MediumSize = 16;
    public const string Unrelated = "Unrelated/readme.txt";

    public FakeGame(string? contentPath = null, string? version = "3.461.691.0", bool languages = true)
    {
        Root = Path.Combine(Path.GetTempPath(), "fh6-install-tests-" + Guid.NewGuid().ToString("N"));
        Content = contentPath ?? Path.Combine(Root, "Forza Horizon 6", "Content");
        StoreFolder = Path.Combine(Root, "store");
        Directory.CreateDirectory(Content);

        File.WriteAllBytes(Path.Combine(Content, GameFiles.ExeName), []);
        if (version is not null)
        {
            File.WriteAllText(
                Path.Combine(Content, "appxmanifest.xml"),
                $"<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\"><Identity Name=\"x\" Version=\"{version}\" /></Package>");
        }

        Write(GameFiles.UiZip, MakeZip(
            (UiPatcher.TexturesEntry, Encoding.ASCII.GetBytes(UiPatcherTests.Textures())),
            (UiPatcher.DefaultStylesEntry, Encoding.ASCII.GetBytes(UiPatcherTests.DefaultStyles())),
            (UiPatcher.InputOptionsEntry, Encoding.ASCII.GetBytes(UiPatcherTests.InputOptions())),
            (Unrelated, Encoding.ASCII.GetBytes("keep me"))));
        Write(GameFiles.TexturesZip, TextureZip());
        Write(GameFiles.HiResTexturesZip, TextureZip());

        if (languages)
        {
            var tables = GameFiles.ToDiskPath(Content, GameFiles.StringTablesFolder);
            Directory.CreateDirectory(tables);
            File.WriteAllBytes(
                Path.Combine(tables, "EN.zip"),
                StringTableTestData.Zip(GameLanguages.TableEntry, StringTableTestData.Build(StringTableTestData.English())));
            File.WriteAllBytes(Path.Combine(tables, "DE.zip"), []);
        }
    }

    public string Root { get; }

    public string Content { get; }

    public string StoreFolder { get; }

    public GameInstall Install => new(Content, GameStore.Xbox, "3.461.691.0");

    public FakeProcess Process { get; } = new();

    public Installer NewInstaller(string? storeFolder = null) =>
        new(new AppStore(storeFolder ?? StoreFolder), Process);

    public string Path_(string relative) => GameFiles.ToDiskPath(Content, relative);

    public byte[] Read(string relative) => File.ReadAllBytes(Path_(relative));

    public void Write(string relative, byte[] bytes)
    {
        var path = Path_(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>The current bytes of the three game files.</summary>
    public Dictionary<string, byte[]> Snapshot() => GameFiles.Paths.ToDictionary(p => p, Read);

    public void AssertUnchanged(Dictionary<string, byte[]> snapshot)
    {
        foreach (var (path, bytes) in snapshot)
            Assert.Equal(bytes, Read(path));
    }

    public string OnlyBackupFolder(string? storeFolder = null) =>
        Directory.GetDirectories(Path.Combine(storeFolder ?? StoreFolder, "backups")).Single();

    public WheelProfile MakeProfile(string id, string name, params int[] buttons)
    {
        var folder = Path.Combine(Root, "profiles", id);
        Directory.CreateDirectory(folder);
        var list = new List<ProfileButton>();
        foreach (var number in buttons.OrderBy(n => n))
        {
            var icon = Path.Combine(folder, $"{number:00}.png");
            File.WriteAllBytes(icon, TextureTestData.EncodePng(TextureTestData.Disc(100, (byte)(number * 10), 40, 200)));
            list.Add(new ProfileButton(number, "cross", $"Button {number}", icon));
        }
        return new WheelProfile(id, name, SymbolStyle.PlayStation, ["Tester"], null, 0, null, list, DpadMode.Game, folder, ProfileSource.Local);
    }

    public static byte[] MakeZip(params (string Name, byte[] Data)[] entries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, data) in entries)
            {
                using var entryStream = archive.CreateEntry(name).Open();
                entryStream.Write(data);
            }
        }
        return AlignedZip.Rewrite(stream.ToArray(), new Dictionary<string, byte[]>(), []);
    }

    public static byte[] MakeSwatchbin(int size, byte fill) => Swatchbin.Create(
        TextureTestData.Template(), size, size, Enumerable.Repeat(fill, (size + 3) / 4 * ((size + 3) / 4) * 16).ToArray());

    public static byte[] TextureZip(byte fill = 0)
    {
        var entries = new List<(string, byte[])>();
        for (var i = 1; i <= 16; i++)
            entries.Add(($"Wheel_Controller_{i}.swatchbin", MakeSwatchbin(RootSize, fill)));
        entries.Add(("Raw_Controller_Button_Background.swatchbin", MakeSwatchbin(RootSize, fill)));
        for (var i = 1; i <= 16; i++)
            entries.Add(($"Medium/Wheel_Controller_{i}.swatchbin", MakeSwatchbin(MediumSize, fill)));
        entries.Add(("Medium/Raw_Controller_Button_Background.swatchbin", MakeSwatchbin(MediumSize, fill)));
        return MakeZip(entries.ToArray());
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
