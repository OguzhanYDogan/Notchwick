using System.IO;
using System.Windows.Media.Imaging;
using Notchwick.Core.Media;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Notchwick.Services;

/// <summary>Wraps the Windows media session manager (the same source as the volume flyout).</summary>
public sealed class MediaService
{
    private Manager? _manager;
    private Session? _session;
    private string _title = "", _artist = "";
    private BitmapImage? _cover;
    private TimeSpan _position, _duration, _start;
    private DateTimeOffset _positionStamp;
    private bool _playing;

    /// <summary>App id of the current session (e.g. "Spotify.exe"); used to find its volume mixer entry.</summary>
    public string? SourceAppId { get; private set; }

    /// <summary>Raised on the UI thread whenever the state or cover changes.</summary>
    public event Action<MediaState, BitmapImage?>? Changed;

    private readonly System.Windows.Threading.Dispatcher _ui = System.Windows.Application.Current.Dispatcher;

    public async Task StartAsync()
    {
        try
        {
            _manager = await Manager.RequestAsync();
            _manager.CurrentSessionChanged += (_, _) => _ = AttachAsync();
            await AttachAsync();
        }
        catch (Exception e) { Log.Error("media.start", e); }
    }

    /// <summary>Current state with the position extrapolated to now while playing.</summary>
    public MediaState Current
    {
        get
        {
            if (_session == null) return MediaState.Empty;
            var pos = _position;
            if (_playing && _positionStamp != default) pos += DateTimeOffset.Now - _positionStamp;
            if (_duration > TimeSpan.Zero && pos > _duration) pos = _duration;
            return new MediaState(true, _title, _artist, pos, _duration, _playing);
        }
    }

    public Task PlayPauseAsync() => Run(s => s.TryTogglePlayPauseAsync().AsTask());
    public Task NextAsync() => Run(s => s.TrySkipNextAsync().AsTask());
    public Task PreviousAsync() => Run(s => s.TrySkipPreviousAsync().AsTask());

    /// <summary>Whether the playing app lets us move its position (most players and browsers do).</summary>
    public bool CanSeek
    {
        get
        {
            try { return _session?.GetPlaybackInfo()?.Controls?.IsPlaybackPositionEnabled ?? false; }
            catch { return false; }
        }
    }

    /// <summary>
    /// Jumps to <paramref name="position"/>. The new position shows at once; if the app refuses, the real one is
    /// read back so the bar does not lie.
    /// </summary>
    public async Task SeekAsync(TimeSpan position)
    {
        var s = _session;
        if (s == null) return;
        _position = position;
        _positionStamp = DateTimeOffset.Now;
        try
        {
            if (!await s.TryChangePlaybackPositionAsync((_start + position).Ticks)) { ReadTimeline(s); Raise(); }
        }
        catch (Exception e) { Log.Error("media.seek", e); }
    }

    private async Task Run(Func<Session, Task<bool>> action)
    {
        var s = _session;
        if (s == null) return;
        try { await action(s); } catch (Exception e) { Log.Error("media.control", e); }
    }

    private readonly object _attachGate = new();

    private async Task AttachAsync()
    {
        try
        {
            Session? s;
            lock (_attachGate) // session events arrive on several threads, often in pairs
            {
                s = _manager?.GetCurrentSession();
                if (!ReferenceEquals(s, _session))
                {
                    if (_session is { } old)
                    {
                        old.MediaPropertiesChanged -= OnMediaProps;
                        old.PlaybackInfoChanged -= OnPlayback;
                        old.TimelinePropertiesChanged -= OnTimeline;
                    }
                    _session = s;
                    SourceAppId = SafeAppId(s);
                    if (s != null)
                    {
                        s.MediaPropertiesChanged += OnMediaProps;
                        s.PlaybackInfoChanged += OnPlayback;
                        s.TimelinePropertiesChanged += OnTimeline;
                    }
                }
            }
            if (s == null)
            {
                _title = _artist = ""; _cover = null; _playing = false;
                _position = _duration = TimeSpan.Zero;
                Raise();
                return;
            }
            ReadPlayback(s);
            ReadTimeline(s);
            await ReadMediaPropsAsync(s);
        }
        catch (Exception e) { Log.Error("media.attach", e); }
    }

    private void OnMediaProps(Session s, MediaPropertiesChangedEventArgs a) => _ = ReadMediaPropsAsync(s);
    private void OnPlayback(Session s, PlaybackInfoChangedEventArgs a) { ReadPlayback(s); Raise(); }
    private void OnTimeline(Session s, TimelinePropertiesChangedEventArgs a) { ReadTimeline(s); Raise(); }

    private void ReadPlayback(Session s)
    {
        try
        {
            var wasPlaying = _playing;
            _playing = s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            if (wasPlaying && !_playing && _positionStamp != default)
            {
                // freeze the extrapolated position at the moment of pausing
                _position += DateTimeOffset.Now - _positionStamp;
                _positionStamp = DateTimeOffset.Now;
            }
        }
        catch (Exception e) { Log.Error("media.playback", e); }
    }

    private void ReadTimeline(Session s)
    {
        try
        {
            var t = s.GetTimelineProperties();
            _duration = t.EndTime - t.StartTime;
            _start = t.StartTime;
            _position = t.Position - t.StartTime;
            _positionStamp = t.LastUpdatedTime == default ? DateTimeOffset.Now : t.LastUpdatedTime;
        }
        catch (Exception e) { Log.Error("media.timeline", e); }
    }

    private async Task ReadMediaPropsAsync(Session s)
    {
        try
        {
            var p = await s.TryGetMediaPropertiesAsync();
            _title = p?.Title ?? "";
            _artist = p?.Artist ?? "";
            _cover = null;
            if (p?.Thumbnail != null)
            {
                using var ras = await p.Thumbnail.OpenReadAsync();
                using var stream = ras.AsStreamForRead();
                var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                ms.Position = 0;
                _cover = await _ui.InvokeAsync(() =>
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 240;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                });
            }
        }
        catch (Exception e) { Log.Error("media.props", e); }
        Raise();
    }

    private static string? SafeAppId(Session? s)
    {
        try { return s?.SourceAppUserModelId; } catch { return null; }
    }

    private void Raise()
    {
        var state = Current;
        var cover = _cover;
        _ui.BeginInvoke(() => Changed?.Invoke(state, cover));
    }
}
