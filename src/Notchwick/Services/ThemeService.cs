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

    /// <summary>The Windows accent colour, fitted to the current theme.</summary>
    public static AccentShades Accent { get; private set; } = AccentShades.For(Current.Accent, Current);

    public static event Action? Changed;

    static ThemeService() => AccentColor.Changed += () => Application.Current?.Dispatcher.BeginInvoke(() =>
    {
        if (ReadAccent(Current) != Accent) Apply(Current.Key);
    });

    /// <summary>The theme's own accent is only the stand-in for when Windows does not say.</summary>
    private static AccentShades ReadAccent(ThemePalette t) =>
        AccentShades.For(ToHex(AccentColor.Read(ToColor(t.Accent), t.IsLight)), t);

    public static void Apply(string? key)
    {
        Current = ThemeCatalog.Find(key);
        var t = Current;
        // Light glass turns grey over a dark desktop, so it lets less through.
        Set("BgBrush", t.Background, t.IsLight ? (byte)0xF7 : (byte)0xE6);
        Set("TileBrush", t.Tile);
        Set("TileHoverBrush", t.TileHover);
        Accent = ReadAccent(t);
        Set("AccentBrush", Accent.Color);
        Set("OnAccentBrush", Accent.On);
        Set("AccentGlassBrush", Accent.Glass);
        // A start button: in the accent colour, unless that looks like pause or end
        var clash = AccentClash.With(Accent.Color);
        Set("GoBrush", clash ? t.Text : Accent.Color);
        Set("OnGoBrush", clash ? t.Background : Accent.On);
        Set("SwitchKnobBrush", t.Knob);
        Set("LevelTrackBrush", t.LevelTrack ?? "#000000", t.LevelTrack != null ? (byte)0x8C : (byte)0);
        // The floor under a rolled-back row
        Set("FloorBrush", "#000000", t.IsLight ? (byte)0x21 : (byte)0x4D);
        Set("FloorEdgeBrush", "#000000", t.IsLight ? (byte)0x1C : (byte)0x40);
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
        // Glass surfaces lie on the notch's own glass: thin shades instead of a second sheet
        Set("GlassTileBrush", t.Overlay, (byte)(Core.Glass.Backdrop.TileShade(t) * 255));
        Set("GlassTileHoverBrush", t.Overlay, t.IsLight ? (byte)0x1C : (byte)0x26);
        // Thick glass: milky on light themes, where a dark shade and its glow would look dirty
        Set("ThickGlassBrush", "#FFFFFF", t.IsLight ? (byte)0x5C : (byte)(Core.Glass.Backdrop.TileShade(t) * 255));
        Set("ThickGlassHoverBrush", "#FFFFFF", t.IsLight ? (byte)0x8C : (byte)0x26);
        Set("AccentSoftBrush", Accent.Color, (byte)(Accent.Soft * 255));
        Set("AccentSoftHoverBrush", Accent.Color, (byte)(Accent.SoftHover * 255));
        Set("AccentEdgeBrush", Accent.Color, 0xB0);
        Set("MineBrush", t.Mine);
        Set("TheirsBrush", t.Theirs);
        Set("CpuBrush", t.Cpu);
        Set("GpuBrush", t.Gpu);
        Set("RamBrush", t.Ram);
        Application.Current.Resources["RimBrush"] = Rim(t);
        Application.Current.Resources["GlassEdgeBrush"] = Edge(t);
        Application.Current.Resources["GlassBodyEdgeBrush"] = Diagonal(Glow(t.IsLight ? (byte)0xF0 : (byte)0x66),
            Glow(t.IsLight ? (byte)0x70 : (byte)0x1C), Glow(t.IsLight ? (byte)0xB0 : (byte)0x40));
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

    /// <summary>Edge of a glass tile: lit from the upper left, a weaker reflection at the lower right.</summary>
    private static Brush Edge(ThemePalette t)
    {
        var (lit, middle, back) = t.IsLight ? ((byte)0x12, (byte)0x12, (byte)0x2A) : ((byte)0x40, (byte)0x10, (byte)0x26);
        return Diagonal(ToColor(t.Overlay, lit), ToColor(t.Overlay, middle), ToColor(t.Overlay, back));
    }

    private static Color Glow(byte alpha) => Color.FromArgb(alpha, 0xFF, 0xFF, 0xFF);

    /// <summary>From the upper left to the lower right.</summary>
    private static Brush Diagonal(Color from, Color middle, Color to)
    {
        var brush = new LinearGradientBrush(new GradientStopCollection { new(from, 0), new(middle, 0.5), new(to, 1) },
            new Point(0, 0), new Point(1, 1));
        brush.Freeze();
        return brush;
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
