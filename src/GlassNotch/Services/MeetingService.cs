using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassNotch.Core.Meetings;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace GlassNotch.Services;

/// <param name="StartedUtc">When the app opened the microphone, not the meeting's official start.</param>
public sealed record MeetingInfo(string ProcessName, uint ProcessId, DateTime StartedUtc, ImageSource? Icon);

/// <summary>
/// Notices a call: a meeting app (see <see cref="MeetingApps"/>) with an active microphone session on any input
/// device. Windows reports sessions opening, closing and changing state, and devices coming and going, so
/// nothing polls. While a call is on, <see cref="ReadLevels"/> gives your level (the app's microphone session)
/// and theirs (the app's playback sessions).
/// </summary>
public sealed class MeetingService : IMMNotificationClient, IDisposable
{
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly Dispatcher _ui = Application.Current.Dispatcher;
    private readonly DispatcherTimer _debounce;
    private readonly List<MMDevice> _devices = new();
    private readonly List<(AudioSessionControl Session, SessionWatcher Watcher)> _watched = new();
    private AudioSessionControl? _mic;
    private readonly List<AudioSessionControl> _playback = new();
    private readonly MeetingStore _store = new(Log.Folder);
    private readonly DispatcherTimer _heartbeat;
    private DateTime _processStartUtc;

    /// <summary>The call going on now, or null. Read on the UI thread.</summary>
    public MeetingInfo? Current { get; private set; }

    /// <summary>A call started, ended or moved to another app. Raised on the UI thread.</summary>
    public event Action? Changed;

