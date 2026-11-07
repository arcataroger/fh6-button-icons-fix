using BCnEncoder.Decoder;
using BCnEncoder.Shared;
using Fh6ButtonIconsFix.Core.Textures;

namespace Fh6ButtonIconsFix.Core.Tests.Textures;

public class ImageTests
{
    [Fact]
    public void PngDecode_RoundTripsPixelsExactly()
    {
        var pixels = new byte[3 * 2 * 4];
        new Random(5).NextBytes(pixels);
        var source = new RgbaImage(3, 2, pixels);

        var decoded = PngImage.Decode(TextureTestData.EncodePng(source));

        Assert.Equal(3, decoded.Width);
        Assert.Equal(2, decoded.Height);
        Assert.Equal(pixels, decoded.Pixels);
    }

    [Fact]
    public void PngDecode_InvalidBytes_Throws()
    {
        Assert.Throws<InvalidDataException>(() => PngImage.Decode([1, 2, 3, 4, 5]));
    }

    [Fact]
    public void Contain_OutputHasRequestedSize()
    {
        var result = ImageResizer.Contain(TextureTestData.Solid(10, 10, 1, 2, 3, 255), 50, 50);
        Assert.Equal(50, result.Width);
        Assert.Equal(50, result.Height);
        Assert.Equal(50 * 50 * 4, result.Pixels.Length);
    }

    [Fact]
    public void Contain_NonSquareSource_IsCentredWithTransparentBars()
    {
        var result = ImageResizer.Contain(TextureTestData.Solid(40, 20, 10, 200, 30, 255), 40, 40);

        // Content occupies rows 10..29, bars above and below are transparent.
        Assert.Equal(0, Pixel(result, 20, 5)[3]);
        Assert.Equal(0, Pixel(result, 20, 34)[3]);
        Assert.Equal(new byte[] { 10, 200, 30, 255 }, Pixel(result, 20, 20));
    }

    [Fact]
    public void Contain_OpaqueSolid_KeepsColourInInterior()
    {
        var result = ImageResizer.Contain(TextureTestData.Solid(200, 200, 12, 34, 56, 255), 50, 50);
        Assert.Equal(new byte[] { 12, 34, 56, 255 }, Pixel(result, 25, 25));
        Assert.Equal(new byte[] { 12, 34, 56, 255 }, Pixel(result, 0, 0));
    }

    [Fact]
    public void Contain_FullyTransparentSource_IsAllZero()
    {
        var result = ImageResizer.Contain(TextureTestData.Solid(30, 30, 255, 255, 255, 0), 25, 25);
        Assert.All(result.Pixels, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Contain_RedDisc_HasNoDarkFringe()
    {
        // Transparent pixels are black (0,0,0,0); without premultiplied resampling edges would turn dark.
        var result = ImageResizer.Contain(TextureTestData.Disc(400, 255, 0, 0), 50, 50);

        var edgePixels = 0;
        for (var i = 0; i < result.Pixels.Length; i += 4)
        {
            var (r, g, b, a) = (result.Pixels[i], result.Pixels[i + 1], result.Pixels[i + 2], result.Pixels[i + 3]);
            if (a == 0)
            {
                Assert.Equal(0, r + g + b);
                continue;
            }

            if (a < 255)
                edgePixels++;
            Assert.InRange(r, 250, 255);
            Assert.InRange(g, 0, 5);
            Assert.InRange(b, 0, 5);
        }

        Assert.True(edgePixels > 0);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    public void Bc7Encode_PayloadLengthMatchesBlocks(int size)
    {
        var payload = Bc7Encoder.Encode(TextureTestData.Gradient(size));
        Assert.Equal((size + 3) / 4 * ((size + 3) / 4) * 16, payload.Length);
    }

    [Fact]
    public void Bc7Encode_NonMultipleOfFour_PadsToWholeBlocks()
    {
        Assert.Equal(7 * 7 * 16, Bc7Encoder.Encode(TextureTestData.Gradient(25)).Length);
    }

    [Fact]
    public void Bc7Encode_GradientRoundTripsWithSmallError()
    {
        var source = TextureTestData.Gradient(50);
        var decoded = Decode(Bc7Encoder.Encode(source), 50, 50);
        Assert.True(MeanAbsoluteError(source.Pixels, decoded) < 4);
    }

    [Fact]
    public void Bc7Encode_DiscRoundTripsAndKeepsTransparency()
    {
        var source = ImageResizer.Contain(TextureTestData.Disc(200, 255, 0, 0), 100, 100);
        var decoded = Decode(Bc7Encoder.Encode(source), 100, 100);

        Assert.True(MeanAbsoluteError(source.Pixels, decoded) < 4);
        // Corner is far outside the disc.
        Assert.Equal(0, decoded[3]);
        Assert.Equal(0, decoded[(99 * 100 + 99) * 4 + 3]);
    }

    [Fact]
    public void Bc7Encode_PrimaryRoundTripTimeIsReasonable()
    {
        var source = ImageResizer.Contain(TextureTestData.Disc(200, 255, 0, 0), 100, 100);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Bc7Encoder.Encode(source);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), $"Took {watch.Elapsed}");
    }

    private static byte[] Pixel(RgbaImage image, int x, int y)
    {
        var i = (y * image.Width + x) * 4;
        return image.Pixels[i..(i + 4)];
    }

    private static byte[] Decode(byte[] payload, int width, int height)
    {
        var colors = new BcDecoder().DecodeRaw(payload, width, height, CompressionFormat.Bc7);
        var result = new byte[width * height * 4];
        for (var i = 0; i < colors.Length; i++)
        {
            result[i * 4] = colors[i].r;
            result[i * 4 + 1] = colors[i].g;
            result[i * 4 + 2] = colors[i].b;
            result[i * 4 + 3] = colors[i].a;
        }

        return result;
    }

    private static double MeanAbsoluteError(byte[] a, byte[] b)
    {
        double sum = 0;
        for (var i = 0; i < a.Length; i++)
            sum += Math.Abs(a[i] - b[i]);
        return sum / a.Length;
    }
}
