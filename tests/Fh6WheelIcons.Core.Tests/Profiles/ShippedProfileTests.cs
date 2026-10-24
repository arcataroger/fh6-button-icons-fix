using Fh6WheelIcons.Core.Profiles;

namespace Fh6WheelIcons.Core.Tests.Profiles;

public sealed class ShippedProfileTests
{
    private static readonly string[] G29Labels =
    [
        "Cross", "Square", "Circle", "Triangle", "R1", "L1", "R2", "L2", "SHARE", "OPTIONS", "R3", "L3",
        "Shifter 1st", "Shifter 2nd", "Shifter 3rd", "Shifter 4th", "Shifter 5th", "Shifter 6th", "Shifter reverse",
        "Plus", "Minus", "Dial clockwise", "Dial counter-clockwise", "Dial press", "PS",
    ];

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "fh6-wheel-icons.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root (fh6-wheel-icons.slnx) not found.");
    }

    [Fact]
    public void LogitechG29_IsValid()
    {
        var result = ProfileLoader.Load(Path.Combine(FindRepoRoot(), "profiles", "logitech-g29"));

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        var profile = result.Profile!;
        Assert.Equal("logitech-g29", profile.Id);
        Assert.Equal("Logitech G29", profile.Name);
        Assert.Equal(["Gabriel de Marins"], profile.Authors);
        Assert.Equal(DpadMode.Game, profile.Dpad);
        Assert.Equal(25, profile.Buttons.Count);
        Assert.Equal(Enumerable.Range(1, 25), profile.Buttons.Select(b => b.Number));
        Assert.Equal(G29Labels, profile.Buttons.Select(b => b.Label));
    }

    [Fact]
    public void ProfilesFolder_LoadsWithoutErrors()
    {
        var results = ProfileLoader.LoadAll(Path.Combine(FindRepoRoot(), "profiles"));

        Assert.NotEmpty(results);
        Assert.All(results, r => Assert.True(r.IsValid, string.Join(Environment.NewLine, r.Errors)));
    }
}
