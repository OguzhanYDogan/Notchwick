using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GlassNotch.Controls;

/// <summary>
/// Makes a vertical fill-style slider draggable anywhere on its surface (press, drag, release; mouse wheel
/// steps by 5) and eases its value toward the pointer each frame instead of jumping.
/// </summary>
public sealed class SmoothSlider
{
    private const double Ease = 0.3, WheelStep = 5, CornerRadius = 16;
    private readonly Slider _slider;
    private double _target;
    private bool _animating;

    private SmoothSlider(Slider slider)
    {
        _slider = slider;
        slider.PreviewMouseLeftButtonDown += OnDown;
        slider.PreviewMouseMove += OnMove;
        slider.PreviewMouseLeftButtonUp += OnUp;
        slider.PreviewMouseWheel += OnWheel;
        // Clip to the rounded tile so the fill never pokes out of the corners (e.g. at 100%).
        slider.SizeChanged += (_, e) =>
            slider.Clip = new RectangleGeometry(new Rect(e.NewSize), CornerRadius, CornerRadius);
        slider.SizeChanged += (_, _) => UpdateTextColor();
        slider.ValueChanged += (_, _) => UpdateTextColor();
        slider.Loaded += (_, _) => UpdateTextColor();
    }

    private static readonly Brush LightText = Freeze(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF2)));
    private static readonly Brush DarkText = Freeze(new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x14)));
    private static Brush Freeze(Brush b) { b.Freeze(); return b; }

    /// <summary>The value label sits at the top; once the light fill reaches it, switch it to dark text.</summary>
    private void UpdateTextColor()
    {
        if (_slider.Template?.FindName("ValueText", _slider) is not TextBlock text || _slider.ActualHeight <= 0) return;
        var range = _slider.Maximum - _slider.Minimum;
        var fraction = range <= 0 ? 0 : (_slider.Value - _slider.Minimum) / range;
        var fillTop = _slider.ActualHeight * (1 - fraction);
        var textMiddle = text.Margin.Top + text.ActualHeight / 2;
        text.Foreground = fillTop <= textMiddle ? DarkText : LightText;
    }

    public static void Attach(Slider slider) => _ = new SmoothSlider(slider);

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        if (!_slider.IsEnabled) return;
        _slider.CaptureMouse();
        MoveTo(ValueAt(e.GetPosition(_slider)));
        e.Handled = true;
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!_slider.IsMouseCaptured) return;
        MoveTo(ValueAt(e.GetPosition(_slider)));
        e.Handled = true;
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (!_slider.IsMouseCaptured) return;
        _slider.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (!_slider.IsEnabled) return;
        var from = _animating ? _target : _slider.Value;
        MoveTo(from + Math.Sign(e.Delta) * WheelStep);
        e.Handled = true;
    }

    private double ValueAt(Point p)
    {
        var h = _slider.ActualHeight;
        if (h <= 0) return _slider.Value;
        var fraction = 1 - p.Y / h;
        return _slider.Minimum + Math.Clamp(fraction, 0, 1) * (_slider.Maximum - _slider.Minimum);
    }

    private void MoveTo(double value)
    {
        _target = Math.Clamp(Math.Round(value), _slider.Minimum, _slider.Maximum);
        if (_animating) return;
        _animating = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var diff = _target - _slider.Value;
        if (Math.Abs(diff) < 0.5)
        {
            _slider.Value = _target;
            _animating = false;
            CompositionTarget.Rendering -= OnFrame;
            return;
        }
        _slider.Value += diff * Ease;
    }
}
