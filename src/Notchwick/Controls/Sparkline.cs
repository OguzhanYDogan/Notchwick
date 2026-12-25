using System.Windows;
using System.Windows.Media;

namespace Notchwick.Controls;

/// <summary>Minimal line + soft fill chart for 0..100 values, oldest on the left; a glowing dot marks the latest.</summary>
public class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IReadOnlyList<double>), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<double>? Values { get => (IReadOnlyList<double>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    private const double DotRadius = 2.5;

    /// <summary>Number of slots across the width; fewer values start from the right.</summary>
    public int Capacity { get; set; } = 60;

    protected override void OnRender(DrawingContext dc)
    {
        var v = Values;
        double w = ActualWidth, h = ActualHeight;
        if (v == null || v.Count < 2 || w <= 0 || h <= 0) return;
        var step = w / (Capacity - 1);
        var x0 = w - (v.Count - 1) * step;
        Point P(int i) => new(x0 + i * step, h - Math.Clamp(v[i], 0, 100) / 100 * (h - 1.5) - 0.75);

        var line = new StreamGeometry();
        using (var g = line.Open())
        {
            g.BeginFigure(P(0), false, false);
            for (var i = 1; i < v.Count; i++) g.LineTo(P(i), true, true);
        }
        line.Freeze();

        var area = new StreamGeometry();
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(x0, h), true, true);
            for (var i = 0; i < v.Count; i++) g.LineTo(P(i), true, true);
            g.LineTo(new Point(w, h), true, true);
        }
        area.Freeze();

        var fill = Stroke.Clone();
        fill.Opacity = 0.18;
        fill.Freeze();
        dc.DrawGeometry(fill, null, area);
        var pen = new Pen(Stroke, 1.5) { LineJoin = PenLineJoin.Round };
        pen.Freeze();
        dc.DrawGeometry(null, pen, line);

        var last = P(v.Count - 1);
        last.Offset(-DotRadius, 0); // inside the chart
        dc.DrawEllipse(fill, null, last, DotRadius * 2.4, DotRadius * 2.4);
        dc.DrawEllipse(Stroke, null, last, DotRadius, DotRadius);
    }
}
