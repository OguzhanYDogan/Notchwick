using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Notchwick.Core.Notifications;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Notchwick.Services;

public record NotificationInfo(uint Id, string App, string Title, string Body, BitmapImage? Icon, DateTimeOffset Created);

/// <summary>
/// Watches Windows toast notifications (the Action Center). The NotificationChanged event needs package
/// identity, which Notchwick doesn't have, so the list is polled once a second and diffed. It feeds both the
/// notch's banner (<see cref="Arrived"/>) and the Notifications tab (<see cref="Current"/>), which mirrors the
/// Action Center.
/// </summary>
public sealed class NotificationService
{
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly NotificationTracker _tracker = new();
    // Every toast in the Action Center by id; null for those without text, which are known but not listed.
    private readonly Dictionary<uint, NotificationInfo?> _known = new();
    private readonly Dictionary<string, BitmapImage?> _logos = new(); // per app, loaded once
    private UserNotificationListener? _listener;
    private bool _busy, _clearing;

    /// <summary>Raised on the UI thread for each newly arrived toast, oldest first.</summary>
    public event Action<NotificationInfo>? Arrived;

    /// <summary>Raised on the UI thread whenever <see cref="Current"/> changes.</summary>
    public event Action? ListChanged;

    /// <summary>What the Action Center holds now, newest first.</summary>
    public IReadOnlyList<NotificationInfo> Current { get; private set; } = [];

    public void Start()
    {
        try
        {
            _listener = UserNotificationListener.Current;
            var access = _listener.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed)
            {
                Log.Error($"notifications.access {access}, not watching", null);
                _listener = null;
                return;
            }
        }
        catch (Exception e) { Log.Error("notifications.start", e); _listener = null; return; }
        _poll.Tick += async (_, _) => await PollAsync();
        _poll.Start();
    }

    /// <summary>Removes one toast from the Action Center (and so from the list).</summary>
    public void Remove(uint id)
    {
        try { _listener?.RemoveNotification(id); }
        catch (Exception e) { Log.Error("notifications.remove", e); return; }
        if (_known.Remove(id)) Publish();
    }

    /// <summary>
    /// Clears the whole Action Center, one toast at a time: ClearNotifications can fail as a whole with
    /// "element not found" (0x80070490) and remove nothing. Each removal takes about 50 ms, so they run off the UI
    /// thread; one that fails is listed again by the next poll.
    /// </summary>
    public async Task ClearAllAsync()
    {
        if (_clearing || _listener is not { } listener) return;
        _clearing = true;
        try
        {
            var ids = _known.Keys.ToList();
            _known.Clear();
            Publish();
            await Task.Run(() =>
            {
                foreach (var id in ids)
                {
                    try { listener.RemoveNotification(id); }
                    catch (Exception e) { Log.Error("notifications.clear", e); }
                }
            });
        }
        finally { _clearing = false; }
    }

    private async Task PollAsync()
    {
        if (_busy || _clearing || _listener == null) return;
        _busy = true;
        try
        {
            var list = await _listener.GetNotificationsAsync(NotificationKinds.Toast);
            if (_clearing) return; // cleared while reading: this list is out of date
            var (added, removed) = NotificationSync.Diff(_known.Keys, list.Select(n => n.Id));
            var fresh = _tracker.Update(list.Select(n => n.Id)).ToHashSet();
            if (added.Count == 0 && removed.Count == 0) return;

            foreach (var id in removed) _known.Remove(id);
            var addedSet = added.ToHashSet();
            var arrived = new List<NotificationInfo>();
            foreach (var n in list.Where(n => addedSet.Contains(n.Id)).OrderBy(n => n.CreationTime))
            {
                var info = await ReadAsync(n);
                _known[n.Id] = info;
                if (info != null && fresh.Contains(n.Id)) arrived.Add(info);
            }
            Publish();
            foreach (var info in arrived) Arrived?.Invoke(info);
        }
        catch (Exception e) { Log.Error("notifications.poll", e); }
        finally { _busy = false; }
    }

    private void Publish()
    {
        Current = _known.Values.OfType<NotificationInfo>().OrderByDescending(n => n.Created).ToList();
        ListChanged?.Invoke();
    }

    private async Task<NotificationInfo?> ReadAsync(UserNotification n)
    {
        try
        {
            var binding = n.Notification?.Visual?.GetBinding(KnownNotificationBindings.ToastGeneric);
            var lines = binding?.GetTextElements().Select(t => t.Text) ?? [];
            var (title, body) = NotificationText.Split(lines);
            var app = n.AppInfo?.DisplayInfo?.DisplayName ?? "";
            if (title.Length == 0 && app.Length == 0) return null;
            return new NotificationInfo(n.Id, app, title.Length > 0 ? title : app, body, await LogoAsync(n), n.CreationTime);
        }
        catch (Exception e) { Log.Error("notifications.read", e); return null; }
    }

    private async Task<BitmapImage?> LogoAsync(UserNotification n)
    {
        var appId = n.AppInfo?.Id ?? "";
        if (_logos.TryGetValue(appId, out var cached)) return cached;
        BitmapImage? bmp = null;
        try
        {
            var logo = n.AppInfo?.DisplayInfo?.GetLogo(new global::Windows.Foundation.Size(64, 64));
            if (logo != null)
            {
                using var ras = await logo.OpenReadAsync();
                using var stream = ras.AsStreamForRead();
                var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                ms.Position = 0;
                bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 64;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
            }
        }
        catch { bmp = null; }
        return _logos[appId] = bmp;
    }
}
