namespace Fh6ButtonIconsFix.Core.StringTables;

/// <summary>One Settings list row text; exactly one of <see cref="Button"/> and <see cref="Direction"/> is set.</summary>
public sealed record SettingsRowText(string Text, int? Button, DpadDirection? Direction);

/// <summary>Builds the texts the Settings list shows for wheel buttons and D-pad directions, in every installed language.</summary>
public static class SettingsTexts
{
    private const string DeviceKey = "IDS_Device";
    private const string ButtonKey = "IDS_InputTypeButton";
    private const string SwitchKey = "IDS_InputTypeSwitch";

    private static readonly (DpadDirection Direction, string[] Keys)[] DirectionKeys =
    [
        (DpadDirection.Up, ["IDS_Up", "IDS_InputDirection_Forward"]),
        (DpadDirection.Down, ["IDS_Down", "IDS_InputDirection_Backward"]),
        (DpadDirection.Left, ["IDS_Left", "IDS_InputDirection_Left"]),
        (DpadDirection.Right, ["IDS_Right", "IDS_InputDirection_Right"]),
    ];

    /// <summary>The first missing requirement of the language, or null when it has everything needed.</summary>
    public static string? MissingKey(LanguageTexts lang)
    {
        ArgumentNullException.ThrowIfNull(lang);
        foreach (var key in new[] { DeviceKey, ButtonKey, SwitchKey })
        {
            if (!lang.Strings.ContainsKey(key))
                return key;
        }
        foreach (var (_, keys) in DirectionKeys)
        {
            if (!keys.Any(lang.Strings.ContainsKey))
                return string.Join(" or ", keys);
        }
        return null;
    }

    public static IReadOnlyList<SettingsRowText> Build(IEnumerable<LanguageTexts> languages, IEnumerable<int> buttons, bool includeDpad)
    {
        ArgumentNullException.ThrowIfNull(languages);
        ArgumentNullException.ThrowIfNull(buttons);
        var langs = languages.ToList();
        var rows = new List<SettingsRowText>();
        var seen = new HashSet<(string, int?, DpadDirection?)>();

        void Add(SettingsRowText row)
        {
            if (seen.Add((row.Text, row.Button, row.Direction)))
                rows.Add(row);
        }

        foreach (var button in buttons.OrderBy(b => b))
        {
            foreach (var lang in langs)
            {
                var type = lang.Strings[ButtonKey].Replace("{0}", button.ToString());
                Add(new SettingsRowText(Device(lang, type), button, null));
            }
        }

        if (includeDpad)
        {
            foreach (var (direction, keys) in DirectionKeys)
            {
                foreach (var lang in langs)
                {
                    foreach (var key in keys)
                    {
                        if (!lang.Strings.TryGetValue(key, out var directionText))
                            continue;
                        var type = lang.Strings[SwitchKey].Replace("{0}", "1").Replace("{1}", directionText);
                        Add(new SettingsRowText(Device(lang, type), null, direction));
                    }
                }
            }
        }
        return rows;
    }

    private static string Device(LanguageTexts lang, string type) =>
        lang.Strings[DeviceKey].Replace("{0}", "1").Replace("{1}", type);
}
