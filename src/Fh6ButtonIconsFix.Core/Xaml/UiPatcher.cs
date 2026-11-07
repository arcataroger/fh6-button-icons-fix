using System.Text;
using System.Xml.Linq;
using Fh6ButtonIconsFix.Core.StringTables;

namespace Fh6ButtonIconsFix.Core.Xaml;

/// <summary>
/// Patches the three XAML files of UI.zip so the game shows wheel button icons. Each method takes the original
/// file text and returns the patched text; anchors must be unique so a changed game file is reported, not guessed at.
/// </summary>
public static class UiPatcher
{
    public const string KeyPrefix = "FH6WI_";
    public const string LegacyKeyPrefix = "G29_All_";
    public const string TexturesEntry = "Resources/Anthem/Global_Textures.xaml";
    public const string DefaultStylesEntry = "Resources/Anthem/Global_DefaultStyles.xaml";
    public const string InputOptionsEntry = "Scenes/Anthem/A_InputOptions.xaml";

    private const string TriggerTag = "<MultiDataTrigger>";
    private const string IconStyleStart = "<Style x:Key=\"A_Style_ControllerButtonControl_ControllerInputIcon\"";
    private const string StyleTriggersEnd = "</Style.Triggers>";
    private const string NumberTextStart =
        "<local:FZTextBlock Text=\"{Binding RawControllerForegroundText, RelativeSource={RelativeSource AncestorType=local:ControllerButtonControl}}\"";
    private const string TextBlockEnd = "</local:FZTextBlock>";
    private const string StyleAttribute = "Style=\"{StaticResource A_Style_FZTextBlock_HorizonA}\"";
    private const string ColorAttribute = "Color=\"{StaticResource H_Color_Primary_Black}\"";
    private const string CommandTemplateStart = "<DataTemplate DataType=\"{x:Type local:CPInputCommand}\">";
    private const string RemapTextStart = "<local:FZTextBlock x:Name=\"RemapButtonValueText\"";
    private const string TemplateTriggersEnd = "</DataTemplate.Triggers>";
    private const string RootEnd = "</ResourceDictionary>";

    private const string DeviceTypeCondition =
        "<Condition Binding=\"{Binding InputDeviceType, RelativeSource={RelativeSource AncestorType=local:ControllerButtonControl}}\" Value=\"{x:Static local:XAMLInputDeviceType.RawGameController}\" />";
    private const string LargeCondition =
        "<Condition Binding=\"{Binding UseLargeIcon, RelativeSource={RelativeSource AncestorType=local:ControllerButtonControl}}\" Value=\"True\" />";

