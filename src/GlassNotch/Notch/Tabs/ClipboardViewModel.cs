using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlassNotch.Core.Clipboard;
using GlassNotch.Services;

namespace GlassNotch.Notch.Tabs;

public class ClipRow(ClipItem item, ImageSource? thumb)
{
    public ClipItem Item { get; } = item;
    public bool IsImage => Item.Kind == ClipKind.Image;
    public string Display => Item.Text?.Trim() ?? "";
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
        Rows.Clear();
        foreach (var item in _service.History.Search(Query))
            Rows.Add(new ClipRow(item, item.ImageFile != null ? Thumb(item.ImageFile) : null));
    }

    private ImageSource? Thumb(string file)
    {
        if (_thumbs.TryGetValue(file, out var t)) return t;
        try { t = ClipboardService.LoadBitmap(_service.Store.ImagePath(file), 64); }
        catch (Exception e) { Log.Error("clipboard.thumb", e); t = null; }
        return _thumbs[file] = t;
    }

    [RelayCommand]
    private void Copy(ClipRow row)
    {
        Status = _service.CopyToClipboard(row.Item) ? "Kopyalandı" : "Pano meşgul, tekrar dene";
        _statusTimer.Stop(); _statusTimer.Start();
    }

    [RelayCommand] private void TogglePin(ClipRow row) => _service.History.TogglePin(row.Item.Id);
    [RelayCommand] private void Remove(ClipRow row) => _service.History.Remove(row.Item.Id);
}
