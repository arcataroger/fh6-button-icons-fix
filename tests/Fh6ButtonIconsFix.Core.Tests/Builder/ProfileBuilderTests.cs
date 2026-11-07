using System.Text.Json;
using Fh6ButtonIconsFix.Core.Builder;
using Fh6ButtonIconsFix.Core.Catalog;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Tests.Builder;

public sealed class ProfileBuilderTests : IDisposable
{
    private const string CatalogJson = """
        [
          { "model": "Logitech G29", "platforms": "PC, PS4, PS5", "style": "playstation", "usb": [ { "vid": "046d", "pid": "c24f" } ] },
          { "model": "Thrustmaster T300 RS", "platforms": "PC, Xbox One", "style": "xbox", "usb": [] }
        ]
        """;

    private readonly string _temp = Path.Combine(Path.GetTempPath(), "fh6bif-builder-" + Guid.NewGuid().ToString("N"));
    private readonly WheelCatalog _catalog;
    private readonly FakeButtonSource _source = new();
    private TimeSpan _now = TimeSpan.Zero;

    public ProfileBuilderTests()
    {
        Directory.CreateDirectory(_temp);
        var path = Path.Combine(_temp, "catalog.json");
        File.WriteAllText(path, CatalogJson);
        _catalog = WheelCatalog.Load(path).Catalog!;
    }

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    private ProfileBuilder NewBuilder(IEnumerable<string>? taken = null, string? gameVersion = "3.461.691.0") =>
        new(_catalog, taken ?? [], gameVersion);

    private CatalogModel G29 => _catalog.Models[0];

    private CatalogModel T300 => _catalog.Models[1];

    private static SymbolSet Symbols() => new(Path.Combine(FindRepoRoot(), SymbolSet.FolderName));

    /// <summary>Presses a button (or the POV) on the fake wheel, holds it long enough, then releases it.</summary>
    private void Press(ProfileBuilder builder, int? button = null, PovDirection pov = PovDirection.None)
    {
        _source.Release();
        builder.Poll(_now += TimeSpan.FromMilliseconds(100));
        if (button is { } b)
            _source.Buttons.Add(b);
        _source.Pov = pov;
        builder.Poll(_now += TimeSpan.FromMilliseconds(10));
        builder.Poll(_now += TimeSpan.FromMilliseconds(200));
        _source.Release();
        builder.Poll(_now += TimeSpan.FromMilliseconds(10));
    }

    private ProfileBuilder AtButtonsStep()
    {
        var builder = NewBuilder();
        builder.SetSource(_source);
        builder.SelectModel(G29);
        Assert.True(builder.Next());
        return builder;
    }

    /// <summary>Maps every remaining item of the step to button 1, 2, 3, ... in order.</summary>
    private void MapAllButtons(ProfileBuilder builder)
    {
        var n = 1;
        while (builder.Current is not null)
            Press(builder, n++);
    }

