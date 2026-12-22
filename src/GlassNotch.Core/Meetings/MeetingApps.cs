namespace GlassNotch.Core.Meetings;

/// <summary>
/// Apps whose open microphone means a call: Teams (new and classic), Zoom, Discord, Slack, and browsers
/// (Meet, Teams on the web...). A browser recording for another reason counts too; that is accepted.
/// </summary>
public static class MeetingApps
{
    private static readonly HashSet<string> Apps = new(StringComparer.OrdinalIgnoreCase)
    {
        "ms-teams", "teams", "zoom", "discord", "slack",
    };

    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "opera", "brave", "vivaldi",
    };

    public static bool IsMeetingApp(string processName)
    {
        var name = Normalize(processName);
        return Apps.Contains(name) || Browsers.Contains(name);
    }

    /// <summary>Teams, new or classic: the only app whose mute button can be read (see TeamsMicButton).</summary>
    public static bool IsTeams(string processName) => Normalize(processName).ToLowerInvariant() is "ms-teams" or "teams";

    public static bool IsBrowser(string processName) => Browsers.Contains(Normalize(processName));

    private static string Normalize(string name)
    {
        name = name.Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }
}
