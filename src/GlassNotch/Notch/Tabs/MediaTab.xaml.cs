using System.ComponentModel;
using System.Windows.Controls;

namespace GlassNotch.Notch.Tabs;

public partial class MediaTab : UserControl
{
    public MediaTab(MediaViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        UpdatePlayGlyph(vm);
        // Same press-and-drag + eased movement + wheel as the control panel sliders; no rounded clip.
        GlassNotch.Controls.SmoothSlider.Attach(AppVolumeSlider, cornerRadius: 0);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MediaViewModel.IsPlaying)) UpdatePlayGlyph(vm);
        };
    }

    private void UpdatePlayGlyph(MediaViewModel vm) => PlayButton.Content = vm.IsPlaying ? "" : "";
}
