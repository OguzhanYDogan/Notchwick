using System.Windows;
using System.Windows.Controls;

namespace GlassNotch.Notch.Tabs;

public partial class ControlsTab : UserControl
{
    public ControlsTab(ControlsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        NoBrightness.Visibility = vm.BrightnessSupported ? Visibility.Collapsed : Visibility.Visible;
        GlassNotch.Controls.SmoothSlider.Attach(BrightnessSlider);
        GlassNotch.Controls.SmoothSlider.Attach(VolumeSlider);
    }
}
