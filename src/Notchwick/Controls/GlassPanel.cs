using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Notchwick.Controls;

/// <summary>
/// A border that looks like a raised piece of glass: a body with one lit edge, and around it a glow and a soft shadow
/// that fade outwards without an edge of their own. Drawn once, without an effect. Needs one radius for all corners.
/// </summary>
public sealed class GlassPanel : Border
{
    /// <summary>Between the border's own edge and the body.</summary>
    public const double RingWidth = 4;
    private const double GlowShade = 0.5, ShadowShade = 0.10;
    private const int GlowSteps = 4, ShadowSteps = 7;

    public static readonly DependencyProperty BodyEdgeProperty = DependencyProperty.Register(nameof(BodyEdge), typeof(Brush),
        typeof(GlassPanel), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The edge of the body, the only line drawn: <see cref="Border.BorderBrush"/> is not used.</summary>
    public Brush? BodyEdge { get => (Brush?)GetValue(BodyEdgeProperty); set => SetValue(BodyEdgeProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 2 * RingWidth + 2 || ActualHeight <= 2 * RingWidth + 2) return;

        Fade(dc, Brushes.Black, ShadowShade, ShadowSteps);
        Fade(dc, Background, GlowShade, GlowSteps);
        var body = Shape(RingWidth);
        dc.DrawGeometry(Background, null, body);
        dc.DrawGeometry(null, new Pen(BodyEdge, 1), Shape(RingWidth + 0.5));
    }

    /// <summary>Lines of one pixel side by side from the body outwards, each weaker than the one before.</summary>
    private void Fade(DrawingContext dc, Brush brush, double strongest, int steps)
    {
        var pen = new Pen(brush, 1);
        for (var i = 0; i < steps; i++)
        {
            var left = 1 - (double)i / steps;
            dc.PushOpacity(strongest * left * left);
            dc.DrawGeometry(null, pen, Shape(RingWidth - 0.5 - i));
            dc.Pop();
        }
    }

    /// <summary>The outline this far inside the border's edge (negative: outside).</summary>
    private RectangleGeometry Shape(double inside)
    {
        var radius = Math.Max(0, Math.Min(CornerRadius.TopLeft, Math.Min(ActualWidth, ActualHeight) / 2) - inside);
        return new RectangleGeometry(new Rect(inside, inside, ActualWidth - 2 * inside, ActualHeight - 2 * inside), radius, radius);
    }
}
