using BCnEncoder.Encoder;
using BCnEncoder.Shared;

namespace Fh6ButtonIconsFix.Core.Textures;

/// <summary>Compresses RGBA images to raw BC7 blocks.</summary>
public static class Bc7Encoder
{
    /// <summary>Returns the raw block payload (no container header), ceil(w/4) * ceil(h/4) * 16 bytes.</summary>
    public static byte[] Encode(RgbaImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var encoder = new BcEncoder(CompressionFormat.Bc7);
        // BestQuality is affordable for icons of at most a few hundred pixels per side.
        encoder.OutputOptions.Quality = CompressionQuality.BestQuality;
        encoder.OutputOptions.GenerateMipMaps = false;
        return encoder.EncodeToRawBytes(image.Pixels, image.Width, image.Height, PixelFormat.Rgba32, 0, out _, out _);
    }
}
