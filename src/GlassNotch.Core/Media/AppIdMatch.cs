namespace GlassNotch.Core.Media;

/// <summary>
/// Decides whether a media session's source app id (e.g. "Spotify.exe", "MSEdge",
/// "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify") belongs to an audio session's process name.
/// </summary>
public static class AppIdMatch
{
    private const int MinLength = 3;

    // App ids that share nothing with their process name.
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["308046B0AF4A39CB"] = "firefox",
    };

    public static bool Matches(string appId, string processName)
    {
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(processName)) return false;
        if (Aliases.TryGetValue(appId.Trim(), out var alias)) appId = alias;

        // Packaged apps: "Family!App" — the part after '!' is the app entry, usually the process name.
        var bang = appId.LastIndexOf('!');
        var candidates = bang >= 0 ? new[] { appId[(bang + 1)..], appId[..bang] } : new[] { appId };

        var process = Normalize(processName);
        if (process.Length < MinLength) return false;
        foreach (var c in candidates)
        {
            var id = Normalize(c);
            if (id.Length < MinLength) continue;
            // Exact only: substring matching wrongly ties "MSEdge" to "msedgewebview2" (other apps' web views).
            if (id == process) return true;
        }
        return false;
    }

    private static string Normalize(string s)
    {
        s = s.Trim();
        if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s[..^4];
        return new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }
}