    public MeetingService()
    {
        _debounce = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Normal, (_, _) =>
        {
            _debounce!.Stop();
            Rescan();
        }, _ui);
        _debounce.Stop();
        // While a call is on, note every 30 s that it still is, so a restart can tell it is the same call.
        _heartbeat = new DispatcherTimer(TimeSpan.FromSeconds(30), DispatcherPriority.Background, (_, _) => Remember(), _ui);
        _heartbeat.Stop();
        _enumerator.RegisterEndpointNotificationCallback(this);
        Rescan();
    }

    /// <summary>Peak levels (0–1) of your microphone and of what the call plays; (0, 0) when there is no call.</summary>
    public (double Mine, double Theirs) ReadLevels()
    {
        if (Current == null) return (0, 0);
        double mine = 0, theirs = 0;
        try { mine = _mic?.AudioMeterInformation.MasterPeakValue ?? 0; } catch { /* session gone: next rescan drops it */ }
        foreach (var s in _playback)
        {
            try { theirs = Math.Max(theirs, s.AudioMeterInformation.MasterPeakValue); } catch { /* gone */ }
        }
        return (mine, theirs);
    }

    /// <summary>Called from Windows' threads: coalesce bursts and rescan on the UI thread.</summary>
    private void Schedule() => _ui.BeginInvoke(() => { _debounce.Stop(); _debounce.Start(); });

    private void Rescan()
    {
        Release();
        var calls = new List<(AudioSessionControl Session, uint Pid, string Name)>();
        try
        {
            foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active))
            {
                _devices.Add(device);
                try
                {
                    var manager = device.AudioSessionManager;
                    // New sessions on any device: a call opening its mic, or its playback starting.
                    manager.OnSessionCreated += OnSessionCreated;
                    if (device.DataFlow != DataFlow.Capture) continue;
                    manager.RefreshSessions();
                    var sessions = manager.Sessions;
                    for (var i = 0; i < sessions.Count; i++)
                    {
                        var s = sessions[i];
                        var pid = s.GetProcessID;
                        var name = ProcessName(pid);
                        if (!MeetingApps.IsMeetingApp(name)) continue;
                        var watcher = new SessionWatcher(Schedule);
                        s.RegisterEventClient(watcher);
                        _watched.Add((s, watcher));
                        if (s.State == AudioSessionState.AudioSessionStateActive) calls.Add((s, pid, name));
                    }
                }
                catch (Exception e) { Log.Error("meeting.device", e); }
            }
        }
        catch (Exception e) { Log.Error("meeting.scan", e); }

        // Two calls at once: keep showing the one that started first.
        var pick = calls.FirstOrDefault(c => c.Pid == Current?.ProcessId);
        if (pick.Session == null && calls.Count > 0) pick = calls[0];

        var before = Current;
        if (pick.Session == null) Current = null;
        else
        {
            _mic = pick.Session;
            FindPlayback(pick.Pid);
            if (before?.ProcessId != pick.Pid)
            {
                // Counted from when you joined; a restart of GlassNotch mid-call picks up the saved start.
                _processStartUtc = ProcessStartUtc(pick.Pid);
                var started = MeetingResume.StartOf(_store.Load(), pick.Pid, _processStartUtc, DateTime.UtcNow);
                Current = new MeetingInfo(pick.Name, pick.Pid, started, IconOf(pick.Pid));
            }
        }
        if (before?.ProcessId == Current?.ProcessId) return;
        if (Current == null) { _heartbeat.Stop(); _store.Clear(); }
        else { Remember(); _heartbeat.Start(); }
        Changed?.Invoke();
    }

    /// <summary>Saves the call going on, marked as seen now.</summary>
    private void Remember()
    {
        if (Current is not { } call) return;
        try { _store.Save(new SavedMeeting(call.ProcessId, _processStartUtc, call.StartedUtc, DateTime.UtcNow)); }
        catch (Exception e) { Log.Error("meeting.save", e); }
    }

    private static DateTime ProcessStartUtc(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); return p.StartTime.ToUniversalTime(); }
        catch { return DateTime.MinValue; }
    }

    private void FindPlayback(uint pid)
    {
        foreach (var device in _devices.Where(d => d.DataFlow == DataFlow.Render))
        {
            try
            {
                var manager = device.AudioSessionManager;
                manager.RefreshSessions();
                var sessions = manager.Sessions;
                for (var i = 0; i < sessions.Count; i++)
                    if (sessions[i].GetProcessID == pid) _playback.Add(sessions[i]);
            }
            catch (Exception e) { Log.Error("meeting.playback", e); }
        }
    }

    private void OnSessionCreated(object sender, IAudioSessionControl session) => Schedule();

    private void Release()
    {
        foreach (var (session, watcher) in _watched)
        {
            try { session.UnRegisterEventClient(watcher); } catch { /* gone */ }
        }
        _watched.Clear();
        _playback.Clear();
        _mic = null;
        foreach (var d in _devices)
        {
            try { d.AudioSessionManager.OnSessionCreated -= OnSessionCreated; } catch { /* gone */ }
            d.Dispose();
        }
        _devices.Clear();
    }

    private static string ProcessName(uint pid)
    {
        if (pid == 0) return "";
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return ""; }
    }

    /// <summary>The app's own icon; null when its file cannot be read (the notch then shows a call glyph).</summary>
    private static ImageSource? IconOf(uint pid)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            var path = p.MainModule?.FileName;
            if (path == null) return null;
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon == null) return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception e) { Log.Error("meeting.icon", e); return null; }
    }

    // IMMNotificationClient: called on a COM worker thread
    public void OnDeviceStateChanged(string deviceId, DeviceState newState) => Schedule();
    public void OnDeviceAdded(string pwstrDeviceId) => Schedule();
    public void OnDeviceRemoved(string deviceId) => Schedule();
    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) { }
    public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    public void Dispose()
    {
        _debounce.Stop();
        _heartbeat.Stop();
        Remember(); // closing mid-call: the next start picks it up
        try { _enumerator.UnregisterEndpointNotificationCallback(this); } catch { /* shutting down */ }
        Release();
        _enumerator.Dispose();
    }

    /// <summary>A meeting app's mic session started, stopped or closed: rescan.</summary>
    private sealed class SessionWatcher(Action changed) : IAudioSessionEventsHandler
    {
        public void OnStateChanged(AudioSessionState state) => changed();
        public void OnSessionDisconnected(AudioSessionDisconnectReason disconnectReason) => changed();
        public void OnVolumeChanged(float volume, bool isMuted) { }
        public void OnDisplayNameChanged(string displayName) { }
        public void OnIconPathChanged(string iconPath) { }
        public void OnChannelVolumeChanged(uint channelCount, nint newVolumes, uint channelIndex) { }
        public void OnGroupingParamChanged(ref Guid groupingId) { }
    }
}
