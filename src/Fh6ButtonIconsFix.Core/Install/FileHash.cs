using System.Security.Cryptography;

namespace Fh6ButtonIconsFix.Core.Install;

internal static class FileHash
{
    /// <summary>SHA-256 of the whole file as lower-case hex.</summary>
    public static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
