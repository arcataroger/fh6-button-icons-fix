// Draws the built-in symbol PNGs that are missing under symbols/ and a contact sheet of all of them.
// Run from the repository root:  dotnet run --project tools/make-symbols -c Release [contact-sheet.png]
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

if (!File.Exists("fh6-button-icons-fix.slnx"))
{
    Console.Error.WriteLine("Run this from the repository root.");
    return 1;
}

var contactPath = args.Length > 0 ? args[0] : Path.Combine("_legacy", "scratch", "symbols-contact.png");
var failed = false;
var thread = new Thread(() =>
{
    try { Drawing.Run(contactPath); }
    catch (Exception ex) { Console.Error.WriteLine(ex); failed = true; }
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();
return failed ? 1 : 0;

static class Drawing
{
    static readonly Color Dark = Color.FromRgb(30, 30, 35);
    static readonly Color White = Color.FromRgb(240, 240, 240);

    public static void Run(string contactPath)
    {
        var made = 0;
        var sheet = new List<(string Folder, string Id)>();
        foreach (var (folder, id) in AllFiles())
        {
            sheet.Add((folder, id));
            var path = Path.Combine("symbols", folder, id + ".png");
            if (File.Exists(path)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, Encode(Render(folder, id)));
            made++;
            Console.WriteLine("wrote " + path);
        }
        Console.WriteLine($"{made} new symbol(s).");
        WriteContactSheet(contactPath, sheet);
        Console.WriteLine("contact sheet: " + contactPath);
    }

    static IEnumerable<(string Folder, string Id)> AllFiles()
    {
        string[] face = ["cross", "circle", "square", "triangle", "l1", "r1", "l2", "r2", "share", "options", "l3", "r3", "home"];
        string[] common =
        [
            "plus", "minus", "dial-cw", "dial-ccw", "dial-press", "dpad-up", "dpad-down", "dpad-left", "dpad-right",
            "gear-1", "gear-2", "gear-3", "gear-4", "gear-5", "gear-6", "gear-7", "gear-r",
            "enter", "back", "horn", "star", "num-1", "num-2", "num-3", "num-4", "num-5", "num-6",
        ];
        foreach (var style in new[] { "playstation", "xbox" })
            foreach (var id in face) yield return (style, id);
        foreach (var id in common) yield return ("common", id);
    }

    static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    static Pen RoundPen(Color c, double width)
    {
        var p = new Pen(Solid(c), width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        p.Freeze();
        return p;
    }

    static byte[] Encode(BitmapSource bitmap)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var memory = new MemoryStream();
        encoder.Save(memory);
        return memory.ToArray();
    }

    static BitmapSource Render(string folder, string id)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawEllipse(Solid(Dark), null, new Point(200, 200), 188, 188);
            Draw(dc, folder, id);
        }
        var bitmap = new RenderTargetBitmap(400, 400, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    // Centred by the glyphs' ink bounds, not the line box.
    static void Text(DrawingContext dc, string text, Color color)
    {
        var size = text.Length >= 3 ? 112 : 130;
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, Solid(color), 1.0);
        var geometry = formatted.BuildGeometry(new Point(0, 0));
        var ink = geometry.Bounds;
        dc.PushTransform(new TranslateTransform(200 - (ink.X + ink.Width / 2), 200 - (ink.Y + ink.Height / 2)));
        dc.DrawGeometry(Solid(color), null, geometry);
        dc.Pop();
    }

    static Geometry Poly(bool closed, params (double X, double Y)[] points)
    {
        var figure = new PathFigure { StartPoint = new Point(points[0].X, points[0].Y), IsClosed = closed, IsFilled = closed };
        foreach (var p in points.Skip(1)) figure.Segments.Add(new LineSegment(new Point(p.X, p.Y), true));
        var g = new PathGeometry();
        g.Figures.Add(figure);
        g.Freeze();
        return g;
    }

    static void Draw(DrawingContext dc, string folder, string id)
    {
        var white = Solid(White);
        var thick = RoundPen(White, 28);
        if (folder == "xbox")
        {
            switch (id)
            {
                case "cross": Text(dc, "A", Color.FromRgb(76, 175, 46)); return;
                case "circle": Text(dc, "B", Color.FromRgb(217, 55, 47)); return;
                case "square": Text(dc, "X", Color.FromRgb(47, 120, 217)); return;
                case "triangle": Text(dc, "Y", Color.FromRgb(229, 184, 0)); return;
                case "l1": Text(dc, "LB", White); return;
                case "r1": Text(dc, "RB", White); return;
                case "l2": Text(dc, "LT", White); return;
                case "r2": Text(dc, "RT", White); return;
                case "l3": Text(dc, "LS", White); return;
                case "r3": Text(dc, "RS", White); return;
                case "share":
                    dc.DrawRoundedRectangle(null, thick, new Rect(116, 116, 110, 110), 18, 18);
                    dc.DrawRoundedRectangle(null, thick, new Rect(174, 174, 110, 110), 18, 18);
                    return;
                case "options":
                    foreach (var y in new[] { 124.0, 188, 252 })
                        dc.DrawRoundedRectangle(white, null, new Rect(112, y, 176, 24), 12, 12);
                    return;
                case "home":
                    dc.DrawEllipse(Solid(Color.FromRgb(232, 234, 237)), null, new Point(200, 200), 95, 95);
                    return;
            }
            throw new InvalidOperationException("No Xbox art for " + id);
        }

        switch (id)
        {
            case "gear-7": Text(dc, "G7", White); return;
            case "dpad-up": dc.DrawGeometry(white, RoundPen(White, 12), Poly(true, (200, 120), (275, 255), (125, 255))); return;
            case "dpad-down": dc.DrawGeometry(white, RoundPen(White, 12), Poly(true, (200, 280), (275, 145), (125, 145))); return;
            case "dpad-left": dc.DrawGeometry(white, RoundPen(White, 12), Poly(true, (120, 200), (255, 125), (255, 275))); return;
            case "dpad-right": dc.DrawGeometry(white, RoundPen(White, 12), Poly(true, (280, 200), (145, 125), (145, 275))); return;
            case "enter":
                dc.DrawGeometry(null, thick, Poly(false, (290, 120), (290, 215), (125, 215)));
                dc.DrawGeometry(null, thick, Poly(false, (180, 160), (125, 215), (180, 270)));
                return;
            case "back":
            {
                var arc = new PathFigure { StartPoint = new Point(135, 160), IsClosed = false };
                arc.Segments.Add(new LineSegment(new Point(215, 160), true));
                arc.Segments.Add(new ArcSegment(new Point(215, 275), new Size(57, 57), 0, false, SweepDirection.Clockwise, true));
                arc.Segments.Add(new LineSegment(new Point(160, 275), true));
                var g = new PathGeometry();
                g.Figures.Add(arc);
                dc.DrawGeometry(null, thick, g);
                dc.DrawGeometry(null, thick, Poly(false, (180, 110), (130, 160), (180, 210)));
                return;
            }
            case "horn":
                dc.DrawGeometry(white, RoundPen(White, 20), Poly(true, (110, 170), (160, 170), (250, 105), (250, 295), (160, 230), (110, 230)));
                return;
            case "star":
            {
                var pts = new (double, double)[10];
                for (var i = 0; i < 10; i++)
                {
                    var r = i % 2 == 0 ? 120 : 52;
                    var a = -Math.PI / 2 + i * Math.PI / 5;
                    pts[i] = (200 + r * Math.Cos(a), 205 + r * Math.Sin(a));
                }
                dc.DrawGeometry(white, RoundPen(White, 16), Poly(true, pts));
                return;
            }
        }
        if (id.StartsWith("num-")) { Text(dc, id[4..], White); return; }
        throw new InvalidOperationException("No art for " + id);
    }

    static void WriteContactSheet(string path, List<(string Folder, string Id)> items)
    {
        const int cell = 150, columns = 9, caption = 24;
        var rows = (items.Count + columns - 1) / columns;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Solid(Color.FromRgb(90, 90, 100)), null, new Rect(0, 0, columns * cell, rows * (cell + caption)));
            for (var i = 0; i < items.Count; i++)
            {
                var (folder, id) = items[i];
                var x = i % columns * cell;
                var y = i / columns * (cell + caption);
                var image = BitmapFrame.Create(new Uri(Path.GetFullPath(Path.Combine("symbols", folder, id + ".png"))));
                dc.DrawImage(image, new Rect(x + 8, y + 4, cell - 16, cell - 16));
                var label = new FormattedText($"{folder[..2]}/{id}", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Arial"), 14, Brushes.White, 1.0);
                dc.DrawText(label, new Point(x + 6, y + cell - 8));
            }
        }
        var bitmap = new RenderTargetBitmap(columns * cell, rows * (cell + caption), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path, Encode(bitmap));
    }
}
