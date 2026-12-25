using System.Collections.Concurrent;
using System.Windows.Threading;
using Notchwick.Core.Audio;
using Notchwick.Interop;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Notchwick.Services;

/// <summary>
/// Active audio endpoints, default device switching, volume and mute for the default output and mic.
/// Windows can take hundreds of milliseconds to answer about its devices, so every call to it runs on one worker
/// thread. The properties are the last known state: a change made here shows at once and is applied behind it.
/// </summary>
public sealed class AudioDeviceService : IMMNotificationClient, IDisposable
{
    /// <summary>What Windows says. Change: the last change made here that it already includes.</summary>
    private sealed record State(long Change, Listing? Listing, string? OutputId, string? InputId,
        float OutputVolume, float InputVolume, bool OutputMuted, bool MicMuted);

    /// <summary>All devices, and the level each one has, so a newly chosen one can show its own at once.</summary>
    private sealed record Listing(List<AudioDevice> Devices, Dictionary<string, (float Volume, bool Muted)> Levels);

    private readonly Dispatcher _ui = System.Windows.Application.Current.Dispatcher;
    private readonly DispatcherTimer _debounce;

    // Only used on the worker
    private readonly BlockingCollection<Action> _work = [];
    private readonly Thread _worker;
    private MMDeviceEnumerator _enumerator = null!;
    private MMDevice? _output, _input;
    private long _applied;
    private int _readQueued;

    // Only used on the UI thread
    private State _state = new(0, null, null, null, 0, 0, false, false);
    private long _change;
    private Dictionary<string, (float Volume, bool Muted)> _levels = [];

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

        _worker = new Thread(() => { foreach (var action in _work.GetConsumingEnumerable()) Run(action); })
        {
            IsBackground = true, Name = "Audio devices",
        };
        _worker.SetApartmentState(ApartmentState.MTA);
        _worker.Start();

