using System.Windows;
using System.Windows.Media;
using Notchwick.Core.Clocks;
using Notchwick.Services;

namespace Notchwick.Controls;

/// <summary>Draws the end of a list row that is lifted or rolled up (see RolledSheet). The row itself is cut off by its owner.</summary>
public sealed class RolledEnd : FrameworkElement
{
    /// <summary>Room above and below the row, and how much of a height above the floor is seen from the front.</summary>
    public const double Room = 14;
    private const double RowHeight = 38, Tilt = 0.4, MiddleY = Room + RowHeight / 2;

    private RolledSheet? _sheet;
    private double _opacity = 1;

    public RolledEnd()
    {
        IsHitTestVisible = false;
        Height = RowHeight + 2 * Room;
        ThemeService.Changed += InvalidateVisual;
    }

    /// <param name="sheet">Null when the row lies flat.</param>
    public void Show(RolledSheet? sheet, bool deleted)
    {
        _sheet = sheet;
        _opacity = deleted && sheet != null ? RolledSheet.Smooth(0, 60, sheet.Fold) : 1;
        InvalidateVisual();
    }

    private readonly record struct Rgb(double R, double G, double B)
    {
        public static Rgb Of(Color c) => new(c.R, c.G, c.B);
        public Rgb To(Rgb other, double share) => new(R + (other.R - R) * share, G + (other.G - G) * share, B + (other.B - B) * share);
        public Brush Brush(double opacity = 1)
        {
            static byte Byte(double v) => (byte)Math.Clamp(Math.Round(v), 0, 255);
            var b = new SolidColorBrush(Color.FromArgb(Byte(opacity * 255), Byte(R), Byte(G), Byte(B)));
            b.Freeze();
            return b;
        }
        public Color Tint(double opacity) => ((SolidColorBrush)Brush(opacity)).Color;
    }

    private static readonly Rgb White = new(255, 255, 255), Black = new(0, 0, 0);

    protected override void OnRender(DrawingContext dc)
    {
        if (_sheet is not { } sheet || sheet.Slices.Count < 2) return;
        var light = ThemeService.Current.IsLight;
        var ground = Rgb.Of(ThemeService.ToColor(ThemeService.Current.Background));
        var face = light ? ground.To(Black, 0.09) : ground.To(White, 0.1);
        var (points, big, turned) = (sheet.Slices, sheet.Bigness, sheet.Turned);
        var tall = points[0].Height;
        double Y(RolledSheet.Slice p, int side) => MiddleY + side * p.Height / 2 - p.Z * Tilt;

        dc.PushOpacity(_opacity);
        // Shadow on the floor, and on the row once the roll leans over it
        dc.PushClip(new RectangleGeometry(new Rect(0, Room, ActualWidth, RowHeight), RowHeight / 2, RowHeight / 2));
        Shadow(points.Max(p => p.X) - 2, 12, (light ? 0.22 : 0.5) * big);
        Shadow(sheet.Fold - sheet.Radius + 2, -11, (light ? 0.16 : 0.4) * RolledSheet.Smooth(3.1, 5, turned));
        dc.Pop();

        // Merely lifted, it grows out of the row without a seam.
        if (sheet.Blend > 0.1)
        {
            var fade = new LinearGradientBrush(Colors.Transparent, Colors.Black, new Point(sheet.Fold, 0), new Point(sheet.Fold + sheet.Blend, 0)) { MappingMode = BrushMappingMode.Absolute };
            fade.Freeze();
            dc.PushOpacityMask(fade);
        }

        // From the floor up: what lies higher covers what lies lower.
        foreach (var i in Enumerable.Range(0, points.Count - 1).OrderBy(i => points[i].Z))
        {
            var (a, b) = (points[i], points[i + 1]);
            var brush = Shade((a.Angle + b.Angle) / 2 % Math.Tau).Brush();
            var slice = new StreamGeometry();
            using (var g = slice.Open())
            {
                g.BeginFigure(new Point(a.X, Y(a, -1)), true, true);
                g.PolyLineTo([new(b.X + 0.25, Y(b, -1)), new(b.X + 0.25, Y(b, 1)), new(a.X, Y(a, 1))], true, false);
            }
            slice.Freeze();
            dc.DrawGeometry(brush, new Pen(brush, 0.35), slice);
        }

        // The open end of the roll
        var cap = RolledSheet.Smooth(3.4, 5.6, turned);
        if (cap > 0)
        {
            var round = Line(points.Where(p => p.Angle <= Math.Tau).Select(p => new Point(p.X, Y(p, 1))), true);
            dc.DrawGeometry(ground.To(Black, light ? 0.38 : 0.35).Brush(cap), null, round);
        }
        Edge(1, light ? 0.95 : 0.26 + 0.16 * big, double.MaxValue);
        Edge(-1, light ? 0.9 : 0.3 + 0.06 * big, 3.5);
        if (sheet.Blend > 0.1) dc.Pop();
        dc.Pop();

        void Shadow(double x, double length, double strength)
        {
            if (strength <= 0) return;
            var brush = new LinearGradientBrush(Black.Tint(strength), Black.Tint(0), new Point(x, 0), new Point(x + length, 0)) { MappingMode = BrushMappingMode.Absolute };
            brush.Freeze();
            dc.DrawRectangle(brush, null, new Rect(Math.Min(x, x + length), MiddleY - tall / 2 + 1, Math.Abs(length), Math.Max(0, tall - 2)));
        }

        // Light from above: the top of the roll shines, the turned-over back is another shade.
        Rgb Shade(double angle)
        {
            if (Math.Cos(angle) > 0)
            {
                var slope = 0.5 * Math.Sin(angle);
                return angle < 1.6 ? face.To(White, slope * (light ? 0.5 + 0.4 * big : 0.42)) : face.To(Black, 0.3);
            }
            var shine = Math.Max(0, -0.5 * Math.Sin(angle) - 0.86 * Math.Cos(angle));
            return (light ? ground.To(Black, 0.26) : ground.To(White, 0.09)).To(White, shine * shine * (light ? 0.55 : 0.24) + Math.Pow(shine, 26) * 0.14);
        }

        void Edge(int side, double strength, double until)
        {
            var line = Line(points.Where(p => p.Angle <= until).Select(p => new Point(p.X, MiddleY + side * (p.Height + (tall - p.Height) * cap) / 2 - p.Z * Tilt)), false);
            dc.DrawGeometry(null, new Pen(White.Brush(strength), 0.9) { LineJoin = PenLineJoin.Round }, line);
        }
    }

    private static Geometry Line(IEnumerable<Point> points, bool closed)
    {
        var all = points.ToList();
        var line = new StreamGeometry();
        using (var g = line.Open())
        {
            g.BeginFigure(all[0], closed, closed);
            g.PolyLineTo(all.Skip(1).ToList(), true, true);
        }
        line.Freeze();
        return line;
    }
}
