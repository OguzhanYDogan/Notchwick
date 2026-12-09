using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GlassNotch.Notch.Tabs;

public partial class ClipboardTab : UserControl
{
    private readonly ClipboardViewModel _vm;

    public ClipboardTab(ClipboardViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        // The notch window normally refuses focus; let it take focus only when the user clicks into search.
        SearchBox.PreviewMouseLeftButtonDown += (_, _) => App.Notch?.AllowActivation();
        SearchBox.TextChanged += (_, _) => UpdateHints();
        vm.Rows.CollectionChanged += (_, _) => UpdateHints();
        UpdateHints();
    }

    private void UpdateHints()
    {
        Placeholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = _vm.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Row_Click(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && FindParent<Button>(d) != null) return; // pin/delete buttons
        if (sender is FrameworkElement { Tag: ClipRow row }) _vm.CopyCommand.Execute(row);
    }

    private static T? FindParent<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null && d is not T) d = System.Windows.Media.VisualTreeHelper.GetParent(d);
        return d as T;
    }
}
