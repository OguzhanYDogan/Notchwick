using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassNotch.Core.Notifications;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace GlassNotch.Services;

public record NotificationInfo(string App, string Title, string Body, BitmapImage? Icon);

/// <summary>
/// Watches Windows toast notifications (the Action Center). The NotificationChanged event needs package
/// identity, which GlassNotch doesn't have, so the list is polled once a second and diffed.
/// </summary>
public sealed class NotificationService
{
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly NotificationTracker _tracker = new();
    private UserNotificationListener? _listener;
    private bool _busy;

    /// <summary>Raised on the UI thread for each newly arrived toast, oldest first.</summary>
    public event Action<NotificationInfo>? Arrived;

    public void Start()
    {
        try
        {
            _listener = UserNotificationListener.Current;
            var access = _listener.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed)
            {
                Log.Error($"notifications.access {access}, not watching", null);
                return;
            }
        }
        catch (Exception e) { Log.Error("notifications.start", e); return; }
        _poll.Tick += async (_, _) => await PollAsync();
        _poll.Start();
    }

    private async Task PollAsync()
    {
        if (_busy || _listener == null) return;
        _busy = true;
        try
        {
            var list = await _listener.GetNotificationsAsync(NotificationKinds.Toast);
            var fresh = _tracker.Update(list.Select(n => n.Id)).ToHashSet();
            if (fresh.Count == 0) return;
            foreach (var n in list.Where(n => fresh.Contains(n.Id)).OrderBy(n => n.CreationTime))
            {
                var info = await ReadAsync(n);
                if (info != null) Arrived?.Invoke(info);
            }
        }
        catch (Exception e) { Log.Error("notifications.poll", e); }
        finally { _busy = false; }
    }

    private static async Task<NotificationInfo?> ReadAsync(UserNotification n)
    {
        try
        {
            var binding = n.Notification?.Visual?.GetBinding(KnownNotificationBindings.ToastGeneric);
            var lines = binding?.GetTextElements().Select(t => t.Text) ?? [];
            var (title, body) = NotificationText.Split(lines);
            var app = n.AppInfo?.DisplayInfo?.DisplayName ?? "";
            if (title.Length == 0 && app.Length == 0) return null;
            return new NotificationInfo(app, title.Length > 0 ? title : app, body, await LogoAsync(n));
        }
        catch (Exception e) { Log.Error("notifications.read", e); return null; }
    }

    private static async Task<BitmapImage?> LogoAsync(UserNotification n)
    {
        try
        {
            var logo = n.AppInfo?.DisplayInfo?.GetLogo(new global::Windows.Foundation.Size(64, 64));
            if (logo == null) return null;
            using var ras = await logo.OpenReadAsync();
            using var stream = ras.AsStreamForRead();
            var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            ms.Position = 0;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 64;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }
}
