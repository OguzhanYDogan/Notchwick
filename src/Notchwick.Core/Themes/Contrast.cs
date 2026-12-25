using System.Globalization;

namespace Notchwick.Core.Themes;

/// <summary>WCAG contrast between "#RRGGBB" colours.</summary>
public static class Contrast
{
    public static double Ratio(string a, string b)
    {
        var (x, y) = (Luminance(Parse(a)), Luminance(Parse(b)));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    /// <summary>The colour itself if it stands out enough, otherwise mixed towards <paramref name="text"/> until it does.</summary>
    public static string Ensure(string color, string background, string text, double min)
    {
        var (from, to) = (Parse(color), Parse(text));
        for (var step = 0; step < 20; step++)
        {
            var mixed = Mix(from, to, step / 20.0);
            if (Ratio(mixed, background) >= min) return mixed;
        }
        return text;
    }

    /// <summary>From one colour towards the other, 0–1.</summary>
    public static string Mix(string from, string to, double share) => Mix(Parse(from), Parse(to), share);

    private static string Mix((int R, int G, int B) a, (int R, int G, int B) b, double t)
    {
        int Channel(int x, int y) => (int)Math.Round(x + (y - x) * t);
        return $"#{Channel(a.R, b.R):X2}{Channel(a.G, b.G):X2}{Channel(a.B, b.B):X2}";
    }

    private static (int R, int G, int B) Parse(string hex)
    {
        var v = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (v >> 16 & 0xFF, v >> 8 & 0xFF, v & 0xFF);
    }

    private static double Luminance((int R, int G, int B) c)
    {
        static double Linear(int v)
        {
            var s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
    }
}
