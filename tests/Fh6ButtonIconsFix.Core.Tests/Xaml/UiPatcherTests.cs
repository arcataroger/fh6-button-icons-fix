using System.Xml.Linq;
using Fh6ButtonIconsFix.Core.StringTables;
using Fh6ButtonIconsFix.Core.Xaml;

namespace Fh6ButtonIconsFix.Core.Tests.Xaml;

public class UiPatcherTests
{
    internal const string Header =
        "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:local=\"clr-namespace:Forza.UI\">";

    internal static string Crlf(params string[] lines) => string.Join("\r\n", lines) + "\r\n";

    internal static string Textures() => Crlf(
        Header,
        "<ImageSource x:Key=\"Existing\">/x.png</ImageSource>",
        "</ResourceDictionary>");

    internal static string DefaultStyles() => Crlf(
        Header,
        "<Style x:Key=\"Other\">",
        "<Style.Triggers>",
        "</Style.Triggers>",
        "</Style>",
        "<Style x:Key=\"A_Style_ControllerButtonControl_ControllerInputIcon\" TargetType=\"local:ControllerButtonControl\">",
        "<Style.Triggers>",
        "<MultiDataTrigger><Setter Property=\"A\" Value=\"B\" /></MultiDataTrigger>",
        "</Style.Triggers>",
        "</Style>",
        "<ControlTemplate>",
        "<local:FZTextBlock Text=\"{Binding RawControllerForegroundText, RelativeSource={RelativeSource AncestorType=local:ControllerButtonControl}}\" Style=\"{StaticResource A_Style_FZTextBlock_HorizonA}\" Color=\"{StaticResource H_Color_Primary_Black}\" FontSize=\"20\">",
        "<local:FZTextBlock.Foo />",
        "</local:FZTextBlock>",
        "</ControlTemplate>",
        "</ResourceDictionary>");

    internal static string InputOptions() => Crlf(
        Header,
        "<DataTemplate DataType=\"{x:Type local:Other}\">",
        "<DataTemplate.Triggers>",
        "</DataTemplate.Triggers>",
        "</DataTemplate>",
        "<DataTemplate DataType=\"{x:Type local:CPInputCommand}\">",
        "<Grid>",
        "<local:FZTextBlock x:Name=\"RemapButtonValueText\" Text=\"{Binding Value}\" />",
        "</Grid>",
        "<DataTemplate.Triggers>",
        "</DataTemplate.Triggers>",
        "</DataTemplate>",
        "</ResourceDictionary>");

    private static int Count(string text, string value) => text.Split(value).Length - 1;

    private static void AssertValid(string result)
    {
        Assert.All(result, c => Assert.True(c <= 0x7F));
        XDocument.Parse(result);
    }

    // --- Textures ---

    [Fact]
    public void PatchTextures_AddsTwoImageSourcesPerButton()
    {
        var result = UiPatcher.PatchTextures(Textures(), [25, 1, 2]);

        AssertValid(result);
        Assert.Equal(1 + 6, Count(result, "<ImageSource"));
        Assert.Contains("<ImageSource x:Key=\"FH6WI_Button25\">/ForzaUI;component/Textures/Data_Bound/WheelIcons/Wheel_Controller_25.png</ImageSource>", result);
        Assert.Contains("<ImageSource x:Key=\"FH6WI_Button2_Large\">/ForzaUI;component/Textures/Data_Bound/WheelIcons/Medium/Wheel_Controller_2.png</ImageSource>", result);
        Assert.True(result.IndexOf("FH6WI_Button1\"", StringComparison.Ordinal) < result.IndexOf("FH6WI_Button25\"", StringComparison.Ordinal));
        Assert.True(result.IndexOf("FH6WI_Button25_Large", StringComparison.Ordinal) < result.IndexOf("</ResourceDictionary>", StringComparison.Ordinal));
    }

    [Fact]
    public void PatchTextures_PreservesCrlf()
    {
        var result = UiPatcher.PatchTextures(Textures(), [1]);

        Assert.DoesNotContain("\n", result.Replace("\r\n", ""));
    }

    [Fact]
    public void PatchTextures_UsesLfWhenInputUsesLf()
    {
        var result = UiPatcher.PatchTextures(Textures().Replace("\r\n", "\n"), [1]);

        Assert.DoesNotContain("\r", result);
    }

    // --- Default styles ---

