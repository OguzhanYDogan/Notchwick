using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Notchwick.Core.Clocks;

namespace Notchwick.Controls;

/// <summary>A number whose digits roll when it changes (see RollingDigits). Draws frames only while they do.</summary>
public sealed class RollingText : FrameworkElement
{
    private const double LineHeight = 1.25;

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(RollingText),
        new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(RollingText),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    // Above and below, the digits fade as they leave
    private Brush? _edge;
    private double _edgeHeight;

    private readonly RollingDigits _digits = new();
    private bool _drawing;
    private TimeSpan _last;

    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

    public RollingText()
    {
        SnapsToDevicePixels = true;
        IsVisibleChanged += (_, _) => { if (!IsVisible) { _digits.Finish(); InvalidateVisual(); } };
    }

    /// <summary>Measured in pixels, not relative to what is drawn: digits on their way reach beyond the line.</summary>
    private Brush Fade(double height)
    {
        if (_edge != null && _edgeHeight == height) return _edge;
        var b = new LinearGradientBrush(new GradientStopCollection { new(Colors.Transparent, 0), new(Colors.Black, 0.18), new(Colors.Black, 0.82), new(Colors.Transparent, 1) },
            new Point(0, 0), new Point(0, height)) { MappingMode = BrushMappingMode.Absolute };
        b.Freeze();
        _edgeHeight = height;
        return _edge = b;
    }

    /// <param name="value">The number behind the text: growing rolls upwards.</param>
    public void Show(string text, double value)
    {
        if (text == _digits.Text) return;
        var length = _digits.Text.Length;
        _digits.Set(text, value);
        if (!IsVisible || !SystemParameters.ClientAreaAnimation) _digits.Finish();
        if (length != text.Length) InvalidateMeasure();
        InvalidateVisual();
        if (_drawing || !_digits.IsMoving) return;
        _drawing = true;
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return; // WPF can raise this twice for one frame
        var seconds = _last == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (now - _last).TotalSeconds);
        _last = now;
        var moving = _digits.Step(seconds);
        InvalidateVisual();
        if (moving) return;
        _drawing = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private FormattedText Text(char c) => new(c.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, TextElement.GetFontWeight(this), FontStretches.Normal),
        FontSize, Foreground, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override Size MeasureOverride(Size availableSize)
    {
        var digit = Text('0').WidthIncludingTrailingWhitespace;
        return new(Math.Ceiling(_digits.Slots.Sum(s => s.Sign is { } c ? Text(c).WidthIncludingTrailingWhitespace : digit)), Math.Ceiling(FontSize * LineHeight));
    }

    protected override void OnRender(DrawingContext dc)
    {
        double x = 0, height = RenderSize.Height, digit = Text('0').WidthIncludingTrailingWhitespace; // every digit as wide: nothing jumps about
        foreach (var slot in _digits.Slots)
        {
            if (slot.Sign is { } sign)
            {
                var t = Text(sign);
                dc.DrawText(t, new Point(x, (height - t.Height) / 2));
                x += t.WidthIncludingTrailingWhitespace;
                continue;
            }
            var (first, second, moved) = slot.View();
            if (slot.IsMoving)
            {
                var place = new Rect(x - 1, 0, digit + 2, height);
                dc.PushClip(new RectangleGeometry(place));
                dc.PushOpacityMask(Fade(height));
            }
            Draw(first, -moved * height);
            if (moved > 0) Draw(second, (1 - moved) * height);
            if (slot.IsMoving) { dc.Pop(); dc.Pop(); }
            x += digit;

            void Draw(char? c, double y)
            {
                if (c is not { } shown) return;
                var t = Text(shown);
                dc.DrawText(t, new Point(x + (digit - t.WidthIncludingTrailingWhitespace) / 2, y + (height - t.Height) / 2));
            }
        }
    }
}
