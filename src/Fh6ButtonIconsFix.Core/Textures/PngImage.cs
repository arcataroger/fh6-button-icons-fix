using StbImageSharp;

namespace Fh6ButtonIconsFix.Core.Textures;

/// <summary>Decodes PNG data to straight RGBA.</summary>
public static class PngImage
{
    public static RgbaImage Decode(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        ImageResult result;
        try
        {
            result = ImageResult.FromMemory(png, ColorComponents.RedGreenBlueAlpha);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new InvalidDataException("The data is not a valid image: " + ex.Message, ex);
        }

        if (result is null || result.Width <= 0 || result.Height <= 0 || result.Data is null)
            throw new InvalidDataException("The data is not a valid image.");
        return new RgbaImage(result.Width, result.Height, result.Data);
    }
}
