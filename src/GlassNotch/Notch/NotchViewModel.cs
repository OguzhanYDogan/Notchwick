using CommunityToolkit.Mvvm.ComponentModel;

namespace GlassNotch.Notch;

public enum NotchTab { Media, Notifications, Calendar, Clipboard, Audio, System, Controls, Settings }

public partial class NotchViewModel : ObservableObject
{
    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private NotchTab _selectedTab = NotchTab.Media;

    /// <summary>Set by the media service; drives the mini indicator in the collapsed pill.</summary>
    [ObservableProperty] private bool _isPlaying;

    [ObservableProperty] private System.Windows.Media.ImageSource? _miniCover;

    /// <summary>Set by the audio service; shows a red dot in the collapsed pill.</summary>
    [ObservableProperty] private bool _isMicMuted;
}
