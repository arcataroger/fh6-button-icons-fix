using Fh6ButtonIconsFix.Core.Textures;

namespace Fh6ButtonIconsFix.Core.Tests.Textures;

public class SwatchbinTests
{
    [Fact]
    public void ReadInfo_ValidTemplate_ReturnsSizes()
    {
        var info = Swatchbin.ReadInfo(TextureTestData.Template());
        Assert.Equal(new SwatchbinInfo(8, 8, 64), info);
    }

    public static TheoryData<string> InvalidCases => new() { "magic", "format", "mips", "filesize", "payload36", "payload40", "payload128", "dims", "short" };

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public void ReadInfo_InvalidHeader_Throws(string kind)
    {
        var data = TextureTestData.Template();
        switch (kind)
        {
            case "magic": data[0] = (byte)'X'; break;
            case "format": TextureTestData.Put(data, 116, 8); break;
            case "mips": TextureTestData.Put(data, 84, 2); break;
            case "filesize": TextureTestData.Put(data, 12, 999); break;
            case "payload36": TextureTestData.Put(data, 36, 65); break;
            case "payload40": TextureTestData.Put(data, 40, 65); break;
            case "payload128": TextureTestData.Put(data, 128, 65); break;
            case "dims": TextureTestData.Put(data, 76, 16); break;
            case "short": data = data[..100]; break;
        }

        Assert.Throws<SwatchbinFormatException>(() => Swatchbin.ReadInfo(data));
    }

    [Theory]
    [InlineData(50, 50, 2704)]
    [InlineData(25, 25, 784)]
    public void Create_UpdatesSizeFieldsAndKeepsRestOfHeader(int width, int height, int payloadSize)
    {
        var template = TextureTestData.Template();
        var payload = new byte[payloadSize];
        Array.Fill(payload, (byte)0xAB);

        var result = Swatchbin.Create(template, width, height, payload);

        Assert.Equal(Swatchbin.HeaderSize + payloadSize, result.Length);
        Assert.Equal(new SwatchbinInfo(width, height, payloadSize), Swatchbin.ReadInfo(result));
        Assert.Equal(payload, result[Swatchbin.HeaderSize..]);
        int[] changed = [12, 36, 40, 76, 80, 128];
        for (var i = 0; i < Swatchbin.HeaderSize; i++)
        {
            if (changed.Any(o => i >= o && i < o + 4))
                continue;
            Assert.Equal(template[i], result[i]);
        }
    }

    [Fact]
    public void Create_WrongPayloadLength_Throws()
    {
        Assert.Throws<ArgumentException>(() => Swatchbin.Create(TextureTestData.Template(), 50, 50, new byte[100]));
    }

    [Fact]
    public void Create_InvalidTemplate_Throws()
    {
        Assert.Throws<SwatchbinFormatException>(() => Swatchbin.Create(new byte[10], 4, 4, new byte[16]));
    }

    [Fact]
    public void FromIcon_ProducesReadableSwatchbinOfRequestedSize()
    {
        var icon = TextureTestData.Disc(64, 255, 0, 0);
        var result = Swatchbin.FromIcon(TextureTestData.Template(), icon, 50, 50);
        Assert.Equal(new SwatchbinInfo(50, 50, 2704), Swatchbin.ReadInfo(result));
    }
}
