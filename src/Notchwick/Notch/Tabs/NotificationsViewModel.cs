using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Core.Notifications;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public sealed record NotificationRow(NotificationInfo Info, string When)
{
    public bool HasBody => Info.Body.Length > 0;
}

/// <summary>Notifications tab: a mirror of the Windows Action Center (Win+N), newest first.</summary>
public partial class NotificationsViewModel : ObservableObject
{
    private readonly NotificationService _service;
    private readonly DispatcherTimer _disarm = new() { Interval = TimeSpan.FromSeconds(3) };

    public ObservableCollection<NotificationRow> Rows { get; } = [];
    [ObservableProperty] private int _count;
    [ObservableProperty] private bool _clearArmed;

    public NotificationsViewModel(NotificationService service)
    {
        _service = service;
        service.ListChanged += Refresh;
        _disarm.Tick += (_, _) => { _disarm.Stop(); ClearArmed = false; };
        Refresh();
    }

    /// <summary>Rebuilds the rows; also called when the tab comes into view so "5 dk" stays current.</summary>
    public void Refresh()
    {
        var now = DateTimeOffset.Now;
        Rows.Clear();
        foreach (var n in _service.Current) Rows.Add(new NotificationRow(n, RelativeTime.Format(n.Created, now)));
        Count = Rows.Count;
        if (Count == 0) { _disarm.Stop(); ClearArmed = false; }
    }

    [RelayCommand] private void Remove(NotificationRow row) => _service.Remove(row.Info.Id);

    /// <summary>First click arms, second click within 3 s clears the Action Center: it cannot be undone.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ClearAll()
    {
        _disarm.Stop();
        if (!ClearArmed) { ClearArmed = true; _disarm.Start(); return; }
        ClearArmed = false;
        await _service.ClearAllAsync();
    }
}
