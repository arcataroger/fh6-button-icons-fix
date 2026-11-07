using System.Security.Cryptography;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Tests.Profiles;

public sealed class ShippedProfileTests
{
    // SHA-256 of icons/01.png .. icons/25.png of the G29 profile in 0.2.0 (button N is entry N-1).
    private static readonly string[] G29IconHashes020 =
    [
        "874d604456e879a7b20950ece5b8648b0572b0825f13cb6ce4bee9950f6fe649",
        "a60931d939def5da980cdeff3587902a1ce7e9e174c61670823cfd5766d4bb59",
        "f8115c4893f6e15d83ec355e3baf43a3ed0bbb39abf152dbaaa4613c821b6287",
        "3199e00c42b711171bcf9840b64cbbc7fa3114402a04dab1aa3b0238718cb9de",
        "d3d88e03a5777b00cb566609e6eefc95cfff231bd2ea09d0ea33ae09d89e060e",
        "5f7aac2e7b1a514d500725eec1c477ec1887f7053d3c8484ca840cb9a0a6d348",
        "834289607eca39e77dd4c8428a290b3434fa7ab6ef4b0791af51df679f158032",
        "6ef5318e87848386e7e99424c7be180550045a471d8115c0291a7875ba974bb9",
        "53d2041ef10b3c47eea4541460d589fb05e78a80e1fcf7f53e68248ecc9a1645",
        "39ca5ea0c267cb4db23e9ec42927de5f8d420048d966b983cda0706940a1c938",
        "38a7cb4c2fe9d84427aa1730e68d10f7c1488e8fd523aded6ba05b75b889fccf",
        "7826983bbf32c3697789c65b281ea233a4af263294552c955b70fb4654098bac",
        "0dff2b61984ce478c81f38ec66af52aed8385c28abe9a4a4175c717843818b2f",
        "64ec47738f5a7efe129252cadc9a90c57a7a5a4c4e5302b124f1ba358d4863d7",
        "48c3e1c1b9d2bbd09a230d78553b8154fd5e7505174684fd8c1393f02ea74c16",
        "366a6fb8fcd710a042849fb3f492cfdbeb1915ae544fd692688ec4c06c0d16c7",
        "3f6165adb59c093e2d13007e28601ef8aad8107137288c27ae9330607f60d2c1",
        "0129d983fb68182a1e892d3391a2fe19ae89bfb02e628b729c165c3e04ea68bc",
        "8c13cfca80f037db4ccc92ea3c1d7d49b1e73b2b08da670371b21ebf0cafb6cb",
        "4f3248792e46ceda5bdefe1362da6df358694495f04ab88e24e07d6fedc2fdc7",
        "4c816287828a6c144d8fa8edcaaf22b8bd05b2bfdb4f3dc99ebb4a2f98787dd4",
        "3517648f07bbceeb9c4e13086b9ab8746efc16064fe4bb449ff02af8c52d7a74",
        "ec40e54a7daa3353436db6a7d9c6dd220e5312c2db272c8e0ae834901cba368d",
        "c24209e4c6b79d545c69adf2144c7630d13fcd38ecdc968268e93b87964dba97",
        "ceb0ad3e165ec395b2de8fb7967c370d930ad94b8725e23a7f1f775397371e4e",
    ];

    private static readonly string[] G29Labels =
    [
        "Cross", "Square", "Circle", "Triangle", "R1", "L1", "R2", "L2", "SHARE", "OPTIONS", "R3", "L3",
        "1st gear", "2nd gear", "3rd gear", "4th gear", "5th gear", "6th gear", "Reverse",
        "Plus", "Minus", "Dial clockwise", "Dial counter-clockwise", "Dial press", "PS",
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

    private static SymbolSet Symbols() => new(Path.Combine(FindRepoRoot(), SymbolSet.FolderName));

    private static ProfileLoadResult LoadG29() =>
        ProfileLoader.Load(Path.Combine(FindRepoRoot(), "profiles", "logitech-g29"), Symbols(), ProfileSource.Shipped);

    [Fact]
    public void LogitechG29_IsValid()
    {
        var result = LoadG29();

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        var profile = result.Profile!;
        Assert.Equal("logitech-g29", profile.Id);
        Assert.Equal("Logitech G29 (PC, PS4, PS5)", profile.Model);
        Assert.Equal(SymbolStyle.PlayStation, profile.Style);
        Assert.Equal(ProfileSource.Shipped, profile.Source);
        Assert.Equal(DpadMode.Game, profile.Dpad);
        Assert.Equal(25, profile.Buttons.Count);
        Assert.Equal(Enumerable.Range(1, 25), profile.Buttons.Select(b => b.Number));
        Assert.Equal(G29Labels, profile.Buttons.Select(b => b.Label));
    }

    [Fact]
    public void LogitechG29_UsesTheSameIconBytesAs020()
    {
        var profile = LoadG29().Profile!;

        Assert.Equal(G29IconHashes020.Length, profile.Buttons.Count);
        foreach (var button in profile.Buttons)
        {
            var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(button.IconPath)));
            Assert.True(G29IconHashes020[button.Number - 1] == hash, $"Button {button.Number} ({button.SymbolId}) differs from 0.2.0.");
        }
    }

    [Fact]
    public void ProfilesFolder_LoadsWithoutErrors()
    {
        var results = ProfileLoader.LoadAll(Path.Combine(FindRepoRoot(), "profiles"), null, Symbols());

        Assert.NotEmpty(results);
        Assert.All(results, r => Assert.True(r.IsValid, string.Join(Environment.NewLine, r.Errors)));
    }
}
