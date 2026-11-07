using System.Buffers.Binary;
using Fh6ButtonIconsFix.Core.StringTables;

namespace Fh6ButtonIconsFix.Core.Tests.StringTables;

public class StringTableTests
{
    private static byte[] Sample() => StringTableTestData.Build(new Dictionary<string, string>
    {
        ["IDS_A"] = "Alpha",
        ["IDS_B"] = "Botão ボ",
        ["IDS_Empty"] = "",
    });

    [Fact]
    public void Parse_RoundTripsKeysAndUtf8Values()
    {
        var result = StringTable.Parse(Sample());

        Assert.Equal(3, result.Count);
        Assert.Equal("Alpha", result["IDS_A"]);
        Assert.Equal("Botão ボ", result["IDS_B"]);
        Assert.Equal("", result["IDS_Empty"]);
    }

    [Fact]
    public void Parse_TooShort_Throws()
    {
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(new byte[100]));
    }

    [Fact]
    public void Parse_BadVersion_Throws()
    {
        var data = Sample();
        data[130] = 3;
        var ex = Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data));
        Assert.Contains("version", ex.Message);
    }

    [Fact]
    public void Parse_CountLargerThanFile_Throws()
    {
        var data = Sample();
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(148), 100000);
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data));
    }

    [Fact]
    public void Parse_ValuesEndOutsideFile_Throws()
    {
        var data = Sample();
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(136), (uint)data.Length + 10);
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data));
    }

    [Fact]
    public void Parse_ValueOffsetPastEnd_Throws()
    {
        var data = Sample();
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(156), 0x00FFFFFF);
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data));
    }

    [Fact]
    public void Parse_MissingNulOnLastString_Throws()
    {
        var data = Sample();
        // Drop the final NUL of the last key name.
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data[..^1]));
    }

    [Fact]
    public void Parse_TruncatedBeforeKeyNames_Throws()
    {
        var data = Sample();
        var valuesEnd = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(136));
        Assert.Throws<StringTableFormatException>(() => StringTable.Parse(data[..(valuesEnd + 4)]));
    }

    [Fact]
    public void Parse_SkipsHashesPresentInOnlyOneSection()
    {
        var data = Sample();
        // Change the first key-name hash so it no longer matches any value hash.
        var valuesEnd = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(136));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(valuesEnd + 12), 0xDEADBEEF);

        var result = StringTable.Parse(data);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain("IDS_A", result.Keys);
    }
}
