namespace GlassNotch.Core.Meetings;

public enum MiniContent { None, Media, Meeting }

/// <summary>
/// What the collapsed notch shows: a call before music, and neither while its own window is in front (you
/// are already looking at it).
/// </summary>
public static class MiniMode
{
    public static MiniContent Resolve(bool inMeeting, bool meetingOnScreen, bool playing, bool mediaOnScreen)
    {
        if (inMeeting && !meetingOnScreen) return MiniContent.Meeting;
        if (playing && !mediaOnScreen) return MiniContent.Media;
        return MiniContent.None;
    }
}
