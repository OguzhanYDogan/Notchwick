using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Core.Clipboard;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public class ClipRow(ClipItem item, ImageSource? thumb, bool isNaming)
{
    public ClipItem Item { get; } = item;
    public bool IsImage => Item.Kind == ClipKind.Image;
    public string Display => Item.Label ?? Item.Text?.Trim() ?? "";
    public bool IsHidden => Item.Hidden;
    public bool CanHide => IsPinned && !IsImage; // only what is kept is worth hiding
    public bool CanUnpin => !IsHidden;
    /// <summary>Its name is being typed at the top of the tab.</summary>
    public bool IsNaming { get; } = isNaming;
    public string HideTip => IsHidden ? "Adını değiştir veya göster" : "Gizle";
    public ImageSource? Thumbnail { get; } = thumb;
    public string When => Item.CopiedAt.Date == DateTime.Today ? Item.CopiedAt.ToString("HH:mm") : Item.CopiedAt.ToString("d MMM HH:mm");
    public bool IsPinned => Item.Pinned;
    public string PinGlyph => Item.Pinned ? "" : ""; // Unpin / Pin
}

public partial class ClipboardViewModel : ObservableObject
{
    private readonly ClipboardService _service;
    private readonly Dictionary<string, ImageSource?> _thumbs = new();
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };

    [ObservableProperty] private string _query = "";
    [ObservableProperty] private string _status = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNaming), nameof(IsNamingHidden))] private ClipItem? _naming;
    [ObservableProperty] private string _newLabel = "";

    public bool IsNaming => Naming != null;
    /// <summary>The entry being named is already hidden, so it can also be shown again.</summary>
    public bool IsNamingHidden => Naming is { Hidden: true };
    public ObservableCollection<ClipRow> Rows { get; } = [];

    public ClipboardViewModel(ClipboardService service)
    {
        _service = service;
        service.History.Changed += Refresh;
        _statusTimer.Tick += (_, _) => { _statusTimer.Stop(); Status = ""; };
        Refresh();
    }

    partial void OnQueryChanged(string value) => Refresh();

    private void Refresh()
    {
        if (Naming != null && !_service.History.Items.Any(i => i.Id == Naming.Id && i.Pinned)) Naming = null; // deleted or unpinned meanwhile
        Rows.Clear();
        foreach (var item in _service.History.Search(Query))
            Rows.Add(new ClipRow(item, item.ImageFile != null ? Thumb(item.ImageFile) : null, item.Id == Naming?.Id));
    }

    private ImageSource? Thumb(string file)
    {
        if (_thumbs.TryGetValue(file, out var t)) return t;
        try { t = ClipboardService.LoadBitmap(_service.Store.ReadImage(file), 64); }
        catch (Exception e) { Log.Error("clipboard.thumb", e); t = null; }
        return _thumbs[file] = t;
    }

    [RelayCommand]
    private void Copy(ClipRow row)
    {
        var copied = row.IsHidden ? $"Kopyalandı ({ClipboardService.HiddenLifetime.TotalSeconds:0} sn)" : "Kopyalandı";
        Status = _service.CopyToClipboard(row.Item) ? copied : "Pano meşgul, tekrar dene";
        _statusTimer.Stop(); _statusTimer.Start();
    }

    /// <summary>Opens the name box for an entry; pressing its button again closes it.</summary>
    [RelayCommand]
    private void StartNaming(ClipRow row)
    {
        if (Naming?.Id == row.Item.Id) { CancelNaming(); return; }
        NewLabel = row.Item.Label ?? "";
        Naming = row.Item;
        Refresh();
    }

    [RelayCommand]
    private void Hide()
    {
        if (Naming is not { } item) return;
        Naming = null;
        _service.History.Hide(item.Id, NewLabel);
    }

    [RelayCommand]
    private void Unhide()
    {
        if (Naming is not { } item) return;
        Naming = null;
        _service.History.Unhide(item.Id);
    }

    [RelayCommand]
    private void CancelNaming()
    {
        if (Naming == null) return;
        Naming = null;
        Refresh();
    }

    [RelayCommand] private void TogglePin(ClipRow row) => _service.History.TogglePin(row.Item.Id);
    [RelayCommand] private void Remove(ClipRow row) => _service.History.Remove(row.Item.Id);
}
