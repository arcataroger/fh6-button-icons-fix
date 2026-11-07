using System.Buffers.Binary;
using System.IO.Compression;
using Fh6ButtonIconsFix.Core.Textures;

namespace Fh6ButtonIconsFix.Core.Tests.Textures;

internal static class TextureTestData
{
    /// <summary>Synthetic 8x8 BC7 swatchbin with a recognisable non-size header.</summary>
    public static byte[] Template()
    {
        var data = new byte[Swatchbin.HeaderSize + 64];
        "burG"u8.CopyTo(data);
        Put(data, 4, 257);
        Put(data, 8, 140);
        Put(data, 12, (uint)data.Length);
        Put(data, 16, 1);
        Put(data, 32, 140);
        Put(data, 36, 64);
        Put(data, 40, 64);
        Put(data, 76, 8);
        Put(data, 80, 8);
        Put(data, 84, 1);
        Put(data, 88, 100728833);
        Put(data, 116, 9);
        Put(data, 128, 64);
        for (var i = 90; i < 116; i++)
            data[i] = (byte)(i * 7);
        return data;
    }

    public static void Put(byte[] data, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), value);

    public static RgbaImage Solid(int width, int height, byte r, byte g, byte b, byte a)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = r;
            pixels[i + 1] = g;
            pixels[i + 2] = b;
            pixels[i + 3] = a;
        }

        return new RgbaImage(width, height, pixels);
    }

    /// <summary>Red disc with a smooth colour gradient inside, on a transparent background.</summary>
    public static RgbaImage Disc(int size, byte r, byte g, byte b)
    {
        var pixels = new byte[size * size * 4];
        var c = (size - 1) / 2.0;
        var radius = size * 0.4;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = Math.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (distance > radius)
                    continue;
                var i = (y * size + x) * 4;
                pixels[i] = r;
                pixels[i + 1] = g;
                pixels[i + 2] = b;
                pixels[i + 3] = 255;
            }
        }

        return new RgbaImage(size, size, pixels);
    }

    public static RgbaImage Gradient(int size)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var i = (y * size + x) * 4;
                pixels[i] = (byte)(x * 255 / (size - 1));
                pixels[i + 1] = (byte)(y * 255 / (size - 1));
                pixels[i + 2] = 128;
                pixels[i + 3] = 255;
            }
        }

        return new RgbaImage(size, size, pixels);
    }

    public static byte[] EncodePng(RgbaImage image)
    {
        using var raw = new MemoryStream();
        for (var y = 0; y < image.Height; y++)
        {
            raw.WriteByte(0); // filter: none
            raw.Write(image.Pixels, y * image.Width * 4, image.Width * 4);
        }

        using var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            z.Write(raw.ToArray());

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var ihdr = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr, (uint)image.Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(4), (uint)image.Height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // colour type RGBA
        WriteChunk(png, "IHDR", ihdr);
        WriteChunk(png, "IDAT", compressed.ToArray());
        WriteChunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        stream.Write(length);
        var body = new byte[4 + data.Length];
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(body, 0);
        data.CopyTo(body, 4);
        stream.Write(body);
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(body));
        stream.Write(crc);
    }

    private static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }

        return ~crc;
    }
}
