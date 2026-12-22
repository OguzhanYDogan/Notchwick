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
        Notchwick.Controls.SmoothSlider.Attach(BrightnessSlider);
        Notchwick.Controls.SmoothSlider.Attach(VolumeSlider);
    }
}
