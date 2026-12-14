namespace GlassNotch.Core.Media;

/// <summary>Speaker icon (Segoe Fluent/MDL2) whose wave count follows the volume level.</summary>
public static class VolumeGlyph
{
    /// <summary>The crossed-out speaker when muted, otherwise a speaker with 0–3 waves by level.</summary>
    public static string For(double percent, bool muted = false)
    {
        if (muted) return "\uE74F"; // Mute
        var p = Math.Round(percent);
        if (p <= 0) return "";  // Volume0: no waves
        if (p <= 33) return ""; // Volume1
        if (p <= 66) return ""; // Volume2
        return "";              // Volume3
    }
}
