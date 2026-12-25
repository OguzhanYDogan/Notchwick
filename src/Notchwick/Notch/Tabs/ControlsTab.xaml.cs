using System.Windows;
using System.Windows.Controls;

namespace Notchwick.Notch.Tabs;

public partial class ControlsTab : UserControl
{
    public ControlsTab(ControlsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        NoBrightness.Visibility = vm.BrightnessSupported ? Visibility.Collapsed : Visibility.Visible;
        PowerLens.Place = PlacePower;
        PowerLens.Drawn += () => PowerPlain.Margin = new Thickness(PowerLens.Pill.Center.X - PowerPlain.ActualWidth / 2, 0, 0, 0);
        PowerPlain.Visibility = PowerLens.HasLenses ? Visibility.Collapsed : Visibility.Visible;
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ControlsViewModel.PowerMode)) PowerLens.Move(); };
    }

    /// <summary>The lens lies on the chosen third of the power switch.</summary>
    private void PlacePower()
    {
        var third = PowerLens.ActualWidth / 3;
        var index = Segments.Children.OfType<Button>().ToList().FindIndex(b => b.Tag is true);
        var pill = PowerLens.Pill;
        (pill.HalfWidth, pill.HalfHeight, pill.Visible) = (third / 2 - 5, PowerLens.ActualHeight / 2 - 3, index >= 0);
        PowerPlain.Width = Math.Max(0, third - 6);
        if (index >= 0) pill.MoveTo((index + 0.5) * third, PowerLens.ActualHeight / 2);
    }
}
