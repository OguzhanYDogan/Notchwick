using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Notchwick.Controls;

/// <summary>
/// A glass slider: horizontal as a thin line with a glass bead, vertical as a tall capsule that fills up. The
/// looks are in Themes/Glass.xaml. Drag anywhere on it; the wheel works too unless switched off.
/// </summary>
public sealed class GlassSlider : Slider
{
    /// <summary>How far the bead reaches past the ends of the line; the template's lens host is that much wider.</summary>
    private const double Overhang = 16;
    private const double BeadWidth = 13, BeadHeight = 9;

    private LensHost? _host;
    private FrameworkElement? _fill, _plain;
    private TextBlock? _valueOnFill, _iconOnFill;
    private bool _attached;

    /// <summary>False: the owner handles the mouse (the seek bar moves the track only on release).</summary>
    public bool DragsItself { get; set; } = true;
    /// <summary>False where turning the wheel by accident would do harm.</summary>
    public bool UsesWheel { get; set; } = true;

    public GlassSlider()
    {
        Focusable = false;
        GotMouseCapture += (_, _) => Press(true);
        LostMouseCapture += (_, _) => Press(false);
        ValueChanged += (_, _) => _host?.Move();
        IsEnabledChanged += (_, _) => _host?.Move();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _host = GetTemplateChild("PART_Lens") as LensHost;
        _fill = GetTemplateChild("PART_Fill") as FrameworkElement;
        _plain = GetTemplateChild("PART_Plain") as FrameworkElement;
        _valueOnFill = GetTemplateChild("PART_ValueOnFill") as TextBlock;
        _iconOnFill = GetTemplateChild("PART_IconOnFill") as TextBlock;
        if (!_attached && DragsItself)
        {
            _attached = true;
            SmoothSlider.Attach(this, cornerRadius: 0, inset: Orientation == Orientation.Vertical ? GlassPanel.RingWidth : 0, wheel: UsesWheel);
        }
        if (_host == null) return;
        if (_plain != null) _plain.Visibility = _host.HasLenses ? Visibility.Collapsed : Visibility.Visible;
        if (Orientation == Orientation.Vertical)
        {
            _host.Effect = null; // nothing to bend there
            _host.SizeChanged += (_, e) => _host.Clip = new RectangleGeometry(new Rect(e.NewSize), e.NewSize.Width / 2, e.NewSize.Width / 2);
        }
        _host.Place = Place;
        _host.Drawn += Follow;
        _host.Move();
    }

    private void Press(bool pressed)
    {
        _host?.Bead.SetPressed(pressed);
        _host?.Move();
    }

    private double Fraction => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;

    private void Place()
    {
        if (Orientation == Orientation.Horizontal)
        {
            var bead = _host!.Bead;
            (bead.HalfWidth, bead.HalfHeight, bead.Visible) = (BeadWidth, BeadHeight, IsEnabled);
            bead.MoveTo(Overhang + Fraction * (_host.ActualWidth - 2 * Overhang), _host.ActualHeight / 2);
            return;
        }
        // No handle: only the level moves, on the lens's spring.
        _host!.Pill.MoveTo(0, _host.ActualHeight * (1 - Fraction));
    }

    /// <summary>The fill ends under the bead, or at the level; the labels change colour exactly where it does.</summary>
    private void Follow()
    {
        if (_host == null || _fill == null) return;
        if (Orientation == Orientation.Horizontal)
        {
            var x = _host.Bead.Center.X;
            _fill.Width = Math.Max(0, x - Overhang);
            if (_plain != null) _plain.Margin = new Thickness(x - _plain.Width / 2, 0, 0, 0);
            return;
        }
        var top = Math.Clamp(_host.Pill.Center.Y, 0, _host.ActualHeight);
        _fill.Height = _host.ActualHeight - top;
        foreach (var label in new[] { _valueOnFill, _iconOnFill })
        {
            if (label is not { ActualHeight: > 0 }) continue;
            var cut = Math.Clamp(top - label.TranslatePoint(new Point(), _host).Y, 0, label.ActualHeight);
            label.Clip = new RectangleGeometry(new Rect(-2, cut, label.ActualWidth + 4, label.ActualHeight - cut));
        }
    }
}