    [Fact]
    public void PatchDefaultStyles_AddsTriggersAndMovesTextBlockAttributes()
    {
        var result = UiPatcher.PatchDefaultStyles(DefaultStyles(), [1, 2, 25]);

        AssertValid(result);
        Assert.Equal(1 + 9, Count(result, "<MultiDataTrigger>"));
        Assert.Contains("Value=\"{StaticResource FH6WI_Button25_Large}\"", result);
        Assert.Contains("Value=\"{StaticResource FH6WI_Button1}\"", result);
        Assert.Equal(3, Count(result, "Value=\"#00000000\""));
        Assert.Equal(3, Count(result, "Value=\"True\""));

        // Icon triggers sit inside the target style, after its existing trigger.
        var styleStart = result.IndexOf("A_Style_ControllerButtonControl_ControllerInputIcon", StringComparison.Ordinal);
        var firstNew = result.IndexOf("FH6WI_Button1}", StringComparison.Ordinal);
        var styleEnd = result.IndexOf("</Style.Triggers>", styleStart, StringComparison.Ordinal);
        Assert.InRange(firstNew, styleStart, styleEnd);

        // The start tag lost Style and Color; they live in the nested style instead.
        var tagStart = result.IndexOf("<local:FZTextBlock Text=", StringComparison.Ordinal);
        var tagEnd = result.IndexOf('>', tagStart);
        var tag = result[tagStart..tagEnd];
        Assert.DoesNotContain("Style=", tag);
        Assert.DoesNotContain("Color=", tag);
        Assert.Contains("FontSize=\"20\"", tag);
        Assert.Contains("<local:FZTextBlock.Style>", result);
        Assert.Contains("<Setter Property=\"Color\" Value=\"{StaticResource H_Color_Primary_Black}\" />", result);
        Assert.True(result.IndexOf("</local:FZTextBlock.Style>", StringComparison.Ordinal) < result.LastIndexOf("</local:FZTextBlock>", StringComparison.Ordinal));
    }

    [Fact]
    public void PatchDefaultStyles_MissingTextBlockAttribute_Throws()
    {
        var xaml = DefaultStyles().Replace(" Color=\"{StaticResource H_Color_Primary_Black}\"", "");

        var ex = Assert.Throws<XamlPatchException>(() => UiPatcher.PatchDefaultStyles(xaml, [1]));
        Assert.Contains("H_Color_Primary_Black", ex.Message);
    }

    [Fact]
    public void PatchDefaultStyles_MissingStyleAnchor_NamesAnchorAndEntry()
    {
        var xaml = DefaultStyles().Replace("A_Style_ControllerButtonControl_ControllerInputIcon", "Renamed");

        var ex = Assert.Throws<XamlPatchException>(() => UiPatcher.PatchDefaultStyles(xaml, [1]));
        Assert.Contains("A_Style_ControllerButtonControl_ControllerInputIcon", ex.Message);
        Assert.Contains(UiPatcher.DefaultStylesEntry, ex.Message);
    }

