// Renders src/Fh6ButtonIconsFix.App/Logo.xaml to PNG at 16-256 px and packs them into app.ico.
// Run from the repository root:  dotnet run --project tools/make-icon
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

int[] sizes = [16, 24, 32, 48, 64, 128, 256];
var appFolder = Path.GetFullPath(Path.Combine("src", "Fh6ButtonIconsFix.App"));
if (!File.Exists(Path.Combine(appFolder, "Logo.xaml")))
{
    Console.Error.WriteLine("Run this from the repository root.");
    return 1;
}

var pngs = new List<byte[]>();
var thread = new Thread(() =>
{
    using var stream = File.OpenRead(Path.Combine(appFolder, "Logo.xaml"));
    var resources = (ResourceDictionary)XamlReader.Load(stream);
    var drawing = (DrawingImage)resources["LogoImage"];
    foreach (var size in sizes)
    {
        var image = new Image { Source = drawing, Width = size, Height = size, Stretch = Stretch.Uniform };
        image.Measure(new Size(size, size));
        image.Arrange(new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(image);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var memory = new MemoryStream();
        encoder.Save(memory);
        pngs.Add(memory.ToArray());
    }
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();

using var output = new MemoryStream();
using var writer = new BinaryWriter(output);
writer.Write((ushort)0); // reserved
writer.Write((ushort)1); // type: icon
writer.Write((ushort)sizes.Length);
var offset = 6 + 16 * sizes.Length;
for (var i = 0; i < sizes.Length; i++)
{
    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
    writer.Write((byte)0); // palette
    writer.Write((byte)0);
    writer.Write((ushort)1); // planes
    writer.Write((ushort)32); // bits per pixel
    writer.Write(pngs[i].Length);
    writer.Write(offset);
    offset += pngs[i].Length;
}

foreach (var png in pngs)
    writer.Write(png);

var target = Path.Combine(appFolder, "app.ico");
File.WriteAllBytes(target, output.ToArray());
Console.WriteLine($"Wrote {target} ({output.Length} bytes)");
return 0;
