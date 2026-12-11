using System.Windows.Controls;

namespace GlassNotch.Notch.Tabs;

public partial class SettingsTab : UserControl
{
    public SettingsTab(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        // The Run key can be changed elsewhere (Task Manager > Startup apps): re-read whenever the tab is shown.
        IsVisibleChanged += (_, e) => { if (e.NewValue is true) vm.Refresh(); };
    }
}
