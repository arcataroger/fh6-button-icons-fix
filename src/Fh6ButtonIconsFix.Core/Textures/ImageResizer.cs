namespace Fh6ButtonIconsFix.Core.Textures;

/// <summary>High-quality image resizing.</summary>
public static class ImageResizer
{
    private const int LanczosLobes = 3;

    /// <summary>
    /// Scales <paramref name="source"/> uniformly to fit inside the target size, centred on a transparent canvas.
    /// Resampling is Lanczos-3 on premultiplied alpha so transparent pixels do not bleed colour into edges.
    /// </summary>
    public static RgbaImage Contain(RgbaImage source, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var scale = Math.Min((double)width / source.Width, (double)height / source.Height);
        var newWidth = Math.Clamp((int)Math.Round(source.Width * scale), 1, width);
        var newHeight = Math.Clamp((int)Math.Round(source.Height * scale), 1, height);

        var premultiplied = Premultiply(source);
        var horizontal = ResampleHorizontal(premultiplied, source.Width, source.Height, newWidth);
        var resized = ResampleVertical(horizontal, newWidth, source.Height, newHeight);

        var output = new byte[width * height * 4];
        var offsetX = (width - newWidth) / 2;
        var offsetY = (height - newHeight) / 2;
        for (var y = 0; y < newHeight; y++)
        {
            for (var x = 0; x < newWidth; x++)
            {
                var s = (y * newWidth + x) * 4;
                var d = ((y + offsetY) * width + x + offsetX) * 4;
                var a = Math.Clamp(resized[s + 3], 0f, 255f);
                var alpha = (byte)Math.Round(a);
                if (alpha == 0)
                    continue;
                output[d] = Unpremultiply(resized[s], a);
                output[d + 1] = Unpremultiply(resized[s + 1], a);
                output[d + 2] = Unpremultiply(resized[s + 2], a);
                output[d + 3] = alpha;
            }
        }

        return new RgbaImage(width, height, output);
    }

    private static byte Unpremultiply(float value, float alpha) =>
        (byte)Math.Clamp((int)Math.Round(value * 255f / alpha), 0, 255);

    private static float[] Premultiply(RgbaImage image)
    {
        var p = image.Pixels;
        var result = new float[p.Length];
        for (var i = 0; i < p.Length; i += 4)
        {
            var a = p[i + 3] / 255f;
            result[i] = p[i] * a;
            result[i + 1] = p[i + 1] * a;
            result[i + 2] = p[i + 2] * a;
            result[i + 3] = p[i + 3];
        }

        return result;
    }

    private static float[] ResampleHorizontal(float[] src, int srcWidth, int height, int dstWidth)
    {
        var dst = new float[dstWidth * height * 4];
        var weights = BuildWeights(srcWidth, dstWidth);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < dstWidth; x++)
            {
                var (start, w) = weights[x];
                for (var c = 0; c < 4; c++)
                {
                    float sum = 0;
                    for (var k = 0; k < w.Length; k++)
                        sum += src[(y * srcWidth + start + k) * 4 + c] * w[k];
                    dst[(y * dstWidth + x) * 4 + c] = sum;
                }
            }
        }

        return dst;
    }

    private static float[] ResampleVertical(float[] src, int width, int srcHeight, int dstHeight)
    {
        var dst = new float[width * dstHeight * 4];
        var weights = BuildWeights(srcHeight, dstHeight);
        for (var y = 0; y < dstHeight; y++)
        {
            var (start, w) = weights[y];
            for (var x = 0; x < width; x++)
            {
                for (var c = 0; c < 4; c++)
                {
                    float sum = 0;
                    for (var k = 0; k < w.Length; k++)
                        sum += src[((start + k) * width + x) * 4 + c] * w[k];
                    dst[(y * width + x) * 4 + c] = sum;
                }
            }
        }

        return dst;
    }

    // Per destination sample: first source index and normalised weights. The kernel widens when shrinking.
    private static (int Start, float[] Weights)[] BuildWeights(int srcSize, int dstSize)
    {
        var ratio = (double)srcSize / dstSize;
        var filterScale = Math.Max(1.0, ratio);
        var support = LanczosLobes * filterScale;
        var result = new (int, float[])[dstSize];
        for (var i = 0; i < dstSize; i++)
        {
            var centre = (i + 0.5) * ratio;
            var start = Math.Max(0, (int)Math.Floor(centre - support));
            var end = Math.Min(srcSize - 1, (int)Math.Ceiling(centre + support));
            var w = new float[end - start + 1];
            double total = 0;
            for (var j = start; j <= end; j++)
            {
                var v = Lanczos((j + 0.5 - centre) / filterScale);
                w[j - start] = (float)v;
                total += v;
            }

            if (total != 0)
                for (var j = 0; j < w.Length; j++)
                    w[j] = (float)(w[j] / total);
            result[i] = (start, w);
        }

        return result;
    }

    private static double Lanczos(double x)
    {
        x = Math.Abs(x);
        if (x < 1e-9)
            return 1;
        if (x >= LanczosLobes)
            return 0;
        var px = Math.PI * x;
        return LanczosLobes * Math.Sin(px) * Math.Sin(px / LanczosLobes) / (px * px);
    }
}
