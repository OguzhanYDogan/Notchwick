using System.Windows.Threading;
using GlassNotch.Core.Audio;
using GlassNotch.Interop;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace GlassNotch.Services;

/// <summary>Active audio endpoints, default device switching, volume and mute for the default output and mic.</summary>
public sealed class AudioDeviceService : IMMNotificationClient, IDisposable
{
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly Dispatcher _ui = System.Windows.Application.Current.Dispatcher;
    private readonly DispatcherTimer _debounce;
    private MMDevice? _output, _input;

    public AudioDeviceList Devices { get; } = new();

    /// <summary>Raised on the UI thread after devices, defaults, volume or mute change.</summary>
    public event Action? Changed;

    public AudioDeviceService()
    {
        _debounce = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Normal, (_, _) =>
        {
            _debounce!.Stop();
            Refresh();
        }, _ui);
        _debounce.Stop();
        _enumerator.RegisterEndpointNotificationCallback(this);
        Refresh();
    }

    public bool HasOutput => _output != null;
    public bool HasInput => _input != null;

    public float OutputVolume
    {
        get => Safe(() => _output?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f);
        set => Safe(() => { if (_output != null) _output.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0f, 1f); });
    }

    public float InputVolume
    {
        get => Safe(() => _input?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f);
        set => Safe(() => { if (_input != null) _input.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0f, 1f); });
    }

    public bool OutputMuted
    {
        get => Safe(() => _output?.AudioEndpointVolume.Mute ?? false);
        set => Safe(() => { if (_output != null) _output.AudioEndpointVolume.Mute = value; });
    }

    public bool MicMuted
    {
        get => Safe(() => _input?.AudioEndpointVolume.Mute ?? false);
        set => Safe(() => { if (_input != null) _input.AudioEndpointVolume.Mute = value; });
    }

    public void ToggleMic() => MicMuted = !MicMuted;

    public void SetDefault(string id)
    {
        try { PolicyConfig.SetDefaultEndpoint(id); }
        catch (Exception e) { Log.Error("audio.setdefault", e); }
        Refresh();
    }

    /// <summary>Re-reads endpoints and defaults; devices that throw (e.g. just unplugged) are skipped.</summary>
    public void Refresh()
    {
        var all = new List<AudioDevice>();
        try
        {
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active))
            {
                try { all.Add(new AudioDevice(d.ID, d.FriendlyName, d.DataFlow == DataFlow.Capture, false)); }
                catch (Exception e) { Log.Error("audio.device", e); }
            }
        }
        catch (Exception e) { Log.Error("audio.enumerate", e); }

        Rebind(ref _output, DataFlow.Render);
        Rebind(ref _input, DataFlow.Capture);
        Devices.Replace(all, SafeId(_output), SafeId(_input));
        Changed?.Invoke();
    }

    private void Rebind(ref MMDevice? current, DataFlow flow)
    {
        MMDevice? next = null;
        try
        {
            if (_enumerator.HasDefaultAudioEndpoint(flow, Role.Multimedia))
                next = _enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
        }
        catch (Exception e) { Log.Error("audio.default", e); }

        if (current != null && next != null && SafeId(current) == SafeId(next)) { next.Dispose(); return; }
        if (current != null)
        {
            try { current.AudioEndpointVolume.OnVolumeNotification -= OnVolume; } catch { /* device gone */ }
            current.Dispose();
        }
        current = next;
        if (current != null)
        {
            try { current.AudioEndpointVolume.OnVolumeNotification += OnVolume; }
            catch (Exception e) { Log.Error("audio.volnotify", e); }
        }
    }

    private void OnVolume(AudioVolumeNotificationData data) => _ui.BeginInvoke(() => Changed?.Invoke());

    private static string? SafeId(MMDevice? d)
    {
        try { return d?.ID; } catch { return null; }
    }

    private static T Safe<T>(Func<T> f)
    {
        try { return f(); } catch (Exception e) { Log.Error("audio.volume", e); return default!; }
    }

    private static void Safe(Action f)
    {
        try { f(); } catch (Exception e) { Log.Error("audio.volume", e); }
    }

    private void Schedule() => _ui.BeginInvoke(() => { _debounce.Stop(); _debounce.Start(); });

    // IMMNotificationClient — called on a COM worker thread
    public void OnDeviceStateChanged(string deviceId, DeviceState newState) => Schedule();
    public void OnDeviceAdded(string pwstrDeviceId) => Schedule();
    public void OnDeviceRemoved(string deviceId) => Schedule();
    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) => Schedule();
    public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    public void Dispose()
    {
        try { _enumerator.UnregisterEndpointNotificationCallback(this); } catch { }
        _output?.Dispose();
        _input?.Dispose();
        _enumerator.Dispose();
    }
}
