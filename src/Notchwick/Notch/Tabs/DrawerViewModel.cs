using System.Collections.ObjectModel;
using System.Net.Sockets;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Controls;
using Notchwick.Core.Drawer;
using Notchwick.Services;
using QRCoder;

namespace Notchwick.Notch.Tabs;

/// <summary>A file on its card in the drawer.</summary>
public partial class DrawerCard(DrawerItem item) : ObservableObject
{
    public DrawerItem Item { get; } = item;
    public string Name => Item.Name;
    public string Size => FileSizeText.Format(Item.Size);
    public string Glyph => DrawerViewModel.GlyphFor(Item.Kind);
    /// <summary>For pictures, once it has been read.</summary>
    [ObservableProperty] private ImageSource? _thumbnail;
}

/// <summary>A file in the list next to the progress ring.</summary>
public partial class DrawerRow(string name, string glyph) : ObservableObject
{
    public string Name { get; } = name;
    public string Glyph { get; } = glyph;
    [ObservableProperty] private string _status = "";
}

/// <summary>Collecting files, showing the code, sending, all sent, or stopped with a reason.</summary>
public enum DrawerPhase { Files, Code, Sending, Done, Failed }

/// <summary>
/// The file drawer: holds dropped files and hands them to a phone through a small web server that runs only between
/// "Gönder" and the end of the transfer (see <see cref="ShareServer"/>).
/// </summary>
public partial class DrawerViewModel : ObservableObject, IDisposable
{
    private const int MaxRows = 4;
    /// <summary>The code works this long after the last download.</summary>
    private static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(10);
    /// <summary>The phone's page hears of the end before the server closes.</summary>
    private static readonly TimeSpan Goodbye = TimeSpan.FromSeconds(4);

    private readonly DrawerList _list = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly DispatcherTimer _noteTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Func<(System.Net.IPAddress? Address, LanAddress.Problem Problem)> _findAddress;
    private ShareServer? _server;
    private IReadOnlyList<DrawerItem> _sending = [], _cleared = [];
    private RingInput? _ring;
    private int[] _ringOrder = [];
    private DateTime _started, _deadline, _delivered;
    private bool _starting;

    /// <param name="findAddress">Where to share; the home network unless a test says otherwise.</param>
    public DrawerViewModel(Func<(System.Net.IPAddress? Address, LanAddress.Problem Problem)>? findAddress = null)
    {
        _findAddress = findAddress ?? ShareNetwork.Find;
        _list.Changed += RefreshCards;
        _tick.Tick += (_, _) => Tick();
        _noteTimer.Tick += (_, _) => { _noteTimer.Stop(); Note = ""; };
        RefreshCards();
    }

    public ObservableCollection<DrawerCard> Cards { get; } = [];
    public ObservableCollection<DrawerRow> Rows { get; } = [];

    [ObservableProperty] private DrawerPhase _phase;
    /// <summary>Files are being dragged over the notch.</summary>
    [ObservableProperty] private bool _isOver;
    [ObservableProperty] private bool _isEmpty = true;
    [ObservableProperty] private string _summary = "";
    /// <summary>A short remark in the header, e.g. that folders cannot be added.</summary>
    [ObservableProperty] private string _note = "";
    [ObservableProperty] private Geometry? _code;
    [ObservableProperty] private string _codeTitle = "";
    [ObservableProperty] private string _codeHint = "";
    [ObservableProperty] private string _codeInfo = "";
    [ObservableProperty] private string _sendingTitle = "";
    [ObservableProperty] private string _more = "";
    [ObservableProperty] private string _doneTitle = "";
    [ObservableProperty] private string _failTitle = "";
    [ObservableProperty] private string _failText = "";

    /// <summary>The ring is on screen, so it plays the end before the drawer reports it.</summary>
    public bool IsWatched { get; set; }

    /// <summary>All files arrived; the text says how many.</summary>
    public event Action<string>? Finished;

    public static string GlyphFor(FileKind kind) => kind switch
    {
        FileKind.Image => "\uEB9F",
        FileKind.Video => "\uE714",
        FileKind.Audio => "\uE8D6",
        FileKind.Archive => "\uF012",
        _ => "\uE8A5",
    };

    /// <summary>While files are on their way the list cannot change.</summary>
    public bool CanDrop => Phase != DrawerPhase.Sending && !_starting;

    public void Drop(IEnumerable<string> paths)
    {
        IsOver = false;
        if (!CanDrop) return;
        if (Phase != DrawerPhase.Files) Leave();
        var result = _list.Add(paths);
        if (result.Folders > 0) Say("Klasörler gönderilemez, zip yapıp ekleyin");
        else if (result.Unreadable > 0) Say("Bazı dosyalar okunamadı");
    }

