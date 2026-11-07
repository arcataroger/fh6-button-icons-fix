using Fh6ButtonIconsFix.Core.StringTables;

namespace Fh6ButtonIconsFix.Core.Tests.StringTables;

public sealed class GameLanguagesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "fh6wi-lang-" + Guid.NewGuid().ToString("N"));

    public GameLanguagesTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void WriteLanguage(string code, Dictionary<string, string> strings, string entry = GameLanguages.TableEntry) =>
        File.WriteAllBytes(Path.Combine(_folder, code + ".zip"), StringTableTestData.Zip(entry, StringTableTestData.Build(strings)));

    [Fact]
    public void Read_ReturnsValidLanguagesSortedAndReportsSkipped()
    {
        WriteLanguage("PT-BR", StringTableTestData.Portuguese());
        WriteLanguage("EN", StringTableTestData.English().Concat(
            new Dictionary<string, string>
            {
                ["IDS_InputDirection_Forward"] = "Forward",
                ["IDS_InputDirection_Backward"] = "Backward",
                ["IDS_InputDirection_Left"] = "Left",
                ["IDS_InputDirection_Right"] = "Right",
            }).ToDictionary(p => p.Key, p => p.Value));
        File.WriteAllBytes(Path.Combine(_folder, "JA.zip"), []);
        WriteLanguage("DE", StringTableTestData.English(), entry: "Other.str");
        var incomplete = StringTableTestData.English();
        incomplete.Remove("IDS_InputTypeButton");
        WriteLanguage("FR", incomplete);
        var noDirection = StringTableTestData.Portuguese();
        noDirection.Remove("IDS_InputDirection_Left");
        WriteLanguage("ES", noDirection);

        var result = GameLanguages.Read(_folder);

        Assert.Equal(["EN", "PT-BR"], result.Languages.Select(l => l.Code));
        Assert.Equal("Botão {0}", result.Languages[1].Strings["IDS_InputTypeButton"]);
        Assert.Equal(3, result.Skipped.Count);
        Assert.Contains(result.Skipped, s => s.StartsWith("DE: ") && s.Contains(GameLanguages.TableEntry));
        Assert.Contains(result.Skipped, s => s.StartsWith("ES: ") && s.Contains("IDS_Left"));
        Assert.Contains(result.Skipped, s => s.StartsWith("FR: ") && s.Contains("IDS_InputTypeButton"));
        Assert.DoesNotContain(result.Skipped, s => s.StartsWith("JA"));
    }

    [Fact]
    public void Read_CorruptTable_IsSkippedWithReason()
    {
        File.WriteAllBytes(Path.Combine(_folder, "XX.zip"), StringTableTestData.Zip(GameLanguages.TableEntry, new byte[50]));

        var result = GameLanguages.Read(_folder);

        Assert.Empty(result.Languages);
        Assert.Single(result.Skipped);
        Assert.StartsWith("XX: ", result.Skipped[0]);
    }

    [Fact]
    public void Read_MissingFolder_Throws()
    {
        Assert.Throws<DirectoryNotFoundException>(() => GameLanguages.Read(Path.Combine(_folder, "nope")));
    }
}
