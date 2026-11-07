using System.Text.RegularExpressions;
using Fh6ButtonIconsFix.Core.Symbols;
using Fh6ButtonIconsFix.Core.Textures;

namespace Fh6ButtonIconsFix.Core.Tests.Symbols;

public sealed class SymbolSetTests
{
    private static readonly string[] ExpectedIds =
    [
        "cross", "circle", "square", "triangle", "l1", "r1", "l2", "r2", "l3", "r3", "share", "options", "home",
        "plus", "minus", "dial-cw", "dial-ccw", "dial-press", "dpad-up", "dpad-down", "dpad-left", "dpad-right",
        "gear-1", "gear-2", "gear-3", "gear-4", "gear-5", "gear-6", "gear-7", "gear-r",
        "enter", "back", "horn", "star", "num-1", "num-2", "num-3", "num-4", "num-5", "num-6",
    ];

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

    [Fact]
    public void Ids_AreTheExpectedOnesInOrder()
    {
        Assert.Equal(ExpectedIds, SymbolSet.All.Select(s => s.Id));
    }

    [Fact]
    public void Ids_AreUniqueLowercaseKebab()
    {
        Assert.Equal(SymbolSet.All.Count, SymbolSet.All.Select(s => s.Id).Distinct().Count());
        Assert.All(SymbolSet.All, s => Assert.Matches(new Regex("^[a-z0-9]+(-[a-z0-9]+)*$"), s.Id));
    }

    [Fact]
    public void Groups_FollowTheContract()
    {
        Assert.Equal(13, SymbolSet.All.Count(s => s.Group == SymbolGroup.Face));
        Assert.Equal(9, SymbolSet.All.Count(s => s.Group == SymbolGroup.Common));
        Assert.Equal(8, SymbolSet.All.Count(s => s.Group == SymbolGroup.Shifter));
        Assert.Equal(10, SymbolSet.All.Count(s => s.Group == SymbolGroup.Extra));
    }

    [Fact]
    public void Labels_DifferPerStyleForFaceSymbolsOnly()
    {
        SymbolSet.TryGet("cross", out var cross);
        Assert.Equal("Cross", cross.Label(SymbolStyle.PlayStation));
        Assert.Equal("A", cross.Label(SymbolStyle.Xbox));
        SymbolSet.TryGet("home", out var home);
        Assert.Equal("PS", home.Label(SymbolStyle.PlayStation));
        Assert.Equal("Xbox", home.Label(SymbolStyle.Xbox));
        SymbolSet.TryGet("gear-r", out var reverse);
        Assert.Equal("Reverse", reverse.Label(SymbolStyle.PlayStation));
        Assert.Equal("Reverse", reverse.Label(SymbolStyle.Xbox));
        SymbolSet.TryGet("num-6", out var six);
        Assert.Equal("Button 6", six.Label(SymbolStyle.Xbox));
        Assert.All(SymbolSet.All.Where(s => s.Group != SymbolGroup.Face), s => Assert.Equal(s.PlayStationLabel, s.XboxLabel));
    }

    [Fact]
    public void TryGet_UnknownId_ReturnsFalse()
    {
        Assert.False(SymbolSet.TryGet("nope", out _));
        Assert.False(SymbolSet.TryGet("Cross", out _));
    }

    [Fact]
    public void Styles_RoundTripThroughTheirIds()
    {
        Assert.True(SymbolStyles.TryParse("playstation", out var ps));
        Assert.Equal(SymbolStyle.PlayStation, ps);
        Assert.True(SymbolStyles.TryParse("xbox", out var xb));
        Assert.Equal(SymbolStyle.Xbox, xb);
        Assert.False(SymbolStyles.TryParse("Xbox", out _));
        Assert.False(SymbolStyles.TryParse(null, out _));
        Assert.Equal("playstation", SymbolStyles.ToId(SymbolStyle.PlayStation));
        Assert.Equal("xbox", SymbolStyles.ToId(SymbolStyle.Xbox));
    }

    [Fact]
    public void PngPath_FaceUsesStyleFolder_OthersUseCommon()
    {
        var set = new SymbolSet("root");
        Assert.Equal(Path.Combine("root", "playstation", "cross.png"), set.PngPath("cross", SymbolStyle.PlayStation));
        Assert.Equal(Path.Combine("root", "xbox", "cross.png"), set.PngPath("cross", SymbolStyle.Xbox));
        Assert.Equal(Path.Combine("root", "common", "plus.png"), set.PngPath("plus", SymbolStyle.Xbox));
        Assert.Equal(Path.Combine("root", "common", "gear-1.png"), set.PngPath("gear-1", SymbolStyle.PlayStation));
        Assert.Throws<ArgumentException>(() => set.PngPath("nope", SymbolStyle.Xbox));
    }

    [Theory]
    [InlineData(SymbolStyle.PlayStation)]
    [InlineData(SymbolStyle.Xbox)]
    public void ShippedSymbols_ExistAndAreSquarePngs(SymbolStyle style)
    {
        var set = new SymbolSet(Path.Combine(FindRepoRoot(), SymbolSet.FolderName));
        foreach (var symbol in SymbolSet.All)
        {
            var path = set.PngPath(symbol.Id, style);
            Assert.True(File.Exists(path), "Missing " + path);
            var image = PngImage.Decode(File.ReadAllBytes(path));
            Assert.Equal(image.Width, image.Height);
            Assert.True(image.Width >= 100, path + " is too small.");
        }
    }
}
