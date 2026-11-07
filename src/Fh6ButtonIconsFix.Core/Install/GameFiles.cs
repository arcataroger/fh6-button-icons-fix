namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>The only game files the tool ever writes, plus the other fixed names it relies on.</summary>
public static class GameFiles
{
    public const string UiZip = "media/UI.zip";
    public const string TexturesZip = "media/UI/Textures/Data_Bound/WheelIcons.zip";
    public const string HiResTexturesZip = "media/UI/Textures/HiRes/Data_Bound/WheelIcons.zip";
    public const string StringTablesFolder = "media/stripped/stringtables";
    public const string ExeName = "forzahorizon6.exe";
    public const string ProcessName = "forzahorizon6";

    /// <summary>Paths relative to the game Content folder, with forward slashes.</summary>
    public static IReadOnlyList<string> Paths { get; } = [UiZip, TexturesZip, HiResTexturesZip];

    /// <summary>Converts a relative path of this class to a disk path under <paramref name="root"/>.</summary>
    public static string ToDiskPath(string root, string relativePath) =>
        Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
