using System.Windows;

namespace Notchwick.Notch;

/// <summary>Files dragged onto the notch, open or closed: it opens on the drawer and takes them.</summary>
public partial class NotchWindow
{
    /// <summary>Files are over the notch, or have left it.</summary>
    public event Action<bool>? FilesOver;
    public event Action<IReadOnlyList<string>>? FilesDropped;
    /// <summary>Whether the drawer takes files right now.</summary>
    public Func<bool>? CanDrop { get; set; }

    private void InitDrop()
    {
        Pill.AllowDrop = true;
        Pill.DragEnter += OnDragOver;
        Pill.DragOver += OnDragOver;
        Pill.DragLeave += (_, e) =>
        {
            // Also raised when moving from one element inside to the next
            var p = e.GetPosition(Pill);
            if (p.X <= 0 || p.Y < 0 || p.X >= Pill.ActualWidth || p.Y >= Pill.ActualHeight || !CursorInsidePill()) FilesOver?.Invoke(false);
        };
        Pill.Drop += (_, e) =>
        {
            e.Handled = true;
            FilesOver?.Invoke(false);
            if (Accepts(e) && e.Data.GetData(DataFormats.FileDrop) is string[] paths)
                Dispatcher.BeginInvoke(() => FilesDropped?.Invoke(paths)); // the source program waits until this returns
        };
    }

    private bool Accepts(DragEventArgs e) => FilesDropped != null && e.Data.GetDataPresent(DataFormats.FileDrop) && CanDrop?.Invoke() != false;

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        var accepts = Accepts(e);
        e.Effects = accepts ? DragDropEffects.Copy & e.AllowedEffects : DragDropEffects.None;
        if (!accepts || _suppressed || _alarming) return;
        ViewModel.SelectedTab = NotchTab.Drawer;
        SetExpanded(true);
        FilesOver?.Invoke(true);
    }
}
