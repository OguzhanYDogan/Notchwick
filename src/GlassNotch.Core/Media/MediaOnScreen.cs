namespace GlassNotch.Core.Media;

/// <summary>
/// Whether the app playing media is the one in front, so the notch's playing indicator would only repeat what
/// is already on screen. A browser plays in one tab of many: there it counts only when the window title (the
/// active tab) contains the media title.
/// </summary>
public static class MediaOnScreen
{
    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "opera", "brave", "vivaldi",
    };

    public static bool IsShowing(string? sourceAppId, string foregroundProcess, string foregroundTitle, string mediaTitle)
    {
        if (string.IsNullOrWhiteSpace(sourceAppId) || !AppIdMatch.Matches(sourceAppId, foregroundProcess)) return false;
        if (!Browsers.Contains(foregroundProcess)) return true;
        // No title to compare with: the app alone decides.
        return string.IsNullOrWhiteSpace(mediaTitle)
            // Ordinal: under tr-TR rules "I" lowers to "ı", so "LO-FI" would not match "lo-fi".
            || foregroundTitle.Contains(mediaTitle.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
