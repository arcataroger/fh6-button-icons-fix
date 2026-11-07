using Fh6ButtonIconsFix.Core.StringTables;

namespace Fh6ButtonIconsFix.Core.Tests.StringTables;

public class SettingsTextsTests
{
    private static LanguageTexts En() => StringTableTestData.Language("EN", StringTableTestData.English());

    private static LanguageTexts PtBr() => StringTableTestData.Language("PT-BR", StringTableTestData.Portuguese());

    [Fact]
    public void Build_EnglishButtonsAndDpad()
    {
        var rows = SettingsTexts.Build([En()], [3], includeDpad: true);

        Assert.Equal(
        [
            new SettingsRowText("Device 1: Button 3", 3, null),
            new SettingsRowText("Device 1: Switch 1 Up", null, DpadDirection.Up),
            new SettingsRowText("Device 1: Switch 1 Down", null, DpadDirection.Down),
            new SettingsRowText("Device 1: Switch 1 Left", null, DpadDirection.Left),
            new SettingsRowText("Device 1: Switch 1 Right", null, DpadDirection.Right),
        ], rows);
    }

    [Fact]
    public void Build_PortugueseTexts()
    {
        var rows = SettingsTexts.Build([PtBr()], [3], includeDpad: true);

        Assert.Equal("Dispositivo 1: Botão 3", rows[0].Text);
        Assert.Equal("Dispositivo 1: Trocar 1 Para Cima", rows[1].Text);
        Assert.Equal(DpadDirection.Up, rows[1].Direction);
    }

    [Fact]
    public void Build_OrdersButtonsAscendingThenLanguagesThenDirections()
    {
        var rows = SettingsTexts.Build([En(), PtBr()], [2, 1], includeDpad: true);

        Assert.Equal(
        [
            "Device 1: Button 1", "Dispositivo 1: Botão 1",
            "Device 1: Button 2", "Dispositivo 1: Botão 2",
            "Device 1: Switch 1 Up", "Dispositivo 1: Trocar 1 Para Cima",
            "Device 1: Switch 1 Down", "Dispositivo 1: Trocar 1 Para Baixo",
            "Device 1: Switch 1 Left", "Dispositivo 1: Trocar 1 Para a Esquerda",
            "Device 1: Switch 1 Right", "Dispositivo 1: Trocar 1 Para a Direita",
        ], rows.Select(r => r.Text));
    }

    [Fact]
    public void Build_IdenticalLanguagesAreDeduplicated()
    {
        var gb = StringTableTestData.Language("EN-GB", StringTableTestData.English());

        var rows = SettingsTexts.Build([En(), gb], [1], includeDpad: true);

        Assert.Equal(5, rows.Count);
    }

    [Fact]
    public void Build_BothDirectionKeysWithSameText_GiveOneRow()
    {
        var strings = StringTableTestData.English();
        strings["IDS_InputDirection_Forward"] = "Up";
        strings["IDS_InputDirection_Backward"] = "Down";
        strings["IDS_InputDirection_Left"] = "Left";
        strings["IDS_InputDirection_Right"] = "Right";

        var rows = SettingsTexts.Build([StringTableTestData.Language("EN", strings)], [1], includeDpad: true);

        Assert.Equal(5, rows.Count);
    }

    [Fact]
    public void Build_BothDirectionKeysWithDifferentText_GiveTwoRows()
    {
        var strings = StringTableTestData.English();
        strings["IDS_InputDirection_Forward"] = "Forward";

        var rows = SettingsTexts.Build([StringTableTestData.Language("EN", strings)], [], includeDpad: true);

        Assert.Equal(["Device 1: Switch 1 Up", "Device 1: Switch 1 Forward"], rows.Where(r => r.Direction == DpadDirection.Up).Select(r => r.Text));
    }

    [Fact]
    public void Build_WithoutDpad_OnlyButtons()
    {
        var rows = SettingsTexts.Build([En()], [1, 2], includeDpad: false);

        Assert.All(rows, r => Assert.NotNull(r.Button));
        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public void MissingKey_ReportsFirstMissingRequirement()
    {
        Assert.Null(SettingsTexts.MissingKey(PtBr()));
        Assert.Null(SettingsTexts.MissingKey(En()));

        var strings = StringTableTestData.English();
        strings.Remove("IDS_Device");
        Assert.Equal("IDS_Device", SettingsTexts.MissingKey(StringTableTestData.Language("EN", strings)));

        strings = StringTableTestData.English();
        strings.Remove("IDS_Right");
        Assert.Contains("IDS_Right", SettingsTexts.MissingKey(StringTableTestData.Language("EN", strings)));
    }
}
