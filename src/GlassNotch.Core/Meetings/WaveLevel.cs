namespace GlassNotch.Core.Meetings;

/// <summary>Smooths a sound level for the call wave: jumps up with the voice, sinks back gently.</summary>
public static class WaveLevel
{
    private const double Decay = 0.75, Rest = 0.02, Silence = 0.02, Gain = 1.5;

    /// <summary>
    /// A raw session peak (0–1) as a bar level: below 0.02 is the microphone's background hiss, and voices peak
    /// low (0.05–0.3), so the square root with a gain lifts them into view.
    /// </summary>
    public static double FromPeak(double peak) => peak < Silence ? 0 : Math.Min(1, Math.Sqrt(peak) * Gain);

    public static double Next(double current, double peak)
    {
        if (peak >= current) return Math.Clamp(peak, 0, 1);
        var next = current * Decay;
        return next < Rest ? 0 : next;
    }
}