    private void Say(string note)
    {
        Note = note;
        _noteTimer.Stop();
        _noteTimer.Start();
    }

    private void RefreshCards()
    {
        // Cards that stay keep their place on screen and their picture.
        for (var i = Cards.Count - 1; i >= 0; i--)
            if (!_list.Items.Contains(Cards[i].Item)) Cards.RemoveAt(i);
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (i < Cards.Count && Cards[i].Item == _list.Items[i]) continue;
            var card = new DrawerCard(_list.Items[i]);
            Cards.Insert(i, card);
            if (card.Item.Kind == FileKind.Image) _ = LoadThumbnailAsync(card);
        }
        IsEmpty = _list.Items.Count == 0;
        Summary = Describe(_list.Items);
    }

    private static string Describe(IReadOnlyList<DrawerItem> items) => $"{items.Count} dosya · {FileSizeText.Format(items.Sum(i => i.Size))}";

    private static async Task LoadThumbnailAsync(DrawerCard card)
    {
        try
        {
            card.Thumbnail = await Task.Run(() =>
            {
                var picture = new BitmapImage();
                picture.BeginInit();
                picture.CacheOption = BitmapCacheOption.OnLoad; // the file is not kept open
                picture.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                picture.DecodePixelWidth = 200;
                picture.UriSource = new Uri(card.Item.Path);
                picture.EndInit();
                picture.Freeze();
                return picture;
            });
        }
        catch (Exception) { /* no picture for this format: the icon stays */ }
    }

    [RelayCommand]
    private async Task Send()
    {
        if (_starting || IsEmpty || Phase is DrawerPhase.Code or DrawerPhase.Sending) return;
        if (_list.Refresh() is { Count: > 0 } gone)
        {
            Fail("Dosya bulunamadı", $"{string.Join(", ", gone)} yerinde değil. Çekmeceden çıkarıp yeniden deneyin.");
            return;
        }
        _starting = true;
        try
        {
            await CloseServerAsync(); // of a transfer that has just ended
            var (address, problem) = await Task.Run(_findAddress);
            if (address == null)
            {
                if (problem == LanAddress.Problem.PublicNetwork)
                    Fail("Bu ağ ortak olarak işaretli", "Kendi ağınızsa Windows Ayarları'nda ağ profilini Özel yapın.");
                else Fail("Ağ bağlantısı yok", "Bilgisayarı telefonunuzla aynı ağa bağlayın.");
                return;
            }
            _sending = _list.Items.ToArray();
            _server = new ShareServer(address, _sending, () => new PageLook(ThemeService.Current, ThemeService.Accent));
            _server.Failed += e => Log.Error("share", e);
            _server.Progress.Changed += () => _dispatcher.BeginInvoke(OnProgress);
        }
        catch (Exception e)
        {
            Log.Error("share.start", e);
            Fail("Paylaşım açılamadı", e is SocketException ? "Ağ bağlantınızı denetleyip yeniden deneyin." : "Yeniden deneyin.");
            return;
        }
        finally { _starting = false; }

        Code = Draw(_server.Url);
        CodeTitle = "Telefonunuzun kamerasını QR koda tutun";
        CodeHint = "Çıkan bağlantıya dokunun. Telefonunuz aynı Wi\u2011Fi'da olmalı.";
        _started = DateTime.UtcNow;
        _deadline = _started + CodeLife;
        _delivered = default;
        _ring = null;
        _ringOrder = [];
        Tick();
        Phase = DrawerPhase.Code;
        _tick.Start();
    }

    /// <summary>Dark squares only, one unit each; the white around them is the plate's.</summary>
    private static Geometry Draw(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        const int quiet = 4; // part of the library's matrix
        var size = data.ModuleMatrix.Count - 2 * quiet;
        var shape = new StreamGeometry();
        using (var g = shape.Open())
        {
            for (var y = 0; y < size; y++)
            {
                var row = data.ModuleMatrix[y + quiet];
                for (var x = 0; x < size; x++)
                {
                    if (!row[x + quiet]) continue;
                    var from = x;
                    while (x + 1 < size && row[x + 1 + quiet]) x++;
                    g.BeginFigure(new(from, y), true, true);
                    g.LineTo(new(x + 1, y), false, false);
                    g.LineTo(new(x + 1, y + 1), false, false);
                    g.LineTo(new(from, y + 1), false, false);
                }
            }
        }
        shape.Freeze();
        return shape;
    }

    private void OnProgress()
    {
        if (_server is not { } server) return;
        if (Phase == DrawerPhase.Code && server.Progress.HasStarted)
        {
            Rows.Clear();
            foreach (var item in _sending.Take(MaxRows)) Rows.Add(new DrawerRow(item.Name, GlyphFor(item.Kind)));
            More = _sending.Count > MaxRows ? $"ve {_sending.Count - MaxRows} dosya daha" : "";
            Phase = DrawerPhase.Sending;
        }
        Tick();
    }

    private void Tick()
    {
        if (_server is not { } server) return;
        var now = DateTime.UtcNow;
        var progress = server.Progress;
        if (progress.Active > 0) _deadline = now + CodeLife;
        if (Phase is DrawerPhase.Files or DrawerPhase.Code)
        {
            var left = _deadline - now;
            CodeInfo = $"{Describe(_sending)} · kalan süre {Math.Max(0, (int)left.TotalMinutes)}:{Math.Max(0, left.Seconds):00}";
            if (server.WasOpened)
            {
                CodeTitle = "Telefonunuzda dosyaları indirin";
                CodeHint = "Aktarım siz indirmeye başlayınca burada görünür.";
            }
            // By now the page would be open: most likely the firewall is in the way.
            else if (now - _started > TimeSpan.FromSeconds(30))
                CodeHint = "Sayfa açılmıyor mu? Aynı Wi\u2011Fi'da olun ve Windows Güvenlik Duvarı'nda Notchwick'e özel ağlar için izin verin.";
        }
        if (Phase == DrawerPhase.Sending)
        {
            SendingTitle = progress.AllDelivered || progress.Active > 0 ? "Telefonunuza aktarılıyor" : "Kalanları telefonunuzda indirin";
            var (_, files) = progress.Read();
            for (var i = 0; i < Rows.Count; i++)
                Rows[i].Status = files[i] >= 1 ? "Gitti" : files[i] > 0 ? $"%{(int)(files[i] * 100)}" : "Sırada";
            if (progress.AllDelivered)
            {
                if (_delivered == default) _delivered = now;
                // The ring plays its end first; if nobody is looking there is nothing to wait for.
                if (!IsWatched || now - _delivered > TimeSpan.FromSeconds(8)) Finish();
                return;
            }
        }
        if (now < _deadline || Phase is not (DrawerPhase.Code or DrawerPhase.Sending)) return;
        _ = CloseServerAsync();
        Fail("Süre doldu", "Dosyalar çekmecede duruyor. Yeni bir QR kod için yeniden deneyin.");
    }

    /// <summary>For the ring, on every frame.</summary>
    public RingInput? ReadRing()
    {
        if (_server is not { } server) return _ring;
        var order = server.Progress.Order();
        if (_ring == null || !order.SequenceEqual(_ringOrder))
        {
            _ringOrder = order;
            _ring = new RingInput(new RingLayout(order.Select(i => _sending[i].Size).ToArray()),
                order.Select(i => GlyphFor(_sending[i].Kind)).ToArray(), 0, false);
        }
        return _ring = _ring with { Done = server.Progress.Read().Total, Finished = server.Progress.AllDelivered };
    }

    /// <summary>Everything arrived and the ring has shown it.</summary>
    public void Finish()
    {
        if (Phase != DrawerPhase.Sending) return;
        DoneTitle = _sending.Count == 1 ? "Dosya gönderildi" : $"{_sending.Count} dosya gönderildi";
        _tick.Stop();
        Phase = DrawerPhase.Done;
        _cleared = _list.Clear();
        _ = CloseServerAsync(Goodbye);
        Finished?.Invoke(DoneTitle);
    }

    private void Fail(string title, string text)
    {
        _tick.Stop();
        FailTitle = title;
        FailText = text;
        Phase = DrawerPhase.Failed;
    }

    [RelayCommand]
    private void Cancel() => Leave();

    /// <summary>Back to the files; a share that is open ends.</summary>
    private void Leave()
    {
        _tick.Stop();
        if (Phase is DrawerPhase.Code or DrawerPhase.Sending) _ = CloseServerAsync();
        Phase = DrawerPhase.Files;
    }

    [RelayCommand]
    private void Undo()
    {
        _list.Restore(_cleared);
        _cleared = [];
        Leave();
    }

    [RelayCommand]
    private void Clear()
    {
        _list.Clear();
        Leave();
    }

    [RelayCommand]
    private void Remove(DrawerCard card)
    {
        _list.Remove(card.Item);
        if (Phase == DrawerPhase.Failed) Leave();
    }

    private async Task CloseServerAsync(TimeSpan delay = default)
    {
        if (_server is not { } server) return;
        if (delay > TimeSpan.Zero) await Task.Delay(delay);
        if (_server == server) _server = null;
        await server.DisposeAsync();
    }

    public void Dispose()
    {
        var server = _server;
        _server = null;
        // Off this thread: closing waits for the listener, which must not wait for us.
        if (server != null) Task.Run(async () => await server.DisposeAsync()).Wait(TimeSpan.FromSeconds(2));
    }
}
