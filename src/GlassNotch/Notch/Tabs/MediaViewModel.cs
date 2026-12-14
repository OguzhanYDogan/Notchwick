using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlassNotch.Core.Media;
using GlassNotch.Services;

namespace GlassNotch.Notch.Tabs;

public partial class MediaViewModel : ObservableObject
{
    private readonly MediaService _media;
    private readonly AppVolumeService _appVolumeSvc;
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _active, _readingVolume, _seeking;

    [ObservableProperty] private bool _hasSession;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _artist = "";
    [ObservableProperty] private ImageSource? _cover;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _positionText = "0:00";
    [ObservableProperty] private string _durationText = "0:00";
    [ObservableProperty] private bool _isPlaying;
    /// <summary>The playing app lets the progress bar be dragged to another point in the track.</summary>
    [ObservableProperty] private bool _canSeek;

    /// <summary>Volume (0–100) of the app that is playing, as in the Windows volume mixer.</summary>
    [ObservableProperty] private double _appVolume;
    /// <summary>False when the playing app has no audio session we can match (volume row hidden).</summary>
    [ObservableProperty] private bool _hasAppVolume;
    /// <summary>The playing app is muted in the volume mixer (its level is kept).</summary>
    [ObservableProperty] private bool _appMuted;

    public MediaViewModel(MediaService media, AppVolumeService appVolume)
    {
        _media = media;
        _appVolumeSvc = appVolume;
        _media.Changed += (state, cover) => { Cover = cover; Apply(state); if (_active) ReadAppVolume(); };
        _tick.Tick += (_, _) => Apply(_media.Current);
    }

    /// <summary>Only tick the position (and read the app volume) while the notch is open.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        if (active) { Apply(_media.Current); ReadAppVolume(); _tick.Start(); }
        else _tick.Stop();
    }

    private void Apply(MediaState s)
    {
        HasSession = s.HasSession;
        Title = s.HasSession ? (string.IsNullOrWhiteSpace(s.Title) ? "Bilinmeyen parça" : s.Title) : "Şu an bir şey çalmıyor";
        Artist = s.Artist;
        IsPlaying = s.IsPlaying;
        CanSeek = s.HasSession && _media.CanSeek;
        if (_seeking) { DurationText = MediaProgress.Format(s.Duration); return; } // the bar is under the finger
        Progress = MediaProgress.Fraction(s);
        PositionText = MediaProgress.Format(s.Position);
        DurationText = MediaProgress.Format(s.Duration);
    }

    public bool IsSeeking => _seeking;

    /// <summary>Dragging the progress bar: the bar and the time follow the pointer; nothing is sent yet.</summary>
    public void PreviewSeek(double fraction)
    {
        _seeking = true;
        Progress = Math.Clamp(fraction, 0, 1);
        PositionText = MediaProgress.Format(MediaProgress.PositionAt(fraction, _media.Current.Duration));
    }

    /// <summary>Released: jump the track there (one request, not one per pixel of the drag).</summary>
    public async Task CommitSeek(double fraction)
    {
        _seeking = false;
        await _media.SeekAsync(MediaProgress.PositionAt(fraction, _media.Current.Duration));
        Apply(_media.Current);
    }

    private void ReadAppVolume()
    {
        var v = _media.Current.HasSession ? _appVolumeSvc.Get(_media.SourceAppId) : null;
        HasAppVolume = v != null;
        if (v == null) return;
        _readingVolume = true;
        AppVolume = Math.Round(v.Value * 100);
        AppMuted = _appVolumeSvc.GetMute(_media.SourceAppId) ?? false;
        _readingVolume = false;
    }

    /// <summary>Speaker icon with one, two or three waves depending on the level.</summary>
    public string AppVolumeGlyph => VolumeGlyph.For(AppVolume, AppMuted);

    partial void OnAppMutedChanged(bool value) => OnPropertyChanged(nameof(AppVolumeGlyph));

    /// <summary>The speaker button: silences the app for a moment without moving its volume.</summary>
    [RelayCommand]
    private void ToggleAppMute()
    {
        AppMuted = !AppMuted;
        _appVolumeSvc.SetMute(_media.SourceAppId, AppMuted);
    }

    partial void OnAppVolumeChanged(double value)
    {
        OnPropertyChanged(nameof(AppVolumeGlyph));
        if (_readingVolume) return;
        _appVolumeSvc.Set(_media.SourceAppId, (float)(value / 100));
        // Moving the level means you want to hear it again.
        if (AppMuted) ToggleAppMute();
    }

    [RelayCommand] private Task PlayPause() => _media.PlayPauseAsync();
    [RelayCommand] private Task Next() => _media.NextAsync();
    [RelayCommand] private Task Previous() => _media.PreviousAsync();
}
