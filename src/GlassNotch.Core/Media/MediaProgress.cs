namespace GlassNotch.Core.Media;

public record MediaState(bool HasSession, string Title, string Artist, TimeSpan Position, TimeSpan Duration, bool IsPlaying)
{
    public static MediaState Empty { get; } = new(false, "", "", TimeSpan.Zero, TimeSpan.Zero, false);
}

public static class MediaProgress
{
    /// <summary>Playback progress in [0, 1]; 0 when there is no session or no duration.</summary>
    public static double Fraction(MediaState s)
    {
        if (!s.HasSession || s.Duration <= TimeSpan.Zero) return 0;
        return Math.Clamp(s.Position.TotalSeconds / s.Duration.TotalSeconds, 0, 1);
    }

    /// <summary>The time at a point on the progress bar (0 start, 1 end), clamped to the track.</summary>
    public static TimeSpan PositionAt(double fraction, TimeSpan duration)
        => duration <= TimeSpan.Zero ? TimeSpan.Zero : duration * Math.Clamp(fraction, 0, 1);

    /// <summary>"m:ss", or "h:mm:ss" from one hour up; negatives render as "0:00".</summary>
    public static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }
}
