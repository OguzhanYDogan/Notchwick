using System.Windows.Controls;
using System.Windows.Media;

namespace GlassNotch.Notch.Tabs;

public partial class AudioTab : UserControl
{
    public AudioTab(AudioViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Apply(vm);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AudioViewModel.OutputMuted) or nameof(AudioViewModel.MicMuted)) Apply(vm);
        };
    }

    /// <summary>Muted toggles turn red so the state is obvious at a glance.</summary>
    private void Apply(AudioViewModel vm)
    {
        var danger = (Brush)FindResource("DangerBrush");
        var text = (Brush)FindResource("TextBrush");
        OutMute.Foreground = vm.OutputMuted ? danger : text;
        MicMute.Foreground = vm.MicMuted ? danger : text;
    }
}
