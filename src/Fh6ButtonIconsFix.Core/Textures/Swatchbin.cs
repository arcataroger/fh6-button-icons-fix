using System.Buffers.Binary;

namespace Fh6ButtonIconsFix.Core.Textures;

/// <summary>Dimensions and payload size read from a .swatchbin header.</summary>
public readonly record struct SwatchbinInfo(int Width, int Height, int PayloadSize);

/// <summary>Reads and writes the game's .swatchbin container: a 140-byte "burG" header followed by one BC7 mip.</summary>
public static class Swatchbin
{
    public const int HeaderSize = 140;

    private const int FileSizeOffset = 12;
    private const int PayloadSizeOffsetA = 36;
    private const int PayloadSizeOffsetB = 40;
    private const int WidthOffset = 76;
    private const int HeightOffset = 80;
    private const int MipCountOffset = 84;
    private const int FormatOffset = 116;
    private const int PayloadSizeOffsetC = 128;
    private const uint Bc7FormatId = 9;

    public static SwatchbinInfo ReadInfo(byte[] swatchbin)
    {
        ArgumentNullException.ThrowIfNull(swatchbin);
        if (swatchbin.Length < HeaderSize)
            throw new SwatchbinFormatException($"File is {swatchbin.Length} bytes, shorter than the {HeaderSize}-byte header.");
        if (swatchbin[0] != (byte)'b' || swatchbin[1] != (byte)'u' || swatchbin[2] != (byte)'r' || swatchbin[3] != (byte)'G')
            throw new SwatchbinFormatException("Magic at offset 0 is not 'burG'.");

        var format = U32(swatchbin, FormatOffset);
        if (format != Bc7FormatId)
            throw new SwatchbinFormatException($"Format id at offset {FormatOffset} is {format}, expected {Bc7FormatId} (BC7).");
        var mips = U32(swatchbin, MipCountOffset);
        if (mips != 1)
            throw new SwatchbinFormatException($"Mip count at offset {MipCountOffset} is {mips}, expected 1.");
        var fileSize = U32(swatchbin, FileSizeOffset);
        if (fileSize != (uint)swatchbin.Length)
            throw new SwatchbinFormatException($"File size field at offset {FileSizeOffset} is {fileSize}, actual length is {swatchbin.Length}.");

        var payload = (uint)(swatchbin.Length - HeaderSize);
        foreach (var offset in new[] { PayloadSizeOffsetA, PayloadSizeOffsetB, PayloadSizeOffsetC })
        {
            var value = U32(swatchbin, offset);
            if (value != payload)
                throw new SwatchbinFormatException($"Payload size field at offset {offset} is {value}, expected {payload}.");
        }

        var width = U32(swatchbin, WidthOffset);
        var height = U32(swatchbin, HeightOffset);
        if (width == 0 || height == 0 || width > 65536 || height > 65536)
            throw new SwatchbinFormatException($"Dimensions at offsets {WidthOffset}/{HeightOffset} are invalid ({width}x{height}).");
        var expected = ExpectedPayload((int)width, (int)height);
        if (expected != payload)
            throw new SwatchbinFormatException($"Payload size {payload} does not match BC7 size {expected} for {width}x{height}.");

        return new SwatchbinInfo((int)width, (int)height, (int)payload);
    }

    /// <summary>Builds a swatchbin with the template's header (size fields updated) and the given BC7 payload.</summary>
    public static byte[] Create(byte[] template, int width, int height, byte[] payload)
    {
        ReadInfo(template);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var expected = ExpectedPayload(width, height);
        if (payload.Length != expected)
            throw new ArgumentException($"Payload is {payload.Length} bytes, BC7 {width}x{height} needs {expected}.", nameof(payload));

        var result = new byte[HeaderSize + payload.Length];
        Array.Copy(template, result, HeaderSize);
        payload.CopyTo(result, HeaderSize);
        Set(result, FileSizeOffset, (uint)result.Length);
        Set(result, PayloadSizeOffsetA, (uint)payload.Length);
        Set(result, PayloadSizeOffsetB, (uint)payload.Length);
        Set(result, PayloadSizeOffsetC, (uint)payload.Length);
        Set(result, WidthOffset, (uint)width);
        Set(result, HeightOffset, (uint)height);
        return result;
    }

    /// <summary>Fits the icon into width x height, compresses it to BC7 and wraps it with the template's header.</summary>
    public static byte[] FromIcon(byte[] template, RgbaImage icon, int width, int height)
    {
        var fitted = ImageResizer.Contain(icon, width, height);
        return Create(template, width, height, Bc7Encoder.Encode(fitted));
    }

    private static int ExpectedPayload(int width, int height) => (width + 3) / 4 * ((height + 3) / 4) * 16;

    private static uint U32(byte[] data, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));

    private static void Set(byte[] data, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), value);
}
