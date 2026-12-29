using CommunityToolkit.Mvvm.ComponentModel;

namespace Notchwick.Notch;

public enum NotchTab { Media, Notifications, Calendar, Time, Clipboard, Drawer, Audio, System, Controls, Settings }

public partial class NotchViewModel : ObservableObject
{
    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private NotchTab _selectedTab = NotchTab.Media;

    /// <summary>What the collapsed pill shows: music, a call or nothing (see MiniMode).</summary>
    [ObservableProperty] private Notchwick.Core.Meetings.MiniContent _miniMode;

    /// <summary>Icon of the app in a call; null shows a call glyph.</summary>
    [ObservableProperty] private System.Windows.Media.ImageSource? _meetingIcon;

    /// <summary>Muted in the call; null when that cannot be read (only Teams tells), and then nothing shows.</summary>
    [ObservableProperty] private bool? _isMeetingMuted;

    [ObservableProperty] private System.Windows.Media.ImageSource? _miniCover;

    /// <summary>Set by the audio service; shows a red dot in the collapsed pill.</summary>
    [ObservableProperty] private bool _isMicMuted;
}