    private ProfileBuilder AtExtrasStep()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        Assert.True(builder.Next());
        builder.NoShifter();
        Assert.True(builder.Next());
        Assert.Equal(BuilderStep.Extras, builder.Step);
        return builder;
    }

    private ProfileBuilder AtSaveStep(bool catalogModel = true)
    {
        var builder = AtButtonsStep();
        if (!catalogModel)
            builder.SelectModel(null);
        MapAllButtons(builder);
        builder.Next();
        builder.NoShifter();
        builder.Next();
        Assert.True(builder.Next());
        Assert.Equal(BuilderStep.Save, builder.Step);
        return builder;
    }

    // ---- Steps ----

    [Fact]
    public void Wheel_CanContinueOnlyWithASource()
    {
        var builder = NewBuilder();
        Assert.False(builder.CanContinue);
        Assert.False(builder.Next());
        builder.SetSource(_source);
        Assert.True(builder.CanContinue);
        Assert.True(builder.Next());
        Assert.Equal(BuilderStep.Buttons, builder.Step);
    }

    [Fact]
    public void ButtonsItems_AreFaceThenCommonIncludingTheDpad()
    {
        var builder = AtButtonsStep();
        var ids = builder.StepItems.Select(s => s.Id).ToList();
        Assert.Equal("cross", ids[0]);
        Assert.Equal("home", ids[12]);
        Assert.Equal("plus", ids[13]);
        Assert.Contains("dpad-right", ids);
        Assert.DoesNotContain("gear-1", ids);
        Assert.Equal("cross", builder.Current);
    }

    [Fact]
    public void Buttons_CanContinueWhenEveryItemHasAResult()
    {
        var builder = AtButtonsStep();
        Assert.False(builder.CanContinue);
        MapAllButtons(builder);
        Assert.Null(builder.Current);
        Assert.True(builder.CanContinue);
    }

    [Fact]
    public void Back_GoesToThePreviousStepAndStopsAtWheel()
    {
        var builder = AtButtonsStep();
        Assert.True(builder.Back());
        Assert.Equal(BuilderStep.Wheel, builder.Step);
        Assert.False(builder.Back());
    }

    [Fact]
    public void ChangingStep_ClearsCurrentAndMessage()
    {
        var builder = AtButtonsStep();
        Press(builder, 5);
        Press(builder, 5); // duplicate
        Assert.NotNull(builder.Message);
        builder.Back();
        Assert.Null(builder.Message);
        Assert.Null(builder.Current);
        builder.Next();
        Assert.Equal("circle", builder.Current);
    }

    [Fact]
    public void Shifter_StepCapturesStraightAway()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        Assert.Equal(BuilderStep.Shifter, builder.Step);
        Assert.True(builder.HasShifter);
        Assert.False(builder.CanContinue);
        Assert.Equal("gear-1", builder.Current);
        Assert.Equal(8, builder.StepItems.Count);

        Press(builder, 40);
        Assert.Equal(new ButtonResult(40), builder.Results["gear-1"]);
    }

    [Fact]
    public void Shifter_WhenPresent_NeedsEveryGear()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        var n = 40;
        while (builder.Current is not null)
            Press(builder, n++);
        Assert.True(builder.CanContinue);
        Assert.Equal(new ButtonResult(40), builder.Results["gear-1"]);
    }

    [Fact]
    public void NoShifter_ClearsResultsAndAllowsContinue()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        Press(builder, 40);
        Assert.True(builder.Results.ContainsKey("gear-1"));

        builder.NoShifter();
        Assert.False(builder.HasShifter);
        Assert.DoesNotContain(builder.Results, r => r.Key.StartsWith("gear"));
        Assert.Null(builder.Current);
        Assert.True(builder.CanContinue);

        Press(builder, 99);
        Assert.DoesNotContain(builder.Results, r => r.Key.StartsWith("gear"));
        Assert.True(builder.Next());
        Assert.Equal(BuilderStep.Extras, builder.Step);
    }

    [Fact]
    public void NoShifter_OutsideTheShifterStep_Throws()
    {
        var builder = AtButtonsStep();
        Assert.Throws<InvalidOperationException>(builder.NoShifter);
    }

    [Fact]
    public void NoShifter_IsSavedWithoutGears()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        builder.NoShifter();
        builder.Next();
        builder.Next();

        using var document = JsonDocument.Parse(builder.BuildProfileJson());
        Assert.DoesNotContain(document.RootElement.GetProperty("buttons").EnumerateObject(), b => b.Value.GetString()!.StartsWith("gear"));
    }

    [Fact]
    public void Shifter_BackFromExtras_CapturesAgain()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        builder.NoShifter();
        builder.Next();
        Assert.Equal(BuilderStep.Extras, builder.Step);

        builder.Back();
        Assert.Equal(BuilderStep.Shifter, builder.Step);
        Assert.True(builder.HasShifter);
        Assert.Equal("gear-1", builder.Current);
        Assert.False(builder.CanContinue);
        Press(builder, 40);
        Assert.Equal(new ButtonResult(40), builder.Results["gear-1"]);
    }

    // ---- Wheel selection ----

    [Fact]
    public void CatalogModel_LocksTheStyle()
    {
        var builder = NewBuilder();
        builder.SelectModel(T300);
        Assert.Equal(SymbolStyle.Xbox, builder.Style);
        Assert.Throws<InvalidOperationException>(() => builder.SetStyle(SymbolStyle.PlayStation));

        builder.SelectModel(null);
        builder.SetStyle(SymbolStyle.PlayStation);
        Assert.Equal(SymbolStyle.PlayStation, builder.Style);
    }

    [Fact]
    public void ChangingModel_ClearsResultsAndExtras()
    {
        var builder = AtExtrasStep();
        Press(builder, 77);
        builder.AssignExtra("horn");
        Assert.NotEmpty(builder.Results);
        Assert.NotEmpty(builder.Extras);

        builder.SelectModel(T300);
        Assert.Empty(builder.Results);
        Assert.Empty(builder.Extras);
    }

    [Fact]
    public void ChangingStyle_ClearsResults()
    {
        var builder = AtButtonsStep();
        Press(builder, 3);
        builder.SelectModel(null);
        builder.SetStyle(SymbolStyle.PlayStation); // same style, nothing to clear yet
        builder.SelectModel(null);
        Assert.Empty(builder.Results);

        builder.Back();
        builder.Next();
        Press(builder, 3);
        Assert.NotEmpty(builder.Results);
        builder.SetStyle(SymbolStyle.Xbox);
        Assert.Empty(builder.Results);
    }

    // ---- Capture ----

    [Fact]
    public void Capture_RecordsTheButtonAndMovesToTheNextItem()
    {
        var builder = AtButtonsStep();
        Press(builder, 7);
        Assert.Equal(new ButtonResult(7), builder.Results["cross"]);
        Assert.Equal("circle", builder.Current);
        Assert.Equal("Button 7", builder.LastCaptured);
        Assert.Null(builder.Message);
    }

    [Fact]
    public void Skip_MarksTheItemAndMovesOn()
    {
        var builder = AtButtonsStep();
        builder.Skip();
        Assert.IsType<SkippedResult>(builder.Results["cross"]);
        Assert.Equal("circle", builder.Current);
    }

    [Fact]
    public void Select_ReopensAnItemAndCaptureReplacesTheResult()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Select("square");
        Assert.Equal("square", builder.Current);
        Press(builder, 50);
        Assert.Equal(new ButtonResult(50), builder.Results["square"]);
        Assert.Null(builder.Current);
    }

    [Fact]
    public void Select_ReusingTheItemsOwnButtonIsNotADuplicate()
    {
        var builder = AtButtonsStep();
        Press(builder, 7);
        builder.Select("cross");
        Press(builder, 7);
        Assert.Null(builder.Message);
        Assert.Equal(new ButtonResult(7), builder.Results["cross"]);
    }

    [Fact]
    public void Select_RejectsItemsOfAnotherStep()
    {
        var builder = AtButtonsStep();
        Assert.Throws<ArgumentException>(() => builder.Select("gear-1"));
    }

    [Fact]
    public void Duplicate_RecordsNothingAndExplains()
    {
        var builder = AtButtonsStep();
        Press(builder, 7);
        Press(builder, 7);
        Assert.Equal("circle", builder.Current);
        Assert.False(builder.Results.ContainsKey("circle"));
        Assert.Equal("That button is already Cross. Press Circle, or click Cross below to map it again.", builder.Message);
    }

    [Fact]
    public void Duplicate_UsesTheXboxLabels()
    {
        var builder = NewBuilder();
        builder.SetSource(_source);
        builder.SelectModel(T300);
        builder.Next();
        Press(builder, 7);
        Press(builder, 7);
        Assert.Equal("That button is already A. Press B, or click A below to map it again.", builder.Message);
    }

    [Fact]
    public void Duplicate_AcceptedPressClearsTheMessage()
    {
        var builder = AtButtonsStep();
        Press(builder, 7);
        Press(builder, 7);
        Press(builder, 8);
        Assert.Null(builder.Message);
    }

    [Fact]
    public void Duplicate_IncludesExtras()
    {
        var builder = AtExtrasStep();
        Press(builder, 77);
        builder.AssignExtra("horn");
        builder.Back();
        builder.Back();
        builder.Select("cross");
        Press(builder, 77);
        Assert.Equal("That button is already Horn. Press Cross, or click Horn below to map it again.", builder.Message);
    }

    [Fact]
    public void PovDpad_IsRecordedAsPov_AndSavedAsDpadGame()
    {
        var builder = AtButtonsStep();
        MapUntil(builder, "dpad-up");
        foreach (var (direction, id) in new[]
        {
            (PovDirection.Up, "dpad-up"), (PovDirection.Down, "dpad-down"),
            (PovDirection.Left, "dpad-left"), (PovDirection.Right, "dpad-right"),
        })
        {
            Assert.Equal(id, builder.Current);
            Press(builder, pov: direction);
            Assert.Equal(new PovResult(direction), builder.Results[id]);
        }

        Assert.Equal("D-pad right", builder.Results["dpad-right"].Describe());
        using var json = JsonDocument.Parse(builder.BuildProfileJson());
        Assert.Equal("game", json.RootElement.GetProperty("dpad").GetString());
        var buttons = json.RootElement.GetProperty("buttons").EnumerateObject().Select(p => p.Value.GetString()).ToList();
        Assert.DoesNotContain(buttons, v => v!.StartsWith("dpad-"));
    }

    [Fact]
    public void ButtonDpad_IsSavedAsButtonsAndDpadNone()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        using var json = JsonDocument.Parse(builder.BuildProfileJson());
        Assert.Equal("none", json.RootElement.GetProperty("dpad").GetString());
        var buttons = json.RootElement.GetProperty("buttons");
        Assert.Equal("dpad-up", buttons.GetProperty("19").GetString());
    }

    [Fact]
    public void Pov_IsRejectedOnANonDpadItem()
    {
        var builder = AtButtonsStep();
        Press(builder, pov: PovDirection.Up);
        Assert.Equal("The D-pad can only be mapped to the D-pad directions.", builder.Message);
        Assert.Empty(builder.Results);
        Assert.Equal("cross", builder.Current);
    }

    [Fact]
    public void PovDirectionAlreadyUsed_IsADuplicate()
    {
        var builder = AtButtonsStep();
        MapUntil(builder, "dpad-up");
        Press(builder, pov: PovDirection.Up);
        Press(builder, pov: PovDirection.Up);
        Assert.Equal("That button is already D-pad up. Press D-pad down, or click D-pad up below to map it again.", builder.Message);
    }

    private void MapUntil(ProfileBuilder builder, string symbolId)
    {
        var n = 1;
        while (builder.Current != symbolId)
            Press(builder, n++);
    }

    // ---- Extras ----

    [Fact]
    public void Extras_PendingAssignRemoveAndAvailableList()
    {
        var builder = AtExtrasStep();
        Assert.True(builder.CanContinue);

        Press(builder, 30);
        Assert.Equal(30, builder.PendingExtra);
        Assert.False(builder.CanContinue);

        var available = builder.AvailableExtraSymbols.Select(s => s.Id).ToList();
        Assert.DoesNotContain("cross", available);
        Assert.Contains("horn", available);
        Assert.Contains("gear-1", available);

        builder.AssignExtra("horn");
        Assert.Null(builder.PendingExtra);
        Assert.Equal([new ExtraButton(30, "horn")], builder.Extras);
        Assert.DoesNotContain(builder.AvailableExtraSymbols, s => s.Id == "horn");
        Assert.True(builder.CanContinue);

        builder.RemoveExtra(30);
        Assert.Empty(builder.Extras);
        Assert.Contains(builder.AvailableExtraSymbols, s => s.Id == "horn");
    }

    [Fact]
    public void Extras_NoPollingWhilePending_AndCancel()
    {
        var builder = AtExtrasStep();
        Press(builder, 30);
        Press(builder, 31);
        Assert.Equal(30, builder.PendingExtra);
        builder.CancelExtra();
        Assert.Null(builder.PendingExtra);
        Press(builder, 31);
        Assert.Equal(31, builder.PendingExtra);
    }

    [Fact]
    public void Extras_UsedNumberShowsAMessage_AndPovIsIgnored()
    {
        var builder = AtExtrasStep();
        Press(builder, 1);
        Assert.Null(builder.PendingExtra);
        Assert.Equal("That button is already Cross.", builder.Message);

        Press(builder, pov: PovDirection.Left);
        Assert.Null(builder.PendingExtra);
    }

    [Fact]
    public void Extras_AssignRequiresAPendingButtonAndAnAvailableSymbol()
    {
        var builder = AtExtrasStep();
        Assert.Throws<InvalidOperationException>(() => builder.AssignExtra("horn"));
        Press(builder, 30);
        Assert.Throws<ArgumentException>(() => builder.AssignExtra("cross"));
    }

    // ---- Save step ----

    [Fact]
    public void DisplayName_ComesFromTheCatalogOrIsBuiltFromTheTypedName()
    {
        var catalog = AtSaveStep();
        Assert.Equal("Logitech G29 (PC, PS4, PS5)", catalog.DisplayName);

        var typed = AtSaveStep(catalogModel: false);
        typed.ModelName = "  Cammus C5 ";
        Assert.Equal("Cammus C5 (PC, PS4, PS5)", typed.DisplayName);
        typed.SetStyle(SymbolStyle.Xbox);
        Assert.Equal("Cammus C5 (PC, Xbox One, Xbox Series X|S)", typed.DisplayName);
    }

    [Fact]
    public void SaveStep_NeedsAModelNameOffCatalog()
    {
        var builder = AtSaveStep(catalogModel: false);
        Assert.False(builder.CanContinue);
        builder.ModelName = "   ";
        Assert.False(builder.CanContinue);
        builder.ModelName = "Cammus C5";
        Assert.True(builder.CanContinue);
        Assert.True(AtSaveStep().CanContinue);
    }

    [Fact]
    public void Json_HasTheFormat2ShapeAndLoadsWithTheProfileLoader()
    {
        var builder = AtSaveStep();
        builder.Credit = "  marinsgabriel1997 ";
        var json = builder.BuildProfileJson();

        Assert.DoesNotContain("\r", json);
        Assert.StartsWith(
            "{\n  \"formatVersion\": 2,\n  \"id\": \"logitech-g29-marinsgabriel1997\",\n"
            + "  \"model\": \"Logitech G29 (PC, PS4, PS5)\",\n  \"style\": \"playstation\",\n"
            + "  \"authors\": [\n    \"marinsgabriel1997\"\n  ],\n  \"gameVersion\": \"3.461.691.0\",\n"
            + "  \"confirmations\": 0,\n  \"buttons\": {\n    \"1\": \"cross\"",
            json);
        Assert.DoesNotContain("\"issue\"", json);

        using var document = JsonDocument.Parse(json);
        var keys = document.RootElement.GetProperty("buttons").EnumerateObject().Select(p => int.Parse(p.Name)).ToList();
        Assert.Equal(keys.OrderBy(k => k), keys);

        var folder = Path.Combine(_temp, "logitech-g29-marinsgabriel1997");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "profile.json"), json);
        var result = ProfileLoader.Load(folder, Symbols(), ProfileSource.Local);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Equal(DpadMode.None, result.Profile!.Dpad);
        Assert.Equal(["marinsgabriel1997"], result.Profile.Authors);
    }

    [Fact]
    public void Json_WithoutCreditOrGameVersion_OmitsThemAndLoads()
    {
        var builder = NewBuilder(gameVersion: null);
        builder.SetSource(_source);
        builder.SelectModel(T300);
        builder.Next();
        MapAllButtons(builder);
        builder.Next();
        builder.NoShifter();
        builder.Next();
        builder.Next();

        var json = builder.BuildProfileJson();
        Assert.DoesNotContain("gameVersion", json);
        Assert.Contains("\"authors\": []", json);
        Assert.Contains("\"id\": \"thrustmaster-t300-rs-local\"", json);
        Assert.Contains("\"style\": \"xbox\"", json);

        var folder = Path.Combine(_temp, "thrustmaster-t300-rs-local");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "profile.json"), json);
        var result = ProfileLoader.Load(folder, Symbols(), ProfileSource.Local);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Json_IncludesShifterAndExtras()
    {
        var builder = AtButtonsStep();
        MapAllButtons(builder);
        builder.Next();
        var n = 40;
        while (builder.Current is not null)
            Press(builder, n++);
        builder.Next();
        Press(builder, 99);
        builder.AssignExtra("horn");

        using var document = JsonDocument.Parse(builder.BuildProfileJson());
        var buttons = document.RootElement.GetProperty("buttons");
        Assert.Equal("gear-1", buttons.GetProperty("40").GetString());
        Assert.Equal("gear-r", buttons.GetProperty("47").GetString());
        Assert.Equal("horn", buttons.GetProperty("99").GetString());
    }

    [Fact]
    public void Json_SkippedItemsAreOmitted()
    {
        var builder = AtButtonsStep();
        builder.Skip();
        Press(builder, 4);
        using var document = JsonDocument.Parse(builder.BuildProfileJson());
        var buttons = document.RootElement.GetProperty("buttons");
        Assert.Single(buttons.EnumerateObject());
        Assert.Equal("circle", buttons.GetProperty("4").GetString());
    }

    // ---- Ids and saving ----

    [Fact]
    public void Id_UsesTheModelSlugAndTheCreditSlugOrLocal()
    {
        var builder = AtButtonsStep();
        Assert.Equal("logitech-g29-local", builder.ProposeId(null));
        builder.Credit = "Gabriel M. @ Marins!";
        Assert.Equal("logitech-g29-gabriel-m-marins", builder.ProposeId(null));
        builder.Credit = "@@";
        Assert.Equal("logitech-g29-local", builder.ProposeId(null));

        builder.SelectModel(null);
        builder.ModelName = "Cammus C5 (Pro)";
        Assert.Equal("cammus-c5-pro-local", builder.ProposeId(null));
        builder.ModelName = "***";
        Assert.Equal("wheel-local", builder.ProposeId(null));
    }

    [Fact]
    public void Id_AvoidsTakenIdsAndExistingFolders()
    {
        var builder = NewBuilder(["logitech-g29-local", "logitech-g29-local-2"]);
        builder.SelectModel(G29);
        Assert.Equal("logitech-g29-local-3", builder.ProposeId(null));

        Directory.CreateDirectory(Path.Combine(_temp, "logitech-g29-local-3"));
        Assert.Equal("logitech-g29-local-4", builder.ProposeId(_temp));
    }

    [Fact]
    public void Save_WritesTheProfileAndSetsTheSavedId()
    {
        var builder = AtSaveStep();
        builder.Credit = "me";
        var root = Path.Combine(_temp, "profiles");

        var folder = builder.Save(root);

        Assert.Equal(Path.Combine(root, "logitech-g29-me"), folder);
        Assert.Equal("logitech-g29-me", builder.SavedId);
        var bytes = File.ReadAllBytes(Path.Combine(folder, "profile.json"));
        Assert.NotEqual(0xEF, bytes[0]);
        var text = System.Text.Encoding.UTF8.GetString(bytes);
        Assert.DoesNotContain("\r", text);
        Assert.Equal(builder.BuildProfileJson() + "\n", text);

        var result = ProfileLoader.Load(folder, Symbols(), ProfileSource.Local);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Save_ThrowsOutsideASavableSaveStep()
    {
        var early = AtButtonsStep();
        Assert.Throws<InvalidOperationException>(() => early.Save(_temp));

        var builder = AtSaveStep(catalogModel: false);
        Assert.Throws<InvalidOperationException>(() => builder.Save(_temp));
    }

    [Fact]
    public void SaveStep_CannotContinueWhenNothingWasMapped()
    {
        var builder = AtButtonsStep();
        while (builder.Current is not null)
            builder.Skip();
        builder.Next();
        builder.NoShifter();
        builder.Next();
        builder.Next();
        Assert.Equal(BuilderStep.Save, builder.Step);
        Assert.False(builder.CanContinue);
    }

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
    public void Poll_AfterARejectedDuplicateTap_TheNextTapsAreCaptured()
    {
        var builder = AtButtonsStep();

        // Short taps polled every 16 ms, like the builder window: shorter than StableTime.
        void Tap(int number)
        {
            _source.Buttons.Add(number);
            for (var i = 0; i < 4; i++)
                builder.Poll(_now += TimeSpan.FromMilliseconds(16));
            _source.Release();
            for (var i = 0; i < 4; i++)
                builder.Poll(_now += TimeSpan.FromMilliseconds(16));
        }

        for (var n = 1; n <= 5; n++)
            Tap(n);
        Tap(3);
        Assert.NotNull(builder.Message);

        for (var n = 6; n <= 12; n++)
            Tap(n);

        Assert.Equal(12, builder.Results.Count);
        Assert.Equal(new ButtonResult(12), builder.Results[builder.StepItems[11].Id]);
    }
}
