using System.Windows.Controls;

namespace GlassNotch.Notch.Tabs;

public partial class SystemTab : UserControl
{
    public SystemTab(SystemViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
