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
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };

    [ObservableProperty] private bool _hasSession;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _artist = "";
    [ObservableProperty] private ImageSource? _cover;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _positionText = "0:00";
    [ObservableProperty] private string _durationText = "0:00";
    [ObservableProperty] private bool _isPlaying;

    public MediaViewModel(MediaService media)
    {
        _media = media;
        _media.Changed += (state, cover) => { Cover = cover; Apply(state); };
        _tick.Tick += (_, _) => Apply(_media.Current);
    }

    /// <summary>Only tick the position while the notch is open.</summary>
    public void SetActive(bool active)
    {
        if (active) { Apply(_media.Current); _tick.Start(); }
        else _tick.Stop();
    }

    private void Apply(MediaState s)
    {
        HasSession = s.HasSession;
        Title = s.HasSession ? (string.IsNullOrWhiteSpace(s.Title) ? "Bilinmeyen parça" : s.Title) : "Şu an bir şey çalmıyor";
        Artist = s.Artist;
        IsPlaying = s.IsPlaying;
        Progress = MediaProgress.Fraction(s);
        PositionText = MediaProgress.Format(s.Position);
        DurationText = MediaProgress.Format(s.Duration);
    }

    [RelayCommand] private Task PlayPause() => _media.PlayPauseAsync();
    [RelayCommand] private Task Next() => _media.NextAsync();
    [RelayCommand] private Task Previous() => _media.PreviousAsync();
}
