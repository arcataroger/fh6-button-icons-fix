using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Fh6ButtonIconsFix.Core.StringTables;

namespace Fh6ButtonIconsFix.Core.Tests.StringTables;

internal static class StringTableTestData
{
    public static uint Hash(string key) => (uint)key.GetHashCode(StringComparison.Ordinal) * 2654435761u + 1;

    /// <summary>Builds a .str file following the layout in the research notes.</summary>
    public static byte[] Build(IReadOnlyDictionary<string, string> strings)
    {
        var keys = strings.Keys.ToList();
        var valueBlob = new List<byte>();
        var valueOffsets = new List<uint>();
        var nameBlob = new List<byte>();
        var nameOffsets = new List<uint>();
        foreach (var key in keys)
        {
            valueOffsets.Add((uint)valueBlob.Count);
            valueBlob.AddRange(Encoding.UTF8.GetBytes(strings[key]));
            valueBlob.Add(0);
            nameOffsets.Add((uint)nameBlob.Count);
            nameBlob.AddRange(Encoding.UTF8.GetBytes(key));
            nameBlob.Add(0);
        }

        var pairsEnd = 152 + keys.Count * 8;
        var valuesEnd = pairsEnd + valueBlob.Count;
        var data = new byte[valuesEnd + 12 + keys.Count * 8 + nameBlob.Count];
        var name = Encoding.ASCII.GetBytes("InputUINames");
        BinaryPrimitives.WriteUInt16LittleEndian(data, (ushort)name.Length);
        name.CopyTo(data, 2);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(130), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(132), 140);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(136), (uint)valuesEnd);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(148), (uint)keys.Count);
        for (var i = 0; i < keys.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(152 + i * 8), Hash(keys[i]));
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(156 + i * 8), valueOffsets[i]);
        }
        valueBlob.CopyTo(data, pairsEnd);

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(valuesEnd + 8), (uint)keys.Count);
        var pairs2 = valuesEnd + 12;
        for (var i = 0; i < keys.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(pairs2 + i * 8), Hash(keys[i]));
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(pairs2 + 4 + i * 8), nameOffsets[i]);
        }
        nameBlob.CopyTo(data, pairs2 + keys.Count * 8);
        return data;
    }

    public static byte[] Zip(string entryName, byte[] content)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry(entryName);
            using var entryStream = entry.Open();
            entryStream.Write(content);
        }
        return stream.ToArray();
    }

    public static Dictionary<string, string> English() => new()
    {
        ["IDS_Device"] = "Device {0}: {1}",
        ["IDS_InputTypeButton"] = "Button {0}",
        ["IDS_InputTypeSwitch"] = "Switch {0} {1}",
        ["IDS_Up"] = "Up",
        ["IDS_Down"] = "Down",
        ["IDS_Left"] = "Left",
        ["IDS_Right"] = "Right",
    };

    public static Dictionary<string, string> Portuguese() => new()
    {
        ["IDS_Device"] = "Dispositivo {0}: {1}",
        ["IDS_InputTypeButton"] = "Botão {0}",
        ["IDS_InputTypeSwitch"] = "Trocar {0} {1}",
        ["IDS_InputDirection_Forward"] = "Para Cima",
        ["IDS_InputDirection_Backward"] = "Para Baixo",
        ["IDS_InputDirection_Left"] = "Para a Esquerda",
        ["IDS_InputDirection_Right"] = "Para a Direita",
    };

    public static LanguageTexts Language(string code, Dictionary<string, string> strings) => new(code, strings);
}