        // The first state is waited for: the tabs start with it. Without audio services this throws, as the caller expects.
        var first = new TaskCompletionSource<State>();
        _work.Add(() =>
        {
            try
            {
                _enumerator = new MMDeviceEnumerator();
                _enumerator.RegisterEndpointNotificationCallback(this);
                first.SetResult(ReadAll());
            }
            catch (Exception e) { first.SetException(e); }
        });
        try { Show(first.Task.GetAwaiter().GetResult()); }
        catch { _work.CompleteAdding(); throw; }
    }

    public bool HasOutput => _state.OutputId != null;
    public bool HasInput => _state.InputId != null;

    public float OutputVolume
    {
        get => _state.OutputVolume;
        set
        {
            var level = Math.Clamp(value, 0f, 1f);
            _state = _state with { OutputVolume = level };
            Change(() => { if (_output != null) _output.AudioEndpointVolume.MasterVolumeLevelScalar = level; });
        }
    }

    public float InputVolume
    {
        get => _state.InputVolume;
        set
        {
            var level = Math.Clamp(value, 0f, 1f);
            _state = _state with { InputVolume = level };
            Change(() => { if (_input != null) _input.AudioEndpointVolume.MasterVolumeLevelScalar = level; });
        }
    }

    public bool OutputMuted
    {
        get => _state.OutputMuted;
        set
        {
            _state = _state with { OutputMuted = value };
            Change(() => { if (_output != null) _output.AudioEndpointVolume.Mute = value; });
        }
    }

    public bool MicMuted
    {
        get => _state.MicMuted;
        set
        {
            _state = _state with { MicMuted = value };
            Change(() => { if (_input != null) _input.AudioEndpointVolume.Mute = value; });
        }
    }

    public void ToggleMic() => MicMuted = !MicMuted;

    /// <summary>Shows the device as chosen, with its own level, at once; if Windows refuses, the state read afterwards takes it back.</summary>
    public void SetDefault(string id)
    {
        KeepLevels();
        Devices.Choose(id);
        var known = _levels.TryGetValue(id, out var level);
        if (Devices.Outputs.Any(d => d.Id == id))
            _state = known ? _state with { OutputId = id, OutputVolume = level.Volume, OutputMuted = level.Muted } : _state with { OutputId = id };
        else if (Devices.Inputs.Any(d => d.Id == id))
            _state = known ? _state with { InputId = id, InputVolume = level.Volume, MicMuted = level.Muted } : _state with { InputId = id };
        Changed?.Invoke();
        Change(() => PolicyConfig.SetDefaultEndpoint(id), rebind: true);
    }

    /// <summary>The levels of the current devices may have changed since the devices were listed.</summary>
    private void KeepLevels()
    {
        if (_state.OutputId is { } output) _levels[output] = (_state.OutputVolume, _state.OutputMuted);
        if (_state.InputId is { } input) _levels[input] = (_state.InputVolume, _state.MicMuted);
    }

    /// <summary>Re-reads endpoints and defaults.</summary>
    public void Refresh() => Enqueue(() => Publish(ReadAll()));

    // ---- worker ----

    /// <summary>Applies a change, then reads what became of it. States read before it are outdated and not shown.</summary>
    private void Change(Action apply, bool rebind = false)
    {
        var number = ++_change;
        Enqueue(() =>
        {
            Run(apply);
            _applied = number;
            if (!rebind) { QueueRead(); return; }
            // The new defaults first: listing every device takes far longer.
            RebindAll();
            Publish(Read(null));
            Publish(ReadAll());
        });
    }

    private void Enqueue(Action action)
    {
        try { _work.Add(action); }
        catch (InvalidOperationException) { /* shutting down */ }
    }

    /// <summary>Volume and mute only; several requests in a row (dragging) are answered once.</summary>
    private void QueueRead()
    {
        if (Interlocked.Exchange(ref _readQueued, 1) == 1) return;
        Enqueue(() =>
        {
            Interlocked.Exchange(ref _readQueued, 0);
            Publish(Read(null));
        });
    }

    private void Publish(State state) => _ui.BeginInvoke(() => Show(state));

    private void Show(State state)
    {
        if (state.Change < _change) return; // something was changed here since: its own answer is on the way
        _state = state;
        if (state.Listing is { } listing)
        {
            Devices.Replace(listing.Devices, state.OutputId, state.InputId);
            _levels = listing.Levels;
        }
        else
        {
            if (state.OutputId != null) Devices.Choose(state.OutputId);
            if (state.InputId != null) Devices.Choose(state.InputId);
        }
        Changed?.Invoke();
    }

    /// <summary>Devices that throw (e.g. just unplugged) are skipped.</summary>
    private State ReadAll()
    {
        var all = new List<AudioDevice>();
        var levels = new Dictionary<string, (float, bool)>();
        try
        {
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active))
            {
                try { all.Add(new AudioDevice(d.ID, d.FriendlyName, d.DataFlow == DataFlow.Capture, false, FormOf(d))); }
                catch (Exception e) { Log.Error("audio.device", e); continue; }
                try { levels[d.ID] = (d.AudioEndpointVolume.MasterVolumeLevelScalar, d.AudioEndpointVolume.Mute); }
                catch (Exception e) { Log.Error("audio.level", e); }
                finally { d.Dispose(); }
            }
        }
        catch (Exception e) { Log.Error("audio.enumerate", e); }

        RebindAll();
        return Read(new Listing(all, levels));
    }

    private void RebindAll()
    {
        Rebind(ref _output, DataFlow.Render);
        Rebind(ref _input, DataFlow.Capture);
    }

    private State Read(Listing? listing) => new(_applied, listing, SafeId(_output), SafeId(_input),
        Safe(() => _output?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f),
        Safe(() => _input?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f),
        Safe(() => _output?.AudioEndpointVolume.Mute ?? false),
        Safe(() => _input?.AudioEndpointVolume.Mute ?? false));

    private static DeviceForm FormOf(MMDevice d)
    {
        uint? form = null;
        try
        {
            if (d.Properties.Contains(PropertyKeys.PKEY_AudioEndpoint_FormFactor))
                form = Convert.ToUInt32(d.Properties[PropertyKeys.PKEY_AudioEndpoint_FormFactor].Value);
        }
        catch (Exception e) { Log.Error("audio.form", e); }
        return AudioDevice.FormOf(form, d.DataFlow == DataFlow.Capture, d.FriendlyName);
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

    private static string? SafeId(MMDevice? d)
    {
        try { return d?.ID; } catch { return null; }
    }

    private static T Safe<T>(Func<T> f)
    {
        try { return f(); } catch (Exception e) { Log.Error("audio.volume", e); return default!; }
    }

    private static void Run(Action action)
    {
        try { action(); } catch (Exception e) { Log.Error("audio", e); }
    }

    // ---- notifications, called on a COM worker thread ----

    private void OnVolume(AudioVolumeNotificationData data) => QueueRead();
    private void Schedule() => _ui.BeginInvoke(() => { _debounce.Stop(); _debounce.Start(); });

    public void OnDeviceStateChanged(string deviceId, DeviceState newState) => Schedule();
    public void OnDeviceAdded(string pwstrDeviceId) => Schedule();
    public void OnDeviceRemoved(string deviceId) => Schedule();
    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) => Schedule();
    public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    public void Dispose()
    {
        _debounce.Stop();
        Enqueue(() =>
        {
            try { _enumerator.UnregisterEndpointNotificationCallback(this); } catch { }
            _output?.Dispose();
            _input?.Dispose();
            _enumerator.Dispose();
        });
        _work.CompleteAdding();
        _worker.Join(TimeSpan.FromSeconds(2)); // a volume change made just before is still applied
    }
}
