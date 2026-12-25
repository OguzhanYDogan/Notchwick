using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Notchwick.Controls;

/// <summary>
/// Makes a slider draggable anywhere on its surface (press, drag, release; mouse wheel
/// steps by 5) and eases its value toward the pointer each frame instead of jumping.
/// </summary>
public sealed class SmoothSlider
{
    private const double Ease = 0.3, WheelStep = 5, DefaultCornerRadius = 16;
    private readonly Slider _slider;
    private readonly double _inset;
    private double _target;
    private bool _animating;

    private SmoothSlider(Slider slider, double cornerRadius, double inset, bool wheel)
    {
        _slider = slider;
        _inset = inset;
        slider.PreviewMouseLeftButtonDown += OnDown;
        slider.PreviewMouseMove += OnMove;
        slider.PreviewMouseLeftButtonUp += OnUp;
        if (wheel) slider.PreviewMouseWheel += OnWheel;
        // Clip to the rounded tile so the fill never pokes out of the corners (e.g. at 100%).
        slider.SizeChanged += (_, e) =>
            slider.Clip = cornerRadius > 0 ? new RectangleGeometry(new Rect(e.NewSize), cornerRadius, cornerRadius) : null;
    }

    /// <summary>
    /// Attaches drag/wheel/easing; <paramref name="cornerRadius"/> clips a fill-style tile (0 = no clip).
    /// <paramref name="inset"/> is how far from each end of the slider its lowest and highest values lie.
    /// Without <paramref name="wheel"/> the mouse wheel does nothing.
    /// </summary>
    public static void Attach(Slider slider, double cornerRadius = DefaultCornerRadius, double inset = 0, bool wheel = true)
        => _ = new SmoothSlider(slider, cornerRadius, inset, wheel);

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
        var vertical = _slider.Orientation == Orientation.Vertical;
        var length = (vertical ? _slider.ActualHeight : _slider.ActualWidth) - 2 * _inset;
        if (length <= 0) return _slider.Value;
        var fraction = vertical ? 1 - (p.Y - _inset) / length : (p.X - _inset) / length;
        return _slider.Minimum + Math.Clamp(fraction, 0, 1) * (_slider.Maximum - _slider.Minimum);
    }

    private void MoveTo(double value)
    {
        var step = _slider.IsSnapToTickEnabled && _slider.TickFrequency > 0 ? _slider.TickFrequency : 1;
        _target = Math.Clamp(Math.Round(value / step) * step, _slider.Minimum, _slider.Maximum);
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
