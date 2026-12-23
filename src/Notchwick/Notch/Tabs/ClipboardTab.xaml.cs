using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Notchwick.Notch.Tabs;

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
        LabelBox.PreviewMouseLeftButtonDown += (_, _) => App.Notch?.AllowActivation();
        LabelBox.TextChanged += (_, _) => UpdateHints();
        LabelBox.KeyDown += LabelKey;
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ClipboardViewModel.IsNaming)) UpdateNaming(); };
        IsVisibleChanged += (_, e) => { if (e.NewValue is false) vm.CancelNamingCommand.Execute(null); };
        vm.Rows.CollectionChanged += (_, _) => UpdateHints();
        UpdateHints();
    }

    private void UpdateHints()
    {
        Placeholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        LabelHint.Visibility = string.IsNullOrEmpty(LabelBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = _vm.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>The name box takes the place of the search box, with the keyboard already in it.</summary>
    private void UpdateNaming()
    {
        NameBar.Visibility = _vm.IsNaming ? Visibility.Visible : Visibility.Collapsed;
        SearchBar.Visibility = _vm.IsNaming ? Visibility.Collapsed : Visibility.Visible;
        if (!_vm.IsNaming)
        {
            App.Notch?.EndActivation();
            return;
        }
        App.Notch?.AllowActivation();
        Dispatcher.BeginInvoke(() => { LabelBox.Focus(); LabelBox.SelectAll(); }, DispatcherPriority.Input);
    }

    private void LabelKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { _vm.HideCommand.Execute(null); e.Handled = true; }
        else if (e.Key == Key.Escape) { _vm.CancelNamingCommand.Execute(null); e.Handled = true; }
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
