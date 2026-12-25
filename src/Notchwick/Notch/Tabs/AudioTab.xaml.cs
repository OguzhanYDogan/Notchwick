using System.Windows.Controls;

namespace Notchwick.Notch.Tabs;

public partial class AudioTab : UserControl
{
    public AudioTab(AudioViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
