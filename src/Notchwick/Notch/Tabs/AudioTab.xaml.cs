using System.Windows.Controls;

namespace Notchwick.Notch.Tabs;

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
        OutMute.SetResourceReference(ForegroundProperty, vm.OutputMuted ? "DangerBrush" : "TextBrush");
        MicMute.SetResourceReference(ForegroundProperty, vm.MicMuted ? "DangerBrush" : "TextBrush");
    }
}
