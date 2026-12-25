using System.Windows;
using System.Windows.Controls;

namespace Notchwick.Controls;

/// <summary>A check box as a pill switch with a glass knob; the whole row is clickable. The looks are in Themes/Glass.xaml.</summary>
public sealed class GlassSwitch : CheckBox
{
    /// <summary>Room around the track in the template, so the knob may grow past it.</summary>
    private const double Room = 4;
    private const double KnobWidth = 14, KnobHeight = 10, Inset = 13;

    private LensHost? _host;
    private FrameworkElement? _on, _plain;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _host = GetTemplateChild("PART_Lens") as LensHost;
        _on = GetTemplateChild("PART_On") as FrameworkElement;
        _plain = GetTemplateChild("PART_Plain") as FrameworkElement;
        if (_host == null) return;
        if (_plain != null && !_host.HasLenses) _plain.Visibility = Visibility.Visible;
        _host.Place = Place;
        _host.Drawn += Follow;
        _host.Move();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsCheckedProperty) _host?.Move();
        if (e.Property != IsPressedProperty) return;
        _host?.Bead.SetPressed(IsPressed);
        _host?.Move();
    }

    private double Off => Room + Inset;
    private double On => _host!.ActualWidth - Room - Inset;

    private void Place()
    {
        var knob = _host!.Bead;
        (knob.HalfWidth, knob.HalfHeight, knob.Visible) = (KnobWidth, KnobHeight, true);
        knob.MoveTo(IsChecked == true ? On : Off, _host.ActualHeight / 2);
    }

    /// <summary>The track takes the accent colour as far as the knob has come.</summary>
    private void Follow()
    {
        if (_host == null || On <= Off) return;
        var x = _host.Bead.Center.X;
        if (_on != null) _on.Opacity = Math.Clamp((x - Off) / (On - Off), 0, 1);
        if (_plain != null) _plain.Margin = new Thickness(x - _plain.Width / 2, 0, 0, 0);
    }
}
