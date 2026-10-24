using Fh6WheelIcons.Core.Profiles;
using Fh6WheelIcons.Core.Tests.Textures;

namespace Fh6WheelIcons.Core.Tests.Profiles;

public sealed class ProfileLoaderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "fh6-profile-tests-" + Guid.NewGuid().ToString("N"));

    public ProfileLoaderTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private const string ValidJson = """
        {
          "formatVersion": 1,
          "id": "test-wheel",
          "name": "Test Wheel",
          "authors": ["Someone"],
          "buttons": {
            "10": { "label": "Ten", "icon": "icons/b.png" },
            "2": { "label": "Two", "icon": "icons/a.png" }
          },
          "dpad": "none",
          "somethingNew": true
        }
        """;

    private string MakeProfile(string folderName, string? json, params (string Path, int Width, int Height)[] icons)
    {
        var folder = Path.Combine(_root, folderName);
        Directory.CreateDirectory(folder);
        if (json is not null)
            File.WriteAllText(Path.Combine(folder, "profile.json"), json);
        foreach (var (path, width, height) in icons)
        {
            var file = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, TextureTestData.EncodePng(TextureTestData.Solid(width, height, 255, 0, 0, 255)));
        }

        return folder;
    }

    private string MakeValid(string folderName = "test-wheel", string json = ValidJson) =>
        MakeProfile(folderName, json, ("icons/a.png", 100, 100), ("icons/b.png", 128, 128));

    private static ProfileLoadResult Invalid(string folder)
    {
        var result = ProfileLoader.Load(folder);
        Assert.False(result.IsValid);
        Assert.Null(result.Profile);
        Assert.NotEmpty(result.Errors);
        return result;
    }

    private static string Replace(string json, string from, string to)
    {
        Assert.Contains(from, json);
        return json.Replace(from, to);
    }

    [Fact]
    public void Load_ValidProfile_ReturnsAllFields()
    {
        var folder = MakeValid();

        var result = ProfileLoader.Load(folder);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        var profile = result.Profile!;
        Assert.Equal("test-wheel", profile.Id);
        Assert.Equal("Test Wheel", profile.Name);
        Assert.Equal(["Someone"], profile.Authors);
        Assert.Equal(DpadMode.None, profile.Dpad);
        Assert.Equal(Path.GetFullPath(folder), profile.FolderPath);
        Assert.Equal([2, 10], profile.Buttons.Select(b => b.Number));
        Assert.Equal("Two", profile.Buttons[0].Label);
        Assert.Equal(Path.Combine(Path.GetFullPath(folder), "icons", "a.png"), profile.Buttons[0].IconPath);
        Assert.All(profile.Buttons, b => Assert.True(Path.IsPathRooted(b.IconPath) && File.Exists(b.IconPath)));
    }

    [Fact]
    public void Load_DpadGame_IsParsed()
    {
        var folder = MakeValid(json: Replace(ValidJson, "\"none\"", "\"game\""));

        Assert.Equal(DpadMode.Game, ProfileLoader.Load(folder).Profile!.Dpad);
    }

    [Fact]
    public void Load_MissingProfileJson_ReportsSingleError()
    {
        var result = Invalid(MakeProfile("test-wheel", null));

        Assert.Single(result.Errors);
        Assert.StartsWith("profile.json:", result.Errors[0]);
    }

    [Fact]
    public void Load_InvalidJson_ReportsSingleError()
    {
        var result = Invalid(MakeProfile("test-wheel", "{ not json"));

        Assert.Single(result.Errors);
        Assert.StartsWith("profile.json:", result.Errors[0]);
    }

    [Fact]
    public void Load_TrailingCommaOrComment_IsRejected()
    {
        var result = Invalid(MakeProfile("test-wheel", "{ \"formatVersion\": 1, }"));

        Assert.StartsWith("profile.json:", result.Errors[0]);
    }

    [Fact]
    public void Load_RootNotObject_ReportsError()
    {
        var result = Invalid(MakeProfile("test-wheel", "[1, 2]"));

        Assert.Single(result.Errors);
        Assert.StartsWith("profile.json:", result.Errors[0]);
    }

    [Theory]
    [InlineData("\"formatVersion\": 1,", "")]
    [InlineData("\"formatVersion\": 1,", "\"formatVersion\": \"1\",")]
    [InlineData("\"formatVersion\": 1,", "\"formatVersion\": 1.5,")]
    [InlineData("\"formatVersion\": 1,", "\"formatVersion\": 2,")]
    public void Load_BadFormatVersion_StopsWithSingleError(string from, string to)
    {
        // The other fields are broken too: an unknown version must stop further checks.
        var json = Replace(ValidJson, from, to).Replace("\"dpad\": \"none\"", "\"dpad\": \"x\"");
        var result = Invalid(MakeValid(json: json));

        Assert.Single(result.Errors);
        Assert.StartsWith("formatVersion:", result.Errors[0]);
    }

    [Theory]
    [InlineData("\"id\": \"test-wheel\"", "\"id\": \"other\"")]
    [InlineData("\"id\": \"test-wheel\"", "\"id\": \"Test-Wheel\"")]
    [InlineData("\"id\": \"test-wheel\"", "\"id\": \"test--wheel\"")]
    [InlineData("\"id\": \"test-wheel\"", "\"id\": 5")]
    [InlineData("\"id\": \"test-wheel\",", "")]
    public void Load_BadId_ReportsIdError(string from, string to)
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, from, to)));

        Assert.Single(result.Errors);
        Assert.StartsWith("id:", result.Errors[0]);
    }

    [Theory]
    [InlineData("\"name\": \"Test Wheel\"", "\"name\": \"  \"")]
    [InlineData("\"name\": \"Test Wheel\"", "\"name\": 3")]
    [InlineData("\"name\": \"Test Wheel\",", "")]
    public void Load_BadName_ReportsNameError(string from, string to)
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, from, to)));

        Assert.Single(result.Errors);
        Assert.StartsWith("name:", result.Errors[0]);
    }

    [Theory]
    [InlineData("\"authors\": [\"Someone\"]", "\"authors\": []", "authors:")]
    [InlineData("\"authors\": [\"Someone\"]", "\"authors\": \"Someone\"", "authors:")]
    [InlineData("\"authors\": [\"Someone\"]", "\"authors\": [\"Someone\", \" \"]", "authors.1:")]
    [InlineData("\"authors\": [\"Someone\"]", "\"authors\": [7]", "authors.0:")]
    [InlineData("\"authors\": [\"Someone\"],", "", "authors:")]
    public void Load_BadAuthors_ReportsAuthorsError(string from, string to, string prefix)
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, from, to)));

        Assert.Single(result.Errors);
        Assert.StartsWith(prefix, result.Errors[0]);
    }

    [Theory]
    [InlineData("\"dpad\": \"none\"", "\"dpad\": \"maybe\"")]
    [InlineData("\"dpad\": \"none\"", "\"dpad\": true")]
    [InlineData("\"dpad\": \"none\",", "")]
    public void Load_BadDpad_ReportsDpadError(string from, string to)
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, from, to)));

        Assert.Single(result.Errors);
        Assert.StartsWith("dpad:", result.Errors[0]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("129")]
    [InlineData("02")]
    [InlineData("+3")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1.0")]
    [InlineData("")]
    public void Load_BadButtonKey_ReportsButtonError(string key)
    {
        var json = Replace(ValidJson, "\"10\":", $"\"{key}\":");
        var result = Invalid(MakeValid(json: json));

        Assert.Single(result.Errors);
        Assert.StartsWith($"buttons.{key}:", result.Errors[0]);
    }

    [Fact]
    public void Load_ButtonKeyBoundaries_Accepted()
    {
        var json = Replace(Replace(ValidJson, "\"10\":", "\"128\":"), "\"2\":", "\"1\":");

        var result = ProfileLoader.Load(MakeValid(json: json));

        Assert.Equal([1, 128], result.Profile!.Buttons.Select(b => b.Number));
    }

    [Fact]
    public void Load_NoButtons_ReportsError()
    {
        var json = """
            { "formatVersion": 1, "id": "test-wheel", "name": "N", "authors": ["A"], "buttons": {}, "dpad": "game" }
            """;
        var result = Invalid(MakeProfile("test-wheel", json));

        Assert.Single(result.Errors);
        Assert.StartsWith("buttons:", result.Errors[0]);
    }

    [Fact]
    public void Load_ButtonsNotObject_ReportsError()
    {
        var json = """
            { "formatVersion": 1, "id": "test-wheel", "name": "N", "authors": ["A"], "buttons": [], "dpad": "game" }
            """;
        var result = Invalid(MakeProfile("test-wheel", json));

        Assert.StartsWith("buttons:", Assert.Single(result.Errors));
    }

    [Fact]
    public void Load_ButtonEntryNotObject_ReportsError()
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, "{ \"label\": \"Ten\", \"icon\": \"icons/b.png\" }", "5")));

        Assert.StartsWith("buttons.10:", Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("\"label\": \"Ten\"", "\"label\": \" \"", "buttons.10.label:")]
    [InlineData("\"label\": \"Ten\"", "\"label\": 1", "buttons.10.label:")]
    [InlineData("\"label\": \"Ten\", ", "", "buttons.10.label:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"\"", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": 1", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"icons/missing.png\"", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"..\\\\outside.png\"", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"../outside.png\"", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"C:\\\\Windows\\\\win.ini\"", "buttons.10.icon:")]
    [InlineData("\"icon\": \"icons/b.png\"", "\"icon\": \"/etc/passwd\"", "buttons.10.icon:")]
    public void Load_BadButtonFields_ReportFieldPath(string from, string to, string prefix)
    {
        var result = Invalid(MakeValid(json: Replace(ValidJson, from, to)));

        Assert.Single(result.Errors);
        Assert.StartsWith(prefix, result.Errors[0]);
    }

    [Fact]
    public void Load_IconEscapingFolderToExistingFile_IsRejected()
    {
        File.WriteAllBytes(Path.Combine(_root, "outside.png"), TextureTestData.EncodePng(TextureTestData.Solid(100, 100, 0, 0, 0, 255)));

        var result = Invalid(MakeValid(json: Replace(ValidJson, "icons/b.png", "../outside.png")));

        Assert.Contains("inside the profile folder", Assert.Single(result.Errors));
    }

    [Fact]
    public void Load_IconNotPng_ReportsError()
    {
        var folder = MakeValid();
        File.WriteAllText(Path.Combine(folder, "icons", "b.png"), "this is definitely not a png file at all");

        var result = Invalid(folder);

        Assert.StartsWith("buttons.10.icon:", Assert.Single(result.Errors));
    }

    [Fact]
    public void Load_IconTooShort_ReportsError()
    {
        var folder = MakeValid();
        File.WriteAllBytes(Path.Combine(folder, "icons", "b.png"), [0x89, 0x50, 0x4E, 0x47]);

        Assert.StartsWith("buttons.10.icon:", Assert.Single(Invalid(folder).Errors));
    }

    [Fact]
    public void Load_IconNotSquare_ReportsError()
    {
        var folder = MakeProfile("test-wheel", ValidJson, ("icons/a.png", 100, 100), ("icons/b.png", 128, 100));

        Assert.StartsWith("buttons.10.icon:", Assert.Single(Invalid(folder).Errors));
    }

    [Fact]
    public void Load_IconTooSmall_ReportsError()
    {
        var folder = MakeProfile("test-wheel", ValidJson, ("icons/a.png", 99, 99), ("icons/b.png", 128, 128));

        Assert.StartsWith("buttons.2.icon:", Assert.Single(Invalid(folder).Errors));
    }

    [Fact]
    public void Load_MultipleProblems_CollectsAllErrors()
    {
        var json = """
            {
              "formatVersion": 1,
              "id": "wrong",
              "name": "",
              "authors": [],
              "buttons": {
                "0": { "label": "Zero", "icon": "icons/a.png" },
                "3": { "label": "", "icon": "icons/missing.png" }
              },
              "dpad": "sideways"
            }
            """;
        var result = Invalid(MakeProfile("test-wheel", json, ("icons/a.png", 100, 100)));

        string[] prefixes = ["id:", "name:", "authors:", "buttons.0:", "buttons.3.label:", "buttons.3.icon:", "dpad:"];
        Assert.Equal(prefixes.Length, result.Errors.Count);
        foreach (var prefix in prefixes)
            Assert.Contains(result.Errors, e => e.StartsWith(prefix, StringComparison.Ordinal));
    }

    [Fact]
    public void LoadAll_MissingRoot_ReturnsEmpty()
    {
        Assert.Empty(ProfileLoader.LoadAll(Path.Combine(_root, "does-not-exist")));
    }

    [Fact]
    public void LoadAll_OrdersByNameCaseInsensitive_AndFallsBackToFolderName()
    {
        var profiles = Path.Combine(_root, "profiles");
        Directory.CreateDirectory(profiles);
        string Json(string id, string name) => ValidJson.Replace("test-wheel", id).Replace("Test Wheel", name);

        void Make(string id, string name)
        {
            var folder = MakeProfile(Path.Combine("profiles", id), Json(id, name), ("icons/a.png", 100, 100), ("icons/b.png", 100, 100));
            Assert.True(Directory.Exists(folder));
        }

        Make("zeta", "zeta wheel");
        Make("alpha", "Beta Wheel");
        Make("gamma", "Alpha Wheel");
        MakeProfile(Path.Combine("profiles", "broken-one"), "{ nope");
        File.WriteAllText(Path.Combine(profiles, "stray-file.txt"), "ignored");

        var results = ProfileLoader.LoadAll(profiles);

        Assert.Equal(["gamma", "alpha", "broken-one", "zeta"], results.Select(r => r.FolderName));
        Assert.False(results[2].IsValid);
        Assert.True(results[0].IsValid);
    }
}