    [Fact]
    public void PatchDefaultStyles_DuplicatedTextBlockAnchor_Throws()
    {
        var xaml = DefaultStyles();
        var block = xaml[xaml.IndexOf("<local:FZTextBlock Text=", StringComparison.Ordinal)..];
        xaml = xaml.Replace("</ControlTemplate>", block[..block.IndexOf("</ControlTemplate>", StringComparison.Ordinal)] + "</ControlTemplate>");

        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchDefaultStyles(xaml, [1]));
    }

    // --- Input options ---

    private static IReadOnlyList<SettingsRowText> Rows(params LanguageTexts[] languages) =>
        SettingsTexts.Build(languages, [1, 2], includeDpad: true);

    [Fact]
    public void PatchInputOptions_AddsConverterIconAndOneTriggerPerRow()
    {
        var pt = new LanguageTexts("PT-BR", StringTables.StringTableTestData.Portuguese());
        var rows = Rows(pt);

        var result = UiPatcher.PatchInputOptions(InputOptions(), [1, 2], rows);

        AssertValid(result);
        Assert.Equal(rows.Count, Count(result, "<MultiDataTrigger>"));
        Assert.Contains("<local:StringSubstitutionConverter x:Key=\"FH6WI_AsciiFold\">", result);
        Assert.Contains("<local:StringSubstitution Find=\"&#xC3;&#xA3;\" Replace=\"a\" />", result);
        Assert.Contains("<local:StringSubstitution Find=\"&#xE3;\" Replace=\"a\" />", result);
        Assert.Contains("Value=\"Dispositivo 1: Botao 1\"", result);
        Assert.Contains("Value=\"{StaticResource FH6WI_Button2_Large}\"", result);
        Assert.Contains("Value=\"{StaticResource A_BitmapImage_ControllerButton_DPadUp_Large}\"", result);
        Assert.Contains("Value=\"{StaticResource A_BitmapImage_ControllerButton_DPadRight_Large}\"", result);
        Assert.Contains("<local:FZMaterial x:Name=\"FH6WIRemapIcon\"", result);

        // Converter precedes the CPInputCommand template; icon precedes the value text; triggers are in the right template.
        var template = result.IndexOf("CPInputCommand", StringComparison.Ordinal);
        Assert.True(result.IndexOf("FH6WI_AsciiFold\">", StringComparison.Ordinal) < template);
        Assert.True(result.IndexOf("<local:FZMaterial", StringComparison.Ordinal) < result.IndexOf("x:Name=\"RemapButtonValueText\"", StringComparison.Ordinal));
        Assert.True(result.IndexOf("<MultiDataTrigger>", StringComparison.Ordinal) > template);
    }

    [Fact]
    public void PatchInputOptions_RowOrderIsPreserved()
    {
        var en = new LanguageTexts("EN", StringTables.StringTableTestData.English());
        var rows = Rows(en);

        var result = UiPatcher.PatchInputOptions(InputOptions(), [1, 2], rows);

        Assert.True(result.IndexOf("Device 1: Button 1\"", StringComparison.Ordinal) < result.IndexOf("Device 1: Button 2\"", StringComparison.Ordinal));
        Assert.True(result.IndexOf("Device 1: Button 2\"", StringComparison.Ordinal) < result.IndexOf("Device 1: Switch 1 Up\"", StringComparison.Ordinal));
    }

    [Fact]
    public void PatchInputOptions_EscapesAttributeValues()
    {
        var rows = new[] { new SettingsRowText("A & \"B\" <C>", 1, null) };

        var result = UiPatcher.PatchInputOptions(InputOptions(), [1], rows);

        AssertValid(result);
        Assert.Contains("Value=\"A &amp; &quot;B&quot; &lt;C&gt;\"", result);
    }

    [Fact]
    public void PatchInputOptions_RowButtonNotInButtons_Throws()
    {
        var rows = new[] { new SettingsRowText("x", 7, null) };

        Assert.Throws<ArgumentException>(() => UiPatcher.PatchInputOptions(InputOptions(), [1], rows));
    }

    [Fact]
    public void PatchInputOptions_PreservesCrlf()
    {
        var result = UiPatcher.PatchInputOptions(InputOptions(), [1], [new SettingsRowText("Button 1", 1, null)]);

        Assert.DoesNotContain("\n", result.Replace("\r\n", ""));
    }

    [Fact]
    public void PatchInputOptions_MissingConverterAnchor_Throws()
    {
        var xaml = InputOptions().Replace("CPInputCommand", "Renamed");

        var ex = Assert.Throws<XamlPatchException>(() => UiPatcher.PatchInputOptions(xaml, [1], []));
        Assert.Contains("CPInputCommand", ex.Message);
        Assert.Contains(UiPatcher.InputOptionsEntry, ex.Message);
    }

    // --- Common rules ---

    [Fact]
    public void Patch_AlreadyPatchedInput_IsRefused()
    {
        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchTextures(UiPatcher.PatchTextures(Textures(), [1]), [1]));
        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchTextures(Textures().Replace("Existing", "G29_All_Button1"), [1]));
        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchDefaultStyles(DefaultStyles().Replace("FontSize", "G29RemapIcon"), [1]));
        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchInputOptions(InputOptions().Replace("<Grid>", "<Grid Name=\"FH6WIRemapIcon\">"), [1], []));
    }

    [Fact]
    public void Patch_NonAsciiInput_IsRefused()
    {
        Assert.Throws<XamlPatchException>(() => UiPatcher.PatchTextures(Textures().Replace("Existing", "Existão"), [1]));
    }

    [Fact]
    public void Patch_DuplicatedRootAnchor_IsRefused()
    {
        var ex = Assert.Throws<XamlPatchException>(() => UiPatcher.PatchTextures(Textures() + "</ResourceDictionary>", [1]));
        Assert.Contains("</ResourceDictionary>", ex.Message);
        Assert.Contains(UiPatcher.TexturesEntry, ex.Message);
    }

    [Fact]
    public void Patch_InvalidButtons_Throw()
    {
        Assert.Throws<ArgumentException>(() => UiPatcher.PatchTextures(Textures(), []));
        Assert.Throws<ArgumentException>(() => UiPatcher.PatchTextures(Textures(), [1, 1]));
        Assert.Throws<ArgumentException>(() => UiPatcher.PatchTextures(Textures(), [0]));
        Assert.Throws<ArgumentException>(() => UiPatcher.PatchTextures(Textures(), [129]));
    }

    [Fact]
    public void HasPatchMarks_DetectsAllMarks()
    {
        Assert.False(UiPatcher.HasPatchMarks(Textures()));
        Assert.True(UiPatcher.HasPatchMarks("x FH6WI_Button1"));
        Assert.True(UiPatcher.HasPatchMarks("x G29_All_Button1"));
        Assert.True(UiPatcher.HasPatchMarks("x FH6WIRemapIcon"));
        Assert.True(UiPatcher.HasPatchMarks("x G29RemapIcon"));
    }
}