    public static bool HasPatchMarks(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);
        return xaml.Contains(KeyPrefix, StringComparison.Ordinal)
            || xaml.Contains(LegacyKeyPrefix, StringComparison.Ordinal)
            || xaml.Contains("FH6WIRemapIcon", StringComparison.Ordinal)
            || xaml.Contains("G29RemapIcon", StringComparison.Ordinal);
    }

    public static string PatchTextures(string xaml, IReadOnlyList<int> buttons)
    {
        var nl = Prepare(xaml, buttons, TexturesEntry);
        var index = UniqueIndex(xaml, RootEnd, 0, xaml.Length, TexturesEntry);

        var lines = new List<string>();
        foreach (var n in buttons.OrderBy(b => b))
        {
            lines.Add($"<ImageSource x:Key=\"{KeyPrefix}Button{n}\">/ForzaUI;component/Textures/Data_Bound/WheelIcons/Wheel_Controller_{n}.png</ImageSource>");
            lines.Add($"<ImageSource x:Key=\"{KeyPrefix}Button{n}_Large\">/ForzaUI;component/Textures/Data_Bound/WheelIcons/Medium/Wheel_Controller_{n}.png</ImageSource>");
        }
        var result = xaml.Insert(index, Join(lines, nl));

        Finish(xaml, result, "<ImageSource", buttons.Count * 2, TexturesEntry);
        return result;
    }

    public static string PatchDefaultStyles(string xaml, IReadOnlyList<int> buttons)
    {
        var nl = Prepare(xaml, buttons, DefaultStylesEntry);
        var sorted = buttons.OrderBy(b => b).ToList();

        // Edit 1: icon triggers inside the controller input icon style.
        var styleStart = UniqueIndex(xaml, IconStyleStart, 0, xaml.Length, DefaultStylesEntry);
        var triggersEnd = FirstIndex(xaml, StyleTriggersEnd, styleStart, DefaultStylesEntry);
        var lines = new List<string>();
        foreach (var n in sorted)
        {
            lines.Add(TriggerTag);
            lines.Add("<MultiDataTrigger.Conditions>");
            lines.Add(DeviceTypeCondition);
            lines.Add(TextCondition(n));
            lines.Add("</MultiDataTrigger.Conditions>");
            lines.Add($"<Setter Property=\"ImageSource\" Value=\"{{StaticResource {KeyPrefix}Button{n}}}\" />");
            lines.Add("</MultiDataTrigger>");

            lines.Add(TriggerTag);
            lines.Add("<MultiDataTrigger.Conditions>");
            lines.Add(DeviceTypeCondition);
            lines.Add(TextCondition(n));
            lines.Add(LargeCondition);
            lines.Add("</MultiDataTrigger.Conditions>");
            lines.Add($"<Setter Property=\"ImageSource\" Value=\"{{StaticResource {KeyPrefix}Button{n}_Large}}\" />");
            lines.Add("</MultiDataTrigger>");
        }
        var result = xaml.Insert(triggersEnd, Join(lines, nl));

        // Edit 2: hide the number text when an icon is shown. A local attribute beats a trigger setter,
        // so Style and Color move from the start tag into a style.
        var textStart = UniqueIndex(result, NumberTextStart, 0, result.Length, DefaultStylesEntry);
        var tagEnd = result.IndexOf('>', textStart);
        if (tagEnd < 0 || result[tagEnd - 1] == '/')
            throw new XamlPatchException($"Anchor '{NumberTextStart}' in {DefaultStylesEntry} is not a start tag with content.");
        var tag = result.Substring(textStart, tagEnd - textStart);
        foreach (var attribute in new[] { StyleAttribute, ColorAttribute })
        {
            if (CountOccurrences(tag, attribute) != 1)
                throw new XamlPatchException($"Attribute '{attribute}' must occur exactly once in the number text block of {DefaultStylesEntry}.");
            tag = tag.Replace(attribute, "", StringComparison.Ordinal);
        }
        result = result[..textStart] + tag + result[tagEnd..];

        var blockEnd = FirstIndex(result, TextBlockEnd, textStart + tag.Length, DefaultStylesEntry);
        var style = new List<string>
        {
            "<local:FZTextBlock.Style>",
            "<Style TargetType=\"local:FZTextBlock\" BasedOn=\"{StaticResource A_Style_FZTextBlock_HorizonA}\">",
            "<Setter Property=\"Color\" Value=\"{StaticResource H_Color_Primary_Black}\" />",
            "<Style.Triggers>",
        };
        foreach (var n in sorted)
        {
            style.Add(TriggerTag);
            style.Add("<MultiDataTrigger.Conditions>");
            style.Add(DeviceTypeCondition);
            style.Add(TextCondition(n));
            style.Add("</MultiDataTrigger.Conditions>");
            style.Add("<Setter Property=\"Color\" Value=\"#00000000\" />");
            style.Add("</MultiDataTrigger>");
        }
        style.Add("</Style.Triggers>");
        style.Add("</Style>");
        style.Add("</local:FZTextBlock.Style>");
        result = result.Insert(blockEnd, Join(style, nl));

        Finish(xaml, result, TriggerTag, buttons.Count * 3, DefaultStylesEntry);
        return result;
    }

    public static string PatchInputOptions(string xaml, IReadOnlyList<int> buttons, IReadOnlyList<SettingsRowText> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var nl = Prepare(xaml, buttons, InputOptionsEntry);
        foreach (var row in rows)
        {
            if (row.Button.HasValue == row.Direction.HasValue)
                throw new ArgumentException($"Row '{row.Text}' must have exactly one of Button and Direction.", nameof(rows));
            if (row.Button is { } b && !buttons.Contains(b))
                throw new ArgumentException($"Row '{row.Text}' uses button {b}, which is not in the button list.", nameof(rows));
        }

        // Edit 1: the converter that folds the bound value to ASCII.
        var templateStart = UniqueIndex(xaml, CommandTemplateStart, 0, xaml.Length, InputOptionsEntry);
        var converter = new List<string> { $"<local:StringSubstitutionConverter x:Key=\"{KeyPrefix}AsciiFold\">" };
        foreach (var s in AsciiFold.Substitutions(rows.Select(r => r.Text)))
            converter.Add($"<local:StringSubstitution Find=\"{s.Find}\" Replace=\"{s.Replace}\" />");
        converter.Add("</local:StringSubstitutionConverter>");
        var result = xaml.Insert(templateStart, Join(converter, nl));

        // Edit 2: the icon element next to the value text.
        templateStart = UniqueIndex(result, CommandTemplateStart, 0, result.Length, InputOptionsEntry);
        var textIndex = UniqueIndex(result, RemapTextStart, 0, result.Length, InputOptionsEntry);
        if (textIndex < templateStart)
            throw new XamlPatchException($"Anchor '{RemapTextStart}' is not inside the CPInputCommand template of {InputOptionsEntry}.");
        result = result.Insert(textIndex, Join(
            ["<local:FZMaterial x:Name=\"FH6WIRemapIcon\" Visibility=\"Collapsed\" Width=\"36\" Height=\"36\" Stretch=\"Uniform\" VerticalAlignment=\"Center\" Margin=\"0,0,8,0\" />"], nl));

        // Edit 3: one trigger per Settings row text.
        templateStart = UniqueIndex(result, CommandTemplateStart, 0, result.Length, InputOptionsEntry);
        var triggersEnd = FirstIndex(result, TemplateTriggersEnd, templateStart, InputOptionsEntry);
        var triggers = new List<string>();
        foreach (var row in rows)
        {
            var image = row.Button is { } n ? $"{KeyPrefix}Button{n}_Large" : $"A_BitmapImage_ControllerButton_DPad{row.Direction}_Large";
            triggers.Add(TriggerTag);
            triggers.Add("<MultiDataTrigger.Conditions>");
            triggers.Add("<Condition Binding=\"{Binding SelectedItem.DataSource.IsWheelDataSource, ElementName=PART_GroupList}\" Value=\"True\" />");
            triggers.Add($"<Condition Binding=\"{{Binding Value, Converter={{StaticResource {KeyPrefix}AsciiFold}}}}\" Value=\"{EscapeAttribute(AsciiFold.Fold(row.Text))}\" />");
            triggers.Add("</MultiDataTrigger.Conditions>");
            triggers.Add($"<Setter TargetName=\"FH6WIRemapIcon\" Property=\"ImageSource\" Value=\"{{StaticResource {image}}}\" />");
            triggers.Add("<Setter TargetName=\"FH6WIRemapIcon\" Property=\"Visibility\" Value=\"Visible\" />");
            triggers.Add("<Setter TargetName=\"RemapButtonValueText\" Property=\"Visibility\" Value=\"Collapsed\" />");
            triggers.Add("</MultiDataTrigger>");
        }
        result = result.Insert(triggersEnd, Join(triggers, nl));

        Finish(xaml, result, TriggerTag, rows.Count, InputOptionsEntry);
        return result;
    }

    private static string TextCondition(int n) =>
        $"<Condition Binding=\"{{Binding RawControllerForegroundText, RelativeSource={{RelativeSource AncestorType=local:ControllerButtonControl}}}}\" Value=\"{n}\" />";

    private static string EscapeAttribute(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static string Join(IEnumerable<string> lines, string nl)
    {
        var sb = new StringBuilder();
        foreach (var line in lines)
            sb.Append(line).Append(nl);
        return sb.ToString();
    }

    /// <summary>Validates the common preconditions and returns the file's line ending.</summary>
    private static string Prepare(string xaml, IReadOnlyList<int> buttons, string entry)
    {
        ArgumentNullException.ThrowIfNull(xaml);
        ArgumentNullException.ThrowIfNull(buttons);
        if (buttons.Count == 0)
            throw new ArgumentException("At least one button is required.", nameof(buttons));
        if (buttons.Any(b => b is < 1 or > 128))
            throw new ArgumentException("Buttons must be between 1 and 128.", nameof(buttons));
        if (buttons.Distinct().Count() != buttons.Count)
            throw new ArgumentException("Buttons must be distinct.", nameof(buttons));
        if (!IsAscii(xaml))
            throw new XamlPatchException($"{entry} is not pure ASCII.");
        if (HasPatchMarks(xaml))
            throw new XamlPatchException($"{entry} already contains patch marks.");
        return xaml.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
    }

    private static void Finish(string original, string result, string tag, int expectedAdded, string entry)
    {
        if (!IsAscii(result))
            throw new XamlPatchException($"Patched {entry} is not pure ASCII.");
        var added = CountOccurrences(result, tag) - CountOccurrences(original, tag);
        if (added != expectedAdded)
            throw new XamlPatchException($"Patched {entry} gained {added} '{tag}' elements, expected {expectedAdded}.");
        try
        {
            XDocument.Parse(result);
        }
        catch (System.Xml.XmlException ex)
        {
            throw new XamlPatchException($"Patched {entry} is not well-formed XML: {ex.Message}");
        }
    }

    private static bool IsAscii(string text) => text.All(c => c <= 0x7F);

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }

    private static int UniqueIndex(string text, string anchor, int start, int end, string entry)
    {
        var count = 0;
        var first = -1;
        var index = start;
        while ((index = text.IndexOf(anchor, index, StringComparison.Ordinal)) >= 0 && index < end)
        {
            if (count++ == 0)
                first = index;
            index += anchor.Length;
        }
        if (count != 1)
            throw new XamlPatchException($"Anchor '{anchor}' must occur exactly once in {entry}, found {count}.");
        return first;
    }

    private static int FirstIndex(string text, string anchor, int start, string entry)
    {
        var index = text.IndexOf(anchor, start, StringComparison.Ordinal);
        if (index < 0)
            throw new XamlPatchException($"Anchor '{anchor}' not found after the expected position in {entry}.");
        return index;
    }
}
