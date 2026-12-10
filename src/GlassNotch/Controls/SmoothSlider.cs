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
    private const double Ease = 0.3, WheelStep = 5, DefaultCornerRadius = 16;
    private readonly Slider _slider;
    private double _target;
    private bool _animating, _labelHooked;

    private SmoothSlider(Slider slider, double cornerRadius)
    {
        _slider = slider;
        slider.PreviewMouseLeftButtonDown += OnDown;
        slider.PreviewMouseMove += OnMove;
        slider.PreviewMouseLeftButtonUp += OnUp;
        slider.PreviewMouseWheel += OnWheel;
        // Clip to the rounded tile so the fill never pokes out of the corners (e.g. at 100%).
        slider.SizeChanged += (_, e) =>
            slider.Clip = cornerRadius > 0 ? new RectangleGeometry(new Rect(e.NewSize), cornerRadius, cornerRadius) : null;
        slider.SizeChanged += (_, _) => UpdateTextColor();
        slider.ValueChanged += (_, _) => UpdateTextColor();
        slider.Loaded += (_, _) => UpdateTextColor();
    }

    /// <summary>
    /// The value label has a light copy and a dark copy stacked on top of each other. The dark copy is clipped
    /// to the part below the fill's top edge, so the label splits exactly where the light fill cuts through it.
    /// </summary>
    private void UpdateTextColor()
    {
        if (_slider.Template?.FindName("ValueTextDark", _slider) is not TextBlock dark || _slider.ActualHeight <= 0) return;
        if (!_labelHooked)
        {
            // The label's size changes with its digit count (5 → 100) and is unknown until first layout.
            _labelHooked = true;
            dark.SizeChanged += (_, _) => UpdateTextColor();
        }
        var range = _slider.Maximum - _slider.Minimum;
        var fraction = range <= 0 ? 0 : (_slider.Value - _slider.Minimum) / range;
        var fillTop = _slider.ActualHeight * (1 - fraction);
        // Fill top in the label's own coordinates (the label is top-aligned at Margin.Top).
        var cut = Math.Clamp(fillTop - dark.Margin.Top, 0, Math.Max(dark.ActualHeight, 0));
        var height = Math.Max(dark.ActualHeight - cut, 0);
        dark.Clip = new RectangleGeometry(new Rect(-2, cut, dark.ActualWidth + 4, height));
    }

    /// <summary>Attaches drag/wheel/easing; <paramref name="cornerRadius"/> clips a fill-style tile (0 = no clip).</summary>
    public static void Attach(Slider slider, double cornerRadius = DefaultCornerRadius) => _ = new SmoothSlider(slider, cornerRadius);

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
        var length = vertical ? _slider.ActualHeight : _slider.ActualWidth;
        if (length <= 0) return _slider.Value;
        var fraction = vertical ? 1 - p.Y / length : p.X / length;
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
