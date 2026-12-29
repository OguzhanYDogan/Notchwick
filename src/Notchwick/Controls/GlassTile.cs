using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Notchwick.Controls;

/// <summary>
/// A button as a thick piece of glass with an icon, a title and a line below. Switched on, the accent colour spreads
/// through it from the icon. The looks are in Themes/Glass.xaml.
/// </summary>
public sealed class GlassTile : Button
{
    private const double Corner = 28, Spread = 210;
    private static readonly Point IconAt = new(26, 20);

    public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(nameof(IsOn), typeof(bool), typeof(GlassTile),
        new PropertyMetadata(false, (d, _) => ((GlassTile)d).Colour(animate: true)));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(string), typeof(GlassTile));
    public static readonly DependencyProperty SubProperty = DependencyProperty.Register(nameof(Sub), typeof(string), typeof(GlassTile));

    public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }
    public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    /// <summary>The line below the title (<see cref="ContentControl.Content"/>).</summary>
    public string? Sub { get => (string?)GetValue(SubProperty); set => SetValue(SubProperty, value); }

    // How far the colour has come: strongest at the icon, thinner towards the far end
    private readonly RadialGradientBrush _reach = new()
    {
        MappingMode = BrushMappingMode.Absolute,
        Center = IconAt,
        GradientOrigin = IconAt,
        GradientStops = { new(Colors.Black, 0), new(Color.FromArgb(0xB8, 0, 0, 0), 0.38), new(Color.FromArgb(0x80, 0, 0, 0), 0.75), new(Colors.Transparent, 1) },
    };
    private readonly ScaleTransform _press = new(1, 1);
    private LensHost? _host;

    public GlassTile()
    {
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = _press;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_On") is UIElement on) on.OpacityMask = _reach;
        Colour(animate: false);
        _host = GetTemplateChild("PART_Lens") as LensHost;
        if (_host == null) return;
        if (!_host.HasLenses && GetTemplateChild("PART_Plain") is UIElement plain) plain.Visibility = Visibility.Visible;
        _host.Place = () =>
        {
            var glass = _host.Pill;
            (glass.HalfWidth, glass.HalfHeight, glass.Corner, glass.Visible) = (_host.ActualWidth / 2, _host.ActualHeight / 2, Corner, true);
            glass.MoveTo(_host.ActualWidth / 2, _host.ActualHeight / 2);
            _host.Reset(); // it never moves, it only changes size with the tile
        };
        _host.Move();
    }

    private void Colour(bool animate)
    {
        double to = IsOn ? Spread : 0;
        var anim = animate && IsVisible && SystemParameters.ClientAreaAnimation
            ? new DoubleAnimation(to, TimeSpan.FromMilliseconds(IsOn ? 480 : 300)) { EasingFunction = new CubicEase { EasingMode = IsOn ? EasingMode.EaseOut : EasingMode.EaseInOut } }
            : new DoubleAnimation(to, TimeSpan.Zero);
        _reach.BeginAnimation(RadialGradientBrush.RadiusXProperty, anim);
        _reach.BeginAnimation(RadialGradientBrush.RadiusYProperty, anim);
    }

    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsPressedChanged(e);
        if (!SystemParameters.ClientAreaAnimation) return;
        var anim = new DoubleAnimation(IsPressed ? 0.965 : 1, TimeSpan.FromMilliseconds(IsPressed ? 90 : 260))
        { EasingFunction = IsPressed ? new CubicEase() : new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut } };
        _press.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        _press.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }
}
