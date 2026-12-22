using System.Windows;
using System.Windows.Media;
using Notchwick.Core.Themes;

namespace Notchwick.Services;

/// <summary>
/// Puts the chosen theme's brushes into the application resources. XAML refers to them with DynamicResource, so
/// a change shows at once; code that builds a brush or drawing itself listens to <see cref="Changed"/>.
/// </summary>
public static class ThemeService
{
    private static readonly byte[] OverlayAlphas = [0x1F, 0x22, 0x26, 0x33, 0x40, 0x80, 0xA0];

    public static ThemePalette Current { get; private set; } = ThemeCatalog.Find(null);

    public static event Action? Changed;

    public static void Apply(string? key)
    {
        Current = ThemeCatalog.Find(key);
        var t = Current;
        // Light glass turns grey over a dark desktop, so it lets less through.
        Set("BgBrush", t.Background, t.IsLight ? (byte)0xF7 : (byte)0xE6);
        Set("TileBrush", t.Tile);
        Set("TileHoverBrush", t.TileHover);
        Set("AccentBrush", t.Accent);
        Set("SwitchKnobBrush", t.Knob);
        Set("TextBrush", t.Text);
        Set("SubTextBrush", t.SubText);
        Set("DangerBrush", t.Danger);
        // Selected surfaces: filled with the text colour, written on in the background colour
        Set("FillBrush", t.Text);
        Set("FillSoftBrush", t.Text, 0xE6);
        Set("OnFillBrush", t.Background);
        Set("OnFillSubBrush", t.Background, 0x99);
        // The strongest shade, for hover: pure white on dark themes, black on light ones
        Set("BrightBrush", t.Overlay);
        Set("KnobBrush", t.Overlay, 0xE6);
        foreach (var alpha in OverlayAlphas) Set($"Overlay{alpha:X2}Brush", t.Overlay, alpha);
        Set("MineBrush", t.Mine);
        Set("TheirsBrush", t.Theirs);
        Set("CpuBrush", t.Cpu);
        Set("GpuBrush", t.Gpu);
        Set("RamBrush", t.Ram);
        Application.Current.Resources["RimBrush"] = Rim(t);
        Changed?.Invoke();
    }

    public static Color ToColor(string hex, byte alpha = 0xFF)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        return Color.FromArgb(alpha, c.R, c.G, c.B);
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>The colour, shifted towards the text colour if it would not stand out on the current background.</summary>
    public static Color Visible(Color c) =>
        ToColor(Contrast.Ensure(ToHex(c), Current.Background, Current.Text, 3), c.A);

    private static void Set(string key, string hex, byte alpha = 0xFF)
    {
        var brush = new SolidColorBrush(ToColor(hex, alpha));
        brush.Freeze();
        Application.Current.Resources[key] = brush;
    }

    /// <summary>Glass rim: fades in towards the bottom edge; fainter on light themes, where black weighs more.</summary>
    private static Brush Rim(ThemePalette t)
    {
        var (middle, bottom) = t.IsLight ? ((byte)0x14, (byte)0x33) : ((byte)0x33, (byte)0x80);
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop(ToColor(t.Overlay, 0), 0),
                new GradientStop(ToColor(t.Overlay, middle), 0.55),
                new GradientStop(ToColor(t.Overlay, bottom), 1),
            },
        };
        brush.Freeze();
        return brush;
    }
}
