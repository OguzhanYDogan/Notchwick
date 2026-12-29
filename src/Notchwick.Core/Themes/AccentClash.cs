using System.Globalization;

namespace Notchwick.Core.Themes;

/// <summary>
/// Yellow means pause and red means end. An accent colour close to either would make the start button look like one of
/// them, so it is then drawn in the text colour instead.
/// </summary>
public static class AccentClash
{
    public const string Pause = "#FFC83D", End = "#D13438";
    private const double PauseHue = 43, EndHue = 358, Near = 24;

    public static bool With(string accent) => Hue(accent) is { } hue && (Distance(hue, PauseHue) < Near || Distance(hue, EndHue) < Near);

    private static double Distance(double a, double b) => Math.Abs((a - b + 540) % 360 - 180);

    /// <summary>In degrees; null for a grey, which has none.</summary>
    private static double? Hue(string hex)
    {
        var v = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        double r = v >> 16 & 0xFF, g = v >> 8 & 0xFF, b = v & 0xFF;
        double max = Math.Max(r, Math.Max(g, b)), d = max - Math.Min(r, Math.Min(g, b));
        if (d < 40) return null;
        return 60 * (max == r ? ((g - b) / d + 6) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4);
    }
}
