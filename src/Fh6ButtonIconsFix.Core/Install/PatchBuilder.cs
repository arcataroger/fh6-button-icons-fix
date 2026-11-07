using System.Text;
using Fh6ButtonIconsFix.Core.Archives;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.StringTables;
using Fh6ButtonIconsFix.Core.Textures;
using Fh6ButtonIconsFix.Core.Xaml;

namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>The three patched files (relative path to bytes) and the languages that could not be used.</summary>
public sealed record PatchResult(IReadOnlyDictionary<string, byte[]> Files, IReadOnlyList<string> SkippedLanguages);

/// <summary>Builds the patched game files from original files. It only reads; it never writes to the game folder.</summary>
public static class PatchBuilder
{
    private const string TemplateName = "Wheel_Controller_1.swatchbin";
    private const string MediumPrefix = "Medium/";

    public static PatchResult Build(string originalsFolder, string stringTablesFolder, WheelProfile profile, IProgress<string>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var files = new Dictionary<string, byte[]>();

        var icons = new Dictionary<int, RgbaImage>();
        var swatchbins = new Dictionary<(int Button, int Width, int Height), byte[]>();
        var buttons = profile.Buttons.OrderBy(b => b.Number).ToList();

        foreach (var relative in new[] { GameFiles.TexturesZip, GameFiles.HiResTexturesZip })
        {
            progress?.Report($"Building icons for {relative}");
            var zip = File.ReadAllBytes(GameFiles.ToDiskPath(originalsFolder, relative));
            var existing = AlignedZip.ReadEntryNames(zip).ToHashSet(StringComparer.Ordinal);
            var rootTemplate = AlignedZip.ReadEntry(zip, TemplateName);
            var mediumTemplate = AlignedZip.ReadEntry(zip, MediumPrefix + TemplateName);
            var rootSize = Swatchbin.ReadInfo(rootTemplate);
            var mediumSize = Swatchbin.ReadInfo(mediumTemplate);

            var replacements = new Dictionary<string, byte[]>();
            var additions = new List<KeyValuePair<string, byte[]>>();
            foreach (var button in buttons)
            {
                if (!icons.TryGetValue(button.Number, out var icon))
                {
                    icon = PngImage.Decode(File.ReadAllBytes(button.IconPath));
                    icons[button.Number] = icon;
                }

                foreach (var (prefix, template, size) in new[] { ("", rootTemplate, rootSize), (MediumPrefix, mediumTemplate, mediumSize) })
                {
                    var key = (button.Number, size.Width, size.Height);
                    if (!swatchbins.TryGetValue(key, out var data))
                    {
                        data = Swatchbin.FromIcon(template, icon, size.Width, size.Height);
                        swatchbins[key] = data;
                    }

                    var name = $"{prefix}Wheel_Controller_{button.Number}.swatchbin";
                    if (existing.Contains(name))
                        replacements[name] = data;
                    else
                        additions.Add(new KeyValuePair<string, byte[]>(name, data));
                }
            }
            files[relative] = AlignedZip.Rewrite(zip, replacements, additions);
        }

        progress?.Report("Patching the game UI");
        var languages = GameLanguages.Read(stringTablesFolder);
        if (languages.Languages.Count == 0)
        {
            var reasons = languages.Skipped.Count > 0 ? " Skipped: " + string.Join("; ", languages.Skipped) + "." : "";
            throw new InstallException("No game language could be read, so the Settings texts cannot be patched." + reasons);
        }

        var numbers = buttons.Select(b => b.Number).ToList();
        var rows = SettingsTexts.Build(languages.Languages, numbers, profile.Dpad == DpadMode.Game);
        var uiZip = File.ReadAllBytes(GameFiles.ToDiskPath(originalsFolder, GameFiles.UiZip));
        string Read(string entry) => Encoding.ASCII.GetString(AlignedZip.ReadEntry(uiZip, entry));

        var uiReplacements = new Dictionary<string, byte[]>
        {
            [UiPatcher.TexturesEntry] = Encoding.ASCII.GetBytes(UiPatcher.PatchTextures(Read(UiPatcher.TexturesEntry), numbers)),
            [UiPatcher.DefaultStylesEntry] = Encoding.ASCII.GetBytes(UiPatcher.PatchDefaultStyles(Read(UiPatcher.DefaultStylesEntry), numbers)),
            [UiPatcher.InputOptionsEntry] = Encoding.ASCII.GetBytes(UiPatcher.PatchInputOptions(Read(UiPatcher.InputOptionsEntry), numbers, rows)),
        };
        files[GameFiles.UiZip] = AlignedZip.Rewrite(uiZip, uiReplacements, []);

        return new PatchResult(files, languages.Skipped);
    }
}
