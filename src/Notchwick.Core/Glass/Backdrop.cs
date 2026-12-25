using Notchwick.Core.Themes;

namespace Notchwick.Core.Glass;

/// <summary>Turns a picture of the screen behind the notch into the soft backdrop its glass bends. Pixels are BGRA, 4 bytes each.</summary>
public static class Backdrop
{
    /// <summary>The backdrop is kept at a quarter of the size: the blur hides the difference.</summary>
    public const int Scale = 4;
    private const int BlurRadius = 2, BlurPasses = 2;

    /// <summary>
    /// The closed notch is in the picture too. It covers the top edge from <paramref name="left"/> to
    /// <paramref name="right"/>; the row right below it is repeated over it.
    /// </summary>
    public static void HideNotch(byte[] pixels, int width, int height, int left, int right, int bottom)
    {
        left = Math.Clamp(left, 0, width);
        right = Math.Clamp(right, left, width);
        if (bottom <= 0 || bottom >= height) return;
        var from = (bottom * width + left) * 4;
        for (var y = 0; y < bottom; y++)
            Buffer.BlockCopy(pixels, from, pixels, (y * width + left) * 4, (right - left) * 4);
    }

    /// <summary>Shrinks by <see cref="Scale"/> (averaging) and blurs. The result is opaque.</summary>
    public static (byte[] Pixels, int Width, int Height) Soften(byte[] pixels, int width, int height)
    {
        int w = Math.Max(1, width / Scale), h = Math.Max(1, height / Scale);
        var small = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                for (var c = 0; c < 3; c++)
                {
                    int sum = 0, n = 0;
                    for (var sy = y * Scale; sy < Math.Min((y + 1) * Scale, height); sy++)
                        for (var sx = x * Scale; sx < Math.Min((x + 1) * Scale, width); sx++, n++)
                            sum += pixels[(sy * width + sx) * 4 + c];
                    small[(y * w + x) * 4 + c] = (byte)(sum / n);
                }
        for (var i = 0; i < BlurPasses; i++)
        {
            small = Blur(small, w, h, 1, 0);
            small = Blur(small, w, h, 0, 1);
        }
        for (var i = 3; i < small.Length; i += 4) small[i] = 0xFF;
        return (small, w, h);
    }

    private static byte[] Blur(byte[] source, int w, int h, int dx, int dy)
    {
        var result = new byte[source.Length];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                for (var c = 0; c < 3; c++)
                {
                    var sum = 0;
                    for (var k = -BlurRadius; k <= BlurRadius; k++)
                        sum += source[(Math.Clamp(y + k * dy, 0, h - 1) * w + Math.Clamp(x + k * dx, 0, w - 1)) * 4 + c];
                    result[(y * w + x) * 4 + c] = (byte)(sum / (2 * BlurRadius + 1));
                }
        return result;
    }

    public const double MinTint = 0.66, MaxTint = 0.97, ReadableContrast = 4.5;

    /// <summary>How strongly a glass tile shades the notch under it (0–1), in the theme's overlay colour.</summary>
    public static double TileShade(ThemePalette theme) => theme.IsLight ? 0.05 : 0.08;

    /// <summary>
    /// How much theme colour (0–1) the glass needs: as little as possible, but enough that the secondary text stays
    /// readable on the spot of the backdrop that is worst for it, also on a tile.
    /// </summary>
    public static double Tint(byte[] pixels, ThemePalette theme)
    {
        // Text is lighter than the glass on dark themes, so the brightest spot is the worst; the darkest on light ones.
        var worst = theme.IsLight ? 1.0 : 0.0;
        var hex = theme.Background;
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            var light = (0.2126 * pixels[i + 2] + 0.7152 * pixels[i + 1] + 0.0722 * pixels[i]) / 255;
            if (theme.IsLight ? light >= worst : light <= worst) continue;
            worst = light;
            hex = $"#{pixels[i + 2]:X2}{pixels[i + 1]:X2}{pixels[i]:X2}";
        }
        for (var tint = MinTint; tint < MaxTint; tint += 0.01)
            if (Contrast.Ratio(theme.SubText, Mix(Mix(hex, theme.Background, tint), theme.Overlay, TileShade(theme))) >= ReadableContrast) return tint;
        return MaxTint;
    }

    private static string Mix(string under, string over, double amount)
    {
        int Channel(int at)
        {
            int a = Convert.ToInt32(under.Substring(at, 2), 16), b = Convert.ToInt32(over.Substring(at, 2), 16);
            return (int)Math.Round(a + (b - a) * amount);
        }
        return $"#{Channel(1):X2}{Channel(3):X2}{Channel(5):X2}";
    }
}
