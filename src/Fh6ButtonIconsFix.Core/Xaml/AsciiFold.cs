using System.Globalization;
using System.Text;

namespace Fh6ButtonIconsFix.Core.Xaml;

/// <summary>
/// Folds text to ASCII the same way the game's StringSubstitutionConverter does once it is configured with
/// <see cref="Substitutions"/>, so a XAML trigger can compare localized text against plain ASCII.
/// </summary>
public static class AsciiFold
{
    /// <summary>One converter rule. <paramref name="Find"/> is already XAML-escaped (character references); <paramref name="Replace"/> is ASCII.</summary>
    public sealed record Substitution(string Find, string Replace);

    /// <summary>
    /// Rules for every distinct non-ASCII character in the texts. The multi-reference (UTF-8 bytes read as Latin-1)
    /// forms come first so a single-character rule cannot break another character's two-character form.
    /// </summary>
    public static IReadOnlyList<Substitution> Substitutions(IEnumerable<string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var runes = texts
            .SelectMany(t => t.EnumerateRunes())
            .Where(r => !r.IsAscii)
            .Distinct()
            .OrderBy(r => r.Value)
            .ToList();

        var latin1 = new List<Substitution>();
        var single = new List<Substitution>();
        foreach (var rune in runes)
        {
            var replacement = Replacement(rune);
            var bytes = Encoding.UTF8.GetBytes(rune.ToString());
            latin1.Add(new Substitution(string.Concat(bytes.Select(b => Reference(b))), replacement));
            single.Add(new Substitution(Reference(rune.Value), replacement));
        }
        return [.. latin1, .. single];
    }

    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sb = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.IsAscii)
                sb.Append((char)rune.Value);
            else
                sb.Append(Replacement(rune));
        }
        return sb.ToString();
    }

    private static string Reference(int value) => $"&#x{value:X};";

    private static string Replacement(Rune rune)
    {
        var decomposed = rune.ToString().Normalize(NormalizationForm.FormD);
        var first = decomposed[0];
        if (first is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z'))
            return first.ToString();
        return string.Create(CultureInfo.InvariantCulture, $"_x{rune.Value:X}_");
    }
}
