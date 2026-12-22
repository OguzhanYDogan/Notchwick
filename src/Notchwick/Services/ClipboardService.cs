using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Notchwick.Core.Clipboard;

namespace Notchwick.Services;

/// <summary>Listens to clipboard changes and feeds <see cref="ClipboardHistory"/>; persists it with a 1 s debounce.</summary>
public sealed partial class ClipboardService : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private static readonly string[] ExcludeFormats =
        ["ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore"];

    private readonly ClipboardStore _store;
    private readonly HwndSource _listener;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private string? _selfWrittenText;
    private DateTime _selfWriteAt;

    public ClipboardHistory History { get; }
    public ClipboardStore Store => _store;

    public ClipboardService(ClipboardStore store, int limit)
    {
        _store = store;
        History = new ClipboardHistory(limit);
        History.Load(store.Load());
        History.ImageEvicted += store.DeleteImage;
        History.Changed += () => { _saveTimer.Stop(); _saveTimer.Start(); };
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveNow(); };

        // message-only window (HWND_MESSAGE = -3)
        _listener = new HwndSource(new HwndSourceParameters("NotchwickClipboard") { ParentWindow = -3, Width = 0, Height = 0 });
        _listener.AddHook(WndProc);
        if (!AddClipboardFormatListener(_listener.Handle))
            Log.Error("clipboard.listen", new InvalidOperationException("AddClipboardFormatListener failed: " + Marshal.GetLastWin32Error()));
    }

    public void SaveNow()
    {
        try { _store.Save(History.Items); } catch (Exception e) { Log.Error("clipboard.save", e); }
    }

    /// <summary>Puts an entry back on the clipboard.</summary>
    public bool CopyToClipboard(ClipItem item)
    {
        return Retry(() =>
        {
            if (item.Kind == ClipKind.Text && item.Text != null)
            {
                _selfWrittenText = item.Text;
                _selfWriteAt = DateTime.UtcNow;
                Clipboard.SetText(item.Text);
            }
            else if (item.ImageFile != null)
            {
                _selfWrittenText = null;
                _selfWriteAt = DateTime.UtcNow;
                Clipboard.SetImage(LoadBitmap(_store.ReadImage(item.ImageFile), 0));
            }
            return true;
        });
    }

    public static BitmapImage LoadBitmap(byte[] png, int decodeHeight)
    {
        using var stream = new MemoryStream(png);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        if (decodeHeight > 0) bmp.DecodePixelHeight = decodeHeight;
        bmp.StreamSource = stream;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            handled = true;
            try { Capture(); } catch (Exception e) { Log.Error("clipboard.capture", e); }
        }
        return 0;
    }

    private void Capture()
    {
        foreach (var f in ExcludeFormats)
            if (IsClipboardFormatAvailable(RegisterClipboardFormat(f))) return;

        var selfWrite = DateTime.UtcNow - _selfWriteAt < TimeSpan.FromMilliseconds(500);

        if (Retry(Clipboard.ContainsText))
        {
            var text = Retry(() => Clipboard.GetText());
            if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(text)) return;
            if (selfWrite && text == _selfWrittenText) return;
            History.Add(new ClipItem(Guid.NewGuid(), ClipKind.Text, text, null, DateTime.Now, false));
        }
        else if (Retry(Clipboard.ContainsImage))
        {
            if (selfWrite) return;
            var image = Retry(Clipboard.GetImage);
            if (image == null) return;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var ms = new MemoryStream();
            encoder.Save(ms);
            var name = _store.SaveImage(ms.ToArray());
            History.Add(new ClipItem(Guid.NewGuid(), ClipKind.Image, null, name, DateTime.Now, false));
        }
    }

    /// <summary>The clipboard is often briefly locked by the copying app: retry 5× at 50 ms, then give up.</summary>
    private static T? Retry<T>(Func<T> read)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { return read(); }
            catch (Exception e) when (e is ExternalException or COMException)
            {
                if (attempt >= 4) { Log.Error("clipboard.locked", e); return default; }
                Thread.Sleep(50);
            }
        }
    }

    public void Dispose()
    {
        RemoveClipboardFormatListener(_listener.Handle);
        _listener.Dispose();
        if (_saveTimer.IsEnabled) { _saveTimer.Stop(); SaveNow(); }
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AddClipboardFormatListener(nint hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RemoveClipboardFormatListener(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterClipboardFormat(string name);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsClipboardFormatAvailable(uint format);
}
