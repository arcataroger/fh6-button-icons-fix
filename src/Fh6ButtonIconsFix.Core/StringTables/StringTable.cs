using System.Buffers.Binary;
using System.Text;

namespace Fh6ButtonIconsFix.Core.StringTables;

/// <summary>The .str string table is malformed or unsupported.</summary>
public sealed class StringTableFormatException : Exception
{
    public StringTableFormatException(string message) : base(message)
    {
    }
}

/// <summary>Reads the game's .str string tables (value section plus a second section holding the key names).</summary>
public static class StringTable
{
    private const int VersionOffset = 130;
    private const int CountOffset = 148;
    private const int PairsOffset = 152;
    private const int SecondHeaderSize = 12;

    /// <summary>Parses a table into key name to value. Hashes present in only one of the two sections are skipped.</summary>
    public static IReadOnlyDictionary<string, string> Parse(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length < PairsOffset)
            throw new StringTableFormatException($"Table is {data.Length} bytes, shorter than the {PairsOffset}-byte header.");

        var version = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(VersionOffset));
        if (version != 2)
            throw new StringTableFormatException($"Unsupported table version {version} (expected 2).");

        var valuesEnd = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(VersionOffset + 6));
        var count = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(CountOffset));

        var pairsEnd = PairsOffset + (long)count * 8;
        if (pairsEnd > data.Length)
            throw new StringTableFormatException($"Value count {count} does not fit in the {data.Length}-byte table.");
        if (valuesEnd < pairsEnd || valuesEnd > data.Length)
            throw new StringTableFormatException($"Values end offset {valuesEnd} is outside the table ({pairsEnd}..{data.Length}).");

        var values = ReadSection(data, PairsOffset, (int)count, (int)pairsEnd, "value");

        if (valuesEnd + SecondHeaderSize > data.Length)
            throw new StringTableFormatException($"Key-name section header at {valuesEnd} does not fit in the table.");
        var count2 = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)valuesEnd + 8));
        var pairs2 = valuesEnd + SecondHeaderSize;
        var pairs2End = pairs2 + (long)count2 * 8;
        if (pairs2End > data.Length)
            throw new StringTableFormatException($"Key-name count {count2} does not fit in the {data.Length}-byte table.");

        var names = ReadSection(data, (int)pairs2, (int)count2, (int)pairs2End, "key-name");

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (hash, name) in names)
        {
            if (values.TryGetValue(hash, out var value))
                result[name] = value;
        }
        return result;
    }

    private static Dictionary<uint, string> ReadSection(byte[] data, int pairsStart, int count, int stringsStart, string what)
    {
        var section = new Dictionary<uint, string>(count);
        for (var i = 0; i < count; i++)
        {
            var pair = pairsStart + i * 8;
            var hash = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(pair));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(pair + 4));
            var start = stringsStart + (long)offset;
            if (start >= data.Length)
                throw new StringTableFormatException($"The {what} string {i} has offset {offset}, past the end of the table.");
            var end = Array.IndexOf(data, (byte)0, (int)start);
            if (end < 0)
                throw new StringTableFormatException($"The {what} string {i} at offset {start} has no NUL terminator.");
            section[hash] = Encoding.UTF8.GetString(data, (int)start, end - (int)start);
        }
        return section;
    }
}
